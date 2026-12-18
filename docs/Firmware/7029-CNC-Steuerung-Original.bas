' -----------------------------------------------------------------------------
' Projekt : 7029 CNC Steuerung
'
' Hinweis1: die Steuerkarte 7029


' Hinweis : für Schrittmotoren anzusteuern benötigt man ein Impule der
'           dann die Umdrehungszahl bestimmt
'           Da wir drei Richtungen haben wird ab einer höheren Taktrate
'           eine Rampe zu geschaltet für langsamen Anlauf und Stop. Dabei
'           wird berücksichtigt, dass die Fahrwege unterschiedlich enden,
'           also werden alle drei Achsen gleichzeitig langsamer, damit es
'           keine schiefen Ausschnitte gibt.

' aktuelle Maschineneinstellung
' XD=0 Schlitten nach links
' YD=0 Schlitten nach vorne
' ZD=0 Schlitten runter

'
'09.04.2020 Timer 1 für Rampensteuerung Sub "StepMot"
'15.04.2020 mit Platine 7029
'05.05.2021 13:15 DAC installiert- OPAmp MCP6481 ersetzen mit LMC7101 (wg.UB)
'            EEProm installiert- aber noch nicht getestet.
'11.05.2021 weiter bearbeitet, Sonja aus Gütersloh abgeholt, daher die Pause
'17.08.2021 aufgeräumt
'18.08.2021 UART Verbindung mit VB.Net hergestellt.
'23.08.2021 neuen Laptop, Anpassung tests
'17.01.2022 Verbindung über USB zur Ansteuerung entwickelt
'18.01.2022 Fortsetzung, Spindel-Drehzahl
'19.01.2022 VB.Net Anpassung /Erweiterung und 20.01-22.01
'23.01.2022 Steuerung über VB - Z-Steuerung
'24.01.2022 Variable G1-G3 durch PC abruf und Speicherbar künftig erfolgt
'           die Verwendungs-Entscheidung nur hier aber während der Laufzeit
'           ist sie durch PC variabel.
'07.08.2022 Steuerdaten auf EEProm speichern um dann eine Routine zu schreiben
'           die mit den Steuerdaten die Maschine laufen lässt.
'10.08.2022 mit RS Übertragungsprotokoll entwickelt, was heute eingebaut wird.
'11.08.2022 EEProm speichern funktioniert noch nicht.
'12.08.2022 erst ab 18:00 Uhr weiter gemacht
'04.09.2022 mit sep.AVRKit wurde die EEProm Problematik getestet und für
'           nicht brauchbar erkannt.Künftig wird diese Software nur zum An-
'           steuern der Motore und der Spindel verwendet. VB muss abwarten bis
'           ein Befehl durchgeführt ist.
'           Heute mache ich diese Abteilung mit Z- Steuerung
'14.09.2022 Bisher wurden nur Unterprogramme entwickelt die zur Ansteuerung
'           aller Aggregate (Motoren,Licht,Spindel u.s.w) benötigt werden.
'           nun kommt die eigentliche Routine zur Abarbeitung der Arbeits-
'           aufträge daher wird dieses Sub "Auftrag" genannt.
'23.09.2022 wegen China Produkte, die fertig und preiswerter sind, Projekt abgebrochen.


$regfile   = "m16def.dat"                       ' zu jedem Modell passende Datei

$crystal   = 14745600

$hwstack   = 80'120
$swstack   = 80'120
$framesize = 80'120

$baud = 128000                         ' gewünschte Baudrate vorgeben

DIM StepFRQ          as Word           ' Timer Reset(Frequenzbestimmumg)
Dim StepCounter(3)   as Word           ' hier weden die Schritte gezählt
DIM StepSoll(3)      as Single         ' Anzahl Schritte
DIM StepIst(3)       as Single         ' akt. Position (Richtungsabhängig)
DIM StepON(3)        as Byte           ' Achsen Ein/Ausschaltung
Dim StepONPre(3)     as Byte           ' für Rampenautomatik
Dim StepFakt(3)      as Integer        ' =1 v -1 Rechenwerk bei StepAbsPos(3)
Dim StepAbsPos(3)    as Single         ' zum ermitteln der absol.Pos
Dim StepTimRST       as Word           ' direkte frequensbestimmende Variable

Dim RampUpDn         as Byte           ' zum auf(1) und Abschwellen(2) 0=keine
Dim RampCount        as Word           ' Schritt Anzahl bis Rampe fertig.
DIM RampDnSw(3)      as Single         ' Abwärtschwelle der Rampe,
Dim RampSort(3)      as Word           ' falls mehrere Rampen vorhanden
Dim EBN              as Byte           ' für Ebene z.B X=1 / X=2 / Z=3
Dim StepFertig       as Byte           ' Inpulsgeber sendet fertig = 1
DIM CNCMax(3)        as Single         ' ermitteln und im EEprom speichern
Dim GrenzSchalter(3) as Byte           ' GrenzSW(x,Y,Z)=1+(XD,YD,ZD)

Dim Arry(5) As String * 16             ' gehört zu Select(Split)
Dim AnzahlSplitArrays As Byte          ' gehört zu Select(Split)


' KENNUNG
Const TYP = "Typ 1"
Const MODELL = "A123"
Const HERSTELLER = "Hersteller 1"
Const SOFTVERSION = "Software Version ?" ' Ver(3)
' END KENNUNG

