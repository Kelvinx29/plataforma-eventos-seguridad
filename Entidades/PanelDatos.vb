Namespace Entidades
    ''' <summary>Tarjetas de resumen del panel: totales del período filtrado.</summary>
    Public Class TarjetasResumen
        Public Property TotalEventosAnalizados As Integer
        Public Property TotalAlertasGeneradas As Integer
        Public Property IncidentesPendientes As Integer
        Public Property TotalIncidentes As Integer
    End Class

    ''' <summary>Serie de datos para un gráfico (Chart.js): etiquetas + valores.</summary>
    Public Class SerieGrafico
        Public Property Titulo As String
        Public Property Etiquetas As List(Of String)
        Public Property Valores As List(Of Integer)

        Public Sub New()
            Etiquetas = New List(Of String)()
            Valores = New List(Of Integer)()
        End Sub

        Public Sub New(titulo As String)
            Me.New()
            Me.Titulo = titulo
        End Sub
    End Class
End Namespace
