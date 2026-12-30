Imports System.ComponentModel
Imports System.Drawing.Drawing2D
' Plastische Tasten wie früher: Licht von oben, Schatten unten, beim Drücken eingesunken.
Friend Module Relief
    Public Function Mischen(Farbe As Color, Ziel As Color, Anteil As Double) As Color
        Return Color.FromArgb(CInt(Farbe.R + (CInt(Ziel.R) - CInt(Farbe.R)) * Anteil), CInt(Farbe.G + (CInt(Ziel.G) - CInt(Farbe.G)) * Anteil), CInt(Farbe.B + (CInt(Ziel.B) - CInt(Farbe.B)) * Anteil))
    End Function
    Public Function Eckig(R As Rectangle, Radius As Integer) As GraphicsPath
        Dim Pfad As New GraphicsPath(), D = Math.Max(2, 2 * Radius)
        Pfad.AddArc(R.X, R.Y, D, D, 180, 90)
        Pfad.AddArc(R.Right - D, R.Y, D, D, 270, 90)
        Pfad.AddArc(R.Right - D, R.Bottom - D, D, D, 0, 90)
        Pfad.AddArc(R.X, R.Bottom - D, D, D, 90, 90)
        Pfad.CloseFigure()
        Return Pfad
    End Function
    Public Sub Woelben(G As Graphics, Pfad As GraphicsPath, Farbe As Color, Gedrueckt As Boolean, Tiefe As Integer)
        If Not Gedrueckt Then
            Using Schatten = CType(Pfad.Clone(), GraphicsPath), Versatz As New Matrix(), Dunkel As New SolidBrush(Color.FromArgb(80, 0, 0, 0))
                Versatz.Translate(0, Tiefe) : Schatten.Transform(Versatz)
                G.FillPath(Dunkel, Schatten)
            End Using
        End If
        Dim R = Rectangle.Ceiling(Pfad.GetBounds())
        R.Inflate(1, 1)
        Dim Hell = Mischen(Farbe, Color.White, 0.55), Tief = Mischen(Farbe, Color.Black, 0.22)
        Using Flaeche As New LinearGradientBrush(R, If(Gedrueckt, Tief, Hell), If(Gedrueckt, Farbe, Tief), LinearGradientMode.Vertical)
            G.FillPath(Flaeche, Pfad)
        End Using
        Dim Licht = Color.FromArgb(170, 174, 182), Kern = Color.FromArgb(70, 70, 70)
        Using Kante As New LinearGradientBrush(R, If(Gedrueckt, Kern, Licht), If(Gedrueckt, Licht, Kern), LinearGradientMode.Vertical), Stift As New Pen(Kante, 2.5F)
            G.DrawPath(Stift, Pfad)
        End Using
    End Sub
