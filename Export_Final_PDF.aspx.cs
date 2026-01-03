using iTextSharp.text.pdf.parser;
using iTextSharp.text.pdf;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.IO;
using System.Drawing;
using Tesseract;
using PdfiumViewer;

namespace PDF_to_Excel
{
    public partial class Export_Final_PDF : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {

        }

        protected void btnConvert_Click(object sender, EventArgs e)
        {
            string folderPath = @"C:\Users\HARDIK\Downloads\mmc_pdf\PDF";

            DataTable finalDt = CreateFinalTable();

            foreach (string pdfPath in Directory.GetFiles(folderPath, "*.pdf"))
            {
                string boothNo = ExtractBoothNo(System.IO.Path.GetFileNameWithoutExtension(pdfPath));
                if (boothNo == "") continue;

                // 1️⃣ POLLING LOCATION (OCR FIRST PAGE)
                Bitmap firstPage = ConvertFirstPageToImage(pdfPath);
                string ocrText = ExtractMarathiText(firstPage);

                string pollingCenter = ExtractPollingCenter(ocrText);
                string pollingAddress = ExtractPollingAddress(ocrText);

                // 2️⃣ FULL VOTER DATA (TEXT)
                string pdfText = ExtractTextFromPdf(pdfPath);
                
                DataTable voterDt = ExtractVoters(pdfText);

                // 3️⃣ MERGE
                foreach (DataRow r in voterDt.Rows)
                {
                    finalDt.Rows.Add(
                        boothNo,
                        pollingCenter,
                        pollingAddress,
                        r["SR_No"],
                        r["ID_Card_No"],
                        r["Part_No"],
                        r["Voter_Name"],
                        r["Relative_Name"],
                        r["House_No"],
                        r["Age"],
                        r["Gender"]
                    );
                }
            }

            grid_data.DataSource = finalDt;
            grid_data.DataBind();
            lblMessage.Text = "All PDFs processed successfully.";
        }

        // ===================== DATATABLE =====================
        private DataTable CreateFinalTable()
        {
            DataTable dt = new DataTable();

            dt.Columns.Add("Booth_No");
            dt.Columns.Add("Polling_Center");
            dt.Columns.Add("Polling_Address");

            dt.Columns.Add("SR_No");
            dt.Columns.Add("ID_Card_No");
            dt.Columns.Add("Part_No");

            dt.Columns.Add("Voter_Name");
            dt.Columns.Add("Relative_Name");
            dt.Columns.Add("House_No");
            dt.Columns.Add("Age");
            dt.Columns.Add("Gender");

            return dt;
        }

        // ===================== OCR =====================
        private Bitmap ConvertFirstPageToImage(string pdfPath)
        {
            using (var doc = PdfiumViewer.PdfDocument.Load(pdfPath))
            {
                return new Bitmap(doc.Render(0, 300, 300, true));
            }
        }

        private string ExtractMarathiText(Bitmap image)
        {
            string tessPath = Server.MapPath("~/App_Data/tessdata");

            using (var engine = new TesseractEngine(tessPath, "mar", EngineMode.Default))
            using (var pix = PixConverter.ToPix(image))
            using (var page = engine.Process(pix))
            {
                return page.GetText();
            }
        }

        // ===================== POLLING =====================
        private string ExtractPollingCenter(string text)
        {
            text = Normalize(text);

            Match m = Regex.Match(
                text,
                @"मतदान\s*केंद्र\s*:\s*(.*?)(मतदान\s*केंद्राचा\s*पत्ता|$)",
                RegexOptions.Singleline);

            return m.Success ? m.Groups[1].Value.Trim() : "";
        }

        private string ExtractPollingAddress(string text)
        {
            text = Normalize(text);

            Match m = Regex.Match(
                text,
                @"मतदान\s*केंद्राचा\s*पत्ता\s*:\s*(.*?[०-९0-9]{6})",
                RegexOptions.Singleline);

            return m.Success ? m.Groups[1].Value.Trim() : "";
        }

        // ===================== VOTER EXTRACTION =====================
        private DataTable ExtractVoters(string text)
        {
            DataTable dt = new DataTable();

            dt.Columns.Add("SR_No");
            dt.Columns.Add("ID_Card_No");
            dt.Columns.Add("Part_No");
            dt.Columns.Add("Voter_Name");
            dt.Columns.Add("Relative_Name");
            dt.Columns.Add("House_No");
            dt.Columns.Add("Age");
            dt.Columns.Add("Gender");

            text = Normalize(text);
            p_text.InnerHtml = text;

            List<string> blocks = SplitVoterBlocks(text);

            foreach (string block in blocks)
            {
                dt.Rows.Add(
                    GetSR(block),
                    GetID(block),
                    GetPart(block),
                    GetVoterName(block),
                    GetRelative(block),
                    GetHouse(block),
                    GetAge(block),
                    GetGender(block)
                );
            }

            return dt;
        }


