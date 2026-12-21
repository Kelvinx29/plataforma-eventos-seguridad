Imports System.Data.SqlClient
Imports lab_1.BLL.Motor
Imports lab_1.BLL.Seguridad
Imports lab_1.BLL.Utilidades
Imports lab_1.DAL
Imports lab_1.DAL.Interfaces
Imports lab_1.DAL.Repositorios
Imports lab_1.Entidades

Namespace BLL.Servicios
    ''' <summary>
    ''' Ciclo de vida de incidentes con TODAS las reglas del enunciado:
    '''   - Crear desde alerta (una alerta → como máximo UN incidente activo; UNIQUE en BD).
    '''   - Código INC-AAAA-000001 reservado de forma atómica (reintento ante colisión).
    '''   - Transiciones validadas por máquina de estados (BLL + trigger de BD).
    '''   - Reapertura de estados finales SOLO Administrador con justificación.
    '''   - Falso positivo con justificación obligatoria y reclasificación auditada.
    '''   - Historial en la MISMA transacción que el UPDATE.
    '''   - Concurrencia optimista (RowVer): si dos editan a la vez, se informa sin sobrescribir.
    '''   - IDOR: ObtenerConAutorizacion deniega incidentes ajenos a no-admins/auditores y audita.
    ''' </summary>
    Public Class IncidenteServicio
        Private Const AccionCreacion As String = "Creación"
        Private Const AccionCambioEstado As String = "CambioEstado"
        Private Const AccionReclasificacion As String = "Reclasificación"
        Private Const AccionReapertura As String = "Reapertura"

        ''' <summary>Señal interna: el RowVer no coincidió (concurrencia optimista).</summary>
        Private Class ConflictoConcurrenciaException
            Inherits Exception
        End Class

        Private ReadOnly _incidentes As IIncidenteRepositorio
        Private ReadOnly _alertas As IAlertaRepositorio
        Private ReadOnly _usuarios As IUsuarioRepositorio
        Private ReadOnly _eventos As IEventoRepositorio

        Public Sub New()
            Me.New(New IncidenteRepositorio(), New AlertaRepositorio(),
                   New UsuarioRepositorio(), New EventoRepositorio())
        End Sub

        Public Sub New(incidentes As IIncidenteRepositorio, alertas As IAlertaRepositorio,
                       usuarios As IUsuarioRepositorio, eventos As IEventoRepositorio)
            _incidentes = incidentes
            _alertas = alertas
            _usuarios = usuarios
            _eventos = eventos
        End Sub

        ' ============================ CREACIÓN ============================

        ''' <summary>Crea el incidente de una alerta (prioridad heredada del nivel de riesgo).</summary>
        Public Function CrearDesdeAlerta(alertaId As Long, analistaId As Integer, acciones As String,
                                         usuarioActual As Usuario, ip As String) As ResultadoServicio(Of Incidente)
            Try
                Autorizador.Exigir(usuarioActual, Permiso.CrearIncidente)

                Dim errAcciones = Validaciones.ValidarLongitudTexto(acciones, 10, 1000,
                                                                    "Las acciones realizadas iniciales")
                If errAcciones IsNot Nothing Then Return ResultadoServicio(Of Incidente).Fallo(errAcciones)

                Dim alerta As Alerta = _alertas.ObtenerPorId(alertaId, False)
                If alerta Is Nothing Then
                    Return ResultadoServicio(Of Incidente).Fallo("La alerta indicada no existe.")
                End If

                Dim existente As Incidente = _incidentes.ObtenerPorAlertaId(alertaId)
                If existente IsNot Nothing Then
                    Return ResultadoServicio(Of Incidente).Fallo(
                        "La alerta ya tiene el incidente " & existente.CodigoIncidente &
                        " (una alerta admite un solo incidente).")
                End If

                Dim analista As Usuario = _usuarios.ObtenerPorId(analistaId)
                If analista Is Nothing OrElse Not analista.Activo Then
                    Return ResultadoServicio(Of Incidente).Fallo("El analista responsable indicado no existe o está inactivo.")
                End If
                If Not (analista.RolNombre = ConstantesDominio.RolAnalista OrElse
                        analista.RolNombre = ConstantesDominio.RolAdministrador) Then
                    Return ResultadoServicio(Of Incidente).Fallo("El responsable debe ser un Analista o Administrador.")
                End If

                Dim prioridad As String = PrioridadDesdeNivel(alerta.NivelRiesgo)
                Dim creada As Incidente = Nothing
                Dim ultimoError As Exception = Nothing

                ' Reintento ante colisión de código (reserva atómica + UNIQUE de respaldo).
                For intento = 1 To 3
                    Try
                        TransaccionSql.Ejecutar(
                            Sub(cn, tx)
                                Dim incidente As New Incidente() With {
                                    .AlertaId = alertaId,
                                    .Prioridad = prioridad,
                                    .AnalistaId = analistaId,
                                    .Estado = ConstantesDominio.IncAbierto,
                                    .AccionesRealizadas = acciones.Trim()
                                }
                                incidente.CodigoIncidente =
                                    _incidentes.ObtenerSiguienteCodigo(DateTime.UtcNow.Year, cn, tx)
                                Dim id As Integer = _incidentes.Insertar(incidente, cn, tx)
                                incidente.IncidenteId = id

                                _incidentes.InsertarHistorial(New HistorialIncidente() With {
                                    .IncidenteId = id,
                                    .EstadoAnterior = Nothing,
                                    .EstadoNuevo = ConstantesDominio.IncAbierto,
                                    .UsuarioId = usuarioActual.UsuarioId,
                                    .Accion = AccionCreacion,
                                    .Comentario = "Incidente creado desde la alerta #" & alertaId &
                                                  ". Prioridad " & prioridad & ". Acciones iniciales: " & acciones.Trim()
                                }, cn, tx)

                                _alertas.MarcarAsociadaIncidente(alertaId, cn, tx)
                                creada = incidente
                            End Sub)
                        Exit For
                    Catch sqlEx As SqlException When sqlEx.Number = 2627 OrElse sqlEx.Number = 2601
                        ultimoError = sqlEx   ' colisión de código/única → reintento
                    End Try
                Next

                If creada Is Nothing Then
                    Throw If(ultimoError,
                        New InvalidOperationException("No fue posible generar el código del incidente."))
                End If

                RegistroAuditoria.Escribir(usuarioActual.NombreUsuario, ip,
                    ConstantesDominio.AudCambioEstadoIncidente, ConstantesDominio.EntidadIncidente,
                    "Alta de incidente " & creada.CodigoIncidente & " desde alerta #" & alertaId &
                    ", responsable '" & analista.NombreUsuario & "', prioridad " & prioridad & ".",
                    ConstantesDominio.AuditoriaExitoso)
                Return ResultadoServicio(Of Incidente).Ok(creada,
                    "Incidente " & creada.CodigoIncidente & " creado.")
            Catch denegado As ExcepcionAccesoDenegado
                RegistroAuditoria.Denegado(usuarioActual?.NombreUsuario, ip, denegado.RecursoDenegado, denegado.Message)
                Throw
            Catch ex As ExcepcionServicio
                Throw
            Catch ex As Exception
                Dim codigo = RegistroErrores.Registrar(ex, "IncidenteServicio.CrearDesdeAlerta", Nothing, usuarioActual?.NombreUsuario)
                Dim e As New ExcepcionServicio("Ocurrió un error al crear el incidente. Código: " & codigo, ex)
                e.CodigoCorrelacion = codigo
                Throw e
            End Try
        End Function

        ' ============================ CONSULTA CON IDOR ============================

        ''' <summary>
        ''' Obtiene el incidente exigiendo propiedad/permiso EN EL SERVIDOR (anti-IDOR):
        '''   Administrador/Auditor → cualquier incidente.
        '''   Analista → solo los que le fueron asignados.
        '''   Si no corresponde: lanza ExcepcionAccesoDenegado (la página audita y responde 403).
        ''' </summary>
        Public Function ObtenerConAutorizacion(incidenteId As Integer, usuarioActual As Usuario,
                                               ip As String) As Incidente
            Dim incidente As Incidente = _incidentes.ObtenerPorId(incidenteId)
            If incidente Is Nothing Then Return Nothing

            Dim puedeVerTodo As Boolean =
                usuarioActual IsNot Nothing AndAlso
                (usuarioActual.RolNombre = ConstantesDominio.RolAdministrador OrElse
                 usuarioActual.RolNombre = ConstantesDominio.RolAuditor)

            If Not puedeVerTodo AndAlso incidente.AnalistaId <> usuarioActual.UsuarioId Then
                RegistroAuditoria.Denegado(usuarioActual?.NombreUsuario, ip,
                    "Incidente:" & incidente.CodigoIncidente,
                    "Intento de consulta de incidente ajeno (IDOR bloqueado): incidente #" & incidenteId &
                    ", asignado a usuarioId " & incidente.AnalistaId & ".")
                Throw New ExcepcionAccesoDenegado("Incidente:" & incidente.CodigoIncidente,
                    "El incidente no está asignado al usuario actual.")
            End If

            Return incidente
        End Function

        ''' <summary>Línea de tiempo completa: historial del incidente ordenado cronológicamente.</summary>
        Public Function ObtenerTimeline(incidente As Incidente, usuarioActual As Usuario,
                                        ip As String) As List(Of HistorialIncidente)
            If incidente Is Nothing Then Return New List(Of HistorialIncidente)()
            ' El acceso al incidente ya fue autorizado por ObtenerConAutorizacion en la página.
            Return _incidentes.ObtenerHistorial(incidente.IncidenteId)
        End Function

        ' ============================ TRANSICIONES ============================

        ''' <summary>
        ''' Cambia el estado del incidente con validación completa:
        ''' permiso + propiedad, máquina de estados, textos obligatorios, cierre datado,
        ''' justificación en FP/reapertura, concurrencia optimista e historial atómico.
        ''' </summary>
        Public Function CambiarEstado(incidenteId As Integer, estadoDestino As String, acciones As String,
                                      justificacion As String, rowVerActual As Byte(),
                                      usuarioActual As Usuario, ip As String) As ResultadoServicio(Of Incidente)
            Try
                Autorizador.Exigir(usuarioActual, Permiso.GestionarIncidente)

                ' --- Propiedad (anti-IDOR) para la ESCRITURA. ---
                Dim actual As Incidente = _incidentes.ObtenerPorId(incidenteId)
                If actual Is Nothing Then Return ResultadoServicio(Of Incidente).Fallo("El incidente no existe.")
                Dim esAdmin As Boolean = usuarioActual.RolNombre = ConstantesDominio.RolAdministrador
                If Not esAdmin AndAlso actual.AnalistaId <> usuarioActual.UsuarioId Then
                    RegistroAuditoria.Denegado(usuarioActual.NombreUsuario, ip,
                        "Incidente:" & actual.CodigoIncidente,
                        "Intento de cambio de estado sobre incidente ajeno (IDOR bloqueado).")
                    Throw New ExcepcionAccesoDenegado("Incidente:" & actual.CodigoIncidente,
                                                      "El incidente no está asignado al usuario actual.")
                End If

                ' --- Máquina de estados. ---
                Dim errorTransicion = MaquinaEstadosIncidente.ValidarTransicion(actual.Estado, estadoDestino, esAdmin)
                If errorTransicion IsNot Nothing Then
                    Return ResultadoServicio(Of Incidente).Fallo(errorTransicion)
                End If

                ' --- Textos obligatorios. ---
                Dim errAcciones = Validaciones.ValidarLongitudTexto(acciones, 10, 1000,
                                                                    "Las acciones realizadas")
                If errAcciones IsNot Nothing Then Return ResultadoServicio(Of Incidente).Fallo(errAcciones)

                Dim esFalsoPositivo As Boolean = estadoDestino = ConstantesDominio.IncFalsoPositivo
                Dim esReapertura As Boolean =
                    (actual.Estado = ConstantesDominio.IncResuelto OrElse
                     actual.Estado = ConstantesDominio.IncFalsoPositivo) AndAlso
                    estadoDestino = ConstantesDominio.IncAbierto

                ' Justificación obligatoria: FP (siempre) y reapertura (siempre).
                If esFalsoPositivo OrElse esReapertura Then
                    Dim errJust = Validaciones.ValidarLongitudTexto(justificacion, 10, 1000,
                                                                    "La justificación")
                    If errJust IsNot Nothing Then Return ResultadoServicio(Of Incidente).Fallo(errJust)
                End If

                ' Cierre: solo en Resuelto/FP y nunca anterior a la creación (UTC).
                Dim fechaCierre As DateTime? = Nothing
                If estadoDestino = ConstantesDominio.IncResuelto OrElse esFalsoPositivo Then
                    Dim ahoraUtc As DateTime = DateTime.UtcNow
                    If ahoraUtc < actual.FechaCreacionUtc Then
                        Return ResultadoServicio(Of Incidente).Fallo(
                            "La fecha de cierre no puede ser anterior a la creación del incidente.")
                    End If
                    fechaCierre = ahoraUtc
                End If

                ' --- Actualización optimista + historial en UNA transacción. ---
                Dim accionesTexto As String = acciones.Trim()
                If esFalsoPositivo Then
                    accionesTexto &= " | Justificación: " & justificacion.Trim()
                ElseIf esReapertura Then
                    accionesTexto &= " | Reapertura: " & justificacion.Trim()
                End If

                Try
                    TransaccionSql.Ejecutar(
                        Sub(cn, tx)
                            Dim ok As Boolean = _incidentes.ActualizarEstado(
                                incidenteId, estadoDestino, accionesTexto, fechaCierre,
                                If(justificacion, "").Trim(), rowVerActual, cn, tx)
                            If Not ok Then
                                ' RowVer no coincide → otro usuario ganó; se aborta y revierte TODO.
                                Throw New ConflictoConcurrenciaException()
                            End If

                            Dim accionTexto As String =
                                If(esReapertura, AccionReapertura,
                                   If(esFalsoPositivo, AccionReclasificacion, AccionCambioEstado))
                            Dim comentario As String =
                                "Estado " & actual.Estado & " → " & estadoDestino & ". " &
                                "Acciones: " & accionesTexto &
                                If(String.IsNullOrWhiteSpace(justificacion), "", " Justificación: " & justificacion.Trim())

                            _incidentes.InsertarHistorial(New HistorialIncidente() With {
                                .IncidenteId = incidenteId,
                                .EstadoAnterior = actual.Estado,
                                .EstadoNuevo = estadoDestino,
                                .UsuarioId = usuarioActual.UsuarioId,
                                .Accion = accionTexto,
                                .Comentario = comentario
                            }, cn, tx)
                        End Sub)
                Catch conflict As ConflictoConcurrenciaException
                    Return ResultadoServicio(Of Incidente).Fallo(
                        "El incidente fue modificado por otro usuario mientras usted lo editaba. " &
                        "Actualice la página y vuelva a intentarlo (no se sobrescribió su cambio).")
                End Try

                ' --- Auditoría específica. ---
                Dim accionAuditoria As String =
                    If(esFalsoPositivo, ConstantesDominio.AudReclasificacionFP, ConstantesDominio.AudCambioEstadoIncidente)
                Dim detalleAuditoria As String =
                    actual.CodigoIncidente & ": " & actual.Estado & " → " & estadoDestino &
                    If(esFalsoPositivo, ". FP justificado: " & justificacion.Trim(), "") &
                    If(esReapertura, ". Reapertura justificada: " & justificacion.Trim(), "")
                RegistroAuditoria.Escribir(usuarioActual.NombreUsuario, ip,
                    accionAuditoria, ConstantesDominio.EntidadIncidente, detalleAuditoria,
                    ConstantesDominio.AuditoriaExitoso)

                Dim resultadoEstado As String = estadoDestino
                Dim mensaje As String = If(esFalsoPositivo,
                    "Incidente marcado como falso positivo con justificación registrada.",
                    "Estado actualizado a '" & resultadoEstado & "'.")
                Return ResultadoServicio(Of Incidente).Ok(_incidentes.ObtenerPorId(incidenteId), mensaje)
            Catch denegado As ExcepcionAccesoDenegado
                Throw   ' ya auditado arriba
            Catch ex As ExcepcionServicio
                Throw
            Catch ex As Exception
                Dim codigo = RegistroErrores.Registrar(ex, "IncidenteServicio.CambiarEstado", Nothing, usuarioActual?.NombreUsuario)
                Dim e As New ExcepcionServicio("Ocurrió un error al actualizar el incidente. Código: " & codigo, ex)
                e.CodigoCorrelacion = codigo
                Throw e
            End Try
        End Function

        ' ============================ LISTADO ============================

        ''' <summary>
        ''' Listado según rol: Analista ve SOLO los suyos; Admin/Auditor ven todos
        ''' (el Auditor siempre en solo lectura; sus botones de escritura no se pintan
        ''' y además el servidor rechaza cualquier escritura por permiso).
        ''' </summary>
        Public Function Listar(filtro As FiltroIncidentes, usuarioActual As Usuario) As ResultadoPaginado(Of Incidente)
            Autorizador.Exigir(usuarioActual, Permiso.VerPanel)
            Dim veTodos As Boolean =
                Autorizador.TienePermiso(usuarioActual, Permiso.VerTodosIncidentes)
            If Not veTodos Then
                filtro = New FiltroIncidentes() With {
                    .FechaDesdeUtc = filtro.FechaDesdeUtc, .FechaHastaUtc = filtro.FechaHastaUtc,
                    .Estado = filtro.Estado, .AnalistaId = usuarioActual.UsuarioId,
                    .Pagina = filtro.Pagina, .TamanoPagina = filtro.TamanoPagina}
            End If
            Return _incidentes.Listar(filtro)
        End Function

        ' ============================ AYUDAS ============================

        Private Shared Function PrioridadDesdeNivel(nivelRiesgo As String) As String
            Select Case nivelRiesgo
                Case ConstantesDominio.NivelBajo : Return ConstantesDominio.PrioridadBaja
                Case ConstantesDominio.NivelMedio : Return ConstantesDominio.PrioridadMedia
                Case ConstantesDominio.NivelAlto : Return ConstantesDominio.PrioridadAlta
                Case ConstantesDominio.NivelCritico : Return ConstantesDominio.PrioridadCritica
                Case Else : Return ConstantesDominio.PrioridadMedia
            End Select
        End Function
    End Class
End Namespace
