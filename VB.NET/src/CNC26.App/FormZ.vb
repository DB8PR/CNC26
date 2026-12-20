Imports CNC26.Core
Imports System.Threading
' Z 0 wird an der Werkstückoberfläche gesetzt; +Z hebt ab, -Z taucht ein.
Partial Public Class Form1
    Private ReadOnly BtnZNull As New Button With {.Text = "Z-Null setzen", .AutoSize = True, .Enabled = False, .UseVisualStyleBackColor = False, .FlatStyle = FlatStyle.Flat, .BackColor = Color.RoyalBlue, .ForeColor = Color.White}
    Private ReadOnly TxtZNull As New Label With {.Text = "Z-Null noch nicht gesetzt", .AutoSize = True, .Margin = New Padding(8, 6, 2, 0)}
    ' XY-Nullfahrt und Bereichsermittlung werden von der Steuerkarte ausgeführt.
    Private ReadOnly BtnXYNull As New Button With {.Text = "XY-Nullpunkt", .AutoSize = True, .Enabled = False}
    Private ReadOnly BtnBereich As New Button With {.Text = "Verfahrbereich ermitteln", .AutoSize = True, .Enabled = False}
    Private ReadOnly BtnJustageStopp As New Button With {.Text = "Stopp", .AutoSize = True, .Enabled = False}
    Private ReadOnly BtnBereichStopp As New Button With {.Text = "Stopp", .AutoSize = True, .Enabled = False}
    Private ReadOnly BtnWerkzeug As New Button With {.Text = "Werkzeugwechsel", .AutoSize = True, .Enabled = False, .UseVisualStyleBackColor = False, .FlatStyle = FlatStyle.Flat}
    Private WerkzeugTipps As ToolTip
    Private WerkzeugFaehrt As Boolean
    Private ReadOnly ZBlink As New System.Windows.Forms.Timer With {.Interval = 400}
    Private ZHoeheOffen As Boolean
    Private Sub ZEinrichten()
        components.Add(ZBlink)
        Dim Tipps As New ToolTip(components)
        WerkzeugTipps = Tipps
        Tipps.SetToolTip(BtnZNull, "Bei ausgeschalteter Spindel den Fräser auf die Werkstückoberfläche fahren. Der Klick setzt Z-Null und hebt Z auf Überfahrhöhe.")
        Tipps.SetToolTip(BtnXYNull, "Fährt X und Y an die Referenzschalter und setzt den Maschinen-Nullpunkt.")
        Tipps.SetToolTip(BtnBereich, "Verwirft die alten X/Y-Messgrenzen. Führt eine neue Nullfahrt aus, misst den Bereich und speichert ihn nach der Rückkehr.")
        Tipps.SetToolTip(BtnJustageStopp, "Bricht die laufende Nullfahrt, Grenzfahrt oder Werkzeugwechselfahrt ab.")
        Tipps.SetToolTip(BtnBereichStopp, "Bricht die laufende Bereichsmessung ab.")
        AddHandler ZBlink.Tick, Sub()
                                   If Verbindung.ZBereit Then
                                       ZAnzeige()
                                   Else
                                       BtnZNull.BackColor = If(BtnZNull.BackColor = Color.RoyalBlue, Color.Firebrick, Color.RoyalBlue)
                                   End If
                               End Sub
        EinstWerte.ZLeiste.WrapContents = True
        EinstWerte.ZLeiste.Controls.AddRange({BtnZNull, TxtZNull})
        EinstWerte.ZLeiste.SetFlowBreak(TxtZNull, True)
        EinstWerte.ZLeiste.Controls.AddRange({BtnXYNull, BtnJustageStopp, BtnWerkzeug})
        EinstWerte.BereichKnopfleiste.Controls.AddRange({BtnBereich, BtnBereichStopp})
        AddHandler BtnXYNull.Click, AddressOf ReferenzStart
        AddHandler BtnBereich.Click, AddressOf BereichStart
        AddHandler BtnJustageStopp.Click, AddressOf JustageStoppen
        AddHandler BtnBereichStopp.Click, AddressOf JustageStoppen
        AddHandler BtnWerkzeug.Click, AddressOf WerkzeugKlick
        AddHandler BtnZNull.Click, AddressOf ZNullKlick
        AddHandler EinstWerte.WerkzeugWegeNeu, AddressOf WerkzeugTippAkt
        AddHandler EinstWerte.ZNeu, AddressOf ZGeaendert
    End Sub
    Private Async Sub ZNullKlick(Sender As Object, E As EventArgs)
        If Verbindung.ZBereit Then                                                                
