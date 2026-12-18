Imports System.Text.Json
' Entfernen nummeriert nur verbleibende Konturen und ihre Zusatzdaten neu.
Public NotInheritable Class KonturBearbeitung
    Private Sub New()
    End Sub
    Public Shared Function Loeschen(Stand As WerkstueckDaten, Auswahl As List(Of Integer)) As WerkstueckDaten
        Dim Neu = JsonSerializer.Deserialize(Of WerkstueckDaten)(JsonSerializer.Serialize(Stand))
        Dim Teile As New List(Of List(Of GerberLinie)), Teil As List(Of GerberLinie) = Nothing
        For Each L In Neu.Koordinaten
            If Not L.Fraesen Then
                Teil = Nothing
            Else
                If Teil Is Nothing Then
                    Teil = New List(Of GerberLinie) : Teile.Add(Teil)
                End If
                Teil.Add(L)
            End If
        Next
        If Auswahl.Count = 0 OrElse Auswahl.Any(Function(N) N < 1 OrElse N > Teile.Count) Then Throw New IO.InvalidDataException("Keine gültige Konturauswahl zum Löschen.")
        Dim Karte As New Dictionary(Of Integer, Integer), Wege As New List(Of GerberLinie), Ort As New Punkt2(0, 0)
        For I = 0 To Teile.Count - 1
            If Auswahl.Contains(I + 1) Then Continue For
            Karte.Add(I + 1, Karte.Count + 1)
            Dim G = Teile(I)
            Wege.Add(New GerberLinie With {.X1 = Ort.X, .Y1 = Ort.Y, .X2 = G(0).X1, .Y2 = G(0).Y1, .Fraesen = False})
            Wege.AddRange(G)
            Ort = New Punkt2(G.Last().X2, G.Last().Y2)
        Next
        Neu.Koordinaten = Wege
        Neu.Stege = Neu.Stege.Where(Function(S) Karte.ContainsKey(S.Kontur)).ToList()
        For Each S In Neu.Stege
            S.Kontur = Karte(S.Kontur)
        Next
        Neu.Folge = Neu.Folge.Where(Function(N) Karte.ContainsKey(N)).Select(Function(N) Karte(N)).ToList()
        Neu.Einzeln = Neu.Einzeln.Where(Function(N) Karte.ContainsKey(N)).Select(Function(N) Karte(N)).ToList()
        For Each G In Neu.Gruppen
            G.Teile = G.Teile.Where(Function(N) Karte.ContainsKey(N)).Select(Function(N) Karte(N)).ToList()
        Next
        Neu.Gruppen.RemoveAll(Function(G) G.Teile.Count < 2)
        Return Neu
    End Function
End Class
