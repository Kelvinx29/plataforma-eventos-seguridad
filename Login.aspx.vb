Imports System.Web.Security
Imports lab_1.BLL.Servicios
Imports lab_1.BLL.Utilidades

''' <summary>
''' Login: única página accesible sin sesión. El fallo SIEMPRE muestra el mismo
''' mensaje genérico ("Credenciales inválidas.") — el servicio ya se encarga de no
''' revelar si el usuario existe. El éxito lanza la cookie de Forms Authentication
''' y reconstruye la sesión con el objeto Usuario (sin hash de contraseña).
''' </summary>
Public Class LoginPage
    Inherits Page

    Protected txtUsuario As TextBox
    Protected txtPassword As TextBox
    Protected WithEvents btnEntrar As Button
    Protected lblError As Label

    Protected Sub Page_Load(sender As Object, e As EventArgs) Handles Me.Load
        If Request.IsAuthenticated Then
            Response.Redirect("~/Default.aspx", False)
            Context.ApplicationInstance.CompleteRequest()
        End If
    End Sub

    Protected Sub btnEntrar_Click(sender As Object, e As EventArgs) Handles btnEntrar.Click
        Dim servicio As New AutenticacionServicio()
        Dim ip As String = If(Request.UserHostAddress, "0.0.0.0")
        Dim resultado As ResultadoLogin = servicio.Autenticar(txtUsuario.Text, txtPassword.Text, ip)

        If Not resultado.Exitoso Then
            lblError.Text = Server.HtmlEncode(resultado.Mensaje)
            lblError.Visible = True
            Return
        End If

        ' Cookie de Forms Authentication + objeto Usuario en Session (PaginaSegura lo lee).
        Session(PaginaSegura.ClaveSesionUsuario) = resultado.Usuario
        FormsAuthentication.RedirectFromLoginPage(resultado.Usuario.NombreUsuario, False)
    End Sub
End Class
