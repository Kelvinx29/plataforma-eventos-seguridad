Imports System.Data
Imports System.Data.SqlClient
Imports lab_1.DAL.Interfaces
Imports lab_1.Entidades

Namespace DAL.Repositorios
    ''' <summary>
    ''' Agregados del panel y gráficos. Todas las consultas respetan los filtros del
    ''' usuario (fechas/usuario/tipo/nivel/estado) como parámetros SQL y se ejecutan
    ''' con cada petición: los datos nunca se cachean (siempre desde BD).
    ''' </summary>
    Public Class ReporteRepositorio
        Implements IReporteRepositorio

        Private Shared Sub AgregarParametrosEventos(cmd As SqlCommand, filtro As FiltroPanel)
            cmd.Parameters.Add("@FechaDesde", SqlDbType.DateTime2).Value =
                If(filtro.FechaDesdeUtc.HasValue, CObj(filtro.FechaDesdeUtc.Value), DBNull.Value)
            cmd.Parameters.Add("@FechaHasta", SqlDbType.DateTime2).Value =
                If(filtro.FechaHastaUtc.HasValue, CObj(filtro.FechaHastaUtc.Value), DBNull.Value)
            cmd.Parameters.Add("@Usuario", SqlDbType.NVarChar, 50).Value =
                If(String.IsNullOrWhiteSpace(filtro.UsuarioEventos), CObj(DBNull.Value), filtro.UsuarioEventos.Trim())
            Dim pTipo As SqlParameter = cmd.Parameters.Add("@TipoEventoId", SqlDbType.Int)
            pTipo.Value = If(filtro.TipoEventoId.HasValue, CObj(filtro.TipoEventoId.Value), DBNull.Value)
        End Sub

        Private Shared Sub AgregarParametrosAlertas(cmd As SqlCommand, filtro As FiltroPanel)
            cmd.Parameters.Add("@FechaDesde", SqlDbType.DateTime2).Value =
                If(filtro.FechaDesdeUtc.HasValue, CObj(filtro.FechaDesdeUtc.Value), DBNull.Value)
            cmd.Parameters.Add("@FechaHasta", SqlDbType.DateTime2).Value =
                If(filtro.FechaHastaUtc.HasValue, CObj(filtro.FechaHastaUtc.Value), DBNull.Value)
            cmd.Parameters.Add("@Usuario", SqlDbType.NVarChar, 50).Value =
                If(String.IsNullOrWhiteSpace(filtro.UsuarioEventos), CObj(DBNull.Value), filtro.UsuarioEventos.Trim())
            cmd.Parameters.Add("@Nivel", SqlDbType.NVarChar, 10).Value =
                If(String.IsNullOrWhiteSpace(filtro.NivelRiesgo), CObj(DBNull.Value), filtro.NivelRiesgo.Trim())
        End Sub

        Private Shared Function CondicionEventos() As String
            Return "WHERE (@FechaDesde IS NULL OR e.FechaHoraUtc >= @FechaDesde) " &
                   "  AND (@FechaHasta IS NULL OR e.FechaHoraUtc <= @FechaHasta) " &
                   "  AND (@Usuario IS NULL OR e.UsuarioEventos = @Usuario) " &
                   "  AND (@TipoEventoId IS NULL OR e.TipoEventoId = @TipoEventoId) "
        End Function

        Public Function ObtenerTarjetas(filtro As FiltroPanel) As TarjetasResumen Implements IReporteRepositorio.ObtenerTarjetas
            Dim resumen As New TarjetasResumen()
            Using cn As SqlConnection = Conexion.Abrir()
                ' Total de eventos analizados (filtros del panel).
                Using cmd As New SqlCommand(
                    "SELECT COUNT(1) FROM dbo.EventosSeguridad e " & CondicionEventos(), cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    AgregarParametrosEventos(cmd, filtro)
                    resumen.TotalEventosAnalizados = CInt(cmd.ExecuteScalar())
                End Using

                ' Alertas generadas en el rango (los niveles/usuario se aplican como en el resto del panel).
                Using cmd As New SqlCommand(
                    "SELECT COUNT(1) FROM dbo.Alertas a " &
                    "WHERE (@FechaDesde IS NULL OR a.UltimaFechaUtc >= @FechaDesde) " &
                    "  AND (@FechaHasta IS NULL OR a.PrimeraFechaUtc <= @FechaHasta) " &
                    "  AND (@Usuario IS NULL OR a.UsuarioEventos = @Usuario) " &
                    "  AND (@Nivel IS NULL OR a.NivelRiesgo = @Nivel);", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    AgregarParametrosAlertas(cmd, filtro)
                    resumen.TotalAlertasGeneradas = CInt(cmd.ExecuteScalar())
                End Using

                ' Incidentes pendientes (Abierto/En análisis/Contenido) según estado y analista del filtro.
                Using cmd As New SqlCommand(
                    "SELECT COUNT(1) FROM dbo.Incidentes i " &
                    "WHERE i.Estado IN (N'Abierto', N'En análisis', N'Contenido') " &
                    "  AND (@EstadoIncidente IS NULL OR i.Estado = @EstadoIncidente);", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    cmd.Parameters.Add("@EstadoIncidente", SqlDbType.NVarChar, 20).Value =
                        If(String.IsNullOrWhiteSpace(filtro.EstadoIncidente), CObj(DBNull.Value), filtro.EstadoIncidente.Trim())
                    resumen.IncidentesPendientes = CInt(cmd.ExecuteScalar())
                End Using

                Using cmd As New SqlCommand(
                    "SELECT COUNT(1) FROM dbo.Incidentes i " &
                    "WHERE (@EstadoIncidente IS NULL OR i.Estado = @EstadoIncidente);", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    cmd.Parameters.Add("@EstadoIncidente", SqlDbType.NVarChar, 20).Value =
                        If(String.IsNullOrWhiteSpace(filtro.EstadoIncidente), CObj(DBNull.Value), filtro.EstadoIncidente.Trim())
                    resumen.TotalIncidentes = CInt(cmd.ExecuteScalar())
                End Using
            End Using
            Return resumen
        End Function

        ''' <summary>Gráfico de dona: alertas agrupadas por nivel de riesgo (orden de severidad).</summary>
        Public Function AlertasPorNivel(filtro As FiltroPanel) As SerieGrafico Implements IReporteRepositorio.AlertasPorNivel
            Dim serie As New SerieGrafico("Alertas por nivel de riesgo")
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(
                    "SELECT a.NivelRiesgo, COUNT(1) " &
                    "FROM dbo.Alertas a " &
                    "WHERE (@FechaDesde IS NULL OR a.UltimaFechaUtc >= @FechaDesde) " &
                    "  AND (@FechaHasta IS NULL OR a.PrimeraFechaUtc <= @FechaHasta) " &
                    "  AND (@Usuario IS NULL OR a.UsuarioEventos = @Usuario) " &
                    "  AND (@Nivel IS NULL OR a.NivelRiesgo = @Nivel) " &
                    "GROUP BY a.NivelRiesgo;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    AgregarParametrosAlertas(cmd, filtro)
                    Dim conteos As New Dictionary(Of String, Integer)(StringComparer.Ordinal)
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        While rd.Read()
                            conteos(rd.GetString(0)) = rd.GetInt32(1)
                        End While
                    End Using
                    ' Siempre en orden de severidad; 0 para los niveles sin alertas (dona completa).
                    For Each nivel As String In {ConstantesDominio.NivelBajo, ConstantesDominio.NivelMedio,
                                                  ConstantesDominio.NivelAlto, ConstantesDominio.NivelCritico}
                        Dim c As Integer = 0
                        conteos.TryGetValue(nivel, c)
                        serie.Etiquetas.Add(nivel)
                        serie.Valores.Add(c)
                    Next
                End Using
            End Using
            Return serie
        End Function

        ''' <summary>Gráfico de barras: top N tipos de evento por frecuencia.</summary>
        Public Function TopTiposEventos(filtro As FiltroPanel, topN As Integer) As SerieGrafico Implements IReporteRepositorio.TopTiposEventos
            Dim serie As New SerieGrafico("Tipos de evento más frecuentes")
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(
                    "SELECT TOP (@TopN) t.Nombre, COUNT(1) " &
                    "FROM dbo.EventosSeguridad e " &
                    "JOIN dbo.CatalogoTiposEvento t ON t.TipoEventoId = e.TipoEventoId " &
                    CondicionEventos() &
                    "GROUP BY t.Nombre ORDER BY COUNT(1) DESC;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    AgregarParametrosEventos(cmd, filtro)
                    cmd.Parameters.Add("@TopN", SqlDbType.Int).Value = Math.Max(1, topN)
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        While rd.Read()
                            serie.Etiquetas.Add(rd.GetString(0))
                            serie.Valores.Add(rd.GetInt32(1))
                        End While
                    End Using
                End Using
            End Using
            Return serie
        End Function

        ''' <summary>Gráfico de barras: usuarios con más alertas en los filtros aplicados.</summary>
        Public Function TopUsuariosAlertas(filtro As FiltroPanel, topN As Integer) As SerieGrafico Implements IReporteRepositorio.TopUsuariosAlertas
            Dim serie As New SerieGrafico("Usuarios con más alertas")
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(
                    "SELECT TOP (@TopN) a.UsuarioEventos, COUNT(1) " &
                    "FROM dbo.Alertas a " &
                    "WHERE (@FechaDesde IS NULL OR a.UltimaFechaUtc >= @FechaDesde) " &
                    "  AND (@FechaHasta IS NULL OR a.PrimeraFechaUtc <= @FechaHasta) " &
                    "  AND (@Usuario IS NULL OR a.UsuarioEventos = @Usuario) " &
                    "  AND (@Nivel IS NULL OR a.NivelRiesgo = @Nivel) " &
                    "GROUP BY a.UsuarioEventos ORDER BY COUNT(1) DESC;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    AgregarParametrosAlertas(cmd, filtro)
                    cmd.Parameters.Add("@TopN", SqlDbType.Int).Value = Math.Max(1, topN)
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        While rd.Read()
                            serie.Etiquetas.Add(rd.GetString(0))
                            serie.Valores.Add(rd.GetInt32(1))
                        End While
                    End Using
                End Using
            End Using
            Return serie
        End Function

        ''' <summary>Gráfico de línea: evolución mensual de incidentes creados (respeta el rango de fechas).</summary>
        Public Function EvolucionIncidentes(filtro As FiltroPanel) As SerieGrafico Implements IReporteRepositorio.EvolucionIncidentes
            Dim serie As New SerieGrafico("Evolución temporal de incidentes creados")
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(
                    "SELECT FORMAT(FechaCreacionUtc, 'yyyy-MM') AS Mes, COUNT(1) " &
                    "FROM dbo.Incidentes " &
                    "WHERE (@FechaDesde IS NULL OR FechaCreacionUtc >= @FechaDesde) " &
                    "  AND (@FechaHasta IS NULL OR FechaCreacionUtc <= @FechaHasta) " &
                    "GROUP BY FORMAT(FechaCreacionUtc, 'yyyy-MM') " &
                    "ORDER BY Mes;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    cmd.Parameters.Add("@FechaDesde", SqlDbType.DateTime2).Value =
                        If(filtro.FechaDesdeUtc.HasValue, CObj(filtro.FechaDesdeUtc.Value), DBNull.Value)
                    cmd.Parameters.Add("@FechaHasta", SqlDbType.DateTime2).Value =
                        If(filtro.FechaHastaUtc.HasValue, CObj(filtro.FechaHastaUtc.Value), DBNull.Value)
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        While rd.Read()
                            serie.Etiquetas.Add(rd.GetString(0))
                            serie.Valores.Add(rd.GetInt32(1))
                        End While
                    End Using
                End Using
            End Using
            Return serie
        End Function
    End Class
End Namespace
