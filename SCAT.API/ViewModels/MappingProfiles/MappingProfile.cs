using AutoMapper;

using SCAT.API.Repositories;
using SCAT.API.Services;
using SCAT.API.ViewModels.Activity;
using SCAT.API.ViewModels.Interview;
using SCAT.API.ViewModels.Isf;
using SCAT.API.ViewModels.LessonLearned;
using SCAT.API.ViewModels.Observations;
using SCAT.API.ViewModels.Recommendation;
using SCAT.API.ViewModels.Survey;
using SCAT.API.ViewModels.Themes;
using SCAT.API.ViewModels.Training;
using SCAT.API.ViewModels.Utility;
using SCAT.Domain;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;

namespace SCAT.API.ViewModels.MappingProfiles
{
    public class MappingProfile : Profile
    {
        public static readonly string QuestionDescriminator = "Question";
        public static readonly string TextBlockDescriminator = "TextBlock";
        public static string EnumToString(QuestionType questionType)
        {
            switch (questionType)
            {
                case QuestionType.Demographic:
                    return "Demographic";
                case QuestionType.Demographic_Dept:
                    return "Demographic Department";
                case QuestionType.Demographic_Site:
                    return "Demographic Site";
                case QuestionType.Demographic_Level:
                    return "Demographic Level";
                case QuestionType.Demographic_Tenure:
                    return "Demographic Tenure";
                case QuestionType.Demographic_EmployeeType:
                    return "Demographic Employment";
                case QuestionType.CulturalPattern:
                    return "Cultural Pattern";
                case QuestionType.SafetyCulture:
                    return "Safety Culture";
                case QuestionType.Other:
                    return "Other";
                case QuestionType.Interview:
                    return "Interview";
                default:
                    break;
            }
            ScatException.Throw(string.Format($"Invalid question type {questionType}"),
                ScatException.ErrorCode.BadRequest);
            return string.Empty; 
        }

        public static QuestionType QuestionTypeStringToEnum(string typeName)
        {
            switch (typeName)
            {
                case "Demographic":
                    return QuestionType.Demographic;
                case "Demographic Department":
                    return QuestionType.Demographic_Dept;
                case "Demographic Site":
                    return QuestionType.Demographic_Site;
                case "Demographic Level":
                    return QuestionType.Demographic_Level;
                case "Demographic Tenure":
                    return QuestionType.Demographic_Tenure;
                case "Demographic Employment":
                    return QuestionType.Demographic_EmployeeType;
                case "Cultural Pattern":
                    return QuestionType.CulturalPattern;
                case "Safety Culture":
                    return QuestionType.SafetyCulture;
                case "Other":
                    return QuestionType.Other;
                case "Interview":
                    return QuestionType.Interview;
                default:
                    break;
            }
            ScatException.Throw("Unrecognized question type name " + typeName, 
                ScatException.ErrorCode.BadRequest);
            return 0;
        }

        public static string EnumToString(TrainingRole trainingRole)
        {
            switch (trainingRole)
            {
                case TrainingRole.TeamLead:
                    return "Team Lead";
                case TrainingRole.InterviewTeamMember:
                    return "Interview Team Member";
                case TrainingRole.HostPeer:
                    return "Host Peer";
                case TrainingRole.SiteCoordinator:
                    return "Site Coordinator";
                case TrainingRole.ExecutiveSponsor:
                    return "Executive Sponsor";
                case TrainingRole.FleetLead:
                    return "Fleet Lead";
                case TrainingRole.AdminSupport:
                    return "Admin Support";
                default:
                    break;
            }
            ScatException.Throw(string.Format($"Invalid training role {trainingRole}"),
                ScatException.ErrorCode.BadRequest);
            return string.Empty; 
        }

        public static TrainingRole TrainingRoleStringToEnum(string roleName)
        {
            switch (roleName)
            {
                case "Team Lead":
                    return TrainingRole.TeamLead;
                case "Interview Team Member":
                    return TrainingRole.InterviewTeamMember;
                case "Host Peer":
                    return TrainingRole.HostPeer;
                case "Site Coordinator":
                    return TrainingRole.SiteCoordinator;
                case "Executive Sponsor":
                    return TrainingRole.ExecutiveSponsor;
                case "Fleet Lead":
                    return TrainingRole.FleetLead;
                case "Admin Support":
                    return TrainingRole.AdminSupport;
                default:
                    break;
            }
            ScatException.Throw("Unrecognized training role name " + roleName,
                ScatException.ErrorCode.BadRequest);
            return 0;
        }

        public static string EnumToString(ActivityConstants.ThreePointScale? tps)
        {
            if (tps == null)
            {
                return string.Empty;
            }
            return tps switch
            {
                ActivityConstants.ThreePointScale.Negative => ActivityConstants.NegativeLabel,
                ActivityConstants.ThreePointScale.Neutral => ActivityConstants.NeutralLabel,
                ActivityConstants.ThreePointScale.Positive => ActivityConstants.PositiveLabel,
                _ => string.Empty
            };
        }

