Imports System.ComponentModel
Imports System.IO
Imports System.IO.Ports
Imports System.Text
Imports System.Threading
Imports System.Threading.Tasks
Public Interface IGerPort
    Inherits IDisposable
    Sub Oeffnen()
    Sub EingangLeeren()
    Sub Senden(Text As String)
    Function EmpfangLesen() As String
End Interface
Friend NotInheritable Class SerienKanal
    Implements IGerPort
    Private ReadOnly Kanal As SerialPort
    Public Sub New(Name As String, Baudrate As Integer)
        Kanal = New SerialPort(Name, Baudrate, Parity.None, 8, StopBits.One) With {.Handshake = Handshake.None, .DtrEnable = False, .RtsEnable = False, .Encoding = Encoding.ASCII, .WriteTimeout = 100}
    End Sub
    Public Sub Oeffnen() Implements IGerPort.Oeffnen
        Kanal.Open()
    End Sub
    Public Sub EingangLeeren() Implements IGerPort.EingangLeeren
        Kanal.DiscardInBuffer()
    End Sub
    Public Sub Senden(Text As String) Implements IGerPort.Senden
        Kanal.Write(Text)
    End Sub
    Public Function EmpfangLesen() As String Implements IGerPort.EmpfangLesen
        Return Kanal.ReadExisting()                                                                  ' Leerer Empfang ist kein Ausnahmefall.
    End Function
    Public Sub Dispose() Implements IDisposable.Dispose
        Kanal.Dispose()
    End Sub
End Class
Public NotInheritable Class GerFund
    Public ReadOnly Property Port As String
    Public ReadOnly Property Baudrate As Integer
    Public ReadOnly Property Kennung As GerKennung
    Friend EmpfangVorAuswahl As String = ""
    Public Sub New(Port As String, Baudrate As Integer, Kennung As GerKennung)
        Me.Port = Port : Me.Baudrate = Baudrate : Me.Kennung = Kennung
    End Sub
    Public Overrides Function ToString() As String
        Return $"{Kennung.Typ} · {Kennung.Model} · {Kennung.Hersteller} · Firmware {Kennung.Firmware} · {Port}"
    End Function
