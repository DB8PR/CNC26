Imports System.ComponentModel
Imports System.Text.Json.Serialization
' Darstellungswerte sind unabhängig von Geometrie, Vorschub und Maschinenschritten.
<TypeConverter(GetType(ExpandableObjectConverter))>
Public Class LinienStil
    Private Farbton As Color = Color.Blue
    Private Staerke As Single = 2
    Private Deckung As Integer = 100
    Public Sub New()
    End Sub
    Public Sub New(Farbe As Color, Breite As Single)
        Farbton = Farbe : Staerke = Breite
    End Sub
    <JsonIgnore, DisplayName("Farbe"), Description("Linienfarbe über die Farbauswahl festlegen.")>
    Public Property Farbe As Color
        Get
            Return Farbton
        End Get
        Set(Wert As Color)
            Farbton = Color.FromArgb(255, Wert.R, Wert.G, Wert.B)
        End Set
    End Property
    <Browsable(False)>
    Public Property Farbwert As Integer
        Get
            Return Farbton.ToArgb()
        End Get
        Set(Wert As Integer)
            Farbe = Color.FromArgb(Wert)
        End Set
    End Property
    <DisplayName("Linienstärke (Pixel)")>
    Public Property Breite As Single
        Get
            Return Staerke
        End Get
        Set(Wert As Single)
            If Not Single.IsFinite(Wert) OrElse Wert < 0.5 OrElse Wert > 8 Then Throw New ArgumentException("Linienstärke: 0,5 bis 8 Pixel.")
            Staerke = Wert
        End Set
    End Property
    <DisplayName("Kontrast (%)"), Description("100 % = volle Farbe, kleinere Werte mischen die Linie mit dem Hintergrund.")>
    Public Property Kontrast As Integer
        Get
            Return Deckung
        End Get
        Set(Wert As Integer)
            If Wert < 10 OrElse Wert > 100 Then Throw New ArgumentException("Kontrast: 10 bis 100 %.")
            Deckung = Wert
        End Set
    End Property
    <DisplayName("Dunkle Einfassung"), Description("Zusätzliche dunkle Linie unter der gewählten Farbe für höhere Sichtbarkeit.")>
    Public Property Einfassung As Boolean
    Public Function Zeichenfarbe(Hintergrund As Color) As Color
        Dim Anteil = Kontrast / 100.0
        Return Color.FromArgb(CInt(Farbe.R * Anteil + Hintergrund.R * (1 - Anteil)), CInt(Farbe.G * Anteil + Hintergrund.G * (1 - Anteil)), CInt(Farbe.B * Anteil + Hintergrund.B * (1 - Anteil)))
    End Function
    Public Overrides Function ToString() As String
        Return $"{Farbe.R}/{Farbe.G}/{Farbe.B}, {Kontrast} %, {Breite:0.#} px"
    End Function
End Class
<TypeConverter(GetType(ExpandableObjectConverter))>
Public Class AnzeigeDaten
    Private RadSchritt As Integer = 3
    <DisplayName("Zoom-Schrittweite"), Description("-12 bis +12: Betrag bestimmt die Zoomstärke; negatives Vorzeichen kehrt die Scrollrichtung um. 3 entspricht 25 % je Rastung, 0 schaltet den Mausradzoom aus.")>
    Public Property ZoomSchritt As Integer
        Get
            Return RadSchritt
        End Get
        Set(Wert As Integer)
            If Wert < -12 OrElse Wert > 12 Then Throw New ArgumentException("Zoom-Schrittweite: -12 bis +12.")
            RadSchritt = Wert
        End Set
    End Property
    <DisplayName("Fahrweg")>
    Public Property Fahrweg As New LinienStil(Color.DeepSkyBlue, 2.2F)
    <DisplayName("Fräsweg ohne Maschine"), Description("Berechnete Bildschirmvorschau und Werkzeugspur.")>
    Public Property OhneMasch As New LinienStil(Color.Yellow, 1.8F) With {.Einfassung = True}
    <DisplayName("Fräsweg mit Maschine"), Description("Für die spätere, bestätigte Maschinenbearbeitung vorbereitet; derzeit kein Maschinenbetrieb.")>
    Public Property MitMasch As New LinienStil(Color.LimeGreen, 2.2F) With {.Einfassung = True}
    <DisplayName("Fräserkreis"), Description("Farbe und Linienstärke des bewegten Kreises mit dem eingestellten Fräserdurchmesser.")>
    Public Property Fraeser As New LinienStil(Color.Red, 3)
    <DisplayName("Sollkontur")>
    Public Property Soll As New LinienStil(Color.Blue, 1.8F)
    <JsonIgnore, DisplayName("Hintergrund")>
    Public Property Hintergrund As Color
        Get
            Return Color.FromArgb(HintergrundWert)
        End Get
        Set(Wert As Color)
            HintergrundWert = Color.FromArgb(255, Wert.R, Wert.G, Wert.B).ToArgb()
        End Set
    End Property
    <Browsable(False)>
    Public Property HintergrundWert As Integer = Color.FromArgb(185, 185, 185).ToArgb()
    Public Sub Pruefen()
        If Fahrweg Is Nothing OrElse OhneMasch Is Nothing OrElse MitMasch Is Nothing OrElse Fraeser Is Nothing OrElse Soll Is Nothing Then Throw New ArgumentException("Unvollständige Farbeinstellungen.")
    End Sub
    Public Overrides Function ToString() As String
        Return "Farbe, Kontrast und Linienstärke"
    End Function
End Class
