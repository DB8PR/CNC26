Friend Module Program
    <STAThread()>
    Friend Sub Main(Argumente As String())
        Application.SetHighDpiMode(HighDpiMode.SystemAware)
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)
        Using Sperre As New Threading.Mutex(False, "Local\CNC26.App")
            Dim Frei As Boolean
            Try
                Frei = Sperre.WaitOne(0)
            Catch Fehler As Threading.AbandonedMutexException
                Frei = True                                                                        ' Der frühere Start wurde hart beendet.
            End Try
            If Not Frei Then SchonOffen() : Return
            Try
                Application.Run(New Form1)
            Finally
                Sperre.ReleaseMutex()
            End Try
        End Using
    End Sub
    ' Zweiter Start: melden, das laufende Fenster nach vorn holen und beenden.
    Private Sub SchonOffen()
        MessageBox.Show("CNC26 läuft bereits. Der zweite Start wird abgebrochen.", "CNC26", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Using Eigen = Process.GetCurrentProcess()
            For Each Anderer In Process.GetProcessesByName(Eigen.ProcessName)
                Using Anderer
                    If Anderer.Id = Eigen.Id OrElse Anderer.MainWindowHandle = IntPtr.Zero Then Continue For
                    If IsIconic(Anderer.MainWindowHandle) Then ShowWindow(Anderer.MainWindowHandle, 9)   ' 9 = wiederherstellen.
                    SetForegroundWindow(Anderer.MainWindowHandle)
                End Using
            Next
        End Using
    End Sub
    Private Declare Function SetForegroundWindow Lib "user32.dll" (Fenster As IntPtr) As Boolean
    Private Declare Function ShowWindow Lib "user32.dll" (Fenster As IntPtr, Art As Integer) As Boolean
    Private Declare Function IsIconic Lib "user32.dll" (Fenster As IntPtr) As Boolean
End Module
