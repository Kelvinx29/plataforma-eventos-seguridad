Namespace Entidades
    ''' <summary>Registro de la bitácora del sistema (dbo.AuditoriaSistema). Tabla solo inserción.</summary>
    Public Class Auditoria
        Public Property AuditoriaId As Long
        ''' <summary>Nombre de usuario o Nothing si el fallo fue anónimo (login inválido).</summary>
        Public Property Usuario As String
        Public Property Ip As String
        ''' <summary>LoginExitoso | LoginFallido | Logout | AccesoDenegado | CrudUsuario | ... (ver BLL).</summary>
        Public Property Accion As String
        Public Property Entidad As String
        Public Property Detalle As String
        ''' <summary>Exitoso | Denegado | Fallido.</summary>
        Public Property Resultado As String
        Public Property FechaUtc As DateTime
    End Class
End Namespace
