Partial Public Class Form1
    Private ReadOnly Bild As New ZeichenFeld()
    Private ReadOnly Vorschau As New VorschauLeiste()
    Private ReadOnly Seiten As New List(Of Panel)
    Private ReadOnly MenuSeiten As New List(Of ToolStripMenuItem)
    Private ReadOnly MenuEdit As New ToolStripMenuItem("&Bearbeiten") With {.CheckOnClick = True, .ToolTipText = "Bearbeitungsmodus ein- oder ausschalten. Hier zeigt die Starttaste nur die Bildschirmvorschau."}
    Private ReadOnly Diagnose As New TextBox With {.Multiline = True, .ReadOnly = True, .Dock = DockStyle.Fill, .ScrollBars = ScrollBars.Vertical, .MaxLength = Integer.MaxValue}
    Private ReadOnly UiThread As Integer = Environment.CurrentManagedThreadId
    Private Konturen As New List(Of CNC26.Core.KonturDaten)
    Private Soll As New List(Of CNC26.Core.GerberLinie)
    Private FraeserD As Double = 2
    Private ReadOnly Quelldaten As New TextBox With {.Multiline = True, .ReadOnly = True, .Dock = DockStyle.Fill, .ScrollBars = ScrollBars.Both, .WordWrap = False}
    Private ReadOnly StdDatei As New ToolStripStatusLabel("Keine Datei geladen")
    Private ReadOnly StdVersion As New ToolStripStatusLabel("VB-Stand " & IO.File.GetLastWriteTime(ProgrammDatei()).ToString("dd.MM.yyyy HH:mm")) With {.BorderSides = ToolStripStatusLabelBorderSides.Left, .ToolTipText = "Zeitpunkt, zu dem dieses Programm gebaut wurde."}
    Private OrigDaten As Byte() = Array.Empty(Of Byte)() ' Unveränderte Quelldatei für den späteren Import erhalten.
    Private LetzOrdner As String = ""
    ' In der Einzel-Exe hat die Baugruppe keinen Dateipfad; dann zählt die Programmdatei.
    Private Shared Function ProgrammDatei() As String
        Dim Ort = Reflection.Assembly.GetExecutingAssembly().Location
        Return If(Ort = "", Environment.ProcessPath, Ort)
    End Function
    Public Sub New()
        Me.New(New MaschinenVerb())
    End Sub
    Public Sub New(Manager As MaschinenVerb)
        Verbindung = Manager
        InitializeComponent()
        VerbEinrichten()
        Text = "CNC26 – Werkstückbearbeitung"
        Icon = New Icon(GetType(Form1).Assembly.GetManifestResourceStream("CNC26.Symbol"))
        MinimumSize = New Size(960, 640)
        Size = New Size(1280, 800)
        StartPosition = FormStartPosition.CenterScreen
        Dim StdMenu As New MenuStrip With {.ShowItemToolTips = True}
        Dim MenuDatei As New ToolStripMenuItem("&Datei")
        MenuDatei.DropDown.ShowItemToolTips = True
        MenuDatei.DropDownItems.Add(New ToolStripMenuItem("Neu", Nothing, AddressOf WerkstueckNeu) With {.ShortcutKeys = Keys.Control Or Keys.N})
        Dim GerberAuf As New ToolStripMenuItem("Gerber importieren …", Nothing, AddressOf GerberLaden) With {.ShortcutKeys = Keys.Control Or Keys.O, .ToolTipText = "Öffnet eine Gerber-Fräsdatei. Speichere das Werkstück anschließend mit Strg+S als CNC26-Projekt."}
        MenuDatei.DropDownItems.Add(GerberAuf)
        MenuDatei.DropDownItems.Add(New ToolStripMenuItem("PLT-Datei öffnen … (später)") With {.Enabled = False})
        MenuDatei.DropDownItems.Add("Projekt öffnen …", Nothing, AddressOf ProjektOeffnen)
        MenuDatei.DropDownItems.Add(New ToolStripMenuItem("Projekt speichern …", Nothing, Sub() ManuellSpeichern()) With {.ShortcutKeys = Keys.Control Or Keys.S, .ToolTipText = "Speichert das Werkstück. Beim ersten Speichern wählst du Name und Ordner für die .cncdb-Datei."})
        MenuDatei.DropDownItems.Add(New ToolStripMenuItem("Projekt speichern unter …", Nothing, Sub() ManuellSpeichern(True)) With {.ToolTipText = "Speichert eine neue Projektdatei. Für ältere .cnc26-Projekte wird .cncdb vorgeschlagen."})
        SendenEinrichten(MenuDatei)
        Dim MenuMasch As New ToolStripMenuItem("&Maschine")
        MenuMasch.DropDown.ShowItemToolTips = True
        MenuMasch.DropDownItems.Add(MenuVerb)
        MenuMasch.DropDownItems.Add(MenuTrennen)
        MenuMasch.DropDownItems.Add(MenuAuto)
        Dim MenuHilfe As New ToolStripMenuItem("&Hilfe")
        MenuHilfe.DropDownItems.Add(New ToolStripMenuItem("Fragen und Antworten …", Nothing, Sub() HilfeOeffnen()) With {.ShortcutKeys = Keys.F1})
        MenuHilfe.DropDownItems.Add("Über CNC26", Nothing, Sub() MessageBox.Show(Me, "CNC26" & vbCrLf & "Phase 1 – Hauptbedienoberfläche" & vbCrLf & "Pflichtenheft V1.0 vom 25.10.2026", "Über CNC26", MessageBoxButtons.OK, MessageBoxIcon.Information))
        StdMenu.Items.AddRange({MenuDatei, MenuMasch})
        For Each Titel In {"Fräsen", "Quelldaten", "Einstellungen"}
            Dim Nummer = MenuSeiten.Count
            Dim Eintrag As New ToolStripMenuItem(Titel)
            If Titel = "Fräsen" Then Eintrag.ToolTipText = "Beendet die Bearbeitung und wechselt zur Maschinenansicht mit dem roten Startknopf."
            AddHandler Eintrag.Click, Sub()
                                          If Bild.FolgeAktiv OrElse (Nummer = 0 AndAlso MenuEdit.Checked) Then EntwurfFertig()
                                          SeiteZeigen(Nummer)
                                      End Sub
            MenuSeiten.Add(Eintrag)
            StdMenu.Items.Add(Eintrag)
            If Titel = "Fräsen" Then StdMenu.Items.Add(MenuEdit)
        Next
        AddHandler MenuEdit.CheckedChanged, Sub()
                                               MenuEdit.BackColor = If(MenuEdit.Checked, Color.FromArgb(255, 190, 90), StdMenu.BackColor)
                                               MenuSeiten(0).Checked = Seiten.Count > 0 AndAlso Seiten(0).Visible AndAlso Not MenuEdit.Checked
                                           End Sub
        AddHandler MenuEdit.Click, Sub()
                                      FolgeAktion("Abbrechen")
                                      SeiteZeigen(0)
                                      Vorschau.EditSetzen(MenuEdit.Checked)
                                      Bild.EditSetzen(MenuEdit.Checked)
                                      DiagnoseEintrag(If(MenuEdit.Checked, "Bearbeiten: Werkzeug rechts wählen oder Kontur zum Verschieben anklicken.", "Bearbeiten beendet."))
                                  End Sub
        Dim MenuEnde As New ToolStripMenuItem("CNC26 &beenden", Nothing, Sub() Close())
        StdMenu.Items.AddRange({MenuHilfe, BtnSignal, MenuEnde})
        StdMenu.BackColor = Color.Gainsboro
        StdMenu.ForeColor = Color.Navy
        MainMenuStrip = StdMenu
        Dim StdStatus As New StatusStrip With {.ShowItemToolTips = True, .BackColor = FarbeLeiste}
        StdStatus.Items.Add(StdVerb)
        StdStatus.Items.Add(StdMaus)
        StdStatus.Items.Add(StdRaster)
        StdStatus.Items.Add(StdMass)
        StdDatei.Spring = True
        StdDatei.TextAlign = ContentAlignment.MiddleRight
        StdStatus.Items.Add(StdDatei)
        StdStatus.Items.Add(StdVersion)
        Dim Zeichenfeld As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White}
        Dim Zeichnung As New Panel With {.Dock = DockStyle.Fill}
        Zeichnung.Controls.Add(Bild)
        Dim Quelle As New Panel With {.Dock = DockStyle.Fill}
        Quelle.Controls.Add(Quelldaten)
        Dim Einst As New Panel With {.Dock = DockStyle.Fill}
        AddHandler EinstWerte.AnsichtNeu, AddressOf Bild.AnsichtSetzen
        AddHandler EinstWerte.RahmenNeu, AddressOf RahmenAkt
        AddHandler EinstWerte.SpeicherHinweis, Sub(Text) StdDatei.Text = Text
        AddHandler EinstWerte.SchliessenWunsch, AddressOf EinstSchliessen
        AddHandler EinstWerte.FahrtNeu, AddressOf FahrtGeaendert
        ZEinrichten()
        AddHandler EinstWerte.TempoNeu, Sub(Tempo)
                                           Vorschau.TempoSetzen(Tempo)
                                           If VorschauTempo = Tempo Then Return
                                           VorschauTempo = Tempo
                                           ProjektMerken()
                                       End Sub
        AddHandler EinstWerte.WerkzeugNeu, Sub(Durchmesser)
                                             FraeserD = Durchmesser
                                             PlanNeu()
                                             ProjektMerken()
                                         End Sub
        Einst.Controls.Add(EinstWerte)
        Seiten.AddRange({Zeichnung, Quelle, Einst})
        Zeichenfeld.Controls.AddRange({Zeichnung, Quelle, Einst})
        SeiteZeigen(0)
        SteuerungEinrichten()
        OberflaecheBauen(Zeichenfeld)
        AddHandler Vorschau.Position, AddressOf Bild.PositionSetzen
        AddHandler Vorschau.AutoWunsch, AddressOf AutoBedienen
        AddHandler Vorschau.AutoPauseWunsch, AddressOf AutoPauseBedienen
        AddHandler Verbindung.AutoBedienNeu, AddressOf AutoStatusNeu
        AddHandler Vorschau.BahnNeu, Sub()
                                         If Not JustageAktiv Then AutoAbbrechen()
                                     End Sub
        AddHandler Vorschau.FolgeWunsch, AddressOf FolgeAktion
        AddHandler Bild.FolgeNeu, AddressOf FolgeSpeichern
        AddHandler Bild.FolgeHinweis, Sub(Text)
                                         If Text.StartsWith("Hinweis:", StringComparison.Ordinal) Then
                                             StdDatei.Text &= " · " & Text
                                         Else
                                             StdDatei.Text = Text
                                         End If
                                     End Sub
        AddHandler Bild.FolgeAbbruch, Sub() FolgeAktion("Abbrechen")
        AddHandler Vorschau.BedienWunsch, Sub()
                                                 If MenuEdit.Checked OrElse Bild.FolgeAktiv Then EntwurfFertig()
                                             End Sub
        AddHandler Bild.StartWunsch, AddressOf Vorschau.StartAnfordern
        AddHandler Vorschau.WerkzeugWunsch, Sub(Name)
                                                  If Name = "Haltesteg" Then
                                                      Bild.StegModusWechsel()
                                                  Else
                                                      Bild.WerkzeugWahl(Name)
                                                  End If
                                              End Sub
        AddHandler Bild.StegWunsch, AddressOf StegSetzen
        AddHandler Bild.StegEntfernen, AddressOf StegLoeschen
        AddHandler Bild.EditorModus, AddressOf Vorschau.WerkzeugMarkieren
        AddHandler Bild.EditorHinweis, AddressOf DiagnoseEintrag
        AddHandler Bild.ArbeitNeu, AddressOf ArbeitUebernehmen
        AddHandler Bild.LoeschWunsch, AddressOf KonturenLoeschen
        AddHandler Bild.RueckWunsch, AddressOf Rueckgaengig
        AddHandler Bild.KopieWunsch, AddressOf KonturenKopieren
        AddHandler Bild.EinfuegeWunsch, AddressOf KonturenEinfuegen
        AddHandler Bild.KopiePlatzieren, AddressOf KopieUebernehmen
        AddHandler Bild.GruppenWunsch, AddressOf GruppeAktion
        AddHandler Bild.SeitenMenu, AddressOf SeitenAuswahl
        AddHandler Vorschau.KonturenSichtbar, AddressOf Bild.KonturenZeigen
        AddHandler Vorschau.FahrwegeSichtbar, AddressOf Bild.FahrwegeZeigen
        AddHandler Vorschau.RasterWunsch, AddressOf EinstWerte.RasterSetzen
        AddHandler Vorschau.EinpassenWunsch, AddressOf Bild.AnsichtEinpassen
        AddHandler Bild.MausMass, AddressOf MausMasse
        DiagnoseEintrag("Bildschirmvorschau ohne Maschinenansteuerung.")
        Controls.Add(Aufbau)
        Controls.Add(StdStatus)
        Controls.Add(StdMenu)
        AddHandler Verbindung.Telegramm, AddressOf DiagnoseEintrag
        AddHandler Shown, AddressOf StartLaden
        AddHandler Shown, AddressOf VerbStart
        AddHandler Load, AddressOf FensterLaden
        AddHandler FormClosed, AddressOf FensterMerken
        AddHandler ResizeEnd, Sub() FensterMerken(Me, Nothing)                                   ' Auch nach Abbruch in Visual Studio erhalten.
        AddHandler FormClosing, AddressOf ProjektSchliessen
        If Not Verbindung.IstVerbunden Then EinstWerte.LetztenMessbereichLaden()
        EinstWerte.Aktualisieren()
        Verbindung.TempoVorgeben(EinstWerte.FahrtLesen())
        OhneMaschineEinrichten()
        RueckNeu()
        Skalieren()
    End Sub
    Private Sub EinstSchliessen()
        SeiteZeigen(0)
        Bild.Focus()
    End Sub
    Protected Overrides Function ProcessDialogKey(Taste As Keys) As Boolean
        If Taste = Keys.Escape AndAlso EinstWerte.Visible Then
            EinstSchliessen()
            Return True
        End If
        Return MyBase.ProcessDialogKey(Taste)
    End Function
    Private Sub SeiteZeigen(Nummer As Integer)
        If Nummer <> 0 AndAlso MenuEdit.Checked Then
            MenuEdit.Checked = False
            Bild.EditSetzen(False)
            Vorschau.EditSetzen(False)
        End If
        For I = 0 To Seiten.Count - 1
            Seiten(I).Visible = I = Nummer
            MenuSeiten(I).Checked = I = Nummer AndAlso Not (I = 0 AndAlso MenuEdit.Checked)
        Next
        Seiten(Nummer).BringToFront()
        AutoModusSetzen(Nummer = 0 AndAlso Not MenuEdit.Checked)
    End Sub
    Private Sub FensterLaden(Sender As Object, Ereignis As EventArgs)
        Try
            FensterDaten.Laden(Me)
        Catch Fehler As Exception When TypeOf Fehler Is IO.IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is System.Security.SecurityException OrElse TypeOf Fehler Is System.Text.Json.JsonException OrElse TypeOf Fehler Is ArgumentException
            StdDatei.Text = "Fensterposition konnte nicht wiederhergestellt werden"
        End Try
    End Sub
    Private Sub FensterMerken(Sender As Object, Ereignis As FormClosedEventArgs)
        Try
            FensterDaten.Speichern(Me)
        Catch Fehler As Exception When TypeOf Fehler Is IO.IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is System.Security.SecurityException
            MessageBox.Show("Die Fensterposition konnte nicht gespeichert werden." & vbCrLf & Fehler.Message, "CNC26", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub
    Private Sub GerberLaden(Sender As Object, Ereignis As EventArgs)
        Using DateiDialog = GerberDialog()
            DateiDialogDaten.OrdnerSetzen(DateiDialog, "GerberImport", LetzOrdner)
            If DateiDialog.ShowDialog(Me) <> DialogResult.OK Then Return
            DateiDialogDaten.OrdnerMerken(DateiDialog, "GerberImport")
            Try
                If Not DateiLaden(DateiDialog.FileName, True) Then Return
            Catch Fehler As Exception When TypeOf Fehler Is IO.IOException OrElse TypeOf Fehler Is IO.InvalidDataException OrElse TypeOf Fehler Is System.Text.Json.JsonException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is ArgumentException OrElse TypeOf Fehler Is System.Security.SecurityException
                MessageBox.Show(Me, "Die Datei konnte nicht geladen werden." & vbCrLf & Fehler.Message, "Gerber-Datei öffnen", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return
            End Try
        End Using
    End Sub
    Private Shared Function GerberDialog() As OpenFileDialog
        Return New OpenFileDialog With {.Title = "Gerber importieren", .Filter = "Gerber-Fräsdateien (*.mill)|*.mill|Weitere Gerber-Dateien (*.special*, *.gbr, *.ger, *.gerber, *.pho, *.art)|*.special*;*.gbr;*.ger;*.gerber;*.pho;*.art|Alle Dateien (*.*)|*.*", .CheckFileExists = True, .Multiselect = False, .RestoreDirectory = True}
    End Function
    Private Function DateiLaden(Pfad As String, Optional NurQuelle As Boolean = False) As Boolean
        EntwurfFertig()
        If Not WechselErlaubt() Then Return False
        EinstWerte.RasterSetzen(True)
        Vorschau.KonturenEinblenden()
        MenuEdit.Checked = False
        Vorschau.EditSetzen(False)
        Vorschau.Laden(New List(Of CNC26.Core.GerberLinie))                                           ' Laufende Vorschau vor einem Dateitausch beenden.
        If CNC26.Core.ProjektDatei.HatProjektendung(Pfad) Then
            ProjektLaden(Pfad)
            Return True
        End If
        If Not NurQuelle Then
            Dim Projekt = Pfad & CNC26.Core.ProjektDatei.Endung
            If Not IO.File.Exists(Projekt) Then Projekt = Pfad & CNC26.Core.ProjektDatei.AlteEndung
            If IO.File.Exists(Projekt) Then
                ProjektLaden(Projekt)
                Return True
            End If
        End If
        Dim Daten As Byte() = IO.File.ReadAllBytes(Pfad)
        Dim Inhalt As String = System.Text.Encoding.Latin1.GetString(Daten)
        OrigDaten = Daten
        Stand = New CNC26.Core.WerkstueckDaten With {.Format = "CNC26", .Version = 1, .Quelle = IO.Path.GetFullPath(Pfad), .QuelleUtc = IO.File.GetLastWriteTimeUtc(Pfad), .QuelleHash = CNC26.Core.ProjektDatei.Hash(Daten), .Original = Daten}
        ProjektPfad = "" : ProjektHash = "" : Ungesichert = True : SpeicherFehler = False
        EinstWerte.ProjektFahrtSetzen(Nothing)
        Stand.Fahrwerte = EinstWerte.FahrtLesen()
        ProjektZLaden(Nothing)
        Quelldaten.Text = Inhalt
        Quelldaten.Select(0, 0)
        LetzOrdner = IO.Path.GetDirectoryName(Pfad)
        ProjektTitelAkt()
        Konturen.Clear()
        ArbeitsGruppen.Clear()
        Bild.WerkGruppenSetzen(Konturen, ArbeitsGruppen)
        Bild.StegeSetzen(Konturen, Stand.Stege)
        Soll = New List(Of CNC26.Core.GerberLinie)
        Bild.OriginalSetzen(New List(Of CNC26.Core.GerberLinie))
        Bild.ArbeitsfeldEinpassen()
        Try
            Dim Linien = CNC26.Core.GerberLeser.Lesen(Inhalt), Luecken As Integer
            Soll = CNC26.Core.GerberVerbinder.Verbinden(Linien, FraeserD, Luecken)
            Bild.OriginalSetzen(Soll)
            Konturen = CNC26.Core.KonturPlan.Erkennen(Soll, ExakteEnden:=True)
            PlanNeu()
            If Luecken > 0 Then DiagnoseEintrag($"Gerber-Import: {Luecken} Lücke(n) bis {FraeserD:0.###} mm verbunden.")
            StdDatei.Text = "Gerber importiert: " & IO.Path.GetFileName(Pfad) & " · Als Projekt speichern mit Strg+S"
            SeiteZeigen(0)
        Catch Fehler As IO.InvalidDataException
            Bild.Anzeigen(New List(Of CNC26.Core.GerberLinie), Fehler.Message)
            Vorschau.FehlerAnzeigen(Fehler.Message)
            StdDatei.Text = "Zeichnung nicht dargestellt: " & Fehler.Message
            DiagnoseEintrag(Fehler.Message)
            SeiteZeigen(1)
        End Try
        RueckNeu()
        FahrtwerteNachLaden()
        Return True
    End Function
    Private Sub ArbeitUebernehmen(Daten As List(Of CNC26.Core.GerberLinie))
        If Not LadeAkt Then
            Try
                CNC26.Core.ArbeitsRahmen.Pruefen(Daten.Where(Function(L) L.Fraesen), ArbeitsX, ArbeitsY)
            Catch Fehler As IO.InvalidDataException
                DiagnoseEintrag("Änderung nicht übernommen: " & Fehler.Message)
                If Visible Then MessageBox.Show(Me, "Die Änderung wurde zurückgesetzt." & vbCrLf & Fehler.Message, "Arbeitsbereich", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End Try
        End If
        Soll = Daten
        Vorschau.Laden(New List(Of CNC26.Core.GerberLinie))
        Bild.OriginalSetzen(Soll)
        Try
            Konturen = CNC26.Core.KonturPlan.Erkennen(Soll)
            If Not LadeAkt AndAlso Stand.Folge.Count > 0 Then
                Dim Erweitert = Stand.Folge.Concat(Konturen.Select(Function(K) K.Nummer).Where(Function(N) Not Stand.Folge.Contains(N))).Where(Function(N) Konturen.Any(Function(K) K.Nummer = N)).ToList()
                Stand.Folge = CNC26.Core.KonturPlan.FolgeKorrigieren(Konturen, Erweitert)
            End If
            PlanNeu()
        Catch Fehler As IO.InvalidDataException
            Konturen.Clear()
            Bild.Anzeigen(Soll.Where(Function(L) L.Fraesen).ToList(), "", True)
            Vorschau.FehlerAnzeigen(Fehler.Message)
            DiagnoseEintrag("Geometrie geändert; Vorschau gesperrt: " & Fehler.Message)
        End Try
        ProjektMerken()
    End Sub
    Private Sub SeitenMerken()
        Dim Nummer As Integer = -1, Anfang As Boolean = True
        For Each Linie In Soll
            If Not Linie.Fraesen Then
                Anfang = True
            Else
                If Anfang Then Nummer += 1
                Anfang = False
                If Nummer < Konturen.Count Then Linie.Korrektur = Konturen(Nummer).Seite
            End If
        Next
    End Sub
    Private Sub SeitenAuswahl(Nummer As Integer, LinienNr As Integer, Ort As Point)
        If Nummer < 0 OrElse Nummer >= Konturen.Count Then
            DiagnoseEintrag("Bearbeitungsseite erst nach gültiger Konturerkennung wählbar.")
            Return
        End If
        Dim Kontur = Konturen(Nummer)
        Dim Aktuell = Kontur.Seite
        If Aktuell = CNC26.Core.FraesSeite.Automatisch Then
            If Kontur.Geschlossen Then
                Aktuell = If(Kontur.Ebene Mod 2 = 0, CNC26.Core.FraesSeite.Aussen, CNC26.Core.FraesSeite.Innen)
            ElseIf Kontur.Punkte.Count = 2 Then
                Aktuell = CNC26.Core.FraesSeite.Mittig
            End If
        End If
        Dim Auswahl As New ContextMenuStrip()
        For Each Seite In {CNC26.Core.FraesSeite.Innen, CNC26.Core.FraesSeite.Aussen, CNC26.Core.FraesSeite.Mittig}
            Dim Ziel = Seite
            Dim Eintrag As New ToolStripMenuItem(If(Seite = CNC26.Core.FraesSeite.Innen, "Innen fräsen", If(Seite = CNC26.Core.FraesSeite.Aussen, "Außen fräsen", "Mittig fräsen"))) With {.Checked = Aktuell = Seite, .Enabled = Kontur.Geschlossen OrElse Seite = CNC26.Core.FraesSeite.Mittig}
            AddHandler Eintrag.Click, Sub()
                                         Kontur.Seite = Ziel
                                         SeitenMerken()
                                         PlanNeu()
                                         ProjektMerken()
                                     End Sub
            Auswahl.Items.Add(Eintrag)
        Next
        If LinienNr >= 0 AndAlso LinienNr < Soll.Count Then
            Dim Linie = Soll(LinienNr)
            Auswahl.Items.Add(New ToolStripSeparator())
            Auswahl.Items.Add(If(Linie.Inaktiv, "Linie aktivieren", "Linie deaktivieren"), Nothing, Sub() LinieUmstellen(Linie))
        End If
        AddHandler Auswahl.Closed, Sub() Bild.BeginInvoke(New Action(Sub() Auswahl.Dispose()))        ' Erst nach dem Klick-Ereignis freigeben.
        Auswahl.Show(Bild, Ort)
    End Sub
    Private Sub LinieUmstellen(Linie As CNC26.Core.GerberLinie)
        If Not Soll.Contains(Linie) Then Return
        Linie.Inaktiv = Not Linie.Inaktiv
        ArbeitUebernehmen(Soll)
        DiagnoseEintrag(If(Linie.Inaktiv, "Linie deaktiviert.", "Linie aktiviert."))
    End Sub
    Private Sub PlanNeu()
        Vorschau.Laden(New List(Of CNC26.Core.GerberLinie))
        Bild.WerkzeugSetzen(FraeserD)
        Bild.StegeSetzen(Konturen, Stand.Stege)
        WerkstueckMasse()
        If Konturen.Count = 0 Then
            ArbeitsGruppen.Clear()
            Bild.WerkGruppenSetzen(Konturen, ArbeitsGruppen)
            Bild.Anzeigen(New List(Of CNC26.Core.GerberLinie))
            Return
        End If
        Try
            GruppenAkt()
            CNC26.Core.ArbeitsRahmen.Pruefen(Soll.Where(Function(L) L.Fraesen), ArbeitsX, ArbeitsY)     ' Gerber-Trennsätze gehören nicht zur Werkstückgeometrie.
            Dim Folge = ArbeitsFolge()
            Dim Wege = CNC26.Core.KonturPlan.Berechnen(Konturen, FraeserD, Folge)
            Wege = CNC26.Core.StegPlan.Anwenden(Wege, Konturen, Folge, Stand.Stege, FraeserD)
            CNC26.Core.ArbeitsRahmen.Pruefen(Wege, ArbeitsX, ArbeitsY, FraeserD)
            Bild.Anzeigen(Wege)
            Vorschau.Laden(Wege)
            DiagnoseEintrag("Bearbeitungsseite unter Bearbeiten mit RM auf die Kontur ändern." & vbCrLf & String.Join(vbCrLf, Konturen.Select(Function(K) $"Kontur {K.Nummer}: {K.Erkannt}; {K.Meldung}")))
        Catch Fehler As IO.InvalidDataException
            Bild.Anzeigen(Soll.Where(Function(L) L.Fraesen).ToList(), "", True)
            Vorschau.FehlerAnzeigen(Fehler.Message)
            DiagnoseEintrag("Keine gültige korrigierte Vorschau: " & Fehler.Message)
        End Try
    End Sub
    Private Sub StartLaden(Sender As Object, Ereignis As EventArgs)
        Try
            Dim Pfad As String = StartLesen()
            If Pfad = "" Then Return
            If Not IO.File.Exists(Pfad) AndAlso String.Equals(IO.Path.GetExtension(Pfad), CNC26.Core.ProjektDatei.AlteEndung, StringComparison.OrdinalIgnoreCase) Then
                Dim Neu = IO.Path.ChangeExtension(Pfad, CNC26.Core.ProjektDatei.Endung)
                If IO.File.Exists(Neu) Then Pfad = Neu
            End If
            LetzOrdner = IO.Path.GetDirectoryName(Pfad)
            DateiLaden(Pfad)                                                                       ' Gleicher Ladeweg wie bei manueller Dateiauswahl.
        Catch Fehler As Exception When TypeOf Fehler Is IO.IOException OrElse TypeOf Fehler Is IO.InvalidDataException OrElse TypeOf Fehler Is System.Text.Json.JsonException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is ArgumentException OrElse TypeOf Fehler Is System.Security.SecurityException OrElse TypeOf Fehler Is NotSupportedException
            StdDatei.Text = "Letzte Datei nicht geladen"
            MessageBox.Show(Me, "Die zuletzt verwendete Datei konnte nicht geladen werden. Bitte wähle sie über Datei erneut aus." & vbCrLf & Fehler.Message, "Startdatei", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub
End Class
