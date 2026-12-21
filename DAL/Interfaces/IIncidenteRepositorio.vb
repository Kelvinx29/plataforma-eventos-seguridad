Imports System.Data.SqlClient
Imports lab_1.Entidades

Namespace DAL.Interfaces
    ''' <summary>Contrato de acceso a incidentes e historial (concurrencia optimista con RowVer).</summary>
    Public Interface IIncidenteRepositorio
        ''' <summary>
        ''' Reserva atómicamente el siguiente código INC-AAAA-000001 actualizando
        ''' ContadoresIncidentes (UPDATE ... OUTPUT) dentro de la transacción indicada.
        ''' </summary>
        Function ObtenerSiguienteCodigo(anio As Integer,
                                        Optional cn As SqlConnection = Nothing,
                                        Optional tx As SqlTransaction = Nothing) As String

        Function Insertar(incidente As Incidente,
                          Optional cn As SqlConnection = Nothing,
                          Optional tx As SqlTransaction = Nothing) As Integer

        Function ObtenerPorId(incidenteId As Integer) As Incidente
        Function ObtenerPorAlertaId(alertaId As Long) As Incidente
        Function Listar(filtro As FiltroIncidentes) As ResultadoPaginado(Of Incidente)

        ''' <summary>
        ''' Actualiza estado/acciones/cierre solo si el RowVer coincide (optimista).
        ''' Devuelve False si otro usuario modificó el incidente primero.
        ''' </summary>
        Function ActualizarEstado(incidenteId As Integer, nuevoEstado As String,
                                  acciones As String, fechaCierreUtc As DateTime?,
                                  justificacion As String, rowVerActual As Byte(),
                                  Optional cn As SqlConnection = Nothing,
                                  Optional tx As SqlTransaction = Nothing) As Boolean

        Function ActualizarAnalista(incidenteId As Integer, analistaId As Integer,
                                    rowVerActual As Byte(),
                                    Optional cn As SqlConnection = Nothing,
                                    Optional tx As SqlTransaction = Nothing) As Boolean

        Sub InsertarHistorial(historial As HistorialIncidente,
                              Optional cn As SqlConnection = Nothing,
                              Optional tx As SqlTransaction = Nothing)

        Function ObtenerHistorial(incidenteId As Integer) As List(Of HistorialIncidente)

        ''' <summary>Cuenta incidentes pendientes (Abierto/En análisis/Contenido) por usuario de alerta.</summary>
        Function ContarPendientesPorUsuario(usuarios As IEnumerable(Of String)) As Dictionary(Of String, Integer)

        ''' <summary>Cuenta incidentes de CUALQUIER estado por usuario de alerta (factor reincidencia).</summary>
        Function ContarTodosPorUsuario(usuarios As IEnumerable(Of String)) As Dictionary(Of String, Integer)

        ''' <summary>Total de incidentes pendientes (tarjeta del panel).</summary>
        Function ContarPendientes() As Integer
    End Interface
End Namespace
