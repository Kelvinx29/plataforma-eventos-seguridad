Imports System.Data.SqlClient

Namespace DAL
    ''' <summary>
    ''' Helper que ejecuta una acción dentro de UNA transacción de SQL Server con
    ''' commit automático al final y rollback ante cualquier excepción.
    ''' Todas las operaciones múltiples del motor (análisis, carga de eventos,
    ''' cambio de estado de incidentes) pasan por aquí para garantizar atomicidad.
    ''' </summary>
    Public NotInheritable Class TransaccionSql
        Private Sub New()
        End Sub

        ''' <summary>Timeout estándar de comandos (segundos).</summary>
        Public Const TimeoutComandoSegundos As Integer = 30

        ''' <summary>
        ''' Abre una conexión, crea una transacción, invoca la acción con ambas y hace
        ''' commit. Si la acción lanza excepción, hace rollback y propaga el error.
        ''' </summary>
        Public Shared Sub Ejecutar(accion As Action(Of SqlConnection, SqlTransaction))
            Using cn As SqlConnection = Conexion.Abrir()
                Using tx As SqlTransaction = cn.BeginTransaction()
                    Try
                        accion(cn, tx)
                        tx.Commit()
                    Catch
                        Try
                            tx.Rollback()
                        Catch
                            ' El rollback puede fallar si la conexión ya murió; el error original se propaga.
                        End Try
                        Throw
                    End Try
                End Using
            End Using
        End Sub
    End Class
End Namespace
