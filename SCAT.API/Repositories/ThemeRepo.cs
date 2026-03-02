using Microsoft.EntityFrameworkCore;

using SCAT.API.Services;
using SCAT.Data;
using SCAT.Domain;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SCAT.API.Repositories
{
    public class ThemeTagMany
    {
        public int ThemeTaggableId { get; set; }
        public List<string> ThemeTags { get; set; }
    }

    public interface IThemeRepo
    {
        public Task<List<Theme>> GetAll(string userEmail);
        public Task<List<Theme>> GetForActivity(string userEmail, bool isUtilityAdmin, int activityId);
        public Task AddMany(string userEmail, List<string> themes);
        public Task ThemeTagOne(int ownerUtilityId, int taggableId, List<string> themeTags);
        public Task ThemeTagMany(int ownerUtiltyId, List<ThemeTagMany> thingsToTag);
        public Task ThemeTagMany(string userEmail, bool isUtilityAdmin, int activityId, List<ThemeTagMany> thingsToTag);
        public Task Rename(string userEmail, string oldName, string newName);
        public Task Consolidate(string userEmail, List<string> oldNames, string newName);
        public Task<List<Theme>> Delete (string userEmail, List<string> oldNames);
    }

    public class ThemeRepo : IThemeRepo
    {
        private readonly ScatDbContext dbContext;

        public ThemeRepo(ScatDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<List<Theme>> GetAll(string userEmail)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            return await dbContext.Theme
                .Where(theme => theme.OwnerUtilityId == user.OwnerUtility.Id)
                .ToListAsync();
        }

        public async Task<List<Theme>> GetForActivity(string userEmail, bool isUtilityAdmin, int activityId)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            var asmt = await ActivityRepo.FindActivity(activityId, user, isUtilityAdmin, dbContext);
            if (asmt == null)
            {
                ScatException.Throw("Cannot find activity or not authorized", ScatException.ErrorCode.BadRequest);
            }

            return await dbContext.Theme
                .Where(theme => theme.OwnerUtilityId == asmt.Utility)
                .ToListAsync();
        }

        public async Task AddMany(string userEmail, List<string> vmThemes)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail); 
            dbContext.Utility.Attach(user.OwnerUtility);

            foreach (var vmThemeText in vmThemes)
            {
                var theTheme = await dbContext.Theme.FirstOrDefaultAsync(theme =>
                        theme.OwnerUtilityId == user.OwnerUtility.Id &&
                        theme.Text == vmThemeText);
                if (theTheme == null)
                {
                    theTheme = new()
                    {
                        OwnerUtilityId = user.OwnerUtility.Id,
                        Text = vmThemeText
                    };

                    dbContext.Theme.Add(theTheme);
                }
            }
            await dbContext.SaveChangesAsync();
        }

        public async Task ThemeTagMany(int ownerUtilityId, List<ThemeTagMany> thingsToTag)
        {
            if (thingsToTag == null)
            {
                ScatException.Throw("Missing parameters (thingsToTag)", ScatException.ErrorCode.MissingParameters);
            }

            /* Add all new themes from the incomming request */
            Dictionary<string, Theme> localThemes = new();
            bool needsSaving = false;
            foreach (var item in thingsToTag)
            {
                foreach (var vmThemeText in item.ThemeTags)
                {
                    if (!localThemes.ContainsKey(vmThemeText))
                    {
                        var theTheme = await dbContext.Theme.FirstOrDefaultAsync(theme =>
                                theme.OwnerUtilityId == ownerUtilityId &&
                                theme.Text == vmThemeText);
                        if (theTheme == null)
                        {
                            theTheme = new()
                            {
                                OwnerUtilityId = ownerUtilityId,
                                Text = vmThemeText
                            };
                            await dbContext.Theme.AddAsync(theTheme);
                            needsSaving = true;
                        }
                        localThemes.Add(vmThemeText, theTheme);
                    }
                }
            }
            if (needsSaving)
            {
                await dbContext.SaveChangesAsync();
            }
            needsSaving = false;

            foreach (var item in thingsToTag)
            {
                var old = await dbContext.ThemeTaggableLink.Where(x => x.ThemeTaggableId == item.ThemeTaggableId).ToListAsync();
                if (old != null && old.Count > 0)
                {
                    dbContext.ThemeTaggableLink.RemoveRange(old);
                    needsSaving = true;
                }

                var distinctThemeList = item.ThemeTags.Distinct();
                foreach (var vmThemeText in distinctThemeList)
                {
                    var theTheme = localThemes[vmThemeText];
                    await dbContext.ThemeTaggableLink.AddAsync(new ThemeTaggableLink()
                    {
                        ThemeId = theTheme.Id,
                        ThemeTaggableId = item.ThemeTaggableId
                    });
                    needsSaving = true;
                }
            }
            if (needsSaving)
            {
                await dbContext.SaveChangesAsync();
            }
        }

        public async Task ThemeTagMany(string userEmail, bool isUtilityAdmin, int activityId, List<ThemeTagMany> thingsToTag)
        {
            UserAccount user = dbContext.GetUserAccount(userEmail);

            var asmt = await ActivityRepo.FindActivity(activityId, user, isUtilityAdmin, dbContext);
            if (asmt == null)
            {
                ScatException.Throw("Cannot find activity or not authorized", ScatException.ErrorCode.BadRequest);
            }

            await ThemeTagMany(asmt.Utility, thingsToTag);
        }

        public async Task ThemeTagOne(int ownerUtilityId, int taggableId, List<string> themeTags)
        {
            if (themeTags == null)
            {
                ScatException.Throw("Missing parameters (themeTags)", ScatException.ErrorCode.MissingParameters);
            }

            List<ThemeTagMany> thingsToTag = new();
            thingsToTag.Add(new ThemeTagMany()
            {
                ThemeTaggableId = taggableId,
                ThemeTags = themeTags
            });
            await ThemeTagMany(ownerUtilityId, thingsToTag);
        }

        public async Task Rename(string userEmail, string oldName, string newName)
        {
            if (string.IsNullOrEmpty(oldName) || string.IsNullOrEmpty(newName))
            {
                ScatException.Throw("Missing parameters", ScatException.ErrorCode.MissingParameters);
            }

            if (oldName == newName)
            {
                return;
            }

            List<string> oldNames = new() { oldName };
            await Consolidate(userEmail, oldNames, newName);
        }

        public async Task Consolidate(string userEmail, List<string> oldNames, string newName)
        {
            if (oldNames == null || oldNames.Count == 0 || string.IsNullOrEmpty(newName))
            {
                ScatException.Throw("Missing parameters", ScatException.ErrorCode.BadRequest);
            }

            UserAccount user = dbContext.GetUserAccount(userEmail);

            // scrub the oldNames list, all should exist if the front end is honest
            // but filter out non-existent ones to prevent errors
            // Also filter out all instances of newName in oldNames
            while (oldNames.Remove(newName)) ;
            var verifiedOldThemes = dbContext.Theme
                .Where(theme =>
                    oldNames.Any(item => item == theme.Text)
                    && theme.OwnerUtilityId == user.OwnerUtility.Id
                 )
                .ToList();
            var verifiedOldNames = verifiedOldThemes.Select(theme => theme.Text).ToList();
            if (verifiedOldNames.Count == 0) return;

            var allOldNamesLinks = dbContext.ThemeTaggableLink
            .Include(ttl => ttl.Theme)
            .Where(ttl =>
                verifiedOldNames.Any(item => item == ttl.Theme.Text)
                && ttl.Theme.OwnerUtilityId == user.OwnerUtility.Id
             )
            .ToList();

            int skip = 0;
            var targetTheme = dbContext.Theme
                .Where(theme =>
                    theme.Text == newName
                    && theme.OwnerUtilityId == user.OwnerUtility.Id)
                .FirstOrDefault();
            if (targetTheme != null)
            {
                // We are consolidating to an existing theme (newTheme exists).
                // Here we will update all oldNames links to point to the existing theme.
                skip = 0;
            }
            else
            {
                // We are consolidating to a new theme. 
                // Here we will rename the theme of oldNames[0] and update all
                // oldNames[1..n] links to point to the theme of oldNames[0]
                skip = 1;
                targetTheme = dbContext.Theme
                    .Where(theme =>
                        theme.Text == verifiedOldNames[0]
                        && theme.OwnerUtilityId == user.OwnerUtility.Id)
                    .FirstOrDefault();

                targetTheme.Text = newName;
                dbContext.Theme.Update(targetTheme);
            }

            // These are IDs of all theme taggable items tagged by the targetTheme
            var reachableFromTarget = dbContext.ThemeTaggableLink
                .Where(ttl => ttl.Theme.Id == targetTheme.Id)
                .Select(ttl => ttl.ThemeTaggableId)
                .Distinct()
                .ToList();

            List<int> themesToRemove = new();
            foreach (var thisOldName in verifiedOldNames.Skip(skip))
            {
                var thisOldNameLinks = allOldNamesLinks
                    .Where(ttl => ttl.Theme != null && ttl.Theme.Text == thisOldName)
                    .ToList();

                if (thisOldNameLinks.Count > 0)
                {
                    foreach (var oldNameLink in thisOldNameLinks)
                    {
                        oldNameLink.Theme = null;
                        oldNameLink.ThemeTaggable = null;
                        themesToRemove.Add(oldNameLink.ThemeId);

                        if (reachableFromTarget.Contains(oldNameLink.ThemeTaggableId))
                        {
                            dbContext.ThemeTaggableLink.Remove(oldNameLink);
                        }
                        else
                        {
                            oldNameLink.ThemeId = targetTheme.Id;
                            reachableFromTarget.Add(oldNameLink.ThemeTaggableId);
                            dbContext.ThemeTaggableLink.Update(oldNameLink);
                        }
                    }
                }
                else
                {
                    var oldThemeId = verifiedOldThemes.Where(x => x.Text == thisOldName).Select(x => x.Id).FirstOrDefault();
                    themesToRemove.Add(oldThemeId);
                }    
            }

            await dbContext.SaveChangesAsync();


            var removeRange = dbContext.Theme
                .Where(x => themesToRemove.Any(y => y == x.Id))
                .ToList();
            if (removeRange.Count > 0)
            {
                dbContext.Theme.RemoveRange(removeRange);
                await dbContext.SaveChangesAsync();
            }
        }

        public async Task<List<Theme>> Delete(string userEmail, List<string> oldNames)
        {
            if (oldNames == null || oldNames.Count == 0)
            {
                ScatException.Throw("Missing parameters", ScatException.ErrorCode.BadRequest);
            }

            UserAccount user = dbContext.GetUserAccount(userEmail);

            var toDelete = await dbContext.Theme
                .Include(theme => theme.TaggableLink)
                .Where(theme =>
                    theme.OwnerUtilityId == user.OwnerUtility.Id
                    && oldNames.Any(item => item == theme.Text)
                    && theme.TaggableLink.Count == 0)
                .ToListAsync();

            if (toDelete != null && toDelete.Count > 0)
            {
                dbContext.Theme.RemoveRange(toDelete);
                await dbContext.SaveChangesAsync();
            }
            return toDelete;
        }
    }
}
