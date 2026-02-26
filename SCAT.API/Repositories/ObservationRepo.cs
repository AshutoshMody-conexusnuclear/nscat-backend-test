using Microsoft.EntityFrameworkCore;

using SCAT.API.Services;
using SCAT.API.ViewModels.MappingProfiles;
using SCAT.API.ViewModels.Observations;
using SCAT.Data;
using SCAT.Domain;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SCAT.API.Repositories
{
    public interface IObservationRepo
    {
        public Task<Observation> Create(string userEmail, bool isUtilityAdmin, ObservationSaveIn vm);
        public Task<ObservationOut> Update(string userEmail, bool isUtilityAdmin, ObservationSaveIn vm);
        public Task<List<ObservationOut>> GetForActivity(string userEmail, bool isUtilityAdmin, int activityId);
    }

    public class ObservationRepo : IObservationRepo
    {
        private readonly ScatDbContext dbContext;
        private readonly IThemeRepo themeRepo;
        private readonly IIsfReverseLookup isfReverseLookup;

        public ObservationRepo(ScatDbContext dbContext, IThemeRepo themeRepo, IIsfReverseLookup isfReverseLookup)
        {
            this.dbContext = dbContext;
            this.themeRepo = themeRepo;
            this.isfReverseLookup = isfReverseLookup;
        }

        public async Task<Observation> Create(string userEmail, bool isUtilityAdmin, ObservationSaveIn vm)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            var asmt = await ActivityRepo.FindActivity((int)vm.ActivityId, user, isUtilityAdmin, dbContext);
            if (asmt == null || asmt.Locked)
            {
                ScatException.Throw("No such activity or access denied", ScatException.ErrorCode.BadRequest);
            }

            int? isfId = await isfReverseLookup.GetIsfNameId(vm.IsfId, vm.IsfName);
            int? level1Id = await isfReverseLookup.GetIsfLevel1Id(isfId, vm.IsfLevel1LongName, vm.IsfLevel1ShortName);
            int? level2Id = await isfReverseLookup.GetIsfLevel2Id(isfId, level1Id, vm.IsfLevel2LongName, vm.IsfLevel2ShortName);

            var newObservation = new Observation()
            {
                TeamCode = vm.TeamCode,
                Summary = vm.Summary,
                Text = new ThemeTaggable()
                {
                    Text = vm.Text,
                },
                OwnerAssessmentId = (int)vm.ActivityId,
                Rating = MappingProfile.ThreePointScaleTextToEnum(vm.Rating),
                IsfId = isfId,
                IsfLevel1Id = level1Id, 
                IsfLevel2Id = level2Id,
            };
            dbContext.Observation.Add(newObservation);
            await dbContext.SaveChangesAsync();

            // Now that observation is saved, we can apply theme tags to the observation ID
            await themeRepo.ThemeTagOne(asmt.Utility, newObservation.Text.Id, vm.ThemeTags);

            return newObservation;
        }

        public async Task<ObservationOut> Update(string userEmail, bool isUtilityAdmin, ObservationSaveIn vm)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            int? isfId = await isfReverseLookup.GetIsfNameId(vm.IsfId, vm.IsfName);
            int? level1Id = await isfReverseLookup.GetIsfLevel1Id(isfId, vm.IsfLevel1LongName, vm.IsfLevel1ShortName);
            int? level2Id = await isfReverseLookup.GetIsfLevel2Id(isfId, level1Id, vm.IsfLevel2LongName, vm.IsfLevel2ShortName);

            var dbObservation = await dbContext.Observation
                .Include(obs => obs.OwnerAssessment)
                .Include(obs => obs.Text)
                .Where(obs => obs.Id == vm.ObservationId && obs.OwnerAssessment.Locked == false && 
                (
                    obs.OwnerAssessment.Utility == user.OwnerUtility.Id && isUtilityAdmin == true
                    ||
                    obs.OwnerAssessment.TeamLeaders.Any(atl => atl.MemberId == user.Id)
                    ||
                    obs.OwnerAssessment.AssessmentTeam.Any(atl => atl.MemberId == user.Id))
                )
                .FirstOrDefaultAsync();

            if (dbObservation == null)
            {
                ScatException.Throw("No such activity or access denied", ScatException.ErrorCode.BadRequest);
            }
            dbObservation.TeamCode = vm.TeamCode;
            dbObservation.Summary = vm.Summary;
            dbObservation.Text.Text = vm.Text;
            dbObservation.Rating = MappingProfile.ThreePointScaleTextToEnum(vm.Rating);
            dbObservation.IsfId = isfId;
            dbObservation.IsfLevel1Id = level1Id;
            dbObservation.IsfLevel2Id = level2Id;

            dbContext.Update(dbObservation);
            await dbContext.SaveChangesAsync();

            await themeRepo.ThemeTagOne(dbObservation.OwnerAssessment.Utility, dbObservation.Text.Id,  vm.ThemeTags);

            var result = await dbContext.Observation
                .Include(obs => obs.Text)
                    .ThenInclude(x => x.ThemesLink)
                        .ThenInclude(x => x.Theme)
                .Where(obs => obs.Id == vm.ObservationId)
                .Select(obs => new ObservationOut()
                {
                    ActivityId = obs.OwnerAssessmentId,
                    ObservationId = obs.Id,
                    TeamCode = obs.TeamCode ?? string.Empty,
                    Summary = obs.Summary ?? string.Empty,
                    Text = obs.Text.Text ?? string.Empty,
                    ThemeTags = obs.Text.ThemesLink.Select(tl => tl.Theme.Text).ToList(),
                    Rating = MappingProfile.EnumToString(obs.Rating),
                    IsfId = MappingProfile.IsfId(obs.Isf),
                    IsfName = MappingProfile.IsfName(obs.Isf),
                    IsfLevel1Id = MappingProfile.IsfLevelId(obs.IsfLevel1),
                    IsfLevel1ShortName = MappingProfile.IsfLevel1ShortName(obs.IsfLevel1),
                    IsfLevel1LongName = MappingProfile.IsfLevel1LongName(obs.IsfLevel1),
                    IsfLevel2Id = MappingProfile.IsfLevelId(obs.IsfLevel2),
                    IsfLevel2ShortName = MappingProfile.IsfLevel2ShortName(obs.IsfLevel2),
                    IsfLevel2LongName = MappingProfile.IsfLevel2LongName(obs.IsfLevel2),
                })
                .FirstOrDefaultAsync();

            return result;
        }

        public async Task<List<ObservationOut>> GetForActivity(string userEmail, bool isUtilityAdmin, int activityId)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            var result = await dbContext.Observation
                .Include(obs => obs.OwnerAssessment)
                .Include(obs => obs.Text)
                    .ThenInclude(x => x.ThemesLink)
                        .ThenInclude(x => x.Theme)
                .Where(obs => obs.OwnerAssessmentId == activityId && obs.OwnerAssessment.Locked == false && (
                    obs.OwnerAssessment.Utility == user.OwnerUtility.Id && isUtilityAdmin == true
                    ||
                    obs.OwnerAssessment.TeamLeaders.Any(atl => atl.MemberId == user.Id)
                    ||
                    obs.OwnerAssessment.AssessmentTeam.Any(atl => atl.MemberId == user.Id))
                )
                .Select(obs => new ObservationOut()
                {
                    ActivityId = obs.OwnerAssessmentId,
                    ObservationId = obs.Id,
                    TeamCode = obs.TeamCode ?? string.Empty,
                    Summary = obs.Summary ?? string.Empty,
                    Text = obs.Text.Text ?? string.Empty,
                    ThemeTags = obs.Text.ThemesLink.Select(tl => tl.Theme.Text).ToList(),
                    Rating = MappingProfile.EnumToString(obs.Rating),
                    IsfId = MappingProfile.IsfId(obs.Isf),
                    IsfName = MappingProfile.IsfName(obs.Isf),
                    IsfLevel1Id = MappingProfile.IsfLevelId(obs.IsfLevel1),
                    IsfLevel1ShortName = MappingProfile.IsfLevel1ShortName(obs.IsfLevel1),
                    IsfLevel1LongName = MappingProfile.IsfLevel1LongName(obs.IsfLevel1),
                    IsfLevel2Id = MappingProfile.IsfLevelId(obs.IsfLevel2),
                    IsfLevel2ShortName = MappingProfile.IsfLevel2ShortName(obs.IsfLevel2),
                    IsfLevel2LongName = MappingProfile.IsfLevel2LongName(obs.IsfLevel2),
                })
                .ToListAsync();

            return result;
        }
    }
}