Const mitSpeichern  = 1                ' für Version
Const ohneSpeichern = 0
Const X = 1                            ' zur besseren Übersicht
Const Y = 2
Const Z = 3
Const XDirektion     = 0               ' Drehrichtung bei +Zahl
Const YDirektion     = 0               ' Drehrichtung bei +Zahl
Const ZDirektion     = 1               ' Drehrichtung bei +Zahl
Const FRQMax         = 65535           ' höchst zulässige Impuls- Frequenz
Const FRQMin         = 30000           ' unterste Impulsfrequenz
Const RampSchwelle   = 46000           ' =< geht stop/start/Drehrichtung ändern
Const Rate           = 25              ' Geschwindigkeit der Rampe > schneller
Const EN_RST         = 3               ' Schaltet CNC Treiber Enable ab (=1)
Const D5_EEProm      = 32000           ' Speicherplatz in Byte

EN  Alias Portd.7: DDRd.7=1: Portd.7=1 ' Enable=0 (aktiv)
ZD  Alias PortC.0: DDRC.0=1: PortC.0=1 ' Z-Richtung (Direction)
ZP  Alias PortC.1: DDRC.1=1: PortC.1=0 ' Z-Pulse (Geschwindigkeit)
XP  Alias PortC.4: DDRC.4=1: PortC.4=0 ' X-Pulse (Geschwindigkeit)
YP  Alias PortC.3: DDRC.3=1: PortC.3=0 ' Y-Pulse (Geschwindigkeit)
YD  Alias PortC.2: DDRC.2=1: PortC.2=1 ' Y-Richtung (Direction)
XD  Alias PortC.5: DDRC.5=1: PortC.5=1 ' X-Richtung (Direction)
ZS  Alias PinC.6 : DDRc.6=0: Portc.6=1 ' Z-Grenzschalter für autom.Einrichtung
XS  Alias PinD.3 : DDRD.3=0: PortD.3=1 ' X-Grenzschalter
YS  Alias PinD.2 : DDRD.2=0: PortD.2=1 ' Y-Grenzschalter
ZFG Alias PinA.2 : DDRA.2=0: PortA.2=0 ' Z-FLAG Signal bei Überlast
YFG Alias PinA.3 : DDRA.3=0: PortA.3=0 ' Y-FLAG Signal bei Überlast
XFG Alias PinA.4 : DDRA.4=0: PortA.4=0 ' X-FLAG Signal bei Überlast

'SC Alias PinA.0 : DDRA.0=0: PortA.0=1 ' SCL nur testweise
'Sd Alias PinA.1 : DDRA.1=0: PortA.1=1 ' SDA
B1 Alias Porta.7: DDRa.7=1: Porta.7=0  ' Beep (Piezo)

S1 Alias  Pind.4 : DDRd.4=0: Portd.4=1 ' Optional Bedienteil
S4 Alias  Pind.5 : DDRd.5=0: Portd.5=1 ' Optional Bedienteil
S3 Alias  Pind.6 : DDRd.6=0: Portd.6=1 ' Optional Bedienteil
S2 Alias  Pinb.1 : DDRb.1=0: Portb.1=1 ' Optional Bedienteil

NC1 Alias PortC.7: DDRC.7=1: PortC.7=1 ' nicht verwendet
OP1 Alias Portb.2: DDRb.2=1: Portb.2=0 ' Optional
OP2 Alias Portb.3: DDRb.3=1: Portb.3=0 ' Optional
K1  Alias Portb.4: DDRb.4=1: Portb.4=0 ' Relais K1
Lic Alias PortA.5: DDRA.5=1: PortA.5=0 ' Licht
Pum Alias PortA.6: DDRA.6=1: PortA.6=0 ' Pumpe Ausganbg X2 Pin5 LowAktiv

DDRA.0=1
DDRA.1=1
Config Sda = PortA.1                    ' Pins für TWI konfigurieren
Config Scl = PortA.0

Open "COMB.0:128000,8,N,1" For Output As #1  ' TXD über ISP Pin4 (int.Terminal)

' ---------------Declaration: Schrittmotor Ansteuerung ------------------------
Declare Sub StepMot (ByVal SX as Single, ByVal SY as Single, _
                               Byval Sz As Single , Byval Fafo As Word)
' ---------------- DAC konfigurieren --------------------------------
Dim KomBits as Byte : KomBits = &B0000_0000  ' KommandoBits
Dim DatBits as Byte : DatBits = &B1100_1000  ' DatenBits
Declare Sub Drehzahl(ByVal Value As Word)   ' 0-10V Uaus X2 Pin2+1

' -------------------- UART Kommunikation ------------------------------------
Const RX_TimeOut = 200                 ' RX_TimeOut = Wartezeit
Dim W As Word                          ' Word Variablen benötigen wenig Speicher
Dim W1 as Word                         ' ADC Wert als Zwischenspeicher
Dim W2 as Word                         ' ADC Wert als Zwischenspeicher
Dim B as Byte                          ' Variable für Inkey
Dim Lng as Byte                        ' Globale verwendung für Länge
Dim A$  As String * 5                  ' Global zB.D5_EEPromSpeichern
Dim B$ As  String * 40                 ' UART über USB -- IsCharWaiting()---
Dim Txt As String * 80
DIM RXIn as Integer                    ' RXIn = (n) Daten eingetroffen.
Dim RXWn as Integer                    ' RXWn = Warte auf weitere Daten
Dim BFA              as Byte           ' für ForNext Zähler in FahrAuftrag
Dim BSel             as Byte           ' ForNext Zähler in Select
Dim BVal             as Byte           ' Global zB.FahrAuftrag,
Dim DWNext           as DWord          ' Global zB.D5_EEPromSpeichern
Dim SX               as Single         ' Anzahl Schritte in X Richtung
Dim SY               as Single         ' Anzahl Schritte in Y Richtung
Dim SZ               as Single         ' Anzahl Schritte in Z Richtung
Dim Fafo As Word                        ' Geschwindigkeit G1-3 variabel default
DIM AblaufProgram    as Byte           ' start mit Taste 1 = Programmablauf
DIM SekCount         as Byte
Dim PRG_Automat      as Boolean        ' =1 Sprung zu FahrAuftrag:
Dim DrehzSpindel     as Byte           ' wird vom PC bestimmt
Dim FrasD            as Single         ' FräserDurchmesser wird vom PC bestimmt
Dim TestC            as Byte
Dim CountEN_RST      as Word           ' Todmann-Zähler für CNC Treiber Enable
Dim CountEE_Frei     as Word           ' Zählt freien Speicherplatz für QSO

