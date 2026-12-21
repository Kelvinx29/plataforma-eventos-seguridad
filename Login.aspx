<%@ Page Language="VB" AutoEventWireup="false" CodeBehind="Login.aspx.vb" Inherits="lab_1.LoginPage" %>

<!DOCTYPE html>
<html lang="es">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Iniciar sesión — SOC Lab</title>
    <link href="Content/Site.css" rel="stylesheet" />
</head>
<body class="pagina-login">
    <form id="formLogin" runat="server" class="tarjeta-login">
        <h1>SOC<span style="color: #58a6ff;">Lab</span></h1>
        <p class="marca-login">Plataforma de análisis de eventos de seguridad</p>

        <asp:Label ID="lblError" runat="server" CssClass="mensaje mensaje-error" Visible="false" />

        <div class="campo">
            <label for="txtUsuario">Usuario</label>
            <asp:TextBox ID="txtUsuario" runat="server" MaxLength="50" autocomplete="username" />
            <asp:RequiredFieldValidator ID="rfvUsuario" runat="server" ControlToValidate="txtUsuario"
                ErrorMessage="El usuario es obligatorio." Display="Dynamic"
                CssClass="mensaje mensaje-error" ValidationGroup="login" />
        </div>

        <div class="campo">
            <label for="txtPassword">Contraseña</label>
            <asp:TextBox ID="txtPassword" runat="server" TextMode="Password" MaxLength="64" autocomplete="current-password" />
            <asp:RequiredFieldValidator ID="rfvPassword" runat="server" ControlToValidate="txtPassword"
                ErrorMessage="La contraseña es obligatoria." Display="Dynamic"
                CssClass="mensaje mensaje-error" ValidationGroup="login" />
        </div>

        <asp:Button ID="btnEntrar" runat="server" Text="Entrar" CssClass="btn" ValidationGroup="login" />

        <p class="credenciales-demo">
            Cuentas de demostración (rol según cuenta):<br />
            <code>admin / Admin@Seg2026!</code> · <code>analista / Analista@Seg2026!</code> · <code>auditor / Auditor@Seg2026!</code>
        </p>
    </form>
</body>
</html>
