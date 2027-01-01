Imports System.Threading
Imports System.Threading.Tasks
Imports CNC26.Core
Partial Public Class Form1
    Private ReadOnly MenuAuto As New ToolStripMenuItem("Automatik starten") With {.Enabled = False, .ToolTipText = "Bereitet den Fräslauf vor. Erst der rote Startknopf startet Maschine und Spindel."}
    Private AutoScharf As Boolean, AutoFreigabe As Boolean = True
    Private AutoAbbruch As CancellationTokenSource
    Private AutoAuftrag As Task
    Private AutoRegulaer As Boolean
    Private Sub AutoVorbereiten(Sender As Object, E As EventArgs)
        If Verbindung.WerkzeugOben OrElse VerbBeschaeftigt OrElse HandBeschaeftigt OrElse HandLauf IsNot Nothing OrElse Not If(Verbindung.Kennung?.FahrtMitF, False) Then Return
        AutoFreigabe = True
        If MenuEdit.Checked OrElse Bild.FolgeAktiv Then EntwurfFertig()
        If Vorschau.Bahn.Count = 0 Then
            DiagnoseEintrag("Automatik: keine gültige Bahn geladen.")
            Return
        End If
        Dim Achsen = EinstWerte.AchsWerte()
        If Not Double.IsFinite(Achsen.X) OrElse Not Double.IsFinite(Achsen.Y) OrElse Achsen.X <= 0 OrElse Achsen.Y <= 0 Then
            DiagnoseEintrag("Automatik: unter Einstellungen → Achsen X und Y in Schritte/mm eintragen.")
            SeiteZeigen(2)
            Return
        End If
        SeiteZeigen(0)
        Bild.PositionSetzen(0, 0)
        AutoAnzeige()
    End Sub
    Private Sub AutoModusSetzen(Maschine As Boolean)
        AutoScharf = Maschine
        If Not Maschine Then AutoAbbrechen()
        AutoAnzeige()
    End Sub
    Private Sub AutoAnzeige()
        MenuAuto.Checked = AutoScharf
        Vorschau.AutoSetzen(AutoScharf, AutoAbbruch IsNot Nothing, AutoScharf AndAlso AutoFreigabe AndAlso MenuAuto.Enabled, AutoRegulaer AndAlso Not Verbindung.AutoKehrtZurueck, Verbindung.AutoPausiert, Verbindung.AutoKehrtZurueck)
        SteuerAnzeige()
    End Sub
    Private Async Sub AutoBedienen(Start As Boolean)
        If Not Start Then
            If Not Verbindung.AutoStoppAnfordern() Then AutoAbbrechen()
            Return
        End If
        If Verbindung.WerkzeugOben OrElse Not AutoScharf OrElse Not AutoFreigabe OrElse VerbBeschaeftigt OrElse HandBeschaeftigt OrElse HandLauf IsNot Nothing Then Return
        Dim Ger = Verbindung.Kennung
        If Not If(Ger?.FahrtMitF, False) Then
            AutoAbbrechen()
            Return
        End If
        If Not Verbindung.ZBereit Then
            Try
                AutoBahn(True)                                                                   ' Erst die Bahn prüfen, dann nach Z-Null fragen.
            Catch Fehler As Exception
                DiagnoseEintrag("Automatik: " & Fehler.Message)
                AutoAnzeige()
                Return
            End Try
            If Not Await ZNullErfragen() Then
                If Not IsDisposed Then ZWarnungStart() : AutoAnzeige()
                Return
            End If
            If Not AutoScharf OrElse Not AutoFreigabe OrElse VerbBeschaeftigt OrElse Verbindung.Kennung IsNot Ger Then AutoAnzeige() : Return
        End If
        Dim Abbruch As New CancellationTokenSource()
        AutoAbbruch = Abbruch
        VerbBeschaeftigt = True
        VerbAnzeige()
        Try
            Dim Bahn = AutoBahn()
            Dim Anzeige As IProgress(Of Integer) = New Progress(Of Integer)(Sub(Index)
                                                                                 If AutoAbbruch Is Abbruch AndAlso Not Abbruch.IsCancellationRequested AndAlso Not IsDisposed Then Bild.PositionSetzen(Index, 1)
                                                                             End Sub)
            Verbindung.TempoVorgeben(EinstWerte.FahrtLesen())
            AutoRegulaer = True
            AutoAnzeige()
            Dim Lauf = Verbindung.AutoFahrenAsync(Ger, Bahn, EinstWerte.ZFaktor(), EinstWerte.SpindelVorlauf, Anzeige, Abbruch.Token)
            AutoAuftrag = Lauf
            Dim Ergebnis = Await Lauf
            If Not IsDisposed Then
                If Ergebnis = AutoEnde.Fertig Then
                    Bild.PositionSetzen(Vorschau.Bahn.Count - 1, 1)
                    DiagnoseEintrag("Automatik: XYZ-Bahn beendet, Überfahrhöhe und roter Startpunkt bestätigt; Spindel AUS.")
                ElseIf Ergebnis = AutoEnde.Zurueck Then
                    Bild.PositionSetzen(0, 0)
                    ZHoeheOffen = False
                    DiagnoseEintrag("Stopp: Überfahrhöhe erreicht, zum roten Startpunkt zurückgefahren; Spindel AUS.")
                Else
                    AutoFreigabe = False : ZHoeheOffen = False
                    If Ergebnis = AutoEnde.Angehalten Then DiagnoseEintrag("Stopp: Rückfahrt angehalten; Spindel AUS.")
                End If
            End If
        Catch Fehler As OperationCanceledException When Abbruch.IsCancellationRequested
            AutoFreigabe = False
            If Not IsDisposed Then DiagnoseEintrag("Automatik abgebrochen.")
        Catch Fehler As Exception
            If AutoAuftrag IsNot Nothing Then AutoFreigabe = False
            If Not IsDisposed Then DiagnoseEintrag("Automatik: " & Fehler.Message)
        Finally
            AutoRegulaer = False
            AutoAuftrag = Nothing : AutoAbbruch = Nothing
            Abbruch.Dispose()
            VerbBeschaeftigt = False
            If Not IsDisposed Then VerbAnzeige()
        End Try
        If ZHoeheOffen AndAlso AutoFreigabe AndAlso Not IsDisposed Then Await ZFahren(False)
    End Sub
    Private Function AutoBahn(Optional OhneBezug As Boolean = False, Optional YNeu As Boolean = False) As List(Of AutoZiel)
        Dim Achsen = EinstWerte.AchsWerte()
        If Not Double.IsFinite(Achsen.X) OrElse Not Double.IsFinite(Achsen.Y) OrElse Achsen.X <= 0 OrElse Achsen.Y <= 0 Then Throw New InvalidOperationException("X und Y in Schritte/mm eintragen.")
        Dim FaktorZ = EinstWerte.ZFaktor(), Werte = EinstWerte.ZLesen()
        ZWegPruefen(Werte)
        If Not OhneBezug Then Verbindung.ZBezugLesen(FaktorZ)
        Dim Hoch = MaschinenVerb.ZSchritte(CDbl(Werte.Ueberfahrt), FaktorZ), Tief = MaschinenVerb.ZSchritte(CDbl(Werte.Eintauchen), FaktorZ)
        Dim Naehe = MaschinenVerb.ZSchritte(0.5, FaktorZ)                                         ' 0,5 mm über der Oberfläche endet die schnelle Anfahrt.
        Dim UmkehrY = Achsen.UmkehrY Xor If(Verbindung.Kennung?.Y0zuFahrt, YNeu)
        Dim FaktorX = If(Achsen.UmkehrX, -Achsen.X, Achsen.X), FaktorY = If(UmkehrY, -Achsen.Y, Achsen.Y)
        Dim Ziele As New List(Of AutoZiel) From {New AutoZiel With {.Z = Hoch, .Gang = 1}}
        Dim X As Integer, Y As Integer, Z = Hoch, Index As Integer
        For Each Weg In Vorschau.Bahn
            If AutoSchritte(Weg.X1 * FaktorX) <> X OrElse AutoSchritte(Weg.Y1 * FaktorY) <> Y Then Throw New InvalidOperationException("Die Bahn ist am Startpunkt oder zwischen zwei Abschnitten unterbrochen.")
            Dim NeuZ = If(Weg.Fraesen, Tief, Hoch)
            If NeuZ <> Z Then
                If Weg.Fraesen AndAlso Z > Naehe AndAlso Naehe > NeuZ Then Ziele.Add(New AutoZiel With {.X = X, .Y = Y, .Z = Naehe, .Gang = 1, .SpindelEin = True})   ' Luftweg mit G1, ab Oberfläche G3.
                Ziele.Add(New AutoZiel With {.X = X, .Y = Y, .Z = NeuZ, .Gang = If(Weg.Fraesen, 3, 1), .SpindelEin = Weg.Fraesen, .Tief = Weg.Fraesen})
                Z = NeuZ
            End If
            X = AutoSchritte(Weg.X2 * FaktorX) : Y = AutoSchritte(Weg.Y2 * FaktorY)
            Ziele.Add(New AutoZiel With {.X = X, .Y = Y, .Z = Z, .Gang = If(Weg.Fraesen, 2, 1), .Anzeige = Index, .Tief = Weg.Fraesen})
            Index += 1
        Next
        If Index = 0 OrElse X <> 0 OrElse Y <> 0 Then Throw New InvalidOperationException("Die Bahn muss zum roten Startpunkt zurückführen.")
        If Z <> Hoch Then Ziele.Add(New AutoZiel With {.Z = Hoch, .Gang = 1})
        Return Ziele
    End Function
    Private Shared Function AutoSchritte(Wert As Double) As Integer
        If Not Double.IsFinite(Wert) OrElse Math.Abs(Wert) > 1000000000 Then Throw New InvalidOperationException("Schrittzahl außerhalb des zulässigen Bereichs.")
        Return CInt(Math.Round(Wert, MidpointRounding.AwayFromZero))
    End Function
    Private Sub AutoPauseBedienen()
        If AutoRegulaer Then Verbindung.AutoPauseAnfordern()
    End Sub
    Private Sub AutoStatusNeu()
        If IsDisposed OrElse Disposing OrElse Not IsHandleCreated Then Return
        If InvokeRequired Then
            Try
                BeginInvoke(New Action(AddressOf AutoStatusNeu))
            Catch Fehler As InvalidOperationException
                ' Fenster wurde während der Rückmeldung geschlossen.
            End Try
            Return
        End If
        AutoAnzeige()
    End Sub
    Private Sub AutoAbbrechen()
        AutoAbbruch?.Cancel()
    End Sub
    Private Sub AutoSchliessen(Sender As Object, E As FormClosingEventArgs)
        AutoAbbrechen()
        Try
            AutoAuftrag?.GetAwaiter().GetResult()
        Catch Fehler As Exception
            ' Die Verbindung beendet die Fahrt vor dem Schließen.
        End Try
    End Sub
End Class
