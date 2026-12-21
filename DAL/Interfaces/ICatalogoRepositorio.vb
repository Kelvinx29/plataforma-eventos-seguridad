Imports lab_1.Entidades

Namespace DAL.Interfaces
    ''' <summary>Contrato para catálogos (tipos, recursos, roles) y parámetros del sistema.</summary>
    Public Interface ICatalogoRepositorio
        Function ListarTiposEvento() As List(Of TipoEvento)
        Function ListarRecursos() As List(Of Recurso)
        Function ListarRoles() As List(Of Rol)
        Function ListarParametros() As List(Of ParametroSistema)
        Function ObtenerParametro(clave As String) As ParametroSistema
        ''' <summary>Actualiza un parámetro (solo Administrador; auditar el cambio en BLL).</summary>
        Function ActualizarParametro(clave As String, valorNuevo As String) As Boolean
        Function ObtenerTipoEventoPorCodigo(codigo As String) As TipoEvento
        Function ObtenerRecursoPorCodigo(codigo As String) As Recurso
    End Interface
End Namespace
