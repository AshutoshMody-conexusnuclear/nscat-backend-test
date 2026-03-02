using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using SCAT.Domain;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;

namespace SCAT.Data
{
    public static class SeedData
    {
        public static void SeedUser(UserManager<UserAccount> userManager, 
            UserAccount user, string password, bool isCogAdmin, bool isUtilityAdmin)
        {
            if (user.Email != null && password != null &&
                userManager.FindByNameAsync(user.Email).Result == null)
            {
                var createResult = userManager.CreateAsync(user, password).Result;
                if (createResult.Succeeded)
                {
                    List<Claim> userClaims = new();
                    userClaims.Add(new Claim(ClaimTypes.Name, user.Email));
                    if (isCogAdmin)
                    {
                        userClaims.Add(ClaimStore.CogAdminClaim);
                    }
                    if (isUtilityAdmin)
                    {
                        userClaims.Add(ClaimStore.UtilityAdminClaim);
                    }
                    if (isCogAdmin || isUtilityAdmin)
                    {
                        userClaims.Add(ClaimStore.AnyAdminClaim);
                    }
                    var claimResult = userManager.AddClaimsAsync(user, userClaims).Result;

                    if (!claimResult.Succeeded)
                    {
                        var deleteResult = userManager.DeleteAsync(user).Result;
                        if (!deleteResult.Succeeded)
                        {
                            throw new Exception("Failed to delete user in SeedUser");
                        }
                        throw new Exception("Failed to add claims in SeedUser");
                    }
                }
                else
                {
                    throw new Exception("Failed to create user in SeedUser");
                }
            }
        }

#region TEST_ACCOUNTS
        public static void SeedTestUsers(UserManager<UserAccount> userManager, ScatDbContext dbContext)
        {
            SCAT.Domain.Utility OPG = dbContext.Utility.FirstOrDefault(u => u.ShortName == "OPG");
            dbContext.Attach(OPG);
            SCAT.Domain.Utility BP = dbContext.Utility.FirstOrDefault(u => u.ShortName == "BP");
            dbContext.Attach(BP);
            SCAT.Domain.Utility NBP = dbContext.Utility.FirstOrDefault(u => u.ShortName == "NBP");
            dbContext.Attach(NBP);

            string pwd = "aA!111";
            UserAccount userAccount;
            userAccount = new()
            {
                Email = "opgAdminUser1@opg.com",
                UserName = "opgAdminUser1@opg.com",
                FirstName = "OPG Admin User 1",
                LastName = "OPG Admin User 1",
                EmailConfirmed = false,
                TwoFactorEnabled = false,
                Enabled = true,
                OwnerUtility = OPG
            };
            SeedUser(userManager, userAccount, pwd, false, true);
            userAccount = new()
            {
                Email = "opgAdminUser2@opg.com",
                UserName = "opgAdminUser2@opg.com",
                FirstName = "OPG Admin User 2",
                LastName = "OPG Admin User 2",
                EmailConfirmed = false,
                TwoFactorEnabled = false,
                Enabled = true,
                OwnerUtility = OPG
            };
            SeedUser(userManager, userAccount, pwd, false, true);
            userAccount = new()
            {
                Email = "opgUser@opg.com",
                UserName = "opgUser@opg.com",
                FirstName = "OPG User",
                LastName = "OPG User",
                EmailConfirmed = false,
                TwoFactorEnabled = false,
                Enabled = true,
                OwnerUtility = OPG
            };
            SeedUser(userManager, userAccount, pwd, false, false);

            userAccount = new()
            {
                Email = "bpAdminUser1@bp.com",
                UserName = "bpAdminUser1@bp.com",
                FirstName = "BP Admin User 1",
                LastName = "BP Admin User 1",
                EmailConfirmed = false,
                TwoFactorEnabled = false,
                Enabled = true,
                OwnerUtility = BP
            };
            SeedUser(userManager, userAccount, pwd, false, true);
            userAccount = new()
            {
                Email = "bpAdminUser2@bp.com",
                UserName = "bpAdminUser2@bp.com",
                FirstName = "BP Admin User 2",
                LastName = "BP Admin User 2",
                EmailConfirmed = false,
                TwoFactorEnabled = false,
                Enabled = true,
                OwnerUtility = BP
            };
            SeedUser(userManager, userAccount, pwd, false, true);
            userAccount = new()
            {
                Email = "bpUser@bp.com",
                UserName = "bpUser@bp.com",
                FirstName = "BP User",
                LastName = "BP User",
                EmailConfirmed = false,
                TwoFactorEnabled = false,
                Enabled = true,
                OwnerUtility = BP
            };
            SeedUser(userManager, userAccount, pwd, false, false);
            userAccount = new()
            {
                Email = "nbpAdminUser1@nbp.com",
                UserName = "nbpAdminUser1@nbp.com",
                FirstName = "NBP Admin User 1",
                LastName = "NBP Admin User 1",
                EmailConfirmed = false,
                TwoFactorEnabled = false,
                Enabled = true,
                OwnerUtility = NBP
            };
            SeedUser(userManager, userAccount, pwd, false, true);
            userAccount = new()
            {
                Email = "nbpAdminUser2@nbp.com",
                UserName = "nbpAdminUser2@nbp.com",
                FirstName = "NBP Admin User 2",
                LastName = "NBP Admin User 2",
                EmailConfirmed = false,
                TwoFactorEnabled = false,
                Enabled = true,
                OwnerUtility = NBP
            };
            SeedUser(userManager, userAccount, pwd, false, true);
            userAccount = new()
            {
                Email = "nbpUser@nbp.com",
                UserName = "nbpUser@nbp.com",
                FirstName = "NBP User",
                LastName = "NBP User",
                EmailConfirmed = false,
                TwoFactorEnabled = false,
                Enabled = true,
                OwnerUtility = NBP
            };
            SeedUser(userManager, userAccount, pwd, false, false);
        }
#endregion

