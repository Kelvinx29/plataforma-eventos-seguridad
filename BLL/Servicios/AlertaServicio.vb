Imports lab_1.BLL.Seguridad
Imports lab_1.BLL.Utilidades
Imports lab_1.DAL.Interfaces
Imports lab_1.DAL.Repositorios
Imports lab_1.Entidades

Namespace BLL.Servicios
    ''' <summary>
    ''' Consulta y revisión de alertas.
    '''   - Ver alertas: todos los roles (Auditor en solo lectura; el servidor rechaza escrituras).
    '''   - Cambiar estado Nueva→Revisada/Descartada: solo Admin/Analista.
    '''   - La creación de incidentes desde una alerta vive en IncidenteServicio (una alerta → un incidente).
    ''' </summary>
    Public Class AlertaServicio
        Private ReadOnly _alertas As IAlertaRepositorio
        Private ReadOnly _incidentes As IIncidenteRepositorio

        Public Sub New()
            Me.New(New AlertaRepositorio(), New IncidenteRepositorio())
        End Sub

        Public Sub New(alertas As IAlertaRepositorio, incidentes As IIncidenteRepositorio)
            _alertas = alertas
            _incidentes = incidentes
        End Sub

        ''' <summary>Listado paginado de alertas con filtros parametrizados (todos los roles).</summary>
        Public Function Listar(filtro As FiltroAlertas, usuarioActual As Usuario) As ResultadoPaginado(Of Alerta)
            Autorizador.Exigir(usuarioActual, Permiso.VerAlertas)
            If filtro.TamanoPagina < 1 OrElse filtro.TamanoPagina > 200 Then filtro.TamanoPagina = 20
            If filtro.Pagina < 1 Then filtro.Pagina = 1
            Dim errorRango = Validaciones.ValidarRangoFechas(filtro.FechaDesdeUtc, filtro.FechaHastaUtc)
            If errorRango IsNot Nothing Then Throw New ExcepcionServicio(errorRango)
            Return _alertas.Listar(filtro)
        End Function

        ''' <summary>Detalle de una alerta con sus eventos origen y reglas activadas.</summary>
        Public Function ObtenerDetalle(alertaId As Long, usuarioActual As Usuario) As Alerta
            Autorizador.Exigir(usuarioActual, Permiso.VerAlertas)
            Return _alertas.ObtenerPorId(alertaId, True)
        End Function

        ''' <summary>
        ''' Cambia el estado de la alerta (Nueva→Revisada o Nueva/Revisada→Descartada).
        ''' El Auditor NO puede (solo lectura). AsociadaIncidente solo se marca desde
        ''' IncidenteServicio al crear el incidente.
        ''' </summary>
        Public Function CambiarEstado(alertaId As Long, nuevoEstado As String,
                                     usuarioActual As Usuario, ip As String) As ResultadoServicio
            Try
                Autorizador.Exigir(usuarioActual, Permiso.GestionarEventos)

                If nuevoEstado <> ConstantesDominio.AlertaRevisada AndAlso
                   nuevoEstado <> ConstantesDominio.AlertaDescartada Then
                    Return ResultadoServicio.Fallo("Estado no permitido. Use 'Revisada' o 'Descartada'.")
                End If

                Dim alerta As Alerta = _alertas.ObtenerPorId(alertaId, False)
                If alerta Is Nothing Then Return ResultadoServicio.Fallo("La alerta no existe.")

                If alerta.Estado = ConstantesDominio.AlertaAsociadaIncidente Then
                    Return ResultadoServicio.Fallo(
                        "La alerta ya está asociada a un incidente y no puede reclasificarse desde aquí.")
                End If

                If alerta.Estado = nuevoEstado Then
                    Return ResultadoServicio.Ok("La alerta ya tenía ese estado.")
                End If

                If Not _alertas.CambiarEstado(alertaId, nuevoEstado) Then
                    Return ResultadoServicio.Fallo("No fue posible actualizar la alerta.")
                End If

                Dim detalleAuditoria As String =
                    "Alerta #" & alertaId & " (regla '" & alerta.ReglaCodigo & "', usuario '" & alerta.UsuarioEventos &
                    "', riesgo " & alerta.NivelRiesgo & "): " & alerta.Estado & " → " & nuevoEstado & "."
                RegistroAuditoria.Escribir(usuarioActual.NombreUsuario, ip,
                    ConstantesDominio.AudCambioEstadoIncidente, "Alerta", detalleAuditoria,
                    ConstantesDominio.AuditoriaExitoso)
                Return ResultadoServicio.Ok("Alerta marcada como '" & nuevoEstado & "'.")
            Catch denegado As ExcepcionAccesoDenegado
                RegistroAuditoria.Denegado(usuarioActual?.NombreUsuario, ip, denegado.RecursoDenegado, denegado.Message)
                Throw
            Catch ex As ExcepcionServicio
                Throw
            Catch ex As Exception
                Dim codigo = RegistroErrores.Registrar(ex, "AlertaServicio.CambiarEstado", Nothing, usuarioActual?.NombreUsuario)
                Dim e As New ExcepcionServicio("Ocurrió un error al actualizar la alerta. Código: " & codigo, ex)
                e.CodigoCorrelacion = codigo
                Throw e
            End Try
        End Function

        ''' <summary>Indica si la alerta ya tiene incidente (para ocultar botones en la UI con precisión).</summary>
        Public Function TieneIncidente(alertaId As Long) As Boolean
            Return _incidentes.ObtenerPorAlertaId(alertaId) IsNot Nothing
        End Function
    End Class
End Namespace
