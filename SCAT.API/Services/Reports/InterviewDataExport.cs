using Microsoft.EntityFrameworkCore;

using SCAT.API.Repositories;
using SCAT.API.ViewModels.MappingProfiles;
using SCAT.Data;
using SCAT.Domain;

using System.IO;
using System.Linq;
using System.Threading.Tasks;

using RT = SCAT.API.Services.Reports.ReportTools;

namespace SCAT.API.Services.Reports
{
    public class InterviewDataExport
    {
        private readonly ScatDbContext dbContext;

        public string ActivityTitle { get; private set; }

        public InterviewDataExport(ScatDbContext dbContext)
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
            ActivityTitle = asmt.Title;

            MemoryStream memoryStream = new();
            StreamWriter csv = new(memoryStream);

            var interviews = await dbContext.Interview
                .Include(i => i.InterviewElement)
                    .ThenInclude(ie => ie.QuestionPool)
                .Where(i => i.OwnerAssessment.Id == activityId)
                .ToListAsync();

            if (interviews.Count == 0)
            {
                ScatException.Throw("There are no interviews for this activity.", ScatException.ErrorCode.BadRequest);
            }

            csv.WriteLine(
                "Interview ID," +
                "Interview Title," +
                "Is Focus Group," +

                "ISF," +
                "ISF L1 Short," +
                "ISF L1 Long," +
                "ISF L2 Short," +
                "ISF L2 Long," +
                "Question Text," +

                "Response ID," +
                "Response Date & Time (UTC)," +
                "Team Code," +
                "Group Name," +
                "Interviewers," +
                "Department," +
                "Level," +
                "Site," +
                "Employee Type," +
                
                "Answer Text," +
                "Rating," +
                "Themes,");

            foreach (var interview in interviews)
            {
                var responses = await dbContext.InterviewResponse
                    .Include(ir => ir.InterviewAnswers)
                        .ThenInclude(ire => ire.Answer)
                            .ThenInclude(tt => tt.ThemesLink)
                                .ThenInclude(ttl => ttl.Theme)
                    .Include(ir => ir.InterviewAnswers)
                        .ThenInclude(ia => ia.InterviewElement)
                            .ThenInclude(ie => ie.Isf)
                    .Include(ir => ir.InterviewAnswers)
                        .ThenInclude(ia => ia.InterviewElement)
                            .ThenInclude(ie => ie.IsfLevel1)
                    .Include(ir => ir.InterviewAnswers)
                        .ThenInclude(ia => ia.InterviewElement)
                            .ThenInclude(ie => ie.IsfLevel2)
                    .Include(ir => ir.Interviewers)
                        .ThenInclude(team => team.Member)
                    .Where(ir => ir.InterviewId == interview.Id)
                    .ToListAsync();

                foreach (var response in responses)
                {
                    foreach (var responseElement in response.InterviewAnswers)
                    {
                        CsvWrite(csv, interview, response, responseElement);
                    }
                }
            }

            csv.Flush();
            return memoryStream;
        }

        private static void CsvWrite(
            StreamWriter csv,
            Interview interview,
            InterviewResponse response,
            InterviewResponseElement responseElement)
        {
            string questionText = string.Empty;
            var question = interview.InterviewElement
                .Where(ie => ie.Id == responseElement.InterviewElementId)
                .FirstOrDefault();
            if (question != null)
            {
                if (!QuestionTypes.IsInterviewProper(question.QuestionPool.Category))
                {
                    return;
                }
                questionText = question.QuestionPool.QuestionText;
            }

            string isfName = string.Empty;
            string isfL1ShortName = string.Empty;
            string isfL1LongName = string.Empty;
            string isfL2ShortName = string.Empty;
            string isfL2LongName = string.Empty;

            if (responseElement.InterviewElement != null)
            {
                isfName = MappingProfile.IsfName(responseElement.InterviewElement.Isf);
                isfL1ShortName = MappingProfile.IsfLevel1ShortName(responseElement.InterviewElement.IsfLevel1);
                isfL1LongName = MappingProfile.IsfLevel1LongName(responseElement.InterviewElement.IsfLevel1);
                isfL2ShortName = MappingProfile.IsfLevel2ShortName(responseElement.InterviewElement.IsfLevel2);
                isfL2LongName = MappingProfile.IsfLevel2LongName(responseElement.InterviewElement.IsfLevel2);
            }
            var themes = RT.CollectThemes(responseElement.Answer);
            var interviewers = RT.CollectInterviewers(response);

            csv.WriteLine(
                $"{interview.Id}," +
                $"{RT.QQ(interview.Title)}," +
                $"{interview.RunAsFocusGroup}," +

                $"{RT.QQ(isfName)}," +
                $"{RT.QQ(isfL1ShortName)}," +
                $"{RT.QQ(isfL1LongName)}," +
                $"{RT.QQ(isfL2ShortName)}," +
                $"{RT.QQ(isfL2LongName)}," +
                $"{RT.QQ(questionText)}," +

                $"{response.Id}," +
                $"{response.Date}," +
                $"{RT.QQ(response.TeamCode)}," +
                $"{RT.QQ(response.GroupName)}," +
                $"{interviewers}," +

                $"{RT.QQ(response.Department)}," +
                $"{RT.QQ(response.Level)}," +
                $"{RT.QQ(response.Site)}," +
                $"{RT.QQ(response.EmployeeType)}," +

                $"{RT.QQ(responseElement.Answer.Text)}," +
                $"{responseElement.Rating}," +
                $"{themes},");
        }
    }
}
