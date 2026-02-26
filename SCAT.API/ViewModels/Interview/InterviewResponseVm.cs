using SCAT.API.ViewModels.Activity;
using SCAT.Domain;

using System;
using System.Collections.Generic;

namespace SCAT.API.ViewModels.Interview
{
    /*
     * Used to show an interview response form with answers where available
     */

    public class InterviewResponseOut
    {
        public int ActivityId { get; set; }
        public int InterviewId { get; set; }
        public int InterviewResponseId { get; set; }
        public string Title { get; set; }

        public List<string> TeamMembers { get; set; }
        public List<string> Interviewers { get; set; }
        public List<string> DeptChoices { get; set; }
        public string Dept { get; set; }
        public List<string> LevelChoices { get; set; }
        public string Level { get; set; }
        public List<string> SiteChoices { get; set; }
        public string Site { get; set; }
        public List<string> EmployeeTypeChoices { get; set; }
        public string EmployeeType { get; set; }

        public DateTime Date { get; set; }
        public string TeamCode { get; set; }
        public string Department { get; set; }
        public string GroupName { get; set; }

        public List<string> ThreePointRatingText { get; set; }
        public List<QuestionsAndAnswer> QuestionsAndAnswers { get; set; }

        public class QuestionsAndAnswer
        {
            /* 
             * Question Portion
             */
            public int InterviewElementId { get; set; }
            public string CategoryName { get; set; }

            public string QuestionText { get; set; }
            public string HelpText { get; set; }

            /* 
             * Answer Portion
             */
            public string AnswerText { get; set; }
            public string Rating { get; set; }
            public List<string> ThemeTags { get; set; }

            public int? IsfId { get; set; }
            public string IsfName { get; set; }
            public int? IsfLevel1Id { get; set; }
            public string IsfLevel1ShortName { get; set; }
            public string IsfLevel1LongName { get; set; }
            public int? IsfLevel2Id { get; set; }
            public string IsfLevel2ShortName { get; set; }
            public string IsfLevel2LongName { get; set; }
        }
    }

    /*
     * Used to save an an interview response session
     */
    public class InterviewSaveResponseIn
    {
#nullable enable
        public int? InterviewId { get; set; }
        public int? InterviewResponseId { get; set; } // This will be unset on the first save of the response session
#nullable disable

        public List<string> Interviewers { get; set; }
        public string TeamCode { get; set; }
        public string Department { get; set; }
        public string Level { get; set; }
        public string Site { get; set; }
        public string EmployeeType { get; set; }

        public string GroupName { get; set; }

        public List<InterviewSaveResponseElementIn> ResponseElements { get; set; }

        public class InterviewSaveResponseElementIn
        {
            public int InterviewElementId { get; set; }
            public string AnswerText { get; set; }
            public string Rating { get; set; }
            public List<string> ThemeTags { get; set; }
        }
    }

    public class InterviewSaveResponseOut
    {
        public int ActivityId { get; set; }
        public int InterviewId { get; set; }
        public int InterviewResponseId { get; set; }
    }
}