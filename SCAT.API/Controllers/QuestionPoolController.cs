using AutoMapper;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using SCAT.API.Repositories;
using SCAT.API.ViewModels;
using SCAT.Domain;

using System.Collections.Generic;
using System.Threading.Tasks;

namespace SCAT.API.Controllers
{
    [ApiController]
    public class QuestionPoolController : Controller
    {
        private const string PREFIX = "api/Question";
        private const string GETALL = PREFIX + "/GetAll";
        private const string GETFORSURVEY = PREFIX + "/GetForSurvey/{Id}";
        private const string GETFORINTEVIEW = PREFIX + "/GetForInterview/{Id}";
        private const string GETFORFOCUSGROUP = PREFIX + "/GetForFocusGroup/{Id}";
        private const string GETONE = PREFIX + "/Get/{Id}";
        private const string ADDONE = PREFIX + "/Add";
        private const string UPDATE = PREFIX + "/Update";
        private const string DEPREC = PREFIX + "/Deprecate";
        private const string PUBLIS = PREFIX + "/Publish";
        private const string DELETE = PREFIX + "/Delete";
        private const string GETMCANSWERS = PREFIX + "/GetStdAnswers";

        private readonly IQuestionPoolRepo questionPoolRepo;
        private readonly IMapper mapper;

        public QuestionPoolController(IQuestionPoolRepo questionPoolRepo, IMapper mapper)
        {
            this.questionPoolRepo = questionPoolRepo;
            this.mapper = mapper;
        }

        [HttpGet, Route(GETALL)]
        [Authorize(Policy = ClaimStore.AnyAdminPolicy)]
        public async Task<IActionResult> GetAll()
        {
            (bool isCogAdmin, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            var result = await questionPoolRepo.GetAllQuestions(HttpContext.User.Identity.Name, isCogAdmin, isUtilityAdmin);
            var resultVm = mapper.Map<IEnumerable<QuestionPoolRspVm>>(result);
            return Ok(resultVm);
        }

        [HttpGet, Route(GETFORINTEVIEW)]
        [HttpGet, Route(GETFORFOCUSGROUP)]
        // No security policy. Access is handled by the repo logic.
        public async Task<IActionResult> GetForInterview(int Id)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            var result = await questionPoolRepo.GetForInterview(HttpContext.User.Identity.Name, isUtilityAdmin, Id);
            var resultVm = mapper.Map<IEnumerable<QuestionPoolRspVm>>(result);
            return Ok(resultVm);
        }

        [HttpGet, Route(GETFORSURVEY)]
        // No security policy. Access is handled by the repo logic.
        public async Task<IActionResult> GetForSurvey(int Id)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            var result = await questionPoolRepo.GetForSurvey(HttpContext.User.Identity.Name, isUtilityAdmin, Id);
            var resultVm = mapper.Map<IEnumerable<QuestionPoolRspVm>>(result);
            return Ok(resultVm);
        }

        [HttpGet, Route(GETONE)]
        [Authorize(Policy = ClaimStore.AnyAdminPolicy)]
        public async Task<IActionResult> Get(int Id)
        {
            (bool isCogAdmin, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            var result = await questionPoolRepo.GetById(HttpContext.User.Identity.Name, isCogAdmin, isUtilityAdmin, Id);
            var resultVm = mapper.Map<QuestionPoolRspVm>(result);
            return Ok(resultVm);
        }

        [HttpPost, Route(ADDONE)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> Add([FromBody] QuestionPoolReqVm vm)
        {
            (bool isCogAdmin, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            var result = await questionPoolRepo.Insert(HttpContext.User.Identity.Name, isCogAdmin, isUtilityAdmin, vm);
            var resultVm = mapper.Map<QuestionPoolRspVm>(result);
            return Ok(resultVm);
        }

        [HttpPut, Route(UPDATE)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> Update([FromBody] QuestionPoolReqVm vm)
        {
            (bool isCogAdmin, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            var result = await questionPoolRepo.Update(HttpContext.User.Identity.Name, isCogAdmin, isUtilityAdmin, vm.QuestionPoolId, vm);
            var resultVm = mapper.Map<QuestionPoolRspVm>(result);
            return Ok(resultVm);
        }

        [HttpPut, Route(DEPREC)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> Deprecate([FromBody] QuestionPoolSettingDepreciateIn vm)
        {
            (bool isCogAdmin, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            var result = await questionPoolRepo.Deprecate(HttpContext.User.Identity.Name, isCogAdmin, isUtilityAdmin, vm.QuestionPoolId, vm.Setting);
            var resultVm = mapper.Map<QuestionPoolRspVm>(result);
            return Ok(resultVm);
        }

        [HttpPut, Route(PUBLIS)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> Publish([FromBody] QuestionPoolIdIn vm)
        {
            (bool isCogAdmin, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            var result = await questionPoolRepo .Publish(HttpContext.User.Identity.Name, isCogAdmin, isUtilityAdmin, vm.QuestionPoolId);
            var resultVm = mapper.Map<QuestionPoolRspVm>(result);
            return Ok(resultVm);
        }

        [HttpDelete, Route(DELETE)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> Delete([FromBody] QuestionPoolIdIn vm)
        {
            (bool isCogAdmin, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await questionPoolRepo.Delete(HttpContext.User.Identity.Name, isCogAdmin, isUtilityAdmin, vm.QuestionPoolId);
            return Ok();
        }

        [HttpGet, Route(GETMCANSWERS)]
        public async Task<IActionResult> GetMultiChoiceStdAnswers()
        {
            var result = await questionPoolRepo.GetDefaultAnswers(HttpContext.User.Identity.Name);
            var resultVm = mapper.Map<IEnumerable<MultiChoiceSelectionVm>>(result);
            return Ok(resultVm);
        }
    }
}
