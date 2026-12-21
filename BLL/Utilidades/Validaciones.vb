Imports System.Net
Imports System.Net.Sockets
Imports System.Text.RegularExpressions

Namespace BLL.Utilidades
    ''' <summary>
    ''' Validaciones defensivas compartidas por servicios y presentación.
    ''' TODA regla se aplica también en el servidor aunque exista validación de cliente.
    ''' </summary>
    Public NotInheritable Class Validaciones
        ''' <summary>Identificador simulado de usuario: 3-50 caracteres, ^[A-Za-z0-9._-]+$</summary>
        Public Shared ReadOnly RegexUsuarioSimulado As New Regex("^[A-Za-z0-9._-]{3,50}$", RegexOptions.Compiled)

        ''' <summary>Nombre de usuario de la aplicación: mismo alfabeto, 3-50.</summary>
        Public Shared ReadOnly RegexNombreUsuario As New Regex("^[A-Za-z0-9._-]{3,50}$", RegexOptions.Compiled)

        Private Sub New()
        End Sub

        ''' <summary>
        ''' IPv4 estricta: exactamente 4 octetos 0-255, solo dígitos, sin ceros a la izquierda
        ''' (rechaza formatos ambiguos como 010.1.1.1) y longitud ≤ 15. IPAddress.TryParse
        ''' se usa como verificación final (rechaza formatos que .NET interpreta de forma
        ''' no estándar, p.ej. "1.2.3").
        ''' </summary>
        Public Shared Function EsIpv4Valida(ip As String) As Boolean
            If String.IsNullOrWhiteSpace(ip) Then Return False
            ip = ip.Trim()
            If ip.Length > 15 Then Return False
            Dim partes As String() = ip.Split("."c)
            If partes.Length <> 4 Then Return False
            For Each octeto In partes
                If octeto.Length = 0 OrElse octeto.Length > 3 Then Return False
                Dim valor As Integer
                If Not Integer.TryParse(octeto, valor) Then Return False
                If valor < 0 OrElse valor > 255 Then Return False
                ' Sin ceros a la izquierda (salvo el "0" puro): elimina lecturas octales ambiguas.
                If octeto.Length > 1 AndAlso octeto(0) = "0"c Then Return False
            Next
            Dim direccion As IPAddress = Nothing
            Return IPAddress.TryParse(ip, direccion) AndAlso
                   direccion.AddressFamily = AddressFamily.InterNetwork AndAlso
                   direccion.ToString() = ip   ' forma canónica exacta
        End Function

        ''' <summary>Fecha de evento: no futura (tolerancia en minutos) ni mayor a maxAntiguedadDias.</summary>
        Public Shared Function ValidarFechaEvento(fechaUtc As DateTime, ahoraUtc As DateTime,
                                                  toleranciaFuturaMinutos As Integer,
                                                  maxAntiguedadDias As Integer) As String
            If fechaUtc > ahoraUtc.AddMinutes(toleranciaFuturaMinutos) Then
                Return "La fecha y hora no puede ser futura (tolerancia de " &
                       toleranciaFuturaMinutos & " minutos)."
            End If
            If fechaUtc < ahoraUtc.AddDays(-maxAntiguedadDias) Then
                Return "La fecha y hora no puede ser anterior a " & maxAntiguedadDias & " días."
            End If
            Return Nothing
        End Function

        ''' <summary>Valida el identificador del actor simulado en un evento.</summary>
        Public Shared Function ValidarUsuarioEventos(usuario As String) As String
            If String.IsNullOrWhiteSpace(usuario) Then
                Return "El usuario (actor) es obligatorio."
            End If
            If Not RegexUsuarioSimulado.IsMatch(usuario) Then
                Return "El usuario debe tener 3-50 caracteres y solo letras, números, punto, guion bajo o guion."
            End If
            Return Nothing
        End Function

        ''' <summary>Descripción: 5-500 caracteres.</summary>
        Public Shared Function ValidarDescripcion(descripcion As String) As String
            If String.IsNullOrWhiteSpace(descripcion) Then Return "La descripción es obligatoria."
            Dim largo As Integer = descripcion.Trim().Length
            If largo < 5 OrElse largo > 500 Then
                Return "La descripción debe tener entre 5 y 500 caracteres (actual: " & largo & ")."
            End If
            Return Nothing
        End Function

        ''' <summary>Rango de fechas de filtro: inicio ≤ fin (si ambos existen).</summary>
        Public Shared Function ValidarRangoFechas(desdeUtc As DateTime?, hastaUtc As DateTime?) As String
            If desdeUtc.HasValue AndAlso hastaUtc.HasValue AndAlso desdeUtc.Value > hastaUtc.Value Then
                Return "La fecha de inicio no puede ser posterior a la fecha de fin."
            End If
            Return Nothing
        End Function

        ''' <summary>Texto obligatorio con longitud dada (acciones del incidente, comentarios…).</summary>
        Public Shared Function ValidarLongitudTexto(texto As String, minimo As Integer, maximo As Integer,
                                                    nombreCampo As String) As String
            If String.IsNullOrWhiteSpace(texto) Then Return nombreCampo & " es obligatorio."
            Dim largo As Integer = texto.Trim().Length
            If largo < minimo OrElse largo > maximo Then
                Return nombreCampo & " debe tener entre " & minimo & " y " & maximo &
                       " caracteres (actual: " & largo & ")."
            End If
            Return Nothing
        End Function

        ''' <summary>
        ''' Sanitiza una celda para exportación CSV (defensa contra CSV/Formula injection):
        ''' cualquier valor que empiece con = + - @ o tabulador/retorno recibe un apóstrofo inicial.
        ''' </summary>
        Public Shared Function SanitizarCsv(valor As String) As String
            If valor Is Nothing Then Return ""
            Dim v As String = valor
            If v.Length > 0 Then
                Dim c As Char = v(0)
                If c = "="c OrElse c = "+"c OrElse c = "-"c OrElse c = "@"c OrElse
                   c = ControlChars.Tab OrElse c = ChrW(9) OrElse c = ChrW(13) Then
                    v = "'" & v
                End If
            End If
            ' Escapado doble comilla para el estándar CSV.
            If v.Contains(""""c) Then v = v.Replace("""", """""")
            Return v
        End Function
    End Class
End Namespace
