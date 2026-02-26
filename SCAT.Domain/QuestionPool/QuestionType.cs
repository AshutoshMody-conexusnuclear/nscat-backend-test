namespace SCAT.Domain
{
    public enum QuestionType
    {
        Demographic = 10,
        Demographic_Dept = 11,
        Demographic_Site = 12,
        Demographic_Level = 13,
        Demographic_Tenure = 14,
        Demographic_EmployeeType = 15,
        CulturalPattern = 20,
        SafetyCulture = 30,
        Other = 40,
        Interview = 50
    }

    public class QuestionTypes
    {
        public static bool IsDemographicSpecial(QuestionType qt)
        {
            return qt == QuestionType.Demographic_Dept
                || qt == QuestionType.Demographic_Site
                || qt == QuestionType.Demographic_Level
                || qt == QuestionType.Demographic_Tenure
                || qt == QuestionType.Demographic_EmployeeType
                ;
        }

        public static bool IsDemographicOther(QuestionType qt)
        {
            return qt == QuestionType.Demographic;
        }

        public static bool IsDemographic(QuestionType qt)
        {
            return qt == QuestionType.Demographic || IsDemographicSpecial(qt);
        }

        public static bool IsSurveyProper(QuestionType qt)
        {
            return qt == QuestionType.CulturalPattern
                || qt == QuestionType.SafetyCulture
                || qt == QuestionType.Other;
        }

        public static bool IsInterviewProper(QuestionType qt)
        {
            return qt == QuestionType.Interview;
        }

        public static bool IsMultiChoice(QuestionType qt)
        {
            return qt != QuestionType.Interview;
        }
    }
}
