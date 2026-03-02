using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

using SCAT.API.Services;
using SCAT.API.ViewModels;
using SCAT.API.ViewModels.MappingProfiles;
using SCAT.Data;
using SCAT.Domain;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SCAT.API.Repositories
{
    public interface IQuestionPoolRepo
    {
        public Task<IEnumerable<QuestionPool>> GetAllQuestions(string userName, bool isCogAdmin, bool isUtilityAdmin);
        public Task<IEnumerable<QuestionPool>> GetForSurvey(string userName, bool isUtilityAdmin, int surveyId);
        public Task<IEnumerable<QuestionPool>> GetForInterview(string userName, bool isUtilityAdmin, int interviewId);
        public Task<QuestionPool> GetById(string userName, bool isCogAdmin, bool isUtilityAdmin, int questionId);
        public Task<QuestionPool> Insert(string userName, bool isCogAdmin, bool isUtilityAdmin, QuestionPoolReqVm vm);
        public Task<QuestionPool> Update(string userName, bool isCogAdmin, bool isUtilityAdmin, int id, QuestionPoolReqVm vm);
        public Task<QuestionPool> Deprecate(string userName, bool isCogAdmin, bool isUtilityAdmin, int id, bool newSetting);
        public Task<QuestionPool> Publish(string userName, bool isCogAdmin, bool isUtilityAdmin, int id);
        public Task<bool> Delete(string userName, bool isCogAdmin, bool isUtilityAdmin, int id);
        public Task<IEnumerable<StandardAnswers>> GetDefaultAnswers(string callerEmail);
    }

    public class QuestionPoolRepo : IQuestionPoolRepo
    {
        private class IsfDetails
        {
            public Isf isf;
            public IsfLevel1 level1;
            public IsfLevel2 level2;
        }

        private readonly ScatDbContext dbContext;
        private readonly IIsfReverseLookup isfLookup;

        public QuestionPoolRepo(ScatDbContext dbContext, IIsfReverseLookup isfLookup)
        {
            this.dbContext = dbContext;
            this.isfLookup = isfLookup;
        }

        public async Task<IEnumerable<QuestionPool>> GetAllQuestions(string userEmail, bool isCogAdmin, bool isUtilityAdmin)
        {
            UserAccount userAccount = dbContext.GetUserAccount(userEmail);

            var query = QuestionBaseQuery (userAccount, isCogAdmin, isUtilityAdmin);
            var qp = await query.ToListAsync();
            foreach (var q in qp)
            {
                q.MultiChoiceAnswers = q.MultiChoiceAnswers.OrderBy(x => x.ChoicePosition);
            }
            return qp;
        }

        /* The methods GetForSurvey and GetForInterview are necessary beacause activity team members may be non-admin and may 
         * even be from utilities other than the activity utility. They need to participate on the activity and so need access to 
         * questions from the activity utility to compose surveys and interviews. 
         * We take the opportunity here to also filter out the irrelevant questions.
         * 
         * Get the activity owning the survey/interview, check if the userName has access to the activity.
         * If so, return questions accessible to the activity utility.
         */
        public async Task<IEnumerable<QuestionPool>> GetForSurvey(string userEmail, bool isUtilityAdmin, int surveyId)
        {
            //Get the activity owning the survey, check if the userName has access to the activity.
            UserAccount user = dbContext.GetUserAccount(userEmail);

            var survey = await dbContext.Survey
                .Include(iv => iv.OwnerAssessment)
                .Where(iv => iv.Id == surveyId
                    && (
                        isUtilityAdmin == true && user.OwnerUtility.Id == iv.OwnerAssessment.Utility
                        ||
                        iv.OwnerAssessment.TeamLeaders.Any(x => x.MemberId == user.Id)
                        ||
                        iv.OwnerAssessment.AssessmentTeam.Any(x => x.MemberId == user.Id)
                    )
                )
                .FirstOrDefaultAsync();
            if (survey == null)
            {
                ScatException.Throw("Cannot find survey or not authorized", ScatException.ErrorCode.BadRequest);
            }

            int activityUtilityId = survey.OwnerAssessment.Utility;

            // return questions accessible to the activity utility

            var questions = await dbContext.QuestionPool
                .Include(qp => qp.OwnerUtility)
                .Include(qp => qp.MultiChoiceAnswers)
                .Include(qp => qp.Isf)
                .Include(qp => qp.IsfLevel1)
                .Include(qp => qp.IsfLevel2)
                .Where(qp =>
                    qp.Published == true &&
                    qp.Deprecated == false &&
                    (qp.OwnerUtility.Id == activityUtilityId || qp.PublicAccess == true) &&
                    qp.Category != QuestionType.Interview
                 )
                .ToListAsync();

            foreach (var q in questions)
            {
                q.MultiChoiceAnswers = q.MultiChoiceAnswers.OrderBy(x => x.ChoicePosition);
            }
            return questions;
        }

        public async Task<IEnumerable<QuestionPool>> GetForInterview(string userEmail, bool isUtilityAdmin, int interviewId)
        {
            //Get the activity owning the survey, check if the userName has access to the activity.
            UserAccount user = dbContext.GetUserAccount(userEmail);

            var interview = await dbContext.Interview
                .Include(iv => iv.OwnerAssessment)
                .Where(iv => iv.Id == interviewId
                    && (
                        isUtilityAdmin == true && user.OwnerUtility.Id == iv.OwnerAssessment.Utility
                        ||
                        iv.OwnerAssessment.TeamLeaders.Any(x => x.MemberId == user.Id)
                        ||
                        iv.OwnerAssessment.AssessmentTeam.Any(x => x.MemberId == user.Id)
                    )
                )
                .FirstOrDefaultAsync();
            if (interview == null)
            {
                ScatException.Throw("Cannot find interview or not authorized", ScatException.ErrorCode.BadRequest);
            }

            int activityUtilityId = interview.OwnerAssessment.Utility;

            // return questions accessible to the activity utility

            var questions = await dbContext.QuestionPool
                .Include(qp => qp.OwnerUtility)
                .Include(qp => qp.MultiChoiceAnswers)
                .Include(qp => qp.Isf)
                .Include(qp => qp.IsfLevel1)
                .Include(qp => qp.IsfLevel2)
                .Where(qp => 
                    qp.Published == true &&
                    qp.Deprecated == false &&
                    (qp.OwnerUtility.Id == activityUtilityId || qp.PublicAccess == true) 
                    && 
                    (qp.Category == QuestionType.Demographic_Dept ||
                        qp.Category == QuestionType.Demographic_Level ||
                        qp.Category == QuestionType.Demographic_Site ||
                        qp.Category == QuestionType.Demographic_EmployeeType ||
                        qp.Category == QuestionType.Interview)
                 )
                .ToListAsync();

            foreach (var q in questions)
            {
                q.MultiChoiceAnswers = q.MultiChoiceAnswers.OrderBy(x => x.ChoicePosition);
            }
            return questions;
        }

        // Returns the with multi-choice answers UNsorted, suitable for attaching
        private async Task<QuestionPool> GetByIdRaw(UserAccount userAccount, bool isCogAdmin, bool isUtilityAdmin, int questionId)
        {
            var query = QuestionBaseQuery (userAccount, isCogAdmin, isUtilityAdmin);
            var result = await query.FirstOrDefaultAsync<QuestionPool>(qp => qp.Id == questionId);
            return result;
        }

        // Returns the with multi-choice answers SORTED, suitable for sending to UI
        public async Task<QuestionPool> GetById(string userEmail, bool isCogAdmin, bool isUtilityAdmin, int questionId)
        {
            UserAccount userAccount = dbContext.GetUserAccount(userEmail);

            var result = await GetByIdRaw(userAccount, isCogAdmin, isUtilityAdmin, questionId);
            if (result != null)
            {
                result.MultiChoiceAnswers = result.MultiChoiceAnswers.OrderBy(x => x.ChoicePosition);
            }
            return result;
        }

        // Access rules.
        // CogAdmin can read:
        //      all questions that are published
        // UtilityAdmin can read:
        //      all questions that are published and not deprecated and are from users utility
        //      all questions that are published and not deprecated and are public
        //      all questions authored by user that are not deprecated
        private IIncludableQueryable<QuestionPool, IsfLevel2> QuestionBaseQuery(UserAccount userAccount, bool isCogAdmin, bool isUtilityAdmin)
        {
            if (isCogAdmin)
            {
                return dbContext.QuestionPool
                    .Where(qp => qp.Published == true)
                    .Include(qp => qp.OwnerUtility)
                    .Include(qp => qp.Author)
                    .Include(qp => qp.MultiChoiceAnswers)
                    .Include(qp => qp.Isf)
                    .Include(qp => qp.IsfLevel1)
                    .Include(qp => qp.IsfLevel2);
            }

            return dbContext.QuestionPool
                .Where(qp =>
                        /*qp.Deprecated == false &&*/ isUtilityAdmin == true &&
                        (
                            qp.Published == true && (qp.OwnerUtility.Id == userAccount.OwnerUtility.Id || qp.PublicAccess == true)
                            ||
                            qp.Author.Id == userAccount.Id
                        )
                    )
                .Include(qp => qp.OwnerUtility)
                .Include(qp => qp.Author)
                .Include(qp => qp.MultiChoiceAnswers)
                .Include(qp => qp.Isf)
                .Include(qp => qp.IsfLevel1)
                .Include(qp => qp.IsfLevel2);
        }

        public async Task<QuestionPool> Insert(string userEmail, bool isCogAdmin, bool isUtilityAdmin, QuestionPoolReqVm vm)
        {
            QuestionPool newQuestion = new();

            UserAccount author = dbContext.GetUserAccount(userEmail);
            newQuestion.Author = author;
            dbContext.UserAccount.Attach(newQuestion.Author);
            
            newQuestion.OwnerUtility = author.OwnerUtility;
            dbContext.Utility.Attach(newQuestion.OwnerUtility);

            newQuestion.MultiChoiceAnswers = await CopyVmToQuestion(vm, newQuestion);
            if (newQuestion.Published && QuestionTypes.IsMultiChoice(newQuestion.Category)
                && !newQuestion.MultiChoiceAnswers.Any())
            {
                ScatException.Throw("Cannot publish. Choices are missing from the multiple choice question.", 
                    ScatException.ErrorCode.MissingParameters);
            }

            await dbContext.QuestionPool.AddAsync(newQuestion);
            await dbContext.SaveChangesAsync();

            var isfDetails = await dbContext.QuestionPool
                .Include(qp => qp.Isf)
                .Include(qp => qp.IsfLevel1)
                .Include(qp => qp.IsfLevel2)
                .Where(qp => qp.Id == newQuestion.Id)
                .Select(qp => new IsfDetails()
                {
                    isf = qp.Isf,
                    level1 = qp.IsfLevel1,
                    level2 = qp.IsfLevel2
                })
                .FirstOrDefaultAsync();

            newQuestion.Isf = isfDetails.isf;
            newQuestion.IsfLevel1 = isfDetails.level1;
            newQuestion.IsfLevel2 = isfDetails.level2;

            return newQuestion;
        }

        private static bool CanDeprecate(UserAccount userAccount, bool isUtilityAdmin, QuestionPool question)
        {
            // Only Utility Admin can deprecate the question must belong to the Admin's Utility
            return isUtilityAdmin && question.OwnerUtility.Id == userAccount.OwnerUtility.Id;
        }

        public async Task<QuestionPool> Update(string userName, bool isCogAdmin, bool isUtilityAdmin, int id, QuestionPoolReqVm vm)
        {
            UserAccount userAccount = dbContext.GetUserAccount(userName); 

            var dbQ = await GetByIdRaw(userAccount, isCogAdmin, isUtilityAdmin, id);
            if  (dbQ == null)
            {
                ScatException.Throw("Question not found or not accessible", ScatException.ErrorCode.NotFound);
            }

            if (!dbQ.Deprecated && vm.Deprecated && !CanDeprecate(userAccount, isUtilityAdmin, dbQ))
            {
                ScatException.Throw("Not authorized to deprecate the question", ScatException.ErrorCode.BadRequest);
            }

            // Question must be unpublished to be edited
            if (dbQ.Published)
            {
                ScatException.Throw("Cannot edit a published question", ScatException.ErrorCode.BadRequest);
            }

            // Only Original author can edit
            if (dbQ.Author.Id != userAccount.Id)
            {
                ScatException.Throw("Not authorized to edit another's question", ScatException.ErrorCode.BadRequest);
            }

            dbContext.Attach(dbQ);
            var mcaList = await CopyVmToQuestion(vm, dbQ);
            if (dbQ.Published && QuestionTypes.IsMultiChoice(dbQ.Category)
                && (mcaList == null || mcaList.Count == 0))
            {
                ScatException.Throw("Cannot publish. Choices are missing from the multiple choice question.", 
                    ScatException.ErrorCode.MissingParameters);
            }

            if (dbQ.MultiChoiceAnswers != null)
            {
                dbContext.MultiChoiceSelection.RemoveRange(dbQ.MultiChoiceAnswers);
            }
            dbQ.MultiChoiceAnswers = mcaList;
            await dbContext.SaveChangesAsync();

            return dbQ;
        }

        private async Task<List<MultiChoiceSelection>> CopyVmToQuestion(QuestionPoolReqVm vmQ, QuestionPool dbQ)
        {
            dbQ.PublicAccess = vmQ.PublicAccess;

            if (!dbQ.Published && vmQ.Published)
            {
                dbQ.PublishDate = Tools.ScatTime();
            }
            dbQ.Published = vmQ.Published;

            if (!dbQ.Deprecated && vmQ.Deprecated)
            {
                dbQ.DeprecationDate = Tools.ScatTime();
            }
            dbQ.Deprecated = vmQ.Deprecated;

            dbQ.QuestionText = vmQ.QuestionText;

            dbQ.Category = MappingProfile.QuestionTypeStringToEnum(vmQ.CategoryName);

            dbQ.HelpText = vmQ.HelpText;

            int? isfId = null;
            int? isfLevel1Id = null;
            int? isfLevel2Id = null;

            if (!QuestionTypes.IsDemographic(dbQ.Category))
            {
                isfId = await isfLookup.GetIsfNameId(vmQ.IsfId, vmQ.IsfName);
                isfLevel1Id = await isfLookup.GetIsfLevel1Id(isfId.GetValueOrDefault(),
                    vmQ.IsfLevel1LongName, vmQ.IsfLevel1ShortName);
                isfLevel2Id = await isfLookup.GetIsfLevel2Id(
                    isfId.GetValueOrDefault(), isfLevel1Id.GetValueOrDefault(),
                    vmQ.IsfLevel2LongName, vmQ.IsfLevel2ShortName);
            }

            dbQ.IsfId = isfId;
            dbQ.IsfLevel1Id = isfLevel1Id;
            dbQ.IsfLevel2Id = isfLevel2Id;

            List<MultiChoiceSelection> mcaList = new();
            int choicePosition = 0;
            int vmMcaCount = vmQ.MultiChoiceAnswers == null ? 0 : vmQ.MultiChoiceAnswers.Count();
            for (int vmMcaIx = 0; vmMcaIx < vmMcaCount; ++vmMcaIx)
            {
                mcaList.Add(new MultiChoiceSelection
                {
                    ChoiceText = vmQ.MultiChoiceAnswers.ElementAt(vmMcaIx).ChoiceText,
                    ChoiceValue = vmQ.MultiChoiceAnswers.ElementAt(vmMcaIx).ChoiceValue,
                    ChoicePosition = ++choicePosition,
                    QuestionPool = dbQ
                });
            }
            return mcaList;
        }

        public async Task<QuestionPool> Deprecate(string userEmail, bool isCogAdmin, bool isUtilityAdmin, int id, bool newSetting)
        {
            UserAccount userAccount = dbContext.GetUserAccount(userEmail);

            QuestionPool dbQ = await GetByIdRaw(userAccount, isCogAdmin, isUtilityAdmin, id);
            if (dbQ == null)
            {
                ScatException.Throw("Question not found or not accessible", ScatException.ErrorCode.NotFound);
            }

            if (!CanDeprecate(userAccount, isUtilityAdmin, dbQ))
            {
                ScatException.Throw("Not authorized to deprecate the question", ScatException.ErrorCode.BadRequest);
            }

            dbContext.Attach(dbQ); 

            if (dbQ.Deprecated != newSetting)
            {
                if (newSetting == true)
                {
                    dbQ.DeprecationDate = Tools.ScatTime();
                }
            }
            dbQ.Deprecated = newSetting;
            await dbContext.SaveChangesAsync();
            return dbQ;
        }

        public async Task<QuestionPool> Publish(string userEmail, bool isCogAdmin, bool isUtilityAdmin, int id)
        {
            UserAccount userAccount = dbContext.GetUserAccount(userEmail);

            // Only owner can publish.
            // No-one can undo.
            QuestionPool dbQ = await GetByIdRaw(userAccount, isCogAdmin, isUtilityAdmin, id);
            if (dbQ == null)
            {
                ScatException.Throw("Question not found or not accessible", ScatException.ErrorCode.NotFound);
            }

            // Only unpublished can be published
            if (dbQ.Published)
            {
                return dbQ;
            }

            // Only author can publish
            if (dbQ.Author.Id != userAccount.Id)
            {
                ScatException.Throw("Not authorized to publish the question", ScatException.ErrorCode.BadRequest);
            }

            dbContext.Attach(dbQ);
            
            dbQ.Published = true;

            if (QuestionTypes.IsMultiChoice(dbQ.Category)
                && !dbQ.MultiChoiceAnswers.Any())
            {
                ScatException.Throw("Cannot publish. Choices are missing from the multiple choice question.", 
                    ScatException.ErrorCode.MissingParameters);
            }

            dbQ.PublishDate = Tools.ScatTime();
            await dbContext.SaveChangesAsync();

            return dbQ;
        }

        public async Task<bool> Delete(string userEmail, bool isCogAdmin, bool isUtilityAdmin, int id)
        {
            UserAccount userAccount = dbContext.GetUserAccount(userEmail);

            // Only unpublished questions  can be deleted by the author
            QuestionPool dbQ = await GetByIdRaw (userAccount, isCogAdmin, isUtilityAdmin, id);
            if (dbQ == null)
            {
                return false;
            }

            // Only author can delete
            if (dbQ.Author.Id != userAccount.Id)
            {
                return false;
            }

            // Only unpublished can be deleted
            if (dbQ.Published)
            {
                return false;
            }

            dbContext.Attach(dbQ); 

            dbContext.Remove(dbQ);
            int affectedRows = await dbContext.SaveChangesAsync();
            return affectedRows > 0;
        }

        public async Task<IEnumerable<StandardAnswers>> GetDefaultAnswers(string callerEmail)
        {
            UserAccount caller = dbContext.GetUserAccount(callerEmail);
            if (caller == null) return null;

            return await dbContext.StandardAnswers
                .Where(x => x.OwnerUtility.Id == caller.OwnerUtility.Id)
                .OrderBy(x => x.Position)
                .ToListAsync<StandardAnswers>();
        }
    }
}
