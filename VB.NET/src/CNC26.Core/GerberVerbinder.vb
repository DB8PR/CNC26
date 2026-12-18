' Ordnet Gerber-Segmente anhand ihrer Endpunkte zu durchgehenden Konturen.
Public NotInheritable Class GerberVerbinder
    Private Const _Exakt As Double = 0.000001
    Private Sub New()
    End Sub
    Public Shared Function Verbinden(Linien As List(Of GerberLinie), FraeserD As Double, ByRef Luecken As Integer) As List(Of GerberLinie)
        Luecken = 0
        Dim Segmente = Linien.Where(Function(L) L.Fraesen).ToArray()
        Dim Enden = Segmente.SelectMany(Function(L) {New Punkt2(L.X1, L.Y1), New Punkt2(L.X2, L.Y2)}).ToArray()
        Dim Partner = Enumerable.Repeat(-1, Enden.Length).ToArray()
        Dim Gesperrt(Enden.Length - 1) As Boolean
        Paaren(Enden, Partner, Gesperrt, _Exakt, True)
        If Double.IsFinite(FraeserD) AndAlso FraeserD > _Exakt Then Paaren(Enden, Partner, Gesperrt, FraeserD, False)
        Dim Ergebnis As New List(Of GerberLinie)
        Dim Belegt(Segmente.Length - 1) As Boolean
        For I = 0 To Segmente.Length - 1
            If Belegt(I) Then Continue For
            Dim Start = I * 2, Kopf = Start
            While Partner(Kopf) >= 0
                Kopf = Partner(Kopf) Xor 1
                If Kopf = Start Then Exit While
            End While
            If Ergebnis.Count > 0 Then
                Dim Vorher = Ergebnis.Last()
                Ergebnis.Add(Strecke(New Punkt2(Vorher.X2, Vorher.Y2), Enden(Kopf), False))
            End If
            Dim Aktuell = Kopf
            While Not Belegt(Aktuell \ 2)
                Dim Vorlage = Segmente(Aktuell \ 2)
                Belegt(Aktuell \ 2) = True
                Dim Ende = Aktuell Xor 1
                Dim Linie = Strecke(Enden(Aktuell), Enden(Ende), True)
                Linie.Korrektur = Vorlage.Korrektur : Linie.Neu = Vorlage.Neu : Linie.Haltesteg = Vorlage.Haltesteg : Linie.Inaktiv = Vorlage.Inaktiv
                Ergebnis.Add(Linie)
                Aktuell = Partner(Ende)
                If Aktuell < 0 Then Exit While
                If Abstand2(Enden(Ende), Enden(Aktuell)) > _Exakt * _Exakt Then
                    Ergebnis.Add(Strecke(Enden(Ende), Enden(Aktuell), True))
                    Luecken += 1
                End If
            End While
        Next
        Return Ergebnis
    End Function
    Private Shared Sub Paaren(Enden As Punkt2(), Partner As Integer(), Gesperrt As Boolean(), Grenze As Double, Exakt As Boolean)
        Dim Kandidat = Enumerable.Repeat(-1, Enden.Length).ToArray()
        Dim Anzahl(Enden.Length - 1) As Integer
        Dim Grenze2 = Grenze * Grenze
        For I = 0 To Enden.Length - 1
            If Partner(I) >= 0 OrElse Gesperrt(I) Then Continue For
            For J = I + 1 To Enden.Length - 1
                If I \ 2 = J \ 2 OrElse Partner(J) >= 0 OrElse Gesperrt(J) Then Continue For
                If Abstand2(Enden(I), Enden(J)) > Grenze2 Then Continue For
                Anzahl(I) += 1 : Kandidat(I) = J
                Anzahl(J) += 1 : Kandidat(J) = I
            Next
        Next
        For I = 0 To Enden.Length - 1
            Dim J = Kandidat(I)
            If J > I AndAlso Anzahl(I) = 1 AndAlso Anzahl(J) = 1 Then
                Partner(I) = J : Partner(J) = I
            ElseIf Exakt AndAlso Anzahl(I) > 0 AndAlso Partner(I) < 0 Then
                Gesperrt(I) = True                                                                 ' Eine Verzweigung nicht über eine Lücke umgehen.
            End If
        Next
    End Sub
    Private Shared Function Abstand2(A As Punkt2, B As Punkt2) As Double
        Dim X = A.X - B.X, Y = A.Y - B.Y
        Return X * X + Y * Y
    End Function
    Private Shared Function Strecke(A As Punkt2, B As Punkt2, Fraesen As Boolean) As GerberLinie
        Return New GerberLinie With {.X1 = A.X, .Y1 = A.Y, .X2 = B.X, .Y2 = B.Y, .Fraesen = Fraesen}
    End Function
End Class
