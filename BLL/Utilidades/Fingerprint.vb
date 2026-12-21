Imports System.Security.Cryptography
Imports System.Text

Namespace BLL.Utilidades
    ''' <summary>
    ''' Huella anti-duplicados de alertas:
    '''   HuellaAlerta = SHA256("ReglaId|Usuario|inicioVentanaNormalizado") → 32 bytes, UNIQUE en BD.
    '''   Normalización: "yyyy-MM-ddTHH:mm" (UTC, truncado al minuto) para que la misma ventana
    '''   siempre produzca la misma huella y el reanálisis haga UPSERT en lugar de duplicar.
    ''' IMPORTANTE: el mismo formato se replica en Database\Script.sql (HASHBYTES con VARCHAR
    ''' → mismos bytes ASCII que SHA256(UTF8) cuando el contenido es ASCII).
    ''' </summary>
    Public NotInheritable Class Fingerprint
        Private Sub New()
        End Sub

        Public Shared Function Calcular(reglaId As Integer, usuario As String, inicioVentanaUtc As DateTime) As Byte()
            Dim normalizado As String = Normalizar(reglaId, usuario, inicioVentanaUtc)
            Using sha As SHA256 = SHA256.Create()
                Return sha.ComputeHash(Encoding.UTF8.GetBytes(normalizado))
            End Using
        End Function

        ''' <summary>Cadena normalizada (visible para auditoría/debug; es lo que se hashea).</summary>
        Public Shared Function Normalizar(reglaId As Integer, usuario As String, inicioVentanaUtc As DateTime) As String
            Return reglaId.ToString(Globalization.CultureInfo.InvariantCulture) & "|" & usuario & "|" &
                   inicioVentanaUtc.ToString("yyyy-MM-dd\THH:mm", Globalization.CultureInfo.InvariantCulture)
        End Function

        ''' <summary>Trunca la marca al minuto (zona UTC ya garantizada por el llamador).</summary>
        Public Shared Function TruncarAMinuto(fechaUtc As DateTime) As DateTime
            Return New DateTime(fechaUtc.Year, fechaUtc.Month, fechaUtc.Day,
                                 fechaUtc.Hour, fechaUtc.Minute, 0, fechaUtc.Kind)
        End Function
    End Class
End Namespace
