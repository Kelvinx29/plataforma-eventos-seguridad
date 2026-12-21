Imports lab_1.Entidades

Namespace DAL.Interfaces
    ''' <summary>Contrato de acceso a las reglas de detección.</summary>
    Public Interface IReglaRepositorio
        Function ListarTodas() As List(Of ReglaDeteccion)
        Function ListarActivas() As List(Of ReglaDeteccion)
        Function ObtenerPorId(reglaId As Integer) As ReglaDeteccion
        Function ObtenerPorCodigo(codigo As String) As ReglaDeteccion
        ''' <summary>Actualiza parámetros de la regla (solo Administrador; la BLL audita el cambio).</summary>
        Function Actualizar(regla As ReglaDeteccion) As Boolean
    End Interface
End Namespace
