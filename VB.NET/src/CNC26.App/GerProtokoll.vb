Imports System.IO
' Sechs ASCII-Felder mit abschließendem Doppelpunkt; LF schließt die UART-Zeile ab.
Public NotInheritable Class GerProtokoll
    Private Sub New()
    End Sub
    Public Const StdBaud As Integer = 115200                                                       ' Ab Firmware 7.8: 0 % Baudfehler bei 14,7456 MHz.
    Public Const AltBaud As Integer = 128000                                                       ' Firmware bis 7.7.
    Public Shared Function Telegramm(ParamArray Felder As String()) As String
        If Felder Is Nothing OrElse Felder.Length <> 6 Then Throw New InvalidDataException("Ein Telegramm benötigt genau sechs Felder.")
        For Each Feld In Felder
            If Feld Is Nothing OrElse Feld.Length > 12 OrElse Feld.Any(Function(Zeichen) Zeichen < " "c OrElse Zeichen > "~"c OrElse Zeichen = ":"c) Then Throw New InvalidDataException("Telegrammfelder: höchstens zwölf ASCII-Zeichen ohne Doppelpunkt oder Steuerzeichen.")
        Next
        Return String.Join(":", Felder) & ":"
    End Function
    Public Shared Function Zerlegen(Text As String) As String()
        If Text Is Nothing Then Throw New InvalidDataException("Die Geräteantwort fehlt.")
        Dim Teile = Text.TrimEnd(ChrW(13), ChrW(10)).Split(":"c, StringSplitOptions.None)
        If Teile.Length <> 7 OrElse Teile(6) <> "" Then Throw New InvalidDataException("Geräteantwort: sechs Felder und abschließender Doppelpunkt erwartet.")
        Dim Felder = Teile.Take(6).ToArray()
        Telegramm(Felder)                                                                            ' Empfang mit denselben Feldgrenzen wie beim Senden prüfen.
        Return Felder
    End Function

    Public Shared Function GrenzenLesen(Text As String, ByRef Bekannt As Integer, ByRef Aktiv As Integer) As Boolean
        Bekannt = 0 : Aktiv = 0
        Dim Felder As String()
        Try
            Felder = Zerlegen(Text)
        Catch Fehler As InvalidDataException
            Return False
        End Try
        If Felder(5) <> "" AndAlso Felder(5) <> "OK" Then Return False
        Select Case Felder(0)
            Case "FG"
                If Not ReserveLeer(Felder(4)) Then Return False
                For Achse = 0 To 2
                    Select Case Felder(Achse + 1).Trim()
                        Case "0"
                        Case "1" : Aktiv = Aktiv Or (1 << Achse)
                        Case Else : Return False
                    End Select
                Next
                Bekannt = 7
            Case "XFG", "YFG", "ZFG"
                If Felder.Skip(2).Take(3).Any(Function(Feld) Not ReserveLeer(Feld)) Then Return False
                Bekannt = If(Felder(0) = "XFG", 1, If(Felder(0) = "YFG", 2, 4))
                Select Case Felder(1).Trim()
                    Case "0"
                    Case "1" : Aktiv = Bekannt
                    Case Else : Return False
                End Select
            Case Else : Return False
        End Select
        Return True
    End Function
    Public Shared Function FahrBefehl(Befehl As String, X As Integer, Y As Integer, Z As Integer, Gkw As Integer) As String
        If Not {"X", "Y", "Z", "F"}.Contains(Befehl, StringComparer.Ordinal) Then Throw New ArgumentException("Unbekannter Fahrbefehl.")
        For Each Wert In {X, Y, Z}
            If Wert < -1000000000 OrElse Wert > 1000000000 Then Throw New ArgumentOutOfRangeException("Schritte")
        Next
        Dim GkwMax = If(Befehl = "F", CNC26.Core.FahrTempo.Max, 63000)
        If Gkw < CNC26.Core.FahrTempo.Min OrElse Gkw > GkwMax Then Throw New ArgumentOutOfRangeException(NameOf(Gkw), $"Gkw: Timerladewert {CNC26.Core.FahrTempo.Min} bis {GkwMax}.")
        If (Befehl = "X" AndAlso (Y <> 0 OrElse Z <> 0)) OrElse (Befehl = "Y" AndAlso (X <> 0 OrElse Z <> 0)) OrElse (Befehl = "Z" AndAlso (X <> 0 OrElse Y <> 0)) Then Throw New ArgumentException("Einzelachsbefehl enthält Schritte einer anderen Achse.")
        Dim Kultur = Globalization.CultureInfo.InvariantCulture
        If Befehl = "F" Then Return Telegramm(Befehl, Achsfeld(X), Achsfeld(Y), Achsfeld(Z), Gkw.ToString(Kultur), "")
        Return Telegramm(Befehl, X.ToString(Kultur), Y.ToString(Kultur), Z.ToString(Kultur), Gkw.ToString(Kultur), "")
    End Function
    Private Shared Function Achsfeld(Schritte As Integer) As String
        Return If(Schritte = 0, "", Schritte.ToString(Globalization.CultureInfo.InvariantCulture))
    End Function
    Public Shared Function HandBefehl(Befehl As String, Schritte As Integer, Gkw As Integer, Optional Gemeinsam As Boolean = False) As String
        If Schritte = 0 Then Throw New ArgumentOutOfRangeException(NameOf(Schritte))
        Dim Kommando = If(Gemeinsam, "F", Befehl)
        Select Case Befehl
            Case "X" : Return FahrBefehl(Kommando, Schritte, 0, 0, Gkw)
            Case "Y" : Return FahrBefehl(Kommando, 0, Schritte, 0, Gkw)
            Case "Z" : Return FahrBefehl(Kommando, 0, 0, Schritte, Gkw)
            Case Else : Throw New ArgumentException("Unbekannte Tastaturachse.")
        End Select
    End Function
    Public Shared Function HandSteuerBefehl(Befehl As String) As String
        Return Telegramm(Befehl, "", "", "", "", "")
    End Function
    Public Shared Function TempoBefehl(Wert As Integer) As String
        If Wert < CNC26.Core.FahrTempo.Min OrElse Wert > CNC26.Core.FahrTempo.Max Then Throw New ArgumentOutOfRangeException(NameOf(Wert))
        Return Telegramm("G", "", "", "", Wert.ToString(Globalization.CultureInfo.InvariantCulture), "")
    End Function
    Public Shared Function FahrwerteBefehl(Werte As CNC26.Core.FahrTempo, Optional Neu As Boolean = False) As String
        If Not Werte.Gueltig() Then Throw New ArgumentOutOfRangeException(NameOf(Werte))
        Dim Kultur = Globalization.CultureInfo.InvariantCulture
        Return Telegramm(If(Neu, "GN", "G"), Werte.G1.ToString(Kultur), Werte.G2.ToString(Kultur), Werte.G3.ToString(Kultur), "", "")
    End Function
    Friend Shared Function NeustartFrage(Text As String) As Boolean
        If Not Text.StartsWith("GN?:", StringComparison.Ordinal) Then Return False
        Try
            Dim Felder = Zerlegen(Text)
            Return LeerFeld(Felder(5)) AndAlso Felder.Skip(1).Take(4).All(Function(Feld) Feld.Trim() = "0")
        Catch Fehler As InvalidDataException
            Return False
        End Try
    End Function
    Friend Shared Function EchofelderGleich(Empfang As String(), Gesendet As String()) As Boolean
        Dim Kultur = Globalization.CultureInfo.InvariantCulture
        For Index = 1 To 4
            Dim Ist = Empfang(Index).Trim(), Soll = Gesendet(Index)
            If Ist = Soll Then Continue For
            If Gesendet(0) = "G" AndAlso Index = 4 AndAlso Soll = "" AndAlso LeerFeld(Empfang(Index)) Then Continue For
            Dim IstZahl As Integer, SollZahl As Integer = 0
            If Not Integer.TryParse(Ist, Globalization.NumberStyles.AllowLeadingSign, Kultur, IstZahl) Then Return False
            If Soll <> "" AndAlso Not Integer.TryParse(Soll, Globalization.NumberStyles.AllowLeadingSign, Kultur, SollZahl) Then Return False
            If IstZahl <> SollZahl Then Return False
        Next
        Return True
    End Function
    Public Shared Function PosFertigLesen(Text As String) As Boolean?
        If Not Text.StartsWith("POS?:", StringComparison.OrdinalIgnoreCase) Then Return Nothing
        Dim Felder As String()
        Try
            Felder = Zerlegen(Text)
        Catch Fehler As InvalidDataException
            Return Nothing
        End Try
        If Felder(5) <> "OK" Then Return Nothing
        For Index As Integer = 2 To 4
            Dim Position As Integer
            If Not Integer.TryParse(Felder(Index), Globalization.NumberStyles.Integer, Globalization.CultureInfo.InvariantCulture, Position) Then Return Nothing
        Next
        Select Case Felder(1).Trim()
            Case "0" : Return False
            Case "1" : Return True
            Case Else : Return Nothing
        End Select
    End Function
    Public Shared Function FahrAntwortLesen(Text As String) As String
        Dim Felder As String()
        Try
            Felder = Zerlegen(Text)
        Catch Fehler As InvalidDataException
            Return Nothing
        End Try
        If Not {"E", "X", "Y", "Z", "F", "NP", "GW?", "GW", "ERR"}.Contains(Felder(0), StringComparer.Ordinal) Then Return Nothing
        Dim Status As String
        Select Case Felder(5)
            Case "LIMIT" : Status = "Grenzschalter aktiv: Fahrt gesperrt oder gestoppt."
            Case "GKW" : Status = "Gkw abgelehnt."
            Case "BUSY" : Status = "Steuerung führt bereits einen Fahrbefehl aus."
            Case "POSITION" : Status = "Schrittposition außerhalb des zulässigen Bereichs."
            Case "FORMAT", "ZAHL", "EMPFANG" : Status = "Telegramm abgelehnt: " & Felder(5)
            Case "BEFEHL", "OFFEN" : Status = "Befehl unbekannt oder noch nicht implementiert."
            Case "STOP" : Status = "Steuerung meldet Stopp."
            Case "OK" : Status = If(Felder(0) = "E" AndAlso Felder(1).Trim() = "1", "Steuerung meldet: Auftrag abgeschlossen.", "Steuerung meldet: OK.")
            Case Else : Status = "Steuerungsantwort empfangen."
        End Select
        Return Status & vbCrLf & "RX " & Text.TrimEnd(ChrW(13), ChrW(10))
    End Function
    Public Shared Function EnFrage() As String
        Return Telegramm("EN?", "", "", "", "", "")
    End Function
    Public Shared Function EnBefehl(Ein As Boolean) As String
        Return Telegramm("EN", If(Ein, "0", "1"), "", "", "", "")                                   ' Feld 2 überträgt den EN-Pinpegel.
    End Function
    Public Shared Function EnLesen(Text As String) As Boolean?
        Dim Felder As String()
        Try
            Felder = Zerlegen(Text)
        Catch Fehler As InvalidDataException
            Return Nothing
        End Try
        If Felder(0) <> "EN?" OrElse Felder(5) <> "OK" OrElse Felder.Skip(2).Take(3).Any(Function(Feld) Not ReserveLeer(Feld)) Then Return Nothing
        Select Case Felder(1).Trim()
            Case "0" : Return True                                                                  ' Low bedeutet Treiberfreigabe.
            Case "1" : Return False
        End Select
        Return Nothing
    End Function
    Public Shared Function PumpeFrage() As String
        Return HandSteuerBefehl("PUMPE?")
    End Function
    Public Shared Function PumpeBefehl(Ein As Boolean, Impuls As Integer, Pause As Integer) As String
        Dim Inv = Globalization.CultureInfo.InvariantCulture
        Return Telegramm("PUMPE", If(Ein, "1", "0"), Impuls.ToString(Inv), Pause.ToString(Inv), "", "") ' Ab Firmware 11.0 taktet BM selbst.
    End Function
    Public Shared Function PumpeLesen(Text As String) As Boolean?
        Return SchalterLesen(Text, "PUMPE")
    End Function
    Public Shared Function LichtFrage() As String
        Return HandSteuerBefehl("LICHT?")
    End Function
    Public Shared Function LichtBefehl(Ein As Boolean) As String
        Return Telegramm("LICHT", If(Ein, "1", "0"), "", "", "", "")
    End Function
    Public Shared Function LichtLesen(Text As String) As Boolean?
        Return SchalterLesen(Text, "LICHT")
    End Function
    Private Shared Function SchalterLesen(Text As String, Name As String) As Boolean?
        If Not (Text.StartsWith(Name & "?:", StringComparison.Ordinal) OrElse Text.StartsWith(Name & ":", StringComparison.Ordinal)) Then Return Nothing
        Dim Felder = Text.Split(":"c)
        If Felder.Length <> 7 OrElse Felder(6) <> "" OrElse Felder(5) <> If(Felder(0) = Name & "?", "OK", "WERT") OrElse Felder.Skip(2).Take(3).Any(Function(Feld) Not ReserveLeer(Feld)) Then Return Nothing
        Select Case Felder(1).Trim()
            Case "1" : Return True
            Case "0" : Return False
        End Select
        Return Nothing
    End Function
    Public Shared Function SpindelFrage() As String
        Return Telegramm("SPINDEL?", "", "", "", "", "")
    End Function
    Public Shared Function SpindelBefehl(Ein As Boolean) As String
        Return Telegramm("SPINDEL", If(Ein, "1", "0"), "", "", "", "")
    End Function
    Public Shared Function SpindelLesen(Text As String) As Boolean?
        If Text Is Nothing Then Return Nothing
        Dim Teile = Text.TrimEnd(ChrW(13), ChrW(10)).Split(":"c, StringSplitOptions.None)
        If Teile.Length <> 7 OrElse Teile(6) <> "" OrElse Teile(0) <> "SPINDEL?" Then Return Nothing
        If Teile(1).Length > 12 Then Return Nothing
        If Teile.Skip(2).Take(3).Any(Function(Feld) Not ReserveLeer(Feld)) Then Return Nothing
        If Not LeerFeld(Teile(5)) AndAlso Teile(5) <> "OK" Then Return Nothing
        Select Case Teile(1).Trim()
            Case "0" : Return False
            Case "1" : Return True
        End Select
        Return Nothing
    End Function
    Private Shared Function LeerFeld(Feld As String) As Boolean
        Return Feld.Length <= 12 AndAlso Feld.All(Function(Zeichen) Zeichen <= " "c)                   ' BASCOM sendet derzeit unsichtbare Steuerbytes in den leeren Reservefeldern.
    End Function
    Private Shared Function ReserveLeer(Feld As String) As Boolean
        Return Feld.Length <= 12 AndAlso (LeerFeld(Feld) OrElse Feld.Trim() = "0")
    End Function
    Public Shared Function IdLesen(Text As String) As GerKennung
        Dim Felder = Zerlegen(Text)
        Dim Neu = IdNumerischLesen(Felder)
        If Neu IsNot Nothing Then Return Neu
        If Felder(0) <> "ID" Then Throw New InvalidDataException("Die Antwort ist keine ID-Meldung.")
        If Felder(5) <> "OK" Then Throw New InvalidDataException("Gerät meldet bei der ID-Abfrage: " & Felder(5))
        If Not String.Equals(Felder(1), "CNC26", StringComparison.OrdinalIgnoreCase) Then Throw New InvalidDataException("Das Gerät meldet Typ '" & Felder(1) & "' statt CNC26.")
        If Felder.Skip(2).Take(3).Any(Function(Feld) String.IsNullOrWhiteSpace(Feld)) Then Throw New InvalidDataException("Model, Hersteller oder Firmwareversion fehlen in der ID-Antwort.")
        Return New GerKennung(Felder(1), Felder(2), Felder(3), Felder(4).Replace(","c, "."c))
    End Function
    Public Shared Function IdVersuchen(Text As String) As GerKennung
        If Text Is Nothing Then Return Nothing
        Dim Teile = Text.TrimEnd(ChrW(13), ChrW(10)).Split(":"c, StringSplitOptions.None)
        If Teile.Length <> 7 OrElse Teile(6) <> "" Then Return Nothing
        For Each Feld In Teile.Take(6)
            If Feld.Length > 12 OrElse Feld.Any(Function(Zeichen) Zeichen < " "c OrElse Zeichen > "~"c) Then Return Nothing
        Next
        Dim Neu = IdNumerischLesen(Teile)
        If Neu IsNot Nothing Then Return Neu
        If Teile(0) <> "ID" OrElse Teile(5) <> "OK" OrElse Not String.Equals(Teile(1), "CNC26", StringComparison.OrdinalIgnoreCase) Then Return Nothing
        If Teile.Skip(2).Take(3).Any(Function(Feld) String.IsNullOrWhiteSpace(Feld)) Then Return Nothing
        Return New GerKennung(Teile(1), Teile(2), Teile(3), Teile(4).Replace(","c, "."c))
    End Function
    Private Shared Function IdNumerischLesen(Felder As String()) As GerKennung
        If Not String.Equals(Felder(0), "CNC26", StringComparison.OrdinalIgnoreCase) Then Return Nothing
        Dim Modell = Felder(1).Trim(), Firmware = Felder(2).Trim().Replace(","c, "."c), Hersteller = Felder(5).Trim()
        Dim ModellNr As Integer, Stand As Version = Nothing
        If Not Integer.TryParse(Modell, Globalization.NumberStyles.None, Globalization.CultureInfo.InvariantCulture, ModellNr) OrElse ModellNr <= 0 Then Return Nothing
        ' Ganzzahliger Versionscode: 72 steht für 7.2, 102 steht für 10.2.
        Dim Versionszahl As Integer
        If Integer.TryParse(Firmware, Globalization.NumberStyles.None, Globalization.CultureInfo.InvariantCulture, Versionszahl) AndAlso Versionszahl >= 10 Then
            Firmware = New Version(Versionszahl \ 10, Versionszahl Mod 10).ToString()
        End If
        If Not Version.TryParse(Firmware, Stand) OrElse Hersteller = "" Then Return Nothing
        If Not ReserveLeer(Felder(3)) OrElse Not ReserveLeer(Felder(4)) Then Return Nothing
        Return New GerKennung("CNC26", Modell, Hersteller, Firmware)
    End Function

