Imports System.Threading
Imports System.Web.Optimization
Imports lab_1.BLL.Utilidades

Public Class Global_asax
    Inherits HttpApplication

    Sub Application_Start(sender As Object, e As EventArgs)
        RouteConfig.RegisterRoutes(RouteTable.Routes)
        BundleConfig.RegisterBundles(BundleTable.Bundles)
    End Sub

    ''' <summary>
    ''' Última red de seguridad: cualquier excepción no controlada se registra con
    ''' código de correlación (ErroresSistema o App_Data\log_errores.txt) y el
    ''' usuario ve 500.aspx con SOLO ese código (nunca stack traces ni SQL).
    ''' Los ThreadAbortException derivados de Response.Redirect se ignoran (son normales).
    ''' </summary>
    Sub Application_Error(sender As Object, e As EventArgs)
        Dim ex As Exception = Server.GetLastError()
        If ex Is Nothing Then Return
        If TypeOf ex Is ThreadAbortException Then Return

        Dim usuario As String = Nothing
        Try
            Dim u = Session("UsuarioActual")
            If u IsNot Nothing Then usuario = DirectCast(u, lab_1.Entidades.Usuario).NombreUsuario
        Catch
            ' La sesión puede no estar disponible en el momento del fallo.
        End Try

        Dim codigo As String = RegistroErrores.Registrar(ex, "Application_Error",
                                                         Request?.RawUrl, usuario)
        Server.ClearError()
        Response.Clear()
        Response.StatusCode = 500
        Response.TrySkipIisCustomErrors = True
        Response.Redirect("~/500.aspx?codigo=" & Server.UrlEncode(codigo), False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub
End Class
