using IronOcr;
using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace PDF_to_Excel
{
    public partial class Export_3 : System.Web.UI.Page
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

            // Step 1: Read Marathi text directly from PDF
            var ocr = new IronTesseract();
            ocr.Language = OcrLanguage.Marathi;

            string text = "";
            using (var input = new OcrInput())
            {
                input.LoadPdf(pdfPath);
                var result = ocr.Read(input);
                text = result.Text;
            }

            // Step 2: Extract structured data from text
            DataTable dt = ParseVoterData(text);

            // Step 3: Export to Excel
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            string excelPath = Path.Combine(basePath, "VoterList.xlsx");

            using (ExcelPackage pck = new ExcelPackage())
            {
                var ws = pck.Workbook.Worksheets.Add("Voter List");
                ws.Cells["A1"].LoadFromDataTable(dt, true);
                pck.SaveAs(new FileInfo(excelPath));
            }

            lblMessage.Text = "✅ Excel generated successfully: " + excelPath;
        }

        private DataTable ParseVoterData(string text)
        {
            // Modify this regex according to actual detected text pattern
            var pattern = @"मतदाराचे पूर्ण[:\s]*([^\n]+)\s+वडिलांचे नाव[:\s]*([^\n]+)\s+घर क्रमांक[:\s]*([^\n]+)\s+वय[:\s]*(\d+)\s+लिंग[:\s]*([^\s]+)";
            var matches = System.Text.RegularExpressions.Regex.Matches(text, pattern);

            DataTable dt = new DataTable();
            dt.Columns.Add("VoterName");
            dt.Columns.Add("FamilyName");
            dt.Columns.Add("HouseNo");
            dt.Columns.Add("Age");
            dt.Columns.Add("Gender");

            foreach (System.Text.RegularExpressions.Match m in matches)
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
    }
}