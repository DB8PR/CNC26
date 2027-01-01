Imports System.IO
Imports System.Net.Http
Imports System.Text
' Auftrag für das Display (CNC6) erzeugen und über WLAN senden. Das Format beschreibt docs/Auftragsdatei.txt.
Partial Public Class Form1
    Private Const REG_DISPLAY As String = "Software\Bork\CNC26\Display"
    Private Sub SendenEinrichten(MenuDatei As ToolStripMenuItem)
        Const Titel As String = "An CNC Maschine senden"
        Const Tipp As String = "Rechnet die Fahrwege aus und sendet den Auftrag über WLAN an das Display der Maschine."
        MenuDatei.DropDownItems.Add(New ToolStripMenuItem(Titel & " …", Nothing, AddressOf AuftragSenden) With {.ToolTipText = Tipp})
        Dim Knopf As New ToolStripButton(Titel) With {.ToolTipText = Tipp, .DisplayStyle = ToolStripItemDisplayStyle.Text}
        AddHandler Knopf.Click, AddressOf AuftragSenden
        Vorschau.Werkzeuge.Items.Add(Knopf)
    End Sub
    Friend Function AuftragText(Name As String) As String
        Dim Ziele = AutoBahn(True, True)                                                        ' Ohne Verbindung gilt die Y-Richtung ab Firmware 7.4.
        Dim Achsen = EinstWerte.AchsWerte(), Tempo = EinstWerte.FahrtLesen()
        Dim Inv = Globalization.CultureInfo.InvariantCulture
        Dim Text As New StringBuilder()
        Text.Append("CNC26;AUFTRAG;2").Append(vbCrLf)
        Text.Append("NAME;").Append(Name.Replace(";"c, " "c)).Append(vbCrLf)
        Text.Append(String.Format(Inv, "SCHRITTE;{0};{1};{2}", Achsen.X, Achsen.Y, Math.Abs(EinstWerte.ZFaktor()))).Append(vbCrLf)
        Text.Append($"TEMPO;{Tempo.G1};{Tempo.G2};{Tempo.G3}").Append(vbCrLf)
        Text.Append($"PUMPE;{Verbindung.PumpeImpuls};{Verbindung.PumpePause}").Append(vbCrLf)
        Text.Append("ANLAUF;").Append(CInt(Math.Ceiling(EinstWerte.SpindelVorlauf * 1000))).Append(vbCrLf)
        For Each Ziel In Ziele
            Dim Merker = If(Ziel.SpindelEin, "S", "") & If(Ziel.Tief, "T", "")
            Text.Append($"Z;{Ziel.X};{Ziel.Y};{Ziel.Z};{Ziel.Gang};{If(Merker = "", "-", Merker)}").Append(vbCrLf)
        Next
        Return Text.Append("ENDE;").Append(Ziele.Count).Append(vbCrLf).ToString()
    End Function
    Private SendenLaeuft As Boolean
    Private Async Sub AuftragSenden(Sender As Object, E As EventArgs)
        If SendenLaeuft Then Return
        SendenLaeuft = True
        Try
            EntwurfFertig()
            Dim Name = If(ProjektPfad = "", "Auftrag", Path.GetFileNameWithoutExtension(ProjektPfad))
            Dim Inhalt = AuftragText(Name)
            Dim Alt As String
            Using Schluessel = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(REG_DISPLAY)
                Alt = If(TryCast(Schluessel?.GetValue("Adresse"), String), "")
            End Using
            StdDatei.Text = "Suche das Display …"
            Dim Funde = Await Task.Run(Function() DisplaySuche.Suchen(Alt))
            If IsDisposed Then Return
            Dim Displays = Funde.Where(Function(F) F.IstDisplay).ToList()
            Dim Adresse = If(Displays.Count = 1, Displays(0).Adresse, DisplaySuche.Waehlen(Me, Funde, Alt))
            If Adresse = "" Then
                StdDatei.Text = "Auftrag nicht gesendet"
                Return
            End If
            If Adresse.StartsWith("http://", StringComparison.OrdinalIgnoreCase) Then Adresse = Adresse.Substring(7)
            Adresse = Adresse.TrimEnd("/"c)
            StdDatei.Text = "Sende an " & Adresse & " …"
            Using Netz As New HttpClient With {.Timeout = TimeSpan.FromSeconds(15)}
                Using Antwort = Await Netz.PostAsync(New Uri("http://" & Adresse & "/auftrag"), New StringContent(Inhalt, Encoding.UTF8, "text/plain"))
                    Dim Meldung = Await Antwort.Content.ReadAsStringAsync()
                    If Not Antwort.IsSuccessStatusCode OrElse Not Meldung.StartsWith("OK", StringComparison.Ordinal) Then Throw New IOException("Das Display hat den Auftrag nicht angenommen. " & Meldung)
                End Using
            End Using
            Using Schluessel = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(REG_DISPLAY)
                Schluessel.SetValue("Adresse", Adresse)
            End Using
            StdDatei.Text = "Auftrag gesendet: " & Name
            DiagnoseEintrag("An CNC Maschine gesendet: " & Name)
        Catch Fehler As Exception
            If IsDisposed Then Return
            StdDatei.Text = "Auftrag nicht gesendet"
            MessageBox.Show(Me, "Der Auftrag wurde nicht gesendet." & vbCrLf & Fehler.Message, "An CNC Maschine senden", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        Finally
            SendenLaeuft = False
        End Try
    End Sub
End Class
