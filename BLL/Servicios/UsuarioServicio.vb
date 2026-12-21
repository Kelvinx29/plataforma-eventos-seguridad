Imports System.Globalization
Imports System.Linq
Imports lab_1.BLL.Seguridad
Imports lab_1.BLL.Utilidades
Imports lab_1.DAL.Interfaces
Imports lab_1.DAL.Repositorios
Imports lab_1.Entidades

Namespace BLL.Servicios
    ''' <summary>
    ''' Gestión de usuarios de la aplicación (solo Administrador).
    ''' Reglas aplicadas SIEMPRE en el servidor:
    '''   - Política de contraseña (PoliticaPassword) + hash PBKDF2 (PasswordHasher) — nunca texto plano.
    '''   - Nombre de usuario único (verificado también por índice UNIQUE en BD).
    '''   - Auditoría completa de CRUD con detalle legible (nombre, email, rol, activo; jamás contraseñas ni hashes).
    '''   - Un administrador no puede desactivarse a sí mismo ni quedarse sin permisos.
    '''   - Cambio de contraseña: el usuario cambia la suya con la actual; el admin resetea cualquiera (auditado).
    ''' </summary>
    Public Class UsuarioServicio
        Private ReadOnly _usuarios As IUsuarioRepositorio
        Private ReadOnly _catalogos As ICatalogoRepositorio

        Public Sub New()
            Me.New(New UsuarioRepositorio(), New CatalogoRepositorio())
        End Sub

        Public Sub New(usuarios As IUsuarioRepositorio, catalogos As ICatalogoRepositorio)
            _usuarios = usuarios
            _catalogos = catalogos
        End Sub

        ''' <summary>Alta de usuario; password hasheada con PBKDF2; solo Administrador.</summary>
        Public Function Crear(nombreUsuario As String, password As String, nombreCompleto As String,
                              email As String, rolId As Integer, usuarioActual As Usuario,
                              ip As String) As ResultadoServicio(Of Usuario)
            Try
                Autorizador.Exigir(usuarioActual, Permiso.AdministrarUsuarios)

                Dim errorForm = ValidarFormulario(nombreUsuario, password, nombreCompleto, email, rolId)
                If errorForm IsNot Nothing Then Return ResultadoServicio(Of Usuario).Fallo(errorForm)

                If _usuarios.ExisteNombre(nombreUsuario.Trim()) Then
                    Return ResultadoServicio(Of Usuario).Fallo("Ya existe un usuario con el nombre '" & nombreUsuario.Trim() & "'.")
                End If

                Dim hash As String = PasswordHasher.Hash(password)
                Dim nuevo As New Usuario() With {
                    .NombreUsuario = nombreUsuario.Trim(),
                    .HashPassword = hash,
                    .NombreCompleto = nombreCompleto.Trim(),
                    .Email = email.Trim(),
                    .RolId = rolId,
                    .Activo = True,
                    .IntentosFallidos = 0
                }
                Dim id As Integer = _usuarios.Insertar(nuevo)
                nuevo.UsuarioId = id

                RegistroAuditoria.Escribir(usuarioActual.NombreUsuario, ip,
                    ConstantesDominio.AudCrudUsuario, ConstantesDominio.EntidadUsuario,
                    "Alta de usuario '" & nuevo.NombreUsuario & "' (" & nuevo.NombreCompleto &
                    "), email '" & nuevo.Email & "', rolId " & rolId & ".",
                    ConstantesDominio.AuditoriaExitoso)
                Return ResultadoServicio(Of Usuario).Ok(nuevo, "Usuario creado correctamente.")
            Catch denegado As ExcepcionAccesoDenegado
                RegistroAuditoria.Denegado(usuarioActual?.NombreUsuario, ip, denegado.RecursoDenegado, denegado.Message)
                Throw
            Catch ex As Exception
                Throw RegistrarError(ex, "UsuarioServicio.Crear", usuarioActual)
            End Try
        End Function

        ''' <summary>Modificación de datos NO sensibles (nombre, email, rol, activo). Solo Admin.</summary>
        Public Function Modificar(usuarioId As Integer, nombreCompleto As String, email As String,
                                  rolId As Integer, activo As Boolean, usuarioActual As Usuario,
                                  ip As String) As ResultadoServicio(Of Usuario)
            Try
                Autorizador.Exigir(usuarioActual, Permiso.AdministrarUsuarios)

                Dim objetivo As Usuario = _usuarios.ObtenerPorId(usuarioId)
                If objetivo Is Nothing Then Return ResultadoServicio(Of Usuario).Fallo("El usuario no existe.")

                Dim errNombre = Validaciones.ValidarLongitudTexto(nombreCompleto, 3, 100, "El nombre completo")
                If errNombre IsNot Nothing Then Return ResultadoServicio(Of Usuario).Fallo(errNombre)
                Dim errEmail = ValidarEmail(email)
                If errEmail IsNot Nothing Then Return ResultadoServicio(Of Usuario).Fallo(errEmail)
                If Not ExisteRol(rolId) Then
                    Return ResultadoServicio(Of Usuario).Fallo("El rol indicado no existe.")
                End If

                ' Protección: nadie puede desactivar/degradar su propia cuenta (autodesactivación).
                If objetivo.UsuarioId = usuarioActual.UsuarioId Then
                    If Not activo Then
                        Return ResultadoServicio(Of Usuario).Fallo("No puede desactivar su propia cuenta.")
                    End If
                    If rolId <> usuarioActual.RolId Then
                        Return ResultadoServicio(Of Usuario).Fallo("No puede cambiar el rol de su propia cuenta.")
                    End If
                End If
                ' Protección: siempre debe quedar al menos un administrador activo.
                If (Not activo OrElse rolId <> usuarioActual.RolId) AndAlso
                   objetivo.RolNombre = ConstantesDominio.RolAdministrador AndAlso
                   objetivo.Activo Then
                    Dim adminsActivos As Integer = 0
                    For Each u In _usuarios.ListarTodos()
                        If u.Activo AndAlso u.RolNombre = ConstantesDominio.RolAdministrador Then
                            adminsActivos += 1
                        End If
                    Next
                    If adminsActivos <= 1 Then
                        Return ResultadoServicio(Of Usuario).Fallo(
                            "Operación bloqueada: debe permanecer al menos un administrador activo.")
                    End If
                End If

                Dim anterior As String =
                    "nombre='" & objetivo.NombreCompleto & "', email='" & objetivo.Email &
                    "', rolId=" & objetivo.RolId & ", activo=" & objetivo.Activo.ToString()

                objetivo.NombreCompleto = nombreCompleto.Trim()
                objetivo.Email = email.Trim()
                objetivo.RolId = rolId
                objetivo.Activo = activo
                If Not _usuarios.Actualizar(objetivo) Then
                    Return ResultadoServicio(Of Usuario).Fallo("No fue posible guardar los cambios (conflicto de concurrencia).")
                End If

                Dim nuevoEstado As String =
                    "nombre='" & objetivo.NombreCompleto & "', email='" & objetivo.Email &
                    "', rolId=" & objetivo.RolId & ", activo=" & objetivo.Activo.ToString()
                RegistroAuditoria.Escribir(usuarioActual.NombreUsuario, ip,
                    ConstantesDominio.AudCrudUsuario, ConstantesDominio.EntidadUsuario,
                    "Modificación de usuario '" & objetivo.NombreUsuario & "'. Anterior: " & anterior &
                    " | Nuevo: " & nuevoEstado,
                    ConstantesDominio.AuditoriaExitoso)
                Return ResultadoServicio(Of Usuario).Ok(objetivo, "Usuario actualizado correctamente.")
            Catch denegado As ExcepcionAccesoDenegado
                RegistroAuditoria.Denegado(usuarioActual?.NombreUsuario, ip, denegado.RecursoDenegado, denegado.Message)
                Throw
            Catch ex As Exception
                Throw RegistrarError(ex, "UsuarioServicio.Modificar", usuarioActual)
            End Try
        End Function

        ''' <summary>
        ''' Cambio de contraseña. Si actorEsAdministrador, se resetea la contraseña de destinoId
        ''' sin exigir la actual (auditado como reset); si no, el usuario cambia la suya
        ''' y debe proporcionar la actual válida.
        ''' </summary>
        Public Function CambiarPassword(destinoId As Integer, passwordActual As String,
                                        passwordNueva As String, actorEsAdministrador As Boolean,
                                        usuarioActual As Usuario, ip As String) As ResultadoServicio
            Try
                If actorEsAdministrador Then
                    ' Solo un Administrador puede resetear la contraseña de otros.
                    Autorizador.Exigir(usuarioActual, Permiso.AdministrarUsuarios)
                End If

                Dim destino As Usuario = _usuarios.ObtenerPorId(destinoId)
                If destino Is Nothing Then Return ResultadoServicio.Fallo("El usuario destino no existe.")

                Dim errPolitica = PoliticaPassword.Validar(passwordNueva)
                If errPolitica.Count > 0 Then
                    Return ResultadoServicio.Fallo(String.Join(" ", errPolitica))
                End If

                If Not actorEsAdministrador Then
                    ' El usuario solo cambia SU contraseña: debe conocer la actual.
                    If Not PasswordHasher.Verificar(passwordActual, usuarioActual.HashPassword) Then
                        RegistroAuditoria.Escribir(usuarioActual.NombreUsuario, ip,
                            ConstantesDominio.AudCrudUsuario, ConstantesDominio.EntidadUsuario,
                            "Cambio de contraseña RECHAZADO: contraseña actual incorrecta para '" &
                            usuarioActual.NombreUsuario & "'.", ConstantesDominio.AuditoriaFallido)
                        Return ResultadoServicio.Fallo("La contraseña actual no es correcta.")
                    End If
                    If destinoId <> usuarioActual.UsuarioId Then
                        Return ResultadoServicio.Fallo("Sin permisos para cambiar la contraseña de otro usuario.")
                    End If
                End If

                Dim hashNuevo As String = PasswordHasher.Hash(passwordNueva)
                _usuarios.CambiarPassword(destinoId, hashNuevo)
                ' Tras un cambio exitoso se limpia el bloqueo y los intentos.
                _usuarios.ActualizarIntentos(destinoId, 0, Nothing)

                Dim accion As String = If(actorEsAdministrador, "Reset de contraseña", "Cambio de contraseña")
                RegistroAuditoria.Escribir(usuarioActual.NombreUsuario, ip,
                    ConstantesDominio.AudCrudUsuario, ConstantesDominio.EntidadUsuario,
                    accion & " del usuario '" & destino.NombreUsuario & "' (hash nuevo generado, 120k iteraciones PBKDF2).",
                    ConstantesDominio.AuditoriaExitoso)
                Return ResultadoServicio.Ok(accion & " realizado correctamente.")
            Catch denegado As ExcepcionAccesoDenegado
                RegistroAuditoria.Denegado(usuarioActual?.NombreUsuario, ip, denegado.RecursoDenegado, denegado.Message)
                Throw
            Catch ex As Exception
                Throw RegistrarError(ex, "UsuarioServicio.CambiarPassword", usuarioActual)
            End Try
        End Function

        Public Function ListarTodos(usuarioActual As Usuario) As List(Of Usuario)
            Autorizador.Exigir(usuarioActual, Permiso.AdministrarUsuarios)
            Return _usuarios.ListarTodos()
        End Function

        Public Function ListarResponsables(usuarioActual As Usuario) As List(Of Usuario)
            Autorizador.Exigir(usuarioActual, Permiso.CrearIncidente)
            Return _usuarios.ListarResponsables()
        End Function

        ' ============================ AYUDAS ============================

        Private Shared Function ValidarFormulario(nombreUsuario As String, password As String,
                                                  nombreCompleto As String, email As String,
                                                  rolId As Integer) As String
            If Not Validaciones.RegexNombreUsuario.IsMatch(If(nombreUsuario, "").Trim()) Then
                Return "El nombre de usuario debe tener 3-50 caracteres y solo letras, números, punto, guion bajo o guion."
            End If
            Dim errPolitica = PoliticaPassword.Validar(password)
            If errPolitica.Count > 0 Then Return String.Join(" ", errPolitica)
            Dim errNombre = Validaciones.ValidarLongitudTexto(nombreCompleto, 3, 100, "El nombre completo")
            If errNombre IsNot Nothing Then Return errNombre
            Return ValidarEmail(email)
        End Function

        Private Shared Function ValidarEmail(email As String) As String
            If String.IsNullOrWhiteSpace(email) Then Return "El email es obligatorio."
            Dim e As String = email.Trim()
            If e.Length < 5 OrElse e.Length > 120 OrElse Not e.Contains("@"c) OrElse Not e.Contains("."c) Then
                Return "El email no tiene un formato válido."
            End If
            Return Nothing
        End Function

        Private Function ExisteRol(rolId As Integer) As Boolean
            Return _catalogos.ListarRoles().Any(Function(r) r.RolId = rolId)
        End Function

        Private Shared Function RegistrarError(ex As Exception, contexto As String,
                                               usuarioActual As Usuario) As ExcepcionServicio
            Dim codigo = RegistroErrores.Registrar(ex, contexto, Nothing, usuarioActual?.NombreUsuario)
            Dim e As New ExcepcionServicio("Ocurrió un error con la gestión de usuarios. Código: " & codigo, ex)
            e.CodigoCorrelacion = codigo
            Return e
        End Function
    End Class
End Namespace
