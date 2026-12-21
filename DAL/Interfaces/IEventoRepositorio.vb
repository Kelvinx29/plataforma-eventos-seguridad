Imports System.Data.SqlClient
Imports lab_1.Entidades

Namespace DAL.Interfaces
    ''' <summary>Contrato de acceso a eventos de seguridad.</summary>
    Public Interface IEventoRepositorio
        ''' <summary>Inserta un evento y devuelve su EventoId (IDENTITY).</summary>
        Function Insertar(evento As EventoSeguridad,
                          Optional cn As SqlConnection = Nothing,
                          Optional tx As SqlTransaction = Nothing) As Long

        ''' <summary>Inserta un lote dentro de UNA transacción (rollback ante cualquier fila inválida).</summary>
        Function InsertarLote(eventos As IEnumerable(Of EventoSeguridad)) As Integer

        ''' <summary>True si ya existe un evento idéntico (defensa anti doble envío).</summary>
        Function ExisteExacto(evento As EventoSeguridad) As Boolean

        ''' <summary>Listado paginado con filtros parametrizados.</summary>
        Function Listar(filtro As FiltroEventos) As ResultadoPaginado(Of EventoSeguridad)

        ''' <summary>Total de eventos con los filtros aplicados (para las tarjetas del panel).</summary>
        Function Contar(filtro As FiltroPanel) As Integer

        ''' <summary>
        ''' Logins Fallidos en el rango (regla 1). Solo trae las columnas necesarias
        ''' para el windowing en memoria; limitado por maxEventos (protección).
        ''' </summary>
        Function ObtenerFallosLogin(desdeUtc As DateTime, hastaUtc As DateTime,
                                    tipoLoginId As Integer, maxEventos As Integer) As List(Of EventoSeguridad)

        ''' <summary>TODO tipo Login (Exitosa y Fallida) en el rango — regla de multi-IP.</summary>
        Function ObtenerLogins(desdeUtc As DateTime, hastaUtc As DateTime,
                               tipoLoginId As Integer, maxEventos As Integer) As List(Of EventoSeguridad)

        ''' <summary>Accesos Exitosos a recursos en el rango (regla 3; incluye sensibilidad del recurso).</summary>
        Function ObtenerAccesosARecursos(desdeUtc As DateTime, hastaUtc As DateTime,
                                         maxEventos As Integer) As List(Of EventoSeguridad)

        ''' <summary>Acciones administrativas en el rango (regla 4).</summary>
        Function ObtenerAccionesAdministrativas(desdeUtc As DateTime, hastaUtc As DateTime,
                                                maxEventos As Integer) As List(Of EventoSeguridad)

        ''' <summary>Eventos Fallidos cualesquiera en el rango (regla 5: reincidencia).</summary>
        Function ObtenerFallidos(desdeUtc As DateTime, hastaUtc As DateTime,
                                 maxEventos As Integer) As List(Of EventoSeguridad)
    End Interface
End Namespace