End Module
' Eckige Taste mit gezeichnetem Symbol; ohne Tastaturfokus, damit Enter oder Leertaste nichts bewegen.
Friend NotInheritable Class Taste
    Inherits Button
    Private Unten As Boolean, Ein As Boolean, Grund As Color = Color.FromArgb(214, 218, 224)
    Private ReadOnly Art As String
    Public Sub New(Symbol As String)
        Art = Symbol : AccessibleName = Symbol
        Dock = DockStyle.Fill
        Margin = New Padding(3)
        UseMnemonic = False
        SetStyle(ControlStyles.Selectable, False)
    End Sub
    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property Farbe As Color
        Get
            Return Grund
        End Get
        Set(Wert As Color)
            If Grund = Wert Then Return
            Grund = Wert : Invalidate()
        End Set
    End Property
    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property Eingerastet As Boolean                                                         ' Pause bleibt sichtbar gedrückt.
        Get
            Return Ein
        End Get
        Set(Wert As Boolean)
            If Ein = Wert Then Return
            Ein = Wert : Invalidate()
        End Set
    End Property
    Protected Overrides Sub OnMouseDown(E As MouseEventArgs)
        If E.Button = MouseButtons.Left Then Unten = True : Invalidate()
        MyBase.OnMouseDown(E)
    End Sub
    Protected Overrides Sub OnMouseUp(E As MouseEventArgs)
        Unten = False : Invalidate()
        MyBase.OnMouseUp(E)
    End Sub
    Protected Overrides Sub OnMouseCaptureChanged(E As EventArgs)
        Unten = False : Invalidate()
        MyBase.OnMouseCaptureChanged(E)
    End Sub
    Protected Overrides Sub OnPaint(E As PaintEventArgs)
        Dim G = E.Graphics
        G.Clear(If(Parent Is Nothing, SystemColors.Control, Parent.BackColor))
        G.SmoothingMode = SmoothingMode.AntiAlias
        Dim Tief = Math.Max(2, Math.Min(Width, Height) \ 14), Sinkt = Enabled AndAlso (Unten OrElse Ein)
        Dim Basis = If(Not Enabled, Color.FromArgb(214, 214, 214), If(Ein, Color.Gold, Grund))
        Dim Rund = Art = "Abbruch"
        Dim R As New Rectangle(2, 2, Width - 5, Height - 5 - Tief)
        If Rund Then
            Dim D = Math.Min(R.Width, R.Height)
            R = New Rectangle((Width - D) \ 2, 2, D, D)
        End If
        If R.Width < 8 OrElse R.Height < 8 Then Return
        If Sinkt Then R.Offset(0, Tief)
        Using Pfad = If(Rund, New GraphicsPath(), Relief.Eckig(R, Math.Min(R.Width, R.Height) \ 5))
            If Rund Then Pfad.AddEllipse(R)
            Relief.Woelben(G, Pfad, Basis, Sinkt, Tief)
        End Using
        Dim Zeichen = If(Not Enabled, Color.FromArgb(135, 135, 135), If(Basis.GetBrightness() < 0.5F, Color.White, If(Art = "Start", Color.FromArgb(0, 140, 40), Color.FromArgb(30, 40, 60))))
        Dim S = Math.Min(R.Width, R.Height) * 0.5F, X = R.X + R.Width / 2.0F, Y = R.Y + R.Height / 2.0F, H = S / 2
        Using Voll As New SolidBrush(Zeichen), Schrift As New Font(Font.FontFamily, Math.Max(6.0F, S * 0.42F), FontStyle.Bold, GraphicsUnit.Pixel), Mitte As New StringFormat With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Center}
            Select Case Art
                Case "Start" : G.FillPolygon(Voll, {New PointF(X - H * 0.7F, Y - H), New PointF(X + H, Y), New PointF(X - H * 0.7F, Y + H)})
                Case "Pause" : G.FillRectangle(Voll, X - H * 0.75F, Y - H * 0.9F, H * 0.55F, H * 1.8F) : G.FillRectangle(Voll, X + H * 0.2F, Y - H * 0.9F, H * 0.55F, H * 1.8F)
                Case "Links" : G.FillPolygon(Voll, {New PointF(X - H, Y), New PointF(X + H * 0.7F, Y - H), New PointF(X + H * 0.7F, Y + H)})
                Case "Rechts" : G.FillPolygon(Voll, {New PointF(X + H, Y), New PointF(X - H * 0.7F, Y - H), New PointF(X - H * 0.7F, Y + H)})
                Case "Auf" : G.FillPolygon(Voll, {New PointF(X, Y - H), New PointF(X - H, Y + H * 0.7F), New PointF(X + H, Y + H * 0.7F)})
                Case "Ab" : G.FillPolygon(Voll, {New PointF(X, Y + H), New PointF(X - H, Y - H * 0.7F), New PointF(X + H, Y - H * 0.7F)})
                Case "Z auf", "Z ab"
                    Using Gross As New Font(Font.FontFamily, Math.Max(7.0F, S * 0.85F), FontStyle.Bold, GraphicsUnit.Pixel)
                        G.DrawString("Z", Gross, Voll, X - H * 0.8F, Y, Mitte)
                    End Using
                    Dim Spitze = If(Art = "Z auf", -H * 0.8F, H * 0.8F)
                    G.FillPolygon(Voll, {New PointF(X + H * 0.7F, Y + Spitze), New PointF(X + H * 0.05F, Y - Spitze * 0.7F), New PointF(X + H * 1.35F, Y - Spitze * 0.7F)})
                Case "Abbruch" : G.DrawString("↩" & vbCrLf & "Abbruch", Schrift, Voll, X, Y, Mitte)
            End Select
        End Using
    End Sub
