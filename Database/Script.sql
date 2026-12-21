/* =====================================================================================
   PLATAFORMA DE ANÁLISIS DE EVENTOS DE SEGURIDAD - lab_1
   Script único: DDL + índices + restricciones + datos de prueba (SQL Server 2016+)
   -------------------------------------------------------------------------------------
   Ejecución:
     sqlcmd -S localhost\SQLEXPRESS -E -i Database\Script.sql
   o desde SSMS con autenticación de Windows.

   NORMALIZACIÓN (3FN) - justificación:
   - Roles / CatalogoTiposEvento / CatalogoRecursos / ReglasDeteccion / ParametrosSistema:
     cada tabla describe UNA entidad de dominio; no hay columnas dependientes parcialmente
     de la PK ni transitivamente (p.ej. la sensibilidad del recurso no se copia en el
     evento: se obtiene por FK).
   - EventosSeguridad: almacena solo FKs (TipoEventoId, RecursoId) + datos transaccionales;
     la gravedad base y la sensibilidad viven en sus catálogos (evita redundancia y
     desactualizaciones).
   - Alertas: una fila por huella (regla+usuario+ventana); AlertaEventos y AlertaReglas
     son tablas de unión N:N que documentan qué eventos y qué reglas originaron cada alerta.
   - Incidentes: 1:1 con Alerta (UNIQUE AlertaId) garantiza "una alerta → un incidente";
     el historial en tabla aparte evita perder los cambios anteriores (1FN/3FN).
   - AuditoriaSistema: bitácora append-only de eventos del sistema, sin relaciones
     requeridas (el usuario se guarda como texto para que el registro sobreviva al
     borrado lógico de usuarios).

   ZONA HORARIA: TODAS las fechas se almacenan en UTC (SYSUTCDATETIME / DATETIME2).
   El horario laboral de la regla "FueraHorario" se interpreta también en UTC
   (parámetros HorarioInicioUtc / HorarioFinUtc); la conversión a hora local es
   responsabilidad de la capa de presentación.

   CONTRASEÑAS: los hashes de semilla usan PBKDF2-HMAC-SHA256 (120000 iteraciones,
   salt de 16 bytes, hash de 32 bytes), formato PBKDF2$SHA256$iter$saltB64$hashB64,
   generado con el MISMO algoritmo que BLL\Seguridad\PasswordHasher.vb.
   ===================================================================================== */

/* Reejecutable: elimina la base anterior si existe (solo para desarrollo). */
IF DB_ID(N'SeguridadDB') IS NOT NULL
BEGIN
    ALTER DATABASE SeguridadDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE SeguridadDB;
END;
GO
CREATE DATABASE SeguridadDB;
GO

USE SeguridadDB;
GO

/* ============================== 1. ROLES Y USUARIOS ============================== */

CREATE TABLE dbo.Roles (
    RolId       INT           NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
    Nombre      NVARCHAR(30)  NOT NULL,
    Descripcion NVARCHAR(200) NOT NULL,
    CONSTRAINT UQ_Roles_Nombre UNIQUE (Nombre)
);
GO

CREATE TABLE dbo.Usuarios (
    UsuarioId       INT           IDENTITY (1, 1) NOT NULL,
    NombreUsuario   NVARCHAR(50)  NOT NULL,
    HashPassword    NVARCHAR(200) NOT NULL,   -- PBKDF2$SHA256$iter$salt$hash (nunca texto plano)
    NombreCompleto  NVARCHAR(100) NOT NULL,
    Email           NVARCHAR(120) NOT NULL,
    RolId           INT           NOT NULL,
    Activo          BIT           NOT NULL CONSTRAINT DF_Usuarios_Activo DEFAULT (1),
    IntentosFallidos INT          NOT NULL CONSTRAINT DF_Usuarios_Intentos DEFAULT (0),
    BloqueadoHastaUtc DATETIME2(0) NULL,      -- bloqueo temporal tras 5 logins fallidos
    FechaCreacionUtc DATETIME2(0) NOT NULL CONSTRAINT DF_Usuarios_Fecha DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_Usuarios PRIMARY KEY (UsuarioId),
    CONSTRAINT UQ_Usuarios_NombreUsuario UNIQUE (NombreUsuario),
    CONSTRAINT FK_Usuarios_Roles FOREIGN KEY (RolId) REFERENCES dbo.Roles (RolId),
    CONSTRAINT CK_Usuarios_Intentos CHECK (IntentosFallidos >= 0),
    CONSTRAINT CK_Usuarios_NombreFormato CHECK (NombreUsuario LIKE N'[A-Za-z0-9._-]%')
);
GO

/* ========================= 2. CATÁLOGOS Y PARÁMETROS ============================= */

CREATE TABLE dbo.CatalogoTiposEvento (
    TipoEventoId  INT           IDENTITY (1, 1) NOT NULL,
    Codigo        NVARCHAR(30)  NOT NULL,
    Nombre        NVARCHAR(60)  NOT NULL,
    GravedadBase  INT           NOT NULL,   -- 1 (leve) .. 5 (crítico), escala del motor de riesgo
    Descripcion   NVARCHAR(200) NOT NULL,
    CONSTRAINT PK_CatalogoTiposEvento PRIMARY KEY (TipoEventoId),
    CONSTRAINT UQ_CatalogoTiposEvento_Codigo UNIQUE (Codigo),
    CONSTRAINT CK_CatalogoTiposEvento_Gravedad CHECK (GravedadBase BETWEEN 1 AND 5)
);
GO