        public static ActivityConstants.ThreePointScale? ThreePointScaleTextToEnum(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }
            if (text == ActivityConstants.NegativeLabel)
            {
                return ActivityConstants.ThreePointScale.Negative;
            }
            if (text == ActivityConstants.NeutralLabel)
            {
                return ActivityConstants.ThreePointScale.Neutral;
            }
            if (text == ActivityConstants.PositiveLabel)
            {
                return ActivityConstants.ThreePointScale.Positive;
            }
            ScatException.Throw("Unrecognized rating text " + text, 
                ScatException.ErrorCode.BadRequest);
            return null; 
        }

        public static string EnumToString(RecommendationFinding? finding)
        {
            if (finding == null)
            {
                return string.Empty;
            }
            return finding switch
            {
                RecommendationFinding.Strength => ActivityConstants.RecommendationFindingStrength,
                RecommendationFinding.Weakness => ActivityConstants.RecommendationFindingWeakness,
                RecommendationFinding.NegativeObservation => ActivityConstants.RecommendationFindingNegativeObservation,
                RecommendationFinding.PositiveObservation => ActivityConstants.RecommendationFindingPositiveObservation,
                RecommendationFinding.GeneralObservation => ActivityConstants.RecommendationFindingGeneralObservation,
                _ => string.Empty
            };
        }

