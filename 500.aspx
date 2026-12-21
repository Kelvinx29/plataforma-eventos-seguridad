<%@ Page Language="VB" AutoEventWireup="false" CodeBehind="500.aspx.vb" Inherits="lab_1.Error500" %>
<!DOCTYPE html>
<html lang="es">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>500 — Error interno</title>
    <link href="Content/Site.css" rel="stylesheet" />
</head>
<body class="pagina-error">
    <main class="tarjeta-error">
        <p class="error-codigo">500</p>
        <h1>Ocurrió un error interno</h1>
        <p>El incidente quedó registrado con el siguiente código de correlación; indíquelo al equipo de soporte.</p>
        <p class="codigo-correlacion" id="lblCodigo" runat="server">ERR-??????</p>
        <p><a class="enlace" href="Default.aspx">Volver al panel</a></p>
    </main>
</body>
</html>
