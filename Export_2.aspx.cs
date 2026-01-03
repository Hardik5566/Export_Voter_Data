//using iTextSharp.text.pdf;
using PdfiumViewer;
using iTextSharp.text.pdf;
using OfficeOpenXml;
using Org.BouncyCastle.Asn1.Pkcs;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Tesseract;

namespace PDF_to_Excel
{
    public partial class Export_2 : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {

        }

        protected void btnConvert_Click(object sender, EventArgs e)
        {
            if (!FileUpload1.HasFile)
            {
                lblMessage.Text = "Please upload a PDF file.";
                return;
            }

            string basePath = Server.MapPath("~/Files/");
            Directory.CreateDirectory(basePath);
            string pdfPath = Path.Combine(basePath, FileUpload1.FileName);
            FileUpload1.SaveAs(pdfPath);

            // Step 1: Convert PDF to images
            string imagesPath = Path.Combine(basePath, "Images");
            Directory.CreateDirectory(imagesPath);
            ConvertPdfToImages(pdfPath, imagesPath);

            // Step 2: Extract Marathi text using Tesseract OCR
            string ocrText = ExtractTextFromImages(imagesPath);

            // Step 3: Parse OCR text to DataTable
            DataTable dt = ParseVoterData(ocrText);

            // Step 4: Export DataTable to Excel
            string excelPath = Path.Combine(basePath, "VoterList.xlsx");
            ExportToExcel(dt, excelPath);

            lblMessage.Text = "✅ Excel generated successfully: " + excelPath;
        }

        // ------------------------------------------------------

        //private void ConvertPdfToImages(string pdfPath, string outputFolder)
        //{
        //    // Poppler tool: pdftoppm converts PDF pages to images
        //    // Example command: pdftoppm -jpeg input.pdf outputFolder/page
        //    string outputFile = Path.Combine(outputFolder, "page");

        //    ProcessStartInfo psi = new ProcessStartInfo
        //    {
        //        FileName = "pdftoppm",
        //        Arguments = $"-jpeg \"{pdfPath}\" \"{outputFile}\"",
        //        RedirectStandardOutput = true,
        //        UseShellExecute = false,
        //        CreateNoWindow = true
        //    };
        //    Process proc = Process.Start(psi);
        //    proc.WaitForExit();
        //}

        private void ConvertPdfToImages(string pdfPath, string outputFolder)
        {
            using (var doc = PdfiumViewer.PdfDocument.Load(pdfPath))
            {
                for (int i = 0; i < doc.PageCount; i++)
                {
                    using (var image = doc.Render(i, 300, 300, true))
                    {
                        string outputFile = Path.Combine(outputFolder, $"page_{i + 1}.jpg");
                        image.Save(outputFile, System.Drawing.Imaging.ImageFormat.Jpeg);
                    }
                }
            }
        }

        private string ExtractTextFromImages(string imagesFolder)
        {
            string tessPath = Server.MapPath("~/App_Data/tessdata");
            string result = "";

            using (var engine = new TesseractEngine(tessPath, "mar", EngineMode.Default))
            {
                string[] images = Directory.GetFiles(imagesFolder, "*.jpg");
                Array.Sort(images);
                foreach (string img in images)
                {
                    using (var pix = Pix.LoadFromFile(img))
                    using (var page = engine.Process(pix))
                    {
                        result += page.GetText() + Environment.NewLine;
                    }
                }
            }
            return result;
        }

        private DataTable ParseVoterData(string text)
        {
            // Adjust regex pattern as per OCR output
            string pattern = @"मतदाराचे पूर्ण[:\s]*([^\n]+)\s+वडिलांचे नाव[:\s]*([^\n]+)\s+घर क्रमांक[:\s]*([^\n]+)\s+वय[:\s]*(\d+)\s+लिंग[:\s]*([^\s]+)";

            MatchCollection matches = Regex.Matches(text, pattern, RegexOptions.Multiline);

            DataTable dt = new DataTable();
            dt.Columns.Add("VoterName");
            dt.Columns.Add("FamilyName");
            dt.Columns.Add("HouseNo");
            dt.Columns.Add("Age");
            dt.Columns.Add("Gender");

            foreach (Match m in matches)
            {
                dt.Rows.Add(
                    m.Groups[1].Value.Trim(),
                    m.Groups[2].Value.Trim(),
                    m.Groups[3].Value.Trim(),
                    m.Groups[4].Value.Trim(),
                    m.Groups[5].Value.Trim()
                );
            }

            return dt;
        }

        private void ExportToExcel(DataTable dt, string path)
        {
            using (ExcelPackage pck = new ExcelPackage())
            {
                ExcelWorksheet ws = pck.Workbook.Worksheets.Add("Voter List");
                ws.Cells["A1"].LoadFromDataTable(dt, true);
                File.WriteAllBytes(path, pck.GetAsByteArray());
            }
        }
    }
}