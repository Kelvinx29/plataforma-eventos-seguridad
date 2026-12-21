Imports System.Data.SqlClient
Imports lab_1.Entidades

Namespace DAL.Interfaces
    ''' <summary>Contrato de acceso a alertas (insertadas o actualizadas por UPSERT anti-duplicados).</summary>
    Public Interface IAlertaRepositorio
        Function ObtenerPorHuella(huella As Byte()) As Alerta
        Function ObtenerPorId(alertaId As Long, incluirDetalle As Boolean) As Alerta

        ''' <summary>
        ''' Inserta la alerta con sus eventos origen y reglas activadas en la MISMA transacción.
        ''' Devuelve el AlertaId; si la huella ya existe lanza SqlException con número 2627/2601
        ''' (la BLL reintenta como UPSERT).
        ''' </summary>
        Function Insertar(alerta As Alerta,
                          eventosOrigen As IEnumerable(Of Long),
                          reglasActivadas As IEnumerable(Of ReglaActivada),
                          Optional cn As SqlConnection = Nothing,
                          Optional tx As SqlTransaction = Nothing) As Long

        ''' <summary>
        ''' UPSERT: si la huella existe, actualiza contador/última fecha/puntaje en lugar de duplicar.
        ''' Devuelve True si actualizó la existente, False si no encontró huella (el llamador inserta).
        ''' </summary>
        Function ActualizarPorHuella(huella As Byte(), contadorEventos As Integer,
                                     ultimaFechaUtc As DateTime, puntaje As Integer,
                                     nivelRiesgo As String, explicacion As String,
                                     desgloseFactores As String,
                                     Optional cn As SqlConnection = Nothing,
                                     Optional tx As SqlTransaction = Nothing) As Boolean

        Function Listar(filtro As FiltroAlertas) As ResultadoPaginado(Of Alerta)

        ''' <summary>Inserta faltantes de la relación alerta↔eventos (idempotente: no duplica).</summary>
        Sub AsegurarEventosOrigen(alertaId As Long, eventos As IEnumerable(Of Long),
                                  Optional cn As SqlConnection = Nothing,
                                  Optional tx As SqlTransaction = Nothing)

        ''' <summary>Inserta la regla activada si no existe ya para esa alerta (idempotente).</summary>
        Sub AsegurarReglaActivada(alertaId As Long, reglaId As Integer, explicacion As String,
                                  Optional cn As SqlConnection = Nothing,
                                  Optional tx As SqlTransaction = Nothing)
        Function CambiarEstado(alertaId As Long, estado As String,
                               Optional cn As SqlConnection = Nothing,
                               Optional tx As SqlTransaction = Nothing) As Boolean
        Sub MarcarAsociadaIncidente(alertaId As Long,
                                    Optional cn As SqlConnection = Nothing,
                                    Optional tx As SqlTransaction = Nothing)
    End Interface
End Namespace
