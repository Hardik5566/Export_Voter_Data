<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Export_Idcard_Final_with_single_file.aspx.cs" Inherits="PDF_to_Excel.Export_Idcard_Final_with_single_file" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <title></title>
</head>
<body>
    <form id="form1" runat="server">
        <asp:FileUpload ID="FileUpload1" runat="server" />
        <asp:Button ID="btnConvert" runat="server" Text="Convert PDF to Excel" OnClick="btnConvert_Click" />
        <asp:Label ID="lblMessage" runat="server" ForeColor="Green"></asp:Label>
        <asp:GridView ID="grid_data" runat="server"></asp:GridView>
    </form>
</body>
</html>
