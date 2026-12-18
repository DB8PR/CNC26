Imports System.IO
' Programmzustand getrennt vom frei benannten Maschinenstamm speichern.
Public NotInheritable Class StartDaten
    Private Shared ReadOnly Ordner As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CNC26")
    Private Shared ReadOnly Datei As String = Path.Combine(Ordner, "LetzteDatei.txt")
    Private Sub New()
    End Sub
    Public Shared Function DateiLesen() As String
        If Not File.Exists(Datei) Then Return ""
        Return File.ReadAllText(Datei).Trim()
    End Function
    Public Shared Sub DateiMerken(Pfad As String)
        Directory.CreateDirectory(Ordner)
        File.WriteAllText(Datei, Pfad)
    End Sub
End Class
