Imports System.Globalization
Imports lab_1.BLL.Seguridad
Imports lab_1.BLL.Utilidades
Imports lab_1.DAL.Repositorios
Imports lab_1.Entidades

''' <summary>Bitácora del sistema: solo Administrador, solo lectura, paginada con filtros parametrizados.</summary>
Public Class AuditoriaPage
    Inherits PaginaSegura

    Protected lblMensaje As Label
    Protected txtFUsuario As TextBox
    Protected txtFAccion As TextBox
    Protected txtFDesde As TextBox
    Protected txtFHasta As TextBox
    Protected WithEvents btnFiltrar As Button
    Protected gvAuditoria As GridView

    Protected _paginaActual As Integer = 1
    Protected _totalPaginas As Integer = 1
    Protected _totalRegistros As Integer = 0

    Private ReadOnly _repo As New AuditoriaRepositorio()

    Protected Sub Page_Load(sender As Object, e As EventArgs) Handles Me.Load
        ExigirPermiso(Permiso.VerAuditoria)
        If Not IsPostBack Then CargarListado(1)
    End Sub

    Protected Sub btnFiltrar_Click(sender As Object, e As EventArgs) Handles btnFiltrar.Click
        CargarListado(1)
    End Sub

    Protected Sub gvAuditoria_PageIndexChanging(sender As Object, e As GridViewPageEventArgs)
        CargarListado(e.NewPageIndex + 1)
    End Sub

    Private Sub CargarListado(pagina As Integer)
        Dim filtro As New FiltroAuditoria() With {.Pagina = pagina, .TamanoPagina = 25}
        If Not String.IsNullOrWhiteSpace(txtFUsuario.Text) Then filtro.Usuario = txtFUsuario.Text.Trim()
        If Not String.IsNullOrWhiteSpace(txtFAccion.Text) Then filtro.Accion = txtFAccion.Text.Trim()
        If Not String.IsNullOrWhiteSpace(txtFDesde.Text) Then
            filtro.FechaDesdeUtc = DateTime.Parse(txtFDesde.Text & "T00:00:00", CultureInfo.InvariantCulture)
        End If
        If Not String.IsNullOrWhiteSpace(txtFHasta.Text) Then
            filtro.FechaHastaUtc = DateTime.Parse(txtFHasta.Text & "T23:59:59", CultureInfo.InvariantCulture)
        End If
        Dim errorRango = Validaciones.ValidarRangoFechas(filtro.FechaDesdeUtc, filtro.FechaHastaUtc)
        If errorRango IsNot Nothing Then
            lblMensaje.Text = Server.HtmlEncode(errorRango)
            lblMensaje.CssClass = "mensaje mensaje-error"
            lblMensaje.Visible = True
            Return
        End If

        Dim r = _repo.Listar(filtro)
        gvAuditoria.DataSource = r.Elementos
        gvAuditoria.PageIndex = Math.Max(0, r.Pagina - 1)
        gvAuditoria.DataBind()
        _paginaActual = r.Pagina
        _totalPaginas = r.TotalPaginas
        _totalRegistros = r.TotalRegistros
    End Sub
End Class
