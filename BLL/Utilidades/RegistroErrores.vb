Imports System.Data.SqlClient
Imports System.IO
Imports System.Text
Imports lab_1.DAL
Imports lab_1.Entidades

Namespace BLL.Utilidades
    ''' <summary>
    ''' Registro de errores técnicos con código de correlación ERR-xxxxxx.
    ''' Flujo: 1) intenta guardar en dbo.ErroresSistema; 2) si la BD no responde,
    ''' escribe en App_Data\log_errores.txt (bloqueado por IIS para peticiones HTTP);
    ''' 3) devuelve SOLO el código para el usuario. Nunca expone stack traces ni SQL.
    ''' </summary>
    Public NotInheritable Class RegistroErrores
        Private Sub New()
        End Sub

        ''' <summary>Registra la excepción y devuelve el código ERR-xxxxxx para la UI.</summary>
        Public Shared Function Registrar(ex As Exception, ubicacion As String,
                                         Optional pagina As String = Nothing,
                                         Optional usuario As String = Nothing) As String
            Dim codigo As String = GenerarCodigo()

            ' 1) Intento en BD (no transaccional: si falla, seguimos con el archivo).
            Try
                Using cn As SqlConnection = Conexion.Abrir()
                    Using cmd As New SqlClient.SqlCommand(
                        "INSERT INTO dbo.ErroresSistema (CodigoCorrelacion, Mensaje, Ubicacion, Pagina, Usuario) " &
                        "VALUES (@Codigo, @Mensaje, @Ubicacion, @Pagina, @Usuario);", cn)
                        cmd.CommandTimeout = 15
                        cmd.Parameters.Add("@Codigo", SqlDbType.Char, 9).Value = codigo
                        cmd.Parameters.Add("@Mensaje", SqlDbType.NVarChar, 2000).Value =
                            Truncar(DescripcionExcepcion(ex), 2000)
                        cmd.Parameters.Add("@Ubicacion", SqlDbType.NVarChar, 300).Value = Truncar(ubicacion, 300)
                        cmd.Parameters.Add("@Pagina", SqlDbType.NVarChar, 200).Value =
                            If(pagina Is Nothing, CObj(DBNull.Value), Truncar(pagina, 200))
                        cmd.Parameters.Add("@Usuario", SqlDbType.NVarChar, 50).Value =
                            If(usuario Is Nothing, CObj(DBNull.Value), Truncar(usuario, 50))
                        cmd.ExecuteNonQuery()
                    End Using
                End Using
            Catch bdEx As Exception
                ' 2) Respaldo local fuera del alcance de descargas (IIS bloquea App_Data).
                Try
                    Dim ruta As String = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data", "log_errores.txt")
                    Dim linea As String =
                        DateTime.UtcNow.ToString("o") & " | " & codigo & " | " & ubicacion & " | " &
                        DescripcionExcepcion(ex) & " | (fallo registro BD: " & bdEx.Message & ")" &
                        Environment.NewLine & ex.StackTrace & Environment.NewLine & "---" & Environment.NewLine
                    File.AppendAllText(ruta, linea, Encoding.UTF8)
                Catch
                    ' Último recurso: no propagar; el usuario igual recibirá su código.
                End Try
            End Try
            Return codigo
        End Function

        ''' <summary>Desenvuelve excepciones anidadas (p. ej. HttpUnhandledException → causa real).</summary>
        Private Shared Function DescripcionExcepcion(ex As Exception) As String
            Dim actual As Exception = ex
            While actual.InnerException IsNot Nothing
                actual = actual.InnerException
            End While
            Return actual.GetType().Name & ": " & actual.Message
        End Function

        Private Shared Function GenerarCodigo() As String
            Dim bytes(2) As Byte
            Using rng As New Security.Cryptography.RNGCryptoServiceProvider()
                rng.GetBytes(bytes)
            End Using
            Return "ERR-" & BitConverter.ToString(bytes).Replace("-", "")
        End Function

        Private Shared Function Truncar(texto As String, maximo As Integer) As String
            If texto Is Nothing Then Return Nothing
            Return If(texto.Length <= maximo, texto, texto.Substring(0, maximo))
        End Function
    End Class
End Namespace
