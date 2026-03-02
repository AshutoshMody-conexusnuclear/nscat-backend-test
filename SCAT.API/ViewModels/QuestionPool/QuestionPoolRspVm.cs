using SCAT.Domain;
using System.Collections.Generic;

namespace SCAT.API.ViewModels
{
    public class QuestionPoolRspVm
    {
        public int QuestionPoolId { get; set; }

        public string AuthorId { get; set; }
        public string AuthorFirstName { get; set; }
        public string AuthorLastName { get; set; }
        public string AuthorEmail { get; set; }

        public string OwnerUtilityShortName { get; set; }
        public string OwnerUtilityLongName { get; set; }

        public bool PublicAccess { get; set; }
        public bool Published { get; set; }  // while not published, visible only to the author
        public bool Deprecated { get; set; }

        public int? IsfId { get; set; }
        public string IsfName { get; set; }

        public int? IsfLevel1Id { get; set; }
        public string IsfLevel1ShortName { get; set; }
        public string IsfLevel1LongName { get; set; }
        public int? IsfLevel2Id { get; set; }
        public string IsfLevel2ShortName { get; set; }
        public string IsfLevel2LongName { get; set; }

        public string CategoryName { get; set; }

        public string QuestionText { get; set; }
        public string HelpText { get; set; }

        public IEnumerable<MultiChoiceSelectionVm> MultiChoiceAnswers { get; set; }
    }
}
