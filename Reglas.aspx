<%@ Page Title="Reglas y parámetros" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Reglas.aspx.vb" Inherits="lab_1.ReglasPage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <h1>Reglas y parámetros</h1>
    <p class="subtitulo">Configuración del motor de detección (solo Administrador). Los cambios se auditan con valor anterior/nuevo y aplican al próximo análisis.</p>

    <asp:Label ID="lblMensaje" runat="server" Visible="false" />

    <div class="panel">
        <p class="panel-titulo">Reglas de detección</p>
        <asp:GridView ID="gvReglas" runat="server" CssClass="tabla-oscuro grid-asp" AutoGenerateColumns="false"
            OnSelectedIndexChanged="gvReglas_SelectedIndexChanged" DataKeyNames="ReglaId"
            EmptyDataText="No hay reglas configuradas.">
            <Columns>
                <asp:BoundField DataField="Codigo" HeaderText="Código" />
                <asp:BoundField DataField="Nombre" HeaderText="Nombre" />
                <asp:TemplateField HeaderText="Activa">
                    <ItemTemplate><%# If(CBool(Eval("Activa")), "Sí", "No") %></ItemTemplate>
                </asp:TemplateField>
                <asp:BoundField DataField="Umbral" HeaderText="Umbral" ItemStyle-CssClass="num" />
                <asp:BoundField DataField="VentanaMinutos" HeaderText="Ventana (min)" ItemStyle-CssClass="num" />
                <asp:BoundField DataField="SensibilidadMinima" HeaderText="Sens. mín." ItemStyle-CssClass="num" />
                <asp:BoundField DataField="DiasLaborables" HeaderText="Días laborables" />
                <asp:CommandField SelectText="Editar" ShowSelectButton="true" />
            </Columns>
        </asp:GridView>
    </div>

    <div class="panel" id="panelEditar" runat="server" visible="false">
        <p class="panel-titulo">Editar regla: <asp:Label ID="lblRegla" runat="server" /></p>
        <div class="fila-form">
            <div class="campo">
                <label for="chkActiva">Activa</label>
                <asp:CheckBox ID="chkActiva" runat="server" />
            </div>
            <div class="campo">
                <label for="txtUmbral">Umbral (2-100)</label>
                <asp:TextBox ID="txtUmbral" runat="server" TextMode="Number" />
            </div>
            <div class="campo">
                <label for="txtVentana">Ventana (min, 1-240)</label>
                <asp:TextBox ID="txtVentana" runat="server" TextMode="Number" />
            </div>
            <div class="campo">
                <label for="txtSensibilidad">Sensibilidad mín. (1-5)</label>
                <asp:TextBox ID="txtSensibilidad" runat="server" TextMode="Number" />
            </div>
            <div class="campo">
                <label for="txtHorarioInicio">Horario inicio (UTC, HH:mm)</label>
                <asp:TextBox ID="txtHorarioInicio" runat="server" placeholder="08:00" />
            </div>
            <div class="campo">
                <label for="txtHorarioFin">Horario fin (UTC, HH:mm)</label>
                <asp:TextBox ID="txtHorarioFin" runat="server" placeholder="18:00" />
            </div>
            <div class="campo">
                <label for="txtDias">Días laborables (1-7, 1=lunes)</label>
                <asp:TextBox ID="txtDias" runat="server" placeholder="1,2,3,4,5" />
            </div>
            <asp:Button ID="btnGuardarRegla" runat="server" Text="Guardar regla" CssClass="btn" OnClick="btnGuardarRegla_Click" />
        </div>
    </div>

    <div class="panel">
        <p class="panel-titulo">Parámetros del sistema</p>
        <asp:GridView ID="gvParametros" runat="server" CssClass="tabla-oscuro grid-asp" AutoGenerateColumns="false"
            DataKeyNames="Clave">
            <Columns>
                <asp:BoundField DataField="Clave" HeaderText="Clave" />
                <asp:TemplateField HeaderText="Valor">
                    <ItemTemplate>
                        <asp:TextBox ID="txtValor" runat="server" Text='<%# Eval("Valor") %>' MaxLength="200" />
                    </ItemTemplate>
                </asp:TemplateField>
                <asp:BoundField DataField="Descripcion" HeaderText="Descripción" />
            </Columns>
        </asp:GridView>
        <asp:Button ID="btnGuardarParametros" runat="server" Text="Guardar parámetros modificados" CssClass="btn" style="margin-top: 0.8rem;" OnClick="btnGuardarParametros_Click" />
    </div>

</asp:Content>
