' Kostenlose Bedienhilfe mit durchsuchbaren, redaktionell hinterlegten Fragen und Antworten.
Public Class FormHilfe
    Inherits Form
    Private ReadOnly Suche As New HilfeSuche()
    Private ReadOnly Frage As New TextBox With {.Dock = DockStyle.Fill, .PlaceholderText = "Deine Frage, z. B. Warum wird meine Fräsfolge geändert?"}
    Private ReadOnly Themen As New ListBox With {.Dock = DockStyle.Fill, .IntegralHeight = False, .HorizontalScrollbar = True}
    Private ReadOnly Antwort As New RichTextBox With {.Dock = DockStyle.Fill, .ReadOnly = True, .BackColor = SystemColors.Window, .DetectUrls = False, .Font = New Font("Segoe UI", 11)}
    Private ReadOnly Stand As New Label With {.Dock = DockStyle.Fill, .AutoEllipsis = True}
    Public Sub New()
        Name = "CNC26_Hilfe" : Text = "CNC26 – Fragen und Antworten"
        Icon = New Icon(GetType(FormHilfe).Assembly.GetManifestResourceStream("CNC26.HilfeSymbol"))
        Size = New Size(1000, 670) : MinimumSize = New Size(780, 500)
        StartPosition = FormStartPosition.CenterParent
        Dim Aufbau As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 4, .Padding = New Padding(10)}
        Aufbau.RowStyles.Add(New RowStyle(SizeType.Absolute, 35))
        Aufbau.RowStyles.Add(New RowStyle(SizeType.Absolute, 38))
        Aufbau.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        Aufbau.RowStyles.Add(New RowStyle(SizeType.Absolute, 28))
        Aufbau.Controls.Add(New Label With {.Text = "Kostenlose Hilfe aus den CNC26-Bedienfällen. Frage eingeben oder links ein Thema wählen.", .Dock = DockStyle.Fill}, 0, 0)
        Dim Eingabe As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 3, .RowCount = 1}
        Eingabe.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        Eingabe.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 95))
        Eingabe.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 110))
        Dim Suchen As New Button With {.Text = "Suchen", .Dock = DockStyle.Fill}
        Dim Alle As New Button With {.Text = "Alle Themen", .Dock = DockStyle.Fill}
        Eingabe.Controls.Add(Frage, 0, 0) : Eingabe.Controls.Add(Suchen, 1, 0) : Eingabe.Controls.Add(Alle, 2, 0)
        Aufbau.Controls.Add(Eingabe, 0, 1)
        Dim Inhalt As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 1}
        Inhalt.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 34))
        Inhalt.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 66))
        Inhalt.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        Inhalt.Controls.Add(Themen, 0, 0) : Inhalt.Controls.Add(Antwort, 1, 0)
        Aufbau.Controls.Add(Inhalt, 0, 2) : Aufbau.Controls.Add(Stand, 0, 3)
        Controls.Add(Aufbau)
        AddHandler Suchen.Click, Sub() AntwortenSuchen()
        AddHandler Alle.Click, Sub()
                                  Frage.Clear() : AntwortenSuchen()
                              End Sub
        AddHandler Themen.SelectedIndexChanged, Sub() AntwortZeigen()
        AcceptButton = Suchen
        AntwortenSuchen()
    End Sub
    Private Sub AntwortenSuchen()
        Themen.BeginUpdate()
        Try
            Themen.Items.Clear()
            For Each T In Suche.Suchen(Frage.Text)
                Themen.Items.Add(T)
            Next
        Finally
            Themen.EndUpdate()
        End Try
        Stand.Text = $"{Themen.Items.Count} Themen · {Suche.Hinweis}"
        If Themen.Items.Count > 0 Then
            Themen.SelectedIndex = 0
        Else
            Antwort.Text = "Dazu ist noch keine passende Antwort hinterlegt." & vbCrLf & vbCrLf & "Versuche ein Stichwort wie Fräsfolge, Haltesteg, Raster, Speichern oder Gruppe. Mit Alle Themen kannst du die vorhandenen Erklärungen durchsuchen." & vbCrLf & vbCrLf & "Diese Hilfe durchsucht gespeicherte Texte. Sie erzeugt keine KI-Antworten."
        End If
    End Sub
    Private Sub AntwortZeigen()
        Dim T = TryCast(Themen.SelectedItem, HilfeText)
        If T IsNot Nothing Then Antwort.Text = T.Titel & vbCrLf & vbCrLf & T.Antwort
    End Sub
End Class
Partial Public Class Form1
    Private HilfeFenster As FormHilfe
    Private Sub HilfeOeffnen()
        If HilfeFenster Is Nothing OrElse HilfeFenster.IsDisposed Then HilfeFenster = New FormHilfe()
        If Not HilfeFenster.Visible Then HilfeFenster.Show(Me)
        If HilfeFenster.WindowState = FormWindowState.Minimized Then HilfeFenster.WindowState = FormWindowState.Normal
        HilfeFenster.Activate()
    End Sub
End Class
