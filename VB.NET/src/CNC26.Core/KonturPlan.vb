Imports System.ComponentModel
Public Enum FraesSeite
    Automatisch
    Innen
    Aussen
    Mittig
End Enum
Public Structure Punkt2
    Public X As Double
    Public Y As Double
    Public Sub New(Xwert As Double, Ywert As Double)
        X = Xwert : Y = Ywert
    End Sub
End Structure
Public Class KonturDaten
    <Browsable(False)>
    Public Property Punkte As New List(Of Punkt2)
    <Browsable(False)>
    Public ReadOnly Property Kanten As New List(Of (Index As Integer, Inaktiv As Boolean))
    <ReadOnlyAttribute(True), DisplayName("Kontur")>
    Public Property Nummer As Integer
    <ReadOnlyAttribute(True), DisplayName("Verschachtelungsebene")>
    Public Property Ebene As Integer
    <DisplayName("Bearbeitungsseite"), Description("Automatisch: abwechselnd außen/innen nach Verschachtelung. Manuelle Vorgabe hat Vorrang.")>
    Public Property Seite As FraesSeite
    <ReadOnlyAttribute(True), DisplayName("Erkannt")>
    Public Property Erkannt As String
    <ReadOnlyAttribute(True), DisplayName("Berechnung")>
    Public Property Meldung As String = ""
    <Browsable(False)>
    Public Property Geschlossen As Boolean
    Public Overrides Function ToString() As String
        Return $"Kontur {Nummer}: {Erkannt}"
    End Function
