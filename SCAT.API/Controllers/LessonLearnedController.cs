using AutoMapper;

using Microsoft.AspNetCore.Mvc;

using SCAT.API.Repositories;
using SCAT.API.Services;
using SCAT.API.ViewModels.LessonLearned;
using SCAT.Domain;

using System.Threading.Tasks;

namespace SCAT.API.Controllers
{
    [ApiController]
    public class LessonLearnedController : Controller
    {
        private const string PREFIX = "/api/LessonLearned";
        private const string CREATE = PREFIX + "/Create";
        private const string UPDATE = PREFIX + "/Update";
        private const string GET_FOR_ACTIVITY = PREFIX + "/ActivityGet/{Id}";
        private const string GET_FOR_REVIEW = PREFIX + "/ReviewGet";
        private const string TAG_CHOICES = PREFIX + "/TagChoices";

        private readonly IMapper mapper;
        private readonly ILessonLearnedRepo llRepo;
        private readonly IActivitySecurityService activitySecurity;

        public LessonLearnedController(IMapper mapper, ILessonLearnedRepo lessonLearnedRepo, IActivitySecurityService activitySecurity)
        {
            this.mapper = mapper;
            this.llRepo = lessonLearnedRepo;
            this.activitySecurity = activitySecurity;
        }

        // Intentionally not restricted to Admins.
        [HttpPost, Route(CREATE)]
        public async Task<IActionResult> Create([FromBody] LLSaveIn vm)
        {
            if (vm.ActivityId == null)
            {
                ScatException.Throw("POST method needs an Activity ID", ScatException.ErrorCode.BadRequest);
            }
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryCreateLessons(HttpContext.User.Identity.Name, isUtilityAdmin, vm.ActivityId??-1);

            var result = await llRepo.Create(HttpContext.User.Identity.Name, isUtilityAdmin, vm);
            var resultVm = mapper.Map<LLSaveOut>(result);
            return Ok(resultVm);
        }

        // Intentionally not restricted to Admins.
        [HttpPut, Route(UPDATE)]
        public async Task<IActionResult> Update([FromBody] LLSaveIn vm)
        {
            if (vm.LessonLearnedId == null)
            {
                ScatException.Throw("PUT method needs an Lesson Learned ID.", ScatException.ErrorCode.BadRequest);
            }
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryUpdateLessons(HttpContext.User.Identity.Name, isUtilityAdmin, vm.LessonLearnedId??-1);

            var result = await llRepo.Update(HttpContext.User.Identity.Name, isUtilityAdmin, vm);
            var resultVm = mapper.Map<LLRetrieveOut>(result);
            return Ok(resultVm);
        }

        // Intentionally not restricted to Admins.
        [HttpGet, Route(GET_FOR_ACTIVITY)]
        public async Task<IActionResult> GetForActivity(int Id)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryReadActivityLessons(HttpContext.User.Identity.Name, isUtilityAdmin, Id);

            var result = await llRepo.GetForActivity(HttpContext.User.Identity.Name, isUtilityAdmin, Id);
            return Ok(result);
        }

        // Intentionally not restricted to Admins.
        [HttpGet, Route(GET_FOR_REVIEW)]
        public async Task<IActionResult> Retrieve()
        {
            var result = await llRepo.GetForReview(HttpContext.User.Identity.Name);
            return Ok(result);
        }

        // Intentionally not restricted to Admins.
        [HttpGet, Route(TAG_CHOICES)]
        public async Task<IActionResult> GetTags()
        {
            var result = await llRepo.GetTags();
            return Ok(result);
        }
    }
}
