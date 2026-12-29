Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
Partial Public NotInheritable Class MaschinenVerb
    Private NotInheritable Class PumpenAuftrag
        Public ReadOnly Ger As GerKennung
        Public ReadOnly Antwort As New TaskCompletionSource(Of Boolean?)(TaskCreationOptions.RunContinuationsAsynchronously)
        Public ReadOnly Nachstellen As Boolean
        Public Sub New(Geraet As GerKennung, Optional NurWerte As Boolean = False)
            Ger = Geraet : Nachstellen = NurWerte
        End Sub
    End Class
    Private PumpenWunsch As PumpenAuftrag
    Private PumpenStand As Integer = -1
    Private PumpeOffen As Boolean                                                        ' EIN gesendet oder gemeldet, AUS noch nicht bestätigt.
    Private PumpeGewollt As Boolean = True                                               ' Von Hand AUS sperrt die Pumpe in der Automatik.
    Public Event PumpeNeu()
    Friend PumpeImpuls As Integer = 20                                                   ' Impulsdauer in ms, 1 bis 100.
    Friend PumpePause As Integer = 3000                                                  ' Pause zwischen den Impulsen in ms, 1000 bis 5000.
    Public ReadOnly Property PumpeAn As Boolean?
        Get
            Dim Stand = Volatile.Read(PumpenStand)
            If Stand < 0 Then Return Nothing
            Return Stand = 1
        End Get
    End Property
    Private Sub PumpeStatusSetzen(Wert As Boolean?)
        Dim Stand = If(Wert.HasValue, If(Wert.GetValueOrDefault(), 1, 0), -1)
        If Wert.HasValue Then PumpeOffen = Wert.Value
        If Interlocked.Exchange(PumpenStand, Stand) <> Stand Then RaiseEvent PumpeNeu()
    End Sub
    Friend Async Function PumpePruefenAsync() As Task(Of Boolean?)
        Await Sperre.WaitAsync().ConfigureAwait(False)
        Try
            Return Await Task.Run(Function() PumpeIntern(Nothing, CancellationToken.None)).ConfigureAwait(False)
        Finally
            Sperre.Release()
        End Try
    End Function
    Friend Function PumpeUmschaltenAsync(Optional NurWerte As Boolean = False) As Task(Of Boolean?)
        Dim Ger = Kennung
        If Ger Is Nothing Then Return Task.FromResult(Of Boolean?)(Nothing)
        Dim Auftrag As New PumpenAuftrag(Ger, NurWerte)
        If Interlocked.CompareExchange(PumpenWunsch, Auftrag, Nothing) IsNot Nothing Then Return Task.FromResult(Of Boolean?)(Nothing)
        Dim Zugriff = Task.Run(Function() PumpeZugriffAsync(Auftrag))
        Return Auftrag.Antwort.Task
    End Function
    Private Async Function PumpeZugriffAsync(Auftrag As PumpenAuftrag) As Task
        Await Sperre.WaitAsync().ConfigureAwait(False)
        Try
            If Volatile.Read(PumpenWunsch) Is Auftrag Then PumpeBedienen()
        Finally
            Sperre.Release()
        End Try
    End Function
    Private Sub PumpeBedienen()
        ' Auch die Automatik übernimmt den Wunsch nur innerhalb der UART-Sperre.
        Dim Auftrag = Interlocked.Exchange(PumpenWunsch, Nothing)
        If Auftrag Is Nothing Then Return
        Dim Ergebnis As Boolean? = Nothing
        Try
            If Kanal IsNot Nothing AndAlso Kennung Is Auftrag.Ger Then
                Dim Vorher = If(PumpeAn, PumpeIntern(Nothing, CancellationToken.None))
                If Vorher.HasValue Then
                    If Not Auftrag.Nachstellen Then
                        Ergebnis = PumpeIntern(Not Vorher.Value, CancellationToken.None)
                        If Ergebnis.HasValue Then PumpeGewollt = Ergebnis.Value
                    ElseIf Vorher.Value Then
                        Ergebnis = PumpeIntern(True, CancellationToken.None)                      ' Neue Werte an die laufende Pumpe.
                    Else
                        Ergebnis = Vorher                                                          ' Eine ausgeschaltete Pumpe bleibt aus.
                    End If
                End If
            End If
            Auftrag.Antwort.TrySetResult(Ergebnis)
        Catch Fehler As Exception
            Auftrag.Antwort.TrySetException(Fehler)
        End Try
    End Sub
    Private NotInheritable Class PumpenAusfall
        Inherits Exception
        Public Sub New(Meldung As String)
            MyBase.New(Meldung)
        End Sub
    End Class
    Private Function PumpeSicher(Ein As Boolean, Stoppen As CancellationToken) As Boolean
        For Versuch = 1 To 3                                                                 ' Eine einzelne gestörte Antwort bricht nichts ab.
            Dim Wert = PumpeIntern(Ein, Stoppen)
            If Wert.HasValue AndAlso Wert.Value = Ein Then Return True
            If Kanal Is Nothing OrElse Stoppen.IsCancellationRequested Then Exit For
        Next
        Return False
    End Function
    Private Sub AutoPumpe(Fraesen As Boolean, Stoppen As CancellationToken)
        Dim Soll = Fraesen AndAlso PumpeGewollt
        If PumpeAn.HasValue AndAlso PumpeAn.Value = Soll Then Return
        Dim Bestaetigt = PumpeSicher(Soll, Stoppen)
        Stoppen.ThrowIfCancellationRequested()
        If Not Bestaetigt Then Throw New PumpenAusfall("Pumpe " & If(Soll, "EIN", "AUS") & " wurde dreimal nicht bestätigt.")
    End Sub
    Private Sub PumpeAbschalten()
        If Kanal IsNot Nothing AndAlso PumpeOffen Then PumpeIntern(False, CancellationToken.None)
    End Sub
    Private Function PumpeIntern(Ein As Boolean?, Stoppen As CancellationToken) As Boolean?
        If Kanal Is Nothing OrElse Stoppen.IsCancellationRequested Then Return Nothing
        Try
            MeldungVerarbeiten(Kanal.EmpfangLesen())
            PumpeStatusSetzen(Nothing)
            If Ein.GetValueOrDefault() Then PumpeOffen = True
            TelegrammSenden(If(Ein.HasValue, GerProtokoll.PumpeBefehl(Ein.GetValueOrDefault(), PumpeImpuls, PumpePause), GerProtokoll.PumpeFrage()))
            Dim Uhr = Stopwatch.StartNew()
            Do
                MeldungVerarbeiten(Kanal.EmpfangLesen())
                Dim Wert = PumpeAn
                If Wert.HasValue Then Return Wert
                If Stoppen.WaitHandle.WaitOne(4) Then Exit Do
            Loop While Uhr.ElapsedMilliseconds < AntwortZeit
        Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is InvalidOperationException OrElse TypeOf Fehler Is TimeoutException
            TrennenIntern()
        End Try
        Return Nothing
    End Function
End Class