End Class
' Konservative Polygonkorrektur: unsichere oder nicht unterstützte Geometrien sperren den Plan.
Public NotInheritable Class KonturPlan
    Private Const EPS As Double = 0.000001
    Public Const TOL As Double = 0.05
    Private Sub New()
    End Sub
    Public Shared Function Erkennen(Linien As List(Of GerberLinie), Optional ExakteEnden As Boolean = False) As List(Of KonturDaten)
        Dim Konturen As New List(Of KonturDaten)
        Dim Aktuell As KonturDaten = Nothing
        Dim EndTol = If(ExakteEnden, EPS, TOL)
        For Index = 0 To Linien.Count - 1
            Dim Linie = Linien(Index)
            If Not Linie.Fraesen Then
                Aktuell = Nothing
                Continue For
            End If
            Dim Anfang As New Punkt2(Linie.X1, Linie.Y1), Ende As New Punkt2(Linie.X2, Linie.Y2)
            If Aktuell Is Nothing OrElse Abstand(Aktuell.Punkte.Last(), Anfang) > EndTol Then
                Aktuell = New KonturDaten With {.Nummer = Konturen.Count + 1, .Seite = Linie.Korrektur}
                Aktuell.Punkte.Add(Anfang)
                Konturen.Add(Aktuell)
            End If
            If Abstand(Aktuell.Punkte.Last(), Ende) > EPS Then
                Aktuell.Punkte.Add(Ende)
                Aktuell.Kanten.Add((Index, Linie.Inaktiv))
            End If
        Next
        For Each Kontur In Konturen
            Dim P = Kontur.Punkte
            Kontur.Geschlossen = P.Count >= 4 AndAlso Abstand(P(0), P.Last()) <= EndTol
            If Kontur.Geschlossen Then P.RemoveAt(P.Count - 1)
            Kontur.Erkannt = If(Kontur.Geschlossen, "Geschlossen", If(P.Count = 2, "Einzellinie – mittig", "Offener Linienzug"))
            If Kontur.Geschlossen AndAlso (Math.Abs(Flaeche(P)) <= EPS OrElse SelbstSchnitt(P)) Then Throw New IO.InvalidDataException($"Kontur {Kontur.Nummer}: ungültige oder selbstschneidende Kontur.")
        Next
        For I = 0 To Konturen.Count - 1
            For J = I + 1 To Konturen.Count - 1
                If Konturen(I).Geschlossen AndAlso Konturen(J).Geschlossen AndAlso Beruehrt(Konturen(I).Punkte, Konturen(J).Punkte) Then Throw New IO.InvalidDataException($"Konturen {I + 1}/{J + 1}: Schnitt, Berührung oder Abstand unter Toleranz; Seite nicht eindeutig.")
            Next
        Next
        For Each Kontur In Konturen
            If Not Kontur.Geschlossen Then Continue For
            Kontur.Ebene = Konturen.Where(Function(K) K IsNot Kontur AndAlso K.Geschlossen AndAlso Innen(Kontur.Punkte(0), K.Punkte)).Count()
            Kontur.Erkannt = If(Kontur.Ebene Mod 2 = 0, "Außenfräsung", "Innenfräsung")
        Next
        Return Konturen
    End Function
    Public Shared Function Berechnen(Konturen As List(Of KonturDaten), Durchmesser As Double, Optional Folge As List(Of Integer) = Nothing) As List(Of GerberLinie)
        If Not Double.IsFinite(Durchmesser) OrElse Durchmesser <= 0 Then Throw New IO.InvalidDataException("Ungültiger Fräserdurchmesser.")
        If Not FolgeSicher(Konturen, Reihenfolge(Konturen, Folge)) Then Throw New IO.InvalidDataException("Fräsfolge: zuerst innenliegende Konturen bearbeiten.")
        Dim Wege As New List(Of GerberLinie), Start As New Punkt2(0, 0)
        Dim Fehler As New List(Of String)
        For Each Kontur In Konturen
            Kontur.Meldung = ""
        Next
        For Each Nummer In Reihenfolge(Konturen, Folge)
            Dim Kontur = Konturen.Single(Function(K) K.Nummer = Nummer)
            If Kontur.Kanten.Count > 0 AndAlso Kontur.Kanten.All(Function(K) K.Inaktiv) Then
                Kontur.Meldung = "Inaktiv"
                Continue For
            End If
            Try
                Dim Seite = Kontur.Seite
                If Seite = FraesSeite.Automatisch Then
                    If Not Kontur.Geschlossen Then
                        If Kontur.Punkte.Count <> 2 Then Throw New IO.InvalidDataException("Offener Weg: Bearbeitungsseite ausdrücklich wählen.")
                        Seite = FraesSeite.Mittig
                    Else
                        Seite = If(Kontur.Ebene Mod 2 = 0, FraesSeite.Aussen, FraesSeite.Innen)
                    End If
                End If
                If Not Kontur.Geschlossen AndAlso Seite <> FraesSeite.Mittig Then Throw New IO.InvalidDataException("Offene Wege derzeit nur mittig unterstützt.")
                Dim Bahn = If(Seite = FraesSeite.Mittig, New List(Of Punkt2)(Kontur.Punkte), Versatz(Kontur.Punkte, Durchmesser / 2, Seite = FraesSeite.Innen))
                Dim Anzahl = If(Kontur.Geschlossen, Bahn.Count, Bahn.Count - 1)
                If Anzahl < 1 Then Throw New IO.InvalidDataException("Keine messbare Strecke.")
                If Seite <> FraesSeite.Mittig Then
                    For Each Andere In Konturen.Where(Function(K) K IsNot Kontur)
                        For I = 0 To Anzahl - 1
                            Dim A = Bahn(I), B = Bahn((I + 1) Mod Bahn.Count)
                            For J = 0 To If(Andere.Geschlossen, Andere.Punkte.Count, Andere.Punkte.Count - 1) - 1
                                If SegmentAbstand(A, B, Andere.Punkte(J), Andere.Punkte((J + 1) Mod Andere.Punkte.Count)) < Durchmesser / 2 - EPS Then Throw New IO.InvalidDataException($"Werkzeugspur verletzt Kontur {Andere.Nummer}.")
                            Next
                        Next
                    Next
                End If
                Wege.Add(New GerberLinie With {.X1 = Start.X, .Y1 = Start.Y, .X2 = Bahn(0).X, .Y2 = Bahn(0).Y, .Fraesen = False})
                For I = 0 To Anzahl - 1
                    Dim A = Bahn(I), B = Bahn((I + 1) Mod Bahn.Count)
                    Dim Kante = If(I < Kontur.Kanten.Count, Kontur.Kanten(I), (Index:=-1, Inaktiv:=False))
                    Wege.Add(New GerberLinie With {.X1 = A.X, .Y1 = A.Y, .X2 = B.X, .Y2 = B.Y, .KonturNr = Kontur.Nummer, .QuellIndex = Kante.Index, .Inaktiv = Kante.Inaktiv})
                Next
                Start = Bahn(If(Kontur.Geschlossen, 0, Bahn.Count - 1))
                Kontur.Meldung = $"{Seite}; Radius {Durchmesser / 2:0.###} mm"
            Catch Ex As IO.InvalidDataException
                Kontur.Meldung = Ex.Message
                Fehler.Add($"Kontur {Kontur.Nummer}: {Ex.Message}")
            End Try
        Next
        If Fehler.Count > 0 Then Throw New IO.InvalidDataException(String.Join(Environment.NewLine, Fehler))
        Return FahrPlan.Optimieren(Wege)
    End Function
    Public Shared Function Reihenfolge(Konturen As List(Of KonturDaten), Optional Folge As List(Of Integer) = Nothing) As List(Of Integer)
        If Konturen.Count = 0 Then Return New List(Of Integer)
        If Folge Is Nothing OrElse Folge.Count = 0 Then Return GruppenPlan.Automatisch(Konturen, GruppenPlan.Erkennen(Konturen, New List(Of WerkGruppe), New List(Of Integer)))
        If Folge.Count <> Konturen.Count OrElse Folge.Distinct().Count() <> Folge.Count OrElse Folge.Any(Function(N) Not Konturen.Any(Function(K) K.Nummer = N)) Then Throw New IO.InvalidDataException("Die Fräsfolge passt nicht zu den Konturen.")
        Return New List(Of Integer)(Folge)
    End Function
    Public Shared Function FolgeSicher(Konturen As List(Of KonturDaten), Folge As List(Of Integer)) As Boolean
        Dim Wunsch = Reihenfolge(Konturen, Folge)
        For Each Aussen In Konturen.Where(Function(K) K.Geschlossen)
            For Each Teil In Konturen.Where(Function(K) K IsNot Aussen)
                If Innen(Teil.Punkte(0), Aussen.Punkte) AndAlso Wunsch.IndexOf(Teil.Nummer) > Wunsch.IndexOf(Aussen.Nummer) Then Return False
            Next
        Next
        Return True
    End Function
    Public Shared Function Umschliesst(Aussen As KonturDaten, Teil As KonturDaten) As Boolean
        Return Aussen IsNot Teil AndAlso Aussen.Geschlossen AndAlso Innen(Teil.Punkte(0), Aussen.Punkte)
    End Function
    Public Shared Function FolgeKorrigieren(Konturen As List(Of KonturDaten), Folge As List(Of Integer)) As List(Of Integer)
        Dim Rest = Reihenfolge(Konturen, Folge), Ergebnis As New List(Of Integer)
        While Rest.Count > 0
            Dim Nummer = Rest.First(Function(N) Not Konturen.Any(Function(K) Rest.Contains(K.Nummer) AndAlso K.Nummer <> N AndAlso Konturen.Single(Function(A) A.Nummer = N).Geschlossen AndAlso Innen(K.Punkte(0), Konturen.Single(Function(A) A.Nummer = N).Punkte)))
            Ergebnis.Add(Nummer) : Rest.Remove(Nummer)
        End While
        Return Ergebnis
    End Function
    Private Shared Function Versatz(P As List(Of Punkt2), Radius As Double, NachInnen As Boolean) As List(Of Punkt2)
        Dim Richtung = Math.Sign(Flaeche(P)), S = Richtung * If(NachInnen, Radius, -Radius)
        Dim Bahn As New List(Of Punkt2)
        For I = 0 To P.Count - 1
            Dim A = P((I + P.Count - 1) Mod P.Count), B = P(I), C = P((I + 1) Mod P.Count)
            Dim U As New Punkt2(B.X - A.X, B.Y - A.Y), V As New Punkt2(C.X - B.X, C.Y - B.Y)
            Dim L1 = Abstand(A, B), L2 = Abstand(B, C)
            If L1 <= EPS OrElse L2 <= EPS Then Throw New IO.InvalidDataException("Strecke ohne Länge.")
            U = New Punkt2(U.X / L1, U.Y / L1) : V = New Punkt2(V.X / L2, V.Y / L2)
            Dim Kreuz = U.X * V.Y - U.Y * V.X
            Dim N1 As New Punkt2(-U.Y * S, U.X * S), N2 As New Punkt2(-V.Y * S, V.X * S)
            Dim Q As Punkt2
            If Math.Abs(Kreuz) <= EPS Then
                If U.X * V.X + U.Y * V.Y <= 0 Then Throw New IO.InvalidDataException("Rückläufige oder parallele Verzweigung.")
                Q = New Punkt2(B.X + N1.X, B.Y + N1.Y)
            Else
                Dim T = ((N2.X - N1.X) * V.Y - (N2.Y - N1.Y) * V.X) / Kreuz
                Q = New Punkt2(B.X + N1.X + T * U.X, B.Y + N1.Y + T * U.Y)
            End If
            If Abstand(B, Q) > Radius * 10 Then Throw New IO.InvalidDataException("Zu spitze Ecke: Korrekturspitze überschreitet 10 Fräserradien.")
            Bahn.Add(Q)
        Next
        If SelbstSchnitt(Bahn) OrElse Flaeche(Bahn) * Richtung <= EPS Then Throw New IO.InvalidDataException("Offset kollabiert oder überschneidet sich.")
        For I = 0 To Bahn.Count - 1
            Dim A = Bahn(I), B = Bahn((I + 1) Mod Bahn.Count)
            If Innen(A, P) <> NachInnen Then Throw New IO.InvalidDataException(If(NachInnen, "Innenkontur zu klein für den Fräser.", "Außenkorrektur liegt innerhalb der Kontur."))
            For J = 0 To P.Count - 1
                If SegmentAbstand(A, B, P(J), P((J + 1) Mod P.Count)) < Radius - EPS Then Throw New IO.InvalidDataException("Fräser passt nicht ohne unzulässigen Materialabtrag.")
            Next
        Next
        Return Bahn
    End Function
    Private Shared Function Flaeche(P As List(Of Punkt2)) As Double
        Dim Summe As Double
        For I = 0 To P.Count - 1
            Dim B = P((I + 1) Mod P.Count)
            Summe += P(I).X * B.Y - B.X * P(I).Y
        Next
        Return Summe / 2
    End Function
    Private Shared Function Abstand(A As Punkt2, B As Punkt2) As Double
        Return Math.Sqrt((A.X - B.X) ^ 2 + (A.Y - B.Y) ^ 2)
    End Function
    Private Shared Function PunktAbstand(P As Punkt2, A As Punkt2, B As Punkt2) As Double
        Dim D = (B.X - A.X) ^ 2 + (B.Y - A.Y) ^ 2
        Dim T = If(D <= EPS * EPS, 0, Math.Clamp(((P.X - A.X) * (B.X - A.X) + (P.Y - A.Y) * (B.Y - A.Y)) / D, 0, 1))
        Return Abstand(P, New Punkt2(A.X + T * (B.X - A.X), A.Y + T * (B.Y - A.Y)))
    End Function
    Private Shared Function Kreuz(A As Punkt2, B As Punkt2, C As Punkt2) As Double
        Return (B.X - A.X) * (C.Y - A.Y) - (B.Y - A.Y) * (C.X - A.X)
    End Function
    Private Shared Function SegmentAbstand(A As Punkt2, B As Punkt2, C As Punkt2, D As Punkt2) As Double
        Dim K1 = Kreuz(A, B, C), K2 = Kreuz(A, B, D), K3 = Kreuz(C, D, A), K4 = Kreuz(C, D, B)
        If ((K1 > EPS AndAlso K2 < -EPS) OrElse (K1 < -EPS AndAlso K2 > EPS)) AndAlso ((K3 > EPS AndAlso K4 < -EPS) OrElse (K3 < -EPS AndAlso K4 > EPS)) Then Return 0
        Return Math.Min(Math.Min(PunktAbstand(A, C, D), PunktAbstand(B, C, D)), Math.Min(PunktAbstand(C, A, B), PunktAbstand(D, A, B)))
    End Function
    Private Shared Function SelbstSchnitt(P As List(Of Punkt2)) As Boolean
        For I = 0 To P.Count - 1
            For J = I + 1 To P.Count - 1
                If J = I + 1 OrElse (I = 0 AndAlso J = P.Count - 1) Then Continue For
                If SegmentAbstand(P(I), P((I + 1) Mod P.Count), P(J), P((J + 1) Mod P.Count)) <= EPS Then Return True
            Next
        Next
        Return False
    End Function
    Private Shared Function Beruehrt(P As List(Of Punkt2), Q As List(Of Punkt2)) As Boolean
        For I = 0 To P.Count - 1
            For J = 0 To Q.Count - 1
                If SegmentAbstand(P(I), P((I + 1) Mod P.Count), Q(J), Q((J + 1) Mod Q.Count)) <= TOL Then Return True
            Next
        Next
        Return False
    End Function
    Private Shared Function Innen(P As Punkt2, Rand As List(Of Punkt2)) As Boolean
        Dim Wert As Boolean
        For I = 0 To Rand.Count - 1
            Dim A = Rand(I), B = Rand((I + 1) Mod Rand.Count)
            If (A.Y > P.Y) <> (B.Y > P.Y) Then
                If P.X < (B.X - A.X) * (P.Y - A.Y) / (B.Y - A.Y) + A.X Then Wert = Not Wert
            End If
        Next
        Return Wert
    End Function
End Class
