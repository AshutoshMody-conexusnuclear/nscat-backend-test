using System.Collections.Generic;

namespace SCAT.API.ViewModels.Recommendation
{
    public class RecommendationCreateIn
    {
        public int ActivityId { get; set; }
        public string Title { get; set; }
        public string Team { get; set; }

        public int IsfId { get; set; }
        public string IsfName { get; set; }
        public int IsfLevel1Id { get; set; }
        public string IsfLevel1ShortName { get; set; }
        public string IsfLevel1LongName { get; set; }
        public int IsfLevel2Id { get; set; }
        public string IsfLevel2ShortName { get; set; }
        public string IsfLevel2LongName { get; set; }
    }

    public class RecommendationCreateOut
    {
        public int ActivityId { get; set; }
        public int RecommendationId { get; set; }
        public string Title { get; set; }
    }

    public class Consequence
    {
        public bool Checked { get; set; }
        public string Text { get; set; }
    }

    public class RecommendationSaveIn
    {
        public int RecommendationId { get; set; }
        public string Title { get; set; }
        public string TeamCode { get; set; }
        public string Finding { get; set; }
        public string ProblemStatement { get; set; }
        public string OtherInsights { get; set; }
        public List<bool> Consequences { get; set; }
        public string RecommendationText { get; set; }
        public List<string> ThemeTags { get; set; }
    }

    public class RecommendationDetailOut
    {
        public int ActivityId { get; set; }
        public string ActivityTitle { get; set; }
        public int SurveyId { get; set; }
        public int RecommendationId { get; set; }
        public string Title { get; set; }
        public string TeamCode { get; set; }
        public int IsfId { get; set; }
        public string IsfName { get; set; }
        public int IsfLevel1Id { get; set; }
        public string IsfLevel1LongName { get; set; }
        public int IsfLevel2Id { get; set; }
        public string IsfLevel2LongName { get; set; }
        public string Finding { get; set; }
        public string ProblemStatement { get; set; }
        public string OtherInsights { get; set; }
        public string ConsequenceFlags { get; set; }
        public List<Consequence> Consequences { get; set; }
        public string RecommendationText { get; set; }
        public List<string> ThemeTags { get; set; }
        public Services.Reports.RTIR.Report InterviewScores { get; set; }
        public List<ThemeTaggable> InterviewAnswers { get; set; }
        public List<SurveyResults> SurveyScores { get; set; }
        public List<ThemeTaggable> SurveyComments { get; set; }

        public class SurveyResults
        {
            public string IsfLevel1LongName { get; set; }
            public string IsfLevel2LongName { get; set; }
            public double Average { get; set; }
        }

        public class ThemeTaggable
        {
            public string Level1LongName { get; set; }
            public string Level2LongName { get; set; }
            public string Question { get; set; }
            public string Comment { get; set; }
            public List<string> Themes { get; set; }
        }
    }
}
