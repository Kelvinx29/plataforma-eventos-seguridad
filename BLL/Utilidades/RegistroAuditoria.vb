Imports lab_1.DAL.Repositorios
Imports lab_1.Entidades

Namespace BLL.Utilidades
    ''' <summary>
    ''' Escritura centralizada de la bitácora dbo.AuditoriaSistema (solo inserción).
    ''' Registra SIEMPRE: logins, denegaciones, CRUD, cambios de parámetros (valor
    ''' anterior/nuevo en Detalle), cargas, análisis y cambios de estado de incidentes.
    ''' NUNCA registra contraseñas, hashes ni tokens. Nunca lanza excepción al flujo
    ''' principal (si la auditoría falla, se intenta dejar traza en RegistroErrores).
    ''' </summary>
    Public NotInheritable Class RegistroAuditoria
        Private Sub New()
        End Sub

        ''' <summary>Registra en la bitácora. Con cn+tx participa en la transacción del análisis.</summary>
        Public Shared Sub Escribir(usuario As String, ip As String, accion As String,
                                   entidad As String, detalle As String, resultado As String,
                                   Optional cn As System.Data.SqlClient.SqlConnection = Nothing,
                                   Optional tx As System.Data.SqlClient.SqlTransaction = Nothing)
            Try
                Dim repo As New AuditoriaRepositorio()
                repo.Insertar(New Auditoria() With {
                    .Usuario = usuario,
                    .Ip = If(String.IsNullOrEmpty(ip), "0.0.0.0", ip),
                    .Accion = accion,
                    .Entidad = entidad,
                    .Detalle = Truncar(If(detalle, "(sin detalle)"), 1000),
                    .Resultado = resultado}, cn, tx)
            Catch ex As Exception
                Try
                    RegistroErrores.Registrar(ex, "RegistroAuditoria.Escribir", Nothing, usuario)
                Catch
                    ' Silencio deliberado: la auditoría jamás debe tumbar la operación principal.
                End Try
            End Try
        End Sub

        Public Shared Sub Denegado(usuario As String, ip As String, recurso As String, detalle As String)
            Escribir(usuario, ip, ConstantesDominio.AudAccesoDenegado, recurso, detalle,
                     ConstantesDominio.AuditoriaDenegado)
        End Sub

        Private Shared Function Truncar(texto As String, maximo As Integer) As String
            If texto Is Nothing Then Return Nothing
            Return If(texto.Length <= maximo, texto, texto.Substring(0, maximo))
        End Function
    End Class
End Namespace
