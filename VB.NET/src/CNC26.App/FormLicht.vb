Partial Public Class Form1
    Private ReadOnly BtnLicht As New SchaltTaste("Licht") With {.Text = "Licht", .Enabled = False}
    Private LichtBeschaeftigt As Boolean
    Private Sub LichtEinrichten()
        AddHandler BtnLicht.Click, AddressOf LichtKlick
        AddHandler Verbindung.LichtNeu, AddressOf LichtStatusNeu
    End Sub
    Private Async Sub LichtKlick(Sender As Object, Ereignis As EventArgs)
        If LichtBeschaeftigt OrElse VerbBeschaeftigt OrElse HandLauf IsNot Nothing OrElse HandStopp IsNot Nothing OrElse Not Verbindung.IstVerbunden Then Return
        LichtBeschaeftigt = True : LichtAnzeige()
        Try
            Dim Vorher = If(Verbindung.LichtAn, Await Verbindung.LichtAsync())
            Dim Wert As Boolean? = Nothing
            If Vorher.HasValue Then Wert = Await Verbindung.LichtAsync(Not Vorher.Value)
            If Not Wert.HasValue AndAlso Not IsDisposed Then DiagnoseEintrag("Licht: Zustand nicht bestätigt.")
        Catch Fehler As Exception
            If Not IsDisposed Then DiagnoseEintrag("Licht: " & Fehler.Message)
        Finally
            LichtBeschaeftigt = False
            If Not IsDisposed Then LichtAnzeige()
        End Try
    End Sub
    Private Sub LichtStatusNeu()
        If IsDisposed OrElse Disposing OrElse Not IsHandleCreated Then Return
        If InvokeRequired Then
            Try
                BeginInvoke(New Action(AddressOf LichtStatusNeu))
            Catch Fehler As InvalidOperationException
                ' Fenster während der Rückmeldung geschlossen.
            End Try
            Return
        End If
        LichtAnzeige()
    End Sub
    Private Sub LichtAnzeige()
        BtnLicht.Enabled = Verbindung.IstVerbunden AndAlso Not VerbBeschaeftigt AndAlso Not LichtBeschaeftigt
        BtnLicht.An = If(Verbindung.IstVerbunden, Verbindung.LichtAn, Nothing)
    End Sub
End Class
