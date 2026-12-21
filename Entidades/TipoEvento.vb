Namespace Entidades
    ''' <summary>Tipo de evento del catálogo cerrado (dbo.CatalogoTiposEvento).</summary>
    Public Class TipoEvento
        Public Property TipoEventoId As Integer
        Public Property Codigo As String
        Public Property Nombre As String
        ''' <summary>Gravedad base 1-5; alimenta el factor de riesgo "Gravedad".</summary>
        Public Property GravedadBase As Integer
        Public Property Descripcion As String
    End Class
End Namespace
