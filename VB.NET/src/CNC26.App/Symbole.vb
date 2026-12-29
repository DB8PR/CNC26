Imports System.Drawing.Drawing2D
' Gezeichnete Symbole für die Symbolleiste; keine Bilddateien erforderlich.
Friend Module Symbole
    Public Function Zeichnen(Art As String, Farbe As Color) As Bitmap
        Dim Bild As New Bitmap(32, 32)
        Using G = Graphics.FromImage(Bild), Stift As New Pen(Farbe, 3), Fein As New Pen(Farbe, 2), Flaeche As New SolidBrush(Farbe)
            G.SmoothingMode = SmoothingMode.AntiAlias
            Select Case Art
                Case "Start" : G.FillPolygon(Flaeche, {New Point(8, 4), New Point(27, 16), New Point(8, 28)})
                Case "Pause" : G.FillRectangle(Flaeche, 7, 5, 6, 22) : G.FillRectangle(Flaeche, 19, 5, 6, 22)
                Case "Stopp" : G.FillRectangle(Flaeche, 6, 6, 20, 20)
                Case "Konturen"
                    G.DrawRectangle(Stift, 4, 9, 20, 18)
                    G.DrawEllipse(Fein, 17, 2, 13, 13)
                Case "Leerfahrten"
                    Using Strich As New Pen(Farbe, 3) With {.DashStyle = DashStyle.Dash}
                        G.DrawLine(Strich, 3, 29, 23, 9)
                    End Using
                    G.FillPolygon(Flaeche, {New Point(29, 3), New Point(26, 16), New Point(16, 6)})
                Case "Raster"
                    For I = 4 To 28 Step 8
                        G.DrawLine(Fein, I, 4, I, 28)
                        G.DrawLine(Fein, 4, I, 28, I)
                    Next
                Case "Gesamtansicht"
                    For Each Ecke In {(3, 3, 1, 1), (29, 3, -1, 1), (3, 29, 1, -1), (29, 29, -1, -1)}
                        G.DrawLines(Stift, {New Point(Ecke.Item1, Ecke.Item2 + 9 * Ecke.Item4), New Point(Ecke.Item1, Ecke.Item2), New Point(Ecke.Item1 + 9 * Ecke.Item3, Ecke.Item2)})
                        G.DrawLine(Fein, Ecke.Item1, Ecke.Item2, Ecke.Item1 + 8 * Ecke.Item3, Ecke.Item2 + 8 * Ecke.Item4)
                    Next
                Case "Fräsfolge"
                    Using Schrift As New Font("Segoe UI", 11, FontStyle.Bold, GraphicsUnit.Pixel)
                        G.DrawEllipse(Fein, 1, 1, 15, 15) : G.DrawEllipse(Fein, 15, 15, 15, 15)
                        G.DrawString("1", Schrift, Flaeche, 4, 1) : G.DrawString("2", Schrift, Flaeche, 18, 15)
                    End Using
                    G.DrawLine(Fein, 14, 13, 19, 18)
            End Select
        End Using
        Return Bild
    End Function
End Module
