using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.EntityFrameworkCore;

using SCAT.Data;
using SCAT.Domain;

namespace SCAT.API.Services
{
    public interface IActivitySecurityService
    {
        public Task TryReadReportByActivity(string userEmail, bool isUtilityAdmin, int activityId);
        public Task TryReadReportBySurvey(string userEmail, bool isUtilityAdmin, int surveyId);
        
        public Task TryReadSurvey(string userEmail, bool isUtilityAdmin, int surveyId);
        public Task TryWriteSurvey(string userEmail, bool isUtilityAdmin, int surveyId);
        public Task TryWriteSurveyThemeTags(string userEmail, bool isUtilityAdmin, int activityId);

        public Task TryCreateInterview(string userEmail, bool isUtilityAdmin, int activityId, bool isFocusGroup);
        public Task TryCreateInterviewResponse(string userEmail, bool isUtilityAdmin, int interviewId, bool isFocusGroup);
        public Task TryReadInterview(string userEmail, bool isUtilityAdmin, int interviewId, bool isFocusGroup);
        public Task TryReadInterviewResponse(string userEmail, bool isUtilityAdmin, int responseId, bool isFocusGroup);
        public Task TryUpdateInterviewResponse(string userEmail, bool isUtilityAdmin, int responseId, bool isFocusGroup);
        public Task TryWriteInterview(string userEmail, bool isUtilityAdmin, int interviewId, bool isFocusGroup);

        public Task TryCreateRecommendation(string userEmail, bool isUtilityAdmin, int activityId);
        public Task TryReadRecommendation(string userEmail, bool isUtilityAdmin, int recId);
        public Task TryUpdateRecommendation(string userEmail, bool isUtilityAdmin, int recId);


        public Task TryCreateObservation(string userEmail, bool isUtilityAdmin, int activityId);
        public Task TryReadObservation(string userEmail, bool isUtilityAdmin, int activityId);
        public Task TryUpdateObservation(string userEmail, bool isUtilityAdmin, int obsId);

        public Task TryCreateLessons(string userEmail, bool isUtilityAdmin, int activityId);
        public Task TryReadActivityLessons(string userEmail, bool isUtilityAdmin, int activityId);
        public Task TryUpdateLessons(string userEmail, bool isUtilityAdmin, int lessonId);
    }

    public class ActivitySecurityService : IActivitySecurityService
    {
        private readonly ScatDbContext dbContext;