CREATE TABLE dbo.CatalogoRecursos (
    RecursoId     INT           IDENTITY (1, 1) NOT NULL,
    Codigo        NVARCHAR(30)  NOT NULL,
    Nombre        NVARCHAR(60)  NOT NULL,
    Sensibilidad  INT           NOT NULL,   -- 1 (pública) .. 5 (datos críticos)
    Descripcion   NVARCHAR(200) NOT NULL,
    CONSTRAINT PK_CatalogoRecursos PRIMARY KEY (RecursoId),
    CONSTRAINT UQ_CatalogoRecursos_Codigo UNIQUE (Codigo),
    CONSTRAINT CK_CatalogoRecursos_Sensibilidad CHECK (Sensibilidad BETWEEN 1 AND 5)
);
GO

/* Parámetros configurables del motor (umbrales de nivel de riesgo, horario, pesos). */
CREATE TABLE dbo.ParametrosSistema (
    Clave       NVARCHAR(60)   NOT NULL,
    Valor       NVARCHAR(200)  NOT NULL,
    Descripcion NVARCHAR(300)  NOT NULL,
    CONSTRAINT PK_ParametrosSistema PRIMARY KEY (Clave)
);
GO

CREATE TABLE dbo.ReglasDeteccion (
    ReglaId          INT           IDENTITY (1, 1) NOT NULL,
    Codigo           NVARCHAR(30)  NOT NULL,
    Nombre           NVARCHAR(100) NOT NULL,
    Descripcion      NVARCHAR(500) NOT NULL,
    Activa           BIT           NOT NULL CONSTRAINT DF_Reglas_Activa DEFAULT (1),
    Umbral           INT           NULL,      -- reglas 1/2/4/5: mínimo de ocurrencias
    VentanaMinutos   INT           NULL,      -- reglas 1/2: ventana deslizante
    SensibilidadMinima INT         NULL,      -- regla 3: sensibilidad mínima del recurso
    HorarioInicioUtc TIME(0)       NULL,      -- regla 3: apertura del horario permitido (UTC)
    HorarioFinUtc    TIME(0)       NULL,      -- regla 3: cierre del horario permitido (UTC)
    DiasLaborables   NVARCHAR(20)  NULL,      -- regla 3: "1,2,3,4,5" (1 = lunes)
    FechaModificacionUtc DATETIME2(0) NOT NULL CONSTRAINT DF_Reglas_FModif DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_ReglasDeteccion PRIMARY KEY (ReglaId),
    CONSTRAINT UQ_ReglasDeteccion_Codigo UNIQUE (Codigo),
    CONSTRAINT CK_ReglasDeteccion_Umbral CHECK (Umbral IS NULL OR Umbral BETWEEN 1 AND 100),
    CONSTRAINT CK_ReglasDeteccion_Ventana CHECK (VentanaMinutos IS NULL OR VentanaMinutos BETWEEN 1 AND 1440),
    CONSTRAINT CK_ReglasDeteccion_Sensibilidad CHECK (SensibilidadMinima IS NULL OR SensibilidadMinima BETWEEN 1 AND 5)
);
GO

/* =========================== 3. EVENTOS DE SEGURIDAD ============================= */

CREATE TABLE dbo.EventosSeguridad (
    EventoId       BIGINT        IDENTITY (1, 1) NOT NULL,
    FechaHoraUtc   DATETIME2(0)  NOT NULL CONSTRAINT DF_Eventos_Fecha DEFAULT (SYSUTCDATETIME()),
    UsuarioEventos NVARCHAR(50)  NOT NULL,   -- identificador simulado del actor (no implica usuario de la app)
    TipoEventoId   INT           NOT NULL,
    RecursoId      INT           NULL,       -- NULL para eventos sin recurso (Login/Logout)
    IpOrigen       VARCHAR(15)   NOT NULL,   -- IPv4 textual; validar con IPAddress.TryParse en BLL
    Resultado      VARCHAR(8)    NOT NULL,
    Descripcion    NVARCHAR(500) NOT NULL,
    FechaRegistroUtc DATETIME2(0) NOT NULL CONSTRAINT DF_Eventos_Registro DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_EventosSeguridad PRIMARY KEY (EventoId),
    CONSTRAINT FK_Eventos_Tipo FOREIGN KEY (TipoEventoId) REFERENCES dbo.CatalogoTiposEvento (TipoEventoId),
    CONSTRAINT FK_Eventos_Recurso FOREIGN KEY (RecursoId) REFERENCES dbo.CatalogoRecursos (RecursoId),
    CONSTRAINT CK_Eventos_Resultado CHECK (Resultado IN ('Exitosa', 'Fallida')),
    CONSTRAINT CK_Eventos_UsuarioLen CHECK (LEN(UsuarioEventos) BETWEEN 3 AND 50),
    CONSTRAINT CK_Eventos_IPLen CHECK (LEN(IpOrigen) BETWEEN 7 AND 15),
    CONSTRAINT CK_Eventos_DescripcionLen CHECK (LEN(Descripcion) BETWEEN 5 AND 500)
);
GO

/* Índices para las tres consultas de alta frecuencia del motor de detección:
   agregados por usuario, por IP y por tipo dentro de una ventana de tiempo. */
CREATE NONCLUSTERED INDEX IX_Eventos_Usuario_Fecha
    ON dbo.EventosSeguridad (UsuarioEventos, FechaHoraUtc)
    INCLUDE (TipoEventoId, RecursoId, IpOrigen, Resultado);
GO
CREATE NONCLUSTERED INDEX IX_Eventos_IP_Fecha
    ON dbo.EventosSeguridad (IpOrigen, FechaHoraUtc)
    INCLUDE (UsuarioEventos, TipoEventoId, Resultado);
