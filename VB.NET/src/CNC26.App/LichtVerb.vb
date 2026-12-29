Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
' Licht am Ausgang PA5; die Befehle LICHT und LICHT? sind in der Firmware vorhanden.
Partial Public NotInheritable Class MaschinenVerb
    Private LichtStand As Boolean?
    Public Event LichtNeu()
    Public ReadOnly Property LichtAn As Boolean?
        Get
            Return LichtStand
        End Get
    End Property
    Private Sub LichtStatusSetzen(Wert As Boolean?)
        If Nullable.Equals(LichtStand, Wert) Then Return
        LichtStand = Wert
        RaiseEvent LichtNeu()
    End Sub
    ' Nothing fragt nur ab, True/False schaltet.
    Friend Async Function LichtAsync(Optional Soll As Boolean? = Nothing) As Task(Of Boolean?)
        Await Sperre.WaitAsync().ConfigureAwait(False)
        Try
            Return Await Task.Run(Function() LichtIntern(Soll)).ConfigureAwait(False)
        Finally
            Sperre.Release()
        End Try
    End Function
    Private Function LichtIntern(Soll As Boolean?) As Boolean?
        If Kanal Is Nothing Then Return Nothing
        Try
            MeldungVerarbeiten(Kanal.EmpfangLesen())
            LichtStatusSetzen(Nothing)
            TelegrammSenden(If(Soll.HasValue, GerProtokoll.LichtBefehl(Soll.GetValueOrDefault()), GerProtokoll.LichtFrage()))
            Dim Uhr = Stopwatch.StartNew()
            Do
                MeldungVerarbeiten(Kanal.EmpfangLesen())
                If LichtStand.HasValue Then Return LichtStand
                Thread.Sleep(4)
            Loop While Uhr.ElapsedMilliseconds < AntwortZeit
        Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is InvalidOperationException OrElse TypeOf Fehler Is TimeoutException
            TrennenIntern()
        End Try
        Return Nothing
    End Function
End Class