End Class
' Beschriftete Taste; BackColor bestimmt die Farbe, etwa beim Blinken von Z-Null.
Friend NotInheritable Class TextTaste
    Inherits Button
    Private Unten As Boolean, Drueber As Boolean
    Public Overrides Function GetPreferredSize(Vorschlag As Size) As Size
        Dim Mass = TextRenderer.MeasureText(Text, Font)
        Return New Size(Mass.Width + Font.Height, CInt(Mass.Height * 1.9))
    End Function
    Protected Overrides Sub OnMouseDown(E As MouseEventArgs)
        If E.Button = MouseButtons.Left Then Unten = True : Invalidate()
        MyBase.OnMouseDown(E)
    End Sub
    Protected Overrides Sub OnMouseUp(E As MouseEventArgs)
        Unten = False : Invalidate()
        MyBase.OnMouseUp(E)
    End Sub
    Protected Overrides Sub OnMouseCaptureChanged(E As EventArgs)
        Unten = False : Invalidate()
        MyBase.OnMouseCaptureChanged(E)
    End Sub
    Protected Overrides Sub OnMouseEnter(E As EventArgs)
        Drueber = True : Invalidate() : MyBase.OnMouseEnter(E)
    End Sub
    Protected Overrides Sub OnMouseLeave(E As EventArgs)
        Drueber = False : Invalidate() : MyBase.OnMouseLeave(E)
    End Sub
    Protected Overrides Sub OnPaint(E As PaintEventArgs)
        Dim G = E.Graphics
        G.Clear(If(Parent Is Nothing, SystemColors.Control, Parent.BackColor))
        G.SmoothingMode = SmoothingMode.AntiAlias
        Dim Sinkt = Enabled AndAlso Unten, Farbig = BackColor.ToArgb() <> SystemColors.Control.ToArgb()
        Dim Basis = If(Farbig, BackColor, If(Not Enabled, Color.FromArgb(214, 214, 214), If(Drueber, Color.FromArgb(205, 232, 250), Color.FromArgb(214, 218, 224))))
        If Farbig AndAlso Not Enabled Then Basis = Relief.Mischen(Basis, Color.FromArgb(214, 214, 214), 0.45)
        Dim R As New Rectangle(2, 1, Width - 5, Height - 7)
        If R.Width < 8 OrElse R.Height < 8 Then Return
        If Sinkt Then R.Offset(0, 3)
        Using Pfad = Relief.Eckig(R, R.Height \ 4)
            Relief.Woelben(G, Pfad, Basis, Sinkt, 3)
            If Focused AndAlso ShowFocusCues Then
                Using Ring As New Pen(Color.DodgerBlue, 2)
                    G.DrawPath(Ring, Pfad)
                End Using
            End If
        End Using
        Dim Schrift = If(Basis.GetBrightness() < 0.55F, Color.White, If(Enabled, Color.Black, Color.FromArgb(120, 120, 120)))
        TextRenderer.DrawText(G, Text, Font, R, Schrift, TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPrefix)
    End Sub
End Class
' Plastische Symbolleiste; eingeschaltete Ansichten bleiben sichtbar gedrückt.
Friend NotInheritable Class ReliefRenderer
    Inherits ToolStripProfessionalRenderer
    Protected Overrides Sub OnRenderButtonBackground(E As ToolStripItemRenderEventArgs)
        Dim Knopf = TryCast(E.Item, ToolStripButton)
        If Knopf Is Nothing Then MyBase.OnRenderButtonBackground(E) : Return
        Dim G = E.Graphics, Sinkt = Knopf.Pressed OrElse Knopf.Checked
        Dim R As New Rectangle(1, 1, Knopf.Width - 3, Knopf.Height - 5)
        If R.Width < 8 OrElse R.Height < 8 Then Return
        If Sinkt Then R.Offset(0, 2)
        Dim Basis = If(Not Knopf.Enabled, Color.FromArgb(214, 214, 214), If(Knopf.Checked, Color.FromArgb(170, 214, 245), If(Knopf.Selected, Color.FromArgb(205, 232, 250), Color.FromArgb(214, 218, 224))))
        Dim Glatt = G.SmoothingMode
        G.SmoothingMode = SmoothingMode.AntiAlias
        Using Pfad = Relief.Eckig(R, R.Height \ 5)
            Relief.Woelben(G, Pfad, Basis, Sinkt, 2)
        End Using
        G.SmoothingMode = Glatt
    End Sub
