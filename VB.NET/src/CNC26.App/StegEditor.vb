Imports CNC26.Core
Partial Public Class ZeichenFeld
    Public Event StegWunsch(Kontur As Integer, Anteil As Double)
    Public Event StegEntfernen(Index As Integer)
    Private StegKonturen As New List(Of KonturDaten)
    Private Stege As New List(Of HalteSteg)
    Public Sub StegeSetzen(Konturen As List(Of KonturDaten), Daten As List(Of HalteSteg))
        StegKonturen = Konturen : Stege = Daten
        Invalidate()
    End Sub
    Public Sub StegModusWechsel()
        WerkzeugWahl("Haltesteg")
        RaiseEvent EditorHinweis("Haltesteg: LM auf eine Kontur setzt den Steg. Breite aus Einstellungen → Werkzeug; RM auf Markierung entfernt ihn. Escape beendet den Modus.")
    End Sub
    Private Function StegTreffer(Ort As Point) As Integer
        For I = 0 To Stege.Count - 1
            Dim S = Stege(I), K = StegKonturen.FirstOrDefault(Function(A) A.Nummer = S.Kontur)
            If K Is Nothing Then Continue For
            Dim P = StegPlan.Position(K, S.Anteil)
            If Ziehen AndAlso Not KopierAn AndAlso Markiert.Contains(K.Nummer - 1) Then P = New Punkt2(P.X + Versatz.X, P.Y + Versatz.Y)
            Dim Q = Punkt(P.X, P.Y)
            If Math.Abs(Q.X - Ort.X) <= 10 AndAlso Math.Abs(Q.Y - Ort.Y) <= 10 Then Return I
        Next
        Return -1
    End Function
    Private Function StegKlick(E As MouseEventArgs) As Boolean
        If Not EditAn OrElse Mass <= 0 Then Return False
        Dim Index = StegTreffer(E.Location)
        If E.Button = MouseButtons.Right AndAlso Index >= 0 Then
            Dim Menu As New ContextMenuStrip()
            Menu.Items.Add("Haltesteg entfernen", Nothing, Sub() RaiseEvent StegEntfernen(Index))
            AddHandler Menu.Closed, Sub() BeginInvoke(New Action(Sub() Menu.Dispose()))
            Menu.Show(Me, E.Location)
            Return True
        End If
        If Modus <> "Haltesteg" Then Return False
        If E.Button <> MouseButtons.Left Then Return True
        Dim Beste As Double = 10, Nummer As Integer = -1, Anteil As Double
        For Each K In StegKonturen
            Dim Gesamt As Double = 0, Weg As Double = 0
            Dim Anzahl = If(K.Geschlossen, K.Punkte.Count, K.Punkte.Count - 1)
            For I = 0 To Anzahl - 1
                Gesamt += StegPlan.Laenge(K.Punkte(I), K.Punkte((I + 1) Mod K.Punkte.Count))
            Next
            For I = 0 To Anzahl - 1
                Dim A = K.Punkte(I), B = K.Punkte((I + 1) Mod K.Punkte.Count)
                Dim P = Punkt(A.X, A.Y), Q = Punkt(B.X, B.Y), DX = CDbl(Q.X - P.X), DY = CDbl(Q.Y - P.Y), L = DX * DX + DY * DY
                Dim T = If(L = 0, 0, Math.Clamp(((E.X - P.X) * DX + (E.Y - P.Y) * DY) / L, 0, 1))
                Dim D = Math.Sqrt((E.X - P.X - T * DX) ^ 2 + (E.Y - P.Y - T * DY) ^ 2)
                Dim Lang = StegPlan.Laenge(A, B)
                If D < Beste AndAlso Gesamt > 0 Then
                    Beste = D : Nummer = K.Nummer : Anteil = (Weg + T * Lang) / Gesamt
                End If
                Weg += Lang
            Next
        Next
        If Nummer >= 0 Then RaiseEvent StegWunsch(Nummer, Anteil)
        Return True
    End Function
    Private Sub StegeZeichnen(G As Graphics)
        If Mass <= 0 Then Return
        For Each S In Stege
            Dim K = StegKonturen.FirstOrDefault(Function(A) A.Nummer = S.Kontur)
            If K Is Nothing Then Continue For
            Dim P = StegPlan.Position(K, S.Anteil), Q = Punkt(P.X, P.Y)
            Using Stift As New Pen(Color.DarkGreen, 3), F As New SolidBrush(Color.White)
                G.FillRectangle(F, Q.X - 5, Q.Y - 5, 10, 10)
                G.DrawRectangle(Stift, Q.X - 5, Q.Y - 5, 10, 10)
            End Using
        Next
    End Sub
End Class
Partial Public Class Form1
    Private Sub StegSetzen(Nummer As Integer, Anteil As Double)
        Dim S As New HalteSteg With {.Kontur = Nummer, .Anteil = Anteil, .Breite = EinstWerte.StegVorgabe()}
        Dim Test = New List(Of HalteSteg)(Stand.Stege) From {S}
        Try
            Dim Folge = ArbeitsFolge()
            Dim Wege = KonturPlan.Berechnen(Konturen, FraeserD, Folge)
            StegPlan.Anwenden(Wege, Konturen, Folge, Test, FraeserD)
        Catch Fehler As IO.InvalidDataException
            DiagnoseEintrag("Haltesteg nicht gesetzt: " & Fehler.Message)
            Return
        End Try
        Stand.Stege.Add(S)
        PlanNeu() : ProjektMerken()
        DiagnoseEintrag($"Haltesteg gesetzt: {S.Breite:0.###} mm; Überfahrt einschließlich Fräserbreite. Z-Anhebung ist für den späteren Maschinenbetrieb vorgesehen.")
    End Sub
    Private Sub StegLoeschen(Index As Integer)
        If Index < 0 OrElse Index >= Stand.Stege.Count Then Return
        Stand.Stege.RemoveAt(Index)
        PlanNeu() : ProjektMerken()
    End Sub
End Class