' Z-Null steht schon: erst fragen, ein Klick darf es nicht stumm ändern.
            Dim Erneut As New TaskDialogButton("Erneut kalibrieren")
            Dim Seite As New TaskDialogPage With {.Caption = "Z-Null", .Heading = "Null ist bereits gesetzt.", .Icon = TaskDialogIcon.Information, .AllowCancel = True,
                .Text = "Zum erneuten Kalibrieren muss der Fräser gerade die Materialoberfläche berühren (tangieren)."}
            Seite.Buttons.Add(TaskDialogButton.OK)
            Seite.Buttons.Add(Erneut)
            If TaskDialog.ShowDialog(Me, Seite) IsNot Erneut Then Return
        End If
        Await ZFahren(True)
    End Sub
    Private Sub JustageStoppen(Sender As Object, E As EventArgs)
        AutoAbbrechen()
        ZAnzeige()
    End Sub
    Private Sub ProjektZLaden(Werte As ZWerte)
        EinstWerte.ProjektZSetzen(Werte)
        Stand.ZWerte = EinstWerte.ZLesen()
        ZHoeheOffen = False
        ZAnzeige()
    End Sub
    Private Sub ZWarnungStart()
        If Verbindung.ZBereit Then Return
        BtnZNull.BackColor = Color.RoyalBlue
        ZBlink.Start()                                                                            ' Start ohne Z-Null: Aufmerksamkeit bis zum erfolgreichen Nullsetzen.
    End Sub
    Private Sub ZAnzeige()
        Dim WerkzeugOben = Verbindung.WerkzeugOben
        Dim Frei = Verbindung.IstVerbunden AndAlso Not VerbBeschaeftigt AndAlso Not HandBeschaeftigt AndAlso HandLauf Is Nothing
        BtnWerkzeug.Enabled = Frei AndAlso HandStopp Is Nothing AndAlso If(Verbindung.Kennung?.FahrtMitF, False)
        BtnWerkzeug.BackColor = If(WerkzeugOben OrElse WerkzeugFaehrt, Color.Firebrick, SystemColors.Control)
        BtnWerkzeug.ForeColor = If(BtnWerkzeug.BackColor = Color.Firebrick, Color.White, SystemColors.ControlText)
        WerkzeugTippAkt()
        BtnZNull.Enabled = Frei AndAlso Not WerkzeugOben
        BtnXYNull.Enabled = BtnZNull.Enabled AndAlso HandStopp Is Nothing AndAlso If(Verbindung.Kennung?.FahrtMitF, False)
        BtnBereich.Enabled = BtnXYNull.Enabled AndAlso If(Verbindung.Kennung?.FahrtMitGw, False)
        BtnJustageStopp.Enabled = (JustageAktiv OrElse WerkzeugFaehrt) AndAlso AutoAbbruch IsNot Nothing AndAlso Not AutoAbbruch.IsCancellationRequested
        BtnBereichStopp.Enabled = BereichAktiv AndAlso BtnJustageStopp.Enabled
        If Verbindung.ZBereit Then
            ZBlink.Stop()
            BtnZNull.BackColor = Color.ForestGreen
        ElseIf Not ZBlink.Enabled Then
            BtnZNull.BackColor = Color.RoyalBlue
        End If
        TxtZNull.Text = If(WerkzeugOben, "Werkzeug wechseln · Freiraum vor dem Absenken prüfen", If(Verbindung.ZBereit, "Z-Null gesetzt · Oberfläche = 0", "Z-Null noch nicht gesetzt"))
        TxtZNull.ForeColor = If(Verbindung.ZBereit, Color.DarkGreen, Color.Firebrick)
    End Sub
    Private Sub WerkzeugTippAkt()
        Dim Abfahrt = Verbindung.WerkzeugAbfahrt
        WerkzeugTipps.SetToolTip(BtnWerkzeug, If(Abfahrt.HasValue, $"Freiraum unter dem neuen Werkzeug prüfen. Z fährt {Abfahrt.GetValueOrDefault():0.###} mm abwärts. Danach Z-Null neu setzen.", $"Freiraum nach oben prüfen. Z hebt bei ausgeschalteter Spindel um {EinstWerte.WerkzeugWege().Hub:0.###} mm an."))
    End Sub
    Private Async Sub WerkzeugKlick(Sender As Object, E As EventArgs)
        If Not BtnWerkzeug.Enabled Then Return
        Dim Ger = Verbindung.Kennung, Wege = EinstWerte.WerkzeugWege(), Abfahrt = Verbindung.WerkzeugAbfahrt, Abbruch As New CancellationTokenSource()
        AutoAbbruch = Abbruch : VerbBeschaeftigt = True : WerkzeugFaehrt = True : ZHoeheOffen = False
        VerbAnzeige()
        Try
            Dim Faktor = EinstWerte.ZFaktor()
            Verbindung.TempoVorgeben(EinstWerte.FahrtLesen())
            Dim Lauf = Verbindung.WerkzeugFahrenAsync(Ger, Faktor, EinstWerte.ZVerfahrweg, Wege, Abfahrt.HasValue, Abbruch.Token)
            AutoAuftrag = Lauf
            Dim Fehlertext = Await Lauf
            If Fehlertext IsNot Nothing Then
                DiagnoseEintrag("Werkzeugwechsel: " & Fehlertext)
            ElseIf Abfahrt.HasValue Then
                DiagnoseEintrag($"Werkzeugwechsel: Z ist {Abfahrt.Value:0.###} mm abgesenkt. Werkstückoberfläche antasten und Z-Null neu setzen.")
                If Not IsDisposed Then ZWarnungStart()
            Else
                DiagnoseEintrag($"Werkzeugwechsel: Z ist {Wege.Hub:0.###} mm angehoben. Werkzeug wechseln und Taste erneut drücken.")
            End If
        Catch Fehler As OperationCanceledException When Abbruch.IsCancellationRequested
            DiagnoseEintrag("Werkzeugwechselfahrt abgebrochen.")
        Catch Fehler As Exception
            DiagnoseEintrag("Werkzeugwechsel: " & Fehler.Message)
        Finally
            AutoAuftrag = Nothing : AutoAbbruch = Nothing
            Abbruch.Dispose()
            VerbBeschaeftigt = False : WerkzeugFaehrt = False
            If Not IsDisposed Then VerbAnzeige()
        End Try
    End Sub
    Private Async Sub ZGeaendert(Werte As ZWerte, HoeheGeaendert As Boolean)
        Stand.ZWerte = Werte
        ProjektMerken()
        If Not HoeheGeaendert OrElse Not Verbindung.ZBereit Then Return
        ZHoeheOffen = True
        If Not VerbBeschaeftigt AndAlso Not HandBeschaeftigt AndAlso HandLauf Is Nothing Then Await ZFahren(False)
    End Sub
    Private Sub ZWegPruefen(Werte As ZWerte)
        If Not Werte.Gueltig() Then Throw New InvalidOperationException("Ungültige Z-Werte.")
        If EinstWerte.ZVerfahrweg > 0 AndAlso CDbl(Werte.Ueberfahrt - Werte.Eintauchen) > EinstWerte.ZVerfahrweg Then Throw New InvalidOperationException("Eintauchtiefe und Überfahrhöhe überschreiten zusammen den eingestellten Z-Verfahrbereich.")
    End Sub
    Private Async Function ZFahren(NullSetzen As Boolean) As Threading.Tasks.Task
        If Verbindung.WerkzeugOben OrElse VerbBeschaeftigt OrElse HandBeschaeftigt OrElse HandLauf IsNot Nothing OrElse HandStopp IsNot Nothing OrElse Not Verbindung.IstVerbunden Then Return
        Dim Abbruch As New CancellationTokenSource()
        AutoAbbruch = Abbruch : VerbBeschaeftigt = True
        VerbAnzeige()
        Try
            Dim Faktor = EinstWerte.ZFaktor()
            Verbindung.TempoVorgeben(EinstWerte.FahrtLesen())
            Do
                Dim Werte = EinstWerte.ZLesen()
                ZWegPruefen(Werte)
                ZHoeheOffen = False
                AutoAuftrag = Verbindung.ZAnfahrenAsync(Verbindung.Kennung, Faktor, Werte.Ueberfahrt, EinstWerte.FahrtLesen().G1, NullSetzen, Abbruch.Token)
                Await AutoAuftrag
                NullSetzen = False
            Loop While ZHoeheOffen AndAlso Not Abbruch.IsCancellationRequested
            DiagnoseEintrag("Z-Null gesetzt; Überfahrhöhe erreicht: +" & EinstWerte.ZLesen().Ueberfahrt.ToString("0.0") & " mm.")
        Catch Fehler As OperationCanceledException When Abbruch.IsCancellationRequested
            DiagnoseEintrag("Z-Fahrt abgebrochen.")
        Catch Fehler As Exception
            DiagnoseEintrag("Z-Fahrt: " & Fehler.Message)
        Finally
            ZHoeheOffen = False
            AutoAuftrag = Nothing : AutoAbbruch = Nothing
            Abbruch.Dispose()
            VerbBeschaeftigt = False
            If Not IsDisposed Then VerbAnzeige()
        End Try
    End Function
End Class