Dim IZwRe            as Integer        ' global Verwendung für ZwischenRechner

DIM G1 as Word  : G1 = 63000           ' Fahrgeschwindigkeit ohne Fräsen X,Y,Z
Dim G2 as Word  : G2 = 50000           ' Fahrgeschwindigkeit mit Fräsen X,Y
Dim G3 as Word  : G3 = 40000           ' Eintauch Geschwindigkeit Z

' ---------------------  Deklarationen  --------------------------------------
Declare Sub SendeIdent()
Declare Sub SoftwareVersion (ByVal EEPromSp as Byte)
Declare Sub Selektor (ByVal Text as String)   ' macht die Auftragsverteilung
Declare Sub PosNullFahrt()             ' erkennt Nullposition durch Endschalter
Declare Sub CheckKnoepfe()
Declare Function LeseData(Byval Zeile as Byte )as String ' vorläufig zum Test

' ----------------   Timer konfigurieren  ------------------------------------
Config Timer1 = Timer, Prescale = 1    ' 16 Bit Timer als variabler Impuls-
On Timer1 Tim1ImpulsG                  ' generator für Schrittmotore

Config Timer2 = Timer, Prescale = 1024 ' 1.)Todmannschaltung für CNC Treiber
On Timer2 Tim2Schleife                 '

Enable Timer1                          ' wird erst im Sub StepMod gestartet
Stop Timer1: StepFertig = 1            ' somit bereit für neuen Auftrag
Enable Timer2
Enable INTERRUPTS                      ' allgemein erforderlich
' ---------------------------------------------------------------------

Call SoftwareVersion (mitSpeichern)    ' Bei Neustart immer SoftwareVersion

Sound B1,300,500


Do

  'Abfrageroutine der seriellen Schnittstelle (RXD) über USB --------------
  'Diese Anordnung empfängt 1-15 Zeichen.

  IF Ischarwaiting() = 1 Then          ' wenn UART Register empfängt
    B = Inkey()                        ' Empfangsinhalt über RXD
    If B = 10 then
      RXWn = RX_TimeOut
     Else
      B$ = B$ + chr(B)
      INCR RXIn
    End If                                        ' angekommene Zeichen zählen.
    RXWn = 0                           ' Warteschlange zurück setzen
  Else
    IF RXIn > 0 Then                   ' wenn Zeichen empfangen wurden,
       INCR RXWn                       ' Empfangs- Timeout zählen
       IF RXWn => RX_TimeOut Then      ' wenn erreicht, dann
         Print #1 ,"B$:"; B$
         Call Selektor(b$)             ' Daten ausgeben
         RXIn = 0 : B$=""              ' Zeichenzähler und Datenstring
       End IF
    End IF                             ' Warteschlange stoppen
  End IF

  Debounce XS , 1 , SwXS , Sub         ' Fahrweg Begrenzung wird in Tim1ImpulsG:
  Debounce YS , 1 , SwYS , Sub         ' erkannt und nur diese Richtung gestoppt
  Debounce ZS , 1 , SwZS , Sub         ' Zuerst muss Z hoch fahren !

 'Call CheckKnoepfe                    ' für abgesetzte Handbedienung
  Debounce S1 , 0 , Tast1 , Sub        ' S1 ["S"] Diese Tasten werden über X5
  Debounce S2 , 0 , Tast2 , Sub        ' S2 ["2"] (Bedienteil- seperat) ange-
  Debounce S3 , 0 , Tast3 , Sub        ' S3 ["3"] steuert - man kann auch ein
  Debounce S4 , 0 , Tast4 , Sub        ' S4 ["R"]  AVR Kit daran koppeln.

Loop

Sub CheckKnoepfe()
   Debounce S1 , 0 , Tast1 , Sub       ' S1 ["S"] Diese Tasten werden über X5
   Debounce S2 , 0 , Tast2 , Sub       ' S2 ["2"] (Bedienteil- seperat) ange-
   Debounce S3 , 0 , Tast3 , Sub       ' S3 ["3"] steuert - man kann auch ein
   Debounce S4 , 0 , Tast4 , Sub       ' S4 ["R"]  AVR Kit daran koppeln.
End Sub

SwXS:
  GrenzSchalter(X)=1+XD ' stopt in "Tim1ImpulsG:" die Fahrt (Richtungsabhängig)
Return                  ' aber nicht in entgegengesetzter Richtung, damit der
                        ' Antrieb den GrenzTaster wieder schliesst.
