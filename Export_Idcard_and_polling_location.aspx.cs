using iTextSharp.text.pdf.parser;
using iTextSharp.text.pdf;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Tesseract;
using PdfiumViewer;
using System.Text;

namespace PDF_to_Excel
{
    public partial class Export_Idcard_and_polling_location : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {

        }

        protected void btnConvert_Click(object sender, EventArgs e)
        {
            string folderPath = @"C:\Users\HARDIK\Downloads\mmc_pdf\PDF";

            DataTable finalDt = new DataTable();
            finalDt.Columns.Add("Booth_No");
            finalDt.Columns.Add("SR_No");
            finalDt.Columns.Add("ID_Card_No");
            finalDt.Columns.Add("Name_Marathi");

            foreach (string pdfPath in Directory.GetFiles(folderPath, "*.pdf"))
            {
                string boothNo = ExtractBoothNo(System.IO.Path.GetFileNameWithoutExtension(pdfPath));
                if (boothNo == "") continue;

                // 1️⃣ Get SR + ID (WORKING LOGIC – DO NOT TOUCH)
                string pdfText = ExtractTextFromPdf(pdfPath);
                

                var ids = GetIdCards(pdfPath);
                var names = ExtractNamesFromPDF(pdfPath, Server.MapPath("~/App_Data/tessdata/"));

                //for (int i = 0; i < Math.Min(ids.Count, names.Count); i++)
                //{
                //    finalDt.Rows.Add(
                //        boothNo,
                //        ids[i].SrNo,
                //        ids[i].IdCard,
                //        names[i]
                //    );
                //}
            }

            grid_data.DataSource = finalDt;
            grid_data.DataBind();
        }

        // ===================== PDF TEXT =====================
        private string ExtractTextFromPdf(string path)
        {
            string text = "";
            using (PdfReader reader = new PdfReader(path))
            {
                for (int i = 1; i <= reader.NumberOfPages; i++)
                {
                    text += PdfTextExtractor.GetTextFromPage(reader, i);
                }
            }
            return text;
        }

        // ===================== SR + ID =====================
        private List<(string SrNo, string IdCard)> GetIdCards(string pdfPath)
        {
            List<(string, string)> list = new List<(string, string)>();

            string text = ExtractTextFromPdf(pdfPath);

            MatchCollection matches = Regex.Matches(
                text,
                @"\b(\d{1,4})\s+([A-Z]{3}\d{7})\b"
            );

            foreach (Match m in matches)
            {
                list.Add((m.Groups[1].Value, m.Groups[2].Value));
            }

            return list;
        }

        public List<string> ExtractNamesFromPDF(string pdfPath, string tessdataPath)
        {
            List<string> names = new List<string>();

            // 1. Convert PDF to high-quality images
            List<Bitmap> images = ConvertPDFToHighQualityImages(pdfPath);

            // 2. Use Tesseract
            using (var engine = new TesseractEngine(tessdataPath, "mar", EngineMode.Default))
            {
                engine.SetVariable("tessedit_char_whitelist", " अआइईउऊऋएऐओऔकखगघङचछजझञटठडढणतथदधनपफबभमयरलवशषसहळक्षज्ञ़ािीुूृेैोौंःँॅॆॉॊॐ॒॑॓॔क़ख़ग़ज़ड़ढ़फ़य़0123456789.,: ");

                foreach (var image in images)
                {
                    Bitmap processed = PreprocessImage(image);

                    using (var pix = PixConverter.ToPix(processed))
                    using (var page = engine.Process(pix))
                    {
                        string text = page.GetText();

                        // DEBUG: Save extracted text
                        File.AppendAllText("ocr_debug.txt", text + "\n\n");

                        // Extract names using multiple methods
                        ExtractNamesFromText(text, names);
                    }
                }
            }

            return names;
        }

        private void ExtractNamesFromText(string text, List<string> names)
        {
            if (string.IsNullOrEmpty(text))
                return;

            // METHOD 1: Look for मतदार पर्ण pattern
            string pattern1 = @"मतदार[^।\n]*पर्ण[:\s]*([^।\n]{5,50})";
            ExtractWithPattern(text, pattern1, names);

            // METHOD 2: Look for पर्ण pattern
            string pattern2 = @"पर्ण[:\s]*([^।\n]{5,50})";
            ExtractWithPattern(text, pattern2, names);

            // METHOD 3: Look for names after colons (common in forms)
            string pattern3 = @"[:]\s*([\u0900-\u097F]{3,}(?:\s+[\u0900-\u097F]{2,}){0,3})";
            ExtractWithPattern(text, pattern3, names);

            // METHOD 4: Simple Marathi word groups
            string pattern4 = @"([\u0900-\u097F]{3,}\s+[\u0900-\u097F]{3,})";
            ExtractWithPattern(text, pattern4, names);
        }

