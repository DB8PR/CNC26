Imports System.Threading
Imports System.Threading.Tasks
' Handfahrt direkt im Hauptfenster; der Nachrichtenfilter öffnet kein Zusatzfenster.
Partial Public Class Form1
    Implements IMessageFilter
    Private HandBeschaeftigt As Boolean
    Private Const HandHaltenMs As Integer = 200
    Private Const HandTaktMs As Integer = 25
    Private Const DauerMinSchritte As Integer = 256
    Private Const RampStart As Integer = 46000, RampRate As Integer = 25                           ' Rampenwerte der BASCOM 7.3.
    Private HandLauf As HandAuftrag
    Private HandStopp As Task(Of Boolean)
    Private NotInheritable Class HandAuftrag
        Public Taste As Keys, Achse As String, Richtung As Integer, Schritte As Integer, Gkw As Integer
        Public Ger As GerKennung, Start As Task(Of Boolean)
        Public ReadOnly Abbruch As New CancellationTokenSource()
    End Class
    Private Sub HandEinrichten()
        AddHandler Shown, Sub() Application.AddMessageFilter(Me)
        AddHandler Disposed, Sub() Application.RemoveMessageFilter(Me)
        AddHandler Verbindung.FahrAntwort, AddressOf DiagnoseEintrag
        AddHandler Verbindung.UebertragungsFehler, AddressOf DiagnoseEintrag
        AddHandler Deactivate, Async Sub() Await HandEnde(False)
        AddHandler FormClosing, AddressOf HandSchliessen
    End Sub
    Private Function HandNachricht(ByRef Nachricht As Message) As Boolean Implements IMessageFilter.PreFilterMessage
        If (Nachricht.Msg <> &H100 AndAlso Nachricht.Msg <> &H101) OrElse Not Enabled OrElse Not ContainsFocus Then Return False
        Dim Ziel = Control.FromChildHandle(Nachricht.HWnd)
        If Ziel Is Nothing OrElse Ziel.FindForm() IsNot Me Then Return False                         ' Andere Fenster und Dialoge erhalten ihre eigene Tastaturbedienung.
        Dim Taste = CType(Nachricht.WParam.ToInt32(), Keys) Or Control.ModifierKeys
        Return HandTaste(Nachricht, Taste)
    End Function
    Private Function HandTaste(ByRef Nachricht As Message, Taste As Keys) As Boolean
        Dim TasteNr = Taste And Keys.KeyCode
        If Nachricht.Msg = &H101 Then
            If HandLauf Is Nothing OrElse (TasteNr <> HandLauf.Taste AndAlso TasteNr <> Keys.ControlKey AndAlso TasteNr <> Keys.LControlKey AndAlso TasteNr <> Keys.RControlKey) Then Return False
            HandLoslassen()
            Return True
        End If
        If (Taste And Keys.Modifiers) <> Keys.Control Then Return False
        Dim Befehl As String, Richtung As Integer
        Select Case TasteNr
            Case Keys.Right : Befehl = "X" : Richtung = 1
            Case Keys.Left : Befehl = "X" : Richtung = -1
            Case Keys.Up : Befehl = "Y" : Richtung = -1
            Case Keys.Down : Befehl = "Y" : Richtung = 1
            Case Keys.PageUp : Befehl = "Z" : Richtung = 1
            Case Keys.PageDown : Befehl = "Z" : Richtung = -1
            Case Else : Return False
        End Select
        If (Nachricht.LParam.ToInt64() And &H40000000L) <> 0 Then Return True                         ' Eine gehaltene Taste erzeugt keine weiteren Fahrten.
        HandStart(Befehl, Richtung, TasteNr)
        Return True
    End Function
    Private Sub HandStart(Befehl As String, Richtung As Integer, TasteNr As Keys)
        If MenuEdit.Checked Then
            DiagnoseEintrag("Handfahrt: beim Bearbeiten gesperrt.")
        ElseIf Not Verbindung.IstVerbunden Then
            DiagnoseEintrag("Handfahrt: keine Maschine verbunden.")
        ElseIf Verbindung.WerkzeugOben Then
            DiagnoseEintrag("Handfahrt: zuerst den Werkzeugwechsel beenden.")
        ElseIf Not VerbBeschaeftigt AndAlso Not HandBeschaeftigt AndAlso HandLauf Is Nothing Then
            If Befehl = "Y" AndAlso Verbindung.Kennung.Y0zuFahrt Then Richtung = -Richtung
            If Verbindung.Kennung.FahrtMitF Then
                Dim Lauf As New HandAuftrag With {.Taste = TasteNr, .Achse = Befehl, .Richtung = Richtung, .Schritte = EinstWerte.HandSchritte * Richtung, .Gkw = EinstWerte.FahrtLesen().G1, .Ger = Verbindung.Kennung}
                HandLauf = Lauf
                HandHalten(Lauf)
            Else
                HandSenden(Befehl, EinstWerte.HandSchritte * Richtung, EinstWerte.HandGkw)
            End If
        ElseIf VerbBeschaeftigt Then
            DiagnoseEintrag("Handfahrt: Schnittstelle belegt.")
        End If
    End Sub
    Private Async Sub HandHalten(Lauf As HandAuftrag)
        Dim Stoppen = Lauf.Abbruch.Token
        Try
            Await Task.Delay(HandHaltenMs, Stoppen)
            Dim RampSchritte = Math.Max(0, (Lauf.Gkw - RampStart + RampRate - 1) \ RampRate)
            Dim StartSchritte = Math.Max(DauerMinSchritte, 2 * RampSchritte + 1)                   ' Platz für Anfahrt und Bremsung.
            Dim Gesendet = Lauf.Gkw
            Lauf.Start = Verbindung.DauerStartAsync(Lauf.Ger, Lauf.Achse, StartSchritte * Lauf.Richtung, Lauf.Gkw, Stoppen)
            If Not Await Lauf.Start Then
                If Not Stoppen.IsCancellationRequested AndAlso Not IsDisposed Then DiagnoseEintrag("Dauerfahrt nicht gestartet: Stillstand nicht bestätigt oder Schnittstelle belegt.")
                Return
            End If
            Stoppen.ThrowIfCancellationRequested()
            If Not IsDisposed Then DiagnoseEintrag($"Dauerfahrt {Lauf.Achse} · F-Telegramm")
            While Verbindung.Kennung Is Lauf.Ger
                Await Task.Delay(HandTaktMs, Stoppen)
                If Lauf.Gkw <> Gesendet Then
                    Dim Neu = Lauf.Gkw
                    If Await Verbindung.TempoSendenAsync(Lauf.Ger, Neu, Stoppen) Then Gesendet = Neu
                End If
                Await Verbindung.DauerHaltenAsync(Lauf.Ger, Stoppen)
            End While
        Catch Fehler As OperationCanceledException When Stoppen.IsCancellationRequested
            ' Loslassen oder Verlassen des Fensters beendet die Haltemeldungen.
        Catch Fehler As Exception
            If Not IsDisposed Then DiagnoseEintrag("Dauerfahrt: " & Fehler.Message)
        Finally
            If HandLauf Is Lauf Then HandLauf = Nothing
            Lauf.Abbruch.Dispose()
        End Try
    End Sub
    Private Async Sub HandLoslassen()
        Await HandEnde(True)
    End Sub
    Private Function HandLoesen() As HandAuftrag
        Dim Lauf = HandLauf
        HandLauf = Nothing
        Lauf?.Abbruch.Cancel()
        Return Lauf
    End Function
    Private Async Function HandEnde(TasteLos As Boolean) As Task
        Dim Lauf = HandLoesen()
        Dim Bremsen = TasteLos AndAlso If(Lauf?.Ger.FahrtMitBr, False)
        If Lauf IsNot Nothing Then
            If Lauf.Start Is Nothing Then
                If TasteLos AndAlso Verbindung.Kennung Is Lauf.Ger Then HandSenden(Lauf.Achse, Lauf.Schritte, Lauf.Gkw)
                Return
            End If
            HandStopp = HandStoppNachStart(Lauf, Bremsen)
        End If
        Dim Auftrag = HandStopp
        If Lauf Is Nothing Then
            If Auftrag IsNot Nothing Then Await Auftrag
            If Not TasteLos Then Await Verbindung.HandStoppAsync(Verbindung.Kennung, NurBremsung:=True)
            Return
        End If
        HandBeschaeftigt = True
        Try
            If Not Await Auftrag AndAlso Not IsDisposed Then DiagnoseEintrag("Handfahrt: Brems- oder Stoppbefehl konnte nicht gesendet werden.")
        Finally
            If HandStopp Is Auftrag Then HandStopp = Nothing : HandBeschaeftigt = False
        End Try
    End Function
    Private Async Function HandStoppNachStart(Lauf As HandAuftrag, Optional Bremsen As Boolean = False) As Task(Of Boolean)
        Try
            If Not Await Lauf.Start.ConfigureAwait(False) Then Return False
        Catch Fehler As OperationCanceledException
            Return False
        End Try
        If Bremsen AndAlso Await Verbindung.HandBremsenAsync(Lauf.Ger).ConfigureAwait(False) Then Return True
        Return Await Verbindung.HandStoppAsync(Lauf.Ger).ConfigureAwait(False)
    End Function
    Private Sub HandSchliessen(Sender As Object, E As FormClosingEventArgs)
        Dim Lauf = HandLoesen()
        If Lauf?.Start IsNot Nothing Then HandStopp = HandStoppNachStart(Lauf)
        HandStopp?.GetAwaiter().GetResult()                                                        ' Beim Schließen auf den begrenzten Sendeversuch warten.
        If Lauf Is Nothing Then Verbindung.HandStoppAsync(Verbindung.Kennung, NurBremsung:=True).GetAwaiter().GetResult()
    End Sub
    Private Async Sub HandSenden(Befehl As String, Schritte As Integer, Gkw As Integer)
        HandBeschaeftigt = True
        Try
            Dim Erfolg = Await Verbindung.HandSendenAsync(Befehl, Schritte, Gkw)
            If IsDisposed Then Return
            If Not Erfolg Then
                DiagnoseEintrag("Handfahrt nicht gesendet: Schnittstelle belegt oder Maschine getrennt.")
            End If
        Catch Fehler As Exception
            If Not IsDisposed Then DiagnoseEintrag("Handfahrt: " & Fehler.Message)
        Finally
            HandBeschaeftigt = False
            If Not IsDisposed AndAlso Not Verbindung.IstVerbunden Then VerbAnzeige()
        End Try
    End Sub
    Private Sub DiagnoseEintrag(Text As String)
        If IsDisposed OrElse Disposing Then Return
        If Environment.CurrentManagedThreadId <> UiThread Then
            If Not IsHandleCreated Then Return
            Try
                BeginInvoke(New Action(Of String)(AddressOf DiagnoseEintrag), Text)
            Catch Fehler As InvalidOperationException
                ' Hauptfenster wurde während der Empfangsmeldung geschlossen.
            End Try
            Return
        End If
        Dim Zeit = Date.Now.ToString("MM-dd HH:mm:ss", Globalization.CultureInfo.InvariantCulture)
        Dim Zeilen = Text.ReplaceLineEndings(vbLf).TrimEnd(ChrW(10)).Split(ChrW(10))
        Diagnose.AppendText(String.Join(vbCrLf, Zeilen.Select(Function(Zeile) Zeit & " " & Zeile)) & vbCrLf)
    End Sub
End Class
