
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Configuration;

using SCAT.API.Services;
using SCAT.API.Services.SurveyHardCopy;
using SCAT.Domain;

using System;
using System.IO;
using System.Threading.Tasks;

namespace SCAT.API.Controllers
{
    [ApiController]
    public class SurveyHardCopyController : Controller
    {
        private const string PREFIX = "/api/SurveyHardCopy";
        private const string GETDOC = PREFIX + "/GetAsDoc/{surveyId:int}";
        private const string UPLOAD_MASTER = PREFIX + "/UploadMasterPdf";
        private const string UPLOAD_RESP = PREFIX + "/UploadResponsePdf/{surveyId:int}";

        private readonly ISurveyHardCopy surveyHardCopy;
        private readonly IConfiguration configuration;
        private readonly IActivitySecurityService activitySecurity;

        public SurveyHardCopyController(ISurveyHardCopy surveyHardCopy, IConfiguration configuration, IActivitySecurityService activitySecurity)
        {
            this.surveyHardCopy = surveyHardCopy;
            this.configuration = configuration;
            this.activitySecurity = activitySecurity;
        }

        [HttpGet, Route(GETDOC)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> GetSurveyDoc(int surveyId)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            MemoryStream outputStream = new();
            Guid surveyGuid = await surveyHardCopy.MakeSurveyDoc(
                HttpContext.User.Identity.Name, 
                isUtilityAdmin, 
                surveyId, 
                outputStream);
            string downloadFile = $"{surveyGuid.ToString().ToUpper()}.docx";
            return DownloadFile(outputStream, downloadFile);
        }

        [HttpPost, Route(UPLOAD_MASTER)]
        [Authorize(Policy = ClaimStore.UtilityAdminPolicy)]
        public async Task<IActionResult> UploadMaster(IFormFile file)
        {
            if (file == null)
            {
                ScatException.Throw("No file specified", ScatException.ErrorCode.MissingParameters);
            }

            string filepath = await UploadFile(file);
            await surveyHardCopy.CreateMasterForm(HttpContext.User.Identity.Name, true, filepath);
            System.IO.File.Delete(filepath);
            return Ok(); 
        }

        [HttpPost, Route(UPLOAD_RESP)]
        // Available to utilty admin and activity team leads and team members
        public async Task<IActionResult> UploadResponse(int surveyId, IFormFile file)
        {
            (_, bool isUtilityAdmin) = ClaimStore.InspectClaims(HttpContext.User.Claims);
            await activitySecurity.TryWriteSurvey(HttpContext.User.Identity.Name, isUtilityAdmin, surveyId);

            if (file == null)
            {
                ScatException.Throw("No file specified", ScatException.ErrorCode.MissingParameters);
            }

            if (file.Length <= 0)
            {
                ScatException.Throw("No file received", ScatException.ErrorCode.BadRequest);
            }

            string responseFile = System.IO.Path.Combine(HCC.SurveyTmpPath(configuration),
                string.Format(@"response_{0}.pdf", System.Guid.NewGuid()));

            using (var stream = System.IO.File.Create(responseFile))
            {
                await file.CopyToAsync(stream);
            }

            await surveyHardCopy.RecordResponse(HttpContext.User.Identity.Name, isUtilityAdmin, surveyId, responseFile);

            System.IO.File.Delete(responseFile);
            return Ok();
        }

        private IActionResult DownloadFile(MemoryStream srcStream, string filename)
        {
            var bytes = srcStream.ToArray();
            new FileExtensionContentTypeProvider().TryGetContentType(filename, out string contentType);
            IActionResult result = File(bytes, contentType, filename);
            return result;
        }

        /* 
         * Uploads a file to the Scat Storage Temp directory using a temporary filename and returns
         * that filename
         */
        private async Task<string> UploadFile(IFormFile file) 
        {
            if (file.Length <= 0)
            {
                ScatException.Throw("No file received", ScatException.ErrorCode.BadRequest);
            }

            string filepath = System.IO.Path.Combine(HCC.SurveyTmpPath(configuration), 
                string.Format(@"{0}.pdf", System.Guid.NewGuid()));

            using (var stream = System.IO.File.Create(filepath))
            {
                await file.CopyToAsync(stream);
            }
            return filepath;
        }
    }
}
