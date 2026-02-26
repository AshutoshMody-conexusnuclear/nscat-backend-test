using Microsoft.EntityFrameworkCore;

using SCAT.API.Repositories;
using SCAT.API.Services.Reports.ThemesReport;
using SCAT.API.ViewModels.MappingProfiles;
using SCAT.Data;
using SCAT.Domain;

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using RT = SCAT.API.Services.Reports.ReportTools;

namespace SCAT.API.Services.Reports.ThemesReport
{
    public class Report
    {
        public string ActivityTitle { get; }
        public List<string> AllThemeTags { get; private set; } 
        public List<DemographicQuestion> OtherDemographicQuestions { get; private set; }

        public List<Comment> Comments { get; private set; } 

        public Report(string activityTitle)
        {
            ActivityTitle = activityTitle;
            Comments = new();
        }

        public void Add(Comment comment)
        {
            Comments.Add(comment);
        }

        public void PrepareForPresentation()
        {
            HashSet<string> tagSet = new();
            HashSet<DemographicQuestion> otherDemographic = new(new DemographicQuestion.EqualityComparer());
            foreach(var comment in Comments)
            {
                foreach(var tag in comment.ThemeTags)
                {
                    tagSet.Add(tag);
                }

                foreach(var demographic in comment.Demographics)
                {
                    if (demographic.QuestionId != 0 && demographic.IsOther())
                    {
                        otherDemographic.Add(new DemographicQuestion(demographic.QuestionId, demographic.QuestionText));
                    }
                }
            }
            AllThemeTags = tagSet.OrderBy(x => x).ToList();
            OtherDemographicQuestions = otherDemographic.OrderBy(x => x.QuestionId).ToList();
        }
    }

    public class DemographicQuestion
    {

        public DemographicQuestion(int questionId, string text)
        {
            QuestionId = questionId;
            Text = text;
        }

        public class EqualityComparer : IEqualityComparer<DemographicQuestion>
        {
            public bool Equals(DemographicQuestion x, DemographicQuestion y)
            {
                return x.QuestionId == y.QuestionId;
            }

            public int GetHashCode([DisallowNull] DemographicQuestion obj)
            {
                return obj.QuestionId;
            }
        }
        public int QuestionId { get; }
        public string Text { get; }
    }

    public class Comment
    {
        public string Text { get; private set; }
        public List<string> ThemeTags { get; private set; }

        public string IsfLevel1ShortName { get; private set; }
        public string IsfLevel1LongName { get; private set; }

        public string IsfLevel2ShortName { get; private set; }
        public string IsfLevel2LongName { get; private set; }

        public string Source { get; private set; }

        public List<Demographic> Demographics { get; private set; }

        public string Rating { get; set; }

        public Comment(SurveyResponse response, List<Demographic> demographics)
        {
            Text = response.Comment.Text;
            IsfLevel1LongName = string.Empty;
            IsfLevel1ShortName = string.Empty;
            IsfLevel2LongName = string.Empty;
            IsfLevel2ShortName = string.Empty;
            Source = "Survey";
            Rating = string.Empty;
            ThemeTags = CollectThemeTags(response.Comment);
            Demographics = demographics;
        }

        public Comment(SurveyElement question, SurveyResponseElement sre, List<Demographic> demographics)
        {
            Text = sre.Comment.Text;
            SetIsfNames(question.IsfLevel1);
            SetIsfNames(question.IsfLevel2);
            Source = "Survey";
            Rating = string.Empty;
            ThemeTags = CollectThemeTags(sre.Comment);
            Demographics = demographics;
        }

        public Comment(InterviewElement question, InterviewResponseElement ire, string rating, bool isFocusGroup, List<Demographic> demographics)
        {
            Text = ire.Answer.Text;
            SetIsfNames(question.IsfLevel1);
            SetIsfNames(question.IsfLevel2);
            Source = isFocusGroup ? "Focus Group" : "Interview";
            Rating = rating;
            ThemeTags = CollectThemeTags(ire.Answer);
            Demographics = demographics;
        }

        public Comment(Observation observation, string rating)
        {
            Text = observation.Text.Text;
            SetIsfNames(observation.IsfLevel1);
            SetIsfNames(observation.IsfLevel2);
            Source = "Observation";
            Rating = rating;
            ThemeTags = CollectThemeTags(observation.Text);
            Demographics = new();
        }

