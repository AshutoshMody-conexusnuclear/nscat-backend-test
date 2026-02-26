using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

using SCAT.API.Repositories;
using SCAT.API.Services;
using SCAT.API.Services.SurveyHardCopy;
using SCAT.API.Util;
using SCAT.Data;
using SCAT.Domain;

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace SCAT.API
{
    public class Startup
    {

        private readonly string CorsPolicyName = "myCorsPolicy";
        private IConfiguration Configuration { get; }
        private readonly bool isDevelopment = false;

        public Startup(IConfiguration configuration, IWebHostEnvironment env)
        {
            Configuration = configuration;
            isDevelopment = env.IsDevelopment();
        }

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddSpaStaticFiles(opt => { opt.RootPath = "wwwroot"; });

            // Cause all controllers to require authentication unless decorated with [AllowAnonymous]
            services.AddControllers(options => options.Filters.Add(new AuthorizeFilter()));

            services.AddScoped<IActivityRepo, ActivityRepo>();
            services.AddScoped<IInterviewRepo, InterviewRepo>();
            services.AddScoped<IIsfRepo, IsfRepo>();
            services.AddScoped<IIsfReverseLookup, IsfReverseLookup>();
            services.AddScoped<ILessonLearnedRepo, LessonLearnedRepo>();
            services.AddScoped<IObservationRepo, ObservationRepo>();
            services.AddScoped<IQuestionPoolRepo, QuestionPoolRepo>();
            services.AddScoped<IRecommendationRepo, RecommendationRepo>();
            services.AddScoped<IActivitySecurityService, ActivitySecurityService>();
            services.AddScoped<IScatIdentityService, ScatIdentityService>();
            services.AddScoped<ISurveyHardCopy, HardCopyServices>();
            services.AddScoped<ISurveyRepo, SurveyRepo>();
            services.AddScoped<IThemeRepo, ThemeRepo>();
            services.AddScoped<ITrainingRepo, TrainingRepo>();
            services.AddScoped<IUserAccountsRepo, UserAccountsRepo>();
            services.AddScoped<IUtilityRepo, UtilityRepo>();

            string[] headers = { "content-disposition" };
            services.AddCors(
                options =>
            {
                options.AddPolicy(CorsPolicyName,
                    builder =>
                    builder.AllowAnyOrigin()
                    .AllowAnyHeader()
                    .WithExposedHeaders(headers)
                    .AllowAnyMethod());
            });

            services.AddControllers()
                .AddJsonOptions(options =>
               {
                   options.JsonSerializerOptions.IgnoreNullValues = true;
               });

            services.AddAutoMapper(Assembly.GetExecutingAssembly());

            int dbTimeoutValue = 120;
            string dbTimeoutText = Configuration["ScatDbTimeoutSeconds"];
            if (string.IsNullOrEmpty(dbTimeoutText)
                || !int.TryParse(dbTimeoutText, out dbTimeoutValue))
            {
                ScatException.Throw("Non-integer or missing ScatDbTimeoutSeconds in appsettings file",
                    ScatException.ErrorCode.MissingParameters);
            }

            services.AddDbContext<ScatDbContext>(opt =>
            opt.UseSqlServer(
            Configuration.GetConnectionString("ScatDbConnection"),
                sqlServerOptions =>
                {
                    sqlServerOptions.CommandTimeout(dbTimeoutValue);
                    sqlServerOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(30),
                    errorNumbersToAdd: null);
                })
                //.EnableSensitiveDataLogging()
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking));

            ConfigureIdentity(services);

            if (isDevelopment)
            {
                ConfigureSwagger(services);
            }
        }

        private void ConfigureIdentity(IServiceCollection services)
        {
            services.AddDefaultIdentity<UserAccount>(options => options.SignIn.RequireConfirmedAccount = false)
                .AddEntityFrameworkStores<ScatDbContext>();

            services.AddAuthentication(authOpts =>
            {
                authOpts.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                authOpts.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(bearerOpts =>
            {
                bearerOpts.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        // SCAT UserAccount
                        var userManager = context.HttpContext.RequestServices
                        .GetRequiredService<UserManager<UserAccount>>();

                        // Get Claims Information
                        var user = userManager.GetUserAsync(context.HttpContext.User);

                        if (user == null)
                        {
                            context.Fail("Unauthorized");
                        }
                        return Task.CompletedTask;
                    }
                };
                bearerOpts.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = Configuration["JwtIssuer"],
                    ValidAudience = Configuration["JwtAudience"],
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(Configuration["JwtSecurityKey"]))
                };
            });

            services.AddAuthorization(authOpts =>
            {
                authOpts.AddPolicy(ClaimStore.CogAdminPolicy, policy => policy.RequireClaim(ClaimStore.CogAdminClaim.Type));
                authOpts.AddPolicy(ClaimStore.UtilityAdminPolicy, policy => policy.RequireClaim(ClaimStore.UtilityAdminClaim.Type));
                authOpts.AddPolicy(ClaimStore.AnyAdminPolicy, policy => policy.RequireClaim(ClaimStore.AnyAdminClaim.Type));
            });
        }

        private static void ConfigureSwagger(IApplicationBuilder app)
        {
            app.UseSwagger();
            // Enable middleware to serve swagger-ui (HTML, JS, CSS, etc.),
            // specifying the Swagger JSON endpoint.
            app.UseSwaggerUI(c =>
            {
                c.SwaggerEndpoint("/swagger/v1/swagger.json", "SCAT API V1");
                c.DocumentTitle = "SCAT API";
            });
        }
        private static void ConfigureSwagger(IServiceCollection services)
        {
            services.AddSwaggerGen();
            services.AddMvcCore().AddApiExplorer();
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env,
            UserManager<UserAccount> userManager, ScatDbContext dbContext)
        {
            if (env.IsDevelopment())
            {
#if false
                app.UseDeveloperExceptionPage();
#else
                app.UseExceptionHandler(SCAT.API.Controllers.ErrorController.ERROR_ROUTE);
#endif
                SeedData.SeedTestUsers(userManager, dbContext);
                ConfigureSwagger(app);
            }
            else
            {
                app.UseExceptionHandler(SCAT.API.Controllers.ErrorController.ERROR_ROUTE);
            }


            // Pipeline in recommended order.
            // Unused items are kept for reference.
            app.UseHttpsRedirection();
            //app.UseStaticFiles();
            //app.UseCookiePolicy();
            app.UseRouting();
            //app.UseRequestLocalization();
            app.UseCors(CorsPolicyName);
            app.UseAuthentication();
            app.UseAuthorization();
            //app.UseSession();
            //app.UseResponseCompression();
            //app.UseResponseCaching();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });

            app.UseSpaStaticFiles();
            app.UseSpa(builder =>
            {
                //if (env.IsDevelopment())
                //{
                //    builder.UseProxyToSpaDevelopmentServer("http://localhost:8080");
                //}
            });
            SeedRootUser(userManager, dbContext);

            CreateScatStorageArea();
        }

        private void SeedRootUser(UserManager<UserAccount> userManager, ScatDbContext dbContext)
        {
            SCAT.Domain.Utility COG = dbContext.Utility.FirstOrDefault(u => u.ShortName == "COG");
            dbContext.Attach(COG);

            UserAccount rootUser = new()
            {
                Email = Configuration["MasterUserEmail"],
                UserName = Configuration["MasterUserEmail"],
                FirstName = "Scat",
                LastName = "Master",
                EmailConfirmed = false,
                TwoFactorEnabled = false,
                Enabled = true,
                OwnerUtility = COG
            };
            SeedData.SeedUser(userManager, rootUser, Configuration["MasterUserPassword"], true, false);
        }

        private void CreateScatStorageArea()
        {
            string rootPath = HCC.StorageRoot(Configuration);
            if (!Directory.Exists(rootPath))
            {
                Directory.CreateDirectory(rootPath);
            }

            string surveyTmpPath = HCC.SurveyTmpPath(Configuration);
            if (!Directory.Exists(surveyTmpPath))
            {
                Directory.CreateDirectory(surveyTmpPath);
            }

            string surveyMasterFormsPath = HCC.SurveyMasterFormsPath(Configuration);
            if (!Directory.Exists(surveyMasterFormsPath))
            {
                Directory.CreateDirectory(surveyMasterFormsPath);
            }
        }
    }
}
