Imports System.Data
Imports System.Data.SqlClient
Imports lab_1.DAL.Interfaces
Imports lab_1.Entidades

Namespace DAL.Repositorios
    ''' <summary>
    ''' Bitácora de auditoría: SOLO inserción (el trigger Trg_AuditoriaSistema_BloquearModificacion
    ''' impide UPDATE/DELETE a nivel de base de datos). Nunca registra contraseñas ni tokens.
    ''' </summary>
    Public Class AuditoriaRepositorio
        Implements IAuditoriaRepositorio

        Public Sub Insertar(auditoria As Auditoria,
                            Optional cn As SqlConnection = Nothing,
                            Optional tx As SqlTransaction = Nothing) Implements IAuditoriaRepositorio.Insertar
            Dim propia As Boolean = cn Is Nothing
            If propia Then cn = Conexion.Abrir()
            Try
                Using cmd As New SqlCommand(
                    "INSERT INTO dbo.AuditoriaSistema (Usuario, Ip, Accion, Entidad, Detalle, Resultado) " &
                    "VALUES (@Usuario, @Ip, @Accion, @Entidad, @Detalle, @Resultado);", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    If tx IsNot Nothing Then cmd.Transaction = tx
                    Dim pUsuario As SqlParameter = cmd.Parameters.Add("@Usuario", SqlDbType.NVarChar, 50)
                    If String.IsNullOrEmpty(auditoria.Usuario) Then
                        pUsuario.Value = DBNull.Value
                    Else
                        pUsuario.Value = auditoria.Usuario
                    End If
                    cmd.Parameters.Add("@Ip", SqlDbType.VarChar, 15).Value =
                        If(String.IsNullOrEmpty(auditoria.Ip), "0.0.0.0", auditoria.Ip)
                    cmd.Parameters.Add("@Accion", SqlDbType.NVarChar, 50).Value = auditoria.Accion
                    cmd.Parameters.Add("@Entidad", SqlDbType.NVarChar, 50).Value = auditoria.Entidad
                    cmd.Parameters.Add("@Detalle", SqlDbType.NVarChar, 1000).Value = auditoria.Detalle
                    cmd.Parameters.Add("@Resultado", SqlDbType.NVarChar, 20).Value = auditoria.Resultado
                    cmd.ExecuteNonQuery()
                End Using
            Finally
                If propia Then cn.Dispose()
            End Try
        End Sub

        Public Function Listar(filtro As FiltroAuditoria) As ResultadoPaginado(Of Auditoria) Implements IAuditoriaRepositorio.Listar
            ' Filtros 100% parametrizados: los NULL desactivan cada condición (sin dinamizar SQL).
            Dim sqlBase As String =
                "FROM dbo.AuditoriaSistema a " &
                "WHERE (@FechaDesde IS NULL OR a.FechaUtc >= @FechaDesde) " &
                "  AND (@FechaHasta IS NULL OR a.FechaUtc <= @FechaHasta) " &
                "  AND (@Usuario IS NULL OR a.Usuario = @Usuario) " &
                "  AND (@Accion IS NULL OR a.Accion = @Accion) "
            Using cn As SqlConnection = Conexion.Abrir()
                Dim total As Integer
                Using cmdTotal As New SqlCommand("SELECT COUNT(1) " & sqlBase, cn)
                    cmdTotal.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    AgregarParametrosFiltro(cmdTotal, filtro)
                    total = CInt(cmdTotal.ExecuteScalar())
                End Using

                Dim elementos As New List(Of Auditoria)()
                If total > 0 Then
                    Dim offset As Integer = (Math.Max(1, filtro.Pagina) - 1) * filtro.TamanoPagina
                    Using cmd As New SqlCommand(
                        "SELECT a.AuditoriaId, a.Usuario, a.Ip, a.Accion, a.Entidad, a.Detalle, a.Resultado, a.FechaUtc " &
                        sqlBase &
                        "ORDER BY a.FechaUtc DESC, a.AuditoriaId DESC " &
                        "OFFSET @Offset ROWS FETCH NEXT @Tamano ROWS ONLY;", cn)
                        cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                        AgregarParametrosFiltro(cmd, filtro)
                        cmd.Parameters.Add("@Offset", SqlDbType.Int).Value = offset
                        cmd.Parameters.Add("@Tamano", SqlDbType.Int).Value = filtro.TamanoPagina
                        Using rd As SqlDataReader = cmd.ExecuteReader()
                            While rd.Read()
                                Dim a As New Auditoria() With {
                                    .AuditoriaId = rd.GetInt64(0),
                                    .Usuario = If(rd.IsDBNull(1), Nothing, rd.GetString(1)),
                                    .Ip = rd.GetString(2), .Accion = rd.GetString(3),
                                    .Entidad = rd.GetString(4), .Detalle = rd.GetString(5),
                                    .Resultado = rd.GetString(6), .FechaUtc = rd.GetDateTime(7)}
                                elementos.Add(a)
                            End While
                        End Using
                    End Using
                End If
                Return New ResultadoPaginado(Of Auditoria)(elementos, total, filtro.Pagina, filtro.TamanoPagina)
            End Using
        End Function

        Private Shared Sub AgregarParametrosFiltro(cmd As SqlCommand, filtro As FiltroAuditoria)
            cmd.Parameters.Add("@FechaDesde", SqlDbType.DateTime2).Value =
                If(filtro.FechaDesdeUtc.HasValue, CObj(filtro.FechaDesdeUtc.Value), DBNull.Value)
            cmd.Parameters.Add("@FechaHasta", SqlDbType.DateTime2).Value =
                If(filtro.FechaHastaUtc.HasValue, CObj(filtro.FechaHastaUtc.Value), DBNull.Value)
            cmd.Parameters.Add("@Usuario", SqlDbType.NVarChar, 50).Value =
                If(String.IsNullOrWhiteSpace(filtro.Usuario), CObj(DBNull.Value), filtro.Usuario.Trim())
            cmd.Parameters.Add("@Accion", SqlDbType.NVarChar, 50).Value =
                If(String.IsNullOrWhiteSpace(filtro.Accion), CObj(DBNull.Value), filtro.Accion.Trim())
        End Sub
    End Class
End Namespace
