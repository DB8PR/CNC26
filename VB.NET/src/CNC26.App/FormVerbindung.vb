Imports System.Threading.Tasks
' Automatisch suchen; der Benutzer wählt ausschließlich bereits erkannte Maschinen.
Public NotInheritable Class FormVerbindung
    Inherits Form
    Private ReadOnly Verbindung As MaschinenVerb
    Private ReadOnly PortSuche As Func(Of String())
    Private ReadOnly Merken As Action(Of GerFund)
    Private ReadOnly Baud As Integer
    Private ReadOnly GerWahl As New ComboBox With {.Dock = DockStyle.Fill, .DropDownStyle = ComboBoxStyle.DropDownList, .DropDownWidth = 760}
    Private ReadOnly Status As New Label With {.Dock = DockStyle.Fill, .AutoSize = True}
    Private ReadOnly GerDaten As New Label With {.Dock = DockStyle.Fill, .AutoSize = True}
    Private ReadOnly BtnSuchen As New Button With {.Text = "Erneut suchen", .AutoSize = True}
    Private ReadOnly Funde As List(Of GerFund)
    Private Beschaeftigt As Boolean
    Private SchliessenWunsch As Boolean
    Public Sub New(Manager As MaschinenVerb, Baudrate As Integer, Optional Vorhanden As List(Of GerFund) = Nothing, Optional Suche As Func(Of String()) = Nothing, Optional Speichern As Action(Of GerFund) = Nothing)
        Verbindung = Manager : Baud = Baudrate : Funde = Vorhanden
        PortSuche = If(Suche, New Func(Of String())(AddressOf IO.Ports.SerialPort.GetPortNames))
        Merken = If(Speichern, New Action(Of GerFund)(AddressOf VerbZuordnung.Speichern))
        Text = "CNC26 – Maschine auswählen"
        StartPosition = FormStartPosition.CenterParent
        Size = New Size(760, 270) : MinimumSize = New Size(620, 270)
        MinimizeBox = False : ShowInTaskbar = False
        Dim Aufbau As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 5, .Padding = New Padding(16)}
        For Each Hoehe In {26, 36, 32}
            Aufbau.RowStyles.Add(New RowStyle(SizeType.Absolute, Hoehe))
        Next
        Aufbau.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        Aufbau.RowStyles.Add(New RowStyle(SizeType.Absolute, 38))
        Aufbau.Controls.Add(New Label With {.Text = "Gefundene Maschinen – Auswahl verbindet und speichert die Zuordnung:", .AutoSize = True}, 0, 0)
        Aufbau.Controls.Add(GerWahl, 0, 1)
        Aufbau.Controls.Add(Status, 0, 2)
        Aufbau.Controls.Add(GerDaten, 0, 3)
        Dim Tasten As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.RightToLeft}
        Dim BtnEnde As New Button With {.Text = "Schließen", .AutoSize = True}
        AddHandler BtnEnde.Click, Sub() Close()
        Tasten.Controls.AddRange({BtnEnde, BtnSuchen})
        Aufbau.Controls.Add(Tasten, 0, 4)
        Controls.Add(Aufbau)
        AddHandler BtnSuchen.Click, Async Sub() Await Suchen()
        AddHandler GerWahl.SelectionChangeCommitted, AddressOf Auswaehlen
        AddHandler Shown, Async Sub()
                              If Funde Is Nothing Then
                                  Await Suchen()
                              Else
                                  FundeAnzeigen(Funde)
                              End If
                          End Sub
        AddHandler FormClosing, Sub(Sender, Ereignis)
                                    If Not Beschaeftigt Then Return
                                    Ereignis.Cancel = True : SchliessenWunsch = True
                                    Verbindung.Abbrechen()
                                End Sub
    End Sub
    Private Async Function Suchen() As Task
        Beschaeftigt = True : Bedienung() : Status.Text = "Maschinen werden gesucht …"
        Try
            Dim Ports = Await Task.Run(PortSuche)
            Dim Ergebnis = Await Verbindung.SuchenMitAltAsync(Ports, Baud)
            FundeAnzeigen(Ergebnis)
        Catch Fehler As Exception
            Status.Text = "Suche nicht möglich: " & Fehler.Message
        Finally
            Beschaeftigt = False : Bedienung()
            If SchliessenWunsch Then Close()
        End Try
    End Function
    Private Sub FundeAnzeigen(Ergebnis As List(Of GerFund))
        GerWahl.Items.Clear()
        For Each Fund In Ergebnis
            GerWahl.Items.Add(Fund)
            If Verbindung.IstVerbunden AndAlso Fund.Port = Verbindung.Port Then GerWahl.SelectedItem = Fund
        Next
        Status.Text = If(Ergebnis.Count = 0, "Keine CNC26-Maschine gefunden.", "Maschine aus der Liste auswählen.")
        DatenAnzeigen()
        If Ergebnis.Count > 0 AndAlso Not Verbindung.IstVerbunden AndAlso Not SchliessenWunsch Then GerWahl.DroppedDown = True
    End Sub
    Private Async Sub Auswaehlen(Sender As Object, Ereignis As EventArgs)
        Dim Fund = TryCast(GerWahl.SelectedItem, GerFund)
        If Fund Is Nothing Then Return
        Beschaeftigt = True : Bedienung()
        Try
            If Not Await Verbindung.AuswaehlenAsync(Fund) Then
                Status.Text = "Bitte erneut suchen."
                Return
            End If
            Merken(Fund)
            DatenAnzeigen()
        Catch Fehler As Exception
            Status.Text = "Auswahl konnte nicht gespeichert werden: " & Fehler.Message
        Finally
            Beschaeftigt = False : Bedienung()
            If SchliessenWunsch Then Close()
        End Try
    End Sub
    Private Sub DatenAnzeigen()
        GerDaten.Text = ""
        If Not Verbindung.IstVerbunden Then Return
        Dim Ger = Verbindung.Kennung
        Status.Text = "Verbunden: " & Verbindung.Port
        GerDaten.Text = $"Typ: {Ger.Typ}    Model: {Ger.Model}" & vbCrLf & $"Hersteller: {Ger.Hersteller}    Firmware: {Ger.Firmware}"
    End Sub
    Private Sub Bedienung()
        GerWahl.Enabled = Not Beschaeftigt
        BtnSuchen.Enabled = Not Beschaeftigt
    End Sub
End Class
