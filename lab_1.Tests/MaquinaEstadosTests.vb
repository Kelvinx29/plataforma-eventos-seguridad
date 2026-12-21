Imports System.Linq
Imports lab_1.BLL.Motor
Imports lab_1.Entidades
Imports Microsoft.VisualStudio.TestTools.UnitTesting

''' <summary>Pruebas de la máquina de estados de incidentes (incluye reapertura solo Admin).</summary>
<TestClass>
Public Class MaquinaEstadosTests

    <TestMethod>
    Public Sub Transiciones_Abierto_Permitidas()
        Dim t = MaquinaEstadosIncidente.TransicionesPermitidas(ConstantesDominio.IncAbierto)
        CollectionAssert.Contains(t, ConstantesDominio.IncEnAnalisis)
        CollectionAssert.Contains(t, ConstantesDominio.IncFalsoPositivo)
        Assert.IsFalse(t.Contains(ConstantesDominio.IncResuelto), "Abierto → Resuelto no está permitido.")
    End Sub

    <TestMethod>
    Public Sub Transiciones_EnAnalisis_Permitidas()
        Dim t = MaquinaEstadosIncidente.TransicionesPermitidas(ConstantesDominio.IncEnAnalisis)
        CollectionAssert.Contains(t, ConstantesDominio.IncContenido)
        CollectionAssert.Contains(t, ConstantesDominio.IncResuelto)
        CollectionAssert.Contains(t, ConstantesDominio.IncFalsoPositivo)
    End Sub

    <TestMethod>
    Public Sub Transiciones_Contenido_VuelveAAnalisisOIResuelve()
        Dim t = MaquinaEstadosIncidente.TransicionesPermitidas(ConstantesDominio.IncContenido)
        CollectionAssert.Contains(t, ConstantesDominio.IncResuelto)
        CollectionAssert.Contains(t, ConstantesDominio.IncEnAnalisis)
    End Sub

    <TestMethod>
    Public Sub Reapertura_SoloAdministrador()
        Assert.IsNull(MaquinaEstadosIncidente.ValidarTransicion(
            ConstantesDominio.IncResuelto, ConstantesDominio.IncAbierto, True),
            "El Admin sí puede reabrir.")
        Assert.IsNotNull(MaquinaEstadosIncidente.ValidarTransicion(
            ConstantesDominio.IncResuelto, ConstantesDominio.IncAbierto, False),
            "Un no-Admin NO puede reabrir.")
        Assert.IsNotNull(MaquinaEstadosIncidente.ValidarTransicion(
            ConstantesDominio.IncFalsoPositivo, ConstantesDominio.IncAbierto, False))
    End Sub

    <TestMethod>
    Public Sub TransicionesIlegales_Rechazadas()
        Assert.IsNotNull(MaquinaEstadosIncidente.ValidarTransicion(
            ConstantesDominio.IncAbierto, ConstantesDominio.IncResuelto, True))
        Assert.IsNotNull(MaquinaEstadosIncidente.ValidarTransicion(
            ConstantesDominio.IncResuelto, ConstantesDominio.IncEnAnalisis, True),
            "Un estado final no transiciona a En análisis.")
        Assert.IsNotNull(MaquinaEstadosIncidente.ValidarTransicion(
            ConstantesDominio.IncAbierto, ConstantesDominio.IncAbierto, True),
            "Mismo estado = rechazado.")
    End Sub

    <TestMethod>
    Public Sub EstadosFinales_Y_Pendientes()
        Assert.IsTrue(MaquinaEstadosIncidente.EsEstadoFinal(ConstantesDominio.IncResuelto))
        Assert.IsTrue(MaquinaEstadosIncidente.EsEstadoFinal(ConstantesDominio.IncFalsoPositivo))
        Assert.IsFalse(MaquinaEstadosIncidente.EsEstadoFinal(ConstantesDominio.IncAbierto))
        Assert.IsTrue(MaquinaEstadosIncidente.EsPendiente(ConstantesDominio.IncEnAnalisis))
        Assert.IsFalse(MaquinaEstadosIncidente.EsPendiente(ConstantesDominio.IncResuelto))
    End Sub
End Class
