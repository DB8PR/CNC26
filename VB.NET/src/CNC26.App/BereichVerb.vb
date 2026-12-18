Imports System.Globalization
Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
Partial Public NotInheritable Class MaschinenVerb
    Private Const BereichWarteMs As Integer = 300000                                                   ' Bis zu 90000 Schritte plus Freifahren und Z-Hub.
    Private Const BereichRueckMs As Integer = BereichWarteMs * 2
    Private BereichErwartet As String, BereichStillstand As String
    Friend Async Function BereichMessenAsync(Ger As GerKennung, Werte As CNC26.Core.FahrTempo, Stoppen As CancellationToken) As Task(Of (X As Integer, Y As Integer, Fehler As String))
        Await Sperre.WaitAsync(Stoppen).ConfigureAwait(False)
        Try
            Return Await Task.Run(Function() BereichMessen(Ger, Werte, Stoppen)).ConfigureAwait(False)
        Finally
            Sperre.Release()
        End Try
    End Function
    Private Function BereichMessen(Ger As GerKennung, Werte As CNC26.Core.FahrTempo, Stoppen As CancellationToken) As (X As Integer, Y As Integer, Fehler As String)
        If Kanal Is Nothing OrElse Kennung IsNot Ger OrElse Not If(Ger?.FahrtMitGw, False) Then Throw New InvalidOperationException("Verfahrbereich erfordert BM ab V7.6.")
        Dim FahrtOffen As Boolean, ZBezugUnsicher As Boolean
        AutoNeustart = False : AutoEmpfang = True : AutoAntwort = Nothing : AutoGang = 0
        Try
            Pruefungen.Clear()
            XYBezugNoetig = True
            BereichBereit(Stoppen, FahrtOffen, MitRueckfahrt:=True)
            TempoVorgeben(Werte)
            Using FahrwerteZeit = CancellationTokenSource.CreateLinkedTokenSource(Stoppen)
                FahrwerteZeit.CancelAfter(Math.Max(1000, AntwortZeit * 6))
                If Not FahrwertePruefen(Werte, FahrwerteZeit.Token, Neu:=True) Then
                    Stoppen.ThrowIfCancellationRequested()
                    Throw New InvalidDataException("BM hat die Fahrwerte nicht bestätigt.")
                End If
            End Using
            ZBezugUnsicher = True
            Dim Fehler = ReferenzWarten(Stoppen, FahrtOffen, ZObenLassen:=True)
            If Fehler IsNot Nothing Then Return (0, 0, Fehler)
            If Not BereichBereit(Stoppen, FahrtOffen, MitRueckfahrt:=True) Then Throw New InvalidDataException("BM hat den neuen X/Y-Nullpunkt nicht freigegeben.")
            XYBezugNoetig = False
            Dim Messantwort = BereichTelegramm("GW", BereichRueckMs, Stoppen, FahrtOffen)
            Dim Meldung = BereichSuchweg(Messantwort, "Grenzfahrt")
            If Meldung IsNot Nothing Then Return (0, 0, Meldung)
            Dim WerteRx = GerProtokoll.Zerlegen(Messantwort)
            Dim X As Integer, Y As Integer
            If Not Integer.TryParse(WerteRx(1), NumberStyles.Integer, CultureInfo.InvariantCulture, X) OrElse X <= 0 OrElse
               Not Integer.TryParse(WerteRx(2), NumberStyles.Integer, CultureInfo.InvariantCulture, Y) OrElse Y <= 0 Then Throw New InvalidDataException("BM meldet ungültige X/Y-Verfahrwege.")
            ZBezugUnsicher = False                                                                  ' GW bestätigt auch die Rückkehr zur vorherigen Z-Höhe.
            Return (X, Y, Nothing)
        Finally
            If ZBezugUnsicher Then ZVergessen()
            JustageBeenden(FahrtOffen)
        End Try
    End Function
    Private Sub JustageBeenden(FahrtOffen As Boolean)
        BereichErwartet = Nothing : BereichStillstand = Nothing
        Try
            If FahrtOffen Then AutoHaltPosition(CancellationToken.None)
        Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is InvalidDataException OrElse TypeOf Fehler Is InvalidOperationException OrElse TypeOf Fehler Is TimeoutException OrElse TypeOf Fehler Is UnauthorizedAccessException
            TrennenIntern()
            Throw New IOException("Justage: Halt wurde nicht bestätigt. Verbindung getrennt. · " & Fehler.Message, Fehler)
        Finally
            AutoEmpfang = False : AutoAntwort = Nothing
        End Try
    End Sub
    Private Function BereichBereit(Stoppen As CancellationToken, ByRef FahrtOffen As Boolean, Optional MitRueckfahrt As Boolean = False) As Boolean
        Dim Felder = GerProtokoll.Zerlegen(BereichTelegramm("GW?", Math.Max(500, AntwortZeit * 3), Stoppen, FahrtOffen))
        If MitRueckfahrt AndAlso Felder(2).Trim() <> "1" Then Throw New InvalidOperationException("Für die Grenzfahrt mit Rückkehr bitte die aktuelle BM-Fassung laden.")
        Select Case Felder(1).Trim()
            Case "0" : Return False
            Case "1" : Return True
            Case "2" : Throw New InvalidOperationException("BM führt bereits eine Fahrt aus.")
            Case "3" : Throw New InvalidOperationException("Ein Grenztaster ist betätigt. Die betreffende Achse zuerst freifahren.")
            Case Else : Throw New InvalidDataException("BM meldet einen unbekannten Zustand zur Grenzfahrt.")
        End Select
    End Function
    Private Function BereichTelegramm(Befehl As String, Ms As Long, Stoppen As CancellationToken, ByRef FahrtOffen As Boolean, Optional ZObenLassen As Boolean = False) As String
        Stoppen.ThrowIfCancellationRequested()
        MeldungVerarbeiten(Kanal.EmpfangLesen())
        AutoNeustartPruefen()
        BereichErwartet = Befehl : BereichStillstand = Nothing : AutoAntwort = Nothing
        FahrtOffen = Befehl <> "GW?"
        TelegrammSenden(If(ZObenLassen, GerProtokoll.Telegramm(Befehl, "1", "", "", "", ""), GerProtokoll.HandSteuerBefehl(Befehl)))
        Dim Text = AutoWarten(Ms, Stoppen, Erwartet:=Befehl)
        Dim Felder = GerProtokoll.Zerlegen(Text)
        If Felder(0) = Befehl OrElse Felder(0) = "E" OrElse {"BUSY", "GKW", "NULLPUNKT", "SCHALTER", "SUCHWEG", "ZFAHRT"}.Contains(Felder(5)) Then FahrtOffen = False
        If Befehl <> "GW?" AndAlso Felder(0) = "ERR" AndAlso Felder(5) = "SUCHWEG" Then Return Text
        If Felder(0) <> Befehl OrElse Felder(5) <> "OK" Then Throw New InvalidDataException("BM meldet · " & Text)
        Return Text
    End Function
    Private Function BereichSuchweg(Text As String, Fahrt As String) As String
        Dim Felder = GerProtokoll.Zerlegen(Text)
        If Felder(0) <> "ERR" OrElse Felder(5) <> "SUCHWEG" Then Return Nothing
        Dim XFehlt = Felder(1).Trim() = "1", YFehlt = Felder(2).Trim() = "1"
        Dim Achsen = If(XFehlt AndAlso YFehlt, "X und Y", If(XFehlt, "X", If(YFehlt, "Y", "X/Y")))
        Dim Meldung = $"{Fahrt}: Suchweg beendet. Keine bestätigte Tasterfreigabe für {Achsen}."
        If BereichStillstand Is Nothing Then Return Meldung
        Dim Pos = GerProtokoll.Zerlegen(BereichStillstand)
        Return Meldung & $" Halteposition X {Pos(2).Trim()}, Y {Pos(3).Trim()} Schritte."
    End Function
    Private Sub BereichEmpfangen(Zeile As String)
        If Zeile.StartsWith("NP:", StringComparison.Ordinal) Then
            Try
                Dim Ref = AutoPosition(Zeile, "NP")
                If Ref.X = 0 AndAlso Ref.Y = 0 Then XYBezugNoetig = False
            Catch Fehler As InvalidDataException
                ' Nur vollständige Nullfahrtbestätigungen übernehmen.
            End Try
        End If
        If BereichErwartet Is Nothing OrElse AutoAntwort IsNot Nothing Then Return
        If Zeile.StartsWith("E:", StringComparison.Ordinal) AndAlso Zeile.EndsWith(":OK:", StringComparison.Ordinal) Then BereichStillstand = Zeile
        If Zeile.StartsWith(BereichErwartet & ":", StringComparison.Ordinal) OrElse Zeile.StartsWith("ERR:", StringComparison.Ordinal) OrElse
           (Zeile.StartsWith("E:", StringComparison.Ordinal) AndAlso (Zeile.EndsWith(":STOP:", StringComparison.Ordinal) OrElse Zeile.EndsWith(":LIMIT:", StringComparison.Ordinal))) Then AutoAntwort = Zeile
    End Sub
End Class
