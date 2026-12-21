Imports System.Text
Imports lab_1.BLL.Seguridad
Imports Microsoft.VisualStudio.TestTools.UnitTesting

''' <summary>
''' Pruebas del hash de contraseñas contra los vectores oficiales PBKDF2-HMAC-SHA256
''' (RFC 2898 / NIST) y propiedades de formato/seguridad.
''' </summary>
<TestClass>
Public Class PasswordHasherTests

    ''' <summary>Vector 1: P="password", S="salt", c=1, dkLen=32 (hash oficial SHA-256).</summary>
    Private Shared ReadOnly Vector1HashHex As String =
        "120fb6cffcf8b32c43e7225256c4f837a86548c92ccc35480805987cb70be17b"

    ''' <summary>Vector 2: mismo P/S con c=2.</summary>
    Private Shared ReadOnly Vector2HashHex As String =
        "ae4d0c95af6b46d32d0adff928f06dd02a303f8ef3c251dfd6e2d85a95474c43"

    Private Shared Function HashString(iteraciones As Integer, saltTexto As String, hashHex As String) As String
        Dim salt As Byte() = Encoding.UTF8.GetBytes(saltTexto)
        Return "PBKDF2$SHA256$" & iteraciones & "$" &
               Convert.ToBase64String(salt) & "$" & Convert.ToBase64String(HexABytes(hashHex))
    End Function

    Private Shared Function HexABytes(hex As String) As Byte()
        Dim hash As Byte() = New Byte(hex.Length \ 2 - 1) {}
        For i = 0 To hash.Length - 1
            hash(i) = Convert.ToByte(hex.Substring(i * 2, 2), 16)
        Next
        Return hash
    End Function

    <TestMethod>
    Public Sub Derivar_CoincideConVectorOficialPBKDF2SHA256_C1()
        Dim salt As Byte() = Encoding.UTF8.GetBytes("salt")
        Dim obtenido As Byte() = PasswordHasher.Derivar("password", salt, 1)
        Dim esperado As Byte() = HexABytes(Vector1HashHex)
        Assert.IsTrue(PasswordHasher.CompararTiempoConstante(esperado, obtenido),
                      "El derivado con c=1 debe coincidir con el vector oficial.")
    End Sub

    <TestMethod>
    Public Sub Derivar_CoincideConVectorOficialPBKDF2SHA256_C2()
        Dim salt As Byte() = Encoding.UTF8.GetBytes("salt")
        Dim obtenido As Byte() = PasswordHasher.Derivar("password", salt, 2)
        Dim esperado As Byte() = HexABytes(Vector2HashHex)
        Assert.IsTrue(PasswordHasher.CompararTiempoConstante(esperado, obtenido),
                      "El derivado con c=2 debe coincidir con el vector oficial.")
    End Sub

    <TestMethod>
    Public Sub Verificar_PasswordIncorrecta_Falla()
        Dim almacenado As String = HashString(1, "salt", Vector1HashHex)
        Assert.IsFalse(PasswordHasher.Verificar("Password", almacenado))
        Assert.IsFalse(PasswordHasher.Verificar("", almacenado))
        Assert.IsFalse(PasswordHasher.Verificar(Nothing, almacenado))
    End Sub

    <TestMethod>
    Public Sub Hash_GeneraFormatoCompleto_Y_SaltUnico()
        Dim h1 As String = PasswordHasher.Hash("Admin@Seg2026!")
        Dim h2 As String = PasswordHasher.Hash("Admin@Seg2026!")

        Assert.IsTrue(h1.StartsWith(PasswordHasher.PrefijoFormato), "Prefijo PBKDF2$SHA256$.")
        Assert.AreEqual(5, h1.Split("$"c).Length, "Formato: PBKDF2$SHA256$iter$salt$hash.")
        Assert.AreNotEqual(h1, h2, "Cada hash debe usar un salt aleatorio distinto.")
        Assert.IsTrue(PasswordHasher.Verificar("Admin@Seg2026!", h1))
        Assert.IsFalse(PasswordHasher.Verificar("Admin@Seg2026!", h2 & "x"))
    End Sub

    <TestMethod>
    Public Sub Verificar_FormatosInvalidos_NuncaLanza()
        Assert.IsFalse(PasswordHasher.Verificar("x", "texto plano"))
        Assert.IsFalse(PasswordHasher.Verificar("x", "MD5$abc$def"))
        Assert.IsFalse(PasswordHasher.Verificar("x", "PBKDF2$SHA1$10000$c2FsdA==$aGFzaA=="))
        Assert.IsFalse(PasswordHasher.Verificar("x", "PBKDF2$SHA256$5$c2FsdA==$aGFzaA=="))
        Assert.IsFalse(PasswordHasher.Verificar("x", "PBKDF2$SHA256$9999999$c2FsdA==$aGFzaA=="))
        Assert.IsFalse(PasswordHasher.Verificar("x", ""))
        Assert.IsFalse(PasswordHasher.Verificar("x", Nothing))
    End Sub

    <TestMethod>
    Public Sub CompararTiempoConstante_DetectaDiferencias()
        Dim a As Byte() = {1, 2, 3, 4}
        Dim b As Byte() = {1, 2, 3, 4}
        Dim c As Byte() = {1, 2, 3, 5}
        Dim distintaLongitud As Byte() = {1, 2, 3}
        Assert.IsTrue(PasswordHasher.CompararTiempoConstante(a, b))
        Assert.IsFalse(PasswordHasher.CompararTiempoConstante(a, c))
        Assert.IsFalse(PasswordHasher.CompararTiempoConstante(a, distintaLongitud))
        Assert.IsFalse(PasswordHasher.CompararTiempoConstante(Nothing, a))
    End Sub
End Class
