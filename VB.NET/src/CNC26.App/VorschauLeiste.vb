Imports CNC26.Core
' Bildschirmvorschau und Bedienelemente für die Automatik.
Public Class VorschauLeiste
    Inherits ToolStrip
    Public Event FolgeWunsch(Aktion As String)
    Public Event AnsichtBearbeiten(Aktiv As Boolean)
    Public ReadOnly Property Werkzeuge As New ToolStrip With {.Dock = DockStyle.Fill, .GripStyle = ToolStripGripStyle.Hidden, .LayoutStyle = ToolStripLayoutStyle.Table, .CanOverflow = False, .ShowItemToolTips = True}
    Private ReadOnly FolgeButtons As New List(Of ToolStripButton)
    Public Sub FolgeMarkieren(Aktiv As Boolean)
        For Each B In FolgeButtons
            B.Visible = Aktiv
        Next
        For Each B In EditButtons
            B.Visible = False
        Next
    End Sub
    Public Event BedienWunsch()
    Public Event AutoWunsch(Start As Boolean)
    Public Event AutoPauseWunsch()
    Public Event BahnNeu()
    Public Event Position(Index As Integer, Anteil As Double)
    Public Event KonturenSichtbar(Sichtbar As Boolean)
    Public Event WerkzeugWunsch(Name As String)
    Public Event RasterWunsch(Sichtbar As Boolean)
    Private ReadOnly BtnRaster As New ToolStripButton("Raster") With {.CheckOnClick = True, .Checked = True, .ToolTipText = "Millimeterraster ein- oder ausblenden"}
    Public Sub RasterMarkieren(Sichtbar As Boolean)
        If BtnRaster.Checked <> Sichtbar Then BtnRaster.Checked = Sichtbar
    End Sub
    Private EditAn As Boolean
    Private ReadOnly EditButtons As New List(Of ToolStripButton)
    Public Sub EditSetzen(Aktiv As Boolean)
        RaiseEvent BahnNeu()
        EditAn = Aktiv
        RaiseEvent AnsichtBearbeiten(Aktiv)
        Anhalten()
        For Each Knopf In EditButtons
            Knopf.Visible = Aktiv
        Next
        StartFreigeben()
        BtnPause.Enabled = If(AutoAktiv, AutoPauseFrei, Aktiv AndAlso Not AutoModus)
        If Not Aktiv Then WerkzeugMarkieren("")
    End Sub
    Public Sub WerkzeugMarkieren(Name As String)
        For Each Knopf In EditButtons
            Knopf.Checked = Knopf.Text = Name
        Next
    End Sub
    Private ReadOnly BtnKontur As New ToolStripButton("Fräserkonturen") With {.CheckOnClick = True, .Checked = True, .ToolTipText = "Fräserkonturen ein-/ausblenden; Werkzeugkreis und Originalzeichnung bleiben sichtbar"}
    Private ReadOnly BtnFahrweg As New ToolStripButton("Wege ohne Fräsen") With {.CheckOnClick = True, .Checked = True, .ToolTipText = "Zeigt oder verbirgt die Wege, auf denen der Fräser angehoben von einer Kontur zur nächsten fährt."}
    Public Event FahrwegeSichtbar(Sichtbar As Boolean)
    Private ReadOnly Takt As New Timer With {.Interval = 25}
    Private ReadOnly Uhr As New Stopwatch()
    Private Const TippVorschau As String = "Zeigt die Fräsbahn am Bildschirm. Zum Fräsen Maschine → Automatik starten wählen."
    Private ReadOnly BtnStart As New ToolStripButton("Start") With {.ToolTipText = TippVorschau, .Enabled = False}
    Private ReadOnly BtnPause As New ToolStripButton("Pause") With {.ToolTipText = "Bildschirmvorschau anhalten", .Enabled = False}
    Private ReadOnly BtnStop As New ToolStripButton("Stopp") With {.ToolTipText = "Vorschau stoppen und zum Anfang zurücksetzen", .Enabled = False}
    Private ReadOnly Anzeige As New ToolStripLabel("Keine Vorschau geladen")
    Private Wege As New List(Of GerberLinie)
    Private AutoModus As Boolean, AutoAktiv As Boolean, AutoFrei As Boolean, ModusGezeigt As Boolean
    Private AutoPauseFrei As Boolean, AutoPause As Boolean, AutoRueck As Boolean
    Friend ReadOnly Property Bahn As IReadOnlyList(Of GerberLinie)
        Get
            Return Wege
        End Get
    End Property
    Friend Sub AutoSetzen(Maschine As Boolean, Aktiv As Boolean, Frei As Boolean, Optional PauseFrei As Boolean = False, Optional Pausiert As Boolean = False, Optional Rueckfahrt As Boolean = False)
        If ModusGezeigt AndAlso AutoModus = Maschine AndAlso AutoAktiv = Aktiv AndAlso AutoFrei = Frei AndAlso AutoPauseFrei = PauseFrei AndAlso AutoPause = Pausiert AndAlso AutoRueck = Rueckfahrt Then Return
        ModusGezeigt = True
        AutoModus = Maschine : AutoAktiv = Aktiv : AutoFrei = Frei
        AutoPauseFrei = PauseFrei : AutoPause = Pausiert : AutoRueck = Rueckfahrt
        BtnPause.Checked = Pausiert
        BtnPause.ToolTipText = If(AutoAktiv, If(Pausiert, "Pause beenden und Restweg fortsetzen", "Bewegung anhalten; Spindel bleibt eingeschaltet"), "Bildschirmvorschau anhalten")
        Anhalten()
        BtnStart.BackColor = If(AutoModus, Color.Firebrick, Color.RoyalBlue)
        BtnStart.ForeColor = Color.White
        BtnStart.ToolTipText = If(AutoModus, "Startet den Fräslauf mit Spindel. Die aktuelle X/Y-Position ist der Startpunkt der Bahn. Z-Null muss gesetzt sein.", TippVorschau)
        BtnStop.ToolTipText = If(AutoModus OrElse AutoAktiv, "Anhalten, Z anheben und zum Start zurückfahren; erneuter Stopp hält die Rückfahrt an", "Vorschau stoppen und zum Anfang zurücksetzen")
        StartFreigeben()
        Anzeige.Text = BereitText()
    End Sub
    Private Sub StartFreigeben()
        BtnStart.Enabled = Not AutoAktiv AndAlso If(AutoModus, AutoFrei AndAlso Wege.Count > 0, EditAn OrElse Wege.Count > 0)
        BtnStop.Enabled = AutoAktiv OrElse (Not AutoModus AndAlso (EditAn OrElse Wege.Count > 0))
    End Sub
    Private Function BereitText() As String
        If AutoAktiv AndAlso AutoRueck Then Return "Stopp · Z anheben und zum Start zurückfahren"
        If AutoAktiv AndAlso AutoPause Then Return "Pause · Bewegung angehalten"
        If AutoAktiv Then Return "Automatik läuft · XYZ und Spindel"
        If AutoModus AndAlso Wege.Count > 0 Then Return If(AutoFrei, "Automatik bereit · XYZ und Spindel", "Automatik wartet auf Freigabe")
        Return If(Wege.Count = 0, "Keine Vorschau geladen", $"Bildschirmvorschau bereit – {Tempo:0.##} mm/s")
    End Function
    Private Index As Integer
    Private Strecke As Double
    Private Tempo As Double = 25 ' Nur Darstellungstempo in mm/s, kein Maschinenvorschub.
    Public Sub TempoSetzen(Wert As Double)
        If Not Double.IsFinite(Wert) OrElse Wert < 0.1 OrElse Wert > 100 Then Throw New ArgumentException("Vorschautempo: 0,1 bis 100 mm/s.")
        If Tempo = Wert Then Return
        If Takt.Enabled Then Weiter()                                                               ' Verstrichene Zeit noch mit dem bisherigen Tempo abrechnen.
        Tempo = Wert
        If Not AutoModus AndAlso Not AutoAktiv AndAlso Wege.Count > 0 Then Anzeige.Text = $"Bildschirmvorschau – {Tempo:0.##} mm/s"
    End Sub
    Public Sub New()
        MyBase.New()
        Dock = DockStyle.Fill
        AutoSize = False
        GripStyle = ToolStripGripStyle.Hidden
        ShowItemToolTips = True
        ImageScalingSize = New Size(20, 20)
        Renderer = New ReliefRenderer()
        Items.AddRange({BtnKontur, BtnFahrweg, BtnRaster, New ToolStripSeparator(), Anzeige})
        Dim BtnEinpassen As New ToolStripButton("Gesamtansicht") With {.ToolTipText = "Passt alle Konturen in die Zeichenfläche ein. Bei leerer Zeichnung wird der Arbeitsbereich eingepasst. Mausrad zoomt."}
        AddHandler BtnEinpassen.Click, Sub() RaiseEvent EinpassenWunsch()
        Items.Insert(Items.IndexOf(Anzeige), BtnEinpassen)
        SymbolSetzen(BtnKontur, "Konturen", Color.Navy)
        SymbolSetzen(BtnFahrweg, "Leerfahrten", Color.Navy)
        SymbolSetzen(BtnRaster, "Raster", Color.DimGray)
        SymbolSetzen(BtnEinpassen, "Gesamtansicht", Color.Navy)
        AddHandler BtnRaster.CheckedChanged, Sub() RaiseEvent RasterWunsch(BtnRaster.Checked)
        For Each Titel As String In {"Linie", "Kreis", "Rechteck", "Haltesteg", "Kopieren", "Einfügen", "Gruppieren", "Gruppe auflösen", "Löschen", "Rückgängig"}
            Dim Knopf As New ToolStripButton(Titel) With {.Visible = False, .ToolTipText = If(Titel = "Kopieren", "Markierte Konturen kopieren und danach mit LM an die neue Position ziehen (Strg+C).", If(Titel = "Haltesteg", "Haltesteg mit LM auf eine Kontur setzen; Breite aus Einstellungen → Werkzeug. Rechtsklick entfernt einen Steg.", Titel & " zeichnen. Erneut drücken: Auswahlmodus. Escape beendet den Entwurf."))}
            AddHandler Knopf.Click, Sub() RaiseEvent WerkzeugWunsch(Knopf.Text)
            If Titel = "Gruppieren" Then Knopf.ToolTipText = "Markierte Konturen zu einer dauerhaft gespeicherten Werkstückgruppe zusammenfassen"
            If Titel = "Kopieren" Then Knopf.ToolTipText = "Markierte Konturen mit Haltestegen und Gruppen kopieren (Strg+C). Danach Strg+V oder die Auswahl ziehen."
            If Titel = "Einfügen" Then Knopf.ToolTipText = "Konturkopie mit Haltestegen einfügen (Strg+V), Maus positionieren und mit LM bestätigen. Escape bricht ab."
            If Titel = "Gruppe auflösen" Then Knopf.ToolTipText = "Markierte Werkstückgruppen dauerhaft in einzelne Konturen auflösen; Geometrie und Haltestege bleiben erhalten"
            If Titel = "Löschen" Then Knopf.ToolTipText = "Markierte Konturen vollständig löschen (Entf); mit Strg+Z wiederherstellen"
            If Titel = "Rückgängig" Then Knopf.ToolTipText = "Letzte Werkstückänderung einschließlich Haltestegen, Gruppen und Fräsfolge rückgängig machen (Strg+Z)"
            EditButtons.Add(Knopf)
            SymbolSetzen(Knopf, Titel, Color.Navy)
            Werkzeuge.Items.Add(Knopf)
        Next
        For Each Titel In {"Fräsfolge", "Automatisch: innen zuerst", "Fertig"}
            Dim Knopf As New ToolStripButton(Titel) With {.Visible = Titel = "Fräsfolge", .ToolTipText = If(Titel = "Fräsfolge", "Fräsreihenfolge tauschen: Nummer mit LM halten, auf eine andere Nummer ziehen und loslassen", Titel & " – Fräsreihenfolge")}
            AddHandler Knopf.Click, Sub() RaiseEvent FolgeWunsch(Knopf.Text)
            If Titel = "Automatisch: innen zuerst" Then Knopf.ToolTipText = "Werkstückgruppen nacheinander bearbeiten; innerhalb jeder Gruppe innen zuerst, äußeren Rahmen zuletzt. Ersetzt die manuelle Fräsfolge."
            If Titel <> "Fräsfolge" Then FolgeButtons.Add(Knopf)
            Werkzeuge.Items.Add(Knopf)
            If Titel = "Fräsfolge" Then SymbolSetzen(Knopf, "Fräsfolge", Color.Navy)
        Next
        For Each Knopf In Items.OfType(Of ToolStripButton)()
            Knopf.Margin = New Padding(2, 1, 2, 1) : Knopf.Padding = New Padding(5, 0, 5, 2)          ' Platz für Wölbung und Schatten.
        Next
        Werkzeuge.Renderer = New ReliefRenderer()
        DirectCast(Werkzeuge.LayoutSettings, TableLayoutSettings).ColumnCount = 2
        For Each Knopf In Werkzeuge.Items.OfType(Of ToolStripButton)()
            Knopf.AutoSize = False : Knopf.ImageAlign = ContentAlignment.MiddleLeft
            Knopf.TextImageRelation = TextImageRelation.ImageBeforeText
            Knopf.Margin = New Padding(3) : Knopf.Padding = New Padding(8, 0, 4, 2)
        Next
        AddHandler BtnKontur.CheckedChanged, Sub() RaiseEvent KonturenSichtbar(BtnKontur.Checked)
        AddHandler BtnFahrweg.CheckedChanged, Sub() RaiseEvent FahrwegeSichtbar(BtnFahrweg.Checked)
        AddHandler BtnStart.Click, Sub() Bedienen("Start")
        AddHandler BtnPause.Click, Sub() Bedienen("Pause")
        AddHandler BtnStop.Click, Sub() Bedienen("Stopp")
        AddHandler Takt.Tick, Sub() Weiter()
    End Sub
    ' Start, Pause und Stopp werden im Feld Steuerungen bedient; diese Einträge führen nur Zustand und Ablauf.
    Friend ReadOnly Property StartTaste As ToolStripButton
        Get
            Return BtnStart
        End Get
    End Property
    Friend ReadOnly Property PauseTaste As ToolStripButton
        Get
            Return BtnPause
        End Get
    End Property
    Friend ReadOnly Property StopTaste As ToolStripButton
        Get
            Return BtnStop
        End Get
    End Property
    Private Shared Sub SymbolSetzen(Knopf As ToolStripButton, Art As String, Farbe As Color)
        Knopf.Image = Symbole.Zeichnen(Art, Farbe)
        Knopf.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText
    End Sub
    Public Event EinpassenWunsch()
    Public Sub KonturenEinblenden()
        BtnKontur.Checked = True
    End Sub
    Public Sub Laden(Daten As List(Of GerberLinie))
        RaiseEvent BahnNeu()
        Wege = Daten
        Anzeige.ForeColor = SystemColors.ControlText
        Anzeige.ToolTipText = ""
        Zurueck()
        StartFreigeben()
    End Sub
    Public Sub FehlerAnzeigen(Grund As String)
        Anzeige.Text = "Vorschau gesperrt · siehe Diagnose"
        Anzeige.ForeColor = Color.Firebrick
        Anzeige.ToolTipText = Grund
    End Sub
    Public Sub StartAnfordern()
        If Not AutoModus AndAlso Not AutoAktiv AndAlso BtnStart.Enabled Then BtnStart.PerformClick()
    End Sub
    Private Sub Bedienen(Aktion As String)
        If AutoModus OrElse AutoAktiv Then
            If Aktion = "Pause" Then RaiseEvent AutoPauseWunsch()
            If Aktion = "Start" OrElse Aktion = "Stopp" Then RaiseEvent AutoWunsch(Aktion = "Start")
            Return
        End If
        RaiseEvent BedienWunsch()                                                                 ' Erst Entwurf abschließen und Vorschau neu berechnen.
        Select Case Aktion
            Case "Start" : Starten()
            Case "Pause" : Anhalten()
            Case "Stopp" : Zurueck()
        End Select
    End Sub
    Private Sub Starten()
        If Wege.Count = 0 OrElse EditAn Then Return
        If Index >= Wege.Count Then Zurueck()
        Uhr.Restart()
        Takt.Start()
        BtnStart.Enabled = False
        BtnPause.Enabled = True
    End Sub
    Private Sub Anhalten()
        Takt.Stop()
        Uhr.Stop()
        StartFreigeben()
        BtnPause.Enabled = If(AutoAktiv, AutoPauseFrei, EditAn AndAlso Not AutoModus)
    End Sub
    Private Sub Zurueck()
        Anhalten()
        Index = 0 : Strecke = 0
        Anzeige.Text = BereitText()
        RaiseEvent Position(If(Wege.Count = 0, -1, 0), 0)
    End Sub
    Private Sub Weiter()
        Strecke += Uhr.Elapsed.TotalSeconds * TEMPO
        Uhr.Restart()
        While Index < Wege.Count
            Dim Weg = Wege(Index)
            Dim Lang = Math.Sqrt((Weg.X2 - Weg.X1) ^ 2 + (Weg.Y2 - Weg.Y1) ^ 2)
            If Lang > 0 AndAlso Strecke < Lang Then
                RaiseEvent Position(Index, Strecke / Lang)
                Anzeige.Text = $"Vorschau {Index + 1}/{Wege.Count} – {If(Weg.Fraesen, "Fräsen", "Fahren")} – {Tempo:0.##} mm/s"
                Return
            End If
            Strecke -= Lang
            Index += 1
        End While
        Anhalten()
        RaiseEvent Position(Wege.Count - 1, 1)
        Anzeige.Text = "Bildschirmvorschau beendet"
    End Sub
    Protected Overrides Sub Dispose(Freigeben As Boolean)
        If Freigeben Then Takt.Dispose()
        MyBase.Dispose(Freigeben)
    End Sub
End Class
