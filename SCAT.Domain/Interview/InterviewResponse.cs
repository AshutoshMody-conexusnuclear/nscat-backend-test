using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace SCAT.Domain
{
    public class InterviewResponse
    {
        public int Id { get; set; }

        public int InterviewId { get; set; }
        public Interview Interview { get; set; }

        public DateTime Date { get; set; }

        /*
         * Interviewer information
         */
        public string TeamCode { get; set; }
        public List<InterviewResponseTeamMember> Interviewers { get; set; }

        /*
         * Interviewee information
         */
        public string Department { get; set; }
        public string Level { get; set; }
        public string Site { get; set; }
        public string EmployeeType { get; set; }
        public string GroupName { get; set; }
        public List<InterviewResponseElement> InterviewAnswers { get; set; }
    }

    public class InterviewResponseElement
    {
        public int Id { get; set; }

        public InterviewResponse InterviewResponse { get; set; }
        public int? InterviewResponseId { get; set; } // nullable to prevent circular cascade paths.

        [ForeignKey(nameof(InterviewElement))]
        public int InterviewElementId { get; set; }
        public InterviewElement InterviewElement { get; set; }

        public ThemeTaggable Answer { get; set; }
        public ActivityConstants.ThreePointScale? Rating { get; set; }
    }

    public class InterviewResponseTeamMember
    {
        public int Id { get; set; }

        [ForeignKey(nameof(InterviewResponse))]
        public int InterviewResponseId { get; set; }

        [ForeignKey(nameof(UserAccount))]
        public string MemberId { get; set; }
        public UserAccount Member { get; set; }
    }
}
