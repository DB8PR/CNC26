Imports Microsoft.Win32
Imports System.IO
Imports System.Security
' Jeder Dateidialog merkt seinen zuletzt bestätigten Ordner.
Friend NotInheritable Class DateiDialogDaten
    Private Const RegPfad As String = "Software\Bork\CNC26\Dateidialoge"
    Private Sub New()
    End Sub
    Public Shared Sub OrdnerSetzen(Dialog As FileDialog, Name As String, Ersatz As String)
        Dialog.InitialDirectory = OrdnerLesen(Name, Ersatz)
    End Sub
    Public Shared Function OrdnerLesen(Name As String, Ersatz As String) As String
        Dim Ordner As String = ""
        Try
            Using Reg = Registry.CurrentUser.OpenSubKey(RegPfad)
                Ordner = TryCast(Reg?.GetValue(Name), String)
            End Using
        Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is SecurityException
            System.Diagnostics.Trace.TraceWarning("CNC26-Dateidialog: " & Fehler.Message)
        End Try
        Return If(Directory.Exists(Ordner), Ordner, If(Directory.Exists(Ersatz), Ersatz, ""))
    End Function
    Public Shared Sub OrdnerMerken(Dialog As FileDialog, Name As String)
        OrdnerMerken(Name, Path.GetDirectoryName(Dialog.FileName))
    End Sub
    Public Shared Sub OrdnerMerken(Name As String, Ordner As String)
        If Not Directory.Exists(Ordner) Then Return
        Try
            Using Reg = Registry.CurrentUser.CreateSubKey(RegPfad)
                Reg.SetValue(Name, Ordner, RegistryValueKind.String)
            End Using
        Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is SecurityException
            System.Diagnostics.Trace.TraceWarning("CNC26-Dateidialog: " & Fehler.Message)
        End Try
    End Sub
End Class
