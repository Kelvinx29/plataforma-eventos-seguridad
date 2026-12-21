Namespace Entidades
    ''' <summary>Recurso o servicio del inventario (dbo.CatalogoRecursos).</summary>
    Public Class Recurso
        Public Property RecursoId As Integer
        Public Property Codigo As String
        Public Property Nombre As String
        ''' <summary>Sensibilidad 1 (pública) - 5 (datos críticos); alimenta el factor "Sensibilidad".</summary>
        Public Property Sensibilidad As Integer
        Public Property Descripcion As String
    End Class
End Namespace