        public static void SeedStaticData(ModelBuilder modelBuilder)
        {
            SeedData.SeedIsf(modelBuilder);
            SeedData.SeedUtility(modelBuilder);
            SeedData.SeedLessonsLearnedTags(modelBuilder);
        }

        private static int inpoIsfId = 0;
        private static int cvIsfId = 0;

        private static void SeedIsf(ModelBuilder modelBuilder)
        {
            int isfId = 0;
            int isfLevel1Id = 0;
            int isfLevel2Id = 0;

            modelBuilder.Entity<Isf>().HasData(new { Id = ++isfId, Name = "INPO" });
            inpoIsfId = isfId;
            #region INPO
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Personal Accountability", ShortName = "PA" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Standards", ShortName = "PA.1" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Job Ownership", ShortName = "PA.2" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Teamwork", ShortName = "PA.3" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Questioning Attitude", ShortName = "QA" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Nuclear is Recognized as Special and Unique", ShortName = "QA.1" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Challenge the Unknown", ShortName = "QA.2" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Challenge Assumptions", ShortName = "QA.3" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Avoid Complacency", ShortName = "QA.4" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Effective Safety Communication", ShortName = "CO" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Work Process Communications", ShortName = "CO.1" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Bases for Decisions", ShortName = "CO.2" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Free Flow of Information", ShortName = "CO.3" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Expectations", ShortName = "CO.4" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Leadership Safety Values and Actions", ShortName = "LA" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Resources", ShortName = "LA.1" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Field Presence", ShortName = "LA.2" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Incentives, Sanctions, and Rewards", ShortName = "LA.3" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Strategic Commitment to Safety", ShortName = "LA.4" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Change Management", ShortName = "LA.5" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Roles, Responsibilities, and Authorities", ShortName = "LA.6" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Constant Examination", ShortName = "LA.7" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Leader Behaviors", ShortName = "LA.8" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Decision-Making", ShortName = "DM" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Consistent Process", ShortName = "DM.1" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Conservative Bias", ShortName = "DM.2" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Accountability for Decisions", ShortName = "DM.3" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Respectful Work Environment", ShortName = "WE" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Respect is Evident", ShortName = "WE.1" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Opinions are Valued", ShortName = "WE.2" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "High Level of Trust", ShortName = "WE.3" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Conflict Resolution", ShortName = "WE.4" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Continuous Learning", ShortName = "CL" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Operating Experience", ShortName = "CL.1" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Self-Assessment", ShortName = "CL.2" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Benchmarking", ShortName = "CL.3" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Training", ShortName = "CL.4" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Problem Identification and Resolution", ShortName = "PI" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Identification", ShortName = "PI.1" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Evaluation", ShortName = "PI.2" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Resolution", ShortName = "PI.3" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Trending", ShortName = "PI.4" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Environment for Raising Concerns", ShortName = "RC" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "SCWE Policy", ShortName = "RC.1" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Alternate Process for Raising Concerns", ShortName = "RC.2" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Work Processes", ShortName = "WP" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Work Management", ShortName = "WP.1" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Design Margins", ShortName = "WP.2" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Documentation", ShortName = "WP.3" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Procedure Adherence", ShortName = "WP.4" });
            #endregion

