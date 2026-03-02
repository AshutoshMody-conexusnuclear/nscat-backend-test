using System.ComponentModel.DataAnnotations;

namespace SCAT.API.ViewModels.Identity
{
    public class LoginVm
    {
        [Required]
        public string Email { get; set; }

        [Required]
        public string Password { get; set; }
    }
}
