using Microsoft.Extensions.Configuration;

using SCAT.API.Repositories;
using SCAT.API.ViewModels.MappingProfiles;
using SCAT.Domain;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCAT.API.Services.SurveyHardCopy
{
    public class ResponseRecorder
    {
        private readonly ISurveyRepo surveyRepo;
        private readonly IConfiguration configuration;

        enum ResultFileStates
        {
            ExpectKey = 0,
            ExpectChoice,
            ExpectQuestionComment,
            ExpectSurveyComment
        };

        // The items collected for storage into the database
        private int collectedSurveyElementId = 0;
        private int collectedChoiceNumber = 0;
        private string collectedComment = string.Empty;
        private List<SurveyResponseElement> collectedResponseElements = null;
        private Survey responseView = null;

        public ResponseRecorder(ISurveyRepo surveyRepo, IConfiguration configuration)
        {
            this.surveyRepo = surveyRepo;
            this.configuration = configuration;
        }

        public async Task RecordResponse(string userEmail, bool isUtilityAdmin, int surveyId, string responseFile)
        {
            var guid = await surveyRepo.GetLinkGuid(userEmail, isUtilityAdmin, surveyId, true, true);
            string masterForm = Path.Combine(HCC.SurveyMasterFormsPath(configuration), guid.ToString().ToUpper());
            string extractFile = System.IO.Path.Combine(HCC.SurveyTmpPath(configuration),
                string.Format(@"result_{0}.txt", System.Guid.NewGuid()));

            await RunExtractionProcess(surveyId, responseFile, masterForm, extractFile);

            var surveyResponse = await ParseExtractFile(surveyId, guid, extractFile);
            await surveyRepo.SaveResponseFromScan(surveyResponse);

            try { File.Delete(extractFile); }
            catch (Exception) { }
        }

        private async Task<SurveyResponse> ParseExtractFile(int surveyId, Guid guid, string extractFile)
        {
            responseView = await surveyRepo.GetResponseView(guid);

            var resultLines = await File.ReadAllLinesAsync(extractFile);

            SurveyResponse surveyResponse = new();
            surveyResponse.SurveyId = surveyId;
            surveyResponse.LinkGuid = guid;
            surveyResponse.ElapsedTime = 0;
            collectedResponseElements = new();
            surveyResponse.SurveyAnswers = collectedResponseElements;

            ResultFileStates state = ResultFileStates.ExpectKey;

            // The items currently being worked on
            int currentChoiceNumber = 0;
            int currentSurveyElementId = 0;

            foreach (var line in resultLines)
            {
                switch (state)
                {
                    case ResultFileStates.ExpectKey:
                        if (line.StartsWith(HCC.OMR_QUEST_PREFIX))
                        {
                            var split = line.Split(',');
                            string qText = split[0][HCC.OMR_QUEST_PREFIX.Length..];
                            string cText = split[1][HCC.OMR_CHOICE_PREFIX.Length..];

                            if (int.TryParse(qText, out currentSurveyElementId) &&
                                int.TryParse(cText, out currentChoiceNumber))
                            {
                                ProcessKeyLine(currentSurveyElementId);
                                state = ResultFileStates.ExpectChoice;
                            }
                        }
                        else if (line.StartsWith(HCC.ICR_QCMT_PREFIX))
                        {
                            string qText = line[HCC.ICR_QCMT_PREFIX.Length..];
                            if (int.TryParse(qText, out currentSurveyElementId))
                            {
                                ProcessKeyLine(currentSurveyElementId);
                                state = ResultFileStates.ExpectQuestionComment;
                            }
                        }
                        else if (line.StartsWith(HCC.ICR_SCMT_NAME))
                        {
                            state = ResultFileStates.ExpectSurveyComment;
                        }
                        break;

                    case ResultFileStates.ExpectChoice:
                        int choiceFlag;
                        if (int.TryParse(line, out choiceFlag))
                        {
                            if (choiceFlag != 0)
                            {
                                collectedChoiceNumber = currentChoiceNumber;
                            }
                        }
                        state = ResultFileStates.ExpectKey;
                        break;

                    case ResultFileStates.ExpectQuestionComment:
                        collectedComment = MappingProfile.SurveyCommentClean(line);
                        state = ResultFileStates.ExpectKey;
                        break;

                    case ResultFileStates.ExpectSurveyComment:
                        string surveyComment = MappingProfile.SurveyCommentClean(line);
                        if (!string.IsNullOrEmpty(surveyComment))
                        {
                            surveyResponse.Comment = new ThemeTaggable()
                            {
                                Text = surveyComment
                            };
                        }
                        break;
                }
            }

            if (collectedResponseElements.Count == 0 
                || collectedResponseElements.Last().SurveyElementId != currentSurveyElementId)
            {
                ProcessKeyLine(currentSurveyElementId, true);
            }
            return surveyResponse;
        }

        /*
         * If the question number (SurveyElementId) being scanned has changed, then add the collected data to the database
         */
        private void ProcessKeyLine(int currentSurveyElementId, bool endOfFile = false)
        {
            if (collectedSurveyElementId != 0
                && (collectedSurveyElementId != currentSurveyElementId || endOfFile))
            {
                // Save to database if extracted item id is expected
                var se = responseView.SurveyElement.Where(x => x.Id == collectedSurveyElementId).FirstOrDefault();
                if (collectedChoiceNumber != 0 && se != null)
                {
                    int choiceValue = se.QuestionPool.MultiChoiceAnswers
                        .Where(x => x.ChoicePosition == collectedChoiceNumber)
                        .FirstOrDefault().ChoiceValue;
                    SurveyResponseElement sre = MakeSurveyResponseElement(se.Id, choiceValue, collectedComment);
                    collectedResponseElements.Add(sre);
                }

                collectedChoiceNumber = 0;
                collectedComment = string.Empty;
            }
            collectedSurveyElementId = currentSurveyElementId;
        }

        private static SurveyResponseElement MakeSurveyResponseElement(int surveyElementId, int choiceValue, string comment)
        {
            ThemeTaggable themeTaggable = null;

            if (!string.IsNullOrEmpty(comment))
            {
                themeTaggable = new()
                {
                    Text = comment
                };
            }

            SurveyResponseElement sre = new()
            {
                SurveyElementId = surveyElementId,
                Comment = themeTaggable,
                ResponseValue = choiceValue
            };
            return sre;
        }

        private async Task RunExtractionProcess(int surveyId, string responseFile, string masterForm, string resultFile)
        {
            using var process = new Process();
            var stderr = new StringBuilder();

            process.StartInfo.FileName = HCC.UploadSurveyExecutable(configuration);
            process.StartInfo.Arguments =
                $"{surveyId}"
                + $" \"{masterForm}\""
                + $" \"{responseFile}\""
                + $" \"{resultFile}\""
                + $" \"{HCC.LeadToolLicFile(configuration)}\""
                + $" \"{HCC.LeadToolKeyFile(configuration)}\""
                + $" \"{HCC.LeadToolOcrRuntimePath(configuration)}\"";
            process.StartInfo.CreateNoWindow = true;
            process.StartInfo.UseShellExecute = false;
            process.StartInfo.RedirectStandardOutput = false;
            process.StartInfo.RedirectStandardError = true;

            process.ErrorDataReceived += (sender, ea) => { stderr.AppendLine(ea.Data); };
            process.Start();
            process.BeginErrorReadLine();
            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
            {
                ScatException.Throw(stderr.ToString(), ScatException.ErrorCode.BadRequest);
            }
        }
    }
}
