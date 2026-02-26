using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SCAT.API.ViewModels
{
    public class UserAccountShortVm // This is missing some admin fields - better name would be nice.
    {
        public string UtilityShortName { get; set; }
        public string UtilityLongName { get; set; }

        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
    }

    public class UserAccountVm
    {
        public string UtilityShortName { get; set; }
        public string UtilityLongName { get; set; }

        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public bool Enabled { get; set; }

        public bool IsCogAdmin { get; set; }
        public bool IsUtilityAdmin { get; set; }
    }
}