        public ActivitySecurityService(ScatDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task TryReadReportByActivity(string userEmail, bool isUtilityAdmin, int activityId)
        {
            await CheckAccessRightsByActivityId(userEmail, 
                isUtilityAdmin, 
                activityId,
                false,
                atm => atm.ReportRead, 
                "You don't have Report access");
        }

        public async Task TryReadReportBySurvey(string userEmail, bool isUtilityAdmin, int surveyId)
        {
            await CheckAccessRightsBySurveyId(userEmail,
                isUtilityAdmin,
                surveyId,
                atm => atm.ReportRead,
                "You don't have Report access");
        }

        public async Task TryReadSurvey(string userEmail, bool isUtilityAdmin, int surveyId)
        {
            await CheckAccessRightsBySurveyId(userEmail,
                isUtilityAdmin,
                surveyId,
                atm => atm.SurveyCommentRead,
                "You don't have Survey read access");
        }

        public async Task TryWriteSurvey(string userEmail, bool isUtilityAdmin, int surveyId)
        {
            await CheckAccessRightsBySurveyId(userEmail,
                isUtilityAdmin,
                surveyId,
                atm => atm.SurveyCommentWrite,
                "You don't have Survey write access");
        }

        public async Task TryWriteSurveyThemeTags(string userEmail, bool isUtilityAdmin, int activityId)
        {
            await CheckAccessRightsByActivityId(userEmail,
                isUtilityAdmin,
                activityId,
                false,
                atm => atm.SurveyCommentWrite,
                "You don't have Survey write access");
        }

        public async Task TryCreateInterview(string userEmail, bool isUtilityAdmin, int activityId, bool isFocusGroup)
        {
            await CheckAccessRightsByActivityId(userEmail,
                isUtilityAdmin,
                activityId,
                false,
                atm => (isFocusGroup && atm.FocusGroupWrite || !isFocusGroup && atm.InterviewWrite),
                isFocusGroup ? "You don't have Focus Group write access" : "You don't have Interview write access");
        }
        
        public async Task TryCreateInterviewResponse(string userEmail, bool isUtilityAdmin, int interviewId, bool isFocusGroup)
        {
            await CheckAccessRightsByInterviewId(userEmail,
                isUtilityAdmin,
                interviewId,
                atm => (isFocusGroup && atm.FocusGroupWrite || !isFocusGroup && atm.InterviewWrite),
                isFocusGroup ? "You don't have Focus Group write access" : "You don't have Interview write access");
        }

        public async Task TryReadInterview(string userEmail, bool isUtilityAdmin, int interviewId, bool isFocusGroup)
        {
            await CheckAccessRightsByInterviewId(userEmail,
                isUtilityAdmin,
                interviewId,
                atm => (isFocusGroup && atm.FocusGroupRead || !isFocusGroup && atm.InterviewRead),
                isFocusGroup ? "You don't have Focus Group read access" : "You don't have Interview read access");
        }
        
        public async Task TryReadInterviewResponse(string userEmail, bool isUtilityAdmin, int responseId, bool isFocusGroup)
        {
            await CheckAccessRightsByInterviewResponseId(userEmail,
                isUtilityAdmin,
                responseId,
                atm => (isFocusGroup && atm.FocusGroupRead || !isFocusGroup && atm.InterviewRead),
                isFocusGroup ? "You don't have Focus Group read access" : "You don't have Interview read access");
        }

        public async Task TryUpdateInterviewResponse(string userEmail, bool isUtilityAdmin, int responseId, bool isFocusGroup)
        {
            await CheckAccessRightsByInterviewResponseId(userEmail,
                isUtilityAdmin,
                responseId,
                atm => (isFocusGroup && atm.FocusGroupWrite || !isFocusGroup && atm.InterviewWrite),
                isFocusGroup ? "You don't have Focus Group write access" : "You don't have Interview write access");
        }

        public async Task TryWriteInterview(string userEmail, bool isUtilityAdmin, int interviewId, bool isFocusGroup)
        {
            await CheckAccessRightsByInterviewId(userEmail,
                isUtilityAdmin,
                interviewId,
                atm => (isFocusGroup && atm.FocusGroupWrite || !isFocusGroup && atm.InterviewWrite),
                isFocusGroup ? "You don't have Focus Group write access" : "You don't have Interview write access");
        }

        public async Task TryCreateRecommendation(string userEmail, bool isUtilityAdmin, int activityId)
        {
            await CheckAccessRightsByActivityId(userEmail,
                isUtilityAdmin,
                activityId,
                false,
                atm => atm.RecommendationWrite,
                "You don't have Recommendation write access");
        }

        public async Task TryReadRecommendation(string userEmail, bool isUtilityAdmin, int recId)
        {
            await CheckRecommendationAccessRights(userEmail,
                isUtilityAdmin,
                recId,
                atm => atm.RecommendationRead,
                "You don't have Recommendation read access");
        }

        public async Task TryUpdateRecommendation(string userEmail, bool isUtilityAdmin, int recId)
        {
            await CheckRecommendationAccessRights(userEmail,
                isUtilityAdmin,
                recId,
                atm => atm.RecommendationWrite,
                "You don't have Recommendation write access");
        }

        public async Task TryCreateObservation(string userEmail, bool isUtilityAdmin, int activityId)
        {
            await CheckAccessRightsByActivityId(userEmail,
                isUtilityAdmin,
                activityId,
                false,
                atm => atm.ObservationWrite,
                "You don't have Observation write access");
        }

        public async Task TryReadObservation(string userEmail, bool isUtilityAdmin, int activityId)
        {
            await CheckAccessRightsByActivityId(userEmail,
                isUtilityAdmin,
                activityId,
                false,
                atm => atm.ObservationRead,
                "You don't have Observation read access");
        }

        public async Task TryUpdateObservation(string userEmail, bool isUtilityAdmin, int obsId)
        {
            await CheckObservationAccessRights(userEmail,
                isUtilityAdmin,
                obsId,
                atm => atm.ObservationWrite,
                "You don't have Observation write access");
        }

        public async Task TryCreateLessons(string userEmail, bool isUtilityAdmin, int activityId)
        {
            await CheckAccessRightsByActivityId(userEmail,
                isUtilityAdmin,
                activityId,
                false,
                atm => atm.LessonsLearnedWrite,
                "You don't have Lessons Learned write access");
        }

        public async Task TryReadActivityLessons(string userEmail, bool isUtilityAdmin, int activityId)
        {
            await CheckAccessRightsByActivityId(userEmail,
                isUtilityAdmin,
                activityId,
                true,
                atm => atm.LessonsLearnedRead,
                "You don't have Lessons Learned read access");
        }

        public async Task TryUpdateLessons(string userEmail, bool isUtilityAdmin, int lessonId)
        {
            await CheckLessonsAccessRights(userEmail,
                isUtilityAdmin,
                lessonId,
                atm => atm.LessonsLearnedWrite,
                "You don't have Lessons Learned write access");
        }

        private async Task CheckLessonsAccessRights(string userEmail, bool isUtilityAdmin, int lessonId,
            Func<AssessmentTeamMember, bool> accessFlagCheck,
            string exceptionMessage)
        {
            UserAccount userAccount = dbContext.GetUserAccount(userEmail);

            var lesson = await dbContext.LessonLearned
                .Include(rec => rec.OwnerAssessment)
                    .ThenInclude(asmt => asmt.TeamLeaders)
                .Include(rec => rec.OwnerAssessment)
                    .ThenInclude(asmt => asmt.AssessmentTeam)
                .Where(ll =>
                    ll.Id == lessonId && ll.OwnerAssessment.Locked == false
                    && (
                        isUtilityAdmin == true && userAccount.OwnerUtility.Id == ll.OwnerAssessment.Utility
                        ||
                        ll.OwnerAssessment.TeamLeaders.Any(x => x.MemberId == userAccount.Id)
                        ||
                        ll.OwnerAssessment.AssessmentTeam.Any(x => x.MemberId == userAccount.Id)
                    ))
                .FirstOrDefaultAsync();

            if (lesson == null)
            {
                ScatException.Throw("No such Lesson Learned or not accessible.", ScatException.ErrorCode.BadRequest);
            }

            CheckAccessRights(lesson.OwnerAssessment,
                userAccount,
                isUtilityAdmin,
                accessFlagCheck,
                exceptionMessage);
        }

        private async Task CheckObservationAccessRights(string userEmail, bool isUtilityAdmin, int obsId,
            Func<AssessmentTeamMember, bool> accessFlagCheck,
            string exceptionMessage)
        {
            UserAccount userAccount = dbContext.GetUserAccount(userEmail);

            var observation = await dbContext.Observation
                .Include(rec => rec.OwnerAssessment)
                    .ThenInclude(asmt => asmt.TeamLeaders)
                .Include(rec => rec.OwnerAssessment)
                    .ThenInclude(asmt => asmt.AssessmentTeam)
                .Where(obs =>
                    obs.Id == obsId && obs.OwnerAssessment.Locked == false
                    && (
                        isUtilityAdmin == true && userAccount.OwnerUtility.Id == obs.OwnerAssessment.Utility
                        ||
                        obs.OwnerAssessment.TeamLeaders.Any(x => x.MemberId == userAccount.Id)
                        ||
                        obs.OwnerAssessment.AssessmentTeam.Any(x => x.MemberId == userAccount.Id)
                    ))
                .FirstOrDefaultAsync();

            if (observation == null)
            {
                ScatException.Throw("No such Observation or not accessible.", ScatException.ErrorCode.BadRequest);
            }

            CheckAccessRights(observation.OwnerAssessment,
                userAccount,
                isUtilityAdmin,
                accessFlagCheck,
                exceptionMessage);
        }

        private async Task CheckRecommendationAccessRights(string userEmail, bool isUtilityAdmin, int recId,
            Func<AssessmentTeamMember, bool> accessFlagCheck,
            string exceptionMessage)
        {
            UserAccount userAccount = dbContext.GetUserAccount(userEmail);

            var recommendation = await dbContext.Recommendation
                .Include(rec => rec.OwnerAssessment)
                    .ThenInclude(asmt => asmt.TeamLeaders)
                .Include(rec => rec.OwnerAssessment)
                    .ThenInclude(asmt => asmt.AssessmentTeam)
                .Where(rec =>
                    rec.Id == recId && rec.OwnerAssessment.Locked == false
                    && (
                        isUtilityAdmin == true && userAccount.OwnerUtility.Id == rec.OwnerAssessment.Utility
                        ||
                        rec.OwnerAssessment.TeamLeaders.Any(x => x.MemberId == userAccount.Id)
                        ||
                        rec.OwnerAssessment.AssessmentTeam.Any(x => x.MemberId == userAccount.Id)
                    ))
                .FirstOrDefaultAsync();

            if (recommendation == null)
            {
                ScatException.Throw("No such Recommendation or not accessible.", ScatException.ErrorCode.BadRequest);
            }

            CheckAccessRights(recommendation.OwnerAssessment, 
                userAccount, 
                isUtilityAdmin, 
                accessFlagCheck, 
                exceptionMessage);
        }

        private async Task CheckAccessRightsBySurveyId(string userEmail, bool isUtilityAdmin, int surveyId, 
            Func<AssessmentTeamMember, bool> accessFlagCheck,
            string exceptionMessage)
        {
            UserAccount userAccount = dbContext.GetUserAccount(userEmail);

            var survey = await dbContext.Survey
                .Include(s => s.OwnerAssessment)
                    .ThenInclude(asmt => asmt.TeamLeaders)
                .Include(s => s.OwnerAssessment)
                    .ThenInclude(asmt => asmt.AssessmentTeam)
                .Where(s =>
                    s.Id == surveyId && s.OwnerAssessment.Locked == false &&
                     (s.OwnerAssessment.Utility == userAccount.OwnerUtility.Id && isUtilityAdmin == true
                      ||
                      s.OwnerAssessment.TeamLeaders.Any(atl => atl.MemberId == userAccount.Id)
                      ||
                      s.OwnerAssessment.AssessmentTeam.Any(atl => atl.MemberId == userAccount.Id))
                )
                .FirstOrDefaultAsync();

            if (survey == null)
            {
                ScatException.Throw("No such Survey or not accessible.", ScatException.ErrorCode.BadRequest);
            }

            CheckAccessRights(survey.OwnerAssessment, 
                userAccount, 
                isUtilityAdmin, 
                accessFlagCheck, 
                exceptionMessage);
        }

        private async Task CheckAccessRightsByInterviewId(string userEmail, bool isUtilityAdmin, int interviewId,
            Func<AssessmentTeamMember, bool> accessFlagCheck,
            string exceptionMessage)
        {
            UserAccount userAccount = dbContext.GetUserAccount(userEmail);

            var interview = await dbContext.Interview
                .Include(s => s.OwnerAssessment)
                    .ThenInclude(asmt => asmt.TeamLeaders)
                .Include(s => s.OwnerAssessment)
                    .ThenInclude(asmt => asmt.AssessmentTeam)
                .Where(iv =>
                    iv.Id == interviewId && iv.OwnerAssessment.Locked == false &&
                     (iv.OwnerAssessment.Utility == userAccount.OwnerUtility.Id && isUtilityAdmin == true
                      ||
                      iv.OwnerAssessment.TeamLeaders.Any(atl => atl.MemberId == userAccount.Id)
                      ||
                      iv.OwnerAssessment.AssessmentTeam.Any(atl => atl.MemberId == userAccount.Id))
                )
                .FirstOrDefaultAsync();

            if (interview == null)
            {
                ScatException.Throw("No such Interview or not accessible.", ScatException.ErrorCode.BadRequest);
            }

            CheckAccessRights(interview.OwnerAssessment,
                userAccount,
                isUtilityAdmin,
                accessFlagCheck,
                exceptionMessage);
        }

        private async Task CheckAccessRightsByInterviewResponseId(string userEmail, bool isUtilityAdmin, int responseId,
            Func<AssessmentTeamMember, bool> accessFlagCheck,
            string exceptionMessage)
        {
            UserAccount userAccount = dbContext.GetUserAccount(userEmail);

            var interviewResponse = await dbContext.InterviewResponse
                .Include(ir => ir.Interview)
                    .ThenInclude(iv => iv.OwnerAssessment)
                        .ThenInclude(asmt => asmt.TeamLeaders)
                .Include(ir => ir.Interview)
                    .ThenInclude(iv => iv.OwnerAssessment)
                        .ThenInclude(asmt => asmt.AssessmentTeam)
                .Where(resp =>
                    resp.Id == responseId && resp.Interview.OwnerAssessment.Locked == false &&
                        (isUtilityAdmin == true && userAccount.OwnerUtility.Id == resp.Interview.OwnerAssessment.Utility
                        ||
                        resp.Interview.OwnerAssessment.TeamLeaders.Any(x => x.MemberId == userAccount.Id)
                        ||
                        resp.Interview.OwnerAssessment.AssessmentTeam.Any(x => x.MemberId == userAccount.Id)
                    )
                )
                .FirstOrDefaultAsync();

            if (interviewResponse == null)
            {
                ScatException.Throw("Cannot find interview response or not authorized", ScatException.ErrorCode.BadRequest);
            }
            CheckAccessRights(interviewResponse.Interview.OwnerAssessment,
                userAccount,
                isUtilityAdmin,
                accessFlagCheck,
                exceptionMessage);
        }

        private async Task CheckAccessRightsByActivityId(string userEmail, bool isUtilityAdmin, int activityId, bool disregardLock,
            Func<AssessmentTeamMember, bool> accessFlagCheck,
            string exceptionMessage)
        {
            UserAccount userAccount = dbContext.GetUserAccount(userEmail);

            var asmt = await dbContext.Assessment
                .Include(asmt => asmt.TeamLeaders)
                .Include(asmt => asmt.AssessmentTeam)
                .Where(asmt =>
                    asmt.Id == activityId && (asmt.Locked == false || disregardLock) && (
                        asmt.Utility == userAccount.OwnerUtility.Id && isUtilityAdmin == true
                        ||
                        asmt.TeamLeaders.Any(atl => atl.MemberId == userAccount.Id)
                        ||
                        asmt.AssessmentTeam.Any(atl => atl.MemberId == userAccount.Id)
                    )
                )
                .FirstOrDefaultAsync();
            if (asmt == null)
            {
                ScatException.Throw("No such Activity or not accessible.", ScatException.ErrorCode.BadRequest);
            }

            CheckAccessRights(asmt,
                userAccount,
                isUtilityAdmin,
                accessFlagCheck,
                exceptionMessage);
        }

        private static void CheckAccessRights(
            Assessment assessment,
            UserAccount userAccount,
            bool isUtilityAdmin, 
            Func<AssessmentTeamMember, bool> accessFlagCheck, 
            string exceptionMessage) 
        {
            if (isUtilityAdmin && userAccount.Utility == assessment.Utility) return;

            if (assessment != null && assessment.TeamLeaders != null)
            {
                var teamLeader = assessment.TeamLeaders.FirstOrDefault(x => x.MemberId == userAccount.Id);
                if (teamLeader != null) return;
            }

            var teamMember =
                assessment?.AssessmentTeam?.FirstOrDefault(x => x.MemberId == userAccount.Id);
            if (teamMember == null || !accessFlagCheck(teamMember))
            {
                ScatException.Throw(exceptionMessage, ScatException.ErrorCode.Unauthorized);
            }
        }
    }
}
