Imports System.Data
Imports System.Data.SqlClient
Imports lab_1.DAL.Interfaces
Imports lab_1.Entidades

Namespace DAL.Repositorios
    ''' <summary>
    ''' Repositorio de incidentes. Puntos críticos:
    '''   - Código INC-AAAA-000001: UPDATE atómico sobre ContadoresIncidentes con OUTPUT
    '''     dentro de la transacción del INSERT (sin carreras aunque dos sesiones creen a la vez;
    '''     el índice UNIQUE de respaldo la resuelve con reintento en BLL).
    '''   - Concurrencia optimista: ActualizarEstado/ActualizarAnalista exigen que RowVer
    '''     coincida; si otro usuario modificó primero, devuelven False (la UI informa sin sobrescribir).
    '''   - Historial e historial se escriben en la MISMA transacción que el UPDATE del estado.
    ''' </summary>
    Public Class IncidenteRepositorio
        Implements IIncidenteRepositorio

        Private Const Columnas As String =
            "i.IncidenteId, i.CodigoIncidente, i.AlertaId, i.FechaCreacionUtc, i.Prioridad, " &
            "i.AnalistaId, u.NombreUsuario, i.Estado, i.AccionesRealizadas, i.FechaCierreUtc, " &
            "i.JustificacionCierre, i.RowVer"

        Private Shared Function Mapear(rd As SqlDataReader) As Incidente
            Dim inc As New Incidente() With {
                .IncidenteId = rd.GetInt32(0),
                .CodigoIncidente = rd.GetString(1),
                .AlertaId = rd.GetInt64(2),
                .FechaCreacionUtc = rd.GetDateTime(3),
                .Prioridad = rd.GetString(4),
                .AnalistaId = rd.GetInt32(5),
                .AnalistaNombre = rd.GetString(6),
                .Estado = rd.GetString(7),
                .AccionesRealizadas = rd.GetString(8)
            }
            If Not rd.IsDBNull(9) Then inc.FechaCierreUtc = rd.GetDateTime(9)
            If Not rd.IsDBNull(10) Then inc.JustificacionCierre = rd.GetString(10)
            inc.RowVer = CType(rd.GetValue(11), Byte())
            Return inc
        End Function

        ''' <summary>Reserva atómica del siguiente código anual; debe correr dentro de la transacción del alta.</summary>
        Public Function ObtenerSiguienteCodigo(anio As Integer,
                                               Optional cn As SqlConnection = Nothing,
                                               Optional tx As SqlTransaction = Nothing) As String Implements IIncidenteRepositorio.ObtenerSiguienteCodigo
            Dim propia As Boolean = cn Is Nothing
            If propia Then cn = Conexion.Abrir()
            Try
                Dim siguiente As Integer
                ' Garantiza la fila del año (si no existe la crea) y reserva el valor en un solo round-trip.
                Using cmd As New SqlCommand(
                    "MERGE dbo.ContadoresIncidentes AS destino " &
                    "USING (SELECT @Anio AS Anio) AS origen ON destino.Anio = origen.Anio " &
                    "WHEN MATCHED THEN UPDATE SET UltimoValor = destino.UltimoValor + 1 " &
                    "WHEN NOT MATCHED THEN INSERT (Anio, UltimoValor) VALUES (origen.Anio, 1) " &
                    "OUTPUT $action AS Accion, INSERTED.UltimoValor AS Valor;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    If tx IsNot Nothing Then cmd.Transaction = tx
                    cmd.Parameters.Add("@Anio", SqlDbType.Int).Value = anio
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        If rd.Read() Then
                            siguiente = rd.GetInt32(1)
                        Else
                            Throw New InvalidOperationException("No fue posible reservar el código de incidente.")
                        End If
                    End Using
                End Using
                Return String.Format(Globalization.CultureInfo.InvariantCulture,
                                     "INC-{0}-{1:D6}", anio, siguiente)
            Finally
                If propia Then cn.Dispose()
            End Try
        End Function

        Public Function Insertar(incidente As Incidente,
                                 Optional cn As SqlConnection = Nothing,
                                 Optional tx As SqlTransaction = Nothing) As Integer Implements IIncidenteRepositorio.Insertar
            Dim propia As Boolean = cn Is Nothing
            If propia Then cn = Conexion.Abrir()
            Try
                Using cmd As New SqlCommand(
                    "INSERT INTO dbo.Incidentes (CodigoIncidente, AlertaId, Prioridad, AnalistaId, Estado, AccionesRealizadas) " &
                    "OUTPUT INSERTED.IncidenteId " &
                    "VALUES (@Codigo, @AlertaId, @Prioridad, @AnalistaId, @Estado, @Acciones);", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    If tx IsNot Nothing Then cmd.Transaction = tx
                    cmd.Parameters.Add("@Codigo", SqlDbType.NVarChar, 20).Value = incidente.CodigoIncidente
                    cmd.Parameters.Add("@AlertaId", SqlDbType.BigInt).Value = incidente.AlertaId
                    cmd.Parameters.Add("@Prioridad", SqlDbType.NVarChar, 10).Value = incidente.Prioridad
                    cmd.Parameters.Add("@AnalistaId", SqlDbType.Int).Value = incidente.AnalistaId
                    cmd.Parameters.Add("@Estado", SqlDbType.NVarChar, 20).Value = incidente.Estado
                    cmd.Parameters.Add("@Acciones", SqlDbType.NVarChar, 1000).Value = incidente.AccionesRealizadas
                    Return CInt(cmd.ExecuteScalar())
                End Using
            Finally
                If propia Then cn.Dispose()
            End Try
        End Function

        Private Function ObtenerInterno(sql As String, parametro As Action(Of SqlCommand)) As Incidente
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(sql, cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    parametro(cmd)
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        If rd.Read() Then Return Mapear(rd)
                        Return Nothing
                    End Using
                End Using
            End Using
        End Function

        Public Function ObtenerPorId(incidenteId As Integer) As Incidente Implements IIncidenteRepositorio.ObtenerPorId
            Return ObtenerInterno(
                "SELECT " & Columnas &
                " FROM dbo.Incidentes i JOIN dbo.Usuarios u ON u.UsuarioId = i.AnalistaId " &
                "WHERE i.IncidenteId = @Id;",
                Sub(cmd) cmd.Parameters.Add("@Id", SqlDbType.Int).Value = incidenteId)
        End Function

        Public Function ObtenerPorAlertaId(alertaId As Long) As Incidente Implements IIncidenteRepositorio.ObtenerPorAlertaId
            Return ObtenerInterno(
                "SELECT " & Columnas &
                " FROM dbo.Incidentes i JOIN dbo.Usuarios u ON u.UsuarioId = i.AnalistaId " &
                "WHERE i.AlertaId = @AlertaId;",
                Sub(cmd) cmd.Parameters.Add("@AlertaId", SqlDbType.BigInt).Value = alertaId)
        End Function

        Public Function Listar(filtro As FiltroIncidentes) As ResultadoPaginado(Of Incidente) Implements IIncidenteRepositorio.Listar
            Dim sqlBase As String =
                "FROM dbo.Incidentes i " &
                "JOIN dbo.Usuarios u ON u.UsuarioId = i.AnalistaId " &
                "WHERE (@FechaDesde IS NULL OR i.FechaCreacionUtc >= @FechaDesde) " &
                "  AND (@FechaHasta IS NULL OR i.FechaCreacionUtc <= @FechaHasta) " &
                "  AND (@Estado IS NULL OR i.Estado = @Estado) " &
                "  AND (@AnalistaId IS NULL OR i.AnalistaId = @AnalistaId) "
            Using cn As SqlConnection = Conexion.Abrir()
                Dim total As Integer
                Using cmdTotal As New SqlCommand("SELECT COUNT(1) " & sqlBase, cn)
                    cmdTotal.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    AgregarParametros(cmdTotal, filtro)
                    total = CInt(cmdTotal.ExecuteScalar())
                End Using

                Dim elementos As New List(Of Incidente)()
                If total > 0 Then
                    Dim offset As Integer = (Math.Max(1, filtro.Pagina) - 1) * filtro.TamanoPagina
                    Using cmd As New SqlCommand(
                        "SELECT " & Columnas & " " & sqlBase &
                        "ORDER BY CASE i.Estado WHEN N'Abierto' THEN 0 WHEN N'En análisis' THEN 1 WHEN N'Contenido' THEN 2 ELSE 3 END, " &
                        "i.FechaCreacionUtc DESC " &
                        "OFFSET @Offset ROWS FETCH NEXT @Tamano ROWS ONLY;", cn)
                        cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                        AgregarParametros(cmd, filtro)
                        cmd.Parameters.Add("@Offset", SqlDbType.Int).Value = offset
                        cmd.Parameters.Add("@Tamano", SqlDbType.Int).Value = filtro.TamanoPagina
                        Using rd As SqlDataReader = cmd.ExecuteReader()
                            While rd.Read()
                                elementos.Add(Mapear(rd))
                            End While
                        End Using
                    End Using
                End If
                Return New ResultadoPaginado(Of Incidente)(elementos, total, filtro.Pagina, filtro.TamanoPagina)
            End Using
        End Function

        Private Shared Sub AgregarParametros(cmd As SqlCommand, filtro As FiltroIncidentes)
            cmd.Parameters.Add("@FechaDesde", SqlDbType.DateTime2).Value =
                If(filtro.FechaDesdeUtc.HasValue, CObj(filtro.FechaDesdeUtc.Value), DBNull.Value)
            cmd.Parameters.Add("@FechaHasta", SqlDbType.DateTime2).Value =
                If(filtro.FechaHastaUtc.HasValue, CObj(filtro.FechaHastaUtc.Value), DBNull.Value)
            cmd.Parameters.Add("@Estado", SqlDbType.NVarChar, 20).Value =
                If(String.IsNullOrWhiteSpace(filtro.Estado), CObj(DBNull.Value), filtro.Estado.Trim())
            Dim pAnalista As SqlParameter = cmd.Parameters.Add("@AnalistaId", SqlDbType.Int)
            pAnalista.Value = If(filtro.AnalistaId.HasValue, CObj(filtro.AnalistaId.Value), DBNull.Value)
        End Sub

        Public Function ActualizarEstado(incidenteId As Integer, nuevoEstado As String,
                                         acciones As String, fechaCierreUtc As DateTime?,
                                         justificacion As String, rowVerActual As Byte(),
                                         Optional cn As SqlConnection = Nothing,
                                         Optional tx As SqlTransaction = Nothing) As Boolean Implements IIncidenteRepositorio.ActualizarEstado
            Dim propia As Boolean = cn Is Nothing
            If propia Then cn = Conexion.Abrir()
            Try
                Using cmd As New SqlCommand(
                    "UPDATE dbo.Incidentes SET Estado = @Estado, AccionesRealizadas = @Acciones, " &
                    "FechaCierreUtc = @FechaCierre, JustificacionCierre = @Justificacion " &
                    "WHERE IncidenteId = @Id AND RowVer = @RowVer;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    If tx IsNot Nothing Then cmd.Transaction = tx
                    cmd.Parameters.Add("@Estado", SqlDbType.NVarChar, 20).Value = nuevoEstado
                    cmd.Parameters.Add("@Acciones", SqlDbType.NVarChar, 1000).Value = acciones
                    Dim pCierre As SqlParameter = cmd.Parameters.Add("@FechaCierre", SqlDbType.DateTime2)
                    pCierre.Value = If(fechaCierreUtc.HasValue, CObj(fechaCierreUtc.Value), DBNull.Value)
                    cmd.Parameters.Add("@Justificacion", SqlDbType.NVarChar, 1000).Value =
                        If(justificacion, CObj(DBNull.Value))
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = incidenteId
                    cmd.Parameters.Add("@RowVer", SqlDbType.Timestamp).Value = rowVerActual
                    Return cmd.ExecuteNonQuery() = 1   ' False = conflicto de concurrencia optimista
                End Using
            Finally
                If propia Then cn.Dispose()
            End Try
        End Function

        Public Function ActualizarAnalista(incidenteId As Integer, analistaId As Integer,
                                           rowVerActual As Byte(),
                                           Optional cn As SqlConnection = Nothing,
                                           Optional tx As SqlTransaction = Nothing) As Boolean Implements IIncidenteRepositorio.ActualizarAnalista
            Dim propia As Boolean = cn Is Nothing
            If propia Then cn = Conexion.Abrir()
            Try
                Using cmd As New SqlCommand(
                    "UPDATE dbo.Incidentes SET AnalistaId = @AnalistaId " &
                    "WHERE IncidenteId = @Id AND RowVer = @RowVer;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    If tx IsNot Nothing Then cmd.Transaction = tx
                    cmd.Parameters.Add("@AnalistaId", SqlDbType.Int).Value = analistaId
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = incidenteId
                    cmd.Parameters.Add("@RowVer", SqlDbType.Timestamp).Value = rowVerActual
                    Return cmd.ExecuteNonQuery() = 1
                End Using
            Finally
                If propia Then cn.Dispose()
            End Try
        End Function

        Public Sub InsertarHistorial(historial As HistorialIncidente,
                                     Optional cn As SqlConnection = Nothing,
                                     Optional tx As SqlTransaction = Nothing) Implements IIncidenteRepositorio.InsertarHistorial
            Dim propia As Boolean = cn Is Nothing
            If propia Then cn = Conexion.Abrir()
            Try
                Using cmd As New SqlCommand(
                    "INSERT INTO dbo.HistorialIncidentes (IncidenteId, EstadoAnterior, EstadoNuevo, UsuarioId, Accion, Comentario) " &
                    "VALUES (@IncidenteId, @Anterior, @Nuevo, @UsuarioId, @Accion, @Comentario);", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    If tx IsNot Nothing Then cmd.Transaction = tx
                    cmd.Parameters.Add("@IncidenteId", SqlDbType.Int).Value = historial.IncidenteId
                    cmd.Parameters.Add("@Anterior", SqlDbType.NVarChar, 20).Value =
                        If(historial.EstadoAnterior, CObj(DBNull.Value))
                    cmd.Parameters.Add("@Nuevo", SqlDbType.NVarChar, 20).Value = historial.EstadoNuevo
                    cmd.Parameters.Add("@UsuarioId", SqlDbType.Int).Value = historial.UsuarioId
                    cmd.Parameters.Add("@Accion", SqlDbType.NVarChar, 50).Value = historial.Accion
                    cmd.Parameters.Add("@Comentario", SqlDbType.NVarChar, 1000).Value = historial.Comentario
                    cmd.ExecuteNonQuery()
                End Using
            Finally
                If propia Then cn.Dispose()
            End Try
        End Sub

        Public Function ObtenerHistorial(incidenteId As Integer) As List(Of HistorialIncidente) Implements IIncidenteRepositorio.ObtenerHistorial
            Dim resultado As New List(Of HistorialIncidente)()
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(
                    "SELECT h.HistorialId, h.IncidenteId, h.EstadoAnterior, h.EstadoNuevo, " &
                    "h.UsuarioId, u.NombreUsuario, h.FechaUtc, h.Accion, h.Comentario " &
                    "FROM dbo.HistorialIncidentes h JOIN dbo.Usuarios u ON u.UsuarioId = h.UsuarioId " &
                    "WHERE h.IncidenteId = @Id ORDER BY h.FechaUtc, h.HistorialId;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = incidenteId
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        While rd.Read()
                            Dim h As New HistorialIncidente() With {
                                .HistorialId = rd.GetInt64(0), .IncidenteId = rd.GetInt32(1),
                                .EstadoAnterior = If(rd.IsDBNull(2), Nothing, rd.GetString(2)),
                                .EstadoNuevo = rd.GetString(3), .UsuarioId = rd.GetInt32(4),
                                .UsuarioNombre = rd.GetString(5), .FechaUtc = rd.GetDateTime(6),
                                .Accion = rd.GetString(7), .Comentario = rd.GetString(8)}
                            resultado.Add(h)
                        End While
                    End Using
                End Using
            End Using
            Return resultado
        End Function

        Public Function ContarPendientesPorUsuario(usuarios As IEnumerable(Of String)) As Dictionary(Of String, Integer) Implements IIncidenteRepositorio.ContarPendientesPorUsuario
            Return ContarPorUsuario(
                "WHERE i.Estado IN (N'Abierto', N'En análisis', N'Contenido') ", usuarios)
        End Function

        Public Function ContarTodosPorUsuario(usuarios As IEnumerable(Of String)) As Dictionary(Of String, Integer) Implements IIncidenteRepositorio.ContarTodosPorUsuario
            Return ContarPorUsuario("", usuarios)
        End Function

        ''' <summary>Conteo genérico por usuario de alerta; los valores van como @pN (nunca concatenados).</summary>
        Private Function ContarPorUsuario(condicionEstado As String, usuarios As IEnumerable(Of String)) As Dictionary(Of String, Integer)
            Dim resultado As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)
            Dim lista As String() = If(usuarios Is Nothing,
                New String() {},
                usuarios.Where(Function(u) Not String.IsNullOrWhiteSpace(u)).
                         Distinct(StringComparer.OrdinalIgnoreCase).ToArray())
            If lista.Length = 0 Then Return resultado

            Dim nombres As New List(Of String)()
            For i = 0 To lista.Length - 1
                nombres.Add("@p" & i.ToString(Globalization.CultureInfo.InvariantCulture))
            Next

            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(
                    "SELECT a.UsuarioEventos, COUNT(1) " &
                    "FROM dbo.Incidentes i " &
                    "JOIN dbo.Alertas a ON a.AlertaId = i.AlertaId " &
                    condicionEstado &
                    "  AND a.UsuarioEventos IN (" & String.Join(", ", nombres) & ") " &
                    "GROUP BY a.UsuarioEventos;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    For i = 0 To lista.Length - 1
                        cmd.Parameters.Add("@p" & i.ToString(Globalization.CultureInfo.InvariantCulture),
                                           SqlDbType.NVarChar, 50).Value = lista(i)
                    Next
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        While rd.Read()
                            resultado(rd.GetString(0)) = rd.GetInt32(1)
                        End While
                    End Using
                End Using
            End Using
            Return resultado
        End Function

        Public Function ContarPendientes() As Integer Implements IIncidenteRepositorio.ContarPendientes
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(
                    "SELECT COUNT(1) FROM dbo.Incidentes " &
                    "WHERE Estado IN (N'Abierto', N'En análisis', N'Contenido');", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    Return CInt(cmd.ExecuteScalar())
                End Using
            End Using
        End Function
    End Class
End Namespace
