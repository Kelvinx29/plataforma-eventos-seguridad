Namespace Entidades
    ''' <summary>Incidente de seguridad (dbo.Incidentes). Concurrencia optimista vía RowVer.</summary>
    Public Class Incidente
        Public Property IncidenteId As Integer
        ''' <summary>Código único generado: INC-AAAA-000001.</summary>
        Public Property CodigoIncidente As String
        Public Property AlertaId As Long
        Public Property AlertaDescripcion As String
        Public Property FechaCreacionUtc As DateTime
        ''' <summary>Prioridad heredada del nivel de riesgo de la alerta (Baja/Media/Alta/Crítica).</summary>
        Public Property Prioridad As String
        Public Property AnalistaId As Integer
        Public Property AnalistaNombre As String
        Public Property Estado As String
        Public Property AccionesRealizadas As String
        Public Property FechaCierreUtc As DateTime?
        ''' <summary>Obligatoria al marcar Falso positivo; trazabilidad de la reclasificación.</summary>
        Public Property JustificacionCierre As String
        ''' <summary>Token de concurrencia optimista (ROWVERSION de SQL Server).</summary>
        Public Property RowVer As Byte()
        ''' <summary>Línea de tiempo completa (eventos → alerta → cambios de estado → cierre).</summary>
        Public Property Historial As List(Of HistorialIncidente)

        Public Sub New()
            Historial = New List(Of HistorialIncidente)()
        End Sub
    End Class
End Namespace
