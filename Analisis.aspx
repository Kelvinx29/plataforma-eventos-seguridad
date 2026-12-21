<%@ Page Title="Análisis" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Analisis.aspx.vb" Inherits="lab_1.AnalisisPage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <h1>Motor de detección</h1>
    <p class="subtitulo">Ejecuta las 5 reglas activas sobre el rango seleccionado. Re-ejecutar el mismo rango NO duplica alertas (idempotencia por huella SHA-256).</p>

    <asp:Label ID="lblMensaje" runat="server" Visible="false" />

    <div class="panel">
        <p class="panel-titulo">Rango de análisis (UTC, máximo 90 días)</p>
        <div class="fila-form">
            <div class="campo">
                <label for="txtDesde">Desde</label>
                <asp:TextBox ID="txtDesde" runat="server" TextMode="DateTimeLocal" />
            </div>
            <div class="campo">
                <label for="txtHasta">Hasta</label>
                <asp:TextBox ID="txtHasta" runat="server" TextMode="DateTimeLocal" />
            </div>
            <asp:Button ID="btnEjecutar" runat="server" Text="Ejecutar análisis" CssClass="btn" OnClick="btnEjecutar_Click" />
        </div>
    </div>

    <div class="panel" id="panelResultado" runat="server" visible="false">
        <p class="panel-titulo">Resultado de la última ejecución</p>
        <div class="tarjetas">
            <div class="tarjeta acento">
                <p class="valor"><asp:Label ID="lblVentanas" runat="server" /></p>
                <p class="etiqueta">Ventanas detectadas</p>
            </div>
            <div class="tarjeta alerta">
                <p class="valor"><asp:Label ID="lblCreadas" runat="server" /></p>
                <p class="etiqueta">Alertas nuevas</p>
            </div>
            <div class="tarjeta exito">
                <p class="valor"><asp:Label ID="lblActualizadas" runat="server" /></p>
                <p class="etiqueta">Alertas actualizadas (sin duplicar)</p>
            </div>
            <div class="tarjeta">
                <p class="valor"><asp:Label ID="lblReglas" runat="server" /></p>
                <p class="etiqueta">Reglas evaluadas / saltadas</p>
            </div>
        </div>
        <h2>Detalle por regla</h2>
        <asp:Repeater ID="rptDetalles" runat="server">
            <HeaderTemplate><ul class="timeline"></HeaderTemplate>
            <ItemTemplate><li><div class="detalle"><%# Container.DataItem %></div></li></ItemTemplate>
            <FooterTemplate></ul></FooterTemplate>
        </asp:Repeater>
    </div>

</asp:Content>