GO
CREATE NONCLUSTERED INDEX IX_Eventos_Tipo
    ON dbo.EventosSeguridad (TipoEventoId, FechaHoraUtc);
GO

/* ============================== 4. ALERTAS ======================================= */

CREATE TABLE dbo.Alertas (
    AlertaId        BIGINT        IDENTITY (1, 1) NOT NULL,
    HuellaAlerta    VARBINARY(32) NOT NULL,   -- SHA256(ReglaId|Usuario|ventanaUTC) anti-duplicados
    ReglaId         INT           NOT NULL,
    UsuarioEventos  NVARCHAR(50)  NOT NULL,
    NivelRiesgo     NVARCHAR(10)  NOT NULL,
    Puntaje         INT           NOT NULL,
    Estado          NVARCHAR(20)  NOT NULL CONSTRAINT DF_Alertas_Estado DEFAULT (N'Nueva'),
    ContadorEventos INT           NOT NULL CONSTRAINT DF_Alertas_Contador DEFAULT (1),
    PrimeraFechaUtc DATETIME2(0)  NOT NULL,
    UltimaFechaUtc  DATETIME2(0)  NOT NULL,
    FechaCreacionUtc DATETIME2(0) NOT NULL CONSTRAINT DF_Alertas_Fecha DEFAULT (SYSUTCDATETIME()),
    Explicacion     NVARCHAR(1000) NOT NULL,
    DesgloseFactores NVARCHAR(1000) NOT NULL, -- JSON ligero: {"Gravedad":20,...}
    CONSTRAINT PK_Alertas PRIMARY KEY (AlertaId),
    CONSTRAINT UQ_Alertas_Huella UNIQUE (HuellaAlerta),  -- UPSERT por reanálisis
    CONSTRAINT FK_Alertas_Regla FOREIGN KEY (ReglaId) REFERENCES dbo.ReglasDeteccion (ReglaId),
    CONSTRAINT CK_Alertas_Nivel CHECK (NivelRiesgo IN (N'Bajo', N'Medio', N'Alto', N'Crítico')),
    CONSTRAINT CK_Alertas_Puntaje CHECK (Puntaje BETWEEN 0 AND 100),
    CONSTRAINT CK_Alertas_Estado CHECK (Estado IN (N'Nueva', N'Revisada', N'Descartada', N'AsociadaIncidente')),
    CONSTRAINT CK_Alertas_Contador CHECK (ContadorEventos >= 1)
);
GO

CREATE NONCLUSTERED INDEX IX_Alertas_Nivel_Estado
    ON dbo.Alertas (NivelRiesgo, Estado)
    INCLUDE (UsuarioEventos, Puntaje, UltimaFechaUtc);
GO
CREATE NONCLUSTERED INDEX IX_Alertas_Usuario
    ON dbo.Alertas (UsuarioEventos, UltimaFechaUtc DESC);
GO

/* Relación N:M: qué eventos concretos originaron cada alerta (trazabilidad). */
CREATE TABLE dbo.AlertaEventos (
    AlertaId BIGINT NOT NULL,
    EventoId BIGINT NOT NULL,
    CONSTRAINT PK_AlertaEventos PRIMARY KEY (AlertaId, EventoId),
    CONSTRAINT FK_AlertaEventos_Alerta FOREIGN KEY (AlertaId) REFERENCES dbo.Alertas (AlertaId),
    CONSTRAINT FK_AlertaEventos_Evento FOREIGN KEY (EventoId) REFERENCES dbo.EventosSeguridad (EventoId)
);
GO

/* Reglas activadas por alerta con su explicación en texto legible. */
CREATE TABLE dbo.AlertaReglas (
    AlertaReglaId   BIGINT        IDENTITY (1, 1) NOT NULL,
    AlertaId        BIGINT        NOT NULL,
    ReglaId         INT           NOT NULL,
    Explicacion     NVARCHAR(1000) NOT NULL,
    FechaActivacionUtc DATETIME2(0) NOT NULL CONSTRAINT DF_AlertaReglas_Fecha DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_AlertaReglas PRIMARY KEY (AlertaReglaId),
    CONSTRAINT FK_AlertaReglas_Alerta FOREIGN KEY (AlertaId) REFERENCES dbo.Alertas (AlertaId),
    CONSTRAINT FK_AlertaReglas_Regla FOREIGN KEY (ReglaId) REFERENCES dbo.ReglasDeteccion (ReglaId)
);
GO

/* ============================= 5. INCIDENTES ===================================== */

/* Contador anual para generar códigos INC-AAAA-000001 sin carreras:
   la BLL hace UPDATE atómico sobre esta fila y reintenta ante colisión. */
CREATE TABLE dbo.ContadoresIncidentes (
    Anio        INT NOT NULL,
    UltimoValor INT NOT NULL CONSTRAINT DF_Contadores_Valor DEFAULT (0),
    CONSTRAINT PK_ContadoresIncidentes PRIMARY KEY (Anio),
    CONSTRAINT CK_Contadores_Anio CHECK (Anio >= 2020)
);
GO

