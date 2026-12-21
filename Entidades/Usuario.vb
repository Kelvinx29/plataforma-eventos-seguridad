Namespace Entidades
    ''' <summary>Usuario autenticado de la aplicación (fila de dbo.Usuarios).</summary>
    Public Class Usuario
        Public Property UsuarioId As Integer
        Public Property NombreUsuario As String
        Public Property HashPassword As String
        Public Property NombreCompleto As String
        Public Property Email As String
        Public Property RolId As Integer
        ''' <summary>Nombre legible del rol (JOIN con dbo.Roles).</summary>
        Public Property RolNombre As String
        Public Property Activo As Boolean
        Public Property IntentosFallidos As Integer
        ''' <summary>UTC hasta el cual la cuenta está bloqueada por logins fallidos; Nothing si no está bloqueada.</summary>
        Public Property BloqueadoHastaUtc As DateTime?
        Public Property FechaCreacionUtc As DateTime
    End Class
End Namespace
