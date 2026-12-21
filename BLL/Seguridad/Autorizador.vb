Imports lab_1.BLL.Utilidades
Imports lab_1.Entidades

Namespace BLL.Seguridad
    ''' <summary>
    ''' Matriz de autorización aplicada EN EL SERVIDOR (en la BLL y en PaginaSegura).
    ''' Ocultar botones en la UI es solo cosmético: todo permiso se valida aquí.
    '''   Administrador        → CRUD usuarios/parámetros/reglas, auditoría, todo lo demás.
    '''   Analista de seguridad → eventos, análisis, alertas, incidentes (los suyos o sin asignar).
    '''   Auditor               → SOLO lectura de reportes, incidentes, historial y exportación.
    ''' </summary>
    Public NotInheritable Class Autorizador
        Private Sub New()
        End Sub

        ''' <summary>Indica si el usuario tiene el permiso.</summary>
        Public Shared Function TienePermiso(usuario As Usuario, permiso As Permiso) As Boolean
            If usuario Is Nothing Then Return False
            Dim esAdmin As Boolean = usuario.RolNombre = ConstantesDominio.RolAdministrador
            Dim esAnalista As Boolean = usuario.RolNombre = ConstantesDominio.RolAnalista
            Dim esAuditor As Boolean = usuario.RolNombre = ConstantesDominio.RolAuditor
            Dim esAnalOGestor As Boolean = esAdmin OrElse esAnalista   ' gestores de operación

            Select Case permiso
                Case Permiso.VerPanel, Permiso.VerAlertas, Permiso.ExportarCsv
                    Return True   ' cualquier rol autenticado (el Auditor en solo lectura)

                Case Permiso.GestionarEventos, Permiso.CargarDatosPrueba, Permiso.EjecutarAnalisis,
                     Permiso.CrearIncidente, Permiso.GestionarIncidente
                    Return esAnalOGestor

                Case Permiso.VerTodosIncidentes, Permiso.VerHistorialCompleto
                    Return esAdmin OrElse esAuditor

                Case Permiso.AdministrarUsuarios, Permiso.AdministrarReglas, Permiso.VerAuditoria
                    Return esAdmin

                Case Else
                    ' Permisos nuevos deben definirse explícitamente: por defecto se niegan.
                    Return False
            End Select
        End Function

        ''' <summary>
        ''' Lanza ExcepcionAccesoDenegado si el permiso no se cumple. Se invoca en cada
        ''' método sensible de la BLL (defensa en profundidad: la UI nunca es la única barrera).
        ''' </summary>
        Public Shared Sub Exigir(usuario As Usuario, permiso As Permiso)
            If Not TienePermiso(usuario, permiso) Then
                Throw New ExcepcionAccesoDenegado(permiso.ToString(),
                    "El rol '" & If(usuario Is Nothing, "(sin sesión)", usuario.RolNombre) &
                    "' no tiene el permiso '" & permiso.ToString() & "'.")
            End If
        End Sub
    End Class
End Namespace
