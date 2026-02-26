using Microsoft.EntityFrameworkCore;

using SCAT.API.Services;
using SCAT.API.Services.Reports;
using SCAT.API.ViewModels.MappingProfiles;
using SCAT.API.ViewModels.Recommendation;
using SCAT.API.ViewModels.Recommendation.SurveyReport;
using SCAT.Data;
using SCAT.Data.Isf_Behaviors;
using SCAT.Domain;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCAT.API.ViewModels.Recommendation.SurveyReport
{
    class SurveyTallyKey
    {
        public int IsfId { get; private set; }
        public int Level1Id { get; private set; }
        public int Level2Id { get; private set; }
        public int Hash { get; }

        public SurveyTallyKey(int isfId, int level1Id, int level2Id = 0)
        {
            IsfId = isfId;
            Level1Id = level1Id;
            Level2Id = level2Id;
            Hash = Tuple.Create(isfId, level1Id, level2Id).GetHashCode();
        }

        public class EqualityComparer : IEqualityComparer<SurveyTallyKey>
        {
            public bool Equals(SurveyTallyKey x, SurveyTallyKey y)
            {
                return x.IsfId == y.IsfId
                    && x.Level1Id == y.Level1Id
                    && x.Level2Id == y.Level2Id;
            }

            public int GetHashCode([DisallowNull] SurveyTallyKey obj)
            {
                return obj.Hash;
            }
        }
    }
    class Cell
    {
        public int ResponseCount { get; private set; }
        public int ResponseSum { get; private set; }
        public double Average
        {
            get
            {
                return ResponseCount > 0 ? (double)ResponseSum / (double)ResponseCount : 0;
            }
        }

        public void AddResponse(int value)
        {
            if (value > 0)
            {
                ++ResponseCount;
                ResponseSum += value;
            }
        }
        public Cell()
        {
            ResponseCount = 0;
            ResponseSum = 0;
        }
    }
}

namespace SCAT.API.Repositories
{
    public interface IRecommendationRepo
    {
        public Task<RecommendationDetailOut> Get(string userEmail, bool isUtilityAdmin, int Id);
        public Task<Recommendation> Create(string userEmail, bool isUtilityAdmin, RecommendationCreateIn vm);
        public Task<RecommendationDetailOut> Update(string userEmail, bool isUtilityAdmin, RecommendationSaveIn vm);
    }

    public class RecommendationRepo : IRecommendationRepo
    {
        private readonly ScatDbContext dbContext;
        private readonly IThemeRepo themeRepo;
        private readonly IIsfReverseLookup isfReverseLookup;

        private Dictionary<SurveyTallyKey, Cell> surveyTallies;

        public RecommendationRepo(ScatDbContext dbContext, IThemeRepo themeRepo, IIsfReverseLookup isfReverseLookup)
        {
            this.dbContext = dbContext;
            this.themeRepo = themeRepo;
            this.isfReverseLookup = isfReverseLookup;
        }