CREATE TABLE dbo.Incidentes (
    IncidenteId     INT           IDENTITY (1, 1) NOT NULL,
    CodigoIncidente NVARCHAR(20)  NOT NULL,   -- INC-AAAA-000001
    AlertaId        BIGINT        NOT NULL,   -- UNIQUE: una alerta → máximo un incidente
    FechaCreacionUtc DATETIME2(0) NOT NULL CONSTRAINT DF_Incidentes_Fecha DEFAULT (SYSUTCDATETIME()),
    Prioridad       NVARCHAR(10)  NOT NULL,   -- hereda del nivel de riesgo de la alerta
    AnalistaId      INT           NOT NULL,   -- responsable obligatorio
    Estado          NVARCHAR(20)  NOT NULL CONSTRAINT DF_Incidentes_Estado DEFAULT (N'Abierto'),
    AccionesRealizadas NVARCHAR(1000) NOT NULL,
    FechaCierreUtc  DATETIME2(0)  NULL,       -- solo en Resuelto / Falso positivo
    JustificacionCierre NVARCHAR(1000) NULL,  -- obligatoria al marcar Falso positivo
    RowVer          ROWVERSION    NOT NULL,   -- concurrencia optimista
    CONSTRAINT PK_Incidentes PRIMARY KEY (IncidenteId),
    CONSTRAINT UQ_Incidentes_Codigo UNIQUE (CodigoIncidente),
    CONSTRAINT UQ_Incidentes_Alerta UNIQUE (AlertaId),
    CONSTRAINT FK_Incidentes_Alerta FOREIGN KEY (AlertaId) REFERENCES dbo.Alertas (AlertaId),
    CONSTRAINT FK_Incidentes_Analista FOREIGN KEY (AnalistaId) REFERENCES dbo.Usuarios (UsuarioId),
    CONSTRAINT CK_Incidentes_Estado CHECK (Estado IN (N'Abierto', N'En análisis', N'Contenido', N'Resuelto', N'Falso positivo')),
    CONSTRAINT CK_Incidentes_Prioridad CHECK (Prioridad IN (N'Baja', N'Media', N'Alta', N'Crítica')),
    CONSTRAINT CK_Incidentes_Acciones CHECK (LEN(AccionesRealizadas) BETWEEN 10 AND 1000),
    CONSTRAINT CK_Incidentes_FechaCierre CHECK (FechaCierreUtc IS NULL OR FechaCierreUtc >= FechaCreacionUtc)
);
GO

CREATE NONCLUSTERED INDEX IX_Incidentes_Estado_Analista
    ON dbo.Incidentes (Estado, AnalistaId)
    INCLUDE (CodigoIncidente, Prioridad, FechaCreacionUtc);
GO

CREATE TABLE dbo.HistorialIncidentes (
    HistorialId     BIGINT        IDENTITY (1, 1) NOT NULL,
    IncidenteId     INT           NOT NULL,
    EstadoAnterior  NVARCHAR(20)  NULL,        -- NULL en la creación
    EstadoNuevo     NVARCHAR(20)  NOT NULL,
    UsuarioId       INT           NOT NULL,
    FechaUtc        DATETIME2(0)  NOT NULL CONSTRAINT DF_Historial_Fecha DEFAULT (SYSUTCDATETIME()),
    Accion          NVARCHAR(50)  NOT NULL,    -- Creación / CambioEstado / Reclasificación / Reapertura
    Comentario      NVARCHAR(1000) NOT NULL,
    CONSTRAINT PK_HistorialIncidentes PRIMARY KEY (HistorialId),
    CONSTRAINT FK_Historial_Incidente FOREIGN KEY (IncidenteId) REFERENCES dbo.Incidentes (IncidenteId),
    CONSTRAINT FK_Historial_Usuario FOREIGN KEY (UsuarioId) REFERENCES dbo.Usuarios (UsuarioId)
);
GO

CREATE NONCLUSTERED INDEX IX_Historial_Incidente_Fecha
    ON dbo.HistorialIncidentes (IncidenteId, FechaUtc);
GO

/* Máquina de estados reforzada en BD (la BLL también la valida). La reapertura
   (Resuelto/Falso positivo → Abierto) solo la permite la BLL para Administradores;
   este trigger la admite a nivel físico para no romper ese flujo controlado. */
CREATE OR ALTER TRIGGER dbo.Trg_Incidentes_ValidarTransicion
ON dbo.Incidentes
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT UPDATE (Estado)
        RETURN;
    IF EXISTS (
        SELECT 1
        FROM inserted i
        JOIN deleted d ON d.IncidenteId = i.IncidenteId
        WHERE NOT (
               (d.Estado = N'Abierto'        AND i.Estado IN (N'En análisis', N'Falso positivo'))
            OR (d.Estado = N'En análisis'    AND i.Estado IN (N'Contenido', N'Resuelto', N'Falso positivo'))
            OR (d.Estado = N'Contenido'      AND i.Estado IN (N'Resuelto', N'En análisis'))
            OR (d.Estado IN (N'Resuelto', N'Falso positivo') AND i.Estado = N'Abierto')
        )
    )
    BEGIN
        RAISERROR (N'Transición de estado de incidente no permitida.', 16, 1);
        ROLLBACK TRANSACTION;
        RETURN;
    END
END;
GO

/* ========================== 6. AUDITORÍA Y ERRORES =============================== */

CREATE TABLE dbo.AuditoriaSistema (
    AuditoriaId BIGINT         IDENTITY (1, 1) NOT NULL,
    Usuario     NVARCHAR(50)   NULL,           -- NULL si el fallo fue anónimo (login inválido)
    Ip          VARCHAR(15)    NOT NULL,
    Accion      NVARCHAR(50)   NOT NULL,
    Entidad     NVARCHAR(50)   NOT NULL,
    Detalle     NVARCHAR(1000) NOT NULL,
    Resultado   NVARCHAR(20)   NOT NULL,
    FechaUtc    DATETIME2(0)   NOT NULL CONSTRAINT DF_Auditoria_Fecha DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_AuditoriaSistema PRIMARY KEY (AuditoriaId),
    CONSTRAINT CK_AuditoriaSistema_Resultado CHECK (Resultado IN (N'Exitoso', N'Denegado', N'Fallido'))
);
GO

