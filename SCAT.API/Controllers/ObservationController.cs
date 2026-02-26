using AutoMapper;

using Microsoft.AspNetCore.Mvc;

using SCAT.API.Repositories;
using SCAT.API.Services;
using SCAT.API.ViewModels.Observations;
using SCAT.Domain;

using System.Threading.Tasks;

namespace SCAT.API.Controllers
{
    [ApiController]
    public class ObservationController : Controller
    {
        private const string PREFIX = "/api/Observation";
        private const string CREATE = PREFIX + "/Create";
        private const string UPDATE = PREFIX + "/Update";
        private const string GET_FOR_ACTIVITY = PREFIX + "/ActivityGet/{Id}";

        private readonly IMapper mapper;
        private readonly IObservationRepo observationRepo;
        private readonly IActivitySecurityService activitySecurity;

        public ObservationController(IMapper mapper, IObservationRepo observationRepo, IActivitySecurityService activitySecurity)
        {
            this.mapper = mapper;
            this.observationRepo = observationRepo;
            this.activitySecurity = activitySecurity;
        }

        // Intentionally not restricted to Admins.
        [HttpPost, Route(CREATE)]
        public async Task<IActionResult> Create([FromBody] ObservationSaveIn vm)
        {
            if (vm.ActivityId == null)
            {
                ScatException.Throw("POST method needs an Activity ID", ScatException.ErrorCode.BadRequest);
            }

            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryCreateObservation(HttpContext.User.Identity.Name, isUtilityAdmin, vm.ActivityId??-1);

            var result = await observationRepo.Create(HttpContext.User.Identity.Name, isUtilityAdmin, vm);
            var resultVm = mapper.Map<ObservationSaveOut>(result);
            resultVm.ActivityId = (int)vm.ActivityId;
            return Ok(resultVm);
        }

        // Intentionally not restricted to Admins.
        [HttpPut, Route(UPDATE)]
        public async Task<IActionResult> Update([FromBody] ObservationSaveIn vm)
        {
            if (vm.ObservationId == null)
            {
                ScatException.Throw("PUT method needs an Observation ID.", ScatException.ErrorCode.BadRequest);
            }

            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryUpdateObservation(HttpContext.User.Identity.Name, isUtilityAdmin, vm.ObservationId??-1);

            var result = await observationRepo.Update(HttpContext.User.Identity.Name, isUtilityAdmin, vm);
            return Ok(result);
        }

        // Intentionally not restricted to Admins.
        [HttpGet, Route(GET_FOR_ACTIVITY)]
        public async Task<IActionResult> GetForActivity(int Id)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryReadObservation(HttpContext.User.Identity.Name, isUtilityAdmin, Id);

            var result = await observationRepo.GetForActivity(HttpContext.User.Identity.Name, isUtilityAdmin, Id);
            return Ok(result);
        }
    }
}