End Class
' Zahlenfelder erhalten plastische Pfeiltasten; die Funktion bleibt die von Windows.
Friend Module PfeilRelief
    Public Sub Plastisch(Zahl As NumericUpDown)
        Dim Pfeile = Zahl.Controls(0), Unten As Integer                                            ' 1 = oberer, 2 = unterer Pfeil gedrückt.
        AddHandler Pfeile.MouseDown, Sub(Sender, E)
                                         Unten = If(E.Y < Pfeile.Height \ 2, 1, 2) : Pfeile.Invalidate()
                                     End Sub
        AddHandler Pfeile.MouseUp, Sub()
                                       Unten = 0 : Pfeile.Invalidate()
                                   End Sub
        AddHandler Pfeile.Paint, Sub(Sender, E)
                                     Dim G = E.Graphics, W = Pfeile.Width, H = Pfeile.Height \ 2
                                     G.Clear(SystemColors.Window)
                                     G.SmoothingMode = SmoothingMode.AntiAlias
                                     For Nr = 1 To 2
                                         Dim R As New Rectangle(1, (Nr - 1) * H + 1, W - 3, H - 2)
                                         If R.Width < 4 OrElse R.Height < 4 Then Return
                                         Using Pfad = Relief.Eckig(R, 3)
                                             Relief.Woelben(G, Pfad, Color.FromArgb(214, 218, 224), Unten = Nr, 1)
                                         End Using
                                         Dim X = R.X + R.Width / 2.0F, Y = R.Y + R.Height / 2.0F, S = Math.Min(R.Width, R.Height * 2) * 0.22F
                                         Dim Spitze = If(Nr = 1, -S * 0.7F, S * 0.7F)
                                         Using Farbe As New SolidBrush(If(Zahl.Enabled, Color.FromArgb(30, 40, 60), Color.Gray))
                                             G.FillPolygon(Farbe, {New PointF(X, Y + Spitze), New PointF(X - S, Y - Spitze), New PointF(X + S, Y - Spitze)})
                                         End Using
                                     Next
                                 End Sub
    End Sub