SwYS:                   ' WICHTIG: die AbsolutPosition wird auch gestoppt.
  GrenzSchalter(Y)=1+YD ' hier ist das Gleiche in Y-Richtung
Return

SwZS:
  GrenzSchalter(3)=1+ZD
Return

Tast1:
  'Sound B1,200,200
  Print #1 ,"S1"
  'Selektor ("QSO:1000:2000:0")

  'Timsk.toie1 = Not Timsk.toie1        ' Timer1 ein/aus geschaltet
  'Sound B1,400,400
  'Print #1 , "Erg.:"; LeseData(3)
  Call StepMot (-1000,1000,1000,G3)

Return

Tast2:
  Print #1 ,"S2"
  Call StepMot (-1000,1000,1000,G2)
 'Sound B1,200,400
 'Selektor ("QTC:?")
 'Selektor ("Spindel:1")
 'Selektor ("Start:4000:2000:Z1:G1")
 'Sound B1,400,400

Return

Tast3:

 'Sound B1,200,400
 Print #1 ,"S3"
 Call StepMot (1000,-1000,-1000,G2)
 'Selektor ("Spindel:0")
 'Selektor ("Start:-4000:-2000:Z1:G1")
 '

Return

Tast4:
 'Sound B1,200,400
 Print #1 ,"S4"

 Call PosNullFahrt()
 'Selektor ("Not Halt::::")

  'DWNext = 12
  'B =  R_EE24Cxx (24CA1,DWNext)
  'Print #1,  "Rec: ";CHR(B);" (";B;")"



Return


' --------------------- Sub Selektor ---------------------------------------
'Aufgabe   : externe Kommandos über USB werden hier verarbeitet.
'Parameter : RXIn(Anzahl Zeichen) / B$(Text) / B(Byte-Wert)
'Ausgabe   : je nach Kommando
'Parameter : "n:4000:2000:ZD:G1"  (Eine Stringvariable, die vom PC kommt)
'             I   I    I  I  I_ Geschwindigkeit-bzw.noch offen- kann auch intern bestimmt werden.
'             I   I    I  I____ Z- Richtung (ZU=Up) (ZD=Dn) (Z0=keine Schritte)
'             I   I    I_______ Y- Fahrweg als Single
'             I   I____________ X- Fahrweg als Single
'             I________________ Kennung für Select-Case,
'LeÄnd     : 2015-12-30
'---------------------------------------------------------------------------

Sub Selektor (Text)
  AnzahlSplitArrays = Split(Text, Arry(1), ":")  ' der Text  wird
  '                                     mit Split

  ' Print #1, AnzahlSplitArrays;"/";Arry(1);"/";Arry(2)
  Select case Arry(1)  ' hier steht das erste Steuerzeichen-Länge undefiniert
    Case "ID"
       Print TYP;":"; MODELL;":"; HERSTELLER;":"; SOFTVERSION; Chr(10) ;
       Print #1, TYP;":"; MODELL;":"; HERSTELLER;":"; SOFTVERSION
       Exit Sub

    Case "POS"
        Print StepAbsPos(x) ; ":" ; StepAbsPos(y) ; ":" ; StepAbsPos(z) ;
    Case "Licht"
      IF Arry(2)="?" Then
        Arry(2) = STR(Lic)
       Else
        BVal = BinVal(Arry(2)): Lic = BVal.0
        Arry(2) = STR(Lic)
      End IF
    Case "Pumpe"
      IF Arry(2)="?" Then
        Arry(2) = STR(Pum)
       Else
        BVal = BinVal(Arry(2)): Pum = BVal.0
        Arry(2) = STR(Pum)
      End IF
    Case "Spindel"
      IF Arry(2)="?" Then
        Arry(2) = STR(K1)
       Else
        BVal = BinVal(Arry(2)): K1 = BVal.0
        Arry(2) = STR(K1)
      End IF
    Case "Drehzahl"
      IF Arry(2)="?" Then
        Arry(2) = STR(DrehzSpindel)
       Else
        DrehzSpindel = Val(Arry(2))
        Call Drehzahl(DrehzSpindel)
        BVal = DrehzSpindel
      End IF
    Case "B" : Sound B1,300,500

    Case "E" ' fragt immer den Absolutwert, auch während der Fahrt
      Arry(2) = Str(StepFertig) : Arry(3) = Str(StepAbsPos(X))
      Arry(4) = Str(StepAbsPos(Y)) : Arry(5) = Str(StepAbsPos(Z))
    Case "G" : Gosub Geschwindigkeit  ' {Mark5}

    Case "Not Halt"
      'Timer1.3 = Not Timer1.3
      Stop Timer1
      Print #1,"Stop:";Timer1.3
      'Sound B1,300,500

    Case "Start"              ' führt die FräsBefehle die über UART kommen
      Sound B1,300,500
      Gosub Fahrauftrag       ' zB.: "Start:-4000:-2000:Z1:G1"
      'Print #1 ,"AnzahlSplitArrays  :";AnzahlSplitArrays

    Case "Pos0" : PosNullFahrt   '{Mark6}

    Case ">"  : Gosub Einzelfahrt
    Case "<"  : Gosub Einzelfahrt
    Case "A"  : Gosub Einzelfahrt
    Case "V"  : Gosub Einzelfahrt
    Case "ZUp": Gosub Einzelfahrt
    Case "ZDn": Gosub Einzelfahrt

        ' -> maschine
        ' COD:Y120:X200:Z2CHR(10)
        ' <-- CODA:4711

        ' -> maschine
        ' COD:Y122:X220:Z2CHR(10)
        ' <-- CODA:4711


  End  SELECT
  Txt = Space(80)
  Txt = Arry(1)                        ' Neu erstellen der Antwort mit den
  For BSel = 2 to AnzahlSplitArrays    ' aktuellen Daten aus
    Txt = Txt + ":"                    ' stellt den Befehl mit aktuellen Daten
    Txt = Txt + Arry(BSel)             ' wieder her
  Next BSel
  ' Stop Timer1
  'Waitms 100
  Print Txt ; Chr(10) ;
  Print #1, "Antwort:"; Txt
  ' Start Timer1
  Txt = ""

  'Sound B1,300,500
