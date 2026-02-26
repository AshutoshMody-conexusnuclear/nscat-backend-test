using AutoMapper;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using SCAT.API.Repositories;
using SCAT.API.ViewModels;
using SCAT.API.ViewModels.Isf;
using SCAT.Domain;

using System.Collections.Generic;
using System.Threading.Tasks;

namespace SCAT.API.Controllers
{
    [ApiController]

    public class IsfController : Controller
    {
        private const string PREFIX = "api/Isf";
        private const string GETALL = PREFIX + "/GetAll";
        private const string ADDNEW = PREFIX + "/Add";
        private const string UPDATE = PREFIX + "/Update";

        private readonly IMapper mapper;
        private readonly IIsfRepo isfRepo;

        public IsfController(IMapper mapper, IIsfRepo isfRepo)
        {
            this.mapper = mapper;
            this.isfRepo = isfRepo;
        }

        [HttpGet, Route(GETALL)]
        public async Task<IActionResult> GetAll()
        {
            var result = await isfRepo.GetAll();
            return Ok(mapper.Map<IEnumerable<IsfRspVm>>(result));
        }

        [HttpPost, Route(ADDNEW)]
        [Authorize(Policy = ClaimStore.CogAdminPolicy)]
        public async Task<IActionResult> Add([FromBody] IsfAddReqVm vm)
        {
            var isf = mapper.Map<Isf>(vm);
            await isfRepo.Add(isf);
            return Ok();
        }

        [HttpPut, Route(UPDATE)]
        [Authorize(Policy = ClaimStore.CogAdminPolicy)]
        public async Task<IActionResult> Update([FromBody] IsfUpdateReqVm vm)
        {
            await isfRepo.Update(vm);
            return Ok();
        }
    }
}
