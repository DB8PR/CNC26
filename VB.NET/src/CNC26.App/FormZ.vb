Imports CNC26.Core
Imports System.Threading
' Z 0 wird an der Werkstückoberfläche gesetzt; +Z hebt ab, -Z taucht ein.
Partial Public Class Form1
    Private ReadOnly BtnZNull As New TextTaste With {.Text = "Z-Null setzen", .AutoSize = True, .Enabled = False, .UseVisualStyleBackColor = False, .FlatStyle = FlatStyle.Flat, .BackColor = Color.RoyalBlue, .ForeColor = Color.White}
    Private ReadOnly TxtZNull As New Label With {.Text = "Z-Null noch nicht gesetzt", .AutoSize = True, .Margin = New Padding(8, 6, 2, 0)}
    ' XY-Nullfahrt und Bereichsermittlung werden von der Steuerkarte ausgeführt.
    Private ReadOnly BtnXYNull As New TextTaste With {.Text = "XY-Nullpunkt", .AutoSize = True, .Enabled = False}
    Private ReadOnly BtnBereich As New TextTaste With {.Text = "Verfahrbereich ermitteln", .AutoSize = True, .Enabled = False}
    Private ReadOnly BtnJustageStopp As New TextTaste With {.Text = "Stopp", .AutoSize = True, .Enabled = False}
    Private ReadOnly BtnBereichStopp As New TextTaste With {.Text = "Stopp", .AutoSize = True, .Enabled = False}
    Private ReadOnly BtnWerkzeug As New TextTaste With {.Text = "Werkzeugwechsel", .AutoSize = True, .Enabled = False, .UseVisualStyleBackColor = False, .FlatStyle = FlatStyle.Flat}
    Private WerkzeugTipps As ToolTip
    Private WerkzeugFaehrt As Boolean
    Private ReadOnly ZBlink As New System.Windows.Forms.Timer With {.Interval = 400}
    Private ZHoeheOffen As Boolean
    Private Sub ZEinrichten()
        components.Add(ZBlink)
        Dim Tipps As New ToolTip(components)
        WerkzeugTipps = Tipps
        Tipps.SetToolTip(BtnZNull, "Den Fräser auf die Werkstückoberfläche fahren. Nach Rückfrage wird hier Z-Null gesetzt und Z auf Überfahrhöhe gehoben.")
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
    Friend Frage As Func(Of String, String, Boolean?)                                            ' Ersetzbar für Prüfprogramme.
    ' Ja: True, Nein: False, Abbrechen oder Esc: Nothing. Vorausgewählt ist die Taste, die nichts bewegt.
    Private Function ZFrage(Titel As String, Hinweis As String, Optional MitAbbruch As Boolean = False) As Boolean?
        If Frage IsNot Nothing Then Return Frage(Titel, Hinweis)
        Dim Ja As New TaskDialogButton("Ja"), Nein As New TaskDialogButton("Nein"), Abbruch As New TaskDialogButton("Abbrechen")
        Dim Seite As New TaskDialogPage With {.Caption = "Z-Null", .Heading = Titel, .Text = Hinweis, .Icon = TaskDialogIcon.Warning, .AllowCancel = True}
        Seite.Buttons.Add(Ja)
        Seite.Buttons.Add(Nein)
        If MitAbbruch Then Seite.Buttons.Add(Abbruch)
        Seite.DefaultButton = If(MitAbbruch, Abbruch, Nein)
        Dim Wahl = TaskDialog.ShowDialog(Me, Seite)
        If Wahl Is Ja Then Return True
        If Wahl Is Nein Then Return False
        Return Nothing
    End Function
    Private Function ZBeruehrt() As Boolean
        Return ZFrage("Berührt der Fräser gerade so die Werkstückoberfläche?", "Ja: Hier ist Null, Z fährt auf Überfahrhöhe." & vbCrLf & "Nein: Nichts fährt. Erst den Fräser auf die Oberfläche absenken.").GetValueOrDefault()
    End Function
    Private Async Sub ZNullKlick(Sender As Object, E As EventArgs)
        If ZBeruehrt() Then Await ZFahren(True)
    End Sub
    ' Vor dem Fräsen ohne Z-Null: True, wenn Null danach bekannt ist.
    Private Async Function ZNullErfragen() As Threading.Tasks.Task(Of Boolean)
        Try
            Dim Ger = Verbindung.Kennung, Faktor = EinstWerte.ZFaktor(), Hoehe = EinstWerte.ZLesen().Ueberfahrt
            Dim Neu = ZFrage("Z-Null neu einrichten?", $"Nein: Der Fräser steht noch unverändert auf Überfahrhöhe ({Hoehe:0.0} mm). Der Fräslauf startet." & vbCrLf & "Ja: Es folgt die Frage nach der Werkstückoberfläche." & vbCrLf & "Abbrechen: Nichts passiert.", True)
            If Neu Is Nothing Then Return False
            If Not Neu.Value Then
                VerbBeschaeftigt = True : VerbAnzeige()
                Try
                    Await Verbindung.ZNullRechnenAsync(Ger, Faktor, Hoehe)
                    DiagnoseEintrag($"Z-Null aus Überfahrhöhe {Hoehe:0.0} mm übernommen.")
                Finally
                    VerbBeschaeftigt = False
                    If Not IsDisposed Then VerbAnzeige()
                End Try
            ElseIf ZBeruehrt() Then
                Await ZFahren(True)
            End If
        Catch Fehler As Exception
            DiagnoseEintrag("Z-Null: " & Fehler.Message)
        End Try
        Return Not IsDisposed AndAlso Verbindung.ZBereit
    End Function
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
        SteuerAnzeige()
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
