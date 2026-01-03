using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using iTextSharp.text.pdf;
using iTextSharp.text.pdf.parser;
using OfficeOpenXml;

namespace PDF_to_Excel
{
    public partial class Export : System.Web.UI.Page
    {
        protected void btnConvert_Click(object sender, EventArgs e)
        {
            if (!FileUpload1.HasFile)
            {
                lblMessage.Text = "Please upload a PDF file.";
                return;
            }

            string pdfPath = Server.MapPath("~/Files/" + FileUpload1.FileName);
            FileUpload1.SaveAs(pdfPath);

            // Step 1: Extract text from PDF
            string pdfText = ExtractTextFromPdf(pdfPath);

            // Step 2: Parse text using Regex pattern
            DataTable dt = ParseVoterData(pdfText);

            // Step 3: Export to Excel
            string excelPath = Server.MapPath("~/Files/VoterList.xlsx");
            ExportToExcel(dt, excelPath);

            lblMessage.Text = "Excel created successfully: " + excelPath;
        }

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

        private DataTable ParseVoterData(string text)
        {
            // ✅ Adjust this regex pattern as per your real text spacing and Marathi font output
            string pattern = @"(\d+)\s+([A-Z0-9]+)\s+(\d+/\d+/\d+)\s+मतदाराचे पूर्णः\s*([^\n]*)\s+वडिलांचे नाव\s*:\s*([^\n]*)\s+घर क्रमांक\s*:\s*([^\n]*)\s+वय\s*:\s*(\d+)\s+लिंग\s*:\s*([^\s]+)";

            MatchCollection matches = Regex.Matches(text, pattern, RegexOptions.Multiline);

            DataTable dt = new DataTable();
            dt.Columns.Add("SlNo");
            dt.Columns.Add("IdCardNo");
            dt.Columns.Add("Assembly_Booth");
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
                    m.Groups[5].Value.Trim(),
                    m.Groups[6].Value.Trim(),
                    m.Groups[7].Value.Trim(),
                    m.Groups[8].Value.Trim()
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