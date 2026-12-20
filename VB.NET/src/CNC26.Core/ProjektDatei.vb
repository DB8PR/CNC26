Imports System.IO
Imports System.Security.Cryptography
Imports System.Text.Json
' Eigenständiger, versionierter Werkstückstand; Maschinenkalibrierung bleibt in den Programmeinstellungen.
Public Class WerkstueckDaten
    Public Property Format As String = ""
    Public Property Version As Integer
    Public Property Fahrwerte As FahrTempo
    Public Property ZWerte As ZWerte
    Public Property Quelle As String = ""
    Public Property QuelleUtc As DateTime
    Public Property QuelleHash As String = ""
    Public Property Original As Byte() = Array.Empty(Of Byte)()
    Public Property Koordinaten As New List(Of GerberLinie)
    Public Property Stege As New List(Of HalteSteg)
    Public Property Folge As New List(Of Integer)
    Public Property Gruppen As New List(Of WerkGruppe)
    Public Property Einzeln As New List(Of Integer)
    Public Property FraeserD As Double = 2
    Public Property VorschauTempo As Double = 25
    Public Property GespeichertUtc As DateTime
End Class
Public NotInheritable Class ZWerte
    Public Const AbstandMax As Decimal = 1000D
    Public Property Eintauchen As Decimal = -2D
    Public Property Ueberfahrt As Decimal = 10D
    Public Function Gueltig() As Boolean
        Return Eintauchen >= -AbstandMax AndAlso Eintauchen <= 0D AndAlso Ueberfahrt > 0D AndAlso Ueberfahrt <= AbstandMax AndAlso Decimal.Round(Eintauchen, 1) = Eintauchen AndAlso Decimal.Round(Ueberfahrt, 1) = Ueberfahrt
    End Function
End Class
Public NotInheritable Class FahrTempo
    Public Const Min As Integer = 10000, Max As Integer = 60100, Ersatz As Integer = 30000   ' Min gilt ab Firmware 7.9; Ersatz = langsamer Standard ohne Vorgabe.
    Public Property G1 As Integer = 35000
    Public Property G2 As Integer = 35000
    Public Property G3 As Integer = 35000
    Public Function Gueltig(Optional Obergrenze As Integer = Max) As Boolean
        Return {G1, G2, G3}.All(Function(Wert) Wert >= Min AndAlso Wert <= Obergrenze)
    End Function
