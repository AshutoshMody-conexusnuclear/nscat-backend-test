using Microsoft.EntityFrameworkCore;

using SCAT.Data;
using SCAT.Domain;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SCAT.API.Repositories
{
    public interface IUserAccountsRepo
    {
        public Task<List<UserAccount>> GetAllUserAccounts();
        public Task<List<UserAccount>> GetEnabledAccounts();
        public Task<List<UserAccount>> GetAllUserAccounts(int utilityId);
        public UserAccount GetByEmail(string email);
    }

    public class UserAccountsRepo : IUserAccountsRepo
    {
        private readonly ScatDbContext dbContext;

        public UserAccountsRepo(ScatDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<List<UserAccount>> GetEnabledAccounts()
        {
            var result = await dbContext.UserAccount
                .Where(x => x.Enabled == true)
                .Include(x => x.OwnerUtility)
                .ToListAsync<UserAccount>();
            return result;
        }

        public async Task<List<UserAccount>> GetAllUserAccounts()
        {
            var result = await dbContext.UserAccount
                .Include(x => x.OwnerUtility)
                .ToListAsync<UserAccount>();
            return result;
        }

        public async Task<List<UserAccount>> GetAllUserAccounts(int utilityId)
        {
            var result = await dbContext.UserAccount
                .Where(x => x.OwnerUtility.Id == utilityId)
                .Include(x => x.OwnerUtility)
                .ToListAsync<UserAccount>();
            return result;
        }

        public UserAccount GetByEmail(string email)
        {
            return dbContext.GetUserAccount(email);
        }
    }
}
