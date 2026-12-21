<%@ Page Language="VB" AutoEventWireup="false" CodeBehind="403.aspx.vb" Inherits="lab_1.Error403" %>
<!DOCTYPE html>
<html lang="es">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>403 — Acceso denegado</title>
    <link href="Content/Site.css" rel="stylesheet" />
</head>
<body class="pagina-error">
    <main class="tarjeta-error">
        <p class="error-codigo">403</p>
        <h1>Acceso denegado</h1>
        <p>Su rol no tiene permisos para este recurso. El intento quedó registrado en la bitácora del sistema.</p>
        <p><a class="enlace" href="Default.aspx">Volver al panel</a></p>
    </main>
</body>
</html>
