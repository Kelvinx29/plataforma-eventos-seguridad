Imports System.Data
Imports System.Data.SqlClient
Imports lab_1.DAL.Interfaces
Imports lab_1.Entidades

Namespace DAL.Repositorios
    ''' <summary>
    ''' Repositorio de eventos de seguridad. Todas las consultas filtran por rango en SQL
    ''' (aprovechan los índices IX_Eventos_Usuario_Fecha / IX_Eventos_IP_Fecha / IX_Eventos_Tipo)
    ''' y traen como máximo "maxEventos" filas: el motor nunca carga la tabla completa.
    ''' Índices de ColumnasListado (0-based):
    '''   0 EventoId, 1 FechaHoraUtc, 2 UsuarioEventos, 3 TipoEventoId, 4 t.Nombre,
    '''   5 t.GravedadBase, 6 e.RecursoId, 7 r.Nombre, 8 r.Sensibilidad,
    '''   9 IpOrigen, 10 Resultado, 11 Descripcion, 12 FechaRegistroUtc
    ''' </summary>
    Public Class EventoRepositorio
        Implements IEventoRepositorio

        Private Const ColumnasListado As String =
            "e.EventoId, e.FechaHoraUtc, e.UsuarioEventos, e.TipoEventoId, t.Nombre, t.GravedadBase, " &
            "e.RecursoId, r.Nombre, r.Sensibilidad, e.IpOrigen, e.Resultado, e.Descripcion, e.FechaRegistroUtc"

        Private Shared Function CrearComando(cn As SqlConnection, tx As SqlTransaction, texto As String) As SqlCommand
            Dim cmd As New SqlCommand(texto, cn)
            cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
            If tx IsNot Nothing Then cmd.Transaction = tx
            Return cmd
        End Function

        ''' <summary>Mapea una fila según el orden de ColumnasListado.</summary>
        Private Shared Function Mapear(rd As SqlDataReader) As EventoSeguridad
            Dim ev As New EventoSeguridad() With {
                .EventoId = rd.GetInt64(0),
                .FechaHoraUtc = rd.GetDateTime(1),
                .UsuarioEventos = rd.GetString(2),
                .TipoEventoId = rd.GetInt32(3),
                .TipoEventoNombre = rd.GetString(4),
                .GravedadBase = rd.GetInt32(5),
                .IpOrigen = rd.GetString(9),
                .Resultado = rd.GetString(10),
                .Descripcion = rd.GetString(11),
                .FechaRegistroUtc = rd.GetDateTime(12)
            }
            If Not rd.IsDBNull(6) Then ev.RecursoId = rd.GetInt32(6)
            If Not rd.IsDBNull(7) Then ev.RecursoNombre = rd.GetString(7)
            If Not rd.IsDBNull(8) Then ev.SensibilidadRecurso = rd.GetInt32(8)
            Return ev
        End Function

        Public Function Insertar(evento As EventoSeguridad,
                                 Optional cn As SqlConnection = Nothing,
                                 Optional tx As SqlTransaction = Nothing) As Long Implements IEventoRepositorio.Insertar
            Dim propia As Boolean = cn Is Nothing
            If propia Then cn = Conexion.Abrir()
            Try
                Using cmd As SqlCommand = CrearComando(cn, tx,
                    "INSERT INTO dbo.EventosSeguridad (FechaHoraUtc, UsuarioEventos, TipoEventoId, RecursoId, IpOrigen, Resultado, Descripcion) " &
                    "OUTPUT INSERTED.EventoId " &
                    "VALUES (@FechaHoraUtc, @UsuarioEventos, @TipoEventoId, @RecursoId, @IpOrigen, @Resultado, @Descripcion);")
                    AgregarParametrosEvento(cmd, evento)
                    Return CLng(cmd.ExecuteScalar())
                End Using
            Finally
                If propia Then cn.Dispose()
            End Try
        End Function

        Private Shared Sub AgregarParametrosEvento(cmd As SqlCommand, evento As EventoSeguridad)
            cmd.Parameters.Add("@FechaHoraUtc", SqlDbType.DateTime2).Value = evento.FechaHoraUtc
            cmd.Parameters.Add("@UsuarioEventos", SqlDbType.NVarChar, 50).Value = evento.UsuarioEventos
            cmd.Parameters.Add("@TipoEventoId", SqlDbType.Int).Value = evento.TipoEventoId
            Dim pRecurso As SqlParameter = cmd.Parameters.Add("@RecursoId", SqlDbType.Int)
            pRecurso.Value = If(evento.RecursoId.HasValue, CObj(evento.RecursoId.Value), DBNull.Value)
            cmd.Parameters.Add("@IpOrigen", SqlDbType.VarChar, 15).Value = evento.IpOrigen
            cmd.Parameters.Add("@Resultado", SqlDbType.VarChar, 8).Value = evento.Resultado
            cmd.Parameters.Add("@Descripcion", SqlDbType.NVarChar, 500).Value = evento.Descripcion
        End Sub

        ''' <summary>
        ''' Carga masiva: UNA transacción para todo el lote. Si CUALQUIER fila es inválida
        ''' (violación de CHECK/FK), se revierte todo y la BLL informa un error genérico con código.
        ''' </summary>
        Public Function InsertarLote(eventos As IEnumerable(Of EventoSeguridad)) As Integer Implements IEventoRepositorio.InsertarLote
            Dim filas As Integer = 0
            TransaccionSql.Ejecutar(
                Sub(cn, tx)
                    For Each ev In eventos
                        Insertar(ev, cn, tx)
                        filas += 1
                    Next
                End Sub)
            Return filas
        End Function

        ''' <summary>Anti doble envío: existe un evento con los MISMOS 7 campos (incluye FechaHoraUtc).</summary>
        Public Function ExisteExacto(evento As EventoSeguridad) As Boolean Implements IEventoRepositorio.ExisteExacto
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(
                    "SELECT COUNT(1) FROM dbo.EventosSeguridad " &
                    "WHERE FechaHoraUtc = @FechaHoraUtc AND UsuarioEventos = @UsuarioEventos " &
                    "  AND TipoEventoId = @TipoEventoId " &
                    "  AND ((@RecursoId IS NULL AND RecursoId IS NULL) OR RecursoId = @RecursoId) " &
                    "  AND IpOrigen = @IpOrigen AND Resultado = @Resultado AND Descripcion = @Descripcion;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    AgregarParametrosEvento(cmd, evento)
                    Return CInt(cmd.ExecuteScalar()) > 0
                End Using
            End Using
        End Function

        Public Function Listar(filtro As FiltroEventos) As ResultadoPaginado(Of EventoSeguridad) Implements IEventoRepositorio.Listar
            Dim sqlBase As String =
                "FROM dbo.EventosSeguridad e " &
                "JOIN dbo.CatalogoTiposEvento t ON t.TipoEventoId = e.TipoEventoId " &
                "LEFT JOIN dbo.CatalogoRecursos r ON r.RecursoId = e.RecursoId " &
                "WHERE (@FechaDesde IS NULL OR e.FechaHoraUtc >= @FechaDesde) " &
                "  AND (@FechaHasta IS NULL OR e.FechaHoraUtc <= @FechaHasta) " &
                "  AND (@Usuario IS NULL OR e.UsuarioEventos = @Usuario) " &
                "  AND (@TipoEventoId IS NULL OR e.TipoEventoId = @TipoEventoId) " &
                "  AND (@Resultado IS NULL OR e.Resultado = @Resultado) "
            Using cn As SqlConnection = Conexion.Abrir()
                Dim total As Integer
                Using cmdTotal As New SqlCommand("SELECT COUNT(1) " & sqlBase, cn)
                    cmdTotal.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    AgregarParametrosFiltro(cmdTotal, filtro)
                    total = CInt(cmdTotal.ExecuteScalar())
                End Using

                Dim elementos As New List(Of EventoSeguridad)()
                If total > 0 Then
                    Dim pagina As Integer = Math.Max(1, filtro.Pagina)
                    Dim offset As Integer = (pagina - 1) * filtro.TamanoPagina
                    Using cmd As New SqlCommand(
                        "SELECT " & ColumnasListado & " " & sqlBase &
                        "ORDER BY e.FechaHoraUtc DESC, e.EventoId DESC " &
                        "OFFSET @Offset ROWS FETCH NEXT @Tamano ROWS ONLY;", cn)
                        cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                        AgregarParametrosFiltro(cmd, filtro)
                        cmd.Parameters.Add("@Offset", SqlDbType.Int).Value = offset
                        cmd.Parameters.Add("@Tamano", SqlDbType.Int).Value = filtro.TamanoPagina
                        Using rd As SqlDataReader = cmd.ExecuteReader()
                            While rd.Read()
                                elementos.Add(Mapear(rd))
                            End While
                        End Using
                    End Using
                End If
                Return New ResultadoPaginado(Of EventoSeguridad)(elementos, total, filtro.Pagina, filtro.TamanoPagina)
            End Using
        End Function

        Private Shared Sub AgregarParametrosFiltro(cmd As SqlCommand, filtro As FiltroEventos)
            cmd.Parameters.Add("@FechaDesde", SqlDbType.DateTime2).Value =
                If(filtro.FechaDesdeUtc.HasValue, CObj(filtro.FechaDesdeUtc.Value), DBNull.Value)
            cmd.Parameters.Add("@FechaHasta", SqlDbType.DateTime2).Value =
                If(filtro.FechaHastaUtc.HasValue, CObj(filtro.FechaHastaUtc.Value), DBNull.Value)
            cmd.Parameters.Add("@Usuario", SqlDbType.NVarChar, 50).Value =
                If(String.IsNullOrWhiteSpace(filtro.UsuarioEventos), CObj(DBNull.Value), filtro.UsuarioEventos.Trim())
            Dim pTipo As SqlParameter = cmd.Parameters.Add("@TipoEventoId", SqlDbType.Int)
            pTipo.Value = If(filtro.TipoEventoId.HasValue, CObj(filtro.TipoEventoId.Value), DBNull.Value)
            cmd.Parameters.Add("@Resultado", SqlDbType.VarChar, 8).Value =
                If(String.IsNullOrWhiteSpace(filtro.Resultado), CObj(DBNull.Value), filtro.Resultado.Trim())
        End Sub

        Private Shared Sub AgregarParametrosPanel(cmd As SqlCommand, filtro As FiltroPanel)
            cmd.Parameters.Add("@FechaDesde", SqlDbType.DateTime2).Value =
                If(filtro.FechaDesdeUtc.HasValue, CObj(filtro.FechaDesdeUtc.Value), DBNull.Value)
            cmd.Parameters.Add("@FechaHasta", SqlDbType.DateTime2).Value =
                If(filtro.FechaHastaUtc.HasValue, CObj(filtro.FechaHastaUtc.Value), DBNull.Value)
            cmd.Parameters.Add("@Usuario", SqlDbType.NVarChar, 50).Value =
                If(String.IsNullOrWhiteSpace(filtro.UsuarioEventos), CObj(DBNull.Value), filtro.UsuarioEventos.Trim())
            Dim pTipo As SqlParameter = cmd.Parameters.Add("@TipoEventoId", SqlDbType.Int)
            pTipo.Value = If(filtro.TipoEventoId.HasValue, CObj(filtro.TipoEventoId.Value), DBNull.Value)
        End Sub

        Public Function Contar(filtro As FiltroPanel) As Integer Implements IEventoRepositorio.Contar
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(
                    "SELECT COUNT(1) FROM dbo.EventosSeguridad e " &
                    "WHERE (@FechaDesde IS NULL OR e.FechaHoraUtc >= @FechaDesde) " &
                    "  AND (@FechaHasta IS NULL OR e.FechaHoraUtc <= @FechaHasta) " &
                    "  AND (@Usuario IS NULL OR e.UsuarioEventos = @Usuario) " &
                    "  AND (@TipoEventoId IS NULL OR e.TipoEventoId = @TipoEventoId);", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    AgregarParametrosPanel(cmd, filtro)
                    Return CInt(cmd.ExecuteScalar())
                End Using
            End Using
        End Function

        ''' <summary>Regla 1: logins Fallidos en el rango (columnas mínimas, tope máximo).</summary>
        Public Function ObtenerFallosLogin(desdeUtc As DateTime, hastaUtc As DateTime,
                                           tipoLoginId As Integer, maxEventos As Integer) As List(Of EventoSeguridad) Implements IEventoRepositorio.ObtenerFallosLogin
            Return ConsultarParaMotor(
                "WHERE e.Resultado = 'Fallida' AND e.TipoEventoId = @TipoId " &
                "  AND e.FechaHoraUtc BETWEEN @Desde AND @Hasta " &
                "ORDER BY e.UsuarioEventos, e.FechaHoraUtc, e.EventoId;",
                Sub(cmd)
                    cmd.Parameters.Add("@TipoId", SqlDbType.Int).Value = tipoLoginId
                End Sub, desdeUtc, hastaUtc, maxEventos)
        End Function

        ''' <summary>Regla 2: todos los logins (Exitosa/Fallida) en el rango.</summary>
        Public Function ObtenerLogins(desdeUtc As DateTime, hastaUtc As DateTime,
                                      tipoLoginId As Integer, maxEventos As Integer) As List(Of EventoSeguridad) Implements IEventoRepositorio.ObtenerLogins
            Return ConsultarParaMotor(
                "WHERE e.TipoEventoId = @TipoId AND e.FechaHoraUtc BETWEEN @Desde AND @Hasta " &
                "ORDER BY e.UsuarioEventos, e.FechaHoraUtc, e.EventoId;",
                Sub(cmd)
                    cmd.Parameters.Add("@TipoId", SqlDbType.Int).Value = tipoLoginId
                End Sub, desdeUtc, hastaUtc, maxEventos)
        End Function

        ''' <summary>Regla 3: accesos Exitosos a recursos en el rango (incluye sensibilidad).</summary>
        Public Function ObtenerAccesosARecursos(desdeUtc As DateTime, hastaUtc As DateTime,
                                                maxEventos As Integer) As List(Of EventoSeguridad) Implements IEventoRepositorio.ObtenerAccesosARecursos
            Return ConsultarParaMotor(
                "WHERE e.Resultado = 'Exitosa' AND e.RecursoId IS NOT NULL " &
                "  AND e.FechaHoraUtc BETWEEN @Desde AND @Hasta " &
                "ORDER BY e.FechaHoraUtc, e.EventoId;",
                Nothing, desdeUtc, hastaUtc, maxEventos)
        End Function

        ''' <summary>Regla 4: acciones administrativas en el rango.</summary>
        Public Function ObtenerAccionesAdministrativas(desdeUtc As DateTime, hastaUtc As DateTime,
                                                       maxEventos As Integer) As List(Of EventoSeguridad) Implements IEventoRepositorio.ObtenerAccionesAdministrativas
            ' Resuelve el ID del tipo "AccionAdministrativa" por código (sin asumir IDs fijos).
            Dim tipoId As Integer = CatalogoTiposCache.ObtenerIdPorCodigo(ConstantesDominio.TipoAccionAdministrativa)
            Return ConsultarParaMotor(
                "WHERE e.TipoEventoId = @TipoId AND e.FechaHoraUtc BETWEEN @Desde AND @Hasta " &
                "ORDER BY e.UsuarioEventos, e.FechaHoraUtc, e.EventoId;",
                Sub(cmd)
                    cmd.Parameters.Add("@TipoId", SqlDbType.Int).Value = tipoId
                End Sub, desdeUtc, hastaUtc, maxEventos)
        End Function

        ''' <summary>Regla 5: eventos Fallidos en el rango (reincidencia).</summary>
        Public Function ObtenerFallidos(desdeUtc As DateTime, hastaUtc As DateTime,
                                        maxEventos As Integer) As List(Of EventoSeguridad) Implements IEventoRepositorio.ObtenerFallidos
            Return ConsultarParaMotor(
                "WHERE e.Resultado = 'Fallida' AND e.FechaHoraUtc BETWEEN @Desde AND @Hasta " &
                "ORDER BY e.UsuarioEventos, e.FechaHoraUtc, e.EventoId;",
                Nothing, desdeUtc, hastaUtc, maxEventos)
        End Function

        ''' <summary>Motor común: SELECT con JOINs + filtros parametrizados por rango y TOP (@MaxEventos).</summary>
        Private Function ConsultarParaMotor(condicion As String,
                                            agregarParametros As Action(Of SqlCommand),
                                            desdeUtc As DateTime, hastaUtc As DateTime,
                                            maxEventos As Integer) As List(Of EventoSeguridad)
            Dim resultado As New List(Of EventoSeguridad)()
            Dim sql As String =
                "SELECT TOP (@MaxEventos) " & ColumnasListado & " " &
                "FROM dbo.EventosSeguridad e " &
                "JOIN dbo.CatalogoTiposEvento t ON t.TipoEventoId = e.TipoEventoId " &
                "LEFT JOIN dbo.CatalogoRecursos r ON r.RecursoId = e.RecursoId " &
                condicion
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(sql, cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    cmd.Parameters.Add("@Desde", SqlDbType.DateTime2).Value = desdeUtc
                    cmd.Parameters.Add("@Hasta", SqlDbType.DateTime2).Value = hastaUtc
                    cmd.Parameters.Add("@MaxEventos", SqlDbType.Int).Value = maxEventos
                    If agregarParametros IsNot Nothing Then agregarParametros(cmd)
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        While rd.Read()
                            resultado.Add(Mapear(rd))
                        End While
                    End Using
                End Using
            End Using
            Return resultado
        End Function
    End Class
End Namespace
