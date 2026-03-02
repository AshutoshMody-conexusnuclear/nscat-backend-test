using Leadtools;
using Leadtools.Barcode;
using Leadtools.Codecs;

using SCAT.Domain;

using System.Collections.Generic;
using System.IO;
using System.Linq;

using Xceed.Document.NET;
using Xceed.Words.NET;

namespace SCAT.API.Services.SurveyHardCopy
{
    class DocFileCreator
    {
        private readonly BarcodeEngine barcodeEngine;
        private int questionNumber;

        public DocFileCreator()
        {
            barcodeEngine = new();
        }

        public void MakeSurveyDoc(Survey survey, Stream outputStream)
        {
            using var document = DocX.Create(outputStream);
            //document.MarginTop = TopMarginPt;
            //document.MarginBottom = BottomMarginPt;
            document.MarginLeft = HCC.LeftMarginPt;
            document.MarginRight = HCC.RightMarginPt;
            Paragraph anchor = document.InsertParagraph("").FontSize(HCC.SpacingFontSize);

            var table = document.AddTable(2, 2);
            table.MergeCellsInColumn(0, 0, 1);
            Border noBorder = new()
            {
                Tcbs = BorderStyle.Tcbs_none
            };
            table.SetBorder(TableBorderType.Top, noBorder);
            table.SetBorder(TableBorderType.Bottom, noBorder);
            table.SetBorder(TableBorderType.InsideV, noBorder);
            table.SetBorder(TableBorderType.Left, noBorder);
            table.SetBorder(TableBorderType.Right, noBorder);

            table.SetWidthsPercentage(new float[] { 15f, 85f }, HCC.TableWidthPt);
            anchor.InsertTableAfterSelf(table);

            var picture = MakeQR(document, string.Format(HCC.QR_SURVEYID_FORMAT, survey.Id));
            table.Rows[0].Cells[0].Paragraphs[0].FontSize(HCC.SpacingFontSize).AppendPicture(picture);
            table.Rows[0].Cells[0].VerticalAlignment = VerticalAlignment.Center;
            table.Rows[0].Cells[1].Paragraphs[0]
                .Append(survey.Title)
                .FontSize(HCC.TitleFontSize).Alignment = Alignment.center;
            table.Rows[1].Cells[1].Paragraphs[0]
                .Append($"Survey #:{survey.Id}");
            table.Rows[1].Cells[1].InsertParagraph($"Link :{survey.LinkGuid.ToString().ToUpper()}");


            anchor = document.InsertParagraph("").FontSize(HCC.SpacingFontSize);

            questionNumber = 0;
            foreach (var element in survey.SurveyElement)
            {
                anchor = AddSurveyElement(document, element, anchor);
            }

            anchor = document.InsertParagraph("").FontSize(HCC.SpacingFontSize);
            anchor = AddSurveyComment(document, anchor);

            document.Save();
        }

        private Paragraph AddSurveyElement(Document document, SurveyElement element, Paragraph anchor)
        {
            switch (element.ElementType)
            {
                case SurveyElementType.TextBlock:
                    document.InsertParagraph("").Append(element.TextBlock);
                    return document.InsertParagraph("").FontSize(HCC.SpacingFontSize);

                case SurveyElementType.Question:
                    if (QuestionTypes.IsDemographic(element.QuestionPool.Category))
                    {
                        ++questionNumber;
                        return AddVerticalMC(document, element, anchor);
                    }
                    if (QuestionTypes.IsSurveyProper(element.QuestionPool.Category))
                    {
                        ++questionNumber;
                        return AddHorizontalMC(document, element, anchor);
                    }
                    break;
            }
            return anchor;
        }

