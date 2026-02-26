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
    public class SurveyResponseController : Controller
    {
        private const string PREFIX = "api/SurveyResponse";
        private const string GET = PREFIX + "/GetBlank/{linkGuid}";
        private const string GETCOMMENTS = PREFIX + "/GetComments/{Id}";
        private const string GETTITLE = PREFIX + "/GetTitle/{Id}";
        private const string SAVE = PREFIX + "/Save";

        private readonly ISurveyRepo surveyRepo;
        private readonly IMapper mapper;
        private readonly IActivitySecurityService activitySecurity;

        public SurveyResponseController(ISurveyRepo surveyRepo, IMapper mapper, IActivitySecurityService activitySecurity)
        {
            this.surveyRepo = surveyRepo;
            this.mapper = mapper;
            this.activitySecurity = activitySecurity;
        }

        [HttpGet, Route(GET)]
        [AllowAnonymous]
        public async Task<IActionResult> GetBlank(System.Guid linkGuid)
        {
            var survey = await surveyRepo.GetResponseView(linkGuid);
            if (survey == null)
            {
                return Problem(
                type: "",
                title: "",
                instance: "",
                statusCode: (int)System.Net.HttpStatusCode.NotFound,
                detail: "Not Found");
            }
            var result = mapper.Map<SurveyRespondentRequestOut>(survey);
            MappingProfile.MapCommentFieldRequired(survey.SurveyElement, result.SurveyElements); 
            return Ok(result);
        }

        [HttpPut, Route(SAVE)]
        [AllowAnonymous]
        public async Task<IActionResult> Save([FromBody] SurveyResponseIn vm)
        {
            var surveyResponse = mapper.Map<SurveyResponse>(vm);
            await surveyRepo.SaveResponseFromWeb(surveyResponse);
            return Ok();
        }

        [HttpGet, Route(GETCOMMENTS)]
        // Available to utilty admin, activity team leads and activity team members
        public async Task<IActionResult> GetComments(int Id)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryReadSurvey(HttpContext.User.Identity.Name, isUtilityAdmin, Id);

            var result = await surveyRepo.GetComments(HttpContext.User.Identity.Name, isUtilityAdmin, Id);
            if (result == null)
            {
                return NotFound();
            }
            return Ok(result);
        }

        [HttpGet, Route(GETTITLE)]
        // Available to utilty admin, activity team leads and activity team members
        public async Task<IActionResult> GetSurveyTitle(int Id)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            // Get title is used for writing uploads of responses
            await activitySecurity.TryWriteSurvey(HttpContext.User.Identity.Name, isUtilityAdmin, Id);

            var result = await surveyRepo.GetSurveyTitle(HttpContext.User.Identity.Name, isUtilityAdmin, Id);
            if (result == null)
            { 
                return NotFound();
            }
            return Ok(result);
        }
    }
}

