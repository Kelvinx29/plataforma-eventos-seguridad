Imports System.Data.SqlClient
Imports lab_1.Entidades

Namespace DAL.Interfaces
    ''' <summary>Contrato de la bitácora de auditoría (solo inserción; el trigger bloquea cambios).</summary>
    Public Interface IAuditoriaRepositorio
        Sub Insertar(auditoria As Auditoria,
                     Optional cn As SqlConnection = Nothing,
                     Optional tx As SqlTransaction = Nothing)
        Function Listar(filtro As FiltroAuditoria) As ResultadoPaginado(Of Auditoria)
    End Interface
End Namespace
