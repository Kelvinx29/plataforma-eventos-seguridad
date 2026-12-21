# Plataforma de Análisis de Eventos de Seguridad

Aplicación web **ASP.NET Web Forms + VB.NET (.NET Framework 4.8)** para la ingesta, el análisis
y la gestión de eventos de seguridad informática: motor de reglas con detección en ventana
deslizante, puntuación de riesgo, máquina de estados de incidentes, alertas, auditoría y
pruebas unitarias.

> **Proyecto individual** — diseñado, programado y documentado por **Kelvin Atencio** ([@kelvinx29](https://github.com/kelvinx29)).

La documentación técnica completa (arquitectura, base de datos, motor de análisis, reglas y
decisiones de diseño) está en [`DOC.md`](DOC.md).

## Funcionalidades

- **Tres roles**: Administrador, Analista y Auditor, con permisos diferenciados por página y acción.
- **Ingesta de eventos de seguridad** (tipo, severidad, usuario afectado, IP, dispositivo, descripción).
- **Motor de reglas** con detección en ventana deslizante: ráfagas de fallos, fuerza bruta desde
  varias IP, actividad fuera de horario, elevación de privilegios, reincidencia, etc.
- **Puntuación de riesgo** y generación de **alertas** con huella anti-duplicados.
- **Máquina de estados de incidentes** (detección → análisis → respuesta → cierre).
- **Carga de lote de prueba** (~60 eventos de escenarios A–I) desde la página de Eventos.
- **Auditoría** completa de acciones y **reportes** con gráficos (Chart.js local).
- **Seguridad**: contraseñas con PBKDF2-SHA256, autorización en servidor, protección de carpetas
  internas (`BLL`, `DAL`, `Entidades`) y páginas de error 403/404/500.
- **Pruebas unitarias** en `lab_1.Tests` (MSTest, .NET Framework 4.8).

## Arquitectura

Capas como carpetas dentro de un único proyecto web:

```
plataforma-eventos-seguridad/
├── Database/Script.sql        # DDL + seed completo (14 tablas, triggers, reglas, usuarios, eventos demo)
├── Entidades/                 # Objetos de dominio (POCO)
├── DAL/                       # Acceso a datos (ADO.NET puro)
│   ├── Conexion.vb
│   ├── TransaccionSql.vb      # Patrón transaccional
│   ├── CatalogoTiposCache.vb
│   └── Repositorios/          # 8 repositorios
├── BLL/                       # Lógica de negocio
│   ├── Seguridad/             # PasswordHasher (PBKDF2), Autorizador
│   ├── Motor/                 # Detectores, CalculadoraRiesgo, MaquinaEstadosIncidente
│   ├── Servicios/             # 9 servicios
│   └── Utilidades/            # Validaciones, resultados tipados
├── PaginaSegura.vb            # Base de páginas: auth, permisos, 403/500, formato UTC
├── Site.Master + Content/     # Maestro y tema oscuro
├── *.aspx (+ .vb)             # Páginas de la aplicación
├── Scripts/chart.umd.min.js   # Chart.js 4.4.1 local
├── lab_1.Tests/               # Pruebas unitarias (MSTest, net48)
└── DOC.md                     # Documentación técnica completa
```

### Páginas

| Página | Descripción |
|---|---|
| `Login.aspx` / `Logout.aspx` | Autenticación |
| `Default.aspx` | Panel principal |
| `Eventos.aspx` | Ingesta y lote de prueba |
| `Analisis.aspx` | Análisis de eventos |
| `Alertas.aspx` | Alertas generadas |
| `Incidentes.aspx` | Gestión de incidentes |
| `Reglas.aspx` | Configuración de reglas de detección |
| `Reportes.aspx` | Reportes y gráficos |
| `Usuarios.aspx` | Gestión de usuarios |
| `Auditoria.aspx` | Registro de auditoría |
| `403 / 404 / 500.aspx` | Páginas de error |

## Tecnologías

| Capa | Tecnología |
|---|---|
| Lenguaje / framework | VB.NET, ASP.NET Web Forms (.NET Framework 4.8) |
| Base de datos | SQL Server Express (ADO.NET, procedimientos y transacciones) |
| Frontend | ASP.NET Web Forms, CSS propio, Chart.js 4.4.1 |
| Pruebas | MSTest (`lab_1.Tests`) |
| IDE | Visual Studio 2022 |

## Instalación y ejecución

### Requisitos

- Windows con Visual Studio 2022 (ASP.NET y desarrollo web).
- .NET Framework 4.8.
- SQL Server 2022 Express en `localhost\SQLEXPRESS` con autenticación de Windows.

### Pasos

1. **Crear la base de datos**: ejecutar `Database/Script.sql` completo contra
   `localhost\SQLEXPRESS` (sqlcmd o SSMS). Crea las 14 tablas, triggers, 5 reglas, 12 parámetros,
   3 usuarios y ~158 eventos de demostración.
2. **Compilar**: abrir `lab_1.slnx` en Visual Studio y compilar, o desde terminal:
   ```
   "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" lab_1.vbproj /t:Build /p:Configuration=Debug
   ```
3. **Ejecutar**: F5 en Visual Studio (IIS Express). La aplicación redirige a `Login.aspx`.
4. Si el servidor SQL cambia, ajustar la cadena de conexión en `Web.config`.

### Credenciales de prueba

| Usuario | Contraseña | Rol |
|---|---|---|
| `admin` | `Admin@Seg2026!` | Administrador |
| `analista` | `Analista@Seg2026!` | Analista |
| `auditor` | `Auditor@Seg2026!` | Auditor |

> Credenciales de demostración sembradas en el script SQL. En producción se regeneran con
> «Cambiar contraseña».

### Pruebas

```bash
dotnet test lab_1.Tests\lab_1.Tests.csproj
```

O ejecutar desde el Explorador de pruebas de Visual Studio.

## Capturas

Capturas reales tomadas ejecutando el sistema localmente con IIS Express y SQL Server (LocalDB).

| Panel de seguridad | Eventos de seguridad |
|---|---|
| ![Panel](docs/screenshots/eventos-dashboard.png) | ![Eventos](docs/screenshots/eventos-eventos.png) |

| Motor de detección | Alertas |
|---|---|
| ![Análisis](docs/screenshots/eventos-analisis.png) | ![Alertas](docs/screenshots/eventos-alertas.png) |

| Incidentes | Reglas y parámetros |
|---|---|
| ![Incidentes](docs/screenshots/eventos-incidentes.png) | ![Reglas](docs/screenshots/eventos-reglas.png) |

| Auditoría | Inicio de sesión |
|---|---|
| ![Auditoría](docs/screenshots/eventos-auditoria.png) | ![Login](docs/screenshots/eventos-login.png) |

## Autor

**Kelvin Atencio** — Estudiante de Licenciatura en Desarrollo y Gestión de Software (UTP).
- GitHub: [@kelvinx29](https://github.com/kelvinx29)
- Correo: kelvinatencio65@gmail.com

## Licencia

MIT — ver [`LICENSE`](LICENSE).
