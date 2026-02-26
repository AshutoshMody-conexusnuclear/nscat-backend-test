using Leadtools;
using Leadtools.Codecs;
using Leadtools.Forms.Auto;
using Leadtools.Forms.Common;
using Leadtools.Forms.Processing;
using Leadtools.Forms.Recognition;
//#if FOR_DOTNET4
//using Leadtools.Forms.Recognition.Search;
//#endif
using Leadtools.ImageProcessing;
using Leadtools.Ocr;

using System;
using System.Collections.Generic;
using System.IO;

namespace SurveyPdfReader
{
    public class FilledForm
    {
        private string _fileName;
        private string _name;
        private RasterImage _image;
        private FormRecognitionAttributes _attributes;
        private MasterForm _master;
        private FormRecognitionResult _result;
        private IList<PageAlignment> _alignment;
        private FormPages _processingPages;

        public FilledForm()
        {
            _fileName = null;
            _name = null;
            _image = null;
            _attributes = null;
            _master = null;
            _result = null;
            _alignment = null;
        }

        public string FileName
        {
            get { return _fileName; }
            set { _fileName = value; }
        }

        public string Name
        {
            get { return _name; }
            set { _name = value; }
        }

        public IList<PageAlignment> Alignment
        {
            get { return _alignment; }
            set { _alignment = value; }
        }

        public FormRecognitionResult Result
        {
            get { return _result; }
            set { _result = value; }
        }

        public RasterImage Image
        {
            get { return _image; }
            set { _image = value; }
        }

        public FormRecognitionAttributes Attributes
        {
            get { return _attributes; }
            set { _attributes = value; }
        }

        public MasterForm Master
        {
            get { return _master; }
            set { _master = value; }
        }

        public FormPages ProcessingPages
        {
            get { return _processingPages; }
            set { _processingPages = value; }
        }
    }

    public class MasterForm
    {
        private RasterImage _image;
        private FormRecognitionAttributes _attributes;
        private FormRecognitionProperties _properties;
        private FormPages _processingPages;
        private bool _isDirty;

        public MasterForm()
        {
            _image = null;
            _attributes = new FormRecognitionAttributes();
            _properties = FormRecognitionProperties.Empty;
            _processingPages = null;
            _isDirty = false;
        }

        public MasterForm(string name)
        {
            _image = null;
            _attributes = new FormRecognitionAttributes();
            _properties = new FormRecognitionProperties
            {
                Name = name
            };
            _processingPages = null;
            _isDirty = false;
        }

        public bool IsDirty
        {
            get { return _isDirty; }
            set { _isDirty = value; }
        }

        public RasterImage Image
        {
            get { return _image; }
            set { _image = value; }
        }

        public FormRecognitionAttributes Attributes
        {
            get { return _attributes; }
            set { _attributes = value; }
        }

        public FormRecognitionProperties Properties
        {
            get { return _properties; }
            set { _properties = value; }
        }

        public FormPages ProcessingPages
        {
            get { return _processingPages; }
            set { _processingPages = value; }
        }

      public Boolean IsExtendable
      {
         get
         {
            if (this.ProcessingPages == null)
               return false;

            foreach (FormPage page in this.ProcessingPages)
            {
               foreach (FormField field in page)
               {
                  if (field is TableFormField)
                  {
                     return true;
                  }
               }
            }
            return false;
         }
      }
    }

    public class ResponseProcessor : IDisposable
    {
        public static readonly int Resolution = 300;

        private readonly RasterCodecs rasterCodecs;
        private readonly IOcrEngine ocrEngine;
        private readonly IOcrEngine cleanUpOcrEngine;
        private readonly AutoFormsEngine autoEngine;

        private readonly DiskMasterFormsRepository workingRepository;

