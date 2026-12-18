Imports System.Text.Json
' Die Ablage enthält nur ausgewählte Konturen und ihre Zusatzdaten, keine Quellpfade/Originaldateien.
Public NotInheritable Class KopierPlan
    Private Sub New()
    End Sub
    Public Shared Function Auswahl(Stand As WerkstueckDaten, Nummern As List(Of Integer)) As WerkstueckDaten
        Dim K = KonturPlan.Erkennen(Stand.Koordinaten)
        Dim Wahl = Nummern.Distinct().OrderBy(Function(N) N).ToList()
        If Wahl.Count = 0 OrElse Wahl.Any(Function(N) Not K.Any(Function(T) T.Nummer = N)) Then Throw New IO.InvalidDataException("Zuerst Konturen zum Kopieren markieren.")
        Dim Weg = K.Select(Function(T) T.Nummer).Where(Function(N) Not Wahl.Contains(N)).ToList()
        Dim Paket = If(Weg.Count = 0, JsonSerializer.Deserialize(Of WerkstueckDaten)(JsonSerializer.Serialize(Stand)), KonturBearbeitung.Loeschen(Stand, Weg))
        Dim Karte = Wahl.Select(Function(N, I) New With {.Alt = N, .Neu = I + 1}).ToDictionary(Function(T) T.Alt, Function(T) T.Neu)
        Paket.Gruppen = GruppenPlan.Erkennen(K, Stand.Gruppen, Stand.Einzeln).Where(Function(G) G.Teile.All(Function(N) Karte.ContainsKey(N))).Select(Function(G) New WerkGruppe With {.Teile = G.Teile.Select(Function(N) Karte(N)).ToList()}).ToList()
        Dim Folge = If(Stand.Folge.Count > 0, Stand.Folge, GruppenPlan.Automatisch(K, GruppenPlan.Erkennen(K, Stand.Gruppen, Stand.Einzeln)))
        Paket.Folge = Folge.Where(Function(N) Karte.ContainsKey(N)).Select(Function(N) Karte(N)).ToList()
        Dim Nummer As Integer = 0, Anfang As Boolean = True
        For Each L In Paket.Koordinaten
            If Not L.Fraesen Then
                Anfang = True
                Continue For
            End If
            If Anfang Then Nummer += 1 : Anfang = False
            Dim Original = K.Single(Function(T) T.Nummer = Wahl(Nummer - 1))
            If L.Korrektur = FraesSeite.Automatisch Then L.Korrektur = If(Not Original.Geschlossen, FraesSeite.Mittig, If(Original.Ebene Mod 2 = 0, FraesSeite.Aussen, FraesSeite.Innen))
        Next
        Paket.Original = Array.Empty(Of Byte)() : Paket.Quelle = "" : Paket.QuelleHash = "" : Paket.QuelleUtc = DateTime.MinValue
        Paket.Format = "CNC26" : Paket.Version = 1
        ProjektDatei.Pruefen(Paket)
        Return Paket
    End Function
    Public Shared Function Einfuegen(Ziel As WerkstueckDaten, Paket As WerkstueckDaten, DX As Double, DY As Double) As WerkstueckDaten
        ProjektDatei.Pruefen(Paket)
        If Not Double.IsFinite(DX) OrElse Not Double.IsFinite(DY) Then Throw New IO.InvalidDataException("Ungültige Einfügeposition.")
        Dim Anzahl = KonturPlan.Erkennen(Ziel.Koordinaten).Count
        Dim Neu = JsonSerializer.Deserialize(Of WerkstueckDaten)(JsonSerializer.Serialize(Ziel))
        Dim Kopie = JsonSerializer.Deserialize(Of WerkstueckDaten)(JsonSerializer.Serialize(Paket))
        Dim Ort = If(Neu.Koordinaten.Count = 0, New Punkt2(0, 0), New Punkt2(Neu.Koordinaten.Last().X2, Neu.Koordinaten.Last().Y2))
        For Each L In Kopie.Koordinaten
            L.X1 += DX : L.Y1 += DY : L.X2 += DX : L.Y2 += DY
            If Not L.Fraesen Then L.X1 = Ort.X : L.Y1 = Ort.Y
            Neu.Koordinaten.Add(L)
            Ort = New Punkt2(L.X2, L.Y2)
        Next
        For Each S In Kopie.Stege
            S.Kontur += Anzahl : Neu.Stege.Add(S)
        Next
        For Each G In Kopie.Gruppen
            G.Teile = G.Teile.Select(Function(N) N + Anzahl).ToList() : Neu.Gruppen.Add(G)
        Next
        Neu.Einzeln.AddRange(Kopie.Einzeln.Select(Function(N) N + Anzahl))
        If Neu.Folge.Count > 0 Then Neu.Folge.AddRange(Kopie.Folge.Select(Function(N) N + Anzahl))
        Return Neu
    End Function
End Class
