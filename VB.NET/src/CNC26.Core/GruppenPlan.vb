' Gruppenzugehörigkeit ist unabhängig von der Geometrie und der gespeicherten Fräsfolge.
Public Class WerkGruppe
    Public Property Teile As New List(Of Integer)
End Class
Public NotInheritable Class GruppenPlan
    Private Sub New()
    End Sub
    Public Shared Sub Pruefen(K As List(Of KonturDaten), Manuell As List(Of WerkGruppe), Einzeln As List(Of Integer))
        If Manuell Is Nothing OrElse Einzeln Is Nothing Then Throw New IO.InvalidDataException("Gruppendaten fehlen.")
        Dim Belegt As New HashSet(Of Integer)
        For Each G In Manuell
            If G Is Nothing OrElse G.Teile Is Nothing OrElse G.Teile.Count < 2 Then Throw New IO.InvalidDataException("Eine Gruppe benötigt mindestens zwei Konturen.")
            For Each N In G.Teile
                If Not K.Any(Function(T) T.Nummer = N) OrElse Not Belegt.Add(N) Then Throw New IO.InvalidDataException("Gruppenkontur fehlt oder ist mehrfach zugeordnet.")
            Next
        Next
        If Einzeln.Distinct().Count() <> Einzeln.Count OrElse Einzeln.Any(Function(N) Not K.Any(Function(T) T.Nummer = N)) Then Throw New IO.InvalidDataException("Ungültige aufgelöste Gruppenzuordnung.")
    End Sub
    Public Shared Function Erkennen(K As List(Of KonturDaten), Manuell As List(Of WerkGruppe), Einzeln As List(Of Integer)) As List(Of WerkGruppe)
        Pruefen(K, Manuell, Einzeln)
        Dim Ergebnis = Manuell.Select(Function(G) New WerkGruppe With {.Teile = New List(Of Integer)(G.Teile)}).ToList()
        Dim Belegt As New HashSet(Of Integer)(Manuell.SelectMany(Function(G) G.Teile).Concat(Einzeln))
        For Each A In K.Where(Function(T) T.Geschlossen AndAlso Not K.Any(Function(B) KonturPlan.Umschliesst(B, T)))
            Dim Teile = K.Where(Function(T) Not Belegt.Contains(T.Nummer) AndAlso (T Is A OrElse KonturPlan.Umschliesst(A, T))).Select(Function(T) T.Nummer).ToList()
            If Teile.Count < 2 Then Continue For
            Ergebnis.Add(New WerkGruppe With {.Teile = Teile})
            Belegt.UnionWith(Teile)
        Next
        Return Ergebnis.OrderBy(Function(G) G.Teile.Min()).ToList()
    End Function
    Public Shared Function Automatisch(K As List(Of KonturDaten), Gruppen As List(Of WerkGruppe)) As List(Of Integer)
        Dim Rest = Gruppen.Select(Function(G) New List(Of Integer)(G.Teile)).ToList()
        Dim Belegt As New HashSet(Of Integer)(Rest.SelectMany(Function(G) G))
        Rest.AddRange(K.Where(Function(T) Not Belegt.Contains(T.Nummer)).Select(Function(T) New List(Of Integer) From {T.Nummer}))
        Dim Ergebnis As New List(Of Integer), Ort As New Punkt2(0, 0)
        While Rest.Count > 0
            Dim Bereit = Rest.Where(Function(G) Not K.Any(Function(A) G.Contains(A.Nummer) AndAlso K.Any(Function(B) Not G.Contains(B.Nummer) AndAlso Not Ergebnis.Contains(B.Nummer) AndAlso KonturPlan.Umschliesst(A, B)))).ToList()
            If Bereit.Count = 0 Then Throw New IO.InvalidDataException("Diese Gruppen widersprechen der Innen-vor-Außen-Regel. Bitte anders gruppieren.")
            Dim Wahl = Bereit.OrderBy(Function(G) K.Where(Function(T) G.Contains(T.Nummer)).SelectMany(Function(T) T.Punkte).Min(Function(P) (P.X - Ort.X) ^ 2 + (P.Y - Ort.Y) ^ 2)).ThenBy(Function(G) G.Min()).First()
            Dim Teile = K.Where(Function(T) Wahl.Contains(T.Nummer)).ToList()
            Dim Folge = KonturPlan.FolgeKorrigieren(Teile, Teile.OrderByDescending(Function(T) T.Ebene).ThenBy(Function(T) T.Nummer).Select(Function(T) T.Nummer).ToList())
            Ergebnis.AddRange(Folge) : Rest.Remove(Wahl)
            Ort = K.Single(Function(T) T.Nummer = Folge.Last()).Punkte(0)
        End While
        Return Ergebnis
    End Function
End Class
