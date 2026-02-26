using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Configuration;

using SCAT.API.Services;
using SCAT.API.Services.Reports;
using SCAT.Data;
using SCAT.Domain;

using System;
using System.IO;
using System.Threading.Tasks;

namespace SCAT.API.Controllers
{
    [ApiController]
    public class ReportController : Controller
    {
        private const string PREFIX = "api/Report";
        private const string SURVEY_RESPONSE_EXPORT = PREFIX + "/SurveyResponseExport/{activityId}";
        private const string INTERVIEW_RESPONSE_EXPORT = PREFIX + "/InterviewResponseExport/{activityId}";
        private const string OBSERVATIONS_EXPORT = PREFIX + "/ObservationsExport/{activityId}";

        private const string REALTIME_SURVEY_REPORT_DOWNLOAD = PREFIX + "/RealtimeSurveyDownload/{surveyId}/{low}/{high}";

        private const string REALTIME_INTERVEIW_REPORT = PREFIX + "/RealtimeInterview/{activityId}";
        private const string REALTIME_INTERVEIW_REPORT_DOWNLOAD = PREFIX + "/RealtimeInterviewDownload/{activityId}";

        private const string CULTURAL_PATTERN_RANK_ORDER = PREFIX + "/CulturalPatternRankOrder";
        private const string CULTURAL_PATTERN_RANK_ORDER_DOWNLOAD = PREFIX + "/CulturalPatternRankOrderDownload";

        private const string THEMES_REPORT = PREFIX + "/Themes/{activityId}";
        private const string THEMES_REPORT_DOWNLOAD = PREFIX + "/ThemesDownload/{activityId}";

        private const string TRENDING_REPORT = PREFIX + "/Trending";

        private const string SURVEY_INTERVIEW_COMPARISON_REPORT = PREFIX + "/SurveyInterviewComparison/{activityId}";

        private readonly ScatDbContext dbContext;
        private readonly IConfiguration configuration;
        private readonly IActivitySecurityService activitySecurity;

        public ReportController(ScatDbContext dbContext, IConfiguration configuration, IActivitySecurityService activitySecurity)
        {
            this.dbContext = dbContext;
            this.configuration = configuration;
            this.activitySecurity = activitySecurity;
        }

        [HttpGet, Route(SURVEY_RESPONSE_EXPORT)]
        public async Task<IActionResult> SurveyResponseExport(int activityId)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity .TryReadReportByActivity(HttpContext.User.Identity.Name, isUtilityAdmin, activityId);

            SurveyDataExport exporter = new(dbContext);
            var csvStream = await exporter.RunExport(HttpContext.User.Identity.Name, isUtilityAdmin, activityId);
            string filename = string.Format($"Survey_Response_Export_{exporter.SurveyGuid}.csv");
            return FileActionResult(csvStream, filename);
        }

        [HttpGet, Route(INTERVIEW_RESPONSE_EXPORT)]
        public async Task<IActionResult> InterviewResponseExport(int activityId)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryReadReportByActivity(HttpContext.User.Identity.Name, isUtilityAdmin, activityId);