        public async Task<RecommendationDetailOut> Get(string userEmail, bool isUtilityAdmin, int Id)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            var result = await dbContext.Recommendation
                .Include(rec => rec.OwnerAssessment)
                .Include(rec => rec.Isf)
                .Include(rec => rec.IsfLevel1)
                .Include(rec => rec.IsfLevel2)
                .Include(rec => rec.RecommendationText)
                    .ThenInclude(x => x.ThemesLink)
                        .ThenInclude(x => x.Theme)
                .Where(rec =>
                    rec.Id == Id && rec.OwnerAssessment.Locked == false
                    && (
                        isUtilityAdmin == true && user.OwnerUtility.Id == rec.OwnerAssessment.Utility
                        ||
                        rec.OwnerAssessment.TeamLeaders.Any(x => x.MemberId == user.Id)
                        ||
                        rec.OwnerAssessment.AssessmentTeam.Any(x => x.MemberId == user.Id)
                    ))
                .Select(rec => new RecommendationDetailOut()
                {
                    ActivityId = rec.OwnerAssessmentId,
                    ActivityTitle = rec.OwnerAssessment.Title,
                    SurveyId = rec.OwnerAssessment.Survey ?? 0,
                    RecommendationId = rec.Id,
                    Title = rec.Title ?? string.Empty,
                    TeamCode = rec.TeamCode ?? string.Empty,
                    IsfId = rec.IsfId ?? 0,
                    IsfName = MappingProfile.IsfName(rec.Isf),
                    IsfLevel1Id = rec.IsfLevel1Id ?? 0,
                    IsfLevel1LongName = MappingProfile.IsfLevel1LongName(rec.IsfLevel1),
                    IsfLevel2Id = rec.IsfLevel2Id ?? 0,
                    IsfLevel2LongName = MappingProfile.IsfLevel2LongName(rec.IsfLevel2),
                    Finding = MappingProfile.EnumToString(rec.Finding),
                    ProblemStatement = rec.ProblemStatement ?? string.Empty,
                    OtherInsights = rec.OtherInsights ?? string.Empty,
                    ConsequenceFlags = rec.Consequences ?? string.Empty,
                    RecommendationText = rec.RecommendationText.Text ?? string.Empty,
                    ThemeTags = rec.RecommendationText.ThemesLink.Select(tl => tl.Theme.Text).ToList(),
                })
                .FirstOrDefaultAsync();
            if (result == null)
            {
                ScatException.Throw("No such item or access denied", ScatException.ErrorCode.BadRequest);
            }
            result.SurveyScores = new();
            result.InterviewAnswers = new();
            result.SurveyComments = new();

            AddConsequences(result);
            await AddInterviewScores(result);
            await AddInterviewComments(result);
            await AddSurveyElements(result);

            return result;
        }

        public async Task<Recommendation> Create(string userEmail, bool isUtilityAdmin, RecommendationCreateIn vm)
        {
            int? isfId = await isfReverseLookup.GetIsfNameId(vm.IsfId, vm.IsfName);
            int? level1Id = await isfReverseLookup.GetIsfLevel1Id(isfId, vm.IsfLevel1LongName, vm.IsfLevel1ShortName);
            int? level2Id = await isfReverseLookup.GetIsfLevel2Id(isfId, level1Id, vm.IsfLevel2LongName, vm.IsfLevel2ShortName);

            if (isfId == null || level1Id == null)
            {
                ScatException.Throw("Missing or unknown ISF settings", ScatException.ErrorCode.BadRequest);
            }

            Recommendation newRec = new()
            {
                OwnerAssessmentId = vm.ActivityId,
                Title = vm.Title,
                TeamCode = vm.Team,
                IsfId = isfId,
                IsfLevel1Id = level1Id,
                IsfLevel2Id = level2Id
            };

            dbContext.Recommendation.Add(newRec);
            await dbContext.SaveChangesAsync();

            return newRec;
        }

        public async Task<RecommendationDetailOut> Update(string userEmail, bool isUtilityAdmin, RecommendationSaveIn vm)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            var dbRec = await dbContext.Recommendation
                .Include(rec => rec.OwnerAssessment)
                .Include(rec => rec.RecommendationText)
                .Where(rec =>
                    rec.Id == vm.RecommendationId && rec.OwnerAssessment.Locked == false
                    && (
                        isUtilityAdmin == true && user.OwnerUtility.Id == rec.OwnerAssessment.Utility
                        ||
                        rec.OwnerAssessment.TeamLeaders.Any(x => x.MemberId == user.Id)
                        ||
                        rec.OwnerAssessment.AssessmentTeam.Any(x => x.MemberId == user.Id)
                    ))
                .FirstOrDefaultAsync();

            if (dbRec == null)
            {
                ScatException.Throw("No such item or access denied", ScatException.ErrorCode.BadRequest);
            }

