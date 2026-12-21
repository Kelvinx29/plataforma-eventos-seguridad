Imports System.Data
Imports System.Data.SqlClient
Imports lab_1.DAL.Interfaces
Imports lab_1.Entidades

Namespace DAL.Repositorios
    ''' <summary>Repositorio de reglas de detección (parámetros editables por el Administrador).</summary>
    Public Class ReglaRepositorio
        Implements IReglaRepositorio

        Private Const Columnas As String =
            "ReglaId, Codigo, Nombre, Descripcion, Activa, Umbral, VentanaMinutos, " &
            "SensibilidadMinima, HorarioInicioUtc, HorarioFinUtc, DiasLaborables, FechaModificacionUtc"

        Private Shared Function Mapear(rd As SqlDataReader) As ReglaDeteccion
            Dim r As New ReglaDeteccion() With {
                .ReglaId = rd.GetInt32(0), .Codigo = rd.GetString(1), .Nombre = rd.GetString(2),
                .Descripcion = rd.GetString(3), .Activa = rd.GetBoolean(4), .DiasLaborables = If(rd.IsDBNull(10), Nothing, rd.GetString(10)),
                .FechaModificacionUtc = rd.GetDateTime(11)
            }
            If Not rd.IsDBNull(5) Then r.Umbral = rd.GetInt32(5)
            If Not rd.IsDBNull(6) Then r.VentanaMinutos = rd.GetInt32(6)
            If Not rd.IsDBNull(7) Then r.SensibilidadMinima = rd.GetInt32(7)
            If Not rd.IsDBNull(8) Then r.HorarioInicioUtc = rd.GetTimeSpan(8)
            If Not rd.IsDBNull(9) Then r.HorarioFinUtc = rd.GetTimeSpan(9)
            Return r
        End Function

        Private Shared Function LeerLista(condicion As String, parametros As Action(Of SqlCommand)) As List(Of ReglaDeteccion)
            Dim resultado As New List(Of ReglaDeteccion)()
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(
                    "SELECT " & Columnas & " FROM dbo.ReglasDeteccion " & condicion & " ORDER BY ReglaId;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    If parametros IsNot Nothing Then parametros(cmd)
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        While rd.Read()
                            resultado.Add(Mapear(rd))
                        End While
                    End Using
                End Using
            End Using
            Return resultado
        End Function

        Public Function ListarTodas() As List(Of ReglaDeteccion) Implements IReglaRepositorio.ListarTodas
            Return LeerLista("", Nothing)
        End Function

        Public Function ListarActivas() As List(Of ReglaDeteccion) Implements IReglaRepositorio.ListarActivas
            Return LeerLista("WHERE Activa = 1", Nothing)
        End Function

        Public Function ObtenerPorId(reglaId As Integer) As ReglaDeteccion Implements IReglaRepositorio.ObtenerPorId
            Return ObtenerInterno("ReglaId = @Id", Sub(cmd) cmd.Parameters.Add("@Id", SqlDbType.Int).Value = reglaId)
        End Function

        Public Function ObtenerPorCodigo(codigo As String) As ReglaDeteccion Implements IReglaRepositorio.ObtenerPorCodigo
            Return ObtenerInterno("Codigo = @Codigo", Sub(cmd) cmd.Parameters.Add("@Codigo", SqlDbType.NVarChar, 30).Value = codigo)
        End Function

        Private Shared Function ObtenerInterno(condicion As String, parametros As Action(Of SqlCommand)) As ReglaDeteccion
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(
                    "SELECT " & Columnas & " FROM dbo.ReglasDeteccion WHERE " & condicion & ";", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    parametros(cmd)
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        If rd.Read() Then Return Mapear(rd)
                        Return Nothing
                    End Using
                End Using
            End Using
        End Function

        ''' <summary>Actualiza los parámetros editables y marca FechaModificacionUtc.</summary>
        Public Function Actualizar(regla As ReglaDeteccion) As Boolean Implements IReglaRepositorio.Actualizar
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(
                    "UPDATE dbo.ReglasDeteccion SET Activa = @Activa, Umbral = @Umbral, " &
                    "VentanaMinutos = @Ventana, SensibilidadMinima = @Sensibilidad, " &
                    "HorarioInicioUtc = @Inicio, HorarioFinUtc = @Fin, DiasLaborables = @Dias, " &
                    "FechaModificacionUtc = SYSUTCDATETIME() WHERE ReglaId = @ReglaId;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    cmd.Parameters.Add("@ReglaId", SqlDbType.Int).Value = regla.ReglaId
                    cmd.Parameters.Add("@Activa", SqlDbType.Bit).Value = regla.Activa
                    AgregarNulo(cmd, "@Umbral", SqlDbType.Int, regla.Umbral.HasValue, If(regla.Umbral.HasValue, CObj(regla.Umbral.Value), Nothing))
                    AgregarNulo(cmd, "@Ventana", SqlDbType.Int, regla.VentanaMinutos.HasValue, If(regla.VentanaMinutos.HasValue, CObj(regla.VentanaMinutos.Value), Nothing))
                    AgregarNulo(cmd, "@Sensibilidad", SqlDbType.Int, regla.SensibilidadMinima.HasValue, If(regla.SensibilidadMinima.HasValue, CObj(regla.SensibilidadMinima.Value), Nothing))
                    AgregarNulo(cmd, "@Inicio", SqlDbType.Time, regla.HorarioInicioUtc.HasValue, If(regla.HorarioInicioUtc.HasValue, CObj(regla.HorarioInicioUtc.Value), Nothing))
                    AgregarNulo(cmd, "@Fin", SqlDbType.Time, regla.HorarioFinUtc.HasValue, If(regla.HorarioFinUtc.HasValue, CObj(regla.HorarioFinUtc.Value), Nothing))
                    cmd.Parameters.Add("@Dias", SqlDbType.NVarChar, 20).Value =
                        If(regla.DiasLaborables, CObj(DBNull.Value))
                    Return cmd.ExecuteNonQuery() = 1
                End Using
            End Using
        End Function

        Private Shared Sub AgregarNulo(cmd As SqlCommand, nombre As String, tipo As SqlDbType, tieneValor As Boolean, valor As Object)
            Dim p As SqlParameter = cmd.Parameters.Add(nombre, tipo)
            p.Value = If(tieneValor, valor, DBNull.Value)
        End Sub
    End Class
End Namespace
