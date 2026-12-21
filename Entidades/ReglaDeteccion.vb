Namespace Entidades
    ''' <summary>Regla del motor de detección con sus parámetros configurables (dbo.ReglasDeteccion).</summary>
    Public Class ReglaDeteccion
        Public Property ReglaId As Integer
        Public Property Codigo As String
        Public Property Nombre As String
        Public Property Descripcion As String
        Public Property Activa As Boolean
        ''' <summary>Mínimo de ocurrencias para alertar (reglas 1/2/4/5).</summary>
        Public Property Umbral As Integer?
        ''' <summary>Minutos de la ventana deslizante (reglas 1/2).</summary>
        Public Property VentanaMinutos As Integer?
        ''' <summary>Sensibilidad mínima del recurso para la regla de horario (1-5).</summary>
        Public Property SensibilidadMinima As Integer?
        ''' <summary>Apertura del horario laboral permitido en UTC (regla de horario).</summary>
        Public Property HorarioInicioUtc As TimeSpan?
        Public Property HorarioFinUtc As TimeSpan?
        ''' <summary>Días laborables permitidos: "1,2,3,4,5" (1 = lunes).</summary>
        Public Property DiasLaborables As String
        Public Property FechaModificacionUtc As DateTime
    End Class
End Namespace
