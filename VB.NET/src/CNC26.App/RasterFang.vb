Imports CNC26.Core
' Gemeinsamer Versatz erhält Form und Abstände der ausgewählten Konturen.
Partial Public Class ZeichenFeld
    Private Function RastVersatz(Ort As Punkt2, Frei As Boolean) As Punkt2
        Dim DX = Ort.X - ZiehStart.X, DY = Ort.Y - ZiehStart.Y
        If Frei OrElse (Math.Abs(DX) < 0.000001 AndAlso Math.Abs(DY) < 0.000001) Then Return New Punkt2(DX, DY)
        Dim Ecke = Auswahlecke()
        If Not Ecke.HasValue Then Return New Punkt2(DX, DY)
        Dim X = Ecke.Value.X, Y = Ecke.Value.Y
        Return New Punkt2(Math.Round((X + DX) / RasterMm, MidpointRounding.AwayFromZero) * RasterMm - X, Math.Round((Y + DY) / RasterMm, MidpointRounding.AwayFromZero) * RasterMm - Y)
    End Function
    Private Function Auswahlecke() As Punkt2?
        Dim Teile = Gruppen()
        Dim Linien = Markiert.Where(Function(N) N >= 0 AndAlso N < Teile.Count).SelectMany(Function(N) Teile(N)).Select(Function(I) Soll(I)).ToList()
        If Linien.Count = 0 Then Return Nothing
        Return New Punkt2(Linien.Min(Function(L) Math.Min(L.X1, L.X2)), Linien.Min(Function(L) Math.Min(L.Y1, L.Y2)))
    End Function
    Protected Overrides Sub OnKeyDown(E As KeyEventArgs)
        MyBase.OnKeyDown(E)
        RastTaste(E.Control)
    End Sub
    Protected Overrides Sub OnKeyUp(E As KeyEventArgs)
        MyBase.OnKeyUp(E)
        RastTaste(E.Control)
    End Sub
    Private Sub RastTaste(Frei As Boolean)
        If Not Ziehen OrElse Mass <= 0 Then Return
        Versatz = RastVersatz(Welt(PointToClient(MousePosition)), Frei)
        Invalidate()
    End Sub
End Class
Partial Public Class Form1
    Private ReadOnly StdRaster As New ToolStripStatusLabel("Rastung: 10 mm · F5") With {.ToolTipText = "F5: Rasterweite ändern. Konturen rasten beim Verschieben ein; Strg hält sie frei. Gruppenbezug: linke untere Ecke. Rasteranzeige und Rastung sind unabhängig."}
    Protected Overrides Function ProcessCmdKey(ByRef Nachricht As Message, Taste As Keys) As Boolean
        If Seiten(0).Visible AndAlso (ActiveControl Is Bild OrElse ActiveControl Is Vorschau) Then
            If Taste = (Keys.Control Or Keys.C) Then
                Bild.AuswahlKopieren() : Return True
            End If
            If Taste = (Keys.Control Or Keys.V) Then
                Bild.StrgVEingabe() : Return True
            End If
        End If
        If Taste = (Keys.Control Or Keys.Z) AndAlso Seiten(0).Visible Then
            Rueckgaengig() : Return True
        End If
        If Taste = Keys.F5 Then
            RasterDialog()
            Return True
        End If
        Return MyBase.ProcessCmdKey(Nachricht, Taste)
    End Function
    Private Sub RasterDialog()
        Using Dialog As New Form With {.Text = "Raster und Rastung", .StartPosition = FormStartPosition.CenterParent, .FormBorderStyle = FormBorderStyle.FixedDialog, .MinimizeBox = False, .MaximizeBox = False, .ClientSize = New Size(390, 155)}
            Dim Zahl As New NumericUpDown With {.Minimum = 0.1D, .Maximum = 1000D, .DecimalPlaces = 1, .Increment = 0.1D, .Value = CDec(EinstWerte.RasterWeite()), .Location = New Point(225, 18), .Width = 140}
            Dim Ok As New Button With {.Text = "OK", .DialogResult = DialogResult.OK, .Location = New Point(195, 112)}
            Dim Abbruch As New Button With {.Text = "Abbrechen", .DialogResult = DialogResult.Cancel, .Location = New Point(280, 112), .AutoSize = True}
            Dialog.Controls.AddRange({New Label With {.Text = "Raster- und Rastweite (mm):", .AutoSize = True, .Location = New Point(15, 21)}, Zahl, New Label With {.Text = "Strg beim Verschieben: vorübergehend ohne Rastung.", .AutoSize = True, .Location = New Point(15, 65)}, Ok, Abbruch})
            Dialog.AcceptButton = Ok : Dialog.CancelButton = Abbruch
            AddHandler Dialog.Shown, Sub()
                                         Dialog.BeginInvoke(New Action(Sub()
                                                                           Zahl.Focus()
                                                                           Zahl.Select(0, Zahl.Text.Length)
                                                                       End Sub))
                                     End Sub
            If Dialog.ShowDialog(Me) = DialogResult.OK Then EinstWerte.RasterWeiteSetzen(CDbl(Zahl.Value))
        End Using
    End Sub
End Class