End Class
Public NotInheritable Class ProjektDatei
    Public Const Endung As String = ".cncdb"
    Public Const AlteEndung As String = ".cnc26"
    Private Sub New()
    End Sub
    Public Shared Function HatProjektendung(Pfad As String) As Boolean
        Dim DateiEndung = Path.GetExtension(Pfad)
        Return String.Equals(DateiEndung, Endung, StringComparison.OrdinalIgnoreCase) OrElse String.Equals(DateiEndung, AlteEndung, StringComparison.OrdinalIgnoreCase)
    End Function
    Public Shared Function Hash(Daten As Byte()) As String
        Return Convert.ToHexString(SHA256.HashData(Daten))
    End Function
    Public Shared Function DateiHash(Pfad As String) As String
        Return If(File.Exists(Pfad), Hash(File.ReadAllBytes(Pfad)), "")
    End Function
    Public Shared Sub Pruefen(Daten As WerkstueckDaten)
        If Daten Is Nothing OrElse Daten.Format <> "CNC26" OrElse Daten.Version <> 1 Then Throw New InvalidDataException("Keine unterstützte CNC26-Projektdatei (Version 1).")
        If Daten.Koordinaten Is Nothing OrElse Daten.Original Is Nothing OrElse Daten.Quelle Is Nothing Then Throw New InvalidDataException("Unvollständige Projektdaten.")
        If Daten.Fahrwerte IsNot Nothing AndAlso Not Daten.Fahrwerte.Gueltig(UShort.MaxValue) Then Throw New InvalidDataException("G1, G2 und G3 liegen außerhalb des zulässigen Bereichs.") ' Ältere Projektwerte beim Öffnen zulassen.
        If Daten.ZWerte IsNot Nothing AndAlso Not Daten.ZWerte.Gueltig() Then Throw New InvalidDataException("Z-Werte: Eintauchen -1000 bis 0 mm, Überfahrt über 0 bis 1000 mm; jeweils 0,1-mm-Schritte.")
        If Not Double.IsFinite(Daten.FraeserD) OrElse Daten.FraeserD <= 0 OrElse Not Double.IsFinite(Daten.VorschauTempo) OrElse Daten.VorschauTempo < 0.1 OrElse Daten.VorschauTempo > 100 Then Throw New InvalidDataException("Ungültige Werkzeug- oder Vorschauparameter.")
        If Daten.Original.Length > 0 AndAlso Daten.QuelleHash <> Hash(Daten.Original) Then Throw New InvalidDataException("Die eingebetteten Originaldaten stimmen nicht mit ihrer Prüfsumme überein.")
        If Daten.Stege Is Nothing Then Throw New InvalidDataException("Haltestegdaten fehlen.")
        If Daten.Stege.Count > 0 Then StegPlan.Pruefen(KonturPlan.Erkennen(Daten.Koordinaten), Daten.Stege)
        If Daten.Folge Is Nothing Then Throw New InvalidDataException("Fräsfolge fehlt.")
        If Daten.Gruppen Is Nothing OrElse Daten.Einzeln Is Nothing Then Throw New InvalidDataException("Gruppendaten fehlen.")
        If Daten.Gruppen.Count > 0 OrElse Daten.Einzeln.Count > 0 Then GruppenPlan.Pruefen(KonturPlan.Erkennen(Daten.Koordinaten), Daten.Gruppen, Daten.Einzeln)
        If Daten.Folge.Count > 0 Then
            Dim Konturen = KonturPlan.Erkennen(Daten.Koordinaten)
            KonturPlan.Reihenfolge(Konturen, Daten.Folge)
            If Not KonturPlan.FolgeSicher(Konturen, Daten.Folge) Then Throw New InvalidDataException("Fräsfolge: innenliegende Konturen müssen vor der umschließenden Kontur liegen.")
        End If
        For Each Linie In Daten.Koordinaten
            If Linie Is Nothing OrElse Not [Enum].IsDefined(Linie.Korrektur) Then Throw New InvalidDataException("Ungültige Bearbeitungsseite im Projekt.")
            For Each Wert In {Linie.X1, Linie.Y1, Linie.X2, Linie.Y2}
                If Not Double.IsFinite(Wert) Then Throw New InvalidDataException("Ungültige Koordinate im Projekt.")
            Next
        Next
    End Sub
    Public Shared Function Laden(Pfad As String) As WerkstueckDaten
        Dim Fingerabdruck As String = ""
        Return Laden(Pfad, Fingerabdruck)
    End Function
    Public Shared Function Laden(Pfad As String, ByRef Fingerabdruck As String) As WerkstueckDaten
        Dim Inhalt = File.ReadAllBytes(Pfad)
        Fingerabdruck = Hash(Inhalt)
        Dim Daten = JsonSerializer.Deserialize(Of WerkstueckDaten)(Inhalt)
        Pruefen(Daten)
        Return Daten
    End Function
    Public Shared Function Speichern(Pfad As String, Daten As WerkstueckDaten, Erwartet As String) As String
        Pruefen(Daten)
        Pfad = Path.GetFullPath(Pfad)
        Directory.CreateDirectory(Path.GetDirectoryName(Pfad))
        ' Gleichzeitige CNC26-Schreiber sperren; geänderte Dateien nicht ungefragt überschreiben.
        Using Sperre As New FileStream(Pfad & ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose)
            If DateiHash(Pfad) <> Erwartet Then Throw New IOException("Die Projektdatei wurde zwischenzeitlich geändert. Bitte unter einem neuen Namen speichern.")
            Daten.GespeichertUtc = DateTime.UtcNow
            Dim Inhalt = JsonSerializer.SerializeToUtf8Bytes(Daten, New JsonSerializerOptions With {.WriteIndented = True})
            Dim Temp = Pfad & "." & Guid.NewGuid().ToString("N") & ".tmp"
            Try
                Using Ausgabe As New FileStream(Temp, FileMode.CreateNew, FileAccess.Write, FileShare.None)
                    Ausgabe.Write(Inhalt)
                    Ausgabe.Flush(True)
                End Using
                If File.Exists(Pfad) Then
                    File.Replace(Temp, Pfad, Pfad & ".bak")                                           ' Vorherigen vollständigen Stand als Sicherung erhalten.
                Else
                    File.Move(Temp, Pfad)
                End If
                Return Hash(Inhalt)
            Finally
                If File.Exists(Temp) Then File.Delete(Temp)
            End Try
        End Using
    End Function
    Public Shared Function QuellenStand(Daten As WerkstueckDaten) As String
        If Daten.Quelle = "" Then Return ""
        If Not File.Exists(Daten.Quelle) Then Return "Quelldatei fehlt. Das Projekt verwendet seine eingebetteten Originaldaten."
        If DateiHash(Daten.Quelle) = Daten.QuelleHash Then Return ""
        Dim Neuer = File.GetLastWriteTimeUtc(Daten.Quelle) > Daten.QuelleUtc
        Return If(Neuer, "Die Quelldatei ist neuer und ihr Inhalt wurde geändert.", "Der Inhalt der Quelldatei wurde geändert, obwohl ihr Dateidatum nicht neuer ist.")
    End Function
End Class
