using System.ComponentModel.DataAnnotations;

namespace SCAT.API.ViewModels.Identity
{ 
    public class RegisterVm
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        public string FirstName { get; set; }
        
        [Required]
        public string LastName { get; set; }

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [Required]
        public string Organization { get; set; }

        public bool IsCogAdmin { get; set; }
        public bool IsUtilityAdmin { get; set; }
    }

    public class SetAdminReqVm
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; }

        public bool CogAdminSetting { get; set; }
        public bool UtilityAdminSetting { get; set; }
    }
}
