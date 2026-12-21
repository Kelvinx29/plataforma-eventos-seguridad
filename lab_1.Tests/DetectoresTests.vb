Imports System.Linq
Imports lab_1.BLL.Motor
Imports lab_1.Entidades
Imports Microsoft.VisualStudio.TestTools.UnitTesting

''' <summary>
''' Pruebas de las ventanas deslizantes del motor con los casos límite del enunciado:
''' 4 vs 5 fallos, ventana 10 vs 11 minutos, 2 vs 3 IP, horario y elevación de privilegios.
''' </summary>
<TestClass>
Public Class DetectoresTests

    Private Shared ReadOnly BaseUtc As New DateTime(2026, 10, 21, 9, 0, 0, DateTimeKind.Utc)

    Private Shared Function Fallo(usuario As String, minuto As Integer, Optional id As Long = 0) As EventoSeguridad
        Return New EventoSeguridad() With {
            .EventoId = id, .FechaHoraUtc = BaseUtc.AddMinutes(minuto),
            .UsuarioEventos = usuario, .Resultado = ConstantesDominio.ResultadoFallida}
    End Function

    Private Shared Function Login(usuario As String, minuto As Integer, ip As String,
                                  Optional id As Long = 0) As EventoSeguridad
        Return New EventoSeguridad() With {
            .EventoId = id, .FechaHoraUtc = BaseUtc.AddMinutes(minuto),
            .UsuarioEventos = usuario, .IpOrigen = ip,
            .Resultado = ConstantesDominio.ResultadoExitosa}
    End Function

    ' ==================== Regla 1: intentos reiterados ====================

    <TestMethod>
    Public Sub Fallos_CuatroNoAlcanzanUmbral_NoAlerta()
        Dim eventos = Enumerable.Range(0, 4).Select(Function(i) Fallo("u1", i * 2, i + 1)).ToList()
        Dim ventanas = Detectores.AgruparFallosEnVentana(eventos, 10, 5)
        Assert.AreEqual(0, ventanas.Count, "4 fallos en 8 min con umbral 5 NO deben alertar.")
    End Sub

    <TestMethod>
    Public Sub Fallos_CincoEnOchoMinutos_Alerta()
        Dim eventos = Enumerable.Range(0, 5).Select(Function(i) Fallo("u1", i * 2, i + 1)).ToList()
        Dim ventanas = Detectores.AgruparFallosEnVentana(eventos, 10, 5)
        Assert.AreEqual(1, ventanas.Count)
        Assert.AreEqual(5, ventanas(0).ContadorEventos)
        Assert.AreEqual("u1", ventanas(0).UsuarioEventos)
    End Sub

    <TestMethod>
    Public Sub Fallos_CincoEnOnceMinutos_NoAlerta()
        ' Tiempos 0,2,4,6,11: cualquier ventana de 10 min contiene a lo sumo 4.
        Dim minutos = {0, 2, 4, 6, 11}
        Dim eventos = minutos.Select(Function(m, i) Fallo("u1", m, i + 1)).ToList()
        Dim ventanas = Detectores.AgruparFallosEnVentana(eventos, 10, 5)
        Assert.AreEqual(0, ventanas.Count, "5 fallos en 11 min no deben alertar con ventana de 10.")
    End Sub

    <TestMethod>
    Public Sub Fallos_UsuariosIndependientes_NoSeMezclan()
        Dim eventos As New List(Of EventoSeguridad)()
        For i = 0 To 3 : eventos.Add(Fallo("uA", i, i + 1)) : Next
        For i = 0 To 3 : eventos.Add(Fallo("uB", i, 100 + i)) : Next
        Assert.AreEqual(0, Detectores.AgruparFallosEnVentana(eventos, 10, 5).Count,
                        "8 fallos repartidos en 2 usuarios (4 c/u) no deben alertar.")
    End Sub

    ' ==================== Regla 2: multi-IP ====================

    <TestMethod>
    Public Sub Ips_DosDistintasNoAlcanzanUmbral_NoAlerta()
        Dim eventos = New List(Of EventoSeguridad) From {
            Login("u1", 0, "198.51.100.1", 1),
            Login("u1", 7, "198.51.100.2", 2)}
        Assert.AreEqual(0, Detectores.AgruparIpsDistintasEnVentana(eventos, 15, 3).Count)
    End Sub

    <TestMethod>
    Public Sub Ips_TresDistintasEnQuinceMinutos_Alerta()
        Dim eventos = New List(Of EventoSeguridad) From {
            Login("u1", 0, "198.51.100.1", 1),
            Login("u1", 4, "198.51.100.2", 2),
            Login("u1", 8, "198.51.100.3", 3)}
        Dim ventanas = Detectores.AgruparIpsDistintasEnVentana(eventos, 15, 3)
        Assert.AreEqual(1, ventanas.Count)
        Assert.AreEqual(3, ventanas(0).IpsDistintas)
    End Sub

    ' ==================== Regla 3: fuera de horario ====================

    <TestMethod>
    Public Sub Horario_Lunes0900Utc_EstaDentro()
        ' 2026-10-19 es lunes.
        Dim lunes09 As New DateTime(2026, 10, 19, 9, 0, 0, DateTimeKind.Utc)
        Assert.IsTrue(Detectores.EstaDentroDeHorario(lunes09, TimeSpan.FromHours(8), TimeSpan.FromHours(18),
                                                     New HashSet(Of Integer) From {1, 2, 3, 4, 5}))
    End Sub

    <TestMethod>
    Public Sub Horario_Lunes0200Utc_Fuera()
        Dim lunes02 As New DateTime(2026, 10, 19, 2, 0, 0, DateTimeKind.Utc)
        Assert.IsFalse(Detectores.EstaDentroDeHorario(lunes02, TimeSpan.FromHours(8), TimeSpan.FromHours(18),
                                                      New HashSet(Of Integer) From {1, 2, 3, 4, 5}))
    End Sub

    <TestMethod>
    Public Sub Horario_Sabado_FueraPorDia()
        Dim sabado10 As New DateTime(2026, 10, 24, 10, 0, 0, DateTimeKind.Utc)
        Assert.IsFalse(Detectores.EstaDentroDeHorario(sabado10, TimeSpan.FromHours(8), TimeSpan.FromHours(18),
                                                      New HashSet(Of Integer) From {1, 2, 3, 4, 5}))
    End Sub

    <TestMethod>
    Public Sub Horario_CruceMedianoche_22a06()
        Dim dias = New HashSet(Of Integer) From {1, 2, 3, 4, 5}
        Dim madrugada As New DateTime(2026, 10, 20, 3, 0, 0, DateTimeKind.Utc)   ' martes 03:00
        Dim manana As New DateTime(2026, 10, 20, 12, 0, 0, DateTimeKind.Utc)     ' martes 12:00
        Assert.IsTrue(Detectores.EstaDentroDeHorario(madrugada, TimeSpan.FromHours(22), TimeSpan.FromHours(6), dias))
        Assert.IsFalse(Detectores.EstaDentroDeHorario(manana, TimeSpan.FromHours(22), TimeSpan.FromHours(6), dias))
    End Sub

    <TestMethod>
    Public Sub FueraDeHorario_AgrupaPorUsuarioYDia()
        Dim sabado02 As New DateTime(2026, 10, 24, 2, 0, 0, DateTimeKind.Utc)
        Dim evento = New EventoSeguridad() With {
            .EventoId = 1, .FechaHoraUtc = sabado02, .UsuarioEventos = "u1",
            .Resultado = ConstantesDominio.ResultadoExitosa, .SensibilidadRecurso = 5}
        Dim ventanas = Detectores.FiltrarFueraDeHorario(
            New List(Of EventoSeguridad) From {evento}, 3,
            TimeSpan.FromHours(8), TimeSpan.FromHours(18),
            New Integer() {1, 2, 3, 4, 5})
        Assert.AreEqual(1, ventanas.Count)
        Assert.AreEqual(1, ventanas(0).ContadorEventos)
    End Sub

    <TestMethod>
    Public Sub DiaSemanaIso_LunesEs1_DomingoEs7()
        Assert.AreEqual(1, Detectores.DiaSemanaIso(New DateTime(2026, 10, 19)))
        Assert.AreEqual(7, Detectores.DiaSemanaIso(New DateTime(2026, 10, 25)))
    End Sub

    ' ==================== Regla 4: elevación de privilegios ====================

    <TestMethod>
    Public Sub Elevacion_NoAdministrador_Alerta_AdminIgnorado()
        Dim admin = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {"admin01"}
        Dim eventos = New List(Of EventoSeguridad) From {
            New EventoSeguridad() With {.EventoId = 1, .FechaHoraUtc = BaseUtc, .UsuarioEventos = "admin01"},
            New EventoSeguridad() With {.EventoId = 2, .FechaHoraUtc = BaseUtc, .UsuarioEventos = "intruso"}}
        Dim ventanas = Detectores.FiltrarElevacionDePrivilegios(eventos, admin)
        Assert.AreEqual(1, ventanas.Count)
        Assert.AreEqual("intruso", ventanas(0).UsuarioEventos)
    End Sub

    ' ==================== Regla 5: reincidencia ====================

    <TestMethod>
    Public Sub Reincidencia_ReutilizaUmbralDeVentana()
        Dim eventos = Enumerable.Range(0, 5).Select(Function(i) Fallo("u1", i, i + 1)).ToList()
        Dim ventanas = Detectores.AgruparReincidencia(eventos, 10, 1)
        Assert.AreEqual(1, ventanas.Count)
    End Sub
End Class
