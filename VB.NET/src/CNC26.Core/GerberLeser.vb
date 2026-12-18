Imports System.Globalization
Imports System.Text.RegularExpressions
' Hardwareunabhängige Auswertung linearer TARGET-Gerber-Konturen in Millimetern.
Public Class GerberLinie
    <System.Text.Json.Serialization.JsonIgnore>
    Public Property KonturNr As Integer
    <System.Text.Json.Serialization.JsonIgnore>
    Public Property QuellIndex As Integer = -1
    <System.Text.Json.Serialization.JsonIgnore(Condition:=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)>
    Public Property Inaktiv As Boolean
    Public Property Haltesteg As Boolean
    Public Property Neu As Boolean
    Public Property Korrektur As FraesSeite = FraesSeite.Automatisch
    Public Property Fraesen As Boolean = True
    Public Property X1 As Double
    Public Property Y1 As Double
    Public Property X2 As Double
    Public Property Y2 As Double
End Class
Public NotInheritable Class GerberLeser
    Private Sub New()
    End Sub
    Public Shared Function Lesen(Inhalt As String) As List(Of GerberLinie)
        Dim Linien As New List(Of GerberLinie)
        Dim StellenX As Integer = -1, StellenY As Integer = -1, GanzX As Integer, GanzY As Integer
        Dim Nullart As String = "", Faktor As Double = 0, X As Double = 0, Y As Double = 0
        Dim Position As Boolean = False, Gang As Integer = 2
        Dim Befehle = Regex.Matches(Inhalt, "%[^%]*%|[^%*]+\*", RegexOptions.Singleline)
        For Each Treffer As Match In Befehle
            Dim Befehl As String = Regex.Replace(Treffer.Value, "\s+", "").TrimEnd("*"c)
            If Befehl.StartsWith("%") Then
                Dim Format = Regex.Match(Befehl, "^%FS([LT])AX([0-6])([0-6])Y([0-6])([0-6])\*%$")
                If Format.Success Then
                    Nullart = Format.Groups(1).Value
                    GanzX = Integer.Parse(Format.Groups(2).Value)
                    StellenX = Integer.Parse(Format.Groups(3).Value)
                    GanzY = Integer.Parse(Format.Groups(4).Value)
                    StellenY = Integer.Parse(Format.Groups(5).Value)
                ElseIf Befehl = "%MOIN*%" Then
                    Faktor = 25.4
                ElseIf Befehl = "%MOMM*%" Then
                    Faktor = 1
                ElseIf Regex.IsMatch(Befehl, "^%(TF|TA|TO|TD|ADD|AM)") OrElse Befehl = "%LPD*%" Then
                    Continue For ' Metadaten und Blenden ändern die hier dargestellten Mittellinien nicht.
                Else
                    Throw New IO.InvalidDataException("Gerber-Erweiterung noch nicht unterstützt: " & Befehl)
                End If
                Continue For
            End If
            If Befehl.StartsWith("G04") Then Continue For
            If Befehl = "M02" OrElse Befehl = "M00" Then Exit For
            If Befehl = "G75" OrElse Befehl = "G74" Then Continue For
            Befehl = Regex.Replace(Befehl, "^G0?1(?=[XYD]|$)", "")
            Befehl = Regex.Replace(Befehl, "^G54", "")
            If Regex.IsMatch(Befehl, "^D\d+$") AndAlso Integer.Parse(Befehl.Substring(1)) >= 10 Then Continue For
            If Befehl = "" Then Continue For
            Dim Satz = Regex.Match(Befehl, "^(?:X([+-]?\d+))?(?:Y([+-]?\d+))?(?:D0?([123]))?$")
            If Not Satz.Success Then Throw New IO.InvalidDataException("Gerber-Befehl noch nicht unterstützt: " & Befehl)
            If StellenX < 0 OrElse Faktor = 0 Then Throw New IO.InvalidDataException("Gerber-Koordinatenformat oder Einheit fehlt.")
            Dim NeuX As Double = X, NeuY As Double = Y
            If Satz.Groups(1).Success Then NeuX = Koord(Satz.Groups(1).Value, GanzX + StellenX, StellenX, Nullart) * Faktor
            If Satz.Groups(2).Success Then NeuY = Koord(Satz.Groups(2).Value, GanzY + StellenY, StellenY, Nullart) * Faktor
            If Satz.Groups(3).Success Then Gang = Integer.Parse(Satz.Groups(3).Value)
            If Gang = 3 Then Throw New IO.InvalidDataException("Blendenblitze D03 werden noch nicht dargestellt.")
            If Gang = 1 Then
                If Not Position Then Throw New IO.InvalidDataException("Frässtrecke ohne vorherige Positionierung.")
            End If
            If Satz.Groups(1).Success OrElse Satz.Groups(2).Success Then Linien.Add(New GerberLinie With {.X1 = X, .Y1 = Y, .X2 = NeuX, .Y2 = NeuY, .Fraesen = Gang = 1})
            X = NeuX : Y = NeuY : Position = True
        Next
        If Not Linien.Any(Function(L) L.Fraesen) Then Throw New IO.InvalidDataException("Keine unterstützten Gerber-Linien gefunden.")
        Return Linien
    End Function
    Private Shared Function Koord(Text As String, Breite As Integer, Stellen As Integer, Nullart As String) As Double
        Dim Negativ As Boolean = Text.StartsWith("-")
        Dim Ziffern As String = Text.TrimStart("+"c, "-"c)
        If Ziffern.Length > Breite Then Throw New IO.InvalidDataException("Gerber-Koordinate überschreitet die Formatbreite.")
        If Nullart = "T" Then Ziffern = Ziffern.PadRight(Breite, "0"c)
        Return If(Negativ, -1.0, 1.0) * Double.Parse(Ziffern, CultureInfo.InvariantCulture) / Math.Pow(10, Stellen)
    End Function
End Class
