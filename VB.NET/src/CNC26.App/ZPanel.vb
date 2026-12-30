Imports CNC26.Core
Imports Microsoft.Win32
Imports System.Text.Json
' Werkstückbezogene Z-Abstände; Laden einer Datei löst niemals eine Bewegung aus.
Partial Public Class EinstPanel
    Public Event ZNeu(Werte As ZWerte, HoeheGeaendert As Boolean)
    Friend ReadOnly ZLeiste As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .AutoSize = True, .WrapContents = False}
    Private ReadOnly ZTiefe As New NumericUpDown With {.Minimum = -ZWerte.AbstandMax, .Maximum = 0, .DecimalPlaces = 1, .Increment = 0.1D, .Width = 80, .AccessibleName = "Eintauchen in mm"}
    Private ReadOnly ZHoehe As New NumericUpDown With {.Minimum = 0.1D, .Maximum = ZWerte.AbstandMax, .DecimalPlaces = 1, .Increment = 0.1D, .Width = 80, .AccessibleName = "Überfahrt in mm"}
    Private ZGrund As New ZWerte()
    Private ZBindet As Boolean
    Private Sub ZLeisteBauen()
        Dim Tabelle As New TableLayoutPanel With {.AutoSize = True, .ColumnCount = 2, .Margin = New Padding(0)}
        For Each Zeile In {("Eintauchen (mm)", ZTiefe), ("Überfahrt (mm)", ZHoehe)}
            Tabelle.Controls.Add(New Label With {.Text = Zeile.Item1, .AutoSize = True, .Anchor = AnchorStyles.Left, .Margin = New Padding(6, 3, 16, 3)})
            Zeile.Item2.Anchor = AnchorStyles.Left : Zeile.Item2.Margin = New Padding(0, 4, 3, 4)
            PfeilRelief.Plastisch(Zeile.Item2)
            Tabelle.Controls.Add(Zeile.Item2)
        Next
        ZLeiste.Controls.Add(Tabelle)
        ZLeiste.SetFlowBreak(Tabelle, True)
        AddHandler ZTiefe.ValueChanged, AddressOf ZGeaendert
        AddHandler ZHoehe.ValueChanged, AddressOf ZGeaendert
    End Sub
    Private Sub ZGrundLaden()
        Try
            Using Reg = Registry.CurrentUser.OpenSubKey(RegFahrt)
                Dim Json = TryCast(Reg?.GetValue("ZWerte"), String)
                If Json IsNot Nothing Then
                    Dim Werte = JsonSerializer.Deserialize(Of ZWerte)(Json)
                    If Werte IsNot Nothing AndAlso Werte.Gueltig() Then ZGrund = Werte
                End If
                If Json Is Nothing AndAlso GrundPfad = GrundDaten.Dateipfad Then ZGrundSpeichern()
            End Using
        Catch Fehler As Exception When TypeOf Fehler Is IO.IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is System.Security.SecurityException OrElse TypeOf Fehler Is JsonException
            Meldung.Text = "Z-Grundwerte: " & Fehler.Message
        End Try
        ProjektZSetzen(Nothing)
    End Sub
    Private Sub ZGrundSpeichern()
        Using Reg = Registry.CurrentUser.CreateSubKey(RegFahrt)
            Reg.SetValue("ZWerte", JsonSerializer.Serialize(ZGrund), RegistryValueKind.String)
        End Using
    End Sub
    Public Sub ProjektZSetzen(Werte As ZWerte)
        Werte = If(Werte, ZGrund)
        If Not Werte.Gueltig() Then Throw New ArgumentException("Ungültige Z-Werte.")
        ZBindet = True
        Try
            ZTiefe.Value = Werte.Eintauchen : ZHoehe.Value = Werte.Ueberfahrt
        Finally
            ZBindet = False
        End Try
    End Sub
    Public Function ZLesen() As ZWerte
        Return New ZWerte With {.Eintauchen = ZTiefe.Value, .Ueberfahrt = ZHoehe.Value}
    End Function
    Private Sub ZGeaendert(Sender As Object, E As EventArgs)
        If ZBindet Then Return
        If Sender Is ZHoehe Then ZGrund.Ueberfahrt = ZHoehe.Value Else ZGrund.Eintauchen = ZTiefe.Value
        Try
            ZGrundSpeichern()
        Catch Fehler As Exception When TypeOf Fehler Is IO.IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is System.Security.SecurityException
            Meldung.Text = "Z-Grundwerte NICHT gespeichert: " & Fehler.Message
            RaiseEvent SpeicherHinweis(Meldung.Text)
        End Try
        RaiseEvent ZNeu(ZLesen(), Sender Is ZHoehe)
    End Sub
End Class
