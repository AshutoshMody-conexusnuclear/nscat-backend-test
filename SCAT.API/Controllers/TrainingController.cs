using AutoMapper;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using SCAT.API.Repositories;
using SCAT.API.ViewModels.Training;
using SCAT.Domain;

using System.Collections.Generic;
using System.Threading.Tasks;

namespace SCAT.API.Controllers
{
    [ApiController]
    
    public class TrainingController : Controller
    {
        private const string PREFIX = "api/Training";
        private const string GETALL = PREFIX + "/GetAll";
        private const string GETFORUSER = PREFIX + "/GetForUser/{email}";
        private const string ADD = PREFIX + "/Add";
        private const string UPDATE = PREFIX + "/Update";
        private const string DELETE = PREFIX + "/Delete";

        private readonly IMapper mapper;
        private readonly ITrainingRepo trainingRepo;

        public TrainingController(IMapper mapper, ITrainingRepo trainingRepo)
        {
            this.mapper = mapper;
            this.trainingRepo = trainingRepo;
        }

        [HttpGet, Route(GETALL)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> GetAll()
        {
            var result = await trainingRepo.GetAll();
            var resultVm = mapper.Map<List<TrainingSessionOutVm>>(result);
            return Ok(resultVm);
        }

        [HttpGet, Route(GETFORUSER)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> GetForUser(string email)
        {
            var result = await trainingRepo.GetForUser(email);
            var resultVm = mapper.Map<List<TrainingSessionOutVm>>(result);
            return Ok(resultVm);
        }

        [HttpPost, Route(ADD)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> Add([FromBody] TrainingSessionAddVm vm)
        {
            var result = await trainingRepo.Add(vm);
            var resultVm = mapper.Map<TrainingSessionOutVm>(result);
            return Ok(resultVm);
        }

        [HttpPut, Route(UPDATE)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> Add([FromBody] TrainingSessionUpdateVm vm)
        {
            var result = await trainingRepo.Update(vm);
            var resultVm = mapper.Map<TrainingSessionOutVm>(result);
            return Ok(resultVm);
        }

        [HttpDelete, Route(DELETE)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> Delete([FromBody] TrainingSessionDeleteVm vm)
        {
            await trainingRepo.Delete(vm);
            return Ok();
        }
    }
}
