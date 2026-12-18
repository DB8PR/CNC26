Imports System.Threading
Partial Public Class Form1
    Private JustageAktiv As Boolean, BereichAktiv As Boolean
    Private Async Sub ReferenzStart(Sender As Object, E As EventArgs)
        If Verbindung.WerkzeugOben OrElse VerbBeschaeftigt OrElse HandBeschaeftigt OrElse HandLauf IsNot Nothing OrElse HandStopp IsNot Nothing OrElse Not Verbindung.IstVerbunden Then Return
        Dim Ger = Verbindung.Kennung, Abbruch As New CancellationTokenSource()
        JustageAktiv = Ger.FahrtMitGw
        AutoAbbruch = Abbruch : VerbBeschaeftigt = True
        VerbAnzeige()
        Try
            If JustageAktiv Then
                Dim Lauf = Verbindung.ReferenzFahrenAsync(Ger, Abbruch.Token)
                AutoAuftrag = Lauf
                DiagnoseEintrag("X/Y-Nullfahrt läuft.")
                Dim Meldung = Await Lauf
                DiagnoseEintrag(If(Meldung, "X/Y-Nullfahrt abgeschlossen."))
            Else
                Dim Lauf = Verbindung.ReferenzSendenAsync(Ger, Abbruch.Token)
                AutoAuftrag = Lauf
                Await Lauf
                DiagnoseEintrag("X/Y-Nullfahrt: NP gesendet.")
            End If
        Catch Fehler As OperationCanceledException When Abbruch.IsCancellationRequested
            DiagnoseEintrag("X/Y-Nullfahrt abgebrochen.")
        Catch Fehler As Exception
            DiagnoseEintrag("X/Y-Nullfahrt: " & Fehler.Message)
        Finally
            AutoAuftrag = Nothing : AutoAbbruch = Nothing
            Abbruch.Dispose()
            VerbBeschaeftigt = False : JustageAktiv = False
            If Not IsDisposed Then VerbAnzeige()
        End Try
    End Sub
    Private Async Sub BereichStart(Sender As Object, E As EventArgs)
        If Verbindung.WerkzeugOben OrElse VerbBeschaeftigt OrElse HandBeschaeftigt OrElse HandLauf IsNot Nothing OrElse HandStopp IsNot Nothing OrElse Not If(Verbindung.Kennung?.FahrtMitGw, False) Then Return
        Dim Abbruch As New CancellationTokenSource()
        AutoAbbruch = Abbruch : VerbBeschaeftigt = True : JustageAktiv = True : BereichAktiv = True
        VerbAnzeige()
        Try
            Dim Ger = Verbindung.Kennung
            EinstWerte.MessbereichZuruecksetzen()
            BereichMeldung("X/Y-Messgrenzen zurückgesetzt. Nullfahrt und Bereichsmessung laufen.")
            Dim Lauf = Verbindung.BereichMessenAsync(Ger, EinstWerte.FahrtLesen(), Abbruch.Token)
            AutoAuftrag = Lauf
            Dim Wege = Await Lauf
            Abbruch.Token.ThrowIfCancellationRequested()
            If Wege.Fehler IsNot Nothing Then
                BereichMeldung(Wege.Fehler)
            ElseIf Verbindung.Kennung Is Ger Then
                Dim Flaeche = EinstWerte.MessbereichSpeichern(Wege.X, Wege.Y)
                EinstWerte.MessstandAnzeigen("Messung abgeschlossen. Verfahrbereich gespeichert.")
                DiagnoseEintrag($"Verfahrbereich gespeichert · X {Wege.X} Schritte · Y {Wege.Y} Schritte. {Flaeche}")
            End If
        Catch Fehler As OperationCanceledException When Abbruch.IsCancellationRequested
            BereichMeldung("Verfahrbereich: Messung abgebrochen.")
        Catch Fehler As Exception
            BereichMeldung("Verfahrbereich: " & Fehler.Message)
        Finally
            AutoAuftrag = Nothing : AutoAbbruch = Nothing
            Abbruch.Dispose()
            VerbBeschaeftigt = False : JustageAktiv = False : BereichAktiv = False
            If Not IsDisposed Then VerbAnzeige()
        End Try
    End Sub
    Private Sub BereichMeldung(Text As String)
        If IsDisposed OrElse Disposing Then Return
        EinstWerte.MessstandAnzeigen(Text)
        DiagnoseEintrag(Text)
    End Sub
End Class
