using AutoMapper;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using SCAT.API.Repositories;
using SCAT.API.Services;
using SCAT.API.ViewModels.Themes;
using SCAT.Domain;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SCAT.API.Controllers
{
    [ApiController]
    public class ThemeController : Controller
    {
        private const string PREFIX = "api/Themes";

        private const string GETALL = PREFIX + "/GetAll";
        private const string GETFORACTIVITY = PREFIX + "/GetForActivity/{Id}";
        private const string ADDMANY = PREFIX + "/AddMany";
        private const string RENAME = PREFIX + "/Rename";
        private const string CONSOLIDATE = PREFIX + "/Consolidate";
        private const string DELETE = PREFIX + "/Delete";
        private const string THEME_TAG = PREFIX + "/ThemeTag";

        private readonly IThemeRepo themeRepo;
        private readonly IMapper mapper;
        private readonly IActivitySecurityService activitySecurity;

        public ThemeController(IThemeRepo themeRepo, IMapper mapper, IActivitySecurityService activitySecurity)
        {
            this.themeRepo = themeRepo;
            this.mapper = mapper;
            this.activitySecurity = activitySecurity;
        }

        [HttpGet, Route(GETALL)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        /* This is used to get all themes owned by a utility.
         * It is restricted to utility admins, but the theme security is necessarily
         * relaxed when a team member or team leader needs access to the themes.
         * In those situations, the GetForActivity method is needed.
         * This is used by front end when renaming, consolidating themes for the utility
         */
        public async Task<IActionResult> GetAll()
        {
            var themes = await themeRepo.GetAll(HttpContext.User.Identity.Name);
            if (themes == null)
            {
                return NoContent();
            }
            var result = themes.Select(x => x.Text).ToList();
            return Ok(result);
        }

        [HttpGet, Route(GETFORACTIVITY)]
        /* Not restricted to utility admins. Used when team members need access to themes 
         * to run their activity.
         */
        public async Task<IActionResult> GetForActivity(int Id)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            var themes = await themeRepo.GetForActivity(HttpContext.User.Identity.Name, isUtilityAdmin, Id);
            if (themes == null)
            {
                return NoContent();
            }
            var result = themes.Select(x => x.Text).ToList();
            return Ok(result);
        }

        [HttpPost, Route(ADDMANY)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> AddMany([FromBody] List<string> themes)
        {
            await themeRepo.AddMany(HttpContext.User.Identity.Name, themes);
            return Ok();
        }

        [HttpPut, Route(RENAME)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> Rename([FromBody] RenameThemeIn vm)
        {
            await themeRepo.Rename(HttpContext.User.Identity.Name, vm.OldName, vm.NewName);
            return Ok();
        }

        [HttpPut, Route(CONSOLIDATE)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> Consolidate([FromBody] ConsolidateThemesIn vm)
        {
            await themeRepo.Consolidate(HttpContext.User.Identity.Name, vm.OldNames, vm.NewName);
            return Ok();
        }

        [HttpDelete, Route(DELETE)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> Delete([FromBody] DeleteThemeIn vm)
        {
            var deletedThemes = await themeRepo.Delete(HttpContext.User.Identity.Name, vm.Names);

            List<string> deletedList = new();
            if (deletedThemes != null) foreach(var theme in deletedThemes)
            {
                deletedList.Add(theme.Text);
            }

            return Ok(new DeleteThemeOut()
            {
                DeletedNames = deletedList,
                DeletedCount = deletedList.Count
            });
        }

        [HttpPut, Route(THEME_TAG)]
        public async Task<IActionResult> ThemeTagMany([FromBody] ApplyThemesIn vm)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            var themeTagMany = mapper.Map<List<ThemeTagMany>>(vm.Items);

            /* Warranty Release August 2022:
             * The api/Themes/ThemeTagMany is used by the UI only on Survey Responses 
             * Rather than changing this API name, and moving it to the survey controller
             * we will keep it here.
             * Knowing it is used only for surveys, we will add the survey response
             * write security check here.
             */
            await activitySecurity.TryWriteSurveyThemeTags(HttpContext.User.Identity.Name, isUtilityAdmin, vm.ActivityId);

            await themeRepo.ThemeTagMany(HttpContext.User.Identity.Name, isUtilityAdmin, vm.ActivityId, themeTagMany);
            return Ok();
        }
    }
}