End sub

' =================== aus Selektor zur Abfrage oder Aktualisierung ==========

Einzelfahrt:
  SX = 0 :SY = 0: SZ = 0 : FaFo = G1

  Select case Arry(1)
    Case ">"  : SX = Val(Arry(2))
    Case "<"  : SX = Val(Arry(2))
    Case "A"  : SY = Val(Arry(2))
    Case "V"  : SY = Val(Arry(2))
    Case "ZUp": SZ = Val(Arry(2))
    Case "ZDn": SZ = Val(Arry(2))
  End Select
  Print #1 , "SX:";SX;" SY:";SY;"SZ:";SZ
  call StepMot(SX, SY, SZ, FaFo)

Return

StartOnOff:
  Sound B1,300,500

Return

EndUndAbsPos:

 IF AnzahlSplitArrays = 5 then
    Arry(2) = Str(StepFertig): Arry(3) = Str(StepAbsPos(X))
    Arry(4) = Str(StepAbsPos(Y)) : Arry(5) = Str(StepAbsPos(Z))
 End IF

Return
' ------------------------------------------------------------------------
Geschwindigkeit:

  IF Arry(2) = "?" Then
    Arry(2) = Str(G1): Arry(3) = Str(G2): Arry(4) = Str(G3)
    Else
    G1 = Val(Arry(2)): G2 = Val(Arry(3)): G3 = Val(Arry(4))
    Arry(2) = "?": GoTo Geschwindigkeit
  End IF

Return


' ------ diese Schleife ist nur für interne Zeitgesteuerte Prozesse -----------
Tim2Schleife:

  INCR SekCount
  If SekCount > 55 Then
    SekCount = 0

    ' ----------------- Todmannschaltung für CNC Treiber Enable --------------
    ' Erklärung: Timer1 ist aus, wenn die CNC-Treiber nicht angesteuert werden
    ' Wenn also die Maschine nicht läuft, dann brauchen die Treiber auch nicht
    ' unnötiger Weise Strom fließen zu lassen.
    INCR CountEN_RST                   '
    IF Timer1.3 = 1 and EN = 0 Then    ' Timer1.3 ist aus - EN=0(An) dann
     Else                              ' dann nach Const EN_RST (Zeit) aus
      CountEN_RST = 0
    End IF
    IF CountEN_RST => EN_RST Then EN = 1 ' wenn EN=1, dann CNC-Treiber aus

    Print #1 , "Timer1.3 =";Timer1.3;" Step fertig:";StepFertig
    Print #1 , "CountEN_RST => EN_RST ";CountEN_RST;"=";EN_RST;" EN=";EN

    IF XS = 1 Then Sound B1,600,300 : waitms 100
    IF YS = 1 Then Sound B1,700,350 : waitms 100
    IF ZS = 1 Then Sound B1,800,400

   ' Print #1 , "XS:";XS;" YS:";YS;"ZS:";ZS

  End IF

Return
'-----------------------------------------------------------------------------

'-----------------------------------------------------------------------------
'Aufgabe   : 3 Achsen Schrittmotor Software mit automatischer Rampensteuerung
'Parameter : SX/SY/SZ = Anzahl Schritte
'            FaFo=Drehzahl,wobei FaFo > RampSchwelle,Rampe automatisch einsetzt.
'Hinweis   : RampSchwelle,FRQMax, FRQMin und die RampenRate sind Constanten
'Ausgabe   : Global StepFakt()/ StepSoll()/ StepON()/ StepTimRST/ StepFRQ'
'LeÄnd     : 2020-03-22 / 2020-04-10 (Corona HomeWork)
Sub StepMot (SX,SY,SZ, FaFo)

  Stop Timer2
  StepFertig = 0                       ' Signalisiert Beginn der Fräsarbeit
  XD = XDirektion : StepFakt(X) = 1
  StepSoll(X) = ABS(SX)                ' Schrittanzahl immer nur Positiv
  IF SX < 0 Then                       ' Drehrichtung in Abhängigkeit von
    Toggle XD '=Direktion              ' +/- den SX/SY/SZ Schritte
    StepFakt(X) = -1                   ' fürs Zählwerk der AsolutPosition
  End IF

  YD = YDirektion : StepFakt(Y) = 1
  StepSoll(Y) = ABS(SY)
  IF SY < 0 Then                       ' - dito -
    Toggle YD
    StepFakt(Y) = -1
  End If

  ZD = ZDirektion : StepFakt(Z) = 1

  StepSoll(Z) = ABS(SZ)
  IF SZ < 0 Then
    Toggle ZD
    StepFakt(Z) = -1
   Else
  End IF

  Do                                    ' alle drei Achsen prüfen ob Pulsfolge
    INCR EBN                            ' einschalten soll StepON(EBN) = 1
    IF StepSoll(EBN) > 0 Then StepON(EBN) = 1 ELSE StepON(EBN) = 0
  Loop Until EBN => 3  :  EBN = 0

  Stepfrq = FaFo                        ' globale Variable für die gew.Frequenz

  If Fafo > Rampschwelle Then           ' ist die gewählte Frequenz höher
    StepTimRST = RampSchwelle          ' als die Rampenschwelle, dann ein-
    RampUpDn = 1                       ' schalten und StepTimRST=RampSchwelle
  ELSE
    StepTimRST = StepFRQ               ' Timer Reset = Soll Frequenz(StepFRQ)
    RampUpDn = 0                       ' Rampe aus
  END IF

   'Print #1 ,"Timer start"
  EN = 0 : Start Timer1                ' Enable & Timer an. Die eigentliche
                                       ' Mimik liegt in der Timer Schleife
                                       ' namens "Tim1ImpulsG". Die wird durch
  'Print #1 ,"EN=";EN                  ' Timer1 getacktet und die Geschwindig-
                                       ' keit gibt StepTimRST vor.