End Class
' Nur antwortende CNC26-Geräte anbieten; je Port höchstens zwei ID-Abfragen zu je 100 ms.
Partial Public NotInheritable Class MaschinenVerb
    Inherits Component
    Private ReadOnly Sperre As New SemaphoreSlim(1, 1)
    Private ReadOnly Zustand As New Object()
    Private ReadOnly PortNeu As Func(Of String, Integer, IGerPort)
    Private ReadOnly AntwortZeit As Integer
    Private ReadOnly Kandidaten As New Dictionary(Of String, IGerPort)(StringComparer.OrdinalIgnoreCase)
    Private Abbruch As CancellationTokenSource
    Private Kanal As IGerPort
    Private ReadOnly MeldungsPuffer As New StringBuilder()
    Private LetztesTx As String = "", LetztesRx As String = ""                                    ' Kontext für fehlende oder ungültige Antworten.
    Private PosFertig As Boolean?
    Private Bremst As Boolean
    Private Const MaxWiederholungen As Integer = 3
    Private Const AntwortPause As Integer = 90
    Private _FahrwerteHinweis As String = ""
    Private FahrwerteNeu As Boolean?
    Private XYBezugNoetig As Boolean, AutoNeustart As Boolean
    Public ReadOnly Property FahrwerteHinweis As String
        Get
            Return _FahrwerteHinweis
        End Get
    End Property
    Private ReadOnly Pruefungen As New Dictionary(Of String, TelegrammPruefung)(StringComparer.Ordinal)
    Private NotInheritable Class TelegrammPruefung
        Public ReadOnly Text As String
        Public ReadOnly Felder As String()
        Public Wiederholungen As Integer
        Public FehlerSeit As Long?
        Public AntwortSeit As Long?
        Public Ergebnis As Boolean?
        Public Sub New(Text As String)
            Me.Text = Text
            Felder = GerProtokoll.Zerlegen(Text)
        End Sub
    End Class
    Public Event Telegramm(Text As String)
    Public Event EnNeu()
    Public ReadOnly Property EnAn As Boolean?
    Public Event SpindelNeu()
    Public Event FahrAntwort(Text As String)
    Public Event UebertragungsFehler(Text As String)
    Public ReadOnly Property SpindelAn As Boolean?
    Public ReadOnly Property Kennung As GerKennung
    Public ReadOnly Property Port As String = ""
    Public ReadOnly Property Baudrate As Integer
    Public ReadOnly Property IstVerbunden As Boolean
        Get
            Return Kennung IsNot Nothing
        End Get
    End Property
    Public Sub New(Optional PortFabrik As Func(Of String, Integer, IGerPort) = Nothing, Optional AntwortMs As Integer = 100)
        If AntwortMs < 1 OrElse AntwortMs > 100 Then Throw New ArgumentOutOfRangeException(NameOf(AntwortMs))
        If PortFabrik Is Nothing Then
            PortNeu = Function(Name As String, Tempo As Integer) CType(New SerienKanal(Name, Tempo), IGerPort)
        Else
            PortNeu = PortFabrik
        End If
        AntwortZeit = AntwortMs
    End Sub
    Public Async Function SuchenAsync(Ports As IEnumerable(Of String), Tempo As Integer) As Task(Of List(Of GerFund))
        Dim Namen = Ports.Where(Function(Name) Not String.IsNullOrWhiteSpace(Name)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
        Await Sperre.WaitAsync().ConfigureAwait(False)
        Using Stoppen As New CancellationTokenSource()
            SyncLock Zustand
                Abbruch = Stoppen
            End SyncLock
            Try
                Return Await Task.Run(Function() SuchenIntern(Namen, Tempo, Stoppen.Token)).ConfigureAwait(False)
            Finally
                SyncLock Zustand
                    Abbruch = Nothing
                End SyncLock
                Sperre.Release()
            End Try
        End Using
    End Function
    Private Function SuchenIntern(Namen As String(), Tempo As Integer, Stoppen As CancellationToken) As List(Of GerFund)
        KandidatenLeeren()
        Dim Funde As New List(Of GerFund)
        For Each Name In Namen
            If Stoppen.IsCancellationRequested Then Exit For
            If IstVerbunden AndAlso String.Equals(Name, Port, StringComparison.OrdinalIgnoreCase) Then
                Funde.Add(New GerFund(Port, Baudrate, Kennung))
                Continue For
            End If
            Dim Neu As IGerPort = Nothing
            Try
                Neu = PortNeu(Name, Tempo)
                Neu.Oeffnen()
                Neu.EingangLeeren()
                Dim Empfang As New StringBuilder()
                Dim EmpfangVorAuswahl As String = ""
                For Versuch = 1 To 2
                    If Stoppen.IsCancellationRequested Then Exit For
                    Dim Frage = GerProtokoll.Telegramm("ID", "", "", "", "", "")
                    RaiseEvent Telegramm(Name & " TX " & Frage)
                    Neu.Senden(Frage & vbLf)
                    Dim Ger = AntwortLesen(Neu, Name, Empfang, EmpfangVorAuswahl, Stoppen)
                    If Ger Is Nothing Then Continue For
                    If Stoppen.IsCancellationRequested Then Exit For
                    Kandidaten.Add(Name, Neu) : Neu = Nothing
                    Funde.Add(New GerFund(Name, Tempo, Ger) With {.EmpfangVorAuswahl = EmpfangVorAuswahl})
                    Exit For                                                                          ' Erfolg: keine zweite Abfrage und keine erneute Prüfung bei Auswahl.
                Next
            Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is InvalidOperationException OrElse TypeOf Fehler Is ArgumentException OrElse TypeOf Fehler Is TimeoutException
                ' Belegte, verschwundene oder nicht erreichbare Ports sind keine gefundenen Maschinen.
            Finally
                PortSchliessen(Neu)
            End Try
        Next
        Return Funde
    End Function
    Private Function AntwortLesen(Quelle As IGerPort, Name As String, Empfang As StringBuilder, ByRef EmpfangVorAuswahl As String, Stoppen As CancellationToken) As GerKennung
        Dim Uhr = Stopwatch.StartNew()
        Do While Uhr.ElapsedMilliseconds < AntwortZeit AndAlso Not Stoppen.IsCancellationRequested
            Dim Text = Quelle.EmpfangLesen()
            For Index = 0 To Text.Length - 1
                Dim Zeichen = Text(Index)
                If Zeichen = ChrW(10) Then
                    Dim Zeile = Empfang.ToString()
                    EmpfangProtokollieren(Name, Zeile)
                    If GerProtokoll.NeustartFrage(Zeile) Then EmpfangVorAuswahl = Zeile & vbLf
                    Empfang.Clear()
                ElseIf Zeichen <> ChrW(13) Then
                    Empfang.Append(Zeichen)
                    If Empfang.Length > 80 Then Empfang.Clear()
                    If Zeichen = ":"c Then
                        Dim Ger = GerProtokoll.IdVersuchen(Empfang.ToString())
                        If Ger IsNot Nothing Then
                            EmpfangProtokollieren(Name, Empfang.ToString())
                            EmpfangVorAuswahl &= Text.Substring(Index + 1)
                            Return Ger
                        End If
                    End If
                End If
            Next
            If Text.Length = 0 AndAlso Stoppen.WaitHandle.WaitOne(2) Then Exit Do
        Loop
        Return Nothing                                                                               ' Nach 100 ms gegebenenfalls genau ein weiterer Versuch.
    End Function
    Private SucheAbbruch As Boolean
    ' Sucht mit der gewünschten Baudrate und, wenn niemand antwortet, mit der anderen (Firmware 7.8: 115200, bis 7.7: 128000).
    Public Async Function SuchenMitAltAsync(Ports As IEnumerable(Of String), Tempo As Integer) As Task(Of List(Of GerFund))
        SucheAbbruch = False
        Dim Namen = Ports.ToArray()
        Dim Funde = Await SuchenAsync(Namen, Tempo).ConfigureAwait(False)
        If Funde.Count = 0 AndAlso Not SucheAbbruch Then Funde = Await SuchenAsync(Namen, If(Tempo = GerProtokoll.StdBaud, GerProtokoll.AltBaud, GerProtokoll.StdBaud)).ConfigureAwait(False)
        Return Funde
    End Function
    Public Async Function AuswaehlenAsync(Fund As GerFund) As Task(Of Boolean)
        Await Sperre.WaitAsync().ConfigureAwait(False)
        Try
            If IstVerbunden AndAlso String.Equals(Fund.Port, Port, StringComparison.OrdinalIgnoreCase) Then Return True
            Dim Neu As IGerPort = Nothing
            If Not Kandidaten.TryGetValue(Fund.Port, Neu) Then Return False
            Kandidaten.Remove(Fund.Port)
            If Kanal IsNot Nothing Then Kandidaten(Port) = Kanal
            Kanal = Neu : _Port = Fund.Port : _Baudrate = Fund.Baudrate : _Kennung = Fund.Kennung
            LetztesTx = "" : LetztesRx = ""
            ZVergessen() : WerkzeugVergessen()
            _SpindelAn = Nothing : _EnAn = Nothing : MeldungsPuffer.Clear()
            PumpeStatusSetzen(Nothing) : LichtStatusSetzen(Nothing)
            Pruefungen.Clear()
            XYBezugNoetig = False
            FahrwerteNeu = Nothing
            Bremst = False
            Try
                MeldungVerarbeiten(Fund.EmpfangVorAuswahl)
            Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is InvalidOperationException OrElse TypeOf Fehler Is TimeoutException OrElse TypeOf Fehler Is UnauthorizedAccessException
                TrennenIntern()
                Return False
            End Try
            Return True
        Finally
            Sperre.Release()
        End Try
    End Function

    Public Function HandSendenAsync(Befehl As String, Schritte As Integer, Gkw As Integer) As Task(Of Boolean)
        Dim Ger = Kennung
        Dim Text = GerProtokoll.HandBefehl(Befehl, Schritte, Gkw, Ger IsNot Nothing AndAlso Ger.FahrtMitF)
        Return HandTelegrammAsync(Text, Ger, 50, CancellationToken.None)
    End Function
    Public Function FahrwerteSendenAsync(Werte As CNC26.Core.FahrTempo, Optional Warten As Boolean = False) As Task(Of Boolean)
        Return HandTelegrammAsync(Nothing, Kennung, If(Warten, Timeout.Infinite, AntwortZeit), CancellationToken.None, Werte)
    End Function
    Public Function DauerHaltenAsync(Ger As GerKennung, Abbruch As CancellationToken) As Task(Of Boolean)
        Return HandTelegrammAsync(GerProtokoll.HandSteuerBefehl("DL"), Ger, 0, Abbruch, Pruefen:=False)
    End Function
    Public Function TempoSendenAsync(Ger As GerKennung, Wert As Integer, Abbruch As CancellationToken) As Task(Of Boolean)
        Return HandTelegrammAsync(GerProtokoll.TempoBefehl(Wert), Ger, 0, Abbruch, Pruefen:=False)
    End Function
    Public Function HandBremsenAsync(Ger As GerKennung) As Task(Of Boolean)
        Return HandTelegrammAsync(GerProtokoll.HandSteuerBefehl("BR"), Ger, 200, CancellationToken.None, Pruefen:=False, Bremsen:=True)
    End Function
    Public Function HandStoppAsync(Ger As GerKennung, Optional NurBremsung As Boolean = False) As Task(Of Boolean)
        Return HandTelegrammAsync(GerProtokoll.HandSteuerBefehl("STOP"), Ger, 200, CancellationToken.None, NurBremsung:=NurBremsung)
    End Function
    Public Async Function DauerStartAsync(Ger As GerKennung, Befehl As String, Schritte As Integer, Gkw As Integer, Stoppen As CancellationToken) As Task(Of Boolean)
        Dim Text = GerProtokoll.HandBefehl(Befehl, Schritte, Gkw, Ger.FahrtMitF)
        If Not Await Sperre.WaitAsync(AntwortZeit, Stoppen).ConfigureAwait(False) Then Return False
        Try
            Return Await Task.Run(Function()
                                      If Kanal Is Nothing OrElse Kennung IsNot Ger OrElse Stoppen.IsCancellationRequested Then Return False
                                      Try
                                          MeldungVerarbeiten(Kanal.EmpfangLesen())                   ' Bereits empfangenen Status von der Abfrage trennen.
                                          PosFertig = Nothing
                                          TelegrammSenden(GerProtokoll.HandSteuerBefehl("POS?"))
                                          Dim Uhr = Stopwatch.StartNew()
                                          Do Until Stoppen.IsCancellationRequested OrElse Uhr.ElapsedMilliseconds >= AntwortZeit
                                              MeldungVerarbeiten(Kanal.EmpfangLesen())
                                              If PosFertig.HasValue Then
                                                  If Not PosFertig.Value OrElse Stoppen.IsCancellationRequested Then Return False
                                                  If Stoppen.WaitHandle.WaitOne(20) Then Return False ' BASCOM gibt nach der Antwort noch Diagnose aus.
                                                  Pruefungen.Remove("F")                              ' Kein älteres F bei laufender Dauerfahrt wiederholen.
                                                  Pruefungen.Remove("STOP")                           ' Ein alter Stopp gehört nicht zur neuen Fahrt.
                                                  TelegrammSenden(Text)                               ' Dauerfahrt mit genau einem F starten.
                                                  Thread.Sleep(20)                                   ' Empfangszeile vor dem nächsten Telegramm freigeben.
                                                  If Not Stoppen.IsCancellationRequested Then TelegrammSenden(GerProtokoll.HandSteuerBefehl("DL"))
                                                  Return True
                                              End If
                                              If Stoppen.WaitHandle.WaitOne(2) Then Exit Do
                                          Loop
                                      Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is InvalidOperationException OrElse TypeOf Fehler Is TimeoutException
                                          TrennenIntern()
                                      End Try
                                      Return False
                                  End Function).ConfigureAwait(False)
        Finally
            Sperre.Release()
        End Try
    End Function
    Public Function SignalSendenAsync() As Task(Of Boolean)
        Dim Text = GerProtokoll.Telegramm("B", "300", "300", "", "", "")
        Return HandTelegrammAsync(Text, Kennung, AntwortZeit, CancellationToken.None, Pruefen:=False)
    End Function
    Private Async Function HandTelegrammAsync(Text As String, Ger As GerKennung, WarteMs As Integer, Stoppen As CancellationToken, Optional Werte As CNC26.Core.FahrTempo = Nothing, Optional Pruefen As Boolean = True, Optional Bremsen As Boolean = False, Optional NurBremsung As Boolean = False) As Task(Of Boolean)
        If Not Await Sperre.WaitAsync(WarteMs, Stoppen).ConfigureAwait(False) Then Return False       ' Fahraufträge nicht hinter anderen Befehlen aufstauen.
        Try
            Return Await Task.Run(Function()
                                      If Kanal Is Nothing OrElse Kennung IsNot Ger OrElse Stoppen.IsCancellationRequested OrElse (NurBremsung AndAlso Not Bremst) Then Return False
                                      Try
                                          If Werte IsNot Nothing Then Return Ger.FahrtMitF AndAlso FahrwerteSenden(Werte, Stoppen)
                                          If Pruefen Then
                                              HandTelegrammSenden(Text)
                                          Else
                                              TelegrammSenden(Text)
                                          End If
                                          If Bremsen Then Bremst = True
                                          Return True                                                ' Gesendet, noch keine Fertigmeldung der Achse.
                                      Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is InvalidOperationException OrElse TypeOf Fehler Is TimeoutException
                                          TrennenIntern()
                                          Return False
                                      End Try
                                  End Function).ConfigureAwait(False)
        Finally
            Sperre.Release()
        End Try
    End Function
    Private Sub HandTelegrammSenden(Text As String)
        Dim Pruefung As New TelegrammPruefung(Text)
        If Pruefung.Felder(0) = "STOP" Then
            Bremst = False
            For Each Befehl In {"F", "X", "Y", "Z"}
                Pruefungen.Remove(Befehl)
            Next
        ElseIf {"F", "X", "Y", "Z"}.Contains(Pruefung.Felder(0), StringComparer.Ordinal) Then
            Pruefungen.Remove("STOP")                                                                 ' Ein alter Stopp gehört nicht zur neuen Fahrt.
        End If
        Dim Offen As TelegrammPruefung = Nothing
        If Pruefungen.TryGetValue(Pruefung.Felder(0), Offen) AndAlso Offen.Text = Text AndAlso (Offen.FehlerSeit.HasValue OrElse Offen.AntwortSeit.HasValue) Then Return
        Pruefungen(Pruefung.Felder(0)) = Pruefung
        TelegrammSenden(Text)
    End Sub
    Private Sub TelegrammSenden(Text As String)
        GerProtokoll.Zerlegen(Text)                                                               ' Nur vollständige Sechs-Feld-Telegramme senden.
        Kanal.Senden(Text & vbLf)
        LetztesTx = Text
        RaiseEvent Telegramm(Port & " TX " & Text)
    End Sub
    Private Function FahrwerteSenden(Werte As CNC26.Core.FahrTempo, Stoppen As CancellationToken) As Boolean
        If Stoppen.IsCancellationRequested Then Return False
        MeldungVerarbeiten(Kanal.EmpfangLesen())
        If Not FahrwerteNeu.HasValue OrElse FahrwerteNeu.Value Then
            If FahrwertePruefen(Werte, Stoppen, Neu:=True, Probe:=Not FahrwerteNeu.HasValue) Then Return True
            If FahrwerteNeu.GetValueOrDefault() OrElse Stoppen.IsCancellationRequested Then Return False
        End If
        If Not FahrwertePruefen(Werte, Stoppen, Neu:=False) Then Return False
        If Not FahrwerteNeu.HasValue Then FahrwerteNeu = False
        Return True
    End Function
    Private Function FahrwertePruefen(Werte As CNC26.Core.FahrTempo, Stoppen As CancellationToken, Neu As Boolean, Optional Probe As Boolean = False) As Boolean
        Dim Kennung = If(Neu, "GN", "G"), Befehl = GerProtokoll.FahrwerteBefehl(Werte, Neu)
        _FahrwerteHinweis = "TX " & Befehl & vbCrLf & If(Neu, "Keine NG-Quittung empfangen.", "Keine G-Antwort empfangen.")
        HandTelegrammSenden(Befehl)
        Dim Pruefung = Pruefungen(Kennung), Anfang = Environment.TickCount64
        If Not Probe Then Pruefung.AntwortSeit = Anfang
        Do Until Stoppen.IsCancellationRequested
            MeldungVerarbeiten(Kanal.EmpfangLesen())
            If Pruefung.Ergebnis.HasValue Then Return Pruefung.Ergebnis.Value AndAlso Not Stoppen.WaitHandle.WaitOne(AntwortPause)
            If Probe AndAlso Environment.TickCount64 - Anfang >= AntwortZeit AndAlso Not Pruefung.AntwortSeit.HasValue Then Exit Do
            If Stoppen.WaitHandle.WaitOne(2) Then Exit Do
        Loop
        Pruefungen.Remove(Kennung)
        Return False
    End Function
    Private Function BestaetigungVerarbeiten(Zeile As String) As Boolean
        Dim Teile = Zeile.Split(":"c)
        If Teile.Length <> 7 OrElse Teile(6) <> "" Then Return False
        Dim Kennung = Teile(0)
        If Kennung = "NG" Then
            FahrwerteNeu = True
            Dim Grundwerte As TelegrammPruefung = Nothing
            If Pruefungen.TryGetValue("GN", Grundwerte) Then
                _FahrwerteHinweis = "TX " & Grundwerte.Text & vbCrLf & "RX " & Zeile
                Grundwerte.Ergebnis = Teile(5).Trim() = "OK" AndAlso GerProtokoll.EchofelderGleich(Teile, Grundwerte.Felder)
                Pruefungen.Remove("GN")
                If Not Grundwerte.Ergebnis.Value Then RaiseEvent UebertragungsFehler("NG bestätigt die gesendeten Grundgeschwindigkeiten nicht.")
            End If
            Return True
        End If
        If (Kennung = "G" OrElse Kennung = "ERR") AndAlso Pruefungen.ContainsKey("G") Then
            _FahrwerteHinweis = "TX " & Pruefungen("G").Text & vbCrLf & "RX " & String.Concat(Zeile.Select(Function(Z) If(Char.IsControl(Z), $"<{AscW(Z):X2}>", Z.ToString())))
        End If
        Dim Markiert = Teile(5).Trim() = "?"
        If Not Markiert AndAlso Kennung <> "G" Then Return False
        Dim Pruefung As TelegrammPruefung = Nothing
        If Not Pruefungen.TryGetValue(Kennung, Pruefung) Then Return True
        Dim Gleich = GerProtokoll.EchofelderGleich(Teile, Pruefung.Felder)
        If Gleich AndAlso (Markiert OrElse Teile(5).Trim() = "OK") Then
            Pruefung.Ergebnis = True
            Pruefungen.Remove(Kennung)
        ElseIf Markiert Then
            Pruefung.AntwortSeit = Nothing
            If Not Pruefung.FehlerSeit.HasValue Then Pruefung.FehlerSeit = Environment.TickCount64
        Else
            Pruefung.Ergebnis = False
            Pruefungen.Remove(Kennung)
        End If
        Return True
    End Function
    Private Sub WiederholungenPruefen()
        Dim Jetzt = Environment.TickCount64
        For Each Eintrag In Pruefungen.ToArray()
            Dim Pruefung = Eintrag.Value
            Dim Abweichung = Pruefung.FehlerSeit.HasValue AndAlso Jetzt - Pruefung.FehlerSeit.Value >= AntwortPause
            Dim Ausgeblieben = Pruefung.AntwortSeit.HasValue AndAlso Jetzt - Pruefung.AntwortSeit.Value >= AntwortZeit
            If Not Abweichung AndAlso Not Ausgeblieben Then Continue For
            If Pruefung.Wiederholungen >= MaxWiederholungen Then
                Pruefung.Ergebnis = False
                Pruefungen.Remove(Eintrag.Key)
                RaiseEvent UebertragungsFehler($"Telegramm {Eintrag.Key}: nach drei Wiederholungen keine passende Bestätigung.")
                Continue For
            End If
            Pruefung.FehlerSeit = Nothing
            Pruefung.AntwortSeit = Jetzt
            Pruefung.Wiederholungen += 1
            TelegrammSenden(Pruefung.Text)
        Next
    End Sub
    Public Function EnPruefenAsync() As Task(Of Boolean?)
        Return EnAktionAsync(Nothing)
    End Function
    Public Function EnSetzenAsync(Ein As Boolean) As Task(Of Boolean?)
        Return EnAktionAsync(Ein)
    End Function
    Private Async Function EnAktionAsync(Soll As Boolean?) As Task(Of Boolean?)
        Await Sperre.WaitAsync().ConfigureAwait(False)
        Using Stoppen As New CancellationTokenSource()
            SyncLock Zustand
                Abbruch = Stoppen
            End SyncLock
            Try
                Return Await Task.Run(Function()
                                          If Kanal Is Nothing OrElse Stoppen.IsCancellationRequested Then Return CType(Nothing, Boolean?)
                                          _EnAn = Nothing
                                          Try
                                              If Soll.HasValue Then
                                                  Dim Befehl = GerProtokoll.EnBefehl(Soll.Value)
                                                  HandTelegrammSenden(Befehl)
                                                  If Stoppen.Token.WaitHandle.WaitOne(20) Then Return CType(Nothing, Boolean?)
                                              End If
                                              For Versuch = 1 To 2
                                                  If Stoppen.IsCancellationRequested Then Exit For
                                                  Dim Frage = GerProtokoll.EnFrage()
                                                  HandTelegrammSenden(Frage)
                                                  Dim Uhr = Stopwatch.StartNew()
                                                  Do While Uhr.ElapsedMilliseconds < AntwortZeit AndAlso Not Stoppen.IsCancellationRequested
                                                      MeldungVerarbeiten(Kanal.EmpfangLesen())
                                                      If EnAn.HasValue Then Return EnAn
                                                      If Stoppen.Token.WaitHandle.WaitOne(2) Then Exit Do
                                                  Loop
                                              Next
                                          Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is InvalidOperationException OrElse TypeOf Fehler Is TimeoutException
                                              TrennenIntern()
                                          End Try
                                          Return CType(Nothing, Boolean?)
                                      End Function).ConfigureAwait(False)
            Finally
                SyncLock Zustand
                    Abbruch = Nothing
                End SyncLock
                Sperre.Release()
            End Try
        End Using
    End Function
    Public Function SpindelPruefenAsync() As Task(Of Boolean?)
        Return SpindelAktionAsync(Nothing)
    End Function
    Public Function SpindelSetzenAsync(Ein As Boolean) As Task(Of Boolean?)
        Return SpindelAktionAsync(Ein)
    End Function
    Private Async Function SpindelAktionAsync(Soll As Boolean?) As Task(Of Boolean?)
        Await Sperre.WaitAsync().ConfigureAwait(False)
        Using Stoppen As New CancellationTokenSource()
            SyncLock Zustand
                Abbruch = Stoppen
            End SyncLock
            Try
                Return Await Task.Run(Function() SpindelIntern(Soll, Stoppen.Token)).ConfigureAwait(False)
            Finally
                SyncLock Zustand
                    Abbruch = Nothing
                End SyncLock
                Sperre.Release()
            End Try
        End Using
    End Function
    Private Function SpindelIntern(Soll As Boolean?, Stoppen As CancellationToken) As Boolean?
        If Kanal Is Nothing OrElse Stoppen.IsCancellationRequested Then Return Nothing
        Try
            Dim Vorab = MeldungVerarbeiten(Kanal.EmpfangLesen())                                                  ' Bereits eingetroffene Antworten nicht beim nächsten Klick verwerfen.
            If Not Soll.HasValue AndAlso Vorab.HasValue Then Return Vorab
            If Soll.HasValue Then
                _SpindelAn = Nothing
                Dim Befehl = GerProtokoll.SpindelBefehl(Soll.Value)
                HandTelegrammSenden(Befehl)
                If Stoppen.WaitHandle.WaitOne(20) Then Return Nothing                                ' Empfangsflag vor der folgenden Abfrage freigeben lassen.
            End If
            For Versuch = 1 To 2
                If Stoppen.IsCancellationRequested Then Exit For
                Dim Frage = GerProtokoll.SpindelFrage()
                HandTelegrammSenden(Frage)
                Dim Wert = SpindelAntwort(Kanal, Stoppen)
                If Wert.HasValue Then
                    _SpindelAn = Wert
                    Return Wert
                End If
            Next
        Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is InvalidOperationException OrElse TypeOf Fehler Is TimeoutException
            TrennenIntern()
        End Try
        _SpindelAn = Nothing                                                                          ' Keine Bestätigung bedeutet unbekannt, niemals automatisch ausgeschaltet.
        Return Nothing
    End Function

    Private Function SpindelAntwort(Quelle As IGerPort, Stoppen As CancellationToken) As Boolean?
        Dim Uhr = Stopwatch.StartNew()
        Do While Uhr.ElapsedMilliseconds < AntwortZeit AndAlso Not Stoppen.IsCancellationRequested
            Dim Text = Quelle.EmpfangLesen()
            Dim Wert = MeldungVerarbeiten(Text)
            If Wert.HasValue Then Return Wert
            If Text.Length = 0 AndAlso Stoppen.WaitHandle.WaitOne(2) Then Exit Do
        Loop
        Return Nothing
    End Function
    Private Function MeldungVerarbeiten(Text As String) As Boolean?
        Dim Ergebnis As Boolean? = Nothing
        For Each Zeichen In Text
            If Zeichen = ChrW(10) Then
                Dim Zeile = MeldungsPuffer.ToString()
                MeldungsPuffer.Clear()
                EmpfangProtokollieren(Port, Zeile)
                If GerProtokoll.NeustartFrage(Zeile) Then NeustartVerarbeiten()
            ElseIf Zeichen <> ChrW(13) Then
                MeldungsPuffer.Append(Zeichen)
                If MeldungsPuffer.Length > 80 Then
                    EmpfangProtokollieren(Port, MeldungsPuffer.ToString())
                    MeldungsPuffer.Clear()
                End If
                If Zeichen = ":"c Then
                    Dim Zeile = MeldungsPuffer.ToString()
                    If BestaetigungVerarbeiten(Zeile) Then
                        EmpfangProtokollieren(Port, Zeile)
                        MeldungsPuffer.Clear()
                        Continue For
                    End If
                    If GerProtokoll.GrenzenLesen(Zeile, Nothing, Nothing) Then
                        EmpfangProtokollieren(Port, Zeile)
                        MeldungsPuffer.Clear()
                        Continue For
                    End If
                    Dim Stillstand = GerProtokoll.PosFertigLesen(Zeile)
                    If Stillstand.HasValue Then
                        PosFertig = Stillstand
                        If Stillstand.Value Then Bremst = False
                        If AutoEmpfang AndAlso BereichErwartet Is Nothing Then AutoAntwort = Zeile
                        EmpfangProtokollieren(Port, Zeile)
                        MeldungsPuffer.Clear()
                        Continue For
                    End If
                    Dim Pumpenwert = GerProtokoll.PumpeLesen(Zeile)
                    If Pumpenwert.HasValue Then
                        PumpeStatusSetzen(Pumpenwert)
                        EmpfangProtokollieren(Port, Zeile)
                        MeldungsPuffer.Clear()
                        Continue For
                    End If
                    Dim Lichtwert = GerProtokoll.LichtLesen(Zeile)
                    If Lichtwert.HasValue Then
                        LichtStatusSetzen(Lichtwert)
                        EmpfangProtokollieren(Port, Zeile)
                        MeldungsPuffer.Clear()
                        Continue For
                    End If
                    Dim Wert = GerProtokoll.SpindelLesen(Zeile)
                    If Wert.HasValue Then
                        _SpindelAn = Wert : Ergebnis = Wert
                        RaiseEvent SpindelNeu()
                        EmpfangProtokollieren(Port, Zeile)
                        MeldungsPuffer.Clear()
                    ElseIf GerProtokoll.IdVersuchen(MeldungsPuffer.ToString()) IsNot Nothing Then
                        EmpfangProtokollieren(Port, Zeile)
                        MeldungsPuffer.Clear()
                    Else
                        Dim EnWert = GerProtokoll.EnLesen(MeldungsPuffer.ToString())
                        If EnWert.HasValue Then
                            _EnAn = EnWert
                            RaiseEvent EnNeu()
                            EmpfangProtokollieren(Port, Zeile)
                            MeldungsPuffer.Clear()
                            Continue For
                        End If
                        Dim Antwort = GerProtokoll.FahrAntwortLesen(Zeile)
                        If Antwort IsNot Nothing Then
                            BereichEmpfangen(Zeile)
                            If AutoEmpfang AndAlso BereichErwartet Is Nothing AndAlso (Zeile.StartsWith("E:", StringComparison.Ordinal) OrElse Zeile.StartsWith("ERR:", StringComparison.Ordinal) OrElse Zeile.StartsWith("F:", StringComparison.Ordinal)) Then AutoAntwort = Zeile
                            If Bremst AndAlso Zeile.StartsWith("E:", StringComparison.Ordinal) AndAlso Zeile.Split(":"c)(1).Trim() = "1" Then Bremst = False
                            EmpfangProtokollieren(Port, Zeile)
                            RaiseEvent FahrAntwort(Antwort.Split({vbCrLf}, StringSplitOptions.None)(0))
                            MeldungsPuffer.Clear()
                        End If
                    End If
                End If
            End If
        Next
        WiederholungenPruefen()
        Return Ergebnis
    End Function
    Private Sub NeustartVerarbeiten()
        PumpeStatusSetzen(Nothing) : LichtStatusSetzen(Nothing)
        XYBezugNoetig = True
        FahrwerteNeu = True
        If AutoEmpfang Then AutoNeustart = True
        ZVergessen() : WerkzeugVergessen()
        PosFertig = Nothing : Bremst = False
        For Each Befehl In Pruefungen.Keys.ToArray()
            If Befehl <> "G" AndAlso Befehl <> "GN" Then Pruefungen.Remove(Befehl)                 ' Alte Bewegungen nach dem Neustart nicht erneut senden.
        Next
        Dim Werte = If(Volatile.Read(TempoStand), New CNC26.Core.FahrTempo())
        RaiseEvent FahrAntwort("Steuerkarte neu gestartet: X/Y- und Z-Bezug ungültig.")
        HandTelegrammSenden(GerProtokoll.FahrwerteBefehl(Werte, Neu:=True))
        Pruefungen("GN").AntwortSeit = Environment.TickCount64
    End Sub
    Private Sub EmpfangProtokollieren(Name As String, Zeile As String)
        If Zeile.Length = 0 Then Return
        Dim Sichtbar = String.Concat(Zeile.Select(Function(Z) If(Char.IsControl(Z), $"<{AscW(Z):X2}>", Z.ToString())))
        LetztesRx = Sichtbar
        RaiseEvent Telegramm(Name & " RX " & Sichtbar)
    End Sub
    Public Async Function MeldungenLesenAsync() As Task
        If Not Await Sperre.WaitAsync(0).ConfigureAwait(False) Then Return
        Try
            Await Task.Run(Sub()
                               If Kanal Is Nothing Then Return
                               Try
                                   MeldungVerarbeiten(Kanal.EmpfangLesen())                            ' Auch außerhalb einer Befehlsabfrage laufend empfangen.
                               Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is InvalidOperationException OrElse TypeOf Fehler Is UnauthorizedAccessException
                                   TrennenIntern()
                               End Try
                           End Sub).ConfigureAwait(False)
        Finally
            Sperre.Release()
        End Try
    End Function
    Public Sub Abbrechen()
        SyncLock Zustand
            SucheAbbruch = True : Abbruch?.Cancel()
        End SyncLock
    End Sub
    Public Sub FundeFreigeben()
        Sperre.Wait()
        Try
            KandidatenLeeren()
        Finally
            Sperre.Release()
        End Try
    End Sub
    Private Sub KandidatenLeeren()
        For Each Wert In Kandidaten.Values
            PortSchliessen(Wert)
        Next
        Kandidaten.Clear()
    End Sub
    Private Shared Sub PortSchliessen(Wert As IGerPort)
        Try
            Wert?.Dispose()
        Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is InvalidOperationException OrElse TypeOf Fehler Is UnauthorizedAccessException
            ' Bei bereits entferntem USB-Gerät trotzdem den übrigen Zustand freigeben.
        End Try
    End Sub
    Public Async Function TrennenAsync() As Task
        Abbrechen()
        Await Sperre.WaitAsync().ConfigureAwait(False)
        Try
            Await Task.Run(Sub()
                               PumpeAbschalten()
                               TrennenIntern()
                           End Sub).ConfigureAwait(False)
        Finally
            Sperre.Release()
        End Try
    End Function
    Private Sub TrennenIntern()
        ZVergessen() : WerkzeugVergessen()
        KandidatenLeeren()
        Dim Alt = Kanal
        Kanal = Nothing : _Kennung = Nothing : _Port = "" : _Baudrate = 0 : _SpindelAn = Nothing : _EnAn = Nothing
        PumpeStatusSetzen(Nothing) : LichtStatusSetzen(Nothing)
        Bremst = False
        XYBezugNoetig = False
        FahrwerteNeu = Nothing
        MeldungsPuffer.Clear()
        Pruefungen.Clear()
        PortSchliessen(Alt)
    End Sub
    ' Beim Beenden: Auch bei unbekanntem Zustand ausschalten.
    Private Sub SpindelAbschalten()
        If Kanal Is Nothing OrElse (_SpindelAn.HasValue AndAlso Not _SpindelAn.Value) Then Return
        Try
            HandTelegrammSenden(GerProtokoll.SpindelBefehl(False))
            Thread.Sleep(20)                                                                   ' Empfangszeile vor dem nächsten Telegramm freigeben.
        Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is InvalidOperationException OrElse TypeOf Fehler Is TimeoutException
            TrennenIntern()
        End Try
    End Sub
    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            Abbrechen()
            Sperre.Wait()
            Try
                SpindelAbschalten()
                PumpeAbschalten()                                                               ' Die Karte taktet sonst nach dem Beenden weiter.
                TrennenIntern()
            Finally
                Sperre.Release()
            End Try
        End If
        MyBase.Dispose(disposing)
    End Sub
End Class
