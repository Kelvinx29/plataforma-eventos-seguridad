Imports System.Linq
Imports lab_1.BLL.Utilidades
Imports Microsoft.VisualStudio.TestTools.UnitTesting

''' <summary>Pruebas de la política de contraseña (10-64, 4 clases de caracteres).</summary>
<TestClass>
Public Class PoliticaPasswordTests

    <TestMethod>
    Public Sub PasswordValida_SinErrores()
        Dim errores = PoliticaPassword.Validar("Admin@Seg2026!")
        Assert.AreEqual(0, errores.Count, String.Join(" | ", errores))
    End Sub

    <TestMethod>
    Public Sub PasswordCorta_Obligatoria()
        Assert.IsTrue(PoliticaPassword.Validar("Ab1@x").Any(Function(e) e.Contains("10")))
    End Sub

    <TestMethod>
    Public Sub PasswordSinMayuscula_Obligatoria()
        Assert.IsTrue(PoliticaPassword.Validar("admin@seg2026!").Any(Function(e) e.Contains("mayúscula")))
    End Sub

    <TestMethod>
    Public Sub PasswordSinMinuscula_Obligatoria()
        Assert.IsTrue(PoliticaPassword.Validar("ADMIN@SEG2026!").Any(Function(e) e.Contains("minúscula")))
    End Sub

    <TestMethod>
    Public Sub PasswordSinNumero_Obligatoria()
        Assert.IsTrue(PoliticaPassword.Validar("Admin@Segundo!").Any(Function(e) e.Contains("número")))
    End Sub

    <TestMethod>
    Public Sub PasswordSinSimbolo_Obligatoria()
        Assert.IsTrue(PoliticaPassword.Validar("AdminSeg2026x").Any(Function(e) e.Contains("símbolo")))
    End Sub

    <TestMethod>
    Public Sub PasswordVacia_Obligatoria()
        Assert.IsTrue(PoliticaPassword.Validar("").Any(Function(e) e.Contains("obligatoria")))
    End Sub
End Class
