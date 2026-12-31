Imports CNC26.Core
Imports Microsoft.Win32
Imports System.Drawing.Drawing2D
Imports System.IO
Imports System.Runtime.InteropServices
Imports System.Security
Imports System.Text.Json
Imports System.Threading.Tasks
' Dateiauswahl im Stil des Explorers: Orte links, Dateien in der Mitte, maßstäbliche Ansicht der Sollkonturen rechts.
Friend NotInheritable Class FormProjektWahl
    Inherits Form
    Private ReadOnly OrdnerFeld As New TextBox With {.Anchor = AnchorStyles.Left Or AnchorStyles.Right}
    Private ReadOnly NameFeld As New TextBox With {.Anchor = AnchorStyles.Left Or AnchorStyles.Right, .ReadOnly = True}
    Private ReadOnly FilterWahl As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Anchor = AnchorStyles.Left Or AnchorStyles.Right}
    Private ReadOnly Orte As New ListView With {.Dock = DockStyle.Fill, .View = View.Details, .HeaderStyle = ColumnHeaderStyle.None, .FullRowSelect = True, .MultiSelect = False, .HideSelection = False, .ShowItemToolTips = True}
    Private ReadOnly Liste As New ListView With {.Dock = DockStyle.Fill, .View = View.Details, .FullRowSelect = True, .MultiSelect = False, .HideSelection = False}
    Private ReadOnly Bild As New ProjektRohBild With {.Dock = DockStyle.Fill}
    Private ReadOnly Symbole As New ImageList With {.ColorDepth = ColorDepth.Depth32Bit}
    Private ReadOnly BtnZurueck As New Button With {.Text = "←", .AutoSize = True, .Enabled = False}
    Private ReadOnly BtnAuf As New Button With {.Text = "↑", .AutoSize = True}
    Private ReadOnly BtnOeffnen As New Button With {.Text = "Öffnen", .AutoSize = True, .Enabled = False}
    Private ReadOnly Verlauf As New Stack(Of String)
    Private Ordner As String = "", AuswahlNr As Integer
    Private SortSpalte As Integer = 0, SortAb As Boolean = False
    Private ReadOnly Tipp As New ToolTip
    <ComponentModel.DesignerSerializationVisibility(ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property DateiPfad As String
    Public ReadOnly Property AktOrdner As String
        Get
            Return Ordner
        End Get
    End Property
    Public Sub New(Startordner As String)
        Text = "CNC26-Projekt öffnen"
        Font = SystemFonts.MessageBoxFont : BackColor = SystemColors.Window
        StartPosition = FormStartPosition.CenterParent
        MinimizeBox = False : ShowInTaskbar = False : ShowIcon = False
        Dim Mass = DeviceDpi / 96.0F
        Dim Schirm = Screen.FromPoint(Cursor.Position).WorkingArea
        ClientSize = New Size(Math.Min(CInt(1150 * Mass), Schirm.Width - 40), Math.Min(CInt(620 * Mass), Schirm.Height - 60))
        MinimumSize = New Size(Math.Min(CInt(800 * Mass), Schirm.Width), Math.Min(CInt(430 * Mass), Schirm.Height))
        Symbole.ImageSize = SystemInformation.SmallIconSize
        Orte.SmallImageList = Symbole : Liste.SmallImageList = Symbole
        Orte.BorderStyle = BorderStyle.None : Liste.BorderStyle = BorderStyle.None
        Orte.Columns.Add("Ort", CInt(180 * Mass))
        Liste.Columns.Add("Name", CInt(250 * Mass))
        Liste.Columns.Add("Änderungsdatum", CInt(122 * Mass))
        Liste.Columns.Add("Typ", CInt(105 * Mass))
        Liste.Columns.Add("Größe", CInt(70 * Mass), HorizontalAlignment.Right)
        AddHandler Orte.HandleCreated, Sub() SetWindowTheme(Orte.Handle, "explorer", Nothing)
        AddHandler Liste.HandleCreated, Sub() SetWindowTheme(Liste.Handle, "explorer", Nothing)
        AddHandler Orte.SizeChanged, Sub() Orte.Columns(0).Width = Math.Max(60, Orte.ClientSize.Width - 4)
        AddHandler Liste.SizeChanged, Sub() Liste.Columns(0).Width = Math.Max(CInt(170 * Mass), Liste.ClientSize.Width - Liste.Columns(1).Width - Liste.Columns(2).Width - Liste.Columns(3).Width - SystemInformation.VerticalScrollBarWidth)
        FilterWahl.Items.AddRange({$"CNC26-Projekte (*{ProjektDatei.Endung}; *{ProjektDatei.AlteEndung})", "Alle Dateien (*.*)"})
        FilterWahl.SelectedIndex = 0
        Dim Aufbau As New TableLayoutPanel With {.Dock = DockStyle.Fill, .Padding = New Padding(8), .ColumnCount = 3, .RowCount = 3}
        Aufbau.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 195 * Mass))
        Aufbau.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 68))
        Aufbau.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 32))
        Aufbau.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        Aufbau.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        Aufbau.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        Dim PfadLeiste As New TableLayoutPanel With {.AutoSize = True, .Dock = DockStyle.Fill, .ColumnCount = 3}
        PfadLeiste.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        PfadLeiste.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        PfadLeiste.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        PfadLeiste.Controls.Add(BtnZurueck, 0, 0) : PfadLeiste.Controls.Add(BtnAuf, 1, 0) : PfadLeiste.Controls.Add(OrdnerFeld, 2, 0)
        Aufbau.Controls.Add(PfadLeiste, 0, 0) : Aufbau.SetColumnSpan(PfadLeiste, 3)
        Aufbau.Controls.Add(Orte, 0, 1) : Aufbau.Controls.Add(Liste, 1, 1)
        Dim Vorschau As New GroupBox With {.Text = "Vorschau · Sollkontur", .Dock = DockStyle.Fill, .Padding = New Padding(9)}
        Vorschau.Controls.Add(Bild) : Aufbau.Controls.Add(Vorschau, 2, 1)
        Dim Fuss As New TableLayoutPanel With {.AutoSize = True, .Dock = DockStyle.Fill, .ColumnCount = 3, .RowCount = 2}
        Fuss.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        Fuss.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        Fuss.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 280 * Mass))
        Fuss.Controls.Add(New Label With {.Text = "Dateiname:", .AutoSize = True, .Anchor = AnchorStyles.Left}, 0, 0)
        Fuss.Controls.Add(NameFeld, 1, 0) : Fuss.Controls.Add(FilterWahl, 2, 0)
        Dim Tasten As New FlowLayoutPanel With {.Anchor = AnchorStyles.Right, .AutoSize = True, .WrapContents = False}
        Dim BtnEnde As New Button With {.Text = "Abbrechen", .AutoSize = True, .DialogResult = DialogResult.Cancel}
        Tasten.Controls.AddRange({BtnOeffnen, BtnEnde})
        Fuss.Controls.Add(Tasten, 2, 1)
        Aufbau.Controls.Add(Fuss, 0, 2) : Aufbau.SetColumnSpan(Fuss, 3)
        Controls.Add(Aufbau)
        AcceptButton = BtnOeffnen : CancelButton = BtnEnde
        AddHandler BtnZurueck.Click, Sub() ZurueckGehen()
        AddHandler BtnAuf.Click, Sub() OrdnerLaden(Directory.GetParent(Ordner)?.FullName)
        AddHandler BtnOeffnen.Click, AddressOf AuswahlOeffnen
        AddHandler Liste.ItemActivate, AddressOf AuswahlOeffnen
        AddHandler Liste.SelectedIndexChanged, AddressOf AuswahlNeu
        AddHandler Liste.ColumnClick, Sub(S, E) SortWaehlen(E.Column)
        AddHandler Liste.HandleCreated, Sub(S, E) BeginInvoke(New Action(AddressOf SortPfeil))
        ' Gesperrte Tasten melden keine Maus, deshalb zeigt die Leiste darunter den Hinweis.
        Tipp.SetToolTip(BtnZurueck, "Zurück zum vorherigen Ordner (Alt+Pfeil links)")
        Tipp.SetToolTip(BtnAuf, "Eine Ordnerebene höher (Rücktaste)")
        AddHandler PfadLeiste.MouseMove, Sub(S, E)
                                             Dim Feld = PfadLeiste.GetChildAtPoint(E.Location)
                                             Dim Hinweistext = If(Feld Is Nothing OrElse Feld.Enabled, "", Tipp.GetToolTip(Feld))
                                             If Hinweistext = "" Then
                                                 Tipp.Hide(PfadLeiste)
                                             ElseIf CStr(PfadLeiste.Tag) <> Hinweistext Then
                                                 Tipp.Show(Hinweistext, PfadLeiste, E.X, PfadLeiste.Height, 3000)
                                             End If
                                             PfadLeiste.Tag = Hinweistext
                                         End Sub
        KeyPreview = True
        AddHandler KeyDown, Sub(S, E)
                                If E.Alt AndAlso E.KeyCode = Keys.Left Then
                                    ZurueckGehen() : E.Handled = True
                                End If
                            End Sub
        SortLesen()
        AddHandler Liste.KeyDown, Sub(Sender, E)
                                      If E.KeyCode = Keys.Back Then OrdnerLaden(Directory.GetParent(Ordner)?.FullName)
                                  End Sub
        AddHandler Orte.SelectedIndexChanged, Sub()
                                                  If Orte.SelectedItems.Count = 1 Then OrdnerLaden(CStr(Orte.SelectedItems(0).Tag))
                                              End Sub
        AddHandler FilterWahl.SelectedIndexChanged, Sub() OrdnerLaden(Ordner, False)
        AddHandler OrdnerFeld.KeyDown, Sub(Sender, E)
                                           If E.KeyCode <> Keys.Enter Then Return
                                           E.SuppressKeyPress = True
                                           OrdnerLaden(OrdnerFeld.Text.Trim())
                                       End Sub
        OrteLaden()
        Dim Beginn = If(Directory.Exists(Startordner), Startordner, Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments))
        OrdnerLaden(If(Directory.Exists(Beginn), Beginn, Environment.CurrentDirectory))
        ActiveControl = Liste
    End Sub
    ' OneDrive-Konten, die im Explorer angehefteten Ordner, Standardordner und Laufwerke.
    Private Sub OrteLaden()
        Dim Bekannt As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Try
            Using Konten = Registry.CurrentUser.OpenSubKey("Software\Microsoft\OneDrive\Accounts")
                For Each Konto In If(Konten?.GetSubKeyNames(), Array.Empty(Of String)())
                    Using Reg = Konten.OpenSubKey(Konto)
                        OrtZu(Bekannt, TryCast(Reg?.GetValue("UserFolder"), String))
                    End Using
                Next
            End Using
        Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is SecurityException
            System.Diagnostics.Trace.TraceWarning("CNC26-Orte: " & Fehler.Message)
        End Try
        OrtZu(Bekannt, Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Desktop")
        OrtZu(Bekannt, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"), "Downloads")
        OrtZu(Bekannt, Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Dokumente")
        SchnellzugriffLaden(Bekannt)
        For Each Laufwerk In DriveInfo.GetDrives()
            Try
                If Not Laufwerk.IsReady Then Continue For
                Dim Titel = If(Laufwerk.VolumeLabel <> "", Laufwerk.VolumeLabel, "Datenträger")
                OrtZu(Bekannt, Laufwerk.Name, $"{Titel} ({Laufwerk.Name.TrimEnd("\"c)})")
            Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is UnauthorizedAccessException
                System.Diagnostics.Trace.TraceWarning("CNC26-Laufwerk: " & Fehler.Message)
            End Try
        Next
    End Sub
    Private Sub SchnellzugriffLaden(Bekannt As HashSet(Of String))
        Try
            Dim Shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"))
            Dim Bereich = CallByName(Shell, "NameSpace", CallType.Method, "shell:::{679f85cb-0220-4080-b29b-5540cc05aab6}")
            Dim Eintraege = CallByName(Bereich, "Items", CallType.Method)
            For Nr = 0 To CInt(CallByName(Eintraege, "Count", CallType.Get)) - 1
                Dim Eintrag = CallByName(Eintraege, "Item", CallType.Method, Nr)
                If CBool(CallByName(Eintrag, "IsFolder", CallType.Get)) Then OrtZu(Bekannt, CStr(CallByName(Eintrag, "Path", CallType.Get)))
            Next
        Catch Fehler As Exception
            System.Diagnostics.Trace.TraceWarning("CNC26-Schnellzugriff: " & Fehler.Message) ' Ohne Schnellzugriff bleiben die übrigen Orte.
        End Try
    End Sub
    Private Sub OrtZu(Bekannt As HashSet(Of String), Pfad As String, Optional Titel As String = "")
        If String.IsNullOrEmpty(Pfad) OrElse Not Directory.Exists(Pfad) OrElse Not Bekannt.Add(Pfad) Then Return
        If Titel = "" Then Titel = Path.GetFileName(Pfad.TrimEnd("\"c))
        Orte.Items.Add(New ListViewItem(Titel, Symbol(Pfad, True)) With {.Tag = Pfad, .ToolTipText = Pfad})
    End Sub
    ' Windows-Symbol; Dateien nur nach Endung, damit OneDrive nichts herunterlädt.
    Private Function Symbol(Pfad As String, IstOrdner As Boolean, Optional ByRef Typ As String = Nothing) As String
        Dim Schluessel = If(IstOrdner, If(Pfad.Length <= 3, Pfad, "Ordner"), "Datei" & Path.GetExtension(Pfad).ToLowerInvariant())
        Dim Info As New DateiInfo
        Dim Art = &H100UI Or &H1UI Or &H400UI Or If(IstOrdner AndAlso Pfad.Length <= 3, 0UI, &H10UI)
        SHGetFileInfo(Pfad, If(IstOrdner, &H10UI, &H80UI), Info, CUInt(Marshal.SizeOf(Of DateiInfo)()), Art)
        Typ = Info.TypName
        If Info.Handle <> IntPtr.Zero Then
            If Not Symbole.Images.ContainsKey(Schluessel) Then
                Using Zeichen = Icon.FromHandle(Info.Handle)
                    Symbole.Images.Add(Schluessel, Zeichen.ToBitmap())
                End Using
            End If
            DestroyIcon(Info.Handle)
        End If
        Return Schluessel
    End Function
    Private Sub ZurueckGehen()
        If Verlauf.Count = 0 Then Return
        OrdnerLaden(Verlauf.Pop(), False)
        BtnZurueck.Enabled = Verlauf.Count > 0
    End Sub
    Private Sub OrdnerLaden(Pfad As String, Optional Merken As Boolean = True)
        If String.IsNullOrWhiteSpace(Pfad) Then Return
        Try
            Dim Ziel As New DirectoryInfo(Pfad)
            Dim Unter = Ziel.EnumerateDirectories().Where(Function(D) (D.Attributes And (FileAttributes.Hidden Or FileAttributes.System)) = 0).ToList()
            Dim Alle = FilterWahl.SelectedIndex = 1
            Dim Dateien = Ziel.EnumerateFiles().Where(Function(F) (F.Attributes And (FileAttributes.Hidden Or FileAttributes.System)) = 0 AndAlso (Alle OrElse ProjektDatei.HatProjektendung(F.Name))).ToList()
            Dim Eintraege As New List(Of ListViewItem)
            Dim Alles As New List(Of FileSystemInfo)(Unter)
            Alles.AddRange(Dateien)
            Alles.Sort(AddressOf Vergleichen)
            If SortAb Then Alles.Reverse()
            For Each Eintrag In Alles
                Dim Datei = TryCast(Eintrag, FileInfo)
                Eintraege.Add(Zeile(Eintrag, Datei Is Nothing, If(Datei Is Nothing, "", $"{Math.Ceiling(Datei.Length / 1024.0):N0} KB")))
            Next
            If Merken AndAlso Ordner <> "" AndAlso Not String.Equals(Ordner, Ziel.FullName, StringComparison.OrdinalIgnoreCase) Then
                Verlauf.Push(Ordner) : BtnZurueck.Enabled = True
            End If
            Ordner = Ziel.FullName : OrdnerFeld.Text = Ordner : BtnAuf.Enabled = Ziel.Parent IsNot Nothing
            Liste.BeginUpdate()
            Try
                Liste.Items.Clear() : Liste.Items.AddRange(Eintraege.ToArray())
            Finally
                Liste.EndUpdate()
            End Try
            AuswahlNr += 1 : BtnOeffnen.Enabled = False : NameFeld.Text = ""
            Bild.Setzen(Nothing, If(Dateien.Any(Function(F) ProjektDatei.HatProjektendung(F.Name)), "Ein CNC26-Projekt auswählen.", "In diesem Ordner liegen keine CNC26-Projekte."))
        Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is ArgumentException OrElse TypeOf Fehler Is SecurityException
            Bild.Setzen(Nothing, "Ordner konnte nicht angezeigt werden." & vbCrLf & Fehler.Message)
        End Try
    End Sub
    ' Wie im Explorer: Ordner aufsteigend oben, absteigend unten; Namen mit Zahlen natürlich geordnet.
    Private Function Vergleichen(A As FileSystemInfo, B As FileSystemInfo) As Integer
        Dim DateiA = TryCast(A, FileInfo), DateiB = TryCast(B, FileInfo)
        If (DateiA Is Nothing) <> (DateiB Is Nothing) Then Return If(DateiA Is Nothing, -1, 1)
        Dim Wert = 0
        Select Case SortSpalte
            Case 1 : Wert = A.LastWriteTimeUtc.CompareTo(B.LastWriteTimeUtc)
            Case 2 : Wert = StrCmpLogicalW(A.Extension, B.Extension)
            Case 3 : If DateiA IsNot Nothing Then Wert = DateiA.Length.CompareTo(DateiB.Length)
        End Select
        Return If(Wert <> 0, Wert, StrCmpLogicalW(A.Name, B.Name))
    End Function
    Private Sub SortWaehlen(Spalte As Integer)
        Dim Gewaehlt = If(Liste.SelectedItems.Count = 1, Liste.SelectedItems(0).Text, "")
        SortAb = If(Spalte = SortSpalte, Not SortAb, Spalte = 1 OrElse Spalte = 3)   ' Datum und Größe zuerst absteigend.
        SortSpalte = Spalte
        Using Reg = Microsoft.Win32.Registry.CurrentUser.CreateSubKey("Software\Bork\CNC26\Dateidialoge")
            Reg.SetValue("Sortierung", $"{SortSpalte};{SortAb}")
        End Using
        OrdnerLaden(Ordner, False)
        SortPfeil()
        For Each Eintrag As ListViewItem In Liste.Items
            If Eintrag.Text <> Gewaehlt Then Continue For
            Eintrag.Selected = True : Eintrag.EnsureVisible()
            Exit For
        Next
    End Sub
    Private Sub SortLesen()
        Using Reg = Microsoft.Win32.Registry.CurrentUser.OpenSubKey("Software\Bork\CNC26\Dateidialoge")
            Dim Teile = If(TryCast(Reg?.GetValue("Sortierung"), String), "").Split(";"c)
            Dim Spalte As Integer, Ab As Boolean
            If Teile.Length = 2 AndAlso Integer.TryParse(Teile(0), Spalte) AndAlso Boolean.TryParse(Teile(1), Ab) AndAlso Spalte >= 0 AndAlso Spalte <= 3 Then
                SortSpalte = Spalte : SortAb = Ab
            End If
        End Using
    End Sub
    ' Kleiner Pfeil im Spaltenkopf wie im Explorer.
    Private Sub SortPfeil()
        If Not Liste.IsHandleCreated Then Return
        Dim Kopf = SendMessage(Liste.Handle, &H101F, IntPtr.Zero, IntPtr.Zero)
        For Nr = 0 To Liste.Columns.Count - 1
            Dim Feld As New KopfInfo With {.Maske = 4UI}
            SendMessage(Kopf, &H120B, New IntPtr(Nr), Feld)
            Feld.Format = Feld.Format And Not &H600
            If Nr = SortSpalte Then Feld.Format = Feld.Format Or If(SortAb, &H200, &H400)
            SendMessage(Kopf, &H120C, New IntPtr(Nr), Feld)
        Next
    End Sub
    <StructLayout(LayoutKind.Sequential)>
    Private Structure KopfInfo
        Public Maske As UInteger
        Public Breite As Integer
        Public Text As IntPtr
        Public Bild As IntPtr
        Public TextMax As Integer
        Public Format As Integer
        Public Wert As IntPtr
        Public BildNr As Integer
        Public Folge As Integer
        Public Art As UInteger
        Public Filter As IntPtr
        Public Zustand As UInteger
    End Structure
    <DllImport("shlwapi.dll", CharSet:=CharSet.Unicode)>
    Private Shared Function StrCmpLogicalW(A As String, B As String) As Integer
    End Function
    <DllImport("user32.dll", CharSet:=CharSet.Unicode)>
    Private Shared Function SendMessage(Handle As IntPtr, Meldung As Integer, W As IntPtr, L As IntPtr) As IntPtr
    End Function
    <DllImport("user32.dll", CharSet:=CharSet.Unicode)>
    Private Shared Function SendMessage(Handle As IntPtr, Meldung As Integer, W As IntPtr, ByRef L As KopfInfo) As IntPtr
    End Function
    Private Function Zeile(Eintrag As FileSystemInfo, IstOrdner As Boolean, Groesse As String) As ListViewItem
        Dim Typ As String = Nothing
        Dim Zeichen = Symbol(Eintrag.FullName, IstOrdner, Typ)
        If Not IstOrdner AndAlso ProjektDatei.HatProjektendung(Eintrag.Name) Then Typ = "CNC26-Projekt"
        Return New ListViewItem({Eintrag.Name, Eintrag.LastWriteTime.ToString("dd.MM.yyyy HH:mm"), Typ, Groesse}) With {.ImageKey = Zeichen, .Tag = Eintrag}
    End Function
    Private Function Auswahl() As FileSystemInfo
        Return If(Liste.SelectedItems.Count = 1, TryCast(Liste.SelectedItems(0).Tag, FileSystemInfo), Nothing)
    End Function
    Private Sub AuswahlOeffnen(Sender As Object, E As EventArgs)
        Dim Eintrag = Auswahl()
        If TypeOf Eintrag Is DirectoryInfo Then
            OrdnerLaden(Eintrag.FullName)
        ElseIf TypeOf Eintrag Is FileInfo AndAlso ProjektDatei.HatProjektendung(Eintrag.Name) Then
            DateiPfad = Eintrag.FullName : DialogResult = DialogResult.OK
        End If
    End Sub
    Private Async Sub AuswahlNeu(Sender As Object, E As EventArgs)
        AuswahlNr += 1
        Dim Nummer = AuswahlNr, Datei = TryCast(Auswahl(), FileInfo)
        Dim IstProjekt = Datei IsNot Nothing AndAlso ProjektDatei.HatProjektendung(Datei.Name)
        BtnOeffnen.Enabled = IstProjekt OrElse TypeOf Auswahl() Is DirectoryInfo
        NameFeld.Text = If(Datei Is Nothing, "", Datei.Name)
        If Not IstProjekt Then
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
    <StructLayout(LayoutKind.Sequential, CharSet:=CharSet.Unicode)>
    Private Structure DateiInfo
        Public Handle As IntPtr
        Public Nummer As Integer
        Public Attribute As UInteger
        <MarshalAs(UnmanagedType.ByValTStr, SizeConst:=260)> Public AnzeigeName As String
        <MarshalAs(UnmanagedType.ByValTStr, SizeConst:=80)> Public TypName As String
    End Structure
    <DllImport("shell32.dll", CharSet:=CharSet.Unicode)>
    Private Shared Function SHGetFileInfo(Pfad As String, Attribute As UInteger, ByRef Info As DateiInfo, Groesse As UInteger, Art As UInteger) As IntPtr
    End Function
    <DllImport("user32.dll")>
    Private Shared Function DestroyIcon(Handle As IntPtr) As Boolean
    End Function
    <DllImport("uxtheme.dll", CharSet:=CharSet.Unicode)>
    Private Shared Function SetWindowTheme(Handle As IntPtr, Name As String, Liste As String) As Integer
    End Function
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
