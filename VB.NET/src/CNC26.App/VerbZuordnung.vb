Imports Microsoft.Win32
' Die bestätigte Maschine merken; eine Firmwareänderung hebt die Zuordnung nicht auf.
Public NotInheritable Class VerbZuordnung
    Private Const RegPfad As String = "Software\Bork\CNC26\Verbindung"
    Public Property Port As String = ""
    Public Property Baudrate As Integer = GerProtokoll.StdBaud
    Public Property Typ As String = ""
    Public Property Model As String = ""
    Public Property Hersteller As String = ""
    Public Shared Function Laden() As VerbZuordnung
        Using Reg = Registry.CurrentUser.OpenSubKey(RegPfad)
            If Reg Is Nothing Then Return Nothing
            Dim Wert As New VerbZuordnung With {.Port = CStr(Reg.GetValue("Port", "")), .Typ = CStr(Reg.GetValue("Typ", "")), .Model = CStr(Reg.GetValue("Model", "")), .Hersteller = CStr(Reg.GetValue("Hersteller", ""))}
            Dim Baud As Integer
            If Integer.TryParse(Convert.ToString(Reg.GetValue("Baudrate", GerProtokoll.StdBaud)), Baud) AndAlso Baud > 0 Then Wert.Baudrate = Baud
            Return Wert
        End Using
    End Function
    Public Shared Sub Speichern(Fund As GerFund)
        Using Reg = Registry.CurrentUser.CreateSubKey(RegPfad)
            Reg.SetValue("Port", Fund.Port)
            Reg.SetValue("Baudrate", Fund.Baudrate, RegistryValueKind.DWord)
            Reg.SetValue("Typ", Fund.Kennung.Typ)
            Reg.SetValue("Model", Fund.Kennung.Model)
            Reg.SetValue("Hersteller", Fund.Kennung.Hersteller)
        End Using
    End Sub
    Public Function Finden(Funde As IEnumerable(Of GerFund)) As GerFund
        Dim Passend = Funde.Where(Function(Fund) String.Equals(Fund.Kennung.Typ, Typ, StringComparison.OrdinalIgnoreCase) AndAlso String.Equals(Fund.Kennung.Model, Model, StringComparison.Ordinal) AndAlso String.Equals(Fund.Kennung.Hersteller, Hersteller, StringComparison.Ordinal)).ToList()
        Dim Direkt = Passend.Find(Function(Fund) String.Equals(Fund.Port, Port, StringComparison.OrdinalIgnoreCase))
        If Direkt IsNot Nothing Then Return Direkt
        Return If(Passend.Count = 1, Passend(0), Nothing)                                              ' Nach COM-Wechsel nur bei eindeutiger Gerätezuordnung automatisch verbinden.
    End Function
End Class
