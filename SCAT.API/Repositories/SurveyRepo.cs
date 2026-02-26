using Microsoft.EntityFrameworkCore;

using SCAT.API.Controllers;
using SCAT.API.Services;
using SCAT.API.ViewModels.MappingProfiles;
using SCAT.API.ViewModels.Survey;
using SCAT.Data;
using SCAT.Domain;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SCAT.API.Repositories
{
    public interface ISurveyRepo
    {
        /*
         * Composition Methods
         */
        public Task<Survey> GetComposerView(string userEmail, bool isUtilityAdmin, int surveyID);
        public Task<Survey> CreateNewComposition(string userEmail, bool isUtilityAdmin, SurveyCreateBlankIn surveyVm);
        public Task<Survey> UpdateComposition(string userEmail, bool isUtilityAdmin, SurveyComposeIn surveyVm);
        public Task<Guid> GetLinkGuid(string userEmail, bool isUtilityAdmin, int surveyID, bool allowTeamLeads, bool allowTeamMembers);
        public Task SetEndDate(string userEmail, bool isUtilityAdmin, int surveyId, DateTime endDate);

        /*
         * Response Methods
         */
        public Task<Survey> GetResponseView(Guid surveyGuid);
        public Task SaveResponseFromWeb(SurveyResponse surveyResp);
        public Task SaveResponseFromScan(SurveyResponse surveyResp);

        /*
         * Review Methods
         */
        public Task<SurveyCommentsOut> GetComments(string userEmail, bool isUtilityAdmin, int surveyId);
        public Task<SurveyTitleOut> GetSurveyTitle(string userEmail, bool isUtilityAdmin, int surveyId);
    }

    public class SurveyRepo : ISurveyRepo
    {
        private readonly ScatDbContext dbContext;
        private readonly IIsfReverseLookup isfLookup;

        public SurveyRepo(ScatDbContext dbContext, IIsfReverseLookup isfLookup)
        {
            this.dbContext = dbContext;
            this.isfLookup = isfLookup;
        }

        public async Task<Survey> GetComposerView(string userEmail, bool isUtilityAdmin, int surveyId)
        {
            /*
             * Survey composer is accessible to utility admin of activity owner utility 
             * and activity team leaders
             */
            UserAccount user = dbContext.GetUserAccount(userEmail);

            var result = await dbContext.Survey
                .Include(survey => survey.OwnerAssessment)
                .Include(survey => survey.SurveyElement)
                    .ThenInclude(x => x.Isf)
                .Include(survey => survey.SurveyElement)
                    .ThenInclude(x => x.IsfLevel1)
                .Include(survey => survey.SurveyElement)
                    .ThenInclude(x => x.IsfLevel2)
                .Include(survey => survey.SurveyElement)
                    .ThenInclude(surveyElement => surveyElement.QuestionPool)
                        .ThenInclude(qpool => qpool.MultiChoiceAnswers)
                .Where(survey =>
                    survey.Id == surveyId
                    && survey.OwnerAssessment.Locked == false
                    &&
                        (isUtilityAdmin == true && user.OwnerUtility.Id == survey.OwnerAssessment.Utility
                        ||
                        survey.OwnerAssessment.TeamLeaders.Any(x => x.MemberId == user.Id)))
                .FirstOrDefaultAsync();

            if (result == null)
            {
                ScatException.Throw("No such survey or not authorized", ScatException.ErrorCode.NotFound);
            }

            if (result != null && result.SurveyElement != null)
            {
                result.SurveyElement = result.SurveyElement
                    .OrderBy(o => o.PositionInSurvey)
                    .ToList();
                foreach (var se in result.SurveyElement)
                {
                    if (se.QuestionPool != null && se.QuestionPool.MultiChoiceAnswers != null)
                    {
                        se.QuestionPool.MultiChoiceAnswers =
                            se.QuestionPool.MultiChoiceAnswers.OrderBy(x => x.ChoicePosition).ToList();
                    }
                }
            }
            return result;
        }

        /*
         * GetLinkGuid is also used as a general way to check access rights to a survey.
         */
        public async Task<Guid> GetLinkGuid(string userEmail, bool isUtilityAdmin, int surveyID, bool allowTeamLeads, bool allowTeamMembers)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            var guid = await dbContext.Survey
                .Where(survey =>
                    survey.Id == surveyID && survey.OwnerAssessment.Locked == false && (
                        isUtilityAdmin == true && survey.OwnerAssessment.Utility == user.OwnerUtility.Id
                        ||
                            (allowTeamLeads == true && survey.OwnerAssessment.TeamLeaders.Any(x => x.MemberId == user.Id)
                            ||
                            allowTeamMembers == true && survey.OwnerAssessment.AssessmentTeam.Any(x => x.MemberId == user.Id))))
                .Select(survey => survey.LinkGuid)
                .FirstOrDefaultAsync();

            if (guid == Guid.Empty)
            {
                ScatException.Throw("Survey not found or not accessible", ScatException.ErrorCode.BadRequest);
            }
            return guid;
        }

        public async Task<Survey> CreateNewComposition(string userEmail, bool isUtilityAdmin, SurveyCreateBlankIn surveyVm)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            /*
             * Survey composer is accessible to utility admin of activity owner utility 
             * and activity team leaders
             */
            Assessment asmt = await dbContext.Assessment
                .Where(asmt =>
                    asmt.Id == surveyVm.ActivityId && asmt.Locked == false &&
                        (isUtilityAdmin == true && user.OwnerUtility.Id == asmt.Utility
                        ||
                        asmt.TeamLeaders.Any(x => x.MemberId == user.Id)))
                .FirstOrDefaultAsync();
            if (asmt == null)
            {
                ScatException.Throw("Activity not found or not accessible", ScatException.ErrorCode.BadRequest);
            }

            Survey newSurvey = new();

            newSurvey.OwnerAssessment = asmt;
            dbContext.Assessment.Attach(newSurvey.OwnerAssessment);

            newSurvey.Author = user;
            dbContext.UserAccount.Attach(newSurvey.Author);

            newSurvey.LinkGuid = Guid.NewGuid();

            SurveyComposeIn surveyComposeIn = new();
            surveyComposeIn.Title = surveyVm.Title;
            newSurvey.SurveyElement = await CopyVmToSurvey(surveyComposeIn, newSurvey);

            await dbContext.Survey.AddAsync(newSurvey);

            asmt.OwnedSurvey = newSurvey;
            await dbContext.SaveChangesAsync();

            return newSurvey;
        }

        public async Task<Survey> UpdateComposition(string userEmail, bool isUtilityAdmin, SurveyComposeIn vm)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            /*
             * Survey composer is accessible to utility admin of activity owner utility 
             * and activity team leaders
             */
            var dbSurvey = await dbContext.Survey
                .Include(survey => survey.OwnerAssessment)
                .Include(survey => survey.SurveyElement)
                    .ThenInclude(ie => ie.QuestionPool)
                .Where(survey =>
                    survey.Id == vm.SurveyId && survey.OwnerAssessment.Locked == false &&
                        (isUtilityAdmin == true && user.OwnerUtility.Id == survey.OwnerAssessment.Utility
                        ||
                        survey.OwnerAssessment.TeamLeaders.Any(x => x.MemberId == user.Id)))
                .FirstOrDefaultAsync();

            if (dbSurvey == null)
            {
                ScatException.Throw("Survey not found or not accessible", ScatException.ErrorCode.NotFound);
            }

            dbContext.Survey.Attach(dbSurvey);

            dbSurvey.Title = vm.Title;
            dbSurvey.Header = vm.Header;
            dbSurvey.Footer = vm.Footer;
            dbSurvey.EndDate = vm.EndDate;

            /*
             * The survey may already have responses, so we must be careful when adding new questions
             * to not disturb existing questions, otherwise responses may become orphaned or may be cascade deleted.
             * With surveys this would be counter to the survey business process, but we try to be correct anyway.
             * If item in VM is in DB, then update DB with any changes from VM
             * if item in VM is not in DB, then add to DB
             * If item in DB is not in VM the remove from DB - this will cascade delete responses too.
             */
            dbContext.SurveyElement.RemoveRange(dbSurvey.SurveyElement
                .Where(x => x.ElementType == SurveyElementType.TextBlock));

            /*
             * The main purpose of newQuestionPoolIds is to prevent dbContext.SurveyElement.Update on an item 
             * that was already added by dbContext.SurveyElement.Add, which has been seen to happen when the UI
             * had such a bug (i.e. it sent the same qustion twice).
             */
            List<int> newQuestionPoolIds = new();
            int position = 0;
            foreach (var vmItem in vm.SurveyElements)
            {
                if (vmItem.ElementType == MappingProfile.QuestionDescriminator)
                {
                    var dbItem = dbSurvey.SurveyElement
                        .Where(se => se.ElementType == SurveyElementType.Question && se.QuestionPool.Id == vmItem.QuestionPoolId)
                        .FirstOrDefault();
                    if (dbItem != null)
                    {
                        var alreadyAdded = newQuestionPoolIds.Where(id => id == dbItem.QuestionPool.Id).FirstOrDefault() != 0;
                        if (!alreadyAdded)
                        {
                            // vmItem is in DB, so just update dbItem with the updatable things
                            dbItem.PositionInSurvey = ++position;
                            dbItem.Mandatory = vmItem.Mandatory;
                            dbItem.CommentPromptFlags = vmItem.CommentFieldRequired;
                            await SetIsf(vmItem, dbItem);
                            dbContext.SurveyElement.Update(dbItem);
                        }
                    }
                    else
                    {
                        // vmItem is not DB, so create a new one
                        QuestionPool qp = await dbContext.QuestionPool
                            .FirstOrDefaultAsync(qp => qp.Id == vmItem.QuestionPoolId);
                        if (qp == null)
                        {
                            ScatException.Throw("Cannot find question in question pool", ScatException.ErrorCode.BadRequest);
                        }

                        var alreadyAdded = newQuestionPoolIds.Where(id => id == qp.Id).FirstOrDefault() != 0;
                        if (!alreadyAdded)
                        {
                            dbContext.QuestionPool.Attach(qp);
                            var newSurveyElement = new SurveyElement
                            {
                                SurveyId = dbSurvey.Id,
                                PositionInSurvey = ++position,
                                ElementType = SurveyElementType.Question,
                                QuestionPool = qp,
                                Mandatory = vmItem.Mandatory,
                                TextBlock = string.Empty,
                                CommentPromptFlags = vmItem.CommentFieldRequired
                            };
                            await SetIsf(vmItem, newSurveyElement);
                            dbContext.SurveyElement.Add(newSurveyElement);
                            newQuestionPoolIds.Add(qp.Id);
                        }
                    }
                }
                else if (vmItem.ElementType == MappingProfile.TextBlockDescriminator)
                {
                    var newSurveyElement = new SurveyElement
                    {
                        SurveyId = dbSurvey.Id,
                        PositionInSurvey = ++position,
                        ElementType = SurveyElementType.TextBlock,
                        QuestionPool = null,
                        Mandatory = false,
                        IsfId = null,
                        IsfLevel1Id = null,
                        IsfLevel2Id = null,
                        TextBlock = vmItem.TextBlock,
                        TextBlockCategory = MappingProfile.QuestionTypeStringToEnum(vmItem.CategoryName),
                        CommentPromptFlags = 0
                    };
                    dbContext.SurveyElement.Add(newSurveyElement);
                }
            }
            // If item in DB is not in VM the remove from DB
            foreach (var dbItem in dbSurvey.SurveyElement
                .Where(x => x.ElementType == SurveyElementType.Question))
            {
                var vmItem = vm.SurveyElements
                    .Where(vmse => vmse.ElementType == MappingProfile.QuestionDescriminator && vmse.QuestionPoolId == dbItem.QuestionPool.Id)
                    .FirstOrDefault();
                if (vmItem == null)
                {
                    dbContext.SurveyElement.Remove(dbItem);
                }
            }

            await dbContext.SaveChangesAsync();
            return dbSurvey;
        }

        private async Task<List<SurveyElement>> CopyVmToSurvey(SurveyComposeIn surveyVm, Survey dbSurvey)
        {
            dbSurvey.Title = surveyVm.Title;
            dbSurvey.Header = surveyVm.Header;
            dbSurvey.Footer = surveyVm.Footer;
            dbSurvey.EndDate = surveyVm.EndDate;

            List<SurveyElement> elementList = new();
            int positionInSurvey = 0;
            int vmElementCount = surveyVm.SurveyElements == null ? 0 : surveyVm.SurveyElements.Count;
            for (int vmElementIx = 0; vmElementIx < vmElementCount; ++vmElementIx)
            {
                var surveyElementVm = surveyVm.SurveyElements.ElementAt(vmElementIx);
                SurveyElementType elementType =
                    surveyElementVm.ElementType == MappingProfile.QuestionDescriminator ?
                    SurveyElementType.Question :
                    SurveyElementType.TextBlock;

                if (elementType == SurveyElementType.Question)
                {
                    QuestionPool qp = await dbContext.QuestionPool
                        .FirstOrDefaultAsync(qp => qp.Id == surveyElementVm.QuestionPoolId);
                    if (qp == null)
                    {
                        ScatException.Throw("Cannot find question in question pool", ScatException.ErrorCode.BadRequest);
                    }
                    dbContext.QuestionPool.Attach(qp);

                    SurveyElement newSurveyElement = new()
                    {
                        SurveyId = dbSurvey.Id,
                        PositionInSurvey = ++positionInSurvey,
                        ElementType = elementType,
                        QuestionPool = qp,
                        Mandatory = surveyElementVm.Mandatory,
                        TextBlock = string.Empty,
                        CommentPromptFlags = surveyElementVm.CommentFieldRequired
                    };
                    await SetIsf(surveyElementVm, newSurveyElement);
                    elementList.Add(newSurveyElement);

                }
                else if (elementType == SurveyElementType.TextBlock)
                {
                    elementList.Add(new SurveyElement
                    {
                        SurveyId = dbSurvey.Id,
                        PositionInSurvey = ++positionInSurvey,
                        ElementType = elementType,
                        QuestionPool = null,
                        Mandatory = false,
                        IsfId = null,
                        IsfLevel1Id = null,
                        IsfLevel2Id = null,
                        TextBlock = surveyElementVm.TextBlock,
                        TextBlockCategory = MappingProfile.QuestionTypeStringToEnum(surveyElementVm.CategoryName),
                        CommentPromptFlags = 0
                    });
                }
            }
            return elementList;
        }

        private async Task SetIsf(SurveyComposeIn.SurveyComposeElementIn srcItem, SurveyElement destItem)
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

        public async Task SetEndDate(string userEmail, bool isUtilityAdmin, int surveyId, DateTime endDate)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            var dbSurvey = await dbContext.Survey
                .Include(survey => survey.OwnerAssessment)
                .Where(survey =>
                    survey.Id == surveyId && survey.OwnerAssessment.Locked == false &&
                        (isUtilityAdmin == true && user.OwnerUtility.Id == survey.OwnerAssessment.Utility
                        ||
                        survey.OwnerAssessment.TeamLeaders.Any(x => x.MemberId == user.Id)))
                .FirstOrDefaultAsync();

            if (dbSurvey == null)
            {
                ScatException.Throw("Not found or not accessible", ScatException.ErrorCode.NotFound);
            }

            dbContext.Survey.Attach(dbSurvey);

            dbSurvey.EndDate = endDate;
            await dbContext.SaveChangesAsync();
        }

        public async Task<Survey> GetResponseView(Guid surveyGuid)
        {
            Survey result = null;
            result = await dbContext.Survey
                .Where(survey => survey.LinkGuid == surveyGuid)
                .Include(survey => survey.SurveyElement)
                .ThenInclude(surveyElement => surveyElement.QuestionPool)
                .ThenInclude(qpool => qpool.MultiChoiceAnswers)
                .FirstOrDefaultAsync();

            if (result == null)
            {
                return null;
            }

            if (result.SurveyElement != null)
            {
                result.SurveyElement = result.SurveyElement
                    .OrderBy(o => o.PositionInSurvey)
                    .ToList();
                foreach (var se in result.SurveyElement)
                {
                    if (se.QuestionPool != null && se.QuestionPool.MultiChoiceAnswers != null)
                    {
                        se.QuestionPool.MultiChoiceAnswers =
                            se.QuestionPool.MultiChoiceAnswers.OrderBy(x => x.ChoicePosition).ToList();
                    }
                }
            }

            return result;
        }

        public async Task<SurveyTitleOut> GetSurveyTitle(string userEmail, bool isUtilityAdmin, int surveyId)
        {
            var survey = await dbContext.Survey
                            .Include(s => s.OwnerAssessment)
                            .Where(s => s.Id == surveyId)
                            .Select(s => new SurveyTitleOut()
                            {
                                ActivityId = s.OwnerAssessment.Id,
                                SurveyId = surveyId,
                                Title = s.Title
                            })
                            .FirstOrDefaultAsync();
            if (survey == null)
            {
                ScatException.Throw("Cannot find survey or not authorized", ScatException.ErrorCode.BadRequest);
            }
            return survey;
        }


        public async Task<SurveyCommentsOut> GetComments(string userEmail, bool isUtilityAdmin, int surveyId)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            var survey = await dbContext.Survey
                .Include(s => s.OwnerAssessment)
                .Include(s => s.SurveyElement)
                    .ThenInclude(s => s.QuestionPool)
                .Where(s => s.Id == surveyId && s.OwnerAssessment.Locked == false
                    && (
                        isUtilityAdmin == true && user.OwnerUtility.Id == s.OwnerAssessment.Utility
                        ||
                        s.OwnerAssessment.TeamLeaders.Any(x => x.MemberId == user.Id)
                        ||
                        s.OwnerAssessment.AssessmentTeam.Any(x => x.MemberId == user.Id))
                    )
                .FirstOrDefaultAsync();
            if (survey == null)
            {
                ScatException.Throw("Cannot find survey or not authorized", ScatException.ErrorCode.BadRequest);
            }

            var responseIds = dbContext.SurveyResponse
                .Where(r => r.SurveyId == surveyId)
                .Select(r => r.Id)
                .ToList();

            // Key is SurveyResponseElement.SurveyElementId, value is a ResponseElement which collects the comments.
            Dictionary<int, SurveyCommentsOut.ResponseElement> commentsOnQuestion = new();

            SurveyCommentsOut result = new();
            result.SurveyId = surveyId;
            result.Title = survey.Title;
            result.ActivityId = survey.OwnerAssessment.Id;

            foreach (var responseId in responseIds)
            {
                var response = await dbContext.SurveyResponse
                   .Where(response => response.Id == responseId)
                   .Include(response => response.Comment)
                        .ThenInclude(response => response.ThemesLink)
                            .ThenInclude(ttl => ttl.Theme)
                   .Include(response => response.SurveyAnswers)
                        .ThenInclude(answer => answer.Comment)
                            .ThenInclude(comment => comment.ThemesLink)
                                .ThenInclude(ttl => ttl.Theme)
                   .FirstOrDefaultAsync();

                if (response == null) continue;

                /* 
                 * For each survey question of the specified survey (surveyId)
                 * collect comments for that question from all responses
                 */

                // Get the main survey comment
                if (response.Comment != null && !String.IsNullOrEmpty(response.Comment.Text))
                {
                    result.SurveyComments.Add(new SurveyCommentsOut.Comment()
                    {
                        ThemeTaggableId = response.Comment.Id,
                        CommentText = response.Comment.Text,
                        ThemeTags = response.Comment.ThemesLink.Select(theme => theme.Theme.Text).ToList()
                    });
                }

                if (response.SurveyAnswers == null) continue;

                // Get the per-question survey comments
                foreach (var answer in response.SurveyAnswers)
                {
                    if (answer.Comment != null && !String.IsNullOrEmpty(answer.Comment.Text))
                    {
                        SurveyCommentsOut.ResponseElement entry = commentsOnQuestion.GetValueOrDefault(answer.SurveyElementId);
                        if (entry == null)
                        {
                            entry = new SurveyCommentsOut.ResponseElement();
                            var surveyElement = survey.SurveyElement.FirstOrDefault(e => e.Id == answer.SurveyElementId);
                            entry.PositionInSurvey = surveyElement.PositionInSurvey;
                            entry.QuestionText = surveyElement.QuestionPool.QuestionText;
                            commentsOnQuestion.Add(answer.SurveyElementId, entry);
                        }
                        entry.QuestionComments.Add(new SurveyCommentsOut.Comment()
                        {
                            ThemeTaggableId = answer.Comment.Id,
                            CommentText = answer.Comment.Text,
                            ThemeTags = answer.Comment.ThemesLink.Select(theme => theme.Theme.Text).ToList()
                        });
                    }
                }
            }

            var values = commentsOnQuestion.Values.ToList();
            values.Sort((a, b) => a.PositionInSurvey.CompareTo(b.PositionInSurvey));
            result.ElementComments = values;

            return result;
        }

        public async Task SaveResponseFromWeb(SurveyResponse surveyResp)
        {
            ConsistencyCheck(surveyResp);
            StripEmptyComments(surveyResp);
            await dbContext.SurveyResponse.AddAsync(surveyResp);
            await dbContext.SaveChangesAsync();
        }

        public async Task SaveResponseFromScan(SurveyResponse surveyResp)
        {
            StripEmptyComments(surveyResp);
            await dbContext.SurveyResponse.AddAsync(surveyResp);
            await dbContext.SaveChangesAsync();
        }

        private static void StripEmptyComments(SurveyResponse surveyResp)
        {
            if (surveyResp.Comment != null && string.IsNullOrEmpty(surveyResp.Comment.Text))
            {
                surveyResp.Comment = null;
            }
            foreach (var answer in surveyResp.SurveyAnswers)
            {
                if (answer.Comment != null && string.IsNullOrEmpty(answer.Comment.Text))
                {
                    answer.Comment = null;
                }
            }
        }

        /*
         * Consistency Checks
         * The save is done by an un-authenticated user, so we do some consistency checks.
         */
        private void ConsistencyCheck(SurveyResponse surveyResp)
        {
            // Ensure survey linkGuid is valid
            var survey = dbContext.Survey
                .Where(s => s.LinkGuid == surveyResp.LinkGuid)
                .FirstOrDefault();
            if (survey == null)
            {
                ScatException.Throw("Not found or not accessible", ScatException.ErrorCode.NotFound);
            }
            surveyResp.SurveyId = survey.Id;

            // Check End Date
            var surveyEndDate = survey.EndDate.Date;
            var now = Tools.ScatTime().Date;
            if (surveyEndDate.CompareTo(now) < 0)
            {
                ScatException.Throw("The survey has closed.", ScatException.ErrorCode.BadRequest);
            }
        }
    }
}
