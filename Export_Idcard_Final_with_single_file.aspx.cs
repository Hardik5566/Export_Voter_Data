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

namespace PDF_to_Excel
{
    public partial class Export_Idcard_Final_with_single_file : System.Web.UI.Page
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

            string pdfPath = Server.MapPath("~/Files/" + FileUpload1.FileName);
            FileUpload1.SaveAs(pdfPath);

            // Step 1: Extract text from PDF
            string pdfText = ExtractTextFromPdf(pdfPath);

            // Step 2: Parse text using Regex pattern
            DataTable dt = ParseVoterData(pdfText);

            // Step 3: Export to Excel
            string excelPath = Server.MapPath("~/Files/VoterList.xlsx");
            //ExportToExcel(dt, excelPath);
            grid_data.DataSource = dt;
            grid_data.DataBind();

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
            // SR No + ID Card No only
            string pattern = @"\b(\d{1,4})\s+([A-Z]{3}[0-9]{7})\b";

            MatchCollection matches = Regex.Matches(text, pattern);

            DataTable dt = new DataTable();
            dt.Columns.Add("SR_No");
            dt.Columns.Add("ID_Card_No");

            foreach (Match m in matches)
            {
                dt.Rows.Add(
                    m.Groups[1].Value.Trim(),
                    m.Groups[2].Value.Trim()
                );
            }

            return dt;
        }
    }
}