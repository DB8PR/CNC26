Imports System.Globalization
Imports System.Text
Imports System.Text.Json
Imports System.Text.RegularExpressions
' Lokale Suche liefert nur hinterlegte Antworten, keine erzeugten Vermutungen.
Public Class HilfeText
    Public Property Titel As String = ""
    Public Property Stichworte As String = ""
    Public Property Antwort As String = ""
    Public Overrides Function ToString() As String
        Return Titel
    End Function
End Class
Public NotInheritable Class HilfeSuche
    Private ReadOnly Texte As List(Of HilfeText)
    Public ReadOnly Property Hinweis As String
    Private Shared ReadOnly Ohne As New HashSet(Of String)("der die das den dem des ein eine einer einem einen und oder ich du wir man es ist sind wird werden wie warum wieso weshalb was wo wann kann koennen soll sollte bitte habe hat mit im in am an auf aus fuer zu zum zur von nach nicht noch auch sich bei beim wenn dann als so mein meine meiner dieses diese dieser welche welcher welches jetzt machen geht funktioniert moechte muss".Split(" "c))
    Public Sub New(Optional Pfad As String = Nothing)
        If Pfad Is Nothing Then Pfad = IO.Path.Combine(AppContext.BaseDirectory, "Hilfe", "Fragen.json")
        Try
            If IO.File.Exists(Pfad) Then
                Texte = Lesen(IO.File.ReadAllText(Pfad))
                Hinweis = "Lokale Antworten aus Hilfe\Fragen.json. Ohne Internet und ohne laufende Kosten."
                Return
            End If
        Catch Fehler As Exception When TypeOf Fehler Is IO.IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is JsonException OrElse TypeOf Fehler Is ArgumentException
            Hinweis = "Die lokale Hilfedatei ist nicht lesbar. Mitgelieferte Antworten werden verwendet."
        End Try
        Using Quelle = GetType(HilfeSuche).Assembly.GetManifestResourceStream("CNC26.Hilfe")
            Using Leser As New IO.StreamReader(Quelle, Encoding.UTF8)
                Texte = Lesen(Leser.ReadToEnd())
            End Using
        End Using
        If Hinweis Is Nothing Then Hinweis = "Mitgelieferte Antworten. Ohne Internet und ohne laufende Kosten."
    End Sub
    Private Shared Function Lesen(Json As String) As List(Of HilfeText)
        Dim Daten = JsonSerializer.Deserialize(Of List(Of HilfeText))(Json)
        If Daten Is Nothing OrElse Daten.Count = 0 OrElse Daten.Any(Function(T) T Is Nothing OrElse String.IsNullOrWhiteSpace(T.Titel) OrElse String.IsNullOrWhiteSpace(T.Antwort) OrElse T.Stichworte Is Nothing) Then Throw New ArgumentException("Unvollständige Hilfetexte.")
        Return Daten
    End Function
    Private Shared Function Norm(Text As String) As String
        Return Text.ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss")
    End Function
    Private Shared Function Worte(Text As String) As List(Of String)
        Return Regex.Matches(Norm(Text), "[a-z0-9]+").Select(Function(M) M.Value).Where(Function(W) W.Length > 1 AndAlso Not Ohne.Contains(W) AndAlso Not W.All(Function(C) Char.IsDigit(C))).Distinct().ToList()
    End Function
    Private Shared Function Aehnlich(A As String, B As String) As Boolean
        If A = B Then Return True
        If Math.Min(A.Length, B.Length) >= 4 AndAlso (A.StartsWith(B, StringComparison.Ordinal) OrElse B.StartsWith(A, StringComparison.Ordinal)) Then Return True
        If A.Length < 5 OrElse B.Length < 5 OrElse Math.Abs(A.Length - B.Length) > 1 Then Return False
        Dim I As Integer = 0, J As Integer = 0, Fehler As Integer = 0
        While I < A.Length AndAlso J < B.Length
            If A(I) = B(J) Then
                I += 1 : J += 1
            Else
                Fehler += 1
                If Fehler > 1 Then Return False
                If A.Length <= B.Length Then J += 1
                If A.Length >= B.Length Then I += 1
            End If
        End While
        Return Fehler + (A.Length - I) + (B.Length - J) <= 1
    End Function
    Public Function Suchen(Frage As String) As List(Of HilfeText)
        If String.IsNullOrWhiteSpace(Frage) Then Return New List(Of HilfeText)(Texte)
        Dim Suchwort = Worte(Frage)
        If Suchwort.Count = 0 Then Return New List(Of HilfeText)
        Return Texte.Select(Function(T) New With {.Text = T, .Wert = Suchwort.Sum(Function(W) If(Worte(T.Titel).Any(Function(K) Aehnlich(W, K)), 5, If(Worte(T.Stichworte).Any(Function(K) Aehnlich(W, K)), 3, If(Worte(T.Antwort).Any(Function(K) K = W), 1, 0))))}).Where(Function(T) T.Wert >= 3).OrderByDescending(Function(T) T.Wert).ThenBy(Function(T) T.Text.Titel).Select(Function(T) T.Text).ToList()
    End Function
End Class
