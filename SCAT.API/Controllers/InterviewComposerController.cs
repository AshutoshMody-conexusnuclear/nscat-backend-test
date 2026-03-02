using AutoMapper;

using Microsoft.AspNetCore.Mvc;

using SCAT.API.Repositories;
using SCAT.API.Services;
using SCAT.API.ViewModels.Interview;
using SCAT.Domain;

using System.Threading.Tasks;

namespace SCAT.API.Controllers
{
    [ApiController]
    public class InterviewComposerController : Controller
    {
        private const string IV = "/api/Interview";
        private const string IVGET = IV + "/Get/{Id}";
        private const string IVSAVE = IV + "/Save";

        private const string FG = "/api/FocusGroup";
        private const string FGGET = FG + "/Get/{Id}";
        private const string FGSAVE = FG + "/Save";

        private readonly IInterviewRepo interviewRepo;
        private readonly IMapper mapper;
        private readonly IActivitySecurityService activitySecurity;

        public InterviewComposerController(IInterviewRepo interviewRepo, IMapper mapper, IActivitySecurityService activitySecurity)
        {
            this.interviewRepo = interviewRepo;
            this.mapper = mapper;
            this.activitySecurity = activitySecurity;
        }

        // Intentionally not restricted to Utility Admin
        [HttpGet, Route(IVGET)]
        [HttpGet, Route(FGGET)]
        public async Task<IActionResult> GetComposerView(int Id)
        {
            bool useFocusGroups = HttpContext.Request.Path.Value.StartsWith(FG);
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryReadInterview(HttpContext.User.Identity.Name, isUtilityAdmin, Id, useFocusGroups);

            var interview = await interviewRepo.GetComposerView(HttpContext.User.Identity.Name, isUtilityAdmin, Id, useFocusGroups);
            var interviewVm = mapper.Map<InterviewComposeOut>(interview);
            return Ok(interviewVm);
        }

        // Intentionally not restricted to Utility Admin
        [HttpPut, Route(IVSAVE)]
        [HttpPut, Route(FGSAVE)]
        public async Task<IActionResult> Save([FromBody] InterviewComposeIn vm)
        {
            bool useFocusGroups = HttpContext.Request.Path.Value.StartsWith(FG);
            if (vm.InterviewId == null)
            {
                ScatException.Throw("PUT method must receive an interview ID.", ScatException.ErrorCode.BadRequest);
            }
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryWriteInterview(HttpContext.User.Identity.Name, isUtilityAdmin, vm.InterviewId??-1, useFocusGroups);

            var interview = await interviewRepo.UpdateComposition(HttpContext.User.Identity.Name, isUtilityAdmin, vm);
            var interviewVm = mapper.Map<InterviewTitleOut>(interview);
            return Ok(interviewVm);
        }

        // Intentionally not restricted to Utility Admin
        [HttpPost, Route(IVSAVE)]
        [HttpPost, Route(FGSAVE)]
        public async Task<IActionResult> CreateNew([FromBody] InterviewComposeIn vm)
        {
            bool useFocusGroups = HttpContext.Request.Path.Value.StartsWith(FG);
            if (vm.ActivityId == null)
            {
                ScatException.Throw("POST method needs an Activity ID", ScatException.ErrorCode.BadRequest);
            }
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryCreateInterview(HttpContext.User.Identity.Name, isUtilityAdmin, vm.ActivityId ?? -1, useFocusGroups);

            var interview = await interviewRepo.SaveNewComposition(HttpContext.User.Identity.Name, isUtilityAdmin, vm, useFocusGroups);
            var interviewVm = mapper.Map<InterviewTitleOut>(interview);
            return Ok(interviewVm);
        }
    }
}