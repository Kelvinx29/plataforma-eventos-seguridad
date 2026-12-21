<%@ Page Title="Alertas" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Alertas.aspx.vb" Inherits="lab_1.AlertasPage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <h1>Alertas</h1>
    <p class="subtitulo">Alertas generadas por el motor de detección. Nivel de riesgo calculado por puntaje (Bajo/Medio/Alto/Crítico).</p>

    <asp:Label ID="lblMensaje" runat="server" Visible="false" />

    <div class="panel">
        <p class="panel-titulo">Filtros</p>
        <div class="fila-form">
            <div class="campo">
                <label for="txtFUsuario">Usuario (actor)</label>
                <asp:TextBox ID="txtFUsuario" runat="server" MaxLength="50" />
            </div>
            <div class="campo">
                <label for="ddlFNivel">Nivel de riesgo</label>
                <asp:DropDownList ID="ddlFNivel" runat="server" />
            </div>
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

        <asp:GridView ID="gvAlertas" runat="server" CssClass="tabla-oscuro grid-asp" AutoGenerateColumns="false"
            AllowPaging="true" PageSize="20" OnPageIndexChanging="gvAlertas_PageIndexChanging"
            OnSelectedIndexChanged="gvAlertas_SelectedIndexChanged" DataKeyNames="AlertaId"
            EmptyDataText="No hay alertas con los filtros aplicados.">
            <Columns>
                <asp:BoundField DataField="AlertaId" HeaderText="#" />
                <asp:BoundField DataField="ReglaNombre" HeaderText="Regla" />
                <asp:BoundField DataField="UsuarioEventos" HeaderText="Usuario" />
                <asp:TemplateField HeaderText="Nivel">
                    <ItemTemplate>
                        <span class='<%# ClaseInsignia(Eval("NivelRiesgo")) %>'><%# Eval("NivelRiesgo") %></span>
                    </ItemTemplate>
                </asp:TemplateField>
                <asp:BoundField DataField="Puntaje" HeaderText="Puntaje" ItemStyle-CssClass="num" />
                <asp:BoundField DataField="ContadorEventos" HeaderText="Eventos" ItemStyle-CssClass="num" />
                <asp:BoundField DataField="UltimaFechaUtc" DataFormatString="{0:yyyy-MM-dd HH:mm}" HeaderText="Último (UTC)" />
                <asp:BoundField DataField="Estado" HeaderText="Estado" />
                <asp:CommandField SelectText="Ver" ShowSelectButton="true" />
            </Columns>
        </asp:GridView>
        <div class="paginacion">
            <span>Página <%=_paginaActual%> de <%=_totalPaginas%> (<%=_totalRegistros%> alertas)</span>
        </div>
    </div>

    <div class="panel" id="panelDetalle" runat="server" visible="false">
        <p class="panel-titulo">Detalle de la alerta #<asp:Label ID="lblDetalleId" runat="server" /></p>
        <p><strong>Regla:</strong> <asp:Label ID="lblDetalleRegla" runat="server" /></p>
        <p><strong>Usuario:</strong> <asp:Label ID="lblDetalleUsuario" runat="server" /></p>
        <p><strong>Explicación:</strong> <asp:Label ID="lblDetalleExplicacion" runat="server" /></p>
        <p><strong>Desglose de puntaje:</strong> <asp:Label ID="lblDetalleDesglose" runat="server" /></p>
        <p><strong>IDs de eventos origen:</strong> <asp:Label ID="lblDetalleEventos" runat="server" /></p>

        <div id="accionesAlerta" runat="server" style="margin-top: 0.8rem;">
            <asp:Button ID="btnRevisada" runat="server" Text="Marcar revisada" CssClass="btn btn-secundario" OnClick="btnRevisada_Click" />
            <asp:Button ID="btnDescartar" runat="server" Text="Descartar alerta" CssClass="btn btn-peligro" OnClick="btnDescartar_Click" />
        </div>

        <div id="panelCrearIncidente" runat="server" visible="false" style="margin-top: 1rem;">
            <p class="panel-titulo">Crear incidente desde esta alerta</p>
            <div class="fila-form">
                <div class="campo">
                    <label for="ddlResponsable">Analista responsable</label>
                    <asp:DropDownList ID="ddlResponsable" runat="server" />
                </div>
                <div class="campo" style="flex: 2;">
                    <label for="txtAcciones">Acciones realizadas iniciales (mín. 10 caracteres)</label>
                    <asp:TextBox ID="txtAcciones" runat="server" TextMode="MultiLine" MaxLength="1000" />
                </div>
                <asp:Button ID="btnCrearIncidente" runat="server" Text="Crear incidente" CssClass="btn btn-exito" OnClick="btnCrearIncidente_Click" />
            </div>
        </div>
    </div>

</asp:Content>
