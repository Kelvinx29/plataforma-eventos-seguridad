Imports System.Configuration
Imports System.Data.SqlClient

Namespace DAL
    ''' <summary>
    ''' Fábrica de conexiones a SQL Server. La cadena NUNCA está en el código:
    ''' se lee de Web.config (sección connectionStrings, nombre "SeguridadDB").
    ''' Autenticación de Windows (Integrated Security=True) para el entorno de laboratorio.
    ''' </summary>
    Public NotInheritable Class Conexion
        Private Sub New()
        End Sub

        ''' <summary>Nombre de la cadena de conexión esperada en Web.config.</summary>
        Public Const NombreCadena As String = "SeguridadDB"

        ''' <summary>Devuelve la cadena de conexión o lanza una excepción clara si falta.</summary>
        Public Shared Function ObtenerCadena() As String
            Dim cs As ConnectionStringSettings = ConfigurationManager.ConnectionStrings(NombreCadena)
            If cs Is Nothing OrElse String.IsNullOrWhiteSpace(cs.ConnectionString) Then
                Throw New InvalidOperationException(
                    "Falta la cadena de conexión '" & NombreCadena & "' en Web.config (sección connectionStrings).")
            End If
            Return cs.ConnectionString
        End Function

        ''' <summary>Crea (sin abrir) una SqlConnection con la cadena configurada.</summary>
        Public Shared Function Crear() As SqlConnection
            Return New SqlConnection(ObtenerCadena())
        End Function

        ''' <summary>Abre y devuelve una conexión lista para usar (el llamador debe liberarla con Using).</summary>
        Public Shared Function Abrir() As SqlConnection
            Dim cn As New SqlConnection(ObtenerCadena())
            Try
                cn.Open()
                Return cn
            Catch
                cn.Dispose()
                Throw
            End Try
        End Function
    End Class
End Namespace