CREATE NONCLUSTERED INDEX IX_AuditoriaSistema_Fecha
    ON dbo.AuditoriaSistema (FechaUtc DESC, Accion);
GO

/* La auditoría es solo inserción: se bloquean UPDATE/DELETE a nivel de BD. */
CREATE OR ALTER TRIGGER dbo.Trg_AuditoriaSistema_BloquearModificacion
ON dbo.AuditoriaSistema
AFTER UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    RAISERROR (N'AuditoriaSistema es de solo inserción; no se permiten UPDATE ni DELETE.', 16, 1);
    ROLLBACK TRANSACTION;
END;
GO

/* Log interno de excepciones técnicas: mensaje al usuario = código de correlación ERR-xxxx. */
CREATE TABLE dbo.ErroresSistema (
    ErrorId          BIGINT         IDENTITY (1, 1) NOT NULL,
    CodigoCorrelacion CHAR(9)       NOT NULL,   -- ERR-XXXXXX
    Mensaje          NVARCHAR(2000) NOT NULL,   -- detalle técnico NUNCA visible al usuario final
    Ubicacion        NVARCHAR(300)  NOT NULL,   -- clase/método
    Pagina           NVARCHAR(200)  NULL,
    Usuario          NVARCHAR(50)   NULL,
    FechaUtc         DATETIME2(0)   NOT NULL CONSTRAINT DF_Errores_Fecha DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_ErroresSistema PRIMARY KEY (ErrorId),
    CONSTRAINT UQ_ErroresSistema_Codigo UNIQUE (CodigoCorrelacion)
);
GO

/* ============================== 7. DATOS DE PRUEBA =============================== */

INSERT INTO dbo.Roles (RolId, Nombre, Descripcion) VALUES
    (1, N'Administrador',         N'CRUD de usuarios, reglas y parámetros; acceso a auditoría.'),
    (2, N'Analista de seguridad', N'Gestiona eventos, análisis, alertas e incidentes asignados.'),
    (3, N'Auditor',               N'Solo lectura de reportes, incidentes, historial y auditoría.');
GO

/* Usuarios reales de la aplicación. Hashes PBKDF2-HMAC-SHA256 (120000 iter., salt fijo
   de semilla) generados con el mismo algoritmo que PasswordHasher.vb.
   Credenciales demo:  admin/Admin@Seg2026!  analista/Analista@Seg2026!  auditor/Auditor@Seg2026! */
INSERT INTO dbo.Usuarios (NombreUsuario, HashPassword, NombreCompleto, Email, RolId) VALUES
    (N'admin',    N'PBKDF2$SHA256$120000$QWRtaW5TZWVkU2FsdDAx$AoasrpECJFMbiJCThPQnZTBZS9dgWD69RZ2R98WxAFo=',     N'Adriana Admin',   N'admin@seguridad.lab',    1),
    (N'analista', N'PBKDF2$SHA256$120000$QW5hbGlzdFNlZWRTYWx0MQ==$6ZbmcHj2csA8HoaLOZLX0mQu4wZJ6EYVij7I8NPAPNk=', N'Andrés Analista', N'analista@seguridad.lab', 2),
    (N'auditor',  N'PBKDF2$SHA256$120000$QXVkaXRvclNlZWRTYWx0MQ==$03bNaahF3STO6PLLRUO3ENnsmut2gKoxKQMc8r/4s1w=',  N'Alicia Auditora', N'auditor@seguridad.lab',  3);
GO

/* Catálogo de tipos de evento (lista cerrada del formulario de registro). */
INSERT INTO dbo.CatalogoTiposEvento (Codigo, Nombre, GravedadBase, Descripcion) VALUES
    (N'Login',                N'Inicio de sesión',        2, N'Intento de autenticación en la plataforma.'),
    (N'Logout',               N'Cierre de sesión',        1, N'Cierre de sesión del usuario.'),
    (N'AccesoRecurso',        N'Acceso a recurso',        2, N'Acceso a un recurso o servicio del inventario.'),
    (N'AccionAdministrativa', N'Acción administrativa',   4, N'Operación privilegiada de administración.'),
    (N'CambioPassword',       N'Cambio de contraseña',    3, N'Modificación de credenciales.'),
    (N'Transaccion',          N'Transacción',             3, N'Operación transaccional registrada.'),
    (N'PhishingReportado',    N'Phishing reportado',      4, N'Correo o intento de phishing reportado.'),
    (N'ConsultaMasiva',       N'Consulta masiva',         3, N'Consulta que devuelve grandes volúmenes de datos.');
GO

/* Catálogo de recursos con sensibilidad 1-5 (alimenta el factor de riesgo). */
INSERT INTO dbo.CatalogoRecursos (Codigo, Nombre, Sensibilidad, Descripcion) VALUES
    (N'PortalWeb',         N'Portal web',              2, N'Sitio público corporativo.'),
    (N'ServidorCorreo',    N'Servidor de correo',      3, N'Buzones y listas de distribución.'),
    (N'BDProduccion',      N'Base de datos producción',5, N'Datos sensibles de clientes.'),
    (N'PanelAdmin',        N'Panel de administración', 5, N'Consola de administración del sistema.'),
    (N'APIExterna',        N'API externa',             3, N'Interfaz de integración con terceros.'),
    (N'RepositorioCodigo', N'Repositorio de código',   4, N'Código fuente y secretos de build.'),
    (N'VPN',               N'Acceso VPN',              3, N'Conectividad remota a la red interna.'),
    (N'ArchivosCompartidos', N'Archivos compartidos',  2, N'Carpetas de red de uso general.');
