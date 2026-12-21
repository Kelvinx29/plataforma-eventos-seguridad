Imports lab_1.DAL.Repositorios
Imports lab_1.Entidades

Namespace DAL
    ''' <summary>
    ''' Cache en memoria de los IDs de catálogo por código. Los catálogos son estáticos
    ''' en runtime; la cache evita un viaje a BD por cada evento de la carga masiva.
    ''' </summary>
    Public NotInheritable Class CatalogoTiposCache
        Private Shared _tipos As Dictionary(Of String, Integer)
        Private Shared _recursos As Dictionary(Of String, Integer)
        Private Shared _bloqueo As New Object()

        Private Sub New()
        End Sub

        ''' <summary>Devuelve el TipoEventoId para el código indicado (lanza si no existe).</summary>
        Public Shared Function ObtenerIdPorCodigo(codigoTipo As String) As Integer
            InicializarTipos()
            Dim id As Integer
            If _tipos.TryGetValue(codigoTipo, id) Then Return id
            Throw New InvalidOperationException("Código de tipo de evento no encontrado: " & codigoTipo)
        End Function

        ''' <summary>Devuelve el RecursoId para el código indicado (lanza si no existe).</summary>
        Public Shared Function ObtenerIdRecursoPorCodigo(codigoRecurso As String) As Integer
            InicializarRecursos()
            Dim id As Integer
            If _recursos.TryGetValue(codigoRecurso, id) Then Return id
            Throw New InvalidOperationException("Código de recurso no encontrado: " & codigoRecurso)
        End Function

        ''' <summary>Vacia la cache (se llama tras un CRUD de catálogos).</summary>
        Public Shared Sub Invalidar()
            SyncLock _bloqueo
                _tipos = Nothing
                _recursos = Nothing
            End SyncLock
        End Sub

        Private Shared Sub InicializarTipos()
            If _tipos IsNot Nothing Then Return
            SyncLock _bloqueo
                If _tipos IsNot Nothing Then Return
                Dim repo As New CatalogoRepositorio()
                Dim nuevo As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)
                For Each t As TipoEvento In repo.ListarTiposEvento()
                    nuevo(t.Codigo) = t.TipoEventoId
                Next
                _tipos = nuevo
            End SyncLock
        End Sub

        Private Shared Sub InicializarRecursos()
            If _recursos IsNot Nothing Then Return
            SyncLock _bloqueo
                If _recursos IsNot Nothing Then Return
                Dim repo As New CatalogoRepositorio()
                Dim nuevo As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)
                For Each r As Recurso In repo.ListarRecursos()
                    nuevo(r.Codigo) = r.RecursoId
                Next
                _recursos = nuevo
            End SyncLock
        End Sub
    End Class
End Namespace
