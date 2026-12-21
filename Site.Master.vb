Imports lab_1.Entidades

''' <summary>
''' Navegación del sitio. Los enlaces de administración SOLO se pintan para Admin
''' (cosmético): la autorización real está en PaginaSegura (páginas) y en la BLL.
''' </summary>
Public Class SiteMaster
    Inherits MasterPage

    Protected lnkUsuarios As HtmlAnchor
    Protected lnkReglas As HtmlAnchor
    Protected lnkAuditoria As HtmlAnchor
    Protected sepAdmin As HtmlGenericControl
    Protected lnkEventos As HtmlAnchor
    Protected lnkAnalisis As HtmlAnchor
    Protected lblSesion As HtmlGenericControl

    Protected Sub Page_Load(sender As Object, e As EventArgs) Handles Me.Load
        Dim usuario As Usuario = TryCast(Session(PaginaSegura.ClaveSesionUsuario), Usuario)
        If usuario Is Nothing Then
            ' Sin sesión (p.ej. durante el login): menú mínimo.
            lnkUsuarios.Visible = False
            lnkReglas.Visible = False
            lnkAuditoria.Visible = False
            sepAdmin.Visible = False
            lnkEventos.Visible = False
            lnkAnalisis.Visible = False
            Return
        End If

        Dim esAdmin As Boolean = usuario.RolNombre = ConstantesDominio.RolAdministrador
        Dim esAuditor As Boolean = usuario.RolNombre = ConstantesDominio.RolAuditor

        lnkUsuarios.Visible = esAdmin
        lnkReglas.Visible = esAdmin
        lnkAuditoria.Visible = esAdmin
        sepAdmin.Visible = esAdmin
        ' El Auditor es solo lectura: no ve gestión de eventos ni ejecución de análisis.
        lnkEventos.Visible = Not esAuditor
        lnkAnalisis.Visible = Not esAuditor

        lblSesion.InnerHtml = Server.HtmlEncode(usuario.NombreUsuario) &
                              " · <span class=""rol"">" & Server.HtmlEncode(usuario.RolNombre) & "</span>"
    End Sub
End Class
