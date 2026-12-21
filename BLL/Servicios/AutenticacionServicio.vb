Imports lab_1.BLL.Seguridad
Imports lab_1.BLL.Utilidades
Imports lab_1.DAL.Interfaces
Imports lab_1.DAL.Repositorios
Imports lab_1.Entidades

Namespace BLL.Servicios
    ''' <summary>Resultado del intento de login (mensaje SIEMPRE genérico si falla).</summary>
    Public Class ResultadoLogin
        Public Property Exitoso As Boolean
        ''' <summary>Mensaje genérico: no revela si el usuario existe.</summary>
        Public Property Mensaje As String
        Public Property Usuario As Usuario
    End Class

    ''' <summary>
    ''' Autenticación defensiva:
    '''   - 5 logins fallidos → bloqueo temporal de 15 min.
    '''   - Mensaje "Credenciales inválidas." en cualquier fallo (no enumera usuarios).
    '''     Única excepción: si la contraseña ES correcta pero la cuenta está bloqueada,
    '''     se informa el bloqueo (el demostrante ya posee la contraseña; no hay fuga).
    '''   - Verificación de hash en tiempo constante (PasswordHasher).
    '''   - Todo acceso queda en AuditoriaSistema (exitoso/fallido, usuario, IP, fecha).
    ''' </summary>
    Public Class AutenticacionServicio
        Public Const MaxIntentosFallidos As Integer = 5
        Public Const MinutosBloqueo As Integer = 15
        Public Const MensajeCredencialesInvalidas As String = "Credenciales inválidas."

        Private ReadOnly _usuarios As IUsuarioRepositorio

        Public Sub New()
            Me.New(New UsuarioRepositorio())
        End Sub

        Public Sub New(usuarios As IUsuarioRepositorio)
            _usuarios = usuarios
        End Sub

        Public Function Autenticar(nombreUsuario As String, password As String, ip As String) As ResultadoLogin
            Dim ahoraUtc As DateTime = DateTime.UtcNow
            Try
                Dim nombre As String = If(nombreUsuario, "").Trim()
                If String.IsNullOrEmpty(nombre) OrElse String.IsNullOrEmpty(password) Then
                    Return Fallido(nombre, ip, "Intento de login con campos vacíos.")
                End If

                Dim usuario As Usuario = _usuarios.ObtenerPorNombre(nombre)
                If usuario Is Nothing Then
                    ' Usuario inexistente: mismo mensaje y misma auditoría que contraseña mala.
                    Return Fallido(nombre, ip, "Intento de login para usuario inexistente (dato no revelado al usuario).")
                End If

                Dim passwordCorrecta As Boolean = PasswordHasher.Verificar(password, usuario.HashPassword)

                Dim estaBloqueada As Boolean =
                    usuario.BloqueadoHastaUtc.HasValue AndAlso usuario.BloqueadoHastaUtc.Value > ahoraUtc
                If estaBloqueada Then
                    If passwordCorrecta Then
                        RegistroAuditoria.Escribir(usuario.NombreUsuario, ip,
                            ConstantesDominio.AudLoginFallido, ConstantesDominio.EntidadSesion,
                            "Login rechazado: cuenta bloqueada hasta " &
                            usuario.BloqueadoHastaUtc.Value.ToString("o") & ".", ConstantesDominio.AuditoriaFallido)
                        Return New ResultadoLogin() With {
                            .Exitoso = False,
                            .Mensaje = "Cuenta bloqueada temporalmente por intentos fallidos. " &
                                       "Inténtelo de nuevo después de las " &
                                       usuario.BloqueadoHastaUtc.Value.ToString("HH:mm") & " UTC."}
                    End If
                    Return FallidoConUsuario(usuario, ip, "Intento de login con cuenta bloqueada.")
                End If

                If Not passwordCorrecta Then
                    Dim intentos As Integer = usuario.IntentosFallidos + 1
                    Dim bloqueoHasta As DateTime? = Nothing
                    If intentos >= MaxIntentosFallidos Then
                        bloqueoHasta = ahoraUtc.AddMinutes(MinutosBloqueo)
                        intentos = 0   ' el contador se reinicia al bloquear
                    End If
                    _usuarios.ActualizarIntentos(usuario.UsuarioId, intentos, bloqueoHasta)
                    Dim detalle As String =
                        "Intento fallido (" & If(bloqueoHasta.HasValue,
                            "bloqueo de " & MinutosBloqueo & " min aplicado", intentos & " de " & MaxIntentosFallidos) & ")."
                    Return FallidoConUsuario(usuario, ip, detalle)
                End If

                If Not usuario.Activo Then
                    RegistroAuditoria.Escribir(usuario.NombreUsuario, ip,
                        ConstantesDominio.AudLoginFallido, ConstantesDominio.EntidadSesion,
                        "Login rechazado: usuario inactivo.", ConstantesDominio.AuditoriaFallido)
                    Return New ResultadoLogin() With {
                        .Exitoso = False, .Mensaje = MensajeCredencialesInvalidas}
                End If

                ' Éxito: reinicia contadores y audita.
                If usuario.IntentosFallidos <> 0 OrElse usuario.BloqueadoHastaUtc.HasValue Then
                    _usuarios.ActualizarIntentos(usuario.UsuarioId, 0, Nothing)
                End If
                RegistroAuditoria.Escribir(usuario.NombreUsuario, ip,
                    ConstantesDominio.AudLoginExitoso, ConstantesDominio.EntidadSesion,
                    "Login correcto con rol '" & usuario.RolNombre & "'.", ConstantesDominio.AuditoriaExitoso)
                Return New ResultadoLogin() With {.Exitoso = True, .Usuario = usuario, .Mensaje = "Bienvenido."}
            Catch ex As Exception
                Dim codigo = RegistroErrores.Registrar(ex, "AutenticacionServicio.Autenticar", Nothing, nombreUsuario)
                Return New ResultadoLogin() With {
                    .Exitoso = False,
                    .Mensaje = "Ocurrió un error. Código: " & codigo}
            End Try
        End Function

        ''' <summary>Cierre de sesión auditado (la invalidación de cookie la hace la presentación).</summary>
        Public Sub RegistrarLogout(usuario As Usuario, ip As String)
            RegistroAuditoria.Escribir(If(usuario?.NombreUsuario, "(desconocido)"), ip,
                ConstantesDominio.AudLogout, ConstantesDominio.EntidadSesion,
                "Cierre de sesión.", ConstantesDominio.AuditoriaExitoso)
        End Sub

        Private Shared Function Fallido(nombre As String, ip As String, detalle As String) As ResultadoLogin
            RegistroAuditoria.Escribir(If(String.IsNullOrEmpty(nombre), Nothing, nombre), ip,
                ConstantesDominio.AudLoginFallido, ConstantesDominio.EntidadSesion,
                detalle, ConstantesDominio.AuditoriaFallido)
            Return New ResultadoLogin() With {.Exitoso = False, .Mensaje = MensajeCredencialesInvalidas}
        End Function

        Private Shared Function FallidoConUsuario(usuario As Usuario, ip As String, detalle As String) As ResultadoLogin
            RegistroAuditoria.Escribir(usuario.NombreUsuario, ip,
                ConstantesDominio.AudLoginFallido, ConstantesDominio.EntidadSesion,
                detalle, ConstantesDominio.AuditoriaFallido)
            Return New ResultadoLogin() With {.Exitoso = False, .Mensaje = MensajeCredencialesInvalidas}
        End Function
    End Class
End Namespace