        private Paragraph AddVerticalMC(Document document, SurveyElement element, Paragraph anchor)
        {
            List<MultiChoiceSelection> choices = element.QuestionPool.MultiChoiceAnswers
                .OrderBy(x => x.ChoicePosition)
                .ToList();

            var table = document.AddTable(choices.Count + 1, 2);
            anchor.InsertTableAfterSelf(table);
            table.SetWidthsPercentage(new float[] { 10, 90 }, HCC.TableWidthPt);

            table.Rows[0].BreakAcrossPages = false;
            table.Rows[0].Cells[0].Paragraphs[0].AppendPicture(
                MakeQR(document, string.Format(HCC.QR_DEMOQ_FORMAT, element.Id, choices.Count)));
            table.Rows[0].Cells[1].Paragraphs[0]
                    .Append(element.QuestionPool.QuestionText)
                    .FontSize(HCC.ChoiceFontSize);

            for (int choiceIx = 0; choiceIx < choices.Count; ++choiceIx)
            {
                int rowIx = choiceIx + 1;
                table.Rows[rowIx].BreakAcrossPages = false;

                table.Rows[rowIx].Height = HCC.MultiChoiceHeightPt;
                table.Rows[rowIx].Cells[0].Paragraphs[0]
                    .Append(HCC.OMRBOX)
                    .FontSize(HCC.OmrFontSize)
                    //.Color(HCC.OMRBOX_COLOR)
                    .Color(ToXceedColor(HCC.OMRBOX_COLOR))
                    .Alignment = Alignment.center;
                table.Rows[rowIx].Cells[1].Paragraphs[0]
                    .Append(choices[choiceIx].ChoiceText)
                    .FontSize(HCC.ChoiceFontSize);
            }

            for (int rowIx = 0; rowIx < choices.Count; ++rowIx)
            {
                table.Rows[rowIx].Cells[0].Paragraphs[0].KeepWithNextParagraph(true);
            }
            Paragraph separator = table.InsertParagraphAfterSelf("").FontSize(HCC.SpacingFontSize);

            return separator;
        }

        private Paragraph AddHorizontalMC(Document document, SurveyElement element, Paragraph anchor)
        {
            const int QRow = 0;
            const int McRow = 1;
            const int OmrRow = 2;
            const int CmtRow = 3;
            const int MaxRow = 4;

            var table = document.AddTable(MaxRow, HCC.HORIZ_MC_MAX_COUNT);
            anchor.InsertTableAfterSelf(table);
            for (int row = 0; row < MaxRow; ++row)
            {
                table.Rows[row].BreakAcrossPages = false;
            }

            float w = 100f / HCC.HORIZ_MC_MAX_COUNT;
            table.SetWidthsPercentage(new float[] { w, w, w, w, w, w, w, w }, HCC.TableWidthPt);

            table.Rows[QRow].MergeCells(1, HCC.HORIZ_MC_MAX_COUNT - 1);
            table.Rows[CmtRow].MergeCells(1, HCC.HORIZ_MC_MAX_COUNT - 1);
            table.Rows[CmtRow].Cells[0].MarginLeft = 0;
            table.Rows[CmtRow].Cells[0].MarginRight = 0;
            table.Rows[CmtRow].Cells[0].Paragraphs[0].Append("");

            table.Rows[QRow].Cells[0].Paragraphs[0]
                .Append(string.Format("# {0}", questionNumber))
                .FontSize(HCC.QuestionFontSize)
                .Alignment = Alignment.center;

            table.Rows[QRow].Cells[1].Paragraphs[0]
                .Append(element.QuestionPool.QuestionText)
                .FontSize(HCC.QuestionFontSize);

            int cellIx = 0;

            foreach (var choice in element.QuestionPool.MultiChoiceAnswers
                .OrderBy(x => x.ChoicePosition)
                .ToList())
            {
                if (cellIx >= HCC.HORIZ_MC_MAX_COUNT)
                {
                    ScatException.Throw($"Only {HCC.HORIZ_MC_MAX_COUNT} or fewer multiple choice answers are supported", 
                        ScatException.ErrorCode.BadRequest);
                }
                table.Rows[McRow].Cells[cellIx].Paragraphs[0]
                    .Append(choice.ChoiceText)
                    .FontSize(HCC.ChoiceFontSize);
                table.Rows[OmrRow].Cells[cellIx].Paragraphs[0]
                    .Append(HCC.OMRBOX)
                    .Color(ToXceedColor(HCC.OMRBOX_COLOR))
                    .FontSize(HCC.OmrFontSize)
                    .Alignment = Alignment.center;
                table.Rows[OmrRow].Height = HCC.MultiChoiceHeightPt;
                ++cellIx;
            }

            for (int rowIx = 0; rowIx < MaxRow; ++rowIx)
            {
                table.Rows[rowIx].Cells[0].Paragraphs[0].KeepWithNextParagraph(true);
            }

            table.Rows[CmtRow].Cells[0].Paragraphs[0].AppendPicture(
                MakeQR(document, string.Format(HCC.QR_SAFETYQ_FORMAT, element.Id, HCC.HORIZ_MC_MAX_COUNT)));

            table.Rows[CmtRow].Height = HCC.CommentHeightPt;

            Paragraph separator = table.InsertParagraphAfterSelf("").FontSize(HCC.SpacingFontSize);
            return separator;
        }

