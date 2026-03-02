using System;
using System.Collections.Generic;

namespace SCAT.API.ViewModels.Survey
{
    public class SurveyRespondentRequestOut
    {
        public Guid LinkGuid { get; set; }
        public string Title { get; set; }
        public string Header { get; set; }
        public string Footer { get; set; }
        public DateTime EndDate { get; set; }
        public List<SurveyRespondentRequestElementsOut> SurveyElements { get; set; }
    }

    public class SurveyRespondentRequestElementsOut
    {
        public int SurveyElementId { get; set; }

        // Question Type
        public string ElementType { get; set; } // Discriminator
        public string CategoryName { get; set; }

        /* 
         * For ElementType == Question
         */
#nullable enable
        public string? QuestionText { get; set; }
        public string? HelpText { get; set; }
        public IEnumerable<MultiChoiceSelectionVm>? MultiChoiceAnswers { get; set; }

        public bool? Mandatory { get; set; }

        /* 
         * For ElementType == TextBlock
         */
        public string? TextBlock { get; set; }
#nullable disable
    }

    public class SurveyCommentsOut
    {
        public int ActivityId { get; set; }
        public int SurveyId { get; set; }
        public string Title { get; set; }

        public List<Comment> SurveyComments { get; set; } = new();
        public List<ResponseElement> ElementComments { get; set; } = new();

        public class ResponseElement
        {
            public int PositionInSurvey { get; set; }
            public string QuestionText { get; set; }
            public List<Comment> QuestionComments { get; set; } = new();
        }
        public class Comment
        {
            public int ThemeTaggableId { get; set; }
            public string CommentText { get; set; }
            public List<string> ThemeTags { get; set; }
        }
    }
    
    
    public class SurveyResponseIn
    {
        public Guid LinkGuid { get; set; }
        public int ElapsedTime { get; set; }
        public string SurveyComment { get; set; }
        public List<SurveyResponseQuestionIn> SurveyAnswers { get; set; }
    }

    public class SurveyResponseQuestionIn
    {
        public int SurveyElementId { get; set; }
        public string ResponseComment { get; set; }
        public int ResponseValue { get; set; }
    }
}