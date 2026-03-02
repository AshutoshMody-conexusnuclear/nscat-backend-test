using System.Collections.Generic;
using System.Security.Claims;

namespace SCAT.Domain
{
    public static class ClaimStore
    {
        /* 
         * We are storing the user email in a claim about the user.
         * The key is the string at System.Security.Claims.ClaimTypes.Name
         * When a request arrives at a controller, the HttpContext.User.Identity.Name 
         * gets the value from the ClaimTypes.Name key.
         * Claims are also prent in the HTTP Context.
         */

        private static readonly List<Claim> AllClaims = new()
        {
            new Claim("COG Admin", "COG Admin"),
            new Claim("Utility Admin", "Utility Admin"),
            new Claim("Any Admin", "Any Admin") // Indicates either COG Admin or Utility Admin, or both
        };

        public static Claim CogAdminClaim { get; } = AllClaims[0];
        public static Claim UtilityAdminClaim { get; } = AllClaims[1];
        public static Claim AnyAdminClaim { get; } = AllClaims[2];

        public static bool IsCogAdminClaim(Claim claim)
        {
            return claim.Type == CogAdminClaim.Type &&
                claim.Value == CogAdminClaim.Value;
        }

        public static bool IsUtilityAdminClaim(Claim claim)
        {
            return claim.Type == UtilityAdminClaim.Type &&
                claim.Value == UtilityAdminClaim.Value;
        }

        private static bool IsAnyAdminClaim(Claim claim)
        {
            return claim.Type == AnyAdminClaim.Type &&
                claim.Value == AnyAdminClaim.Value;
        }

        public static bool HasAnyAdminClaim(IEnumerable<Claim> claims)
        {
            foreach (var claim in claims)
            {
                if (IsAnyAdminClaim(claim)) return true;
            }
            return false;
        }

        public static (bool isCogAdmin, bool isUtilAdmin) InspectClaims(IEnumerable<Claim> claims)
        {
            bool isCogAdmin = false;
            bool isUtilAdmin = false;
            foreach (var claim in claims)
            {
                if (IsCogAdminClaim(claim))
                {
                    isCogAdmin = true;
                }
                else if (IsUtilityAdminClaim(claim))
                {
                    isUtilAdmin = true;
                }
            }
            return (isCogAdmin, isUtilAdmin);
        }

        public const string UtilityAdminPolicy = "UtilityAdminPolicy";
        public const string CogAdminPolicy = "CogAdminPolicy";
        public const string AnyAdminPolicy = "AnyAdminPolicy";


    }
}
