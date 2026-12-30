Partial Public Class Form1
    Private ReadOnly Verbindung As MaschinenVerb
    Private ReadOnly MenuVerb As New ToolStripMenuItem("Maschine auswählen …")
    Private ReadOnly MenuTrennen As New ToolStripMenuItem("Trennen") With {.Enabled = False}
    Private ReadOnly BtnSignal As New ToolStripButton("Signalton") With {.Enabled = False}
    Private ReadOnly StdVerb As New ToolStripStatusLabel("Maschine: getrennt")
    Private ReadOnly VerbTimer As New System.Windows.Forms.Timer With {.Interval = 1500}
    Private ReadOnly BtnSpindel As New SchaltTaste("Spindel") With {.Text = "Spindel ?", .Enabled = False}
    Private ReadOnly KnopfTipps As New ToolTip()
    Private ReadOnly EmpfangTimer As New System.Windows.Forms.Timer With {.Interval = 100}
    Private EmpfangLaeuft As Boolean
    Private VerbBeschaeftigt As Boolean
    Private Sub VerbEinrichten()
        If components Is Nothing Then components = New System.ComponentModel.Container()
        components.Add(Verbindung) : components.Add(VerbTimer) : components.Add(EmpfangTimer) : components.Add(KnopfTipps)
        AddHandler MenuVerb.Click, AddressOf VerbOeffnen
        AddHandler StdVerb.Click, AddressOf VerbStatusKlick
        AddHandler MenuTrennen.Click, AddressOf VerbTrennen
        AddHandler BtnSignal.Click, AddressOf SignalKlick
        AddHandler MenuAuto.Click, AddressOf AutoVorbereiten
        AddHandler Deactivate, Sub() AutoAbbrechen()
        AddHandler FormClosing, AddressOf AutoSchliessen
        HandEinrichten()
        TreiberEinrichten()
        PumpeEinrichten()
        LichtEinrichten()
        AddHandler VerbTimer.Tick, AddressOf VerbPruefen
        AddHandler EmpfangTimer.Tick, AddressOf EmpfangPruefen
        AddHandler BtnSpindel.Click, AddressOf SpindelKlick
        AddHandler Verbindung.SpindelNeu, AddressOf SpindelStatusNeu
    End Sub
    Private Async Sub VerbStart(Sender As Object, Ereignis As EventArgs)
        VerbBeschaeftigt = True : VerbAnzeige()
        Try
            Dim Zuordnung = VerbZuordnung.Laden()
            Dim Tempo = If(Zuordnung Is Nothing, EinstWerte.VerbBaud, Zuordnung.Baudrate)
            Dim Funde = Await Verbindung.SuchenMitAltAsync(IO.Ports.SerialPort.GetPortNames(), Tempo)
            If IsDisposed OrElse Disposing Then Return
            Dim Fund = If(Zuordnung Is Nothing, Nothing, Zuordnung.Finden(Funde))
            If Fund IsNot Nothing AndAlso Await Verbindung.AuswaehlenAsync(Fund) Then
                VerbZuordnung.Speichern(Fund)
            ElseIf Funde.Count > 0 Then
                Using Dialog As New FormVerbindung(Verbindung, Tempo, Funde)
                    Dialog.ShowDialog(Me)
                End Using
            End If
            If Verbindung.IstVerbunden Then
                EinstWerte.VerbMerken(Verbindung.Port, Verbindung.Baudrate)
                Await FahrtwerteAnB("beim Verbinden")
                Await SpindelAbfragen()
                Await TreiberAbfragen()
                Await Verbindung.PumpePruefenAsync()
                Await Verbindung.LichtAsync()
            End If
        Catch Fehler As Exception
            If Not IsDisposed Then DiagnoseEintrag("Maschinensuche: " & Fehler.Message)
        Finally
            Verbindung.FundeFreigeben()
            VerbBeschaeftigt = False
            If Not IsDisposed Then VerbAnzeige()
        End Try
    End Sub
    Friend SucheGewuenscht As Func(Of Boolean)                                                     ' Ersetzt das Hinweisfenster in der Prüfung.
    Private Sub OhneMaschineEinrichten()
        Dim Filter As New KlickFilter(AddressOf OhneMaschineKlick)
        Application.AddMessageFilter(Filter)
        AddHandler Disposed, Sub() Application.RemoveMessageFilter(Filter)
    End Sub
    ' Deaktivierte Elemente melden keinen Klick; die Mausmeldung kommt beim Träger darunter an.
    Private NotInheritable Class KlickFilter
        Implements IMessageFilter
        Private ReadOnly Klick As Action(Of Control, Point)
        Public Sub New(Ziel As Action(Of Control, Point))
            Klick = Ziel
        End Sub
        ' Positionen links oder oberhalb des Elements sind negativ (16 Bit mit Vorzeichen).
        Private Shared Function MitVorzeichen(Wert As Long) As Integer
            Dim Zahl = CInt(Wert And &HFFFF&)
            Return If(Zahl > &H7FFF, Zahl - &H10000, Zahl)
        End Function
        Public Function PreFilterMessage(ByRef M As Message) As Boolean Implements IMessageFilter.PreFilterMessage
            If M.Msg = &H202 Then                                                                  ' Linke Maustaste losgelassen.
                Dim Traeger = Control.FromHandle(M.HWnd), Lage = M.LParam.ToInt64()
                If Traeger IsNot Nothing Then Klick(Traeger, New Point(MitVorzeichen(Lage), MitVorzeichen(Lage >> 16)))
            End If
            Return False
        End Function
    End Class
    Private Sub OhneMaschineKlick(Traeger As Control, Ort As Point)
        If Verbindung.IstVerbunden OrElse VerbBeschaeftigt Then Return
        Dim Leiste = TryCast(Traeger, ToolStrip)
        If Leiste IsNot Nothing Then
            Dim Eintrag = Leiste.GetItemAt(Ort)
            If Not {DirectCast(MenuAuto, ToolStripItem), BtnSignal}.Contains(Eintrag) Then Return
            If TypeOf Leiste Is ToolStripDropDown Then DirectCast(Leiste, ToolStripDropDown).Close()
        ElseIf Not New Button() {BtnXYNull, BtnZNull, BtnWerkzeug, BtnBereich, BtnSpindel, BtnPumpe, BtnLicht, BtnTreiber, BtnXMinus, BtnXPlus, BtnYPlus, BtnYMinus, BtnZPlus, BtnZMinus}.Contains(TryCast(Traeger.GetChildAtPoint(Ort), Button)) Then
            Return
        End If
        BeginInvoke(New Action(AddressOf OhneMaschineMelden))                                      ' Fenster erst nach der Mausmeldung öffnen.
    End Sub
    Private Sub OhneMaschineMelden()
        If Verbindung.IstVerbunden OrElse VerbBeschaeftigt Then Return
        Dim Suchen As Boolean
        If SucheGewuenscht IsNot Nothing Then
            Suchen = SucheGewuenscht()
        Else
            Dim Ja As New TaskDialogButton("Maschine suchen"), Nein As New TaskDialogButton("Schließen")
            Dim Seite As New TaskDialogPage With {.Caption = "CNC26", .Heading = "Dafür muss die Maschine verbunden sein.", .Text = "Zeichnung, Geschwindigkeiten und Z-Werte kannst du auch ohne Maschine bearbeiten.", .Icon = TaskDialogIcon.Information, .DefaultButton = Nein, .AllowCancel = True}
            Seite.Buttons.Add(Ja) : Seite.Buttons.Add(Nein)
            Suchen = TaskDialog.ShowDialog(Me, Seite) Is Ja
        End If
        If Suchen Then VerbOeffnen(Me, EventArgs.Empty)
    End Sub
    Private Sub VerbStatusKlick(Sender As Object, Ereignis As EventArgs)
        If Not VerbBeschaeftigt AndAlso Not Verbindung.IstVerbunden Then VerbOeffnen(Sender, Ereignis)
    End Sub
    Private Async Sub VerbOeffnen(Sender As Object, Ereignis As EventArgs)
        VerbTimer.Stop() : VerbBeschaeftigt = True : VerbAnzeige()
        Try
            Await HandEnde(False)
            Using Dialog As New FormVerbindung(Verbindung, EinstWerte.VerbBaud)
                Dialog.ShowDialog(Me)
            End Using
            If Verbindung.IstVerbunden Then
                EinstWerte.VerbMerken(Verbindung.Port, Verbindung.Baudrate)
                Await FahrtwerteAnB("beim Verbinden")
                Await SpindelAbfragen()
                Await TreiberAbfragen()
                Await Verbindung.PumpePruefenAsync()
                Await Verbindung.LichtAsync()
            End If
        Finally
            Verbindung.FundeFreigeben()
            VerbBeschaeftigt = False
            If Not IsDisposed Then VerbAnzeige()
        End Try
    End Sub
    Private Async Function FahrtwerteAnB(Anlass As String, Optional Warten As Boolean = False) As Task
        If IsDisposed Then Return
        Dim Werte = EinstWerte.FahrtLesen()
        Verbindung.TempoVorgeben(Werte)
        If Not If(Verbindung.Kennung?.FahrtMitF, False) Then Return
        If Not Await Verbindung.FahrwerteSendenAsync(Werte, Warten) AndAlso Not IsDisposed Then
            DiagnoseEintrag($"Keine passende Bestätigung für G1/G2/G3 {Anlass}." & vbCrLf & Verbindung.FahrwerteHinweis)
        End If
    End Function
    Private Async Sub FahrtwerteNachLaden()
        Await FahrtwerteAnB("nach dem Laden", True)
    End Sub
    Private Async Sub VerbTrennen(Sender As Object, Ereignis As EventArgs)
        VerbTimer.Stop() : VerbBeschaeftigt = True : VerbAnzeige()
        Try
            Await HandEnde(False)
            Await Verbindung.TrennenAsync()
        Finally
            VerbBeschaeftigt = False
            If Not IsDisposed Then VerbAnzeige()
        End Try
    End Sub
    Private Async Sub VerbPruefen(Sender As Object, Ereignis As EventArgs)
        If VerbBeschaeftigt Then Return
        If Not Verbindung.IstVerbunden Then
            VerbTimer.Stop()
            Return
        End If
        Try
            If IO.Ports.SerialPort.GetPortNames().Contains(Verbindung.Port, StringComparer.OrdinalIgnoreCase) Then Return
            VerbTimer.Stop() : VerbBeschaeftigt = True : VerbAnzeige()
            Await Verbindung.TrennenAsync()
            DiagnoseEintrag("USB-Verbindung unterbrochen. Maschine über Maschine auswählen erneut suchen.")
        Catch Fehler As Exception
            DiagnoseEintrag("Schnittstellenprüfung: " & Fehler.Message)
        Finally
            VerbBeschaeftigt = False
            If Not IsDisposed Then VerbAnzeige()
        End Try
    End Sub

    Private Async Sub EmpfangPruefen(Sender As Object, Ereignis As EventArgs)
        If EmpfangLaeuft OrElse VerbBeschaeftigt OrElse Not Verbindung.IstVerbunden Then Return
        EmpfangLaeuft = True
        Dim ZVorher = Verbindung.ZBereit, WerkzeugVorher = Verbindung.WerkzeugOben
        Try
            Await Verbindung.MeldungenLesenAsync()
        Finally
            EmpfangLaeuft = False
            If Not IsDisposed Then
                SpindelAnzeige()
                If ZVorher AndAlso Not Verbindung.ZBereit Then ZAnzeige()
                If Not Verbindung.IstVerbunden OrElse (WerkzeugVorher AndAlso Not Verbindung.WerkzeugOben) Then VerbAnzeige()
            End If
        End Try
    End Sub
    Private Async Function SpindelAbfragen() As Threading.Tasks.Task
        Dim Wert = Await Verbindung.SpindelPruefenAsync()
        If IsDisposed Then Return
        If Not Wert.HasValue Then DiagnoseEintrag("Spindelzustand nicht bestätigt. Ein Klick fragt den Zustand erneut ab und schaltet bei gültiger Antwort um.")
    End Function
    Private Async Sub SpindelKlick(Sender As Object, Ereignis As EventArgs)
        If Verbindung.WerkzeugOben OrElse VerbBeschaeftigt OrElse HandLauf IsNot Nothing OrElse HandStopp IsNot Nothing OrElse Not Verbindung.IstVerbunden Then Return
        VerbTimer.Stop() : VerbBeschaeftigt = True : VerbAnzeige()
        Dim Vorher = Verbindung.SpindelAn
        Try
            If Not Vorher.HasValue Then Vorher = Await Verbindung.SpindelPruefenAsync()
            If IsDisposed OrElse Disposing Then Return
            Dim Wert As Boolean? = Nothing
            If Vorher.HasValue Then Wert = Await Verbindung.SpindelSetzenAsync(Not Vorher.Value)
            If IsDisposed Then Return
            If Not Wert.HasValue Then
                DiagnoseEintrag("Keine Bestätigung des Spindelzustands empfangen.")
            ElseIf Vorher.HasValue AndAlso Wert.Value = Vorher.Value Then
                DiagnoseEintrag("Die Steuerkarte bestätigt weiterhin Spindel " & If(Wert.Value, "EIN.", "AUS."))
            Else
                DiagnoseEintrag("Steuerkarte bestätigt: Spindel " & If(Wert.Value, "EIN.", "AUS."))
            End If
        Catch Fehler As Exception
            If Not IsDisposed Then DiagnoseEintrag("Spindel: " & Fehler.Message)
        Finally
            VerbBeschaeftigt = False
            If Not IsDisposed Then VerbAnzeige()
        End Try
    End Sub

    Private Sub SpindelStatusNeu()
        If IsDisposed OrElse Not IsHandleCreated Then Return
        If InvokeRequired Then
            Try
                BeginInvoke(New Action(AddressOf SpindelStatusNeu))                                   ' Empfang meldet den bestätigten Zustand an die Oberfläche.
            Catch Fehler As InvalidOperationException
                ' Fenster wurde während der letzten Empfangsmeldung geschlossen.
            End Try
            Return
        End If
        SpindelAnzeige()
    End Sub
    Private Sub TippSetzen(Ziel As Control, Hinweis As String)
        If KnopfTipps.GetToolTip(Ziel) <> Hinweis Then KnopfTipps.SetToolTip(Ziel, Hinweis)      ' Sonst verschwindet der Hinweis bei jedem Empfangstakt.
    End Sub
    ' Windows zeigt an gesperrten Tasten keinen Hinweis; die Fläche darunter übernimmt ihn.
    Private Sub TippGesperrt(Flaeche As Control, Tipps As ToolTip)
        Dim Ziel As Control = Nothing
        AddHandler Flaeche.MouseMove, Sub(Sender, E)
                                          Dim Unter = Flaeche.GetChildAtPoint(E.Location)
                                          If Unter IsNot Nothing AndAlso Unter.Enabled Then Unter = Nothing
                                          If Unter Is Ziel Then Return
                                          Ziel = Unter
                                          Tipps.Hide(Flaeche)
                                          If Ziel IsNot Nothing AndAlso Tipps.GetToolTip(Ziel) <> "" Then Tipps.Show(Tipps.GetToolTip(Ziel), Flaeche, E.X + 12, E.Y + 20, 10000)
                                      End Sub
        AddHandler Flaeche.MouseLeave, Sub()
                                           Ziel = Nothing : Tipps.Hide(Flaeche)
                                       End Sub
    End Sub
    Private Sub SpindelAnzeige()
        Dim Wert = Verbindung.SpindelAn
        BtnSpindel.Enabled = Verbindung.IstVerbunden AndAlso Not VerbBeschaeftigt AndAlso Not Verbindung.WerkzeugOben
        BtnSpindel.Text = If(Not Verbindung.IstVerbunden, "Spindel –", If(Not Wert.HasValue, "Spindel ?", If(Wert.Value, "Spindel EIN", "Spindel AUS")))
        BtnSpindel.An = If(Verbindung.IstVerbunden, Wert, Nothing)
        TippSetzen(BtnSpindel, If(Not Wert.HasValue, "Klick fragt K1 ab und schaltet nach gültiger Antwort um.", "Bestätigter Relaisausgang K1; klicken schaltet die Spindel " & If(Wert.Value, "aus.", "ein.")))
    End Sub
    Private Async Sub SignalKlick(Sender As Object, Ereignis As EventArgs)
        If VerbBeschaeftigt OrElse HandLauf IsNot Nothing OrElse HandStopp IsNot Nothing OrElse Not Verbindung.IstVerbunden Then Return
        If Not Await Verbindung.SignalSendenAsync() AndAlso Not IsDisposed Then
            DiagnoseEintrag("Signalton nicht gesendet. Schnittstelle belegt oder Maschine getrennt.")
            If Not Verbindung.IstVerbunden Then VerbAnzeige()
        End If
    End Sub
    Private Sub VerbAnzeige()
        EinstWerte.MessbereichBinden(Verbindung.Port, Verbindung.Kennung)
        If VerbBeschaeftigt Then VerbTimer.Stop()
        If Verbindung.IstVerbunden AndAlso Not VerbBeschaeftigt Then
            EmpfangTimer.Start()
        Else
            EmpfangTimer.Stop()
        End If
        SpindelAnzeige()
        TreiberAnzeige()
        PumpeAnzeige()
        LichtAnzeige()
        MenuVerb.Enabled = Not VerbBeschaeftigt
        MenuTrennen.Enabled = Not VerbBeschaeftigt AndAlso Verbindung.IstVerbunden
        MenuAuto.Enabled = MenuTrennen.Enabled AndAlso Not Verbindung.WerkzeugOben AndAlso If(Verbindung.Kennung?.FahrtMitF, False)
        If Not Verbindung.IstVerbunden Then AutoAbbrechen()
        AutoAnzeige()
        ZAnzeige()
        BtnSignal.Enabled = MenuTrennen.Enabled
        StdVerb.Text = If(VerbBeschaeftigt, "Maschine: bitte warten …", "Keine Maschine verbunden · hier suchen")
        StdVerb.BackColor = If(Not VerbBeschaeftigt AndAlso Not Verbindung.IstVerbunden, Color.Firebrick, SystemColors.Control)
        StdVerb.ForeColor = If(StdVerb.BackColor = Color.Firebrick, Color.White, SystemColors.ControlText)
        StdVerb.IsLink = Not VerbBeschaeftigt AndAlso Not Verbindung.IstVerbunden
        StdVerb.LinkColor = Color.White
        StdVerb.ToolTipText = "Automatisch nach CNC26-Geräten suchen."
        If Verbindung.IstVerbunden Then
            Dim Ger = Verbindung.Kennung
            StdVerb.Text = $"Maschine: {Verbindung.Port} · {Ger.Typ} {Ger.Model} · FW {Ger.Firmware}"
            StdVerb.ToolTipText = $"{Ger.Hersteller} · Firmware {Ger.Firmware} · {Verbindung.Baudrate} Baud"
            If Not VerbBeschaeftigt Then VerbTimer.Start()
        End If
    End Sub
End Class
