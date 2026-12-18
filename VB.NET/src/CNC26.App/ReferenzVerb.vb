Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
Partial Public NotInheritable Class MaschinenVerb
    Friend Async Function ReferenzSendenAsync(Ger As GerKennung, Stoppen As CancellationToken) As Task
        Await Sperre.WaitAsync(Stoppen).ConfigureAwait(False)
        Try
            Await Task.Run(Sub()
                               Stoppen.ThrowIfCancellationRequested()
                               If Kanal Is Nothing OrElse Kennung IsNot Ger Then Throw New InvalidOperationException("Maschine ist getrennt.")
                               Pruefungen.Clear()
                               XYBezugNoetig = True
                               TelegrammSenden(GerProtokoll.HandSteuerBefehl("NP"))                   ' Die Steuerkarte führt die Nullfahrt lokal aus.
                           End Sub).ConfigureAwait(False)
        Finally
            Sperre.Release()
        End Try
    End Function
    Friend Async Function ReferenzFahrenAsync(Ger As GerKennung, Stoppen As CancellationToken) As Task(Of String)
        Await Sperre.WaitAsync(Stoppen).ConfigureAwait(False)
        Try
            Return Await Task.Run(Function() ReferenzFahren(Ger, Stoppen)).ConfigureAwait(False)
        Finally
            Sperre.Release()
        End Try
    End Function
    Private Function ReferenzFahren(Ger As GerKennung, Stoppen As CancellationToken) As String
        If Kanal Is Nothing OrElse Kennung IsNot Ger Then Throw New InvalidOperationException("Maschine ist getrennt.")
        Dim FahrtOffen As Boolean
        AutoNeustart = False : AutoEmpfang = True : AutoAntwort = Nothing : AutoGang = 0
        Try
            Pruefungen.Clear()
            BereichBereit(Stoppen, FahrtOffen)                                                        ' Beide Stillstandszustände erlauben eine neue Nullfahrt.
            Return ReferenzWarten(Stoppen, FahrtOffen)
        Finally
            JustageBeenden(FahrtOffen)
        End Try
    End Function
    Private Function ReferenzWarten(Stoppen As CancellationToken, ByRef FahrtOffen As Boolean, Optional ZObenLassen As Boolean = False) As String
        XYBezugNoetig = True
        Dim Antwort = BereichTelegramm("NP", BereichWarteMs, Stoppen, FahrtOffen, ZObenLassen)
        Dim Fehler = BereichSuchweg(Antwort, "Nullfahrt")
        If Fehler IsNot Nothing Then Return Fehler
        Dim Ref = AutoPosition(Antwort, "NP")
        If Ref.X <> 0 OrElse Ref.Y <> 0 Then Throw New InvalidDataException("BM hat den X/Y-Nullpunkt nicht bestätigt.")
        Return Nothing
    End Function
End Class