        public ResponseProcessor(string masterFormPath, string ocrLeadRuntimePath)
        {
            rasterCodecs = new RasterCodecs();
            RasterDefaults.DitheringMethod = RasterDitheringMethod.None;
            //To ensure better results from OCR engine, set the loading resolution to 300 DPI 
            rasterCodecs.Options.Load.Resolution = Resolution;
            rasterCodecs.Options.RasterizeDocument.Load.Resolution = Resolution;


            ocrEngine = OcrEngineManager.CreateEngine(OcrEngineType.LEAD);
            ocrEngine.Startup(null, null, null, ocrLeadRuntimePath);
            SetEngineSettings(ocrEngine);
            if (!ocrEngine.ZoneManager.IsZoneTypeSupported(OcrZoneType.Icr))
            {
                throw new Exception("ICR is not supported");
            }

            cleanUpOcrEngine = OcrEngineManager.CreateEngine(OcrEngineType.LEAD);
            cleanUpOcrEngine.Startup(null, null, null, ocrLeadRuntimePath);

            workingRepository = new DiskMasterFormsRepository(rasterCodecs, masterFormPath);

            AutoFormsRecognitionManager managers = AutoFormsRecognitionManager.None;
            managers |= AutoFormsRecognitionManager.Ocr;

            // Not using barcode engine so it is set to null
            autoEngine = new AutoFormsEngine(workingRepository, ocrEngine, null, managers, 30, 80, true)
            {
                UseThreadPool = true
            };
//#if FOR_DOTNET4
//            if (Directory.Exists(Path.Combine(workingRepository.Path, "index")))
//            {
//                autoEngine.SetFullTextSearchManager(CreateFullTextSearchManager(workingRepository.Path), "index", null);
//            }
//#endif
            autoEngine.FilledFormType = FormsPageType.Normal; 
        }

        public void Dispose()
        {
            GC.SuppressFinalize(this);
            ShutdownEngines();
        }

        public void Process(string inputFile, string outputFile)
        {
            // Load Form
            FilledForm newForm = new FilledForm
            {
                FileName = inputFile,
                Name = Path.GetFileNameWithoutExtension(inputFile),
                Image = rasterCodecs.Load(inputFile, 0, CodecsLoadByteOrder.Bgr, 1, -1)
            };
            List<FilledForm> recognizedForms = new List<FilledForm>();
            if (RunFormRecognitionAndProcessing(newForm))
            {
                recognizedForms.Add(newForm);
            }

            // Extract Results
            if (recognizedForms.Count == 1)
            {
                using (StreamWriter outputStream = new StreamWriter(outputFile))
                {
                    FilledForm form = recognizedForms[0];

                    for (int pageIx = 0; pageIx < form.ProcessingPages.Count; ++pageIx)
                    {
                        FormPage formPage = form.ProcessingPages[pageIx];
                        for (int fieldIx = 0; fieldIx < formPage.Count; ++fieldIx)
                        {
                            FormField formField = formPage[fieldIx];
                            if (formField is OmrFormField)
                            {
                                OmrFormFieldResult result = formField.Result as OmrFormFieldResult;
                                outputStream.WriteLine($"{formField.Name}");
                                outputStream.WriteLine($"{result.Text}");
                            }
                            else if (formField is TextFormField)
                            {
                                if (formField.Result is TextFormFieldResult result)
                                {
                                    string resultText = result.Text;
                                    if (resultText != null)
                                    {
                                        resultText = resultText.Replace('\n', ' ');
                                        resultText = resultText.Replace('\r', ' ');
                                        resultText = resultText.Trim();
                                    }
                                    else
                                    {
                                        resultText = string.Empty;
                                    }
                                    outputStream.WriteLine($"{formField.Name}");
                                    outputStream.WriteLine($"{resultText}");
                                }
                            }
                        }
                    }
                }
            }
            else if (recognizedForms.Count == 0)
            {
                throw new Exception("No forms recognized");
            }   
            else
            {
                // This can't happen because we keep only one master form per folder.
                throw new Exception("Multiple forms recognized");
            }
        }

        private void ShutdownEngines()
        {
            if (autoEngine != null)
            {
                autoEngine.Dispose();
            }

            if (ocrEngine != null)
            {
                ocrEngine.Shutdown();
                ocrEngine.Dispose();
            }

            if (cleanUpOcrEngine != null /*&& cleanUpOcrEngine.IsStarted */ )
            {
                cleanUpOcrEngine.Shutdown();
                cleanUpOcrEngine.Dispose();
            }
        }

//#if FOR_DOTNET4
//        private static IFullTextSearchManager CreateFullTextSearchManager(string path)
//        {
//            DiskFullTextSearchManager fullTextSearchManager = new DiskFullTextSearchManager();
//            fullTextSearchManager.IndexDirectory = Path.Combine(path, "index");
//            return fullTextSearchManager;
//        }
//#endif

        private static void SetEngineSettings(IOcrEngine engine)
        {
            engine.SettingManager.SetEnumValue("Recognition.Fonts.DetectFontStyles", 0);
            engine.SettingManager.SetBooleanValue("Recognition.Fonts.RecognizeFontAttributes", false);

            if (engine.SettingManager.IsSettingNameSupported("Recognition.RecognitionModuleTradeoff"))
                engine.SettingManager.SetEnumValue("Recognition.RecognitionModuleTradeoff", "Accurate");

            //if (engine.SettingManager.IsSettingNameSupported("Recognition.Zoning.EnableDoubleZoning")) 
            //   engine.SettingManager.SetBooleanValue("Recognition.Zoning.EnableDoubleZoning", false);
        }

