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
                Case "Linie" : G.DrawLine(Stift, 5, 27, 27, 5)
                Case "Kreis" : G.DrawEllipse(Stift, 4, 4, 24, 24)
                Case "Rechteck" : G.DrawRectangle(Stift, 4, 7, 24, 18)
                Case "Haltesteg" : G.DrawLine(Stift, 2, 16, 10, 16) : G.DrawLine(Stift, 22, 16, 30, 16) : G.DrawRectangle(Fein, 11, 10, 10, 12)
                Case "Kopieren" : G.DrawRectangle(Fein, 4, 4, 17, 17) : G.DrawRectangle(Fein, 11, 11, 17, 17)
                Case "Einfügen" : G.DrawRectangle(Fein, 6, 6, 20, 23) : G.FillRectangle(Flaeche, 11, 2, 10, 7)
                Case "Gruppieren" : G.DrawRectangle(Fein, 3, 3, 26, 26) : G.FillRectangle(Flaeche, 8, 8, 7, 7) : G.FillEllipse(Flaeche, 17, 17, 8, 8)
                Case "Gruppe auflösen" : G.FillRectangle(Flaeche, 4, 4, 9, 9) : G.FillEllipse(Flaeche, 19, 19, 10, 10) : G.DrawLine(Fein, 14, 14, 18, 18)
                Case "Löschen" : G.DrawLine(Stift, 7, 7, 25, 25) : G.DrawLine(Stift, 25, 7, 7, 25)
                Case "Rückgängig" : G.DrawArc(Stift, 6, 8, 21, 19, 200, 250) : G.FillPolygon(Flaeche, {New Point(2, 8), New Point(13, 5), New Point(10, 18)})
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
