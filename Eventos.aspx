<%@ Page Title="Eventos" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Eventos.aspx.vb" Inherits="lab_1.EventosPage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <h1>Eventos de seguridad</h1>
    <p class="subtitulo">Registro individual, carga masiva de prueba e importación CSV. Fechas en UTC.</p>

    <asp:Label ID="lblMensaje" runat="server" Visible="false" />

    <div class="panel" id="panelRegistro" runat="server">
        <p class="panel-titulo">Registrar evento</p>
        <div class="fila-form">
            <div class="campo">
                <label for="txtFecha">Fecha y hora (UTC)</label>
                <asp:TextBox ID="txtFecha" runat="server" TextMode="DateTimeLocal" />
            </div>
            <div class="campo">
                <label for="txtUsuarioEventos">Usuario (actor)</label>
                <asp:TextBox ID="txtUsuarioEventos" runat="server" MaxLength="50" />
            </div>
            <div class="campo">
                <label for="ddlTipo">Tipo de evento</label>
                <asp:DropDownList ID="ddlTipo" runat="server" />
            </div>
            <div class="campo">
                <label for="ddlRecurso">Recurso (opcional)</label>
                <asp:DropDownList ID="ddlRecurso" runat="server" />
            </div>
            <div class="campo">
                <label for="txtIp">IP de origen</label>
                <asp:TextBox ID="txtIp" runat="server" MaxLength="15" />
            </div>
            <div class="campo">
                <label for="ddlResultado">Resultado</label>
                <asp:DropDownList ID="ddlResultado" runat="server" />
            </div>
        </div>
        <div class="campo">
            <label for="txtDescripcion">Descripción</label>
            <asp:TextBox ID="txtDescripcion" runat="server" TextMode="MultiLine" MaxLength="500" />
        </div>
        <asp:Button ID="btnRegistrar" runat="server" Text="Registrar evento" CssClass="btn" />
    </div>

    <div class="panel" id="panelCarga" runat="server">
        <p class="panel-titulo">Carga masiva</p>
        <div class="fila-form">
            <asp:Button ID="btnDatosPrueba" runat="server" Text="Cargar datos de prueba" CssClass="btn btn-exito" />
            <div class="campo" style="flex: 2;">
                <label for="fuCsv">Importar CSV (encabezado: FechaHoraUtc,Usuario,TipoEvento,Recurso,IP,Resultado,Descripcion)</label>
                <asp:FileUpload ID="fuCsv" runat="server" />
            </div>
            <asp:Button ID="btnCsv" runat="server" Text="Importar CSV" CssClass="btn" />
        </div>
    </div>

    <div class="panel">
        <p class="panel-titulo">Listado</p>
        <div class="fila-form">
            <div class="campo">
                <label for="txtFUsuario">Usuario</label>
                <asp:TextBox ID="txtFUsuario" runat="server" MaxLength="50" />
            </div>
            <div class="campo">
                <label for="ddlFTipo">Tipo</label>
                <asp:DropDownList ID="ddlFTipo" runat="server" />
            </div>
            <div class="campo">
                <label for="ddlFResultado">Resultado</label>
                <asp:DropDownList ID="ddlFResultado" runat="server" />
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

        <asp:GridView ID="gvEventos" runat="server" CssClass="tabla-oscuro grid-asp" AutoGenerateColumns="false"
            AllowPaging="true" PageSize="20" OnPageIndexChanging="gvEventos_PageIndexChanging"
            EmptyDataText="No hay eventos con los filtros aplicados.">
            <Columns>
                <asp:BoundField DataField="FechaHoraUtc" DataFormatString="{0:yyyy-MM-dd HH:mm}" HeaderText="Fecha (UTC)" />
                <asp:BoundField DataField="UsuarioEventos" HeaderText="Usuario" />
                <asp:BoundField DataField="TipoEventoNombre" HeaderText="Tipo" />
                <asp:BoundField DataField="RecursoNombre" HeaderText="Recurso" />
                <asp:BoundField DataField="IpOrigen" HeaderText="IP" />
                <asp:BoundField DataField="Resultado" HeaderText="Resultado" />
                <asp:BoundField DataField="Descripcion" HeaderText="Descripción" />
            </Columns>
        </asp:GridView>
        <div class="paginacion">
            <span>Página <%=_paginaActual%> de <%=_totalPaginas%> (<%=_totalRegistros%> eventos)</span>
        </div>
    </div>

</asp:Content>
