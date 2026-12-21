Imports lab_1.BLL.Motor
Imports lab_1.BLL.Seguridad
Imports lab_1.BLL.Utilidades
Imports lab_1.Entidades

Namespace BLL.Servicios
    ''' <summary>
    ''' Fachada del motor de detección: aplica la matriz de permisos (solo Admin/Analista
    ''' pueden ejecutar análisis), valida el rango y delega en MotorDeteccion
    ''' (transacción única + idempotencia por huella).
    ''' </summary>
    Public Class AnalisisServicio
        Private ReadOnly _motor As MotorDeteccion

        Public Sub New()
            Me.New(New MotorDeteccion())
        End Sub

        Public Sub New(motor As MotorDeteccion)
            _motor = motor
        End Sub

        ''' <summary>Ejecuta el análisis sobre el rango indicado (fechas en UTC).</summary>
        Public Function Ejecutar(desdeUtc As DateTime, hastaUtc As DateTime,
                                 usuarioActual As Usuario, ip As String) As ResultadoAnalisis
            Try
                Autorizador.Exigir(usuarioActual, Permiso.EjecutarAnalisis)

                Dim errorRango = Validaciones.ValidarRangoFechas(desdeUtc, hastaUtc)
                If errorRango IsNot Nothing Then
                    Throw New ExcepcionServicio(errorRango)
                End If
                ' Tope defensivo de rango (90 días por ejecución) para no saturar la BD.
                If hastaUtc - desdeUtc > TimeSpan.FromDays(90) Then
                    Throw New ExcepcionServicio("El rango máximo de análisis es de 90 días.")
                End If

                Return _motor.Ejecutar(desdeUtc, hastaUtc, usuarioActual, ip)
            Catch denegado As ExcepcionAccesoDenegado
                RegistroAuditoria.Denegado(usuarioActual?.NombreUsuario, ip,
                                           denegado.RecursoDenegado, denegado.Message)
                Throw
            Catch ex As ExcepcionServicio
                Throw
            Catch ex As Exception
                Dim codigo = RegistroErrores.Registrar(ex, "AnalisisServicio.Ejecutar", Nothing, usuarioActual?.NombreUsuario)
                Dim e As New ExcepcionServicio("Ocurrió un error al ejecutar el análisis. Código: " & codigo, ex)
                e.CodigoCorrelacion = codigo
                Throw e
            End Try
        End Function
    End Class
End Namespace
