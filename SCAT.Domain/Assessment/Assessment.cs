using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace SCAT.Domain
{
    public class ActivityConstants
    {
        public enum ThreePointScale
        {
            Negative = -1,
            Neutral,
            Positive
        }

        public static readonly string NegativeLabel = "Negative";
        public static readonly string NeutralLabel = "Neutral";
        public static readonly string PositiveLabel = "Positive";

        public static readonly string RecommendationFindingStrength = "Strength";
        public static readonly string RecommendationFindingWeakness = "Weakness";
        public static readonly string RecommendationFindingNegativeObservation = "Negative Observation";
        public static readonly string RecommendationFindingPositiveObservation = "Positive Observation";
        public static readonly string RecommendationFindingGeneralObservation = "General Observation";
    }

    public class Assessment
    {
        public int Id { get; set; }
        public string Title { get; set; }

        public DateTime StartDate { get; set; }

        [ForeignKey(nameof(UserAccount))]
        public UserAccount Author { get; set; }


        [ForeignKey(nameof(Utility))]
        public Utility OwnerUtility { get; set; }
        public int Utility { get; set; }

#nullable enable
        [ForeignKey(nameof(Survey))]
        public Survey? OwnedSurvey { get; set; }
        public int? Survey { get; set; }
#nullable disable

        public List<Interview> Interviews { get; set; }
        public List<Recommendation> Recommendations { get; set; }

        public List<AssessmentTeamLeader> TeamLeaders { get; set; }
        public List<AssessmentTeamMember> AssessmentTeam { get; set; }

        public string RatingNegativeLabel { get; set; }
        public string RatingNeutralLabel { get; set; }
        public string RatingPositiveLabel { get; set; }

        public bool Locked { get; set; }
    }

    public class AssessmentTeamLeader
    {
        public int AssessmentId { get; set; } 

        [ForeignKey(nameof(UserAccount))]
        public string MemberId { get; set; }
        public UserAccount Member { get; set; }
    }

    public class AssessmentTeamMember 
    {
        public int AssessmentId { get; set; } 

        [ForeignKey(nameof(UserAccount))]
        public string MemberId { get; set; }
        public UserAccount Member { get; set; }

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
}