End Module
' Schalttaste für Licht, Pumpe, Spindel und Treiber: Schaltzeichen, Name und grüne Lampe; eingeschaltet bleibt sie gedrückt.
Friend NotInheritable Class SchaltTaste
    Inherits Button
    Private Zustand As Boolean?
    Private Drueber As Boolean, Unten As Boolean
    Private ReadOnly Titel As String
    Public Sub New(Name As String)
        Titel = Name
        Margin = New Padding(3)
        FlatStyle = FlatStyle.Flat
        UseVisualStyleBackColor = False
    End Sub
    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property An As Boolean?                                                                 ' Nothing = unbekannt oder getrennt.
        Get
            Return Zustand
        End Get
        Set(Wert As Boolean?)
            If Nullable.Equals(Zustand, Wert) Then Return
            Zustand = Wert
            Invalidate()
        End Set
    End Property
    Protected Overrides Sub OnMouseDown(E As MouseEventArgs)
        If E.Button = MouseButtons.Left Then Unten = True : Invalidate()
        MyBase.OnMouseDown(E)
    End Sub
    Protected Overrides Sub OnMouseUp(E As MouseEventArgs)
        Unten = False : Invalidate()
        MyBase.OnMouseUp(E)
    End Sub
    Protected Overrides Sub OnMouseCaptureChanged(E As EventArgs)
        Unten = False : Invalidate()
        MyBase.OnMouseCaptureChanged(E)
    End Sub
    Protected Overrides Sub OnMouseEnter(E As EventArgs)
        Drueber = True : Invalidate() : MyBase.OnMouseEnter(E)
    End Sub
    Protected Overrides Sub OnMouseLeave(E As EventArgs)
        Drueber = False : Invalidate() : MyBase.OnMouseLeave(E)
    End Sub
    Protected Overrides Sub OnPaint(E As PaintEventArgs)
        Dim G = E.Graphics
        G.Clear(If(Parent Is Nothing, SystemColors.Control, Parent.BackColor))
        G.SmoothingMode = SmoothingMode.AntiAlias
        Dim Leuchtet = Zustand.GetValueOrDefault(), Sinkt = Enabled AndAlso (Unten OrElse Leuchtet)
        Dim R As New Rectangle(2, 1, Width - 5, Height - 7)
        If R.Width < 20 OrElse R.Height < 20 Then Return
        If Sinkt Then R.Offset(0, 3)
        Using Pfad = Relief.Eckig(R, Math.Min(R.Width, R.Height) \ 6)
            Relief.Woelben(G, Pfad, If(Not Enabled, Color.FromArgb(214, 214, 214), If(Drueber, Color.FromArgb(205, 232, 250), Color.FromArgb(214, 218, 224))), Sinkt, 3)
        End Using
        Dim Farbe = If(Enabled, Color.FromArgb(30, 40, 60), Color.FromArgb(135, 135, 135))
        Dim S = Math.Min(R.Width, R.Height) * 0.46F
        Zeichnen(G, Farbe, R.X + R.Width / 2.0F, R.Y + R.Height * 0.38F, S, Leuchtet AndAlso Enabled)
        Dim Wort = If(Enabled AndAlso Not Zustand.HasValue, Titel & " ?", Titel)
        TextRenderer.DrawText(G, Wort, Font, New Rectangle(R.X, R.Y + CInt(R.Height * 0.66), R.Width, CInt(R.Height * 0.32)), If(Enabled, Color.Black, Color.Gray), TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPrefix)
        Dim L = Math.Max(7, CInt(S * 0.3F))
        Dim Lampe As New Rectangle(R.Right - L - 6, R.Y + 6, L, L)
        If Leuchtet Then
            Using Schein As New SolidBrush(Color.FromArgb(90, 60, 230, 60))
                G.FillEllipse(Schein, Rectangle.Inflate(Lampe, L \ 3, L \ 3))
            End Using
        End If
        Using Fuellung As New LinearGradientBrush(Rectangle.Inflate(Lampe, 1, 1), If(Leuchtet, Color.FromArgb(190, 255, 170), Color.FromArgb(150, 150, 150)), If(Leuchtet, Color.FromArgb(0, 165, 30), Color.FromArgb(205, 205, 205)), LinearGradientMode.ForwardDiagonal), Ring As New Pen(Color.FromArgb(90, 90, 90))
            G.FillEllipse(Fuellung, Lampe)
            G.DrawEllipse(Ring, Lampe)
        End Using
    End Sub
    ' Schaltzeichen um die Mitte X/Y in der Größe S.
    Private Sub Zeichnen(G As Graphics, Farbe As Color, X As Single, Y As Single, S As Single, Leuchtet As Boolean)
        Dim H = S / 2
        Using Stift As New Pen(Farbe, Math.Max(1.5F, S / 14)), Voll As New SolidBrush(Farbe)
            Select Case Titel
                Case "Licht"                                                                      ' Glühlampe mit Sockel.
                    Dim Glas As New RectangleF(X - H * 0.62F, Y - H, H * 1.24F, H * 1.24F)
                    If Leuchtet Then
                        Using Gelb As New SolidBrush(Color.FromArgb(255, 220, 40))
                            G.FillEllipse(Gelb, Glas)
                        End Using
                    End If
                    G.DrawEllipse(Stift, Glas)
                    G.DrawLines(Stift, {New PointF(X - H * 0.25F, Y - H * 0.15F), New PointF(X - H * 0.1F, Y - H * 0.55F), New PointF(X, Y - H * 0.3F), New PointF(X + H * 0.1F, Y - H * 0.55F), New PointF(X + H * 0.25F, Y - H * 0.15F)})
                    For I = 0 To 2
                        Dim Zeile = Y + H * (0.42F + I * 0.24F)
                        G.DrawLine(Stift, X - H * 0.3F, Zeile, X + H * 0.3F, Zeile)
                    Next
                Case "Pumpe"                                                                      ' Kreis mit Förderrichtung und Leitungen.
                    Dim K = H * 0.8F
                    G.DrawEllipse(Stift, X - K, Y - K, 2 * K, 2 * K)
                    G.FillPolygon(Voll, {New PointF(X - K * 0.5F, Y - K * 0.85F), New PointF(X + K, Y), New PointF(X - K * 0.5F, Y + K * 0.85F)})
                    G.DrawLine(Stift, X - H * 1.35F, Y, X - K, Y)
                    G.DrawLine(Stift, X + K, Y, X + H * 1.35F, Y)
                Case "Spindel"                                                                    ' Motor mit Welle und Fräserspitze.
                    Dim K = H * 0.66F, Mitte = Y - H * 0.3F
                    G.DrawEllipse(Stift, X - K, Mitte - K, 2 * K, 2 * K)
                    Using Gross As New Font(Font.FontFamily, Math.Max(7.0F, K * 1.1F), FontStyle.Bold, GraphicsUnit.Pixel), Zentriert As New StringFormat With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Center}
                        G.DrawString("M", Gross, Voll, X, Mitte, Zentriert)
                    End Using
                    G.DrawLine(Stift, X, Mitte + K, X, Y + H * 0.7F)
                    G.FillPolygon(Voll, {New PointF(X - H * 0.24F, Y + H * 0.65F), New PointF(X + H * 0.24F, Y + H * 0.65F), New PointF(X, Y + H * 1.12F)})
                Case Else                                                                         ' Treiber: Verstärkerdreieck mit Freigabe von oben.
                    G.DrawPolygon(Stift, {New PointF(X - H * 0.7F, Y - H * 0.75F), New PointF(X + H * 0.75F, Y + H * 0.1F), New PointF(X - H * 0.7F, Y + H * 0.95F)})
                    G.DrawLine(Stift, X - H * 1.35F, Y + H * 0.1F, X - H * 0.7F, Y + H * 0.1F)
                    G.DrawLine(Stift, X + H * 0.75F, Y + H * 0.1F, X + H * 1.35F, Y + H * 0.1F)
                    G.DrawLine(Stift, X, Y - H * 1.05F, X, Y - H * 0.34F)
                    G.FillEllipse(Voll, X - H * 0.11F, Y - H * 1.16F, H * 0.22F, H * 0.22F)
            End Select
        End Using
    End Sub
