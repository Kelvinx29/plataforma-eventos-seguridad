Imports lab_1.BLL.Servicios
Imports lab_1.BLL.Utilidades
Imports lab_1.Entidades
Imports Newtonsoft.Json

''' <summary>
''' Panel de reportes: tarjetas + gráficos Chart.js (local). Datos calculados en
''' servidor con parámetros SQL; el JSON se embebido ya serializado (sin concatenar
''' entradas del usuario al script: los gráficos solo muestran datos de la BD).
''' </summary>
Public Class _Default
    Inherits PaginaSegura

    Protected lblMensaje As Label
    Protected txtDesde As TextBox
    Protected txtHasta As TextBox
    Protected WithEvents btnAplicar As Button
    Protected WithEvents btnUltimos7 As Button
    Protected WithEvents btnTodo As Button
    Protected lblTotalEventos As Label
    Protected lblTotalAlertas As Label
    Protected lblPendientes As Label
    Protected lblTotalIncidentes As Label

    ' JSON embebido en el markup (solo datos de BD, ya serializados y con nombres seguros).
    Protected datosNivel As String = "{}"
    Protected datosTipos As String = "{}"
    Protected datosUsuarios As String = "{}"
    Protected datosEvolucion As String = "{}"

    Private ReadOnly _reportes As New ReporteServicio()

    Protected Sub Page_Load(sender As Object, e As EventArgs) Handles Me.Load
        ExigirPermiso(Permiso.VerPanel)
        If Not IsPostBack Then
            CargarPanel(Nothing, Nothing)
        End If
    End Sub

    Protected Sub btnAplicar_Click(sender As Object, e As EventArgs) Handles btnAplicar.Click
        Dim desde As DateTime? = Nothing
        Dim hasta As DateTime? = Nothing
        If Not String.IsNullOrWhiteSpace(txtDesde.Text) Then
            desde = DateTime.Parse(txtDesde.Text & "T00:00:00", Globalization.CultureInfo.InvariantCulture)
        End If
        If Not String.IsNullOrWhiteSpace(txtHasta.Text) Then
            hasta = DateTime.Parse(txtHasta.Text & "T23:59:59", Globalization.CultureInfo.InvariantCulture)
        End If
        CargarPanel(desde, hasta)
    End Sub

    Protected Sub btnUltimos7_Click(sender As Object, e As EventArgs) Handles btnUltimos7.Click
        CargarPanel(DateTime.UtcNow.AddDays(-7), DateTime.UtcNow)
    End Sub

    Protected Sub btnTodo_Click(sender As Object, e As EventArgs) Handles btnTodo.Click
        CargarPanel(Nothing, Nothing)
    End Sub

    Private Sub CargarPanel(desdeUtc As DateTime?, hastaUtc As DateTime?)
        Try
            Dim filtro As New FiltroPanel() With {
                .FechaDesdeUtc = desdeUtc, .FechaHastaUtc = hastaUtc}

            Dim tarjetas As TarjetasResumen = _reportes.ObtenerTarjetas(filtro, UsuarioActual)
            lblTotalEventos.Text = tarjetas.TotalEventosAnalizados.ToString()
            lblTotalAlertas.Text = tarjetas.TotalAlertasGeneradas.ToString()
            lblPendientes.Text = tarjetas.IncidentesPendientes.ToString()
            lblTotalIncidentes.Text = tarjetas.TotalIncidentes.ToString()

            datosNivel = Serializar(_reportes.AlertasPorNivel(filtro, UsuarioActual))
            datosTipos = Serializar(_reportes.TopTiposEventos(filtro, 8, UsuarioActual))
            datosUsuarios = Serializar(_reportes.TopUsuariosAlertas(filtro, 8, UsuarioActual))
            datosEvolucion = Serializar(_reportes.EvolucionIncidentes(filtro, UsuarioActual))
        Catch denegado As ExcepcionAccesoDenegado
            ManejarAccesoDenegado(denegado)
        Catch ex As ExcepcionServicio
            ManejarErrorServicio(ex)
        End Try
    End Sub

    ''' <summary>Serializa solo las propiedades Etiquetas/Valores (nada de HTML/JS arbitrario).</summary>
    Private Shared Function Serializar(serie As SerieGrafico) As String
        Dim json As New With {
            .Etiquetas = serie.Etiquetas.ToArray(),
            .Valores = serie.Valores.ToArray()}
        Return JsonConvert.SerializeObject(json)
    End Function
End Class