        // ===================== PDF TEXT =====================
        private string ExtractTextFromPdf(string pdfPath)
        {
            string tessPath = Server.MapPath("~/App_Data/tessdata");
            string fullText = "";

            using (var engine = new TesseractEngine(tessPath, "mar", EngineMode.Default))
            using (var doc = PdfiumViewer.PdfDocument.Load(pdfPath))
            {
                for (int i = 0; i < doc.PageCount; i++)
                {
                    using (Bitmap bmp = new Bitmap(doc.Render(i, 300, 300, true)))
                    using (var pix = PixConverter.ToPix(bmp))
                    using (var page = engine.Process(pix))
                    {
                        fullText += page.GetText() + " ";
                    }
                }
            }

            return Normalize(fullText);
        }


        // ===================== HELPERS =====================
        private string ExtractBoothNo(string fileName)
        {
            Match m = Regex.Match(fileName, @"Booth_(\d+)", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value : "";
        }

        private string Normalize(string text)
        {
            // keep Marathi + English + digits
            text = Regex.Replace(text, @"[^\u0900-\u097FA-Z0-9:/\-\.\s]", " ");
            text = Regex.Replace(text, @"\s+", " ");

            // OCR fixes
            text = text.Replace("मतदार पर्ण", "मतदाराचे नाव");
            text = text.Replace("मदार प्ण", "मतदाराचे नाव");

            text = text.Replace("वडिलांचे नाय", "वडिलांचे नाव");
            text = text.Replace("उिलांचे नाव", "वडिलांचे नाव");

            text = text.Replace("पतीचे नाय", "पतीचे नाव");
            text = text.Replace("सतीचे नाय", "पतीचे नाव");

            text = text.Replace("घरकमांक", "घर क्रमांक");
            text = text.Replace("घर कंक", "घर क्रमांक");
            text = text.Replace("घर काक", "घर क्रमांक");

            text = text.Replace("लिग", "लिंग");
            text = text.Replace("लिन", "लिंग");

            return text.Trim();
        }


       
        private List<string> SplitVoterBlocks(string text)
        {
            var blocks = Regex.Split(text, @"(?=[A-Z]{3}\d{7})");
            return blocks.Where(b => b.Length > 50).ToList();
        }


        private string GetSR(string block)
        {
            Match m = Regex.Match(block, @"\b(\d{1,4})\b");
            return m.Success ? m.Groups[1].Value : "";
        }

        private string GetID(string block)
        {
            Match m = Regex.Match(block, @"[A-Z]{3}\d{7}");
            return m.Success ? m.Value : "";
        }

        private string GetPart(string block)
        {
            Match m = Regex.Match(block, @"\d+\/\d+(\/\d+)?");
            return m.Success ? m.Value : "";
        }

        private string GetVoterName(string block)
        {
            Match m = Regex.Match(block, @"मतदाराचे नाव\s*[:\-]?\s*([^\[]+)");
            return m.Success ? m.Groups[1].Value.Trim() : "";
        }

        private string GetRelative(string block)
        {
            Match m = Regex.Match(
                block,
                @"(वडिलांचे|पतीचे|आईचे)\s*नाव\s*[:\-]?\s*([^\[]+)"
            );
            return m.Success ? m.Groups[2].Value.Trim() : "";
        }

        private string GetHouse(string block)
        {
            Match m = Regex.Match(block, @"घर\s*क्रमांक\s*[:\-]?\s*([A-Z0-9\/\-\.]+)");
            return m.Success ? m.Groups[1].Value : "";
        }

        private string GetAge(string block)
        {
            Match m = Regex.Match(block, @"वय\s*[:\-]?\s*(\d{2})");
            return m.Success ? m.Groups[1].Value : "";
        }

        private string GetGender(string block)
        {
            if (block.Contains("स्त्री")) return "Female";
            if (block.Contains("पुरुष")) return "Male";
            return "";
        }


        private string NormalizeGender(string g)
        {
            if (g.Contains("पु") || g.Contains("पप")) return "Male";
            if (g.Contains("सद")) return "Female";
            return g;
        }

    }
}