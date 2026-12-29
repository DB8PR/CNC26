Imports CNC26.Core
Imports System.Drawing.Drawing2D
' Arbeitsrahmen und Raster behalten ihre realen mm-Maße bei Zoom und Fensteränderung.
Partial Public Class ZeichenFeld
    Public Event MausMass(X As Double, Y As Double, Breite As Double, Hoehe As Double, Laenge As Double)
    Private FeldX As Double = 300, FeldY As Double = 200, RasterMm As Double = 10
    Private RasterAn As Boolean = True
    Private Zoom As Double = 1, PanX As Double, PanY As Double
    Private AnsichtGrenzen As (Links As Double, Unten As Double, Rechts As Double, Oben As Double)?
    Private MausPan As Boolean
    Private PanStart As Point
    Private HandLinks As Boolean, HandKlick As Boolean
    Public Sub RahmenSetzen(Breite As Double, Hoehe As Double, Abstand As Double, Sichtbar As Boolean)
        If FeldX = Breite AndAlso FeldY = Hoehe AndAlso RasterMm = Abstand AndAlso RasterAn = Sichtbar Then Return
        FeldX = Breite : FeldY = Hoehe : RasterMm = Abstand : RasterAn = Sichtbar
        BildVerwerfen()
    End Sub
    Public Sub AnsichtEinpassen()
        Dim Wege = Soll.Concat(Linien).Where(Function(Weg) Weg.Fraesen).ToArray()
        If Wege.Length = 0 Then
            ArbeitsfeldEinpassen()
            Return
        End If
        Dim Rand = Math.Max(1, FraeserD / 2)
        AnsichtGrenzen = (Wege.Min(Function(Weg) Math.Min(Weg.X1, Weg.X2)) - Rand,
                          Wege.Min(Function(Weg) Math.Min(Weg.Y1, Weg.Y2)) - Rand,
                          Wege.Max(Function(Weg) Math.Max(Weg.X1, Weg.X2)) + Rand,
                          Wege.Max(Function(Weg) Math.Max(Weg.Y1, Weg.Y2)) + Rand)
        AnsichtZurueck()
    End Sub
    Friend Sub ArbeitsfeldEinpassen()
        AnsichtGrenzen = Nothing
        AnsichtZurueck()
    End Sub
    Private Sub AnsichtZurueck()
        Zoom = 1 : PanX = 0 : PanY = 0
        BildVerwerfen()
    End Sub
    Private Sub RahmenMass()
        Dim Grenzen = AnsichtGrenzen.GetValueOrDefault((0.0, 0.0, FeldX, FeldY))
        Dim Breite = Grenzen.Rechts - Grenzen.Links, Hoehe = Grenzen.Oben - Grenzen.Unten
        Dim SichtBreite = Math.Max(1, ClientSize.Width - 55), SichtHoehe = Math.Max(1, ClientSize.Height - 38)
        MinX = Grenzen.Links : MaxY = Grenzen.Oben
        Mass = Math.Min(SichtBreite / Breite, SichtHoehe / Hoehe) * Zoom
        Links = 45 + PanX                                                                          ' Nullpunkt links unten direkt an den Linealen.
        Oben = 10 + SichtHoehe - Hoehe * Mass + PanY
    End Sub
    Protected Overrides Sub OnMouseEnter(E As EventArgs)
        MyBase.OnMouseEnter(E)
        If CanFocus AndAlso FindForm() Is Form.ActiveForm Then Focus()                           ' Mausrad ohne vorherigen Klick auf die Zeichnung.
    End Sub
    Protected Overrides Sub OnMouseWheel(E As MouseEventArgs)
        MyBase.OnMouseWheel(E)
        If Ziehen OrElse FolgeQuelle >= 0 OrElse MausPan OrElse E.Delta = 0 OrElse Ansicht.ZoomSchritt = 0 Then Return
        If Mass <= 0 Then RahmenMass()
        Dim Anker = Welt(E.Location)
        Zoom = Math.Clamp(Zoom * Math.Pow(1.25, E.Delta / 120.0 * Ansicht.ZoomSchritt / 3.0), 0.25, 20)
        RahmenMass()
        PanX += E.X - (Links + (Anker.X - MinX) * Mass)
        PanY += E.Y - (Oben + (MaxY - Anker.Y) * Mass)
        BildVerwerfen()
    End Sub
    Private Function RahmenMausDown(E As MouseEventArgs, Optional Tasten As Keys = Keys.None) As Boolean
        If Ziehen OrElse FolgeQuelle >= 0 OrElse RahmenZug Then Return False
        Dim MitStrg = ((Tasten Or ModifierKeys) And Keys.Control) = Keys.Control
        If E.Button = MouseButtons.Left AndAlso Modus = "Einfügen" Then Return False
        If E.Button = MouseButtons.Left AndAlso MitStrg AndAlso EditAn AndAlso Modus = "" AndAlso Markiert.Contains(Treffer(E.Location)) Then Return False
        If E.Button <> MouseButtons.Middle AndAlso Not (E.Button = MouseButtons.Left AndAlso MitStrg) Then
            If E.Button = MouseButtons.Left Then HandKlick = False
            Return False
        End If
        HandLinks = E.Button = MouseButtons.Left : HandKlick = HandLinks
        Focus()
        MausPan = True : PanStart = E.Location : Capture = True : Cursor = Cursors.Hand
        Return True
    End Function
    Private Function RahmenMausMove(E As MouseEventArgs) As Boolean
        If Not MausPan Then Return False
        PanX += E.X - PanStart.X : PanY += E.Y - PanStart.Y
        PanStart = E.Location
        BildVerwerfen()
        Return True
    End Function
    Private Function RahmenMausUp(E As MouseEventArgs) As Boolean
        If Not MausPan Then Return False
        If E.Button <> If(HandLinks, MouseButtons.Left, MouseButtons.Middle) Then Return False
        HandKlick = HandLinks : HandLinks = False
        MausPan = False : Capture = False : Cursor = Cursors.Default
        Return True
    End Function
    Private Sub MausAnzeige(Ort As Point)
        If Mass <= 0 Then Return
        Dim P = Fang(Welt(Ort)), B As Double, H As Double, L As Double
        If Entwurf.Count > 0 AndAlso Modus <> "" Then
            Dim A = If(Modus = "Linie", Entwurf.Last(), Entwurf(0))
            B = Math.Abs(P.X - A.X) : H = Math.Abs(P.Y - A.Y)
            L = Abstand2(A, P)
            If Modus = "Kreis" Then
                B = 2 * L : H = B : L *= 2 * Math.PI
            ElseIf Modus = "Rechteck" Then
                L = 2 * (B + H)
            End If
        Else
            Dim Daten As IEnumerable(Of GerberLinie) = Soll.Where(Function(W) W.Fraesen)
            Dim Teile = Gruppen()
            If Auswahl >= 0 AndAlso Auswahl < Teile.Count Then Daten = Teile(Auswahl).Select(Function(I) Soll(I))
            Dim Liste = Daten.ToList()
            If Liste.Count > 0 Then
                B = Liste.Max(Function(W) Math.Max(W.X1, W.X2)) - Liste.Min(Function(W) Math.Min(W.X1, W.X2))
                H = Liste.Max(Function(W) Math.Max(W.Y1, W.Y2)) - Liste.Min(Function(W) Math.Min(W.Y1, W.Y2))
                L = Liste.Sum(Function(W) Math.Sqrt((W.X2 - W.X1) ^ 2 + (W.Y2 - W.Y1) ^ 2))
            End If
        End If
        ' X/Y sind absolute Zeichnungskoordinaten; Fang beeinflusst nur die Entwurfsmaße.
        Dim Maus = Welt(Ort)
        RaiseEvent MausMass(Maus.X, Maus.Y, B, H, L)
    End Sub
    Private Shared Function Teilung(Mindest As Double) As Double
        Dim Basis = Math.Pow(10, Math.Floor(Math.Log10(Math.Max(0.0001, Mindest))))
        For Each Faktor In {1.0, 2.0, 5.0, 10.0}
            If Basis * Faktor >= Mindest Then Return Basis * Faktor
        Next
        Return Basis * 10
    End Function
    Private Sub RahmenZeichnen(Grafik As Graphics)
        Dim A = Punkt(0, FeldY), B = Punkt(FeldX, 0)
        Dim Teil = Teilung(45 / Mass)
        Dim Schritt = RasterMm
        While Schritt * Mass < 8
            Schritt *= 2
        End While
        Dim Alt = Grafik.Save()
        Grafik.SetClip(New Rectangle(45, 0, Math.Max(1, ClientSize.Width - 45), Math.Max(1, ClientSize.Height - 30)))
        Using Raster As New Pen(Color.FromArgb(100, 115, 115, 115), 1), Rand As New Pen(Color.DarkOliveGreen, 2)
            If RasterAn Then
                For X As Double = 0 To FeldX + 0.000001 Step Schritt
                    Dim P = Punkt(X, 0)
                    Grafik.DrawLine(Raster, P.X, A.Y, P.X, B.Y)
                Next
                For Y As Double = 0 To FeldY + 0.000001 Step Schritt
                    Dim P = Punkt(0, Y)
                    Grafik.DrawLine(Raster, A.X, P.Y, B.X, P.Y)
                Next
            End If
            Grafik.DrawRectangle(Rand, A.X, A.Y, B.X - A.X, B.Y - A.Y)
        End Using
        Grafik.Restore(Alt)
        Dim Sicht = RectangleF.Intersect(RectangleF.FromLTRB(A.X, A.Y, B.X, B.Y), New RectangleF(45, 0, Math.Max(1, ClientSize.Width - 45), Math.Max(1, ClientSize.Height - 30)))
        If Sicht.Width > 110 AndAlso Sicht.Height > 26 Then                                      ' Nur zeigen, wenn die Ecke des Rahmens sichtbar ist.
            Dim Txt = $"{Math.Floor(FeldX + 0.000001):0} × {Math.Floor(FeldY + 0.000001):0} mm"       ' Abgerundet, ohne Komma.
            Using Fett As New Font(Font, FontStyle.Bold)
                TextRenderer.DrawText(Grafik, Txt, Fett, Rectangle.Inflate(Rectangle.Round(Sicht), -6, -4), Color.DarkOliveGreen, TextFormatFlags.Right Or TextFormatFlags.Top Or TextFormatFlags.NoPadding)
            End Using
        End If
        Using Stift As New Pen(Color.DimGray, 1)
            Grafik.DrawLine(Stift, 45, ClientSize.Height - 28, ClientSize.Width, ClientSize.Height - 28)
            Grafik.DrawLine(Stift, 44, 0, 44, ClientSize.Height - 28)
            For X As Double = 0 To FeldX + 0.000001 Step Teil
                Dim P = Punkt(X, 0)
                If P.X < 45 OrElse P.X > ClientSize.Width - 10 Then Continue For
                Grafik.DrawLine(Stift, P.X, ClientSize.Height - 28, P.X, ClientSize.Height - 23)
                TextRenderer.DrawText(Grafik, X.ToString("0.##"), Font, New Rectangle(CInt(P.X) - 22, ClientSize.Height - 22, 44, 20), Color.Black, TextFormatFlags.HorizontalCenter)
            Next
            For Y As Double = 0 To FeldY + 0.000001 Step Teil
                Dim P = Punkt(0, Y)
                If P.Y < 8 OrElse P.Y > ClientSize.Height - 27 Then Continue For
                Grafik.DrawLine(Stift, 39, P.Y, 44, P.Y)
                TextRenderer.DrawText(Grafik, Y.ToString("0.##"), Font, New Rectangle(0, Math.Min(CInt(P.Y) - 9, ClientSize.Height - 42), 36, 20), Color.Black, TextFormatFlags.Right)
            Next
        End Using
        TextRenderer.DrawText(Grafik, "mm", Font, New Point(3, ClientSize.Height - 22), Color.Black)
    End Sub
End Class
