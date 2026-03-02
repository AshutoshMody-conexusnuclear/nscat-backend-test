using AutoMapper;

using Microsoft.AspNetCore.Mvc;

using SCAT.API.Repositories;
using SCAT.API.Services;
using SCAT.API.ViewModels.Interview;
using SCAT.API.ViewModels.MappingProfiles;
using SCAT.Domain;

using System.Linq;
using System.Threading.Tasks;

namespace SCAT.API.Controllers
{
    [ApiController]
    public class InterviewResponseController : Controller
    {
        private const string IV = "/api/InterviewResponse";
        private const string IVGET_BLANK = IV + "/GetBlank/{interviewId}";
        private const string IVSAVE_NEW= IV + "/SaveNew";
        private const string IVGET_RESPONSE = IV + "/GetResponse/{responseId}";
        private const string IVSAVE_UPDATE = IV + "/SaveUpdate";

        private const string FG = "/api/FocusGroupResponse";
        private const string FGGET_BLANK = FG + "/GetBlank/{interviewId}";
        private const string FGSAVE_NEW = FG + "/SaveNew";
        private const string FGGET_RESPONSE = FG + "/GetResponse/{responseId}";
        private const string FGSAVE_UPDATE = FG + "/SaveUpdate";

        private readonly IInterviewRepo interviewRepo;
        private readonly IMapper mapper;
        private readonly IActivitySecurityService activitySecurity;

        public InterviewResponseController(IInterviewRepo interviewRepo, IMapper mapper, IActivitySecurityService activitySecurity)
        {
            this.interviewRepo = interviewRepo;
            this.mapper = mapper;
            this.activitySecurity = activitySecurity;
        }

        [HttpGet, Route(IVGET_BLANK)]
        [HttpGet, Route(FGGET_BLANK)]
        public async Task<IActionResult> GetBlankResponse(int interviewId)
        {
            bool useFocusGroups = HttpContext.Request.Path.Value.StartsWith(FG);
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryReadInterview(HttpContext.User.Identity.Name, isUtilityAdmin, interviewId, useFocusGroups);

            var result = await interviewRepo.GetBlankResponse(HttpContext.User.Identity.Name, isUtilityAdmin, interviewId, useFocusGroups);
            var resultVm = mapper.Map<InterviewResponseOut>(result);
            MappingProfile.AddDemographicChoices(result, resultVm);

            // Filter out the demographic questions to help UI.
            var pass = MappingProfile.EnumToString(QuestionType.Interview);
            resultVm.QuestionsAndAnswers = resultVm.QuestionsAndAnswers.Where(x => x.CategoryName == pass).ToList();
            return Ok(resultVm);
        }

        [HttpGet, Route(IVGET_RESPONSE)]
        [HttpGet, Route(FGGET_RESPONSE)]
        public async Task<IActionResult> GetResponse(int responseId)
        {
            bool useFocusGroups = HttpContext.Request.Path.Value.StartsWith(FG);
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryReadInterviewResponse(HttpContext.User.Identity.Name, isUtilityAdmin, responseId, useFocusGroups);

            var result = await interviewRepo.GetResponse(HttpContext.User.Identity.Name, isUtilityAdmin, responseId, useFocusGroups);
            var resultVm = mapper.Map<InterviewResponseOut>(result);
            MappingProfile.AddDemographicChoices(result.Interview, resultVm);

            // Filter out the demographic questions to help UI.
            var pass = MappingProfile.EnumToString(QuestionType.Interview);
            resultVm.QuestionsAndAnswers = resultVm.QuestionsAndAnswers.Where(x => x.CategoryName == pass).ToList();
            return Ok(resultVm);
        }

        [HttpPost, Route(IVSAVE_NEW)]
        [HttpPost, Route(FGSAVE_NEW)]
        public async Task<IActionResult> SaveNew([FromBody] InterviewSaveResponseIn vm)
        {
            if (vm.InterviewId == null)
            {
                ScatException.Throw("POST method must receive an interview ID.", ScatException.ErrorCode.BadRequest);
            }
            bool useFocusGroups = HttpContext.Request.Path.Value.StartsWith(FG);
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryCreateInterviewResponse(HttpContext.User.Identity.Name, isUtilityAdmin, vm.InterviewId??-1, useFocusGroups);

            var x = await interviewRepo.SaveNewResponse(HttpContext.User.Identity.Name, isUtilityAdmin, vm, useFocusGroups);
            return Ok(x);
        }

        [HttpPut, Route(IVSAVE_UPDATE)]
        [HttpPut, Route(FGSAVE_UPDATE)]
        public async Task<IActionResult> SaveUpdate([FromBody] InterviewSaveResponseIn vm)
        {
            if (vm.InterviewResponseId == null)
            {
                ScatException.Throw("PUT method must receive an interview response ID.", ScatException.ErrorCode.BadRequest);
            }
            bool useFocusGroups = HttpContext.Request.Path.Value.StartsWith(FG);
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryUpdateInterviewResponse(HttpContext.User.Identity.Name, isUtilityAdmin, vm.InterviewResponseId??-1, useFocusGroups);

            var x = await interviewRepo.UpdateResponse(HttpContext.User.Identity.Name, isUtilityAdmin, vm, useFocusGroups);
            return Ok(x);
        }
    }
}