Imports System.Data
Imports System.Data.SqlClient
Imports lab_1.DAL.Interfaces
Imports lab_1.Entidades

Namespace DAL.Repositorios
    ''' <summary>Repositorio de usuarios: consultas parametrizadas con ADO.NET (sin concatenar SQL).</summary>
    Public Class UsuarioRepositorio
        Implements IUsuarioRepositorio

        Private Shared Function CrearComando(cn As SqlConnection, tx As SqlTransaction, texto As String) As SqlCommand
            Dim cmd As New SqlCommand(texto, cn)
            cmd.CommandTimeout = TransaccionSql.TimeoutComandoSegundos
            If tx IsNot Nothing Then cmd.Transaction = tx
            Return cmd
        End Function

        Private Shared Function LeerUsuario(lector As SqlDataReader) As Usuario
            Dim u As New Usuario() With {
                .UsuarioId = lector.GetInt32(0),
                .NombreUsuario = lector.GetString(1),
                .HashPassword = lector.GetString(2),
                .NombreCompleto = lector.GetString(3),
                .Email = lector.GetString(4),
                .RolId = lector.GetInt32(5),
                .Activo = lector.GetBoolean(6),
                .IntentosFallidos = lector.GetInt32(7),
                .FechaCreacionUtc = lector.GetDateTime(8),
                .RolNombre = lector.GetString(9)
            }
            If Not lector.IsDBNull(10) Then u.BloqueadoHastaUtc = lector.GetDateTime(10)
            Return u
        End Function

        Private Const Columnas As String =
            "u.UsuarioId, u.NombreUsuario, u.HashPassword, u.NombreCompleto, u.Email, " &
            "u.RolId, u.Activo, u.IntentosFallidos, u.FechaCreacionUtc, r.Nombre, u.BloqueadoHastaUtc"

        Public Function ObtenerPorNombre(nombreUsuario As String) As Usuario Implements IUsuarioRepositorio.ObtenerPorNombre
            Using cn As SqlConnection = Conexion.Abrir()
                Return ObtenerPorNombreInterno(cn, Nothing, nombreUsuario)
            End Using
        End Function

        Friend Function ObtenerPorNombreInterno(cn As SqlConnection, tx As SqlTransaction, nombreUsuario As String) As Usuario
            Using cmd As SqlCommand = CrearComando(cn, tx,
                "SELECT " & Columnas & " FROM dbo.Usuarios u JOIN dbo.Roles r ON r.RolId = u.RolId " &
                "WHERE u.NombreUsuario = @NombreUsuario;")
                cmd.Parameters.Add("@NombreUsuario", SqlDbType.NVarChar, 50).Value = nombreUsuario
                Using rd As SqlDataReader = cmd.ExecuteReader()
                    If rd.Read() Then Return LeerUsuario(rd)
                    Return Nothing
                End Using
            End Using
        End Function

        Public Function ObtenerPorId(usuarioId As Integer) As Usuario Implements IUsuarioRepositorio.ObtenerPorId
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As SqlCommand = CrearComando(cn, Nothing,
                    "SELECT " & Columnas & " FROM dbo.Usuarios u JOIN dbo.Roles r ON r.RolId = u.RolId " &
                    "WHERE u.UsuarioId = @UsuarioId;")
                    cmd.Parameters.Add("@UsuarioId", SqlDbType.Int).Value = usuarioId
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        If rd.Read() Then Return LeerUsuario(rd)
                        Return Nothing
                    End Using
                End Using
            End Using
        End Function

        Public Function ListarTodos() As List(Of Usuario) Implements IUsuarioRepositorio.ListarTodos
            Return ListarInterno("1 = 1", Nothing)
        End Function

        Public Function ListarResponsables() As List(Of Usuario) Implements IUsuarioRepositorio.ListarResponsables
            ' Solo roles que pueden ser dueños de un incidente (Analista/Admin), activos.
            Return ListarInterno("u.Activo = 1 AND r.Nombre IN (@RolA, @RolB)",
                                 New Object() {ConstantesDominio.RolAdministrador, ConstantesDominio.RolAnalista})
        End Function

        Private Function ListarInterno(condicion As String, valores As Object()) As List(Of Usuario)
            Dim resultado As New List(Of Usuario)()
            Using cn As SqlConnection = Conexion.Abrir()
                Dim sql As String =
                    "SELECT " & Columnas & " FROM dbo.Usuarios u JOIN dbo.Roles r ON r.RolId = u.RolId " &
                    "WHERE " & condicion & " ORDER BY u.NombreUsuario;"
                Using cmd As SqlCommand = CrearComando(cn, Nothing, sql)
                    If valores IsNot Nothing Then
                        cmd.Parameters.Add("@RolA", SqlDbType.NVarChar, 30).Value = valores(0)
                        cmd.Parameters.Add("@RolB", SqlDbType.NVarChar, 30).Value = valores(1)
                    End If
                    Using rd As SqlDataReader = cmd.ExecuteReader()
                        While rd.Read()
                            resultado.Add(LeerUsuario(rd))
                        End While
                    End Using
                End Using
            End Using
            Return resultado
        End Function

        Public Function ExisteNombre(nombreUsuario As String) As Boolean Implements IUsuarioRepositorio.ExisteNombre
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As SqlCommand = CrearComando(cn, Nothing,
                    "SELECT COUNT(1) FROM dbo.Usuarios WHERE NombreUsuario = @NombreUsuario;")
                    cmd.Parameters.Add("@NombreUsuario", SqlDbType.NVarChar, 50).Value = nombreUsuario
                    Return CInt(cmd.ExecuteScalar()) > 0
                End Using
            End Using
        End Function

        Public Function Insertar(usuario As Usuario) As Integer Implements IUsuarioRepositorio.Insertar
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As SqlCommand = CrearComando(cn, Nothing,
                    "INSERT INTO dbo.Usuarios (NombreUsuario, HashPassword, NombreCompleto, Email, RolId, Activo) " &
                    "OUTPUT INSERTED.UsuarioId " &
                    "VALUES (@NombreUsuario, @HashPassword, @NombreCompleto, @Email, @RolId, @Activo);")
                    cmd.Parameters.Add("@NombreUsuario", SqlDbType.NVarChar, 50).Value = usuario.NombreUsuario
                    cmd.Parameters.Add("@HashPassword", SqlDbType.NVarChar, 200).Value = usuario.HashPassword
                    cmd.Parameters.Add("@NombreCompleto", SqlDbType.NVarChar, 100).Value = usuario.NombreCompleto
                    cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 120).Value = usuario.Email
                    cmd.Parameters.Add("@RolId", SqlDbType.Int).Value = usuario.RolId
                    cmd.Parameters.Add("@Activo", SqlDbType.Bit).Value = usuario.Activo
                    Return CInt(cmd.ExecuteScalar())
                End Using
            End Using
        End Function

        Public Function Actualizar(usuario As Usuario) As Boolean Implements IUsuarioRepositorio.Actualizar
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As SqlCommand = CrearComando(cn, Nothing,
                    "UPDATE dbo.Usuarios SET NombreCompleto = @NombreCompleto, Email = @Email, " &
                    "RolId = @RolId, Activo = @Activo WHERE UsuarioId = @UsuarioId;")
                    cmd.Parameters.Add("@NombreCompleto", SqlDbType.NVarChar, 100).Value = usuario.NombreCompleto
                    cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 120).Value = usuario.Email
                    cmd.Parameters.Add("@RolId", SqlDbType.Int).Value = usuario.RolId
                    cmd.Parameters.Add("@Activo", SqlDbType.Bit).Value = usuario.Activo
                    cmd.Parameters.Add("@UsuarioId", SqlDbType.Int).Value = usuario.UsuarioId
                    Return cmd.ExecuteNonQuery() = 1
                End Using
            End Using
        End Function

        Public Sub ActualizarIntentos(usuarioId As Integer, intentosFallidos As Integer,
                                      bloqueadoHastaUtc As DateTime?) Implements IUsuarioRepositorio.ActualizarIntentos
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As SqlCommand = CrearComando(cn, Nothing,
                    "UPDATE dbo.Usuarios SET IntentosFallidos = @Intentos, BloqueadoHastaUtc = @Bloqueo " &
                    "WHERE UsuarioId = @UsuarioId;")
                    cmd.Parameters.Add("@Intentos", SqlDbType.Int).Value = intentosFallidos
                    Dim pBloqueo As SqlParameter = cmd.Parameters.Add("@Bloqueo", SqlDbType.DateTime2)
                    If bloqueadoHastaUtc.HasValue Then
                        pBloqueo.Value = bloqueadoHastaUtc.Value
                    Else
                        pBloqueo.Value = DBNull.Value
                    End If
                    cmd.Parameters.Add("@UsuarioId", SqlDbType.Int).Value = usuarioId
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        End Sub

        Public Sub CambiarPassword(usuarioId As Integer, hashNuevo As String) Implements IUsuarioRepositorio.CambiarPassword
            Using cn As SqlConnection = Conexion.Abrir()
                Using cmd As SqlCommand = CrearComando(cn, Nothing,
                    "UPDATE dbo.Usuarios SET HashPassword = @Hash, IntentosFallidos = 0, BloqueadoHastaUtc = NULL " &
                    "WHERE UsuarioId = @UsuarioId;")
                    cmd.Parameters.Add("@Hash", SqlDbType.NVarChar, 200).Value = hashNuevo
                    cmd.Parameters.Add("@UsuarioId", SqlDbType.Int).Value = usuarioId
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        End Sub
    End Class
End Namespace
