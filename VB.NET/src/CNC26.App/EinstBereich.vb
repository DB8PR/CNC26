Imports System.Globalization
Imports System.IO
Imports System.Text.Json
Imports Microsoft.Win32
Partial Public Class EinstPanel
    Private NotInheritable Class BereichMessung
        Public Property Typ As String
        Public Property Modell As String
        Public Property Hersteller As String
        Public Property X As Integer
        Public Property Y As Integer
    End Class
    Friend ReadOnly BereichKnopfleiste As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .AutoSize = True, .WrapContents = False}
    Private ReadOnly TxtMesswerte As New Label With {.Text = "X/Y-Verfahrbereich noch nicht gemessen.", .AutoSize = True, .Margin = New Padding(6, 3, 3, 3)}
    Private BereichFelder As PropertyGrid
    Private ReadOnly TxtMessstand As New Label With {.AutoSize = True, .Margin = New Padding(6, 3, 3, 8)}
    Private Function BereichLeisteBauen() As Control
        Dim Kopf As New TableLayoutPanel With {.Dock = DockStyle.Top, .AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink, .ColumnCount = 1, .RowCount = 3}
        Kopf.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        Kopf.Controls.Add(BereichKnopfleiste, 0, 0)
        Kopf.Controls.Add(TxtMesswerte, 0, 1)
        Kopf.Controls.Add(TxtMessstand, 0, 2)
        Return Kopf
    End Function
    Friend Sub MessstandAnzeigen(Text As String)
        TxtMessstand.Text = Text
    End Sub
    Private BereichPort As String = ""
    Private BereichGeraet As GerKennung
    Private BereichWerte As BereichMessung
    Private Function BereichRegPfad() As String
        Return RegFahrt & "\Verfahrbereich\" & BereichPort.ToUpperInvariant()
    End Function
    Friend Sub LetztenMessbereichLaden()
        Try
            Dim Zuordnung = VerbZuordnung.Laden()
            If Zuordnung Is Nothing OrElse Zuordnung.Port = "" Then Return
            BereichPort = Zuordnung.Port
            BereichWerte = MessbereichLesen(Zuordnung.Typ, Zuordnung.Model, Zuordnung.Hersteller)
        Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is System.Security.SecurityException OrElse TypeOf Fehler Is InvalidCastException
            RaiseEvent SpeicherHinweis("Letzter Verfahrbereich konnte nicht geladen werden: " & Fehler.Message)
        End Try
    End Sub
    Friend Sub MessbereichBinden(Port As String, Ger As GerKennung)
        If BereichGeraet Is Ger AndAlso (Ger Is Nothing OrElse BereichPort = Port) Then Return
        BereichGeraet = Ger
        If Ger IsNot Nothing Then
            BereichPort = Port
            MessstandAnzeigen("")
            BereichWerte = If(Port = "", Nothing, MessbereichLesen(Ger.Typ, Ger.Model, Ger.Hersteller))
        End If
        RahmenMelden()
    End Sub
    Private Function MessbereichLesen(Typ As String, Modell As String, Hersteller As String) As BereichMessung
        Try
            Using Reg = Registry.CurrentUser.OpenSubKey(BereichRegPfad())
                Dim Text = TryCast(Reg?.GetValue("XY"), String)
                Dim Wert = If(Text Is Nothing, Nothing, JsonSerializer.Deserialize(Of BereichMessung)(Text))
                If Wert IsNot Nothing AndAlso Wert.X > 0 AndAlso Wert.Y > 0 AndAlso Wert.Typ = Typ AndAlso Wert.Modell = Modell AndAlso Wert.Hersteller = Hersteller Then Return Wert
            End Using
        Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is UnauthorizedAccessException OrElse TypeOf Fehler Is System.Security.SecurityException OrElse TypeOf Fehler Is JsonException
            RaiseEvent SpeicherHinweis("Verfahrbereich konnte nicht geladen werden: " & Fehler.Message)
        End Try
        Return Nothing
    End Function
    Friend Sub MessbereichZuruecksetzen()
        If BereichGeraet Is Nothing OrElse BereichPort = "" Then Throw New InvalidOperationException("Maschine ist getrennt.")
        Using Reg = Registry.CurrentUser.OpenSubKey(BereichRegPfad(), writable:=True)
            Reg?.DeleteValue("XY", throwOnMissingValue:=False)
        End Using
        BereichWerte = Nothing
        RahmenMelden()
    End Sub
    Friend Function MessbereichSpeichern(X As Integer, Y As Integer) As String
        If BereichGeraet Is Nothing OrElse BereichPort = "" Then Throw New InvalidOperationException("Maschine ist getrennt.")
        If X <= 0 OrElse Y <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(X), "Beide Verfahrwege müssen positiv sein.")
        Dim Wert As New BereichMessung With {.Typ = BereichGeraet.Typ, .Modell = BereichGeraet.Model, .Hersteller = BereichGeraet.Hersteller, .X = X, .Y = Y}
        Using Reg = Registry.CurrentUser.CreateSubKey(BereichRegPfad())
            Reg.SetValue("XY", JsonSerializer.Serialize(Wert), RegistryValueKind.String)
        End Using
        BereichWerte = Wert
        RahmenMelden()
        Dim Masse = MessbereichMm()
        If Not Masse.HasValue Then Return "Nutzfläche in mm benötigt gültige Schritte/mm für X und Y."
        Return String.Format(CultureInfo.CurrentCulture, "Nutzfläche X {0:0.###} mm · Y {1:0.###} mm.", Masse.Value.X, Masse.Value.Y)
    End Function
    Private Function MessbereichMm() As (X As Double, Y As Double)?
        If BereichWerte Is Nothing OrElse Daten.SchritteX <= 0 OrElse Daten.SchritteY <= 0 Then Return Nothing
        Dim X = BereichWerte.X / Daten.SchritteX, Y = BereichWerte.Y / Daten.SchritteY
        If Not Double.IsFinite(X) OrElse Not Double.IsFinite(Y) OrElse X < 1 OrElse X > 10000 OrElse Y < 1 OrElse Y > 10000 Then Return Nothing
        Return (X, Y)
    End Function
    Friend Function WerkzeugWege() As (Hub As Double, Absenkung As Double)
        Return (Daten.WerkzeugHub, Daten.WerkzeugAbsenkung)
    End Function
    Private Sub RahmenMelden()
        Dim Masse = MessbereichMm()
        If BereichWerte Is Nothing Then
            TxtMesswerte.Text = "X/Y-Verfahrbereich noch nicht gemessen."
            Daten.MesswegeSetzen("–", "–")
        Else
            TxtMesswerte.Text = If(BereichGeraet Is Nothing, $"Letzte Messung · {BereichPort} · Maschine getrennt", $"Gemessener Verfahrbereich · {BereichPort}")
            If Masse.HasValue Then
                Daten.MesswegeSetzen($"{Masse.Value.X:0.000} mm ({BereichWerte.X} Schritte)", $"{Masse.Value.Y:0.000} mm ({BereichWerte.Y} Schritte)")
            Else
                Daten.MesswegeSetzen($"{BereichWerte.X} Schritte", $"{BereichWerte.Y} Schritte")
                TxtMesswerte.Text &= " · Für mm zuerst X/Y-Schritte je mm kalibrieren."
            End If
        End If
        BereichFelder?.Refresh()
        Dim Gemessen = BereichGeraet IsNot Nothing AndAlso Masse.HasValue
        RaiseEvent RahmenNeu(If(Gemessen, Masse.GetValueOrDefault().X, Daten.WegX), If(Gemessen, Masse.GetValueOrDefault().Y, Daten.WegY), Daten.RasterMm, Daten.RasterAn)
    End Sub
End Class