        //In some cases, only a single page is provided to the engine for recognition,
        //but the form is multiple pages so more pages are needed for processing. 
        //This callback is called to notify you that it needs more pages for processing
        //The required page is passed here.
        public void PageRequestCallback(PageRequestCallbackData data)
        {
            FilledForm workingForm = data.UserData as FilledForm;

            //Load all pages up to the page we need
            RasterImage image = rasterCodecs
                .Load(workingForm.FileName, 0, CodecsLoadByteOrder.Bgr, workingForm.Image.PageCount + 1, data.FormPageNumber)
                .CloneAll();

            CleanupImage(image, 1, image.PageCount);
            image.Page = image.PageCount; //Set current page to last page (data.FormPageNumber)
            data.Page = image.Clone();
            workingForm.Image.AddPages(image, 1, -1);
        }

        private bool RunFormRecognitionAndProcessing(FilledForm form)
        {
            form.Image.ChangeViewPerspective(RasterViewPerspective.TopLeft);
            CleanupImage(form.Image, 1, form.Image.PageCount);
            autoEngine.RecognizeFirstPageOnly = true;

            AutoFormsRunResult result = autoEngine.Run(form.Image, PageRequestCallback, form, null);

            if (result != null)
            {
                //We need to make sure we loaded all the pages for this form. 
                //We check the master to see how many pages this form needs and load
                //the rest of the pages. 
                if (result.RecognitionResult.Properties.Pages - form.Image.PageCount > 0)
                {
                    var remainingPages = rasterCodecs.Load(form.FileName, 0, CodecsLoadByteOrder.Bgr, form.Image.PageCount + 1, result.RecognitionResult.Properties.Pages);
                    CleanupImage(remainingPages, 1, remainingPages.PageCount);
                    form.Image.AddPages(remainingPages, 1, -1);
                }

                form.Alignment = result.RecognitionResult.Alignments;
                MasterForm master = new MasterForm
                {
                    Properties = result.RecognitionResult.Properties
                };
                form.Master = master;
                form.Result = result.RecognitionResult.Result;

                if (result.FormFields != null)
                {
                    form.ProcessingPages = result.FormFields;
                }
                //We have successfully recognized and processed a form
                return true;
            }
            return false;
        }

        //This function is used to cleanup images
        private void CleanupImage(RasterImage imageToClean, int startIndex, int count)
        {
            int oldPageNumber = imageToClean.Page;
            //Deskew
            //if (_rb_OMR.Checked)
            //{
            //    for (int i = startIndex; i < startIndex + count; i++)
            //    {
            //        imageToClean.Page = i;
            //        DeskewCommand deskew = new DeskewCommand();

            //        deskew.Flags = DeskewCommandFlags.DeskewImage | DeskewCommandFlags.DoNotFillExposedArea | DeskewCommandFlags.RotateResample;
            //        deskew.Run(imageToClean);
            //    }
            //}
            //else if (cleanUpOcrEngine != null && cleanUpOcrEngine.IsStarted)
            {
                    using (IOcrDocument document = cleanUpOcrEngine.DocumentManager.CreateDocument())
                    {
                        for (int i = startIndex; i < startIndex + count; i++)
                        {
                            imageToClean.Page = i;
                            document.Pages.AddPage(imageToClean, null);
                            int angle = -document.Pages[0].GetDeskewAngle();
                            RotateCommand cmd = new RotateCommand(angle * 10, RotateCommandFlags.Bicubic, RasterColor.FromKnownColor(RasterKnownColor.White));
                            cmd.Run(imageToClean);
                            document.Pages.Clear();
                        }
                    }
            }
            //else
            //{
            //   for (int i = startIndex; i < startIndex + count; i++)
            //   {
            //      imageToClean.Page = i;

            //      DeskewCommand deskewCommand = new DeskewCommand();
            //      if (imageToClean.Height > 3500)
            //         deskewCommand.Flags = DeskewCommandFlags.DocumentAndPictures |
            //                               DeskewCommandFlags.DoNotPerformPreProcessing |
            //                               DeskewCommandFlags.UseNormalDetection |
            //                               DeskewCommandFlags.DoNotFillExposedArea;
            //      else
            //         deskewCommand.Flags = DeskewCommandFlags.DeskewImage | DeskewCommandFlags.DoNotFillExposedArea;
            //      deskewCommand.Run(imageToClean);
            //   }
            //}
        }
    }
}
