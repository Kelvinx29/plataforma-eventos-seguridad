Namespace Entidades
    ''' <summary>
    ''' Permisos usados por Autorizador (BLL) y por PaginaSegura (presentación)
    ''' para aplicar la matriz de autorización en el servidor.
    ''' </summary>
    Public Enum Permiso
        ''' <summary>Ver el panel de reportes y tarjetas (todos los roles autenticados).</summary>
        VerPanel
        ''' <summary>Registrar eventos individuales y ver listados de eventos (Admin/Analista).</summary>
        GestionarEventos
        ''' <summary>Ejecutar la carga masiva de datos de prueba (Admin/Analista).</summary>
        CargarDatosPrueba
        ''' <summary>Ejecutar el motor de detección (Admin/Analista).</summary>
        EjecutarAnalisis
        ''' <summary>Ver alertas y su detalle (todos los roles; el Auditor en solo lectura).</summary>
        VerAlertas
        ''' <summary>Crear incidentes desde alertas (Admin/Analista).</summary>
        CrearIncidente
        ''' <summary>Gestionar incidentes: transiciones, FP (solo el asignado o Admin).</summary>
        GestionarIncidente
        ''' <summary>Ver todos los incidentes aunque no estén asignados (Admin/Auditor).</summary>
        VerTodosIncidentes
        ''' <summary>Ver el historial completo de cualquier incidente (Admin/Auditor).</summary>
        VerHistorialCompleto
        ''' <summary>CRUD de usuarios (solo Admin).</summary>
        AdministrarUsuarios
        ''' <summary>CRUD de reglas y parámetros (solo Admin).</summary>
        AdministrarReglas
        ''' <summary>Consultar la auditoría del sistema (solo Admin).</summary>
        VerAuditoria
        ''' <summary>Exportar reportes a CSV (todos los roles autenticados).</summary>
        ExportarCsv
    End Enum
End Namespace
