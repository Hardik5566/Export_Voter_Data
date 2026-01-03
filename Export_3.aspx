<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Export_3.aspx.cs" Inherits="PDF_to_Excel.Export_3" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <title></title>
</head>
<body>
    <form id="form1" runat="server">
      <div class="container">
            <h2>PDF to Excel Converter (Marathi Text)</h2>

            <div class="form-group">
                <asp:Label ID="lblUpload" runat="server" Text="Select PDF file:" AssociatedControlID="FileUpload1"></asp:Label><br />
                <asp:FileUpload ID="FileUpload1" runat="server" CssClass="file-upload" />
            </div>

            <div class="form-group">
                <asp:Button ID="btnConvert" runat="server" Text="Convert to Excel" OnClick="btnConvert_Click" CssClass="btnConvert" />
            </div>

            <asp:Label ID="lblMessage" runat="server" Text="" />
        </div>
    </form>
</body>
</html>
