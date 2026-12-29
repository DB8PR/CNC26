Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
Partial Public NotInheritable Class MaschinenVerb
    Private NotInheritable Class ZBezug
        Public Ger As GerKennung, Oberflaeche As Long, Faktor As Double
    End Class
    Private ZNull As ZBezug
    Public ReadOnly Property ZBereit As Boolean
        Get
            Dim Bezug = Volatile.Read(ZNull)
            Return Bezug IsNot Nothing AndAlso Bezug.Ger Is Kennung AndAlso Kennung IsNot Nothing
        End Get
    End Property
    Public Sub ZVergessen()
        Interlocked.Exchange(ZNull, Nothing)
    End Sub
    Friend Function ZBezugLesen(Faktor As Double) As Long
        Dim Bezug = Volatile.Read(ZNull)
        If Not ZBereit OrElse Bezug Is Nothing OrElse Bezug.Faktor <> Faktor Then Throw New InvalidOperationException("Z-Null fehlt oder die Z-Kalibrierung wurde geändert. Oberfläche manuell anfahren und Z-Null setzen.")
        Return Bezug.Oberflaeche
    End Function
    Public Async Function ZAnfahrenAsync(Ger As GerKennung, Faktor As Double, Hoehe As Decimal, Gkw As Integer, NullSetzen As Boolean, Stoppen As CancellationToken) As Task
        If Not Double.IsFinite(Faktor) OrElse Faktor = 0 Then Throw New ArgumentException("Z-Schritte/mm fehlen.")
        If Hoehe <= 0 OrElse Hoehe > CNC26.Core.ZWerte.AbstandMax Then Throw New ArgumentOutOfRangeException(NameOf(Hoehe))
        Await Sperre.WaitAsync(Stoppen).ConfigureAwait(False)
        Try
            Await Task.Run(Sub()
                               Dim FahrtOffen As Boolean
                               Try
                                   If Kanal Is Nothing OrElse Kennung IsNot Ger Then Throw New InvalidOperationException("Maschine ist getrennt.")
                                   MeldungVerarbeiten(Kanal.EmpfangLesen())
                                   Dim Oberflaeche = If(NullSetzen, 0L, ZBezugLesen(Faktor))
                                   AutoNeustart = False : AutoEmpfang = True : AutoAntwort = Nothing : AutoGang = 0
                                   If NullSetzen Then ZVergessen() : SpindelAnfordern(False, Stoppen)
                                   Pruefungen.Clear()
                                   Dim Position = AutoStillstand(Stoppen)
                                   If NullSetzen Then Oberflaeche = Position.Z
                                   Dim Ziel = Oberflaeche + ZSchritte(CDbl(Hoehe), Faktor)
                                   FahrtOffen = True
                                   AutoSchritt(Position, Position.X, Position.Y, Ziel, 1, Gkw, Stoppen)
                                   FahrtOffen = False
                                   If NullSetzen Then Interlocked.Exchange(ZNull, New ZBezug With {.Ger = Ger, .Oberflaeche = Oberflaeche, .Faktor = Faktor})
                               Finally
                                   AutoEmpfang = False : AutoAntwort = Nothing : AutoGang = 0
                                   If FahrtOffen Then
                                       If NullSetzen Then ZVergessen()
                                       AutoStopp(Ger)
                                   End If
                               End Try
                           End Sub).ConfigureAwait(False)
        Finally
            Sperre.Release()
        End Try
    End Function
    Friend Async Function ZNullRechnenAsync(Ger As GerKennung, Faktor As Double, Hoehe As Decimal) As Task
        ' Z steht auf Überfahrhöhe: Die Oberfläche liegt um diese Höhe darunter, nichts fährt.
        If Not Double.IsFinite(Faktor) OrElse Faktor = 0 Then Throw New ArgumentException("Z-Schritte/mm fehlen.")
        Await Sperre.WaitAsync().ConfigureAwait(False)
        Try
            Await Task.Run(Sub()
                               If Kanal Is Nothing OrElse Kennung IsNot Ger Then Throw New InvalidOperationException("Maschine ist getrennt.")
                               MeldungVerarbeiten(Kanal.EmpfangLesen())
                               AutoNeustart = False : AutoEmpfang = True : AutoAntwort = Nothing : AutoGang = 0
                               Try
                                   Dim Oberflaeche = AutoStillstand(CancellationToken.None).Z - ZSchritte(CDbl(Hoehe), Faktor)
                                   Interlocked.Exchange(ZNull, New ZBezug With {.Ger = Ger, .Oberflaeche = Oberflaeche, .Faktor = Faktor})
                               Finally
                                   AutoEmpfang = False : AutoAntwort = Nothing
                               End Try
                           End Sub).ConfigureAwait(False)
        Finally
            Sperre.Release()
        End Try
    End Function
    Friend Shared Function ZSchritte(Mm As Double, Faktor As Double) As Integer
        Dim Wert = Mm * Faktor
        If Not Double.IsFinite(Wert) OrElse Math.Abs(Wert) > 1000000000 Then Throw New InvalidOperationException("Z-Schrittzahl außerhalb des zulässigen Bereichs.")
        Dim Schritte = CInt(Math.Round(Wert, MidpointRounding.AwayFromZero))
        If Mm <> 0 AndAlso Schritte = 0 Then Throw New InvalidOperationException("Z-Abstand ist kleiner als ein Motorschritt.")
        Return Schritte
    End Function
End Class
