using Leadtools;
using Leadtools.Barcode;
using Leadtools.Codecs;
using Leadtools.Forms.Auto;
using Leadtools.Forms.Common;
using Leadtools.Forms.Processing;
using Leadtools.Forms.Recognition;
using Leadtools.Forms.Recognition.Ocr;
using Leadtools.Forms.Recognition.Search;
using Leadtools.Ocr;

using Microsoft.Extensions.Configuration;

using SCAT.API.Repositories;

using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace SCAT.API.Services.SurveyHardCopy
{
    public class MasterFormCreator
    {
        private readonly BarcodeEngine barcodeEngine;
        private readonly RasterCodecs rasterCodecs;
        private readonly FormRecognitionEngine recognitionEngine;
        private readonly IOcrEngine ocrEngine;
        private readonly ISurveyRepo surveyRepo;
        private readonly IConfiguration configuration;

        public MasterFormCreator(ISurveyRepo surveyRepo, IConfiguration configuration)
        {
            this.surveyRepo = surveyRepo;
            this.configuration = configuration;
            barcodeEngine = new();
            rasterCodecs = new();

            // OCR Engine
            ocrEngine = OcrEngineManager.CreateEngine(OcrEngineType.LEAD);
            ocrEngine.Startup(null, null, null, null);
            if (ocrEngine.SettingManager.IsSettingNameSupported("Recognition.RecognitionModuleTradeoff"))
                ocrEngine.SettingManager.SetEnumValue("Recognition.RecognitionModuleTradeoff", "Accurate");

            // Recognition Engine
            recognitionEngine = new FormRecognitionEngine();
            recognitionEngine.ObjectsManagers.Clear();
            if (ocrEngine.IsStarted)
            {
                OcrObjectsManager ocrObejectManager = new(ocrEngine)
                {
                    Engine = ocrEngine
                };
                recognitionEngine.ObjectsManagers.Add(ocrObejectManager);
            }

        }

        public async Task Create(string userEmail, bool isUtilityAdmin, string pdfFile)
        {
            int surveyId = GetSurveyId(pdfFile);
            Guid guid = await surveyRepo.GetLinkGuid(userEmail, isUtilityAdmin, surveyId, false, false);
            string guidText = guid.ToString().ToUpper();
            PrepareDirectory(guidText);
            AddToMasterForms(pdfFile, guidText);
        }

        private int GetSurveyId(string pdfFile)
        {
            int result = 0;
            CodecsImageInfo info = rasterCodecs.GetInformation(pdfFile, true);
            Debug.WriteLine($"Found {info.TotalPages} pages");
            RasterImage image = rasterCodecs.Load(pdfFile, 0, CodecsLoadByteOrder.BgrOrGray, 1, 1);

            BarcodeData[] dataArray = barcodeEngine.Reader.ReadBarcodes(image, LeadRect.Empty, 0, null);
            Debug.WriteLine("{0} barcode(s) found", dataArray.Length);

            for (int i = 0; i < dataArray.Length; i++)
            {
                BarcodeData qrCode = dataArray[i];

                if (qrCode.Value.StartsWith(HCC.QR_SURVEYID_PREFIX))
                {
                    Debug.WriteLine("Symbology: {0}, Location: {1}, Data: {2}",
                        qrCode.Symbology.ToString(), qrCode.Bounds.ToString(), qrCode.Value);

                    // Survey:#
                    string idText = qrCode.Value[HCC.QR_SURVEYID_PREFIX.Length..];
                    _ = int.TryParse(idText, out result);
                }
            } 
            return result;
        }

        private void PrepareDirectory(string guid)
        {
            string path = Path.Combine(HCC.SurveyMasterFormsPath(configuration), guid);
            if (Directory.Exists(path))
            {
                // Creation of a master form is fastest if the repository folder is empty.
                // Since we are using a separate repository for each master form, we make an effort to wipe out the old version.
                try
                {
                    DirectoryInfo di = new(path);
                    di.Delete(true);
                }
                catch(Exception)
                {
                }
            }
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
        }

        private void AddToMasterForms(string pdfFile, string guid)
        {
            CodecsImageInfo info = rasterCodecs.GetInformation(pdfFile, true);
            Debug.WriteLine($"Found {info.TotalPages} pages");
            RasterImage image = rasterCodecs.Load(pdfFile, 0, CodecsLoadByteOrder.BgrOrGray, 1, info.TotalPages);

            if (rasterCodecs.LoadStatus != RasterExceptionCode.Success)
            {
                String message = String.Format("The image was only partially loaded due to error: {0}",
                    rasterCodecs.LoadStatus.ToString());
                Debug.WriteLine(message);
            }
            if (image != null)
            {
                image.CustomData.Add("IsBigTiff", info.Tiff.IsBigTiff);

                string path = Path.Combine(HCC.SurveyMasterFormsPath(configuration), guid);
                var workingRepository = new DiskMasterFormsRepository(rasterCodecs, path);
                IMasterFormsCategory parentCategory = workingRepository.RootCategory;

                FormRecognitionAttributes attributes = CreateMasterForm(guid);
                IMasterForm masterForm = parentCategory.AddMasterForm(attributes, null, (RasterImage)null);

                AddMasterFormPages(masterForm, image);
            }
        }

        private FormRecognitionAttributes CreateMasterForm(string guid)
        {
            FormRecognitionOptions options = new();
            FormRecognitionAttributes attributes = recognitionEngine.CreateMasterForm(guid, new Guid(), options);
            recognitionEngine.CloseMasterForm(attributes);
            return attributes;
        }

        private void AddMasterFormPages(IMasterForm currentMasterForm, RasterImage imagesToAdd)
        {
            //Load masterform attributes, fields, and image
            FormRecognitionAttributes attributes = currentMasterForm.ReadAttributes();
            PageRecognitionOptions options = new()
            {
                PageType = FormsPageType.Normal
            };

            for (int i = 0; i < imagesToAdd.PageCount; i++)
            {
                //Add each new page to the masterform by creating attributes for each page
                imagesToAdd.Page = i + 1;
                AddPageToMasterForm(imagesToAdd.Clone(), attributes, -1, options);
            }

            RasterImage formImage = imagesToAdd.CloneAll();

            //No processing pages exist so we must create them
            FormProcessingEngine tempProcessingEngine = new();
            tempProcessingEngine.OcrEngine = ocrEngine;
            tempProcessingEngine.BarcodeEngine = barcodeEngine;

            for (int i = 0; i < recognitionEngine.GetFormProperties(attributes).Pages; i++)
            {
                tempProcessingEngine.Pages.Add(new FormPage(i + 1, imagesToAdd.XResolution, imagesToAdd.YResolution));
            }

            FormPages formPages = tempProcessingEngine.Pages;

            CreateFormFields(imagesToAdd, formPages);

            currentMasterForm.WriteForm(formImage);
            currentMasterForm.WriteAttributes(attributes);
            currentMasterForm.WriteFields(formPages);
        }

        private void AddPageToMasterForm(RasterImage image, FormRecognitionAttributes attributes, int pageIndex, PageRecognitionOptions pageOptions)
        {
            recognitionEngine.OpenMasterForm(attributes);
            recognitionEngine.InsertMasterFormPage(pageIndex, attributes, image, pageOptions, null);

            // optional ? means what ?
            //if (HCC.UseFullTextFormSearch)
            //{
            //    if (recognitionEngine.FullTextSearchManager == null)
            //    {
            //        string path = Path.Combine(HCC.SurveyMasterFormsPath(configuration), guid);
            //        recognitionEngine.FullTextSearchManager = CreateFullTextSearchManager(path);
            //    }
            //    recognitionEngine.UpsertMasterFormToFullTextSearch(attributes, "index", null, null, null, null);
            //}
            recognitionEngine.CloseMasterForm(attributes);

            //if (HCC.UseFullTextFormSearch)
            //{
            //    recognitionEngine.FullTextSearchManager.Index();
            //}
        }
        private static IFullTextSearchManager CreateFullTextSearchManager(string path)
        {
            DiskFullTextSearchManager fullTextSearchManager = new();
            fullTextSearchManager.IndexDirectory = Path.Combine(path, "index");
            return fullTextSearchManager;
        }

        private void CreateFormFields(RasterImage pageImages, FormPages formPages)
        {
            foreach (var page in formPages)
            {
                pageImages.Page = page.PageNumber;
                RasterImage image = pageImages.Clone();
                BarcodeData[] dataArray = barcodeEngine.Reader.ReadBarcodes(image, LeadRect.Empty, 0, null);
                Debug.WriteLine("{0} barcode(s) found", dataArray.Length);

                for (int i = 0; i < dataArray.Length; i++)
                {
                    BarcodeData qrCode = dataArray[i];

                    if (qrCode.Value == HCC.QR_SURVEY_END)
                    {
                        TextFormField commentField = MakeCommentField(qrCode, HCC.ICR_SCMT_NAME);
                        page.Add(commentField);
                        break;
                    }
                    else if (qrCode.Value.StartsWith(HCC.QR_SURVEYID_PREFIX))
                    {
                        continue;
                    }
                    else if (qrCode.Value.StartsWith(HCC.QR_SAFETYQ_PREFIX))
                    {
                        string ss = qrCode.Value[HCC.QR_SAFETYQ_PREFIX.Length..];
                        var split = ss.Split(',');
                        if (!(int.TryParse(split[0], out int surveyElementId)
                            & int.TryParse(split[1], out int chCount)))
                        {
                            ScatException.Throw("Failure parsing Survey QR Code:" + qrCode.Value, ScatException.ErrorCode.Unknown);
                        }
                        
                        TextFormField commentField = MakeCommentField(qrCode,
                            string.Format(HCC.ICR_QCMT_NAME_FORMAT, surveyElementId));

                        page.Add(commentField);

                        // Horizontal Multiple Choices
                        int firstLeftPos = qrCode.Bounds.Left + HCC.HorzChoice1LeftOffset;
                        int leftPos = firstLeftPos;
                        int topPos = qrCode.Bounds.Top + HCC.HorzChoice1TopOffset;
                        for (int choiceNum = 1; choiceNum <= chCount; ++choiceNum)
                        {
                            OmrFormField omrField = MakeOmrField(HCC.OMR_SENSITIVITY, HCC.OMR_FRAME_MODE, 
                                leftPos, topPos, HCC.HorzChoiceWidth, HCC.HorzChoiceHeight, 
                                surveyElementId, choiceNum);

                            page.Add(omrField);
                            leftPos = firstLeftPos + (int)(HCC.HorzChoicePosFactor * choiceNum + 0.5f);
                        }
                    }
                    else if (qrCode.Value.StartsWith(HCC.QR_DEMOQ_PREFIX))
                    {
                        string ss = qrCode.Value[HCC.QR_DEMOQ_PREFIX.Length..];
                        var split = ss.Split(',');
                        if (!( int.TryParse(split[0], out int surveyElementId) 
                             & int.TryParse(split[1], out int chCount) ))
                        {
                            ScatException.Throw("Failure parsing Survey QR Code:" + qrCode.Value, ScatException.ErrorCode.Unknown);
                        }

                        // Vertical Mutliple Choices
                        int leftPos = qrCode.Bounds.Left + HCC.VertChoice1LeftOffset;
                        int firstTopPos = qrCode.Bounds.Top + HCC.VertChoice1TopOffset;
                        int topPos = firstTopPos;
                        for (int choiceNum = 1; choiceNum <= chCount; ++choiceNum)
                        {
                            OmrFormField omrField = MakeOmrField(HCC.OMR_SENSITIVITY, HCC.OMR_FRAME_MODE, 
                                leftPos, topPos, HCC.VertChoiceWidth, HCC.VertChoiceHeight, 
                                surveyElementId, choiceNum);

                            page.Add(omrField);
                            topPos = firstTopPos + (int)(HCC.VertChoicePosFactor * choiceNum + 0.5f);
                        }
                    }
                    Debug.WriteLine("Symbology: {0}, Location: {1}, Data: {2}",
                        qrCode.Symbology.ToString(), qrCode.Bounds.ToString(), qrCode.Value);
                }
            }
        }

        private static OmrFormField MakeOmrField(OcrOmrSensitivity omrSensitivity, OcrOmrFrameDetectionMethod omrFrame,
            int leftPos, int topPos, int width, int height,
            int surveyElementId, int choiceNum)
        {
            return new()
            {
                Name = string.Format(HCC.OMR_CHOICE_NAME_FORMAT, surveyElementId, choiceNum),
                Bounds = new LeadRect(leftPos, topPos, width, height),
                Dropout = DropoutFlag.None,
                FrameMethod = omrFrame,
                Sensitivity = omrSensitivity,
                UseFieldSettings = false
            };
        }

        private static TextFormField MakeCommentField(BarcodeData qrCode, string name)
        {
            return new()
            {
                Name = name,
                Bounds = new LeadRect(
                    qrCode.Bounds.Left + HCC.CommentBoxLeftOffset,
                    qrCode.Bounds.Top + HCC.CommentBoxTopOffset,
                    HCC.CommentBoxWidth,
                    HCC.CommentBoxHeight),
                Dropout = DropoutFlag.None,
                RegexPattern = "",
                EnableIcr = true,
                EnableOcr = false,
                OcrTextType = OcrTextType.Icr,
                Type = TextFieldType.Character
            };
        }
    }
}
