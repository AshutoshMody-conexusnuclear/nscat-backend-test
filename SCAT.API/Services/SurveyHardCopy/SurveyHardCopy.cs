using Leadtools;

using Microsoft.Extensions.Configuration;

using SCAT.API.Repositories;
using SCAT.API.Services.SurveyHardCopy;
using SCAT.Domain;

using System;
using System.IO;
using System.Threading.Tasks;

namespace SCAT.API.Services
{
    public interface ISurveyHardCopy
    {
        public Task<Guid> MakeSurveyDoc(string userEmail, bool isUtilityAdmin, int surveyId, Stream outputStream);
        public Task CreateMasterForm(string userEmail, bool isUtilityAdmin, string filepath);
        public Task RecordResponse(string userEmail, bool isUtilityAdmin, int surveyId, string responseFile);
    }

    public class HardCopyServices : ISurveyHardCopy
    {
        private readonly ISurveyRepo surveyRepo;
        private readonly IConfiguration configuration;

        public HardCopyServices(ISurveyRepo surveyRepo, IConfiguration configuration)
        {
            this.surveyRepo = surveyRepo;
            this.configuration = configuration;

            // Xceed License
            // Xceed.Words.NET.Licenser.LicenseKey = HCC.XceedLicense(configuration);

            // LeadTools License
            string keyFileName = HCC.LeadToolKeyFile(configuration);
            string licFileName = HCC.LeadToolLicFile(configuration);
            if (File.Exists(keyFileName) && File.Exists(licFileName))
            {
                string key = File.ReadAllText(keyFileName);
                RasterSupport.SetLicense(licFileName, key);
                if (RasterSupport.KernelExpired)
                {
                    ScatException.Throw("Leadtools license is invalid", ScatException.ErrorCode.BadRequest);
                }
            }
        }

        public async Task<Guid> MakeSurveyDoc(string userEmail, bool isUtilityAdmin, int surveyId, Stream outputStream)
        {
            Survey survey = await surveyRepo.GetComposerView(userEmail, isUtilityAdmin, surveyId);
            if (survey != null)
            {
                DocFileCreator docFileCreator = new();
                docFileCreator.MakeSurveyDoc(survey, outputStream);
            }
            else
            {
                ScatException.Throw("Survey not found or not accesible.",
                    ScatException.ErrorCode.BadRequest);
            }
            return survey.LinkGuid;
        }

        public async Task CreateMasterForm(string userEmail, bool isUtilityAdmin, string filepath)
        {
            MasterFormCreator mfc = new(surveyRepo, configuration);
            await mfc.Create(userEmail, isUtilityAdmin, filepath);
        }
        
        public async Task RecordResponse(string userEmail, bool isUtilityAdmin, int surveyId, string responseFile)
        {
            ResponseRecorder rr = new(surveyRepo, configuration);
            await rr.RecordResponse(userEmail, isUtilityAdmin, surveyId, responseFile);
        }
    }
}