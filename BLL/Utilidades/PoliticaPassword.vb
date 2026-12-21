Namespace BLL.Utilidades
    ''' <summary>
    ''' Política de contraseña: 10-64 caracteres, mayúscula, minúscula, número y símbolo.
    ''' Se valida SIEMPRE en el servidor (la validación de cliente es solo cosmética).
    ''' </summary>
    Public NotInheritable Class PoliticaPassword
        Public Const LongitudMinima As Integer = 10
        Public Const LongitudMaxima As Integer = 64

        Private Sub New()
        End Sub

        ''' <summary>Devuelve la lista de violaciones (vacía = contraseña válida).</summary>
        Public Shared Function Validar(password As String) As List(Of String)
            Dim errores As New List(Of String)()
            If String.IsNullOrEmpty(password) Then
                errores.Add("La contraseña es obligatoria.")
                Return errores
            End If
            If password.Length < LongitudMinima OrElse password.Length > LongitudMaxima Then
                errores.Add("La contraseña debe tener entre " & LongitudMinima & " y " & LongitudMaxima & " caracteres.")
            End If
            Dim tieneMayuscula = password.Any(AddressOf Char.IsUpper)
            Dim tieneMinuscula = password.Any(AddressOf Char.IsLower)
            Dim tieneNumero = password.Any(AddressOf Char.IsDigit)
            Dim tieneSimbolo = password.Any(Function(c) Not Char.IsLetterOrDigit(c))
            If Not tieneMayuscula Then errores.Add("Debe contener al menos una mayúscula.")
            If Not tieneMinuscula Then errores.Add("Debe contener al menos una minúscula.")
            If Not tieneNumero Then errores.Add("Debe contener al menos un número.")
            If Not tieneSimbolo Then errores.Add("Debe contener al menos un símbolo (por ejemplo @, #, !, _).")
            Return errores
        End Function
    End Class
End Namespace