End Sub


'----------------------- Tim1 Impuls Geber ------------------------------------
' wird von Sub StepMot gestartet

Tim1ImpulsG:


  Select Case GrenzSchalter(X)     ' Diese Einrichtung stoppt die jewilige
    Case 1                         ' Achse sofort wenn der Grenzschalter
      IF XD = 0 Then               ' erreicht ist. Lässt aber auch zu, dass die
        StepOn(X) = 0              ' entgegen gesetzte Richtung weiterhin
       Else                        ' funktioniert.
        GrenzSchalter(X) = 0
      End IF
    Case 2
      IF XD = 1 Then
        StepOn(X) = 0
       Else
        GrenzSchalter(X) = 0
      End IF
  End  Select

   Select Case GrenzSchalter(Y)
    Case 1
      IF YD = 0 Then
        StepOn(Y) = 0
       Else
        GrenzSchalter(Y) = 0
      End IF
    Case 2
      IF YD = 1 Then
        StepOn(Y) = 0
       Else
        GrenzSchalter(Y) = 0
      End IF
  End  Select

   Select Case GrenzSchalter(Z)
    Case 1
      IF ZD = 0 Then
        StepOn(Z) = 0
       Else
        GrenzSchalter(Z) = 0
      End IF
    Case 2
      IF ZD = 1 Then
        StepOn(Z) = 0
       Else
        GrenzSchalter(Z) = 0
      End IF
  End  Select

  XP = StepOn(X)                       ' Achse einschalten wenn StepOn(X)=1
  StepIst(X) = StepIst(X) + StepOn(X)  ' Anzahl Schritte für X-Achse zählen
  YP = StepOn(Y)
  StepIst(Y) = StepIst(Y) + StepOn(Y)  '        dito für Y+Z Achse
  ZP = StepOn(Z)
  StepIst(Z) = StepIst(Z) + StepOn(Z)

  ' ---------------- Absolut Positions Zähler --------------------------------
  IZwRe = StepFakt(X) * StepOn(X)      ' StepFakt(X) beinhaltet 1 oder -1 und
  StepAbsPos(X) = StepAbsPos(X) + IZwRe' StepOn(x) ist 1 wenn X-Fahrweg an ist
                                       ' somit incrementiert StepAbsPos(X) hoch
  IZwRe = StepFakt(Y) * StepOn(Y)      ' oder runter. Das Gleiche gilt für Y+Z
  StepAbsPos(Y) = StepAbsPos(Y) + IZwRe' Die Ermittlung der Absolut Position ist
                                       ' wichtig damit am Schluss die Maschine
  IZwRe = StepFakt(Z) * StepOn(Z)      ' wieder auf Null zurück fährt. Außerdem
  StepAbsPos(Z) = StepAbsPos(Z) + IZwRe' werden diese Werte nach jedem Zwischen-
                                       ' schritt zum PC übertragen. Derzeit im
                                       ' Polling Verfahren im Selektor unter "E"

  IF RampUpDn > 0 Then                 ' RampUpDn=(0/1/2)entscheidet Sub StepMot
  '                                    ' 0=keine 1=auf 2=abschwellen
  ' Diese Sektion ermittelt vor und nach dem Hochfahren der Rampe ob von einer
  ' der drei Achsen der Fahrweg schon erreicht ist und fährt dann alle Achsen
  ' langsamer, damit die Motoren nicht abruppt stehen bleiben oder Anfahren.
    IF XP = 1 And RampDnSw(X) = StepIst(X)  Then RampUpDn = 2
    IF YP = 1 And RampDnSw(Y) = StepIst(Y)  Then RampUpDn = 2
    IF ZP = 1 And RampDnSw(Z) = StepIst(Z)  Then RampUpDn = 2

    Select Case RampUpDn
      Case 1                            ' Rampe fährt hoch und zählt um entspr.
        IF StepTimRST < StepFRQ Then    ' wieder herunter zu fahren (am Ende)
          StepTimRST = StepTimRST + Rate'
          INCR RampCount
          RampDnSw(X)= StepSoll(X) - RampCount ' Schrittzahl berechnen wann
          RampDnSw(Y)= StepSoll(Y) - RampCount ' die jeweilige Achse wieder
          RampDnSw(Z)= StepSoll(Z) - RampCount ' mit dem runter fahren beginnt.
         ELSE
          RampCount = 0                   ' in StepFRQ festgelegte Frequenz
        End IF                            ' erreicht- zählen beendet.
      Case 2
        IF StepTimRST > RampSchwelle Then ' wieder herunter fahren, es sei denn
          StepTimRST = StepTimRST - Rate  ' die Anzahl Schritte wurden von
        End IF                            ' einer der 3Achsen schon erreicht.
    End Select                            ' und wird beendet, dann schaltet
                                          ' diese Achse wieder auf hoch fahren
   Else                                   ' um.
    StepTimRST = StepFRQ                  ' hier ist der Fall = Rampe aus
  End IF

  IF XP = 1 And StepIst(X) = StepSoll(X) then ' sind die regulären Anzahl
    StepOn(X)   = 0 : RampUpDn = 1        ' Schritte erreicht, wird die Achse
    RampDnSw(X) = 0                       ' abgeschaltet und Rampe aufwärts
    StepIst(X)  = 0                       ' wieder eingeschaltet.
  End IF

  IF YP = 1 And StepIst(Y) = StepSoll(Y) then
    StepOn(Y)   = 0 : RampUpDn = 1
    RampDnSw(Y) = 0
    StepIst(Y)  = 0
  End IF

  IF ZP = 1 And StepIst(Z) = StepSoll(Z) then
    StepOn(Z)   = 0 : RampUpDn = 1
    RampDnSw(Z) = 0
    StepIst(Z)  = 0
  End IF

  IF XP = 0 and YP = 0 and ZP = 0 Then  ' erst wenn alle Achsen aus sind
    Stop Timer1                         ' Timer aus (Enable später aus)
    XD=0 : YD=0 : ZD= 0                 ' spart Steuerstrom
    StepFertig = 1                      ' Die Info wird durch POLLING abgefragt.
    Print #1, "StepEnd"
    Print "StepEnd"                     ' Gibt Fertigmeldung über UART aus
    Start Timer2
  End IF

  XP = 0 : YP = 0 : ZP = 0              ' dadurch ensteht ein Nadelimpuls
  Timer1 = StepTimRST                   ' StepTimRST bestimmt das Zeitverhältnis