        private Paragraph AddSurveyComment(Document document, Paragraph anchor)
        {
            var table = document.AddTable(1, 2);
            anchor.InsertTableAfterSelf(table);
            table.Rows[0].BreakAcrossPages = false;

            table.SetWidthsPercentage(new float[] { 12, 88 }, HCC.TableWidthPt);

            table.Rows[0].Cells[0].MarginLeft = 0;
            table.Rows[0].Cells[0].MarginRight = 0;
            table.Rows[0].Cells[0].Paragraphs[0].Append("");

            table.Rows[0].Cells[0].Paragraphs[0].AppendPicture(MakeQR(document, HCC.QR_SURVEY_END));

            table.Rows[0].Height = HCC.CommentHeightPt;

            Paragraph separator = table.InsertParagraphAfterSelf("").FontSize(HCC.SpacingFontSize);
            return separator;
        }

        private Picture MakeQR(Document document, string value)
        {
            Picture picture = null;
            using (MemoryStream mstream = new())
            {
                using (RasterImage image = RasterImage.Create(
                    HCC.QRwidth, HCC.QRheight, HCC.QRbitsPerPix, HCC.Resolution, RasterColor.White))
                {
                    WriteQRBarcode(image, value);
                    SaveImage(image, mstream);
                }
                picture = document.AddImage(mstream, "image/png").CreatePicture();
            }
            return picture;
        }

        private void WriteQRBarcode(RasterImage image, string value)
        {
            QRBarcodeSymbolModel model = QRBarcodeSymbolModel.Model1AutoSize;
            if (value.Length > 25 && value.Length < 38)
            {
                //model = 
            }
            QRBarcodeData data = new()
            {
                SymbolModel = model,
                Symbology = BarcodeSymbology.QR,
                Value = value,

                Bounds = new LeadRect(0, 0, image.ImageWidth, image.ImageHeight)
            };

            QRBarcodeWriteOptions options = new()
            {
                GroupNumber = 0,
                GroupTotal = 0,
                XModule = 30,
                ECCLevel = QRBarcodeECCLevel.LevelL,
                HorizontalAlignment = BarcodeAlignment.Near,
                VerticalAlignment = BarcodeAlignment.Near
            };

            barcodeEngine.Writer.WriteBarcode(image, data, options);
        }

        private static void SaveImage(RasterImage image, Stream stream)
        {
            using RasterCodecs codecs = new();
            codecs.Save(image, stream, RasterImageFormat.Png, 0);
        }

        private static Xceed.Drawing.Color ToXceedColor(System.Drawing.Color color) =>
            Xceed.Drawing.Color.Parse(color.A, color.R, color.G, color.B);

    }
}
