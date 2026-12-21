Imports System.Web.Security
Imports lab_1.BLL.Servicios
Imports lab_1.Entidades

''' <summary>
''' Cierre de sesión: borra cookie de autenticación + sesión + variable global,
''' audita el logout y vuelve al login. El botón no puede ser forzado por GET
''' ajenos a la sesión actual (solo afecta a quien lo pulsa autenticado).
''' </summary>
Public Class LogoutPage
    Inherits Page

    Protected Sub Page_Load(sender As Object, e As EventArgs) Handles Me.Load
        Dim usuario As Usuario = TryCast(Session(PaginaSegura.ClaveSesionUsuario), Usuario)
        Dim ip As String = If(Request.UserHostAddress, "0.0.0.0")

        Dim servicio As New AutenticacionServicio()
        servicio.RegistrarLogout(usuario, ip)

        FormsAuthentication.SignOut()
        Session.Abandon()
        Session.Remove(PaginaSegura.ClaveSesionUsuario)

        Response.Redirect("~/Login.aspx", False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub
End Class
