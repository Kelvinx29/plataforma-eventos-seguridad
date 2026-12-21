Imports lab_1.Entidades

Namespace BLL.Motor
    ''' <summary>
    ''' Máquina de estados de incidentes, validada AQUÍ y también por el trigger
    ''' Trg_Incidentes_ValidarTransicion en la base de datos (defensa en profundidad).
    '''
    '''   Abierto       → En análisis | Falso positivo
    '''   En análisis   → Contenido | Resuelto | Falso positivo
    '''   Contenido     → Resuelto | En análisis
    '''   Resuelto      → Abierto  (reapertura SOLO Administrador con justificación)
    '''   Falso positivo→ Abierto  (reapertura SOLO Administrador con justificación)
    ''' Resuelto y Falso positivo son ESTADOS FINALES para usuarios no administradores.
    ''' </summary>
    Public NotInheritable Class MaquinaEstadosIncidente
        Private Sub New()
        End Sub

        ''' <summary>Transiciones válidas desde un estado (texto legible para la UI).</summary>
        Public Shared Function TransicionesPermitidas(estadoActual As String) As String()
            Select Case estadoActual
                Case ConstantesDominio.IncAbierto
                    Return New String() {ConstantesDominio.IncEnAnalisis, ConstantesDominio.IncFalsoPositivo}
                Case ConstantesDominio.IncEnAnalisis
                    Return New String() {ConstantesDominio.IncContenido, ConstantesDominio.IncResuelto,
                                         ConstantesDominio.IncFalsoPositivo}
                Case ConstantesDominio.IncContenido
                    Return New String() {ConstantesDominio.IncResuelto, ConstantesDominio.IncEnAnalisis}
                Case ConstantesDominio.IncResuelto, ConstantesDominio.IncFalsoPositivo
                    Return New String() {ConstantesDominio.IncAbierto}   ' reapertura (solo Admin)
                Case Else
                    Return New String() {}
            End Select
        End Function

        ''' <summary>Indica si la transición está permitida para el rol dado (reapertura solo Admin).</summary>
        Public Shared Function ValidarTransicion(estadoActual As String, estadoDestino As String,
                                                 esAdministrador As Boolean) As String
            If estadoActual = estadoDestino Then
                Return "El incidente ya está en el estado '" & estadoDestino & "'."
            End If
            If Not TransicionesPermitidas(estadoActual).Contains(estadoDestino) Then
                Return "Transición no permitida: de '" & estadoActual & "' a '" & estadoDestino & "'."
            End If
            ' Reapertura desde estado final: exclusiva del Administrador.
            If (estadoActual = ConstantesDominio.IncResuelto OrElse
                estadoActual = ConstantesDominio.IncFalsoPositivo) AndAlso Not esAdministrador Then
                Return "Solo un Administrador puede reabrir un incidente cerrado."
            End If
            Return Nothing
        End Function

        ''' <summary>True si el estado es final (cierre definitivo para un rol no administrador).</summary>
        Public Shared Function EsEstadoFinal(estado As String) As Boolean
            Return estado = ConstantesDominio.IncResuelto OrElse
                   estado = ConstantesDominio.IncFalsoPositivo
        End Function

        ''' <summary>True si el estado cuenta como pendiente para tarjetas y reglas.</summary>
        Public Shared Function EsPendiente(estado As String) As Boolean
            Return estado = ConstantesDominio.IncAbierto OrElse
                   estado = ConstantesDominio.IncEnAnalisis OrElse
                   estado = ConstantesDominio.IncContenido
        End Function
    End Class
End Namespace
