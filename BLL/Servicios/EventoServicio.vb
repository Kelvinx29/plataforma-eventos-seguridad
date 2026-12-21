Imports System.Globalization
Imports System.IO
Imports lab_1.BLL.Seguridad
Imports lab_1.BLL.Utilidades
Imports lab_1.DAL.Interfaces
Imports lab_1.DAL.Repositorios
Imports lab_1.Entidades

Namespace BLL.Servicios
    ''' <summary>Fila rechazada de una carga CSV (reporte de validación fila por fila).</summary>
    Public Class FilaRechazada
        Public Property NumeroFila As Integer
        Public Property Motivo As String
    End Class

    ''' <summary>Resultado de una carga CSV: filas insertadas + rechazadas con motivo.</summary>
    Public Class ResultadoCargaCsv
        Public Property FilasInsertadas As Integer
        Public Property Rechazadas As List(Of FilaRechazada)

        Public Sub New()
            Rechazadas = New List(Of FilaRechazada)()
        End Sub
    End Class

    ''' <summary>
    ''' Registro y carga de eventos de seguridad (todo validado en servidor):
    '''   - FechaHora: obligatoria, no futura (tolerancia 5 min), no anterior a 2 años.
    '''   - Usuario actor: 3-50, ^[A-Za-z0-9._-]+$ (identificador simulado permitido).
    '''   - IP: IPv4 estricta ≤15 caracteres; Tipo/Recurso: listas cerradas desde catálogo.
    '''   - Resultado: Exitosa|Fallida; Descripción: 5-500 (se codifica con HtmlEncode en la UI).
    '''   - Duplicado exacto rechazado (además del deshabilitado del botón en cliente).
    '''   - Carga de prueba: lote insertado en UNA transacción con rollback ante error.
    '''   - CSV: ≤1 MB, extensión .csv, validación fila por fila con reporte de rechazos.
    ''' </summary>
    Public Class EventoServicio
        Private ReadOnly _eventos As IEventoRepositorio
        Private ReadOnly _catalogos As ICatalogoRepositorio

        Public Sub New()
            Me.New(New EventoRepositorio(), New CatalogoRepositorio())
        End Sub

        Public Sub New(eventos As IEventoRepositorio, catalogos As ICatalogoRepositorio)
            _eventos = eventos
            _catalogos = catalogos
        End Sub

        ''' <summary>Registra un evento individual tras autorizar y validar todo.</summary>
        Public Function Registrar(evento As EventoSeguridad, usuarioActual As Usuario,
                                  ip As String, ahoraUtc As DateTime) As ResultadoServicio(Of Long)
            Try
                Autorizador.Exigir(usuarioActual, Permiso.GestionarEventos)

                Dim errorCampo As String = ValidarEvento(evento, ahoraUtc, _catalogos)
                If errorCampo IsNot Nothing Then Return ResultadoServicio(Of Long).Fallo(errorCampo)

                If _eventos.ExisteExacto(evento) Then
                    Return ResultadoServicio(Of Long).Fallo(
                        "Evento duplicado: ya existe un evento idéntico con la misma fecha, usuario, tipo, IP, resultado y descripción.")
                End If

                Dim id As Long = _eventos.Insertar(evento)
                RegistroAuditoria.Escribir(usuarioActual.NombreUsuario, ip,
                    ConstantesDominio.AudRegistroEvento, ConstantesDominio.EntidadEvento,
                    "Alta de evento #" & id.ToString(CultureInfo.InvariantCulture) & " tipo '" &
                    evento.TipoEventoNombre & "' para '" & evento.UsuarioEventos & "'.",
                    ConstantesDominio.AuditoriaExitoso)
                Return ResultadoServicio(Of Long).Ok(id, "Evento registrado correctamente (#" & id & ").")
            Catch denegado As ExcepcionAccesoDenegado
                RegistroAuditoria.Denegado(usuarioActual?.NombreUsuario, ip, denegado.RecursoDenegado, denegado.Message)
                Throw
            Catch ex As ExcepcionServicio
                Throw
            Catch ex As Exception
                Dim codigo = RegistroErrores.Registrar(ex, "EventoServicio.Registrar", Nothing, usuarioActual?.NombreUsuario)
                Dim e As New ExcepcionServicio("Ocurrió un error al registrar el evento. Código: " & codigo, ex)
                e.CodigoCorrelacion = codigo
                Throw e
            End Try
        End Function

        ''' <summary>Carga masiva del lote de prueba: TODO o NADA (transacción con rollback).</summary>
        Public Function CargarDatosPrueba(usuarioActual As Usuario, ip As String,
                                          ahoraUtc As DateTime) As ResultadoServicio(Of Integer)
            Try
                Autorizador.Exigir(usuarioActual, Permiso.CargarDatosPrueba)
                Dim lote As List(Of EventoSeguridad) = LotePrueba.Generar(ahoraUtc)
                Dim insertadas As Integer = _eventos.InsertarLote(lote)   ' transaccional en el DAL
                RegistroAuditoria.Escribir(usuarioActual.NombreUsuario, ip,
                    ConstantesDominio.AudCargaEventos, ConstantesDominio.EntidadEvento,
                    "Carga masiva de prueba: " & insertadas & " eventos insertados en una transacción.",
                    ConstantesDominio.AuditoriaExitoso)
                Return ResultadoServicio(Of Integer).Ok(insertadas,
                    "Se cargaron " & insertadas & " eventos de prueba.")
            Catch denegado As ExcepcionAccesoDenegado
                RegistroAuditoria.Denegado(usuarioActual?.NombreUsuario, ip, denegado.RecursoDenegado, denegado.Message)
                Throw
            Catch ex As Exception
                ' Cualquier fila inválida → rollback total (el DAL lanza antes de confirmar).
                Dim codigo = RegistroErrores.Registrar(ex, "EventoServicio.CargarDatosPrueba", Nothing, usuarioActual?.NombreUsuario)
                RegistroAuditoria.Escribir(usuarioActual?.NombreUsuario, ip,
                    ConstantesDominio.AudCargaEventos, ConstantesDominio.EntidadEvento,
                    "Carga de prueba revertida (rollback): " & ex.GetType().Name, ConstantesDominio.AuditoriaFallido)
                Dim e As New ExcepcionServicio("No fue posible cargar los datos de prueba (se revirtió todo). Código: " & codigo, ex)
                e.CodigoCorrelacion = codigo
                Throw e
            End Try
        End Function

        ''' <summary>
        ''' Carga CSV (≤1 MB). Cada fila se valida por separado: las válidas se insertan en
        ''' UNA transacción y las inválidas se reportan con su motivo y número de fila.
        ''' </summary>
        Public Function CargarCsv(contenido As String, usuarioActual As Usuario,
                                  ip As String, ahoraUtc As DateTime) As ResultadoServicio(Of ResultadoCargaCsv)
            Try
                Autorizador.Exigir(usuarioActual, Permiso.CargarDatosPrueba)

                ' Límite de tamaño estricto (1 MB) — se mide en caracteres UTF-8.
                Dim bytes As Integer = System.Text.Encoding.UTF8.GetByteCount(If(contenido, ""))
                If bytes > 1024 * 1024 Then
                    Return ResultadoServicio(Of ResultadoCargaCsv).Fallo("El archivo supera el límite de 1 MB.")
                End If
                If String.IsNullOrWhiteSpace(contenido) Then
                    Return ResultadoServicio(Of ResultadoCargaCsv).Fallo("El archivo está vacío.")
                End If

                Dim lineas As String() = contenido.Replace(vbCrLf, vbLf).Replace(vbCr, vbLf).Split({vbLf}, StringSplitOptions.RemoveEmptyEntries)
                If lineas.Length < 2 Then
                    Return ResultadoServicio(Of ResultadoCargaCsv).Fallo(
                        "El CSV debe incluir la fila de encabezado y al menos un dato.")
                End If

                Dim encabezado As String() = ParsearCsv(lineas(0))
                Dim errorEncabezado As String = ValidarEncabezadoCsv(encabezado)
                If errorEncabezado IsNot Nothing Then
                    Return ResultadoServicio(Of ResultadoCargaCsv).Fallo(errorEncabezado)
                End If

                Dim resultado As New ResultadoCargaCsv()
                Dim validas As New List(Of EventoSeguridad)()
                For i As Integer = 1 To lineas.Length - 1
                    Dim fila As String() = ParsearCsv(lineas(i))
                    Dim t = ConstruirEventoDesdeFila(fila, ahoraUtc, _catalogos)
                    Dim evento As EventoSeguridad = t.Item1
                    Dim motivo As String = t.Item2
                    If evento Is Nothing Then
                        resultado.Rechazadas.Add(New FilaRechazada() With {
                            .NumeroFila = i + 1,   ' +1 porque la fila 1 es el encabezado
                            .Motivo = motivo})
                    Else
                        validas.Add(evento)
                    End If
                Next

                If validas.Count > 0 Then
                    ' Todas las válidas dentro de una sola transacción (las inválidas ya están reportadas).
                    resultado.FilasInsertadas = _eventos.InsertarLote(validas)
                End If

                RegistroAuditoria.Escribir(usuarioActual.NombreUsuario, ip,
                    ConstantesDominio.AudCargaEventos, ConstantesDominio.EntidadEvento,
                    "Carga CSV: " & resultado.FilasInsertadas & " insertadas, " &
                    resultado.Rechazadas.Count & " rechazadas.",
                    If(resultado.Rechazadas.Count = 0, ConstantesDominio.AuditoriaExitoso, ConstantesDominio.AuditoriaFallido))
                Return ResultadoServicio(Of ResultadoCargaCsv).Ok(resultado,
                    "Insertadas: " & resultado.FilasInsertadas & ". Rechazadas: " & resultado.Rechazadas.Count & ".")
            Catch denegado As ExcepcionAccesoDenegado
                RegistroAuditoria.Denegado(usuarioActual?.NombreUsuario, ip, denegado.RecursoDenegado, denegado.Message)
                Throw
            Catch ex As Exception
                Dim codigo = RegistroErrores.Registrar(ex, "EventoServicio.CargarCsv", Nothing, usuarioActual?.NombreUsuario)
                Dim e As New ExcepcionServicio("No fue posible procesar el archivo CSV. Código: " & codigo, ex)
                e.CodigoCorrelacion = codigo
                Throw e
            End Try
        End Function

        ' ======================== VALIDACIONES ========================

        ''' <summary>Validación completa de un evento en el servidor (usada por registrar y CSV).</summary>
        Public Shared Function ValidarEvento(evento As EventoSeguridad, ahoraUtc As DateTime,
                                             catalogos As ICatalogoRepositorio) As String
            If evento Is Nothing Then Return "El evento es obligatorio."

            Dim parametros As Dictionary(Of String, String) = LeerParametros(catalogos)
            Dim tolerancia As Integer = ObtenerEntero(parametros, "ToleranciaFuturaMinutos", 5, 0, 60)
            Dim antiguedad As Integer = ObtenerEntero(parametros, "MaxAntiguedadDias", 730, 1, 3650)

            Dim errFecha = Validaciones.ValidarFechaEvento(evento.FechaHoraUtc, ahoraUtc, tolerancia, antiguedad)
            If errFecha IsNot Nothing Then Return errFecha

            Dim errUsuario = Validaciones.ValidarUsuarioEventos(evento.UsuarioEventos)
            If errUsuario IsNot Nothing Then Return errUsuario

            If Not Validaciones.EsIpv4Valida(evento.IpOrigen) Then
                Return "La IP de origen debe ser una IPv4 válida (4 octetos 0-255, sin ceros a la izquierda)."
            End If

            If evento.TipoEventoId <= 0 Then Return "El tipo de evento es obligatorio."
            Dim tipos = catalogos.ListarTiposEvento()
            If Not tipos.Any(Function(t) t.TipoEventoId = evento.TipoEventoId) Then
                Return "El tipo de evento seleccionado no existe en el catálogo."
            End If

            If evento.RecursoId.HasValue Then
                Dim recursos = catalogos.ListarRecursos()
                If Not recursos.Any(Function(r) r.RecursoId = evento.RecursoId.Value) Then
                    Return "El recurso seleccionado no existe en el catálogo."
                End If
            End If

            If evento.Resultado <> ConstantesDominio.ResultadoExitosa AndAlso
               evento.Resultado <> ConstantesDominio.ResultadoFallida Then
                Return "El resultado debe ser 'Exitosa' o 'Fallida'."
            End If

            Return Validaciones.ValidarDescripcion(evento.Descripcion)
        End Function

        Friend Shared Function LeerParametros(catalogos As ICatalogoRepositorio) As Dictionary(Of String, String)
            Dim dict As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            For Each p In catalogos.ListarParametros()
                dict(p.Clave) = p.Valor
            Next
            Return dict
        End Function

        Friend Shared Function ObtenerEntero(parametros As Dictionary(Of String, String),
                                             clave As String, porDefecto As Integer,
                                             minimo As Integer, maximo As Integer) As Integer
            Dim valor As String = Nothing
            If Not parametros.TryGetValue(clave, valor) Then Return porDefecto
            Dim n As Integer
            If Not Integer.TryParse(valor, n) Then Return porDefecto
            Return Math.Max(minimo, Math.Min(maximo, n))
        End Function

        ' ======================== CSV ========================

        Private Shared Function ValidarEncabezadoCsv(encabezado As String()) As String
            Dim esperado As String() = {"FechaHoraUtc", "Usuario", "TipoEvento", "Recurso", "IP", "Resultado", "Descripcion"}
            If encabezado.Length < esperado.Length Then
                Return "El encabezado debe ser: " & String.Join(",", esperado) & "."
            End If
            For i = 0 To esperado.Length - 1
                If Not encabezado(i).Trim().Equals(esperado(i), StringComparison.OrdinalIgnoreCase) Then
                    Return "Columna " & (i + 1) & " incorrecta: se esperaba '" & esperado(i) & "'."
                End If
            Next
            Return Nothing
        End Function

        ''' <summary>Construye y valida una fila CSV; devuelve Nothing + motivo si se rechaza.</summary>
        Friend Shared Function ConstruirEventoDesdeFila(fila As String(), ahoraUtc As DateTime,
                                                        catalogos As ICatalogoRepositorio) As (EventoSeguridad, String)
            If fila Is Nothing OrElse fila.Length < 7 Then
                Return (Nothing, "La fila debe tener 7 columnas (FechaHoraUtc,Usuario,TipoEvento,Recurso,IP,Resultado,Descripcion).")
            End If

            Dim fecha As DateTime
            If Not DateTime.TryParse(fila(0).Trim(), CultureInfo.InvariantCulture,
                                      DateTimeStyles.AdjustToUniversal Or DateTimeStyles.AssumeUniversal, fecha) Then
                Return (Nothing, "FechaHoraUtc inválida (use ISO 8601, p.ej. 2026-10-21T09:00:00Z).")
            End If

            Dim tipoCodigo As String = fila(2).Trim()
            Dim recursoCodigo As String = fila(3).Trim()
            Dim ip As String = fila(4).Trim()
            Dim resultadoTexto As String = fila(5).Trim()
            Dim descripcion As String = fila(6).Trim()

            Dim ev As New EventoSeguridad() With {
                .FechaHoraUtc = DateTime.SpecifyKind(fecha, DateTimeKind.Utc),
                .UsuarioEventos = fila(1).Trim(),
                .IpOrigen = ip,
                .Resultado = resultadoTexto,
                .Descripcion = descripcion
            }

            ' Tipo y recurso por CÓDIGO del catálogo (lista cerrada).
            If String.IsNullOrEmpty(tipoCodigo) Then Return (Nothing, "El tipo de evento es obligatorio.")
            Dim tipo As TipoEvento = catalogos.ObtenerTipoEventoPorCodigo(tipoCodigo)
            If tipo Is Nothing Then Return (Nothing, "Tipo de evento '" & tipoCodigo & "' no existe en el catálogo.")
            ev.TipoEventoId = tipo.TipoEventoId
            ev.TipoEventoNombre = tipo.Nombre
            ev.GravedadBase = tipo.GravedadBase

            If Not String.IsNullOrEmpty(recursoCodigo) Then
                Dim recurso As Recurso = catalogos.ObtenerRecursoPorCodigo(recursoCodigo)
                If recurso Is Nothing Then Return (Nothing, "Recurso '" & recursoCodigo & "' no existe en el catálogo.")
                ev.RecursoId = recurso.RecursoId
                ev.RecursoNombre = recurso.Nombre
                ev.SensibilidadRecurso = recurso.Sensibilidad
            End If

            Dim err As String = ValidarEvento(ev, ahoraUtc, catalogos)
            If err IsNot Nothing Then Return (Nothing, err)
            Return (ev, Nothing)
        End Function

        ''' <summary>Parser CSV simple con soporte de comillas y comillas dobles escapadas.</summary>
        Public Shared Function ParsearCsv(linea As String) As String()
            Dim campos As New List(Of String)()
            Dim actual As New System.Text.StringBuilder()
            Dim enComillas As Boolean = False
            Dim i As Integer = 0
            While i < linea.Length
                Dim c As Char = linea(i)
                If enComillas Then
                    If c = """"c Then
                        If i + 1 < linea.Length AndAlso linea(i + 1) = """"c Then
                            actual.Append(""""c) : i += 1
                        Else
                            enComillas = False
                        End If
                    Else
                        actual.Append(c)
                    End If
                Else
                    Select Case c
                        Case """"c
                            enComillas = True
                        Case ","c
                            campos.Add(actual.ToString()) : actual.Clear()
                        Case Else
                            actual.Append(c)
                    End Select
                End If
                i += 1
            End While
            campos.Add(actual.ToString())
            Return campos.ToArray()
        End Function
    End Class
End Namespace
