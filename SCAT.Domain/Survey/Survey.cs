using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace SCAT.Domain
{
    public class Survey
    {
        public int Id { get; set; }

        public UserAccount Author { get; set; }

        public Assessment OwnerAssessment { get; set; }

        public string Title { get; set; }

        public string Header { get; set; }
        public string Footer { get; set; }

        public DateTime EndDate { get; set; }

        public Guid LinkGuid { get; set; }
        public List<SurveyElement> SurveyElement { get; set; } = new();
    }

    public enum SurveyElementType
    {
        Question = 1,
        TextBlock
    }

    public class SurveyElement
    {
        /*
         * Common items
         */
        public int Id { get; set; }

        [ForeignKey(nameof(Survey))]
        public int SurveyId { get; set; }

        public int PositionInSurvey { get; set; }

        public SurveyElementType ElementType { get; set; } // Discriminator

        /*
         * For ElementType == Question
         */

        public QuestionPool QuestionPool { get; set; }

        public bool Mandatory { get; set; }
        public int CommentPromptFlags { get; set; }

        // These ISF elements represent a potential remapping from those in the question pool
#nullable enable
        [ForeignKey(nameof(Isf))]
        public int? IsfId { get; set; }
        public Isf? Isf { get; set; }

        [ForeignKey(nameof(IsfLevel1))]
        public int? IsfLevel1Id { get; set; }
        public IsfLevel1? IsfLevel1 { get; set; }

        [ForeignKey(nameof(IsfLevel2))]
        public int? IsfLevel2Id { get; set; }
        public IsfLevel2? IsfLevel2 { get; set; }
#nullable disable
        /*
         * For ElementType == Text
         */
        public string TextBlock { get; set; }
        // Added to help the front end know where this text block was added.
#nullable enable
        public QuestionType? TextBlockCategory { get; set; }
#nullable disable
    }
}
