Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
Partial Public NotInheritable Class MaschinenVerb
    Private NotInheritable Class WerkzeugLage
        Public Ger As GerKennung, X As Long, Y As Long, Z As Long, Faktor As Double, Absenkung As Double
    End Class
    Private WechselLage As WerkzeugLage
    Public ReadOnly Property WerkzeugOben As Boolean
        Get
            Return WerkzeugAbfahrt.HasValue
        End Get
    End Property
    Friend ReadOnly Property WerkzeugAbfahrt As Double?
        Get
            Dim Lage = Volatile.Read(WechselLage)
            If Lage Is Nothing OrElse Lage.Ger IsNot Kennung Then Return Nothing
            Return Lage.Absenkung
        End Get
    End Property
    Private Sub WerkzeugVergessen()
        Interlocked.Exchange(WechselLage, Nothing)
    End Sub
    Friend Async Function WerkzeugFahrenAsync(Ger As GerKennung, Faktor As Double, ZWeg As Double, Wege As (Hub As Double, Absenkung As Double), Absenken As Boolean, Stoppen As CancellationToken) As Task(Of String)
        Await Sperre.WaitAsync(Stoppen).ConfigureAwait(False)
        Try
            Return Await Task.Run(Function() WerkzeugFahren(Ger, Faktor, ZWeg, Wege, Absenken, Stoppen)).ConfigureAwait(False)
        Finally
            Sperre.Release()
        End Try
    End Function
    Private Function WerkzeugFahren(Ger As GerKennung, Faktor As Double, ZWeg As Double, Wege As (Hub As Double, Absenkung As Double), Absenken As Boolean, Stoppen As CancellationToken) As String
        Dim FahrtOffen As Boolean
        Try
            Stoppen.ThrowIfCancellationRequested()
            If Kanal Is Nothing OrElse Kennung IsNot Ger Then Return "Maschine ist getrennt."
            MeldungVerarbeiten(Kanal.EmpfangLesen())
            Dim Lage = Volatile.Read(WechselLage)
            If Absenken AndAlso (Lage Is Nothing OrElse Lage.Ger IsNot Ger) Then Return "Die Wechselposition ist nicht mehr bestätigt."
            If Absenken AndAlso Lage.Faktor <> Faktor Then
                WerkzeugVergessen()
                Return "Z-Kalibrierung geändert. Z von Hand anfahren und Z-Null neu setzen."
            End If
            Dim Hub = If(Absenken, -Lage.Absenkung, Wege.Hub)
            Dim GroessterWeg = If(Absenken, Math.Abs(Hub), Math.Max(Wege.Hub, Wege.Absenkung))
            If ZWeg > 0 AndAlso GroessterWeg > ZWeg Then Return "Ein Werkzeugwechselweg überschreitet den eingestellten Z-Verfahrbereich."
            AutoNeustart = False : AutoEmpfang = True : AutoAntwort = Nothing : AutoGang = 0
            Pruefungen.Clear()
            Dim Spindel = SpindelIntern(False, Stoppen)
            Stoppen.ThrowIfCancellationRequested()
            If Not Spindel.HasValue OrElse Spindel.Value Then Return "Spindel AUS wurde von BM nicht bestätigt."
            AutoNeustartPruefen()
            Dim Position = AutoStillstand(Stoppen)
            If Absenken AndAlso (Position.X <> Lage.X OrElse Position.Y <> Lage.Y OrElse Position.Z <> Lage.Z) Then
                WerkzeugVergessen()
                Return "Die bestätigte Wechselposition hat sich geändert. Z von Hand anfahren und Z-Null neu setzen."
            End If
            Dim Ziel = Position.Z + ZSchritte(Hub, Faktor)
            Dim Bezug = Volatile.Read(ZNull)
            If ZWeg > 0 AndAlso Bezug IsNot Nothing AndAlso Bezug.Ger Is Ger AndAlso Bezug.Faktor = Faktor AndAlso
                (Ziel - Bezug.Oberflaeche) / Faktor > ZWeg Then Return "Die Zielhöhe überschreitet den eingestellten Z-Verfahrbereich."
            PruefPosition(Position.X, Position.Y, Ziel)
            ZVergessen() : WerkzeugVergessen()
            Dim Zeitfehler As String = ""
            FahrtOffen = True
            If Not AutoSchritt(Position, Position.X, Position.Y, Ziel, 1, CNC26.Core.FahrTempo.Ersatz, Stoppen, Zeitfehler:=Zeitfehler) Then
                Return If(Zeitfehler = "", "Der Hub wurde nicht bestätigt.", Zeitfehler)
            End If
            FahrtOffen = False
            If Not Absenken Then Volatile.Write(WechselLage, New WerkzeugLage With {.Ger = Ger, .X = Position.X, .Y = Position.Y, .Z = Position.Z, .Faktor = Faktor, .Absenkung = Wege.Absenkung})
            Return Nothing
        Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is InvalidDataException OrElse TypeOf Fehler Is InvalidOperationException OrElse TypeOf Fehler Is TimeoutException OrElse TypeOf Fehler Is UnauthorizedAccessException
            Return Fehler.Message
        Finally
            Try
                If FahrtOffen AndAlso Kanal IsNot Nothing AndAlso Kennung Is Ger Then AutoHaltPosition(CancellationToken.None)
            Catch Fehler As Exception When TypeOf Fehler Is IOException OrElse TypeOf Fehler Is InvalidDataException OrElse TypeOf Fehler Is InvalidOperationException OrElse TypeOf Fehler Is TimeoutException OrElse TypeOf Fehler Is UnauthorizedAccessException
                TrennenIntern()
                RaiseEvent UebertragungsFehler("Werkzeugwechsel: Halt nicht bestätigt. Verbindung getrennt.")
            Finally
                AutoEmpfang = False : AutoAntwort = Nothing : AutoGang = 0
            End Try
        End Try
    End Function
End Class
