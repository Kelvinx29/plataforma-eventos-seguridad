Namespace Entidades
    ''' <summary>
    ''' Catálogo de valores compartidos por BLL, DAL y UI.
    ''' Se usan cadenas literales en español porque coinciden exactamente con los
    ''' valores de los CHECK de la base de datos (evita mapeos propensos a errores).
    ''' </summary>
    Public NotInheritable Class ConstantesDominio
        Private Sub New()
        End Sub

        ''' <summary>Resultado del evento (CHECK Resultado IN ...).</summary>
        Public Const ResultadoExitosa As String = "Exitosa"
        Public Const ResultadoFallida As String = "Fallida"

        ''' <summary>Niveles de riesgo (CHECK NivelRiesgo IN ...).</summary>
        Public Const NivelBajo As String = "Bajo"
        Public Const NivelMedio As String = "Medio"
        Public Const NivelAlto As String = "Alto"
        Public Const NivelCritico As String = "Crítico"

        ''' <summary>Estados de alerta (CHECK Estado IN ...).</summary>
        Public Const AlertaNueva As String = "Nueva"
        Public Const AlertaRevisada As String = "Revisada"
        Public Const AlertaDescartada As String = "Descartada"
        Public Const AlertaAsociadaIncidente As String = "AsociadaIncidente"

        ''' <summary>Estados de incidente (CHECK Estado IN ...). Máquina de estados en MaquinaEstadosIncidente.</summary>
        Public Const IncAbierto As String = "Abierto"
        Public Const IncEnAnalisis As String = "En análisis"
        Public Const IncContenido As String = "Contenido"
        Public Const IncResuelto As String = "Resuelto"
        Public Const IncFalsoPositivo As String = "Falso positivo"

        ''' <summary>Prioridades de incidente (CHECK Prioridad IN ...).</summary>
        Public Const PrioridadBaja As String = "Baja"
        Public Const PrioridadMedia As String = "Media"
        Public Const PrioridadAlta As String = "Alta"
        Public Const PrioridadCritica As String = "Crítica"

        ''' <summary>Códigos de rol (tabla Roles).</summary>
        Public Const RolAdministrador As String = "Administrador"
        Public Const RolAnalista As String = "Analista de seguridad"
        Public Const RolAuditor As String = "Auditor"

        ''' <summary>Códigos de regla (ReglasDeteccion.Codigo).</summary>
        Public Const ReglaIntentosReiterados As String = "IntentosReiterados"
        Public Const ReglaActividadInusual As String = "ActividadInusual"
        Public Const ReglaFueraHorario As String = "FueraHorario"
        Public Const ReglaElevacionPrivilegios As String = "ElevacionPrivilegios"
        Public Const ReglaReincidencia As String = "Reincidencia"

        ''' <summary>Códigos de tipo de evento usados por el motor.</summary>
        Public Const TipoLogin As String = "Login"
        Public Const TipoAccesoRecurso As String = "AccesoRecurso"
        Public Const TipoAccionAdministrativa As String = "AccionAdministrativa"

        ''' <summary>Resultado de auditoría (CHECK Resultado IN ...).</summary>
        Public Const AuditoriaExitoso As String = "Exitoso"
        Public Const AuditoriaDenegado As String = "Denegado"
        Public Const AuditoriaFallido As String = "Fallido"

        ''' <summary>Acciones de auditoría (columna Accion).</summary>
        Public Const AudLoginExitoso As String = "LoginExitoso"
        Public Const AudLoginFallido As String = "LoginFallido"
        Public Const AudLogout As String = "Logout"
        Public Const AudAccesoDenegado As String = "AccesoDenegado"
        Public Const AudCrudUsuario As String = "CrudUsuario"
        Public Const AudCrudRegla As String = "CrudRegla"
        Public Const AudCambioParametro As String = "CambioParametro"
        Public Const AudCargaEventos As String = "CargaEventos"
        Public Const AudEjecucionAnalisis As String = "EjecucionAnalisis"
        Public Const AudCambioEstadoIncidente As String = "CambioEstadoIncidente"
        Public Const AudReclasificacionFP As String = "ReclasificacionFP"
        Public Const AudRegistroEvento As String = "RegistroEvento"

        ''' <summary>Entidades referenciadas en auditoría.</summary>
        Public Const EntidadUsuario As String = "Usuario"
        Public Const EntidadRegla As String = "ReglaDeteccion"
        Public Const EntidadParametro As String = "ParametroSistema"
        Public Const EntidadEvento As String = "EventoSeguridad"
        Public Const EntidadAnalisis As String = "MotorDeteccion"
        Public Const EntidadIncidente As String = "Incidente"
        Public Const EntidadSesion As String = "Sesion"
        Public Const EntidadPagina As String = "Pagina"
    End Class
End Namespace
