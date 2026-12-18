Imports CNC26.Core
Imports System.Drawing.Drawing2D
Imports System.IO
Imports System.Security
Imports System.Text.Json
Imports System.Threading.Tasks
' Dateiauswahl mit einer maßstäblich eingepassten Ansicht der Sollkonturen.
Friend NotInheritable Class FormProjektWahl
    Inherits Form
    Private ReadOnly OrdnerFeld As New TextBox With {.Dock = DockStyle.Fill}
    Private ReadOnly Liste As New ListView With {.Dock = DockStyle.Fill, .View = View.Details, .FullRowSelect = True, .MultiSelect = False, .HideSelection = False}
    Private ReadOnly Bild As New ProjektRohBild With {.Dock = DockStyle.Fill}
    Private ReadOnly BtnAuf As New Button With {.Text = "Eine Ebene höher", .AutoSize = True}
    Private ReadOnly BtnOeffnen As New Button With {.Text = "Öffnen", .AutoSize = True, .Enabled = False}
    Private Ordner As String = "", AuswahlNr As Integer
    <ComponentModel.DesignerSerializationVisibility(ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property DateiPfad As String
    Public Sub New(Startordner As String)
        Text = "CNC26-Projekt öffnen"
        StartPosition = FormStartPosition.CenterParent
        ClientSize = New Size(1000, 575) : MinimumSize = New Size(750, 410)
        MinimizeBox = False : ShowInTaskbar = False
        Liste.Columns.Add("Name", 330)
        Liste.Columns.Add("Änderungsdatum", 144)
        AddHandler Liste.SizeChanged, Sub() Liste.Columns(0).Width = Math.Max(120, Liste.ClientSize.Width - Liste.Columns(1).Width - SystemInformation.VerticalScrollBarWidth)
        Dim Aufbau As New TableLayoutPanel With {.Dock = DockStyle.Fill, .Padding = New Padding(10), .ColumnCount = 2, .RowCount = 3}
        Aufbau.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 60))
        Aufbau.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 40))
        Aufbau.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        Aufbau.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        Aufbau.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        Dim PfadLeiste As New TableLayoutPanel With {.AutoSize = True, .Dock = DockStyle.Fill, .ColumnCount = 3}
        PfadLeiste.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        PfadLeiste.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        PfadLeiste.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        Dim BtnOrdner As New Button With {.Text = "Ordner wählen …", .AutoSize = True}
        PfadLeiste.Controls.Add(OrdnerFeld, 0, 0) : PfadLeiste.Controls.Add(BtnAuf, 1, 0) : PfadLeiste.Controls.Add(BtnOrdner, 2, 0)
        Aufbau.Controls.Add(PfadLeiste, 0, 0) : Aufbau.SetColumnSpan(PfadLeiste, 2)
        Aufbau.Controls.Add(Liste, 0, 1)
        Dim Vorschau As New GroupBox With {.Text = "Vorschau · Sollkontur", .Dock = DockStyle.Fill, .Padding = New Padding(9)}
        Vorschau.Controls.Add(Bild) : Aufbau.Controls.Add(Vorschau, 1, 1)
        Dim Tasten As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .AutoSize = True, .FlowDirection = FlowDirection.RightToLeft}
        Dim BtnEnde As New Button With {.Text = "Abbrechen", .AutoSize = True, .DialogResult = DialogResult.Cancel}
        Tasten.Controls.AddRange({BtnEnde, BtnOeffnen})
        Aufbau.Controls.Add(Tasten, 0, 2) : Aufbau.SetColumnSpan(Tasten, 2)
        Controls.Add(Aufbau)
        AcceptButton = BtnOeffnen : CancelButton = BtnEnde
        AddHandler BtnOrdner.Click, AddressOf OrdnerWaehlen
        AddHandler BtnAuf.Click, Sub() OrdnerLaden(Directory.GetParent(Ordner)?.FullName)
        AddHandler BtnOeffnen.Click, AddressOf AuswahlOeffnen
        AddHandler Liste.ItemActivate, AddressOf AuswahlOeffnen
        AddHandler Liste.SelectedIndexChanged, AddressOf AuswahlNeu
        AddHandler OrdnerFeld.KeyDown, Sub(Sender, E)
                                           If E.KeyCode <> Keys.Enter Then Return
                                           E.SuppressKeyPress = True
                                           OrdnerLaden(OrdnerFeld.Text.Trim())
                                       End Sub
        Dim Beginn = If(Directory.Exists(Startordner), Startordner, Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments))
        OrdnerLaden(If(Directory.Exists(Beginn), Beginn, Environment.CurrentDirectory))
    End Sub
    Private Sub OrdnerWaehlen(Sender As Object, E As EventArgs)
        Using Dialog As New FolderBrowserDialog With {.Description = "Ordner mit CNC26-Projekten wählen", .SelectedPath = Ordner, .ShowNewFolderButton = False}
            If Dialog.ShowDialog(Me) = DialogResult.OK Then OrdnerLaden(Dialog.SelectedPath)
        End Using
    End Sub
    Private Sub OrdnerLaden(Pfad As String)
        If String.IsNullOrWhiteSpace(Pfad) Then Return
        Try
            Dim Ziel As New DirectoryInfo(Pfad)
            Dim Eintraege As New List(Of ListViewItem)
            For Each Unter In Ziel.EnumerateDirectories().OrderBy(Function(D) D.Name, StringComparer.CurrentCultureIgnoreCase)
                Eintraege.Add(New ListViewItem({"[Ordner] " & Unter.Name, Unter.LastWriteTime.ToString("dd.MM.yyyy HH:mm")}) With {.Tag = Unter})
            Next
            For Each Datei In Ziel.EnumerateFiles().Where(Function(F) ProjektDatei.HatProjektendung(F.Name)).OrderByDescending(Function(F) F.LastWriteTimeUtc).ThenBy(Function(F) F.Name, StringComparer.CurrentCultureIgnoreCase)
                Eintraege.Add(New ListViewItem({Datei.Name, Datei.LastWriteTime.ToString("dd.MM.yyyy HH:mm")}) With {.Tag = Datei})
            Next
            Ordner = Ziel.FullName : OrdnerFeld.Text = Ordner : BtnAuf.Enabled = Ziel.Parent IsNot Nothing
            Liste.BeginUpdate()
            Try
                Liste.Items.Clear() : Liste.Items.AddRange(Eintraege.ToArray())
            Finally
                Liste.EndUpdate()
            End Try
            AuswahlNr += 1 : BtnOeffnen.Enabled = False
            Bild.Setzen(Nothing, If(Eintraege.Any(Function(I) TypeOf I.Tag Is FileInfo), "Ein CNC26-Projekt auswählen.", "In diesem Ordner liegen keine CNC26-Projekte."))
        Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is ArgumentException OrElse TypeOf Fehler Is SecurityException
            Bild.Setzen(Nothing, "Ordner konnte nicht angezeigt werden." & vbCrLf & Fehler.Message)
        End Try
    End Sub
    Private Function Auswahl() As FileSystemInfo
        Return If(Liste.SelectedItems.Count = 1, TryCast(Liste.SelectedItems(0).Tag, FileSystemInfo), Nothing)
    End Function
    Private Sub AuswahlOeffnen(Sender As Object, E As EventArgs)
        Dim Eintrag = Auswahl()
        If TypeOf Eintrag Is DirectoryInfo Then
            OrdnerLaden(Eintrag.FullName)
        ElseIf TypeOf Eintrag Is FileInfo Then
            DateiPfad = Eintrag.FullName : DialogResult = DialogResult.OK
        End If
    End Sub
    Private Async Sub AuswahlNeu(Sender As Object, E As EventArgs)
        AuswahlNr += 1
        Dim Nummer = AuswahlNr, Datei = TryCast(Auswahl(), FileInfo)
        BtnOeffnen.Enabled = Auswahl() IsNot Nothing
        If Datei Is Nothing Then
            Bild.Setzen(Nothing, "Ein CNC26-Projekt auswählen.")
            Return
        End If
        Bild.Setzen(Nothing, "Vorschau wird geladen …")
        Await Task.Delay(80)
        If Nummer <> AuswahlNr OrElse IsDisposed OrElse Disposing Then Return
        Try
            Dim Linien = Await Task.Run(Function() ProjektDatei.Laden(Datei.FullName).Koordinaten.Where(Function(L) L.Fraesen).ToList())
            If Nummer = AuswahlNr AndAlso Not IsDisposed AndAlso Not Disposing Then Bild.Setzen(Linien, "Das Projekt enthält keine Konturen.")
        Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is InvalidDataException OrElse TypeOf Fehler Is JsonException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is ArgumentException OrElse TypeOf Fehler Is SecurityException
            If Nummer = AuswahlNr AndAlso Not IsDisposed AndAlso Not Disposing Then Bild.Setzen(Nothing, "Vorschau nicht verfügbar." & vbCrLf & Fehler.Message)
        End Try
    End Sub
