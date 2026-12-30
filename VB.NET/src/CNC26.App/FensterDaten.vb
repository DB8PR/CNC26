Imports Microsoft.Win32
Imports System.Text.Json
' Fensterzustand pro Form im eigenen CNC26-Registry-Zweig halten.
Public NotInheritable Class FensterDaten
    Public Const REG_PFAD As String = "Software\Bork\CNC26\Fenster"
    Friend Shared Property Zweig As String = REG_PFAD                                            ' Prüfprogramme nutzen einen eigenen Zweig.
    Private Sub New()
    End Sub
    Public Class LageDaten
        Public Property Links As Integer
        Public Property Oben As Integer
        Public Property Breite As Integer
        Public Property Hoehe As Integer
        Public Property Maximiert As Boolean
    End Class
    Public Shared Sub Laden(Fenster As Form)
        Using Reg As RegistryKey = Registry.CurrentUser.OpenSubKey(Zweig)
            Dim Inhalt As String = TryCast(Reg?.GetValue(If(Fenster.Name = "", Fenster.GetType().Name, Fenster.Name)), String)
            If String.IsNullOrWhiteSpace(Inhalt) Then Return
            Dim Lage As LageDaten = JsonSerializer.Deserialize(Of LageDaten)(Inhalt)
            If Lage Is Nothing OrElse Lage.Breite < Fenster.MinimumSize.Width OrElse Lage.Hoehe < Fenster.MinimumSize.Height Then Return
            Dim Bereich As New Rectangle(Lage.Links, Lage.Oben, Lage.Breite, Lage.Hoehe)
            ' Titelleiste muss erreichbar bleiben, auch nach Entfernen eines Monitors.
            Dim Titel As New Rectangle(Bereich.Left, Bereich.Top, Bereich.Width, SystemInformation.CaptionHeight + 12)
            Dim Sichtbar As Boolean = Screen.AllScreens.Any(Function(Bildschirm) Rectangle.Intersect(Bildschirm.WorkingArea, Titel).Width >= 100 AndAlso Rectangle.Intersect(Bildschirm.WorkingArea, Titel).Height >= 20)
            If Not Sichtbar Then Return
            Fenster.StartPosition = FormStartPosition.Manual
            Fenster.Bounds = Bereich
            If Lage.Maximiert Then Fenster.WindowState = FormWindowState.Maximized
        End Using
    End Sub
    Public Shared Sub Speichern(Fenster As Form)
        Dim Bereich As Rectangle = If(Fenster.WindowState = FormWindowState.Normal, Fenster.Bounds, Fenster.RestoreBounds)
        If Bereich.Width <= 0 OrElse Bereich.Height <= 0 Then Return
        Dim Lage As New LageDaten With {.Links = Bereich.Left, .Oben = Bereich.Top, .Breite = Bereich.Width, .Hoehe = Bereich.Height, .Maximiert = Fenster.WindowState = FormWindowState.Maximized}
        Using Reg As RegistryKey = Registry.CurrentUser.CreateSubKey(Zweig)
            Reg.SetValue(If(Fenster.Name = "", Fenster.GetType().Name, Fenster.Name), JsonSerializer.Serialize(Lage), RegistryValueKind.String)        ' Normale Fenstergröße auch bei maximiertem Fenster erhalten.
        End Using
    End Sub
End Class
