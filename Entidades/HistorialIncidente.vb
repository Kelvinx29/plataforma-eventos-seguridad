Namespace Entidades
    ''' <summary>Cambio registrado en la línea de tiempo de un incidente (dbo.HistorialIncidentes).</summary>
    Public Class HistorialIncidente
        Public Property HistorialId As Long
        Public Property IncidenteId As Integer
        ''' <summary>Nothing en el registro de creación.</summary>
        Public Property EstadoAnterior As String
        Public Property EstadoNuevo As String
        Public Property UsuarioId As Integer
        Public Property UsuarioNombre As String
        Public Property FechaUtc As DateTime
        ''' <summary>Creación | CambioEstado | Reclasificación | Reapertura.</summary>
        Public Property Accion As String
        Public Property Comentario As String
    End Class
End Namespace
