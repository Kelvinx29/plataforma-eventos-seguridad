Imports System.Globalization
Imports lab_1.BLL.Servicios
Imports lab_1.BLL.Utilidades
Imports lab_1.Entidades

''' <summary>
''' Alertas: listado paginado (todos los roles), detalle (explicación + desglose),
''' revisión/descarte (Admin/Analista) y creación de incidente (una alerta → un
''' incidente; la BLL rechaza duplicados). Auditor: solo lectura.
''' </summary>
Public Class AlertasPage
    Inherits PaginaSegura

    Protected lblMensaje As Label
    Protected txtFUsuario As TextBox
    Protected ddlFNivel As DropDownList
    Protected ddlFEstado As DropDownList
    Protected txtFDesde As TextBox
    Protected txtFHasta As TextBox
    Protected WithEvents btnFiltrar As Button
    Protected gvAlertas As GridView
    Protected panelDetalle As HtmlGenericControl
    Protected lblDetalleId As Label
    Protected lblDetalleRegla As Label
    Protected lblDetalleUsuario As Label
    Protected lblDetalleExplicacion As Label
    Protected lblDetalleDesglose As Label
    Protected lblDetalleEventos As Label
    Protected accionesAlerta As HtmlGenericControl
    Protected btnRevisada As Button
    Protected btnDescartar As Button
    Protected panelCrearIncidente As HtmlGenericControl
    Protected ddlResponsable As DropDownList
    Protected txtAcciones As TextBox
    Protected btnCrearIncidente As Button

    Protected _paginaActual As Integer = 1
    Protected _totalPaginas As Integer = 1
    Protected _totalRegistros As Integer = 0

    Private ReadOnly _alertas As New AlertaServicio()
    Private ReadOnly _incidentes As New IncidenteServicio()
    Private ReadOnly _usuarios As New UsuarioServicio()

    Protected Sub Page_Load(sender As Object, e As EventArgs) Handles Me.Load
        ExigirPermiso(Permiso.VerAlertas)
        If Not IsPostBack Then
            CargarCatalogos()
            CargarListado(1)
        End If
    End Sub

    ''' <summary>Clase CSS de la insignia según nivel (para el TemplateField).</summary>
    Protected Function ClaseInsignia(nivel As Object) As String
        Select Case If(nivel, "").ToString()
            Case ConstantesDominio.NivelBajo : Return "insignia insignia-bajo"
            Case ConstantesDominio.NivelMedio : Return "insignia insignia-medio"
            Case ConstantesDominio.NivelAlto : Return "insignia insignia-alto"
            Case ConstantesDominio.NivelCritico : Return "insignia insignia-critico"
            Case Else : Return "insignia insignia-neutra"
        End Select
    End Function

    ' ============================ LISTADO ============================

    Protected Sub btnFiltrar_Click(sender As Object, e As EventArgs) Handles btnFiltrar.Click
        CargarListado(1)
    End Sub

    Protected Sub gvAlertas_PageIndexChanging(sender As Object, e As GridViewPageEventArgs)
        CargarListado(e.NewPageIndex + 1)
    End Sub

    Private Sub CargarListado(pagina As Integer)
        Dim filtro As New FiltroAlertas() With {.Pagina = pagina, .TamanoPagina = 20}
        If Not String.IsNullOrWhiteSpace(txtFUsuario.Text) Then filtro.UsuarioEventos = txtFUsuario.Text.Trim()
        If Not String.IsNullOrEmpty(ddlFNivel.SelectedValue) Then filtro.NivelRiesgo = ddlFNivel.SelectedValue
        If Not String.IsNullOrEmpty(ddlFEstado.SelectedValue) Then filtro.Estado = ddlFEstado.SelectedValue
        If Not String.IsNullOrWhiteSpace(txtFDesde.Text) Then
            filtro.FechaDesdeUtc = DateTime.Parse(txtFDesde.Text & "T00:00:00", CultureInfo.InvariantCulture)
        End If
        If Not String.IsNullOrWhiteSpace(txtFHasta.Text) Then
            filtro.FechaHastaUtc = DateTime.Parse(txtFHasta.Text & "T23:59:59", CultureInfo.InvariantCulture)
        End If
        Dim errorRango = Validaciones.ValidarRangoFechas(filtro.FechaDesdeUtc, filtro.FechaHastaUtc)
        If errorRango IsNot Nothing Then
            Mostrar(errorRango, False)
            Return
        End If

        Dim r = _alertas.Listar(filtro, UsuarioActual)
        gvAlertas.DataSource = r.Elementos
        gvAlertas.PageIndex = Math.Max(0, r.Pagina - 1)
        gvAlertas.DataBind()
        _paginaActual = r.Pagina
        _totalPaginas = r.TotalPaginas
        _totalRegistros = r.TotalRegistros
        panelDetalle.Visible = False
    End Sub

    ' ============================ DETALLE ============================

    Protected Sub gvAlertas_SelectedIndexChanged(sender As Object, e As EventArgs)
        Try
            Dim alertaId As Long = CLng(gvAlertas.SelectedValue)
            Dim alerta As Alerta = _alertas.ObtenerDetalle(alertaId, UsuarioActual)
            If alerta Is Nothing Then
                Mostrar("La alerta no existe.", False)
                Return
            End If

            lblDetalleId.Text = alerta.AlertaId.ToString()
            lblDetalleRegla.Text = Server.HtmlEncode(alerta.ReglaNombre & " (" & alerta.ReglaCodigo & ")")
            lblDetalleUsuario.Text = Server.HtmlEncode(alerta.UsuarioEventos)
            lblDetalleExplicacion.Text = Server.HtmlEncode(alerta.Explicacion)
            lblDetalleDesglose.Text = Server.HtmlEncode(If(alerta.DesgloseFactores, "(sin desglose)")) &
                                      " — puntaje total: " & alerta.Puntaje
            lblDetalleEventos.Text = Server.HtmlEncode(String.Join(", ", alerta.EventosOrigenIds))

            Dim puedeGestionar As Boolean = TienePermiso(Permiso.GestionarEventos)
            accionesAlerta.Visible = puedeGestionar AndAlso
                alerta.Estado <> ConstantesDominio.AlertaAsociadaIncidente
            btnRevisada.Visible = alerta.Estado <> ConstantesDominio.AlertaRevisada
            btnDescartar.Visible = alerta.Estado <> ConstantesDominio.AlertaDescartada

            Dim puedeCrearIncidente As Boolean = TienePermiso(Permiso.CrearIncidente) AndAlso
                alerta.Estado <> ConstantesDominio.AlertaAsociadaIncidente
            panelCrearIncidente.Visible = puedeCrearIncidente
            If puedeCrearIncidente Then
                ddlResponsable.DataSource = _usuarios.ListarResponsables(UsuarioActual)
                ddlResponsable.DataTextField = "NombreCompleto"
                ddlResponsable.DataValueField = "UsuarioId"
                ddlResponsable.DataBind()
            End If

            panelDetalle.Visible = True
            ViewState("AlertaSeleccionada") = alertaId
        Catch denegado As ExcepcionAccesoDenegado
            ManejarAccesoDenegado(denegado)
        Catch ex As ExcepcionServicio
            ManejarErrorServicio(ex)
        End Try
    End Sub

    ' ============================ ACCIONES ============================

    Protected Sub btnRevisada_Click(sender As Object, e As EventArgs)
        CambiarEstadoAlerta(ConstantesDominio.AlertaRevisada)
    End Sub

    Protected Sub btnDescartar_Click(sender As Object, e As EventArgs)
        CambiarEstadoAlerta(ConstantesDominio.AlertaDescartada)
    End Sub

    Private Sub CambiarEstadoAlerta(estado As String)
        Try
            Dim alertaId As Long = CLng(ViewState("AlertaSeleccionada"))
            Dim r = _alertas.CambiarEstado(alertaId, estado, UsuarioActual, IpCliente)
            Mostrar(r.Mensaje, r.Exitoso)
            If r.Exitoso Then CargarListado(_paginaActual)
        Catch denegado As ExcepcionAccesoDenegado
            ManejarAccesoDenegado(denegado)
        Catch ex As ExcepcionServicio
            ManejarErrorServicio(ex)
        End Try
    End Sub

    Protected Sub btnCrearIncidente_Click(sender As Object, e As EventArgs)
        Try
            Dim alertaId As Long = CLng(ViewState("AlertaSeleccionada"))
            Dim r = _incidentes.CrearDesdeAlerta(alertaId, Integer.Parse(ddlResponsable.SelectedValue),
                                                 txtAcciones.Text, UsuarioActual, IpCliente)
            Mostrar(r.Mensaje, r.Exitoso)
            If r.Exitoso Then
                CargarListado(_paginaActual)
                Response.Redirect("~/Incidentes.aspx", False)
                Context.ApplicationInstance.CompleteRequest()
            End If
        Catch denegado As ExcepcionAccesoDenegado
            ManejarAccesoDenegado(denegado)
        Catch ex As ExcepcionServicio
            ManejarErrorServicio(ex)
        End Try
    End Sub

    ' ============================ AYUDAS ============================

    Private Sub CargarCatalogos()
        ddlFNivel.Items.Add(New ListItem("(todos)", ""))
        ddlFNivel.Items.Add(New ListItem(ConstantesDominio.NivelBajo))
        ddlFNivel.Items.Add(New ListItem(ConstantesDominio.NivelMedio))
        ddlFNivel.Items.Add(New ListItem(ConstantesDominio.NivelAlto))
        ddlFNivel.Items.Add(New ListItem(ConstantesDominio.NivelCritico))

        ddlFEstado.Items.Add(New ListItem("(todos)", ""))
        ddlFEstado.Items.Add(New ListItem(ConstantesDominio.AlertaNueva))
        ddlFEstado.Items.Add(New ListItem(ConstantesDominio.AlertaRevisada))
        ddlFEstado.Items.Add(New ListItem(ConstantesDominio.AlertaDescartada))
        ddlFEstado.Items.Add(New ListItem(ConstantesDominio.AlertaAsociadaIncidente))
    End Sub

    Private Sub Mostrar(texto As String, ok As Boolean)
        lblMensaje.Text = Server.HtmlEncode(texto)
        lblMensaje.CssClass = If(ok, "mensaje mensaje-ok", "mensaje mensaje-error")
        lblMensaje.Visible = True
    End Sub
End Class
