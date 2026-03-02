using Microsoft.EntityFrameworkCore;

using SCAT.API.Repositories;
using SCAT.API.ViewModels.MappingProfiles;
using SCAT.Data;
using SCAT.Domain;

using System.IO;
using System.Linq;
using System.Threading.Tasks;

using RT = SCAT.API.Services.Reports.ReportTools;

namespace SCAT.API.Services.Reports
{
    public class ObservationDataExport
    {
        private readonly ScatDbContext dbContext;

        public string ActivityTitle { get; private set; }

        public ObservationDataExport(ScatDbContext dbContext)
        {
            this.dbContext = dbContext;
        }
        public async Task<MemoryStream> RunExport(string userEmail, bool isUtilityAdmin, int activityId)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);
            Assessment asmt = await ActivityRepo.FindActivity(activityId, user, isUtilityAdmin, dbContext);
            if (asmt == null)
            {
                ScatException.Throw("No such activity or not accessible.", ScatException.ErrorCode.BadRequest);
            }
            ActivityTitle = asmt.Title;

            MemoryStream memoryStream = new();
            StreamWriter csv = new(memoryStream);

            var observations = await dbContext.Observation
                .Include(obs => obs.Isf)
                .Include(obs => obs.IsfLevel1)
                .Include(obs => obs.IsfLevel2)
                .Include(obs => obs.Text)
                    .ThenInclude(tt => tt.ThemesLink)
                        .ThenInclude(ttl => ttl.Theme)
                .Where(obs => obs.OwnerAssessmentId == activityId )
                .ToListAsync();

            if (observations.Count == 0)
            {
                ScatException.Throw("There are no observations for this activity.", ScatException.ErrorCode.BadRequest);
            }

            csv.WriteLine(
                "Observation ID," +
                "ISF," +
                "ISF L1 Short," +
                "ISF L1 Long," +
                "ISF L2 Short," +
                "ISF L2 Long," +
                "Team Code," +
                "Summary," +
                "Observation Text," +
                "Rating," +
                "Themes,");

            foreach (var obs in observations)
            {
                string isfName = MappingProfile.IsfName(obs.Isf);
                string isfL1ShortName = MappingProfile.IsfLevel1ShortName(obs.IsfLevel1);
                string isfL1LongName = MappingProfile.IsfLevel1LongName(obs.IsfLevel1);
                string isfL2ShortName = MappingProfile.IsfLevel2ShortName(obs.IsfLevel2);
                string isfL2LongName = MappingProfile.IsfLevel2LongName(obs.IsfLevel2);
                var themes = RT.CollectThemes(obs.Text);

                csv.WriteLine(
                    $"{obs.Id}," +
                    $"{RT.QQ(isfName)}," +
                    $"{RT.QQ(isfL1ShortName)}," +
                    $"{RT.QQ(isfL1LongName)}," +
                    $"{RT.QQ(isfL2ShortName)}," +
                    $"{RT.QQ(isfL2LongName)}," +
                    $"{RT.QQ(obs.TeamCode)}," +
                    $"{RT.QQ(obs.Summary)}," +
                    $"{RT.QQ(obs.Text.Text)}," +
                    $"{obs.Rating}," +
                    $"{themes},");
            }

            csv.Flush();
            return memoryStream;
        }
    }
}
