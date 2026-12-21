Imports System.Globalization
Imports lab_1.BLL.Motor
Imports lab_1.BLL.Servicios
Imports lab_1.BLL.Utilidades
Imports lab_1.Entidades

''' <summary>
''' Incidentes: listado (Analista solo los suyos; Admin/Auditor todos), detalle con
''' línea de tiempo y transiciones. El acceso usa ObtenerConAutorizacion (anti-IDOR
''' en servidor); RowVer via ViewState para concurrencia optimista; la BLL valida
''' máquina de estados, justificación y cierre datado.
''' </summary>
Public Class IncidentesPage
    Inherits PaginaSegura

    Protected lblMensaje As Label
    Protected ddlFEstado As DropDownList
    Protected txtFDesde As TextBox
    Protected txtFHasta As TextBox
    Protected WithEvents btnFiltrar As Button
    Protected gvIncidentes As GridView
    Protected panelDetalle As HtmlGenericControl
    Protected lblCodigo As Label
    Protected lblEstado As Label
    Protected lblPrioridad As Label
    Protected lblResponsable As Label
    Protected lblCreado As Label
    Protected lblCerrado As Label
    Protected lblAcciones As Label
    Protected filaJustificacion As HtmlGenericControl
    Protected lblJustificacion As Label
    Protected rptTimeline As Repeater
    Protected panelTransiciones As HtmlGenericControl
    Protected ddlNuevoEstado As DropDownList
    Protected txtAcciones As TextBox
    Protected txtJustificacion As TextBox
    Protected btnCambiarEstado As Button

    Protected _paginaActual As Integer = 1
    Protected _totalPaginas As Integer = 1
    Protected _totalRegistros As Integer = 0

    Private ReadOnly _servicio As New IncidenteServicio()

    Protected Sub Page_Load(sender As Object, e As EventArgs) Handles Me.Load
        ExigirPermiso(Permiso.VerPanel)
        If Not IsPostBack Then
            CargarEstadosFiltro()
            CargarListado(1)
        End If
    End Sub

    ' ============================ LISTADO ============================

    Protected Sub btnFiltrar_Click(sender As Object, e As EventArgs) Handles btnFiltrar.Click
        CargarListado(1)
    End Sub

    Protected Sub gvIncidentes_PageIndexChanging(sender As Object, e As GridViewPageEventArgs)
        CargarListado(e.NewPageIndex + 1)
    End Sub

    Private Sub CargarListado(pagina As Integer)
        Dim filtro As New FiltroIncidentes() With {.Pagina = pagina, .TamanoPagina = 20}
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

        Dim r = _servicio.Listar(filtro, UsuarioActual)
        gvIncidentes.DataSource = r.Elementos
        gvIncidentes.PageIndex = Math.Max(0, r.Pagina - 1)
        gvIncidentes.DataBind()
        _paginaActual = r.Pagina
        _totalPaginas = r.TotalPaginas
        _totalRegistros = r.TotalRegistros
        panelDetalle.Visible = False
    End Sub

    ' ============================ DETALLE ============================

    Protected Sub gvIncidentes_SelectedIndexChanged(sender As Object, e As EventArgs)
        Try
            Dim incidenteId As Integer = Integer.Parse(gvIncidentes.SelectedValue.ToString())
            Dim incidente As Incidente = _servicio.ObtenerConAutorizacion(incidenteId, UsuarioActual, IpCliente)
            If incidente Is Nothing Then
                Mostrar("El incidente no existe.", False)
                Return
            End If
            MostrarDetalle(incidente)
        Catch denegado As ExcepcionAccesoDenegado
            ManejarAccesoDenegado(denegado)
        Catch ex As ExcepcionServicio
            ManejarErrorServicio(ex)
        End Try
    End Sub

    Private Sub MostrarDetalle(incidente As Incidente)
        lblCodigo.Text = Server.HtmlEncode(incidente.CodigoIncidente)
        lblEstado.Text = Server.HtmlEncode(incidente.Estado)
        lblPrioridad.Text = Server.HtmlEncode(incidente.Prioridad)
        lblResponsable.Text = Server.HtmlEncode(If(incidente.AnalistaNombre, "(sin asignar)"))
        lblCreado.Text = FormatoUtc(incidente.FechaCreacionUtc)
        lblCerrado.Text = FormatoUtc(incidente.FechaCierreUtc)
        lblAcciones.Text = Server.HtmlEncode(If(incidente.AccionesRealizadas, "(sin acciones registradas)"))
        filaJustificacion.Visible = Not String.IsNullOrEmpty(incidente.JustificacionCierre)
        lblJustificacion.Text = Server.HtmlEncode(If(incidente.JustificacionCierre, ""))

        Dim timeline = _servicio.ObtenerTimeline(incidente, UsuarioActual, IpCliente)
        rptTimeline.DataSource = timeline
        rptTimeline.DataBind()

        ' Transiciones: solo si el usuario puede gestionar Y el estado lo permite según la máquina.
        Dim puedeGestionar As Boolean = TienePermiso(Permiso.GestionarIncidente)
        Dim esAdmin As Boolean = UsuarioActual.RolNombre = ConstantesDominio.RolAdministrador
        panelTransiciones.Visible = puedeGestionar
        If puedeGestionar Then
            ddlNuevoEstado.Items.Clear()
            For Each destino In MaquinaEstadosIncidente.TransicionesPermitidas(incidente.Estado)
                ' La reapertura (estado final → Abierto) es exclusiva del Administrador.
                If destino = ConstantesDominio.IncAbierto AndAlso
                   MaquinaEstadosIncidente.EsEstadoFinal(incidente.Estado) AndAlso Not esAdmin Then
                    Continue For
                End If
                ddlNuevoEstado.Items.Add(New ListItem(destino))
            Next
            panelTransiciones.Visible = ddlNuevoEstado.Items.Count > 0
        End If

        ViewState("IncidenteSeleccionado") = incidente.IncidenteId
        ViewState("RowVer") = Convert.ToBase64String(incidente.RowVer)
        panelDetalle.Visible = True
    End Sub

    ' ============================ TRANSICIÓN ============================

    Protected Sub btnCambiarEstado_Click(sender As Object, e As EventArgs)
        Try
            Dim incidenteId As Integer = CInt(ViewState("IncidenteSeleccionado"))
            Dim rowVer As Byte() = Convert.FromBase64String(CStr(ViewState("RowVer")))

            Dim r = _servicio.CambiarEstado(incidenteId, ddlNuevoEstado.SelectedValue, txtAcciones.Text,
                                            txtJustificacion.Text, rowVer, UsuarioActual, IpCliente)
            Mostrar(r.Mensaje, r.Exitoso)
            If r.Exitoso Then
                CargarListado(_paginaActual)
                MostrarDetalle(r.Dato)
            End If
        Catch denegado As ExcepcionAccesoDenegado
            ManejarAccesoDenegado(denegado)
        Catch ex As ExcepcionServicio
            ManejarErrorServicio(ex)
        End Try
    End Sub

    ' ============================ AYUDAS ============================

    Private Sub CargarEstadosFiltro()
        ddlFEstado.Items.Add(New ListItem("(todos)", ""))
        ddlFEstado.Items.Add(New ListItem(ConstantesDominio.IncAbierto))
        ddlFEstado.Items.Add(New ListItem(ConstantesDominio.IncEnAnalisis))
        ddlFEstado.Items.Add(New ListItem(ConstantesDominio.IncContenido))
        ddlFEstado.Items.Add(New ListItem(ConstantesDominio.IncResuelto))
        ddlFEstado.Items.Add(New ListItem(ConstantesDominio.IncFalsoPositivo))
    End Sub

    Private Sub Mostrar(texto As String, ok As Boolean)
        lblMensaje.Text = Server.HtmlEncode(texto)
        lblMensaje.CssClass = If(ok, "mensaje mensaje-ok", "mensaje mensaje-error")
        lblMensaje.Visible = True
    End Sub
End Class
