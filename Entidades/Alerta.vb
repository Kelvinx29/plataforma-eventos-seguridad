Namespace Entidades
    ''' <summary>Alerta generada por el motor de detección (dbo.Alertas).</summary>
    Public Class Alerta
        Public Property AlertaId As Long
        ''' <summary>SHA256(ReglaId|Usuario|ventana normalizada) en bytes; UNIQUE en BD (anti-duplicados).</summary>
        Public Property HuellaAlerta As Byte()
        Public Property ReglaId As Integer
        Public Property ReglaCodigo As String
        Public Property ReglaNombre As String
        Public Property UsuarioEventos As String
        Public Property NivelRiesgo As String
        Public Property Puntaje As Integer
        Public Property Estado As String
        Public Property ContadorEventos As Integer
        Public Property PrimeraFechaUtc As DateTime
        Public Property UltimaFechaUtc As DateTime
        Public Property FechaCreacionUtc As DateTime
        ''' <summary>Explicación en texto legible ("Se activó la regla X porque...").</summary>
        Public Property Explicacion As String
        ''' <summary>Desglose por factor del puntaje: claves Gravedad/Frecuencia/Sensibilidad/Reincidencia/IncidentesAbiertos.</summary>
        Public Property DesgloseFactores As String
        ''' <summary>IDs de los eventos origen de la alerta (poblados desde AlertaEventos al consultar el detalle).</summary>
        Public Property EventosOrigenIds As List(Of Long)
        ''' <summary>Reglas activadas por esta alerta con su explicación (pobladas desde AlertaReglas).</summary>
        Public Property ReglasActivadas As List(Of ReglaActivada)

        Public Sub New()
            EventosOrigenIds = New List(Of Long)()
            ReglasActivadas = New List(Of ReglaActivada)()
        End Sub
    End Class

    ''' <summary>Registro de la tabla de unión AlertaReglas (qué reglas se activaron y por qué).</summary>
    Public Class ReglaActivada
        Public Property AlertaReglaId As Long
        Public Property AlertaId As Long
        Public Property ReglaId As Integer
        Public Property ReglaNombre As String
        Public Property Explicacion As String
        Public Property FechaActivacionUtc As DateTime
    End Class
End Namespace
