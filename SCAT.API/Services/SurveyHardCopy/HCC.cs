using Leadtools.Ocr;

using Microsoft.Extensions.Configuration;

using System.IO;

namespace SCAT.API.Services.SurveyHardCopy
{
    public class HCC
    {
        public static readonly float A4PaperWidthPt = 595;
        public static readonly float LeftMarginPt = 30;
        public static readonly float RightMarginPt = 30;
        public static readonly float TableWidthPt = A4PaperWidthPt - LeftMarginPt - RightMarginPt;
        public static readonly float CommentHeightPt = 65;
        /*
         * 28 pt cell height -> 58.7 VertChoicePosFactor
         * 23 pt cell height -> 48.2
         */
        public static readonly float MultiChoiceHeightPt = 23;

        public static readonly double QuestionFontSize = 10;
        public static readonly double ChoiceFontSize = 10;
        public static readonly double TitleFontSize = 15;
        public static readonly double OmrFontSize = 15;
        public static readonly double SpacingFontSize = 5;
        public static readonly string OMRBOX = "\u20DD";
        public static readonly System.Drawing.Color OMRBOX_COLOR = System.Drawing.Color.Gray;

        // ICR fields locations
        public static readonly int CommentBoxLeftOffset = 123; // From QR left X point
        public static readonly int CommentBoxTopOffset = -19; // From QR Y top down is positive.
        public static readonly int CommentBoxWidth = 967;
        public static readonly int CommentBoxHeight = 127;
        
        public static readonly int HorzChoice1LeftOffset = -15;
        public static readonly int HorzChoice1TopOffset = -62;
        public static readonly int HorzChoiceHeight = 29;
        public static readonly int HorzChoiceWidth = 125;
        public static readonly float HorzChoicePosFactor = 139.7f;

        public static readonly int VertChoice1LeftOffset = -25;
        public static readonly int VertChoice1TopOffset = 116;
        public static readonly int VertChoiceHeight = HorzChoiceHeight;
        public static readonly int VertChoiceWidth = 135;
        public static readonly float VertChoicePosFactor = 48.2f;

        // QR code dimensions
        public static readonly int QRwidth = 261;
        public static readonly int QRheight = 261;
        public static readonly int QRbitsPerPix = 1;

        public static readonly int HORIZ_MC_MAX_COUNT = 8;

        /*
         * QR Encodings
         */
        // Survey Header and Footer
        public static readonly string QR_SURVEYID_PREFIX = "S";
        public static readonly string QR_SURVEYID_FORMAT = QR_SURVEYID_PREFIX + "{0}"; // Survey ID
        public static readonly string QR_SURVEY_END = "LASTPAGE";

        // Safety question (horizontal) 
        public static readonly string QR_SAFETYQ_PREFIX = "s";                             
        public static readonly string QR_SAFETYQ_FORMAT = QR_SAFETYQ_PREFIX + "{0},{1}"; // SurveyElementId, Choice Count

        // Demographic question (vertical)
        public static readonly string QR_DEMOQ_PREFIX = "d";                     
        public static readonly string QR_DEMOQ_FORMAT = QR_DEMOQ_PREFIX + "{0},{1}"; // SurveyElementId, Choice Count

        /*
         * Master Form Field Names
         */
        // Survey choices
        public static readonly string OMR_QUEST_PREFIX = "Q:";
        public static readonly string OMR_CHOICE_PREFIX = "CH:";
        public static readonly string OMR_CHOICE_NAME_FORMAT = OMR_QUEST_PREFIX + "{0}," + OMR_CHOICE_PREFIX + "{1}"; // SurveyElementId , Choice #
        // Question comment
        public static readonly string ICR_QCMT_PREFIX = "QCMT:";
        public static readonly string ICR_QCMT_NAME_FORMAT = ICR_QCMT_PREFIX + "{0}";   // SurveyElementId
        // Survey comment
        public static readonly string ICR_SCMT_NAME = "SCMT";

        public static readonly int Resolution = 300;
        public static readonly OcrOmrSensitivity OMR_SENSITIVITY = OcrOmrSensitivity.High;
        public static readonly OcrOmrFrameDetectionMethod OMR_FRAME_MODE = OcrOmrFrameDetectionMethod.WithFrame;

        public static string StorageRoot(IConfiguration config)
        {
            return config["ScatStorage"];
        }
               
        public static string SurveyTmpPath(IConfiguration config)
        {
            return Path.Combine(StorageRoot(config), "SurveyTemp");
        }

        public static string SurveyMasterFormsPath(IConfiguration config)
        {
            return Path.Combine(StorageRoot(config), "SurveyMasterForms");
        }

        public static string LeadToolLicFile(IConfiguration config)
        {
            return config["LeadToolLicFile"];
        }

        public static string LeadToolKeyFile(IConfiguration config)
        {
            return config["LeadToolKeyFile"];
        }

        public static string LeadToolOcrRuntimePath(IConfiguration config)
        {
            return config["LeadToolOcrRuntimePath"];
        }
        public static string UploadSurveyExecutable(IConfiguration config)
        {
            return config["UploadSurveyRecorder"];
        }

        public static string XceedLicense(IConfiguration config)
        {
            return config["XceedLicense"];
        }
    }
}
