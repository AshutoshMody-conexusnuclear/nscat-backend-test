using Microsoft.EntityFrameworkCore;

using SCAT.API.Services;
using SCAT.API.ViewModels.Activity;
using SCAT.Data;
using SCAT.Domain;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SCAT.API.Repositories
{
    public interface IActivityRepo
    {
        public Task<List<ActivityTitleOut>> GetTitles(string userEmail, bool isCogAdmin, bool isUtilityAdmin);
        public Task<ActivityOut> Get(string userEmail, bool isUtilityAdmin, int activityId);
        public Task<ActivityProperitesOut> GetProperties(string userEmail, bool isUtilityAdmin, int activityId);
        public Task SetProperties(string userEmail, bool isUtilityAdmin, ActivityProperitesIn vm);
        public Task<Assessment> CreateNew(string userEmail, NewActivityIn vm);
        public Task SaveTeamMember(string userEmail, bool isUtilityAdmin, ActivityTeamMemberSaveIn vm);
        public Task RemoveTeamMember(string userEmail, bool isUtilityAdmin, ActivityTeamMemberRemoveIn vm);
        public Task SetLock(string userEmail, bool isCogAdmin, bool isUtilityAdmin, int activityId, bool setting);
    }

    public class ActivityRepo : IActivityRepo
    {
        private class ResponseMapping
        {
            public int InterviewId;
            public int ResponseId;
        }

        private readonly ScatDbContext dbContext;

        public ActivityRepo(ScatDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<List<ActivityTitleOut>> GetTitles(string userEmail, bool isCogAdmin, bool isUtilityAdmin)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            var activities = await dbContext.Assessment
                .Include(asmt => asmt.TeamLeaders)
                    .ThenInclude(atl => atl.Member)
                .Include(asmt => asmt.AssessmentTeam)
                    .ThenInclude(atm => atm.Member)
                .Where(asmt => 
                    isCogAdmin == true && asmt.Locked == true
                    ||
                    asmt.Utility == user.OwnerUtility.Id && isUtilityAdmin == true
                    ||
                    asmt.Locked == false && 
                        (asmt.TeamLeaders.Any(atl => atl.MemberId == user.Id)
                        ||
                        asmt.AssessmentTeam.Any(atl => atl.MemberId == user.Id))
                 )
                .Select(asmt => new ActivityTitleOut()
                {
                    ActivityId = asmt.Id,
                    ActivityDate = asmt.StartDate.Date,
                    Title = asmt.Title ?? string.Empty,
                    ActivityLocked = asmt.Locked
                })
                .ToListAsync();

            return activities;
        }

        public async Task<ActivityOut> Get(string userEmail, bool isUtilityAdmin, int activityId)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            var activityOut = await dbContext.Assessment
                .Include(asmt => asmt.OwnedSurvey)
                .Include(asmt => asmt.Interviews)
                .Include(asmt => asmt.Recommendations)
                .Include(asmt => asmt.AssessmentTeam)
                    .ThenInclude(team => team.Member)
                .Where(asmt =>
                    asmt.Id == activityId && (
                        asmt.Utility == user.OwnerUtility.Id && isUtilityAdmin == true
                        ||
                        asmt.Locked == false && 
                            (asmt.TeamLeaders.Any(atl => atl.MemberId == user.Id)
                            ||
                            asmt.AssessmentTeam.Any(atl => atl.MemberId == user.Id))
                    )
                )
                .Select(asmt => new ActivityOut() {
                    ActivityId = asmt.Id,
                    ActivityDate = asmt.StartDate.Date,
                    Title = asmt.Title ?? string.Empty,
                    NegativeLabel = asmt.RatingNegativeLabel ?? string.Empty,
                    NeutralLabel = asmt.RatingNeutralLabel ?? string.Empty,
                    PositiveLabel = asmt.RatingPositiveLabel ?? string.Empty,
                    ActivityLocked = asmt.Locked,

                    TeamLeads = asmt.TeamLeaders
                        .Select(team => team.Member.Email)
                        .ToList(),
                    TeamMembers = asmt.AssessmentTeam
                        .Select(team => new ActivityMemberPropertiesOut()
                        {
                            Email = team.Member.Email,
                            SurveyRead = team.SurveyRead,
                            SurveyWrite = team.SurveyWrite,
                            InterviewRead = team.InterviewRead,
                            InterviewWrite = team.InterviewWrite,
                            FocusGroupRead = team.FocusGroupRead,
                            FocusGroupWrite = team.FocusGroupWrite,
                            ObservationRead = team.ObservationRead,
                            ObservationWrite = team.ObservationWrite,
                            LessonsLearnedRead = team.LessonsLearnedRead,
                            LessonsLearnedWrite = team.LessonsLearnedWrite,
                            ReportRead = team.ReportRead,
                            SurveyCommentRead = team.SurveyCommentRead,
                            SurveyCommentWrite = team.SurveyCommentWrite,
                            SurveyRatingRead = team.SurveyRatingRead,
                            SurveyRatingWrite = team.SurveyRatingWrite,
                            RecommendationRead = team.RecommendationRead,
                            RecommendationWrite = team.RecommendationWrite
                        })
                        .ToList(),

                    Survey = new ActivityOut.SurveySummary()
                    {
                        Id = asmt.OwnedSurvey == null ? 0 : asmt.OwnedSurvey.Id,
                        Title = asmt.OwnedSurvey == null ? string.Empty : asmt.OwnedSurvey.Title ?? string.Empty,
                    },

                    Interviews = asmt.Interviews
                        .Select(iv => new ActivityOut.IntervewPackSummary()
                            {
                                Id = iv == null ? 0 : iv.Id,
                                Title = iv == null ? string.Empty : iv.Title ?? string.Empty,
                                RunAsFocusGroup = iv.RunAsFocusGroup
                            })
                        .ToList(),

                    Recommendations = asmt.Recommendations
                        .Select(rec => new ActivityOut.RecommendationSummary()
                            {
                                Id = rec == null ? 0 : rec.Id,
                                Title = rec == null ? string.Empty : rec.Title ?? string.Empty
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();
            if (activityOut == null)
            {
                ScatException.Throw("Not found or not accessible", ScatException.ErrorCode.NotFound);
            }

            // Get responses to all the interviews in the activity
            List<int> interviewIds = new();
            foreach (var interview in activityOut.Interviews)
            {
                interviewIds.Add(interview.Id);
            }
            List<ResponseMapping> respMappings = await dbContext.InterviewResponse
                .Where(ir => interviewIds.Any(y => y == ir.Interview.Id))
                .Select(ir => new ResponseMapping(){ ResponseId = ir.Id, InterviewId = ir.Interview.Id })
                .ToListAsync();
            foreach(var mapping in respMappings)
            {
                var summary = activityOut.Interviews.FirstOrDefault(x => x.Id == mapping.InterviewId);
                summary.ResponseId = mapping.ResponseId;
            }

            // Separate out the focus groups.
            var interviews = activityOut.Interviews
                .Where(iv => iv.RunAsFocusGroup == false)
                .ToList();
            var focusGroups = activityOut.Interviews
                .Where(iv => iv.RunAsFocusGroup == true)
                .ToList();

            activityOut.Interviews = interviews;
            activityOut.FocusGroups = focusGroups;

            return activityOut;
        }

        public async Task<ActivityProperitesOut> GetProperties(string userEmail, bool isUtilityAdmin, int activityId)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            var properties = await dbContext.Assessment
                .Include(asmt => asmt.OwnerUtility)
                .Include(asmt => asmt.AssessmentTeam)
                    .ThenInclude(team => team.Member)
                .Where(asmt =>
                    asmt.Id == activityId && asmt.Locked == false && (
                        asmt.Utility == user.OwnerUtility.Id && isUtilityAdmin == true
                        ||
                        asmt.TeamLeaders.Any(atl => atl.MemberId == user.Id)
                        ||
                        asmt.AssessmentTeam.Any(atl => atl.MemberId == user.Id))
                )
                .Select(asmt => new ActivityProperitesOut()
                {
                    ActivityId = asmt.Id,
                    ActivityDate = asmt.StartDate.Date,
                    UtilityShortName = asmt.OwnerUtility.ShortName,
                    Title = asmt.Title ?? string.Empty,
                    NegativeLabel = asmt.RatingNegativeLabel ?? string.Empty,
                    NeutralLabel = asmt.RatingNeutralLabel ?? string.Empty,
                    PositiveLabel = asmt.RatingPositiveLabel ?? string.Empty,
                    ActivityLocked = asmt.Locked,
                    TeamLeads = asmt.TeamLeaders
                        .Select(team => team.Member.Email)
                        .ToList(),

                    TeamMembers = asmt.AssessmentTeam
                        .Select(team => new ActivityMemberPropertiesOut()
                        {
                            Email = team.Member.Email,
                            SurveyRead = team.SurveyRead,
                            SurveyWrite = team.SurveyWrite,
                            InterviewRead = team.InterviewRead,
                            InterviewWrite = team.InterviewWrite,
                            FocusGroupRead = team.FocusGroupRead,
                            FocusGroupWrite = team.FocusGroupWrite,
                            ObservationRead = team.ObservationRead,
                            ObservationWrite = team.ObservationWrite,
                            LessonsLearnedRead = team.LessonsLearnedRead,
                            LessonsLearnedWrite = team.LessonsLearnedWrite,
                            ReportRead = team.ReportRead,
                            SurveyCommentRead = team.SurveyCommentRead,
                            SurveyCommentWrite = team.SurveyCommentWrite,
                            SurveyRatingRead = team.SurveyRatingRead,
                            SurveyRatingWrite = team.SurveyRatingWrite,
                            RecommendationRead = team.RecommendationRead,
                            RecommendationWrite = team.RecommendationWrite
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (properties == null)
            {
                ScatException.Throw("No such activity or access not allowed", ScatException.ErrorCode.NotFound);
            }
            return properties;
        }

        public async Task SetProperties(string userEmail, bool isUtilityAdmin, ActivityProperitesIn vm)
        {
            // Allow only utility admins of the owning utility 
            UserAccount user = dbContext.GetUserAccount(userEmail);

            var asmt = await dbContext.Assessment
                .Include(asmt => asmt.TeamLeaders)
                    .ThenInclude(leader => leader.Member)
                .Where(asmt =>
                    asmt.Id == vm.ActivityId && asmt.Locked == false
                    && isUtilityAdmin == true && user.OwnerUtility.Id == asmt.Utility)
                .FirstOrDefaultAsync();

            if (asmt == null)
            {
                ScatException.Throw("No such activity or access not allowed", ScatException.ErrorCode.NotFound);
            }

            asmt.Title = vm.Title;
            asmt.RatingNegativeLabel = vm.NegativeLabel;
            asmt.RatingNeutralLabel = vm.NeutralLabel;
            asmt.RatingPositiveLabel = vm.PositiveLabel;
            asmt.Locked = vm.ActivityLocked;
            dbContext.Assessment.Update(asmt);

            dbContext.AssessmentTeamLeader.RemoveRange(asmt.TeamLeaders);
            foreach (var newTeamLead in vm.TeamLeads)
            {
                var teamLeadAccount = dbContext.GetUserAccount(newTeamLead);
                if (teamLeadAccount != null)
                {
                    dbContext.AssessmentTeamLeader.Add(new AssessmentTeamLeader()
                    {
                        AssessmentId = asmt.Id,
                        MemberId = teamLeadAccount.Id,
                    });
                }
                else
                {
                    ScatException.Throw("Unknown user " + newTeamLead, ScatException.ErrorCode.BadRequest);
                }
            }
            await dbContext.SaveChangesAsync();
            return;
        }

        public async Task<Assessment> CreateNew(string userEmail, NewActivityIn vm)
        {
            // Creation of Activities is restricted to Utility Admins, and this restriction
            // is enforced by the controller.
            UserAccount user = dbContext.GetUserAccount(userEmail);
            dbContext.UserAccount.Attach(user);
            dbContext.Utility.Attach(user.OwnerUtility);

            Assessment asmt = new();

            asmt.Author = user;
            asmt.OwnerUtility = user.OwnerUtility;
            asmt.Title = vm.Title;

            // Put in defaults until user specifies.
            asmt.RatingNegativeLabel = user.OwnerUtility.RatingNegativeLabel; 
            if (string.IsNullOrEmpty(asmt.RatingNegativeLabel)) asmt.RatingNegativeLabel = ActivityConstants.NegativeLabel;

            asmt.RatingNeutralLabel = user.OwnerUtility.RatingNeutralLabel; 
            if (string.IsNullOrEmpty(asmt.RatingNeutralLabel)) asmt.RatingNeutralLabel = ActivityConstants.NeutralLabel;

            asmt.RatingPositiveLabel = user.OwnerUtility.RatingPositiveLabel;
            if (string.IsNullOrEmpty(asmt.RatingPositiveLabel)) asmt.RatingPositiveLabel = ActivityConstants.PositiveLabel;

            asmt.StartDate = Tools.ScatTime();
            await dbContext.Assessment.AddAsync(asmt);
            await dbContext.SaveChangesAsync();
            return asmt;
        }

        public async Task SaveTeamMember(string userEmail, bool isUtilityAdmin, ActivityTeamMemberSaveIn vm)
        {
            var user = dbContext.GetUserAccount(userEmail);

            int? asmtExists = await dbContext.Assessment
                 .Where(asmt =>
                    asmt.Id == vm.ActivityId && asmt.Locked == false && (
                        asmt.Utility == user.OwnerUtility.Id && isUtilityAdmin == true
                        ||
                        asmt.TeamLeaders.Any(atl => atl.MemberId == user.Id)
                    )
                )
                .Select(x => x.Id)
                .FirstOrDefaultAsync();
            if (asmtExists == null)
            {
                ScatException.Throw("No such activity or access not allowed", ScatException.ErrorCode.NotFound);
            }

            if (string.IsNullOrEmpty(vm.Email))
            {
                ScatException.Throw("Missing user email in request", ScatException.ErrorCode.BadRequest);
            }

            var memberAccount = dbContext.GetUserAccount(vm.Email);
            if (memberAccount == null)
            {
                ScatException.Throw("No such user " + vm.Email, ScatException.ErrorCode.BadRequest);
            }

            var member = await dbContext.AssessmentTeamMember
                .FirstOrDefaultAsync(atm => atm.AssessmentId == vm.ActivityId && atm.MemberId == memberAccount.Id);

            if (member == null)
            {
                member = new AssessmentTeamMember()
                {
                    AssessmentId = vm.ActivityId,
                    MemberId = memberAccount.Id,
                };
                MapTeamMemberRights(vm, member);
                dbContext.AssessmentTeamMember.Add(member);
            }
            else
            {
                MapTeamMemberRights(vm, member);
                dbContext.AssessmentTeamMember.Update(member);
            }
            await dbContext.SaveChangesAsync();
        }

        private static void MapTeamMemberRights(ActivityTeamMemberSaveIn src, AssessmentTeamMember dest)
        {
            dest.SurveyRead = src.SurveyRead;
            dest.SurveyWrite = src.SurveyWrite;
            dest.InterviewRead = src.InterviewRead;
            dest.InterviewWrite = src.InterviewWrite;
            dest.FocusGroupRead = src.FocusGroupRead;
            dest.FocusGroupWrite = src.FocusGroupWrite;
            dest.ObservationRead = src.ObservationRead;
            dest.ObservationWrite = src.ObservationWrite;
            dest.LessonsLearnedRead = src.LessonsLearnedRead;
            dest.LessonsLearnedWrite = src.LessonsLearnedWrite;
            dest.ReportRead = src.ReportRead;
            dest.SurveyCommentRead = src.SurveyCommentRead;
            dest.SurveyCommentWrite = src.SurveyCommentWrite;
            dest.SurveyRatingRead = src.SurveyRatingRead;
            dest.SurveyRatingWrite = src.SurveyRatingWrite;
            dest.RecommendationRead = src.RecommendationRead;
            dest.RecommendationWrite = src.RecommendationWrite;
        }

        public async Task RemoveTeamMember(string userEmail, bool isUtilityAdmin, ActivityTeamMemberRemoveIn vm)
        {
            var user = dbContext.GetUserAccount(userEmail); 

            int? asmtExists = await dbContext.Assessment
                .Where(asmt =>
                    asmt.Id == vm.ActivityId && asmt.Locked == false && (
                    asmt.Utility == user.OwnerUtility.Id && isUtilityAdmin == true
                    ||
                    asmt.TeamLeaders.Any(atl => atl.MemberId == user.Id)
                    )
                )
                .Select(x => x.Id)
                .FirstOrDefaultAsync();
            if (asmtExists == null)
            {
                ScatException.Throw("No such activity or access not allowed", ScatException.ErrorCode.NotFound);
            }

            var memberAccount = dbContext.GetUserAccount(vm.Email);

            if (memberAccount != null)
            {
                var member = await dbContext.AssessmentTeamMember
                    .FirstOrDefaultAsync(atm => atm.AssessmentId == vm.ActivityId && atm.MemberId == memberAccount.Id);
                if (member != null)
                {
                    dbContext.AssessmentTeamMember.Remove(member);
                    await dbContext.SaveChangesAsync();
                }
            }
        }

        public async Task SetLock(string userEmail, bool isCogAdmin, bool isUtilityAdmin, int activityId, bool setting)
        {
            var user = dbContext.GetUserAccount(userEmail);

            /*
             * Setting of false -> unlock. Only COG can unlock.
             * setting of true -> lock. Only Utility can lock.
             */
            var asmt = await dbContext.Assessment
                .Where(asmt => asmt.Id == activityId)
                .FirstOrDefaultAsync();

            if (asmt != null
                && isCogAdmin
                && setting == false)
            {
                if (asmt.Locked == true)
                {
                    asmt.Locked = false;
                    dbContext.Update(asmt);
                    await dbContext.SaveChangesAsync();
                }
                return;
            }
            else if (asmt != null
                && asmt.Utility == user.OwnerUtility.Id && isUtilityAdmin
                && setting == true)
            {
                if (asmt.Locked == false)
                {
                    asmt.Locked = true;
                    dbContext.Update(asmt);
                    await dbContext.SaveChangesAsync();
                }
                return;
            }
            ScatException.Throw("No such activity or access not allowed", ScatException.ErrorCode.BadRequest);
        }

        public static async Task<Assessment> FindActivity(int activityId, 
            UserAccount userAccount, bool isUtilityAdmin, ScatDbContext dbContext)
        {
            var asmt = await dbContext.Assessment
                .Where(asmt =>
                    asmt.Id == activityId && asmt.Locked == false && (
                        asmt.Utility == userAccount.OwnerUtility.Id && isUtilityAdmin == true
                        ||
                        asmt.TeamLeaders.Any(atl => atl.MemberId == userAccount.Id)
                        ||
                        asmt.AssessmentTeam.Any(atl => atl.MemberId == userAccount.Id)
                    )
                )
                .FirstOrDefaultAsync();
            
            return asmt;
        }
    }
}