GO

/* Parámetros del motor (umbrales de nivel de riesgo, horario UTC, pesos, tolerancias). */
INSERT INTO dbo.ParametrosSistema (Clave, Valor, Descripcion) VALUES
    (N'NivelBajoMax',            N'24',    N'Puntaje máximo del nivel Bajo (0-24).'),
    (N'NivelMedioMax',           N'49',    N'Puntaje máximo del nivel Medio (25-49).'),
    (N'NivelAltoMax',            N'74',    N'Puntaje máximo del nivel Alto (50-74); 75-100 = Crítico.'),
    (N'PesoGravedadMax',         N'25',    N'Peso máximo del factor gravedad base de los tipos de evento.'),
    (N'PesoFrecuenciaMax',       N'20',    N'Peso máximo del factor frecuencia (eventos en la ventana).'),
    (N'PesoSensibilidadMax',     N'25',    N'Peso máximo del factor sensibilidad del recurso.'),
    (N'PesoReincidenciaMax',     N'15',    N'Peso máximo del factor reincidencia (usuario con incidentes previos).'),
    (N'PesoIncidentesAbiertosMax', N'15',  N'Peso máximo por incidentes abiertos/en análisis/contenidos del usuario.'),
    (N'ToleranciaFuturaMinutos', N'5',     N'Tolerancia permitida para FechaHora futura al registrar un evento.'),
    (N'MaxAntiguedadDias',       N'730',   N'FechaHora no puede ser anterior a esta antigüedad (2 años).'),
    (N'MaxEventosAnalisis',      N'5000',  N'Límite de eventos que evalúa una ejecución del motor (protección).'),
    (N'UmbralReincidenciaMin',   N'1',     N'Mínimo de incidentes previos que activa la regla de reincidencia.');
GO

/* Reglas del motor (parámetros editables por el Administrador con validación de rango). */
INSERT INTO dbo.ReglasDeteccion (Codigo, Nombre, Descripcion, Activa, Umbral, VentanaMinutos, SensibilidadMinima, HorarioInicioUtc, HorarioFinUtc, DiasLaborables) VALUES
    (N'IntentosReiterados', N'Intentos reiterados de acceso',
     N'≥ Umbral intentos Fallidos del mismo usuario en ventana deslizante. 4 fallos NO alertan con umbral 5.',
     1, 5, 10, NULL, NULL, NULL, NULL),
    (N'ActividadInusual', N'Actividad desde múltiples IP',
     N'≥ Umbral IP distintas del mismo usuario en la ventana deslizante.',
     1, 3, 15, NULL, NULL, NULL, NULL),
    (N'FueraHorario', N'Acceso fuera de horario laboral',
     N'Acceso Exitoso a recurso con Sensibilidad ≥ SensibilidadMinima fuera del horario UTC permitido.',
     1, NULL, NULL, 4, '08:00', '18:00', N'1,2,3,4,5'),
    (N'ElevacionPrivilegios', N'Elevación de privilegios',
     N'Acción administrativa ejecutada por un usuario sin rol Administrador.',
     1, 1, NULL, NULL, NULL, NULL, NULL),
    (N'Reincidencia', N'Usuario reincidente',
     N'Nuevo evento Fallido de un usuario con incidentes Abiertos / En análisis / Contenidos.',
     1, 1, NULL, NULL, NULL, NULL, NULL);
GO

INSERT INTO dbo.ContadoresIncidentes (Anio, UltimoValor) VALUES (2026, 0);
GO

/* ------------------- Eventos de prueba (160+): ruido + escenarios -------------------
   Fecha base: 2026-10-21 (UTC). Los escenarios cubren los casos límite de las pruebas:
   4 vs 5 fallos, ventana 10 vs 11 min, 2 vs 3 IP, dentro/fuera de horario,
   acción administrativa por usuario sin rol, reincidencia. */

/* 120 eventos de ruido deterministas (logins/logouts/accesos de usuarios simulados). */
;WITH Nums AS (
    SELECT TOP (120) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i
    FROM sys.all_objects a CROSS JOIN sys.all_objects b
)
INSERT INTO dbo.EventosSeguridad (FechaHoraUtc, UsuarioEventos, TipoEventoId, RecursoId, IpOrigen, Resultado, Descripcion)
SELECT
    DATEADD(MINUTE, -n.i * 11, CAST('2026-10-21T07:30:00' AS DATETIME2(0))),
    CONCAT(N'sim_user', 1 + (n.i % 12)),
    CASE WHEN n.i % 17 = 0 THEN 6
         WHEN n.i % 13 = 0 THEN 2
         WHEN n.i % 11 = 0 THEN 3
         ELSE 1 END,
    CASE WHEN n.i % 11 = 0 THEN 1 + (n.i % 8) ELSE NULL END,
    CONCAT('10.0.', n.i % 25, '.', 1 + (n.i % 250)),
    CASE WHEN n.i % 5 = 0 THEN 'Fallida' ELSE 'Exitosa' END,
    CONCAT(N'Evento de prueba generado masivamente (simulación #', n.i, N').')
FROM Nums n;
GO

