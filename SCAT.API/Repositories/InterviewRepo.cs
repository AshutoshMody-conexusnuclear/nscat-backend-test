using Microsoft.EntityFrameworkCore;

using SCAT.API.Services;
using SCAT.API.ViewModels.Interview;
using SCAT.API.ViewModels.MappingProfiles;
using SCAT.Data;
using SCAT.Domain;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SCAT.API.Repositories
{
    public interface IInterviewRepo
    {
        /*
         * Composition Methods
         */
        public Task<Interview> GetComposerView(string userEmail, bool isUtilityAdmin, int interviewId, bool useFocusGroups);
        public Task<Interview> SaveNewComposition(string userEmail, bool isUtilityAdmin, InterviewComposeIn vm, bool useFocusGroups);
        public Task<Interview> UpdateComposition(string userEmail, bool isUtilityAdmin, InterviewComposeIn vm);

        /*
         * Response Methods
         */
        public Task<Interview> GetBlankResponse(string userEmail, bool isUtilityAdmin, int interviewId, bool useFocusGroups);
        public Task<InterviewResponse> GetResponse(string userEmail, bool isUtilityAdmin, int responseId, bool useFocusGroups);
        public Task<InterviewSaveResponseOut> SaveNewResponse(string userEmail, bool isUtilityAdmin, InterviewSaveResponseIn vm, bool useFocusGroups);
        public Task<InterviewSaveResponseOut> UpdateResponse(string userEmail, bool isUtilityAdmin, InterviewSaveResponseIn vm, bool useFocusGroups);
    }

    public class InterviewRepo : IInterviewRepo
    {
        private readonly ScatDbContext dbContext;
        private readonly IThemeRepo themeRepo;
        private readonly IIsfReverseLookup isfLookup;

        public InterviewRepo(ScatDbContext dbContext, IThemeRepo themeRepo, IIsfReverseLookup isfLookup)
        {
            this.dbContext = dbContext;
            this.themeRepo = themeRepo;
            this.isfLookup = isfLookup;
        }

        public async Task<Interview> SaveNewComposition(string userEmail, bool isUtilityAdmin, InterviewComposeIn vm, bool useFocusGroups)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            Assessment asmt = await ActivityRepo.FindActivity((int)vm.ActivityId, user, isUtilityAdmin, dbContext);
            if (asmt == null || asmt.Locked)
            {
                ScatException.Throw("Activity not found or not accessible", ScatException.ErrorCode.BadRequest);
            }

            Interview newInterview = new();

            newInterview.Author = user;
            dbContext.UserAccount.Attach(newInterview.Author);

            newInterview.OwnerAssessment = asmt;
            dbContext.Assessment.Attach(newInterview.OwnerAssessment);

            newInterview.InterviewElement = await CopyVmToInterview(vm, newInterview, useFocusGroups);

            await dbContext.Interview.AddAsync(newInterview);
            await dbContext.SaveChangesAsync();

            return newInterview;
        }

        public async Task<Interview> UpdateComposition(string userEmail, bool isUtilityAdmin, InterviewComposeIn vm)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            var dbInterview = await dbContext.Interview
                .Include(iv => iv.OwnerAssessment)
                .Include(iv => iv.InterviewElement)
                    .ThenInclude(ie => ie.QuestionPool)
                .Where(iv =>
                    iv.Id == vm.InterviewId && 
                    iv.OwnerAssessment.Locked == false &&
                    (
                        isUtilityAdmin == true && iv.OwnerAssessment.Utility == user.OwnerUtility.Id
                        ||
                        iv.OwnerAssessment.TeamLeaders.Any(atl => atl.MemberId == user.Id)
                        ||
                        iv.OwnerAssessment.AssessmentTeam.Any(atl => atl.MemberId == user.Id)
                    ))
                .Include(iv => iv.InterviewElement)
                .FirstOrDefaultAsync();

            if (dbInterview == null)
            {
                ScatException.Throw("Not found or not authorized", ScatException.ErrorCode.NotFound);
            }

            dbContext.Interview.Attach(dbInterview);

            dbInterview.Title = vm.Title;

            /*
             * The interview may already have responses, so we must be careful when adding new questions
             * to not disturb existing questions, otherwise responses may become orphaned or may be cascade deleted.
             * If item in VM is in DB, then update DB with any changes from VM
             * if item in VM is not in DB, then add to DB
             * If item in DB is not in VM the remove from DB - this will cascade delete responses too.
             */
            /*
             * The main purpose of newQuestionPoolIds is to prevent dbContext.SurveyElement.Update on an item 
             * that was already added by dbContext.SurveyElement.Add, which has been seen to happen when the UI
             * had such a bug (i.e. it sent the same qustion twice).
             */
            List<int> newQuestionPoolIds = new();
            int position = 0;
            foreach (var vmItem in vm.InterviewElements)
            {
                var dbItem = dbInterview.InterviewElement
                    .Where(x => x.QuestionPool.Id == vmItem.QuestionPoolId)
                    .FirstOrDefault();
                if (dbItem != null)
                {
                    var alreadyAdded = newQuestionPoolIds.Where(id => id == dbItem.QuestionPool.Id).FirstOrDefault() != 0;
                    if (!alreadyAdded)
                    {
                        // vmItem is in DB, so just update dbItem
                        dbItem.PositionInInterview = ++position;
                        await SetIsf(vmItem, dbItem);
                        dbContext.InterviewElement.Update(dbItem);
                    }
                }
                else
                {
                    // vmItem is not DB, so create a new one
                    QuestionPool qp = await dbContext.QuestionPool
                        .FirstOrDefaultAsync(qp => qp.Id == vmItem.QuestionPoolId);
                    if (qp == null)
                    {
                        ScatException.Throw("Cannot find question in question pool ", ScatException.ErrorCode.BadRequest);
                    }

                    var alreadyAdded = newQuestionPoolIds.Where(id => id == qp.Id).FirstOrDefault() != 0;
                    if (!alreadyAdded)
                    {
                        dbContext.QuestionPool.Attach(qp);

                        var newInterviewElement = new InterviewElement
                        {
                            InterviewId = dbInterview.Id,
                            PositionInInterview = ++position,
                            QuestionPool = qp
                        };
                        await SetIsf(vmItem, newInterviewElement);
                        dbContext.InterviewElement.Add(newInterviewElement);
                        newQuestionPoolIds.Add(qp.Id);
                        if (qp.Category == QuestionType.Interview)
                        {
                            /* The scheme for interviews is to allocate answer rows for all
                             * questions when a new response to an interview is created (see SaveResponse)
                             * If new questions are added to the interview that already has responses,
                             * then here we add answer rows for the added questions to each existing response
                             * This has been tested for interviews with multiple responses, although 
                             * at the time of writing, each interview packages is limited to 1 response.
                             */
                            var interviewResponses = await dbContext.InterviewResponse
                               .Where(ir => ir.InterviewId == dbInterview.Id)
                               .ToListAsync();
                            foreach (var response in interviewResponses)
                            {
                                InterviewResponseElement responseElement = new()
                                {
                                    InterviewResponseId = response.Id,
                                    InterviewElement = newInterviewElement,
                                    Answer = new ThemeTaggable()
                                    {
                                        Text = string.Empty,
                                    },
                                    Rating = null
                                };
                                dbContext.InterviewResponseElement.Add(responseElement);
                            }
                        }
                    }
                }
            }
            // If item in DB is not in VM the remove from DB
            foreach(var dbItem in dbInterview.InterviewElement)
            {
                var vmItem = vm.InterviewElements
                    .Where(x => x.QuestionPoolId == dbItem.QuestionPool.Id)
                    .FirstOrDefault();
                if (vmItem == null)
                {
                    var responseElement = await dbContext.InterviewResponseElement
                        .Include(ire => ire.Answer)
                            .ThenInclude(tt => tt.ThemesLink)
                        .Where(ire => ire.InterviewElementId == dbItem.Id)
                        .FirstOrDefaultAsync();
                    if (responseElement != null && responseElement.Answer != null)
                    {
                        dbContext.ThemeTaggable.Remove(responseElement.Answer);
                    }

                    dbContext.InterviewElement.Remove(dbItem);
                }
            }

            await dbContext.SaveChangesAsync();
            return dbInterview;
        }

        private List<InterviewResponseTeamMember> CollectResponseTeamMembers(List<string> responseTeam)
        {
            List<InterviewResponseTeamMember> newTeam = new();
            var teamMemberEmails = responseTeam.Distinct().ToList();
            foreach (var member in teamMemberEmails)
            {
                UserAccount memberAccount = dbContext.GetUserAccount(member); 
                if (memberAccount != null)
                {
                    newTeam.Add(new InterviewResponseTeamMember()
                    {
                        MemberId = memberAccount.Id
                    });
                }
                else
                {
                    ScatException.Throw("No such team member", ScatException.ErrorCode.BadRequest);
                }
            }
            return newTeam;
        }

        private async Task<List<InterviewElement>> CopyVmToInterview(
            InterviewComposeIn interviewVm, Interview dbInterview, bool useFocusGroups)
        {
            dbInterview.RunAsFocusGroup = useFocusGroups;
            dbInterview.Title = interviewVm.Title;

            // Interview Questions
            List<InterviewElement> elementList = new();
            int position = 0;
            int vmElementCount = interviewVm.InterviewElements == null ? 0 : interviewVm.InterviewElements.Count;
            for (int vmElementIx = 0; vmElementIx < vmElementCount; ++vmElementIx)
            {
                var vmElement = interviewVm.InterviewElements.ElementAt(vmElementIx);

                QuestionPool qp = await dbContext.QuestionPool
                    .FirstOrDefaultAsync(qp => qp.Id == vmElement.QuestionPoolId);
                if (qp == null)
                {
                    ScatException.Throw("Cannot find question in question pool ", ScatException.ErrorCode.BadRequest);
                }
                dbContext.QuestionPool.Attach(qp);

                InterviewElement newInterviewElement = new()
                {
                    PositionInInterview = ++position,
                    QuestionPool = qp,
                };
                await SetIsf(vmElement, newInterviewElement);
                elementList.Add(newInterviewElement);
            }
            return elementList;
        }

        private async Task SetIsf(InterviewComposeIn.InterviewComposeElementIn srcItem, InterviewElement destItem)
        {
            int? isfId = await isfLookup.GetIsfNameId(srcItem.IsfId, srcItem.IsfName);
            int? isfLevel1Id = await isfLookup.GetIsfLevel1Id(isfId.GetValueOrDefault(),
                srcItem.IsfLevel1LongName, srcItem.IsfLevel1ShortName);
            int? isfLevel2Id = await isfLookup.GetIsfLevel2Id(
                isfId.GetValueOrDefault(), isfLevel1Id.GetValueOrDefault(),
                srcItem.IsfLevel2LongName, srcItem.IsfLevel2ShortName);
            destItem.IsfId = isfId;
            destItem.IsfLevel1Id = isfLevel1Id;
            destItem.IsfLevel2Id = isfLevel2Id;
            return;
        }

        public async Task<Interview> GetComposerView(string userEmail, bool isUtilityAdmin, int interviewId, bool useFocusGroups)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail); 

            // Only Utility Admin, Activity Team Leads or Activity Team can compose an interview 

            var result = await dbContext.Interview
                .Include(iv => iv.OwnerAssessment)
                .Include(iv => iv.InterviewElement)
                    .ThenInclude(e => e.Isf)
                .Include(iv => iv.InterviewElement)
                    .ThenInclude(e => e.IsfLevel1)
                .Include(iv => iv.InterviewElement)
                    .ThenInclude(e => e.IsfLevel2)
                .Include(iv => iv.InterviewElement)
                    .ThenInclude(e => e.QuestionPool)
                        .ThenInclude(q => q.MultiChoiceAnswers)
                .Where(iv => iv.Id == interviewId && iv.OwnerAssessment.Locked == false
                    && (
                        isUtilityAdmin == true && user.OwnerUtility.Id == iv.OwnerAssessment.Utility
                        ||
                        iv.OwnerAssessment.TeamLeaders.Any(x => x.MemberId == user.Id)
                        ||
                        iv.OwnerAssessment.AssessmentTeam.Any(x => x.MemberId == user.Id)
                    )
                )
                .FirstOrDefaultAsync();

            if (result == null)
            {
                ScatException.Throw("Cannot find interview or not authorized", ScatException.ErrorCode.BadRequest);
            }

            result.InterviewElement = result.InterviewElement.OrderBy(x => x.PositionInInterview).ToList();

            return result;
        }

        public async Task<Interview> GetBlankResponse(string userEmail, bool isUtilityAdmin, int interviewId, bool useFocusGroups)
        {
            // Only Utility Admin, Activity Team Leads or Activity Team can edit responses to an interview 
            UserAccount user = dbContext.GetUserAccount(userEmail);

            var result = await dbContext.Interview
                .Include(iv => iv.OwnerAssessment)
                    .ThenInclude(asmt => asmt.TeamLeaders)
                        .ThenInclude(atl => atl.Member)
                .Include(iv => iv.OwnerAssessment)
                    .ThenInclude(asmt => asmt.AssessmentTeam)
                        .ThenInclude(atm => atm.Member)
                .Include(iv => iv.InterviewElement)
                    .ThenInclude(element => element.QuestionPool)
                        .ThenInclude(qp => qp.MultiChoiceAnswers)
                .Include(iv => iv.InterviewElement)
                    .ThenInclude(ie => ie.Isf)
                .Include(iv => iv.InterviewElement)
                    .ThenInclude(ie => ie.IsfLevel1)
                .Include(iv => iv.InterviewElement)
                    .ThenInclude(ie => ie.IsfLevel2)
                .Where(iv => iv.Id == interviewId && iv.OwnerAssessment.Locked == false
                    && (
                        isUtilityAdmin == true && user.OwnerUtility.Id == iv.OwnerAssessment.Utility
                        ||
                        iv.OwnerAssessment.TeamLeaders.Any(x => x.MemberId == user.Id)
                        ||
                        iv.OwnerAssessment.AssessmentTeam.Any(x => x.MemberId == user.Id)
                    )
                )
                .FirstOrDefaultAsync();

            if (result == null)
            {
                ScatException.Throw("Cannot find interview or not authorized", ScatException.ErrorCode.BadRequest);
            }
            result.InterviewElement = result.InterviewElement.OrderBy(x => x.PositionInInterview).ToList();
            return result;
        }

        public async Task<InterviewResponse> GetResponse(string userEmail, bool isUtilityAdmin, int responseId, bool useFocusGroups)
        {
            // Only interview team leads, members utility admin can edit responses to an interview 
            // The ActivitySecurityService functions have already cleared the user for access.
#if false
            UserAccount user = dbContext.GetUserAccount(userEmail); 
            var questionsAndAnswersOrig = await dbContext.InterviewResponse
                .Include(ir => ir.Interviewers)
                    .ThenInclude(irtm => irtm.Member)
                .Include(ir => ir.InterviewAnswers)
                    .ThenInclude(ia => ia.Answer)
                        .ThenInclude(x => x.ThemesLink)
                            .ThenInclude(x => x.Theme)
                .Include(ir => ir.Interview)
                    .ThenInclude(iv => iv.OwnerAssessment)
                        .ThenInclude(asmt => asmt.TeamLeaders)
                            .ThenInclude(atl => atl.Member)
                .Include(ir => ir.Interview)
                    .ThenInclude(iv => iv.OwnerAssessment)
                        .ThenInclude(asmt => asmt.AssessmentTeam)
                            .ThenInclude(atm => atm.Member)
                .Include(ir => ir.Interview)
                    .ThenInclude(iv => iv.InterviewElement)
                        .ThenInclude(ie => ie.QuestionPool)
                            .ThenInclude(qp => qp.MultiChoiceAnswers)
                .Where(resp =>
                    resp.Id == responseId && resp.Interview.OwnerAssessment.Locked == false &&
                        (isUtilityAdmin == true && user.OwnerUtility.Id == resp.Interview.OwnerAssessment.Utility
                        ||
                        resp.Interview.OwnerAssessment.TeamLeaders.Any(x => x.MemberId == user.Id)
                        ||
                        resp.Interview.OwnerAssessment.AssessmentTeam.Any(x => x.MemberId == user.Id)
                    )
                )
                .FirstOrDefaultAsync();
#else
            var questionsAndAnswers = await dbContext.InterviewResponse
                .Include(ir => ir.Interviewers)
                    .ThenInclude(irtm => irtm.Member)
                .Include(ir => ir.InterviewAnswers)
                    .ThenInclude(ia => ia.Answer)
                        .ThenInclude(x => x.ThemesLink)
                            .ThenInclude(x => x.Theme)
                .Where(resp => resp.Id == responseId)
                .FirstOrDefaultAsync();

            // Getting interview
            // Including interview.OwnerAssessment because the activityID and 3-Point rating text are needed.
            var interview = await dbContext.Interview
                .Include(iv => iv.InterviewElement)
                    .ThenInclude(ie => ie.QuestionPool)
                        .ThenInclude(qp => qp.MultiChoiceAnswers)
                .Include(iv => iv.OwnerAssessment)
                .Include(iv => iv.InterviewElement)
                        .ThenInclude(ie => ie.Isf)
                .Include(iv => iv.InterviewElement)
                        .ThenInclude(ie => ie.IsfLevel1)
                .Include(iv => iv.InterviewElement)
                        .ThenInclude(ie => ie.IsfLevel2)
                .Include(iv => iv.InterviewElement)
                .Where(iv => iv.Id == questionsAndAnswers.InterviewId)
                .FirstOrDefaultAsync();
            questionsAndAnswers.Interview = interview;
#endif

            if (questionsAndAnswers == null)
            {
                ScatException.Throw("Cannot find interview response or not authorized", ScatException.ErrorCode.BadRequest);
            }
            questionsAndAnswers.Interview.InterviewElement = questionsAndAnswers.Interview.InterviewElement
                .OrderBy(x => x.PositionInInterview)
                .ToList();

            return questionsAndAnswers;
        }

        private async Task<InterviewSaveResponseOut> SaveResponse(string userEmail, bool isUtilityAdmin, InterviewSaveResponseIn vm, bool isNewResponse)
        {
            // Only interview team leads, members utility admin can edit responses to an interview 

            InterviewResponse interviewResponse = null;

            UserAccount user = dbContext.GetUserAccount(userEmail);

            if (isNewResponse && (vm.InterviewId == null || vm.InterviewResponseId != null)
                ||
                !isNewResponse && (vm.InterviewId != null || vm.InterviewResponseId == null))
            {
                // inconsistent parameters
                return null;
            }

            int ownerUtilityId;

            if (isNewResponse)
            {
                /*
                 * For a new response, we make our life easier by pre-allocating blank answers
                 * for each interview element. Thereafter we just update those rows.
                 * 
                 * When a new question is added to an interview that already has responses, then space
                 * is allocated for the answer on all responses for that interview. This is done in 
                 * UpdateComposition when we find new question added to the interview.
                 */
                var interview = await dbContext.Interview
                    .Include(iv => iv.InterviewElement)
                        .ThenInclude(ie => ie.QuestionPool)
                    .Include(iv => iv.OwnerAssessment)
                    .Where(iv => iv.Id == vm.InterviewId && iv.OwnerAssessment.Locked == false
                        && (isUtilityAdmin == true && user.OwnerUtility.Id == iv.OwnerAssessment.Utility
                            ||
                            iv.OwnerAssessment.TeamLeaders.Any(x => x.MemberId == user.Id)
                            ||
                            iv.OwnerAssessment.AssessmentTeam.Any(x => x.MemberId == user.Id)
                        )
                    )
                    .FirstOrDefaultAsync();

                if (interview == null)
                {
                    ScatException.Throw("Cannot create interview response or not authorized", ScatException.ErrorCode.BadRequest);
                }
                dbContext.Interview.Attach(interview);
                ownerUtilityId = interview.OwnerAssessment.Utility;

                List<InterviewResponseElement> interviewAnswers = new();
                interviewResponse = new()
                {
                    InterviewId = interview.Id,
                    Date = Tools.ScatTime(),
                    Interviewers = CollectResponseTeamMembers(vm.Interviewers),
                    TeamCode = vm.TeamCode,
                    Department = vm.Department,
                    Level = vm.Level,
                    Site = vm.Site,
                    EmployeeType = vm.EmployeeType,
                    GroupName = vm.GroupName,
                    InterviewAnswers = interviewAnswers
                };
                foreach (var interviewElement in interview.InterviewElement)
                {
                    if (QuestionTypes.IsInterviewProper(interviewElement.QuestionPool.Category))
                    {
                        string answerText = "";
                        ActivityConstants.ThreePointScale? rating = null;

                        if (vm.ResponseElements != null)
                        {
                            var vmResponseElement = vm.ResponseElements
                                .Where(x => x.InterviewElementId == interviewElement.Id).FirstOrDefault();

                            if (vmResponseElement != null && !string.IsNullOrEmpty(vmResponseElement.AnswerText))
                            {
                                answerText = vmResponseElement.AnswerText;
                            }
                            if (vmResponseElement != null && vmResponseElement.Rating != null)
                            {
                                rating = MappingProfile.ThreePointScaleTextToEnum(vmResponseElement.Rating);
                            }
                        }
                        InterviewResponseElement responseElement = new()
                        {
                            InterviewResponse = interviewResponse,
                            InterviewElement = interviewElement,
                            Answer = new ThemeTaggable()
                            {
                                Text = answerText,
                            },
                            Rating = rating
                        };
                        interviewAnswers.Add(responseElement);
                    }
                }
                dbContext.InterviewResponse.Add(interviewResponse);
            }
            else
            {
                interviewResponse = await dbContext.InterviewResponse
                .Include(ir => ir.Interviewers)
                .Include(ir => ir.InterviewAnswers)
                    .ThenInclude(ia => ia.Answer)
                .Include(ir => ir.Interview)
                    .ThenInclude(iv => iv.OwnerAssessment)
                .Where(resp =>
                    resp.Id == vm.InterviewResponseId && resp.Interview.OwnerAssessment.Locked == false &&
                        (isUtilityAdmin == true && user.OwnerUtility.Id == resp.Interview.OwnerAssessment.Utility
                        ||
                        resp.Interview.OwnerAssessment.TeamLeaders.Any(x => x.MemberId == user.Id)
                        ||
                        resp.Interview.OwnerAssessment.AssessmentTeam.Any(x => x.MemberId == user.Id)
                    )
                )
                .FirstOrDefaultAsync();

                if (interviewResponse == null)
                {
                    ScatException.Throw("Cannot find interview response or not authorized", ScatException.ErrorCode.BadRequest);
                }

                ownerUtilityId = interviewResponse.Interview.OwnerAssessment.Utility;

                dbContext.InterviewResponse.Attach(interviewResponse);

                List<InterviewResponseTeamMember> newInterviewers = CollectResponseTeamMembers(vm.Interviewers);
                if (!IsSame(interviewResponse.Interviewers, newInterviewers))
                {
                    if (interviewResponse.Interviewers != null)
                    {
                        dbContext.RemoveRange(interviewResponse.Interviewers);
                    }
                    interviewResponse.Interviewers = newInterviewers;
                }


                //interviewResponse.Date is saved only on the initial response
                interviewResponse.TeamCode = vm.TeamCode;
                interviewResponse.Department = vm.Department;
                interviewResponse.Level = vm.Level;
                interviewResponse.Site = vm.Site;
                interviewResponse.EmployeeType = vm.EmployeeType;
                interviewResponse.GroupName = vm.GroupName;
                if (vm.ResponseElements != null)
                {
                    foreach (var dbResponseElement in interviewResponse.InterviewAnswers)
                    {
                        var vmResponseElement = vm.ResponseElements
                            .Where(x => x.InterviewElementId == dbResponseElement.InterviewElementId).FirstOrDefault();
                        if (vmResponseElement != null)
                        {
                            if (vmResponseElement.AnswerText != null)
                            {
                                dbResponseElement.Answer.Text = vmResponseElement.AnswerText;
                            }
                            if (vmResponseElement.Rating != null)
                            {
                                dbResponseElement.Rating = MappingProfile.ThreePointScaleTextToEnum(vmResponseElement.Rating);
                            }
                        }
                    }
                }
            }

            int rows = await dbContext.SaveChangesAsync();

            // Now that answers are saved, and they have IDs we can apply theme tags to the answers
            List<ThemeTagMany> thingsToTag = new();
            foreach (var interviewAnswer in interviewResponse.InterviewAnswers)
            {
                var themeTaggableId = interviewAnswer.Answer.Id;
                var interviewElementId = interviewAnswer.InterviewElementId;

                var vmElement = vm.ResponseElements.FirstOrDefault(x => x.InterviewElementId == interviewElementId);
                if (vmElement != null)
                {
                    var themeTags = vmElement.ThemeTags;
                    if (themeTags == null) themeTags = new();
                    // Now, we want to tag themeTaggableId with themeTags
                    thingsToTag.Add(new ThemeTagMany()
                    {
                        ThemeTaggableId = themeTaggableId,
                        ThemeTags = themeTags
                    });
                }
            }
            await themeRepo.ThemeTagMany(ownerUtilityId, thingsToTag);

            InterviewSaveResponseOut result = new()
            {
                ActivityId = interviewResponse.Interview.OwnerAssessment.Id,
                InterviewId = interviewResponse.InterviewId,
                InterviewResponseId = interviewResponse.Id
            };
            return result;
        }

        private static bool IsSame(List<InterviewResponseTeamMember> list1, List<InterviewResponseTeamMember> list2)
        {
            if ((list1 == null) != (list2 == null)) return false;
            if (list1 == null) return true;
            if (list1.Count != list2.Count) return false;

            foreach (var item in list1)
            {
                if (list2.Where(x => x.MemberId.ToUpper() == item.MemberId.ToUpper())
                    .FirstOrDefault() == null) return false;
            }
            return true;
        }

        public async Task<InterviewSaveResponseOut> SaveNewResponse(string userEmail, bool isUtilityAdmin, InterviewSaveResponseIn vm, bool useFocusGroups)
        {
            return await SaveResponse(userEmail, isUtilityAdmin, vm, true);
        }

        public async Task<InterviewSaveResponseOut> UpdateResponse(string userEmail, bool isUtilityAdmin, InterviewSaveResponseIn vm, bool useFocusGroups)
        {
            return await SaveResponse(userEmail, isUtilityAdmin, vm, false);
        }
    }

}
