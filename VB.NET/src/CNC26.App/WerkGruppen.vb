Imports CNC26.Core
Imports System.Drawing.Drawing2D
Partial Public Class ZeichenFeld
    Public Event GruppenWunsch(Aktion As String, Nummern As List(Of Integer))
    Private WerkGruppen As New List(Of WerkGruppe)
    Private WerkKonturen As New List(Of KonturDaten)
    Public Sub WerkGruppenSetzen(K As List(Of KonturDaten), G As List(Of WerkGruppe))
        WerkKonturen = K : WerkGruppen = G
        Invalidate()
    End Sub
    Private Sub GruppenAuswahl()
        For Each G In WerkGruppen
            If G.Teile.Any(Function(N) Markiert.Contains(N - 1)) Then Markiert.UnionWith(G.Teile.Select(Function(N) N - 1))
        Next
    End Sub
    Public Sub GruppenAuswahlLeeren()
        Markiert.Clear() : Auswahl = -1
        Invalidate()
    End Sub
    Private Function GruppenRand(Index As Integer) As Rectangle
        Dim P = WerkKonturen.Where(Function(K) WerkGruppen(Index).Teile.Contains(K.Nummer)).SelectMany(Function(K) K.Punkte).Select(Function(Q) Punkt(Q.X, Q.Y)).ToList()
        Return Rectangle.FromLTRB(CInt(P.Min(Function(Q) Q.X)) - 7, CInt(P.Min(Function(Q) Q.Y)) - 7, CInt(P.Max(Function(Q) Q.X)) + 7, CInt(P.Max(Function(Q) Q.Y)) + 7)
    End Function
    Private Function GruppenSchild(Index As Integer) As Rectangle
        Dim R = GruppenRand(Index)
        Return New Rectangle(R.Left + 8, R.Top + 8, 62, 22)
    End Function
    Private Function GruppenTreffer(Ort As Point) As Integer
        If Not EditAn AndAlso Not FolgeAktiv Then Return -1
        For I = 0 To WerkGruppen.Count - 1
            If GruppenSchild(I).Contains(Ort) Then Return I
        Next
        Return -1
    End Function
    Private Sub WerkGruppenZeichnen(Grafik As Graphics)
        If (Not EditAn AndAlso Not FolgeAktiv) OrElse Mass <= 0 Then Return
        For I = 0 To WerkGruppen.Count - 1
            Dim R = GruppenRand(I), S = GruppenSchild(I)
            If Ziehen AndAlso Not KopierAn AndAlso WerkGruppen(I).Teile.All(Function(N) Markiert.Contains(N - 1)) Then
                R.Offset(CInt(Versatz.X * Mass), CInt(-Versatz.Y * Mass))
                S.Offset(CInt(Versatz.X * Mass), CInt(-Versatz.Y * Mass))
            End If
            Dim Farbe = If(WerkGruppen(I).Teile.Any(Function(N) Markiert.Contains(N - 1)), Color.DarkMagenta, Color.DarkCyan)
            If FolgeQuelle = 1000000 + I Then Farbe = Color.DarkMagenta
            If FolgeZiel = 1000000 + I AndAlso FolgeQuelle >= 1000000 Then Farbe = Color.DarkOrange
            If FolgeQuelle >= 0 AndAlso FolgeGruppe(FolgeQuelle) >= 0 AndAlso FolgeGruppe(FolgeZiel) >= 0 AndAlso FolgeGruppe(FolgeQuelle) <> FolgeGruppe(FolgeZiel) Then
                If I = FolgeGruppe(FolgeQuelle) Then Farbe = Color.DarkMagenta
                If I = FolgeGruppe(FolgeZiel) Then Farbe = Color.DarkOrange
            End If
            Using Stift As New Pen(Farbe, 1) With {.DashStyle = DashStyle.Dash}, F As New SolidBrush(Farbe)
                Grafik.DrawRectangle(Stift, R)
                Grafik.FillRectangle(F, S)
            End Using
            TextRenderer.DrawText(Grafik, $"Gr. {I + 1}", Font, S, Color.White, TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
        Next
    End Sub
End Class
Partial Public Class Form1
    Private ArbeitsGruppen As New List(Of WerkGruppe)
    Private Sub GruppenAkt()
        ArbeitsGruppen = GruppenPlan.Erkennen(Konturen, Stand.Gruppen, Stand.Einzeln)
        Bild.WerkGruppenSetzen(Konturen, ArbeitsGruppen)
    End Sub
    Private Function ArbeitsFolge() As List(Of Integer)
        If Stand.Folge.Count > 0 Then Return KonturPlan.Reihenfolge(Konturen, Stand.Folge)
        Return GruppenPlan.Automatisch(Konturen, GruppenPlan.Erkennen(Konturen, Stand.Gruppen, Stand.Einzeln))
    End Function
    Private Sub GruppeAktion(Aktion As String, Auswahl As List(Of Integer))
        If Auswahl.Count = 0 Then
            StdDatei.Text = "Zuerst Konturen oder eine Gruppe markieren."
            Return
        End If
        Dim Manuell = Stand.Gruppen.Select(Function(G) New WerkGruppe With {.Teile = New List(Of Integer)(G.Teile)}).ToList()
        Dim Einzeln = New HashSet(Of Integer)(Stand.Einzeln)
        Dim Betroffen = ArbeitsGruppen.Where(Function(G) G.Teile.Any(Function(N) Auswahl.Contains(N))).ToList()
        For Each G In Betroffen
            Einzeln.UnionWith(G.Teile)
        Next
        Manuell.RemoveAll(Function(G) G.Teile.Any(Function(N) Auswahl.Contains(N)))
        If Aktion = "Gruppieren" Then
            If Auswahl.Count < 2 Then
                StdDatei.Text = "Zum Gruppieren mindestens zwei Konturen markieren."
                Return
            End If
            Manuell.Add(New WerkGruppe With {.Teile = Auswahl.Distinct().OrderBy(Function(N) N).ToList()})
        ElseIf Betroffen.Count = 0 Then
            StdDatei.Text = "Die Auswahl enthält keine Gruppe."
            Return
        End If
        Try
            GruppenPlan.Automatisch(Konturen, GruppenPlan.Erkennen(Konturen, Manuell, Einzeln.ToList()))
        Catch Fehler As IO.InvalidDataException
            StdDatei.Text = Fehler.Message
            Return
        End Try
        Stand.Gruppen = Manuell : Stand.Einzeln = Einzeln.OrderBy(Function(N) N).ToList()
        PlanNeu() : ProjektMerken()
        If Aktion = "Gruppe auflösen" Then Bild.GruppenAuswahlLeeren()
        StdDatei.Text = If(Aktion = "Gruppieren", "Gruppe angelegt", "Gruppe aufgelöst – Konturen bleiben einzeln") & If(Ungesichert, " · noch nicht gespeichert", " · gespeichert")
    End Sub
End Class
