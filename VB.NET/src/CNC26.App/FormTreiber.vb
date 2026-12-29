Imports System.Threading.Tasks
' Die grüne Lampe bedeutet bestätigte Treiberfreigabe; der physische EN-Ausgang ist dann Low.
Partial Public Class Form1
    Private ReadOnly BtnTreiber As New RundKnopf("Enable" & vbCrLf & "Motoren") With {.Text = "EN ?", .Enabled = False}
    Private Sub TreiberEinrichten()
        AddHandler BtnTreiber.Click, AddressOf TreiberKlick
        AddHandler Verbindung.EnNeu, AddressOf TreiberStatusNeu
    End Sub
    Private Async Function TreiberAbfragen() As Task
        Await Verbindung.EnPruefenAsync()                                                          ' EN-Status steht an der Taste; Konturdiagnose bleibt sichtbar.
    End Function
    Private Async Sub TreiberKlick(Sender As Object, Ereignis As EventArgs)
        If VerbBeschaeftigt OrElse HandLauf IsNot Nothing OrElse HandStopp IsNot Nothing OrElse Not Verbindung.IstVerbunden Then Return
        VerbTimer.Stop() : VerbBeschaeftigt = True : VerbAnzeige()
        Try
            Dim Vorher = Verbindung.EnAn
            Dim Wert As Boolean?
            If Vorher.HasValue Then
                Wert = Await Verbindung.EnSetzenAsync(Not Vorher.Value)
            Else
                Wert = Await Verbindung.EnPruefenAsync()
            End If
            If IsDisposed Then Return
            DiagnoseEintrag(If(Wert.HasValue, "Steuerkarte meldet: Treiber " & If(Wert.GetValueOrDefault(), "EIN (EN Low).", "AUS (EN High)."), "Treiberzustand nicht bestätigt."))
        Catch Fehler As Exception
            If Not IsDisposed Then DiagnoseEintrag("Treiber: " & Fehler.Message)
        Finally
            VerbBeschaeftigt = False
            If Not IsDisposed Then VerbAnzeige()
        End Try
    End Sub
    Private Sub TreiberStatusNeu()
        If IsDisposed OrElse Disposing OrElse Not IsHandleCreated Then Return
        If InvokeRequired Then
            Try
                BeginInvoke(New Action(AddressOf TreiberStatusNeu))
            Catch Fehler As InvalidOperationException
                ' Fenster während der Rückmeldung geschlossen.
            End Try
            Return
        End If
        TreiberAnzeige()
    End Sub
    Private Sub TreiberAnzeige()
        Dim Wert = Verbindung.EnAn
        BtnTreiber.Enabled = Verbindung.IstVerbunden AndAlso Not VerbBeschaeftigt
        BtnTreiber.Text = If(Not Verbindung.IstVerbunden, "EN –", If(Not Wert.HasValue, "EN ?", If(Wert.Value, "EN EIN", "EN AUS")))
        BtnTreiber.An = If(Verbindung.IstVerbunden, Wert, Nothing)
        TippSetzen(BtnTreiber, If(Not Wert.HasValue, "Treiberfreigabe unbekannt; klicken fragt ab.", "Bestätigte Treiberfreigabe; klicken schaltet " & If(Wert.Value, "aus und stoppt eine laufende Fahrt.", "ein. BASCOM schaltet nach drei Sekunden ohne Fahrt wieder ab.")))
    End Sub
End Class
