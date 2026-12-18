Imports CNC26.Core
Imports System.Text.Json
Partial Public Class ZeichenFeld
    Public Event LoeschWunsch(Nummern As List(Of Integer))
    Public Event RueckWunsch()
    Public Sub AuswahlLoeschen()
        If Not EditAn OrElse Modus <> "" OrElse Ziehen OrElse RahmenZug Then Return
        If Markiert.Count = 0 Then
            RaiseEvent EditorHinweis("Zuerst Konturen markieren, dann Entf drücken.")
            Return
        End If
        RaiseEvent LoeschWunsch(Markiert.Select(Function(N) N + 1).OrderBy(Function(N) N).ToList())
    End Sub
    Public Sub EditorVerwerfen()
        If Ziehen Then BildVerwerfen(False)
        Entwurf.Clear() : Modus = "" : Ziehen = False : RahmenZug = False : KopierAn = False : KopieWiederholen = False
        Markiert.Clear() : Auswahl = -1 : RechtsLinie = -1 : Versatz = New Punkt2(0, 0) : Capture = False
        RaiseEvent EditorModus("")
        Invalidate()
    End Sub
End Class
Partial Public Class Form1
    Private Class RueckDaten
        Public Property Wege As New List(Of GerberLinie)
        Public Property Stege As New List(Of HalteSteg)
        Public Property Gruppen As New List(Of WerkGruppe)
        Public Property Einzeln As New List(Of Integer)
        Public Property Folge As New List(Of Integer)
        Public Property Durchmesser As Double
        Public Property Tempo As Double
    End Class
    Private ReadOnly RueckListe As New List(Of String)
    Private RueckBasis As String
    Private RueckAkt As Boolean
    Private Function RueckInhalt() As String
        Return JsonSerializer.Serialize(New RueckDaten With {.Wege = Soll, .Stege = Stand.Stege, .Gruppen = Stand.Gruppen, .Einzeln = Stand.Einzeln, .Folge = Stand.Folge, .Durchmesser = FraeserD, .Tempo = VorschauTempo})
    End Function
    Private Sub RueckNeu()
        RueckListe.Clear() : RueckBasis = RueckInhalt()
    End Sub
    Private Sub RueckMerken()
        Dim Neu = RueckInhalt()
        If Not RueckAkt AndAlso RueckBasis IsNot Nothing AndAlso Neu <> RueckBasis Then
            RueckListe.Add(RueckBasis)
            If RueckListe.Count > 50 Then RueckListe.RemoveAt(0)
        End If
        RueckBasis = Neu
    End Sub
    Private Sub KonturenLoeschen(Nummern As List(Of Integer))
        Stand.Koordinaten = Soll
        Dim Neu As WerkstueckDaten
        Try
            Neu = KonturBearbeitung.Loeschen(Stand, Nummern)
        Catch Fehler As IO.InvalidDataException
            StdDatei.Text = Fehler.Message
            Return
        End Try
        FolgeAktion("Abbrechen") : Bild.EditorVerwerfen()
        Stand = Neu
        ArbeitUebernehmen(Neu.Koordinaten)
        StdDatei.Text = $"{Nummern.Distinct().Count()} Konturen gelöscht · Strg+Z: rückgängig" & If(Ungesichert, " · noch nicht gespeichert", " · gespeichert")
    End Sub
    Private Sub Rueckgaengig()
        If RueckListe.Count = 0 Then
            StdDatei.Text = "Keine Änderung zum Rückgängigmachen."
            Return
        End If
        Dim Daten = JsonSerializer.Deserialize(Of RueckDaten)(RueckListe.Last())
        RueckListe.RemoveAt(RueckListe.Count - 1)
        FolgeAktion("Abbrechen") : Bild.EditorVerwerfen()
        RueckAkt = True : LadeAkt = True
        Try
            Try
                Stand.Stege = Daten.Stege : Stand.Gruppen = Daten.Gruppen : Stand.Einzeln = Daten.Einzeln : Stand.Folge = Daten.Folge
                FraeserD = Daten.Durchmesser : VorschauTempo = Daten.Tempo
                EinstWerte.ProjektWerte(FraeserD, VorschauTempo)
                ArbeitUebernehmen(Daten.Wege)
            Finally
                LadeAkt = False
            End Try
            ProjektMerken()
        Finally
            RueckAkt = False
        End Try
        StdDatei.Text = "Änderung rückgängig gemacht" & If(Ungesichert, " · noch nicht gespeichert", " · gespeichert")
    End Sub
End Class
