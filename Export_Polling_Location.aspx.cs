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
    public partial class Export_Polling_Location : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {

        }

        protected void btnConvert_Click(object sender, EventArgs e)
        {
            string folderPath = @"C:\Users\HARDIK\Downloads\mmc_pdf\PDF";

            if (!Directory.Exists(folderPath))
            {
                lblMessage.Text = "PDF folder not found.";
                return;
            }

            DataTable dt = new DataTable();
            dt.Columns.Add("Booth_No");
            dt.Columns.Add("Polling_Center");
            dt.Columns.Add("Polling_Address");

            string[] pdfFiles = Directory.GetFiles(folderPath, "*.pdf");

            foreach (string pdfPath in pdfFiles)
            {
                string boothNo = ExtractBoothNo(System.IO.Path.GetFileNameWithoutExtension(pdfPath));
                if (boothNo == "") continue;

                Bitmap firstPageImage = ConvertFirstPageToImage(pdfPath);
                string marathiText = ExtractMarathiText(firstPageImage);

                string center = ExtractPollingCenter(marathiText);
                string address = ExtractPollingAddress(marathiText);

                dt.Rows.Add(boothNo, center, address);
            }

            grid_data.DataSource = dt;
            grid_data.DataBind();

            lblMessage.Text = "All PDFs scanned successfully.";
        }

        // 🔹 Convert FIRST PAGE to IMAGE
        private Bitmap ConvertFirstPageToImage(string pdfPath)
        {
            using (var doc = PdfiumViewer.PdfDocument.Load(pdfPath))
            {
                System.Drawing.Image img = doc.Render(0, 300, 300, true);
                return new Bitmap(img);
            }
        }


        private string ExtractMarathiText(Bitmap image)
        {
            string tessPath = Server.MapPath("~/App_Data/tessdata/");

            using (var engine = new TesseractEngine(
                tessPath,
                "mar",
                EngineMode.Default))
            {
                using (var pix = PixConverter.ToPix(image))
                using (var page = engine.Process(pix))
                {
                    return page.GetText();
                }
            }
        }

        // 🔹 Booth No from filename
        private string ExtractBoothNo(string fileName)
        {
            Match m = Regex.Match(fileName, @"Booth_(\d+)", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value : "";
        }

        // 🔹 मतदान केंद्र
        private string ExtractPollingCenter(string ocrText)
        {
            string cleanText = NormalizeText(ocrText);

            // मतदान केंद्र : .... (till "मतदान केंद्राचा पत्ता" OR end)
            Match m = Regex.Match(
                cleanText,
                @"मतदान\s*केंद्र\s*:\s*(.*?)(मतदान\s*केंद्राचा\s*पत्ता|$)",
                RegexOptions.Singleline);

            if (m.Success)
            {
                return m.Groups[1].Value
                    .Replace("(", "")
                    .Replace(")", "")
                    .Trim();
            }

            return "";
        }


        private string ExtractPollingAddress(string ocrText)
        {
            string cleanText = NormalizeText(ocrText);

            // Marathi + English digits
            Match m = Regex.Match(
                cleanText,
                @"मतदान\s*केंद्राचा\s*पत्ता\s*:\s*(.*?[०-९0-9]{6})",
                RegexOptions.Singleline);



            return m.Success ? m.Groups[1].Value.Trim() : "";
        }



        private string NormalizeText(string text)
        {
            return Regex.Replace(text, @"\r\n|\r|\n", " ")
                        .Replace("  ", " ")
                        .Trim();
        }


    }
}