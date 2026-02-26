using Microsoft.EntityFrameworkCore;

using SCAT.API.Services;
using SCAT.API.ViewModels.MappingProfiles;
using SCAT.API.ViewModels.Training;
using SCAT.Data;
using SCAT.Domain;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SCAT.API.Repositories
{
    public interface ITrainingRepo
    {
        public Task<List<TrainingSession>> GetAll();
        public Task<List<TrainingSession>> GetForUser(string email);
        public Task<TrainingSession> Add(TrainingSessionAddVm vm);
        public Task<TrainingSession> Update(TrainingSessionUpdateVm vm);
        public Task Delete(TrainingSessionDeleteVm vm);
    }

    public class TrainingRepo : ITrainingRepo
    {
        private readonly ScatDbContext dbContext;

        public TrainingRepo(ScatDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<List<TrainingSession>> GetAll()
        {
            return await dbContext.TrainingSession
                .Include(ts => ts.Trainee)
                .ToListAsync();
        }

        public async Task<List<TrainingSession>> GetForUser(string email)
        {
            string normalizedEmail = email.ToUpper();
            return await dbContext.TrainingSession
                .Include(ts => ts.Trainee)
                .Where(ts => ts.Trainee.NormalizedEmail == normalizedEmail)
                .ToListAsync();
        }

        public async Task<TrainingSession> Add(TrainingSessionAddVm vm)
        {
            UserAccount userAccount = dbContext.GetUserAccount(vm.Email);
            dbContext.UserAccount.Attach(userAccount);

            var newItem = new TrainingSession()
            {
                Trainee = userAccount,
                Location = vm.Location,
                Date = vm.Date,
                Role = MappingProfile.TrainingRoleStringToEnum(vm.Role)
            };

            await dbContext.TrainingSession.AddAsync(newItem);
            await dbContext.SaveChangesAsync();
            return newItem;
        }

        public async Task<TrainingSession> Update(TrainingSessionUpdateVm vm)
        {
            var dbItem = await dbContext.TrainingSession
                .Where(ts => ts.Id == vm.Id)
                .FirstOrDefaultAsync();
            if (dbItem == null)
            {
                ScatException.Throw($"Bad training session ID {vm.Id}", ScatException.ErrorCode.NotFound);
            }

            UserAccount userAccount = dbContext.GetUserAccount(vm.Email);
            dbContext.UserAccount.Attach(userAccount);

            dbItem.Trainee = userAccount;
            dbItem.Location = vm.Location;
            dbItem.Date = vm.Date;
            dbItem.Role = MappingProfile.TrainingRoleStringToEnum(vm.Role);

            dbContext.TrainingSession.Update(dbItem);
            await dbContext.SaveChangesAsync();
            return dbItem;
        }

        public async Task Delete(TrainingSessionDeleteVm vm)
        {
            var dbItem = await dbContext.TrainingSession
                .Where(ts => ts.Id == vm.Id)
                .FirstOrDefaultAsync();
            if (dbItem == null)
            {
                ScatException.Throw($"Bad training session ID {vm.Id}", ScatException.ErrorCode.NotFound);
            }

            dbContext.TrainingSession.Remove(dbItem);
            await dbContext.SaveChangesAsync();
        }
    }
}
