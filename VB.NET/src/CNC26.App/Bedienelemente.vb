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
' Runder Aggregatknopf: Name, Lampe und Zustand; alle Maße folgen der Knopfgröße.
Friend NotInheritable Class RundKnopf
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
        Dim D = Math.Min(Width, Height) - 9, Sinkt = Enabled AndAlso Unten
        If D < 8 Then Return
        Dim Kreis As New Rectangle((Width - D) \ 2, (Height - D) \ 2 - 2 + If(Sinkt, 4, 0), D, D)
        Using Pfad As New GraphicsPath()
            Pfad.AddEllipse(Kreis)
            Relief.Woelben(G, Pfad, If(Not Enabled, Color.FromArgb(214, 214, 214), If(Drueber, Color.FromArgb(205, 232, 250), Color.FromArgb(214, 218, 224))), Sinkt, 4)
        End Using
        Dim Schrift = If(Enabled, Color.Black, Color.Gray)
        Dim Oben As New Rectangle(Kreis.X, Kreis.Y + CInt(D * 0.16), D, CInt(D * 0.38))
        Dim Groesse = Font.Size, Passend = Font
        Do While Groesse > 5 AndAlso TextRenderer.MeasureText(G, Titel, Passend).Width > D * 0.82        ' Lange Namen bleiben innerhalb des Kreises.
            If Passend IsNot Font Then Passend.Dispose()
            Groesse -= 0.5F : Passend = New Font(Font.FontFamily, Groesse)
        Loop
        TextRenderer.DrawText(G, Titel, Passend, Oben, Schrift, TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
        If Passend IsNot Font Then Passend.Dispose()
        Dim L = CInt(D * 0.17)
        Dim Lampe As New Rectangle(Kreis.X + (D - L) \ 2, Kreis.Y + CInt(D * 0.55), L, L)
        Dim Leuchtet = Zustand.GetValueOrDefault()
        If Leuchtet Then
            Using Schein As New SolidBrush(Color.FromArgb(90, 60, 230, 60))
                G.FillEllipse(Schein, Rectangle.Inflate(Lampe, L \ 4, L \ 4))
            End Using
        End If
        Using Farbe As New LinearGradientBrush(Rectangle.Inflate(Lampe, 1, 1), If(Leuchtet, Color.FromArgb(190, 255, 170), Color.FromArgb(150, 150, 150)), If(Leuchtet, Color.FromArgb(0, 165, 30), Color.FromArgb(205, 205, 205)), LinearGradientMode.ForwardDiagonal), Ring As New Pen(Color.FromArgb(90, 90, 90))
            G.FillEllipse(Farbe, Lampe)
            G.DrawEllipse(Ring, Lampe)
        End Using
        Dim Wort = If(Zustand.HasValue, If(Zustand.Value, "EIN", "AUS"), If(Enabled, "?", "–"))
        TextRenderer.DrawText(G, Wort, Font, New Rectangle(Kreis.X, Lampe.Bottom, D, Kreis.Bottom - Lampe.Bottom - 2), Schrift, TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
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
        Focus() : Zieht = True : ZurMaus(E.X)
    End Sub
    Protected Overrides Sub OnMouseMove(E As MouseEventArgs)
        MyBase.OnMouseMove(E)
        If Zieht Then ZurMaus(E.X)
    End Sub
    Protected Overrides Sub OnMouseUp(E As MouseEventArgs)
        MyBase.OnMouseUp(E)
        Zieht = False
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
        Dim Schiene As New Rectangle(R, Height \ 5, Math.Max(1, Width - 2 * R - 1), Math.Max(4, Height \ 5))
        Dim X = Schiene.X + CInt((Stand - Unten) / Math.Max(1, Oben - Unten) * Schiene.Width)
        Using Leer As New SolidBrush(Color.White), Voll As New SolidBrush(Color.FromArgb(0, 150, 214)), Rand As New Pen(Color.DimGray), Spitze As New SolidBrush(If(Focused, Color.DodgerBlue, Color.Black))
            G.FillRectangle(Leer, Schiene)
            G.FillRectangle(Voll, Schiene.X, Schiene.Y, X - Schiene.X, Schiene.Height)
            G.DrawRectangle(Rand, Schiene)
            G.FillPolygon(Spitze, {New Point(X, Schiene.Bottom), New Point(X - R, Height - 1), New Point(X + R, Height - 1)})
        End Using
    End Sub
End Class