            modelBuilder.Entity<Isf>().HasData(new Isf { Id = ++isfId, Name = "Harmonization" });
            #region Harmonization
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Individual Responsibility", ShortName = "IR" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Adherence", ShortName = "IR.1" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Ownership", ShortName = "IR.2" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Collaboration", ShortName = "IR.3" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Questioning Attitude", ShortName = "QA" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Recognize Unique Risks", ShortName = "QA.1" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Avoid Complacency", ShortName = "QA.2" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Question Uncertainty", ShortName = "QA.3" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Recognize and Question Assumptions", ShortName = "QA.4" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Communication", ShortName = "CO" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Free Flow of Information", ShortName = "CO.1" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Transparency", ShortName = "CO.2" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Reasons for Decisions", ShortName = "CO.3" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Expectations", ShortName = "CO.4" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Workplace Communication", ShortName = "CO.5" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Leader Responsibility", ShortName = "LR" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Strategic Alignment", ShortName = "LR.1" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Leader Behavior", ShortName = "LR.2" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employee Engagement", ShortName = "LR.3" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Resources", ShortName = "LR.4" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Field Presence", ShortName = "LR.5" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Rewards and Sanctions", ShortName = "LR.6" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Change Management", ShortName = "LR.7" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Authorities, Roles and Responsibilities", ShortName = "LR.8" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Decision Making", ShortName = "DM" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Systematic Approach", ShortName = "DM.1" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Conservative Approach", ShortName = "DM.2" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Clear Responsibility", ShortName = "DM.3" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Resilience", ShortName = "DM.4" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Respectful Work Environment", ShortName = "WE" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Respect is Evident", ShortName = "WE.1" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Opinions are Valued", ShortName = "WE.2" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Trust is Cultivated", ShortName = "WE.3" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Conflicts are Resolved", ShortName = "WE.4" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Facilities Reflect Respect", ShortName = "WE.5" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Continuous Learning", ShortName = "CL" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Constant Examination", ShortName = "CL.1" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Learning from Experience", ShortName = "CL.2" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Training", ShortName = "CL.3" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Leadership Development", ShortName = "CL.4" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Benchmarking", ShortName = "CL.5" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Problem Identification and Resolution", ShortName = "PI" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Identification", ShortName = "PI.1" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Evaluation", ShortName = "PI.2" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Resolution", ShortName = "PI.3" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Trending", ShortName = "PI.4" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Raising Concerns", ShortName = "RC" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Supportive Policies are Implemented", ShortName = "RC.1" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Confidentiality is Possible", ShortName = "RC.2" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Work Planning", ShortName = "WP" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Work Management", ShortName = "WP.1" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Safety Margins", ShortName = "WP.2" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Documentation and Procedures", ShortName = "WP.3" });
            #endregion

            modelBuilder.Entity<Isf>().HasData(new Isf { Id = ++isfId, Name = "CAMECO" });
            #region CAMECO
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "We Are All Accountable For Safety" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Safety Is A Core Value" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Safety Is A Part Of Everything We Do" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Safety Leadership Is Critical" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "We Are A Learning Organization" });
            #endregion

