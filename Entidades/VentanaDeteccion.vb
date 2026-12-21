Namespace Entidades
    ''' <summary>
    ''' Ventana de tiempo detectada por una regla del motor. El DAL la devuelve con los
    ''' eventos que la componen; la BLL construye la huella y la explicación.
    ''' </summary>
    Public Class VentanaDeteccion
        Public Property UsuarioEventos As String
        ''' <summary>Inicio normalizado de la ventana (truncado al minuto): forma parte de la huella.</summary>
        Public Property InicioVentanaUtc As DateTime
        ''' <summary>Última marca de tiempo de la ventana (evento que cierra el grupo).</summary>
        Public Property FinVentanaUtc As DateTime
        ''' <summary>Número de eventos que cumplen la condición dentro de la ventana.</summary>
        Public Property ContadorEventos As Integer
        ''' <summary>Número de IP distintas (regla de actividad inusual); 0 en las demás reglas.</summary>
        Public Property IpsDistintas As Integer
        ''' <summary>IDs de los eventos origen (para AlertaEventos y trazabilidad).</summary>
        Public Property EventosOrigen As List(Of Long)

        Public Sub New()
            EventosOrigen = New List(Of Long)()
        End Sub
    End Class
End Namespace
