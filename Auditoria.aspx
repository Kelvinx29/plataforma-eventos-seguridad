<%@ Page Title="Auditoría" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Auditoria.aspx.vb" Inherits="lab_1.AuditoriaPage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <h1>Bitácora de auditoría</h1>
    <p class="subtitulo">Registro inmutable de logins, denegaciones, CRUD, cargas, análisis y cambios de estado (solo lectura; la BD bloquea UPDATE/DELETE por trigger).</p>

    <asp:Label ID="lblMensaje" runat="server" Visible="false" />

    <div class="panel">
        <p class="panel-titulo">Filtros</p>
        <div class="fila-form">
            <div class="campo">
                <label for="txtFUsuario">Usuario</label>
                <asp:TextBox ID="txtFUsuario" runat="server" MaxLength="50" />
            </div>
            <div class="campo">
                <label for="txtFAccion">Acción</label>
                <asp:TextBox ID="txtFAccion" runat="server" MaxLength="50" />
            </div>
            <div class="campo">
                <label for="txtFDesde">Desde (UTC)</label>
                <asp:TextBox ID="txtFDesde" runat="server" TextMode="Date" />
            </div>
            <div class="campo">
                <label for="txtFHasta">Hasta (UTC)</label>
                <asp:TextBox ID="txtFHasta" runat="server" TextMode="Date" />
            </div>
            <asp:Button ID="btnFiltrar" runat="server" Text="Filtrar" CssClass="btn" />
        </div>

        <asp:GridView ID="gvAuditoria" runat="server" CssClass="tabla-oscuro grid-asp" AutoGenerateColumns="false"
            AllowPaging="true" PageSize="25" OnPageIndexChanging="gvAuditoria_PageIndexChanging"
            EmptyDataText="No hay registros con los filtros aplicados.">
            <Columns>
                <asp:BoundField DataField="FechaUtc" DataFormatString="{0:yyyy-MM-dd HH:mm:ss}" HeaderText="Fecha (UTC)" />
                <asp:BoundField DataField="Usuario" HeaderText="Usuario" />
                <asp:BoundField DataField="Ip" HeaderText="IP" />
                <asp:BoundField DataField="Accion" HeaderText="Acción" />
                <asp:BoundField DataField="Entidad" HeaderText="Entidad" />
                <asp:BoundField DataField="Resultado" HeaderText="Resultado" />
                <asp:BoundField DataField="Detalle" HeaderText="Detalle" />
            </Columns>
        </asp:GridView>
        <div class="paginacion">
            <span>Página <%=_paginaActual%> de <%=_totalPaginas%> (<%=_totalRegistros%> registros)</span>
        </div>
    </div>

</asp:Content>
