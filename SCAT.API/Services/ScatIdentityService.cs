using AutoMapper;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

using SCAT.API.Repositories;
using SCAT.API.Services;
using SCAT.API.ViewModels;
using SCAT.API.ViewModels.Identity;
using SCAT.Data;
using SCAT.Domain;

using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace SCAT.API.Util
{
    public interface IScatIdentityService
    {
        public Task Register(RegisterVm model);
        public Task<ValidationResult> SignIn(string email, string password);
        public Task ChangeOwnPassword(string email, string oldPassword, string newPassword);
        public Task<List<UserAccountVm>> GetUserAccountsForAdmin(string callerEmail, bool isCallerCogAdmin, bool isCallerUtilityAdmin);
        public Task UpdateUser(string callerEmail, bool isCallerCogAdmin, bool isCallerUtilityAdmin, UpdateUserReqVm model);
        public Task SignOut();
    }

    public class ValidationResult
    {
        public ValidationResult()
        {
            IsAutheticated = false;
        }

        public JwtSecurityToken BearerToken { get; set; }
        public IList<Claim> Claims { get; set; }
        public bool IsAutheticated { get; set; }

        public string UserEmail { get; set; }
        public string UserId { get; set; }
    }

    public class ScatIdentityService : IScatIdentityService
    {
        private readonly IConfiguration configuration;
        private readonly IUserAccountsRepo userAccountsRepo;
        private readonly IMapper mapper;
        private readonly ScatDbContext dbContext;
        private readonly UserManager<UserAccount> userManager;
        private readonly SignInManager<UserAccount> signInManager;

        public ScatIdentityService(IConfiguration configuration,
            IUserAccountsRepo userAccountsRepo,
            IMapper mapper,
            ScatDbContext dbContext,
            UserManager<UserAccount> userManager,
            SignInManager<UserAccount> signInManager)
        {
            this.configuration = configuration;
            this.userAccountsRepo = userAccountsRepo;
            this.mapper = mapper;
            this.dbContext = dbContext;
            this.userManager = userManager;
            this.signInManager = signInManager;
        }

        public async Task Register(RegisterVm model)
        {
            SCAT.Domain.Utility utility = await dbContext.Utility.FirstOrDefaultAsync(u => u.ShortName == model.Organization);
            if (utility == null)
            {
                ScatException.Throw("Utility does not exist", ScatException.ErrorCode.BadRequest);
            }
            dbContext.Utility.Attach(utility);

            UserAccount newUser = new()
            {
                Email = model.Email,
                UserName = model.Email,
                FirstName = model.FirstName,
                LastName = model.LastName,
                EmailConfirmed = false,
                TwoFactorEnabled = false,
                Enabled = true,
                OwnerUtility = utility,
            };

            var createResult = await userManager.CreateAsync(newUser, model.Password);
            if (createResult.Succeeded)
            {
                List<Claim> userClaims = new();
                userClaims.Add(new Claim(ClaimTypes.Name, model.Email));
                if (model.IsCogAdmin)
                {
                    userClaims.Add(ClaimStore.CogAdminClaim);
                }
                if (model.IsUtilityAdmin)
                {
                    userClaims.Add(ClaimStore.UtilityAdminClaim);
                }
                if (model.IsCogAdmin || model.IsUtilityAdmin)
                {
                    userClaims.Add(ClaimStore.AnyAdminClaim);
                }
                var claimResult = await userManager.AddClaimsAsync(newUser, userClaims);
                if (!claimResult.Succeeded)
                {
                    var deleteResult = await userManager.DeleteAsync(newUser);
                    ScatException.Throw(
                        string.Join(',', claimResult.Errors.Select(x => x.Description).ToList()),
                        ScatException.ErrorCode.BadRequest);
                }
            }
            else
            {
                ScatException.Throw(
                    string.Join(',', createResult.Errors.Select(x => x.Description).ToList()),
                    ScatException.ErrorCode.BadRequest);
            }
        }

        public async Task<ValidationResult> SignIn(string email, string password)
        {
            ValidationResult validationResult = new();

            var user = dbContext.GetUserAccount(email);
            if (user == null)
            {
                return validationResult;
            }
            if (!user.Enabled)
            {
                return validationResult;
            }

            var signin = await signInManager.CheckPasswordSignInAsync(user, password, false);
            if (!signin.Succeeded)
            {
                return validationResult;
            }

            validationResult.IsAutheticated = true;
            validationResult.UserEmail = user.Email;
            validationResult.UserId = user.Id;
            validationResult.Claims = await userManager.GetClaimsAsync(user);

            string JwtSecurityKey = configuration["JwtSecurityKey"];
            string JwtExpiryInDays = configuration["JwtExpiryInDays"];
            string JwtIssuer = configuration["JwtIssuer"];
            string JwtAudience = configuration["JwtAudience"];

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtSecurityKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var expiry = DateTime.Now.AddDays(Convert.ToInt32(JwtExpiryInDays));

            validationResult.BearerToken = new JwtSecurityToken(
             JwtIssuer,
                JwtAudience,
                validationResult.Claims,
                expires: expiry,
                signingCredentials: creds
            );

            return validationResult;
        }

        public async Task ChangeOwnPassword(string email, string currentPassword, string newPassword)
        {
            var user = dbContext.GetUserAccount(email);
            var identityResult = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);
            if (!identityResult.Succeeded)
            {
                ScatException.Throw(
                    string.Join(',', identityResult.Errors.Select(x => x.Description).ToList()),
                    ScatException.ErrorCode.BadRequest);
            }
        }

        public async Task SignOut()
        {
            await signInManager.SignOutAsync();
        }

        public async Task<List<UserAccountVm>> GetUserAccountsForAdmin(string callerEmail, bool isCallerCogAdmin, bool isCallerUtilityAdmin)
        {
            List<UserAccount> accounts = null;
            List<UserAccountVm> allAccountsVm = null;
            if (isCallerCogAdmin)
            {
                accounts = await userAccountsRepo.GetAllUserAccounts();
            }
            else if (isCallerUtilityAdmin)
            {
                UserAccount callerAccount = dbContext.GetUserAccount(callerEmail);

                accounts = await userAccountsRepo.GetAllUserAccounts(callerAccount.OwnerUtility.Id);
            }
            if (accounts != null)
            {
                allAccountsVm = mapper.Map<List<UserAccountVm>>(accounts);

                for (int ix = 0; ix < allAccountsVm.Count; ++ix)
                {
                    var claims = await userManager.GetClaimsAsync(accounts[ix]);
                    (allAccountsVm[ix].IsCogAdmin, allAccountsVm[ix].IsUtilityAdmin) = ClaimStore.InspectClaims(claims);
                }
            }

            return allAccountsVm;
        }

        public async Task UpdateUser(string callerEmail, bool isCallerCogAdmin, bool isCallerUtilityAdmin, UpdateUserReqVm model)
        {
            if (!isCallerCogAdmin && !isCallerUtilityAdmin)
            {
                ScatException.Throw("Not authorized", ScatException.ErrorCode.BadRequest);
            }

            var targetAccount = dbContext.GetUserAccount(model.Email);
            if (targetAccount == null)
            {
                ScatException.Throw("No such user", ScatException.ErrorCode.NotFound);
            }
            var targetAccountClaims = await userManager.GetClaimsAsync(targetAccount);
            (bool isTargetCogAdmin, bool isTargetUtilityAdmin) = ClaimStore.InspectClaims(targetAccountClaims);
            bool isTargetAnyAdmin = ClaimStore.HasAnyAdminClaim(targetAccountClaims);

            bool allowed = isCallerCogAdmin;
            if (!allowed)
            {
                UserAccount callerAccount = dbContext.GetUserAccount(callerEmail);
                allowed = (callerAccount.OwnerUtility != null && targetAccount.OwnerUtility != null
                    && callerAccount.OwnerUtility.Id == targetAccount.OwnerUtility.Id
                    && isCallerUtilityAdmin);

                // Check of organization change is allowed
                if (!string.IsNullOrEmpty(model.OrganizationShortName) &&
                    model.OrganizationShortName != targetAccount.OwnerUtility.ShortName && !isCallerCogAdmin)
                {
                    allowed = false;
                }

                // Check if rights change is allowed
                if (isTargetCogAdmin != model.CogAdminSetting)
                {
                    allowed = false;
                }
            }
            if (!allowed)
            {
                ScatException.Throw("Not authorized", ScatException.ErrorCode.BadRequest);
            }

            /*
             * ScatDbContext Operations
             */
            var originalOrganization = targetAccount.OwnerUtility;
            targetAccount.OwnerUtility = null;
            dbContext.UserAccount.Attach(targetAccount);

            bool save = false;

            // Update Friendly Name
            if (model.FirstName != null && model.FirstName != string.Empty && model.FirstName != targetAccount.FirstName)
            {
                targetAccount.FirstName = model.FirstName;
                save = true;
            }
            if (model.LastName != null && model.LastName != string.Empty && model.LastName != targetAccount.LastName)
            {
                targetAccount.LastName = model.LastName;
                save = true;
            }

            // Update Organization
            if (!string.IsNullOrEmpty(model.OrganizationShortName) &&
                model.OrganizationShortName != originalOrganization.ShortName)
            {
                var utility = await dbContext.Utility.Where(x => x.ShortName == model.OrganizationShortName).FirstOrDefaultAsync();
                targetAccount.Utility = utility.Id;
                save = true;
            }

            // Update Account Enabled/Disabled status
            if (targetAccount.Enabled != model.AccountEnabled)
            {
                targetAccount.Enabled = model.AccountEnabled;
                save = true;
            }

            if (save)
            {
                await dbContext.SaveChangesAsync();
            }

            /*
             * UserManager Operations
             */

            // Update Admin Rights
            if (isTargetCogAdmin != model.CogAdminSetting)
            {
                IdentityResult identityResult;
                if (model.CogAdminSetting)
                {
                    identityResult = await userManager.AddClaimAsync(targetAccount, ClaimStore.CogAdminClaim);
                }
                else
                {
                    identityResult = await userManager.RemoveClaimAsync(targetAccount, ClaimStore.CogAdminClaim);
                }
                if (!identityResult.Succeeded)
                {
                    ScatException.Throw(
                        string.Join(',', identityResult.Errors.Select(x => x.Description).ToList()),
                        ScatException.ErrorCode.BadRequest);
                }
            }
            if (isTargetUtilityAdmin != model.UtilityAdminSetting)
            {
                IdentityResult identityResult;
                if (model.UtilityAdminSetting)
                {
                    identityResult = await userManager.AddClaimAsync(targetAccount, ClaimStore.UtilityAdminClaim);
                }
                else
                {
                    identityResult = await userManager.RemoveClaimAsync(targetAccount, ClaimStore.UtilityAdminClaim);
                }
                if (!identityResult.Succeeded)
                {
                    ScatException.Throw(
                        string.Join(',', identityResult.Errors.Select(x => x.Description).ToList()),
                        ScatException.ErrorCode.BadRequest);
                }
            }

            IdentityResult anyAdminClaimResult = null;
            if (!isTargetAnyAdmin && (model.CogAdminSetting || model.UtilityAdminSetting))
            {
                anyAdminClaimResult = await userManager.AddClaimAsync(targetAccount, ClaimStore.AnyAdminClaim);
            }
            else if (isTargetAnyAdmin && (!model.CogAdminSetting && !model.UtilityAdminSetting))
            {
                anyAdminClaimResult = await userManager.RemoveClaimAsync(targetAccount, ClaimStore.AnyAdminClaim);
            }
            if (anyAdminClaimResult != null && !anyAdminClaimResult.Succeeded)
            {
                ScatException.Throw(
                    string.Join(',', anyAdminClaimResult.Errors.Select(x => x.Description).ToList()),
                    ScatException.ErrorCode.BadRequest);
            }

            // Change password
            if (model.Password != null && model.Password != string.Empty)
            {
                // Rather than do RemovePasswordAsync followed by AddPasswordAsync which could fail
                // and leave the user without a password, we instead use a password change token,
                // expecting that ResetPasswordAsync is atomic
                var token = await userManager.GeneratePasswordResetTokenAsync(targetAccount);
                IdentityResult identityResult;
                if (token != null && token.Length > 0)
                {
                    identityResult = await userManager.ResetPasswordAsync(targetAccount, token, model.Password);
                    if (!identityResult.Succeeded)
                    {
                        ScatException.Throw(
                            string.Join(',', identityResult.Errors.Select(x => x.Description).ToList()),
                            ScatException.ErrorCode.BadRequest);
                    }
                }
                else
                {
                    ScatException.Throw("Cannot reset password. Cannot get password reset token", ScatException.ErrorCode.BadRequest);
                }
            }
        }
    }
}
