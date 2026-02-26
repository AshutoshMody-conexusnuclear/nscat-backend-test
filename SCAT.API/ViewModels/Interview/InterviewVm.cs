using System.Collections.Generic;

namespace SCAT.API.ViewModels.Interview
{

    /*
     * Used to set the interview team
     */
    public class InterviewTeamIn
    {
        public int InterviewId { get; set; }
        public List<string> TeamMembers { get; set; }
    }

    public class InterviewTitleOut
    {
        public int ActivityId { get; set; }
        public int InterviewId { get; set; }
        public string Title { get; set; }
    }

    /*
     * Used to save an interview composition
     */
    public class InterviewComposeIn
    {
#nullable enable
        public int? InterviewId { get; set; }
        public int? ActivityId { get; set; }
#nullable disable
        public string Title { get; set; }

        public List<InterviewComposeElementIn> InterviewElements { get; set; }

        public class InterviewComposeElementIn
        {
            public int QuestionPoolId { get; set; }
            public int IsfId { get; set; }
            public string IsfName { get; set; }
            public int IsfLevel1Id { get; set; }
            public string IsfLevel1ShortName { get; set; }
            public string IsfLevel1LongName { get; set; }
            public int IsfLevel2Id { get; set; }
            public string IsfLevel2ShortName { get; set; }
            public string IsfLevel2LongName { get; set; }
        }
    }

    /*
     * Used to retrieve an interview for composition
     */
    public class InterviewComposeOut
    {
        public int ActivityId { get; set; }
        public int InterviewId { get; set; }
        public string Title { get; set; }
        public List<string> DeptChoices { get; set; }
        public string Dept { get; set; }
        public List<string> LevelChoices { get; set; }
        public string Level { get; set; }
        public List<string> SiteChoices { get; set; }
        public string Site { get; set; }
        public List<string> EmployeeTypeChoices { get; set; }
        public string EmployeeType { get; set; }

        public List<InterviewElementOut> InterviewElements { get; set; }

        public class InterviewElementOut
        {
            public int InterviewElementId { get; set; }
            public int QuestionPoolId { get; set; }
            public string CategoryName { get; set; }
            public string QuestionText { get; set; }
            public string HelpText { get; set; }
            public IEnumerable<MultiChoiceSelectionVm> MultiChoiceAnswers { get; set; }

            public List<string> ThemeTags { get; set; } // Always empty. Added for front-end convenience

            public int IsfId { get; set; }
            public string IsfName { get; set; }
            public int IsfLevel1Id { get; set; }
            public string IsfLevel1ShortName { get; set; }
            public string IsfLevel1LongName { get; set; }
            public int IsfLevel2Id { get; set; }
            public string IsfLevel2ShortName { get; set; }
            public string IsfLevel2LongName { get; set; }
        }
    }
}