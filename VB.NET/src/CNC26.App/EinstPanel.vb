Imports System.ComponentModel
Imports Microsoft.Win32
Imports CNC26.Core
Imports System.Text.Json
' Unterreiter bearbeiten denselben Datenstamm. Bestätigte Änderungen werden automatisch gespeichert.
Partial Public Class EinstPanel
    Inherits UserControl
    Public Event WerkzeugNeu(Durchmesser As Double)
    Public Event WerkzeugWegeNeu()
    Public Event AnsichtNeu(Daten As AnzeigeDaten)
    Public Event TempoNeu(Tempo As Double)
    Public Event FahrtNeu(Werte As FahrTempo)
    Public Event RahmenNeu(Breite As Double, Hoehe As Double, RasterMm As Double, RasterAn As Boolean)
    Public Event SpeicherHinweis(Text As String)
    Public Event SchliessenWunsch()
    Private ReadOnly GrundPfad As String
    Private ReadOnly RegFahrt As String
    Private ReadOnly GZahlen As New List(Of NumericUpDown)
    Friend ReadOnly FahrtLeiste As TableLayoutPanel = ReglerFeld()
    Private GrundFahrt As FahrTempo
    Private FahrtBindet As Boolean
    Private Daten As New Maschinendaten()
    Private GrundDurchmesser As Double = Daten.FraeserD, GrundTempo As Double = Daten.VorschauTempo
    Private Const REG_ANSICHT As String = "Software\Bork\CNC26\Ansicht"
    Private LetzDurchmesser As Double = 2
    Private ReadOnly Reiter As New TabControl With {.Dock = DockStyle.Fill, .Multiline = True}
    Private ReadOnly Felder As New List(Of PropertyGrid)
    Private ReadOnly Meldung As New Label With {.Dock = DockStyle.Fill, .Text = "Änderungen werden automatisch gespeichert. Esc führt zurück zur Zeichnung.", .AutoSize = True}
    Public Sub New(Optional Dateipfad As String = Nothing, Optional FahrtRegPfad As String = "Software\Bork\CNC26")
        GrundPfad = If(Dateipfad, GrundDaten.Dateipfad)
        RegFahrt = FahrtRegPfad
        Dock = DockStyle.Fill
        Dim Aufbau As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 3, .Padding = New Padding(8)}
        Aufbau.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        Aufbau.RowStyles.Add(New RowStyle(SizeType.Absolute, 40))
        Aufbau.RowStyles.Add(New RowStyle(SizeType.Absolute, 50))
        ReiterNeu("Kommunikation", "01 Kommunikation")
        ReiterNeu("Achsen", "02 Achsen")
        ReiterNeu("Arbeitsbereich", "08 Arbeitsbereich", BereichLeisteBauen())
        FahrtLeisteBauen()
        ZLeisteBauen()
        ReiterNeu("Spindel", "04 Spindel")
        ReiterNeu("Werkzeug", "05 Werkzeug")
        ReiterNeu("Darstellung", "")
        ReiterNeu("Vorschau", "07 Vorschau")
        EinstBinden()
        Aufbau.Controls.Add(Reiter, 0, 0)
        Dim Knopfleiste As New FlowLayoutPanel With {.Dock = DockStyle.Fill}
        Dim BtnSchliessen As New Button With {.Text = "Einstellungen schließen", .AutoSize = True}
        AddHandler BtnSchliessen.Click, Sub() RaiseEvent SchliessenWunsch()
        Knopfleiste.Controls.Add(BtnSchliessen)
        ChkZFragen.Checked = ZFragen
        AddHandler ChkZFragen.CheckedChanged, Sub() If ChkZFragen.Checked <> ZFragen Then ZFragen = ChkZFragen.Checked
        Knopfleiste.Controls.Add(ChkZFragen)
        Aufbau.Controls.Add(Knopfleiste, 0, 1)
        Aufbau.Controls.Add(Meldung, 0, 2)
        Controls.Add(Aufbau)
        ReiterLaden()
        StammLaden()
        FahrtGrundLaden()
        ZGrundLaden()
        AddHandler Reiter.SelectedIndexChanged, Sub() ReiterMerken()
    End Sub
    Private ReadOnly ChkZFragen As New CheckBox With {.Text = "Vor dem Fräsen ohne Z-Null nach der Z-Höhe fragen", .AutoSize = True, .Margin = New Padding(16, 7, 0, 0)}
    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Friend Property ZFragen As Boolean
        Get
            Return Merker("ZFragen", True)
        End Get
        Set(Wert As Boolean)
            Merken("ZFragen", Wert)
            ChkZFragen.Checked = Wert
        End Set
    End Property
    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Friend Property ZNachWechsel As Boolean                                                       ' Nach einem Werkzeugwechsel wird immer gefragt.
        Get
            Return Merker("ZNachWechsel", False)
        End Get
        Set(Wert As Boolean)
            Merken("ZNachWechsel", Wert)
        End Set
    End Property
    Private Function Merker(Name As String, Ersatz As Boolean) As Boolean
        Using Reg = Registry.CurrentUser.OpenSubKey(RegFahrt)
            Dim Wert = Reg?.GetValue(Name)
            Return If(TypeOf Wert Is Integer, CInt(Wert) <> 0, Ersatz)
        End Using
    End Function
    Private Sub Merken(Name As String, Wert As Boolean)
        Using Reg = Registry.CurrentUser.CreateSubKey(RegFahrt)
            Reg.SetValue(Name, If(Wert, 1, 0), RegistryValueKind.DWord)
        End Using
    End Sub
    Private ReadOnly GRegler As New List(Of Regler)
    Private Const ReglerStufe As Integer = 100                                                    ' Ein Schieberschritt = 100 Timerwerte.
    Friend Shared Function ReglerFeld() As TableLayoutPanel
        Dim Feld As New TableLayoutPanel With {.Dock = DockStyle.Fill, .AutoSize = True, .ColumnCount = 3, .Margin = New Padding(0)}
        Feld.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        Feld.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))                                 ' Feste Schieberbreite, kein Strecken im großen Fenster.
        Feld.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        Return Feld
    End Function
    Friend Shared Sub ReglerZeile(Feld As TableLayoutPanel, Name As String, Schieber As Regler, Wert As Control)
        Schieber.Anchor = AnchorStyles.Left
        Schieber.Width = 170
        Feld.Controls.Add(New Label With {.Text = Name, .AutoSize = True, .Anchor = AnchorStyles.Left})
        Feld.Controls.Add(Schieber)
        Feld.Controls.Add(Wert)
    End Sub
    Private Sub FahrtLeisteBauen()
        Dim Namen = {"G1 Leerfahrt", "G2 Fräsen XY", "G3 Zustellung Z"}
        For Index = 0 To Namen.Length - 1
            Dim Zahl As New NumericUpDown With {.Minimum = FahrTempo.Min, .Maximum = FahrTempo.Max, .Increment = ReglerStufe, .Width = 85, .AccessibleName = Namen(Index), .Anchor = AnchorStyles.Left}
            Dim Schieber As New Regler(FahrTempo.Min \ ReglerStufe, FahrTempo.Max \ ReglerStufe) With {.AccessibleName = Namen(Index)}
            ReglerZeile(FahrtLeiste, Namen(Index), Schieber, Zahl)
            GZahlen.Add(Zahl)
            PfeilRelief.Plastisch(Zahl)
            GRegler.Add(Schieber)
            ReglerKoppeln(Schieber, Zahl)
            AddHandler Zahl.ValueChanged, AddressOf FahrtGeaendert
        Next
    End Sub
    ' Beim Ziehen höchstens alle 250 ms übernehmen; die Zahl bleibt der gültige Wert.
    Private Sub ReglerKoppeln(Schieber As Regler, Zahl As NumericUpDown)
        Dim Uhr As New Timer With {.Interval = 250}, Folgt As Boolean
        AddHandler Uhr.Tick, Sub()
                                 Uhr.Stop()
                                 Zahl.Value = Math.Clamp(Schieber.Value * ReglerStufe, FahrTempo.Min, FahrTempo.Max)
                             End Sub
        AddHandler Schieber.ValueChanged, Sub()
                                              If Not Folgt AndAlso Not Uhr.Enabled Then Uhr.Start()
                                          End Sub
        AddHandler Zahl.ValueChanged, Sub()
                                          If Uhr.Enabled Then Return
                                          Folgt = True
                                          Schieber.Value = CInt(Zahl.Value) \ ReglerStufe
                                          Folgt = False
                                      End Sub
        AddHandler Disposed, Sub() Uhr.Dispose()
    End Sub
    Friend Sub LeistenMass(Mass As Single)
        For Each Schieber In GRegler
            Schieber.Size = New Size(CInt(170 * Mass), CInt(26 * Mass))
        Next
        For Each Zahl In GZahlen
            Zahl.Width = CInt(70 * Mass)
        Next
        ZTiefe.Width = CInt(70 * Mass) : ZHoehe.Width = ZTiefe.Width
    End Sub
    Private Sub FahrtGrundLaden()
        GrundFahrt = New FahrTempo()                                                              ' Ohne Registryeintrag mit 35000 beginnen.
        Try
            Using Reg = Registry.CurrentUser.OpenSubKey(RegFahrt)
                Dim Json = TryCast(Reg?.GetValue("Fahrwerte"), String)
                If Json IsNot Nothing Then
                    Dim Werte = JsonSerializer.Deserialize(Of FahrTempo)(Json)
                    If Werte IsNot Nothing AndAlso Werte.Gueltig(UShort.MaxValue) Then GrundFahrt = Werte
                End If
                If Json Is Nothing AndAlso GrundPfad = GrundDaten.Dateipfad Then FahrtGrundSpeichern()
            End Using
        Catch Fehler As Exception When TypeOf Fehler Is IO.IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is System.Security.SecurityException OrElse TypeOf Fehler Is JsonException
            Meldung.Text = "Geschwindigkeitsgrundwerte: " & Fehler.Message
        End Try
        ProjektFahrtSetzen(Nothing)
        GrundFahrt = FahrtLesen()
        Dim Geaendert = Daten.G1 <> GrundFahrt.G1 OrElse Daten.G2 <> GrundFahrt.G2 OrElse Daten.G3 <> GrundFahrt.G3
        Daten.G1 = GrundFahrt.G1 : Daten.G2 = GrundFahrt.G2 : Daten.G3 = GrundFahrt.G3
        If Geaendert AndAlso GrundPfad = GrundDaten.Dateipfad Then EinstSpeichern("Geschwindigkeitsgrundwerte")
    End Sub
    Private Sub FahrtGrundSpeichern()
        Using Reg = Registry.CurrentUser.CreateSubKey(RegFahrt)
            Reg.SetValue("Fahrwerte", JsonSerializer.Serialize(GrundFahrt), RegistryValueKind.String)
        End Using
    End Sub
    Public Sub ProjektFahrtSetzen(Werte As FahrTempo)
        Werte = If(Werte, GrundFahrt)
        FahrtBindet = True
        Try
            Dim Ladewerte = {Werte.G1, Werte.G2, Werte.G3}
            For Index = 0 To GZahlen.Count - 1
                GZahlen(Index).Value = Math.Clamp(Ladewerte(Index), FahrTempo.Min, FahrTempo.Max)
            Next
        Finally
            FahrtBindet = False
        End Try
    End Sub
    Public Function FahrtLesen() As FahrTempo
        Return New FahrTempo With {.G1 = CInt(GZahlen(0).Value), .G2 = CInt(GZahlen(1).Value), .G3 = CInt(GZahlen(2).Value)}
    End Function
    Private Sub FahrtGeaendert(Sender As Object, E As EventArgs)
        If FahrtBindet Then Return
        Dim Zahl = DirectCast(Sender, NumericUpDown)
        Select Case GZahlen.IndexOf(Zahl)
            Case 0 : GrundFahrt.G1 = CInt(Zahl.Value)
            Case 1 : GrundFahrt.G2 = CInt(Zahl.Value)
            Case 2 : GrundFahrt.G3 = CInt(Zahl.Value)
        End Select
        Try
            FahrtGrundSpeichern()
        Catch Fehler As Exception When TypeOf Fehler Is IO.IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is System.Security.SecurityException
            Meldung.Text = "Geschwindigkeitsgrundwerte NICHT gespeichert: " & Fehler.Message
            RaiseEvent SpeicherHinweis(Meldung.Text)
        End Try
        RaiseEvent FahrtNeu(FahrtLesen())
    End Sub
    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then FahrtLeiste.Dispose() : ZLeiste.Dispose()
        MyBase.Dispose(disposing)
    End Sub
    Private Sub ReiterLaden()
        Try
            Using Reg As RegistryKey = Registry.CurrentUser.OpenSubKey(REG_ANSICHT)
                Dim Titel As String = TryCast(Reg?.GetValue("EinstReiter"), String)
                For Each Seite As TabPage In Reiter.TabPages
                    If Seite.Text = Titel Then
                        Reiter.SelectedTab = Seite
                        Exit For
                    End If
                Next
            End Using
        Catch Fehler As Exception When TypeOf Fehler Is IO.IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is System.Security.SecurityException
            Meldung.Text = "Der zuletzt gewählte Einstellungsreiter konnte nicht geladen werden."
        End Try
    End Sub
    Private Sub ReiterMerken()
        If Reiter.SelectedTab Is Nothing Then Return
        Try
            Using Reg As RegistryKey = Registry.CurrentUser.CreateSubKey(REG_ANSICHT)
                Reg.SetValue("EinstReiter", Reiter.SelectedTab.Text, RegistryValueKind.String)           ' Namen statt Nummer speichern, damit die Reihenfolge geändert werden kann.
            End Using
        Catch Fehler As Exception When TypeOf Fehler Is IO.IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is System.Security.SecurityException
            Meldung.Text = "Der gewählte Einstellungsreiter konnte nicht gespeichert werden."
        End Try
    End Sub
    Private Sub ReiterNeu(Titel As String, Gruppe As String, Optional Kopf As Control = Nothing)
        Dim Seite As New TabPage(Titel)
        Dim Werte As New PropertyGrid With {.Dock = DockStyle.Fill, .ToolbarVisible = False, .PropertySort = PropertySort.NoSort, .Tag = Gruppe}
        If Gruppe <> "" Then Werte.BrowsableAttributes = New AttributeCollection(BrowsableAttribute.Yes, New CategoryAttribute(Gruppe))
        AddHandler Werte.PropertyValueChanged, Sub(Sender, E)
                                                       Select Case E.ChangedItem.PropertyDescriptor?.Name
                                                           Case NameOf(Maschinendaten.FraeserD) : GrundDurchmesser = Daten.FraeserD
                                                           Case NameOf(Maschinendaten.VorschauTempo) : GrundTempo = Daten.VorschauTempo
                                                       End Select
                                                       EinstSpeichern("Grundeinstellungen")
                                                       Werte.Refresh()
                                                       AnzeigeAkt()
                                                       If E.ChangedItem.PropertyDescriptor?.Name = NameOf(Maschinendaten.WerkzeugHub) OrElse E.ChangedItem.PropertyDescriptor?.Name = NameOf(Maschinendaten.WerkzeugAbsenkung) Then RaiseEvent WerkzeugWegeNeu()
                                                   End Sub
        If Gruppe = "08 Arbeitsbereich" Then BereichFelder = Werte
        Seite.Controls.Add(Werte)
        If Kopf IsNot Nothing Then Seite.Controls.Add(Kopf)
        Felder.Add(Werte)
        Reiter.TabPages.Add(Seite)
    End Sub
    Private Sub EinstBinden()
        For Each Werte In Felder
            Werte.SelectedObject = If(CStr(Werte.Tag) = "", CType(Daten.Anzeige, Object), Daten)       ' Farben direkt zeigen; andere Reiter nach Kategorie filtern.
        Next
    End Sub
    Private Sub AnzeigeAkt()
        RahmenMelden()
        RaiseEvent TempoNeu(Daten.VorschauTempo)
        RaiseEvent AnsichtNeu(Daten.Anzeige)
        If Daten.FraeserD <> LetzDurchmesser Then
            LetzDurchmesser = Daten.FraeserD
            RaiseEvent WerkzeugNeu(Daten.FraeserD)
        End If
    End Sub
    Public ReadOnly Property HandGkw As Integer
        Get
            Return Daten.HandGkw
        End Get
    End Property
    Public ReadOnly Property HandSchritte As Integer
        Get
            Return Daten.HandSchritte
        End Get
    End Property
    Friend Function AchsWerte() As (X As Double, Y As Double, UmkehrX As Boolean, UmkehrY As Boolean)
        Return (Daten.SchritteX, Daten.SchritteY, Daten.UmkehrX, Daten.UmkehrY)
    End Function
    Friend Function ZFaktor() As Double
        If Not Double.IsFinite(Daten.SchritteZ) OrElse Daten.SchritteZ <= 0 Then Throw New InvalidOperationException("Unter Einstellungen → Achsen Z in Schritte/mm eintragen.")
        Return If(Daten.UmkehrZ, -Daten.SchritteZ, Daten.SchritteZ)
    End Function
    Friend ReadOnly Property ZVerfahrweg As Double
        Get
            Return Daten.WegZ
        End Get
    End Property
    Friend ReadOnly Property SpindelVorlauf As Double
        Get
            Return Daten.Spindelanlauf
        End Get
    End Property
    Public Function StegVorgabe() As Double
        Return Daten.StegBreite
    End Function
    Public ReadOnly Property VerbPort As String
        Get
            Return Daten.Port
        End Get
    End Property
    Public ReadOnly Property VerbBaud As Integer
        Get
            Return Daten.Baudrate
        End Get
    End Property
    Public Sub VerbMerken(Port As String, Baudrate As Integer)
        Daten.Port = Port : Daten.Baudrate = Baudrate
        Felder.ForEach(Sub(Feld) Feld.Refresh())
        Meldung.Text = "Verwendete Schnittstelle übernommen."
    End Sub
    Public Function RasterWeite() As Double
        Return Daten.RasterMm
    End Function
    Public Sub RasterWeiteSetzen(Weite As Double)
        If Daten.RasterMm = Weite Then Return
        Daten.RasterMm = Weite
        EinstSpeichern("Raster")
        Felder.ForEach(Sub(Feld) Feld.Refresh())
        AnzeigeAkt()
    End Sub
    Public Sub Aktualisieren()
        AnzeigeAkt()
    End Sub
    Public Sub RasterSetzen(Sichtbar As Boolean)
        If Daten.RasterAn = Sichtbar Then Return
        Daten.RasterAn = Sichtbar
        EinstSpeichern("Raster")
        Felder.ForEach(Sub(Feld) Feld.Refresh())
        AnzeigeAkt()
    End Sub
    Private Sub StammLaden()
        Try
            If Not IO.File.Exists(GrundPfad) AndAlso GrundPfad = GrundDaten.Dateipfad AndAlso IO.File.Exists(GrundDaten.AltPfad) Then GrundDaten.Speichern(GrundDaten.Laden(GrundDaten.AltPfad), GrundPfad)   ' Alte Datei neben der Programmdatei einmalig übernehmen.
            If IO.File.Exists(GrundPfad) Then
                Daten = GrundDaten.Laden(GrundPfad)
            Else
                If GrundPfad <> GrundDaten.Dateipfad Then Return
                Using Reg As RegistryKey = Registry.CurrentUser.OpenSubKey(REG_ANSICHT)
                    Dim Stamm As String = TryCast(Reg?.GetValue("DatenPfad"), String)
                    If String.IsNullOrWhiteSpace(Stamm) Then Stamm = "HKEY_CURRENT_USER\Software\Bork\CNC26"
                    Using Alt As RegistryKey = Registry.CurrentUser.OpenSubKey(Stamm.Substring("HKEY_CURRENT_USER\".Length))
                        If Alt?.GetValue("CNC26.Maschinenstamm.V1") Is Nothing Then Return
                    End Using
                    Daten = RegistryDaten.Laden(Stamm)
                    GrundDaten.Speichern(Daten, GrundPfad)                                            ' Vorhandenen Datenstamm einmalig übernehmen.
                End Using
            End If
            GeladenBinden()
        Catch Fehler As Exception When TypeOf Fehler Is ArgumentException OrElse TypeOf Fehler Is IO.IOException OrElse TypeOf Fehler Is IO.InvalidDataException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is System.Security.SecurityException OrElse TypeOf Fehler Is System.Text.Json.JsonException
            Meldung.Text = "Einstellungsstamm nicht geladen: " & Fehler.Message
        End Try
    End Sub
    Public Sub ProjektWerte(Durchmesser As Double, Tempo As Double)
        Daten.FraeserD = Durchmesser
        Daten.VorschauTempo = Tempo
        EinstBinden()
        AnzeigeAkt()
    End Sub
    Private Sub GeladenBinden()
        GrundDurchmesser = Daten.FraeserD : GrundTempo = Daten.VorschauTempo
        EinstBinden()
    End Sub
    Private Sub EinstSpeichern(Titel As String)
        Dim Durchmesser = Daten.FraeserD, Tempo = Daten.VorschauTempo
        Try
            Daten.FraeserD = GrundDurchmesser : Daten.VorschauTempo = GrundTempo                         ' Werkstückwerte nur bei bewusster Änderung als Grundwerte speichern.
            GrundDaten.Speichern(Daten, GrundPfad)
            Meldung.Text = Titel & " automatisch gespeichert."
        Catch Fehler As Exception When TypeOf Fehler Is IO.IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is System.Security.SecurityException OrElse TypeOf Fehler Is ArgumentException
            Meldung.Text = Titel & " NICHT gespeichert: " & Fehler.Message
        Finally
            Daten.FraeserD = Durchmesser : Daten.VorschauTempo = Tempo
        End Try
        RaiseEvent SpeicherHinweis(Meldung.Text)
    End Sub
End Class
