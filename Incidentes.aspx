<%@ Page Title="Incidentes" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Incidentes.aspx.vb" Inherits="lab_1.IncidentesPage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <h1>Incidentes</h1>
    <p class="subtitulo">Ciclo de vida completo: Abierto → En análisis → Contenido → Resuelto / Falso positivo. Concurrencia optimista y trazabilidad total.</p>

    <asp:Label ID="lblMensaje" runat="server" Visible="false" />

    <div class="panel">
        <p class="panel-titulo">Filtros</p>
        <div class="fila-form">
            <div class="campo">
                <label for="ddlFEstado">Estado</label>
                <asp:DropDownList ID="ddlFEstado" runat="server" />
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

        <asp:GridView ID="gvIncidentes" runat="server" CssClass="tabla-oscuro grid-asp" AutoGenerateColumns="false"
            AllowPaging="true" PageSize="20" OnPageIndexChanging="gvIncidentes_PageIndexChanging"
            OnSelectedIndexChanged="gvIncidentes_SelectedIndexChanged" DataKeyNames="IncidenteId"
            EmptyDataText="No hay incidentes con los filtros aplicados (o no están asignados a su usuario).">
            <Columns>
                <asp:BoundField DataField="CodigoIncidente" HeaderText="Código" />
                <asp:BoundField DataField="Prioridad" HeaderText="Prioridad" />
                <asp:BoundField DataField="AnalistaNombre" HeaderText="Responsable" />
                <asp:BoundField DataField="Estado" HeaderText="Estado" />
                <asp:BoundField DataField="FechaCreacionUtc" DataFormatString="{0:yyyy-MM-dd HH:mm}" HeaderText="Creado (UTC)" />
                <asp:BoundField DataField="FechaCierreUtc" DataFormatString="{0:yyyy-MM-dd HH:mm}" HeaderText="Cerrado (UTC)" />
                <asp:CommandField SelectText="Abrir" ShowSelectButton="true" />
            </Columns>
        </asp:GridView>
        <div class="paginacion">
            <span>Página <%=_paginaActual%> de <%=_totalPaginas%> (<%=_totalRegistros%> incidentes)</span>
        </div>
    </div>

    <div class="panel" id="panelDetalle" runat="server" visible="false">
        <p class="panel-titulo">Incidente <asp:Label ID="lblCodigo" runat="server" /></p>
        <div class="fila-form">
            <p><strong>Estado:</strong> <asp:Label ID="lblEstado" runat="server" /></p>
            <p><strong>Prioridad:</strong> <asp:Label ID="lblPrioridad" runat="server" /></p>
            <p><strong>Responsable:</strong> <asp:Label ID="lblResponsable" runat="server" /></p>
            <p><strong>Creado:</strong> <asp:Label ID="lblCreado" runat="server" /></p>
            <p><strong>Cerrado:</strong> <asp:Label ID="lblCerrado" runat="server" /></p>
        </div>
        <p><strong>Acciones realizadas:</strong></p>
        <p><asp:Label ID="lblAcciones" runat="server" /></p>
        <p id="filaJustificacion" runat="server"><strong>Justificación:</strong> <asp:Label ID="lblJustificacion" runat="server" /></p>

        <h2>Línea de tiempo</h2>
        <asp:Repeater ID="rptTimeline" runat="server">
            <HeaderTemplate><ul class="timeline"></HeaderTemplate>
            <ItemTemplate>
                <li>
                    <span class="fecha"><%# Eval("FechaUtc", "{0:yyyy-MM-dd HH:mm}") %> UTC — <%# Eval("Accion") %> (<%# Eval("UsuarioNombre") %>)</span>
                    <div class="detalle"><%# Eval("Comentario") %></div>
                </li>
            </ItemTemplate>
            <FooterTemplate></ul></FooterTemplate>
        </asp:Repeater>

        <div id="panelTransiciones" runat="server" style="margin-top: 1rem;">
            <p class="panel-titulo">Cambiar estado</p>
            <div class="fila-form">
                <div class="campo">
                    <label for="ddlNuevoEstado">Nuevo estado</label>
                    <asp:DropDownList ID="ddlNuevoEstado" runat="server" />
                </div>
                <div class="campo" style="flex: 2;">
                    <label for="txtAcciones">Acciones realizadas (mín. 10 caracteres)</label>
                    <asp:TextBox ID="txtAcciones" runat="server" TextMode="MultiLine" MaxLength="1000" />
                </div>
            </div>
            <div class="campo">
                <label for="txtJustificacion">Justificación (obligatoria para Falso positivo y Reapertura)</label>
                <asp:TextBox ID="txtJustificacion" runat="server" TextMode="MultiLine" MaxLength="1000" />
            </div>
            <asp:Button ID="btnCambiarEstado" runat="server" Text="Aplicar cambio" CssClass="btn" OnClick="btnCambiarEstado_Click" />
        </div>
    </div>

</asp:Content>
