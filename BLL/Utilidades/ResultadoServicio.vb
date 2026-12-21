Namespace BLL.Utilidades
    ''' <summary>
    ''' Excepción controlada de la capa de negocio. Lleva un código de correlación
    ''' ("ERR-xxxxxx") que es LO ÚNICO que se muestra al usuario final; el mensaje
    ''' técnico completo se registra internamente (ErroresSistema).
    ''' </summary>
    Public Class ExcepcionServicio
        Inherits Exception

        ''' <summary>Código visible para el usuario, p.ej. ERR-A1B2C3. Si es Nothing se genera al registrar.</summary>
        Public Property CodigoCorrelacion As String

        ''' <summary>Resultado controlado para la UI (ya sin datos técnicos).</summary>
        Public Property MensajeUsuario As String

        Public Sub New(mensajeUsuario As String)
            MyBase.New(mensajeUsuario)
            Me.MensajeUsuario = mensajeUsuario
        End Sub

        Public Sub New(mensajeUsuario As String, inner As Exception)
            MyBase.New(mensajeUsuario, inner)
            Me.MensajeUsuario = mensajeUsuario
        End Sub
    End Class

    ''' <summary>Denegación de acceso (rol/propiedad insuficiente). La presentación responde 403 + auditoría.</summary>
    Public Class ExcepcionAccesoDenegado
        Inherits Exception

        Public Property RecursoDenegado As String

        Public Sub New(recurso As String, Optional detalle As String = Nothing)
            MyBase.New(If(detalle, "Acceso denegado al recurso " & recurso & "."))
            Me.RecursoDenegado = recurso
        End Sub
    End Class

    ''' <summary>
    ''' Resultado genérico de un servicio: éxito/error con mensaje de usuario y código.
    ''' Los servicios devuelven esto en lugar de lanzar excepciones esperadas (validaciones),
    ''' y solo usan ExcepcionServicio para fallos técnicos inesperados.
    ''' </summary>
    Public Class ResultadoServicio
        Public Property Exitoso As Boolean
        Public Property Mensaje As String
        Public Property CodigoError As String

        Public Shared Function Ok(Optional mensaje As String = Nothing) As ResultadoServicio
            Return New ResultadoServicio() With {.Exitoso = True, .Mensaje = mensaje}
        End Function

        Public Shared Function Fallo(mensaje As String) As ResultadoServicio
            Return New ResultadoServicio() With {.Exitoso = False, .Mensaje = mensaje}
        End Function
    End Class

    ''' <summary>Resultado con dato genérico asociado (listados, entidades creadas…).</summary>
    Public Class ResultadoServicio(Of T)
        Inherits ResultadoServicio

        Public Property Dato As T

        Public Shared Overloads Function Ok(dato As T, Optional mensaje As String = Nothing) As ResultadoServicio(Of T)
            Return New ResultadoServicio(Of T) With {.Exitoso = True, .Mensaje = mensaje, .Dato = dato}
        End Function

        Public Shared Shadows Function Fallo(mensaje As String) As ResultadoServicio(Of T)
            Return New ResultadoServicio(Of T) With {.Exitoso = False, .Mensaje = mensaje}
        End Function
    End Class
End Namespace
