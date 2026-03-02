using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace SCAT.Domain
{
    public class QuestionPool
    {
        public int Id { get; set; }
        
        [ForeignKey(nameof(UserAccount))]
        public UserAccount Author { get; set; }


        [ForeignKey(nameof(Utility))]
        public Utility OwnerUtility { get; set; }


        public bool PublicAccess { get; set; }
        public bool Published { get; set; }  // while not published, visible only to the author
        public DateTime PublishDate { get; set; }

        public bool Deprecated { get; set; }
        public DateTime? DeprecationDate { get; set; }

        public string QuestionText { get; set; }


        public QuestionType Category { get; set; }
        
        // Used when Type = Interview
        public string HelpText { get; set; }
        
        // Used when Type = SafetyCulture, Demographic, Cultural Pattern
        public IEnumerable<MultiChoiceSelection> MultiChoiceAnswers { get; set; }

        // Used when Type = Interview, SafetyCulture, Cultural Pattern
        // NOT used when Type = Demographic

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
    }
}