/* Escenario A: user01 → 4 fallos en 8 min (umbral=5): NO debe alertar. */
INSERT INTO dbo.EventosSeguridad (FechaHoraUtc, UsuarioEventos, TipoEventoId, RecursoId, IpOrigen, Resultado, Descripcion) VALUES
    ('2026-10-21T09:00:00', N'user01', 1, NULL, '203.0.113.10', 'Fallida', N'Intento de login fallido (escenario A, fallo 1 de 4).'),
    ('2026-10-21T09:02:00', N'user01', 1, NULL, '203.0.113.10', 'Fallida', N'Intento de login fallido (escenario A, fallo 2 de 4).'),
    ('2026-10-21T09:04:00', N'user01', 1, NULL, '203.0.113.10', 'Fallida', N'Intento de login fallido (escenario A, fallo 3 de 4).'),
    ('2026-10-21T09:06:00', N'user01', 1, NULL, '203.0.113.10', 'Fallida', N'Intento de login fallido (escenario A, fallo 4 de 4; no alerta).');
GO

/* Escenario B: user02 → 5 fallos en 8 min (umbral=5): DEBE alertar. */
INSERT INTO dbo.EventosSeguridad (FechaHoraUtc, UsuarioEventos, TipoEventoId, RecursoId, IpOrigen, Resultado, Descripcion) VALUES
    ('2026-10-21T09:10:00', N'user02', 1, NULL, '203.0.113.20', 'Fallida', N'Intento de login fallido (escenario B, fallo 1 de 5).'),
    ('2026-10-21T09:12:00', N'user02', 1, NULL, '203.0.113.20', 'Fallida', N'Intento de login fallido (escenario B, fallo 2 de 5).'),
    ('2026-10-21T09:14:00', N'user02', 1, NULL, '203.0.113.20', 'Fallida', N'Intento de login fallido (escenario B, fallo 3 de 5).'),
    ('2026-10-21T09:16:00', N'user02', 1, NULL, '203.0.113.20', 'Fallida', N'Intento de login fallido (escenario B, fallo 4 de 5).'),
    ('2026-10-21T09:18:00', N'user02', 1, NULL, '203.0.113.20', 'Fallida', N'Intento de login fallido (escenario B, fallo 5 de 5; alerta).');
GO

/* Escenario C: user03 → 5 fallos repartidos en 11 min: NO debe alertar
   (ninguna ventana deslizante de 10 min contiene 5 fallos). */
INSERT INTO dbo.EventosSeguridad (FechaHoraUtc, UsuarioEventos, TipoEventoId, RecursoId, IpOrigen, Resultado, Descripcion) VALUES
    ('2026-10-21T09:40:00', N'user03', 1, NULL, '203.0.113.30', 'Fallida', N'Intento de login fallido (escenario C, fallo 1 de 5).'),
    ('2026-10-21T09:42:00', N'user03', 1, NULL, '203.0.113.30', 'Fallida', N'Intento de login fallido (escenario C, fallo 2 de 5).'),
    ('2026-10-21T09:44:00', N'user03', 1, NULL, '203.0.113.30', 'Fallida', N'Intento de login fallido (escenario C, fallo 3 de 5).'),
    ('2026-10-21T09:46:00', N'user03', 1, NULL, '203.0.113.30', 'Fallida', N'Intento de login fallido (escenario C, fallo 4 de 5).'),
    ('2026-10-21T09:51:00', N'user03', 1, NULL, '203.0.113.30', 'Fallida', N'Intento de login fallido (escenario C, fallo 5 de 5; ventana de 11 min, no alerta).');
GO

/* Escenario D: user04 → 2 IP distintas en 15 min (NO alerta);
                user05 → 3 IP distintas en 15 min (SÍ alerta). */
INSERT INTO dbo.EventosSeguridad (FechaHoraUtc, UsuarioEventos, TipoEventoId, RecursoId, IpOrigen, Resultado, Descripcion) VALUES
    ('2026-10-21T10:00:00', N'user04', 1, NULL, '198.51.100.1', 'Exitosa', N'Login exitoso desde IP A (escenario D, 2 IP: sin alerta).'),
    ('2026-10-21T10:07:00', N'user04', 1, NULL, '198.51.100.2', 'Exitosa', N'Login exitoso desde IP B (escenario D, 2 IP en 15 min: sin alerta).'),
    ('2026-10-21T10:10:00', N'user05', 1, NULL, '198.51.100.3', 'Exitosa', N'Login exitoso desde IP A (escenario E3IP, 1).'),
    ('2026-10-21T10:14:00', N'user05', 1, NULL, '198.51.100.4', 'Exitosa', N'Login exitoso desde IP B (escenario E3IP, 2).'),
    ('2026-10-21T10:18:00', N'user05', 1, NULL, '198.51.100.5', 'Exitosa', N'Login exitoso desde IP C (escenario E3IP, 3 IP en 15 min: alerta).');
GO

/* Escenario F (horario): user06 accede a BDProducción (sensibilidad 5):
   - 02:00 UTC fuera de horario (08:00-18:00) → alerta por horario.
   - 14:00 UTC dentro de horario → NO alerta por horario. */
INSERT INTO dbo.EventosSeguridad (FechaHoraUtc, UsuarioEventos, TipoEventoId, RecursoId, IpOrigen, Resultado, Descripcion) VALUES
    ('2026-10-21T02:00:00', N'user06', 3, 3, '192.0.2.50', 'Exitosa', N'Consulta a BDProducción a las 02:00 UTC (fuera de horario: alerta).'),
    ('2026-10-21T02:05:00', N'user06', 3, 4, '192.0.2.50', 'Exitosa', N'Acceso al PanelAdmin a las 02:05 UTC (fuera de horario: alerta).'),
    ('2026-10-21T14:00:00', N'user06', 3, 3, '192.0.2.50', 'Exitosa', N'Consulta a BDProducción a las 14:00 UTC (dentro de horario: sin alerta por horario).'),
    ('2026-10-21T14:10:00', N'user06', 3, 1, '192.0.2.50', 'Exitosa', N'Acceso al PortalWeb a las 14:10 UTC (dentro de horario y sensibilidad baja).');
