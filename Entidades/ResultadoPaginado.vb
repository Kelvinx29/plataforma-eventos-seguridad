Namespace Entidades
    ''' <summary>Página de resultados con paginación en servidor (OFFSET/FETCH en el DAL).</summary>
    Public Class ResultadoPaginado(Of T)
        Public Property Elementos As List(Of T)
        Public Property TotalRegistros As Integer
        Public Property Pagina As Integer
        Public Property TamanoPagina As Integer

        Public ReadOnly Property TotalPaginas As Integer
            Get
                If TamanoPagina <= 0 Then Return 1
                Return Math.Max(1, CInt(Math.Ceiling(TotalRegistros / CDbl(TamanoPagina))))
            End Get
        End Property

        Public ReadOnly Property HayResultados As Boolean
            Get
                Return Elementos IsNot Nothing AndAlso Elementos.Count > 0
            End Get
        End Property

        Public Sub New()
            Elementos = New List(Of T)()
        End Sub

        Public Sub New(elementos As List(Of T), totalRegistros As Integer, pagina As Integer, tamanoPagina As Integer)
            Me.Elementos = If(elementos, New List(Of T)())
            Me.TotalRegistros = totalRegistros
            Me.Pagina = pagina
            Me.TamanoPagina = tamanoPagina
        End Sub
    End Class
End Namespace
