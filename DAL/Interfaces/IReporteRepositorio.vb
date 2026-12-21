Imports lab_1.Entidades

Namespace DAL.Interfaces
    ''' <summary>Consultas agregadas para el panel y los gráficos (Chart.js).</summary>
    Public Interface IReporteRepositorio
        Function ObtenerTarjetas(filtro As FiltroPanel) As TarjetasResumen
        Function AlertasPorNivel(filtro As FiltroPanel) As SerieGrafico
        Function TopTiposEventos(filtro As FiltroPanel, topN As Integer) As SerieGrafico
        Function TopUsuariosAlertas(filtro As FiltroPanel, topN As Integer) As SerieGrafico
        Function EvolucionIncidentes(filtro As FiltroPanel) As SerieGrafico
    End Interface
End Namespace
