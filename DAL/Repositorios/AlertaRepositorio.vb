Imports System.Data
Imports System.Data.SqlClient
Imports lab_1.DAL.Interfaces
Imports lab_1.Entidades

Namespace DAL.Repositorios
    ''' <summary>
    ''' Repositorio de alertas. Estrategia anti-duplicados (documentada):
    '''   HuellaAlerta = SHA256(ReglaId | Usuario | inicio de ventana normalizado) → UNIQUE en BD.
    '''   1) El motor consulta ObtenerPorHuella.
    '''   2) Si existe → ActualizarPorHuella (UPSERT): contador+1, última fecha, puntaje nuevo.
    '''   3) Si no existe → Insertar; si otra transacción ganó la carrera (violación 2627/2601),
    '''      la BLL reintenta el UPSERT. Nunca se crean dos alertas con la misma huella.
    ''' </summary>
    Public Class AlertaRepositorio
        Implements IAlertaRepositorio

        Private Const Columnas As String =
            "a.AlertaId, a.HuellaAlerta, a.ReglaId, g.Codigo, g.Nombre, a.UsuarioEventos, " &
            "a.NivelRiesgo, a.Puntaje, a.Estado, a.ContadorEventos, a.PrimeraFechaUtc, " &
            "a.UltimaFechaUtc, a.FechaCreacionUtc, a.Explicacion, a.DesgloseFactores"

        Private Shared Function Mapear(rd As SqlDataReader) As Alerta
            Return New Alerta() With {
                .AlertaId = rd.GetInt64(0),
                .HuellaAlerta = CType(rd.GetValue(1), Byte()),
                .ReglaId = rd.GetInt32(2),
                .ReglaCodigo = rd.GetString(3),
                .ReglaNombre = rd.GetString(4),
                .UsuarioEventos = rd.GetString(5),
                .NivelRiesgo = rd.GetString(6),
                .Puntaje = rd.GetInt32(7),
                .Estado = rd.GetString(8),
                .ContadorEventos = rd.GetInt32(9),
                .PrimeraFechaUtc = rd.GetDateTime(10),
                .UltimaFechaUtc = rd.GetDateTime(11),
                .FechaCreacionUtc = rd.GetDateTime(12),
                .Explicacion = rd.GetString(13),
                .DesgloseFactores = rd.GetString(14)
            }
        End Function

        Private Shared Function Joins() As String
            Return " FROM dbo.Alertas a JOIN dbo.ReglasDeteccion g ON g.ReglaId = a.ReglaId "
        End Function

        Public Function ObtenerPorHuella(huella As Byte()) As Alerta Implements IAlertaRepositorio.ObtenerPorHuella
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(
                    "SELECT " & Columnas & Joins() & "WHERE a.HuellaAlerta = @Huella;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    cmd.Parameters.Add("@Huella", SqlDbType.VarBinary, 32).Value = huella
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        If rd.Read() Then Return Mapear(rd)
                        Return Nothing
                    End Using
                End Using
            End Using
        End Function

        Public Function ObtenerPorId(alertaId As Long, incluirDetalle As Boolean) As Alerta Implements IAlertaRepositorio.ObtenerPorId
            Dim alerta As Alerta = Nothing
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(
                    "SELECT " & Columnas & Joins() & "WHERE a.AlertaId = @Id;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    cmd.Parameters.Add("@Id", SqlDbType.BigInt).Value = alertaId
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        If rd.Read() Then alerta = Mapear(rd)
                    End Using
                End Using
                If alerta IsNot Nothing AndAlso incluirDetalle Then
                    CargarEventosOrigen(cn, alerta)
                    CargarReglasActivadas(cn, alerta)
                End If
            End Using
            Return alerta
        End Function

        Private Shared Sub CargarEventosOrigen(cn As SqlConnection, alerta As Alerta)
            Using cmd As New SqlCommand(
                "SELECT EventoId FROM dbo.AlertaEventos WHERE AlertaId = @Id ORDER BY EventoId;", cn)
                cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                cmd.Parameters.Add("@Id", SqlDbType.BigInt).Value = alerta.AlertaId
                Using rd As SqlDataReader = cmd.ExecuteReader()
                    While rd.Read()
                        alerta.EventosOrigenIds.Add(rd.GetInt64(0))
                    End While
                End Using
            End Using
        End Sub

        Private Shared Sub CargarReglasActivadas(cn As SqlConnection, alerta As Alerta)
            Using cmd As New SqlCommand(
                "SELECT ar.AlertaReglaId, ar.AlertaId, ar.ReglaId, g.Nombre, ar.Explicacion, ar.FechaActivacionUtc " &
                "FROM dbo.AlertaReglas ar JOIN dbo.ReglasDeteccion g ON g.ReglaId = ar.ReglaId " &
                "WHERE ar.AlertaId = @Id ORDER BY ar.AlertaReglaId;", cn)
                cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                cmd.Parameters.Add("@Id", SqlDbType.BigInt).Value = alerta.AlertaId
                Using rd As SqlDataReader = cmd.ExecuteReader()
                    While rd.Read()
                        alerta.ReglasActivadas.Add(New ReglaActivada() With {
                            .AlertaReglaId = rd.GetInt64(0), .AlertaId = rd.GetInt64(1),
                            .ReglaId = rd.GetInt32(2), .ReglaNombre = rd.GetString(3),
                            .Explicacion = rd.GetString(4), .FechaActivacionUtc = rd.GetDateTime(5)})
                    End While
                End Using
            End Using
        End Sub

        Public Function Insertar(alerta As Alerta,
                                 eventosOrigen As IEnumerable(Of Long),
                                 reglasActivadas As IEnumerable(Of ReglaActivada),
                                 Optional cn As SqlConnection = Nothing,
                                 Optional tx As SqlTransaction = Nothing) As Long Implements IAlertaRepositorio.Insertar
            Dim propia As Boolean = cn Is Nothing
            If propia Then cn = Conexion.Abrir()
            Try
                Dim nuevoId As Long
                Using cmd As New SqlCommand(
                    "INSERT INTO dbo.Alertas (HuellaAlerta, ReglaId, UsuarioEventos, NivelRiesgo, Puntaje, " &
                    "Estado, ContadorEventos, PrimeraFechaUtc, UltimaFechaUtc, Explicacion, DesgloseFactores) " &
                    "OUTPUT INSERTED.AlertaId " &
                    "VALUES (@Huella, @ReglaId, @Usuario, @Nivel, @Puntaje, @Estado, @Contador, @Primera, @Ultima, @Explicacion, @Desglose);", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    If tx IsNot Nothing Then cmd.Transaction = tx
                    ParamAlerta(cmd, alerta)
                    nuevoId = CLng(cmd.ExecuteScalar())
                End Using

                If eventosOrigen IsNot Nothing Then
                    For Each eventoId In eventosOrigen
                        Using cmd As New SqlCommand(
                            "INSERT INTO dbo.AlertaEventos (AlertaId, EventoId) VALUES (@AlertaId, @EventoId);", cn)
                            cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                            If tx IsNot Nothing Then cmd.Transaction = tx
                            cmd.Parameters.Add("@AlertaId", SqlDbType.BigInt).Value = nuevoId
                            cmd.Parameters.Add("@EventoId", SqlDbType.BigInt).Value = eventoId
                            cmd.ExecuteNonQuery()
                        End Using
                    Next
                End If

                If reglasActivadas IsNot Nothing Then
                    For Each ra In reglasActivadas
                        Using cmd As New SqlCommand(
                            "INSERT INTO dbo.AlertaReglas (AlertaId, ReglaId, Explicacion) " &
                            "VALUES (@AlertaId, @ReglaId, @Explicacion);", cn)
                            cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                            If tx IsNot Nothing Then cmd.Transaction = tx
                            cmd.Parameters.Add("@AlertaId", SqlDbType.BigInt).Value = nuevoId
                            cmd.Parameters.Add("@ReglaId", SqlDbType.Int).Value = ra.ReglaId
                            cmd.Parameters.Add("@Explicacion", SqlDbType.NVarChar, 1000).Value = ra.Explicacion
                            cmd.ExecuteNonQuery()
                        End Using
                    Next
                End If
                Return nuevoId
            Finally
                If propia Then cn.Dispose()
            End Try
        End Function

        Private Shared Sub ParamAlerta(cmd As SqlCommand, alerta As Alerta)
            cmd.Parameters.Add("@Huella", SqlDbType.VarBinary, 32).Value = alerta.HuellaAlerta
            cmd.Parameters.Add("@ReglaId", SqlDbType.Int).Value = alerta.ReglaId
            cmd.Parameters.Add("@Usuario", SqlDbType.NVarChar, 50).Value = alerta.UsuarioEventos
            cmd.Parameters.Add("@Nivel", SqlDbType.NVarChar, 10).Value = alerta.NivelRiesgo
            cmd.Parameters.Add("@Puntaje", SqlDbType.Int).Value = alerta.Puntaje
            cmd.Parameters.Add("@Estado", SqlDbType.NVarChar, 20).Value = alerta.Estado
            cmd.Parameters.Add("@Contador", SqlDbType.Int).Value = alerta.ContadorEventos
            cmd.Parameters.Add("@Primera", SqlDbType.DateTime2).Value = alerta.PrimeraFechaUtc
            cmd.Parameters.Add("@Ultima", SqlDbType.DateTime2).Value = alerta.UltimaFechaUtc
            cmd.Parameters.Add("@Explicacion", SqlDbType.NVarChar, 1000).Value = alerta.Explicacion
            cmd.Parameters.Add("@Desglose", SqlDbType.NVarChar, 1000).Value = alerta.DesgloseFactores
        End Sub

        ''' <summary>UPSERT: actualiza la alerta existente si la huella coincide; True si actualizó.</summary>
        Public Function ActualizarPorHuella(huella As Byte(), contadorEventos As Integer,
                                            ultimaFechaUtc As DateTime, puntaje As Integer,
                                            nivelRiesgo As String, explicacion As String,
                                            desgloseFactores As String,
                                            Optional cn As SqlConnection = Nothing,
                                            Optional tx As SqlTransaction = Nothing) As Boolean Implements IAlertaRepositorio.ActualizarPorHuella
            Dim propia As Boolean = cn Is Nothing
            If propia Then cn = Conexion.Abrir()
            Try
                Using cmd As New SqlCommand(
                    "UPDATE dbo.Alertas SET ContadorEventos = @Contador, UltimaFechaUtc = @Ultima, " &
                    "Puntaje = @Puntaje, NivelRiesgo = @Nivel, Explicacion = @Explicacion, " &
                    "DesgloseFactores = @Desglose, Estado = CASE WHEN Estado = @Asociada THEN Estado ELSE @Nueva END " &
                    "WHERE HuellaAlerta = @Huella;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    If tx IsNot Nothing Then cmd.Transaction = tx
                    cmd.Parameters.Add("@Contador", SqlDbType.Int).Value = contadorEventos
                    cmd.Parameters.Add("@Ultima", SqlDbType.DateTime2).Value = ultimaFechaUtc
                    cmd.Parameters.Add("@Puntaje", SqlDbType.Int).Value = puntaje
                    cmd.Parameters.Add("@Nivel", SqlDbType.NVarChar, 10).Value = nivelRiesgo
                    cmd.Parameters.Add("@Explicacion", SqlDbType.NVarChar, 1000).Value = explicacion
                    cmd.Parameters.Add("@Desglose", SqlDbType.NVarChar, 1000).Value = desgloseFactores
                    cmd.Parameters.Add("@Huella", SqlDbType.VarBinary, 32).Value = huella
                    cmd.Parameters.Add("@Asociada", SqlDbType.NVarChar, 20).Value = ConstantesDominio.AlertaAsociadaIncidente
                    cmd.Parameters.Add("@Nueva", SqlDbType.NVarChar, 20).Value = ConstantesDominio.AlertaNueva
                    Return cmd.ExecuteNonQuery() > 0
                End Using
            Finally
                If propia Then cn.Dispose()
            End Try
        End Function

        Public Function Listar(filtro As FiltroAlertas) As ResultadoPaginado(Of Alerta) Implements IAlertaRepositorio.Listar
            Dim sqlBase As String =
                Joins() &
                "WHERE (@FechaDesde IS NULL OR a.UltimaFechaUtc >= @FechaDesde) " &
                "  AND (@FechaHasta IS NULL OR a.PrimeraFechaUtc <= @FechaHasta) " &
                "  AND (@Usuario IS NULL OR a.UsuarioEventos = @Usuario) " &
                "  AND (@Nivel IS NULL OR a.NivelRiesgo = @Nivel) " &
                "  AND (@Estado IS NULL OR a.Estado = @Estado) "
            Using cn As SqlConnection = Conexion.Abrir()
                Dim total As Integer
                Using cmdTotal As New SqlCommand("SELECT COUNT(1) " & sqlBase, cn)
                    cmdTotal.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    AgregarParametros(cmdTotal, filtro)
                    total = CInt(cmdTotal.ExecuteScalar())
                End Using

                Dim elementos As New List(Of Alerta)()
                If total > 0 Then
                    Dim offset As Integer = (Math.Max(1, filtro.Pagina) - 1) * filtro.TamanoPagina
                    Using cmd As New SqlCommand(
                        "SELECT " & Columnas & sqlBase &
                        "ORDER BY a.UltimaFechaUtc DESC, a.AlertaId DESC " &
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
                Return New ResultadoPaginado(Of Alerta)(elementos, total, filtro.Pagina, filtro.TamanoPagina)
            End Using
        End Function

        Private Shared Sub AgregarParametros(cmd As SqlCommand, filtro As FiltroAlertas)
            cmd.Parameters.Add("@FechaDesde", SqlDbType.DateTime2).Value =
                If(filtro.FechaDesdeUtc.HasValue, CObj(filtro.FechaDesdeUtc.Value), DBNull.Value)
            cmd.Parameters.Add("@FechaHasta", SqlDbType.DateTime2).Value =
                If(filtro.FechaHastaUtc.HasValue, CObj(filtro.FechaHastaUtc.Value), DBNull.Value)
            cmd.Parameters.Add("@Usuario", SqlDbType.NVarChar, 50).Value =
                If(String.IsNullOrWhiteSpace(filtro.UsuarioEventos), CObj(DBNull.Value), filtro.UsuarioEventos.Trim())
            cmd.Parameters.Add("@Nivel", SqlDbType.NVarChar, 10).Value =
                If(String.IsNullOrWhiteSpace(filtro.NivelRiesgo), CObj(DBNull.Value), filtro.NivelRiesgo.Trim())
            cmd.Parameters.Add("@Estado", SqlDbType.NVarChar, 20).Value =
                If(String.IsNullOrWhiteSpace(filtro.Estado), CObj(DBNull.Value), filtro.Estado.Trim())
        End Sub

        ''' <summary>Inserta solo los eventos origen que falten (idempotente ante reanálisis).</summary>
        Public Sub AsegurarEventosOrigen(alertaId As Long, eventos As IEnumerable(Of Long),
                                         Optional cn As SqlConnection = Nothing,
                                         Optional tx As SqlTransaction = Nothing) Implements IAlertaRepositorio.AsegurarEventosOrigen
            If eventos Is Nothing Then Return
            Dim propia As Boolean = cn Is Nothing
            If propia Then cn = Conexion.Abrir()
            Try
                For Each eventoId In eventos.Distinct()
                    Using cmd As New SqlCommand(
                        "IF NOT EXISTS (SELECT 1 FROM dbo.AlertaEventos WHERE AlertaId = @A AND EventoId = @E) " &
                        "INSERT INTO dbo.AlertaEventos (AlertaId, EventoId) VALUES (@A, @E);", cn)
                        cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                        If tx IsNot Nothing Then cmd.Transaction = tx
                        cmd.Parameters.Add("@A", SqlDbType.BigInt).Value = alertaId
                        cmd.Parameters.Add("@E", SqlDbType.BigInt).Value = eventoId
                        cmd.ExecuteNonQuery()
                    End Using
                Next
            Finally
                If propia Then cn.Dispose()
            End Try
        End Sub

        ''' <summary>Registra la regla activada de la alerta si aún no está (idempotente).</summary>
        Public Sub AsegurarReglaActivada(alertaId As Long, reglaId As Integer, explicacion As String,
                                         Optional cn As SqlConnection = Nothing,
                                         Optional tx As SqlTransaction = Nothing) Implements IAlertaRepositorio.AsegurarReglaActivada
            Dim propia As Boolean = cn Is Nothing
            If propia Then cn = Conexion.Abrir()
            Try
                Using cmd As New SqlCommand(
                    "IF NOT EXISTS (SELECT 1 FROM dbo.AlertaReglas WHERE AlertaId = @A AND ReglaId = @R) " &
                    "INSERT INTO dbo.AlertaReglas (AlertaId, ReglaId, Explicacion) VALUES (@A, @R, @X);", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    If tx IsNot Nothing Then cmd.Transaction = tx
                    cmd.Parameters.Add("@A", SqlDbType.BigInt).Value = alertaId
                    cmd.Parameters.Add("@R", SqlDbType.Int).Value = reglaId
                    cmd.Parameters.Add("@X", SqlDbType.NVarChar, 1000).Value =
                        If(explicacion, "(sin explicación)")
                    cmd.ExecuteNonQuery()
                End Using
            Finally
                If propia Then cn.Dispose()
            End Try
        End Sub

        Public Function CambiarEstado(alertaId As Long, estado As String,
                                      Optional cn As SqlConnection = Nothing,
                                      Optional tx As SqlTransaction = Nothing) As Boolean Implements IAlertaRepositorio.CambiarEstado
            Dim propia As Boolean = cn Is Nothing
            If propia Then cn = Conexion.Abrir()
            Try
                Using cmd As New SqlCommand(
                    "UPDATE dbo.Alertas SET Estado = @Estado WHERE AlertaId = @Id;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    If tx IsNot Nothing Then cmd.Transaction = tx
                    cmd.Parameters.Add("@Estado", SqlDbType.NVarChar, 20).Value = estado
                    cmd.Parameters.Add("@Id", SqlDbType.BigInt).Value = alertaId
                    Return cmd.ExecuteNonQuery() = 1
                End Using
            Finally
                If propia Then cn.Dispose()
            End Try
        End Function

        Public Sub MarcarAsociadaIncidente(alertaId As Long,
                                           Optional cn As SqlConnection = Nothing,
                                           Optional tx As SqlTransaction = Nothing) Implements IAlertaRepositorio.MarcarAsociadaIncidente
            Dim propia As Boolean = cn Is Nothing
            If propia Then cn = Conexion.Abrir()
            Try
                Using cmd As New SqlCommand(
                    "UPDATE dbo.Alertas SET Estado = @Estado WHERE AlertaId = @Id;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    If tx IsNot Nothing Then cmd.Transaction = tx
                    cmd.Parameters.Add("@Estado", SqlDbType.NVarChar, 20).Value = ConstantesDominio.AlertaAsociadaIncidente
                    cmd.Parameters.Add("@Id", SqlDbType.BigInt).Value = alertaId
                    cmd.ExecuteNonQuery()
                End Using
            Finally
                If propia Then cn.Dispose()
            End Try
        End Sub
    End Class
End Namespace
