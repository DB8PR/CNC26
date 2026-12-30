Imports CNC26.Core
Imports System.Drawing.Drawing2D
' Mauseditor arbeitet auf Kopien; die importierte Datei bleibt unverändert.
Partial Public Class ZeichenFeld
    Public Event ArbeitNeu(Daten As List(Of GerberLinie))
    Public Event EditorHinweis(Text As String)
    Public Event EditorModus(Name As String)
    Public Event SeitenMenu(Index As Integer, Linie As Integer, Ort As Point)
    Private RechtsLinie As Integer = -1
    Private Const VerschiebenModus As String = "Verschieben"
    Private EditAn As Boolean
    Private Modus As String = ""
    Private WinkelArt As Integer
    Private Entwurf As New List(Of Punkt2)
    Private MausP As Punkt2
    Private Auswahl As Integer = -1
    Private Markiert As New HashSet(Of Integer)
    Private RahmenZug As Boolean, KopierAn As Boolean
    Private RahmenStart As Point, RahmenEnde As Point
    Private Ziehen As Boolean
    Private ZugNeu As Boolean, ZugStart As Point                                                  ' Neues Objekt mit gedrückter Maustaste.
    Private ZiehStart As Punkt2
    Private Versatz As Punkt2
    Public Sub EditSetzen(Aktivieren As Boolean)
        If EditAn AndAlso Not Aktivieren Then EntwurfBeenden()
        Markiert.Clear() : Auswahl = -1 : RechtsLinie = -1 : RahmenZug = False : KopierAn = False
        EditAn = Aktivieren
        Modus = "" : Entwurf.Clear() : Ziehen = False : Versatz = New Punkt2() : KopieWiederholen = False : Capture = False
        RaiseEvent EditorModus(Modus)
        BildVerwerfen()
        Focus()
    End Sub
    Public Sub WerkzeugWahl(Name As String)
        If Name = "Einfügen" Then
            RaiseEvent EinfuegeWunsch() : Return
        End If
        If Name = "Löschen" Then
            AuswahlLoeschen() : Return
        End If
        If Name = "Rückgängig" Then
            RaiseEvent RueckWunsch() : Return
        End If
        If Name = "Gruppieren" OrElse Name = "Gruppe auflösen" Then
            If Modus <> "" Then
                RaiseEvent EditorHinweis("Zuerst den Zeichenmodus mit Escape beenden und Konturen markieren.")
                Return
            End If
            RaiseEvent GruppenWunsch(Name, Markiert.Select(Function(N) N + 1).OrderBy(Function(N) N).ToList())
            Return
        End If
        If Name = "Kopieren" Then
            AuswahlKopieren()
            Return
        End If
        If Modus = VerschiebenModus Then VerschiebenBeenden()
        Markiert.Clear() : KopierAn = False : KopieWiederholen = False
        EntwurfBeenden()
        Modus = If(Modus = Name, "", Name)
        RaiseEvent EditorModus(Modus)
        Auswahl = -1
        Focus()
        Invalidate()
        HilfeZeigen()
    End Sub
    Private Sub HilfeZeigen()
        Dim Text = If(Modus = "", "Auswahl: LM auf freier Fläche ziehen; markierte Konturen mit LM ziehen oder mit Strg+V platzieren. Strg+C, dann Strg+V: Kopie platzieren.", If(Modus = "Linie", "Linie: Drücken, ziehen, loslassen. Oder Punkte einzeln anklicken. Rechtsklick wechselt 90° / frei / 45°, Escape beendet.", Modus & ": " & If(Modus = "Kreis", "von der Mitte", "von Ecke zu Ecke") & " ziehen und loslassen, oder zweimal klicken. Escape bricht ab."))
        If Modus = "Linie" Then Text &= " Winkel: " & {"90°", "frei", "45°"}(WinkelArt)
        RaiseEvent EditorHinweis(Text)
    End Sub
    Private Function Welt(Ort As Point) As Punkt2
        Return New Punkt2(MinX + (Ort.X - Links) / Mass, MaxY - (Ort.Y - Oben) / Mass)
    End Function
    Private Function Fang(P As Punkt2) As Punkt2
        If Modus <> "Linie" OrElse Entwurf.Count = 0 OrElse WinkelArt = 1 Then Return P
        Dim A = Entwurf.Last(), DX = P.X - A.X, DY = P.Y - A.Y
        Dim Schritt = If(WinkelArt = 0, Math.PI / 2, Math.PI / 4)
        Dim Winkel = Math.Round(Math.Atan2(DY, DX) / Schritt) * Schritt
        Dim Lang = Math.Sqrt(DX * DX + DY * DY)
        Return New Punkt2(A.X + Lang * Math.Cos(Winkel), A.Y + Lang * Math.Sin(Winkel))
    End Function
    Private Function Gruppen() As List(Of List(Of Integer))
        Dim Ergebnis As New List(Of List(Of Integer)), Gruppe As List(Of Integer) = Nothing
        For I = 0 To Soll.Count - 1
            If Not Soll(I).Fraesen Then
                Gruppe = Nothing
            Else
                If Gruppe Is Nothing Then
                    Gruppe = New List(Of Integer)
                    Ergebnis.Add(Gruppe)
                End If
                Gruppe.Add(I)
            End If
        Next
        Return Ergebnis
    End Function
    Private Function Treffer(Ort As Point) As Integer
        Dim Gruppennummer = GruppenTreffer(Ort)
        If Gruppennummer >= 0 Then Return WerkGruppen(Gruppennummer).Teile(0) - 1
        Dim Beste As Double = 8, Nummer As Integer = -1
        Dim Teile = Gruppen()
        For I = 0 To Teile.Count - 1
            For Each J In Teile(I)
                Dim L = Soll(J), A = Punkt(L.X1, L.Y1), B = Punkt(L.X2, L.Y2)
                Dim Abstand = BildAbstand(Ort, A, B)
                If Abstand < Beste Then
                    Beste = Abstand : Nummer = I
                End If
            Next
        Next
        If Nummer >= 0 OrElse Not KonturenAn OrElse NurSoll Then Return Nummer
        Beste = Math.Max(8, FraeserD * Mass / 2 + 2)
        For Each L In Linien
            If Not L.Fraesen OrElse L.KonturNr < 1 OrElse L.KonturNr > Teile.Count Then Continue For
            Dim Abstand = BildAbstand(Ort, Punkt(L.X1, L.Y1), Punkt(L.X2, L.Y2))
            If Abstand < Beste Then Beste = Abstand : Nummer = L.KonturNr - 1
        Next
        Return Nummer
    End Function
    Private Function LinienTreffer(Teil As Integer, Ort As Point) As Integer
        Dim Beste As Double = 8, Quelle As Integer = -1
        For Each Index In Gruppen()(Teil)
            Dim Linie = Soll(Index)
            Dim Abstand = BildAbstand(Ort, Punkt(Linie.X1, Linie.Y1), Punkt(Linie.X2, Linie.Y2))
            If Abstand < Beste Then Beste = Abstand : Quelle = Index
        Next
        If Quelle >= 0 OrElse Not KonturenAn OrElse NurSoll Then Return Quelle
        Beste = Math.Max(8, FraeserD * Mass / 2 + 2)
        For Each Linie In Linien
            If Linie.KonturNr <> Teil + 1 OrElse Linie.QuellIndex < 0 Then Continue For
            Dim Abstand = BildAbstand(Ort, Punkt(Linie.X1, Linie.Y1), Punkt(Linie.X2, Linie.Y2))
            If Abstand < Beste Then Beste = Abstand : Quelle = Linie.QuellIndex
        Next
        Return Quelle
    End Function
    Private Shared Function BildAbstand(Ort As Point, A As PointF, B As PointF) As Double
        Dim DX = CDbl(B.X - A.X), DY = CDbl(B.Y - A.Y), D = DX * DX + DY * DY
        Dim T = If(D = 0, 0, Math.Clamp(((Ort.X - A.X) * DX + (Ort.Y - A.Y) * DY) / D, 0, 1))
        Return Math.Sqrt((Ort.X - A.X - T * DX) ^ 2 + (Ort.Y - A.Y - T * DY) ^ 2)
    End Function
    Private Function EditorKlick(E As MouseEventArgs) As Boolean
        If Not EditAn Then Return False
        If Mass <= 0 Then Return True
        If E.Button = MouseButtons.Right AndAlso Modus = "" Then
            Dim Teil = Treffer(E.Location)
            If Teil >= 0 Then
                Markiert.Clear() : Markiert.Add(Teil) : KopieWiederholen = False : KopierAn = False
                Auswahl = Teil
                RechtsLinie = LinienTreffer(Teil, E.Location)
                Invalidate()
                RaiseEvent SeitenMenu(Teil, RechtsLinie, E.Location)
            End If
            Return True
        End If
        If E.Button = MouseButtons.Right AndAlso Modus = "Linie" Then
            WinkelArt = (WinkelArt + 1) Mod 3
            MausP = Fang(Welt(E.Location))
            HilfeZeigen() : Invalidate()
            Return True
        End If
        If Modus = "Haltesteg" Then Return True
        If E.Button <> MouseButtons.Left OrElse Modus = "" OrElse ZugNeu Then Return True             ' ZugNeu: Klick gehört zum Startpunkt.
        MausP = Fang(Welt(E.Location))
        If Entwurf.Count = 0 Then
            Entwurf.Add(MausP)
        ElseIf Modus = "Linie" Then
            If Abstand2(Entwurf.Last(), MausP) > 0.000001 Then Entwurf.Add(MausP)
        Else
            Dim Punkte = EntwurfPunkte()
            If Punkte.Count > 1 Then Uebernehmen(Punkte)
            Entwurf.Clear()
        End If
        Invalidate()
        Return True
    End Function
    Private Function EditorBewegen(E As MouseEventArgs) As Boolean
        If Not EditAn Then Return False
        If Mass <= 0 Then Return True
        If Modus = "Einfügen" AndAlso KopiePaket IsNot Nothing Then
            KopieOrt = KopieVersatz(Welt(E.Location), (ModifierKeys And Keys.Control) = Keys.Control)
            Cursor = Cursors.Cross : Invalidate()
            Return True
        End If
        MausP = Fang(Welt(E.Location))
        If RahmenZug Then RahmenEnde = E.Location
        If Ziehen Then Versatz = RastVersatz(Welt(E.Location), (ModifierKeys And Keys.Control) = Keys.Control)
        Cursor = If(Modus <> "", Cursors.Cross, If(Ziehen OrElse Treffer(E.Location) >= 0, Cursors.SizeAll, Cursors.Default))
        Invalidate()
        Return True
    End Function
    Protected Overrides Sub OnMouseDown(E As MouseEventArgs)
        MyBase.OnMouseDown(E)
        If RahmenMausDown(E) Then Return
        If FolgeMausDown(E) Then Return
        If Not EditAn Then Return
        Focus()
        If E.Button <> MouseButtons.Left OrElse Mass <= 0 Then Return
        If (Modus = "Linie" OrElse Modus = "Kreis" OrElse Modus = "Rechteck") AndAlso Entwurf.Count = 0 Then
            MausP = Welt(E.Location)
            Entwurf.Add(MausP) : ZugNeu = True : ZugStart = E.Location : Capture = True
            Invalidate()
        End If
        If Modus <> "" Then Return
        RechtsLinie = -1 : KopieWiederholen = False
        Dim Teil = Treffer(E.Location)
        If Teil >= 0 Then
            If Not Markiert.Contains(Teil) Then Markiert.Clear() : Markiert.Add(Teil) : KopierAn = False
            Auswahl = Teil
            GruppenAuswahl()
            Ziehen = True : ZiehStart = Welt(E.Location) : Versatz = New Punkt2(0, 0) : Capture = True
            BildVerwerfen(False)
        Else
            Markiert.Clear() : Auswahl = -1 : KopierAn = False
            RahmenZug = True : RahmenStart = E.Location : RahmenEnde = E.Location : Capture = True
        End If
        MausAnzeige(E.Location)
        Invalidate()
    End Sub
    Protected Overrides Sub OnMouseUp(E As MouseEventArgs)
        MyBase.OnMouseUp(E)
        If RahmenMausUp(E) Then Return
        If FolgeMausUp(E) Then Return
        If ZugNeu AndAlso E.Button = MouseButtons.Left Then
            ZugNeu = False : Capture = False
            If Math.Abs(E.X - ZugStart.X) >= 6 OrElse Math.Abs(E.Y - ZugStart.Y) >= 6 Then        ' Gezogen: Loslassen übernimmt. Sonst zweiter Klick wie bisher.
                MausP = Fang(Welt(E.Location))
                Dim Punkte = EntwurfPunkte()
                If Punkte.Count > 1 Then Uebernehmen(Punkte)
                Entwurf.Clear()
                Invalidate()
            End If
            Return
        End If
        If E.Button <> MouseButtons.Left OrElse Modus = VerschiebenModus Then Return
        If RahmenZug Then
            RahmenEnde = E.Location
            RahmenZug = False : Capture = False : Markiert.Clear()
            Dim R = AuswahlRechteck(), GruppenListe = Gruppen()
            If R.Width >= 3 AndAlso R.Height >= 3 Then
                For J = 0 To GruppenListe.Count - 1
                    If GruppenListe(J).All(Function(I) ImRahmen(R, Punkt(Soll(I).X1, Soll(I).Y1)) AndAlso ImRahmen(R, Punkt(Soll(I).X2, Soll(I).Y2))) Then Markiert.Add(J)
                Next
            End If
            Auswahl = If(Markiert.Count > 0, Markiert.First(), -1)
            GruppenAuswahl()
            RaiseEvent EditorHinweis($"{Markiert.Count} Konturen markiert. LM ziehen oder Strg+V: verschieben. Strg+C, Strg+V: kopieren.")
            Invalidate()
            Return
        End If
        If Not Ziehen Then Return
        If Mass > 0 Then
            Dim Ende = Welt(E.Location)
            Versatz = RastVersatz(Ende, (ModifierKeys And Keys.Control) = Keys.Control)
        End If
        Ziehen = False : Capture = False
        BildVerwerfen(False)
        VersatzUebernehmen()
        MausAnzeige(E.Location)
        Invalidate()
    End Sub
    Friend Sub StrgVEingabe()
        If Modus = VerschiebenModus Then Return
        If EditAn AndAlso Modus = "" AndAlso Not FolgeAktiv AndAlso Not KopierAn AndAlso Not KopieWiederholen AndAlso Not Ziehen AndAlso Not RahmenZug Then
            Dim Ecke = Auswahlecke()
            If Ecke.HasValue Then
                ZiehStart = Ecke.Value : Modus = VerschiebenModus : Ziehen = True : RechtsLinie = -1 : HandKlick = False
                If Mass <= 0 Then RahmenMass()
                Dim Ort = PointToClient(MousePosition)
                Versatz = If(ClientRectangle.Contains(Ort), RastVersatz(Welt(Ort), False), New Punkt2())
                RaiseEvent EditorModus(Modus)
                RaiseEvent EditorHinweis("Verschieben: Mit der Maus platzieren. Linksklick bestätigt, Escape bricht ab.")
                Focus() : BildVerwerfen(False)
                Return
            End If
        End If
        RaiseEvent EinfuegeWunsch()
    End Sub
    Private Function VerschiebenKlick(E As MouseEventArgs) As Boolean
        If Modus <> VerschiebenModus Then Return False
        If E.Button = MouseButtons.Left AndAlso Mass > 0 Then
            Versatz = RastVersatz(Welt(E.Location), (ModifierKeys And Keys.Control) = Keys.Control)
            VersatzUebernehmen()
        End If
        Return True
    End Function
    Private Sub VerschiebenBeenden()
        Modus = "" : Ziehen = False : Versatz = New Punkt2()
        RaiseEvent EditorModus(Modus)
        BildVerwerfen(False)
    End Sub
    Private Sub VersatzUebernehmen()
        Dim Teile = Gruppen()
        If Markiert.Count > 0 AndAlso Abstand2(New Punkt2(0, 0), Versatz) > 0.000001 Then
            If KopierAn AndAlso KopiePaket IsNot Nothing Then
                Dim DX = Versatz.X, DY = Versatz.Y
                Versatz = New Punkt2(0, 0) : KopierAn = False
                RaiseEvent KopiePlatzieren(KopiePaket, DX, DY)
                Invalidate() : Return
            End If
            Dim Kopie = Klonen(Soll)
            For Each J In Markiert.OrderBy(Function(N) N)
                If J < 0 OrElse J >= Teile.Count Then Continue For
                If KopierAn Then
                    Dim Anfang = Soll(Teile(J)(0))
                    Kopie.Add(New GerberLinie With {.X2 = Anfang.X1 + Versatz.X, .Y2 = Anfang.Y1 + Versatz.Y, .Fraesen = False})
                End If
                For Each I In Teile(J)
                    Dim L = If(KopierAn, Klonen(New List(Of GerberLinie) From {Soll(I)})(0), Kopie(I))
                    L.X1 += Versatz.X : L.Y1 += Versatz.Y : L.X2 += Versatz.X : L.Y2 += Versatz.Y
                    If KopierAn Then Kopie.Add(L)
                Next
            Next
            If Modus = VerschiebenModus Then
                Try
                    ArbeitsRahmen.Pruefen(Kopie.Where(Function(L) L.Fraesen), FeldX, FeldY)
                Catch Fehler As IO.InvalidDataException
                    RaiseEvent EditorHinweis("Verschieben: " & Fehler.Message)
                    Return
                End Try
                VerschiebenBeenden()
            End If
            Versatz = New Punkt2(0, 0) : KopierAn = False
            RaiseEvent ArbeitNeu(Kopie)
        ElseIf Modus = VerschiebenModus Then
            VerschiebenBeenden()
        End If
    End Sub
    Protected Overrides Sub OnMouseCaptureChanged(E As EventArgs)
        MyBase.OnMouseCaptureChanged(E)
        If FolgeQuelle >= 0 AndAlso Not Capture Then FolgeZugEnde()
        If Not Capture Then
            HandLinks = False
            If MausPan Then MausPan = False : Cursor = Cursors.Default
        End If
        If RahmenZug AndAlso Not Capture Then
            RahmenZug = False : Invalidate()
        End If
        If ZugNeu AndAlso Not Capture Then
            ZugNeu = False : Entwurf.Clear() : Invalidate()
        End If
        If Ziehen AndAlso Modus <> VerschiebenModus AndAlso Not Capture Then
            Ziehen = False : Versatz = New Punkt2(0, 0) : BildVerwerfen(False)
        End If
    End Sub
    Protected Overrides Function ProcessCmdKey(ByRef Nachricht As Message, Taste As Keys) As Boolean
        If Taste = (Keys.Control Or Keys.V) Then
            StrgVEingabe() : Return True
        End If
        If EditAn AndAlso (Taste = Keys.Delete OrElse Taste = (Keys.Control Or Keys.Delete)) Then
            AuswahlLoeschen() : Return True
        End If
        If Taste = (Keys.Control Or Keys.Z) Then
            RaiseEvent RueckWunsch() : Return True
        End If
        If FolgeAktiv AndAlso Taste = Keys.Escape Then
            RaiseEvent FolgeAbbruch() : Return True
        End If
        If EditAn AndAlso Taste = (Keys.Control Or Keys.C) AndAlso Modus = "" Then
            AuswahlKopieren() : Return True
        End If
        If EditAn AndAlso Taste = Keys.Escape Then
            If Modus = VerschiebenModus Then
                VerschiebenBeenden()
                RaiseEvent EditorHinweis("Verschieben abgebrochen.")
                Return True
            End If
            KopierAn = False : RahmenZug = False
            If Ziehen Then
                Ziehen = False : Capture = False : Versatz = New Punkt2(0, 0)
                BildVerwerfen(False)
            Else
                EntwurfBeenden()
                Modus = ""
                RaiseEvent EditorModus(Modus)
                RaiseEvent EditorHinweis("Entwurf beendet. Konturen können ausgewählt und verschoben werden.")
            End If
            Invalidate()
            Return True
        End If
        Return MyBase.ProcessCmdKey(Nachricht, Taste)
    End Function
    Private Sub EntwurfBeenden()
        If Modus = "Linie" AndAlso Entwurf.Count > 1 Then Uebernehmen(New List(Of Punkt2)(Entwurf))
        Entwurf.Clear() : ZugNeu = False
    End Sub
    Private Function EntwurfPunkte() As List(Of Punkt2)
        Dim P As New List(Of Punkt2)(Entwurf)
        If P.Count = 0 Then Return P
        If Modus = "Linie" Then
            P.Add(MausP)
        ElseIf Modus = "Rechteck" Then
            Dim A = P(0)
            If Math.Abs(A.X - MausP.X) < 0.001 OrElse Math.Abs(A.Y - MausP.Y) < 0.001 Then Return New List(Of Punkt2)
            P.Add(New Punkt2(MausP.X, A.Y)) : P.Add(MausP) : P.Add(New Punkt2(A.X, MausP.Y)) : P.Add(A)
        ElseIf Modus = "Kreis" Then
            Dim A = P(0), Radius = Abstand2(A, MausP)
            P.Clear()
            If Radius < 0.001 Then Return P
            For I = 0 To 128
                P.Add(New Punkt2(A.X + Radius * Math.Cos(I * Math.PI / 64), A.Y + Radius * Math.Sin(I * Math.PI / 64)))
            Next
        End If
        Return P
    End Function
    Private Sub Uebernehmen(P As List(Of Punkt2))
        Dim Kopie = Klonen(Soll)
        Kopie.Add(New GerberLinie With {.X2 = P(0).X, .Y2 = P(0).Y, .Fraesen = False})
        For I = 1 To P.Count - 1
            Kopie.Add(New GerberLinie With {.X1 = P(I - 1).X, .Y1 = P(I - 1).Y, .X2 = P(I).X, .Y2 = P(I).Y, .Neu = True, .Korrektur = If(Modus = "Kreis" OrElse Modus = "Rechteck", FraesSeite.Innen, FraesSeite.Mittig)})
        Next
        RaiseEvent ArbeitNeu(Kopie)
    End Sub
    Private Shared Function Abstand2(A As Punkt2, B As Punkt2) As Double
        Return Math.Sqrt((A.X - B.X) ^ 2 + (A.Y - B.Y) ^ 2)
    End Function
    Private Shared Function Klonen(Daten As List(Of GerberLinie)) As List(Of GerberLinie)
        Return Daten.Select(Function(L) New GerberLinie With {.X1 = L.X1, .Y1 = L.Y1, .X2 = L.X2, .Y2 = L.Y2, .Fraesen = L.Fraesen, .Neu = L.Neu, .Korrektur = L.Korrektur, .Inaktiv = L.Inaktiv}).ToList()
    End Function
    Private Sub EditorZeichnen(Grafik As Graphics)
        If Not EditAn OrElse Mass <= 0 Then Return
        Dim Teile = Gruppen()
        For Each Teil In Markiert.Union(If(Auswahl >= 0, New Integer() {Auswahl}, Array.Empty(Of Integer)()))
        If Teil >= 0 AndAlso Teil < Teile.Count Then
            Using Stift As New Pen(Color.Magenta, 3.5F)
                For Each I In Teile(Teil)
                    If RechtsLinie >= 0 AndAlso I <> RechtsLinie Then Continue For
                    Dim L = Soll(I)
                    Stift.DashStyle = If(L.Inaktiv, DashStyle.Dash, DashStyle.Solid)
                    Grafik.DrawLine(Stift, Punkt(L.X1 + Versatz.X, L.Y1 + Versatz.Y), Punkt(L.X2 + Versatz.X, L.Y2 + Versatz.Y))
                Next
            End Using
        End If
        Next
        If RahmenZug Then
            Using Stift As New Pen(Color.Magenta, 1) With {.DashStyle = DashStyle.Dash}
                Grafik.DrawRectangle(Stift, AuswahlRechteck())
            End Using
        End If
        Dim P = EntwurfPunkte()
        If P.Count < 2 Then Return
        GrueneSpur(Grafik, P)
        MassZeigen(Grafik)
    End Sub
    ' Länge oder Größe neben dem Mauszeiger.
    Private Sub MassZeigen(Grafik As Graphics)
        Dim A = Entwurf.Last(), DX = Math.Abs(MausP.X - A.X), DY = Math.Abs(MausP.Y - A.Y), Lang = Abstand2(A, MausP)
        Dim Text = If(Modus = "Kreis", $"Ø {2 * Lang:0.0} mm", If(Modus = "Rechteck", $"{DX:0.0} × {DY:0.0} mm", $"{Lang:0.0} mm"))
        Dim Ort = Punkt(MausP.X, MausP.Y), Groesse = Grafik.MeasureString(Text, Font)
        Grafik.FillRectangle(Brushes.White, Ort.X + 14, Ort.Y + 10, Groesse.Width, Groesse.Height)
        Grafik.DrawString(Text, Font, Brushes.Black, Ort.X + 14, Ort.Y + 10)
    End Sub
    Private Function AuswahlRechteck() As Rectangle
        Return Rectangle.FromLTRB(Math.Min(RahmenStart.X, RahmenEnde.X), Math.Min(RahmenStart.Y, RahmenEnde.Y), Math.Max(RahmenStart.X, RahmenEnde.X), Math.Max(RahmenStart.Y, RahmenEnde.Y))
    End Function
    Private Shared Function ImRahmen(R As Rectangle, P As PointF) As Boolean
        Return P.X >= R.Left AndAlso P.X <= R.Right AndAlso P.Y >= R.Top AndAlso P.Y <= R.Bottom
    End Function
    Public Sub AuswahlKopieren()
        If Not EditAn OrElse Modus <> "" OrElse Markiert.Count = 0 Then
            RaiseEvent EditorHinweis("Zuerst im Auswahlmodus Konturen markieren.")
            Return
        End If
        KopiePaket = Nothing
        RaiseEvent KopieWunsch(Markiert.Select(Function(N) N + 1).OrderBy(Function(N) N).ToList())
        KopierAn = True
        Focus()
        RaiseEvent EditorHinweis("Auswahl kopiert: Strg+V fügt sie mit der Maus ein. Alternativ die markierte Auswahl mit LM an die neue Stelle ziehen.")
    End Sub
    Private Sub GrueneSpur(Grafik As Graphics, P As List(Of Punkt2))
        Using Bahn As New GraphicsPath(), Werkzeug As New Pen(Color.Black, CSng(FraeserD * Mass)) With {.LineJoin = LineJoin.Round, .StartCap = LineCap.Round, .EndCap = LineCap.Round}, Stift As New Pen(Color.Green, 2)
            For I = 1 To P.Count - 1
                If Abstand2(P(I - 1), P(I)) > 0.000001 Then Bahn.AddLine(Punkt(P(I - 1).X, P(I - 1).Y), Punkt(P(I).X, P(I).Y))
            Next
            If Bahn.PointCount > 0 Then
                Bahn.Widen(Werkzeug)
                Grafik.DrawPath(Stift, Bahn)
            End If
        End Using
    End Sub
End Class
