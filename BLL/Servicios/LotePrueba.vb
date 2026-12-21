Imports lab_1.Entidades

Namespace BLL.Servicios
    ''' <summary>
    ''' Generador determinista del lote de datos de prueba para el botón
    ''' "Cargar datos de prueba". Reproduce los casos límite de las pruebas
    ''' (4 vs 5 fallos, ventana 10 vs 11 min, 2 vs 3 IP, dentro/fuera de horario,
    ''' elevación de privilegios y reincidencia) con fechas RELATIVAS a la carga,
    ''' de modo que el motor puede analizarlos de inmediato.
    ''' </summary>
    Public NotInheritable Class LotePrueba
        Private Sub New()
        End Sub

        ''' <summary>Genera ~60 eventos de demostración anclados en ahoraUtc.</summary>
        Public Shared Function Generar(ahoraUtc As DateTime) As List(Of EventoSeguridad)
            ' Ancla: hoy a las 09:00 UTC redondeado a la hora (si ya pasó, se usa la hora actual truncada).
            Dim ancla As DateTime = New DateTime(ahoraUtc.Year, ahoraUtc.Month, ahoraUtc.Day, 9, 0, 0, DateTimeKind.Utc)
            If ancla > ahoraUtc Then ancla = ahoraUtc.AddHours(-3)

            Dim lote As New List(Of EventoSeguridad)()

            ' --- A: 4 fallos en 8 min → NO alerta (umbral 5) ---
            For i = 0 To 3
                lote.Add(EventoLogin("demo_user01", ancla.AddMinutes(i * 2), "203.0.113.10", False,
                                     "Carga de prueba escenario A: fallo " & (i + 1) & " de 4 (no debe alertar)."))
            Next

            ' --- B: 5 fallos en 8 min → SÍ alerta ---
            For i = 0 To 4
                lote.Add(EventoLogin("demo_user02", ancla.AddMinutes(10 + i * 2), "203.0.113.20", False,
                                     "Carga de prueba escenario B: fallo " & (i + 1) & " de 5 (debe alertar)."))
            Next

            ' --- C: 5 fallos en 11 min → NO alerta (ninguna ventana de 10 min alcanza 5) ---
            Dim tiemposC = {0, 2, 4, 6, 11}
            For i = 0 To tiemposC.Length - 1
                lote.Add(EventoLogin("demo_user03", ancla.AddMinutes(40 + tiemposC(i)), "203.0.113.30", False,
                                     "Carga de prueba escenario C: fallo " & (i + 1) & " de 5 en 11 min (no debe alertar)."))
            Next

            ' --- D: 2 IP distintas → NO alerta ---
            lote.Add(EventoLogin("demo_user04", ancla.AddMinutes(60), "198.51.100.1", True,
                                 "Carga de prueba escenario D: login desde IP A (2 IP: sin alerta)."))
            lote.Add(EventoLogin("demo_user04", ancla.AddMinutes(67), "198.51.100.2", True,
                                 "Carga de prueba escenario D: login desde IP B (2 IP en 15 min: sin alerta)."))

            ' --- E: 3 IP distintas en 15 min → SÍ alerta ---
            For i = 0 To 2
                lote.Add(EventoLogin("demo_user05", ancla.AddMinutes(70 + i * 4), "198.51.100." & (3 + i), True,
                                     "Carga de prueba escenario E: login desde IP " & (i + 1) & " de 3 (debe alertar)."))
            Next

            ' --- F: fuera de horario (02:00 UTC) vs dentro (14:00 UTC) ---
            lote.Add(EventoAcceso("demo_user06", ancla.AddHours(-7), 3,  'BDProducción (sensibilidad 5)
                                  "192.0.2.50", "Carga de prueba escenario F: acceso 02:00 UTC fuera de horario (alerta)."))
            lote.Add(EventoAcceso("demo_user06", ancla.AddHours(-7).AddMinutes(5), 4,  'PanelAdmin
                                  "192.0.2.50", "Carga de prueba escenario F: PanelAdmin fuera de horario (alerta)."))
            lote.Add(EventoAcceso("demo_user06", ancla.AddHours(5), 3,
                                  "192.0.2.50", "Carga de prueba escenario F: acceso 14:00 UTC dentro de horario (sin alerta)."))

            ' --- G: elevación de privilegios ---
            lote.Add(EventoAdministrativo("demo_user07", ancla.AddMinutes(120), 4,
                                          "192.0.2.77", "Carga de prueba escenario G: alta de usuario sin rol admin (alerta)."))

            ' --- H: reincidencia (nuevos fallos tras incidentes pendientes) ---
            For i = 0 To 4
                lote.Add(EventoLogin("demo_user02", ancla.AddHours(24).AddMinutes(i), "203.0.113.21", False,
                                     "Carga de prueba escenario H: reincidencia " & (i + 1) & " de 5."))
            Next

            ' --- I: eventos con la misma marca de tiempo (orden estable) ---
            lote.Add(New EventoSeguridad() With {
                .FechaHoraUtc = ancla.AddMinutes(150), .UsuarioEventos = "demo_user08",
                .TipoEventoId = CatalogoId("Transaccion"), .RecursoId = 5, .IpOrigen = "198.18.0.1",
                .Resultado = ConstantesDominio.ResultadoExitosa,
                .Descripcion = "Carga de prueba escenario I: transacción simultánea 1/2 (misma marca de tiempo)."})
            lote.Add(New EventoSeguridad() With {
                .FechaHoraUtc = ancla.AddMinutes(150), .UsuarioEventos = "demo_user08",
                .TipoEventoId = CatalogoId("Transaccion"), .RecursoId = 5, .IpOrigen = "198.18.0.1",
                .Resultado = ConstantesDominio.ResultadoExitosa,
                .Descripcion = "Carga de prueba escenario I: transacción simultánea 2/2 (misma marca de tiempo)."})

            Return lote
        End Function

        Private Shared Function EventoLogin(usuario As String, fecha As DateTime, ip As String,
                                            exitoso As Boolean, descripcion As String) As EventoSeguridad
            Return New EventoSeguridad() With {
                .FechaHoraUtc = fecha, .UsuarioEventos = usuario,
                .TipoEventoId = CatalogoId(ConstantesDominio.TipoLogin),
                .IpOrigen = ip,
                .Resultado = If(exitoso, ConstantesDominio.ResultadoExitosa, ConstantesDominio.ResultadoFallida),
                .Descripcion = descripcion}
        End Function

        Private Shared Function EventoAcceso(usuario As String, fecha As DateTime, recursoId As Integer,
                                             ip As String, descripcion As String) As EventoSeguridad
            Return New EventoSeguridad() With {
                .FechaHoraUtc = fecha, .UsuarioEventos = usuario,
                .TipoEventoId = CatalogoId(ConstantesDominio.TipoAccesoRecurso),
                .RecursoId = recursoId, .IpOrigen = ip,
                .Resultado = ConstantesDominio.ResultadoExitosa, .Descripcion = descripcion}
        End Function

        Private Shared Function EventoAdministrativo(usuario As String, fecha As DateTime, recursoId As Integer,
                                                     ip As String, descripcion As String) As EventoSeguridad
            Return New EventoSeguridad() With {
                .FechaHoraUtc = fecha, .UsuarioEventos = usuario,
                .TipoEventoId = CatalogoId(ConstantesDominio.TipoAccionAdministrativa),
                .RecursoId = recursoId, .IpOrigen = ip,
                .Resultado = ConstantesDominio.ResultadoExitosa, .Descripcion = descripcion}
        End Function

        Private Shared Function CatalogoId(codigoTipo As String) As Integer
            Return DAL.CatalogoTiposCache.ObtenerIdPorCodigo(codigoTipo)
        End Function
    End Class
End Namespace
