<%@ Page Title="Panel" Language="VB" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Default.aspx.vb" Inherits="lab_1._Default" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <h1>Panel de seguridad</h1>
    <p class="subtitulo">Resumen de actividad del período. Todas las fechas en UTC.</p>

    <asp:Label ID="lblMensaje" runat="server" Visible="false" />

    <div class="panel">
        <p class="panel-titulo">Filtro temporal</p>
        <div class="fila-form">
            <div class="campo">
                <label for="txtDesde">Desde (UTC)</label>
                <asp:TextBox ID="txtDesde" runat="server" TextMode="Date" />
            </div>
            <div class="campo">
                <label for="txtHasta">Hasta (UTC)</label>
                <asp:TextBox ID="txtHasta" runat="server" TextMode="Date" />
            </div>
            <asp:Button ID="btnAplicar" runat="server" Text="Aplicar" CssClass="btn" />
            <asp:Button ID="btnUltimos7" runat="server" Text="Últimos 7 días" CssClass="btn btn-secundario" />
            <asp:Button ID="btnTodo" runat="server" Text="Todo" CssClass="btn btn-secundario" />
        </div>
    </div>

    <div class="tarjetas">
        <div class="tarjeta acento">
            <p class="valor"><asp:Label ID="lblTotalEventos" runat="server" Text="0" /></p>
            <p class="etiqueta">Eventos analizados</p>
        </div>
        <div class="tarjeta alerta">
            <p class="valor"><asp:Label ID="lblTotalAlertas" runat="server" Text="0" /></p>
            <p class="etiqueta">Alertas generadas</p>
        </div>
        <div class="tarjeta critico">
            <p class="valor"><asp:Label ID="lblPendientes" runat="server" Text="0" /></p>
            <p class="etiqueta">Incidentes pendientes</p>
        </div>
        <div class="tarjeta exito">
            <p class="valor"><asp:Label ID="lblTotalIncidentes" runat="server" Text="0" /></p>
            <p class="etiqueta">Incidentes totales</p>
        </div>
    </div>

    <div class="graficos">
        <div class="panel">
            <p class="panel-titulo">Alertas por nivel de riesgo</p>
            <div class="canvas-caja"><canvas id="cvNivel"></canvas></div>
        </div>
        <div class="panel">
            <p class="panel-titulo">Tipos de evento más frecuentes</p>
            <div class="canvas-caja"><canvas id="cvTipos"></canvas></div>
        </div>
        <div class="panel">
            <p class="panel-titulo">Usuarios con más alertas</p>
            <div class="canvas-caja"><canvas id="cvUsuarios"></canvas></div>
        </div>
        <div class="panel">
            <p class="panel-titulo">Evolución de incidentes</p>
            <div class="canvas-caja"><canvas id="cvEvolucion"></canvas></div>
        </div>
    </div>

    <%-- Datos de los gráficos como JSON serializado en servidor (Chart.js local, sin CDN). --%>
    <script type="text/javascript">
        var datosNivel = <%=datosNivel%>;
        var datosTipos = <%=datosTipos%>;
        var datosUsuarios = <%=datosUsuarios%>;
        var datosEvolucion = <%=datosEvolucion%>;

        (function () {
            var coloresNivel = { 'Bajo': '#3fb950', 'Medio': '#d29922', 'Alto': '#f85149', 'Crítico': '#ff7b72' };

            new Chart(document.getElementById('cvNivel'), {
                type: 'doughnut',
                data: {
                    labels: datosNivel.Etiquetas,
                    datasets: [{
                        data: datosNivel.Valores,
                        backgroundColor: datosNivel.Etiquetas.map(function (e) { return coloresNivel[e] || '#58a6ff'; }),
                        borderColor: '#161b22', borderWidth: 2
                    }]
                },
                options: { responsive: true, maintainAspectRatio: false, plugins: { legend: { position: 'bottom', labels: { color: '#8b949e' } } } }
            });

            new Chart(document.getElementById('cvTipos'), {
                type: 'bar',
                data: {
                    labels: datosTipos.Etiquetas,
                    datasets: [{ label: 'Eventos', data: datosTipos.Valores, backgroundColor: '#58a6ff', borderRadius: 4 }]
                },
                options: {
                    indexAxis: 'y', responsive: true, maintainAspectRatio: false,
                    plugins: { legend: { display: false } },
                    scales: {
                        x: { ticks: { color: '#8b949e' }, grid: { color: '#30363d' } },
                        y: { ticks: { color: '#8b949e' }, grid: { color: '#30363d' } }
                    }
                }
            });

            new Chart(document.getElementById('cvUsuarios'), {
                type: 'bar',
                data: {
                    labels: datosUsuarios.Etiquetas,
                    datasets: [{ label: 'Alertas', data: datosUsuarios.Valores, backgroundColor: '#d29922', borderRadius: 4 }]
                },
                options: {
                    indexAxis: 'y', responsive: true, maintainAspectRatio: false,
                    plugins: { legend: { display: false } },
                    scales: {
                        x: { ticks: { color: '#8b949e' }, grid: { color: '#30363d' } },
                        y: { ticks: { color: '#8b949e' }, grid: { color: '#30363d' } }
                    }
                }
            });

            new Chart(document.getElementById('cvEvolucion'), {
                type: 'line',
                data: {
                    labels: datosEvolucion.Etiquetas,
                    datasets: [{ label: 'Incidentes', data: datosEvolucion.Valores, borderColor: '#3fb950', backgroundColor: 'rgba(63,185,80,.15)', fill: true, tension: 0.25 }]
                },
                options: {
                    responsive: true, maintainAspectRatio: false,
                    plugins: { legend: { display: false } },
                    scales: {
                        x: { ticks: { color: '#8b949e' }, grid: { color: '#30363d' } },
                        y: { ticks: { color: '#8b949e', precision: 0 }, grid: { color: '#30363d' } }
                    }
                }
            });
        })();
    </script>

</asp:Content>
