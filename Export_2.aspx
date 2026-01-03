<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Export_2.aspx.cs" Inherits="PDF_to_Excel.Export_2" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <title></title>
</head>
<body>
    <form id="form1" runat="server">
        <div style="margin:30px;">
            <h2>Convert Marathi Voter PDF to Excel</h2>
            <asp:FileUpload ID="FileUpload1" runat="server" />
            <asp:Button ID="btnConvert" runat="server" Text="Convert" OnClick="btnConvert_Click" />
            <br /><br />
            <asp:Label ID="lblMessage" runat="server" ForeColor="Green"></asp:Label>
        </div>
    </form>
</body>
</html>
