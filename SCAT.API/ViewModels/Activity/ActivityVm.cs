using System;
using System.Collections.Generic;

namespace SCAT.API.ViewModels.Activity
{
    public class NewActivityIn
    {
        public string Title { get; set; }
    }

    public class ActivityProperitesIn
    {
        public int ActivityId { get; set; }
        public string Title { get; set; }
        public List<string> TeamLeads { get; set; }

        public string NegativeLabel { get; set; }
        public string NeutralLabel { get; set; }
        public string PositiveLabel { get; set; }
        public bool ActivityLocked { get; set; }
    }

    public class ActivityLockIn
    {
        public int ActivityId { get; set; }
        public bool ActivityLocked { get; set; }
    }

    public class ActivityProperitesOut
    {
        public int ActivityId { get; set; }
        public DateTime ActivityDate { get; set; }
        public string UtilityShortName { get; set; }
        public string Title { get; set; }
        public List<string> TeamLeads { get; set; }
        public List<ActivityMemberPropertiesOut> TeamMembers{ get; set; }

        public string NegativeLabel { get; set; }
        public string NeutralLabel { get; set; }
        public string PositiveLabel { get; set; }
        public bool ActivityLocked { get; set; }
    }

    public class ActivityTeamMemberRemoveIn
    {
        public int ActivityId { get; set; }
        public string Email { get; set; }
    }

    public class ActivityTeamMemberSaveIn
    {
        public int ActivityId { get; set; }
        public string Email { get; set; }
        public bool SurveyRead { get; set; }
        public bool SurveyWrite { get; set; }
        public bool InterviewRead { get; set; }
        public bool InterviewWrite { get; set; }
        public bool FocusGroupRead { get; set; }
        public bool FocusGroupWrite { get; set; }
        public bool ObservationRead { get; set; }
        public bool ObservationWrite { get; set; }
        public bool LessonsLearnedRead { get; set; }
        public bool LessonsLearnedWrite { get; set; }
        public bool ReportRead { get; set; }
        public bool SurveyCommentRead { get; set; }
        public bool SurveyCommentWrite { get; set; }
        public bool SurveyRatingRead { get; set; }
        public bool SurveyRatingWrite { get; set; }
        public bool RecommendationRead { get; set; }
        public bool RecommendationWrite { get; set; }
    }

    public class ActivityMemberPropertiesOut 
    {
        public string Email { get; set; }
        public bool SurveyRead { get; set; }
        public bool SurveyWrite { get; set; }
        public bool InterviewRead { get; set; }
        public bool InterviewWrite { get; set; }
        public bool FocusGroupRead { get; set; }
        public bool FocusGroupWrite { get; set; }
        public bool ObservationRead { get; set; }
        public bool ObservationWrite { get; set; }
        public bool LessonsLearnedRead { get; set; }
        public bool LessonsLearnedWrite { get; set; }
        public bool ReportRead { get; set; }
        public bool SurveyCommentRead { get; set; }
        public bool SurveyCommentWrite { get; set; }
        public bool SurveyRatingRead { get; set; }
        public bool SurveyRatingWrite { get; set; }
        public bool RecommendationRead { get; set; }
        public bool RecommendationWrite { get; set; }
    }

    public class ActivityMemberPropsRequestIn
    {
        public int ActivityId { get; set; }
        public string Email { get; set; }
    }

    public class ActivityTitleOut
    {
        public int ActivityId { get; set; }
        public DateTime ActivityDate { get; set; }
        public string Title { get; set; }
        public bool ActivityLocked { get; set; }
    }

    public class ActivityOut
    {
        public int ActivityId { get; set; }
        public DateTime ActivityDate { get; set; }
        public string Title { get; set; }
        public string NegativeLabel { get; set; }
        public string NeutralLabel { get; set; }
        public string PositiveLabel { get; set; }
        public List<string> TeamLeads { get; set; }
        public List<ActivityMemberPropertiesOut> TeamMembers { get; set; }

        public SurveySummary Survey { get; set; }

        public List<IntervewPackSummary> Interviews { get; set; }
        public List<IntervewPackSummary> FocusGroups { get; set; }
        public List<RecommendationSummary> Recommendations { get; set; }

        public bool ActivityLocked { get; set; }

        public class IntervewPackSummary
        {
            public int Id { get; set; }
            public string Title { get; set; }
            public int ResponseId { get; set; }
            public bool RunAsFocusGroup { get; set; }
        }

        public class RecommendationSummary
        {
            public int Id { get; set; }
            public string Title { get; set; }
        }

        public class SurveySummary
        {
            public int Id { get; set; }
            public string Title { get; set; }
        }
    }
}
