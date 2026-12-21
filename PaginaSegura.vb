Imports System.Web.Security
Imports lab_1.BLL.Seguridad
Imports lab_1.BLL.Utilidades
Imports lab_1.Entidades

''' <summary>
''' Página base de TODA página protegida. En OnInit (antes de que cualquier
''' página cargue datos) verifica:
'''   1) Cookie de Forms Authentication presente (si no → Login.aspx).
'''   2) Usuario reconstruido desde Session (si la sesión expiró → SignOut + Login).
''' Los permisos NO se delegan a la UI: cada página llama ExigirPermiso(...) y la
''' BLL vuelve a exigirlos (defensa en profundidad). Las denegaciones se auditan
''' y se responden con 403 real (no un 200 con mensaje).
''' </summary>
Public Class PaginaSegura
    Inherits Page

    ''' <summary>Clave de Session donde vive el objeto Usuario autenticado.</summary>
    Public Const ClaveSesionUsuario As String = "UsuarioActual"

    ''' <summary>Usuario autenticado actual (nunca Nothing tras OnInit en páginas bien formadas).</summary>
    Protected ReadOnly Property UsuarioActual As Usuario
        Get
            Return TryCast(Session(ClaveSesionUsuario), Usuario)
        End Get
    End Property

    ''' <summary>IP del cliente para auditoría (siempre presente; "0.0.0.0" si falta).</summary>
    Protected ReadOnly Property IpCliente As String
        Get
            Dim ip As String = Request.UserHostAddress
            Return If(String.IsNullOrEmpty(ip), "0.0.0.0", ip)
        End Get
    End Property

    Protected Overrides Sub OnInit(e As EventArgs)
        MyBase.OnInit(e)

        If Not Request.IsAuthenticated Then
            Session.Abandon()
            FormsAuthentication.RedirectToLoginPage()
            Return
        End If

        Dim usuario As Usuario = UsuarioActual
        If usuario Is Nothing Then
            ' Cookie válida pero sesión perdida/vencida: se cierra todo y se re-login.
            FormsAuthentication.SignOut()
            Session.Abandon()
            FormsAuthentication.RedirectToLoginPage()
            Return
        End If
        If Not usuario.Activo Then
            ' Desactivado en caliente (por un admin) mientras tenía sesión abierta.
            RegistroAuditoria.Escribir(usuario.NombreUsuario, IpCliente,
                ConstantesDominio.AudAccesoDenegado, ConstantesDominio.EntidadSesion,
                "Acceso bloqueado: la cuenta fue desactivada con sesión abierta.",
                ConstantesDominio.AuditoriaDenegado)
            FormsAuthentication.SignOut()
            Session.Abandon()
            FormsAuthentication.RedirectToLoginPage()
            Return
        End If
    End Sub

    ''' <summary>
    ''' Exige el permiso EN EL SERVIDOR. Si falta: auditoría + respuesta 403 real
    ''' con la página 403.aspx (la UI nunca decide quién entra).
    ''' </summary>
    Protected Sub ExigirPermiso(permisosRequeridos As Permiso)
        Try
            Autorizador.Exigir(UsuarioActual, permisosRequeridos)
        Catch denegado As ExcepcionAccesoDenegado
            RegistroAuditoria.Denegado(UsuarioActual?.NombreUsuario, IpCliente,
                                       denegado.RecursoDenegado, denegado.Message)
            Responder403()
        End Try
    End Sub

    ''' <summary>True si el usuario tiene el permiso (para pintar botones; nunca decide acceso).</summary>
    Protected Function TienePermiso(p As Permiso) As Boolean
        Return Autorizador.TienePermiso(UsuarioActual, p)
    End Function

    ''' <summary>
    ''' Manejo central de ExcepcionServicio: redirige a 500.aspx con el código de
    ''' correlación (lo único visible); el detalle ya quedó en ErroresSistema.
    ''' </summary>
    Protected Sub ManejarErrorServicio(ex As ExcepcionServicio)
        Dim codigo As String = ex.CodigoCorrelacion
        If String.IsNullOrEmpty(codigo) Then
            codigo = RegistroErrores.Registrar(ex, "PaginaSegura", Request.RawUrl, UsuarioActual?.NombreUsuario)
        End If
        Response.Clear()
        Response.Redirect("~/500.aspx?codigo=" & Server.UrlEncode(codigo), False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub

    ''' <summary>Manejo de ExcepcionAccesoDenegado lanzada desde la BLL (anti-IDOR etc.).</summary>
    Protected Sub ManejarAccesoDenegado(ex As ExcepcionAccesoDenegado)
        RegistroAuditoria.Denegado(UsuarioActual?.NombreUsuario, IpCliente,
                                   ex.RecursoDenegado, ex.Message)
        Responder403()
    End Sub

    Private Sub Responder403()
        Response.Clear()
        Response.StatusCode = 403
        Response.TrySkipIisCustomErrors = True
        Server.Transfer("~/403.aspx")
    End Sub

    ''' <summary>Convierte una fecha UTC del dominio a texto local para mostrar (siempre guardamos UTC).</summary>
    Protected Shared Function FormatoUtc(fechaUtc As DateTime?) As String
        If Not fechaUtc.HasValue Then Return "—"
        Return fechaUtc.Value.ToString("yyyy-MM-dd HH:mm") & " UTC"
    End Function
End Class
