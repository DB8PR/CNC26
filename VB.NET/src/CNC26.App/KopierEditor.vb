Imports CNC26.Core
Imports System.Text.Json
Partial Public Class ZeichenFeld
    Public Event KopieWunsch(Nummern As List(Of Integer))
    Public Event EinfuegeWunsch()
    Public Event KopiePlatzieren(Paket As WerkstueckDaten, DX As Double, DY As Double)
    Private KopiePaket As WerkstueckDaten
    Private KopieOrt As Punkt2
    Private KopieWiederholen As Boolean
    Public Sub KopieMerken(Paket As WerkstueckDaten)
        KopiePaket = Paket
    End Sub
    Public Sub KopieVorbereiten(Paket As WerkstueckDaten)
        KopiePaket = Paket : Modus = "Einfügen" : Markiert.Clear() : Auswahl = -1 : KopierAn = False : KopieWiederholen = False
        If Mass <= 0 Then RahmenMass()
        Dim Ort = PointToClient(MousePosition)
        If Not ClientRectangle.Contains(Ort) Then Ort = New Point(ClientSize.Width \ 2, ClientSize.Height \ 2)
        KopieOrt = KopieVersatz(Welt(Ort), (ModifierKeys And Keys.Control) = Keys.Control)
        RaiseEvent EditorModus(Modus)
        RaiseEvent EditorHinweis("Einfügen: Kopie mit der Maus platzieren, LM bestätigt. Strg: ohne Rastung. Escape bricht ab.")
        Focus() : Invalidate()
    End Sub
    Private Function KopieVersatz(Ort As Punkt2, Frei As Boolean) As Punkt2
        Dim L = KopiePaket.Koordinaten.Where(Function(W) W.Fraesen).ToList()
        Dim X = L.Min(Function(W) Math.Min(W.X1, W.X2)), Y = L.Min(Function(W) Math.Min(W.Y1, W.Y2))
        Dim ZielX = If(Frei, Ort.X, Math.Round(Ort.X / RasterMm, MidpointRounding.AwayFromZero) * RasterMm)
        Dim ZielY = If(Frei, Ort.Y, Math.Round(Ort.Y / RasterMm, MidpointRounding.AwayFromZero) * RasterMm)
        Return New Punkt2(ZielX - X, ZielY - Y)
    End Function
    Private Function KopieKlick(E As MouseEventArgs) As Boolean
        If Modus <> "Einfügen" OrElse KopiePaket Is Nothing Then Return False
        If E.Button = MouseButtons.Left AndAlso Mass > 0 Then
            KopieOrt = KopieVersatz(Welt(E.Location), (ModifierKeys And Keys.Control) = Keys.Control)
            RaiseEvent KopiePlatzieren(KopiePaket, KopieOrt.X, KopieOrt.Y)
        End If
        Return True
    End Function
    Private Sub KopieZeichnen(G As Graphics)
        If Modus <> "Einfügen" OrElse KopiePaket Is Nothing OrElse Mass <= 0 Then Return
        Using Stift As New Pen(Color.DarkMagenta, 2)
            For Each L In KopiePaket.Koordinaten.Where(Function(W) W.Fraesen)
                G.DrawLine(Stift, Punkt(L.X1 + KopieOrt.X, L.Y1 + KopieOrt.Y), Punkt(L.X2 + KopieOrt.X, L.Y2 + KopieOrt.Y))
            Next
        End Using
    End Sub
    Public Sub KopieMarkieren(Nummern As IEnumerable(Of Integer))
        Markiert = New HashSet(Of Integer)(Nummern.Select(Function(N) N - 1))
        Auswahl = If(Markiert.Count = 0, -1, Markiert.First())
        KopieWiederholen = True
        Invalidate()
    End Sub
