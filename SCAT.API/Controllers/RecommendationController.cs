using AutoMapper;

using Microsoft.AspNetCore.Mvc;

using SCAT.API.Repositories;
using SCAT.API.Services;
using SCAT.API.ViewModels.Recommendation;
using SCAT.Domain;

using System.Collections.Generic;
using System.Threading.Tasks;

namespace SCAT.API.Controllers
{
    [ApiController]
    public class RecommendationController : Controller
    {
        private const string PREFIX = "/api/Recommendation";
        private const string CREATE = PREFIX + "/Create";
        private const string GET = PREFIX + "/Get/{Id}";
        private const string FINDING_CHOICES = PREFIX + "/FindingChoices";
        private const string UPDATE = PREFIX + "/Update";

        private readonly IMapper mapper;
        private readonly IRecommendationRepo recommendationRepo;
        private readonly IActivitySecurityService activitySecurity;

        public RecommendationController(IMapper mapper, IRecommendationRepo recommendationRepo, IActivitySecurityService activitySecurity)
        {
            this.mapper = mapper;
            this.recommendationRepo = recommendationRepo;
            this.activitySecurity = activitySecurity;
        }

        [HttpGet, Route(FINDING_CHOICES)]
        public IActionResult FindingChoices()
        {
            return Ok(new List<string>()
            {
                ActivityConstants.RecommendationFindingStrength,
                ActivityConstants.RecommendationFindingWeakness,
                ActivityConstants.RecommendationFindingNegativeObservation,
                ActivityConstants.RecommendationFindingPositiveObservation,
                ActivityConstants.RecommendationFindingGeneralObservation
            });
        }

        // Intentionally not restricted to Admins.
        [HttpGet, Route(GET)]
        public async Task<IActionResult> Get(int Id)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryReadRecommendation(HttpContext.User.Identity.Name, isUtilityAdmin, Id);

            var result = await recommendationRepo.Get(HttpContext.User.Identity.Name, isUtilityAdmin, Id);
            return Ok(result);
        }

        // Intentionally not restricted to Admins.
        [HttpPost, Route(CREATE)]
        public async Task<IActionResult> Create([FromBody] RecommendationCreateIn vm)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryCreateRecommendation(HttpContext.User.Identity.Name, isUtilityAdmin, vm.ActivityId);

            var result = await recommendationRepo.Create(HttpContext.User.Identity.Name, isUtilityAdmin, vm);
            var resultVm = mapper.Map<RecommendationCreateOut>(result);
            return Ok(resultVm);
        }

        // Intentionally not restricted to Admins.
        [HttpPut, Route(UPDATE)]
        public async Task<IActionResult> Update([FromBody] RecommendationSaveIn vm)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryUpdateRecommendation(HttpContext.User.Identity.Name, isUtilityAdmin, vm.RecommendationId);

            var result = await recommendationRepo.Update(HttpContext.User.Identity.Name, isUtilityAdmin, vm);
            return Ok(result);
        }
    }
}
