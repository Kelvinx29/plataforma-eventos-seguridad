Imports lab_1.Entidades

Namespace DAL.Interfaces
    ''' <summary>Contrato de acceso a usuarios de la aplicación.</summary>
    Public Interface IUsuarioRepositorio
        Function ObtenerPorNombre(nombreUsuario As String) As Usuario
        Function ObtenerPorId(usuarioId As Integer) As Usuario
        Function ListarTodos() As List(Of Usuario)
        ''' <summary>Analistas y administradores activos (candidatos a responsable de incidente).</summary>
        Function ListarResponsables() As List(Of Usuario)
        Function ExisteNombre(nombreUsuario As String) As Boolean
        Function Insertar(usuario As Usuario) As Integer
        Function Actualizar(usuario As Usuario) As Boolean
        ''' <summary>Actualiza el contador de intentos fallidos y el bloqueo temporal.</summary>
        Sub ActualizarIntentos(usuarioId As Integer, intentosFallidos As Integer, bloqueadoHastaUtc As DateTime?)
        Sub CambiarPassword(usuarioId As Integer, hashNuevo As String)
    End Interface
End Namespace
