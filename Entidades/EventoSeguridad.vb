Namespace Entidades
    ''' <summary>Evento de seguridad simulado (dbo.EventosSeguridad). Todas las fechas en UTC.</summary>
    Public Class EventoSeguridad
        Public Property EventoId As Long
        ''' <summary>Marca de tiempo UTC del evento (no puede ser futura ni mayor a 2 años de antigüedad).</summary>
        Public Property FechaHoraUtc As DateTime
        ''' <summary>Identificador simulado del actor; no implica que exista como usuario de la aplicación.</summary>
        Public Property UsuarioEventos As String
        Public Property TipoEventoId As Integer
        Public Property TipoEventoNombre As String
        Public Property GravedadBase As Integer
        Public Property RecursoId As Integer?
        Public Property RecursoNombre As String
        Public Property SensibilidadRecurso As Integer?
        Public Property IpOrigen As String
        Public Property Resultado As String
        Public Property Descripcion As String
        Public Property FechaRegistroUtc As DateTime
    End Class
End Namespace
