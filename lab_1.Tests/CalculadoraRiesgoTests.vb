Imports System.Linq
Imports lab_1.BLL.Motor
Imports lab_1.Entidades
Imports Microsoft.VisualStudio.TestTools.UnitTesting

''' <summary>Pruebas del puntaje de riesgo 0-100 y de la conversión puntaje → nivel.</summary>
<TestClass>
Public Class CalculadoraRiesgoTests

    <TestMethod>
    Public Sub NivelDesdePuntaje_CortesDeDominio()
        Dim pesos As New PesosRiesgo()
        Assert.AreEqual(ConstantesDominio.NivelBajo, CalculadoraRiesgo.NivelDesdePuntaje(0, pesos))
        Assert.AreEqual(ConstantesDominio.NivelBajo, CalculadoraRiesgo.NivelDesdePuntaje(24, pesos))
        Assert.AreEqual(ConstantesDominio.NivelMedio, CalculadoraRiesgo.NivelDesdePuntaje(25, pesos))
        Assert.AreEqual(ConstantesDominio.NivelMedio, CalculadoraRiesgo.NivelDesdePuntaje(49, pesos))
        Assert.AreEqual(ConstantesDominio.NivelAlto, CalculadoraRiesgo.NivelDesdePuntaje(50, pesos))
        Assert.AreEqual(ConstantesDominio.NivelAlto, CalculadoraRiesgo.NivelDesdePuntaje(74, pesos))
        Assert.AreEqual(ConstantesDominio.NivelCritico, CalculadoraRiesgo.NivelDesdePuntaje(75, pesos))
        Assert.AreEqual(ConstantesDominio.NivelCritico, CalculadoraRiesgo.NivelDesdePuntaje(100, pesos))
    End Sub

    <TestMethod>
    Public Sub Calcular_CasoMinimo_PuntajeBajo()
        Dim ctx As New ContextoRiesgo() With {.ContadorEventos = 1, .UmbralRegla = 5}
        ctx.GravedadesBase.Add(1)
        Dim r = CalculadoraRiesgo.Calcular(ctx, New PesosRiesgo())
        Assert.IsTrue(r.Puntaje >= 0 AndAlso r.Puntaje <= 100)
        Assert.AreEqual(ConstantesDominio.NivelBajo, r.Nivel)
        Assert.IsTrue(r.Desglose.ContainsKey("Gravedad"))
        Assert.AreEqual(r.Puntaje, r.Desglose.Values.Sum())
    End Sub

    <TestMethod>
    Public Sub Calcular_CasoMaximo_SaturaEn100Critico()
        Dim ctx As New ContextoRiesgo() With {
            .ContadorEventos = 50, .UmbralRegla = 5,
            .IncidentesPrevios = 10, .IncidentesAbiertos = 5}
        ctx.GravedadesBase.Add(5)
        ctx.SensibilidadesRecurso.Add(5)
        Dim r = CalculadoraRiesgo.Calcular(ctx, New PesosRiesgo())
        Assert.AreEqual(100, r.Puntaje)
        Assert.AreEqual(ConstantesDominio.NivelCritico, r.Nivel)
    End Sub

    <TestMethod>
    Public Sub Calcular_FrecuenciaSaturaEnDobleDelUmbral()
        ' 5 eventos con umbral 5 = 50% del peso de frecuencia (10 pts).
        Dim ctx5 As New ContextoRiesgo() With {.ContadorEventos = 5, .UmbralRegla = 5}
        Dim r5 = CalculadoraRiesgo.Calcular(ctx5, New PesosRiesgo())
        ' 10+ eventos (≥2×umbral) = 100% del peso de frecuencia (20 pts).
        Dim ctx10 As New ContextoRiesgo() With {.ContadorEventos = 10, .UmbralRegla = 5}
        Dim r10 = CalculadoraRiesgo.Calcular(ctx10, New PesosRiesgo())
        Assert.IsTrue(r10.Desglose("Frecuencia") > r5.Desglose("Frecuencia"))
        Assert.AreEqual(20, r10.Desglose("Frecuencia"), "La frecuencia satura en el doble del umbral.")
    End Sub

    <TestMethod>
    Public Sub DesgloseJson_EsJsonCompactoConTotal()
        Dim r As New ResultadoRiesgo() With {.Puntaje = 42}
        r.Desglose("Gravedad") = 25
        r.Desglose("Frecuencia") = 17
        Dim json = r.DesgloseJson()
        Assert.IsTrue(json.StartsWith("{") AndAlso json.EndsWith("}"))
        Assert.IsTrue(json.Contains("""Gravedad"":25"))
        Assert.IsTrue(json.Contains("""Total"":42"))
    End Sub
End Class
