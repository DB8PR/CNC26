Imports System.IO
' Maschinenrahmen in mm: Originalkoordinaten sowie Werkzeugmittelpunkt/-breite getrennt prüfen.
Public NotInheritable Class ArbeitsRahmen
    Private Sub New()
    End Sub
    Public Shared Sub Pruefen(Wege As IEnumerable(Of GerberLinie), Breite As Double, Hoehe As Double, Optional Durchmesser As Double = 0)
        If Not Double.IsFinite(Breite) OrElse Not Double.IsFinite(Hoehe) OrElse Breite <= 0 OrElse Hoehe <= 0 Then Throw New InvalidDataException("Ungültiger Arbeitsbereich.")
        If Not Double.IsFinite(Durchmesser) OrElse Durchmesser < 0 Then Throw New InvalidDataException("Ungültiger Fräserdurchmesser.")
        For Each Weg In Wege
            For Each Wert In {Weg.X1, Weg.Y1, Weg.X2, Weg.Y2}
                If Not Double.IsFinite(Wert) Then Throw New InvalidDataException("Nicht endliche Koordinate im Arbeitsbereich.")
            Next
            Dim Rand = If(Weg.Fraesen, Durchmesser / 2, 0)
            Dim MinX = Math.Min(Weg.X1, Weg.X2) - Rand, MaxX = Math.Max(Weg.X1, Weg.X2) + Rand
            Dim MinY = Math.Min(Weg.Y1, Weg.Y2) - Rand, MaxY = Math.Max(Weg.Y1, Weg.Y2) + Rand
            If MinX < -0.000001 OrElse MinY < -0.000001 OrElse MaxX > Breite + 0.000001 OrElse MaxY > Hoehe + 0.000001 Then Throw New InvalidDataException($"Arbeitsbereich überschritten ({Breite:0.###} × {Hoehe:0.###} mm). Benötigt: X {MinX:0.###}…{MaxX:0.###}, Y {MinY:0.###}…{MaxY:0.###} mm.")
        Next
    End Sub
End Class
