Imports System.Globalization
Imports lab_1.BLL.Servicios
Imports lab_1.BLL.Utilidades
Imports lab_1.Entidades

''' <summary>Gestión de reglas y parámetros del motor (solo Admin; todo auditado en BLL con anterior/nuevo).</summary>
Public Class ReglasPage
    Inherits PaginaSegura

    Protected lblMensaje As Label
    Protected gvReglas As GridView
    Protected panelEditar As HtmlGenericControl
    Protected lblRegla As Label
    Protected chkActiva As CheckBox
    Protected txtUmbral As TextBox
    Protected txtVentana As TextBox
    Protected txtSensibilidad As TextBox
    Protected txtHorarioInicio As TextBox
    Protected txtHorarioFin As TextBox
    Protected txtDias As TextBox
    Protected btnGuardarRegla As Button
    Protected gvParametros As GridView
    Protected btnGuardarParametros As Button

    Private ReadOnly _servicio As New ReglaServicio()

    Protected Sub Page_Load(sender As Object, e As EventArgs) Handles Me.Load
        ExigirPermiso(Permiso.AdministrarReglas)
        If Not IsPostBack Then
            CargarReglas()
            CargarParametros()
        End If
    End Sub

    Private Sub CargarReglas()
        gvReglas.DataSource = _servicio.ListarTodas(UsuarioActual)
        gvReglas.DataBind()
        panelEditar.Visible = False
    End Sub

    Private Sub CargarParametros()
        gvParametros.DataSource = _servicio.ListarParametros(UsuarioActual)
        gvParametros.DataBind()
    End Sub

    Protected Sub gvReglas_SelectedIndexChanged(sender As Object, e As EventArgs)
        Try
            Dim id As Integer = Integer.Parse(gvReglas.SelectedValue.ToString())
            Dim regla = _servicio.ListarTodas(UsuarioActual).FirstOrDefault(Function(r) r.ReglaId = id)
            If regla Is Nothing Then Return

            lblRegla.Text = Server.HtmlEncode(regla.Nombre & " (" & regla.Codigo & ")")
            chkActiva.Checked = regla.Activa
            txtUmbral.Text = If(regla.Umbral.HasValue, regla.Umbral.Value.ToString(), "")
            txtVentana.Text = If(regla.VentanaMinutos.HasValue, regla.VentanaMinutos.Value.ToString(), "")
            txtSensibilidad.Text = If(regla.SensibilidadMinima.HasValue, regla.SensibilidadMinima.Value.ToString(), "")
            txtHorarioInicio.Text = If(regla.HorarioInicioUtc.HasValue, regla.HorarioInicioUtc.Value.ToString("hh\:mm"), "")
            txtHorarioFin.Text = If(regla.HorarioFinUtc.HasValue, regla.HorarioFinUtc.Value.ToString("hh\:mm"), "")
            txtDias.Text = regla.DiasLaborables
            ViewState("ReglaEditar") = id
            ViewState("ReglaCodigo") = regla.Codigo
            panelEditar.Visible = True
        Catch ex As ExcepcionServicio
            ManejarErrorServicio(ex)
        End Try
    End Sub

    Protected Sub btnGuardarRegla_Click(sender As Object, e As EventArgs)
        Try
            Dim id As Integer = CInt(ViewState("ReglaEditar"))
            Dim codigo As String = CStr(ViewState("ReglaCodigo"))

            Dim umbral As Integer? = Nothing
            If Not String.IsNullOrWhiteSpace(txtUmbral.Text) Then umbral = Integer.Parse(txtUmbral.Text)
            Dim ventana As Integer? = Nothing
            If Not String.IsNullOrWhiteSpace(txtVentana.Text) Then ventana = Integer.Parse(txtVentana.Text)
            Dim sensibilidad As Integer? = Nothing
            If Not String.IsNullOrWhiteSpace(txtSensibilidad.Text) Then sensibilidad = Integer.Parse(txtSensibilidad.Text)

            Dim inicio As TimeSpan? = Nothing
            Dim fin As TimeSpan? = Nothing
            If Not String.IsNullOrWhiteSpace(txtHorarioInicio.Text) Then
                inicio = TimeSpan.Parse(txtHorarioInicio.Text, CultureInfo.InvariantCulture)
            End If
            If Not String.IsNullOrWhiteSpace(txtHorarioFin.Text) Then
                fin = TimeSpan.Parse(txtHorarioFin.Text, CultureInfo.InvariantCulture)
            End If

            Dim r = _servicio.Actualizar(id, chkActiva.Checked, umbral, ventana, sensibilidad,
                                         inicio, fin, txtDias.Text, UsuarioActual, IpCliente)
            Mostrar(r.Mensaje, r.Exitoso)
            If r.Exitoso Then CargarReglas()
        Catch denegado As ExcepcionAccesoDenegado
            ManejarAccesoDenegado(denegado)
        Catch ex As ExcepcionServicio
            ManejarErrorServicio(ex)
        End Try
    End Sub

    Protected Sub btnGuardarParametros_Click(sender As Object, e As EventArgs)
        Try
            ' Recorre las filas guardando SOLO los valores que cambiaron (la BLL audita cada uno).
            Dim cambios As Integer = 0
            For i = 0 To gvParametros.Rows.Count - 1
                Dim fila = gvParametros.Rows(i)
                Dim txtValor = TryCast(fila.FindControl("txtValor"), TextBox)
                If txtValor Is Nothing Then Continue For
                Dim claveLabel As String = DirectCast(gvParametros.DataKeys(i).Value, String)
                Dim resultado = _servicio.ActualizarParametro(claveLabel, txtValor.Text, UsuarioActual, IpCliente)
                If resultado.Exitoso AndAlso resultado.Mensaje <> "El valor no cambió." Then cambios += 1
            Next
            Mostrar("Parámetros guardados: " & cambios & " modificado(s).", True)
            CargarParametros()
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
