' Aufbau nach Dieters Entwurf: Zeichnung und Diagnose links, Aggregate und Werte rechts.
Partial Public Class Form1
    Private Shared ReadOnly FarbeKopf As Color = Color.FromArgb(0, 150, 214)
    Private Shared ReadOnly FarbeLeiste As Color = Color.FromArgb(190, 225, 245)
    Private ReadOnly Aufbau As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 4}
    Private ReadOnly RechtsRollen As New Panel With {.Dock = DockStyle.Fill, .AutoScroll = True, .Margin = New Padding(0)}
    Private ReadOnly Rechts As New TableLayoutPanel With {.Dock = DockStyle.Top, .AutoSize = True, .ColumnCount = 1}
    Private ReadOnly Aggregate As New FlowLayoutPanel With {.AutoSize = True, .WrapContents = False, .Anchor = AnchorStyles.Top}
    Private ReadOnly BearbeitenRollen As New Panel With {.Dock = DockStyle.Fill, .AutoScroll = True, .Margin = New Padding(0), .Visible = False}
    Private ReadOnly BtnZurueck As New TextTaste With {.Text = "Zurück zum Fräsen", .Dock = DockStyle.Top, .Margin = New Padding(3, 14, 3, 3)}
    Private ReadOnly Zwischen As New List(Of Label)
    Private SchriftMass As Single
    Private Function Zwischenzeile(Titel As String) As Label
        Dim Zeile As New Label With {.Text = Titel, .AutoSize = True, .Margin = New Padding(6, 8, 2, 2), .Font = New Font(Font, FontStyle.Bold)}
        Zwischen.Add(Zeile)
        Return Zeile
    End Function
    Private Sub BearbeitenBauen()
        Dim Feld As New TableLayoutPanel With {.Dock = DockStyle.Top, .AutoSize = True, .ColumnCount = 1}
        Feld.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        Dim Kopf = KopfZeile("Bearbeiten")
        Kopf.BackColor = Color.FromArgb(215, 105, 0) : Kopf.AutoSize = True : Kopf.Padding = New Padding(4, 3, 0, 3)      ' Andere Farbe: Betriebsart auf einen Blick.
        Feld.Controls.Add(Kopf)
        Feld.Controls.Add(New Label With {.Text = "Werkzeug wählen oder eine Kontur anklicken. Die Maschine wird hier nicht gefahren.", .AutoSize = True, .Margin = New Padding(6, 6, 6, 6)})
        Feld.Controls.Add(Vorschau.Werkzeuge)
        Feld.Controls.Add(BtnZurueck)
        BearbeitenRollen.Controls.Add(Feld)
        AddHandler BtnZurueck.Click, Sub() MenuSeiten(0).PerformClick()
        AddHandler Vorschau.AnsichtBearbeiten, Sub(Aktiv)
                                                   BearbeitenRollen.Visible = Aktiv
                                                   RechtsRollen.Visible = Not Aktiv
                                               End Sub
    End Sub
    Private Sub OberflaecheBauen(Zeichenfeld As Panel)
        Aufbau.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        Aufbau.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 430))
        Aufbau.RowStyles.Add(New RowStyle(SizeType.Absolute, 38))
        Aufbau.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        Aufbau.RowStyles.Add(New RowStyle(SizeType.Absolute, 26))
        Aufbau.RowStyles.Add(New RowStyle(SizeType.Absolute, 120))
        Aufbau.Controls.Add(Vorschau, 0, 0)
        Aufbau.SetColumnSpan(Vorschau, 2)
        Aufbau.Controls.Add(Zeichenfeld, 0, 1)
        Aufbau.Controls.Add(KopfZeile("Diagnose"), 0, 2)
        Aufbau.Controls.Add(Diagnose, 0, 3)
        Aggregate.Controls.AddRange({BtnPumpe, BtnSpindel, BtnLicht, BtnTreiber})
        Rechts.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        Rechts.Controls.Add(Kasten("Geschwindigkeiten", EinstWerte.FahrtLeiste))
        Rechts.Controls.Add(Kasten("Umgebung", Aggregate, DosisLeiste))
        Rechts.Controls.Add(Kasten("Einrichten", EinrichtenFeld()))
        RechtsRollen.Controls.Add(Rechts)
        For Each Taste In EinstWerte.ZLeiste.Controls.OfType(Of TextTaste)()
            Taste.Margin = New Padding(6, 8, 4, 2)
        Next
        BearbeitenBauen()
        Dim Spalte As New Panel With {.Dock = DockStyle.Fill, .Margin = New Padding(0)}
        Spalte.Controls.AddRange({RechtsRollen, BearbeitenRollen})
        Aufbau.Controls.Add(Spalte, 1, 1)
        Aufbau.Controls.Add(KopfZeile("Steuerungen"), 1, 2)
        Aufbau.Controls.Add(SteuerFeld, 1, 3)
        AddHandler ClientSizeChanged, Sub() Skalieren()
    End Sub
    ' XY links im ersten, Z rechts in zwei Dritteln der Breite.
    Private Function EinrichtenFeld() As Control
        Dim Feld As New TableLayoutPanel With {.Dock = DockStyle.Fill, .AutoSize = True, .ColumnCount = 2, .Margin = New Padding(0)}
        Feld.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 33))
        Feld.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 67))
        BtnXYNull.Margin = New Padding(6, 8, 4, 2)
        XYFeld.Controls.AddRange({Zwischenzeile("XY-Achsen"), BtnXYNull})
        TippGesperrt(XYFeld, WerkzeugTipps)
        Dim ZFeld As New FlowLayoutPanel With {.AutoSize = True, .FlowDirection = FlowDirection.TopDown, .WrapContents = False, .Margin = New Padding(0)}
        Dim ZKopf As New FlowLayoutPanel With {.AutoSize = True, .WrapContents = False, .Margin = New Padding(0)}
        TxtZNull.Margin = New Padding(6, 8, 2, 2)
        ZKopf.Controls.AddRange({Zwischenzeile("Z-Achse"), TxtZNull})
        ZFeld.Controls.AddRange({ZKopf, EinstWerte.ZLeiste})
        Feld.Controls.Add(XYFeld, 0, 0)
        Feld.Controls.Add(ZFeld, 1, 0)
        Return Feld
    End Function
    Private ReadOnly XYFeld As New FlowLayoutPanel With {.AutoSize = True, .FlowDirection = FlowDirection.TopDown, .WrapContents = False, .Margin = New Padding(0)}
    Private ReadOnly Koepfe As New List(Of Label)
    Private Function KopfZeile(Titel As String) As Label
        Dim Kopf As New Label With {.Text = Titel, .Dock = DockStyle.Fill, .Margin = New Padding(3, 3, 3, 0), .TextAlign = ContentAlignment.MiddleLeft, .BackColor = FarbeKopf, .ForeColor = Color.White, .UseMnemonic = False}
        Kopf.Font = New Font(Font, FontStyle.Bold)
        Koepfe.Add(Kopf)
        Return Kopf
    End Function
    Private Function Kasten(Titel As String, ParamArray Inhalt As Control()) As Control
        Dim Feld As New TableLayoutPanel With {.Dock = DockStyle.Fill, .AutoSize = True, .ColumnCount = 1, .Margin = New Padding(3, 6, 3, 0), .Padding = New Padding(1), .BackColor = FarbeKopf}
        Dim Innen As New TableLayoutPanel With {.Dock = DockStyle.Fill, .AutoSize = True, .ColumnCount = 1, .Margin = New Padding(0), .BackColor = SystemColors.Control}
        Innen.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        Innen.Controls.AddRange(Inhalt)
        Feld.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        Dim Kopf = KopfZeile(Titel)
        Kopf.AutoSize = True : Kopf.Margin = New Padding(0) : Kopf.Padding = New Padding(4, 3, 0, 3)
        Feld.Controls.Add(Kopf)
        Feld.Controls.Add(Innen)
        Return Feld
    End Function
    ' Die Zeichnung erhält die Breite des Arbeitsbereichs, der Rest gehört der Bedienung. Maße folgen Fenster und Windows-Skalierung.
    Private Sub Skalieren()
        If WindowState = FormWindowState.Minimized OrElse Aufbau.Parent Is Nothing Then Return
        Dim Dpi = DeviceDpi / 96.0
        Dim Fenster = Math.Clamp(Math.Min(ClientSize.Width / (1264 * Dpi), ClientSize.Height / (761 * Dpi)), 0.85, 1.8)
        Aufbau.RowStyles(0).Height = CInt(38 * Dpi)
        Aufbau.RowStyles(2).Height = CInt(26 * Dpi)
        Aufbau.RowStyles(3).Height = CInt(165 * Fenster * Dpi)
        Aufbau.PerformLayout()
        Dim Hoehen = Aufbau.GetRowHeights()
        If Hoehen.Length < 4 Then Return
        Dim Zeichnung = 66 + CInt(ArbeitsX * Math.Max(1, Hoehen(1) - 44) / ArbeitsY)                    ' Lineal, Arbeitsbereich und Rand.
        Dim Mindest = CInt(Math.Min(400 * Fenster * Dpi, ClientSize.Width * 0.48))
        Dim Breite = Math.Clamp(ClientSize.Width - Zeichnung, Mindest, Math.Max(Mindest, CInt(ClientSize.Width * 0.6)))
        Dim Mass = CSng(Math.Round(Math.Clamp(Math.Min(Breite / (430 * Dpi), (Hoehen(1) + Hoehen(2) + Hoehen(3)) / (690 * Dpi)), 0.85, 1.8), 2))
        SuspendLayout()
        Aufbau.ColumnStyles(1).Width = Breite
        If Mass <> SchriftMass Then
            SchriftMass = Mass
            Rechts.Font = New Font(Font.FontFamily, Font.Size * Mass)
            SteuerFeld.Font = New Font(Font.FontFamily, Font.Size * Mass * 1.4F)                     ' Größere Pfeile und Symbole.
            LblSchritt.Font = Rechts.Font
            For Each Kopf In Koepfe
                Kopf.Font = New Font(Font.FontFamily, Font.Size * Mass, FontStyle.Bold)
            Next
        End If
        Dim Einheit = Mass * Dpi
        Dim Knopf = Math.Min(CInt(92 * Einheit), (Breite - CInt(44 * Dpi)) \ 4)
        For Each Teil In Aggregate.Controls.OfType(Of SchaltTaste)()
            Teil.Size = New Size(Knopf, CInt(Knopf * 0.76))
        Next
        BearbeitenRollen.Font = Rechts.Font
        For Each Zeile In Zwischen
            Zeile.Font = New Font(Font.FontFamily, Font.Size * Mass, FontStyle.Bold)
        Next
        Dim Werkzeug As New Size((Breite - CInt(36 * Dpi)) \ 2, CInt(42 * Einheit))
        For Each Eintrag In Vorschau.Werkzeuge.Items.OfType(Of ToolStripButton)()
            Eintrag.Size = Werkzeug
        Next
        Vorschau.Werkzeuge.Font = Rechts.Font
        Vorschau.Werkzeuge.ImageScalingSize = New Size(CInt(22 * Einheit), CInt(22 * Einheit))
        BtnZurueck.Height = CInt(48 * Einheit)
        EinstWerte.LeistenMass(CSng(Einheit))
        DosisMass(CSng(Einheit))
        EinstWerte.ZLeiste.MaximumSize = New Size((Breite - CInt(36 * Dpi)) * 2 \ 3, 0)                          ' Feste Breite, sonst wird die Höhe zu groß berechnet.
        EinstWerte.ZLeiste.MinimumSize = EinstWerte.ZLeiste.MaximumSize
        ResumeLayout(True)
    End Sub
End Class