        private void ExtractWithPattern(string text, string pattern, List<string> names)
        {
            try
            {
                MatchCollection matches = Regex.Matches(text, pattern);
                foreach (Match match in matches)
                {
                    if (match.Success && match.Groups.Count > 1)
                    {
                        string name = CleanName(match.Groups[1].Value);
                        if (IsValidName(name) && !names.Contains(name))
                        {
                            names.Add(name);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Log error if needed
                Console.WriteLine($"Pattern error: {ex.Message}");
            }
        }

        private string CleanName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return name;

            // Remove trailing punctuation
            name = Regex.Replace(name, @"[-।\.\d\s]+$", "");
            name = Regex.Replace(name, @"^[-।\.\d\s]+", "");

            // Remove common OCR artifacts
            name = name.Replace("[", "").Replace("]", "")
                      .Replace("(", "").Replace(")", "")
                      .Replace("{", "").Replace("}", "");

            // Remove extra spaces
            name = Regex.Replace(name, @"\s+", " ");

            return name.Trim();
        }

        private bool IsValidName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length < 6)
                return false;

            // Split words - FIXED VERSION
            string[] words = name.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            if (words.Length < 2 || words.Length > 4)
                return false;

            // Check if contains mostly Marathi characters
            int marathiCount = 0;
            int totalCount = 0;

            foreach (char c in name)
            {
                if ((c >= '\u0900' && c <= '\u097F') || c == ' ')
                {
                    marathiCount++;
                }
                totalCount++;
            }

            // At least 80% should be Marathi characters
            if ((double)marathiCount / totalCount < 0.8)
                return false;

            // Don't include if it contains common non-name words
            string[] nonNameWords = { "मतदार", "पर्ण", "नाव", "वडिलांचे", "घर", "वय", "लिंग", "मतदान" };

            foreach (string nonName in nonNameWords)
            {
                if (name.Contains(nonName))
                    return false;
            }

            return true;
        }

        private Bitmap PreprocessImage(Bitmap original)
        {
            // Simple preprocessing - just convert to grayscale and resize if needed
            Bitmap processed = new Bitmap(original.Width, original.Height);

            // Convert to grayscale
            for (int y = 0; y < original.Height; y++)
            {
                for (int x = 0; x < original.Width; x++)
                {
                    Color c = original.GetPixel(x, y);
                    int gray = (int)((c.R * 0.299) + (c.G * 0.587) + (c.B * 0.114));
                    processed.SetPixel(x, y, Color.FromArgb(gray, gray, gray));
                }
            }

            return processed;
        }

        private List<Bitmap> ConvertPDFToHighQualityImages(string pdfPath)
        {
            List<Bitmap> images = new List<Bitmap>();

            try
            {
                using (var doc = PdfiumViewer.PdfDocument.Load(pdfPath))
                {
                    for (int i = 0; i < doc.PageCount; i++)
                    {
                        // Render page to image
                        using (var pdfImage = doc.Render(i, 500, 500, true))
                        {
                            // Convert PdfImage to Bitmap
                            Bitmap bmp = new Bitmap(pdfImage.Width, pdfImage.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);

                            using (Graphics g = Graphics.FromImage(bmp))
                            {
                                g.DrawImage(pdfImage, 0, 0, pdfImage.Width, pdfImage.Height);
                            }

                            images.Add(bmp);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading PDF: {ex.Message}");
            }

            return images;
        }

        // ===================== HELPERS =====================
        private string ExtractBoothNo(string fileName)
        {
            Match m = Regex.Match(fileName, @"Booth_(\d+)", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value : "";
        }

        private string Normalize(string text)
        {
            text = Regex.Replace(text, @"\s+", " ");
            text = text.Replace("मतदार पर्ण", "मतदाराचे नाव");
            text = text.Replace("मदार प्ण", "मतदाराचे नाव");
            return text.Trim();
        }


    }
}