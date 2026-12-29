Partial Public Class Form1
    Private ReadOnly BtnPumpe As New Button With {.Text = "Pumpe", .Size = New Size(112, 25), .FlatStyle = FlatStyle.Flat, .UseVisualStyleBackColor = False, .Enabled = False}
    Private ReadOnly PumpeTaste As New ToolStripControlHost(BtnPumpe) With {.Alignment = ToolStripItemAlignment.Right, .AutoSize = False, .Size = New Size(116, 27)}
    Private PumpeBeschaeftigt As Boolean
    Private ReadOnly MenuDosis As New ToolStripDropDownButton With {.Alignment = ToolStripItemAlignment.Right, .DisplayStyle = ToolStripItemDisplayStyle.Text}
    Private ReadOnly RegImpuls As New TrackBar With {.Minimum = 1, .Maximum = 100, .TickFrequency = 10, .Width = 300}
    Private ReadOnly RegPause As New TrackBar With {.Minimum = 10, .Maximum = 50, .TickFrequency = 5, .Width = 300}   ' Schritte von 0,1 s.
    Private ReadOnly LblImpuls As New Label With {.AutoSize = True}
    Private ReadOnly LblPause As New Label With {.AutoSize = True}
    Private ReadOnly DosisUhr As New Timer With {.Interval = 500}                                  ' Erst nach dem Verstellen senden.
    Private Const REG_PUMPE As String = "Software\Bork\CNC26\Pumpe"
    Private Sub DosisEinrichten()
        Using Schluessel = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(REG_PUMPE)
            RegImpuls.Value = Math.Clamp(DosisWert(Schluessel, "ImpulsMs", 20), 1, 100)
            RegPause.Value = Math.Clamp(DosisWert(Schluessel, "PauseMs", 3000) \ 100, 10, 50)
        End Using
        Dim Inhalt As New FlowLayoutPanel With {.FlowDirection = FlowDirection.TopDown, .AutoSize = True, .WrapContents = False, .Padding = New Padding(6)}
        Inhalt.Controls.AddRange({LblImpuls, RegImpuls, LblPause, RegPause})
        MenuDosis.DropDownItems.Add(New ToolStripControlHost(Inhalt))
        DosisAnzeige()
        AddHandler RegImpuls.ValueChanged, AddressOf DosisNeu
        AddHandler RegPause.ValueChanged, AddressOf DosisNeu
        AddHandler DosisUhr.Tick, AddressOf DosisSenden
        AddHandler Disposed, Sub() DosisUhr.Dispose()
    End Sub
    Private Shared Function DosisWert(Schluessel As Microsoft.Win32.RegistryKey, Name As String, Vorgabe As Integer) As Integer
        Dim Wert = Schluessel?.GetValue(Name)
        Return If(TypeOf Wert Is Integer, CInt(Wert), Vorgabe)
    End Function
    Private Sub DosisAnzeige()
        Verbindung.PumpeImpuls = RegImpuls.Value : Verbindung.PumpePause = RegPause.Value * 100
        LblImpuls.Text = $"Impuls: {RegImpuls.Value} ms"
        LblPause.Text = $"Pause: {RegPause.Value / 10:0.0} s"
        MenuDosis.Text = $"Dosis {RegImpuls.Value} ms / {RegPause.Value / 10:0.0} s"
    End Sub
    Private Sub DosisNeu(Sender As Object, Ereignis As EventArgs)
        DosisAnzeige()
        DosisUhr.Stop() : DosisUhr.Start()
    End Sub
    Private Async Sub DosisSenden(Sender As Object, Ereignis As EventArgs)
        If PumpeBeschaeftigt Then Return                                                           ' Der nächste Takt der Uhr versucht es wieder.
        DosisUhr.Stop()
        Try
            Using Schluessel = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(REG_PUMPE)
                Schluessel.SetValue("ImpulsMs", Verbindung.PumpeImpuls)
                Schluessel.SetValue("PauseMs", Verbindung.PumpePause)
            End Using
            If Verbindung.IstVerbunden AndAlso Verbindung.PumpeAn.GetValueOrDefault() Then Await Verbindung.PumpeUmschaltenAsync(True)
        Catch Fehler As Exception
            DiagnoseEintrag("Pumpe: " & Fehler.Message)
        End Try
    End Sub
    Private Sub PumpeEinrichten()
        AddHandler BtnPumpe.Click, AddressOf PumpeKlick
        AddHandler Verbindung.PumpeNeu, AddressOf PumpeStatusNeu
        Const Hinweis As String = "Pumpe manuell ein- oder ausschalten. Rot bedeutet Pumpe AUS. Beim Frässtart schaltet VB die Pumpe automatisch ein."
        Dim Tipp As New ToolTip(components)
        Tipp.SetToolTip(BtnPumpe, Hinweis)
        PumpeTaste.ToolTipText = Hinweis
        DosisEinrichten()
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