            modelBuilder.Entity<Isf>().HasData(new Isf { Id = ++isfId, Name = "NB Power" });
            #region NB_POWER
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Belong To The Team" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Build Relationships On Respect" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Learn, Share And Improve" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Let Safety Speak In All Decisions" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Listen Openly And Speak Honestly" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Question And Challenge To Get It Right" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Share The Story Face To Face" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Take Pride In Our Work" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Think, Plan And Act" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Uphold High Standards" });
            #endregion

            modelBuilder.Entity<Isf>().HasData(new Isf { Id = ++isfId, Name = "CNSC Maturity Model" });
            #region CNSC_MM
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Adherence to Processes" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Communication and Teamwork" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Conflict Management" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Feedback" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Learning" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Performance Management" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Planning" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Response to Errors" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Role of Management" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Stakeholder Relations" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Systems View" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Training" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Value of Diversity" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Value of Safety" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Vigilance" });

            // CNL Additions to CNSC MM
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Psychological Safety (CNL)" });
                modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, 
                    LongName = "Services exist for psychological health and safety in the organization." });
                modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, 
                    LongName = "A supportive environment at work exists for psychological health and safety in the workplace." });
                modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, 
                    LongName = "Workload balance exists for psychological health and safety in the workplace." });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Conflict Management (CNL)" });
                modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, 
                    LongName = "Everyone treats each other with respect and consideration in the workplace." });
                modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, 
                    LongName = "The organization effectively handles conflicts between stakeholders (workers, customers, clients, public, suppliers etc.)" });
                modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, 
                    LongName = "The organization has effective ways of addressing inappropriate behaviour by customers or clients." });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Adherence to Processes (CNL)" });
                modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, 
                    LongName = "Classification and control measures are implemented to protect sensitive information." });
            #endregion

            modelBuilder.Entity<Isf>().HasData(new Isf { Id = ++isfId, Name = "CNSC / IAEA" });
            #region CNSC_IAEA
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Safety is a clearly recognized value" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Resources are allocated as necessary to ensure safety." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Multiple mechanisms are used to clearly communicate the value of safety in the organization." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Timely decisions are made that reflect the value and relative priority placed on safety." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "The importance of safety is documented and demonstrated in the operation of the organization." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "The promotion of a healthy safety culture is prevalent throughout all aspects of the management system." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Everyone understands that safety, security, and production are closely linked." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Everyone understands that a credible threat to security exists, and acknowledges that nuclear security is important." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "There is a sense of urgency to correct significant security weaknesses or vulnerabilities." });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Accountability for safety is clear" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "There are clearly defined roles and responsibilities for all levels and positions in the organization." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Everyone is held accountable for adherence to established policies and procedures." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Shared safety responsibilities are delegated to individuals and teams with appropriate authority." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "There is a high degree of compliance with, and understanding of, regulatory requirements." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Complete and accurate information is provided to the CNSC in a timely and open manner." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Everyone demonstrates a commitment to safety throughout the organization and an understanding of how they contribute to safety goals." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Everyone understands how their roles and interfaces contribute to maintaining security." });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "A learning organization is built around safety" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Lessons learned from experiences internal and external to the organization, including successes and challenges, are used as a basis for continual improvement." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Safety culture assessments, including self-assessments are used to improve performance." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Processes exist to identify and correct problems in a timely manner, and to develop, implement, and measure the effectiveness of corrective and preventive actions." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Various training methods are used to maintain and improve professional and technical competence of members of the organization." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Safety performance indicators are continually developed, tracked, evaluated and acted on." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Workers are encouraged and recognized for reporting concerns or suspicions, and feel that they have been heard when they voice issues." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "A questioning attitude is maintained by all members of the organization to constantly challenge the safety of day-to-day activities." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "There is systematic development of individual competencies." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "There is an appreciation throughout the organization for diversity of opinion." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Lessons learned are shared with domestic and international partners." });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Safety is integrated into all activities in the organization" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "There are good housekeeping practices, well maintained materials and equipment, and good working conditions in place." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Documentation and processes, from planning to implementation and review, are complete and followed in accordance with management system requirements." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Safety performance indicators are continually tracked, trended and evaluated in order to monitor safety; ineffective performance indicators are refined and improved to ensure they continually reflect the health of the licensee’s safety culture." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "A comprehensive approach to safety and security is integrated throughout the organization." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Workers have the necessary knowledge of work processes and adhere to them." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Workers are involved in risk assessment and decision-making processes." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Workers are empowered to address issues related to nuclear security matters." });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "A safety leadership process exists in the organization" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "All workers are involved and motivated in promoting a healthy safety culture." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Managers are visible and actively involved in both preventive and reactive safety-related activities." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Change management processes are in place and are followed to achieve orderly transitions." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Collaboration, mutual respect, safety conscious behaviour and teamwork are encouraged, supported and recognized." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Commitment to safety is evident at all levels of the organization." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "The impact of informal leaders on safety culture is recognized and leveraged to continually improve safety culture." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "There are clear expectations and policies to support open communications." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Managers communicate clear expectations for performance in areas that affect safety and security." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "A proactive and long-term approach to safety is demonstrated in decision making." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Managers recognize and take charge of all security weakness or vulnerabilities" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Managers do not abuse authority to circumvent security." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Managers seek continual improvement in security and work to prevent complacency from compromising overall security objectives." });
            #endregion

            modelBuilder.Entity<Isf>().HasData(new Isf { Id = ++isfId, Name = "Cernavoda" });
            #region CERNAVODA
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Operating Experience" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "There is a routine habit of seeking out, sharing and applying information and lessons learned (e.g. incident reports, relevant information from other nuclear organizations, root causes etc.) (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Operating Experience (OPEX) is proactively sought out and utilized when appropriate (e.g. when unexpected problems are encountered) (Behaviour)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Oversight & Improvement" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Safety is discussed at every meeting where it might be appropriate (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Reviews and assessments are perceived positively by managers in both line and support roles (i.e. constructive criticism is welcomed) (Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "The response to safety events or unusual occurrences takes account of the potential consequences and generic implications and not just the actual consequences (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "The organization uses self-assessments in a wide-ranging and structured way. (Fact)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels perceive self-assessment as a positive factor in improving performance in their areas of work. (Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Managers maintain safety oversight (e.g. by periodically reviewing safety program activities and performance results) (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Operational decision-making is periodically reviewed. E.g. Key nuclear safety decisions are revisited and assumptions and conclusions are challenged in the light of new information, operating experience or changes in context (Behaviour)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Incidents and Concerns" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels understand the need to report hazards, safety concerns, and actual or near miss events and understand the expectations for reporting (e.g. thresholds, consequences of not reporting etc.) (Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels report they are comfortable raising safety concerns without fear of retribution and there are a significant number of reported concerns, near miss events etc. to reflect this practice (Perception & Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees report that managers and supervisors take prompt action on reported concerns (with examples) and communicate what action (if any) will be taken  (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees and supervisors report that when an error or event occurs, management wants to find out what went wrong, and does not focus primarily on who was wrong. (Perception)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Corrective Action Process" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels have confidence in the corrective action processes to identify problems and root causes and to get the corrective actions done on schedule. (Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees can point to examples of problems they have reported which have been fixed (Fact)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Corrective actions taken are comprehensive and implemented in a timely manner (Fact)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Safety Management System" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "An overall safety management system is in place which includes a policy stating the commitment of the organization to safety (Fact)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels report that the safety management system is effective and is not bypassed or ignored under pressure (Perception)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Roles & Responsibilities" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "The organization has clearly defined and documented roles and responsibilities for all aspects of safety under its control. (This includes both line organizations from the Board of Directors down, and functional support organizations.) (Fact)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Responsibility and authority for nuclear safety for all personnel is well defined, clearly understood and effectively implemented." });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels can explain their own roles and responsibilities for safety, recognize the role that their supervisor has for safety and can relate how their work impacts on safety (Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Line managers and supervisors are accountable for the safety of employees under their direction. (E.g.. safety specialists or other support functions are not perceived to hold ownership over work direction or the safety of employees, except under specific controlled circumstances) (Behaviour & Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels assume individual responsibility for behavior and work practices that support nuclear safety and members of an organization do everything they can to achieve the results as expected. (Behaviour & Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels know where to go for help with safety issues and they seek clarification when necessary (Behaviour)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Safety Rules and Procedures" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels report that safety rules and work procedures are clear and correct and are easy to use and revise (Perception)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Operational Decision-Making" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Managers and supervisors take conservative decisions in the face of uncertainty and can point to examples (Behaviour & Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Operational decision-making is controlled through clear roles and rigorous processes which are not shortened or bypassed inappropriately (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "The line organization is the sole source of operational direction (i.e. oversight, advisory or functional roles do not direct operations) (Perception & Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees and supervisors perceive that managers place the right emphasis on safety and do not compromise safety for production reasons. (Perception)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Capability and Training" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Relevant safety rules are made clear in orientation training, which is a prerequisite for anyone commencing work at the facility (Behaviour & Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels report that they only perform work for which they are qualified or authorized, and that they have the obligation to refuse work they feel they cannot perform safely. (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels report that their training is relevant and helps them to do their work properly and safely (Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Scheduled attendance at training is not disrupted by urgent problems or crises (Fact)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Managers and supervisors are personally involved in training and show their commitment (Behaviour)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Work Planning" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Supervisors apply a systematic system to review safety (e.g. Pre-job briefings) before work starts and frequently discuss safety issues with their employees (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Work is pre-planned in sufficient detail (including plans for contingencies) to ensure that the safety functions are maintained effective at all times (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels report that the work planning processes ensure that their activities can be performed safely and productively (e.g. appropriate hazard analysis is performed, safe working conditions are established, resources are matched to demands, spare parts and tools are available when needed etc.). (Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "The existence of unusual or unexpected conditions is recognized as a warning sign that triggers extra caution and begins the process of troubleshooting or alternative planning. (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels report that they have enough time and resources to do their work and that   they are not distracted by changes in direction etc. (Perception)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Contractor Management" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "When contractors are involved with work, the roles and responsibilities of all parties are clearly defined, and the affected employees are suitably aware of these arrangements. (Fact & Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Contractors are made aware of and are required to comply with all company rules and regulations (Fact & Perception)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Change Management" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Change management and control processes that consider and incorporate potential safety impacts are in place for procedures, equipment and other organizational changes. (Fact)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees report that managers communicate the reasons behind impending changes and are available to assist people through change and transition. (Perception)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Recognition and Rewards" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels report that they receive personal recognition for their behaviours and accomplishments (Behaviour & Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels report that recognition practices are in line with safety. E.g. people do not get recognised for achieving production goals by breaking the safety rules. (Perception)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Regulatory Relationship" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Management is perceived to respect the regulatory bodies and to attempt to maintain a constructive relationship between the organization and its regulators.  (Perception)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Standards and Expectations" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Management expectations for performance in areas that affect safety are clear and are documented where appropriate (Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees report that managers and supervisors adhere to policies and procedures in their personal conduct, and do not expect or accept special treatment (Behaviour & Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels report that managers exhibit a strong sense of urgency to correct significant weaknesses or vulnerabilities (Behaviour & Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees report that supervisors have a high focus on safety critical rules and procedures and are vigilant in their attention to warning signs of problems (Perception & Behaviour)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Effective Supervision" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Supervisors report that that they feel valued and supported by management in performing their roles. (Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Supervisors personally inspect conditions and work practices in the field, discuss safety with employees and provide constructive feedback to reinforce expected behaviours. (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Managers and supervisors demonstrate the importance of meeting standards by intervening when they see unsafe conditions and by ensuring that activities are stopped if they might violate safety standards, rules or procedures. (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels report that their supervisor is knowledgeable about safety requirements and is clear and rigorous in upholding safety standards. (Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels report that they receive one-on-one personal feedback on their performance. (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels report that their supervisor assists them with safety problems and responds to questions in an open and honest manner. (Behaviour)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Communications and Trust" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Managers are especially sensitive to decisions which could appear to place production or other factors ahead of safety, and take care to explain them to employees at all levels (Perception & Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Safety meetings are held as scheduled, attendance is high and employees at all levels report that the meeting content is useful for their work. (Behaviour & Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Managers encourage open communication, and transparency through activities such as periodically visiting employees at their work locations and conducting open-forum meetings where employees can ask questions. (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels report that managers and supervisors involve them in some decisions and activities that affect them. (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees and supervisors report that managers spend enough time in the field talking with people to know what is really going on in the plant (Perception)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Personal Work Practices" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels are knowledgeable of the standards, rules, procedures and expected work practices which apply to their tasks. (Fact)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels adhere to standards, rules, procedures and expected work practices. (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels understand the potential safety impacts of their activities (Fact & Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels are committed to work safely and take initiative to correct minor problems when they see them. (Behaviour)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Shared Mission & Teamwork" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels report that everyone (co-workers, supervisors, support groups etc.) behaves as though safety is a real priority  (Behaviour & Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees report that managers and supervisors encourage communication, collaboration and teamwork between individuals and departments. (Behaviour & Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels report that people interact with openness and trust, share information and routinely offer support to each other. (Behaviour & Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels are comfortable correcting each other to ensure that the work is done safely and correctly (Behaviour)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Questioning and Caution" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels maintain awareness of their immediate work environment, notice and question unusual signs and occurrences, and stop work and /or seek guidance when in doubt. (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Managers and operations employees are comfortable with shutting down the reactor (Behaviour & Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels are comfortable with stopping work when necessary for safety reasons (Behaviour & Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels are vigilant in observing and reporting signs of potential equipment degradation (e.g. leaks, broken equipment etc.) (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels report that dialogue and debate are encouraged when safety issues are being evaluated, and opposing views are encouraged and respected (Behaviour)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Equipment Condition and Configuration" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Maintenance, inspection and test programs for operational equipment are in place and planned activities are completed as scheduled. (Fact)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Special attention is placed on maintaining fission product barriers (core cooling, fuel integrity, containment etc.) and defence in depth (Behaviour & Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Design and operating margins are carefully guarded and changed only with great thought and care. (E.g. Managers, supervisors or specialists do not assume that margins of safety can be relied upon beyond the documented limits). Compensatory actions are taken when appropriate (Behaviour & Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Safety-significant tests and evolutions are recognized, planned and monitored with continuous knowledgeable oversight (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Managers and supervisors do not live with conditions or behaviours that have the potential to reduce operating or design margins. These circumstances are promptly identified and corrected (Behaviour & Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Operations employees maintain control over the configuration of equipment and immediately report any suspected deviations or anomalies (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "The organization is able to recognise long-standing equipment issues and these issues have suitable action plans in place that are implemented in a timely manner based on priorities (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Documentation used for operations and maintenance work appropriately reflects the real state of the equipment. (Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Equipment labeling is sufficient to ensure that the correct devices can be operated and worked on, and is controlled so that unofficial labels do not exist. (Fact & Perception)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Reactivity Management" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Formal processes are in place to manage core reactivity at all times (Fact)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Activities that could affect core reactivity are conducted with particular care and caution (Behaviour & Perception)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Control of Modifications" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Processes are in place to control temporary and permanent modifications. (Fact)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees report that Work-Arounds are recognised, controlled and eliminated with priority (Perception)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Physical Working Conditions" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels report that their physical work environment promotes high standards of safety and performance (e.g. standards of housekeeping, provision of equipment and tools, guarding and posting of hazards, etc.). (Perception)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Activities to identify substandard conditions are carried out in a systematic way (e.g. housekeeping and inspection tours) and the issues identified are followed-up on.  (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels report that safety equipment (e.g. fall arrest equipment, hazardous chemical cabinets, radiation monitoring equipment, emergency response equipment etc.) is well maintained and that everybody takes good care of it. (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels perform appropriate tests and checks on safety equipment and do not use defective equipment or improvised tools. (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels report that they are consulted about their work environment and that they are expected to make suggestions for improvement. (Behaviour)" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Safety Performance Indicators" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "The organization uses safety targets and objectives (including proactive measures) in order to understand, achieve and improve performance at all levels (recognizing that “what gets measured, gets done”) (Behaviour )" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Action is taken as required when performance does not match the goals. (Behaviour)" });
            modelBuilder.Entity<IsfLevel2>().HasData(new IsfLevel2 { Id = ++isfLevel2Id, IsfLevel1Id = isfLevel1Id, LongName = "Employees at all levels report that they are periodically informed of safety performance results compared to targets and objectives and that this information is helpful. (Perception)" });
            #endregion
            
            modelBuilder.Entity<Isf>().HasData(new Isf { Id = ++isfId, Name = "IAEA Security Framework" });
            cvIsfId = isfId;
            #region IAEA_SECURITY
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "A Credible Threat Exists" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Adherence To Procedures" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Change Management" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Commitment And Responsibility" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Contingency Plans And Drills" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Coordination With Off-Site Organizations" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Decision-Making" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Determination Of Trustworthiness" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Effective Communications" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Expectations" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Feedback Process" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Improving Performance" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Information Security" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Interface With The Regulator" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Involvement Of Staff" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Leadership" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Learning And Improvement" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Management Oversight" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Motivation" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Nuclear Security Is Important" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Operations And Maintenance" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Performance Measurement" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Personal Accountability" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Professional Conduct" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Professionalism And Competence" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Quality Assurance" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Record Keeping" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Roles And Responsibilities" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Security Policy" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Self-Assessment" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Teamwork And Cooperation" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Training And Qualification" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Use Of Authority" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Vigilance" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Work Environment" });
            modelBuilder.Entity<IsfLevel1>().HasData(new IsfLevel1 { Id = ++isfLevel1Id, IsfId = isfId, LongName = "Work Management" });
            #endregion           
        }

        private static void SeedUtility(ModelBuilder modelBuilder)
        {
            int utilityId = 0;
            modelBuilder.Entity<Utility>().HasData(new Utility { Id = ++utilityId, ShortName = "COG", LongName = "CANDU Owners Group", 
                RatingNegativeLabel = "", RatingNeutralLabel = "", RatingPositiveLabel = "" });
            modelBuilder.Entity<Utility>().HasData(new Utility { Id = ++utilityId, ShortName = "CNL", LongName = "Canadian Nuclear Laboratories", IsfId = inpoIsfId,
                RatingNegativeLabel = "Negative", RatingNeutralLabel = "Neutral", RatingPositiveLabel = "Positive" });
            int cnlId = utilityId;
            modelBuilder.Entity<Utility>().HasData(new Utility { Id = ++utilityId, ShortName = "OPG", LongName = "Ontario Power Generation", IsfId = inpoIsfId,
                RatingNegativeLabel = "Negative", RatingNeutralLabel = "Neutral", RatingPositiveLabel = "Positive" });
            int opgId = utilityId;
            modelBuilder.Entity<Utility>().HasData(new Utility { Id = ++utilityId, ShortName = "BP", LongName = "Bruce Power", IsfId = inpoIsfId,
                RatingNegativeLabel = "Negative", RatingNeutralLabel = "Neutral", RatingPositiveLabel = "Positive" });
            int bpId = utilityId;
            modelBuilder.Entity<Utility>().HasData(new Utility { Id = ++utilityId, ShortName = "NBP", LongName = "New Brunswick Power", IsfId = inpoIsfId, 
                RatingNegativeLabel = "Negative", RatingNeutralLabel = "Neutral", RatingPositiveLabel = "Positive" });
            int nbpId = utilityId;
            modelBuilder.Entity<Utility>().HasData(new Utility { Id = ++utilityId, ShortName = "SNN", LongName = "Cernavodă", IsfId = cvIsfId, 
                RatingNegativeLabel = "Negative", RatingNeutralLabel = "Neutral", RatingPositiveLabel = "Positive" });
            int cvId = utilityId;

        int stdAnswerId = 0;
            
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = cnlId, Text = "Strongly Disagree", Position = 1, Value = 1 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = cnlId, Text = "Disagree", Position = 2, Value = 2 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = cnlId, Text = "Somewhat Disagree", Position = 3, Value = 3 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = cnlId, Text = "Neutral", Position = 4, Value = 4 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = cnlId, Text = "Somewhat Agree", Position = 5, Value = 5 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = cnlId, Text = "Agree", Position = 6, Value = 6 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = cnlId, Text = "Strongly Agree", Position = 7, Value = 7 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = cnlId, Text = "N/A", Position = 8, Value = 0 });

            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = opgId, Text = "Strongly Disagree", Position = 1, Value = 1 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = opgId, Text = "Disagree", Position = 2, Value = 2 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = opgId, Text = "Somewhat Disagree", Position = 3, Value = 3 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = opgId, Text = "Neutral", Position = 4, Value = 4 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = opgId, Text = "Somewhat Agree", Position = 5, Value = 5 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = opgId, Text = "Agree", Position = 6, Value = 6 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = opgId, Text = "Strongly Agree", Position = 7, Value = 7 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = opgId, Text = "N/A", Position = 8, Value = 0 });

            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = bpId, Text = "Strongly Disagree", Position = 1, Value = 1 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = bpId, Text = "Disagree", Position = 2, Value = 2 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = bpId, Text = "Somewhat Disagree", Position = 3, Value = 3 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = bpId, Text = "Neutral", Position = 4, Value = 4 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = bpId, Text = "Somewhat Agree", Position = 5, Value = 5 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = bpId, Text = "Agree", Position = 6, Value = 6 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = bpId, Text = "Strongly Agree", Position = 7, Value = 7 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = bpId, Text = "N/A", Position = 8, Value = 0 });

            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = nbpId, Text = "Strongly Disagree", Position = 1, Value = 1 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = nbpId, Text = "Disagree", Position = 2, Value = 2 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = nbpId, Text = "Somewhat Disagree", Position = 3, Value = 3 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = nbpId, Text = "Neutral", Position = 4, Value = 4 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = nbpId, Text = "Somewhat Agree", Position = 5, Value = 5 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = nbpId, Text = "Agree", Position = 6, Value = 6 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = nbpId, Text = "Strongly Agree", Position = 7, Value = 7 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = nbpId, Text = "N/A", Position = 8, Value = 0 });

            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = cvId, Text = "Total dezacord", Position = 1, Value = 1 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = cvId, Text = "Dezacord", Position = 2, Value = 2 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = cvId, Text = "Oarecum dezacord", Position = 3, Value = 3 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = cvId, Text = "Neutru", Position = 4, Value = 4 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = cvId, Text = "Oarecum de acord", Position = 5, Value = 5 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = cvId, Text = "De acord", Position = 6, Value = 6 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = cvId, Text = "Total de acord", Position = 7, Value = 7 });
            modelBuilder.Entity<StandardAnswers>().HasData(new { Id = ++stdAnswerId, Utility = cvId, Text = "N/A", Position = 8, Value = 0 });
        }

        private static void SeedLessonsLearnedTags(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<LessonLearnedTag>().HasData(new { Tag = "Planning(timing, preparation etc.)" });
            modelBuilder.Entity<LessonLearnedTag>().HasData(new { Tag = "Training" });
            modelBuilder.Entity<LessonLearnedTag>().HasData(new { Tag = "Team Orientation / Onboarding" });
            modelBuilder.Entity<LessonLearnedTag>().HasData(new { Tag = "Logistics(food, accommodation, rooms, computers etc)" });
            modelBuilder.Entity<LessonLearnedTag>().HasData(new { Tag = "Document reviews" });
            modelBuilder.Entity<LessonLearnedTag>().HasData(new { Tag = "Schedule" });
            modelBuilder.Entity<LessonLearnedTag>().HasData(new { Tag = "NSSCA Tool" });
            modelBuilder.Entity<LessonLearnedTag>().HasData(new { Tag = "Survey" });
            modelBuilder.Entity<LessonLearnedTag>().HasData(new { Tag = "Interviews" });
            modelBuilder.Entity<LessonLearnedTag>().HasData(new { Tag = "Focus Groups" });
            modelBuilder.Entity<LessonLearnedTag>().HasData(new { Tag = "Observations" });
            modelBuilder.Entity<LessonLearnedTag>().HasData(new { Tag = "Entrance Meeting" });
            modelBuilder.Entity<LessonLearnedTag>().HasData(new { Tag = "Exit Meeting" });
            modelBuilder.Entity<LessonLearnedTag>().HasData(new { Tag = "Communication" });
            modelBuilder.Entity<LessonLearnedTag>().HasData(new { Tag = "Follow up actions/ recommendations" });
            modelBuilder.Entity<LessonLearnedTag>().HasData(new { Tag = "Nuclear Safety Culture Monitoring" });
            modelBuilder.Entity<LessonLearnedTag>().HasData(new { Tag = "Security Culture" });
            modelBuilder.Entity<LessonLearnedTag>().HasData(new { Tag = "Other" });
        }
    }
}


