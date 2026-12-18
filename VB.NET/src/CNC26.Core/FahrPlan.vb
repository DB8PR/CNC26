' Kürzeste Summe der Leerfahrten bei fester Konturfolge; geschlossene Umlaufrichtung bleibt erhalten.
Public NotInheritable Class FahrPlan
    Private Class Einstieg
        Public Anfang As Punkt2, Ende As Punkt2
        Public Index As Integer
        Public Rueck As Boolean
    End Class
    Private Sub New()
    End Sub
    Private Shared Function Abstand(A As Punkt2, B As Punkt2) As Double
        Return Math.Sqrt((A.X - B.X) ^ 2 + (A.Y - B.Y) ^ 2)
    End Function
    Public Shared Function Optimieren(Wege As List(Of GerberLinie)) As List(Of GerberLinie)
        Dim Gruppen As New List(Of List(Of GerberLinie)), Teil As List(Of GerberLinie) = Nothing
        For Each L In Wege
            If Not L.Fraesen Then
                Teil = Nothing
            Else
                If Teil Is Nothing Then
                    Teil = New List(Of GerberLinie) : Gruppen.Add(Teil)
                End If
                Teil.Add(L)
            End If
        Next
        If Gruppen.Count = 0 Then Return New List(Of GerberLinie)
        Dim Wahl As New List(Of List(Of Einstieg)), Kosten As New List(Of Double()), Vorher As New List(Of Integer())
        For Each G In Gruppen
            Dim A As New Punkt2(G(0).X1, G(0).Y1), B As New Punkt2(G.Last().X2, G.Last().Y2)
            Dim Varianten As New List(Of Einstieg)
            If Abstand(A, B) <= 0.000001 Then
                For I = 0 To G.Count - 1
                    Dim P As New Punkt2(G(I).X1, G(I).Y1)
                    Varianten.Add(New Einstieg With {.Anfang = P, .Ende = P, .Index = I})
                Next
            Else
                Varianten.Add(New Einstieg With {.Anfang = A, .Ende = B})
                Varianten.Add(New Einstieg With {.Anfang = B, .Ende = A, .Rueck = True})
            End If
            Wahl.Add(Varianten)
            Kosten.Add(Enumerable.Repeat(Double.PositiveInfinity, Varianten.Count).ToArray())
            Vorher.Add(New Integer(Varianten.Count - 1) {})
        Next
        Dim Start As New Punkt2(Wege(0).X1, Wege(0).Y1)
        For I = 0 To Wahl.Count - 1
            For J = 0 To Wahl(I).Count - 1
                If I = 0 Then
                    Kosten(I)(J) = Abstand(Start, Wahl(I)(J).Anfang)
                Else
                    For K = 0 To Wahl(I - 1).Count - 1
                        Dim Summe = Kosten(I - 1)(K) + Abstand(Wahl(I - 1)(K).Ende, Wahl(I)(J).Anfang)
                        If Summe < Kosten(I)(J) - 0.000000001 Then
                            Kosten(I)(J) = Summe : Vorher(I)(J) = K
                        End If
                    Next
                End If
            Next
        Next
        Dim Auswahl(Gruppen.Count - 1) As Integer
        Dim Gesamt = Wahl.Last().Select(Function(E, J) Kosten.Last()(J) + Abstand(E.Ende, Start)).ToArray()
        Auswahl(Auswahl.Length - 1) = Array.IndexOf(Gesamt, Gesamt.Min())
        For I = Auswahl.Length - 1 To 1 Step -1
            Auswahl(I - 1) = Vorher(I)(Auswahl(I))
        Next
        Dim Ergebnis As New List(Of GerberLinie), Ort = Start
        For I = 0 To Gruppen.Count - 1
            Dim E = Wahl(I)(Auswahl(I)), G = Gruppen(I)
            Ergebnis.Add(New GerberLinie With {.X1 = Ort.X, .Y1 = Ort.Y, .X2 = E.Anfang.X, .Y2 = E.Anfang.Y, .Fraesen = False})
            For J = 0 To G.Count - 1
                Dim L = G(If(E.Rueck, G.Count - 1 - J, (E.Index + J) Mod G.Count))
                Ergebnis.Add(New GerberLinie With {.X1 = If(E.Rueck, L.X2, L.X1), .Y1 = If(E.Rueck, L.Y2, L.Y1), .X2 = If(E.Rueck, L.X1, L.X2), .Y2 = If(E.Rueck, L.Y1, L.Y2), .Fraesen = True, .Korrektur = L.Korrektur, .Neu = L.Neu, .KonturNr = L.KonturNr, .QuellIndex = L.QuellIndex, .Inaktiv = L.Inaktiv})
            Next
            Ort = E.Ende
        Next
        Ergebnis.Add(New GerberLinie With {.X1 = Ort.X, .Y1 = Ort.Y, .X2 = Start.X, .Y2 = Start.Y, .Fraesen = False})
        Return Ergebnis
    End Function
    Friend Shared Function InaktiveAuslassen(Wege As List(Of GerberLinie)) As List(Of GerberLinie)
        If Not Wege.Any(Function(L) L.Inaktiv) Then Return Wege
        Dim Ergebnis As New List(Of GerberLinie), Ort As New Punkt2(0, 0)
        For Each Linie In Wege
            If Linie.Inaktiv OrElse (Not Linie.Fraesen AndAlso Not Linie.Haltesteg) Then Continue For
            If Ort.X <> Linie.X1 OrElse Ort.Y <> Linie.Y1 Then
                Ergebnis.Add(New GerberLinie With {.X1 = Ort.X, .Y1 = Ort.Y, .X2 = Linie.X1, .Y2 = Linie.Y1, .Fraesen = False})
            End If
            Ergebnis.Add(Linie)
            Ort = New Punkt2(Linie.X2, Linie.Y2)
        Next
        If Ort.X <> 0 OrElse Ort.Y <> 0 Then Ergebnis.Add(New GerberLinie With {.X1 = Ort.X, .Y1 = Ort.Y, .Fraesen = False})
        Return Ergebnis
    End Function
End Class