GO

/* Escenario G (elevación de privilegios): user07 ejecuta acciones administrativas
   sin ser usuario administrador de la aplicación → alerta + la página rechaza la acción. */
INSERT INTO dbo.EventosSeguridad (FechaHoraUtc, UsuarioEventos, TipoEventoId, RecursoId, IpOrigen, Resultado, Descripcion) VALUES
    ('2026-10-21T11:00:00', N'user07', 4, 4, '192.0.2.77', 'Exitosa', N'Alta de usuario realizada por user07 (sin rol admin: elevación de privilegios).'),
    ('2026-10-21T11:20:00', N'user07', 4, 3, '192.0.2.77', 'Exitosa', N'Cambio de parámetros del sistema por user07 (sin rol admin: elevación de privilegios).');
GO

/* Escenario H (reincidencia): user02 vuelve a fallar el 22/10; si ya tiene un
   incidente activo generado del análisis del escenario B, esta alerta hereda el
   factor de reincidencia en el puntaje de riesgo. */
INSERT INTO dbo.EventosSeguridad (FechaHoraUtc, UsuarioEventos, TipoEventoId, RecursoId, IpOrigen, Resultado, Descripcion) VALUES
    ('2026-10-22T09:00:00', N'user02', 1, NULL, '203.0.113.21', 'Fallida', N'Intento de login fallido (escenario H, reincidencia 1).'),
    ('2026-10-22T09:01:00', N'user02', 1, NULL, '203.0.113.21', 'Fallida', N'Intento de login fallido (escenario H, reincidencia 2).'),
    ('2026-10-22T09:02:00', N'user02', 1, NULL, '203.0.113.21', 'Fallida', N'Intento de login fallido (escenario H, reincidencia 3).'),
    ('2026-10-22T09:03:00', N'user02', 1, NULL, '203.0.113.21', 'Fallida', N'Intento de login fallido (escenario H, reincidencia 4).'),
    ('2026-10-22T09:04:00', N'user02', 1, NULL, '203.0.113.21', 'Fallida', N'Intento de login fallido (escenario H, reincidencia 5: alerta).');
GO

/* Escenario I (casos borde): eventos con la MISMA marca de tiempo y longitud máxima. */
DECLARE @Desc1 NVARCHAR(500) =
    N'Consulta masiva rechazada con descripción al límite máximo de 500 caracteres usada para validar la política de longitud: ';
DECLARE @Desc2 NVARCHAR(500) =
    N'Fin de la descripción de prueba al límite exacto permitido por la validación del servidor.';
INSERT INTO dbo.EventosSeguridad (FechaHoraUtc, UsuarioEventos, TipoEventoId, RecursoId, IpOrigen, Resultado, Descripcion) VALUES
    ('2026-10-21T12:00:00', N'user08', 6, 5, '198.18.0.1',  'Exitosa', N'Transacción simultánea 1/2: dos eventos con idéntica marca de tiempo para probar el orden estable.'),
    ('2026-10-21T12:00:00', N'user08', 6, 5, '198.18.0.1',  'Exitosa', N'Transacción simultánea 2/2: dos eventos con idéntica marca de tiempo para probar el orden estable.'),
    ('2026-10-21T12:30:00', N'user09', 8, 3, '198.18.0.2',  'Fallida',
        /* DATALENGTH/2 porque LEN() ignora espacios finales y el texto termina en ": " */
        @Desc1 + REPLICATE(N'X', 500 - DATALENGTH(@Desc1) / 2 - DATALENGTH(@Desc2) / 2) + @Desc2);
GO

/* Escenario J: logins exitosos de referencia y un phishing reportado (variedad de tipos). */
INSERT INTO dbo.EventosSeguridad (FechaHoraUtc, UsuarioEventos, TipoEventoId, RecursoId, IpOrigen, Resultado, Descripcion) VALUES
    ('2026-10-21T08:00:00', N'user10', 1, NULL, '203.0.113.50', 'Exitosa', N'Login exitoso habitual de user10 (escenario J).'),
    ('2026-10-21T08:30:00', N'user10', 3, 1,   '203.0.113.50', 'Exitosa', N'Acceso habitual al PortalWeb de user10 (escenario J).'),
    ('2026-10-21T10:45:00', N'user10', 7, NULL, '203.0.113.50', 'Exitosa', N'Phishing reportado por user10 (escenario J).'),
    ('2026-10-21T16:00:00', N'user10', 2, NULL, '203.0.113.50', 'Exitosa', N'Cierre de sesión de user10 (escenario J).'),
    ('2026-10-22T08:00:00', N'user11', 5, NULL, '203.0.113.60', 'Exitosa', N'Cambio de contraseña periódico de user11 (escenario J).');
GO
/* ------------------------------------------------------------------------------------ */

/* Auditoría inicial de referencia (tabla solo inserción). */
INSERT INTO dbo.AuditoriaSistema (Usuario, Ip, Accion, Entidad, Detalle, Resultado) VALUES
    (N'sistema', N'127.0.0.1', N'Semilla', N'DatosPrueba', N'Carga inicial del script Database\Script.sql.', N'Exitoso');
GO

PRINT N'Script completado: base SeguridadDB creada con datos de prueba.';
PRINT N'Credenciales demo -> admin: Admin@Seg2026! | analista: Analista@Seg2026! | auditor: Auditor@Seg2026!';
GO