        private static List<string> CollectThemeTags(ThemeTaggable tt)
        {
            List<string> result = new();

            if (tt != null && tt.ThemesLink != null)
            {
                foreach (var themeLink in tt.ThemesLink)
                {
                    if (themeLink.Theme != null)
                    {
                        if (!string.IsNullOrEmpty(themeLink.Theme.Text))
                        {
                            result.Add(themeLink.Theme.Text);
                        }
                    }
                }
            }
            return result.OrderBy(x => x).ToList();
        }

        private void SetIsfNames(IsfLevel1 level1)
        {
            if (level1 != null)
            {
                IsfLevel1LongName = level1.LongName ?? string.Empty;
                IsfLevel1ShortName = level1.ShortName ?? string.Empty;
            }
            else
            {
                IsfLevel1LongName = string.Empty;
                IsfLevel1ShortName = string.Empty;
            }
        }

        private void SetIsfNames(IsfLevel2 level2)
        {
            if (level2 != null)
            {
                IsfLevel2LongName = level2.LongName ?? string.Empty;
                IsfLevel2ShortName = level2.ShortName ?? string.Empty;
            }
            else
            {
                IsfLevel2LongName = string.Empty;
                IsfLevel2ShortName = string.Empty;
            }
        }
    }

    public class Demographic
    {
        public int QuestionId { get; private set; }
        public string QuestionText { get; private set; }
        public string AnswerText { get; private set; }
        public QuestionType QuestionType { get; private set; }
        public string QuestionTypeName { get; private set; }

        public Demographic(QuestionPool question, string answerText)
        {
            AnswerText = answerText;
            QuestionId = question.Id;
            QuestionText = question.QuestionText;
            QuestionType = question.Category;
            QuestionTypeName = MappingProfile.EnumToString(question.Category);
        }

        public Demographic(QuestionType category, string answerText)
        {
            AnswerText = answerText;
            QuestionId = 0;
            QuestionText = MappingProfile.EnumToString(category);
            QuestionType = category;
            QuestionTypeName = QuestionText;
        }

        public bool IsOther()
        {
            return QuestionTypes.IsDemographicOther(QuestionType);
        }
    }
}

namespace SCAT.API.Services.Reports
{
    public class Themes
    {
        private readonly ScatDbContext dbContext;
        private Report report;
        public string ActivityTitle {get; private set; }

        public Themes(ScatDbContext dbContext)
        {
            this.dbContext = dbContext;
        }
        
        public async Task RunReport(string userEmail, bool isUtilityAdmin, int activityId)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);
            var activity = await ActivityRepo.FindActivity(activityId, user, isUtilityAdmin, dbContext);
            if (activity == null)
            {
                ScatException.Throw("No such activity or not accessible.", ScatException.ErrorCode.BadRequest);
            }
            ActivityTitle = activity.Title;
            RT.EnsureRatingLabels(activity);

