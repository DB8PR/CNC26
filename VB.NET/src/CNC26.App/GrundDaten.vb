Imports System.Text.Json
' Maschinen- und Anzeigewerte liegen gemeinsam in %AppData%\CNC26, unabhängig vom Programmordner.
Public NotInheritable Class GrundDaten
    Private Shared Function DatenOrdner() As String
        Dim Vorgabe = Environment.GetEnvironmentVariable("CNC26_DATEN")                       ' Umleitung für Prüfprogramme.
        Return If(String.IsNullOrWhiteSpace(Vorgabe), IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CNC26"), Vorgabe)
    End Function
    Public Shared ReadOnly Property Dateipfad As String = IO.Path.Combine(DatenOrdner(), "Grundeinstellungen.json")
    Public Shared ReadOnly Property AltPfad As String = IO.Path.Combine(AppContext.BaseDirectory, "Grundeinstellungen.json") ' Bis 2026-12: Datei neben der Programmdatei.
    Private Sub New()
    End Sub
    Public Shared Sub Speichern(Daten As Maschinendaten, Optional Pfad As String = Nothing)
        Daten.Pruefen()
        If Pfad Is Nothing Then Pfad = Dateipfad
        IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(IO.Path.GetFullPath(Pfad)))
        Dim Temp = Pfad & "." & Guid.NewGuid().ToString("N") & ".tmp"
        Try
            IO.File.WriteAllText(Temp, JsonSerializer.Serialize(Daten, New JsonSerializerOptions With {.WriteIndented = True}), New System.Text.UTF8Encoding(False))
            If IO.File.Exists(Pfad) Then
                IO.File.Replace(Temp, Pfad, Pfad & ".bak")
            Else
                IO.File.Move(Temp, Pfad)
            End If
        Finally
            If IO.File.Exists(Temp) Then IO.File.Delete(Temp)
        End Try
    End Sub
    Public Shared Function Laden(Optional Pfad As String = Nothing) As Maschinendaten
        If Pfad Is Nothing Then Pfad = Dateipfad
        Dim Daten = JsonSerializer.Deserialize(Of Maschinendaten)(IO.File.ReadAllText(Pfad))
        If Daten Is Nothing Then Throw New IO.InvalidDataException("Die Grundeinstellungen sind leer.")
        Daten.Pruefen()
        Return Daten
    End Function
End Class