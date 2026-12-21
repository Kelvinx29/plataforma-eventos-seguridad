Imports System.Globalization
Imports lab_1.Entidades

Namespace BLL.Motor
    ''' <summary>Contexto de entrada para calcular el puntaje de riesgo de una alerta.</summary>
    Public Class ContextoRiesgo
        ''' <summary>Gravedades base (1-5) de los tipos de evento origen (se toma la máxima).</summary>
        Public Property GravedadesBase As List(Of Integer)
        ''' <summary>Sensibilidades (1-5) de los recursos accedidos; Nothing si el evento no tuvo recurso (se asume 1).</summary>
        Public Property SensibilidadesRecurso As List(Of Integer)
        ''' <summary>Eventos en la ventana de la alerta (frecuencia).</summary>
        Public Property ContadorEventos As Integer
        ''' <summary>Umbral de la regla que originó la alerta (referencia de frecuencia esperada).</summary>
        Public Property UmbralRegla As Integer
        ''' <summary>Incidentes previos (cualquier estado) del usuario — factor reincidencia.</summary>
        Public Property IncidentesPrevios As Integer
        ''' <summary>Incidentes Abierto/En análisis/Contenido del usuario.</summary>
        Public Property IncidentesAbiertos As Integer

        Public Sub New()
            GravedadesBase = New List(Of Integer)()
            SensibilidadesRecurso = New List(Of Integer)()
            UmbralRegla = 1
        End Sub
    End Class

    ''' <summary>Pesos y cortes del puntaje, leídos de dbo.ParametrosSistema (configurables).</summary>
    Public Class PesosRiesgo
        Public Property PesoGravedadMax As Integer = 25
        Public Property PesoFrecuenciaMax As Integer = 20
        Public Property PesoSensibilidadMax As Integer = 25
        Public Property PesoReincidenciaMax As Integer = 15
        Public Property PesoIncidentesAbiertosMax As Integer = 15
        ''' <summary>Cortes de nivel: 0-24 Bajo, 25-49 Medio, 50-74 Alto, 75-100 Crítico.</summary>
        Public Property NivelBajoMax As Integer = 24
        Public Property NivelMedioMax As Integer = 49
        Public Property NivelAltoMax As Integer = 74
    End Class

    ''' <summary>Resultado del cálculo con desglose por factor (para la UI y la BD).</summary>
    Public Class ResultadoRiesgo
        Public Property Puntaje As Integer
        Public Property Nivel As String
        ''' <summary>Desglose por factor para mostrar en barras: clave → puntos.</summary>
        Public Property Desglose As Dictionary(Of String, Integer)

        Public Sub New()
            Desglose = New Dictionary(Of String, Integer)(StringComparer.Ordinal)
        End Sub

        ''' <summary>JSON compacto persistido en Alertas.DesgloseFactores.</summary>
        Public Function DesgloseJson() As String
            Dim partes As New List(Of String)()
            For Each clave In Desglose.Keys.ToList()
                partes.Add("""" & clave & """:" & Desglose(clave).ToString(CultureInfo.InvariantCulture))
            Next
            partes.Add("""" & "Total" & """:" & Puntaje.ToString(CultureInfo.InvariantCulture))
            Return "{" & String.Join(",", partes) & "}"
        End Function
    End Class

    ''' <summary>
    ''' Calculadora de riesgo 0-100. JUSTIFICACIÓN DE PESOS (también visible en la UI):
    '''   Gravedad (0-25)        → qué tan severo es el tipo de evento (1-5 → 5/5 del peso).
    '''   Frecuencia (0-20)      → cuántos eventos hay en la ventana; lineal hasta el DOBLE
    '''                            del umbral de la regla (a partir de ahí satura).
    '''   Sensibilidad (0-25)    → qué tan crítico es el recurso (1-5); sin recurso = 1.
    '''   Reincidencia (0-15)    → 0..3+ incidentes previos del usuario (satura en 3).
    '''   Incidentes abiertos (0-15) → 0..2+ incidentes pendientes (satura en 2).
    ''' Cortes (parametrizados en BD): 0-24 Bajo | 25-49 Medio | 50-74 Alto | 75-100 Crítico.
    ''' Nivel = INDICADOR PARA ANÁLISIS HUMANO, nunca determinación de fraude.
    ''' </summary>
    Public NotInheritable Class CalculadoraRiesgo
        Private Sub New()
        End Sub

        Public Shared Function Calcular(ctx As ContextoRiesgo, pesos As PesosRiesgo) As ResultadoRiesgo
            If ctx Is Nothing Then Throw New ArgumentNullException(NameOf(ctx))
            If pesos Is Nothing Then pesos = New PesosRiesgo()

            ' --- Gravedad (0-25): máxima gravedad base escalada al peso configurado. ---
            Dim gravedadMax As Integer = If(ctx.GravedadesBase.Count > 0, ctx.GravedadesBase.Max(), 1)
            gravedadMax = Math.Max(1, Math.Min(5, gravedadMax))
            Dim ptsGravedad As Integer = Redondear(gravedadMax / 5.0R * pesos.PesoGravedadMax)

            ' --- Frecuencia (0-20): lineal hasta 2×umbral, luego satura. ---
            Dim umbral As Integer = Math.Max(1, ctx.UmbralRegla)
            Dim ratioFrec As Double = Math.Min(1.0R, ctx.ContadorEventos / (2.0R * umbral))
            Dim ptsFrecuencia As Integer = Redondear(ratioFrec * pesos.PesoFrecuenciaMax)

            ' --- Sensibilidad (0-25): máxima sensibilidad de los recursos (sin recurso → 1). ---
            Dim sensMax As Integer = 1
            If ctx.SensibilidadesRecurso IsNot Nothing AndAlso ctx.SensibilidadesRecurso.Count > 0 Then
                sensMax = Math.Max(1, Math.Min(5, ctx.SensibilidadesRecurso.Max()))
            End If
            Dim ptsSensibilidad As Integer = Redondear(sensMax / 5.0R * pesos.PesoSensibilidadMax)

            ' --- Reincidencia (0-15): satura en 3 incidentes previos. ---
            Dim ratioReinc As Double = Math.Min(1.0R, ctx.IncidentesPrevios / 3.0R)
            Dim ptsReincidencia As Integer = Redondear(ratioReinc * pesos.PesoReincidenciaMax)

            ' --- Incidentes abiertos (0-15): satura en 2 pendientes. ---
            Dim ratioAbiertos As Double = Math.Min(1.0R, ctx.IncidentesAbiertos / 2.0R)
            Dim ptsAbiertos As Integer = Redondear(ratioAbiertos * pesos.PesoIncidentesAbiertosMax)

            Dim total As Integer = ptsGravedad + ptsFrecuencia + ptsSensibilidad +
                                   ptsReincidencia + ptsAbiertos
            total = Math.Max(0, Math.Min(100, total))

            Dim r As New ResultadoRiesgo() With {.Puntaje = total}
            r.Desglose("Gravedad") = ptsGravedad
            r.Desglose("Frecuencia") = ptsFrecuencia
            r.Desglose("Sensibilidad") = ptsSensibilidad
            r.Desglose("Reincidencia") = ptsReincidencia
            r.Desglose("Incidentes abiertos") = ptsAbiertos
            r.Nivel = NivelDesdePuntaje(total, pesos)
            Return r
        End Function

        ''' <summary>Conversión puntaje → nivel usando los cortes de BD.</summary>
        Public Shared Function NivelDesdePuntaje(puntaje As Integer, pesos As PesosRiesgo) As String
            If pesos Is Nothing Then pesos = New PesosRiesgo()
            If puntaje <= pesos.NivelBajoMax Then Return ConstantesDominio.NivelBajo
            If puntaje <= pesos.NivelMedioMax Then Return ConstantesDominio.NivelMedio
            If puntaje <= pesos.NivelAltoMax Then Return ConstantesDominio.NivelAlto
            Return ConstantesDominio.NivelCritico
        End Function

        Private Shared Function Redondear(valor As Double) As Integer
            Return CInt(Math.Round(valor, MidpointRounding.AwayFromZero))
        End Function
    End Class
End Namespace