            report = new Report(ActivityTitle);
            await GatherSurveyComments(report, activity);
            await GatherInterviewComments(report, activity);
            await GatherObservationComments(report, activity);
            report.PrepareForPresentation();
        }

        public Report Results()
        {
            return report;
        }

        #region CSV
        public MemoryStream CsvResults()
        {
            MemoryStream memoryStream = new();
            StreamWriter csv = new(memoryStream);

            int themeCount = report.AllThemeTags.Count;
            for (int ix = 0; ix < themeCount; ++ix)
            {
                csv.Write($"{RT.QQ($"Theme Tag: {report.AllThemeTags[ix]}")},");
            }
            csv.Write(
               $"{RT.QQ("Comment Text")}," +
               $"{RT.QQ("Trait Short Name")}," +
               $"{RT.QQ("Trait Long Name")}," +
               $"{RT.QQ("Attribute Short Name")}," +
               $"{RT.QQ("Attribute Long Name")}," +
               $"{RT.QQ("Source")}," +
               $"{RT.QQ("Rating")}," +
               $"{RT.QQ("Site")}," +
               $"{RT.QQ("Department")}," +
               $"{RT.QQ("Level")}," +
               $"{RT.QQ("Tenure")}," +
               $"{RT.QQ("Employee Type")},");

            int otherDemoCount = report.OtherDemographicQuestions.Count;
            for (int ix = 0; ix < otherDemoCount; ++ix)
            {
               csv.Write($"{RT.QQ(report.OtherDemographicQuestions[ix].Text)},");
            }
            csv.WriteLine();

            foreach (var comment in report.Comments)
            {
                WriteThemes(csv, themeCount, comment);
                csv.Write(
                    $"{RT.QQ(comment.Text)}," +
                    $"{RT.QQ(comment.IsfLevel1ShortName)}," +
                    $"{RT.QQ(comment.IsfLevel1LongName)}," +
                    $"{RT.QQ(comment.IsfLevel2ShortName)}," +
                    $"{RT.QQ(comment.IsfLevel2LongName)}," +
                    $"{RT.QQ(comment.Source)}," +
                    $"{RT.QQ(comment.Rating)},");
                WriteSpecialDemographic(csv, QuestionType.Demographic_Site, comment);
                WriteSpecialDemographic(csv, QuestionType.Demographic_Dept, comment);
                WriteSpecialDemographic(csv, QuestionType.Demographic_Level, comment);
                WriteSpecialDemographic(csv, QuestionType.Demographic_Tenure, comment);
                WriteSpecialDemographic(csv, QuestionType.Demographic_EmployeeType, comment);
                WriteOtherDemographics(csv, otherDemoCount, comment);
                csv.WriteLine();
            }

            csv.Flush();
            return memoryStream;
        }

        private void WriteThemes(StreamWriter csv, int themeCount, Comment comment)
        {
            string[] outputThemes = new string[themeCount];
            for (int ix = 0; ix < themeCount; ++ix)
            {
                outputThemes[ix] = string.Empty;
            }
            foreach (var theme in comment.ThemeTags)
            {
                int index = report.AllThemeTags.IndexOf(theme);
                if (index >= 0)
                {
                    outputThemes[index] = theme;
                }
            }
            for (int ix = 0; ix < themeCount; ++ix)
            {
                csv.Write($"{RT.QQ(outputThemes[ix])},");
            }
        }

        private void WriteOtherDemographics(StreamWriter csv, int otherDemoCount, Comment comment)
        {
            string[] outputAnswers = new string[otherDemoCount];
            for (int ix = 0; ix < otherDemoCount; ++ix)
            {
                outputAnswers[ix] = string.Empty;
            }
            foreach (var demographic in comment.Demographics)
            {
                int index = report.OtherDemographicQuestions.FindIndex(x => x.QuestionId == demographic.QuestionId);
                if (index >= 0)
                {
                    outputAnswers[index] = demographic.AnswerText;
                }
            }
            for (int ix = 0; ix < otherDemoCount; ++ix)
            {
                csv.Write($"{RT.QQ(outputAnswers[ix])},");
            }
        }

        private static void WriteSpecialDemographic(StreamWriter csv, QuestionType questionType, Comment comment)
        {
            var answerText = comment.Demographics
                .Where(x => x.QuestionType == questionType)
                .Select(x => x.AnswerText)
                .FirstOrDefault();
            if (answerText == null) answerText = string.Empty;
            csv.Write($"{RT.QQ(answerText)},");
        }
        #endregion

        #region OBSERVATION
        private async Task GatherObservationComments(Report report, Assessment activity)
        {
            var observations = await dbContext.Observation
                .Include(obs => obs.IsfLevel1)
                .Include(obs => obs.IsfLevel2)
                .Include(obs => obs.Text)
                    .ThenInclude(tt => tt.ThemesLink)
                        .ThenInclude(ttl => ttl.Theme)
                .Where(obs => obs.OwnerAssessment.Id == activity.Id)
                .ToListAsync();

            foreach (var observation in observations)
            {
                CollectThemedComments(
                    report,
                    activity,
                    observation
                );
            }
        }

        private static void CollectThemedComments(Report report, Assessment activity, Observation observation)
        {
            if (observation.Text == null
                || string.IsNullOrEmpty(observation.Text.Text)
                || observation.Text.ThemesLink == null
                || observation.Text.ThemesLink.Count == 0) return;

            report.Add(new Comment(observation, RT.ThreePointText(activity, observation.Rating)));
        }
        #endregion

        #region INTERVIEW
        private async Task GatherInterviewComments(Report report, Assessment activity)
        {
            var interviews = await dbContext.Interview
                .Include(i => i.InterviewElement)
                    .ThenInclude(ie => ie.QuestionPool)
                        .ThenInclude(qp => qp.MultiChoiceAnswers)
                .Include(i => i.InterviewElement)
                    .ThenInclude(ie => ie.IsfLevel1)
                .Include(i => i.InterviewElement)
                    .ThenInclude(ie => ie.IsfLevel2)
                .Where(i => i.OwnerAssessment.Id == activity.Id)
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
                    CollectThemedComments(
                        report,
                        activity,
                        interview, 
                        response, 
                        CollectDemographics(response));
                }
            }
        }

        private static List<Demographic> CollectDemographics(InterviewResponse response)
        {
            List<Demographic> demographics = new();

            demographics.Add(new Demographic(QuestionType.Demographic_Dept, response.Department ?? string.Empty));
            demographics.Add(new Demographic(QuestionType.Demographic_Level, response.Level ?? string.Empty));
            demographics.Add(new Demographic(QuestionType.Demographic_Site, response.Site ?? string.Empty));
            demographics.Add(new Demographic(QuestionType.Demographic_EmployeeType, response.EmployeeType ?? string.Empty));

            return demographics;
        }

        private static void CollectThemedComments(
            Report report,
            Assessment activity, 
            Interview interview, 
            InterviewResponse response, 
            List<Demographic> demographics)
        {
            if (response.InterviewAnswers == null) return;

            foreach (var ire in response.InterviewAnswers)
            {
                if (ire.Answer == null
                    || string.IsNullOrEmpty(ire.Answer.Text)
                    || ire.Answer.ThemesLink == null
                    || ire.Answer.ThemesLink.Count == 0) continue;

                var question = interview.InterviewElement
                    .Where(ie => ie.Id == ire.InterviewElementId)
                    .FirstOrDefault();
                if (QuestionTypes.IsInterviewProper(question.QuestionPool.Category))
                {
                    report.Add(new Comment(
                        question, 
                        ire, 
                        RT.ThreePointText(activity, ire.Rating),
                        interview.RunAsFocusGroup, 
                        demographics));
                }
            }
        }
        #endregion

        #region SURVEY
        private async Task GatherSurveyComments(Report report, Assessment activity)
        {
            var survey = await dbContext.Survey
                .Include(s => s.SurveyElement)
                    .ThenInclude(se => se.QuestionPool)
                        .ThenInclude(qp => qp.MultiChoiceAnswers)
                .Include(s => s.SurveyElement)
                    .ThenInclude(se => se.IsfLevel1)
                .Include(s => s.SurveyElement)
                    .ThenInclude(se => se.IsfLevel2)
                .Where(s => s.Id == activity.Survey)
                .FirstOrDefaultAsync();

            if (survey == null) return;

            var responseIds = dbContext.SurveyResponse
                .Where(r => r.SurveyId == survey.Id)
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
                    .Where(r => r.Id == responseId)
                    .FirstOrDefaultAsync();

                if (response != null)
                {
                    CollectThemedComments(
                        report,
                        survey,
                        response,
                        CollectDemographics(survey, response));
                }
            }
        }

        private static List<Demographic> CollectDemographics(Survey survey, SurveyResponse response)
        {
            List<Demographic> demographics = new();
            foreach (var sre in response.SurveyAnswers)
            {
                var question = survey.SurveyElement
                    .Where(se => se.Id == sre.SurveyElementId)
                    .FirstOrDefault();
                if (QuestionTypes.IsDemographic(question.QuestionPool.Category))
                {
                    var choice = question.QuestionPool.MultiChoiceAnswers
                        .Where(x => x.ChoiceValue == sre.ResponseValue)
                        .FirstOrDefault();

                    demographics.Add(new Demographic(question.QuestionPool, choice.ChoiceText));
                }
            }
            return demographics;
        }

        private static void CollectThemedComments(Report report, Survey survey, SurveyResponse response, List<Demographic> demographics)
        {
            if (response.Comment != null 
                && !string.IsNullOrEmpty(response.Comment.Text)
                && response.Comment.ThemesLink != null
                && response.Comment.ThemesLink.Count > 0)
            {
                report.Add(new Comment(response, demographics));
            }

            if (response.SurveyAnswers == null) return;

            foreach (var sre in response.SurveyAnswers)
            {
                if (sre.Comment == null
                    || string.IsNullOrEmpty(sre.Comment.Text)
                    || sre.Comment.ThemesLink == null
                    || sre.Comment.ThemesLink.Count == 0) continue;

                var question = survey.SurveyElement
                    .Where(se => se.Id == sre.SurveyElementId)
                    .FirstOrDefault();
                if (QuestionTypes.IsSurveyProper(question.QuestionPool.Category))
                {
                    report.Add(new Comment(question, sre, demographics));
                }
            }
        }
#endregion
    }

}
