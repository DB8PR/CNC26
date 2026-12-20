Imports System.ComponentModel
Imports System.Text.Json
Imports Microsoft.Win32
' Maschinenstamm getrennt von Werkstückparametern und Firmware halten.
Public Class Maschinendaten
    Private BereichX As Double = 300, BereichY As Double = 200, Raster As Double = 10
    <Category("06 Darstellung"), DisplayName("Farben und Kontrast")>
    Public Property Anzeige As New AnzeigeDaten()
    Private Durchmesser As Double = 2
    Private Tempo As Double = 25
    Private TastSchritte As Integer = 50
    Private TastGkw As Integer = 50000
    <Category("02 Achsen"), DisplayName("Tastatur: Gkw"), Description("Timerladewert je Fahrauftrag, 30000 bis 63000. Höherer Wert bedeutet schneller; Vorgabe 50000. Keine Angabe in Hz oder mm/s.")>
    Public Property HandGkw As Integer
        Get
            Return TastGkw
        End Get
        Set(Wert As Integer)
            If Wert < 30000 OrElse Wert > 63000 Then Throw New ArgumentException("Tastatur-Gkw: 30000 bis 63000.")
            TastGkw = Wert
        End Set
    End Property
    <Category("02 Achsen"), DisplayName("Tastatur: Schritte je Tastendruck"), Description("Betrag der Motorschritte je Tastendruck, keine Millimeter. Das Vorzeichen folgt der Taste. Vorgabe 50; zulässig 1 bis 65535.")>
    Public Property HandSchritte As Integer
        Get
            Return TastSchritte
        End Get
        Set(Wert As Integer)
            If Wert < 1 OrElse Wert > 65535 Then Throw New ArgumentException("Tastatur: 1 bis 65535 Schritte je Tastendruck.")
            TastSchritte = Wert
        End Set
    End Property
    <Category("07 Vorschau"), DisplayName("Geschwindigkeit (mm/s)"), Description("Nur Bildschirmvorschau: 0,1 bis 100 mm/s. Kleinere Werte ergeben kleinere Positionssprünge.")>
    Public Property VorschauTempo As Double
        Get
            Return Tempo
        End Get
        Set(Wert As Double)
            If Not Double.IsFinite(Wert) OrElse Wert < 0.1 OrElse Wert > 100 Then Throw New ArgumentException("Vorschautempo: 0,1 bis 100 mm/s.")
            Tempo = Wert
        End Set
    End Property
    <Category("05 Werkzeug"), DisplayName("Fräserdurchmesser (mm)"), Description("Werkzeugdurchmesser für Radiuskorrektur und Breite der Frässpur.")>
    Public Property FraeserD As Double
        Get
            Return Durchmesser
        End Get
        Set(Wert As Double)
            If Not Double.IsFinite(Wert) OrElse Wert <= 0 Then Throw New ArgumentException("Der Fräserdurchmesser muss positiv und endlich sein.")
            Durchmesser = Wert
        End Set
    End Property
    <Category("01 Kommunikation"), DisplayName("COM-Port")>
    Public Property Port As String = ""
    <Category("01 Kommunikation"), DisplayName("Baudrate")>
    Public Property Baudrate As Integer = GerProtokoll.StdBaud
    <Category("02 Achsen"), DisplayName("X Schritte/mm"), Description("0 = noch nicht bestimmt.")>
    Public Property SchritteX As Double
    <Category("02 Achsen"), DisplayName("Y Schritte/mm"), Description("0 = noch nicht bestimmt.")>
    Public Property SchritteY As Double
    <Category("02 Achsen"), DisplayName("Z Schritte/mm"), Description("0 = noch nicht bestimmt.")>
    Public Property SchritteZ As Double
    <Category("02 Achsen"), DisplayName("X Richtung umkehren")>
    Public Property UmkehrX As Boolean
    <Category("02 Achsen"), DisplayName("Y Richtung umkehren")>
    Public Property UmkehrY As Boolean
    <Category("02 Achsen"), DisplayName("Z Richtung umkehren")>
    Public Property UmkehrZ As Boolean
    <Browsable(False)>
    Public Property WegX As Double
        Get
            Return BereichX
        End Get
        Set(Wert As Double)
            If Wert = 0 Then Wert = 300
            If Not Double.IsFinite(Wert) OrElse Wert < 1 OrElse Wert > 10000 Then Throw New ArgumentException("X-Arbeitsbereich: 1 bis 10000 mm.")
            BereichX = Wert
        End Set
    End Property
    <Browsable(False)>
    Public Property WegY As Double
        Get
            Return BereichY
        End Get
        Set(Wert As Double)
            If Wert = 0 Then Wert = 200
            If Not Double.IsFinite(Wert) OrElse Wert < 1 OrElse Wert > 10000 Then Throw New ArgumentException("Y-Arbeitsbereich: 1 bis 10000 mm.")
            BereichY = Wert
        End Set
    End Property
    Private MessX As String = "–", MessY As String = "–"
    <System.Text.Json.Serialization.JsonIgnore, Category("08 Arbeitsbereich"), DisplayName("X-Verfahrweg"), Description("Gemessener Verfahrweg. Über Verfahrbereich ermitteln aktualisieren.")>
    Public ReadOnly Property MesswegX As String
        Get
            Return MessX
        End Get
    End Property
    <System.Text.Json.Serialization.JsonIgnore, Category("08 Arbeitsbereich"), DisplayName("Y-Verfahrweg"), Description("Gemessener Verfahrweg. Über Verfahrbereich ermitteln aktualisieren.")>
    Public ReadOnly Property MesswegY As String
        Get
            Return MessY
        End Get
    End Property
    Friend Sub MesswegeSetzen(X As String, Y As String)
        MessX = X : MessY = Y
    End Sub
    Private WechselHub As Double = 25.0, WechselAb As Double = 20.0
    <Category("08 Arbeitsbereich"), DisplayName("Werkzeugwechsel · Höhe (mm)"), Description("Z-Hub im Eilgang G1 beim ersten Klick auf Werkzeugwechsel.")>
    Public Property WerkzeugHub As Double
        Get
            Return WechselHub
        End Get
        Set(Wert As Double)
            WechselHub = WechselwegPruefen(Wert)
        End Set
    End Property
    <Category("08 Arbeitsbereich"), DisplayName("Werkzeugwechsel · Abfahrt (mm)"), Description("Abwärtsweg im Eilgang G1 beim zweiten Klick. Beide Wege werden zu Beginn des Werkzeugwechsels übernommen.")>
    Public Property WerkzeugAbsenkung As Double
        Get
            Return WechselAb
        End Get
        Set(Wert As Double)
            WechselAb = WechselwegPruefen(Wert)
        End Set
    End Property
    Private Shared Function WechselwegPruefen(Wert As Double) As Double
        If Not Double.IsFinite(Wert) OrElse Wert < 0.1 OrElse Wert > CNC26.Core.ZWerte.AbstandMax Then Throw New ArgumentException("Werkzeugwechselweg: 0,1 bis 1000 mm.")
        Return Wert
    End Function
    <Category("08 Arbeitsbereich"), DisplayName("Rasterabstand (mm)")>
    Public Property RasterMm As Double
        Get
            Return Raster
        End Get
        Set(Wert As Double)
            If Not Double.IsFinite(Wert) OrElse Wert < 0.1 OrElse Wert > 1000 Then Throw New ArgumentException("Rasterabstand: 0,1 bis 1000 mm.")
            Raster = Wert
        End Set
    End Property
    <Category("08 Arbeitsbereich"), DisplayName("Raster anzeigen")>
    Public Property RasterAn As Boolean = True
    <Category("02 Achsen"), DisplayName("Z Verfahrbereich (mm)")>
    Public Property WegZ As Double
    <Category("03 Firmware-Geschwindigkeit"), DisplayName("G1 Leerfahrt"), Description("Timer-Vorgabe der Firmware, keine Angabe in mm/min.")>
    Public Property G1 As Integer = 35000
    <Category("03 Firmware-Geschwindigkeit"), DisplayName("G2 Fräsen XY")>
    Public Property G2 As Integer = 35000
    <Category("03 Firmware-Geschwindigkeit"), DisplayName("G3 Zustellung Z"), Description("Eintauchen ab Oberfläche; kleiner = langsamer. Werte unter 30000 erst ab Firmware 7.9.")>
    Public Property G3 As Integer = 35000
    <Category("04 Spindel"), DisplayName("Anlaufzeit (s)")>
    Public Property Spindelanlauf As Double
    <Category("04 Spindel"), DisplayName("Abschaltung ab Leerfahrt (s)"), Description("0 = automatische Abschaltung aus.")>
    Public Property Abschaltzeit As Double
    <Category("04 Spindel"), DisplayName("Motorüberwachung erforderlich"), Description("Die vorliegende Firmware liefert noch keine Motorlaufrückmeldung.")>
    Public Property Motorueberwachung As Boolean
    Private StegMass As Double = 2
    <Category("05 Werkzeug"), DisplayName("Fräsunterbrechung"), Description("Vorgabe für neue Haltestege: halber oder ganzer Fräserdurchmesser oder freie Breite.")>
    Public Property StegWahl As StegArt = StegArt.Ganz
    <Category("05 Werkzeug"), DisplayName("Freie Unterbrechung (mm)"), Description("Nur bei Frei wählbar wirksam. Gewünschte Materialbreite des Haltestegs. Die Überfahrt wird zusätzlich um den Fräserdurchmesser verlängert; an Kurven und Ecken ist die Restform geometrieabhängig.")>
    Public Property StegFrei As Double
        Get
            Return StegMass
        End Get
        Set(Wert As Double)
            If Not Double.IsFinite(Wert) OrElse Wert <= 0 OrElse Wert > 100 Then Throw New ArgumentException("Freie Unterbrechung: größer 0 bis 100 mm.")
            StegMass = Wert
        End Set
    End Property
    <System.Text.Json.Serialization.JsonIgnore, Category("05 Werkzeug"), DisplayName("Wirksame Unterbrechung (mm)"), Description("Berechnete Vorgabe für neue Haltestege. Noch keine Z-Steuerung.")>
    Public ReadOnly Property StegBreite As Double
        Get
            Return If(StegWahl = StegArt.Frei, StegFrei, FraeserD * If(StegWahl = StegArt.Halb, 0.5, 1))
        End Get
    End Property
    Public Sub Pruefen()
        If Not [Enum].IsDefined(StegWahl) Then Throw New ArgumentException("Ungültige Auswahl der Fräsunterbrechung.")
        If Anzeige Is Nothing Then Throw New ArgumentException("Farbeinstellungen fehlen.")
        Anzeige.Pruefen()
        If Baudrate <= 0 Then Throw New ArgumentException("Die Baudrate muss positiv sein.")
        For Each Wert In {SchritteX, SchritteY, SchritteZ, WegX, WegY, WegZ, Spindelanlauf, Abschaltzeit}
            If Not Double.IsFinite(Wert) OrElse Wert < 0 Then Throw New ArgumentException("Maschinenwerte müssen endlich und mindestens 0 sein.")
        Next
        For Each Wert In {G1, G2, G3}
            If Wert < CNC26.Core.FahrTempo.Min OrElse Wert > 65535 Then Throw New ArgumentException($"G-Werte müssen innerhalb der Firmware-Grenzen {CNC26.Core.FahrTempo.Min} bis 65535 liegen.")
        Next
    End Sub
