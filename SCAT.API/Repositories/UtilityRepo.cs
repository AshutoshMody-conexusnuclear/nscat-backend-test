using Microsoft.EntityFrameworkCore;

using SCAT.API.Services;
using SCAT.API.ViewModels;
using SCAT.API.ViewModels.Utility;
using SCAT.Data;
using SCAT.Domain;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SCAT.API.Repositories
{
    public interface IUtilityRepo
    {
        public Task<List<Utility>> GetAll();
        public Task<Utility> GetForUser(string userEmail);
        public Task<Utility> Add(UtilityAddReqVm vm);
        public Task<Utility> Update(string userEmail, bool isCogAdmin, bool isUtilityAdmin, UtilityChangeReqVm vm);
    }

    public class UtilityRepo : IUtilityRepo
    {

        private readonly ScatDbContext dbContext;

        public UtilityRepo(ScatDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<List<Utility>> GetAll()
        {
            var result = await dbContext.Utility
                .Include(u => u.Isf)
                .ToListAsync();
            return result;
        }

        public async Task<Utility> GetForUser(string userEmail)
        {
            var user = dbContext.GetUserAccount(userEmail);
            var result = await dbContext.Utility
                .Include(u => u.Isf)
                .Where(u => u.Id == user.OwnerUtility.Id)
                .FirstOrDefaultAsync();
            return result;
        }

        public async Task<Utility> Add(UtilityAddReqVm vm)
        {
            var existingUtility = await dbContext.Utility.FirstOrDefaultAsync(u => u.ShortName == vm.ShortName);
            if (existingUtility != null)
            {
                ScatException.Throw("Utility already exists", ScatException.ErrorCode.BadRequest);
            }

            var existingIsf = await dbContext.Isf.FirstOrDefaultAsync(isf => isf.Name == vm.PreferredIsfName);
            if (existingIsf == null)
            {
                ScatException.Throw("ISF does not exist", ScatException.ErrorCode.BadRequest);
            }

            Utility newUtility = new()
            {
                IsfId = existingIsf.Id,
                LongName = vm.LongName,
                ShortName = vm.ShortName,
                RatingNegativeLabel = vm.RatingNegativeLabel,
                RatingNeutralLabel = vm.RatingNeutralLabel,
                RatingPositiveLabel = vm.RatingPositiveLabel
            };
            SetMissingRatingLabels(newUtility);

            dbContext.Utility.Add(newUtility);

            // Adding default standard answers until this feature is implemented in the UI.
            dbContext.StandardAnswers.Add(new StandardAnswers() { OwnerUtility = newUtility, Text = "Strongly Disagree", Position = 1, Value = 1 });
            dbContext.StandardAnswers.Add(new StandardAnswers() { OwnerUtility = newUtility, Text = "Disagree", Position = 2, Value = 2 });
            dbContext.StandardAnswers.Add(new StandardAnswers() { OwnerUtility = newUtility, Text = "Somewhat Disagree", Position = 3, Value = 3 });
            dbContext.StandardAnswers.Add(new StandardAnswers() { OwnerUtility = newUtility, Text = "Neutral", Position = 4, Value = 4 });
            dbContext.StandardAnswers.Add(new StandardAnswers() { OwnerUtility = newUtility, Text = "Somewhat Agree", Position = 5, Value = 5 });
            dbContext.StandardAnswers.Add(new StandardAnswers() { OwnerUtility = newUtility, Text = "Agree", Position = 6, Value = 6 });
            dbContext.StandardAnswers.Add(new StandardAnswers() { OwnerUtility = newUtility, Text = "Strongly Agree", Position = 7, Value = 7 });
            dbContext.StandardAnswers.Add(new StandardAnswers() { OwnerUtility = newUtility, Text = "N/A", Position = 8, Value = 0 }); 
            await dbContext.SaveChangesAsync();

            newUtility.Isf = existingIsf;
            return newUtility;
        }

        public async Task<Utility> Update(string userEmail, bool isCogAdmin, bool isUtilityAdmin, UtilityChangeReqVm vm)
        {
            /*
             * Update is done by Utility ID
             * The utility ID cannot be set to an existing short name
             */
            var dbUtility = await dbContext.Utility.FirstOrDefaultAsync(u => u.Id == vm.UtilityId);
            if (dbUtility == null)
            {
                ScatException.Throw("Utility does not exist", ScatException.ErrorCode.BadRequest);
            }

            if (!isCogAdmin)
            {
                var user = dbContext.GetUserAccount(userEmail);
                if (!isUtilityAdmin || user.OwnerUtility.Id != dbUtility.Id)
                {
                    ScatException.Throw("Only COG Admin or Utility Admin can update a utility", ScatException.ErrorCode.BadRequest);
                }
            }

            if (vm.ShortName != null && vm.ShortName != string.Empty)
            {
                var utlityForShortName = await dbContext.Utility.FirstOrDefaultAsync(u => u.ShortName == vm.ShortName);
                if (utlityForShortName != null && utlityForShortName.Id != vm.UtilityId)
                {
                    // This short name is in use for another utility
                    ScatException.Throw("ShortName already taken", ScatException.ErrorCode.BadRequest);
                }
            }

            var existingIsf = await dbContext.Isf.FirstOrDefaultAsync(isf => isf.Name == vm.PreferredIsfName);
            if (existingIsf == null)
            {
                ScatException.Throw("ISF does not exist", ScatException.ErrorCode.BadRequest);
            }

            dbContext.Attach(dbUtility);

            if (!string.IsNullOrEmpty(vm.ShortName))
            {
                dbUtility.ShortName = vm.ShortName;
            }

            if (!string.IsNullOrEmpty(vm.LongName))
            {
                dbUtility.LongName = vm.LongName;
            }
            dbUtility.IsfId = existingIsf.Id;

            dbUtility.RatingNegativeLabel = vm.RatingNegativeLabel;
            dbUtility.RatingNeutralLabel = vm.RatingNeutralLabel;
            dbUtility.RatingPositiveLabel = vm.RatingPositiveLabel;
            SetMissingRatingLabels(dbUtility);

            await dbContext.SaveChangesAsync();

            dbUtility.Isf = existingIsf;
            return dbUtility;
        }

        public static void SetMissingRatingLabels(Utility utility)
        {
            if (string.IsNullOrEmpty(utility.RatingNegativeLabel))
            {
                utility.RatingNegativeLabel = ActivityConstants.NegativeLabel;
            }
            if (string.IsNullOrEmpty(utility.RatingNeutralLabel))
            {
                utility.RatingNeutralLabel = ActivityConstants.NeutralLabel;
            }
            if (string.IsNullOrEmpty(utility.RatingPositiveLabel))
            {
                utility.RatingPositiveLabel = ActivityConstants.PositiveLabel;
            }
        }
    }
}



