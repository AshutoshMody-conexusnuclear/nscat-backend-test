using AutoMapper;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using SCAT.API.Repositories;
using SCAT.API.ViewModels;
using SCAT.API.ViewModels.Utility;
using SCAT.Domain;

using System.Collections.Generic;
using System.Threading.Tasks;

namespace SCAT.API.Controllers
{
    [ApiController]

    public class UtilityController : Controller
    {
        private const string PREFIX = "api/Utility";
        private const string GETALL = PREFIX + "/GetAll";
        private const string GETFORUSER = PREFIX + "/GetForUser";
        private const string ADDNEW = PREFIX + "/Add";
        private const string UPDATE = PREFIX + "/Update";

        private readonly IMapper mapper;
        private readonly IUtilityRepo utilityRepo;

        public UtilityController(IMapper mapper, IUtilityRepo utilityRepo)
        {
            this.mapper = mapper;
            this.utilityRepo = utilityRepo;
        }
        
        [HttpGet, Route(GETALL)]
        public async Task<IActionResult> GetAll()
        {
            var result = await utilityRepo.GetAll();
            var resultVm = mapper.Map<IEnumerable<UtilityListingRspVm>>(result);
            return Ok(resultVm);
        }

        [HttpGet, Route(GETFORUSER)]
        public async Task<IActionResult> GetForUser()
        {
            var result = await utilityRepo.GetForUser(HttpContext.User.Identity.Name);
            var resultVm = mapper.Map<UtilityListingRspVm>(result);
            return Ok(resultVm);
        }

        [HttpPost, Route(ADDNEW)]
        [Authorize(Policy = ClaimStore.CogAdminPolicy)]
        public async Task<IActionResult> Add([FromBody] UtilityAddReqVm vm)
        {
            var result = await utilityRepo.Add(vm);
            var resultVm = mapper.Map<UtilityListingRspVm>(result);
            return Ok(resultVm);
        }

        [HttpPut, Route(UPDATE)]
        [Authorize(Policy = ClaimStore.AnyAdminPolicy)]
        public async Task<IActionResult> Update([FromBody] UtilityChangeReqVm vm)
        {
            (bool isCogAdmin, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            var result = await utilityRepo.Update(HttpContext.User.Identity.Name, isCogAdmin, isUtilityAdmin, vm);
            var resultVm = mapper.Map<UtilityListingRspVm>(result);
            return Ok(resultVm);
        }
    }
}