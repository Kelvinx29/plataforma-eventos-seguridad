<%@ Page Title="Usuarios" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Usuarios.aspx.vb" Inherits="lab_1.UsuariosPage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <h1>Usuarios</h1>
    <p class="subtitulo">Administración de cuentas (solo Administrador). Contraseñas almacenadas con PBKDF2-HMAC-SHA256 (120k iteraciones); nunca se muestran ni se registran en auditoría.</p>

    <asp:Label ID="lblMensaje" runat="server" Visible="false" />

    <div class="panel">
        <p class="panel-titulo">Listado</p>
        <asp:GridView ID="gvUsuarios" runat="server" CssClass="tabla-oscuro grid-asp" AutoGenerateColumns="false"
            OnSelectedIndexChanged="gvUsuarios_SelectedIndexChanged" DataKeyNames="UsuarioId"
            EmptyDataText="No hay usuarios.">
            <Columns>
                <asp:BoundField DataField="NombreUsuario" HeaderText="Usuario" />
                <asp:BoundField DataField="NombreCompleto" HeaderText="Nombre completo" />
                <asp:BoundField DataField="Email" HeaderText="Email" />
                <asp:BoundField DataField="RolNombre" HeaderText="Rol" />
                <asp:TemplateField HeaderText="Activo">
                    <ItemTemplate>
                        <%# If(CBool(Eval("Activo")), "Sí", "No") %>
                    </ItemTemplate>
                </asp:TemplateField>
                <asp:CommandField SelectText="Editar" ShowSelectButton="true" />
            </Columns>
        </asp:GridView>
    </div>

    <div class="panel">
        <p class="panel-titulo">Crear usuario</p>
        <div class="fila-form">
            <div class="campo">
                <label for="txtNUsuario">Nombre de usuario</label>
                <asp:TextBox ID="txtNUsuario" runat="server" MaxLength="50" />
            </div>
            <div class="campo">
                <label for="txtNPassword">Contraseña (10-64, mayúscula, minúscula, número, símbolo)</label>
                <asp:TextBox ID="txtNPassword" runat="server" TextMode="Password" MaxLength="64" />
            </div>
            <div class="campo">
                <label for="txtNNombre">Nombre completo</label>
                <asp:TextBox ID="txtNNombre" runat="server" MaxLength="100" />
            </div>
            <div class="campo">
                <label for="txtNEmail">Email</label>
                <asp:TextBox ID="txtNEmail" runat="server" MaxLength="120" />
            </div>
            <div class="campo">
                <label for="ddlNRol">Rol</label>
                <asp:DropDownList ID="ddlNRol" runat="server" />
            </div>
            <asp:Button ID="btnCrear" runat="server" Text="Crear" CssClass="btn" OnClick="btnCrear_Click" />
        </div>
    </div>

    <div class="panel" id="panelEditar" runat="server" visible="false">
        <p class="panel-titulo">Editar usuario: <asp:Label ID="lblEditando" runat="server" /></p>
        <div class="fila-form">
            <div class="campo">
                <label for="txtENombre">Nombre completo</label>
                <asp:TextBox ID="txtENombre" runat="server" MaxLength="100" />
            </div>
            <div class="campo">
                <label for="txtEEmail">Email</label>
                <asp:TextBox ID="txtEEmail" runat="server" MaxLength="120" />
            </div>
            <div class="campo">
                <label for="ddlERol">Rol</label>
                <asp:DropDownList ID="ddlERol" runat="server" />
            </div>
            <div class="campo">
                <label for="chkEActivo">Activo</label>
                <asp:CheckBox ID="chkEActivo" runat="server" />
            </div>
            <asp:Button ID="btnGuardar" runat="server" Text="Guardar cambios" CssClass="btn" OnClick="btnGuardar_Click" />
        </div>
        <p class="panel-titulo" style="margin-top: 1rem;">Resetear contraseña</p>
        <div class="fila-form">
            <div class="campo">
                <label for="txtResetPassword">Nueva contraseña</label>
                <asp:TextBox ID="txtResetPassword" runat="server" TextMode="Password" MaxLength="64" />
            </div>
            <asp:Button ID="btnReset" runat="server" Text="Resetear contraseña" CssClass="btn btn-peligro" OnClick="btnReset_Click" />
        </div>
    </div>

    <div class="panel">
        <p class="panel-titulo">Cambiar mi contraseña</p>
        <div class="fila-form">
            <div class="campo">
                <label for="txtPasswordActual">Contraseña actual</label>
                <asp:TextBox ID="txtPasswordActual" runat="server" TextMode="Password" MaxLength="64" />
            </div>
            <div class="campo">
                <label for="txtPasswordNueva">Nueva contraseña</label>
                <asp:TextBox ID="txtPasswordNueva" runat="server" TextMode="Password" MaxLength="64" />
            </div>
            <asp:Button ID="btnMiPassword" runat="server" Text="Cambiar mi contraseña" CssClass="btn btn-secundario" OnClick="btnMiPassword_Click" />
        </div>
    </div>

</asp:Content>