End Class
Public NotInheritable Class GerKennung
    Friend ReadOnly Property Y0zuFahrt As Boolean
        Get
            Dim Stand As Version = Nothing
            Return Version.TryParse(Firmware, Stand) AndAlso Stand >= New Version(7, 4)
        End Get
    End Property
    Friend ReadOnly Property FahrtMitF As Boolean
        Get
            Dim Stand As Version = Nothing
            Return Version.TryParse(Firmware, Stand) AndAlso Stand >= New Version(7, 2)
        End Get
    End Property
    Friend ReadOnly Property FahrtMitBr As Boolean
        Get
            Dim Stand As Version = Nothing
            Return Version.TryParse(Firmware, Stand) AndAlso Stand >= New Version(7, 3)
        End Get
    End Property
    Friend ReadOnly Property FahrtMitGw As Boolean
        Get
            Dim Stand As Version = Nothing
            Return Version.TryParse(Firmware, Stand) AndAlso Stand >= New Version(7, 6)
        End Get
    End Property
    Public ReadOnly Property Typ As String
    Public ReadOnly Property Model As String
    Public ReadOnly Property Hersteller As String
    Public ReadOnly Property Firmware As String
    Public Sub New(Typ As String, Model As String, Hersteller As String, Firmware As String)
        Me.Typ = Typ : Me.Model = Model : Me.Hersteller = Hersteller : Me.Firmware = Firmware
    End Sub
End Class