End Class
' Schieber, dessen Griff und Schiene mit der Höhe mitwachsen.
Friend NotInheritable Class Regler
    Inherits Control
    Public Event ValueChanged As EventHandler
    Private Unten As Integer, Oben As Integer = 100, Stand As Integer
    Private Zieht As Boolean
    Public Sub New(Kleinst As Integer, Groesst As Integer)
        Unten = Kleinst : Oben = Groesst : Stand = Kleinst
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw Or ControlStyles.Selectable, True)
        TabStop = True
        Height = 28
    End Sub
    <Browsable(False), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
    Public Property Value As Integer
        Get
            Return Stand
        End Get
        Set(Wert As Integer)
            Wert = Math.Clamp(Wert, Unten, Oben)
            If Wert = Stand Then Return
            Stand = Wert
            Invalidate()
            RaiseEvent ValueChanged(Me, EventArgs.Empty)
        End Set
    End Property
    Private ReadOnly Property Griff As Integer
        Get
            Return Math.Max(7, Height \ 3)
        End Get
    End Property
    Private Sub ZurMaus(X As Integer)
        Dim Weg = Width - 2 * Griff - 1
        If Weg > 0 Then Value = Unten + CInt(Math.Round((X - Griff) / Weg * (Oben - Unten)))
    End Sub
    Protected Overrides Sub OnMouseDown(E As MouseEventArgs)
        MyBase.OnMouseDown(E)
        If E.Button <> MouseButtons.Left Then Return
        Focus() : Zieht = True : ZurMaus(E.X) : Invalidate()
    End Sub
    Protected Overrides Sub OnMouseMove(E As MouseEventArgs)
        MyBase.OnMouseMove(E)
        If Zieht Then ZurMaus(E.X)
    End Sub
    Protected Overrides Sub OnMouseUp(E As MouseEventArgs)
        MyBase.OnMouseUp(E)
        Zieht = False : Invalidate()
    End Sub
    Protected Overrides Function IsInputKey(Taste As Keys) As Boolean
        Return Taste = Keys.Left OrElse Taste = Keys.Right OrElse MyBase.IsInputKey(Taste)
    End Function
    Protected Overrides Sub OnKeyDown(E As KeyEventArgs)
        MyBase.OnKeyDown(E)
        If E.Modifiers <> Keys.None Then Return                                                    ' Strg+Pfeile bleiben der Handfahrt.
        If E.KeyCode = Keys.Left Then Value -= 1
        If E.KeyCode = Keys.Right Then Value += 1
    End Sub
    Protected Overrides Sub OnGotFocus(E As EventArgs)
        Invalidate() : MyBase.OnGotFocus(E)
    End Sub
    Protected Overrides Sub OnLostFocus(E As EventArgs)
        Zieht = False : Invalidate() : MyBase.OnLostFocus(E)
    End Sub
    Protected Overrides Sub OnPaint(E As PaintEventArgs)
        Dim G = E.Graphics, R = Griff
        G.Clear(BackColor)
        G.SmoothingMode = SmoothingMode.AntiAlias
        Dim Hoch = Math.Max(6, Height \ 4)
        Dim Schiene As New Rectangle(R, (Height - Hoch) \ 2, Math.Max(1, Width - 2 * R - 1), Hoch)
        Dim X = Schiene.X + CInt((Stand - Unten) / Math.Max(1, Oben - Unten) * Schiene.Width)
        Dim Nut = Rectangle.Inflate(Schiene, Hoch \ 2, 0)
        Using Pfad = Relief.Eckig(Nut, Hoch \ 2), Tief As New LinearGradientBrush(Rectangle.Inflate(Nut, 0, 1), Color.FromArgb(150, 150, 150), Color.FromArgb(245, 245, 245), LinearGradientMode.Vertical), Rand As New Pen(Color.FromArgb(110, 110, 110))
            G.FillPath(Tief, Pfad)
            If Enabled Then
                Dim Zustand = G.Save()
                G.SetClip(Pfad)
                Using Orange As New LinearGradientBrush(Rectangle.Inflate(Nut, 0, 1), Color.FromArgb(255, 190, 90), Color.FromArgb(215, 105, 0), LinearGradientMode.Vertical)
                    G.FillRectangle(Orange, Nut.X, Nut.Y, X - Nut.X, Nut.Height)
                End Using
                G.Restore(Zustand)
            End If
            G.DrawPath(Rand, Pfad)
        End Using
        Dim Knauf As New Rectangle(X - R + 1, 1, 2 * R - 2, Height - 5)
        Using Pfad = Relief.Eckig(Knauf, Math.Max(2, R \ 2))
            Relief.Woelben(G, Pfad, If(Enabled, Color.FromArgb(214, 218, 224), Color.FromArgb(214, 214, 214)), Zieht, 2)
            If Focused Then
                Using Ring As New Pen(Color.DodgerBlue, 1.5F)
                    G.DrawPath(Ring, Pfad)
                End Using
            End If
        End Using
        Using Dunkel As New Pen(Color.FromArgb(110, 115, 125)), Licht As New Pen(Color.White)
            Dim Abstand = Math.Max(3, Knauf.Width \ 5)
            For I = -1 To 1
                Dim L = X + I * Abstand
                G.DrawLine(Dunkel, L, Knauf.Y + Knauf.Height \ 4, L, Knauf.Bottom - Knauf.Height \ 4)
                G.DrawLine(Licht, L + 1, Knauf.Y + Knauf.Height \ 4, L + 1, Knauf.Bottom - Knauf.Height \ 4)
            Next
        End Using
    End Sub
End Class
