Imports System.IO
Imports System.Threading
' Bedienwünsche werden vom einzigen UART-Sender der Automatik abgearbeitet.
Partial Public NotInheritable Class MaschinenVerb
    Private AutoLaeuft As Integer, AutoWunsch As Integer, AutoPauseAktiv As Integer, AutoRueckAktiv As Integer
    Public Event AutoBedienNeu()
    Public ReadOnly Property AutoPausiert As Boolean
        Get
            Return Volatile.Read(AutoPauseAktiv) <> 0
        End Get
    End Property
    Public ReadOnly Property AutoKehrtZurueck As Boolean
        Get
            Return Volatile.Read(AutoRueckAktiv) <> 0
        End Get
    End Property
    Public Function AutoStoppAnfordern() As Boolean
        If Volatile.Read(AutoLaeuft) = 0 Then Return False
        Interlocked.Exchange(AutoWunsch, If(AutoKehrtZurueck, 3, 2))
        Return True
    End Function
    Public Sub AutoPauseAnfordern()
        If Volatile.Read(AutoLaeuft) = 0 OrElse AutoKehrtZurueck Then Return
        Dim Alt = Volatile.Read(AutoWunsch)
        If Alt <> 2 Then Interlocked.CompareExchange(AutoWunsch, If(Alt = 1, 0, 1), Alt)
    End Sub
    Private Sub AutoBedienStart()
        Interlocked.Exchange(AutoWunsch, 0)
        Interlocked.Exchange(AutoPauseAktiv, 0)
        Interlocked.Exchange(AutoRueckAktiv, 0)
        Interlocked.Exchange(AutoLaeuft, 1)
    End Sub
    Private Sub AutoBedienEnde()
        Interlocked.Exchange(AutoLaeuft, 0)
        Interlocked.Exchange(AutoWunsch, 0)
        Interlocked.Exchange(AutoPauseAktiv, 0)
        Interlocked.Exchange(AutoRueckAktiv, 0)
        RaiseEvent AutoBedienNeu()
    End Sub
    Private Function AutoPauseWarten(Stoppen As CancellationToken) As Boolean
        If Volatile.Read(AutoWunsch) >= 2 Then Return False
        PumpeBedienen()
        If Volatile.Read(AutoWunsch) <> 1 Then Return True
        Interlocked.Exchange(AutoPauseAktiv, 1)
        RaiseEvent AutoBedienNeu()
        AutoPumpe(False, Stoppen)
        Dim EnUhr = Stopwatch.StartNew()
        TelegrammSenden(GerProtokoll.EnBefehl(True))                                                ' B muss EN=0 mit Erneuern von EnAusCnt verknüpfen.
        Try
            While Volatile.Read(AutoWunsch) = 1
                Stoppen.ThrowIfCancellationRequested()
                MeldungVerarbeiten(Kanal.EmpfangLesen())
                AutoNeustartPruefen()
                PumpeBedienen()
                If EnUhr.ElapsedMilliseconds >= 1000 Then
                    TelegrammSenden(GerProtokoll.EnBefehl(True))
                    EnUhr.Restart()
                End If
                If Stoppen.WaitHandle.WaitOne(4) Then Stoppen.ThrowIfCancellationRequested()
            End While
        Finally
            Interlocked.Exchange(AutoPauseAktiv, 0)
            RaiseEvent AutoBedienNeu()
        End Try
        Return Volatile.Read(AutoWunsch) < 2
    End Function
    Private Function AutoAnlaufWarten(Ms As Integer, Stoppen As CancellationToken) As Boolean
        Dim Uhr = Stopwatch.StartNew()
        Do
            Uhr.Stop()
            If Not AutoPauseWarten(Stoppen) Then Return False
            Uhr.Start()
            If Uhr.ElapsedMilliseconds >= Ms Then Return True
            If Stoppen.WaitHandle.WaitOne(4) Then Stoppen.ThrowIfCancellationRequested()
        Loop
    End Function
    Private Function AutoHaltPosition(Stoppen As CancellationToken) As (X As Long, Y As Long, Z As Long)
        AutoGang = 0
        MeldungVerarbeiten(Kanal.EmpfangLesen())
        AutoAntwort = Nothing
        TelegrammSenden(GerProtokoll.HandSteuerBefehl("STOP"))
        Dim Uhr = Stopwatch.StartNew()
        Do
            Dim Text = AutoWarten(Math.Max(1, AntwortZeit * 3 - Uhr.ElapsedMilliseconds), Stoppen, HaltAntwort:=True, Erwartet:="E:1:X:Y:Z:STOP:")
            Dim Felder = GerProtokoll.Zerlegen(Text)
            If Felder(0) = "E" AndAlso Felder(5) = "STOP" Then Return AutoPosition(Text, "E", "STOP")
            If Felder(0) <> "E" OrElse Felder(5) <> "OK" Then Throw New InvalidDataException("Halt nicht bestätigt · " & Text)
            AutoAntwort = Nothing                                                               ' Eine verspätete normale Fertigmeldung ist noch keine STOP-Bestätigung.
        Loop While Uhr.ElapsedMilliseconds < AntwortZeit * 3
        Throw New TimeoutException("Keine bestätigte Halteposition empfangen.")
    End Function
End Class
