Imports lab_1.BLL.Utilidades
Imports Microsoft.VisualStudio.TestTools.UnitTesting

''' <summary>Pruebas de validaciones defensivas compartidas (IP, fechas, CSV, textos).</summary>
<TestClass>
Public Class ValidacionesTests

    <TestMethod>
    Public Sub Ipv4_Validas()
        Assert.IsTrue(Validaciones.EsIpv4Valida("0.0.0.0"))
        Assert.IsTrue(Validaciones.EsIpv4Valida("192.168.1.1"))
        Assert.IsTrue(Validaciones.EsIpv4Valida("255.255.255.255"))
        Assert.IsTrue(Validaciones.EsIpv4Valida("198.51.100.10"))
    End Sub

    <TestMethod>
    Public Sub Ipv4_Invalidas()
        Assert.IsFalse(Validaciones.EsIpv4Valida(""))
        Assert.IsFalse(Validaciones.EsIpv4Valida(Nothing))
        Assert.IsFalse(Validaciones.EsIpv4Valida("256.1.1.1"))
        Assert.IsFalse(Validaciones.EsIpv4Valida("1.2.3"))
        Assert.IsFalse(Validaciones.EsIpv4Valida("010.1.1.1"), "Ceros a la izquierda = ambiguo.")
        Assert.IsFalse(Validaciones.EsIpv4Valida("192.168.1.1.1"))
        Assert.IsFalse(Validaciones.EsIpv4Valida("192.168.1."))
        Assert.IsFalse(Validaciones.EsIpv4Valida("no-es-ip"))
        Assert.IsFalse(Validaciones.EsIpv4Valida("::1"), "IPv6 no es IPv4.")
    End Sub

    <TestMethod>
    Public Sub SanitizarCsv_NeutralizaFormulaInjection()
        Assert.AreEqual("'=1+1", Validaciones.SanitizarCsv("=1+1"))
        Assert.AreEqual("'+cmd|' /C calc'!A0", Validaciones.SanitizarCsv("+cmd|' /C calc'!A0"))
        Assert.AreEqual("'@SUM(A1)", Validaciones.SanitizarCsv("@SUM(A1)"))
        Assert.AreEqual("'-2", Validaciones.SanitizarCsv("-2"))
    End Sub

    <TestMethod>
    Public Sub SanitizarCsv_EscapaComillas()
        Assert.AreEqual("hola """"mundo""""", Validaciones.SanitizarCsv("hola ""mundo"""))
        Assert.AreEqual("", Validaciones.SanitizarCsv(Nothing))
    End Sub

    <TestMethod>
    Public Sub RangoFechas_Invertido_Rechazado()
        Dim ahora = DateTime.UtcNow
        Assert.IsNotNull(Validaciones.ValidarRangoFechas(ahora, ahora.AddDays(-1)))
        Assert.IsNull(Validaciones.ValidarRangoFechas(ahora.AddDays(-1), ahora))
        Assert.IsNull(Validaciones.ValidarRangoFechas(Nothing, Nothing))
    End Sub

    <TestMethod>
    Public Sub FechaEvento_FuturaYVieja_Rechazadas()
        Dim ahora = New DateTime(2026, 10, 21, 12, 0, 0, DateTimeKind.Utc)
        Assert.IsNotNull(Validaciones.ValidarFechaEvento(ahora.AddHours(2), ahora, 5, 730))
        Assert.IsNotNull(Validaciones.ValidarFechaEvento(ahora.AddDays(-800), ahora, 5, 730))
        Assert.IsNull(Validaciones.ValidarFechaEvento(ahora.AddMinutes(-1), ahora, 5, 730))
    End Sub

    <TestMethod>
    Public Sub UsuarioEventos_ReglasDeFormato()
        Assert.IsNotNull(Validaciones.ValidarUsuarioEventos(""))
        Assert.IsNotNull(Validaciones.ValidarUsuarioEventos("ab"), "Mínimo 3 caracteres.")
        Assert.IsNotNull(Validaciones.ValidarUsuarioEventos("usuario con espacio"))
        Assert.IsNotNull(Validaciones.ValidarUsuarioEventos("usuario;DROP TABLE"))
        Assert.IsNull(Validaciones.ValidarUsuarioEventos("demo_user01"))
    End Sub

    <TestMethod>
    Public Sub Descripcion_Longitudes()
        Assert.IsNotNull(Validaciones.ValidarDescripcion("abc"), "Mínimo 5 caracteres.")
        Assert.IsNotNull(Validaciones.ValidarDescripcion(New String("x"c, 501)))
        Assert.IsNull(Validaciones.ValidarDescripcion("evento simulado para pruebas"))
    End Sub
End Class