End Class
Friend NotInheritable Class ProjektRohBild
    Inherits Control
    Private Linien As List(Of GerberLinie)
    Private Hinweis As String = ""
    Public Sub New()
        DoubleBuffered = True : ResizeRedraw = True : BackColor = SystemColors.Window
    End Sub
    Public Sub Setzen(Daten As List(Of GerberLinie), Meldung As String)
        Linien = Daten : Hinweis = Meldung : Invalidate()
    End Sub
    Protected Overrides Sub OnPaint(E As PaintEventArgs)
        MyBase.OnPaint(E)
        If Linien Is Nothing OrElse Linien.Count = 0 Then
            TextRenderer.DrawText(E.Graphics, Hinweis, Font, ClientRectangle, SystemColors.GrayText, TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.WordBreak)
            Return
        End If
        If Width <= 32 OrElse Height <= 32 Then Return
        Dim MinX = Linien.Min(Function(L) Math.Min(L.X1, L.X2)), MaxX = Linien.Max(Function(L) Math.Max(L.X1, L.X2))
        Dim MinY = Linien.Min(Function(L) Math.Min(L.Y1, L.Y2)), MaxY = Linien.Max(Function(L) Math.Max(L.Y1, L.Y2))
        Dim Breite = MaxX - MinX, Hoehe = MaxY - MinY
        Dim Mass = Math.Min((Width - 32) / Math.Max(Breite, 0.001), (Height - 32) / Math.Max(Hoehe, 0.001))
        If Mass <= 0 OrElse Not Double.IsFinite(Mass) Then Return
        Dim Links = (Width - Breite * Mass) / 2, Oben = (Height - Hoehe * Mass) / 2
        E.Graphics.SmoothingMode = SmoothingMode.AntiAlias
        Using Stift As New Pen(Color.RoyalBlue, 1.6F)
            For Each L In Linien
                E.Graphics.DrawLine(Stift, CSng(Links + (L.X1 - MinX) * Mass), CSng(Oben + (MaxY - L.Y1) * Mass), CSng(Links + (L.X2 - MinX) * Mass), CSng(Oben + (MaxY - L.Y2) * Mass))
            Next
        End Using
    End Sub
End Class
