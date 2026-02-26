using AutoMapper;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using SCAT.API.Repositories;
using SCAT.API.Services;
using SCAT.API.Util;
using SCAT.API.ViewModels;
using SCAT.API.ViewModels.Identity;
using SCAT.Domain;

using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

namespace SCAT.API.Controllers
{
    [ApiController]
    public class UserAccountController : Controller
    {
        private const string PREFIX = "api/Account";
        private const string GETALL = PREFIX + "/GetAll";
        private const string GETFORADMIN = PREFIX + "/GetForAdmin";
        private const string GETCURRENT = PREFIX + "/GetCurrent";
        private const string REGISTERUSER = PREFIX + "/Register";
        private const string UPDATEUSER = PREFIX + "/UpdateUser";
        private const string CHANGEOWNPW= PREFIX + "/ChangeOwnPassword";
        private const string LOGIN = PREFIX + "/Login";
        private const string LOGOUT = PREFIX + "/Logout";

        private const string LOGIN_SUCCESS = "Login succeeded";
        private const string LOGGED_OUT = "You are logged out";

        private readonly IUserAccountsRepo userAccountRepo;
        private readonly IMapper mapper;
        private readonly IScatIdentityService scatIdentityService;

        public UserAccountController(IUserAccountsRepo userAccountRepo,
            IMapper mapper,
            IScatIdentityService scatIdentityService)
        {
            this.userAccountRepo = userAccountRepo;
            this.mapper = mapper;
            this.scatIdentityService = scatIdentityService;
        }

        [HttpGet, Route(GETALL)]
        public async Task<IActionResult> GetAll()
        {
            var allAccounts = await userAccountRepo.GetEnabledAccounts();
            var allAcouuntsVm = mapper.Map<IEnumerable<UserAccountShortVm>>(allAccounts);
            return Ok(allAcouuntsVm);
        }

        [HttpGet, Route(GETFORADMIN)]
        [Authorize(Policy = ClaimStore.AnyAdminPolicy)]
        public async Task<IActionResult> GetForAdmin()
        {
            (bool isCogAdmin, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            var allAccountsVm = await scatIdentityService.GetUserAccountsForAdmin(HttpContext.User.Identity.Name, isCogAdmin, isUtilityAdmin);
            return Ok(allAccountsVm);
        }

        [HttpGet, Route(GETCURRENT)]
        public IActionResult GetCurrent()
        {
            var account = userAccountRepo.GetByEmail(HttpContext.User.Identity.Name);
            var accountVm = mapper.Map<UserAccountVm>(account);
            (accountVm.IsCogAdmin, accountVm.IsUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            return Ok(accountVm);
        }

        [HttpPost, Route(REGISTERUSER)]
        [Authorize(Policy = ClaimStore.AnyAdminPolicy)]
        public async Task<IActionResult> Register([FromBody] RegisterVm model)
        {
            await scatIdentityService.Register(model);
            return Ok();
        }

        [HttpPut, Route(CHANGEOWNPW)]
        public async Task<IActionResult> ChangeOwnPassword([FromBody] ChangeOwnPwReqVm model)
        {
            await scatIdentityService.ChangeOwnPassword(
                HttpContext.User.Identity.Name,
                model.OldPassword, model.NewPassword);
            return Ok();
        }

        [HttpPut, Route(UPDATEUSER)]
        [Authorize(Policy = ClaimStore.AnyAdminPolicy)]
        public async Task<IActionResult> UpdateUser([FromBody] UpdateUserReqVm model)
        {
            (bool isCallerCogAdmin, bool isCallerUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await scatIdentityService.UpdateUser(HttpContext.User.Identity.Name, isCallerCogAdmin, isCallerUtilityAdmin, model);
            return Ok();
        }

        [HttpPost, Route(LOGIN)]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginVm login) 
        {
            ValidationResult validationResult = null;
            bool loginException = false;
            try
            {
                validationResult = await scatIdentityService.SignIn(login.Email, login.Password);
            }
            catch (Exception)
            {
                loginException = true;
            }
            if (loginException || validationResult == null || !validationResult.IsAutheticated)
            {
                return Problem(
                    type: "ScatException",
                    title: LOGIN,
                    instance: LOGIN,
                    statusCode: (int)HttpStatusCode.Unauthorized,
                    detail: "Incorrect user name or password");
            }

            (bool isCogAdmin, bool isUtilityAdmin) = ClaimStore.InspectClaims(validationResult.Claims);
            LoginResultVm loginResult = new()
            {
                Email = validationResult.UserEmail,
                IsAuthenticated = true,
                Message = LOGIN_SUCCESS,
                BearerToken = new JwtSecurityTokenHandler().WriteToken(validationResult.BearerToken),
                ValidTo = validationResult.BearerToken.ValidTo,
                IsCogAdmin = isCogAdmin,
                IsUtilityAdmin = isUtilityAdmin
            };
            return Ok(loginResult);
        }

        [HttpPost, Route(LOGOUT)]
        public async Task<IActionResult> Logout()
        {
            await scatIdentityService.SignOut();
            return (Ok(new LoginResultVm
            {
                IsAuthenticated = false,
                BearerToken = "",
                Message = LOGGED_OUT
            }));
        }
    }
}

