Partial Public Class Form1
    Private ReadOnly BtnPumpe As New SchaltTaste("Pumpe") With {.Text = "Pumpe", .Enabled = False}
    Private PumpeBeschaeftigt As Boolean
    Private ReadOnly RegImpuls As New Regler(1, 100)
    Private ReadOnly RegPause As New Regler(10, 50)                                                ' Schritte von 0,1 s.
    Private ReadOnly LblImpuls As New Label With {.AutoSize = True, .Anchor = AnchorStyles.Left}
    Private ReadOnly LblPause As New Label With {.AutoSize = True, .Anchor = AnchorStyles.Left}
    Private ReadOnly DosisLeiste As TableLayoutPanel = EinstPanel.ReglerFeld()
    Private ReadOnly DosisUhr As New Timer With {.Interval = 500}                                  ' Erst nach dem Verstellen senden.
    Private Const REG_PUMPE As String = "Software\Bork\CNC26\Pumpe"
    Private Sub DosisEinrichten()
        Using Schluessel = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(REG_PUMPE)
            RegImpuls.Value = Math.Clamp(DosisWert(Schluessel, "ImpulsMs", 20), 1, 100)
            RegPause.Value = Math.Clamp(DosisWert(Schluessel, "PauseMs", 3000) \ 100, 10, 50)
        End Using
        EinstPanel.ReglerZeile(DosisLeiste, "Impulsbreite", RegImpuls, LblImpuls)
        EinstPanel.ReglerZeile(DosisLeiste, "Pause", RegPause, LblPause)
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
        LblImpuls.Text = $"{RegImpuls.Value} ms"
        LblPause.Text = $"{RegPause.Value / 10:0.0} s"
    End Sub
    Private Sub DosisMass(Mass As Single)
        RegImpuls.Size = New Size(CInt(170 * Mass), CInt(26 * Mass)) : RegPause.Size = RegImpuls.Size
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
        KnopfTipps.SetToolTip(BtnPumpe, "Pumpe manuell ein- oder ausschalten. Die grüne Lampe bedeutet Pumpe EIN. In der Automatik läuft sie nur beim Fräsen.")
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
        BtnPumpe.An = If(Verbunden, Wert, Nothing)
    End Sub
End Class
