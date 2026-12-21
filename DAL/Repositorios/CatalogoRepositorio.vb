Imports System.Data
Imports System.Data.SqlClient
Imports lab_1.DAL.Interfaces
Imports lab_1.Entidades

Namespace DAL.Repositorios
    ''' <summary>Catálogos y parámetros del sistema, todos con parámetros SQL.</summary>
    Public Class CatalogoRepositorio
        Implements ICatalogoRepositorio

        Public Function ListarTiposEvento() As List(Of TipoEvento) Implements ICatalogoRepositorio.ListarTiposEvento
            Dim resultado As New List(Of TipoEvento)()
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(
                    "SELECT TipoEventoId, Codigo, Nombre, GravedadBase, Descripcion " &
                    "FROM dbo.CatalogoTiposEvento ORDER BY Nombre;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        While rd.Read()
                            resultado.Add(New TipoEvento() With {
                                .TipoEventoId = rd.GetInt32(0), .Codigo = rd.GetString(1),
                                .Nombre = rd.GetString(2), .GravedadBase = rd.GetInt32(3),
                                .Descripcion = rd.GetString(4)})
                        End While
                    End Using
                End Using
            End Using
            Return resultado
        End Function

        Public Function ListarRecursos() As List(Of Recurso) Implements ICatalogoRepositorio.ListarRecursos
            Dim resultado As New List(Of Recurso)()
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(
                    "SELECT RecursoId, Codigo, Nombre, Sensibilidad, Descripcion " &
                    "FROM dbo.CatalogoRecursos ORDER BY Nombre;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        While rd.Read()
                            resultado.Add(New Recurso() With {
                                .RecursoId = rd.GetInt32(0), .Codigo = rd.GetString(1),
                                .Nombre = rd.GetString(2), .Sensibilidad = rd.GetInt32(3),
                                .Descripcion = rd.GetString(4)})
                        End While
                    End Using
                End Using
            End Using
            Return resultado
        End Function

        Public Function ListarRoles() As List(Of Rol) Implements ICatalogoRepositorio.ListarRoles
            Dim resultado As New List(Of Rol)()
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand("SELECT RolId, Nombre, Descripcion FROM dbo.Roles ORDER BY RolId;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        While rd.Read()
                            resultado.Add(New Rol() With {
                                .RolId = rd.GetInt32(0), .Nombre = rd.GetString(1), .Descripcion = rd.GetString(2)})
                        End While
                    End Using
                End Using
            End Using
            Return resultado
        End Function

        Public Function ListarParametros() As List(Of ParametroSistema) Implements ICatalogoRepositorio.ListarParametros
            Dim resultado As New List(Of ParametroSistema)()
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(
                    "SELECT Clave, Valor, Descripcion FROM dbo.ParametrosSistema ORDER BY Clave;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        While rd.Read()
                            resultado.Add(New ParametroSistema() With {
                                .Clave = rd.GetString(0), .Valor = rd.GetString(1), .Descripcion = rd.GetString(2)})
                        End While
                    End Using
                End Using
            End Using
            Return resultado
        End Function

        Public Function ObtenerParametro(clave As String) As ParametroSistema Implements ICatalogoRepositorio.ObtenerParametro
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(
                    "SELECT Clave, Valor, Descripcion FROM dbo.ParametrosSistema WHERE Clave = @Clave;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    cmd.Parameters.Add("@Clave", SqlDbType.NVarChar, 60).Value = clave
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        If rd.Read() Then
                            Return New ParametroSistema() With {
                                .Clave = rd.GetString(0), .Valor = rd.GetString(1), .Descripcion = rd.GetString(2)}
                        End If
                        Return Nothing
                    End Using
                End Using
            End Using
        End Function

        Public Function ActualizarParametro(clave As String, valorNuevo As String) As Boolean Implements ICatalogoRepositorio.ActualizarParametro
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(
                    "UPDATE dbo.ParametrosSistema SET Valor = @Valor WHERE Clave = @Clave;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    cmd.Parameters.Add("@Valor", SqlDbType.NVarChar, 200).Value = valorNuevo
                    cmd.Parameters.Add("@Clave", SqlDbType.NVarChar, 60).Value = clave
                    Return cmd.ExecuteNonQuery() = 1
                End Using
            End Using
        End Function

        Public Function ObtenerTipoEventoPorCodigo(codigo As String) As TipoEvento Implements ICatalogoRepositorio.ObtenerTipoEventoPorCodigo
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(
                    "SELECT TipoEventoId, Codigo, Nombre, GravedadBase, Descripcion " &
                    "FROM dbo.CatalogoTiposEvento WHERE Codigo = @Codigo;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    cmd.Parameters.Add("@Codigo", SqlDbType.NVarChar, 30).Value = codigo
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        If rd.Read() Then
                            Return New TipoEvento() With {
                                .TipoEventoId = rd.GetInt32(0), .Codigo = rd.GetString(1),
                                .Nombre = rd.GetString(2), .GravedadBase = rd.GetInt32(3),
                                .Descripcion = rd.GetString(4)}
                        End If
                        Return Nothing
                    End Using
                End Using
            End Using
        End Function

        Public Function ObtenerRecursoPorCodigo(codigo As String) As Recurso Implements ICatalogoRepositorio.ObtenerRecursoPorCodigo
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As New SqlCommand(
                    "SELECT RecursoId, Codigo, Nombre, Sensibilidad, Descripcion " &
                    "FROM dbo.CatalogoRecursos WHERE Codigo = @Codigo;", cn)
                    cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
                    cmd.Parameters.Add("@Codigo", SqlDbType.NVarChar, 30).Value = codigo
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        If rd.Read() Then
                            Return New Recurso() With {
                                .RecursoId = rd.GetInt32(0), .Codigo = rd.GetString(1),
                                .Nombre = rd.GetString(2), .Sensibilidad = rd.GetInt32(3),
                                .Descripcion = rd.GetString(4)}
                        End If
                        Return Nothing
                    End Using
                End Using
            End Using
        End Function
    End Class
End Namespace
