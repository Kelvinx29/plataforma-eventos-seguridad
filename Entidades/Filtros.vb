Namespace Entidades
    ''' <summary>Filtros de consulta de eventos; todo se traduce a parámetros SQL (nunca concatenación).</summary>
    Public Class FiltroEventos
        ''' <summary>Rango temporal UTC; ambos opcionales. Si existen, FechaDesde ≤ FechaHasta se valida en BLL/UI.</summary>
        Public Property FechaDesdeUtc As DateTime?
        Public Property FechaHastaUtc As DateTime?
        Public Property UsuarioEventos As String
        Public Property TipoEventoId As Integer?
        Public Property Resultado As String
        Public Property Pagina As Integer = 1
        Public Property TamanoPagina As Integer = 20
    End Class

    ''' <summary>Filtros de consulta de alertas.</summary>
    Public Class FiltroAlertas
        Public Property FechaDesdeUtc As DateTime?
        Public Property FechaHastaUtc As DateTime?
        Public Property UsuarioEventos As String
        Public Property NivelRiesgo As String
        Public Property Estado As String
        Public Property Pagina As Integer = 1
        Public Property TamanoPagina As Integer = 20
    End Class

    ''' <summary>Filtros de consulta de incidentes. AnalistaId = Nothing trae todos (permiso VerTodosIncidentes).</summary>
    Public Class FiltroIncidentes
        Public Property FechaDesdeUtc As DateTime?
        Public Property FechaHastaUtc As DateTime?
        Public Property Estado As String
        Public Property AnalistaId As Integer?
        Public Property Pagina As Integer = 1
        Public Property TamanoPagina As Integer = 20
    End Class

    ''' <summary>Filtros de la bitácora de auditoría.</summary>
    Public Class FiltroAuditoria
        Public Property FechaDesdeUtc As DateTime?
        Public Property FechaHastaUtc As DateTime?
        Public Property Usuario As String
        Public Property Accion As String
        Public Property Pagina As Integer = 1
        Public Property TamanoPagina As Integer = 20
    End Class

    ''' <summary>Filtros del panel de reportes (tarjetas + gráficos).</summary>
    Public Class FiltroPanel
        Public Property FechaDesdeUtc As DateTime?
        Public Property FechaHastaUtc As DateTime?
        Public Property UsuarioEventos As String
        Public Property TipoEventoId As Integer?
        Public Property NivelRiesgo As String
        Public Property EstadoIncidente As String
    End Class
End Namespace
