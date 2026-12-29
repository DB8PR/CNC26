Imports CNC26.Core
' Maschinenrahmen gehört zu den Einstellungen, Werkstückgeometrie zur Koordinatendatei.
Partial Public Class Form1
    Private ArbeitsX As Double = 300, ArbeitsY As Double = 200
    Private ReadOnly StdMaus As New ToolStripStatusLabel("Maus X: –  Y: – mm") With {.ToolTipText = "Absolute Zeichnungskoordinaten in mm ab dem linken unteren Arbeitsbereichsnullpunkt"}
    Private ReadOnly StdMass As New ToolStripStatusLabel("B: 0  H: 0  L: 0 mm") With {.ToolTipText = "B: Breite in X; H: Höhe in Y; L: Fräsweglänge. Während des Zeichnens gelten die Entwurfsmaße, sonst die Auswahl oder das gesamte Werkstück."}
    Private Sub WerkstueckNeu(Sender As Object, Ereignis As EventArgs)
        EntwurfFertig()
        If Not WechselErlaubt() Then Return
        EinstWerte.RasterSetzen(True)
        Stand = New WerkstueckDaten With {.Format = "CNC26", .Version = 1}
        ProjektPfad = "" : ProjektHash = "" : Ungesichert = False : SpeicherFehler = False
        EinstWerte.ProjektFahrtSetzen(Nothing)
        Stand.Fahrwerte = EinstWerte.FahrtLesen()
        Verbindung.TempoVorgeben(Stand.Fahrwerte)
        ProjektZLaden(Nothing)
        OrigDaten = Array.Empty(Of Byte)()
        Soll = New List(Of GerberLinie)
        Konturen = New List(Of KonturDaten)
        Bild.StegeSetzen(Konturen, Stand.Stege)
        ArbeitsGruppen.Clear()
        Bild.WerkGruppenSetzen(Konturen, ArbeitsGruppen)
        Quelldaten.Clear()
        Vorschau.Laden(New List(Of GerberLinie))
        Bild.OriginalSetzen(Soll)
        Bild.Anzeigen(Soll)
        Bild.AnsichtEinpassen()
        MenuEdit.Checked = True
        SeiteZeigen(0)
        Vorschau.EditSetzen(True)
        Bild.EditSetzen(True)
        StdDatei.Text = "Neues Werkstück – frei zeichnen"
        StdMass.Text = "B: 0  H: 0  L: 0 mm"
        ProjektTitelAkt()
        DiagnoseEintrag($"Neues Werkstück: X 0…{ArbeitsX:0.###} mm, Y 0…{ArbeitsY:0.###} mm. Linie, Kreis oder Rechteck wählen.")
        RueckNeu()
    End Sub
    Private Sub RahmenAkt(Breite As Double, Hoehe As Double, RasterMm As Double, RasterAn As Boolean)
        Dim Neu = ArbeitsX <> Breite OrElse ArbeitsY <> Hoehe
        ArbeitsX = Breite : ArbeitsY = Hoehe
        Bild.RahmenSetzen(Breite, Hoehe, RasterMm, RasterAn)
        StdRaster.Text = $"Rastung: {RasterMm:0.###} mm · F5"
        Vorschau.RasterMarkieren(RasterAn)
        If Neu Then PlanNeu() : Skalieren()
    End Sub
    Private Sub MausMasse(X As Double, Y As Double, Breite As Double, Hoehe As Double, Laenge As Double)
        StdMaus.Text = $"Maus X: {X:0.00}  Y: {Y:0.00} mm"
        StdMass.Text = $"B: {Breite:0.00}  H: {Hoehe:0.00}  L: {Laenge:0.00} mm"
    End Sub
    Private Sub WerkstueckMasse()
        Dim Daten = Soll.Where(Function(W) W.Fraesen).ToList()
        If Daten.Count = 0 Then
            StdMass.Text = "B: 0  H: 0  L: 0 mm"
            Return
        End If
        Dim Breite = Daten.Max(Function(W) Math.Max(W.X1, W.X2)) - Daten.Min(Function(W) Math.Min(W.X1, W.X2))
        Dim Hoehe = Daten.Max(Function(W) Math.Max(W.Y1, W.Y2)) - Daten.Min(Function(W) Math.Min(W.Y1, W.Y2))
        Dim Laenge = Daten.Sum(Function(W) Math.Sqrt((W.X2 - W.X1) ^ 2 + (W.Y2 - W.Y1) ^ 2))
        StdMass.Text = $"B: {Breite:0.00}  H: {Hoehe:0.00}  L: {Laenge:0.00} mm"
    End Sub
End Class
