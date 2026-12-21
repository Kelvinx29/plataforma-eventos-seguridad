Imports System.Globalization
Imports lab_1.BLL.Seguridad
Imports lab_1.BLL.Utilidades
Imports lab_1.DAL.Interfaces
Imports lab_1.DAL.Repositorios
Imports lab_1.Entidades

Namespace BLL.Servicios
    ''' <summary>
    ''' Gestión de reglas de detección y parámetros del sistema (solo Administrador).
    ''' Toda modificación valida los valores en el servidor y se audita con el valor
    ''' anterior y el nuevo (nunca secretos). Los cambios de reglas afectan al siguiente
    ''' análisis (el motor siempre lee los parámetros de la BD en cada ejecución).
    ''' </summary>
    Public Class ReglaServicio
        Private ReadOnly _reglas As IReglaRepositorio
        Private ReadOnly _catalogos As ICatalogoRepositorio

        Public Sub New()
            Me.New(New ReglaRepositorio(), New CatalogoRepositorio())
        End Sub

        Public Sub New(reglas As IReglaRepositorio, catalogos As ICatalogoRepositorio)
            _reglas = reglas
            _catalogos = catalogos
        End Sub

        ''' <summary>Lista todas las reglas (lectura; la página de gestión exige Admin).</summary>
        Public Function ListarTodas(usuarioActual As Usuario) As List(Of ReglaDeteccion)
            Autorizador.Exigir(usuarioActual, Permiso.AdministrarReglas)
            Return _reglas.ListarTodas()
        End Function

        ''' <summary>Reglas activas; uso interno del motor (sin permiso de UI).</summary>
        Public Function ListarActivasSinExigir() As List(Of ReglaDeteccion)
            Return _reglas.ListarActivas()
        End Function

        ''' <summary>
        ''' Actualiza los parámetros de una regla (solo Admin). Valida coherencia
        ''' (umbral ≥ 2, ventana ≥ 1, sensibilidad 1-5, horario coherente, días ISO 1-7)
        ''' y audita valor anterior/nuevo.
        ''' </summary>
        Public Function Actualizar(reglaId As Integer, activa As Boolean, umbral As Integer?,
                                   ventanaMinutos As Integer?, sensibilidadMinima As Integer?,
                                   horarioInicioUtc As TimeSpan?, horarioFinUtc As TimeSpan?,
                                   diasLaborables As String, usuarioActual As Usuario,
                                   ip As String) As ResultadoServicio(Of ReglaDeteccion)
            Try
                Autorizador.Exigir(usuarioActual, Permiso.AdministrarReglas)

                Dim regla As ReglaDeteccion = _reglas.ObtenerPorId(reglaId)
                If regla Is Nothing Then Return ResultadoServicio(Of ReglaDeteccion).Fallo("La regla no existe.")

                Dim errorValidacion = ValidarParametros(regla.Codigo, activa, umbral, ventanaMinutos,
                                                        sensibilidadMinima, horarioInicioUtc, horarioFinUtc,
                                                        diasLaborables)
                If errorValidacion IsNot Nothing Then
                    Return ResultadoServicio(Of ReglaDeteccion).Fallo(errorValidacion)
                End If

                Dim anterior As String = Describir(regla)

                regla.Activa = activa
                regla.Umbral = umbral
                regla.VentanaMinutos = ventanaMinutos
                regla.SensibilidadMinima = sensibilidadMinima
                regla.HorarioInicioUtc = horarioInicioUtc
                regla.HorarioFinUtc = horarioFinUtc
                regla.DiasLaborables = If(diasLaborables, "").Trim()
                regla.FechaModificacionUtc = DateTime.UtcNow

                If Not _reglas.Actualizar(regla) Then
                    Return ResultadoServicio(Of ReglaDeteccion).Fallo("No fue posible guardar la regla.")
                End If

                RegistroAuditoria.Escribir(usuarioActual.NombreUsuario, ip,
                    ConstantesDominio.AudCrudRegla, ConstantesDominio.EntidadRegla,
                    "Regla '" & regla.Codigo & "' modificada. Anterior: " & anterior &
                    " | Nuevo: " & Describir(regla),
                    ConstantesDominio.AuditoriaExitoso)
                Return ResultadoServicio(Of ReglaDeteccion).Ok(regla, "Regla actualizada. El próximo análisis usará los nuevos parámetros.")
            Catch denegado As ExcepcionAccesoDenegado
                RegistroAuditoria.Denegado(usuarioActual?.NombreUsuario, ip, denegado.RecursoDenegado, denegado.Message)
                Throw
            Catch ex As Exception
                Dim codigo = RegistroErrores.Registrar(ex, "ReglaServicio.Actualizar", Nothing, usuarioActual?.NombreUsuario)
                Dim e As New ExcepcionServicio("Ocurrió un error al actualizar la regla. Código: " & codigo, ex)
                e.CodigoCorrelacion = codigo
                Throw e
            End Try
        End Function

        ''' <summary>Actualiza un parámetro del sistema (solo Admin; audita valor anterior/nuevo).</summary>
        Public Function ActualizarParametro(clave As String, valorNuevo As String,
                                            usuarioActual As Usuario, ip As String) As ResultadoServicio
            Try
                Autorizador.Exigir(usuarioActual, Permiso.AdministrarReglas)

                Dim actual As ParametroSistema = _catalogos.ObtenerParametro(clave)
                If actual Is Nothing Then Return ResultadoServicio.Fallo("El parámetro '" & clave & "' no existe.")

                Dim valor As String = If(valorNuevo, "").Trim()
                Dim errorValor = ValidarValorParametro(clave, valor)
                If errorValor IsNot Nothing Then Return ResultadoServicio.Fallo(errorValor)

                If valor = actual.Valor Then
                    Return ResultadoServicio.Ok("El valor no cambió.")
                End If

                If Not _catalogos.ActualizarParametro(clave, valor) Then
                    Return ResultadoServicio.Fallo("No fue posible guardar el parámetro.")
                End If

                RegistroAuditoria.Escribir(usuarioActual.NombreUsuario, ip,
                    ConstantesDominio.AudCambioParametro, ConstantesDominio.EntidadParametro,
                    "Parámetro '" & clave & "'. Valor anterior: '" & actual.Valor & "' → nuevo: '" & valor & "'.",
                    ConstantesDominio.AuditoriaExitoso)
                Return ResultadoServicio.Ok("Parámetro actualizado. El próximo análisis usará el nuevo valor.")
            Catch denegado As ExcepcionAccesoDenegado
                RegistroAuditoria.Denegado(usuarioActual?.NombreUsuario, ip, denegado.RecursoDenegado, denegado.Message)
                Throw
            Catch ex As Exception
                Dim codigo = RegistroErrores.Registrar(ex, "ReglaServicio.ActualizarParametro", Nothing, usuarioActual?.NombreUsuario)
                Dim e As New ExcepcionServicio("Ocurrió un error al actualizar el parámetro. Código: " & codigo, ex)
                e.CodigoCorrelacion = codigo
                Throw e
            End Try
        End Function

        Public Function ListarParametros(usuarioActual As Usuario) As List(Of ParametroSistema)
            Autorizador.Exigir(usuarioActual, Permiso.AdministrarReglas)
            Return _catalogos.ListarParametros()
        End Function

        ' ============================ VALIDACIONES ============================

        ''' <summary>Coherencia de parámetros según el código de la regla (servidor, no cliente).</summary>
        Friend Shared Function ValidarParametros(codigo As String, activa As Boolean, umbral As Integer?,
                                                 ventanaMinutos As Integer?, sensibilidadMinima As Integer?,
                                                 horarioInicioUtc As TimeSpan?, horarioFinUtc As TimeSpan?,
                                                 diasLaborables As String) As String
            Select Case codigo
                Case ConstantesDominio.ReglaIntentosReiterados,
                     ConstantesDominio.ReglaActividadInusual,
                     ConstantesDominio.ReglaElevacionPrivilegios,
                     ConstantesDominio.ReglaReincidencia
                    If Not umbral.HasValue OrElse umbral.Value < 2 OrElse umbral.Value > 100 Then
                        Return "El umbral debe estar entre 2 y 100."
                    End If

                Case ConstantesDominio.ReglaFueraHorario
                    If Not sensibilidadMinima.HasValue OrElse sensibilidadMinima.Value < 1 OrElse sensibilidadMinima.Value > 5 Then
                        Return "La sensibilidad mínima del recurso debe estar entre 1 y 5."
                    End If
                    If Not horarioInicioUtc.HasValue OrElse Not horarioFinUtc.HasValue Then
                        Return "El horario laboral (inicio y fin, en UTC) es obligatorio."
                    End If
                    If horarioInicioUtc.Value = horarioFinUtc.Value Then
                        Return "El horario de inicio y fin no pueden ser iguales."
                    End If
            End Select

            ' Las reglas de ventana (1 y 2) exigen minutos de ventana coherentes.
            If codigo = ConstantesDominio.ReglaIntentosReiterados OrElse
               codigo = ConstantesDominio.ReglaActividadInusual Then
                If Not ventanaMinutos.HasValue OrElse ventanaMinutos.Value < 1 OrElse ventanaMinutos.Value > 240 Then
                    Return "La ventana debe estar entre 1 y 240 minutos."
                End If
            End If

            ' Días laborables: lista no vacía de números ISO 1-7, sin repetidos, orden creciente.
            If codigo = ConstantesDominio.ReglaFueraHorario Then
                Dim errorDias = ValidarDiasLaborables(diasLaborables)
                If errorDias IsNot Nothing Then Return errorDias
            End If

            Return Nothing
        End Function

        Friend Shared Function ValidarDiasLaborables(dias As String) As String
            If String.IsNullOrWhiteSpace(dias) Then Return "Debe indicar al menos un día laborable."
            Dim partes As String() = dias.Split(","c)
            Dim anterior As Integer = 0
            For Each parte In partes
                Dim numero As Integer
                If Not Integer.TryParse(parte.Trim(), numero) Then
                    Return "Día inválido: '" & parte & "'. Use números 1-7 (1 = lunes) separados por coma."
                End If
                If numero < 1 OrElse numero > 7 Then Return "Los días deben estar entre 1 (lunes) y 7 (domingo)."
                If numero <= anterior Then Return "Los días deben ir en orden creciente y sin repetidos (p.ej. 1,2,3,4,5)."
                anterior = numero
            Next
            Return Nothing
        End Function

        ''' <summary>Rangos numéricos permitidos por parámetro del sistema (anti inyección de valores absurdos).</summary>
        Friend Shared Function ValidarValorParametro(clave As String, valor As String) As String
            If String.IsNullOrWhiteSpace(valor) Then Return "El valor es obligatorio."
            If valor.Length > 200 Then Return "El valor no puede exceder 200 caracteres."

            ' Todos los parámetros del motor son numéricos; se exige entero en rango por clave.
            Dim numero As Integer
            If Not Integer.TryParse(valor, NumberStyles.Integer, CultureInfo.InvariantCulture, numero) Then
                Return "El valor debe ser un número entero."
            End If

            Select Case clave
                Case "MaxEventosAnalisis"
                    If numero < 1000 OrElse numero > 1000000 Then Return "MaxEventosAnalisis debe estar entre 1.000 y 1.000.000."
                Case "IntentosMaximosLogin"
                    If numero < 3 OrElse numero > 20 Then Return "IntentosMaximosLogin debe estar entre 3 y 20."
                Case "VentanaBloqueoMinutos"
                    If numero < 1 OrElse numero > 1440 Then Return "VentanaBloqueoMinutos debe estar entre 1 y 1440."
                Case "ToleranciaFechaFuturaMinutos"
                    If numero < 0 OrElse numero > 1440 Then Return "La tolerancia debe estar entre 0 y 1440 minutos."
                Case "MaxAntiguedadEventosDias"
                    If numero < 1 OrElse numero > 3650 Then Return "La antigüedad máxima debe estar entre 1 y 3650 días."
                Case "PesoBaseAlerta", "PesoEventos", "PesoNivelReincidencia", "PesoSensibilidadRecurso", "PesoHorarioInusual"
                    If numero < 0 OrElse numero > 100 Then Return "Los pesos deben estar entre 0 y 100."
                Case "UmbralRiesgoAlto", "UmbralRiesgoCritico"
                    If numero < 1 OrElse numero > 1000 Then Return "Los umbrales de riesgo deben estar entre 1 y 1000."
                Case Else
                    Return "Parámetro no reconocido: '" & clave & "'."
            End Select
            Return Nothing
        End Function

        Private Shared Function Describir(regla As ReglaDeteccion) As String
            Return "activa=" & regla.Activa.ToString() &
                   ", umbral=" & If(regla.Umbral.HasValue, regla.Umbral.Value.ToString(), "(n/a)") &
                   ", ventanaMin=" & If(regla.VentanaMinutos.HasValue, regla.VentanaMinutos.Value.ToString(), "(n/a)") &
                   ", sensibilidadMin=" & If(regla.SensibilidadMinima.HasValue, regla.SensibilidadMinima.Value.ToString(), "(n/a)") &
                   ", horario=" & If(regla.HorarioInicioUtc.HasValue, regla.HorarioInicioUtc.Value.ToString(), "(n/a)") &
                   "-" & If(regla.HorarioFinUtc.HasValue, regla.HorarioFinUtc.Value.ToString(), "(n/a)") &
                   ", dias=" & If(String.IsNullOrEmpty(regla.DiasLaborables), "(n/a)", regla.DiasLaborables)
        End Function
    End Class
End Namespace
