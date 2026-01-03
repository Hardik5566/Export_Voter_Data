<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Export_Idcard_and_polling_location.aspx.cs" Inherits="PDF_to_Excel.Export_Idcard_and_polling_location" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <title></title>
</head>
<body>
    <form id="form1" runat="server">
        <asp:Button ID="btnConvert" runat="server" Text="Convert PDF to Excel" OnClick="btnConvert_Click" />
        <asp:Label ID="lblMessage" runat="server" ForeColor="Green"></asp:Label>
        <p runat="server" id="p_text"></p>
        <button type="button" onclick="copyGrid()">Copy Grid</button>
        <asp:GridView ID="grid_data" runat="server"></asp:GridView>

        <script>
            function copyGrid() {
                var range = document.createRange();
                range.selectNode(document.getElementById("<%= grid_data.ClientID %>"));
                window.getSelection().removeAllRanges();
                window.getSelection().addRange(range);
                document.execCommand("copy");
                window.getSelection().removeAllRanges();
                alert("Grid data copied!");
            }
        </script>
    </form>
</body>
</html>
