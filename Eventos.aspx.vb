Imports System.Globalization
Imports lab_1.BLL.Servicios
Imports lab_1.BLL.Utilidades
Imports lab_1.DAL.Repositorios
Imports lab_1.Entidades

''' <summary>
''' Gestión de eventos: registro individual (form), lote de prueba (TODO/NADA),
''' CSV (validación fila a fila con reporte de rechazos) y listado paginado.
''' Auditor: sin paneles de escritura (Visible=False) + servidor rechaza igual.
''' </summary>
Public Class EventosPage
    Inherits PaginaSegura

    Protected lblMensaje As Label
    Protected panelRegistro As HtmlGenericControl
    Protected panelCarga As HtmlGenericControl
    Protected txtFecha As TextBox
    Protected txtUsuarioEventos As TextBox
    Protected ddlTipo As DropDownList
    Protected ddlRecurso As DropDownList
    Protected txtIp As TextBox
    Protected ddlResultado As DropDownList
    Protected txtDescripcion As TextBox
    Protected WithEvents btnRegistrar As Button
    Protected WithEvents btnDatosPrueba As Button
    Protected fuCsv As FileUpload
    Protected WithEvents btnCsv As Button
    Protected txtFUsuario As TextBox
    Protected ddlFTipo As DropDownList
    Protected ddlFResultado As DropDownList
    Protected txtFDesde As TextBox
    Protected txtFHasta As TextBox
    Protected WithEvents btnFiltrar As Button
    Protected gvEventos As GridView

    Protected _paginaActual As Integer = 1
    Protected _totalPaginas As Integer = 1
    Protected _totalRegistros As Integer = 0

    Private ReadOnly _servicio As New EventoServicio()
    Private ReadOnly _catalogos As New CatalogoRepositorio()

    Protected Sub Page_Load(sender As Object, e As EventArgs) Handles Me.Load
        ExigirPermiso(Permiso.GestionarEventos)

        Dim puedeCargar As Boolean = TienePermiso(Permiso.CargarDatosPrueba)
        panelRegistro.Visible = True
        panelCarga.Visible = puedeCargar
        btnDatosPrueba.Visible = puedeCargar

        If Not IsPostBack Then
            CargarCatalogos()
            txtFecha.Text = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm")
            CargarListado(1)
        End If
    End Sub

    ' ============================ REGISTRO INDIVIDUAL ============================

    Protected Sub btnRegistrar_Click(sender As Object, e As EventArgs) Handles btnRegistrar.Click
        Try
            Dim fechaUtc As DateTime
            If Not DateTime.TryParse(txtFecha.Text, CultureInfo.InvariantCulture,
                                      DateTimeStyles.AdjustToUniversal Or DateTimeStyles.AssumeUniversal, fechaUtc) Then
                Mostrar("La fecha y hora debe ser válida (formato ISO, UTC).", False)
                Return
            End If

            Dim evento As New EventoSeguridad() With {
                .FechaHoraUtc = DateTime.SpecifyKind(fechaUtc, DateTimeKind.Utc),
                .UsuarioEventos = txtUsuarioEventos.Text.Trim(),
                .TipoEventoId = Integer.Parse(ddlTipo.SelectedValue),
                .IpOrigen = txtIp.Text.Trim(),
                .Resultado = ddlResultado.SelectedValue,
                .Descripcion = txtDescripcion.Text.Trim()
            }
            If Not String.IsNullOrEmpty(ddlRecurso.SelectedValue) Then
                Dim rec As Recurso = _catalogos.ObtenerRecursoPorCodigo(ddlRecurso.SelectedValue)
                evento.RecursoId = rec.RecursoId
                evento.RecursoNombre = rec.Nombre
                evento.SensibilidadRecurso = rec.Sensibilidad
            End If
            Dim tipo As TipoEvento = _catalogos.ObtenerTipoEventoPorCodigo(ddlTipo.SelectedValue)
            evento.TipoEventoNombre = tipo.Nombre
            evento.GravedadBase = tipo.GravedadBase

            Dim r = _servicio.Registrar(evento, UsuarioActual, IpCliente, DateTime.UtcNow)
            Mostrar(r.Mensaje, r.Exitoso)
            If r.Exitoso Then CargarListado(1)
        Catch denegado As ExcepcionAccesoDenegado
            ManejarAccesoDenegado(denegado)
        Catch ex As ExcepcionServicio
            ManejarErrorServicio(ex)
        End Try
    End Sub

    ' ============================ CARGA MASIVA ============================

    Protected Sub btnDatosPrueba_Click(sender As Object, e As EventArgs) Handles btnDatosPrueba.Click
        Try
            Dim r = _servicio.CargarDatosPrueba(UsuarioActual, IpCliente, DateTime.UtcNow)
            Mostrar(r.Mensaje, r.Exitoso)
            If r.Exitoso Then CargarListado(1)
        Catch denegado As ExcepcionAccesoDenegado
            ManejarAccesoDenegado(denegado)
        Catch ex As ExcepcionServicio
            ManejarErrorServicio(ex)
        End Try
    End Sub

    Protected Sub btnCsv_Click(sender As Object, e As EventArgs) Handles btnCsv.Click
        Try
            If fuCsv Is Nothing OrElse Not fuCsv.HasFile Then
                Mostrar("Seleccione un archivo CSV.", False)
                Return
            End If
            If Not fuCsv.FileName.ToLowerInvariant().EndsWith(".csv") Then
                Mostrar("El archivo debe tener extensión .csv.", False)
                Return
            End If
            If fuCsv.FileContent.Length > 1024 * 1024 Then
                Mostrar("El archivo supera el límite de 1 MB.", False)
                Return
            End If

            Dim contenido As String
            Using reader As New System.IO.StreamReader(fuCsv.FileContent, System.Text.Encoding.UTF8)
                contenido = reader.ReadToEnd()
            End Using

            Dim r = _servicio.CargarCsv(contenido, UsuarioActual, IpCliente, DateTime.UtcNow)
            If Not r.Exitoso Then
                Mostrar(r.Mensaje, False)
                Return
            End If
            Dim detalle As String = r.Mensaje
            If r.Dato.Rechazadas.Count > 0 Then
                detalle &= " Filas rechazadas: " &
                    String.Join("; ", r.Dato.Rechazadas.Select(Function(f) "fila " & f.NumeroFila & ": " & f.Motivo))
            End If
            Mostrar(detalle, True)
            CargarListado(1)
        Catch denegado As ExcepcionAccesoDenegado
            ManejarAccesoDenegado(denegado)
        Catch ex As ExcepcionServicio
            ManejarErrorServicio(ex)
        End Try
    End Sub

    ' ============================ LISTADO ============================

    Protected Sub btnFiltrar_Click(sender As Object, e As EventArgs) Handles btnFiltrar.Click
        CargarListado(1)
    End Sub

    Protected Sub gvEventos_PageIndexChanging(sender As Object, e As GridViewPageEventArgs)
        CargarListado(e.NewPageIndex + 1)
    End Sub

    Private Sub CargarListado(pagina As Integer)
        Dim filtro As New FiltroEventos() With {.Pagina = pagina, .TamanoPagina = 20}
        If Not String.IsNullOrWhiteSpace(txtFUsuario.Text) Then filtro.UsuarioEventos = txtFUsuario.Text.Trim()
        If Not String.IsNullOrEmpty(ddlFTipo.SelectedValue) Then
            filtro.TipoEventoId = _catalogos.ObtenerTipoEventoPorCodigo(ddlFTipo.SelectedValue).TipoEventoId
        End If
        If Not String.IsNullOrEmpty(ddlFResultado.SelectedValue) Then filtro.Resultado = ddlFResultado.SelectedValue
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

        Dim r As ResultadoPaginado(Of EventoSeguridad) = _eventosRepositorio.Listar(filtro)
        gvEventos.DataSource = r.Elementos
        gvEventos.PageIndex = Math.Max(0, r.Pagina - 1)
        gvEventos.DataBind()
        _paginaActual = r.Pagina
        _totalPaginas = r.TotalPaginas
        _totalRegistros = r.TotalRegistros
    End Sub

    Private ReadOnly _eventosRepositorio As New EventoRepositorio()

    ' ============================ AYUDAS ============================

    Private Sub CargarCatalogos()
        ddlTipo.DataSource = _catalogos.ListarTiposEvento()
        ddlTipo.DataTextField = "Nombre"
        ddlTipo.DataValueField = "Codigo"
        ddlTipo.DataBind()

        ddlFTipo.DataSource = _catalogos.ListarTiposEvento()
        ddlFTipo.DataTextField = "Nombre"
        ddlFTipo.DataValueField = "Codigo"
        ddlFTipo.DataBind()
        ddlFTipo.Items.Insert(0, New ListItem("(todos)", ""))

        Dim recursos = _catalogos.ListarRecursos()
        ddlRecurso.DataSource = recursos
        ddlRecurso.DataTextField = "Nombre"
        ddlRecurso.DataValueField = "Codigo"
        ddlRecurso.DataBind()
        ddlRecurso.Items.Insert(0, New ListItem("(sin recurso)", ""))

        ddlResultado.Items.Add(New ListItem(ConstantesDominio.ResultadoExitosa))
        ddlResultado.Items.Add(New ListItem(ConstantesDominio.ResultadoFallida))
        ddlFResultado.Items.Add(New ListItem("(todos)", ""))
        ddlFResultado.Items.Add(New ListItem(ConstantesDominio.ResultadoExitosa))
        ddlFResultado.Items.Add(New ListItem(ConstantesDominio.ResultadoFallida))
    End Sub

    Private Sub Mostrar(texto As String, ok As Boolean)
        lblMensaje.Text = Server.HtmlEncode(texto)
        lblMensaje.CssClass = If(ok, "mensaje mensaje-ok", "mensaje mensaje-error")
        lblMensaje.Visible = True
    End Sub
End Class
