' Haltestege bleiben Zusatzdaten; die Sollkontur wird nicht zerschnitten.
Public Class HalteSteg
    Public Property Kontur As Integer
    Public Property Anteil As Double
    Public Property Breite As Double
End Class
Public NotInheritable Class StegPlan
    Private Sub New()
    End Sub
    Public Shared Function Laenge(A As Punkt2, B As Punkt2) As Double
        Return Math.Sqrt((B.X - A.X) ^ 2 + (B.Y - A.Y) ^ 2)
    End Function
    Public Shared Function Position(K As KonturDaten, Anteil As Double) As Punkt2
        Dim P = New List(Of Punkt2)(K.Punkte)
        If K.Geschlossen Then P.Add(P(0))
        Dim Gesamt As Double = 0
        For I = 1 To P.Count - 1
            Gesamt += Laenge(P(I - 1), P(I))
        Next
        Dim Rest = Anteil * Gesamt
        For I = 1 To P.Count - 1
            Dim L = Laenge(P(I - 1), P(I))
            If Rest <= L OrElse I = P.Count - 1 Then
                Dim T = If(L = 0, 0, Math.Clamp(Rest / L, 0, 1))
                Return New Punkt2(P(I - 1).X + T * (P(I).X - P(I - 1).X), P(I - 1).Y + T * (P(I).Y - P(I - 1).Y))
            End If
            Rest -= L
        Next
        Return P(0)
    End Function
    Public Shared Sub Pruefen(Konturen As List(Of KonturDaten), Stege As List(Of HalteSteg))
        If Stege Is Nothing Then Throw New IO.InvalidDataException("Haltestegdaten fehlen.")
        For Each S In Stege
            If S Is Nothing OrElse Not Double.IsFinite(S.Anteil) OrElse S.Anteil < 0 OrElse S.Anteil > 1 OrElse Not Double.IsFinite(S.Breite) OrElse S.Breite <= 0 OrElse S.Breite > 100 OrElse Not Konturen.Any(Function(K) K.Nummer = S.Kontur) Then Throw New IO.InvalidDataException("Ungültiger Haltesteg.")
        Next
    End Sub
    Public Shared Function Anwenden(Wege As List(Of GerberLinie), Konturen As List(Of KonturDaten), Folge As List(Of Integer), Stege As List(Of HalteSteg), Durchmesser As Double) As List(Of GerberLinie)
        Pruefen(Konturen, Stege)
        If Stege.Count = 0 Then Return FahrPlan.InaktiveAuslassen(Wege)
        Dim Ergebnis As New List(Of GerberLinie), Index As Integer = 0, Nummer As Integer = 0
        While Index < Wege.Count
            If Not Wege(Index).Fraesen Then
                Ergebnis.Add(Wege(Index)) : Index += 1 : Continue While
            End If
            Dim Bahn As New List(Of GerberLinie)
            While Index < Wege.Count AndAlso Wege(Index).Fraesen
                Bahn.Add(Wege(Index)) : Index += 1
            End While
            Dim KonturNr = If(Bahn(0).KonturNr > 0, Bahn(0).KonturNr, Folge(Nummer))
            Dim K = Konturen.Single(Function(A) A.Nummer = KonturNr)
            Nummer += 1
            Dim Gesamt = Bahn.Sum(Function(L) Laenge(New Punkt2(L.X1, L.Y1), New Punkt2(L.X2, L.Y2)))
            Dim Bereiche As New List(Of (A As Double, B As Double))
            For Each S In Stege.Where(Function(A) A.Kontur = K.Nummer)
                Dim P = Position(K, S.Anteil), Beste As Double = Double.PositiveInfinity, Mitte As Double, Weg As Double = 0
                For Each L In Bahn
                    Dim DX = L.X2 - L.X1, DY = L.Y2 - L.Y1, Q = DX * DX + DY * DY
                    Dim T = If(Q = 0, 0, Math.Clamp(((P.X - L.X1) * DX + (P.Y - L.Y1) * DY) / Q, 0, 1))
                    Dim D = Laenge(P, New Punkt2(L.X1 + T * DX, L.Y1 + T * DY))
                    If D < Beste Then Beste = D : Mitte = Weg + T * Math.Sqrt(Q)
                    Weg += Math.Sqrt(Q)
                Next
                ' Werkzeugradius an beiden Stegenden zusätzlich freistellen.
                Dim Halb = (S.Breite + Durchmesser) / 2
                If 2 * Halb >= Gesamt Then Throw New IO.InvalidDataException($"Haltesteg an Kontur {K.Nummer} ist zu breit.")
                For Each Versatz In If(K.Geschlossen, New Double() {-Gesamt, 0, Gesamt}, New Double() {0})
                    Dim A = Math.Max(0, Mitte - Halb + Versatz), B = Math.Min(Gesamt, Mitte + Halb + Versatz)
                    If B > A Then Bereiche.Add((A, B))
                Next
            Next
            Dim Ort As Double = 0, Schnitt As Double = 0
            For Each L In Bahn
                Dim Lang = Laenge(New Punkt2(L.X1, L.Y1), New Punkt2(L.X2, L.Y2))
                If Lang <= 0 Then Continue For
                Dim Grenzen = Bereiche.SelectMany(Function(R) New Double() {R.A, R.B}).Where(Function(T) T > Ort AndAlso T < Ort + Lang).Concat(New Double() {Ort, Ort + Lang}).Distinct().OrderBy(Function(T) T).ToList()
                For J = 1 To Grenzen.Count - 1
                    Dim A = Grenzen(J - 1), B = Grenzen(J), Mitte = (A + B) / 2
                    Dim Steg = Bereiche.Any(Function(R) Mitte >= R.A AndAlso Mitte <= R.B)
                    Dim T1 = (A - Ort) / Lang, T2 = (B - Ort) / Lang
                    Ergebnis.Add(New GerberLinie With {.X1 = L.X1 + T1 * (L.X2 - L.X1), .Y1 = L.Y1 + T1 * (L.Y2 - L.Y1), .X2 = L.X1 + T2 * (L.X2 - L.X1), .Y2 = L.Y1 + T2 * (L.Y2 - L.Y1), .Fraesen = Not Steg, .Haltesteg = Steg, .KonturNr = K.Nummer, .QuellIndex = L.QuellIndex, .Inaktiv = L.Inaktiv})
                    If Not Steg Then Schnitt += B - A
                Next
                Ort += Lang
            Next
            If Schnitt < 0.001 Then Throw New IO.InvalidDataException($"Haltestege überdecken die gesamte Kontur {K.Nummer}.")
        End While
        Return FahrPlan.InaktiveAuslassen(Ergebnis)
    End Function
End Class