Return



'------------------------------DAC MCP4726-----------------------------------

'Aufgabe   : Den DAC MCP4726 über TWI ansteuern.
'Parameter : Value als Word Variable erwartet 0 bis 100%
'Ausgabe   : am Pin1 des MCP4726 kommt dann 0-5Volt heraus,belastbar mit ca.5mA
'Hinweis   : ursprünglich war das das Sub : MCP4726
'LeÄnd     : 15.12.2014 / 18.01.2022
Sub Drehzahl(Value As Word)
  Value = Value * 40                    ' Dreisatz 100% = 4095.
  KomBits = &B0000_0000
  KomBits = KomBits or High(Value)      ' Bit7-4= Kommando, Bit3-0 = MSB(Value)
  DatBits = Low(Value)                  ' DatBit ist LSB(Value)

  I2cstart                              ' Starte TWI
  I2cwbyte &B1100_0000                  ' IC Aufrufen (Bit0=Low für schreiben)
  I2cwbyte KomBits                      ' KommandoBit7-4 + MSB(Value)
  I2cwbyte DatBits                      ' LSB Value
  I2cstop

End Sub





'------------------------------------------------------------------------------
' Von Sub StepMot (SX,SY,SZ, FaFo) wird jeweils der Timer1 eingeschaltet um die
' Schrittmotoren ensprechend der Koordinaten an zu steuern. Ist dieser Prozess
' beendet springt das Programm zum Gosub FahrAuftrag damit der Schritt
' ausgeführt werden kann.
'DIM BFA as Byte

FahrAuftrag:

  IF AnzahlSplitArrays <> 5 Then Return ' die SteuerungsInfo muss 5 Felder haben
                                         ' das Arry() wird im Sub Selektor
  For BFA = 1 to AnzahlSplitArrays                ' aufgefüllt
  ' Print #1 ,"Arry(";BFA;")";Arry(BFA)
    Select Case BFA
      Case 2
        IF Arry(BFA) ="End" then
           Stop Timer1
           Sound B1,500,500
           Return
        End IF
        SX = Val(Arry(BFA))
      Case 3
        SY = Val(Arry(BFA))
      Case 4
        SZ = 0 : FaFo = G1
      Case 5
        Select Case Arry(BFA)          ' dies Feld sollte ich frei lassen für etwas
          Case "G1" : FaFo = G1        ' woran ich jetzt noch nicht dachte
          Case "G2" : FaFo = G2        ' die gewählte Geschwindigkeit höngt
          Case "G3" : FaFo = G3        ' nämlich von der Gangart ab. Ob nunmal
                                       ' das Blech bearbeitet wird, oder ob er
        End Select                     ' nur schnell auf Null fährt...
                                       ' G1=Sehr schnell,G2=Schnell,G3=langsam
    End Select
  Next BFA
  'Print #1 ,"StepMot (";SX;",";SY;",";SZ;",";FaFo;")"
  Call StepMot (SX,SY,SZ,FaFo)

 Return


 ' ---------------------------- NullPunktFahrt ------------------------------


 Sub PosNullFahrt ()
   'Call StepMot (1000,-1000,-1000,G3)' das sind die Werte für weg von Null
  '(
   IF ZS = 1 Then
     StepIst(Z) = 0 : StepSoll(Z) = 0
     Call StepMot (0,0,-1200,G3)
     Do : Loop Until StepFertig = 1
    Else
     StepSoll(Z)= 60000
   End IF

   IF YS = 1 Then
     StepIst(Y) = 0 : StepSoll(Y) = 0
     Call StepMot (0,-1200,0,G3)
     Do : Loop Until StepFertig = 1
    Else
     StepSoll(Y)= 80000
   End IF

   IF XS = 1 Then
     StepIst(X) = 0 : StepSoll(X) = 0
     Call StepMot (1200,0,0,G3)
       Do : Loop Until StepFertig = 1
    Else
     StepSoll(X)= -80000
   End IF

   Print #1 , "StepM"

   Call StepMot (StepSoll(X),StepSoll(Y),StepSoll(Z),G2)

   StepIst(X) = 0 : StepSoll(X) = 0
   StepIst(Y) = 0 : StepSoll(Y) = 0
   StepIst(Z) = 0 : StepSoll(Z) = 0
   Do : Loop Until StepFertig = 1
  ')
   Call StepMot (1000,-1000,-1000,G2)

   Print #1 , "806"
   Do : Loop Until StepFertig = 1
   Print #1 , "808"



 End Sub
