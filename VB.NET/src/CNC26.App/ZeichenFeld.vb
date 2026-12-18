Imports CNC26.Core
Imports System.Drawing.Drawing2D
' Statische Zeichnung puffern; pro Vorschau-Bild nur Werkzeug und Bildausschnitt aktualisieren.
Partial Public Class ZeichenFeld
    Inherits Control
    Public Event StartWunsch()
    Private Ansicht As New AnzeigeDaten()
    Private Linien As New List(Of GerberLinie)
    Private Soll As New List(Of GerberLinie)
    Private GrundBild As Bitmap
    Private SollBild As Bitmap
    Private Hinweis As String = "Keine Zeichnung geladen"
    Private FraeserD As Double = 2
    Private Aktiv As Integer = -1
    Private Anteil As Double
    Private NurSoll As Boolean
    Private KonturenAn As Boolean = True
    Private FahrwegeAn As Boolean = True
    Private Mass As Double, Links As Double, Oben As Double, MinX As Double, MaxY As Double
    Public Sub New()
        DoubleBuffered = True
        ResizeRedraw = True
        Dock = DockStyle.Fill
        BackColor = Color.FromArgb(185, 185, 185)
    End Sub
    Public Sub AnsichtSetzen(Daten As AnzeigeDaten)
        Ansicht = Daten
        BackColor = Ansicht.Hintergrund
        BildVerwerfen()
    End Sub
    Public Sub OriginalSetzen(Daten As List(Of GerberLinie))
        Soll = Daten
        BildVerwerfen()
    End Sub
    Public Sub KonturenZeigen(Sichtbar As Boolean)
        KonturenAn = Sichtbar
        BildVerwerfen()
    End Sub
    Public Sub FahrwegeZeigen(Sichtbar As Boolean)
        FahrwegeAn = Sichtbar
        BildVerwerfen()
    End Sub
    Public Sub WerkzeugSetzen(Durchmesser As Double)
        FraeserD = Durchmesser
        BildVerwerfen()
    End Sub
    Public Sub PositionSetzen(Index As Integer, Fortschritt As Double)
        Dim Alt = WerkzeugBereich()
        Aktiv = Index
        Anteil = Fortschritt
        If GrundBild Is Nothing Then
            Invalidate()
        Else
            Dim Neu = WerkzeugBereich()
            If Not Alt.IsEmpty Then Invalidate(Alt)
            If Not Neu.IsEmpty Then Invalidate(Neu)                                                  ' Alten Werkzeugkreis vollständig aus dem Puffer übermalen.
        End If
    End Sub
    Public Sub Anzeigen(Daten As List(Of GerberLinie), Optional Meldung As String = "", Optional OhneKorrektur As Boolean = False)
        Linien = Daten
        Hinweis = Meldung
        Aktiv = -1
        NurSoll = OhneKorrektur
        BildVerwerfen()
    End Sub
    Private Sub BildVerwerfen(Optional NeuMessen As Boolean = True)
        If GrundBild IsNot Nothing Then GrundBild.Dispose()
        If SollBild IsNot Nothing Then SollBild.Dispose()
        GrundBild = Nothing : SollBild = Nothing
        If NeuMessen Then Mass = 0
        Invalidate()
    End Sub
    Protected Overrides Sub OnSizeChanged(Ereignis As EventArgs)
        MyBase.OnSizeChanged(Ereignis)
        BildVerwerfen()
    End Sub
    Protected Overrides Sub OnBackColorChanged(Ereignis As EventArgs)
        MyBase.OnBackColorChanged(Ereignis)
        BildVerwerfen()
    End Sub
    Protected Overrides Sub OnFontChanged(Ereignis As EventArgs)
        MyBase.OnFontChanged(Ereignis)
        BildVerwerfen()
    End Sub
    Private Function Punkt(X As Double, Y As Double) As PointF
        Return New PointF(CSng(Links + (X - MinX) * Mass), CSng(Oben + (MaxY - Y) * Mass))
    End Function
    Private Function WerkzeugMitte() As PointF
        Dim Weg = Linien(Aktiv)
        Return Punkt(Weg.X1 + (Weg.X2 - Weg.X1) * Anteil, Weg.Y1 + (Weg.Y2 - Weg.Y1) * Anteil)
    End Function
    Private Function WerkzeugBereich() As Rectangle
        If Mass <= 0 OrElse Aktiv < 0 OrElse Aktiv >= Linien.Count Then Return Rectangle.Empty
        Dim Mitte = WerkzeugMitte()
        Dim Rand = CSng(Math.Max(FraeserD * Mass / 2, 4) + Ansicht.Fraeser.Breite + 5)
        Return Rectangle.Ceiling(New RectangleF(Mitte.X - Rand, Mitte.Y - Rand, 2 * Rand, 2 * Rand))
    End Function
    Private Function WerkzeugTreffer(Ort As Point) As Boolean
        If Mass <= 0 OrElse Aktiv < 0 OrElse Aktiv >= Linien.Count Then Return False
        Dim Mitte = WerkzeugMitte()
        Dim Radius = Math.Max(6, FraeserD * Mass / 2 + Ansicht.Fraeser.Breite / 2)
        Return (Ort.X - Mitte.X) ^ 2 + (Ort.Y - Mitte.Y) ^ 2 <= Radius ^ 2
    End Function
    Protected Overrides Sub OnMouseClick(Ereignis As MouseEventArgs)
        MyBase.OnMouseClick(Ereignis)
        If HandKlick AndAlso Ereignis.Button = MouseButtons.Left Then
            HandKlick = False : Return
        End If
        If FolgeKlick(Ereignis) Then Return
        If VerschiebenKlick(Ereignis) OrElse KopieKlick(Ereignis) Then Return
        If StegKlick(Ereignis) Then Return
        If EditorKlick(Ereignis) Then
            MausAnzeige(Ereignis.Location)
            Return
        End If
        If Ereignis.Button = MouseButtons.Left AndAlso WerkzeugTreffer(Ereignis.Location) Then RaiseEvent StartWunsch()
    End Sub
    Protected Overrides Sub OnMouseMove(Ereignis As MouseEventArgs)
        MyBase.OnMouseMove(Ereignis)
        If RahmenMausMove(Ereignis) Then Return
        If FolgeMausMove(Ereignis) Then Return
        If EditorBewegen(Ereignis) Then
            MausAnzeige(Ereignis.Location)
            Return
        End If
        MausAnzeige(Ereignis.Location)
        Cursor = If(WerkzeugTreffer(Ereignis.Location), Cursors.Hand, Cursors.Default)
    End Sub
    Protected Overrides Sub OnPaint(Ereignis As PaintEventArgs)
        MyBase.OnPaint(Ereignis)
        If ClientSize.Width <= 0 OrElse ClientSize.Height <= 0 Then Return
        If GrundBild Is Nothing Then BildAufbauen()
        Dim Grafik = Ereignis.Graphics
        Grafik.DrawImageUnscaled(GrundBild, 0, 0)
        Grafik.SmoothingMode = SmoothingMode.AntiAlias
        Dim Alt = Grafik.Save()
        Grafik.SetClip(New Rectangle(45, 0, Math.Max(1, ClientSize.Width - 45), Math.Max(1, ClientSize.Height - 30)))
        If Ziehen AndAlso Not KopierAn Then BahnenZeichnen(Grafik, Linien.Where(AddressOf ZiehtMit), Versatz)
        Grafik.DrawImageUnscaled(SollBild, 0, 0)
        If Not Ziehen AndAlso Mass > 0 AndAlso Aktiv >= 0 AndAlso Aktiv < Linien.Count Then
            Dim Mitte = WerkzeugMitte()
            Dim Rad = CSng(FraeserD * Mass / 2)
            Using WerkzeugBild As New GraphicsPath()
                WerkzeugBild.AddEllipse(Mitte.X - Rad, Mitte.Y - Rad, 2 * Rad, 2 * Rad)
                PfadZeichnen(Grafik, WerkzeugBild, Ansicht.Fraeser)
            End Using
        End If
        EditorZeichnen(Grafik)
        WerkGruppenZeichnen(Grafik)
        FolgeZeichnen(Grafik)
        StegeZeichnen(Grafik)
        KopieZeichnen(Grafik)
        Grafik.Restore(Alt)
    End Sub
    Private Sub BildAufbauen()
        GrundBild = New Bitmap(ClientSize.Width, ClientSize.Height)
        SollBild = New Bitmap(ClientSize.Width, ClientSize.Height)
        Using Grafik = Graphics.FromImage(GrundBild), Original = Graphics.FromImage(SollBild)
            Grafik.Clear(BackColor)
            Original.Clear(Color.Transparent)
            Grafik.SmoothingMode = SmoothingMode.AntiAlias
            Original.SmoothingMode = SmoothingMode.AntiAlias
            Using Rand As New Pen(Color.DarkOliveGreen, 3)
                Grafik.DrawRectangle(Rand, 1, 1, Math.Max(0, ClientSize.Width - 3), Math.Max(0, ClientSize.Height - 3))
            End Using
            If ClientSize.Width <= 48 OrElse ClientSize.Height <= 48 Then Return
            RahmenMass()
            RahmenZeichnen(Grafik)
            Grafik.SetClip(New Rectangle(45, 0, Math.Max(1, ClientSize.Width - 45), Math.Max(1, ClientSize.Height - 30)))
            Original.SetClip(New Rectangle(45, 0, Math.Max(1, ClientSize.Width - 45), Math.Max(1, ClientSize.Height - 30)))
            BahnenZeichnen(Grafik, Linien.Where(Function(L) Not ZiehtMit(L)), New Punkt2())
            Dim Nummer As Integer = 0, NeuerZug As Boolean = True
            For Each Linie In If(Soll.Count > 0, Soll, Linien)
                If Not Linie.Fraesen Then
                    NeuerZug = True : Continue For
                End If
                If NeuerZug Then Nummer += 1 : NeuerZug = False
                If Ziehen AndAlso Not KopierAn AndAlso Markiert.Contains(Nummer - 1) Then Continue For
                If Linie.Inaktiv Then
                    Using Stift As New Pen(Color.DimGray, 2) With {.DashStyle = DashStyle.Dash}
                        Original.DrawLine(Stift, Punkt(Linie.X1, Linie.Y1), Punkt(Linie.X2, Linie.Y2))
                    End Using
                Else
                    LinieZeichnen(Original, Punkt(Linie.X1, Linie.Y1), Punkt(Linie.X2, Linie.Y2), Ansicht.Soll)
                End If
            Next

        End Using
    End Sub
    Private Function ZiehtMit(Linie As GerberLinie) As Boolean
        Return Ziehen AndAlso Not KopierAn AndAlso Linie.KonturNr > 0 AndAlso Markiert.Contains(Linie.KonturNr - 1)
    End Function
    Private Sub BahnenZeichnen(Grafik As Graphics, Daten As IEnumerable(Of GerberLinie), Lage As Punkt2)
        If Mass <= 0 Then Return
        Using Bahn As New GraphicsPath()
            Dim Verbunden As Boolean, Letzt As PointF
            For Each Linie In Daten
                Dim Anfang = Punkt(Linie.X1 + Lage.X, Linie.Y1 + Lage.Y), Ende = Punkt(Linie.X2 + Lage.X, Linie.Y2 + Lage.Y)
                If Linie.Fraesen Then
                    If KonturenAn AndAlso Anfang <> Ende AndAlso Not NurSoll Then
                        If Not Verbunden OrElse Anfang <> Letzt Then Bahn.StartFigure()
                        Bahn.AddLine(Anfang, Ende)
                        Letzt = Ende : Verbunden = True
                    End If
                Else
                    If FahrwegeAn AndAlso Not Ziehen AndAlso Anfang <> Ende Then LinieZeichnen(Grafik, Anfang, Ende, Ansicht.Fahrweg)
                    Verbunden = False
                End If
            Next
            If Bahn.PointCount = 0 Then Return
            Dim Stil = Ansicht.OhneMasch, Breite = CSng(FraeserD * Mass)
            If Stil.Einfassung Then SpurZeichnen(Grafik, Bahn, Color.FromArgb(35, 35, 35), Breite + Stil.Breite)
            SpurZeichnen(Grafik, Bahn, Stil.Zeichenfarbe(BackColor), Breite)
        End Using
    End Sub
    Private Shared Sub SpurZeichnen(Grafik As Graphics, Bahn As GraphicsPath, Farbe As Color, Breite As Single)
        Using Werkzeug As New Pen(Farbe, Breite) With {.LineJoin = LineJoin.Round, .StartCap = LineCap.Round, .EndCap = LineCap.Round}
            Grafik.DrawPath(Werkzeug, Bahn)
        End Using
    End Sub
    Private Sub LinieZeichnen(Grafik As Graphics, Anfang As PointF, Ende As PointF, Stil As LinienStil)
        Using Pfad As New GraphicsPath()
            Pfad.AddLine(Anfang, Ende)
            PfadZeichnen(Grafik, Pfad, Stil)
        End Using
    End Sub
    Private Sub PfadZeichnen(Grafik As Graphics, Pfad As GraphicsPath, Stil As LinienStil)
        If Stil.Einfassung Then
            Using Rand As New Pen(Color.FromArgb(35, 35, 35), Stil.Breite + 2)
                Grafik.DrawPath(Rand, Pfad)
            End Using
        End If
        Using Stift As New Pen(Stil.Zeichenfarbe(BackColor), Stil.Breite)
            Grafik.DrawPath(Stift, Pfad)
        End Using
    End Sub
    Protected Overrides Sub Dispose(Freigeben As Boolean)
        If Freigeben Then
            If GrundBild IsNot Nothing Then GrundBild.Dispose()
            If SollBild IsNot Nothing Then SollBild.Dispose()
            GrundBild = Nothing : SollBild = Nothing
        End If
        MyBase.Dispose(Freigeben)
    End Sub
End Class
