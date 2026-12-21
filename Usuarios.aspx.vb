Imports lab_1.BLL.Servicios
Imports lab_1.BLL.Utilidades
Imports lab_1.Entidades

''' <summary>CRUD de usuarios (solo Admin). La BLL exige el permiso otra vez (defensa en profundidad).</summary>
Public Class UsuariosPage
    Inherits PaginaSegura

    Protected lblMensaje As Label
    Protected gvUsuarios As GridView
    Protected txtNUsuario As TextBox
    Protected txtNPassword As TextBox
    Protected txtNNombre As TextBox
    Protected txtNEmail As TextBox
    Protected ddlNRol As DropDownList
    Protected btnCrear As Button
    Protected panelEditar As HtmlGenericControl
    Protected lblEditando As Label
    Protected txtENombre As TextBox
    Protected txtEEmail As TextBox
    Protected ddlERol As DropDownList
    Protected chkEActivo As CheckBox
    Protected btnGuardar As Button
    Protected txtResetPassword As TextBox
    Protected btnReset As Button
    Protected txtPasswordActual As TextBox
    Protected txtPasswordNueva As TextBox
    Protected btnMiPassword As Button

    Private ReadOnly _servicio As New UsuarioServicio()

    Protected Sub Page_Load(sender As Object, e As EventArgs) Handles Me.Load
        ExigirPermiso(Permiso.AdministrarUsuarios)
        If Not IsPostBack Then
            CargarRoles()
            CargarListado()
        End If
    End Sub

    Private Sub CargarRoles()
        Dim catalogos As New DAL.Repositorios.CatalogoRepositorio()
        ddlNRol.DataSource = catalogos.ListarRoles()
        ddlNRol.DataTextField = "Nombre"
        ddlNRol.DataValueField = "RolId"
        ddlNRol.DataBind()
        ddlERol.DataSource = catalogos.ListarRoles()
        ddlERol.DataTextField = "Nombre"
        ddlERol.DataValueField = "RolId"
        ddlERol.DataBind()
    End Sub

    Private Sub CargarListado()
        gvUsuarios.DataSource = _servicio.ListarTodos(UsuarioActual)
        gvUsuarios.DataBind()
        panelEditar.Visible = False
    End Sub

    Protected Sub btnCrear_Click(sender As Object, e As EventArgs)
        Try
            Dim r = _servicio.Crear(txtNUsuario.Text, txtNPassword.Text, txtNNombre.Text,
                                    txtNEmail.Text, Integer.Parse(ddlNRol.SelectedValue),
                                    UsuarioActual, IpCliente)
            Mostrar(r.Mensaje, r.Exitoso)
            If r.Exitoso Then
                txtNUsuario.Text = "" : txtNPassword.Text = "" : txtNNombre.Text = "" : txtNEmail.Text = ""
                CargarListado()
            End If
        Catch denegado As ExcepcionAccesoDenegado
            ManejarAccesoDenegado(denegado)
        Catch ex As ExcepcionServicio
            ManejarErrorServicio(ex)
        End Try
    End Sub

    Protected Sub gvUsuarios_SelectedIndexChanged(sender As Object, e As EventArgs)
        Try
            Dim u As Usuario = _servicio.ListarTodos(UsuarioActual).
                FirstOrDefault(Function(x) x.UsuarioId = Integer.Parse(gvUsuarios.SelectedValue.ToString()))
            If u Is Nothing Then Return
            lblEditando.Text = Server.HtmlEncode(u.NombreUsuario)
            txtENombre.Text = u.NombreCompleto
            txtEEmail.Text = u.Email
            ddlERol.SelectedValue = u.RolId.ToString()
            chkEActivo.Checked = u.Activo
            ViewState("UsuarioEditar") = u.UsuarioId
            panelEditar.Visible = True
        Catch ex As ExcepcionServicio
            ManejarErrorServicio(ex)
        End Try
    End Sub

    Protected Sub btnGuardar_Click(sender As Object, e As EventArgs)
        Try
            Dim id As Integer = CInt(ViewState("UsuarioEditar"))
            Dim r = _servicio.Modificar(id, txtENombre.Text, txtEEmail.Text,
                                        Integer.Parse(ddlERol.SelectedValue), chkEActivo.Checked,
                                        UsuarioActual, IpCliente)
            Mostrar(r.Mensaje, r.Exitoso)
            If r.Exitoso Then CargarListado()
        Catch denegado As ExcepcionAccesoDenegado
            ManejarAccesoDenegado(denegado)
        Catch ex As ExcepcionServicio
            ManejarErrorServicio(ex)
        End Try
    End Sub

    Protected Sub btnReset_Click(sender As Object, e As EventArgs)
        Try
            Dim id As Integer = CInt(ViewState("UsuarioEditar"))
            Dim r = _servicio.CambiarPassword(id, Nothing, txtResetPassword.Text, True,
                                              UsuarioActual, IpCliente)
            Mostrar(r.Mensaje, r.Exitoso)
            If r.Exitoso Then txtResetPassword.Text = ""
        Catch denegado As ExcepcionAccesoDenegado
            ManejarAccesoDenegado(denegado)
        Catch ex As ExcepcionServicio
            ManejarErrorServicio(ex)
        End Try
    End Sub

    Protected Sub btnMiPassword_Click(sender As Object, e As EventArgs)
        Try
            Dim r = _servicio.CambiarPassword(UsuarioActual.UsuarioId, txtPasswordActual.Text,
                                              txtPasswordNueva.Text, False, UsuarioActual, IpCliente)
            Mostrar(r.Mensaje, r.Exitoso)
            If r.Exitoso Then
                txtPasswordActual.Text = "" : txtPasswordNueva.Text = ""
                ' El objeto en Session quedó con el hash anterior: se refresca.
                Dim refresco As New DAL.Repositorios.UsuarioRepositorio()
                Session(PaginaSegura.ClaveSesionUsuario) = refresco.ObtenerPorId(UsuarioActual.UsuarioId)
            End If
        Catch denegado As ExcepcionAccesoDenegado
            ManejarAccesoDenegado(denegado)
        Catch ex As ExcepcionServicio
            ManejarErrorServicio(ex)
        End Try
    End Sub

    Private Sub Mostrar(texto As String, ok As Boolean)
        lblMensaje.Text = Server.HtmlEncode(texto)
        lblMensaje.CssClass = If(ok, "mensaje mensaje-ok", "mensaje mensaje-error")
        lblMensaje.Visible = True
    End Sub
End Class
