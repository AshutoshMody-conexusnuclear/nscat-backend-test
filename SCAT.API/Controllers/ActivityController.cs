using AutoMapper;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using SCAT.API.Repositories;
using SCAT.API.ViewModels.Activity;
using SCAT.Domain;

using System.Threading.Tasks;

namespace SCAT.API.Controllers
{
    [ApiController]
    public class ActivityController : Controller
    {
        private const string ACTIVITY = "/api/Activity";
        private const string CREATE = ACTIVITY + "/Create";
        private const string GET_TITLES = ACTIVITY + "/GetTitles";
        private const string GET = ACTIVITY + "/Get/{Id}";

        private const string GET_PROPERTIES = ACTIVITY + "/GetProperties/{Id}";
        private const string SET_PROPERTIES = ACTIVITY + "/SetProperties";
        private const string SAVE_TEAM_MEMBER = ACTIVITY + "/SaveTeamMember";
        private const string REMOVE_TEAM_MEMBER = ACTIVITY + "/RemoveTeamMember";
        private const string SET_LOCK = ACTIVITY + "/SetLockStatus";

        private readonly IMapper mapper;
        private readonly IActivityRepo activityRepo;

        public ActivityController(IMapper mapper, IActivityRepo activityRepo)
        {
            this.mapper = mapper;
            this.activityRepo = activityRepo;
        }

        // Intentionally not restricted to Admins.
        // Non-admin team members and leaders should be able to access.
        [HttpGet, Route(GET_TITLES)]
        public async Task<IActionResult> GetTitles()
        {
            (bool isCogAdmin, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            var result = await activityRepo.GetTitles(HttpContext.User.Identity.Name, isCogAdmin, isUtilityAdmin);
            return Ok(result);
        }

        // Intentionally not restricted to Admins.
        [HttpGet, Route(GET)]
        public async Task<IActionResult> Get(int Id)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            var result = await activityRepo.Get(HttpContext.User.Identity.Name, isUtilityAdmin, Id);
            return Ok(result);
        }

        // Intentionally not restricted to Admins.
        [HttpGet, Route(GET_PROPERTIES)]
        public async Task<IActionResult> GetProperties(int Id)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            var result = await activityRepo.GetProperties(HttpContext.User.Identity.Name, isUtilityAdmin, Id);
            return Ok(result);
        }

        [HttpPut, Route(SET_PROPERTIES)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> SetProperties([FromBody] ActivityProperitesIn vm)
        {
            await activityRepo.SetProperties(HttpContext.User.Identity.Name, true, vm);
            return Ok();
        }

        [HttpPost, Route(CREATE)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> CreateNew([FromBody] NewActivityIn vm)
        {
            var result = await activityRepo.CreateNew(HttpContext.User.Identity.Name, vm);
            var resultVm = mapper.Map<ActivityTitleOut>(result);
            return Ok(resultVm);
        }

        // Intentionally not restricted to Admins.
        [HttpPut, Route(SAVE_TEAM_MEMBER)]
        public async Task<IActionResult> SaveTeamMember([FromBody] ActivityTeamMemberSaveIn vm)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activityRepo.SaveTeamMember(HttpContext.User.Identity.Name, isUtilityAdmin, vm);
            return Ok(vm);
        }

        // Intentionally not restricted to Admins.
        [HttpPut, Route(REMOVE_TEAM_MEMBER)]
        public async Task<IActionResult> RemoveTeamMember([FromBody] ActivityTeamMemberRemoveIn vm)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activityRepo.RemoveTeamMember(HttpContext.User.Identity.Name, isUtilityAdmin, vm);
            return Ok();
        }

        [HttpPut, Route(SET_LOCK)]
        [Authorize(Policy = ClaimStore.AnyAdminPolicy)]
        public async Task<IActionResult> SetLock([FromBody] ActivityLockIn vm)
        {
            (bool isCogAdmin, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activityRepo.SetLock(HttpContext.User.Identity.Name, isCogAdmin, isUtilityAdmin, vm.ActivityId, vm.ActivityLocked);
            return Ok();
        }
    }
}
