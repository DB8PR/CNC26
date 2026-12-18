Imports CNC26.Core
' Gültige Tauschaktionen werden sofort wirksam; Escape beendet nur den Auswahlmodus.
Partial Public Class ZeichenFeld
    Public Event FolgeAbbruch()
    Public Event FolgeNeu(Folge As List(Of Integer))
    Public Event FolgeHinweis(Text As String)
    Private FolgeKonturen As New List(Of KonturDaten)
    Private FolgeBasis As New List(Of Integer)
    Private FolgeQuelle As Integer = -1, FolgeZiel As Integer = -1
    Private FolgeMaus As Point
    Public ReadOnly Property FolgeAktiv As Boolean
        Get
            Return FolgeKonturen.Count > 0
        End Get
    End Property
    Public Sub FolgeStart(Konturen As List(Of KonturDaten), Folge As List(Of Integer))
        FolgeKonturen = Konturen : FolgeBasis = New List(Of Integer)(Folge)
        FolgeZugEnde()
        Focus() : Invalidate()
    End Sub
    Public Sub FolgeEnde()
        FolgeZugEnde()
        FolgeKonturen = New List(Of KonturDaten) : FolgeBasis.Clear()
        Invalidate()
    End Sub
    Public Function FolgeErgebnis() As List(Of Integer)
        Return New List(Of Integer)(FolgeBasis)
    End Function
    Public Sub FolgeAuto()
        FolgeZugEnde()
        FolgeBasis = GruppenPlan.Automatisch(FolgeKonturen, WerkGruppen)
        RaiseEvent FolgeNeu(FolgeErgebnis())
        Invalidate()
    End Sub
    Private Sub FolgeZugEnde()
        FolgeQuelle = -1 : FolgeZiel = -1
        Capture = False : Cursor = Cursors.Default
        Invalidate()
    End Sub
    Private Function FolgeSchild(K As KonturDaten) As Rectangle
        Dim P = Punkt(K.Punkte(0).X, K.Punkte(0).Y)
        Return New Rectangle(CInt(P.X) + 3, CInt(P.Y) + 3, 32, 24)
    End Function
    Private Function FolgeTreffer(Ort As Point) As Integer
        For Each K In FolgeKonturen
            If FolgeSchild(K).Contains(Ort) Then Return K.Nummer
        Next
        Dim G = GruppenTreffer(Ort)
        If G >= 0 Then Return 1000000 + G
        Dim Beste As Double = 10, Nummer As Integer = -1
        For Each K In FolgeKonturen
            For I = 0 To If(K.Geschlossen, K.Punkte.Count, K.Punkte.Count - 1) - 1
                Dim A = Punkt(K.Punkte(I).X, K.Punkte(I).Y), B = Punkt(K.Punkte((I + 1) Mod K.Punkte.Count).X, K.Punkte((I + 1) Mod K.Punkte.Count).Y)
                Dim DX = CDbl(B.X - A.X), DY = CDbl(B.Y - A.Y), D = DX * DX + DY * DY
                Dim T = If(D = 0, 0, Math.Clamp(((Ort.X - A.X) * DX + (Ort.Y - A.Y) * DY) / D, 0, 1))
                Dim Abstand = Math.Sqrt((Ort.X - A.X - T * DX) ^ 2 + (Ort.Y - A.Y - T * DY) ^ 2)
                If Abstand < Beste Then Beste = Abstand : Nummer = K.Nummer
            Next
        Next
        Return Nummer
    End Function
    Private Function FolgeMausDown(E As MouseEventArgs) As Boolean
        If Not FolgeAktiv Then Return False
        If E.Button = MouseButtons.Left AndAlso Mass > 0 Then
            Focus()
            FolgeQuelle = FolgeTreffer(E.Location) : FolgeMaus = E.Location : FolgeZiel = -1
            If FolgeQuelle >= 0 Then Capture = True : Cursor = Cursors.Hand
            Invalidate()
        End If
        Return True
    End Function
    Private Function FolgeMausMove(E As MouseEventArgs) As Boolean
        If Not FolgeAktiv Then Return False
        FolgeMaus = E.Location
        If FolgeQuelle >= 0 Then FolgeZiel = FolgeTreffer(E.Location)
        Cursor = If(FolgeQuelle >= 0 OrElse FolgeTreffer(E.Location) >= 0, Cursors.Hand, Cursors.Default)
        Invalidate()
        Return True
    End Function
    Private Function FolgeMausUp(E As MouseEventArgs) As Boolean
        If Not FolgeAktiv Then Return False
        If E.Button <> MouseButtons.Left Then Return True
        Dim Quelle = FolgeQuelle, Ziel = If(Mass > 0, FolgeTreffer(E.Location), -1)
        FolgeZugEnde()
        If Quelle >= 0 AndAlso Ziel >= 0 AndAlso Quelle <> Ziel Then
            Dim QuellGruppe = FolgeGruppe(Quelle), ZielGruppe = FolgeGruppe(Ziel)
            If QuellGruppe >= 0 AndAlso ZielGruppe >= 0 AndAlso QuellGruppe <> ZielGruppe Then
                Quelle = 1000000 + QuellGruppe : Ziel = 1000000 + ZielGruppe
            ElseIf QuellGruppe >= 0 AndAlso QuellGruppe = ZielGruppe AndAlso (Quelle >= 1000000 OrElse Ziel >= 1000000) Then
                Return True
            End If
            If Quelle >= 1000000 OrElse Ziel >= 1000000 Then
                If Quelle < 1000000 OrElse Ziel < 1000000 Then
                    RaiseEvent FolgeHinweis("Gruppenschild auf ein anderes Gruppenschild ziehen; Konturennummer auf Konturennummer.")
                    Return True
                End If
                Dim AGr = WerkGruppen(Quelle - 1000000).Teile, BGr = WerkGruppen(Ziel - 1000000).Teile
                Dim ABlock = FolgeBasis.Where(Function(N) AGr.Contains(N)).ToList(), BBlock = FolgeBasis.Where(Function(N) BGr.Contains(N)).ToList()
                Dim GruppenFolge As New List(Of Integer), AAn As Boolean, BAn As Boolean
                For Each N In FolgeBasis
                    If AGr.Contains(N) Then
                        If Not AAn Then GruppenFolge.AddRange(BBlock) : AAn = True
                    ElseIf BGr.Contains(N) Then
                        If Not BAn Then GruppenFolge.AddRange(ABlock) : BAn = True
                    Else
                        GruppenFolge.Add(N)
                    End If
                Next
                If Not KonturPlan.FolgeSicher(FolgeKonturen, GruppenFolge) Then
                    RaiseEvent FolgeHinweis("Gruppentausch würde Innen-vor-Außen verletzen.")
                    Return True
                End If
                FolgeBasis = GruppenFolge : RaiseEvent FolgeNeu(FolgeErgebnis())
                Return True
            End If
            Dim A = FolgeBasis.IndexOf(Quelle), B = FolgeBasis.IndexOf(Ziel)
            Dim Neu = FolgeErgebnis()
            Neu(A) = Ziel : Neu(B) = Quelle
            Dim Angepasst = Not KonturPlan.FolgeSicher(FolgeKonturen, Neu)
            If Angepasst Then Neu = KonturPlan.FolgeKorrigieren(FolgeKonturen, Neu)
            FolgeBasis = Neu
            RaiseEvent FolgeNeu(FolgeErgebnis())
            If Angepasst Then
                RaiseEvent EditorHinweis("Gewünschter Tausch übernommen; abhängige Außenkonturen wurden hinter ihre Innenkonturen verschoben.")
                RaiseEvent FolgeHinweis("Hinweis: Innen-vor-Außen automatisch berücksichtigt")
            End If
        End If
        Return True
    End Function
    Private Function FolgeKlick(E As MouseEventArgs) As Boolean
        Return FolgeAktiv
    End Function
    Private Function FolgeGruppe(Nummer As Integer) As Integer
        If Nummer >= 1000000 Then Return Nummer - 1000000
        Return WerkGruppen.FindIndex(Function(G) G.Teile.Contains(Nummer))
    End Function
    Private Sub FolgeZeichnen(G As Graphics)
        If Not FolgeAktiv Then Return
        Dim Liste = FolgeErgebnis()
        For Each K In FolgeKonturen
            Dim R = FolgeSchild(K)
            Using F As New SolidBrush(If(K.Nummer = FolgeQuelle, Color.DarkMagenta, If(K.Nummer = FolgeZiel AndAlso FolgeQuelle >= 0, Color.DarkOrange, Color.Navy)))
                G.FillRectangle(F, R)
            End Using
            TextRenderer.DrawText(G, (Liste.IndexOf(K.Nummer) + 1).ToString(), Font, R, Color.White, TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
        Next
        If FolgeQuelle >= 0 Then
            Dim R As New Rectangle(FolgeMaus.X + 12, FolgeMaus.Y + 12, 32, 24)
            Using F As New SolidBrush(Color.DarkMagenta)
                G.FillRectangle(F, R)
            End Using
            Dim Text = If(FolgeQuelle >= 1000000, $"G{FolgeQuelle - 1000000 + 1}", (Liste.IndexOf(FolgeQuelle) + 1).ToString())
            TextRenderer.DrawText(G, Text, Font, R, Color.White, TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
        End If
    End Sub
End Class
Partial Public Class Form1
    Private Sub FolgeSpeichern(Folge As List(Of Integer))
        Stand.Folge = New List(Of Integer)(Folge)
        PlanNeu() : ProjektMerken()
        If Ungesichert Then
            StdDatei.Text = If(ProjektPfad = "", "Fräsfolge geändert – Werkstück mit Strg+S erstmals speichern.", "Fräsfolge geändert – NICHT GESPEICHERT; Schreibfehler prüfen.")
        Else
            StdDatei.Text = "Fräsfolge gespeichert: " & IO.Path.GetFileName(ProjektPfad)
        End If
    End Sub
    Private Sub FolgeAktion(Aktion As String)
        Select Case Aktion
            Case "Fräsfolge"
                EntwurfFertig()
                If Konturen.Count = 0 Then Return
                SeiteZeigen(0)
                AutoModusSetzen(False)
                Vorschau.EditSetzen(True)
                Vorschau.FolgeMarkieren(True)
                GruppenAkt()
                Bild.FolgeStart(Konturen, ArbeitsFolge())
                DiagnoseEintrag("Fräsfolge: Ziehen innerhalb einer Gruppe tauscht einzelne Konturen; Ziehen zwischen Gruppen tauscht ganze Werkstücke. Auch Gr. 1/Gr. 2 sind ziehbar. Änderungen werden sofort gespeichert. Escape beendet.")
            Case "Automatisch: innen zuerst"
                If Bild.FolgeAktiv Then Bild.FolgeAuto()
            Case "Abbrechen", "Fertig"
                If Not Bild.FolgeAktiv Then Return
                Bild.FolgeEnde()
                Vorschau.FolgeMarkieren(False)
                Vorschau.EditSetzen(False)
        End Select
    End Sub
End Class
