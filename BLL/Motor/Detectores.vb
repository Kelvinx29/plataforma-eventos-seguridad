Imports lab_1.Entidades

Namespace BLL.Motor
    ''' <summary>
    ''' Funciones PURAS de detección sobre listas ya filtradas por rango en SQL.
    ''' No tocan la base de datos (las pruebas unitarias las ejercitan con datos en memoria)
    ''' y aplican SIEMPRE ventana deslizante + umbral + contexto: jamás se marca una
    ''' categoría completa de eventos como sospechosa.
    ''' Convenciones:
    '''   - Ventana anclada en cada evento: se evalúa el intervalo [t, t + ventanaMin].
    '''   - Greedy: cuando una ventana dispara, se salta a su final (evita alertas duplicadas
    '''     solapadas para el mismo usuario).
    '''   - Orden estable por (FechaHoraUtc, EventoId) para eventos con la misma marca.
    '''   - Todas las fechas ya vienen en UTC desde el DAL.
    ''' </summary>
    Public NotInheritable Class Detectores
        Private Sub New()
        End Sub

        ''' <summary>
        ''' Regla 1 – Intentos reiterados: ≥ umbral eventos Fallidos del mismo usuario
        ''' dentro de una ventana deslizante de ventanaMinutos.
        ''' 4 fallos con umbral 5 NO alertan; 5 en ventana de 10 min SÍ; 5 repartidos en 11 min NO.
        ''' </summary>
        Public Shared Function AgruparFallosEnVentana(eventos As IEnumerable(Of EventoSeguridad),
                                                      ventanaMinutos As Integer, umbral As Integer) As List(Of VentanaDeteccion)
            Dim resultado As New List(Of VentanaDeteccion)()
            If eventos Is Nothing OrElse umbral < 1 OrElse ventanaMinutos < 1 Then Return resultado

            For Each grupo In eventos.GroupBy(Function(e) e.UsuarioEventos, StringComparer.OrdinalIgnoreCase).
                                      OrderBy(Function(g) g.Key, StringComparer.OrdinalIgnoreCase)
                Dim lista As List(Of EventoSeguridad) =
                    grupo.OrderBy(Function(e) e.FechaHoraUtc).ThenBy(Function(e) e.EventoId).ToList()
                Dim i As Integer = 0
                While i < lista.Count
                    Dim inicio As DateTime = lista(i).FechaHoraUtc
                    Dim fin As DateTime = inicio.AddMinutes(ventanaMinutos)
                    Dim dentroVentana As New List(Of EventoSeguridad)()
                    Dim j As Integer = i
                    While j < lista.Count AndAlso lista(j).FechaHoraUtc <= fin
                        dentroVentana.Add(lista(j))
                        j += 1
                    End While
                    If dentroVentana.Count >= umbral Then
                        Dim v As New VentanaDeteccion() With {
                            .UsuarioEventos = grupo.Key,
                            .InicioVentanaUtc = Utilidades.Fingerprint.TruncarAMinuto(inicio),
                            .FinVentanaUtc = dentroVentana(dentroVentana.Count - 1).FechaHoraUtc,
                            .ContadorEventos = dentroVentana.Count
                        }
                        v.EventosOrigen.AddRange(dentroVentana.Select(Function(e) e.EventoId))
                        resultado.Add(v)
                        i += dentroVentana.Count          ' salto de ventana (anti-duplicados)
                    Else
                        i += 1                             ' ancla siguiente
                    End If
                End While
            Next
            Return resultado
        End Function

        ''' <summary>
        ''' Regla 2 – Actividad inusual: ≥ umbral IP DISTINCTAS del mismo usuario en la ventana.
        ''' 2 IP con umbral 3 NO alertan; 3 IP en 15 min SÍ.
        ''' </summary>
        Public Shared Function AgruparIpsDistintasEnVentana(eventos As IEnumerable(Of EventoSeguridad),
                                                            ventanaMinutos As Integer,
                                                            umbralIps As Integer) As List(Of VentanaDeteccion)
            Dim resultado As New List(Of VentanaDeteccion)()
            If eventos Is Nothing OrElse umbralIps < 2 OrElse ventanaMinutos < 1 Then Return resultado

            For Each grupo In eventos.GroupBy(Function(e) e.UsuarioEventos, StringComparer.OrdinalIgnoreCase).
                                      OrderBy(Function(g) g.Key, StringComparer.OrdinalIgnoreCase)
                Dim lista As List(Of EventoSeguridad) =
                    grupo.OrderBy(Function(e) e.FechaHoraUtc).ThenBy(Function(e) e.EventoId).ToList()
                Dim i As Integer = 0
                While i < lista.Count
                    Dim inicio As DateTime = lista(i).FechaHoraUtc
                    Dim fin As DateTime = inicio.AddMinutes(ventanaMinutos)
                    Dim dentroVentana As New List(Of EventoSeguridad)()
                    Dim j As Integer = i
                    While j < lista.Count AndAlso lista(j).FechaHoraUtc <= fin
                        dentroVentana.Add(lista(j))
                        j += 1
                    End While
                    Dim ips As Integer =
                        dentroVentana.Select(Function(e) e.IpOrigen).Distinct(StringComparer.OrdinalIgnoreCase).Count()
                    If ips >= umbralIps Then
                        Dim v As New VentanaDeteccion() With {
                            .UsuarioEventos = grupo.Key,
                            .InicioVentanaUtc = Utilidades.Fingerprint.TruncarAMinuto(inicio),
                            .FinVentanaUtc = dentroVentana(dentroVentana.Count - 1).FechaHoraUtc,
                            .ContadorEventos = dentroVentana.Count,
                            .IpsDistintas = ips
                        }
                        v.EventosOrigen.AddRange(dentroVentana.Select(Function(e) e.EventoId))
                        resultado.Add(v)
                        i += dentroVentana.Count
                    Else
                        i += 1
                    End If
                End While
            Next
            Return resultado
        End Function

        ''' <summary>
        ''' Regla 3 – Fuera de horario: accesos Exitosos a recursos con sensibilidad ≥ umbral
        ''' ocurridos fuera del horario laboral (UTC) o en día no laborable.
        ''' Un acceso DENTRO de horario NO genera alerta. Horario de cruce de medianoche
        ''' soportado cuando fin &lt; inicio (p.ej. 22:00-06:00).
        ''' Devuelve una ventana por usuario y día (inicio = 00:00 UTC del día).
        ''' </summary>
        Public Shared Function FiltrarFueraDeHorario(eventos As IEnumerable(Of EventoSeguridad),
                                                     sensibilidadMinima As Integer,
                                                     horarioInicio As TimeSpan, horarioFin As TimeSpan,
                                                     diasLaborables As IEnumerable(Of Integer)) As List(Of VentanaDeteccion)
            Dim resultado As New List(Of VentanaDeteccion)()
            If eventos Is Nothing Then Return resultado
            Dim dias As HashSet(Of Integer) = New HashSet(Of Integer)(If(diasLaborables, New Integer() {}))
            If dias.Count = 0 Then Return resultado   ' parámetro inválido → no se evalúa (BLL audita aparte)

            ' Agrupa las violaciones por usuario + día UTC.
            Dim violaciones = eventos.
                Where(Function(e) e.SensibilidadRecurso.HasValue AndAlso
                                  e.SensibilidadRecurso.Value >= sensibilidadMinima AndAlso
                                  Not EstaDentroDeHorario(e.FechaHoraUtc, horarioInicio, horarioFin, dias)).
                GroupBy(Function(e) New With {
                    Key .UsuarioEventos = e.UsuarioEventos,
                    Key .ClaveDia = e.FechaHoraUtc.Date}).
                OrderBy(Function(g) g.Key.UsuarioEventos, StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(g) g.Key.ClaveDia)

            For Each g In violaciones
                Dim ordenados = g.OrderBy(Function(e) e.FechaHoraUtc).ThenBy(Function(e) e.EventoId).ToList()
                Dim v As New VentanaDeteccion() With {
                    .UsuarioEventos = g.Key.UsuarioEventos,
                    .InicioVentanaUtc = g.Key.ClaveDia,                  ' 00:00 del día (normalizado)
                    .FinVentanaUtc = ordenados(ordenados.Count - 1).FechaHoraUtc,
                    .ContadorEventos = ordenados.Count
                }
                v.EventosOrigen.AddRange(ordenados.Select(Function(e) e.EventoId))
                resultado.Add(v)
            Next
            Return resultado
        End Function

        ''' <summary>True si la marca UTC cae dentro del horario permitido y en día laborable.</summary>
        Public Shared Function EstaDentroDeHorario(fechaUtc As DateTime, horarioInicio As TimeSpan,
                                                   horarioFin As TimeSpan,
                                                   diasLaborables As ICollection(Of Integer)) As Boolean
            If diasLaborables Is Nothing OrElse diasLaborables.Count = 0 Then Return False
            If Not diasLaborables.Contains(DiaSemanaIso(fechaUtc)) Then Return False
            Dim hora As TimeSpan = fechaUtc.TimeOfDay
            If horarioFin > horarioInicio Then
                Return hora >= horarioInicio AndAlso hora < horarioFin
            End If
            ' Horario que cruza la medianoche (fin < inicio): intervalo por la noche.
            Return hora >= horarioInicio OrElse hora < horarioFin
        End Function

        ''' <summary>Día ISO de la semana: 1 = lunes … 7 = domingo (parámetro DiasLaborables).</summary>
        Public Shared Function DiaSemanaIso(fecha As DateTime) As Integer
            Select Case fecha.DayOfWeek
                Case DayOfWeek.Monday : Return 1
                Case DayOfWeek.Tuesday : Return 2
                Case DayOfWeek.Wednesday : Return 3
                Case DayOfWeek.Thursday : Return 4
                Case DayOfWeek.Friday : Return 5
                Case DayOfWeek.Saturday : Return 6
                Case Else : Return 7
            End Select
        End Function

        ''' <summary>
        ''' Regla 4 – Elevación de privilegios: acciones administrativas ejecutadas por usuarios
        ''' que NO pertenecen al conjunto de administradores. Una ventana por usuario y minuto.
        ''' </summary>
        Public Shared Function FiltrarElevacionDePrivilegios(eventos As IEnumerable(Of EventoSeguridad),
                                                             administradores As ISet(Of String)) As List(Of VentanaDeteccion)
            Dim resultado As New List(Of VentanaDeteccion)()
            If eventos Is Nothing OrElse administradores Is Nothing Then Return resultado

            For Each grupo In eventos.
                    Where(Function(e) Not administradores.Contains(e.UsuarioEventos)).
                    GroupBy(Function(e) New With {
                        Key .UsuarioEventos = e.UsuarioEventos,
                        Key .Minuto = Utilidades.Fingerprint.TruncarAMinuto(e.FechaHoraUtc)}).
                    OrderBy(Function(g) g.Key.UsuarioEventos, StringComparer.OrdinalIgnoreCase).
                    ThenBy(Function(g) g.Key.Minuto)
                Dim ordenados = grupo.OrderBy(Function(e) e.EventoId).ToList()
                Dim v As New VentanaDeteccion() With {
                    .UsuarioEventos = grupo.Key.UsuarioEventos,
                    .InicioVentanaUtc = grupo.Key.Minuto,
                    .FinVentanaUtc = ordenados(ordenados.Count - 1).FechaHoraUtc,
                    .ContadorEventos = ordenados.Count
                }
                v.EventosOrigen.AddRange(ordenados.Select(Function(e) e.EventoId))
                resultado.Add(v)
            Next
            Return resultado
        End Function

        ''' <summary>
        ''' Regla 5 – Reincidencia: nuevos eventos Fallidos de usuarios que YA tienen
        ''' incidentes pendientes. Se agrupa con ventana deslizante y umbral (por defecto 1:
        ''' el primer evento nuevo ya reincidenta; se ancla para no duplicar).
        ''' </summary>
        Public Shared Function AgruparReincidencia(eventos As IEnumerable(Of EventoSeguridad),
                                                   ventanaMinutos As Integer, umbral As Integer) As List(Of VentanaDeteccion)
            ' Misma mecánica de ventanas que la regla 1 (ya viene filtrado a usuarios con incidentes).
            Return AgruparFallosEnVentana(eventos, ventanaMinutos, Math.Max(1, umbral))
        End Function
    End Class
End Namespace
