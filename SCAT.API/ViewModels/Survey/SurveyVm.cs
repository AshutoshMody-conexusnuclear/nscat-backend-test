using System;
using System.Collections.Generic;

namespace SCAT.API.ViewModels.Survey
{
    public class SurveyTitleOut
    {
        public int ActivityId { get; set; }
        public int SurveyId { get; set; }
        public string Title { get; set; }
    }

    public class SurveyGuidRspVm
    {
        public int Id { get; set; }
        public Guid LinkGuid { get; set; }
    }

    /*
     * Survey Presentation
     */
    public class SurveyComposeOut
    {
        public int ActivityId { get; set; }
        public int SurveyId { get; set; }
        public Guid LinkGuid { get; set; }
        public string Title { get; set; }
        public string Header { get; set; }
        public string Footer { get; set; }
        public DateTime EndDate { get; set; }
        public List<SurveyComposeElementOut> SurveyElements { get; set; }

        public class SurveyComposeElementOut
        {
            public int SurveyElementId { get; set; }

            // Question Type
            public string ElementType { get; set; } // Discriminator
            public int Debug_PositionInSurvey { get; set; }
            public string CategoryName { get; set; }

            /* 
             * For ElementType == Question
             */
#nullable enable
            public int? QuestionPoolId { get; set; }
            public string? QuestionText { get; set; }
            public string? HelpText { get; set; }
            public IEnumerable<MultiChoiceSelectionVm>? MultiChoiceAnswers { get; set; }

            public bool? Mandatory { get; set; }
            public int? IsfId { get; set; }
            public string? IsfName { get; set; }
            public int? IsfLevel1Id { get; set; }
            public string? IsfLevel1ShortName { get; set; }
            public string? IsfLevel1LongName { get; set; }
            public int? IsfLevel2Id { get; set; }
            public string? IsfLevel2ShortName { get; set; }
            public string? IsfLevel2LongName { get; set; }

            /* 
             * For ElementType == TextBlock
             */
            public string? TextBlock { get; set; }
#nullable disable
        }
    }
    /*
     * Used to alter a survey composition
     */

    public class SurveySetEndDateIn
    {
        public int SurveyId { get; set; }
        public DateTime EndDate { get; set; }
    }

    public class SurveyCreateBlankIn
    {
        public int ActivityId { get; set; }
        public string Title { get; set; }
    }

    public class SurveyComposeIn
    {
        public int SurveyId { get; set; }
        public string Title { get; set; }
        public string Header { get; set; }
        public string Footer { get; set; }
        public DateTime EndDate { get; set; }
        public List<SurveyComposeElementIn> SurveyElements { get; set; }

        public class SurveyComposeElementIn
        {
            // Question Type
            public string ElementType { get; set; } // Discriminator
            /* 
             * For ElementType == Question
             */
            public int QuestionPoolId { get; set; }
            public bool Mandatory { get; set; }
            public int CommentFieldRequired { get; set; }
            public int IsfId { get; set; }
            public string IsfName { get; set; }
            public int IsfLevel1Id { get; set; }
            public string IsfLevel1ShortName { get; set; }
            public string IsfLevel1LongName { get; set; }
            public int IsfLevel2Id { get; set; }
            public string IsfLevel2ShortName { get; set; }
            public string IsfLevel2LongName { get; set; }

            /* 
             * For ElementType == TextBlock
             */
            public string TextBlock { get; set; }
            // Sent by front end specifically to help record where the text block belongs
            public string CategoryName { get; set; }
        }
    }
}