            StringBuilder consequenceFlags = new();
            foreach (bool flag in vm.Consequences)
            {
                consequenceFlags.Append(flag ? '1' : '0');
            }
            dbRec.Title = vm.Title;
            dbRec.TeamCode = vm.TeamCode;
            dbRec.Finding = MappingProfile.RecommendationFindingToEnum(vm.Finding);
            dbRec.OtherInsights = vm.OtherInsights;
            dbRec.ProblemStatement = vm.ProblemStatement;
            if (dbRec.RecommendationText == null)
            {
                dbRec.RecommendationText = new ThemeTaggable()
                {
                    Text = vm.RecommendationText,
                };
            }
            else
            {
                dbRec.RecommendationText.Text = vm.RecommendationText;
            }
            dbRec.Consequences = consequenceFlags.ToString();

            dbContext.Recommendation.Update(dbRec);
            await dbContext.SaveChangesAsync();

            await themeRepo.ThemeTagOne(dbRec.OwnerAssessment.Utility, dbRec.RecommendationText.Id, vm.ThemeTags);

            var result = await dbContext.Recommendation
                .Include(rec => rec.Isf)
                .Include(rec => rec.IsfLevel1)
                .Include(rec => rec.IsfLevel2)
                .Include(rec => rec.RecommendationText)
                    .ThenInclude(x => x.ThemesLink)
                        .ThenInclude(x => x.Theme)
                .Where(rec => rec.Id == vm.RecommendationId)
                .Select(rec => new RecommendationDetailOut()
                {
                    ActivityId = rec.OwnerAssessmentId,
                    RecommendationId = rec.Id,
                    Title = rec.Title ?? string.Empty,
                    TeamCode = rec.TeamCode ?? string.Empty,
                    IsfName = MappingProfile.IsfName(rec.Isf),
                    IsfLevel1LongName = MappingProfile.IsfLevel1LongName(rec.IsfLevel1),
                    IsfLevel2LongName = MappingProfile.IsfLevel2LongName(rec.IsfLevel2),
                    Finding = MappingProfile.EnumToString(rec.Finding),
                    ProblemStatement = rec.ProblemStatement ?? string.Empty,
                    OtherInsights = rec.OtherInsights ?? string.Empty,
                    ConsequenceFlags = rec.Consequences ?? string.Empty,
                    RecommendationText = rec.RecommendationText.Text ?? string.Empty,
                    ThemeTags = rec.RecommendationText.ThemesLink.Select(tl => tl.Theme.Text).ToList(),
                })
                .FirstOrDefaultAsync();

            AddConsequences(result);

