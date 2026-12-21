Imports lab_1.BLL.Servicios
Imports lab_1.Entidades
Imports Microsoft.VisualStudio.TestTools.UnitTesting

''' <summary>
''' Pruebas de los validadores de reglas y parámetros del motor (miembros Friend
''' accesibles gracias a InternalsVisibleTo en AssemblyInfo del proyecto principal).
''' </summary>
<TestClass>
Public Class ReglaValidacionTests

    <TestMethod>
    Public Sub Umbral_DDebeSer2a100()
        Assert.IsNotNull(ReglaServicio.ValidarParametros(ConstantesDominio.ReglaIntentosReiterados,
            True, 1, Nothing, Nothing, Nothing, Nothing, Nothing))
        Assert.IsNull(ReglaServicio.ValidarParametros(ConstantesDominio.ReglaIntentosReiterados,
            True, 5, 10, Nothing, Nothing, Nothing, Nothing))
        Assert.IsNotNull(ReglaServicio.ValidarParametros(ConstantesDominio.ReglaIntentosReiterados,
            True, 101, 10, Nothing, Nothing, Nothing, Nothing))
    End Sub

    <TestMethod>
    Public Sub Ventana_ObligatoriaEnReglasDeVentana()
        Assert.IsNotNull(ReglaServicio.ValidarParametros(ConstantesDominio.ReglaIntentosReiterados,
            True, 5, Nothing, Nothing, Nothing, Nothing, Nothing))
        Assert.IsNotNull(ReglaServicio.ValidarParametros(ConstantesDominio.ReglaIntentosReiterados,
            True, 5, 0, Nothing, Nothing, Nothing, Nothing))
        Assert.IsNotNull(ReglaServicio.ValidarParametros(ConstantesDominio.ReglaIntentosReiterados,
            True, 5, 241, Nothing, Nothing, Nothing, Nothing))
    End Sub

    <TestMethod>
    Public Sub Horario_RequiereSensibilidadHorarioYDias()
        Assert.IsNotNull(ReglaServicio.ValidarParametros(ConstantesDominio.ReglaFueraHorario,
            True, Nothing, Nothing, 0, Nothing, Nothing, "1,2,3,4,5"))
        Assert.IsNotNull(ReglaServicio.ValidarParametros(ConstantesDominio.ReglaFueraHorario,
            True, Nothing, Nothing, 3, Nothing, Nothing, "1,2,3,4,5"))
        Assert.IsNull(ReglaServicio.ValidarParametros(ConstantesDominio.ReglaFueraHorario,
            True, Nothing, Nothing, 3, TimeSpan.FromHours(8), TimeSpan.FromHours(18), "1,2,3,4,5"))
    End Sub

    <TestMethod>
    Public Sub DiasLaborables_ReglasDeFormato()
        Assert.IsNotNull(ReglaServicio.ValidarDiasLaborables(""))
        Assert.IsNotNull(ReglaServicio.ValidarDiasLaborables("0,1"))
        Assert.IsNotNull(ReglaServicio.ValidarDiasLaborables("8"))
        Assert.IsNotNull(ReglaServicio.ValidarDiasLaborables("5,4,3"), "Deben ir en orden creciente.")
        Assert.IsNotNull(ReglaServicio.ValidarDiasLaborables("1,1"), "Sin repetidos.")
        Assert.IsNotNull(ReglaServicio.ValidarDiasLaborables("lunes"))
        Assert.IsNull(ReglaServicio.ValidarDiasLaborables("1,2,3,4,5"))
    End Sub

    <TestMethod>
    Public Sub Parametros_RangosPorClave()
        Assert.IsNotNull(ReglaServicio.ValidarValorParametro("MaxEventosAnalisis", "10"))
        Assert.IsNull(ReglaServicio.ValidarValorParametro("MaxEventosAnalisis", "50000"))
        Assert.IsNotNull(ReglaServicio.ValidarValorParametro("IntentosMaximosLogin", "2"))
        Assert.IsNull(ReglaServicio.ValidarValorParametro("IntentosMaximosLogin", "5"))
        Assert.IsNotNull(ReglaServicio.ValidarValorParametro("PesoBaseAlerta", "abc"), "Debe ser entero.")
        Assert.IsNotNull(ReglaServicio.ValidarValorParametro("Desconocida", "1"), "Clave no reconocida.")
    End Sub
End Class
