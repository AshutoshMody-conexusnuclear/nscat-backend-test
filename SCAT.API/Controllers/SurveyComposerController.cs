using AutoMapper;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using SCAT.API.Repositories;
using SCAT.API.Services;
using SCAT.API.ViewModels.MappingProfiles;
using SCAT.API.ViewModels.Survey;
using SCAT.Domain;

using System.Threading.Tasks;

namespace SCAT.API.Controllers
{
    [ApiController]
    public class SurveyComposerController : Controller
    {
        private const string PREFIX = "api/Survey";

        private const string GET = PREFIX + "/Get/{Id}";
        private const string SAVE = PREFIX + "/Save";
        private const string CREATE = PREFIX + "/CreateEmpty";
        private const string ENDDATE = PREFIX + "/SetEndDate";
        private const string GETLINK = PREFIX + "/GetLinkGuid/{Id}";

        private readonly ISurveyRepo surveyRepo;
        private readonly IMapper mapper;

        public SurveyComposerController(ISurveyRepo surveyRepo, IMapper mapper)
        {
            this.surveyRepo = surveyRepo;
            this.mapper = mapper;
        }

        [HttpGet, Route(GET)]
        // Available to utilty admin and activity team leads
        public async Task<IActionResult> GetSurvey(int Id)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            var result = await surveyRepo.GetComposerView(HttpContext.User.Identity.Name, isUtilityAdmin, Id);
            var resultVm = mapper.Map<SurveyComposeOut>(result);
            MappingProfile.MapCommentFieldRequired(result.SurveyElement, resultVm.SurveyElements); 
            return Ok(resultVm);
        }

        [HttpGet, Route(GETLINK)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> GetLinkGuid(int Id)
        {
            SurveyGuidRspVm result = new();
            result.Id = Id;
            result.LinkGuid = await surveyRepo.GetLinkGuid(HttpContext.User.Identity.Name, true, Id, false, false);
            return Ok(result);
        }

        [HttpPut, Route(SAVE)]
        // Available to utilty admin and activity team leads
        public async Task<IActionResult> Save([FromBody] SurveyComposeIn vm)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            var survey = await surveyRepo.UpdateComposition(HttpContext.User.Identity.Name, isUtilityAdmin, vm);
            var surveyVm = mapper.Map<SurveyTitleOut>(survey);
            return Ok(surveyVm);
        }

        [HttpPost, Route(CREATE)]
        // Available to utilty admin and activity team leads
        public async Task<IActionResult> CreateNew([FromBody] SurveyCreateBlankIn vm)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            var survey = await surveyRepo.CreateNewComposition(HttpContext.User.Identity.Name, isUtilityAdmin, vm);
            var surveyVm = mapper.Map<SurveyTitleOut>(survey);
            return Ok(surveyVm);
        }

        [HttpPut, Route(ENDDATE)]
        // Available to utilty admin and activity team leads
        public async Task<IActionResult> SetEndDate([FromBody] SurveySetEndDateIn vm)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await surveyRepo.SetEndDate(HttpContext.User.Identity.Name, isUtilityAdmin, vm.SurveyId, vm.EndDate);
            return Ok();
        }
    }
}

