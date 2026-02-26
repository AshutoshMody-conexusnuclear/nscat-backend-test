using AutoMapper;

using Leadtools;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using SCAT.API.Services;

using System;
using System.Net;

namespace SCAT.API.Controllers
{
    [ApiController]
    [ApiExplorerSettings(IgnoreApi = true)]
    public class ErrorController : Controller
    {

        private const string PREFIX = "api/Exceptions";
        private const string TEST = PREFIX + "/Test/{code}";
        public const string ERROR_ROUTE = "/errors";

        private readonly ILogger<ErrorController> logger;

        public ErrorController(ILogger<ErrorController> logger)
        {
            this.logger = logger;
        }

        [Route(ERROR_ROUTE)]
        [AllowAnonymous]
        public IActionResult HandleGetErrors()
        {
            var exceptionContext = HttpContext.Features.Get<IExceptionHandlerFeature>();
            var request = HttpContext.Features.Get<IHttpRequestFeature>();

            string type = exceptionContext.Error.GetType().Name;
            string title = request.RawTarget;
            string instance = "Instance Unknown";
            string detail = exceptionContext.Error.Message;
            var statusCode = HttpStatusCode.ServiceUnavailable;
            bool error = true;
            switch (exceptionContext.Error.GetType().Name)
            {
                case nameof(ScatException):
                    {
                        error = false;
                        ScatException ex = (ScatException)exceptionContext.Error;
                        detail = ex.ScatMessage;
                        instance = string.Format("File:[{0}] Line:[{1}] Method:[{2}]",
                            ex.CallerFile, ex.CallerLine, ex.CallerMethod);
                        statusCode = ex.ScatErrorCode switch
                        {
                            ScatException.ErrorCode.NotFound => HttpStatusCode.NotFound,
                            ScatException.ErrorCode.MissingParameters => HttpStatusCode.BadRequest,
                            ScatException.ErrorCode.BadRequest => HttpStatusCode.BadRequest,
                            ScatException.ErrorCode.Unauthorized => HttpStatusCode.Forbidden, // reserved for activity team member access violations
                            ScatException.ErrorCode.ServiceUnavailable=> HttpStatusCode.ServiceUnavailable,
                            _ => HttpStatusCode.ServiceUnavailable,
                        };
                    }
                    break;

                case nameof(DbUpdateConcurrencyException):
                    {
                        DbUpdateConcurrencyException ex = (DbUpdateConcurrencyException)exceptionContext.Error;
                        detail = ex.InnerException != null ? ex.InnerException.Message : string.Empty;
                        statusCode = HttpStatusCode.BadRequest;
                    }
                    break;

                case nameof(DbUpdateException):
                    {
                        DbUpdateException ex = (DbUpdateException)exceptionContext.Error;
                        detail = ex.InnerException != null ? ex.InnerException.Message : string.Empty;
                        statusCode = HttpStatusCode.BadRequest;
                    }
                    statusCode = HttpStatusCode.BadRequest;
                    break;
                
                case nameof(AutoMapperMappingException):
                    detail = exceptionContext.Error != null ? exceptionContext.Error.Message : string.Empty;
                    statusCode = HttpStatusCode.ServiceUnavailable;
                    break;

                case nameof(RasterException):
                    RasterException rasterException = (RasterException)exceptionContext.Error;
                    if (rasterException.Code == RasterExceptionCode.NoLicense ||
                        rasterException.Code == RasterExceptionCode.InvalidLicenseVersion)
                    {
                        detail = "The Leadtools license is missing. Contact the administrator.";
                    }
                    statusCode = HttpStatusCode.ServiceUnavailable;
                    break;
                
                case nameof(LeadtoolsException):
                    LeadtoolsException leadtoolException = (RasterException)exceptionContext.Error;
                    detail = $"The operation encounterd a problem. {leadtoolException.Message}. Contact the administrator.";
                    statusCode = HttpStatusCode.ServiceUnavailable;
                    break;

                default:
                    detail = exceptionContext.Error.Message;
                    statusCode = HttpStatusCode.ServiceUnavailable;
                    break;
            }
            if (statusCode != HttpStatusCode.Forbidden)
            {
                if (error)
                {
                    logger.LogError($"{Environment.NewLine}**** Exception type: {type}" +
                        $"{Environment.NewLine}\tTitle: {title}" +
                        $"{Environment.NewLine}\tInstance: {instance}" +
                        $"{Environment.NewLine}\tStatus Code: {statusCode}" +
                        $"{Environment.NewLine}\tDetail: {detail}");
                }
                else
                {
                    logger.LogWarning($"{Environment.NewLine}**** Exception type: {type}" +
                        $"{Environment.NewLine}\tTitle: {title}" +
                        $"{Environment.NewLine}\tInstance: {instance}" +
                        $"{Environment.NewLine}\tStatus Code: {statusCode}" +
                        $"{Environment.NewLine}\tDetail: {detail}");
                }
            }

            return Problem(
                type: type,
                title: title,
                instance: instance,
                statusCode: (int)statusCode,
                detail: detail);
        }

        [HttpGet, Route(TEST)]
        [AllowAnonymous]
        public IActionResult Test(int code)
        {
            ScatException.Throw("Test message", (ScatException.ErrorCode)code);
            return Ok();
        }

    }
}
