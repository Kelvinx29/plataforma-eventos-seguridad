Imports System.Text
Imports lab_1.BLL.Seguridad
Imports lab_1.BLL.Utilidades
Imports lab_1.DAL.Interfaces
Imports lab_1.DAL.Repositorios
Imports lab_1.Entidades

Namespace BLL.Servicios
    ''' <summary>
    ''' Datos del panel de reportes (tarjetas + series para Chart.js) y exportación CSV.
    ''' Todas las consultas usan filtros parametrizados. El CSV se sanitiza contra
    ''' CSV/Formula injection (Validaciones.SanitizarCsv) y se sirve como descarga.
    ''' El Auditor puede ver y exportar (solo lectura) — el servidor no impone nada más
    ''' porque aquí no hay escrituras.
    ''' </summary>
    Public Class ReporteServicio
        Private ReadOnly _reportes As IReporteRepositorio
        Private ReadOnly _eventos As IEventoRepositorio
        Private ReadOnly _incidentes As IIncidenteRepositorio

        Public Sub New()
            Me.New(New ReporteRepositorio(), New EventoRepositorio(), New IncidenteRepositorio())
        End Sub

        Public Sub New(reportes As IReporteRepositorio, eventos As IEventoRepositorio,
                       incidentes As IIncidenteRepositorio)
            _reportes = reportes
            _eventos = eventos
            _incidentes = incidentes
        End Sub

        ''' <summary>Tarjetas de resumen del período filtrado (todos los roles autenticados).</summary>
        Public Function ObtenerTarjetas(filtro As FiltroPanel, usuarioActual As Usuario) As TarjetasResumen
            Autorizador.Exigir(usuarioActual, Permiso.VerPanel)
            ValidarFiltro(filtro)
            Return _reportes.ObtenerTarjetas(filtro)
        End Function

        ''' <summary>Alertas agrupadas por nivel de riesgo (gráfico circular).</summary>
        Public Function AlertasPorNivel(filtro As FiltroPanel, usuarioActual As Usuario) As SerieGrafico
            Autorizador.Exigir(usuarioActual, Permiso.VerPanel)
            ValidarFiltro(filtro)
            Return _reportes.AlertasPorNivel(filtro)
        End Function

        ''' <summary>Top N de tipos de evento más frecuentes (barras).</summary>
        Public Function TopTiposEventos(filtro As FiltroPanel, topN As Integer, usuarioActual As Usuario) As SerieGrafico
            Autorizador.Exigir(usuarioActual, Permiso.VerPanel)
            ValidarFiltro(filtro)
            Return _reportes.TopTiposEventos(filtro, LimitarTop(topN))
        End Function

        ''' <summary>Top N de usuarios con más alertas (barras horizontales).</summary>
        Public Function TopUsuariosAlertas(filtro As FiltroPanel, topN As Integer, usuarioActual As Usuario) As SerieGrafico
            Autorizador.Exigir(usuarioActual, Permiso.VerPanel)
            ValidarFiltro(filtro)
            Return _reportes.TopUsuariosAlertas(filtro, LimitarTop(topN))
        End Function

        ''' <summary>Evolución temporal de incidentes por estado (líneas).</summary>
        Public Function EvolucionIncidentes(filtro As FiltroPanel, usuarioActual As Usuario) As SerieGrafico
            Autorizador.Exigir(usuarioActual, Permiso.VerPanel)
            ValidarFiltro(filtro)
            Return _reportes.EvolucionIncidentes(filtro)
        End Function

        ''' <summary>Total de incidentes con el filtro del panel (tarjeta auxiliar).</summary>
        Public Function TotalIncidentes(filtro As FiltroPanel, usuarioActual As Usuario) As Integer
            Autorizador.Exigir(usuarioActual, Permiso.VerPanel)
            ValidarFiltro(filtro)
            Dim f As New FiltroIncidentes() With {
                .FechaDesdeUtc = filtro.FechaDesdeUtc,
                .FechaHastaUtc = filtro.FechaHastaUtc,
                .Estado = filtro.EstadoIncidente,
                .TamanoPagina = 1}
            Return _incidentes.Listar(f).TotalRegistros
        End Function

        ''' <summary>
        ''' Exporta los eventos filtrados a CSV (texto con BOM UTF-8 para Excel).
        ''' Cada celda pasa por SanitizarCsv (defensa CSV injection). El contenido
        ''' se devuelve como String; la página lo escribe como descarga.
        ''' </summary>
        Public Function ExportarEventosCsv(filtro As FiltroEventos, usuarioActual As Usuario) As String
            Autorizador.Exigir(usuarioActual, Permiso.ExportarCsv)
            If filtro.TamanoPagina < 1 OrElse filtro.TamanoPagina > 10000 Then filtro.TamanoPagina = 10000
            If filtro.Pagina < 1 Then filtro.Pagina = 1

            Dim pagina As ResultadoPaginado(Of EventoSeguridad) = _eventos.Listar(filtro)
            Dim sb As New StringBuilder()
            sb.AppendLine("FechaHoraUtc;Usuario;TipoEvento;Recurso;IP;Resultado;Descripcion")
            For Each ev In pagina.Elementos
                sb.AppendLine(String.Join(";",
                    Celda(ev.FechaHoraUtc.ToString("yyyy-MM-ddTHH:mm:ssZ")),
                    Celda(ev.UsuarioEventos),
                    Celda(ev.TipoEventoNombre),
                    Celda(ev.RecursoNombre),
                    Celda(ev.IpOrigen),
                    Celda(ev.Resultado),
                    Celda(ev.Descripcion)))
            Next
            Return sb.ToString()
        End Function

        ' ============================ AYUDAS ============================

        Private Shared Function Celda(valor As String) As String
            Return Validaciones.SanitizarCsv(valor)
        End Function

        Private Shared Function LimitarTop(topN As Integer) As Integer
            If topN < 1 Then Return 5
            If topN > 20 Then Return 20
            Return topN
        End Function

        Private Shared Sub ValidarFiltro(filtro As FiltroPanel)
            If filtro Is Nothing Then Throw New ExcepcionServicio("El filtro es obligatorio.")
            Dim errorRango = Validaciones.ValidarRangoFechas(filtro.FechaDesdeUtc, filtro.FechaHastaUtc)
            If errorRango IsNot Nothing Then Throw New ExcepcionServicio(errorRango)
        End Sub
    End Class
End Namespace