End Class
Partial Public Class Form1
    Private Const KOPIE_FORMAT As String = "CNC26.Konturen.V1"
    Private KopieAblage As Action(Of String) = Sub(Text) Clipboard.SetDataObject(New DataObject(KOPIE_FORMAT, Text), True)
    Private KopieLesen As Func(Of String) = Function() TryCast(Clipboard.GetData(KOPIE_FORMAT), String)
    Private KopieIntern As String = ""
    Private Sub KonturenKopieren(Nummern As List(Of Integer))
        Try
            Stand.Koordinaten = Soll
            Dim Paket = KopierPlan.Auswahl(Stand, Nummern)
            KopieIntern = JsonSerializer.Serialize(Paket)
            Bild.KopieMerken(Paket)
            Try
                KopieAblage(KopieIntern)
                StdDatei.Text = $"{Nummern.Count} Konturen einschließlich Haltestegen kopiert · Strg+V: einfügen"
            Catch Fehler As Runtime.InteropServices.ExternalException
                StdDatei.Text = "Windows-Zwischenablage belegt; Kopie intern verfügbar. Strg+V zum Einfügen."
            End Try
        Catch Fehler As Exception When TypeOf Fehler Is IO.InvalidDataException OrElse TypeOf Fehler Is JsonException
            StdDatei.Text = "Kopieren nicht möglich: " & Fehler.Message
        End Try
    End Sub
    Private Sub KonturenEinfuegen()
        Try
            Dim Text As String
            Try
                Text = KopieLesen()
            Catch Fehler As Runtime.InteropServices.ExternalException
                Text = KopieIntern
            End Try
            If String.IsNullOrWhiteSpace(Text) Then Text = KopieIntern
            If String.IsNullOrWhiteSpace(Text) Then
                StdDatei.Text = "Zuerst eine Auswahl mit Strg+C kopieren."
                Return
            End If
            If Text.Length > 20000000 Then Throw New IO.InvalidDataException("Die Konturkopie ist zu groß.")
            Dim Paket = JsonSerializer.Deserialize(Of WerkstueckDaten)(Text)
            ProjektDatei.Pruefen(Paket)
            If Paket.Koordinaten.All(Function(L) Not L.Fraesen) Then Throw New IO.InvalidDataException("Keine Konturen in der Kopie.")
            EntwurfFertig() : SeiteZeigen(0)
            MenuEdit.Checked = True : Vorschau.EditSetzen(True) : Bild.EditSetzen(True)
            Bild.KopieVorbereiten(Paket)
            StdDatei.Text = "Kopie mit Maus platzieren · LM: einfügen · Escape: abbrechen"
        Catch Fehler As Exception When TypeOf Fehler Is IO.InvalidDataException OrElse TypeOf Fehler Is JsonException OrElse TypeOf Fehler Is ArgumentException
            StdDatei.Text = "Einfügen nicht möglich: " & Fehler.Message
        End Try
    End Sub
    Private Sub KopieUebernehmen(Paket As WerkstueckDaten, DX As Double, DY As Double)
        Try
            Stand.Koordinaten = Soll
            Dim AltAnzahl = KonturPlan.Erkennen(Soll).Count
            Dim Neu = KopierPlan.Einfuegen(Stand, Paket, DX, DY)
            ArbeitsRahmen.Pruefen(Neu.Koordinaten.Where(Function(L) L.Fraesen), ArbeitsX, ArbeitsY)
            Dim Teile = KonturPlan.Erkennen(Neu.Koordinaten)
            ProjektDatei.Pruefen(Neu)
            Bild.EditorVerwerfen()
            Stand = Neu
            ArbeitUebernehmen(Neu.Koordinaten)
            Bild.KopieMarkieren(Enumerable.Range(AltAnzahl + 1, Teile.Count - AltAnzahl))
            StdDatei.Text = "Kopie mit Haltestegen eingefügt · Strg+Z: rückgängig" & If(Ungesichert, " · noch nicht gespeichert", " · gespeichert")
        Catch Fehler As Exception When TypeOf Fehler Is IO.InvalidDataException OrElse TypeOf Fehler Is ArgumentException
            StdDatei.Text = "Kopie hier nicht einfügbar: " & Fehler.Message
        End Try
    End Sub
End Class