' {Mark6}

' ---------------------------------------------------------------------------
'Aufgabe   : Über USB kommt einmal zum Neustart die Abfrage "ID". Dieses
'            Sub gibt dann eine genormte Meldung ab zur Identifikation.
'RS:26-05-2022

Sub SendeIdent()
  Print TYP;":"; _
  MODELL;":"; _
  HERSTELLER;":"; _
  SOFTVERSION; _
  "*"
End Sub
' ----------------------------------------------------------------------------

 Test:


   IF StepFertig = 1 Then INCR AblaufProgram  ' immer wenn Maschine steht
   Print #1 , "Ablauf: ";AblaufProgram

   Select Case AblaufProgram

     Case 1 : Call StepMot (14000,9000,0,G1)  ' Fahrweg

     Case 2 : Call StepMot (0,0,-3000,G3)     ' Fraser Ab

     Case 3 : Call StepMot (2000,0,0,G2)      ' Rechteck

     Case 4 : Call StepMot (0,1000,0,G2)

     Case 5 : Call StepMot (-2000,0,0,G2)

     Case 6 : Call StepMot (0,-1000,0,G2)

     Case 7 : Call StepMot (0,0,500,G3)       ' Fraser hoch

     Case 8 : Call StepMot (-14000,-9000,2500,G1)

     Case 9
       'Print #1 , "Case9: ";AblaufProgram
       AblaufProgram = 0
   End Select


   Return

'-----------------------------------------------------------------------------
'Aufgabe   : Bei Neustart und nach dem Brennen Name und Datum im Terminal
'            ausgeben und auf Wunsch auch im EEProm eintragen. Auch nach Jahren
'            kann man den EEProm auslesen um die Software Version zu ermitteln.
'Beispiel  : Call SoftwareVersion (mitSpeichern) : mitSpeichern = 1
'Delare    : Declare Sub SoftwareVersion (ByVal EEPromSp as Byte)
'LeÄnd     : 2022-09-06
Sub SoftwareVersion (EEPromSp)

  Local Adress  as Byte                      ' InterpolierPunkt
  Local Laenge  as Byte                      ' für EndPunkt und TextLänge
  Local Zahler  as Byte                      ' Zähler
  Local byWert  as Byte                      ' ASCII Wert eines einzelnen Str.
  Local EES$    as String * 20               ' String dimensionieren
  Local Txt$    as String * 50

  Print #1 , CHR(12) : Print #1,
  Txt$   = Version(3)
  Print #1 , "* "; Txt$; " *"                ' erscheint stets ab zweiter
  Laenge = Len(Txt$)                         ' Zeile im Terminal
  Laenge = 32 - Laenge
  Txt$   = String(Laenge , 45) + Txt$        ' 42=* / Text Rechtsbündig
  EES$   = Version(1)
  Print #1 , "  "; EES$                      ' dritte Zeile im Terminal
  If EEPromSp = mitSpeichern Then            ' (beiNeustart)
    Txt$   = Txt$ + Left(EES$,17)
    Laenge = Len(Txt$)
    Zahler = 1
    Do
      EES$ = Mid(Txt$,Zahler,1)
      Adress = Zahler -1 : byWert = ASC(EES$)' Adresse fängt beu Null an
      WriteEeProm byWert, Adress             ' seriell ins EeProm schreiben.
      INCR Zahler
    Loop Until Zahler = Laenge
  End IF

End Sub




'-----------------------------------------------------------------------------
'Aufgabe   : LeseData(aus einer bestimmten Zeile)
'            Ermöglicht Werte in angegebenen DATA-Anweisungen zu lesen, indem
'            der Datenzeiger auf den Anfang der Datenanweisung gesetzt wird.
'            Mit LeseData(Zeile)kann man jede gewünschte Zeile lesen.
'Hinweis   : Data Zeilen können auch hintereinander geschrieben werden
'Declare   : Declare Function LeseData(Byval Zeile as Byte )as String
'Syntax    : Text = LeseData(ByteWert 1-255) : Print Text
Function LeseData(Zeile)
  Local Position as Byte
  Local Text as String * 26
  Position = 0
  Restore Data1                        ' "Data1" muss dem Namen des Speichers
  Do                                   ' entsprechen, eine Variable stattdesen,
    INCR Position                      ' wird nicht akzeptiert (leider)
    Read Text
  Loop until Position = Zeile
  LeseData = Text
End Function


Data1:
  DATA "Ex:2000:1000:Z2"
  DATA "Ex:12001:1000:Z1"
  DATA "Ex:12001:9001:Z1"
  DATA "Ex:2000:9001:Z1"
  DATA "Ex:2000:1000:Z1:End"