using System.ComponentModel.DataAnnotations;

namespace SCAT.API.ViewModels.Identity
{
    public class ChangeOwnPwReqVm
    {

        [Required]
        public string OldPassword { get; set; }
        
        [Required]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; }

    }
}