            return result;
        }

        private static void AddConsequences(RecommendationDetailOut rdo)
        {
            rdo.Consequences = new List<Consequence>();
            string[] behaviors = IsfBehaviors.GetBehaviors(rdo.IsfName,
                !string.IsNullOrEmpty(rdo.IsfLevel2LongName) ? rdo.IsfLevel2LongName : rdo.IsfLevel1LongName);
            int flagIx = 0;
            foreach (string behavior in behaviors)
            {
                bool flag = (rdo.ConsequenceFlags != null)
                    && (flagIx < rdo.ConsequenceFlags.Length)
                    && (rdo.ConsequenceFlags[flagIx++] != '0');
                rdo.Consequences.Add(new Consequence()
                {
                    Text = behavior,
                    Checked = flag
                });
            }
            rdo.ConsequenceFlags = null;
        }

        private async Task AddSurveyElements(RecommendationDetailOut rdo)
        {
            if (rdo.SurveyId == 0) return;

            var isf = await dbContext.Isf
                .Include(x => x.Level1Elements)
                    .ThenInclude(level1 => level1.Level2Elements)
                .Where(x => x.Id == rdo.IsfId)
                .FirstOrDefaultAsync();
            if (isf == null)
            {
                ScatException.Throw("Unknown ISF", ScatException.ErrorCode.BadRequest);
            }
            var level1 = isf.Level1Elements.Where(x => x.Id == rdo.IsfLevel1Id).FirstOrDefault();
            if (level1 == null)
            {
                ScatException.Throw("Unknown ISF Trait", ScatException.ErrorCode.BadRequest);
            }

            PrepareSurveyTallies(rdo.IsfId, level1);

            var survey = await dbContext.Survey
                .Include(s => s.SurveyElement)
                   .ThenInclude(se => se.QuestionPool)
                .Include(s => s.OwnerAssessment)
                .Include(s => s.SurveyElement)
                    .ThenInclude(se => se.Isf)
                .Include(s => s.SurveyElement)
                    .ThenInclude(se => se.IsfLevel1)
                .Include(s => s.SurveyElement)
                    .ThenInclude(se => se.IsfLevel2)
                .Where(s => s.Id == rdo.SurveyId)
                .FirstOrDefaultAsync();

            if (survey == null)
            {
                ScatException.Throw("No such survey or not accessible.", ScatException.ErrorCode.BadRequest);
            }

            var responseIds = dbContext.SurveyResponse
                .Where(r => r.SurveyId == rdo.SurveyId)
                .Select(r => r.Id)
                .ToList();
            foreach (var responseId in responseIds)
            {
                var response = await dbContext.SurveyResponse
                .Include(r => r.Comment)
                    .ThenInclude(c => c.ThemesLink)
                        .ThenInclude(tl => tl.Theme)
                .Include(r => r.SurveyAnswers)
                    .ThenInclude(sre => sre.Comment)
                        .ThenInclude(tt => tt.ThemesLink)
                            .ThenInclude(ttl => ttl.Theme)
                .Include(r => r.SurveyAnswers)
                    .ThenInclude(sre => sre.SurveyElement)
                        .ThenInclude(sre => sre.IsfLevel1)
                .Where(r => r.Id == responseId)
                .FirstOrDefaultAsync();

                if (response == null) continue;
                AccumulateSurveyTallies(survey, response);
                AddSurveyComments(survey, response, rdo);
            }

            AddSurveyTallies(isf, rdo);
        }

        private void AddSurveyTallies(Isf isf, RecommendationDetailOut rdo)
        {
            foreach (var stk in surveyTallies.Keys)
            {
                Cell cell = surveyTallies[stk];
                string level1Name = string.Empty;
                string level2Name = string.Empty;

                IsfLevel1 level1Element = isf.Level1Elements.Where(x => x.Id == stk.Level1Id).FirstOrDefault();
                if (level1Element != null)
                {
                    level1Name = level1Element.LongName;
                    IsfLevel2 level2Element = level1Element.Level2Elements.Where(x => x.Id == stk.Level2Id).FirstOrDefault();
                    if (level2Element != null)
                    {
                        level2Name = level2Element.LongName;
                    }
                }

                rdo.SurveyScores.Add(new RecommendationDetailOut.SurveyResults()
                {
                    Average = cell.Average,
                    IsfLevel1LongName = level1Name,
                    IsfLevel2LongName = level2Name
                });
            }
        }

        private void PrepareSurveyTallies(int isfId, IsfLevel1 isfLevel1)
        {
            surveyTallies = new(new SurveyTallyKey.EqualityComparer());
            surveyTallies.Add(new SurveyTallyKey(isfId, isfLevel1.Id), new Cell());
            foreach (var level2 in isfLevel1.Level2Elements)
            {
                if (level2.Id != 0)
                {
                    surveyTallies.Add(new SurveyTallyKey(isfId, isfLevel1.Id, level2.Id), new Cell());
                }
            }
        }

        private void AccumulateSurveyTallies(Survey survey, SurveyResponse response)
        {
            if (response.SurveyAnswers == null) return;
            foreach (var answer in response.SurveyAnswers)
            {
                if (answer.ResponseValue == 0) continue;

                var surveyElement = survey.SurveyElement
                    .Where(se => se.Id == answer.SurveyElementId)
                    .FirstOrDefault();
                if (surveyElement != null)
                {
                    int isfId = surveyElement.IsfId ?? 0;
                    int level1Id = surveyElement.IsfLevel1Id ?? 0;
                    int level2Id = surveyElement.IsfLevel2Id ?? 0;

                    if (surveyTallies.TryGetValue(new(isfId, level1Id), out Cell level1cell))
                    {
                        level1cell.AddResponse(answer.ResponseValue);
                    }

                    if (level2Id != 0 && surveyTallies.TryGetValue(new(isfId, level1Id, level2Id), out Cell level2cell))
                    {
                        level2cell.AddResponse(answer.ResponseValue);
                    }
                }
            }
        }

        private static void AddSurveyComments(Survey survey, SurveyResponse response, RecommendationDetailOut result)
        {
            if (response.SurveyAnswers == null) return;

            foreach (var sre in response.SurveyAnswers)
            {
                if (sre.Comment == null || string.IsNullOrEmpty(sre.Comment.Text)) continue;

                var surveyElement = survey.SurveyElement
                    .Where(se => se.Id == sre.SurveyElementId)
                    .FirstOrDefault();

                if (surveyElement.IsfId != result.IsfId || surveyElement.IsfLevel1Id != result.IsfLevel1Id) continue;

                if (QuestionTypes.IsSurveyProper(surveyElement.QuestionPool.Category))
                {
                    result.SurveyComments.Add(new RecommendationDetailOut.ThemeTaggable()
                    {
                        Level1LongName = MappingProfile.IsfLevel1LongName(surveyElement.IsfLevel1),
                        Level2LongName = MappingProfile.IsfLevel2LongName(surveyElement.IsfLevel2),
                        Question = surveyElement.QuestionPool.QuestionText,
                        Comment = sre.Comment.Text,
                        Themes = sre.Comment.ThemesLink.Select(x => x.Theme.Text).ToList()
                    });
                }
            }
        }

        private async Task AddInterviewScores(RecommendationDetailOut result)
        {
            RealTimeInterviewResults rtir = new(dbContext);
            await rtir.RunReport(result.ActivityId);
            var interviewScores = rtir.Results();
            interviewScores.Detail.Level1Items = interviewScores.Detail.Level1Items
                .Where(x => x.LongName == result.IsfLevel1LongName)
                .ToList();
            interviewScores.Summary = null;
            result.InterviewScores = interviewScores;
        }

        private async Task AddInterviewComments(RecommendationDetailOut result)
        {
            var interviews = await dbContext.Interview
                .Include(i => i.InterviewElement)
                    .ThenInclude(ie => ie.QuestionPool)
                .Include(i => i.InterviewElement)
                    .ThenInclude(ie => ie.IsfLevel1)
                .Include(i => i.InterviewElement)
                    .ThenInclude(ie => ie.IsfLevel2)
                .Where(i => i.OwnerAssessment.Id == result.ActivityId)
                .ToListAsync();

            foreach (var interview in interviews)
            {
                var responses = await dbContext.InterviewResponse
                    .Include(ire => ire.InterviewAnswers)
                        .ThenInclude(ia => ia.Answer)
                            .ThenInclude(tt => tt.ThemesLink)
                                .ThenInclude(ttl => ttl.Theme)
                    .Where(ir => ir.InterviewId == interview.Id)
                    .ToListAsync();

                foreach (var response in responses)
                {
                    if (response.InterviewAnswers == null) continue;

                    foreach (var ire in response.InterviewAnswers)
                    {
                        if (ire.Answer == null || string.IsNullOrEmpty(ire.Answer.Text)) continue;

                        var question = interview.InterviewElement
                            .Where(ie => ie.Id == ire.InterviewElementId)
                            .FirstOrDefault();

                        if (question.IsfId != result.IsfId || question.IsfLevel1Id != result.IsfLevel1Id) continue;

                        if (QuestionTypes.IsInterviewProper(question.QuestionPool.Category))
                        {
                            result.InterviewAnswers.Add(new RecommendationDetailOut.ThemeTaggable()
                            {
                                Level1LongName = MappingProfile.IsfLevel1LongName(question.IsfLevel1),
                                Level2LongName = MappingProfile.IsfLevel2LongName(question.IsfLevel2),
                                Question = question.QuestionPool.QuestionText,
                                Comment = ire.Answer.Text,
                                Themes = ire.Answer.ThemesLink.Select(x => x.Theme.Text).ToList()
                            });
                        }
                    }
                }
            }
        }
    }
}