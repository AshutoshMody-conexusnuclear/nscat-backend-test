using Leadtools;

using System;
using System.IO;

namespace SurveyPdfReader
{
    class Program
    {
        private static readonly int SUCCESS = 0;
        private static readonly int FAILURE = -1;

        static int Main(string[] args)
        {
            if (args.Length < 7)
            {
                Console.Error.WriteLine("Missing Arguments");
                return FAILURE;
            }
            int argix = 0;
            string surveyIdText = args[argix++];
            string masterForm = args[argix++];
            string scannedFile = args[argix++];
            string outputFile = args[argix++];
            string ltLicenseFile = args[argix++];
            string ltKeyFile = args[argix++];
            string ltRuntimePath = args[argix++];

            bool parseOk = int.TryParse(surveyIdText, out int surveyId);
            if (!parseOk)
            {
                Console.Error.WriteLine($"Cannot parse Survey Id from {surveyIdText}");
                return FAILURE;
            }
            if (!Directory.Exists(masterForm))
            {
                Console.Error.WriteLine($"No such master {masterForm}");
                return FAILURE;
            }
            if (!File.Exists(scannedFile))
            {
                Console.Error.WriteLine($"No such file {scannedFile}");
                return FAILURE;
            }
            if (!File.Exists(ltLicenseFile))
            {
                Console.Error.WriteLine($"No such file {ltLicenseFile}");
                return FAILURE;
            }
            if (!File.Exists(ltKeyFile))
            {
                Console.Error.WriteLine($"No such file {ltKeyFile}");
                return FAILURE;
            }
            if (!Directory.Exists(ltRuntimePath))
            {
                Console.Error.WriteLine($"No such folder {ltRuntimePath}");
                return FAILURE;
            }

            try
            {
                // Check License
                string key = System.IO.File.ReadAllText(ltKeyFile);
                RasterSupport.SetLicense(ltLicenseFile, key);
                if (RasterSupport.KernelExpired)
                {
                    Console.Error.WriteLine("No license");
                    return FAILURE;
                }
                if (RasterSupport.IsLocked(RasterSupportType.Forms))
                {
                    Console.Error.WriteLine("Forms Locked");
                    return FAILURE;
                }
                if (RasterSupport.IsLocked(RasterSupportType.OcrLEAD) 
                    & RasterSupport.IsLocked(RasterSupportType.OcrOmniPage))
                {
                    Console.Error.WriteLine("OcrLead Locked");
                    return FAILURE;
                }

                ResponseProcessor rp = new ResponseProcessor(masterForm, ltRuntimePath);
                rp.Process(scannedFile, outputFile);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Exception: " + ex.Message);
                return FAILURE;
            }
            return SUCCESS;
        }
    }
}
