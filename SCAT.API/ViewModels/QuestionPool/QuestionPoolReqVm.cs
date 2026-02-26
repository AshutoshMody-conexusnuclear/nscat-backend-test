using SCAT.Domain;
using System.Collections.Generic;

namespace SCAT.API.ViewModels
{
    public class QuestionPoolIdIn
    {
        public int QuestionPoolId { get; set; }
    }

    public class QuestionPoolSettingDepreciateIn
    {
        public int QuestionPoolId { get; set; }
        public bool Setting { get; set; }
    }

    public class QuestionPoolReqVm
    {
        public int QuestionPoolId { get; set; }
        public bool PublicAccess { get; set; }
        public bool Published { get; set; }  // while not published, visible only to the author
        public bool Deprecated { get; set; }

#nullable enable
        public int? IsfId { get; set; }
        public string? IsfName { get; set; }
        public int? IsfLevel1Id { get; set; }
        public string? IsfLevel1ShortName { get; set; }
        public string? IsfLevel1LongName { get; set; }
        public int? IsfLevel2Id { get; set; }
        public string? IsfLevel2ShortName { get; set; }
        public string? IsfLevel2LongName { get; set; }
#nullable disable

        public string CategoryName { get; set; }

        public string QuestionText { get; set; }
        public string HelpText { get; set; }

        public IEnumerable<MultiChoiceSelectionVm> MultiChoiceAnswers { get; set; }
    }
}
