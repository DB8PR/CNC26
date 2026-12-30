Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
Friend Enum AutoEnde
    Fertig
    Zurueck
    Angehalten
    Zeitablauf
    PumpeFehlt
End Enum
Friend NotInheritable Class AutoZiel
    Public X As Integer, Y As Integer, Z As Integer, Gang As Integer, Anzeige As Integer = -1
    Public SpindelEin As Boolean, Tief As Boolean                                              ' Tief: fährt auf Eintauchtiefe.
End Class
Partial Public NotInheritable Class MaschinenVerb
    Private AutoEmpfang As Boolean
    Private AutoAntwort As String
    Private TempoStand As CNC26.Core.FahrTempo
    Private AutoGang As Integer, AutoTempo As Integer
    Private TiefeStand As Integer = Integer.MaxValue                                              ' MaxValue: Tiefe der berechneten Bahn.
    Friend Sub TiefeVorgeben(Schritte As Integer)
        Interlocked.Exchange(TiefeStand, Schritte)
    End Sub
    Public Sub TempoVorgeben(Werte As CNC26.Core.FahrTempo)
        If Werte Is Nothing OrElse Not Werte.Gueltig() Then Throw New ArgumentOutOfRangeException(NameOf(Werte))
        Interlocked.Exchange(TempoStand, New CNC26.Core.FahrTempo With {.G1 = Werte.G1, .G2 = Werte.G2, .G3 = Werte.G3})
    End Sub
    Private Function GangTempo(Gang As Integer, Ersatz As Integer) As Integer
        Dim Werte = Volatile.Read(TempoStand)
        If Werte Is Nothing Then Return Ersatz
        Select Case Gang
            Case 1 : Return Werte.G1
            Case 2 : Return Werte.G2
            Case 3 : Return Werte.G3
            Case Else : Return Ersatz
        End Select
    End Function
    Friend Async Function AutoFahrenAsync(Ger As GerKennung, Bahn As IReadOnlyList(Of AutoZiel), FaktorZ As Double, SpindelVorlauf As Double, Anzeige As IProgress(Of Integer), Stoppen As CancellationToken) As Task(Of AutoEnde)
        If Not Double.IsFinite(SpindelVorlauf) OrElse SpindelVorlauf < 0 OrElse SpindelVorlauf > Integer.MaxValue / 1000 Then Throw New ArgumentOutOfRangeException(NameOf(SpindelVorlauf))
        Interlocked.Exchange(TiefeStand, Integer.MaxValue)
        AutoBedienStart()
        Try
            Await Sperre.WaitAsync(Stoppen).ConfigureAwait(False)
            Try
                Return Await Task.Run(Function() AutoFahren(Ger, Bahn, FaktorZ, SpindelVorlauf, Anzeige, Stoppen)).ConfigureAwait(False)
            Finally
                Sperre.Release()
            End Try
        Finally
            AutoBedienEnde()
        End Try
    End Function
    Private Function AutoFahren(Ger As GerKennung, Bahn As IReadOnlyList(Of AutoZiel), FaktorZ As Double, SpindelVorlauf As Double, Anzeige As IProgress(Of Integer), Stoppen As CancellationToken) As AutoEnde
        Dim FahrtOffen As Boolean, SpindelGestartet As Boolean, Gestoppt As Boolean
        Dim Zeitfehler As String = ""
        Dim Position As (X As Long, Y As Long, Z As Long), Oberflaeche As Long
        Try
            Stoppen.ThrowIfCancellationRequested()
            If Kanal Is Nothing OrElse Kennung IsNot Ger Then Throw New InvalidOperationException("Maschine ist getrennt.")
            MeldungVerarbeiten(Kanal.EmpfangLesen())
            If XYBezugNoetig Then Throw New InvalidOperationException("X/Y-Nullpunkt ist noch nicht bestätigt.")
            Oberflaeche = ZBezugLesen(FaktorZ)
            Pruefungen.Clear()
            AutoNeustart = False : AutoEmpfang = True : AutoAntwort = Nothing : AutoGang = 0
            Dim Ursprung = AutoStillstand(Stoppen)
            Position = Ursprung
            For Each Ziel In Bahn
                PruefPosition(Ursprung.X + Ziel.X, Ursprung.Y + Ziel.Y, Oberflaeche + Ziel.Z)           ' Alle Zielpositionen vor der ersten Bewegung prüfen.
            Next
            SpindelAnfordern(False, Stoppen)
            PumpeGewollt = True
            If Not PumpeSicher(False, Stoppen) Then                                             ' Ohne Antwort der Pumpe keine Bewegung.
                Stoppen.ThrowIfCancellationRequested()
                RaiseEvent UebertragungsFehler("Automatik abgebrochen · Pumpe wurde von BM nicht bestätigt.")
                Return AutoEnde.PumpeFehlt
            End If
            For Each Ziel In Bahn
                Stoppen.ThrowIfCancellationRequested()
                If Not AutoPauseWarten(Stoppen) Then Gestoppt = True : Exit For
                If Ziel.SpindelEin AndAlso Not SpindelGestartet Then
                    SpindelGestartet = True
                    SpindelAnfordern(True, Stoppen)
                    If Not AutoAnlaufWarten(CInt(Math.Ceiling(SpindelVorlauf * 1000)), Stoppen) Then Gestoppt = True : Exit For
                End If
                FahrtOffen = True
                Dim Neu = Volatile.Read(TiefeStand), Beendet = True
                Dim ZielZ = Oberflaeche + If(Ziel.Tief AndAlso Neu <> Integer.MaxValue, Neu, Ziel.Z)
                If Ziel.Tief AndAlso Position.Z <> ZielZ AndAlso (Position.X <> Ursprung.X + Ziel.X OrElse Position.Y <> Ursprung.Y + Ziel.Y) Then
                    Beendet = AutoSchritt(Position, Position.X, Position.Y, ZielZ, 3, GangTempo(3, CNC26.Core.FahrTempo.Ersatz), Stoppen, Bedienbar:=True, Zeitfehler:=Zeitfehler) ' Geänderte Tiefe zuerst senkrecht anfahren.
                End If
                If Beendet Then Beendet = AutoSchritt(Position, Ursprung.X + Ziel.X, Ursprung.Y + Ziel.Y, ZielZ, Ziel.Gang, GangTempo(Ziel.Gang, CNC26.Core.FahrTempo.Ersatz), Stoppen, Bedienbar:=True, Zeitfehler:=Zeitfehler)
                If Zeitfehler <> "" Then Return AutoEnde.Zeitablauf
                FahrtOffen = False
                If Not Beendet Then Gestoppt = True : Exit For
                If Ziel.Anzeige >= 0 Then Anzeige?.Report(Ziel.Anzeige)
            Next
            If Gestoppt Then
                Interlocked.Exchange(AutoRueckAktiv, 1)
                RaiseEvent AutoBedienNeu()
                AutoPumpe(False, Stoppen)
                FahrtOffen = True
                If Not AutoSchritt(Position, Position.X, Position.Y, Oberflaeche + Bahn(0).Z, 1, GangTempo(1, CNC26.Core.FahrTempo.Ersatz), Stoppen, Zeitfehler:=Zeitfehler) Then
                    If Zeitfehler <> "" Then Return AutoEnde.Zeitablauf
                    FahrtOffen = False : Return AutoEnde.Angehalten
                End If
                FahrtOffen = False
                If SpindelGestartet Then SpindelAnfordern(False, Stoppen) : SpindelGestartet = False
                FahrtOffen = True
                If Not AutoSchritt(Position, Ursprung.X, Ursprung.Y, Position.Z, 1, GangTempo(1, CNC26.Core.FahrTempo.Ersatz), Stoppen, Zeitfehler:=Zeitfehler) Then
                    If Zeitfehler <> "" Then Return AutoEnde.Zeitablauf
                    FahrtOffen = False : Return AutoEnde.Angehalten
                End If
                FahrtOffen = False
            End If
            Return If(Gestoppt, AutoEnde.Zurueck, AutoEnde.Fertig)
        Catch Ausfall As PumpenAusfall
            ' Geordnet beenden: erst mit laufender Spindel aus dem Material heben, dann alles aus. X/Y bleiben stehen.
            AutoGang = 0
            If Kanal Is Nothing OrElse Kennung IsNot Ger Then
                RaiseEvent UebertragungsFehler("Automatik abgebrochen · " & Ausfall.Message & " Verbindung verloren: an der Maschine eingreifen!")
                Return AutoEnde.PumpeFehlt
            End If
            FahrtOffen = True
            If Not AutoSchritt(Position, Position.X, Position.Y, Oberflaeche + Bahn(0).Z, 1, GangTempo(1, CNC26.Core.FahrTempo.Ersatz), Stoppen, Zeitfehler:=Zeitfehler) Then
                If Zeitfehler <> "" Then Return AutoEnde.Zeitablauf
                Return AutoEnde.Angehalten
            End If
            FahrtOffen = False
            If SpindelGestartet Then SpindelAnfordern(False, Stoppen) : SpindelGestartet = False
            Dim PumpeAus = PumpeSicher(False, Stoppen)
            RaiseEvent UebertragungsFehler("Automatik abgebrochen · " & Ausfall.Message & " Z auf Überfahrhöhe, Spindel AUS, " & If(PumpeAus, "Pumpe AUS.", "Pumpe AUS nicht bestätigt!"))
            Return AutoEnde.PumpeFehlt
        Finally
            AutoGang = 0
            If Zeitfehler <> "" Then
                Try
                    AutoZeitabbruch(Ger, Zeitfehler)
                Finally
                    AutoEmpfang = False : AutoAntwort = Nothing
                End Try
            Else
                AutoEmpfang = False : AutoAntwort = Nothing
                If FahrtOffen Then AutoStopp(Ger)
                If SpindelGestartet AndAlso Kanal IsNot Nothing AndAlso Kennung Is Ger Then SpindelAnfordern(False, CancellationToken.None)
            End If
            If Kanal IsNot Nothing AndAlso Kennung Is Ger Then PumpeSicher(False, CancellationToken.None) ' Nach jedem Ende Pumpe AUS.
        End Try
    End Function
    Private Function AutoStillstand(Stoppen As CancellationToken) As (X As Long, Y As Long, Z As Long)
        Stoppen.ThrowIfCancellationRequested()
        MeldungVerarbeiten(Kanal.EmpfangLesen())
        AutoAntwort = Nothing
        TelegrammSenden(GerProtokoll.HandSteuerBefehl("POS?"))
        Return AutoPosition(AutoWarten(AntwortZeit * 3, Stoppen, Erwartet:="Pos?:1:X:Y:Z:OK:"), "POS?")
    End Function
    Private Shared Sub PruefPosition(X As Long, Y As Long, Z As Long)
        If Math.Abs(X) > 1000000000 OrElse Math.Abs(Y) > 1000000000 OrElse Math.Abs(Z) > 1000000000 Then Throw New InvalidOperationException("Zielposition außerhalb des zulässigen Bereichs.")
    End Sub
    Private Function AutoSchritt(ByRef Position As (X As Long, Y As Long, Z As Long), X As Long, Y As Long, Z As Long, Gang As Integer, Gkw As Integer, Stoppen As CancellationToken, Optional Bedienbar As Boolean = False, Optional ByRef Zeitfehler As String = Nothing) As Boolean
        PruefPosition(X, Y, Z)
        Do
            If AutoKehrtZurueck AndAlso Volatile.Read(AutoWunsch) = 3 Then Return False
            If Bedienbar AndAlso Not AutoPauseWarten(Stoppen) Then Return False
            Dim Dx = X - Position.X, Dy = Y - Position.Y, Dz = Z - Position.Z
            PruefPosition(Dx, Dy, Dz)
            If Dx = 0 AndAlso Dy = 0 AndAlso Dz = 0 Then Return True
            Stoppen.ThrowIfCancellationRequested()
            MeldungVerarbeiten(Kanal.EmpfangLesen())
            AutoNeustartPruefen()
            If Bedienbar Then AutoPumpe(Gang >= 2, Stoppen)                                           ' Nur Automatik: G2/G3 fräsen, G1 ist Leerfahrt.
            AutoAntwort = Nothing
            AutoGang = Gang : AutoTempo = GangTempo(Gang, Gkw)
            TelegrammSenden(GerProtokoll.FahrBefehl("F", CInt(Dx), CInt(Dy), CInt(Dz), AutoTempo))
            Dim Schritte = Math.Max(Math.Abs(Dz), Math.Max(Math.Abs(Dx), Math.Abs(Dy)))
            Dim WarteMs = CLng(Math.Ceiling(Schritte * (65536 - CNC26.Core.FahrTempo.Min) / 14745.6 * 1.05)) + 2000 ' Timer1 wird am Ende der Schritt-ISR neu geladen.
            Dim Erwartet = $"E:1:{X}:{Y}:{Z}:OK:"
            Dim Text = AutoWarten(WarteMs, Stoppen, Bedienbar, Erwartet:=Erwartet, ZeitablaufMelden:=Zeitfehler IsNot Nothing)
            If Text Is Nothing Then
                Position = AutoHaltPosition(Stoppen)
                If AutoKehrtZurueck Then Return False
                If Not AutoPauseWarten(Stoppen) Then Return False
                Continue Do                                                                      ' Nach Pause nur den Restweg zum ursprünglichen Ziel senden.
            End If
            If Text.Length = 0 Then
                Zeitfehler = AutoWartefehler(WarteMs, Erwartet)
                Return False
            End If
            Dim Ergebnis = AutoPosition(Text, "E")
            If Ergebnis.X <> X OrElse Ergebnis.Y <> Y OrElse Ergebnis.Z <> Z Then Throw New InvalidDataException("Gemeldete Position weicht vom Ziel ab.")
            Position = Ergebnis
            AutoGang = 0
            Return Not Bedienbar OrElse AutoPauseWarten(Stoppen)
        Loop
    End Function
    Private Sub SpindelAnfordern(An As Boolean, Stoppen As CancellationToken)
        Dim Antwort = SpindelIntern(An, Stoppen)
        Stoppen.ThrowIfCancellationRequested()
        If Not Antwort.HasValue OrElse Antwort.Value <> An Then Throw New InvalidDataException("Spindel " & If(An, "EIN", "AUS") & " wurde von der Steuerkarte nicht bestätigt.")
    End Sub
    Private Sub AutoStopp(Ger As GerKennung)
        If Kanal Is Nothing OrElse Kennung IsNot Ger Then Return
        Try
            TelegrammSenden(GerProtokoll.HandSteuerBefehl("STOP"))
        Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is InvalidOperationException OrElse TypeOf Fehler Is TimeoutException OrElse TypeOf Fehler Is UnauthorizedAccessException
            TrennenIntern()
            RaiseEvent UebertragungsFehler("Automatik: STOP konnte nicht gesendet werden.")
        End Try
    End Sub
    Private Sub AutoZeitabbruch(Ger As GerKennung, Meldung As String)
        AutoAntwort = Nothing
        AutoStopp(Ger)
        Dim Spindel = SpindelIntern(False, CancellationToken.None)
        Dim Halt = AutoAntwort IsNot Nothing AndAlso AutoAntwort.EndsWith(":STOP:", StringComparison.Ordinal)
        Dim SpindelAus = Spindel.HasValue AndAlso Not Spindel.Value
        RaiseEvent UebertragungsFehler("Automatik abgebrochen · Ziel nicht bestätigt. " & If(Halt, "Halt bestätigt.", "Halt nicht bestätigt.") & " " & If(SpindelAus, "Spindel AUS bestätigt.", "Spindel AUS nicht bestätigt.") & vbCrLf & Meldung)
    End Sub
    Private Function AutoWarten(Ms As Long, Stoppen As CancellationToken, Optional Bedienbar As Boolean = False, Optional HaltAntwort As Boolean = False, Optional Erwartet As String = "Geräteantwort", Optional ZeitablaufMelden As Boolean = False) As String
        Dim Uhr = Stopwatch.StartNew()
        Do
            Stoppen.ThrowIfCancellationRequested()
            MeldungVerarbeiten(Kanal.EmpfangLesen())
            If Not HaltAntwort Then AutoNeustartPruefen()
            If AutoAntwort IsNot Nothing Then Return AutoAntwort
            If Not HaltAntwort AndAlso AutoKehrtZurueck AndAlso Volatile.Read(AutoWunsch) = 3 Then Return Nothing
            If Bedienbar AndAlso Volatile.Read(AutoWunsch) <> 0 Then Return Nothing
            If Not HaltAntwort Then PumpeBedienen()
            If AutoGang <> 0 Then
                Dim Neu = GangTempo(AutoGang, AutoTempo)
                If Neu <> AutoTempo Then
                    TelegrammSenden(GerProtokoll.TempoBefehl(Neu))
                    AutoTempo = Neu
                End If
            End If
            If Stoppen.WaitHandle.WaitOne(4) Then Stoppen.ThrowIfCancellationRequested()
        Loop While Uhr.ElapsedMilliseconds < Ms
        If ZeitablaufMelden Then Return ""                                                         ' Nothing steht für einen Bedienwunsch.
        Throw New TimeoutException(AutoWartefehler(Ms, Erwartet))
    End Function
    Private Function AutoWartefehler(Ms As Long, Erwartet As String) As String
        Return $"Keine Antwort nach {Ms} ms. Erwartet: {Erwartet}{vbCrLf}TX: {LetztesTx}{vbCrLf}RX: {LetztesRx}"
    End Function
    Private Sub AutoNeustartPruefen()
        If AutoNeustart Then Throw New InvalidOperationException("Steuerkarte während des Auftrags neu gestartet. X/Y- und Z-Bezug erneut setzen.")
    End Sub
    Private Shared Function AutoPosition(Text As String, Befehl As String, Optional Info As String = "OK") As (X As Long, Y As Long, Z As Long)
        Dim Felder = GerProtokoll.Zerlegen(Text)
        If Not Felder(0).Equals(Befehl, StringComparison.OrdinalIgnoreCase) OrElse Felder(1).Trim() <> "1" OrElse Felder(5) <> Info Then Throw New InvalidDataException("Fahrt nicht freigegeben oder nicht abgeschlossen · " & Text)
        Dim Kultur = Globalization.CultureInfo.InvariantCulture
        Dim X As Integer, Y As Integer, Z As Integer
        If Not Integer.TryParse(Felder(2), Globalization.NumberStyles.Integer, Kultur, X) OrElse Not Integer.TryParse(Felder(3), Globalization.NumberStyles.Integer, Kultur, Y) OrElse Not Integer.TryParse(Felder(4), Globalization.NumberStyles.Integer, Kultur, Z) Then Throw New InvalidDataException("Ungültige Position · " & Text)
        Return (CLng(X), CLng(Y), CLng(Z))
    End Function
End Class