End Class
Public NotInheritable Class RegistryDaten
    Private Sub New()
    End Sub
    Private Shared Function RegTeil(Pfad As String) As String
        Const REG_ANFANG As String = "HKEY_CURRENT_USER\Software\"
        If Not Pfad.StartsWith(REG_ANFANG, StringComparison.OrdinalIgnoreCase) OrElse Pfad.Length <= REG_ANFANG.Length Then Throw New ArgumentException("Bitte einen eigenen Schlüssel unter HKEY_CURRENT_USER\Software\ angeben.")
        Return Pfad.Substring("HKEY_CURRENT_USER\".Length)
    End Function
    Public Shared Sub Speichern(Pfad As String, Daten As Maschinendaten)
        Daten.Pruefen()
        Using Reg As RegistryKey = Registry.CurrentUser.CreateSubKey(RegTeil(Pfad))
            ' Version und Nutzdaten gemeinsam als ein Wert schreiben.
            Reg.SetValue("CNC26.Maschinenstamm.V1", JsonSerializer.Serialize(Daten), RegistryValueKind.String)
        End Using
    End Sub
    Public Shared Function Laden(Pfad As String) As Maschinendaten
        Using Reg As RegistryKey = Registry.CurrentUser.OpenSubKey(RegTeil(Pfad))
            Dim Json As String = TryCast(Reg?.GetValue("CNC26.Maschinenstamm.V1"), String)
            If Json Is Nothing Then Throw New IO.InvalidDataException("An diesem Pfad ist kein CNC26-Maschinenstamm V1 gespeichert.")
            Dim Daten As Maschinendaten = JsonSerializer.Deserialize(Of Maschinendaten)(Json)
            If Daten Is Nothing Then Throw New IO.InvalidDataException("Der Maschinenstamm ist leer.")
            Daten.Pruefen()
            Return Daten
        End Using
    End Function
End Class