        public static RecommendationFinding? RecommendationFindingToEnum(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }
            if (text == ActivityConstants.RecommendationFindingStrength)
            {
                return RecommendationFinding.Strength; 
            }
            if (text == ActivityConstants.RecommendationFindingWeakness)
            {
                return RecommendationFinding.Weakness;
            }
            if (text == ActivityConstants.RecommendationFindingNegativeObservation)
            {
                return RecommendationFinding.NegativeObservation;
            }
            if (text == ActivityConstants.RecommendationFindingPositiveObservation)
            {
                return RecommendationFinding.PositiveObservation;
            }
            if (text == ActivityConstants.RecommendationFindingGeneralObservation)
            {
                return RecommendationFinding.GeneralObservation;
            }
            ScatException.Throw("Unrecognized recommendation finding text " + text,
                ScatException.ErrorCode.BadRequest);
            return null;
        }

        public MappingProfile()
        {
            // CreateMap < SRC Type, Dest Type >

            CreateMap<string, string>().ConvertUsing<NullStringConverter>();

            CreateMap<SCAT.Domain.Isf, IsfRspVm>();
            CreateMap<IsfLevel1, IsfLevel1RspVm>();
            CreateMap<IsfLevel2, IsfLevel2RspVm>();

            CreateMap<IsfAddReqVm, SCAT.Domain.Isf>();
            CreateMap<IsfAddLevel1ReqVm, IsfLevel1>();
            CreateMap<IsfAddLevel2ReqVm, IsfLevel2>();

            CreateMap<SCAT.Domain.Utility, UtilityListingRspVm>()
                .ForMember(dest => dest.UtilityId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.ShortName, opt => opt.MapFrom(src => src.ShortName))
                .ForMember(dest => dest.LongName, opt => opt.MapFrom(src => src.LongName))
                .ForMember(dest => dest.PreferredIsfId, opt => opt.MapFrom(src => IsfId(src.Isf)))
                .ForMember(dest => dest.PreferredIsfName, opt => opt.MapFrom(src => IsfName(src.Isf)));

            CreateMap<UserAccount, UserAccountVm>()
                .ForMember(dest => dest.UtilityShortName, opt => opt.MapFrom(src => src.OwnerUtility.ShortName))
                .ForMember(dest => dest.UtilityLongName, opt => opt.MapFrom(src => src.OwnerUtility.LongName));

            CreateMap<UserAccount, UserAccountShortVm>()
                .ForMember(dest => dest.UtilityShortName, opt => opt.MapFrom(src => src.OwnerUtility.ShortName))
                .ForMember(dest => dest.UtilityLongName, opt => opt.MapFrom(src => src.OwnerUtility.LongName));

            CreateMap<MultiChoiceSelection, MultiChoiceSelectionVm>()
                .ForMember(dest => dest.Debug_ChoicePosition, opt => opt.MapFrom(src => src.ChoicePosition));

            CreateMap<QuestionPool, QuestionPoolRspVm>()
                .ForMember(dest => dest.QuestionPoolId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.AuthorId, opt => opt.MapFrom(src => src.Author.Id))
                .ForMember(dest => dest.AuthorFirstName, opt => opt.MapFrom(src => src.Author.FirstName))
                .ForMember(dest => dest.AuthorLastName, opt => opt.MapFrom(src => src.Author.LastName))
                .ForMember(dest => dest.AuthorEmail, opt => opt.MapFrom(src => src.Author.Email))
                .ForMember(dest => dest.OwnerUtilityShortName, opt => opt.MapFrom(src => src.OwnerUtility.ShortName))
                .ForMember(dest => dest.OwnerUtilityLongName, opt => opt.MapFrom(src => src.OwnerUtility.LongName))
                .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src => EnumToString(src.Category)))
                .ForMember(dest => dest.IsfId, opt => opt.MapFrom(src => IsfId(src.Isf)))
                .ForMember(dest => dest.IsfName, opt => opt.MapFrom(src => IsfName(src.Isf)))
                .ForMember(dest => dest.IsfLevel1Id, opt => opt.MapFrom(src => IsfLevelId(src.IsfLevel1)))
                .ForMember(dest => dest.IsfLevel1ShortName, opt => opt.MapFrom(src => IsfLevel1ShortName(src.IsfLevel1)))
                .ForMember(dest => dest.IsfLevel1LongName, opt => opt.MapFrom(src => IsfLevel1LongName(src.IsfLevel1)))
                .ForMember(dest => dest.IsfLevel2Id, opt => opt.MapFrom(src => IsfLevelId(src.IsfLevel2)))
                .ForMember(dest => dest.IsfLevel2ShortName, opt => opt.MapFrom(src => IsfLevel2ShortName(src.IsfLevel2)))
                .ForMember(dest => dest.IsfLevel2LongName, opt => opt.MapFrom(src => IsfLevel2LongName(src.IsfLevel2)))
                .ForMember(dest => dest.HelpText, opt => opt.MapFrom(src => src.HelpText))
                .ForMember(dest => dest.HelpText, opt => opt.NullSubstitute(string.Empty));

            CreateMap<StandardAnswers, MultiChoiceSelectionVm>()
                .ForMember(dest => dest.ChoiceText, opt => opt.MapFrom(src => src.Text))
                .ForMember(dest => dest.ChoiceValue, opt => opt.MapFrom(src => src.Value))
                .ForMember(dest => dest.Debug_ChoicePosition, opt => opt.MapFrom(src => src.Position));

            CreateMap<SCAT.Domain.Survey, SurveyComposeOut>()
                .ForMember(dest => dest.ActivityId, opt => opt.MapFrom(src => src.OwnerAssessment.Id))
                .ForMember(dest => dest.SurveyId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.SurveyElements, opt => opt.MapFrom(src => src.SurveyElement));

            CreateMap<SCAT.Domain.Survey, SurveyTitleOut>()
                .ForMember(dest => dest.SurveyId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Title, opt => opt.MapFrom(src => src.Title));

            CreateMap<SurveyElement, SurveyComposeOut.SurveyComposeElementOut>()
                .ForMember(dest => dest.SurveyElementId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.ElementType, opt => opt.MapFrom(src => Enum.GetName(typeof(SurveyElementType), src.ElementType)))
                .ForMember(dest => dest.Debug_PositionInSurvey, opt => opt.MapFrom(src => src.PositionInSurvey))
                .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src => GetCategoryName(src)))
                .ForMember(dest => dest.QuestionPoolId, opt => opt.Condition(src => src.ElementType == SurveyElementType.Question))
                .ForMember(dest => dest.QuestionPoolId, opt => opt.MapFrom(src => src.QuestionPool.Id))
                .ForMember(dest => dest.QuestionText, opt => opt.Condition(src => src.ElementType == SurveyElementType.Question))
                .ForMember(dest => dest.QuestionText, opt => opt.MapFrom(src => src.QuestionPool.QuestionText))
                .ForMember(dest => dest.HelpText, opt => opt.Condition(src => src.ElementType == SurveyElementType.Question))
                .ForMember(dest => dest.HelpText, opt => opt.MapFrom(src => src.QuestionPool.HelpText))
                .ForMember(dest => dest.HelpText, opt => opt.NullSubstitute(string.Empty))
                .ForMember(dest => dest.MultiChoiceAnswers, opt => opt.Condition(src => src.ElementType == SurveyElementType.Question))
                .ForMember(dest => dest.MultiChoiceAnswers, opt => opt.MapFrom(src => src.QuestionPool.MultiChoiceAnswers))
                .ForMember(dest => dest.Mandatory, opt => opt.Condition(src => src.ElementType == SurveyElementType.Question))
                .ForMember(dest => dest.Mandatory, opt => opt.MapFrom(src => src.Mandatory))
                .ForMember(dest => dest.IsfId, opt => opt.Condition(src => src.ElementType == SurveyElementType.Question))
                .ForMember(dest => dest.IsfId, opt => opt.MapFrom(src => IsfId(src.Isf)))
                .ForMember(dest => dest.IsfName, opt => opt.Condition(src => src.ElementType == SurveyElementType.Question))
                .ForMember(dest => dest.IsfName, opt => opt.MapFrom(src => src.Isf.Name))
                .ForMember(dest => dest.IsfLevel1Id, opt => opt.Condition(src => src.ElementType == SurveyElementType.Question))
                .ForMember(dest => dest.IsfLevel1Id, opt => opt.MapFrom(src => IsfLevelId(src.IsfLevel1)))
                .ForMember(dest => dest.IsfLevel1ShortName, opt => opt.Condition(src => src.ElementType == SurveyElementType.Question))
                .ForMember(dest => dest.IsfLevel1ShortName, opt => opt.MapFrom(src => src.IsfLevel1.ShortName))
                .ForMember(dest => dest.IsfLevel1LongName, opt => opt.Condition(src => src.ElementType == SurveyElementType.Question))
                .ForMember(dest => dest.IsfLevel1LongName, opt => opt.MapFrom(src => src.IsfLevel1.LongName))
                .ForMember(dest => dest.IsfLevel2Id, opt => opt.Condition(src => src.ElementType == SurveyElementType.Question))
                .ForMember(dest => dest.IsfLevel2Id, opt => opt.MapFrom(src => IsfLevelId(src.IsfLevel2)))
                .ForMember(dest => dest.IsfLevel2ShortName, opt => opt.Condition(src => src.ElementType == SurveyElementType.Question))
                .ForMember(dest => dest.IsfLevel2ShortName, opt => opt.MapFrom(src => src.IsfLevel2.ShortName))
                .ForMember(dest => dest.IsfLevel2LongName, opt => opt.Condition(src => src.ElementType == SurveyElementType.Question))
                .ForMember(dest => dest.IsfLevel2LongName, opt => opt.MapFrom(src => src.IsfLevel2.LongName))
                .ForMember(dest => dest.TextBlock, opt => opt.Condition(src => src.ElementType == SurveyElementType.TextBlock))
                .ForMember(dest => dest.TextBlock, opt => opt.MapFrom(src => src.TextBlock));

            CreateMap<SCAT.Domain.Survey, SurveyRespondentRequestOut>()
                .ForMember(dest => dest.SurveyElements, opt => opt.MapFrom(src => src.SurveyElement));

            CreateMap<SurveyElement, SurveyRespondentRequestElementsOut>()
                .ForMember(dest => dest.SurveyElementId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.ElementType, opt => opt.MapFrom(src => Enum.GetName(typeof(SurveyElementType), src.ElementType)))
                .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src => GetCategoryName(src)))
                .ForMember(dest => dest.QuestionText, opt => opt.Condition(src => src.ElementType == SurveyElementType.Question))
                .ForMember(dest => dest.QuestionText, opt => opt.MapFrom(src => src.QuestionPool.QuestionText))
                .ForMember(dest => dest.HelpText, opt => opt.Condition(src => src.ElementType == SurveyElementType.Question))
                .ForMember(dest => dest.HelpText, opt => opt.MapFrom(src => src.QuestionPool.HelpText))
                .ForMember(dest => dest.MultiChoiceAnswers, opt => opt.Condition(src => src.ElementType == SurveyElementType.Question))
                .ForMember(dest => dest.MultiChoiceAnswers, opt => opt.MapFrom(src => src.QuestionPool.MultiChoiceAnswers))
                .ForMember(dest => dest.Mandatory, opt => opt.Condition(src => src.ElementType == SurveyElementType.Question))
                .ForMember(dest => dest.Mandatory, opt => opt.MapFrom(src => src.Mandatory))
                .ForMember(dest => dest.TextBlock, opt => opt.Condition(src => src.ElementType == SurveyElementType.TextBlock))
                .ForMember(dest => dest.TextBlock, opt => opt.MapFrom(src => src.TextBlock));

            CreateMap<SurveyResponseIn, SurveyResponse>()
                .ForPath(dest => dest.Comment.Text, opt => opt.MapFrom(src => SurveyCommentClean(src.SurveyComment)));
            CreateMap<SurveyResponseQuestionIn, SurveyResponseElement>()
                .ForPath(dest => dest.Comment.Text, opt => opt.MapFrom(src => SurveyCommentClean(src.ResponseComment)));

            CreateMap<SCAT.Domain.Interview, InterviewTitleOut>()
                .ForMember(dest => dest.ActivityId, opt => opt.MapFrom(src => src.OwnerAssessment.Id))
                .ForMember(dest => dest.InterviewId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Title, opt => opt.MapFrom(src => src.Title));

            CreateMap<InterviewTitleOut, InterviewTitleOut>()
                .ForMember(dest => dest.ActivityId, opt => opt.MapFrom(src => src.ActivityId))
                .ForMember(dest => dest.InterviewId, opt => opt.MapFrom(src => src.InterviewId))
                .ForMember(dest => dest.Title, opt => opt.MapFrom(src => src.Title));

            CreateMap<SCAT.Domain.Interview, InterviewComposeOut>()
                .ForMember(dest => dest.ActivityId, opt => opt.MapFrom(src => src.OwnerAssessment.Id))
                .ForMember(dest => dest.InterviewId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Site, opt => opt.MapFrom(src => string.Empty)) // Blanks are for front-end convenience
                .ForMember(dest => dest.Dept, opt => opt.MapFrom(src => string.Empty))
                .ForMember(dest => dest.Level, opt => opt.MapFrom(src => string.Empty))
                .ForMember(dest => dest.EmployeeType, opt => opt.MapFrom(src => string.Empty))
                .ForMember(dest => dest.InterviewElements, opt => opt.MapFrom(src => src.InterviewElement));

            CreateMap<InterviewElement, InterviewComposeOut.InterviewElementOut>()
                .ForMember(dest => dest.InterviewElementId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src => EnumToString(src.QuestionPool.Category)))
                .ForMember(dest => dest.QuestionPoolId, opt => opt.MapFrom(src => src.QuestionPool.Id))
                .ForMember(dest => dest.QuestionText, opt => opt.MapFrom(src => src.QuestionPool.QuestionText))
                .ForMember(dest => dest.HelpText, opt => opt.MapFrom(src => src.QuestionPool.HelpText))
                .ForMember(dest => dest.MultiChoiceAnswers, opt => opt.MapFrom(src => src.QuestionPool.MultiChoiceAnswers))
                .ForMember(dest => dest.IsfId, opt => opt.MapFrom(src => IsfId(src.Isf)))
                .ForMember(dest => dest.IsfName, opt => opt.MapFrom(src => IsfName(src.Isf)))
                .ForMember(dest => dest.IsfLevel1Id, opt => opt.MapFrom(src => IsfLevelId(src.IsfLevel1)))
                .ForMember(dest => dest.IsfLevel1ShortName, opt => opt.MapFrom(src => IsfLevel1ShortName(src.IsfLevel1)))
                .ForMember(dest => dest.IsfLevel1LongName, opt => opt.MapFrom(src => IsfLevel1LongName(src.IsfLevel1)))
                .ForMember(dest => dest.IsfLevel2Id, opt => opt.MapFrom(src => IsfLevelId(src.IsfLevel2)))
                .ForMember(dest => dest.IsfLevel2ShortName, opt => opt.MapFrom(src => IsfLevel2ShortName(src.IsfLevel2)))
                .ForMember(dest => dest.IsfLevel2LongName, opt => opt.MapFrom(src => IsfLevel2LongName(src.IsfLevel2)));

            CreateMap<InterviewElement, InterviewResponseOut.QuestionsAndAnswer>()
                .ForMember(dest => dest.InterviewElementId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src => EnumToString(src.QuestionPool.Category)))
                .ForMember(dest => dest.QuestionText, opt => opt.MapFrom(src => src.QuestionPool.QuestionText))
                .ForMember(dest => dest.HelpText, opt => opt.MapFrom(src => src.QuestionPool.HelpText))
                // ✅ ADD ISF MAPPINGS
                .ForMember(dest => dest.IsfId, opt => opt.MapFrom(src => IsfId(src.Isf)))
                .ForMember(dest => dest.IsfName, opt => opt.MapFrom(src => IsfName(src.Isf)))
                .ForMember(dest => dest.IsfLevel1Id, opt => opt.MapFrom(src => IsfLevelId(src.IsfLevel1)))
                .ForMember(dest => dest.IsfLevel1ShortName, opt => opt.MapFrom(src => IsfLevel1ShortName(src.IsfLevel1)))
                .ForMember(dest => dest.IsfLevel1LongName, opt => opt.MapFrom(src => IsfLevel1LongName(src.IsfLevel1)))
                .ForMember(dest => dest.IsfLevel2Id, opt => opt.MapFrom(src => IsfLevelId(src.IsfLevel2)))
                .ForMember(dest => dest.IsfLevel2ShortName, opt => opt.MapFrom(src => IsfLevel2ShortName(src.IsfLevel2)))
                .ForMember(dest => dest.IsfLevel2LongName, opt => opt.MapFrom(src => IsfLevel2LongName(src.IsfLevel2)));

            CreateMap<InterviewResponse, InterviewResponseOut>()
                .ForMember(dest => dest.InterviewResponseId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.InterviewId, opt => opt.MapFrom(src => src.InterviewId))
                .ForMember(dest => dest.ActivityId, opt => opt.MapFrom(src => src.Interview.OwnerAssessment.Id))
                .ForMember(dest => dest.Title, opt => opt.MapFrom(src => src.Interview.Title))
                .ForMember(dest => dest.Date, opt => opt.MapFrom(src => src.Date))
                .ForMember(dest => dest.TeamCode, opt => opt.MapFrom(src => src.TeamCode))
                .ForMember(dest => dest.Department, opt => opt.MapFrom(src => src.Department))
                .ForMember(dest => dest.Level, opt => opt.MapFrom(src => src.Level))
                .ForMember(dest => dest.Site, opt => opt.MapFrom(src => src.Site))
                .ForMember(dest => dest.EmployeeType, opt => opt.MapFrom(src => src.EmployeeType))
                .ForMember(dest => dest.GroupName, opt => opt.MapFrom(src => src.GroupName))
                .ForMember(dest => dest.TeamMembers, opt => opt.MapFrom(src => 
                    GatherInterviewTeamMembers(src.Interview.OwnerAssessment.TeamLeaders, src.Interview.OwnerAssessment.AssessmentTeam)))
                .ForMember(dest => dest.Interviewers, opt => opt.MapFrom(src => GatherInterviewers(src.Interviewers)))
                .ForMember(dest => dest.ThreePointRatingText, opt => opt.MapFrom(src => GatherThreePointRatingText(src.Interview)))
                .ForMember(dest => dest.QuestionsAndAnswers, opt => opt.MapFrom(src => MergeInterviewQandA(src.Interview.InterviewElement, src.InterviewAnswers)));

            CreateMap<SCAT.Domain.Interview, InterviewResponseOut>()
                .ForMember(dest => dest.InterviewResponseId, opt => opt.MapFrom(src => 0))
                .ForMember(dest => dest.InterviewId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.ActivityId, opt => opt.MapFrom(src => src.OwnerAssessment.Id))
                .ForMember(dest => dest.Title, opt => opt.MapFrom(src => src.Title))
                .ForMember(dest => dest.Date, opt => opt.MapFrom(src => Tools.ScatTime()))
                .ForMember(dest => dest.TeamCode, opt => opt.MapFrom(src => string.Empty))
                .ForMember(dest => dest.Department, opt => opt.MapFrom(src => string.Empty))
                .ForMember(dest => dest.Level, opt => opt.MapFrom(src => string.Empty))
                .ForMember(dest => dest.Site, opt => opt.MapFrom(src => string.Empty))
                .ForMember(dest => dest.EmployeeType, opt => opt.MapFrom(src => string.Empty))
                .ForMember(dest => dest.GroupName, opt => opt.MapFrom(src => string.Empty))
                .ForMember(dest => dest.TeamMembers, opt => opt.MapFrom(src =>
                    GatherInterviewTeamMembers(src.OwnerAssessment.TeamLeaders, src.OwnerAssessment.AssessmentTeam)))
                .ForMember(dest => dest.Interviewers, opt => opt.MapFrom(src => new List<string>()))
                .ForMember(dest => dest.ThreePointRatingText, opt => opt.MapFrom(src => GatherThreePointRatingText(src)))
                .ForMember(dest => dest.QuestionsAndAnswers, opt => opt.MapFrom(src => BlankInterviewQandA(src.InterviewElement)));

            CreateMap<ApplyThemesIn.ApplyThemeItemIn, ThemeTagMany>();

            CreateMap<SCAT.Domain.LessonLearned, LLSaveOut>()
                .ForMember(dest => dest.ActivityId, opt => opt.MapFrom(src => src.OwnerAssessmentId))
                .ForMember(dest => dest.LessonLearnedId, opt => opt.MapFrom(src => src.Id));

            CreateMap<SCAT.Domain.LessonLearned, LLRetrieveOut>()
                .ForMember(dest => dest.ActivityId, opt => opt.MapFrom(src => src.OwnerAssessmentId))
                .ForMember(dest => dest.LessonLearnedId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Tag, opt => opt.MapFrom(src => src.Tag.Tag))
                .ForMember(dest => dest.ActivityLocked, opt => opt.MapFrom(src => false));

            CreateMap<Assessment, ActivityTitleOut>()
                .ForMember(dest => dest.ActivityId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Title, opt => opt.MapFrom(src => src.Title));

            CreateMap<SCAT.Domain.Recommendation, RecommendationCreateOut>()
                .ForMember(dest => dest.ActivityId, opt => opt.MapFrom(src => src.OwnerAssessmentId))
                .ForMember(dest => dest.RecommendationId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Title, opt => opt.MapFrom(src => src.Title));

            CreateMap<Observation, ObservationSaveOut>()
                .ForMember(dest => dest.ActivityId, opt => opt.MapFrom(src => src.OwnerAssessmentId))
                .ForMember(dest => dest.ObservationId, opt => opt.MapFrom(src => src.Id));

            CreateMap<TrainingSession, TrainingSessionOutVm>()
                .ForMember(dest => dest.FirstName, opt => opt.MapFrom(src => src.Trainee.FirstName))
                .ForMember(dest => dest.LastName, opt => opt.MapFrom(src => src.Trainee.LastName))
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Trainee.Email))
                .ForMember(dest => dest.Role, opt => opt.MapFrom(src => EnumToString(src.Role)));
        }

        public static string SurveyCommentClean(string text)
        {
            return Regex.Replace(text.Replace('\n', ' ').Replace('\r', ' ').Trim(), @"\s+", " ");
        }

        public static string InputTextClean(string text)
        {
            if (text == null) return null;
            return text.Trim();
        }

        private static List<string> GatherThreePointRatingText(SCAT.Domain.Interview src)
        {
            List<string> result = new();
            if (src == null || src.OwnerAssessment == null)
            {
                result.Add(ActivityConstants.NegativeLabel);
                result.Add(ActivityConstants.NeutralLabel);
                result.Add(ActivityConstants.PositiveLabel);
            }
            else
            {
                result.Add(PreferredOrBackup(src.OwnerAssessment.RatingNegativeLabel, ActivityConstants.NegativeLabel));
                result.Add(PreferredOrBackup(src.OwnerAssessment.RatingNeutralLabel, ActivityConstants.NeutralLabel));
                result.Add(PreferredOrBackup(src.OwnerAssessment.RatingPositiveLabel, ActivityConstants.PositiveLabel));
            }
            return result;
        }
        private static string PreferredOrBackup(string preferred, string backup)
        {
            if (!string.IsNullOrEmpty(preferred)) return preferred;
            return backup;
        }

        private static List<string> GatherInterviewTeamMembers(List<AssessmentTeamLeader> atl, List<AssessmentTeamMember> atm)
        {
            List<string> result = new();
            if (atl != null) result.InsertRange(0, atl.Select(x => x.Member.Email));
            if (atm != null) result.InsertRange(result.Count, atm.Select(x => x.Member.Email));
            return result;
        }

        private static List<string> GatherInterviewers(List<InterviewResponseTeamMember> src)
        {
            if (src == null) return null;
            return src.Select(x => x.Member.Email).ToList();
        }

        private static List<InterviewResponseOut.QuestionsAndAnswer> MergeInterviewQandA(
            List<SCAT.Domain.InterviewElement> questions, 
            List<SCAT.Domain.InterviewResponseElement> answers)
        {
            var result =  questions.Join(answers, q => q.Id, a => a.InterviewElementId, 
                (q, a) => new InterviewResponseOut.QuestionsAndAnswer()
                    {
                        InterviewElementId = q.Id,
                        CategoryName = EnumToString(q.QuestionPool.Category),
                        QuestionText = q.QuestionPool.QuestionText,
                        HelpText = q.QuestionPool.HelpText,
                        
                        AnswerText = a.Answer.Text,
                        Rating = EnumToString(a.Rating),
                        ThemeTags = CollectThemeTags(a.Answer.ThemesLink),
                    // ✅ ADD ISF MAPPINGS
                    IsfId = IsfId(q.Isf),
                    IsfName = IsfName(q.Isf),
                    IsfLevel1Id = IsfLevelId(q.IsfLevel1),
                    IsfLevel1ShortName = IsfLevel1ShortName(q.IsfLevel1),
                    IsfLevel1LongName = IsfLevel1LongName(q.IsfLevel1),
                    IsfLevel2Id = IsfLevelId(q.IsfLevel2),
                    IsfLevel2ShortName = IsfLevel2ShortName(q.IsfLevel2),
                    IsfLevel2LongName = IsfLevel2LongName(q.IsfLevel2)
                }
                );
            return result.ToList();
        }

        private static List<InterviewResponseOut.QuestionsAndAnswer> BlankInterviewQandA(List<SCAT.Domain.InterviewElement> questions)
        {
            List<InterviewResponseOut.QuestionsAndAnswer> result = new();

            foreach(var q in questions)
            {
                InterviewResponseOut.QuestionsAndAnswer qa = new()
                {
                    InterviewElementId = q.Id,
                    CategoryName = EnumToString(q.QuestionPool.Category),
                    QuestionText = q.QuestionPool.QuestionText,
                    HelpText = q.QuestionPool.HelpText,

                    AnswerText = string.Empty,
                    Rating = string.Empty,
                    ThemeTags = new List<string>(),
                    // ✅ ADD ISF MAPPINGS                    
                    IsfId = IsfId(q.Isf),
                    IsfName = IsfName(q.Isf),
                    IsfLevel1Id = IsfLevelId(q.IsfLevel1),
                    IsfLevel1ShortName = IsfLevel1ShortName(q.IsfLevel1),
                    IsfLevel1LongName = IsfLevel1LongName(q.IsfLevel1),
                    IsfLevel2Id = IsfLevelId(q.IsfLevel2),
                    IsfLevel2ShortName = IsfLevel2ShortName(q.IsfLevel2),
                    IsfLevel2LongName = IsfLevel2LongName(q.IsfLevel2)
                };
                result.Add(qa);
            }
            return result;
        }

        private static List<string> CollectThemeTags(List<ThemeTaggableLink> src)
        {
            List<string> result = new();
            foreach(var item in src)
            {
                if (item.Theme != null && !string.IsNullOrEmpty(item.Theme.Text))
                {
                    result.Add(item.Theme.Text);
                }
            }
            return result;
        }

        private static string GetCategoryName(SurveyElement surveyElement)
        {
            if (surveyElement.ElementType == SurveyElementType.TextBlock)
            {
                if (surveyElement.TextBlockCategory != null)
                {
                    return EnumToString(surveyElement.TextBlockCategory.GetValueOrDefault());
                }
            }
            else if (surveyElement.ElementType == SurveyElementType.Question)
            {
                return EnumToString(surveyElement.QuestionPool.Category);
            }
            return null;
        }

        public static int IsfId(SCAT.Domain.Isf isf)
        {
            if (isf == null) return 0;
            return isf.Id;
        }
        public static int IsfLevelId(SCAT.Domain.IsfLevel1 level)
        {
            if (level == null) return 0;
            return level.Id;
        }

        public static int IsfLevelId(SCAT.Domain.IsfLevel2 level)
        {
            if (level == null) return 0;
            return level.Id;
        }

        public static string IsfName(SCAT.Domain.Isf isf)
        {
            if (isf == null || isf.Name == null) return string.Empty;
            return isf.Name;
        }
        public static string IsfLevel1ShortName(SCAT.Domain.IsfLevel1 level)
        {
            if (level == null || level.ShortName == null) return string.Empty;
            return level.ShortName;
        }
        public static string IsfLevel1LongName(SCAT.Domain.IsfLevel1 level)
        {
            if (level == null || level.LongName == null) return string.Empty;
            return level.LongName;
        }

        public static string IsfLevel2ShortName(SCAT.Domain.IsfLevel2 level)
        {
            if (level == null || level.ShortName == null) return string.Empty;
            return level.ShortName;
        }
        public static string IsfLevel2LongName(SCAT.Domain.IsfLevel2 level)
        {
            if (level == null || level.LongName == null) return string.Empty;
            return level.LongName;
        }

        public class NullStringConverter : ITypeConverter<string, string>
        {
            public string Convert(string source, string destination, ResolutionContext context)
            {
                return source ?? string.Empty;
            }
        }

        public static void MapCommentFieldRequired(List<SurveyElement> src, List<SurveyComposeOut.SurveyComposeElementOut> dest)
        {
            Debug.Assert(src.Count == dest.Count);

            for (int elementIx = 0; elementIx < src.Count; ++elementIx)
            {
                if (src[elementIx].ElementType == SurveyElementType.Question)
                {
                    Debug.Assert(dest[elementIx].ElementType == MappingProfile.QuestionDescriminator); 
                    int mask = 1;
                    foreach (var choice in dest[elementIx].MultiChoiceAnswers)
                    {
                        choice.CommentFieldRequired = ((src[elementIx].CommentPromptFlags & mask) != 0);
                        mask <<= 1;
                    }
                }
            }
        }

        public static void MapCommentFieldRequired(List<SurveyElement> src, List<SurveyRespondentRequestElementsOut> dest)
        {
            Debug.Assert(src.Count == dest.Count);

            for (int elementIx = 0; elementIx < src.Count; ++elementIx)
            {
                if (src[elementIx].ElementType == SurveyElementType.Question)
                {
                    Debug.Assert(dest[elementIx].ElementType == MappingProfile.QuestionDescriminator);
                    int mask = 1;
                    foreach (var choice in dest[elementIx].MultiChoiceAnswers)
                    {
                        choice.CommentFieldRequired = ((src[elementIx].CommentPromptFlags & mask) != 0);
                        mask <<= 1;
                    }
                }
            }
        }

        private static void AddDemographicChoices(SCAT.Domain.Interview src, 
            List<string> dept, List<string> level, List<string> site, List<string> emplType)
        {
            int found = 0;
            foreach (var element in src.InterviewElement)
            {
                switch (element.QuestionPool.Category)
                {
                    case Domain.QuestionType.Demographic_Dept:
                        found |= (1 << 0);
                        foreach (var choice in element.QuestionPool.MultiChoiceAnswers)
                        {
                            dept.Add(choice.ChoiceText);
                        }
                        break;
                    case Domain.QuestionType.Demographic_Level:
                        found |= (1 << 1);
                        foreach (var choice in element.QuestionPool.MultiChoiceAnswers)
                        {
                            level.Add(choice.ChoiceText);
                        }
                        break;
                    case Domain.QuestionType.Demographic_Site:
                        found |= (1 << 2);
                        foreach (var choice in element.QuestionPool.MultiChoiceAnswers)
                        {
                            site.Add(choice.ChoiceText);
                        }
                        break;
                    case Domain.QuestionType.Demographic_EmployeeType:
                        found |= (1 << 3);
                        foreach (var choice in element.QuestionPool.MultiChoiceAnswers)
                        {
                            emplType.Add(choice.ChoiceText);
                        }
                        break;
                }
                if (found == 15) break;
            }
        }

        public static void AddDemographicChoices(SCAT.Domain.Interview src, InterviewComposeOut dest)
        {
            dest.DeptChoices = new();
            dest.LevelChoices = new();
            dest.SiteChoices = new();
            dest.EmployeeTypeChoices = new();
            AddDemographicChoices(src, dest.DeptChoices, dest.LevelChoices, dest.SiteChoices, dest.EmployeeTypeChoices);
        }

        public static void AddDemographicChoices(SCAT.Domain.Interview src, InterviewResponseOut dest)
        {
            dest.DeptChoices = new();
            dest.LevelChoices = new();
            dest.SiteChoices = new();
            dest.EmployeeTypeChoices = new();
            AddDemographicChoices(src, dest.DeptChoices, dest.LevelChoices, dest.SiteChoices, dest.EmployeeTypeChoices);
        }
    }
}
