Imports System.Data.SqlClient
Imports lab_1.BLL.Utilidades
Imports lab_1.DAL
Imports lab_1.DAL.Interfaces
Imports lab_1.Entidades

Namespace BLL.Motor
    ''' <summary>Resumen de una ejecución del motor (para auditoría y UI).</summary>
    Public Class ResultadoAnalisis
        Public Property VentanasDetectadas As Integer
        Public Property AlertasCreadas As Integer
        Public Property AlertasActualizadas As Integer
        Public Property ReglasEvaluadas As Integer
        Public Property ReglasSaltadas As Integer
        ''' <summary>Mensajes legibles por regla ("Regla X: 2 ventanas, 1 creada, 1 actualizada").</summary>
        Public Property Detalles As List(Of String)

        Public Sub New()
            Detalles = New List(Of String)()
        End Sub

        Public ReadOnly Property MensajeResumen As String
            Get
                Return ReglasEvaluadas & " reglas evaluadas (" & ReglasSaltadas & " saltadas), " &
                       VentanasDetectadas & " ventanas detectadas, " &
                       AlertasCreadas & " alertas creadas y " & AlertasActualizadas & " actualizadas."
            End Get
        End Property
    End Class

    ''' <summary>
    ''' MOTOR DE DETECCIÓN – orquesta las 5 reglas dentro de UNA transacción (atómica e idempotente).
    '''
    ''' Estrategia anti-duplicados (documentada también en AlertaRepositorio):
    '''   HuellaAlerta = SHA256(ReglaId|Usuario|inicioVentana normalizado) con índice UNIQUE.
    '''   Reanálisis → UPSERT: si la huella existe se actualiza contador/última fecha/puntaje
    '''   en lugar de crear otra alerta; los eventos origen y reglas activadas se añaden solo
    '''   si faltan (IF NOT EXISTS). Dos ejecuciones concurrentes: la que pierda la carrera por
    '''   el UNIQUE reintenta como actualización.
    '''
    ''' Reglas desactivadas o con parámetros fuera de rango se SALTAN y se auditan sin
    ''' interrumpir el análisis. El volumen está limitado por MaxEventosAnalisis (parámetro BD).
    ''' </summary>
    Public Class MotorDeteccion

        Private ReadOnly _reglas As IReglaRepositorio
        Private ReadOnly _eventos As IEventoRepositorio
        Private ReadOnly _alertas As IAlertaRepositorio
        Private ReadOnly _incidentes As IIncidenteRepositorio
        Private ReadOnly _catalogos As ICatalogoRepositorio
        Private ReadOnly _usuarios As IUsuarioRepositorio

        Public Sub New()
            Me.New(New DAL.Repositorios.ReglaRepositorio(),
                   New DAL.Repositorios.EventoRepositorio(),
                   New DAL.Repositorios.AlertaRepositorio(),
                   New DAL.Repositorios.IncidenteRepositorio(),
                   New DAL.Repositorios.CatalogoRepositorio(),
                   New DAL.Repositorios.UsuarioRepositorio())
        End Sub

        ''' <summary>Inyección para pruebas unitarias con dobles de repositorio.</summary>
        Public Sub New(reglas As IReglaRepositorio, eventos As IEventoRepositorio,
                       alertas As IAlertaRepositorio, incidentes As IIncidenteRepositorio,
                       catalogos As ICatalogoRepositorio, usuarios As IUsuarioRepositorio)
            _reglas = reglas
            _eventos = eventos
            _alertas = alertas
            _incidentes = incidentes
            _catalogos = catalogos
            _usuarios = usuarios
        End Sub

        ''' <summary>
        ''' Ejecuta todas las reglas válidas sobre el rango [desdeUtc, hastaUtc] en una
        ''' transacción única. Devuelve el resumen; las excepciones técnicas se envuelven
        ''' en ExcepcionServicio con código ERR-xxxxxx (sin exponer SQL ni tablas).
        ''' </summary>
        Public Function Ejecutar(desdeUtc As DateTime, hastaUtc As DateTime,
                                 usuarioActual As Usuario, ip As String) As ResultadoAnalisis
            Dim resultado As New ResultadoAnalisis()
            Dim pesos As PesosRiesgo = Nothing
            Dim maxEventos As Integer = 5000

            Try
                Dim parametros As Dictionary(Of String, String) = CargarParametros()
                pesos = ConstruirPesos(parametros)
                maxEventos = ObtenerEntero(parametros, "MaxEventosAnalisis", 5000, 1, 100000)

                TransaccionSql.Ejecutar(
                    Sub(cn, tx)
                        Dim reglasTodas As List(Of ReglaDeteccion) = _reglas.ListarTodas()
                        For Each regla In reglasTodas
                            If Not regla.Activa Then
                                resultado.ReglasSaltadas += 1
                                RegistroAuditoria.Escribir(usuarioActual?.NombreUsuario, ip,
                                    ConstantesDominio.AudEjecucionAnalisis, ConstantesDominio.EntidadRegla,
                                    "Regla '" & regla.Nombre & "' desactivada: se omite en esta ejecución.",
                                    ConstantesDominio.AuditoriaFallido, cn, tx)
                                Continue For
                            End If

                            Dim errorParam As String = ValidarParametrosRegla(regla)
                            If errorParam IsNot Nothing Then
                                resultado.ReglasSaltadas += 1
                                RegistroAuditoria.Escribir(usuarioActual?.NombreUsuario, ip,
                                    ConstantesDominio.AudEjecucionAnalisis, ConstantesDominio.EntidadRegla,
                                    "Regla '" & regla.Nombre & "' con parámetros inválidos: " & errorParam & ". Se omite.",
                                    ConstantesDominio.AuditoriaFallido, cn, tx)
                                Continue For
                            End If

                            resultado.ReglasEvaluadas += 1
                            EvaluarRegla(regla, desdeUtc, hastaUtc, pesos, maxEventos,
                                         usuarioActual, ip, resultado, cn, tx)
                        Next

                        RegistroAuditoria.Escribir(usuarioActual?.NombreUsuario, ip,
                            ConstantesDominio.AudEjecucionAnalisis, ConstantesDominio.EntidadAnalisis,
                            "Rango " & desdeUtc.ToString("o") & " → " & hastaUtc.ToString("o") & ". " &
                            resultado.MensajeResumen, ConstantesDominio.AuditoriaExitoso, cn, tx)
                    End Sub)
                Return resultado
            Catch ex As ExcepcionServicio
                Throw
            Catch ex As ExcepcionAccesoDenegado
                Throw
            Catch ex As Exception
                Dim codigo = RegistroErrores.Registrar(ex, "MotorDeteccion.Ejecutar",
                                                       Nothing, usuarioActual?.NombreUsuario)
                Dim e As New ExcepcionServicio("Ocurrió un error al ejecutar el análisis. Código: " & codigo, ex)
                e.CodigoCorrelacion = codigo
                Throw e
            End Try
        End Function

        ' ======================== EVALUACIÓN POR REGLA ========================

        Private Sub EvaluarRegla(regla As ReglaDeteccion, desdeUtc As DateTime, hastaUtc As DateTime,
                                 pesos As PesosRiesgo, maxEventos As Integer,
                                 usuarioActual As Usuario, ip As String,
                                 resultado As ResultadoAnalisis,
                                 cn As SqlConnection, tx As SqlTransaction)
            Dim ventanas As List(Of VentanaDeteccion)
            Dim textoRegla As Func(Of VentanaDeteccion, String)

            Select Case regla.Codigo
                Case ConstantesDominio.ReglaIntentosReiterados
                    Dim tipoLoginId As Integer = CatalogoTiposCache.ObtenerIdPorCodigo(ConstantesDominio.TipoLogin)
                    Dim fallos As List(Of EventoSeguridad) =
                        _eventos.ObtenerFallosLogin(desdeUtc, hastaUtc, tipoLoginId, maxEventos)
                    ventanas = Detectores.AgruparFallosEnVentana(fallos, regla.VentanaMinutos.Value, regla.Umbral.Value)
                    textoRegla = Function(v)
                                     Return "Se activó la regla '" & regla.Nombre & "' porque el usuario '" &
                                            v.UsuarioEventos & "' tuvo " & v.ContadorEventos &
                                            " intentos fallidos entre " & Hm(v.InicioVentanaUtc) & " y " &
                                            Hm(v.FinVentanaUtc) & " (UTC); umbral=" & regla.Umbral.Value &
                                            ", ventana=" & regla.VentanaMinutos.Value & " min."
                                 End Function

                Case ConstantesDominio.ReglaActividadInusual
                    Dim tipoLoginId As Integer = CatalogoTiposCache.ObtenerIdPorCodigo(ConstantesDominio.TipoLogin)
                    Dim logins As List(Of EventoSeguridad) =
                        _eventos.ObtenerLogins(desdeUtc, hastaUtc, tipoLoginId, maxEventos)
                    ventanas = Detectores.AgruparIpsDistintasEnVentana(logins, regla.VentanaMinutos.Value, regla.Umbral.Value)
                    textoRegla = Function(v)
                                     Return "Se activó la regla '" & regla.Nombre & "' porque el usuario '" &
                                            v.UsuarioEventos & "' tuvo " & v.IpsDistintas & " IP distintas en " &
                                            v.ContadorEventos & " accesos entre " & Hm(v.InicioVentanaUtc) & " y " &
                                            Hm(v.FinVentanaUtc) & " (UTC); umbral=" & regla.Umbral.Value &
                                            ", ventana=" & regla.VentanaMinutos.Value & " min."
                                 End Function

                Case ConstantesDominio.ReglaFueraHorario
                    Dim dias As Integer() = ParsearDias(regla.DiasLaborables)
                    Dim accesos As List(Of EventoSeguridad) = _eventos.ObtenerAccesosARecursos(desdeUtc, hastaUtc, maxEventos)
                    ventanas = Detectores.FiltrarFueraDeHorario(accesos, regla.SensibilidadMinima.Value,
                                                                regla.HorarioInicioUtc.Value, regla.HorarioFinUtc.Value, dias)
                    textoRegla = Function(v)
                                     Return "Se activó la regla '" & regla.Nombre & "' porque el usuario '" &
                                            v.UsuarioEventos & "' accedió " & v.ContadorEventos &
                                            " vez(es) a recursos de sensibilidad ≥ " & regla.SensibilidadMinima.Value &
                                            " fuera del horario permitido (" & regla.HorarioInicioUtc.Value.ToString("hh\:mm") &
                                            "-" & regla.HorarioFinUtc.Value.ToString("hh\:mm") & " UTC) el " &
                                            v.InicioVentanaUtc.ToString("yyyy-MM-dd") & "; último acceso a las " &
                                            Hm(v.FinVentanaUtc) & " UTC."
                                 End Function

                Case ConstantesDominio.ReglaElevacionPrivilegios
                    Dim acciones As List(Of EventoSeguridad) =
                        _eventos.ObtenerAccionesAdministrativas(desdeUtc, hastaUtc, maxEventos)
                    Dim administradores As HashSet(Of String) =
                        New HashSet(Of String)(
                            _usuarios.ListarTodos().
                                Where(Function(u) u.RolNombre = ConstantesDominio.RolAdministrador).
                                Select(Function(u) u.NombreUsuario),
                            StringComparer.OrdinalIgnoreCase)
                    ventanas = Detectores.FiltrarElevacionDePrivilegios(acciones, administradores).
                                   Where(Function(v) v.ContadorEventos >= Math.Max(1, regla.Umbral.Value)).ToList()
                    textoRegla = Function(v)
                                     Return "Se activó la regla '" & regla.Nombre & "' porque el usuario '" &
                                            v.UsuarioEventos & "' ejecutó " & v.ContadorEventos &
                                            " acción(es) administrativa(s) sin poseer el rol Administrador entre " &
                                            Hm(v.InicioVentanaUtc) & " y " & Hm(v.FinVentanaUtc) & " (UTC)."
                                 End Function

                Case ConstantesDominio.ReglaReincidencia
                    Dim fallidos As List(Of EventoSeguridad) = _eventos.ObtenerFallidos(desdeUtc, hastaUtc, maxEventos)
                    ' Solo usuarios que YA tienen incidentes pendientes (contexto obligatorio de la regla).
                    Dim usuariosPendientes As Dictionary(Of String, Integer) =
                        _incidentes.ContarPendientesPorUsuario(fallidos.Select(Function(e) e.UsuarioEventos))
                    Dim conReincidencia = fallidos.Where(Function(e) usuariosPendientes.ContainsKey(e.UsuarioEventos))
                    Dim ventanaMin As Integer = If(regla.VentanaMinutos.HasValue, regla.VentanaMinutos.Value, 60)
                    ventanas = Detectores.AgruparReincidencia(conReincidencia, ventanaMin, regla.Umbral.Value)
                    textoRegla = Function(v)
                                     Return "Se activó la regla '" & regla.Nombre & "' porque el usuario '" &
                                            v.UsuarioEventos & "' (con incidentes pendientes) registró " &
                                            v.ContadorEventos & " evento(s) fallido(s) nuevo(s) entre " &
                                            Hm(v.InicioVentanaUtc) & " y " & Hm(v.FinVentanaUtc) &
                                            " (UTC); umbral=" & regla.Umbral.Value & ", ventana=" & ventanaMin & " min."
                                 End Function

                Case Else
                    ' Regla desconocida (dato corrupto): se contabiliza como saltada.
                    resultado.ReglasEvaluadas -= 1
                    resultado.ReglasSaltadas += 1
                    RegistroAuditoria.Escribir(usuarioActual?.NombreUsuario, ip,
                        ConstantesDominio.AudEjecucionAnalisis, ConstantesDominio.EntidadRegla,
                        "Código de regla desconocido '" & regla.Codigo & "': se omite.",
                        ConstantesDominio.AuditoriaFallido, cn, tx)
                    Return
            End Select

            Dim creadas As Integer = 0
            Dim actualizadas As Integer = 0
            For Each ventana In ventanas
                Dim accion As String = ProcesarVentana(regla, ventana, textoRegla, pesos,
                                                       usuarioActual, ip, cn, tx)
                If accion = "creada" Then
                    creadas += 1
                    resultado.AlertasCreadas += 1
                Else
                    actualizadas += 1
                    resultado.AlertasActualizadas += 1
                End If
                resultado.VentanasDetectadas += 1
            Next

            If ventanas.Count > 0 Then
                resultado.Detalles.Add("Regla '" & regla.Nombre & "': " & ventanas.Count &
                                       " ventana(s), " & creadas & " creada(s), " &
                                       actualizadas & " actualizada(s).")
            End If
        End Sub

        ''' <summary>Crea o actualiza (UPSERT) la alerta de una ventana. Devuelve "creada"/"actualizada".</summary>
        Private Function ProcesarVentana(regla As ReglaDeteccion, v As VentanaDeteccion,
                                         textoRegla As Func(Of VentanaDeteccion, String),
                                         pesos As PesosRiesgo, usuarioActual As Usuario, ip As String,
                                         cn As SqlConnection, tx As SqlTransaction) As String
            ' --- Contexto de riesgo a partir de los eventos origen de la ventana. ---
            Dim eventosVentana As List(Of EventoSeguridad) = ObtenerEventosDeVentana(regla, v)
            Dim ctx As New ContextoRiesgo() With {
                .ContadorEventos = v.ContadorEventos,
                .UmbralRegla = If(regla.Umbral.HasValue, regla.Umbral.Value, 1)
            }
            ctx.GravedadesBase.AddRange(eventosVentana.Select(Function(e) e.GravedadBase))
            ctx.SensibilidadesRecurso.AddRange(
                eventosVentana.Select(Function(e) If(e.SensibilidadRecurso.HasValue, e.SensibilidadRecurso.Value, 1)))

            ' Reincidencia e incidentes abiertos del usuario afectado.
            Dim pendientes As Dictionary(Of String, Integer) =
                _incidentes.ContarPendientesPorUsuario(New String() {v.UsuarioEventos})
            Dim previos As Dictionary(Of String, Integer) =
                _incidentes.ContarTodosPorUsuario(New String() {v.UsuarioEventos})
            ctx.IncidentesAbiertos = If(pendientes.ContainsKey(v.UsuarioEventos), pendientes(v.UsuarioEventos), 0)
            ctx.IncidentesPrevios = If(previos.ContainsKey(v.UsuarioEventos), previos(v.UsuarioEventos), 0)

            Dim riesgo As ResultadoRiesgo = CalculadoraRiesgo.Calcular(ctx, pesos)
            Dim huella As Byte() = Fingerprint.Calcular(regla.ReglaId, v.UsuarioEventos, v.InicioVentanaUtc)
            Dim explicacion As String = textoRegla(v)
            Dim ahoraUtc As DateTime = DateTime.UtcNow

            ' --- UPSERT anti-duplicados. ---
            Dim existente As Alerta = _alertas.ObtenerPorHuella(huella)
            If existente Is Nothing Then
                Dim nueva As New Alerta() With {
                    .HuellaAlerta = huella,
                    .ReglaId = regla.ReglaId,
                    .UsuarioEventos = v.UsuarioEventos,
                    .NivelRiesgo = riesgo.Nivel,
                    .Puntaje = riesgo.Puntaje,
                    .Estado = ConstantesDominio.AlertaNueva,
                    .ContadorEventos = v.ContadorEventos,
                    .PrimeraFechaUtc = v.InicioVentanaUtc,
                    .UltimaFechaUtc = If(v.FinVentanaUtc > ahoraUtc, v.FinVentanaUtc, ahoraUtc),
                    .Explicacion = explicacion,
                    .DesgloseFactores = riesgo.DesgloseJson()
                }
                Try
                    _alertas.Insertar(nueva, v.EventosOrigen,
                                      New List(Of ReglaActivada) From {
                                          New ReglaActivada() With {.ReglaId = regla.ReglaId, .Explicacion = explicacion}},
                                      cn, tx)
                    Return "creada"
                Catch sqlEx As SqlException When EsViolacionUnica(sqlEx)
                    ' Otra sesión ganó la carrera por la huella: convertimos en actualización.
                    existente = _alertas.ObtenerPorHuella(huella)
                    If existente Is Nothing Then Throw
                End Try
            End If

            ' Ruta de actualización (alerta ya existente → reanálisis idempotente).
            Dim contadorTotal As Integer = Math.Max(existente.ContadorEventos, v.ContadorEventos)
            Dim ultima As DateTime = If(existente.UltimaFechaUtc > v.FinVentanaUtc, existente.UltimaFechaUtc, v.FinVentanaUtc)
            _alertas.ActualizarPorHuella(huella, contadorTotal, ultima, riesgo.Puntaje,
                                         riesgo.Nivel, explicacion, riesgo.DesgloseJson(), cn, tx)
            _alertas.AsegurarEventosOrigen(existente.AlertaId, v.EventosOrigen, cn, tx)
            _alertas.AsegurarReglaActivada(existente.AlertaId, regla.ReglaId, explicacion, cn, tx)
            Return "actualizada"
        End Function

        ''' <summary>Obtiene de nuevo los eventos de la ventana para construir el contexto de riesgo.</summary>
        Private Function ObtenerEventosDeVentana(regla As ReglaDeteccion, v As VentanaDeteccion) As List(Of EventoSeguridad)
            If v.EventosOrigen.Count = 0 Then Return New List(Of EventoSeguridad)()
            Dim desde As DateTime = v.InicioVentanaUtc
            ' Búsqueda con margen para cubrir el ancla (inicio truncado) hasta la última fecha.
            Dim hasta As DateTime = v.FinVentanaUtc
            If hasta < desde Then hasta = desde
            Dim maxEventos As Integer = Math.Max(1, v.EventosOrigen.Count)

            Dim candidatos As List(Of EventoSeguridad)
            Select Case regla.Codigo
                Case ConstantesDominio.ReglaIntentosReiterados
                    Dim tipoLoginId As Integer = CatalogoTiposCache.ObtenerIdPorCodigo(ConstantesDominio.TipoLogin)
                    candidatos = _eventos.ObtenerFallosLogin(desde.AddMinutes(-1), hasta.AddMinutes(1), tipoLoginId, maxEventos)
                Case ConstantesDominio.ReglaActividadInusual
                    Dim tipoLoginId As Integer = CatalogoTiposCache.ObtenerIdPorCodigo(ConstantesDominio.TipoLogin)
                    candidatos = _eventos.ObtenerLogins(desde.AddMinutes(-1), hasta.AddMinutes(1), tipoLoginId, maxEventos)
                Case ConstantesDominio.ReglaFueraHorario
                    candidatos = _eventos.ObtenerAccesosARecursos(desde, hasta, maxEventos)
                Case ConstantesDominio.ReglaElevacionPrivilegios
                    candidatos = _eventos.ObtenerAccionesAdministrativas(desde, hasta, maxEventos)
                Case Else
                    candidatos = _eventos.ObtenerFallidos(desde.AddMinutes(-1), hasta.AddMinutes(1), maxEventos)
            End Select

            Dim ids As HashSet(Of Long) = New HashSet(Of Long)(v.EventosOrigen)
            Return candidatos.Where(Function(e) ids.Contains(e.EventoId) AndAlso
                                              e.UsuarioEventos.Equals(v.UsuarioEventos, StringComparison.OrdinalIgnoreCase)).ToList()
        End Function

        ' ======================== VALIDACIÓN DE PARÁMETROS ========================

        ''' <summary>
        ''' Rangos editables por el Administrador (según el enunciado):
        '''   intentos/multi-IP: umbral 2-50 y 2-20, ventana 1-120 min; horario y días obligatorios.
        ''' Devuelve Nothing si la regla es evaluable.
        ''' </summary>
        Public Shared Function ValidarParametrosRegla(regla As ReglaDeteccion) As String
            If regla Is Nothing Then Return "regla no encontrada."
            Select Case regla.Codigo
                Case ConstantesDominio.ReglaIntentosReiterados
                    If Not regla.Umbral.HasValue OrElse regla.Umbral.Value < 2 OrElse regla.Umbral.Value > 50 Then
                        Return "umbral debe estar entre 2 y 50."
                    End If
                    If Not regla.VentanaMinutos.HasValue OrElse regla.VentanaMinutos.Value < 1 OrElse regla.VentanaMinutos.Value > 120 Then
                        Return "ventana debe estar entre 1 y 120 minutos."
                    End If

                Case ConstantesDominio.ReglaActividadInusual
                    If Not regla.Umbral.HasValue OrElse regla.Umbral.Value < 2 OrElse regla.Umbral.Value > 20 Then
                        Return "umbral de IP debe estar entre 2 y 20."
                    End If
                    If Not regla.VentanaMinutos.HasValue OrElse regla.VentanaMinutos.Value < 1 OrElse regla.VentanaMinutos.Value > 120 Then
                        Return "ventana debe estar entre 1 y 120 minutos."
                    End If

                Case ConstantesDominio.ReglaFueraHorario
                    If Not regla.SensibilidadMinima.HasValue OrElse regla.SensibilidadMinima.Value < 1 OrElse regla.SensibilidadMinima.Value > 5 Then
                        Return "sensibilidad mínima debe estar entre 1 y 5."
                    End If
                    If Not regla.HorarioInicioUtc.HasValue OrElse Not regla.HorarioFinUtc.HasValue Then
                        Return "horario de inicio y fin son obligatorios."
                    End If
                    If String.IsNullOrWhiteSpace(regla.DiasLaborables) OrElse ParsearDias(regla.DiasLaborables).Length = 0 Then
                        Return "días laborables inválidos (use 1-7, p.ej. 1,2,3,4,5)."
                    End If

                Case ConstantesDominio.ReglaElevacionPrivilegios, ConstantesDominio.ReglaReincidencia
                    If Not regla.Umbral.HasValue OrElse regla.Umbral.Value < 1 OrElse regla.Umbral.Value > 50 Then
                        Return "umbral debe estar entre 1 y 50."
                    End If
                    If regla.VentanaMinutos.HasValue AndAlso (regla.VentanaMinutos.Value < 1 OrElse regla.VentanaMinutos.Value > 1440) Then
                        Return "ventana debe estar entre 1 y 1440 minutos."
                    End If

                Case Else
                    Return "código de regla desconocido."
            End Select
            Return Nothing
        End Function

        ' ======================== AYUDAS ========================

        Private Function CargarParametros() As Dictionary(Of String, String)
            Dim dict As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            For Each p In _catalogos.ListarParametros()
                dict(p.Clave) = p.Valor
            Next
            Return dict
        End Function

        Private Shared Function ConstruirPesos(parametros As Dictionary(Of String, String)) As PesosRiesgo
            Dim p As New PesosRiesgo()
            p.PesoGravedadMax = ObtenerEntero(parametros, "PesoGravedadMax", 25, 0, 100)
            p.PesoFrecuenciaMax = ObtenerEntero(parametros, "PesoFrecuenciaMax", 20, 0, 100)
            p.PesoSensibilidadMax = ObtenerEntero(parametros, "PesoSensibilidadMax", 25, 0, 100)
            p.PesoReincidenciaMax = ObtenerEntero(parametros, "PesoReincidenciaMax", 15, 0, 100)
            p.PesoIncidentesAbiertosMax = ObtenerEntero(parametros, "PesoIncidentesAbiertosMax", 15, 0, 100)
            p.NivelBajoMax = ObtenerEntero(parametros, "NivelBajoMax", 24, 0, 100)
            p.NivelMedioMax = ObtenerEntero(parametros, "NivelMedioMax", 49, 0, 100)
            p.NivelAltoMax = ObtenerEntero(parametros, "NivelAltoMax", 74, 0, 100)
            Return p
        End Function

        Private Shared Function ObtenerEntero(parametros As Dictionary(Of String, String),
                                              clave As String, porDefecto As Integer,
                                              minimo As Integer, maximo As Integer) As Integer
            Dim valor As String = Nothing
            If Not parametros.TryGetValue(clave, valor) Then Return porDefecto
            Dim n As Integer
            If Not Integer.TryParse(valor, n) Then Return porDefecto
            Return Math.Max(minimo, Math.Min(maximo, n))
        End Function

        Public Shared Function ParsearDias(texto As String) As Integer()
            If String.IsNullOrWhiteSpace(texto) Then Return New Integer() {}
            Dim dias As New List(Of Integer)()
            For Each parte In texto.Split(","c)
                Dim n As Integer
                If Integer.TryParse(parte.Trim(), n) AndAlso n >= 1 AndAlso n <= 7 Then
                    dias.Add(n)
                End If
            Next
            Return dias.Distinct().OrderBy(Function(d) d).ToArray()
        End Function

        Private Shared Function EsViolacionUnica(ex As SqlException) As Boolean
            ' 2627 = PRIMARY KEY/UNIQUE violation, 2601 = unique index violation.
            Return ex.Number = 2627 OrElse ex.Number = 2601
        End Function

        Private Shared Function Hm(fechaUtc As DateTime) As String
            Return fechaUtc.ToString("HH:mm")
        End Function
    End Class
End Namespace
