using Microsoft.EntityFrameworkCore;

using SCAT.API.Services;
using SCAT.API.ViewModels.LessonLearned;
using SCAT.Data;
using SCAT.Domain;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SCAT.API.Repositories
{
    public interface ILessonLearnedRepo
    {
        public Task<LessonLearned> Create(string userEmail, bool isUtilityAdmin, LLSaveIn vm);
        public Task<LessonLearned> Update(string userEmail, bool isUtilityAdmin, LLSaveIn vm);
        public Task<List<LLRetrieveOut>> GetForActivity(string userEmail, bool isUtilityAdmin, int activityId);
        public Task<LLReviewOut> GetForReview(string userEmail);
        public Task<List<string>> GetTags();
    }

    public class LessonLearnedRepo : ILessonLearnedRepo
    {
        private readonly ScatDbContext dbContext;

        public LessonLearnedRepo(ScatDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<LessonLearned> Create(string userEmail, bool isUtilityAdmin, LLSaveIn vm)
        {
            var newLL = new LessonLearned()
            {
                Text = vm.Text,
                Public = vm.Public,
                Timestamp = Tools.ScatTime(),
                Tag = new LessonLearnedTag() { Tag = vm.Tag },
                OwnerAssessmentId = (int)vm.ActivityId
            };

            bool tagExists = null != await dbContext.LessonLearnedTag.FirstOrDefaultAsync(tag => tag.Tag == vm.Tag);
#if ALLOW_NEW_TAGS
            if (tagExists)
            {
                dbContext.LessonLearnedTag.Attach(newLL.Tag);
            }
#else
            if (!tagExists)
            {
                ScatException.Throw("No such Lessons Learned Tag:" + vm.Tag, ScatException.ErrorCode.BadRequest);
            }
            dbContext.LessonLearnedTag.Attach(newLL.Tag);
#endif
            dbContext.LessonLearned.Add(newLL);
            await dbContext.SaveChangesAsync();
            return newLL;
        }

        public async Task<LessonLearned> Update(string userEmail, bool isUtilityAdmin, LLSaveIn vm)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            var dbLesson = await dbContext.LessonLearned
                .Include(ll => ll.OwnerAssessment)
                .Where(ll => ll.Id == vm.LessonLearnedId && ll.OwnerAssessment.Locked == false && (
                        ll.OwnerAssessment.Utility == user.OwnerUtility.Id && isUtilityAdmin == true
                        ||
                        ll.OwnerAssessment.TeamLeaders.Any(atl => atl.MemberId == user.Id)
                        ||
                        ll.OwnerAssessment.AssessmentTeam.Any(atl => atl.MemberId == user.Id)
                    )
                )
                .FirstOrDefaultAsync();

            if (dbLesson == null)
            {
                ScatException.Throw("No such activity or access denied", ScatException.ErrorCode.BadRequest);
            }
            dbLesson.Text = vm.Text;
            dbLesson.Public = vm.Public;
            dbLesson.Timestamp = Tools.ScatTime();
            dbLesson.Tag = new LessonLearnedTag() { Tag = vm.Tag };

            bool tagExists = null != await dbContext.LessonLearnedTag.FirstOrDefaultAsync(tag => tag.Tag == vm.Tag);
#if ALLOW_NEW_TAGS
            if (tagExists)
            {
                dbContext.LessonLearnedTag.Attach(newLL.Tag);
            }
#else
            if (!tagExists)
            {
                ScatException.Throw("No such Lessons Learned Tag:" + vm.Tag, ScatException.ErrorCode.BadRequest);
            }
            dbContext.LessonLearnedTag.Attach(dbLesson.Tag);
#endif
            dbContext.Update(dbLesson);
            await dbContext.SaveChangesAsync();

            return dbLesson;
        }

        public async Task<List<LLRetrieveOut>> GetForActivity(string userEmail, bool isUtilityAdmin, int activityId)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            var result = await dbContext.LessonLearned
                .Include(ll => ll.OwnerAssessment)
                .Where(ll => ll.OwnerAssessmentId == activityId &&
                    (
                        ll.OwnerAssessment.Utility == user.OwnerUtility.Id && isUtilityAdmin == true
                        ||
                        ll.OwnerAssessment.Locked == false &&
                            (ll.OwnerAssessment.TeamLeaders.Any(atl => atl.MemberId == user.Id)
                            ||
                            ll.OwnerAssessment.AssessmentTeam.Any(atl => atl.MemberId == user.Id))
                    )
                )
                .Select(ll => new LLRetrieveOut() {
                    ActivityId = ll.OwnerAssessmentId,
                    ActivityLocked = ll.OwnerAssessment.Locked,
                    LessonLearnedId = ll.Id,
                    Public = ll.Public,
                    Tag = ll.Tag.Tag,
                    Text = ll.Text ?? string.Empty,
                    Timestamp = ll.Timestamp
                })
                .ToListAsync();

            return result;
        }

        public async Task<LLReviewOut> GetForReview(string userEmail)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            var lessons = await dbContext.LessonLearned
                .Include(ll => ll.OwnerAssessment)
                .Where(ll =>
                    ll.Public == true
                    ||
                    ll.OwnerAssessment.Utility == user.OwnerUtility.Id
                )
                .Select(ll => new LLRetrieveOut()
                {
                    ActivityId = ll.OwnerAssessmentId,
                    ActivityLocked = ll.OwnerAssessment.Locked,
                    LessonLearnedId = ll.Id,
                    Public = ll.Public,
                    Tag = ll.Tag.Tag,
                    Text = ll.Text ?? string.Empty,
                    Timestamp = ll.Timestamp
                })
                .ToListAsync();

            bool haveLessons = lessons.Count > 0;
            LLReviewOut result = new()
            {
                MinDate = haveLessons ? lessons.Min(x => x.Timestamp) : System.DateTime.Now,
                MaxDate = haveLessons ? lessons.Max(x => x.Timestamp) : System.DateTime.Now,
                Lessons = lessons
            };
            return result;
        }

        public async Task<List<string>> GetTags()
        {
            return await dbContext.LessonLearnedTag
                .Select(t => t.Tag)
                .ToListAsync();
        }
    }
}
