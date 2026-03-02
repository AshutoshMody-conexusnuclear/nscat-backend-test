using System.ComponentModel.DataAnnotations.Schema;

using Microsoft.AspNetCore.Identity;

namespace SCAT.Domain
{

    public class UserAccount : IdentityUser
    {
        // Id & Email inherited from IdentityUser
        [ForeignKey(nameof(Utility))]
        public Utility OwnerUtility { get; set; }
        public int Utility { get; set; }

        public string FirstName { get; set; }
        public string LastName { get; set; }
        public bool Enabled { get; set; }
    }
}