            InterviewDataExport exporter = new(dbContext);
            var csvStream = await exporter.RunExport(HttpContext.User.Identity.Name, isUtilityAdmin, activityId);
            string filename = string.Format($"Interview_Response_Export_{exporter.ActivityTitle}.csv");
            return FileActionResult(csvStream, filename);
        }
        
        [HttpGet, Route(OBSERVATIONS_EXPORT)]
        public async Task<IActionResult> ObservationsExport(int activityId)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryReadReportByActivity(HttpContext.User.Identity.Name, isUtilityAdmin, activityId);

            ObservationDataExport exporter = new(dbContext);
            var csvStream = await exporter.RunExport(HttpContext.User.Identity.Name, isUtilityAdmin, activityId);
            string filename = string.Format($"Observations_Export_{exporter.ActivityTitle}.csv");
            return FileActionResult(csvStream, filename);
        }

        [HttpGet, Route(REALTIME_SURVEY_REPORT_DOWNLOAD)]
        public async Task<IActionResult> RealtimeSurveyDownload(int surveyId, double low, double high)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryReadReportBySurvey(HttpContext.User.Identity.Name, isUtilityAdmin, surveyId);

            RealTimeSurveyResults reporter = new(dbContext, CommentConfidentialityThreshold());
            await reporter.RunReport(HttpContext.User.Identity.Name, isUtilityAdmin, surveyId, low, high);
            string filename = string.Format($"Survey_Report_{reporter.SurveyGuid}.csv");
            var csvStream = reporter.CsvResults();
            return FileActionResult(csvStream, filename);
        }

        [HttpGet, Route(REALTIME_INTERVEIW_REPORT)]
        public async Task<IActionResult> RealtimeInterview(int activityId)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryReadReportByActivity(HttpContext.User.Identity.Name, isUtilityAdmin, activityId);

            RealTimeInterviewResults reporter = new(dbContext);
            await reporter.RunReport(HttpContext.User.Identity.Name, isUtilityAdmin, activityId);
            var results = reporter.Results();
            return Ok(results);
        }

        [HttpGet, Route(REALTIME_INTERVEIW_REPORT_DOWNLOAD)]
        public async Task<IActionResult> RealtimeInterviewDownload(int activityId)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryReadReportByActivity(HttpContext.User.Identity.Name, isUtilityAdmin, activityId);

            RealTimeInterviewResults reporter = new(dbContext);
            await reporter.RunReport(HttpContext.User.Identity.Name, isUtilityAdmin, activityId);
            string filename = string.Format($"Interivew_Report_{reporter.ActivityTitle}.csv");
            var csvStream = reporter.CsvResults();
            return FileActionResult(csvStream, filename);
        }

        [HttpGet, Route(CULTURAL_PATTERN_RANK_ORDER)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> CulturalPatternRankOrder(
            [FromQuery(Name = "startDate")] DateTime startDate,
            [FromQuery(Name = "endDate")] DateTime endDate,
            [FromQuery(Name = "utilities")] string[] utilities)
        {
            CulturalPatternRankOrder reporter = new(dbContext);
            await reporter.RunReport(startDate, endDate, utilities);
            var results = reporter.Results();
            return Ok(results);
        }

        [HttpGet, Route(CULTURAL_PATTERN_RANK_ORDER_DOWNLOAD)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> CulturalPatternRankOrderDownload(
            [FromQuery(Name = "startDate")] DateTime startDate,
            [FromQuery(Name = "endDate")] DateTime endDate,
            [FromQuery(Name = "utilities")] string[] utilities)
        {
            CulturalPatternRankOrder reporter = new(dbContext);
            await reporter.RunReport(startDate, endDate, utilities);
            string filename = string.Format($"Cultural_Pattern_Rank_Order_Report.csv");
            var csvStream = reporter.CsvResults();
            return FileActionResult(csvStream, filename);
        }

        [HttpGet, Route(THEMES_REPORT)]
        public async Task<IActionResult> Themes(int activityId)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryReadReportByActivity(HttpContext.User.Identity.Name, isUtilityAdmin, activityId);

            Themes reporter = new(dbContext);
            await reporter.RunReport(HttpContext.User.Identity.Name, isUtilityAdmin, activityId);
            var result = reporter.Results();
            return Ok(result);
        }

        [HttpGet, Route(THEMES_REPORT_DOWNLOAD)]
        public async Task<IActionResult> ThemesDownload(int activityId)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryReadReportByActivity(HttpContext.User.Identity.Name, isUtilityAdmin, activityId);

            Themes reporter = new(dbContext);
            await reporter.RunReport(HttpContext.User.Identity.Name, isUtilityAdmin, activityId);
            string filename = string.Format($"Themes_Report_{reporter.ActivityTitle}.csv");
            var csvStream = reporter.CsvResults();
            return FileActionResult(csvStream, filename);
        }

        [HttpGet, Route(TRENDING_REPORT)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> Trending([FromQuery(Name = "activityIDs")] int [] activityIds)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);

            Trending reporter = new(dbContext);
            await reporter.RunReport(HttpContext.User.Identity.Name, isUtilityAdmin, activityIds);
            var results = reporter.Results();
            return Ok(results);
        }

        [HttpGet, Route(SURVEY_INTERVIEW_COMPARISON_REPORT)]
        public async Task<IActionResult> SurveyInterviewComparison(int activityId)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryReadReportByActivity(HttpContext.User.Identity.Name, isUtilityAdmin, activityId);

            SurveyInterviewComparisons reporter = new(dbContext);
            await reporter.RunReport(HttpContext.User.Identity.Name, isUtilityAdmin, activityId);
            var results = reporter.Results();
            return Ok(results);
        }

        private int CommentConfidentialityThreshold()
        {
            if (!int.TryParse(configuration["RTSR_ConfidentialityThreshold"], out int result))
            {
                result = 5;
            }
            return result;
        }

        private IActionResult FileActionResult(MemoryStream csvStream, string filename)
        {
            var bytes = csvStream.ToArray();
            filename = filename.Replace(' ', '_');
            new FileExtensionContentTypeProvider().TryGetContentType(filename, out string contentType);
            IActionResult result = File(bytes, contentType, filename);
            return result;
        }
    }
}
