# Plataforma de Análisis de Eventos de Seguridad

Aplicación web **ASP.NET Web Forms + VB.NET (.NET Framework 4.8)** para ingesta, análisis
y gestión de eventos de seguridad informática. Tres roles (Administrador, Analista,
Auditor), motor de reglas con detección en ventana deslizante, puntuación de riesgo,
máquina de estados de incidentes y auditoría completa de acciones.

## Índice

1. [Requisitos](#1-requisitos)
2. [Instalación y ejecución](#2-instalación-y-ejecución)
3. [Credenciales de prueba](#3-credenciales-de-prueba)
4. [Arquitectura](#4-arquitectura)
5. [Base de datos](#5-base-de-datos)
6. [Seguridad](#6-seguridad)
7. [Motor de análisis](#7-motor-de-análisis)
8. [Páginas de la aplicación](#8-páginas-de-la-aplicación)
9. [Pruebas unitarias](#9-pruebas-unitarias)
10. [Decisiones técnicas y fases de entrega](#10-decisiones-técnicas-y-fases-de-entrega)

---

## 1. Requisitos

- Windows con IIS Express o IIS (la aplicación es Web Forms clásica).
- Visual Studio 2022/18 (MSBuild en `C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\`).
- SQL Server 2022 Express en `localhost\SQLEXPRESS` con **autenticación de Windows**
  (la conexión usa `Trusted_Connection=True`; cambiar el connection string en
  `Web.config` si cambia el servidor).
- .NET Framework 4.8 (viene con Windows 10/11 actualizados y VS 2022+).

## 2. Instalación y ejecución

1. **Crear la base de datos**: ejecutar `Database\Script.sql` completo contra
   `localhost\SQLEXPRESS` (sqlcmd o SSMS). El script es idempotente para datos seed
   (`IF NOT EXISTS`) y crea las 14 tablas, triggers, 5 reglas, 12 parámetros,
   3 usuarios y ~158 eventos de demostración. Requiere BOM UTF-8 (ya incluido).
2. **Compilar**: abrir `lab_1.slnx` en Visual Studio y compilar (Debug), o desde
   terminal:
   ```
   "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" lab_1.vbproj /t:Build /p:Configuration=Debug
   ```
3. **Ejecutar**: F5 en Visual Studio (IIS Express). La aplicación redirige a
   `Login.aspx` automáticamente (denegación anónima global en `Web.config`).
4. **Datos de demostración en la app**: la página *Eventos* tiene el botón
   «Cargar lote de prueba» que genera ~60 eventos relativos a la fecha actual con
   los escenarios A–I (ráfagas de fallos, fuerza bruta desde muchas IPs, fuera de
   horario, elevación de privilegios, reincidencia, etc.). Es seguro pulsarlo
   varias veces: la huella anti-duplicados de alertas evita duplicados en reanálisis.

## 3. Credenciales de prueba

| Usuario     | Contraseña          | Rol            |
|-------------|---------------------|----------------|
| `admin`     | `Admin@Seg2026!`    | Administrador  |
| `analista`  | `Analista@Seg2026!` | Analista       |
| `auditor`   | `Auditor@Seg2026!`  | Auditor        |

Los hashes PBKDF2 de estos usuarios están sembrados en el script SQL (formato
`PBKDF2$SHA256$120000$<saltB64>$<hashB64>`, salts fijos de seed para que sean
verificables). En producción se regeneran con «Cambiar contraseña».

## 4. Arquitectura

Capas como **carpetas dentro del mismo sitio web** (decisión acordada: un solo
proyecto compilable, sin proyectos separados), con separación lógica estricta:

```
lab_1/
├── Database/Script.sql        # DDL + seed completo (único script)
├── Entidades/                 # Objetos de dominio (POCOs): EventoSeguridad, Incidente, etc.
├── DAL/                       # Acceso a datos (ADO.NET puro, sin ORM)
│   ├── Conexion.vb            # Cadena de conexión desde Web.config
│   ├── TransaccionSql.vb      # Patrón transaccional Ejecutar(Sub(cn, tx)...)
│   ├── CatalogoTiposCache.vb  # Caché de catálogos (tipos, severidades, estados)
│   └── Repositorios/          # 8 repositorios (Eventos, Alertas, Incidentes,
│                              #   Usuarios, Reglas, Auditoría, Parámetros, Catálogos)
├── BLL/                       # Lógica de negocio
│   ├── Seguridad/             # PasswordHasher (PBKDF2-SHA256 manual), Autorizador
│   ├── Motor/                 # Detectores, CalculadoraRiesgo, MaquinaEstadosIncidente
│   ├── Servicios/             # 9 servicios (Autenticacion, Evento, Analisis,
│   │                          #   Incidente, Usuario, Regla, Alerta, Reporte, LotePrueba)
│   └── Utilidades/            # Validaciones, ResultadoServicio/ResultadoPagina
├── BLL, DAL, Entidades están protegidos por <hiddenSegments> en Web.config
├── PaginaSegura.vb            # Base de páginas: auth, permisos, 403/500, formato UTC
├── Site.Master + Content/Site.css  # Maestro y tema oscuro
├── *.aspx (+ .vb)             # Páginas (ver sección 8)
├── Scripts/chart.umd.min.js   # Chart.js 4.4.1 local (sin CDN)
└── lab_1.Tests/               # Proyecto MSTest (net48)
```

**Namespaces**: `RootNamespace` del proyecto es `lab_1`; cada archivo declara su
namespace explícitamente (p. ej. `Namespace BLL.Seguridad`). Las carpetas **no**
mapean namespaces automáticamente en proyectos Web Application clásicos.

**Patrón transaccional**: los servicios usan
`TransaccionSql.Ejecutar(Sub(cn, tx) ...)`; el commit/rollback es automático y los
conflictos de concurrencia se señalan con una excepción privada dentro del lambda
(nunca `tx.Rollback()` manual seguido de commit).

**Modelo de resultado**: los servicios devuelven `ResultadoServicio(Of T)` con
`EsCorrecto`, `Datos`, `CodigoError`, `Mensaje`; las páginas traducen a HTTP 403/500
con códigos `ERR-` cuando procede.

## 5. Base de datos

14 tablas en `SeguridadDB`:

- **Usuarios** (Id, Usuario, HashPassword, NombreCompleto, RolId, Activo, BloqueadoHastaUtc, FechaCreacionUtc, FechaUltimoAccesoUtc)
- **Roles** (1=Administrador, 2=Analista, 3=Auditor)
- **EventosSeguridad** (Id, TipoEventoId, Severidad, UsuarioAfectado, DireccionIp,
  Dispositivo, Descripcion, FechaEventoUtc, FechaRegistroUtc, OrigenLote)
- **TiposEvento**, **TiposOrigen**: catálogos
- **ReglasDeteccion** (TipoEventoId, UmbralFallos, VentanaMinutos, SensibilidadHorario,
  HoraInicioUtc, HoraFinUtc, DiasLaborables, UmbralIpsDistintas, DuplicadosPorMinuto,
  UmbralElevacion, UmbralReincidencia, PesoGravedad, PesoFrecuencia, PesoContexto, Activa)
- **ParametrosRegla** (ReglaId, Clave, Valor) — parámetros ajustables por clave
- **AlertasGeneradas** (Id, ReglaId, UsuarioAfectado, SeveridadCalculada, PuntajeRiesgo,
  NivelRiesgo, Desglose, FechaAlertaUtc, Estado, FechaResolucionUtc, ResueltoPor,
  Huella UNIQUE VARBINARY(32)) — huella = SHA256("ReglaId|Usuario|minutoUTC") anti-duplicados
- **Incidentes** (Id, Codigo UNIQUE, Titulo, Descripcion, EstadoId, Severidad,
  AlertaOrigenId, AsignadoA, CreadoPor, FechaCreacionUtc, FechaActualizacionUtc, RowVersion)
- **EstadosIncidente**, **TransicionesIncidente**: máquina de estados persistida
  (reapertura solo Administrador, también validada en BLL y en trigger)
- **BitacoraAuditoria** + **AuditoriaSistema**: trazabilidad de acciones e
  integridad de la bitácora

**Triggers**:

- `Trg_Incidentes_ValidarTransicion`: segunda línea de defensa de la máquina de
  estados a nivel SQL (rechaza transiciones inválidas y reapertura por no-admin).
- `Trg_AuditoriaSistema_BloquearModificacion`: impide UPDATE/DELETE sobre la
  auditoría de sistema.

**Fechas**: todas en **UTC** (columnas `*Utc`). Horario laboral configurado en UTC
(08:00–18:00, lunes–viernes, ISO-8601).

**Conteos con `DATALENGTH/2`**: `LEN()` ignora espacios finales en SQL Server;
las validaciones de longitud del script usan `DATALENGTH(col)/2`.

## 6. Seguridad

- **Contraseñas**: PBKDF2-HMAC-SHA256 implementado a mano (net48 solo ofrece
  `Rfc2898DeriveBytes` con HMAC-SHA1), 120.000 iteraciones, salt aleatorio de 16
  bytes (RNGCryptoServiceProvider), hash de 32 bytes, comparación en **tiempo
  constante** (bucle XOR sin early-exit). Validado en pruebas contra los vectores
  oficiales PBKDF2-SHA256 (c=1 y c=2). Formato:
  `PBKDF2$SHA256$120000$saltB64$hashB64`.
- **Política de contraseña**: mínimo 12 caracteres, mayúscula, minúscula, número y
  símbolo (`PoliticaPassword`).
- **Autenticación**: formularios ASP.NET; cookie `.SEGURIDADAUTH` con 30 minutos de
  expiración, `HttpOnly`, `SameSite=Lax`, `protection="All"` (validación de
  ` ViewState` + `RequestValidation`). `<deny users="?"/>` global; páginas públicas
  permitidas explícitamente por `<location>`: Login, 403, 404, 500.
- **Autorización por rol** (`Autorizador` + matriz en código):

  | Función                        | Admin | Analista | Auditor |
  |--------------------------------|:-----:|:--------:|:-------:|
  | Ver tablero/eventos/alertas    | ✔ | ✔ | ✔ |
  | Registrar eventos / análisis   | ✔ | ✔ | ✖ |
  | Gestionar incidentes           | ✔ | ✔ (propios) | ✖ |
  | **Reabrir** incidentes         | ✔ | ✖ | ✖ |
  | Administrar usuarios/reglas    | ✔ | ✖ | ✖ |
  | Ver auditoría                  | ✔ | ✖ | ✔ |

- **IDOR**: `IncidenteServicio.ObtenerConAutorizacion` valida pertenencia/rol en el
  servidor antes de devolver datos; un Analista no puede abrir el incidente de otro.
- **Expiración de sesión**: sesión y usuario activo verificados en `PaginaSegura.OnInit`;
  bloqueo temporal por intentos fallidos (`BloqueadoHastaUtc`).
- **Cabeceras HTTP** (Web.config): `X-Content-Type-Options`, `X-Frame-Options`,
  `X-XSS-Protection`, `Referrer-Policy`, CSP (`script-src 'self' 'unsafe-inline'`
  — necesario para los postbacks inline de Web Forms).
- **`enableVersionHeader="false"`**: elimina la cabecera que filtra la versión de .NET.
- **`hiddenSegments`**: `Database`, `BLL`, `DAL`, `Entidades` no accesibles por URL
  (más los segmentos por defecto de IIS como `App_Data` y `bin`).
- **Errores**: `customErrors mode="RemoteOnly" redirectMode="ResponseRewrite"` hacia
  `403.aspx` / `404.aspx` / `500.aspx`; `Application_Error` registra y redirige a
  `500.aspx?codigo=ERR-XXXX` (ignora `ThreadAbortException`). Los mensajes mostrados
  al usuario son genéricos (no filtran stack traces ni existencia de recursos).
- **XSS/CSV**: todas las páginas usan `HttpUtility.HtmlEncode` en datos de usuario;
  `Validaciones.SanitizarCsv` neutraliza formula injection (`=`, `+`, `-`, `@`,
  tab, CR) y escapa comillas por duplicado (estándar CSV).
- **Validación de rangos**: los análisis exigen rangos ≤ 90 días; las fechas de
  eventos no pueden ser futuras ni anteriores a 2 años.

## 7. Motor de análisis

Lógica pura en `BLL\Motor\` (sin dependencias de BD → 100% testeable):

- **Detectores.vb** — ventana deslizante sobre eventos ya ordenados por usuario:
  - `Fallos`: ≥ UmbralFallos de un tipo dentro de VentanaMinutos.
  - `FuerzaBruta`: ≥ UmbralIpsDistintas desde IPs distintas en la ventana.
  - `FueraDeHorario`: eventos del tipo con SensibilidadHorario fuera de
    HoraInicioUtc–HoraFinUtc (cruce de medianoche soportado) en días laborables.
  - `ElevacionPrivilegios`: eventos de elevación de usuarios no administradores.
  - `Reincidencia`: ≥ UmbralReincidencia repitiendo el umbral de ventana.
  - Helpers: `DiaSemanaIso` (lunes=1), agrupaciones por usuario/IP/día.
- **CalculadoraRiesgo.vb** — puntaje 0–100: `Puntaje = min(100, Gravedad +
  Frecuencia + Contexto)` con pesos de la regla (`PesoGravedad`, `PesoFrecuencia`,
  `PesoContexto`); frecuencia satura en 2× umbral; niveles: 0–24 Bajo, 25–49 Medio,
  50–74 Alto, 75–100 Crítico. `DesgloseJson` expone el desglose para la alerta.
- **MaquinaEstadosIncidente.vb** — transiciones:
  - Abierto → En análisis
  - En análisis → Contenido / Resuelto
  - Contenido → En análisis / Resuelto
  - Resuelto → Cerrado / **Reabierto (solo Administrador)**
  - Cerrado → Reabierto (solo Administrador)
  - `EsEstadoFinal`, `EsPendiente` para listados; rechaza cualquier otra transición.
- **Flujo completo**: EventoServicio → AnalisisServicio aplica reglas activas en el
  rango → crea/actualiza Alertas (UPSERT por huella SHA256 de minuto) → desde
  Alertas se crea el Incidente (con reintento ante colisión de código 2627/2601) →
  transiciones validadas en BLL + trigger SQL.

## 8. Páginas de la aplicación

| Página | Función | Roles |
|--------|---------|-------|
| `Login.aspx` | Autenticación (mensajes genéricos) | público |
| `Default.aspx` | Tablero: 4 tarjetas, filtros, 4 gráficos Chart.js (JSON embebido con Newtonsoft) | autenticados |
| `Eventos.aspx` | Registro manual, carga CSV, lote de prueba, listado paginado | Admin, Analista |
| `Alertas.aspx` | Listado, detalle, revisar/descartar, crear incidente | autenticados |
| `Incidentes.aspx` | Listado, detalle, timeline de transiciones, transicionar (reapertura filtrada) | Admin, Analista |
| `Analisis.aspx` | Análisis a demanda por rango ≤ 90 días | Admin, Analista |
| `Auditoria.aspx` | Bitácora de auditoría | Admin, Auditor |
| `Usuarios.aspx` | CRUD usuarios, reset contraseña, bloqueo, mi contraseña | Admin |
| `Reglas.aspx` | Edición de reglas y parámetros por clave | Admin |
| `403/404/500.aspx` | Páginas de error personalizadas | público |

Todas las protegidas heredan de `PaginaSegura`; la navegación (`Site.Master`)
oculta enlaces no permitidos al rol (la autorización real siempre es en servidor).

## 9. Proyecto de pruebas

`lab_1.Tests` (MSTest, net48) — **51 pruebas, todas correctas**:

| Suite | Cubre |
|-------|-------|
| `PasswordHasherTests` | Vectores oficiales PBKDF2-SHA256 (c=1, c=2) contra `Derivar`, formato, salt único, formatos inválidos, comparación en tiempo constante |
| `DetectoresTests` | 4 vs 5 fallos, ventana 10 vs 11 min, usuarios independientes, 2 vs 3 IPs, horario (lunes 09:00, lunes 02:00, sábado, cruce medianoche), `DiaSemanaIso`, elevación, reincidencia |
| `CalculadoraRiesgoTests` | Cortes de nivel 0/24/25/49/50/74/75/100, caso mínimo, saturación en 100, frecuencia satura en 2× umbral, JSON de desglose |
| `MaquinaEstadosTests` | Transiciones por estado, reapertura solo Admin, transiciones ilegales, estados finales/pendientes |
| `ValidacionesTests` | IPv4 válidas/inválidas (`010.1.1.1` rechazado, `::1` rechazado), formula injection, escapado CSV, rango de fechas invertido, fecha futura/vieja, usuario, longitudes |
| `PoliticaPasswordTests` | 7 pruebas de reglas de contraseña |
| `ReglaValidacionTests` | Umbral 2–100, ventana obligatoria, horario, días laborables, rangos de parámetros por clave (miembros `Friend` vía `InternalsVisibleTo`) |

Ejecutar desde Visual Studio (Test Explorer) o:

```
"C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" "lab_1.Tests\lab_1.Tests.vbproj" /t:Build /p:Configuration=Debug
"C:\Program Files\Microsoft Visual Studio\18\Community\Common7\IDE\Extensions\TestPlatform\vstest.console.exe" "lab_1.Tests\bin\Debug\lab_1.Tests.dll"
```

Salida esperada: `Correctas! - Con error: 0, Superado: 51, Omitido: 0, Total: 51`.

## 10. Decisiones técnicas y fases de entrega

Fases construidas en orden, cada una compilable y ejecutable antes de pasar a la
siguiente:

1. **Fase 1 — SQL**: `Database\Script.sql` único con DDL + seed (ejecutado con
   éxito contra `localhost\SQLEXPRESS`).
2. **Fase 2 — DAL**: 17 entidades, conexión, transacciones, caché de catálogos,
   8 interfaces y 8 repositorios ADO.NET.
3. **Fase 3 — BLL**: servicios y motor; patrón `ResultadoServicio`.
4. **Fase 4 — Seguridad web**: `Web.config` (auth, headers, customErrors,
   hiddenSegments), `PaginaSegura`, páginas de error, `Application_Error`.
5. **Fase 5 — Páginas y CSS**: tema oscuro, maestro, 10 páginas funcionales,
   Chart.js local.
6. **Fase 6 — Pruebas MSTest**: 51 pruebas de lógica pura (motor, hash,
   validaciones, máquina de estados, política).

Decisiones acordadas con el usuario:

- SQL en `localhost\SQLEXPRESS` con autenticación de Windows.
- Capas como carpetas del sitio web (un solo proyecto web compilable).
- Chart.js descargado localmente a `Scripts\` (sin CDN, funciona offline).
- PBKDF2-SHA256 manual por la limitación de `Rfc2898DeriveBytes` en net48.
- Fechas en UTC en toda la capa de persistencia; presentación en la zona del
  usuario vía `PaginaSegura.FormatoUtc`.

Notas de implementación útiles:

- Los archivos nuevos deben registrarse en `lab_1.vbproj` (lista explícita de
  `Compile`/`Content`, no hay globs).
- `VB.NET`: `List.Count` (propiedad) eclipsa el método de extensión LINQ
  `Count(predicate)` → usar bucles; `WithEvents` obligatorio en controles con
  `Handles`; tipos anónimos con `New With {Key .Prop = ...}` (asignación
  explícita); páginas Web App usan `CodeBehind` + `Inherits="lab_1.X"`.
- `InternalsVisibleTo("lab_1.Tests")` en `My Project\AssemblyInfo.vb` permite
  probar miembros `Friend` (p. ej. `PasswordHasher.Derivar`,
  `ReglaServicio.ValidarParametros`).
