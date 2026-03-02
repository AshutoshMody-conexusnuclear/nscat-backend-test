using SCAT.Domain;

using System;

namespace SCAT.API.ViewModels.Identity
{
    public class LoginResultVm
    {
        public string Email { get; set; }
        public string BearerToken { get; set; }
        public string Message { get; set; }
        public bool IsAuthenticated { get; set; }
        public bool IsCogAdmin { get; set; }
        public bool IsUtilityAdmin { get; set; }
        public DateTime ValidTo { get; set; }
    }
}
