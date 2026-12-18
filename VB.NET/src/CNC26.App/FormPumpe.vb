Partial Public Class Form1
    Private ReadOnly BtnPumpe As New Button With {.Text = "Pumpe", .Size = New Size(112, 25), .FlatStyle = FlatStyle.Flat, .UseVisualStyleBackColor = False, .Enabled = False}
    Private ReadOnly PumpeTaste As New ToolStripControlHost(BtnPumpe) With {.Alignment = ToolStripItemAlignment.Right, .AutoSize = False, .Size = New Size(116, 27)}
    Private PumpeBeschaeftigt As Boolean
    Private Sub PumpeEinrichten()
        AddHandler BtnPumpe.Click, AddressOf PumpeKlick
        AddHandler Verbindung.PumpeNeu, AddressOf PumpeStatusNeu
        Const Hinweis As String = "Pumpe manuell ein- oder ausschalten. Rot bedeutet Pumpe AUS. Beim Frässtart schaltet VB die Pumpe automatisch ein."
        Dim Tipp As New ToolTip(components)
        Tipp.SetToolTip(BtnPumpe, Hinweis)
        PumpeTaste.ToolTipText = Hinweis
    End Sub
    Private Async Sub PumpeKlick(Sender As Object, Ereignis As EventArgs)
        If PumpeBeschaeftigt OrElse Not Verbindung.IstVerbunden Then Return
        PumpeBeschaeftigt = True : PumpeAnzeige()
        Try
            Dim Wert = Await Verbindung.PumpeUmschaltenAsync()
            If Not Wert.HasValue Then DiagnoseEintrag("Pumpe: Zustand nicht bestätigt.")
        Catch Fehler As Exception
            DiagnoseEintrag("Pumpe: " & Fehler.Message)
        Finally
            PumpeBeschaeftigt = False
            If Not IsDisposed Then PumpeAnzeige()
        End Try
    End Sub
    Private Sub PumpeStatusNeu()
        If IsDisposed OrElse Disposing OrElse Not IsHandleCreated Then Return
        If InvokeRequired Then
            Try
                BeginInvoke(New Action(AddressOf PumpeStatusNeu))
            Catch Fehler As InvalidOperationException
                ' Fenster während der Rückmeldung geschlossen.
            End Try
            Return
        End If
        PumpeAnzeige()
    End Sub
    Private Sub PumpeAnzeige()
        Dim Wert = Verbindung.PumpeAn, Verbunden = Verbindung.IstVerbunden
        BtnPumpe.Enabled = Verbunden AndAlso Not PumpeBeschaeftigt
        BtnPumpe.Text = If(Not Verbunden, "Pumpe", If(Not Wert.HasValue, "Pumpe ?", If(Wert.Value, "Pumpe EIN", "Pumpe AUS")))
        BtnPumpe.BackColor = If(Verbunden AndAlso Wert.HasValue AndAlso Not Wert.Value, Color.Firebrick, SystemColors.Control)
        BtnPumpe.ForeColor = If(BtnPumpe.BackColor = Color.Firebrick, Color.White, SystemColors.ControlText)
    End Sub
End Class
