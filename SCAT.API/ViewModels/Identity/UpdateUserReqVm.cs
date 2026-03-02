using System.ComponentModel.DataAnnotations;

namespace SCAT.API.ViewModels.Identity
{
    public class UpdateUserReqVm
    {
        [Required]
        public string Email { get; set; }

        public string FirstName { get; set; }
        public string LastName { get; set; }

        public bool CogAdminSetting { get; set; }
        public bool UtilityAdminSetting { get; set; }

        public string Password { get; set; }

        public string OrganizationShortName { get; set; }

        public bool AccountEnabled { get; set; }
    }
}
