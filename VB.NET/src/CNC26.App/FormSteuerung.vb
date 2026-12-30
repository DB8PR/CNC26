' Feld Steuerungen: Start, Pause, Abbruch und Handfahrt mit der Maus.
Partial Public Class Form1
    Private ReadOnly BtnLos As New Taste("Start") With {.Enabled = False}
    Private ReadOnly BtnHalt As New Taste("Pause") With {.Enabled = False}
    Private ReadOnly BtnAbbruch As New Taste("Abbruch") With {.Enabled = False, .Farbe = Color.FromArgb(200, 30, 30)}
    Private ReadOnly BtnXMinus As New Taste("Links") With {.Enabled = False}
    Private ReadOnly BtnXPlus As New Taste("Rechts") With {.Enabled = False}
    Private ReadOnly BtnYPlus As New Taste("Auf") With {.Enabled = False}
    Private ReadOnly BtnYMinus As New Taste("Ab") With {.Enabled = False}
    Private ReadOnly BtnZPlus As New Taste("Z auf") With {.Enabled = False}
    Private ReadOnly BtnZMinus As New Taste("Z ab") With {.Enabled = False}
    Private ReadOnly LblSchritt As New Label With {.Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleCenter, .Margin = New Padding(0)}
    Private ReadOnly SteuerFeld As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 6, .RowCount = 3, .Margin = New Padding(3, 0, 3, 3)}
    Private Function HandKnoepfe() As Button()
        Return {BtnXMinus, BtnXPlus, BtnYPlus, BtnYMinus, BtnZPlus, BtnZMinus}
    End Function
    Private Sub SteuerungEinrichten()
        For Spalte = 1 To 6
            SteuerFeld.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F / 6))
        Next
        For Zeile = 1 To 3
            SteuerFeld.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F / 3))
        Next
        SteuerFeld.Controls.Add(BtnLos, 0, 0)
        SteuerFeld.Controls.Add(BtnHalt, 1, 0)
        SteuerFeld.Controls.Add(BtnAbbruch, 0, 1)
        SteuerFeld.SetColumnSpan(BtnAbbruch, 2)
        SteuerFeld.SetRowSpan(BtnAbbruch, 2)
        SteuerFeld.Controls.Add(BtnYPlus, 3, 0)
        SteuerFeld.Controls.Add(BtnXMinus, 2, 1)
        SteuerFeld.Controls.Add(LblSchritt, 3, 1)
        SteuerFeld.Controls.Add(BtnXPlus, 4, 1)
        SteuerFeld.Controls.Add(BtnYMinus, 3, 2)
        SteuerFeld.Controls.Add(BtnZPlus, 5, 0)
        SteuerFeld.Controls.Add(BtnZMinus, 5, 2)
        HandKnopf(BtnXPlus, "X", 1, Keys.Right)
        HandKnopf(BtnXMinus, "X", -1, Keys.Left)
        HandKnopf(BtnYPlus, "Y", -1, Keys.Up)
        HandKnopf(BtnYMinus, "Y", 1, Keys.Down)
        HandKnopf(BtnZPlus, "Z", 1, Keys.PageUp)
        HandKnopf(BtnZMinus, "Z", -1, Keys.PageDown)
        AddHandler BtnLos.Click, Sub() Vorschau.StartTaste.PerformClick()
        AddHandler BtnHalt.Click, Sub() Vorschau.PauseTaste.PerformClick()
        AddHandler BtnAbbruch.Click, Sub()
                                         If JustageAktiv OrElse WerkzeugFaehrt Then
                                             JustageStoppen(BtnAbbruch, EventArgs.Empty)            ' Nullfahrt, Grenzfahrt oder Werkzeugwechsel.
                                         ElseIf Vorschau.StopTaste.Enabled Then
                                             Vorschau.StopTaste.PerformClick()
                                         Else
                                             AutoAbbrechen()                                        ' Z-Fahrt abbrechen.
                                         End If
                                     End Sub
        AddHandler Vorschau.StartTaste.BackColorChanged, Sub() SteuerAnzeige()
        AddHandler Vorschau.PauseTaste.CheckedChanged, Sub() SteuerAnzeige()
        KnopfTipps.SetToolTip(BtnAbbruch, "Abbrechen, Z anheben und zum Startpunkt zurückfahren. Erneuter Druck hält die Rückfahrt an.")
        For Each Ziel In {Vorschau.StartTaste, Vorschau.PauseTaste, Vorschau.StopTaste}
            AddHandler Ziel.EnabledChanged, Sub() SteuerAnzeige()
        Next
        AddHandler MenuEdit.CheckedChanged, Sub() SteuerAnzeige()
        TippGesperrt(SteuerFeld, KnopfTipps)
    End Sub
    ' Kurz drücken fährt einen Schritt, halten fährt dauernd; wie Strg+Pfeiltasten.
    Private Sub HandKnopf(Knopf As Button, Achse As String, Richtung As Integer, Kennung As Keys)
        AddHandler Knopf.MouseDown, Sub(Sender, E)
                                        If E.Button = MouseButtons.Left Then HandStart(Achse, Richtung, Kennung)
                                    End Sub
        Dim Los = Sub()
                      If HandLauf IsNot Nothing AndAlso HandLauf.Taste = Kennung Then HandLoslassen()
                  End Sub
        AddHandler Knopf.MouseUp, Sub() Los()
        AddHandler Knopf.MouseCaptureChanged, Sub() Los()
        KnopfTipps.SetToolTip(Knopf, $"Handfahrt {Achse}: kurz drücken für einen Schritt, halten für Dauerfahrt.")
    End Sub
    Private Sub SteuerAnzeige()
        If IsDisposed OrElse Disposing Then Return
        BtnLos.Enabled = Vorschau.StartTaste.Enabled
        BtnHalt.Enabled = Vorschau.PauseTaste.Enabled
        BtnAbbruch.Enabled = If(JustageAktiv OrElse WerkzeugFaehrt, AutoAbbruch IsNot Nothing AndAlso Not AutoAbbruch.IsCancellationRequested,
                                Vorschau.StopTaste.Enabled OrElse AutoAbbruch IsNot Nothing)
        BtnLos.Farbe = If(Vorschau.StartTaste.BackColor = Color.Firebrick, Color.FromArgb(200, 30, 30), Color.FromArgb(214, 218, 224))   ' Rot: Die Maschine fräst.
        BtnHalt.Eingerastet = Vorschau.PauseTaste.Checked
        TippSetzen(BtnLos, Vorschau.StartTaste.ToolTipText)
        TippSetzen(BtnHalt, Vorschau.PauseTaste.ToolTipText)
        Dim Frei = Verbindung.IstVerbunden AndAlso Not Verbindung.WerkzeugOben AndAlso Not VerbBeschaeftigt AndAlso Not MenuEdit.Checked
        For Each Knopf In HandKnoepfe()
            Knopf.Enabled = Frei
        Next
        Dim JeMm = EinstWerte.AchsWerte().X
        LblSchritt.Text = "Schritt" & vbCrLf & If(JeMm > 0, $"{EinstWerte.HandSchritte / JeMm:0.##} mm", EinstWerte.HandSchritte.ToString())
    End Sub
End Class
