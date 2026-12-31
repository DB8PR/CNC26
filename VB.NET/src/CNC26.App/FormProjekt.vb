Imports CNC26.Core
Imports System.IO
Imports System.Text.Json
' Projektdatei ist nach der ersten Bearbeitung der maßgebende Arbeitsstand.
Partial Public Class Form1
    Private Stand As New WerkstueckDaten With {.Format = "CNC26", .Version = 1}
    Private ProjektPfad As String = "", ProjektHash As String = ""
    Private LadeAkt As Boolean, Ungesichert As Boolean, SpeicherFehler As Boolean
    Private AbschlussAkt As Boolean
    Private VorschauTempo As Double = 25
    Private Sub FahrtGeaendert(Werte As FahrTempo)
        Stand.Fahrwerte = Werte
        Verbindung.TempoVorgeben(Werte)
        If HandLauf IsNot Nothing Then HandLauf.Gkw = Werte.G1
        ProjektMerken()                                                                          ' Benanntes Projekt sofort sichern, unbenanntes als geändert merken.
    End Sub
    Private ReadOnly EinstWerte As New EinstPanel()
    Private StartMerken As Action(Of String) = AddressOf StartDaten.DateiMerken
    Private StartLesen As Func(Of String) = AddressOf StartDaten.DateiLesen
    Private SpeicherWahl As Func(Of SaveFileDialog, DialogResult) = Function(Dialog) Dialog.ShowDialog(Me)
    Private WechselWahl As Func(Of String, DialogResult) = Function(Name) MessageBox.Show(Me, $"Aktuelles Werkstück vor dem Wechsel speichern?" & vbCrLf & Name & vbCrLf & vbCrLf & "Ja = speichern, Nein = ohne Speichern wechseln, Abbrechen = hier bleiben.", "Aktuelles Werkstück speichern?", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button3)
    Private Sub ProjektMerken()
        If LadeAkt Then Return
        RueckMerken()
        Ungesichert = True
        StdDatei.Text = "Projekt noch nicht gespeichert · Strg+S"
        If Not AbschlussAkt AndAlso ProjektPfad <> "" Then
            ProjektSchreiben()
        Else
            ProjektTitelAkt()
        End If
    End Sub
    Private Function ProjektSchreiben() As Boolean
        Try
            Stand.Original = OrigDaten
            Stand.Koordinaten = Soll
            Stand.FraeserD = FraeserD
            Stand.VorschauTempo = VorschauTempo
            If Stand.Fahrwerte Is Nothing Then Stand.Fahrwerte = EinstWerte.FahrtLesen()
            If Stand.ZWerte Is Nothing Then Stand.ZWerte = EinstWerte.ZLesen()
            If ProjektPfad = "" Then
                Throw New IOException("Bitte zuerst einen Namen und Speicherort für die Koordinaten wählen.")
            End If
            ProjektHash = ProjektDatei.Speichern(ProjektPfad, Stand, ProjektHash)
            Ungesichert = False : SpeicherFehler = False
            ProjektTitelAkt()
            StdDatei.Text = "Projekt gespeichert: " & Path.GetFileName(ProjektPfad)
            Try
                StartMerken(ProjektPfad)
            Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is System.Security.SecurityException
                DiagnoseEintrag("Projekt gespeichert. Startdatei konnte nicht aktualisiert werden: " & Fehler.Message)
            End Try
            Return True
        Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is InvalidDataException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is System.Security.SecurityException OrElse TypeOf Fehler Is JsonException OrElse TypeOf Fehler Is ArgumentException
            Ungesichert = True
            ProjektTitelAkt()
            StdDatei.Text = "NICHT GESPEICHERT – Datei > Projekt speichern unter …"
            If Not SpeicherFehler Then MessageBox.Show(Me, "Das Projekt konnte nicht gespeichert werden. Deine Änderungen bleiben im Programm erhalten. Wähle bei Bedarf einen anderen Speicherort." & vbCrLf & Fehler.Message, "Projekt speichern", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            SpeicherFehler = True
            Return False
        End Try
    End Function
    Private Sub ProjektOeffnen(Sender As Object, Ereignis As EventArgs)
        Using Dialog As New FormProjektWahl(DateiDialogDaten.OrdnerLesen("ProjektOeffnen", LetzOrdner))
            Dim Wahl = Dialog.ShowDialog(Me)
            DateiDialogDaten.OrdnerMerken("ProjektOeffnen", Dialog.AktOrdner)   ' Auch nach Abbrechen merken.
            If Wahl <> DialogResult.OK Then Return
            Try
                If Not DateiLaden(Dialog.DateiPfad) Then Return
            Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is InvalidDataException OrElse TypeOf Fehler Is JsonException OrElse TypeOf Fehler Is ArgumentException OrElse TypeOf Fehler Is UnauthorizedAccessException
                MessageBox.Show(Me, Fehler.Message, "Projekt öffnen", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Using
    End Sub
    Private Function DateinameVorschlag() As String
        If ProjektPfad <> "" Then Return Path.ChangeExtension(Path.GetFileName(ProjektPfad), ProjektDatei.Endung)
        Dim Name = If(Stand.Quelle <> "", Path.GetFileNameWithoutExtension(Stand.Quelle), "Zeichnung")
        For Each Zeichen In Path.GetInvalidFileNameChars()
            Name = Name.Replace(Zeichen, "_"c)
        Next
        Name = Name.Trim().TrimEnd("."c)
        If Name = "" Then Name = "Zeichnung"
        If Not System.Text.RegularExpressions.Regex.IsMatch(Name, "_\d{4}-\d{2}-\d{2}$") Then Name &= "_" & DateTime.Now.ToString("yyyy-MM-dd")
        Return Name & ProjektDatei.Endung
    End Function
    Private Sub ProjektTitelAkt()
        Dim Pfad = If(ProjektPfad <> "", ProjektPfad, Stand.Quelle)
        Dim Name = If(Pfad = "", "Neues Werkstück", Path.GetFileName(Pfad))
        Me.Text = "CNC26 – " & Name & If(Ungesichert, " · Projekt ungespeichert (Strg+S)", If(ProjektPfad <> "", " · Projekt gespeichert", ""))
        StdDatei.ToolTipText = Pfad
    End Sub
    Private Sub EntwurfFertig()
        FolgeAktion("Abbrechen")
        AbschlussAkt = True
        Try
            Bild.EditSetzen(False)
            MenuEdit.Checked = False
            Vorschau.EditSetzen(False)
        Finally
            AbschlussAkt = False
        End Try
    End Sub
    Private Sub ManuellSpeichern(Optional NeuerName As Boolean = False)
        EntwurfFertig()
        If Soll.Count = 0 AndAlso OrigDaten.Length = 0 AndAlso ProjektPfad = "" AndAlso Not Ungesichert Then Return
        If NeuerName OrElse ProjektPfad = "" Then
            ProjektSpeichernUnter()
        Else
            ProjektSchreiben()
        End If
    End Sub
    Private Function ProjektSpeichernUnter() As Boolean
        Using Dialog As New SaveFileDialog With {.Title = "Projekt speichern", .Filter = $"CNCDB-Projekt (*{ProjektDatei.Endung})|*{ProjektDatei.Endung}|Bisheriges CNC26-Projekt (*{ProjektDatei.AlteEndung})|*{ProjektDatei.AlteEndung}", .DefaultExt = ProjektDatei.Endung.TrimStart("."c), .AddExtension = True, .FileName = DateinameVorschlag(), .RestoreDirectory = True}
            Dim Ordner = If(ProjektPfad <> "", Path.GetDirectoryName(ProjektPfad), LetzOrdner)
            DateiDialogDaten.OrdnerSetzen(Dialog, "SpeichernUnter", Ordner)
            If SpeicherWahl(Dialog) <> DialogResult.OK Then Return False
            If Not ProjektDatei.HatProjektendung(Dialog.FileName) Then
                MessageBox.Show(Me, $"Bitte die Dateiendung {ProjektDatei.Endung} oder {ProjektDatei.AlteEndung} verwenden.", "Projekt speichern", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return False
            End If
            DateiDialogDaten.OrdnerMerken(Dialog, "SpeichernUnter")
            Dim AlterPfad = ProjektPfad, AlterHash = ProjektHash
            ProjektPfad = Dialog.FileName
            ' Save-As darf dieselbe aktive Datei nicht an der Konfliktprüfung vorbeischreiben.
            ProjektHash = If(String.Equals(AlterPfad, ProjektPfad, StringComparison.OrdinalIgnoreCase), AlterHash, ProjektDatei.DateiHash(ProjektPfad))
            SpeicherFehler = False
            If ProjektSchreiben() Then Return True
            ProjektPfad = AlterPfad : ProjektHash = AlterHash
            ProjektTitelAkt()
            Return False
        End Using
    End Function
    Private Function WechselErlaubt() As Boolean
        If Not Ungesichert Then Return True
        If ProjektPfad <> "" Then Return ProjektSchreiben()
        Dim Name = If(Stand.Quelle = "", "Neues Werkstück", Path.GetFileName(Stand.Quelle))
        Select Case WechselWahl(Name)
            Case DialogResult.Yes : Return ProjektSpeichernUnter()
            Case DialogResult.No : Return True
            Case Else : Return False
        End Select
    End Function
    Private Sub ProjektSchliessen(Sender As Object, Ereignis As FormClosingEventArgs)
        EntwurfFertig()
        If Not WechselErlaubt() Then Ereignis.Cancel = True
    End Sub
    Private Sub ProjektLaden(Pfad As String)
        Dim Daten As WerkstueckDaten
        Dim Fingerabdruck As String = ""
        Dim Gerettet As Boolean
        Try
            Daten = ProjektDatei.Laden(Pfad, Fingerabdruck)
        Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is InvalidDataException OrElse TypeOf Fehler Is JsonException
            If Not File.Exists(Pfad & ".bak") OrElse MessageBox.Show(Me, "Projektdatei nicht lesbar. Soll die vorherige Sicherung als eigenes Projekt geladen werden?" & vbCrLf & Fehler.Message, "Projektsicherung", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then Throw
            Daten = ProjektDatei.Laden(Pfad & ".bak")
            Gerettet = True
        End Try
        Dim GleicherPfad = String.Equals(Path.GetFullPath(Pfad), If(ProjektPfad = "", "", Path.GetFullPath(ProjektPfad)), StringComparison.OrdinalIgnoreCase) AndAlso Not Gerettet
        LadeAkt = True
        Try
            Stand = Daten
            ProjektPfad = Pfad : ProjektHash = Fingerabdruck
            OrigDaten = Daten.Original
            Quelldaten.Text = System.Text.Encoding.Latin1.GetString(OrigDaten)
            Quelldaten.Select(0, 0)
            FraeserD = Daten.FraeserD : VorschauTempo = Daten.VorschauTempo
            EinstWerte.ProjektWerte(FraeserD, VorschauTempo)
            EinstWerte.ProjektFahrtSetzen(Daten.Fahrwerte)
            ProjektZLaden(Daten.ZWerte)
            If Stand.Fahrwerte Is Nothing Then Stand.Fahrwerte = EinstWerte.FahrtLesen()
            ArbeitUebernehmen(Daten.Koordinaten)
            If Not GleicherPfad Then Bild.ArbeitsfeldEinpassen()
            LetzOrdner = Path.GetDirectoryName(Pfad)
            Ungesichert = False : SpeicherFehler = False
            ProjektTitelAkt()
            StdDatei.Text = "Projekt geladen: " & Path.GetFileName(Pfad)
            SeiteZeigen(0)
        Finally
            LadeAkt = False
        End Try
        If Gerettet Then
            ProjektPfad = Path.ChangeExtension(Pfad, ".wiederhergestellt-" & Guid.NewGuid().ToString("N") & ProjektDatei.Endung)
            ProjektHash = ""
            ProjektMerken()
        Else
            StartMerken(ProjektPfad)
        End If
        RueckNeu()
        FahrtwerteNachLaden()
        Try
            Dim Hinweis = ProjektDatei.QuellenStand(Stand)
            If Hinweis = "" Then Return
            If Not File.Exists(Stand.Quelle) Then
                DiagnoseEintrag(Hinweis)
                Return
            End If
            Dim Neu = MessageBox.Show(Me, Hinweis & vbCrLf & "Soll die geänderte Quelle als NEUES Projekt importiert werden?" & vbCrLf & "Deine bisherige Bearbeitung bleibt in der vorhandenen CNC26-Datei erhalten." & vbCrLf & "Nein: gespeicherte Bearbeitung weiterverwenden.", "Quelldatei geändert", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2)
            If Neu = DialogResult.Yes Then
                Dim Quelle = Stand.Quelle
                If Not DateiLaden(Quelle, True) Then Return
                ProjektPfad = ""
                ProjektHash = ""
                ProjektMerken()
            End If
        Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is System.Security.SecurityException
            DiagnoseEintrag("Quellprüfung nicht möglich; gespeichertes Projekt bleibt aktiv: " & Fehler.Message)
        End Try
    End Sub
End Class
