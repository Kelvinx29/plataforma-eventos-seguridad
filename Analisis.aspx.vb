Imports System.Globalization
Imports lab_1.BLL.Motor
Imports lab_1.BLL.Servicios
Imports lab_1.BLL.Utilidades
Imports lab_1.Entidades

''' <summary>
''' Ejecución manual del motor de detección. Todo el trabajo (transacción única,
''' UPSERT anti-duplicados, explicaciones) vive en MotorDeteccion vía AnalisisServicio.
''' </summary>
Public Class AnalisisPage
    Inherits PaginaSegura

    Protected lblMensaje As Label
    Protected txtDesde As TextBox
    Protected txtHasta As TextBox
    Protected btnEjecutar As Button
    Protected panelResultado As HtmlGenericControl
    Protected lblVentanas As Label
    Protected lblCreadas As Label
    Protected lblActualizadas As Label
    Protected lblReglas As Label
    Protected rptDetalles As Repeater

    Private ReadOnly _servicio As New AnalisisServicio()

    Protected Sub Page_Load(sender As Object, e As EventArgs) Handles Me.Load
        ExigirPermiso(Permiso.EjecutarAnalisis)
        If Not IsPostBack Then
            ' Por defecto: últimas 24 horas (la carga de prueba usa fechas relativas).
            txtDesde.Text = DateTime.UtcNow.AddHours(-24).ToString("yyyy-MM-ddTHH:mm")
            txtHasta.Text = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm")
        End If
    End Sub

    Protected Sub btnEjecutar_Click(sender As Object, e As EventArgs)
        Try
            Dim desde As DateTime
            Dim hasta As DateTime
            If Not DateTime.TryParse(txtDesde.Text, CultureInfo.InvariantCulture,
                                      DateTimeStyles.AdjustToUniversal Or DateTimeStyles.AssumeUniversal, desde) OrElse
               Not DateTime.TryParse(txtHasta.Text, CultureInfo.InvariantCulture,
                                      DateTimeStyles.AdjustToUniversal Or DateTimeStyles.AssumeUniversal, hasta) Then
                Mostrar("Indique fechas válidas (formato ISO, UTC).", False)
                Return
            End If

            Dim r As ResultadoAnalisis = _servicio.Ejecutar(desde, hasta, UsuarioActual, IpCliente)
            lblVentanas.Text = r.VentanasDetectadas.ToString()
            lblCreadas.Text = r.AlertasCreadas.ToString()
            lblActualizadas.Text = r.AlertasActualizadas.ToString()
            lblReglas.Text = r.ReglasEvaluadas & " / " & r.ReglasSaltadas
            rptDetalles.DataSource = r.Detalles
            rptDetalles.DataBind()
            panelResultado.Visible = True
            Mostrar("Análisis completado: " & r.AlertasCreadas & " alerta(s) nueva(s), " &
                    r.AlertasActualizadas & " actualizada(s).", True)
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
