using Microsoft.EntityFrameworkCore;

using SCAT.API.Repositories;
using SCAT.API.ViewModels.MappingProfiles;
using SCAT.Data;
using SCAT.Domain;

using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using RT = SCAT.API.Services.Reports.ReportTools;

namespace SCAT.API.Services.Reports
{
    public class SurveyDataExport
    {
        private readonly ScatDbContext dbContext;

        public string SurveyGuid { get; private set; }

        public SurveyDataExport(ScatDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<MemoryStream> RunExport(string userEmail, bool isUtilityAdmin, int activityId)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);
            Assessment asmt = await ActivityRepo.FindActivity(activityId, user, isUtilityAdmin, dbContext);
            if (asmt == null)
            {
                ScatException.Throw("No such activity or not accessible.", ScatException.ErrorCode.BadRequest);
            }
            if (asmt.Survey == null)
            {
                ScatException.Throw("There is no survey in the activity.", ScatException.ErrorCode.BadRequest);
            }

            int surveyId = asmt.Survey ?? 0;
            var guidAndTitle = await dbContext.Survey
                .Where(s => s.Id == surveyId)
                .Select(s => new Tuple<Guid, string>(s.LinkGuid, s.Title))
                .FirstOrDefaultAsync();
            if (guidAndTitle == null)
            {
                ScatException.Throw("No such survey or not accessible.", ScatException.ErrorCode.BadRequest);
            }

            SurveyGuid = guidAndTitle.Item1.ToString().ToUpper();
            var titleText = RT.QQ("Survey Title:" + guidAndTitle.Item2);

            MemoryStream memoryStream = new();
            StreamWriter csv = new(memoryStream);

            csv.WriteLine($"{titleText},ID:{SurveyGuid}");
            csv.WriteLine(
                "Response ID," +
                "Elapsed Time," +
                "Survey Comment," +
                "Survey Themes," +
                "Q Position," +
                "Question Type," +
                "Q ID," +
                "ISF," +
                "ISF L1 Short," +
                "ISF L1 Long," +
                "ISF L2 Short," +
                "ISF L2 Long," +
                "Question Text," +
                "Choice Text," +
                "Choice Value," +
                "Question Comment," +
                "Question Themes,"
                );

            var responseIds = dbContext.SurveyResponse
                .Where(r => r.SurveyId == surveyId)
                .OrderBy(r => r.Id)
                .Select(r => r.Id)
                .ToList();

            foreach (var responseId in responseIds)
            {
                var response = await dbContext.SurveyResponse
                .Include(r => r.Comment)
                    .ThenInclude(tt => tt.ThemesLink)
                        .ThenInclude(ttl => ttl.Theme)

                .Include(r => r.SurveyAnswers)
                    .ThenInclude(sre => sre.SurveyElement)
                        .ThenInclude(sre => sre.Isf)
                .Include(r => r.SurveyAnswers)
                    .ThenInclude(sre => sre.SurveyElement)
                        .ThenInclude(sre => sre.IsfLevel1)
                .Include(r => r.SurveyAnswers)
                    .ThenInclude(sre => sre.SurveyElement)
                        .ThenInclude(sre => sre.IsfLevel2)

                .Include(r => r.SurveyAnswers)
                    .ThenInclude(sre => sre.Comment)
                        .ThenInclude(tt => tt.ThemesLink)
                            .ThenInclude(ttl => ttl.Theme)

                .Include(r => r.SurveyAnswers)
                    .ThenInclude(sre => sre.SurveyElement)
                        .ThenInclude(se => se.QuestionPool)
                            .ThenInclude(qp => qp.MultiChoiceAnswers)

                .Where(r => r.Id == responseId)
                .FirstOrDefaultAsync();

                if (response != null)
                {
                    RunExport(csv, response);
                }
            }

            csv.Flush();
            return memoryStream;
        }

        private static void RunExport(StreamWriter csv, SurveyResponse r)
        {
            bool needNewLine = true;
            StringBuilder responseCommon = new();
            responseCommon.Append($"{r.Id},{r.ElapsedTime},");

            if (r.Comment != null)
            {
                responseCommon.Append($"{RT.QQ(r.Comment.Text)},");
                var themes = RT.CollectThemes(r.Comment);
                responseCommon.Append($"{themes},");
            }
            else
            {
                responseCommon.Append(",,");
            }

            if (r.SurveyAnswers.Count > 0)
            {
                foreach (var sa in r.SurveyAnswers)
                {
                    var choiceText = sa.SurveyElement.QuestionPool.MultiChoiceAnswers
                        .Where(x => x.ChoiceValue == sa.ResponseValue)
                        .Select(x => x.ChoiceText)
                        .FirstOrDefault();

                    string isfName = MappingProfile.IsfName(sa.SurveyElement.Isf);
                    string isfL1ShortName = MappingProfile.IsfLevel1ShortName(sa.SurveyElement.IsfLevel1);
                    string isfL1LongName = MappingProfile.IsfLevel1LongName(sa.SurveyElement.IsfLevel1);
                    string isfL2ShortName = MappingProfile.IsfLevel2ShortName(sa.SurveyElement.IsfLevel2);
                    string isfL2LongName = MappingProfile.IsfLevel2LongName(sa.SurveyElement.IsfLevel2);

                    csv.Write(
                        $"{responseCommon}" +
                        $"{sa.SurveyElement.PositionInSurvey}," +
                        $"{MappingProfile.EnumToString(sa.SurveyElement.QuestionPool.Category)}," +
                        $"{sa.SurveyElement.QuestionPool.Id}," +
                        $"{RT.QQ(isfName)}," +
                        $"{RT.QQ(isfL1ShortName)}," +
                        $"{RT.QQ(isfL1LongName)}," +
                        $"{RT.QQ(isfL2ShortName)}," +
                        $"{RT.QQ(isfL2LongName)}," +
                        $"{RT.QQ(sa.SurveyElement.QuestionPool.QuestionText)}," +
                        $"{RT.QQ(choiceText)}," +
                        $"{sa.ResponseValue},");

                    if (sa.Comment != null)
                    {
                        csv.Write($"{RT.QQ(sa.Comment.Text)},");
                        var themes = RT.CollectThemes(sa.Comment);
                        csv.Write($"{themes},");
                    }
                    else
                    {
                        csv.Write(",,");
                    }
                    csv.Write(Environment.NewLine);
                    needNewLine = false;
                }
            }
            else
            {
                csv.Write($"{responseCommon}");
            }
            if (needNewLine) csv.Write(Environment.NewLine);
        }
    }
}
