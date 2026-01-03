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

namespace PDF_to_Excel
{
    public partial class Export_Idcard : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {

        }

        protected void btnConvert_Click(object sender, EventArgs e)
        {
            string folderPath = @"C:\\Users\\HARDIK\\Downloads\\mmc_pdf\\PDF";

            if (!Directory.Exists(folderPath))
            {
                lblMessage.Text = "PDF folder not found.";
                return;
            }

            DataTable finalDt = new DataTable();
            finalDt.Columns.Add("Booth_No");
            finalDt.Columns.Add("SR_No");
            finalDt.Columns.Add("ID_Card_No");

            string[] pdfFiles = Directory.GetFiles(folderPath, "*.pdf");

            foreach (string pdfPath in pdfFiles)
            {
                string fileName = System.IO.Path.GetFileNameWithoutExtension(pdfPath);

                // Extract Booth No from file name
                string boothNo = ExtractBoothNo(fileName);

                if (string.IsNullOrEmpty(boothNo))
                    continue;

                string pdfText = ExtractTextFromPdf(pdfPath);

                DataTable dt = ParseVoterData(pdfText, boothNo);

                foreach (DataRow row in dt.Rows)
                {
                    finalDt.ImportRow(row);
                }
            }

            grid_data.DataSource = finalDt;
            grid_data.DataBind();

            lblMessage.Text = "All PDFs processed successfully.";
        }

        private string ExtractBoothNo(string fileName)
        {
            // Matches Booth_1, Booth_11, Booth_21
            Match m = Regex.Match(fileName, @"Booth_(\d+)", RegexOptions.IgnoreCase);

            return m.Success ? m.Groups[1].Value : "";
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


        private DataTable ParseVoterData(string text, string boothNo)
        {
            string pattern = @"\b(\d{1,4})\s+([A-Z]{3}[0-9]{7})\b";

            MatchCollection matches = Regex.Matches(text, pattern);

            DataTable dt = new DataTable();
            dt.Columns.Add("Booth_No");
            dt.Columns.Add("SR_No");
            dt.Columns.Add("ID_Card_No");

            foreach (Match m in matches)
            {
                dt.Rows.Add(
                    boothNo,
                    m.Groups[1].Value.Trim(),
                    m.Groups[2].Value.Trim()
                );
            }

            return dt;
        }

    }
}