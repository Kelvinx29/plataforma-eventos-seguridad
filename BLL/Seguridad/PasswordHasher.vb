Imports System.Security.Cryptography
Imports System.Text

Namespace BLL.Seguridad
    ''' <summary>
    ''' Hash de contraseñas con PBKDF2-HMAC-SHA256 (RFC 2898) implementado a mano:
    '''   - .NET Framework 4.8 solo ofrece Rfc2898DeriveBytes con HMAC-SHA1, por eso se
    '''     deriva con HMACSHA256 directamente (misma fórmula PBKDF2 del RFC).
    '''   - 120.000 iteraciones (por encima de las 100k exigidas).
    '''   - Salt de 16 bytes aleatorio por usuario (RNG criptográfico).
    '''   - Hash de 32 bytes. Formato almacenado:
    '''       PBKDF2$SHA256$&lt;iteraciones&gt;$&lt;saltBase64&gt;$&lt;hashBase64&gt;
    '''   - Verificación en TIEMPO CONSTANTE (bucle XOR; sin early-exit por byte).
    '''   - Nunca texto plano, MD5 ni SHA simple.
    ''' </summary>
    Public NotInheritable Class PasswordHasher
        ''' <summary>Número de iteraciones por defecto (política actual: 120.000).</summary>
        Public Const IteracionesPorDefecto As Integer = 120000
        Public Const LongitudSalt As Integer = 16
        Public Const LongitudHash As Integer = 32
        Public Const PrefijoFormato As String = "PBKDF2$SHA256$"

        Private Sub New()
        End Sub

        ''' <summary>Genera el hash completo listo para almacenar en dbo.Usuarios.HashPassword.</summary>
        Public Shared Function Hash(password As String) As String
            If password Is Nothing Then Throw New ArgumentNullException(NameOf(password))
            Dim salt(LongitudSalt - 1) As Byte
            Using rng As New RNGCryptoServiceProvider()
                rng.GetBytes(salt)
            End Using
            Return Formato(IteracionesPorDefecto, salt, Derivar(password, salt, IteracionesPorDefecto))
        End Function

        ''' <summary>
        ''' Verifica la contraseña contra el hash almacenado en tiempo constante.
        ''' Devuelve False ante cualquier formato inválido (nunca lanza al usuario final).
        ''' </summary>
        Public Shared Function Verificar(password As String, hashAlmacenado As String) As Boolean
            If String.IsNullOrEmpty(password) OrElse String.IsNullOrEmpty(hashAlmacenado) Then Return False
            Dim partes As String() = hashAlmacenado.Split("$"c)
            ' PBKDF2 $ SHA256 $ iteraciones $ salt $ hash  →  5 partes
            If partes.Length <> 5 Then Return False
            If Not partes(0).Equals("PBKDF2", StringComparison.Ordinal) Then Return False
            If Not partes(1).Equals("SHA256", StringComparison.Ordinal) Then Return False

            Dim iteraciones As Integer
            If Not Integer.TryParse(partes(2), iteraciones) Then Return False
            If iteraciones < 10000 OrElse iteraciones > 1000000 Then Return False   ' tope anti-DoS

            Dim salt As Byte()
            Dim esperado As Byte()
            Try
                salt = Convert.FromBase64String(partes(3))
                esperado = Convert.FromBase64String(partes(4))
            Catch
                Return False
            End Try
            If salt.Length < 8 OrElse esperado.Length < 16 Then Return False

            Dim obtenido As Byte() = Derivar(password, salt, iteraciones)
            Return CompararTiempoConstante(obtenido, esperado)
        End Function

        ''' <summary>Comparación en tiempo constante (sin salida anticipada según el byte).</summary>
        Public Shared Function CompararTiempoConstante(a As Byte(), b As Byte()) As Boolean
            If a Is Nothing OrElse b Is Nothing Then Return False
            ' Sin early-exit: se recorre hasta la longitud máxima siempre y se acumula
            ' la diferencia de longitudes en el mismo acumulador XOR.
            Dim diferencia As Integer = a.Length Xor b.Length
            Dim limite As Integer = Math.Max(a.Length, b.Length)
            For i = 0 To limite - 1
                Dim ba As Byte = If(i < a.Length, a(i), CByte(0))
                Dim bb As Byte = If(i < b.Length, b(i), CByte(0))
                diferencia = diferencia Or (ba Xor bb)
            Next
            Return diferencia = 0
        End Function

        ''' <summary>Derivación PBKDF2 con PRF = HMAC-SHA256 (RFC 2898 §5.2).</summary>
        Friend Shared Function Derivar(password As String, salt As Byte(), iteraciones As Integer) As Byte()
            Using hmac As New HMACSHA256(Encoding.UTF8.GetBytes(password))
                Dim bloque(3) As Byte          ' contador de bloque big-endian (1-based)
                Dim salida(LongitudHash - 1) As Byte
                Dim desplazamiento As Integer = 0
                Dim contador As UInteger = 1UI
                While desplazamiento < LongitudHash
                    bloque(0) = CByte((contador >> 24) And &HFFUI)
                    bloque(1) = CByte((contador >> 16) And &HFFUI)
                    bloque(2) = CByte((contador >> 8) And &HFFUI)
                    bloque(3) = CByte(contador And &HFFUI)

                    Dim entrada(salt.Length + 3) As Byte
                    Buffer.BlockCopy(salt, 0, entrada, 0, salt.Length)
                    Buffer.BlockCopy(bloque, 0, entrada, salt.Length, 4)

                    Dim u As Byte() = hmac.ComputeHash(entrada)
                    Dim t As Byte() = CType(u.Clone(), Byte())
                    For i = 1 To iteraciones - 1
                        u = hmac.ComputeHash(u)
                        For j = 0 To u.Length - 1
                            t(j) = CByte(t(j) Xor u(j))
                        Next
                    Next

                    Dim copiar As Integer = Math.Min(LongitudHash - desplazamiento, t.Length)
                    Buffer.BlockCopy(t, 0, salida, desplazamiento, copiar)
                    desplazamiento += copiar
                    contador += 1UI
                End While
                Return salida
            End Using
        End Function

        Private Shared Function Formato(iteraciones As Integer, salt As Byte(), hash As Byte()) As String
            Return PrefijoFormato & iteraciones.ToString(Globalization.CultureInfo.InvariantCulture) &
                   "$" & Convert.ToBase64String(salt) &
                   "$" & Convert.ToBase64String(hash)
        End Function
    End Class
End Namespace
