# CNC26 – Entwicklungsstand

## 30.12.2026 Umgebung, Einrichten geteilt, ein Start

- Neuer Balken Umgebung mit Schalttasten (Schaltzeichen) und Pumpenreglern; Einrichten in XY und Z geteilt; Schieber mit fester Breite.
- Zweiter Programmstart wird abgebrochen. Beim Beenden gehen Spindel und Pumpe aus.
- Laptop-Paket: eine einzige Exe (self-contained). Bei Updates nur diese ersetzen.
- Offen: an der Maschine prüfen; X-Endschalter (schwankende X-Messung, Anschlaggeräusch); Automatikprüfung scheitert gelegentlich.

## Stand 29.12.2026 (Pumpentakt an der Maschine getestet, Firmware V11)

- **30.12.:** Z-Frage heißt "Stimmt die Höhenposition des Fräsers (Z) noch?" (Ja fräst sofort), mit "Künftig nicht mehr fragen" (Einstellungen unten; nach Werkzeugwechsel wird immer gefragt). Eintauchtiefe wirkt während des Fräsens ab dem nächsten Bahnstück. Linie, Kreis, Rechteck auch durch Ziehen. An der Maschine noch nicht geprüft.
- **Feinschliff (29.12. abends):** "Leerfahrten" heißt "Wege ohne Fräsen"; Tooltips auch an gesperrten Tasten; Fensterlage wird auch nach Verschieben gemerkt, Prüfprogramme nutzen dafür einen eigenen Zweig; Hilfe aktualisiert (42 Themen). Taste "Stopp" in Einrichten entfernt (30.12.), "Abbruch" bricht auch Nullfahrt und Werkzeugwechsel ab. Offen: Target-Export-Anleitung, Laptop einrichten.
- **Ansicht Bearbeiten (29.12.):** Werkzeuge als 3D-Tasten über der rechten Spalte, "Steuerungen" bleibt sichtbar; Menü "Zeichnung" heißt "Fräsen", Bearbeiten orange markiert; Strg+Entf löscht; Z-Werte im Raster, 3D-Pfeile an den Zahlenfeldern. Offen: Fräser-Grafik. Gesamtprüfung ohne Argument bricht schon länger bei "Reiter 2: 6 statt 4 Felder" ab.
- **Absturz behoben (29.12.):** Loslassen der Maustaste links oder oberhalb eines Elements löste eine OverflowException im Klickfilter aus. Prüffall in der Automatikprüfung ergänzt.
- **Plastisches Aussehen ergänzt (29.12.):** Schieber mit oranger Füllung und gewölbtem Griff, Knöpfe in "Einrichten" und Symbolleiste in 3D. Nur Darstellung; Prüfungen im letzten Durchgang alle bestanden.
- **Plastische Tasten (29.12. abends):** 3D-Knöpfe, "Steuerungen" unten rechts auf Höhe der Diagnose, Start/Pause/Stopp nicht mehr in der Symbolleiste (Abbruch ersetzt Stopp). Automatikprüfung unzuverlässig (7 von 10; "Pause verändert Position" und "kein Ergebnis", beides schon vor dem Umbau beobachtet). An der Maschine noch nicht geprüft.
- **Frage an der Starttaste ohne Z-Null (29.12.):** "Z-Null neu einrichten?" Nein = Fräser steht noch auf Überfahrhöhe, Fräslauf startet; Ja = Frage nach der Werkstückoberfläche; Abbrechen (vorausgewählt) = nichts. An der Maschine noch nicht geprüft.
- **Oberfläche nach Dieters Entwurf und Anmerkungen (29.12.):** Zeichnung mit Nullpunkt links unten direkt am Lineal, Spaltenbreite folgt dem Arbeitsbereich, Größen berücksichtigen Windows-Skalierung (125 %). Rechts runde Knöpfe (mit neuem Licht), G1-G3 und Pumpe als Schieber, Z-Werte, Feld Steuerungen (Start, Pause, Abbruch, Handfahrt per Maus; beim Bearbeiten gesperrt), Symbole in der Symbolleiste, doppelte Titelzeile entfernt. Noch nicht an der Maschine geprüft, nicht committet. Offen: Fräser-Grafik; Ansicht Bearbeiten über der rechten Spalte; Zeichnung in Fräsen umbenennen; Tasten farbig ausfüllen zurückgestellt. Prüfung --referenz berichtigt: Beim abgelehnten Start ohne XY-Bezug ist "Pumpe aus" als Telegramm erlaubt.
- **Pumpe:** hängt direkt an X2, PA6 = 1 ist EIN (ULN2003). Bisher sendete CNC26 die Polarität verkehrt herum.
- **V11 (kompiliert, an der Maschine getestet):** PUMPE:1:Impuls:Pause:: taktet die Pumpe selbst (Timer0, 1 ms), Impuls 1 bis 100 ms, Pause 1000 bis 5000 ms, PUMPE:0 stoppt. Flash 16370 von 16384 Byte, nur 14 Byte frei.
- **CNC26:** Einstellungen, Reiter „Pumpe“ mit den Schiebern Impulsbreite und Pause (Registry Software\Bork\CNC26\Pumpe).
- **Pumpe in der Automatik:** läuft nur beim Fräsen (G2, G3), aus bei Leerfahrt (G1), Pause, Stopp und Ende. Von Hand AUS bleibt aus. Beim Trennen und Beenden sendet CNC26 PUMPE:0. Noch nicht an der Maschine geprüft.
- **Z-Null beim Start:** Ist Z-Null unbekannt, fragt der rote Start zuerst, ob der Fräser noch auf Überfahrhöhe steht (Ja: Null liegt darunter, nichts wird angehoben), sonst ob er die Oberfläche berührt (Ja: hier Null, anheben). Danach beginnt der Fräslauf. Die Taste Z-Null setzen fragt immer nach der Berührung. Kein Speichern über das Programmende. Dieter am 29.12.: funktioniert an der Maschine tadellos.
- **Ohne Maschine bedienbar:** Antippen deaktivierter Maschinenknöpfe zeigt "Dafür muss die Maschine verbunden sein." Offen: Die Pumpen-Regler (Einstellungen) lassen sich beim Fräsen nicht nutzen, weil der Seitenwechsel den Lauf abbricht.
- **Pumpe ohne Antwort:** Am 29.12. brach ein Fräslauf an der Maschine mit "Pumpe EIN nicht bestätigt" ab, Ursache offen (Diagnosezeilen fehlen noch). Jetzt bis zu drei Versuche; danach Z auf Überfahrhöhe, Spindel und Pumpe AUS, X/Y bleiben stehen.
- **Prüfung --automatik:** schlägt auch mit dem letzten Commit sporadisch fehl (3 von 8 Läufen), noch nicht untersucht.
- **0,2 ms Impuls:** zurückgestellt (Dieter), Flash reicht in der V11 nicht sicher. Für die neue Steuerplatine einplanen.
## Stand 20.12.2026 (Firmware V7.7 getestet, V7.8 und Baudrate vorbereitet)

- **V7.7 an der Maschine getestet:** Dieter bestätigt, dass sie tadellos läuft. Flash 15716 von 16384 Byte (95 %, V7.6: 15926 Byte), SRAM 277 Byte frei (V7.6: 49). Der neue Befehl GZ (Z-Fahrweg) wird von CNC26 noch nicht gesendet und ist nicht an der Maschine geprüft.
- **V7.8 vorbereitet, noch nicht kompiliert und nicht getestet:** BASCOM/7029 CNC Steuerkarte/7029CNC V7.8.bas mit Anmerkungen im Änderungsverlauf. V7.7 bleibt unverändert. Neu: UART 115200 Baud (0 % Fehler statt 2,78 %), Case Else meldet ERR:0:0:0:0:BEFEHL:, Befehl B nur mit Werten 1 bis 1000, POS? liest StepAbs bei gesperrten Interrupts, StepMot rechnet die Rampe mit Word und Shift (rechnerisch gleiche Werte wie V7.7, für alle Ladewerte 46001 bis 60100 geprüft). Die Firmwarekennung meldet 7.8. Die Software-UART COMB.0 bleibt bei 128000 Baud.
- **VB.NET:** Standardbaudrate 115200 (GerProtokoll.StdBaud, AltBaud = 128000). MaschinenVerb.SuchenMitAltAsync probiert bei erfolglosem Suchlauf die andere Rate, also läuft CNC26 mit V7.7 und V7.8, unabhängig von der Reihenfolge beim Umstellen. Die Prüfung --verbindung deckt beide Richtungen und den Fall ohne Maschine ab. Der Build ist ohne Warnungen und Fehler. Die Prüfung --dauerfahrt schlug einmal in 16 Läufen mit der Meldung zum überflüssigen STOP fehl, vermutlich ein Zeitproblem des Tests und nicht die Baudrate.
- **Reihenfolge beim Umstellen:** V7.8 in BASCOM kompilieren und die Größe im Bericht prüfen, in den ATmega16 programmieren, dann CNC26 starten. CNC26 findet die Maschine automatisch und speichert 115200.
- **Einstellungen jetzt in %AppData%\CNC26:** `Grundeinstellungen.json` (Schritte/mm, Verfahrwege, Baudrate, Anzeige) liegt nicht mehr neben der .exe, sondern in `%AppData%\CNC26`. Grund: Im neuen Build-Ordner (Repo, Debug/Release) fehlte die Datei, Z-Schritte/mm war 0 und „Z-Null setzen“ brach ab. Eine alte Datei neben der .exe wird beim ersten Start einmalig übernommen (GrundDaten.AltPfad). Die Prüfprogramme setzen `CNC26_DATEN` auf einen Temp-Ordner und berühren die echten Einstellungen nicht.
- **Neu in der Oberfläche:** „Z-Null setzen“ fragt bei bereits gesetztem Z-Null nach („Null ist bereits gesetzt“, OK oder Erneut kalibrieren). Statuszeile zeigt rechts den VB-Stand (Build-Zeitpunkt) und beim Maschinen-Eintrag die Firmware-Version.
- **Z-Anfahrt (20.12.):** Die Automatik fährt Z von der Überfahrhöhe zuerst mit G1 bis 0,5 mm über die Oberfläche (`AutoBahn`, Konstante `Naehe`) und taucht erst von dort mit G3 ein. Das Hochfahren läuft schon mit G1. Die Spindel startet vor der schnellen Anfahrt. Die Prüfung `--automatik` ist auf die zwei Z-Abschnitte angepasst.
- **Firmware V7.9 vorbereitet, nicht kompiliert und nicht getestet:** BASCOM/7029 CNC Steuerkarte/7029CNC V7.9.bas = V7.8 mit `_StwMin` 10000 statt 30000. Die Prüfungen von F, G und der Justage (BM) laufen über dieselbe Konstante. VB: `FahrTempo.Min` 10000 (Firmware 7.9), `FahrTempo.Ersatz` 30000 für die Ersatzgeschwindigkeit ohne G-Vorgabe. Grenze der Hardware: Mit Prescaler 1 sind bei Ladewert 0 etwa 0,85 mm/s (Z, 266 Schritte/mm) das Minimum, 30000 entspricht 1,56 mm/s, 10000 etwa 1,0 mm/s. Noch langsamer verlangt einen größeren Prescaler (beim ATmega644 einplanen). Dieters gespeichertes G3 (30000) bleibt unverändert, G3 muss nach dem Flashen von V7.9 von Hand gesenkt werden.
- **Zeichnungsrahmen:** Oben rechts im sichtbaren Teil des Rahmens steht das Maß, abgerundet ohne Komma (z. B. „254 × 238 mm“). Es folgt dem gemessenen Verfahrbereich (nach Verbindung) oder den eingestellten Wegen.
- **Zurückgestellt (Dieter, 20.12.):** Softwareanschlag in der Handfahrt und Endschalterbremsung im Normalbetrieb kommen mit dem ATmega644. Dort auch die Frage beim Neustart, ob der XY-Nullpunkt angefahren werden soll. Eine Nullpunktsonde für Z nach Werkzeugwechsel ist nur eine Idee. Offen: „Gesamtansicht“ soll links statt mittig ausrichten.
- **Nächste Schritte:** V7.8 prüfen, danach Z-Fahrweg per GZ in CNC26 anbinden und die Oberfläche überarbeiten (Plan: zentrales Farbschema, Rot nur für Stopp und Fehler).
## Tagesabschluss (13.12.2026)

### Gebrauchsstand an der Maschine

- Der Ausschnitt für die NLOK-Kupplung hat laut Dieter den ersten Gebrauchstest bestanden. Die Innenmaße stimmen bei den aktuellen Tests bis auf das Hundertstel. Vereinzelt lagen Außenmaße bis zu 0,4 mm unter Soll. Für die Chassis sind die passenden Innenmaße maßgebend. Die aktuelle Kalibrierung bleibt deshalb der Arbeitsstand.
- Gespeicherte Kalibrierung: X 265,50, Y 266,00 und Z 266,00 Schritte/mm. Fahrwertvorgaben: G1 59800, G2 33000, G3 30000.
- Letzte bestätigte Verfahrbereichsmessung für COM14: X 67.657 Schritte (254,829 mm), Y 63.558 Schritte (238,940 mm). Die Registry führt das Wertepaar unter `HKEY_CURRENT_USER\Software\Bork\CNC26\Verfahrbereich\COM14`.
- Zuletzt gespeichertes Testwerkstück: `Zubehör Test Fräsungen/Test Nlok Kupplung_2026-12-13.cnc26`. Quelle: `XGerber/Test Nlok Kupplung.Special2` im selben Projektordner. Werkzeugdurchmesser 2 mm, Eintauchtiefe −1,9 mm, Überfahrhöhe +10,1 mm.

### Aktueller VB- und BM-Stand

- VB.NET: `VB.NET/CNC26.sln`, Startprojekt `CNC26.App`. Der Build ist ohne Warnungen und Fehler durchgelaufen. Editor, Dateiformate und Projektspeicherung, Referenz- und Bereichsfahrt sowie XYZ-Automatik einschließlich Pumpenschaltung und Werkzeugwechsel wurden mit der simulierten Steuerkarte geprüft. Der jüngste G1-Werkzeugwechsel ist durch den Simulator bestätigt. Der praktische Gebrauchstest oben bezieht sich auf das Werkstück.
- Gespeicherter BM-Stand: `BASCOM/7029 CNC Steuerkarte/7029CNC V7.6.bas` und die zugehörige `7029CNC V7.6.bin` (ATmega16). Dieter hat die Funktion der V7.6 an der Maschine bestätigt.
- Unter `Einstellungen → Arbeitsbereich` stehen die gemessenen X/Y-Wege in Schritten und Millimetern schreibgeschützt. „Verfahrbereich ermitteln“ verwirft die alten Messgrenzen, führt eine frische Nullfahrt aus und speichert das neue Wertepaar nach bestätigter Rückkehr. Nach mechanischer Revision oder Änderung der Grenzschalter wird neu gemessen.
- „Werkzeugwechsel“ schaltet die Spindel aus und fährt Z hoch. Solange die Taste rot ist, wartet VB auf den zweiten Klick zum Absenken. Beide Bewegungen laufen im eingestellten Eilgang G1. Höhe und Abfahrt sind im Arbeitsbereich einstellbar. Vorgabe: 25 mm hoch und 20 mm runter. Die Wege werden zu Beginn des Wechsels übernommen. Danach ist ein neuer Z-Nullpunkt erforderlich.
- Beim Projektwechsel bleibt ein gültiger Z-Bezug derselben Verbindung erhalten. Neustart der Steuerkarte oder Verbindungsverlust machen ihn ungültig. Die vorgeschlagene Rückfrage zum physischen X/Y-Nullpunkt nach dem Wiederverbinden ist als Idee für eine spätere Überarbeitung festgehalten.
- Pumpentaste: „Pumpe AUS“ leuchtet rot. Der echte Frässtart schaltet die Pumpe vor der ersten Bewegung ein. Die Taste ist während der Automatik bedienbar. Bei ausbleibender Zielbestätigung stoppt VB den Fräslauf, fordert „Spindel AUS“ an und meldet die bestätigten Zustände in der Diagnose.
- „Gesamtansicht“ passt die Werkstückkonturen maßstäblich ein. Beim Wechsel zu „Bearbeiten“ bleiben Lage und Zoom erhalten. Strg+V platziert die markierte Auswahl. Strg+C gefolgt von Strg+V platziert eine Kopie. Die Taste „Laden“ ist aus den Einstellungen entfernt.
- Neue Projekte erhalten .cncdb. Vorhandene .cnc26-Projekte bleiben les- und speicherbar. „Projekt speichern unter“ schlägt die neue Endung vor. Der Gerber-Import zeigt zuerst .mill. Andere Endungen, darunter .Special2, stehen unter „Weitere Gerber-Dateien“. Die Titelleiste zeigt Dateiname und Speicherstatus.

### Wiedereinstieg

Mit praktischen Fräsprojekten weiterarbeiten und konkrete Bedienhürden festhalten. Die Außenmaße und die mechanische Überarbeitung der Grenzschalter bei Bedarf getrennt aufnehmen.

## G-Werte an der Steuerkarte bestätigt (04.12.2026)

- Anfangs zeigte das BASCOM-Terminal `G-Werte: 0:0:0`. CNC26 lief noch mit
  der alten Debug-Ausgabe. Nach dem Neustart mit dem neuen VB-Stand zeigt
  das BASCOM-Terminal der Steuerkarte 7029 V7.3 die Werte
  `G1=59800, G2=30000, G3=40000`. Die Übernahme in B ist damit sichtbar.
  Die tatsächliche `NG`-Quittung ist im Terminalbild nicht enthalten.
- Aktueller Austausch mit B: `GN?:0:0:0:0::` als Startanfrage,
  `GN:G1:G2:G3:::` von VB, `NG:G1:G2:G3:0:OK:` als Quittung von B.
  VB sendet mit LF, vergleicht alle drei zurückgemeldeten Werte und
  übermittelt sie beim Verbinden, beim Dateiladen und vor jedem `NP`.
  Die Startanfrage macht bisherige X/Y- und Z-Bezüge in VB ungültig.
  `G` mit dem Timerladewert in Feld 5 dient der laufenden Fahrt.
- Das Protokoll hat durchgehend sechs Felder. Der Nullpunktauftrag lautet
  `NP::::::` plus LF. VB verwendet den gemeinsamen Telegramm-Generator.
  Release-Build und simulierte Verbindungs-, Referenz-, Dauerfahrt- und
  Automatikprüfungen sind bestanden.
- Für den Maschinentest am 04.12. blieb die Nullfahrt aus. B soll den
  XY-Ablauf in der Betriebsart 2 selbst abarbeiten. X und Y können zu
  unterschiedlichen Zeiten am Grenztaster ankommen. B muss die jeweils
  getroffene Achse beim Freifahren lokal auf der Freigabeflanke anhalten
  und die noch offene Achse weiter referenzieren. VB übernimmt die
  Nullpositionen aus der bestätigten Abschlussmeldung `NP:1:X:Y:Z:OK:`.
  Bei einem Grenztreffer im Normalbetrieb hält B lokal und wartet auf
  die Bedienentscheidung. Die Werkstück-Z-Ebene wird von Hand gesetzt.
- Getrennte X/Y-Suche: Meldet X zuerst die Grenze, hält B X an und setzt
  die X-Koordinate vorläufig auf null. Nur Y sucht weiter, bis Y seinen
  eigenen Grenztreffer meldet. Bei Y zuerst läuft es umgekehrt. Beim
  langsamen Freifahren hält B die jeweilige Achse an der Freigabeflanke
  erneut an und setzt ihre Koordinate dort endgültig auf null. Die
  Nullfahrt ist vollständig, wenn beide Achsen endgültig genullt sind.
- Maximale Verfahrwege je Achse zunächst als vorläufige Maschinenwerte
  einstellen. Nach dem Ausmessen die ermittelten Werte dauerhaft in der
  Registry als Maschineneinstellungen hinterlegen. VB soll sie wie
  G1/G2/G3 an B übertragen und die Quittung prüfen. Befehlskennung und
  Einheit für das Telegramm sind noch festzulegen. Die Werkstück-Z-Ebene
  bleibt ein eigener Bezug.
- Wiedereinstieg am Sonntag, 06.12.: bei Bedarf `TX GN` und `RX NG` im
  CNC26-Diagnosefeld gegenprüfen. Danach den aktuellen B-Quellstand
  abgleichen und die lokale Behandlung getrennter X-/Y-Grenztreffer
  fertigstellen, bevor die Nullfahrt an der Maschine freigegeben wird.
  Die Abfrage der in B gültigen Verfahrgrenzen und die Verringerung des
  DL-Telegrammaufkommens bleiben offen.

## Tagesstand und Wiedereinstieg (29.11.2026)

- CNC26 erkannte die Maschine beim Test. Dieter hat die Ursache der falschen
  Grenzwerte im BASCOM-Quellcode gefunden und behoben. Der korrigierte,
  tatsächlich auf dem AVR laufende Stand ist noch abzugleichen.
- Der erste XY-Nullfahrttest brach vor der Fahrt ab. CNC26 hatte auf
  `SPINDEL?` keine gültige Bestätigung für AUS erhalten.
- VB geändert: XY-Nullpunkt hebt Z von der gemeldeten Startposition um die
  eingestellte Überfahrhöhe an. Nach erfolgreicher XY-Suche fährt Z auf
  die ursprüngliche Höhe zurück. Z-Null wird weiterhin von Hand gesetzt.
  Die Spindelabfrage entfällt bei der XY-Nullfahrt. Bei Stopp, Fehler oder
  Z-Grenztreffer wird keine automatische Abwärtsfahrt begonnen.
- Release-Build ohne Warnungen oder Fehler. Simulierter Referenztest mit
  Z-Hub, Rückfahrt, Z-Grenztreffer und Stopp bestanden. Maschinentest mit
  dem neuen VB-Stand steht aus.
- Der ATmega16 lässt sich inzwischen auch mit eingespeistem externem Takt
  nicht per ISP auslesen. Dieter hat den Programmer bereits an einem
  funktionierenden AVR gegengeprüft. Geänderte Fuse-Hexwerte sind bisher
  nicht dokumentiert. Im eingefügten BASCOM-Quelltext ist kein
  Fuse-Schreibzugriff erkennbar.
- Nächster Schritt am 30.11.: direkt am AVR VCC/AVCC, RESET beim ISP-Zugriff
  und den Takt an XTAL1 prüfen. Bei langsamem ISP-Takt das `53`-Echo auf
  MISO beim dritten Byte von `AC 53 00 00` prüfen. Bleibt das Echo trotz
  sauberer Signale aus, LFUSE und HFUSE mit einem passenden
  Parallelprogrammieradapter auslesen, bevor geschrieben oder gelöscht wird.
  Danach den korrigierten B-Stand abgleichen und den Maschinentest fortsetzen.

## Wiedereinstieg nach PC-Neustart (29.11.2026)

- CNC26 erkennt die Maschine wieder. Laufende VB-Version war Debug vom
  29.11.2026, 11:07 Uhr; keine VB-Änderung in dieser Sitzung.
- Bei der Abfrage der Grenztaster traten Störungen auf. Dieter ergänzt
  deshalb zuerst eine Entprellung in BASCOM; anschließend Grenzmeldungen
  und XY-Nullpunktfahrt erneut gemeinsam testen.
- BASCOM erkennt derzeit den Prozessor nicht. Dieter startet den PC neu.
  Ob die Entprellung bereits gespeichert, kompiliert oder übertragen wurde,
  ist noch nicht bestätigt. Vor Firmwarearbeiten aktuellen B-Stand abgleichen.
- In dieser Sitzung keine Firmware geändert und keine Maschinenbefehle gesendet.

## Fehlende Antwort genauer eingrenzen (22.11.2026)

- Dieter meldet einen Timeout in AutoWarten. Aus dem Screenshot ist der
  aufrufende Bedienfall noch nicht bekannt; letzte TX-/RX-Zeilen angefragt.
- Der gespeicherte B-Stand sendet FG im Hauptprogramm und führt danach
  Sound B1,300,600 aus. Eine dadurch verzögerte Bearbeitung des nächsten
  Kommandos ist eine Vermutung, noch keine bestätigte Fehlerursache.
- AutoWarten nennt jetzt Wartezeit, konkret erwartete POS?-/E-/STOP-Antwort
  und die letzten TX-/RX-Telegramme. Letzte Telegramme werden zentral beim
  Senden/Protokollieren gemerkt und bei neuer Geräteauswahl zurückgesetzt.
- Keine Wartezeit oder Fahrlogik verändert. Die Ursache der fehlenden
  Antwort ist damit noch nicht behoben. Nächste Fehlermeldung aus dem neu
  gebauten Programm bzw. die echte Übertragungsliste auswerten.
- Release-Build und Referenztest einschließlich ausbleibender STOP-Antwort
  bestanden; Test prüft erwartetes STOP-Format und den FG-Empfang im Fehlertext.
  Keine echten Maschinenbefehle gesendet; BASCOM unverändert.

## Einheitliche FG-Meldung für alle Achsen (22.11.2026)

- Vereinbart: B sendet bei einer Änderung den gemeinsamen Zustand als
  FG:X:Y:Z:0:Info:. Die Reihenfolge ist X, Y, Z; Info kann leer bleiben.
  FG? liefert dieselbe Form. XFG/YFG/ZFG sind dafür nicht mehr erforderlich.
- Der vorhandene VB-Empfänger verarbeitet FG bereits unabhängig von einer
  vorherigen Abfrage. Jede vollständige Meldung übernimmt alle drei Zustände;
  gleichzeitige Treffer bleiben als getrennte Achsbits gespeichert.
- Referenztest auf gemeinsame spontane FG-Meldungen umgestellt: gleichzeitig
  betätigte X/Y-Grenzen, nacheinander freigegebene Achsen, nachkommender
  gemeinsamer Status und fragmentierte Pakete erfolgreich geprüft.
- Release-Build ohne Fehler/Warnungen. Keine echten Maschinenbefehle gesendet.

## XY-Nullfahrt mit FG-Rückmeldungen (22.11.2026)

- Dieter legt langsame Suche/Freifahrt auf Timerladewert 30000 fest und
  hat in BASCOM FG? ergänzt: Antwort FG:XFG:YFG:ZFG:0::, Info leer.
  VB akzeptiert leere Info und OK. Einzelmeldungen XFG/YFG/ZFG mit 0/1
  werden getrennt ausgewertet, auch bei mehreren Meldungen im selben
  Paket oder über mehrere Empfangsaufrufe verteilten Telegrammen.
- Taste XY-Nullpunkt ist jetzt aktiv. Spindel wird vor Beginn ausgeschaltet.
  Suchrichtung ist negatives X/Y einschließlich eingestellter Richtungsumkehr.
  Z bleibt unverändert. X/Y-Schritte/mm müssen eingetragen sein.
- Zuerst bis zu 5 mm je noch suchender Achse mit 30000. Bei früherem Treffer
  nur diese Achse freifahren; die andere beendet zunächst ihre langsamen
  5 mm. Danach mit aktuellem G1 weitersuchen. Der Wechsel erfolgt zwischen
  bestätigten F-Abschnitten, nicht durch eine geschätzte Zeitsteuerung.
- Jeder Suchweg ist auf die eingestellte X-/Y-Arbeitsbereichsgröße begrenzt.
  Kein Treffer innerhalb dieses Wegs ergibt einen Fehler statt Dauerfahrt.
- Bei Treffer STOP senden und bestätigte E:1:X:Y:Z:STOP:-Position übernehmen.
  Danach nur die betroffenen Achsen langsam in Gegenrichtung freifahren.
  Nach FG=0 wieder STOP und Halteposition übernehmen; bereits freigegebene
  Achsen stehen, während die anderen ihre Freigabe suchen. Freifahrt ist
  auf 5 mm je Grenztreffer begrenzt; andernfalls Abbruch ohne Nullübernahme.
- Gleichzeitige und während der STOP-Bestätigung nachkommende X-/Y-Treffer
  bleiben gespeichert. Erst wenn beide Achsen freigegeben sind, übernimmt
  VB den XY-Softwarebezug. BASCOM-Positionszähler werden nicht genullt.
- Initial FG? abfragen, auch ohne Zustandswechsel. Wenn bereits ein X/Y-
  Schalter betätigt ist, erst manuell freifahren: Bei parallelen Schaltern
  ist vor einer beobachteten Suchfahrt die belegte Seite noch unbekannt.
  Eine bereits betätigte obere Z-Grenze verhindert die reine XY-Fahrt nicht.
- Stopp beendet diese Nullfahrt ohne automatische Rückfahrt und ohne
  normalen CancellationToken-Abbruch. Bereichsermittlung und Werkzeugwechsel
  bleiben deaktiviert. Z-Null-Bezug wird durch die reine XY-Fahrt nicht gelöscht.
- BASCOM wurde hierbei NICHT geändert. Vor realem Test weiterhin klären:
  EndStop enthält im gespeicherten Stand TxSet und wird aus der Timer-ISR
  aufgerufen. UART-Ausgaben gehören ins Hauptprogramm. Lokales Stoppen
  bei Grenztreffer darf nicht vom Empfang in VB abhängen. Für einen exakt
  reproduzierbaren Öffnungspunkt muss B auch beim FG=0 lokal stoppen bzw.
  dessen Schrittposition festhalten; VB verwendet derzeit die bestätigte
  Halteposition nach dem USB-STOP und kann deshalb einen Nachlauf enthalten.
- Release-Build ohne Fehler/Warnungen. Nachgebildete Schnittstelle prüft
  frühe, getrennte und gleichzeitige Treffer, nachkommende Y-Meldung beim
  X-Stopp, fragmentierte Telegramme, Freifahren je Achse, fehlende FG-Antwort,
  bereits geschlossenen Schalter, ausbleibendes Öffnen, fehlende STOP-Antwort
  und manuellen Stopp. Taste samt Fahrablauf geprüft; bestehende XYZ-,
  Pause-/Stopp- und Handfahrttests bestanden. Kein echter Maschinenbefehl.

## Vorbereitete Tasten für XY-Bezug, Grenzen und Werkzeugwechsel (22.11.2026)

- Dieter bestätigt den praktischen Erfolg des bisherigen Stands.
- Sichtbar vorbereitet: XY-Nullpunkt, Verfahrbereich ermitteln und
  Werkzeug Wechsel. Verfahrbereich ermitteln ist der vorläufige Vorschlag
  anstelle von Grenzlauf. Die Tasten stehen in einer eigenen Zeile unter
  den Z-Stellern und sind bis zur Besprechung deaktiviert.
- Ausdrücklich noch keine Ereignisbehandlung, Telegramme, automatischen
  Referenzfahrten oder Grenzfahrten implementieren. BASCOM unverändert.
- Dieter ergänzt zuerst in BASCOM den akustischen Hinweis beim Grenztreffer
  und die Meldungen XFG:1:::::, YFG:1::::: und ZFG:1:::::.
  Empfang und Bedeutung dieser Meldungen in VB sind noch abzustimmen.
- Z hat laut Dieter nur einen oberen Grenzschalter. Geplanter Werkzeugwechsel:
  erster Tastendruck zur oberen Position, erneuter Druck zurück zur zuvor
  verwendeten Stelle; beschrieben als Z-Null plus Überfahrt (aktuell +10 mm).
  Genaue Fahrfolge, Rückkehrbezug und Grenzauswertung erst gemeinsam festlegen.
- Release-Build ohne Fehler/Warnungen. Anordnung der Platzhalter im Testbild
  kontrolliert; bestehender Automatik-/Pause-/Stopp-Schnittstellentest bestanden.
  Keine echte Maschine angesteuert.

## Stopp mit Rückfahrt und Pause/Fortsetzen (22.11.2026)

- Normaler Stopp im Maschinenlauf verwendet keinen CancellationToken-Abbruch
  mehr. Der Sender stoppt mit STOP, wartet auf E:1:X:Y:Z:STOP: und übernimmt
  die bestätigte Halteposition. Dann Z mit G1 auf die für den Lauf geplante
  Überfahrhöhe, Spindel AUS und XY mit G1 zum roten Startpunkt zurück.
  Eine verspätete normale E:...:OK:-Meldung ersetzt nicht die STOP-Bestätigung.
- Ein weiterer Stopp während der Rückfahrt hält diese an, ebenfalls ohne
  OperationCanceledException. Danach wird kein Erreichen des Starts behauptet.
- Pause ist beim Maschinenlauf aktiv. Sie hält über STOP an, lässt Spindel
  und Z-Position unverändert und merkt das bisherige Abschnittsziel. Erneutes
  Drücken sendet nur den Restweg von der bestätigten Halteposition zum Ziel.
  Pausenzeit zählt nicht zur Antwortfrist des restlichen Fahrwegs.
- Während Pause erneuert VB die Treiberfreigabe EN=0 einmal je Sekunde.
  Dieter hat den extern gespeicherten Stand 7029CNC V7.3.bas bestätigt.
  Dort ist jetzt im EN-Kommando ergänzt: EnAusCnt bei EN=0 auf _EnAus setzen.
  Chronologie und Stand im Header ergänzt; ANSI/CRLF erhalten.
  Die Dreisekundenabschaltung bleibt außerhalb der erneuerten Freigabe wirksam.
- WICHTIG für den Hardwaretest: Diese BASCOM-Datei muss noch neu kompiliert
  und auf die Steuerkarte übertragen werden. Codex hat weder Compiler noch
  Programmer ausgeführt. Firmwarestand bleibt wie vereinbart V7.3.
- Fensterwechsel, Projektwechsel, Trennen und Schließen behalten den bisherigen
  direkten Abbruch ohne automatische Rückfahrt bei. Pause betrifft hier die
  Automatik; Z-Nullsetzen und Handfahrt wurden nicht auf Pausenbetrieb umgestellt.
- Release-Build ohne Fehler/Warnungen. Schnittstellentest simuliert Teilwege,
  STOP-Rückmeldung, verspätetes OK, Leer-/Z-/Fräsfahrt, Pause über drei Sekunden,
  EN-Erneuerung, Fortsetzen mit Restweg, Stopp aus Pause und zweiten Stopp.
  Für normale Stopp-/Pause-Bedienung wurde keine OperationCanceledException
  ausgelöst. Bisherige Handfahrttests bestanden. Kein Maschinenbefehl an die
  echte Steuerkarte gesendet. F1-Hilfe und Bedienungsgrundlage ergänzt.

## Z-Null-Taste und Erhalt des Bezugs (22.11.2026)

- Dieter bestätigt den praktischen Erfolg der Z-Erweiterung.
- Z-Null-Taste: dauerhaft blau, solange Z-Null fehlt. Ein Startversuch
  ohne Z-Null lässt sie im 400-ms-Takt blau/rot blinken. Erfolgreiches
  Nullsetzen beendet das Blinken und färbt die Taste dauerhaft grün.
- Bearbeiten, Verschieben und Speichern des Werkstücks behalten den Bezug.
  Neu: Auch erneutes Laden derselben Projektdatei behält Z-Null bei.
  Eine andere Projektdatei verwirft den Bezug und setzt die Taste auf Blau.
  Neue Werkstücke und neue Maschinenverbindungen behalten die bisherige
  Rücksetzung; ein geänderter Z-Schrittmaßstab muss weiter neu bezogen werden.
- Release-Build ohne Fehler/Warnungen. Schnittstellentest erweitert um
  tatsächlichen Blau/Rot-Wechsel, Grün nach Nullsetzen, Bearbeiten sowie
  gleiches/anderes Projekt. Keine echten Maschinenbefehle gesendet.

## Z-Automatik und manuelles Z-Nullsetzen (22.11.2026)

- Zwei neue Steller unter den G-Stellern: Eintauchen und Überfahrt in mm,
  jeweils 0,1-mm-Schritte. Registry-Grundwerte -2,0 mm und +10,0 mm.
  Änderungen werden während der Erprobung als Grundwerte gespeichert;
  vorhandene Projekte laden ihre eigenen Z-Werte ohne Registryänderung.
- G- und Z-Werte stehen am Anfang der CNC26-Datei. Änderungen werden bei
  benanntem Projekt sofort gespeichert, unbenannte Projekte vorgemerkt.
- Oberfläche manuell anfahren; Z-Null setzen übernimmt die gemeldete
  Schrittposition als Oberfläche und fährt anschließend mit G1 auf die
  eingestellte Überfahrhöhe. Die BASCOM-Schrittzähler bleiben unverändert.
- +Z bedeutet aufwärts, -Z ins Material. Z-Schritte/mm und Richtungsumkehr
  kommen aus Einstellungen → Achsen. Die dort eingetragene Z-Weggröße
  wird, wenn vorhanden, mit der Spanne von Tiefe bis Überfahrhöhe verglichen.
- Z-Bezug gilt nur für das aktuelle Werkstück und die aktuelle Verbindung.
  Bei Projektwechsel, Trennen/Neuverbindung oder geänderter Z-Kalibrierung
  muss die Oberfläche erneut festgelegt werden; kein Maschinenbezug wird
  aus der Projektdatei automatisch als gültig übernommen.
- Überfahrt ändern: bei Stillstand und gesetztem Nullpunkt sofort mit G1
  auf die neue Höhe fahren. Mehrere Änderungen werden nacheinander auf
  den neuesten Wert nachgeführt. Eintauchtiefe ändern: nur speichern,
  keine unmittelbare Bewegung. Ohne Z-Nullpunkt werden beide nur gespeichert.
- Automatik: auf Überfahrhöhe fahren, XY-Leerfahrt mit G1, Spindel EIN
  mit bestätigtem K1-Zustand, gegebenenfalls eingestellten Spindelvorlauf
  abwarten, Z-Absenken mit G3, XY-Kontur mit G2, Z-Abheben mit G1.
  Rückkehr zum roten XY-Start auf Überfahrhöhe; anschließend Spindel AUS.
  Z-Werte werden für den Lauf übernommen; Änderungen während des Laufs
  ändern keine bereits geplante Zustelltiefe. Eine geänderte Überfahrhöhe
  wird nach erfolgreichem Ende nachgeführt.
- Nach jedem F wird E mit XYZ-Zielposition geprüft. Bei Abbruch/Fehler
  STOP; eine von der Automatik eingeschaltete Spindel wird ausgeschaltet.
  Der USB-Prüftimer darf den Belegt-Zustand einer Fahrt nicht aufheben.
- Benutzerkorrektur gegenüber der vorherigen Notiz: erster realer Test
  OHNE eingespannten Fräser, aber MIT automatischer Spindeleinschaltung.
  Kugelschreiber/Millimeterpapier ist ein späterer Versuch; dafür ist
  derzeit noch kein separater Modus mit dauerhaft ausgeschalteter Spindel
  implementiert.
- Release-Build ohne Fehler/Warnungen. Nachgebildete Schnittstelle prüft
  Nullsetzen, Höhenänderung, Tiefe ohne Bewegung, XYZ-/Spindelfolge,
  Live-G, Richtung umkehren, Positionsfehler, Stopp auch beim Eintauchen,
  Speichern und Ungültigwerden des Nullpunkts. Registry-, Projektstart-
  und Handfahrttests bestanden; Oberfläche als Testbild kontrolliert.
  Keine echten Maschinenbefehle durch Codex gesendet; Hardwaretest offen.

## Praktischer Test und nächster Schritt Z (22.11.2026)

- Dieter bestätigt: Geschwindigkeitswerte in der Anwendung funktionieren.
  Die Änderung während der Fahrt war wegen zu kleiner 100er-Schritte und
  umständlicher Eingabe fünfstelliger Werte noch nicht gut zu erproben.
  Für die endgültige Oberfläche eine bequemere, gröbere Verstellung planen.
- Nächster Entwicklungsschritt: XY-Automatik um Z-Zustellung mit G3 und
  Z-Abheben auf die projektbezogene Freifahrhöhe mit G1 ergänzen;
  XY-Leerfahrt mit G1, Bearbeitung mit G2.
- Erste praktische Tests ohne eingespannten Fräser und mit Spindel AUS.
  Später möchte Dieter einen Kugelschreiber einspannen und Konturen auf
  Millimeterpapier zeichnen lassen.
- Aktuell ist die Automatik weiterhin auf XY beschränkt. BASCOM nimmt mit
  F bereits vorzeichenbehaftete XYZ-Schritte und Geschwindigkeit entgegen.
- Vor der Z-Implementierung offen: Bezug von Z 0, positive Z-Richtung,
  gewünschte Freifahrhöhe und Zustelltiefe für den Test. Rückfrage gestellt;
  keine Z-Abstände oder reale Bewegung ohne diese Festlegung voraussetzen.

## Für die abschließende Oberflächengestaltung vormerken (22.11.2026)

- Dieters praktischer Ablauf: Bearbeiten öffnen, Werkstück verschieben,
  anschließend unmittelbar die reale Maschinenfahrt starten wollen.
- Problem: In Bearbeiten ist Start blau und führt die Bildschirmvorschau
  ohne Maschine aus. Der anschließende Weg über Maschine oder Zeichnung
  zur roten Maschinenfahrt ist nicht selbsterklärend. Insbesondere benennt
  Zeichnung nicht erkennbar die Freigabe der Maschinenfahrt.
- Bei der endgültigen Gestaltung den Wechsel zwischen Bearbeiten,
  Bildschirmvorschau und Maschinenfahrt eindeutig benennen und sichtbar
  machen. Ein nachvollziehbarer direkter Bedienweg nach dem Verschieben
  soll vorhanden sein. Die endgültige Lösung ist noch zu besprechen;
  keine automatische Maschinenfreigabe als vereinbart voraussetzen.
- Jetzt ausdrücklich nur dokumentieren; keine Änderung der Oberfläche.

## Kennzeichen für Geschwindigkeitsänderung (22.11.2026)

- VB sendet bei Geschwindigkeitsänderungen jetzt G::::Wert:: plus LF
  statt V. Der Wert bleibt in Feld 5 (BASCOM: Lg4).
- G gilt hier für die laufende Fahrt. Der ältere G-Befehl zur gemeinsamen
  Übertragung von G1/G2/G3 ist davon zu unterscheiden.
- Für BASCOM wurde Case G zur direkten Änderung von StepTim außerhalb
  der Rampe vorgeschlagen; Übernahme in Dieters aktuelle Firmware und
  Wirkung an der Maschine noch nicht bestätigt.
- Release-Build und Automatiktest mit nachgebildeter Schnittstelle bestanden.

## Vereinbartes Ziel für Projektparameter (21.11.2026)

- Erprobungsphase: Änderungen von G1/G2/G3 schreiben vorerst weiterhin die
  Registry-Grundwerte fort. Die geeigneten Werte werden praktisch ermittelt.
- Später: Registry enthält erprobte Grundwerte nur als Vorlage für NEUE
  Projekte. Änderungen im bestehenden Projekt schreiben dann nicht mehr
  automatisch in die Registry. Dieser spätere Wechsel ist noch nicht umgesetzt.
- Projektbezogene Geschwindigkeiten und Z-Ebene werden dauerhaft in der
  CNC26-Projektdatei gespeichert und beim erneuten Laden wieder verwendet.
- Geplant ist ein editierbares Fenster für Materialart, Materialstärke,
  Empfehlungen und besondere Bearbeitungshinweise. Diese Angaben sollen
  zusammen mit den Projektparametern am Anfang der CNC26-Datei stehen.
- Hinweisfenster und projektbezogene Z-Parameter sind hier als Ziel notiert;
  mit dieser Vereinbarung wurden noch keine entsprechenden Codeänderungen
  oder zusätzlichen Registrywerte eingeführt.

## Geschwindigkeit während der Fahrt (21.11.2026)

- Änderungen der drei G-Felder werden weiterhin sofort in der Registry als
  Grundwerte gespeichert. Neue Projekte übernehmen diese Grundwerte;
  vorhandene Projekte laden ihre eigenen gespeicherten Geschwindigkeiten.
- Neu: Eine Änderung aktualisiert sofort Stand.Fahrwerte und speichert das
  benannte CNC26-Projekt. Unbenannte Projekte bleiben als geändert vorgemerkt.
- Neu: Während einer Automatikfahrt überträgt VB Änderungen der gerade
  verwendeten Geschwindigkeit als V::::Wert:: plus LF (Wert in Feld 5).
  Folgende Abschnitte verwenden ebenfalls die aktuellen G1-/G2-Werte.
  Dauerhandfahrt überträgt geändertes G1 ebenfalls mit V.
- BASCOM-Anpassung steht aus: V muss die Rampen-Zielgeschwindigkeit ändern,
  ohne StepMot neu aufzurufen oder Weg-/Positionszähler zurückzusetzen.
  Sofortiges Umsetzen von StepTim wäre ein Geschwindigkeitssprung.
- Grundzahl bestätigt: G1/G2/G3 beginnen ohne Registryvorgabe bei 35000.
  Vorhandene Registry-/Projektwerte bleiben erhalten; Bereich 30000..60100.
  Vorgaben umgesetzt und Einstellungstest mit temporärem Registryschlüssel
  bestanden. Release-Build ohne Fehler oder Warnungen.
  RampStart wird mit dieser Erweiterung weiterhin nicht übertragen.
- Release-Build ohne Fehler/Warnungen. Nachgebildete Schnittstelle prüft
  Live-Änderung ohne neues F, neue Folgegeschwindigkeiten und unmittelbare
  Projektspeicherung. Vorhandene Dauerfahrtprüfungen ebenfalls bestanden.
  Keine Übertragung an die echte Maschine bei diesen Prüfungen.

## VB.NET-Überarbeitung am 15.11.2026

- Strg + Pfeiltasten für X/Y und Strg + Bild auf/ab für Z. Kurzes Tippen
  sendet bei Firmware 7.2 beim Loslassen `F` mit dem angezeigten G1 in Feld 5.
  Derselbe Wert gilt beim Start der Dauerfahrt.
- Beim Halten fragt VB mit `POS?` nach Stillstand, wartet auf `Pos?:1:…:OK:`
  und sendet einmal `F`. Die Startstrecke umfasst mindestens 256 Schritte
  und bei höherem G1 zusätzlich den nötigen Platz für beide Rampen.
  Bei G1 = 60100 sind es 1129 Schritte. Etwa 20 ms nach `F` folgt `DL`,
  anschließend im Abstand von etwa 25 ms. Loslassen sendet ab Firmware 7.3
  einmal `BR` für die Bremsrampe. Fensterwechsel, Trennen und Schließen
  verwenden bei laufender Handfahrt weiterhin `STOP`.
- Zeichnung zeigt den roten Start, auch nach Fahrtende. Bearbeiten zeigt
  den blauen Vorschau-Start. Der Klick auf den roten Start
  fährt die korrigierte XY-Bahn ab dem manuell angefahrenen roten Punkt
  und wieder dorthin zurück. X/Y in Schritte/mm müssen eingetragen sein.
  VB prüft Spindel AUS und Stillstand, bestätigt jeden Abschnitt über E
  und bricht bei Fehler oder Taste Stopp mit STOP ab.
- Jede Diagnosezeile beginnt mit lokalem Datum und Uhrzeit, beispielsweise
  `11-15 09:50:30 COM14 TX F:50:::60100::`.
- Release-Build und Test mit nachgebildeter serieller Schnittstelle bestanden.
  Dieter hat `DL` in BASCOM erprobt. Es setzt `FahrCnt` auf null.
  Dieter hat die schnellere Dauerfahrt bestätigt. Der gemeinsame Test mit
  dem BASCOM-Zweig für `BR` steht noch aus.

## Stand vor dem Rechnerneustart am 15.11.2026

- An der Steuerkarte bestätigt: Gerätekennung CNC26 / 7029 / IT-BORK,
  Firmware 7.2, sowie Spindel ein und aus. Feld 3 der ID-Antwort enthält
  den Long-Code 72, den VB als 7.2 anzeigt.
- Signalton bestätigt: Die Taste **Signalton** bleibt für weitere Tests.
  Sie sendet B:300:300:::: plus LF einmal, ohne Quittung oder Wiederholung.
  BASCOM ruft dafür Sound B1,Lg1,Lg2 auf. Die Tonparameter sind Testwerte.
- Selektor V7.2: Split zerlegt das Telegramm. Val lädt die Felder 2 bis 5
  in Lg1 bis Lg4. Bei F erhält StepMot daraus X, Y, Z und den
  Timerladewert. Die Schaltzweige setzen die Ausgänge direkt. TxSet
  formatiert die Long-Felder. Gespeicherte BASCOM-Datei zuletzt geändert
  am 15.11.2026 um 06:58 Uhr.
- Nächster Hardwaretest: CNC26 verbinden und im Diagnoseprotokoll EN?
  und danach den Ein-/Aus-Wechsel prüfen. VB zeigt bei Pinpegel 0
  **EN EIN** und bei 1 **EN AUS**. Build und Protokolltest sind bestanden.
  Die Hardwareprüfung dieser Zuordnung steht noch aus.
- Fahrprotokoll offen: VB sendet G beim Verbinden weiterhin als Beispiel
  für die Echo-Prüfung. BASCOM liest den Timerladewert in Feld 5 von F,
  das VB in der bisherigen 7.2-Handfahrt leer lässt. Anpassung von F,
  Statusabfrage POS? und Dauerfahrt mit Erneuerung alle 200 ms folgen.
- Bedienung später: Das fortlaufende TX-/RX-Diagnosefeld soll ausblendbar
  werden.
- Bei der nächsten VB.NET-Überarbeitung jede Zeile der Diagnoseliste mit
  lokalem Datum und Uhrzeit im Format `MM-dd HH:mm:ss` beginnen, z. B.
  `11-15 09:50:30 Steuerkarte bestätigt: Spindel AUS.`

Zum Fortsetzen dieselbe Projektmappe VB.NET/CNC26.sln öffnen.
Die ältere Notiz vom 08.11.2026 bleibt als Verlauf erhalten.


## Tagesabschluss 08.11.2026

Die folgenden Angaben dokumentieren den Stand vom 08.11.2026.

- Letzter von Dieter bestätigter Betriebsstand: BASCOM 7.1; USB-Befehle und Achsbewegungen funktionieren. Der aktuelle Inhalt der Steuerkarte wurde zum Tagesabschluss nicht ausgelesen.
- VB: Handfahrt direkt im Hauptfenster ausschließlich mit Strg + Pfeiltasten (X/Y) beziehungsweise Strg + Bild auf/ab (Z). Das störende modale Tastaturfenster ist entfernt. Schritte und Gkw werden unter Einstellungen geändert; gehaltene Tasten erzeugen keine unkontrollierte Wiederholung.
- Protokoll: Befehl:X:Y:Z:Gkw:Info: mit Zeilenabschluss LF; vorzeichenbehaftete XYZ-Werte. X/Y/Z für einzelne Achsen, F für gemeinsame Fahrt. Gkw wird bei jeder Fahrt übertragen.
- Dieters Messung: 250 Schritte etwa 1,25 mm, vorläufig ungefähr 200 Schritte/mm. Präzise Kalibrierung folgt zuletzt.
- Endschalterprüfung bleibt vorläufig auskommentiert, bis Eingänge und Fahrtrichtungen geprüft sind. Bei später aktiver Prüfung muss Freifahren vom betätigten Endschalter möglich sein.
- Debugging: dynamische Werte EN, XYZ, Endschalter, Spindel, Licht, Pumpe, Rx/Tx. Sekündlicher PrintOut bei _Debug = 1; bestehende Debugprints erhalten. Software-UART Open "COMB.0:128000,8,N,1" For Output As #1 bleibt immer aktiv.
- EN ist aktiv Low. Der zuletzt vorgeschlagene BASCOM-7.2-Entwurf mit EN-Zeitsteuerung wurde ausdrücklich NICHT übernommen: Dieter wünscht eine wesentlich einfachere Lösung. Dieser Entwurf ist keine freigegebene Maschinenfunktion.
- Achtung Dateistand: Die gespeicherte Datei 7029CNC V7.1.bas enthält bereits Versionskennung 7.2 und EN-Zeitsteuerung. Sie wurde zum Abschluss unverändert gesichert; Dateiname und gespeicherter Entwurf belegen keine Übernahme auf die Maschine.
- Der vorbereitete EN-Schalter in VB ist bereits im Quellcode vorhanden. Er bleibt als Entwurf dokumentiert und ist zusammen mit der später vereinfachten BASCOM-Lösung zu prüfen. Heute keine weitere Codeänderung und kein Flashen.
- BASCOM-Vorgaben am Originaldokument ergänzt: verbindliche Gesamtstruktur, ausgerichtete Compiler-/Hardwarezeilen und Declare-Blöcke mit zugehörigen Const/Dim für schnellen Zugriff im Code Explorer.

Nächster Einstieg: docs/Fortsetzung-2026-11-08.md.

Grundlage: Pflichtenheft V1.0 vom 25.10.2026, unverändert in Pflichtenheft-V1.0.txt abgelegt.

Phase 1: VB.NET-Windows-Forms-Projekt für .NET 10 mit Menü, Statuszeile, Zeichenbereich, Eigenschaftenfenster und Diagnose. Nicht implementierte Aktionen sind deaktiviert. CNC26.Core ist als getrennte Bibliothek für hardware- und oberflächenunabhängige Berechnungen vorbereitet; bislang enthält sie keine Fachfunktionen.

Start: CNC26.sln in Visual Studio öffnen, CNC26.App als Startprojekt wählen und F5 drücken.

Prüfung: Release-Build. Eine visuelle Bedienprüfung unter Windows 11 steht noch aus. Der ZellRad_PC-Abgleich steht bis zum Vorliegen des Quellprojekts aus.

Phase 2 benötigt originale TARGET-PLT-Exporte mit bekannten Abmessungen zur Bestimmung von Syntax und Maßstab. Die vorhandenen TARGET-Projektdateien ersetzen diese Exporte nicht.

Vor Phase 9 wird die aktuelle BASCOM-Firmware benötigt. Protokoll, G-Kennungen, Z-Kodierung, Jog-, Stopp- und Spindelbefehle bleiben bis zu deren Prüfung offen.

Geometrieberechnung, Simulation und Maschinenanbindung sind noch nicht implementiert.

## ZellRad-Referenz geprüft am 26.10.2026

Quelle: E:\OneDrive - JGU\onedrive\VB-Net Projekte\!!Auftrag831 ZellRad\ZellRad_PC\ZellRad_PC.slnx

Die Projektmappe ist lesbar und verwendet ebenfalls VB.NET/WinForms mit net10.0-windows. Gesichtet wurden Hauptfenster, StandardMainMenu, StandardStatusBar, WindowPositionManager und die Schnittstellen der Registry-, Logging- und Kommunikationsbausteine.

Als Vorbild geeignet: getrennte Menü-/Statusklassen, Fensterpositionen, zentrale Programmeinstellungen, Protokollierung und Informationsdialog. Menü und Statuszeile sind mit AppText/SprachBindung gekoppelt und benötigen bei einer Übernahme eine bewusste Anpassung. Gerätespezifische Verbindungsprüfung und DeviceProtocol gehören zu ZellRad und werden nicht als CNC-Protokoll übernommen. Die Quelldateien bleiben unverändert.

## Präzisierung des Eingangsformats am 26.10.2026

Dieter legt fest: Zunächst Gerber-Dateien mit beliebigen Endungen über Datei öffnen; PLT folgt später. Quellcode bleibt im CNC26-Projektordner.

Originalbeispiel erfolgreich gelesen: E:\OneDrive - JGU\onedrive\! IMB Projekte\IMB CNC Maschine\CNC Fräsmaschine\XGerber\FräsT1 100x80+KQD.Mill

Datei enthält Gerber-Kopf FSLAX35Y35 und MOIN. Die Originalbytes werden beim Öffnen unverändert im Arbeitsspeicher gehalten. Aktueller Menüpunkt: Datei > Gerber-Datei öffnen (Strg+O), Filter für übliche Endungen und Alle Dateien. Quelldatenansicht vorhanden. Das Öffnen bedeutet noch keine erfolgreiche geometrische Auswertung; Gerber-Parser und grafische Darstellung sind der nächste Schritt. Die frühere PLT-Voraussetzung für Phase 2 ist damit durch den Gerber-Schwerpunkt ersetzt.

## Visual-Studio-Kompatibilität

Nach NETSDK1209 im gezeigten Visual Studio wurden beide Projekte auf .NET 9 umgestellt. global.json legt SDK 9.0.318 (mit Patch-Rollforward) fest. Der frühere .NET-10-Stand ist dadurch ersetzt.

## Fensterzustand

Position, normale Größe und Maximiert-Zustand des Hauptfensters werden beim regulären Schließen unter HKEY_CURRENT_USER\Software\Bork\CNC26\Fenster gespeichert und vor der ersten Anzeige wiederhergestellt. Fehlt ein gespeicherter Monitor beziehungsweise ist die Titelleiste nicht ausreichend sichtbar, bleibt die Startposition in Bildschirmmitte. Minimierte Fenster werden beim Start nicht minimiert wiederhergestellt. Der frei benannte Maschinenstamm bleibt getrennt. Registry-Schreibzugriffe erfolgen erst beim Ausführen der Anwendung.

## Gerber-Zeichnung

Reiter Zeichnung zeigt lineare Gerber-Mittellinien blau auf hellgrauem Grund mit olivgrünem Rahmen, einheitlichem XY-Maßstab und automatischer Einpassung beim Größenwechsel. Keine Leerfahrten als Kontur. Originaldaten bleiben erhalten. Parser in CNC26.Core, Darstellung separat in ZeichenFeld.

Geprüft: alle vier vorhandenen Mill-Dateien aus XGerber ergeben 100 x 80 mm; KQD und EBENE jeweils 112 Linien, 1Q acht und 1Q+1D elf Linien. Zusätzliche Prüfung für mm-Einheit, modale Koordinaten und Ablehnung von Kreisbögen. Release-Build erfolgreich. Visuelle Bedienprüfung steht aus.

Unterstützter Umfang: lineare Gerber-D01/D02-Konturen, absolute Koordinaten mit führender oder nachlaufender Nullunterdrückung, Zoll/mm. Blenden werden für die Mittellinienansicht ignoriert. Kreisbögen, Blendenblitze, Regionen und weitere nicht unterstützte Anweisungen erzeugen einen Hinweis; keine allgemeine vollständige Gerber-Darstellung.

## Bildschirmvorschau mit Werkzeugbreite

Bedienleiste zwischen Zeichnung und Diagnose: Start/Fortsetzen, Pause und Stopp mit Recorder-Symbolen und Tooltips. Stopp setzt auf den Vorschauanfang zurück. Nach Dateitausch wird die laufende Vorschau beendet. Keine UART- oder Schrittberechnung. Tempo vorläufig fest auf 25 mm/s als reine Darstellungsgröße.

D02-Fahrwege jetzt im hardwareunabhängigen Modell enthalten; erster Vorschau-Fahrweg startet bei XY=0/0 (kein bestätigter Maschinenstand). KQD: 112 Fräsabschnitte, vier Fahrabschnitte, durchgängige Sequenz. Blau bleibt die Sollkontur, Hellblau zeigt Fahrwege, Gelb zeigt die beiden Begrenzungen der Fräserbreite, Orange die aktuelle Werkzeugposition. Die gelbe Spur ist keine Fräserradiuskorrektur.

Fräserdurchmesser unter Einstellungen > 05 Werkzeug, Vorgabe 2 mm; positive endliche Werte erforderlich. Änderungen wirken sofort auf die Darstellung. Dauerhafte Speicherung erfolgt mit dem vorhandenen Speichern-Knopf im benannten Registry-Maschinenstamm, Laden übernimmt den Durchmesser wieder. Ein automatisches Laden dieses frei benannten Stamms ist noch nicht eingerichtet.

Prüfung: Release-Build ohne Fehler/Warnungen; D01/D02-Reihenfolge und Übergänge geprüft. Separater Test unter .pruefung prüft Start/Pause/Fortsetzen/Stopp/Dateiwechsel und Durchmesser. Kontrollbild der tatsächlichen Zeichenkomponente gerendert und visuell geprüft.

## Innen- und Außenkorrektur

Geschlossene D01-Ketten werden über D02 getrennt erkannt (Schließtoleranz vorläufig 0,05 mm). Orientierte Fläche bestimmt den Umlauf; Verschachtelung ohne feste Ebenengrenze liefert den Automatikvorschlag: Ebene 0 außen, Ebene 1 innen, Ebene 2 außen usw. Diese geometrische Vorgabe entscheidet nicht allein die spätere Fertigungsabsicht: rechts kann jede Kontur ausdrücklich auf Innen, Außen oder Mittig gestellt werden. Diese neuen Einzelvorgaben sind derzeit nur im Arbeitsspeicher vorhanden; Projektdateispeicherung folgt später.

Mittelpunktbahnen konvexer Polygone entstehen durch Schnitt der um Fräserradius versetzten Geraden. Orientierung wird berücksichtigt, nahezu parallele gleichgerichtete Strecken separat behandelt. Korrekturspitzen über zehn Radien, kollabierende/selbstschneidende Bahnen, zu kleine Innenkonturen und Verletzungen anderer Sollkonturen sperren die gesamte korrigierte Vorschau. Offene Wege verlangen eine ausdrückliche Mittig-Vorgabe. Konkave Konturen werden derzeit mit Diagnose abgewiesen, bis robuste Mehrfach-Offsets ergänzt sind. Keine vollständige allgemeine Taschen-/Offsetlösung.

Originalgeometrie bleibt unverändert blau. Gelbe Spur und orange Werkzeugposition verwenden den gemeinsamen korrigierten XY-Plan. Fahrwege werden zwischen korrigierten Konturen neu erzeugt; tiefere Ebenen zuerst, innerhalb derselben Ebene bleibt die ursprüngliche Reihenfolge. Bei Fehlern erscheinen nur die blauen Sollkonturen, Vorschau gesperrt. Es gibt weiterhin keine XYZ-Zustellungen oder Maschinenübertragung.

Originaldateien geprüft: KQD/EBENE jeweils drei Innenkonturen und eine Außenkontur, 1Q eine Innen-/eine Außenkontur, 1Q+1D zwei Innen-/eine Außenkontur. Bei D=2 mm ist r=1 mm. Mathematische Tests: 20x10-mm-Rechteck außen (-1/-1 bis 21/11), innen (1/1 bis 19/9), vier Verschachtelungsebenen, umgekehrter Umlauf, manuelle Seite, zu kleine Innenkontur und berührende Konturen. Korrigierte Zeichnung gerendert und visuell geprüft; Release-Build erfolgreich.

## Änderbare Farben und Kontrast

Unter Einstellungen > 06 Darstellung > Farben und Kontrast sind Fahrweg, Fräsweg ohne Maschine, Fräsweg mit Maschine und Fräser jeweils aufklappbar. Zusätzlich bleiben Sollkontur und Hintergrund änderbar. Pro Linienart: RGB-Farbe über den Standard-Farbeditor, Kontrast 10..100 % (Mischung mit dem Hintergrund), Linienstärke 0,5..8 Pixel und dunkle Einfassung ein/aus. Änderungen wirken direkt und setzen die laufende Vorschau nicht zurück. Fräsweg mit Maschine ist nur vorbereitet und wird noch nicht gezeichnet; Bildschirmvorschau verwendet Fräsweg ohne Maschine.

Speichern/Laden übernimmt die Darstellung im bestehenden Registry-Maschinenstamm. Farben werden verlustfrei als ARGB-Zahlen gespeichert; Color-Objekte bleiben aus JSON ausgeschlossen. Alte Datensätze ohne Darstellung erhalten Standardwerte. Prüfung: Serialisierungs-Rundlauf mit individuellen RGB-/Kontrast-/Breiten-/Hintergrundwerten, Altbestandsdaten und Wertebereichsprüfung erfolgreich. Build erfolgreich.

## Gepufferte Zeichnung

Fertige Zeichnung intern als Hintergrund-Bitmap gepuffert, Originalkontur als transparente Deckebene. Vorschau aktualisiert nur Werkzeug und betroffene Bildbereiche. Neuaufbau bei Größen-, Farb-, Kontur-, Daten- oder Werkzeugänderung; Bitmaps werden freigegeben. Keine Bilddateispeicherung für den Anwender. 80 Positionsbilder mit identischem Puffer und Neuaufbau bei Änderungen geprüft; Kontrollbild visuell geprüft und Build erfolgreich. Rechnerisches Tempo unverändert.

## Vorschautempo einstellbar

Einstellungen > 07 Vorschau > Geschwindigkeit (mm/s): 0,1 bis 100, Standard 5 mm/s statt bisher 25. Wirkt sofort ohne Zurücksetzen der Position; bei laufender Vorschau wird vergangene Zeit vor dem Tempowechsel noch mit dem alten Wert verrechnet. Aktuelles Tempo in Bedienleiste. Speicherung mit bestehendem Registry-Datenstamm; keine Änderung der Maschinenvorschübe. Standard, Wertebereiche und JSON-Speicherrundlauf geprüft, Build erfolgreich.

## Einstellungs-Unterreiter

Einstellungen enthält Kommunikation, Achsen, Geschwindigkeit, Spindel, Werkzeug, Darstellung und Vorschau. Gemeinsamer Datenstamm, gemeinsames Registry-Feld und Laden/Speichern für alle Reiter. Kategoriegefilterte Eigenschaftsfelder zeigen nur den jeweiligen Bereich; Darstellung zeigt Farben direkt ohne äußere Untergruppe. Sieben Reiter mit korrekten Eigenschaften und gemeinsamer Datenbindung geprüft, Bedienfläche gerendert und visuell geprüft. Build erfolgreich.

## Zuletzt gewählter Einstellungsreiter

Jeder Unterreiterwechsel wird sofort unter HKEY_CURRENT_USER\Software\Bork\CNC26\Ansicht im Wert EinstReiter gespeichert und beim erneuten Erzeugen der Einstellungen wiederhergestellt. Speicherung nach Reitertitel; fehlende/unbekannte Werte behalten den ersten Reiter bei. Kein Speichern-Klick erforderlich. Fehler erscheinen als Hinweis im Einstellungsbereich.

Vorschau-Standard auf Wunsch wieder 25 mm/s. Dieter führt das beobachtete Ruckeln auf die RustDesk-Bildübertragung zwischen Institut und Seesbach zurück. Tempo bleibt einstellbar; ausdrücklich gespeicherte Benutzerwerte werden nicht überschrieben.

## Hauptmenü statt oberer Reiter

Menüfolge: Datei, Maschine, Zeichnung, Quelldaten, Einstellungen, Hilfe, Beenden. Drei Hauptansichten werden über Menüeinträge umgeschaltet; bisherige obere Reiterleiste entfällt. Aktive Ansicht per Haken markiert. Einstellungs-Unterreiter und ihr gemerkter Zustand bleiben erhalten. Beenden verwendet Form.Close wie das Fenster-X einschließlich Positionsspeicherung. Build erfolgreich.

## Mauseditor

Hauptmenü Bearbeiten direkt nach Zeichnung als Schalter. Blendet Linie, Kreis, Rechteck mit Tooltips in der Bedienleiste ein. Während des Bearbeitens ist Start der Vorschau gesperrt. Erneuter Werkzeugklick oder Escape beendet den Zeichenmodus und ermöglicht Auswahl/Verschieben; Verlassen der Zeichnungsansicht beendet Bearbeiten.

Linie: Linksklick setzt Anfang und weitere Eckpunkte; Rechtsklick schaltet zyklisch 90°, frei, 45°. Escape übernimmt bereits gesetzte Segmente und verwirft nur die unbestätigte Verlängerung. Kreis: erster Linksklick Mitte, Mausabstand Radius, zweiter Linksklick übernimmt; intern 128 Strecken. Rechteck: zwei gegenüberliegende Ecken per Linksklick. Escape verwirft unfertige Kreise/Rechtecke. Grüne Doppellinie zeigt Werkzeugbreite mit runden Enden, blaue Mittellinie bleibt sichtbar.

Ohne Zeichenmodus: Kontur nahe einer Linie anklicken (8 Pixel Treffertoleranz), Auswahl magenta. Erneut linke Taste auf ausgewählter Kontur drücken, ziehen, loslassen: komplette Kontur verschieben. Neue Datenliste entsteht als Kopie; geladene Originalbytes und Quelldatei bleiben unverändert. Bei Verlust der Mausbindung oder Escape wird eine laufende Verschiebung verworfen.

Innen-/Außenerkennung und korrigierte Vorschau werden nach Änderungen neu berechnet. Bereits zugewiesene Seiten werden soweit Konturindizes erhalten bleiben übernommen. Neu gezeichnete offene Linienzüge erhalten Mittig. Einzelstrecken werden auch allgemein automatisch mittig behandelt. Ungültige Geometrien bleiben editierbar; korrigierte Vorschau ist gesperrt.

Wichtig: Bearbeitungsgeometrie derzeit nur im Arbeitsspeicher; Projektdateispeicherung noch nicht vorhanden. Noch keine Geometrie-Rückgängigfunktion.

Prüfung: automatisierte Mauseingaben für Linienzug/90°/frei/45°/Escape, Kreis und Rechteck, Auswahl und Verschieben erfolgreich. Grüne Doppellinien gerendert und visuell geprüft. Menüposition, eingeblendete Werkzeuge und gesperrter Vorschau-Start geprüft. Release-Build erfolgreich.

## Bearbeitungsseite per Kontextmenü

Neue Kreise/Rechtecke erhalten ausdrücklich Innen; Linienzüge Mittig. Vorgabe als Metadatum der Bearbeitungsgeometrie, bleibt beim Verschieben und erneuter Konturerkennung erhalten. Rechtsklick im Auswahlmodus auf eine Konturlinie öffnet Innen fräsen / Außen fräsen / Mittig fräsen mit Haken an der aktuell wirksamen Seite. Bei offenen Wegen sind Innen/Außen bis zur Unterstützung offener Offsets deaktiviert. Rechtsklick während Linienentwurf schaltet weiterhin den Winkelmodus. Eigenschaftenänderungen und Kontextmenü verwenden dieselbe Seitenvorgabe und berechnen die Vorschau neu. Sitzungsdaten, noch keine Projektdateispeicherung. Defaults für gezeichnete Kreise/Rechtecke sowie Mausbedienung geprüft.

## Projektdateien und dauerhafte Geometrie

Grüne Konturkennzeichnung nach Übernahme entfernt; nur Entwürfe sind grün. Eigenes Format CNC26 Version 1 mit Originalbytes, Quelle/UTC/SHA256, allen Arbeitskoordinaten/Seiten und Werkzeug-/Vorschauparametern. Automatisches Speichern bei übernommenen Änderungen. Neustartreferenz zeigt auf Projekt. Standarddatei neben Quelle mit Endung .cnc26; frühere Version als .bak. Geänderte Quelle wird per Datum plus Hash erkannt und erst nach Entscheidung als neues Projekt importiert. Originale bleiben unverändert. Dateitausch/Schließen schützt ungesicherte Änderungen. Details in Projektdateien.md.

Prüfung erfolgreich: Datei-Rundlauf, alle Koordinaten/Seiten/Parameter, Originalerhalt, Backup, Hashkonflikt, parallele Schreibsperre, fehlende Quelle, geänderte Quelle mit neuerem/älterem Datum, reine Datumsänderung ohne Inhaltsänderung und ungültige Version. Zusätzlich Anwendungsinstanzen geprüft: Import aus Testdatei, Bearbeitung mit automatischer Speicherung, Neustart über gespeicherte Projektadresse, geänderte Koordinaten und Werkzeug wiederhergestellt, Originalbytes unverändert. Startzustand des Tests separat gehalten; keine Veränderung des tatsächlichen zuletzt verwendeten Werkstücks. Release-Build erfolgreich. Debug-Ausgabe war durch die laufende Benutzeranwendung gesperrt; vor dem nächsten Start diese schließen und Projektmappe neu erstellen.

## Präzisierung des Speicherablaufs durch Dieter

Datei > Gerber importieren statt Gerber-Datei öffnen. Reiner Import markiert das Werkstück ungesichert. Nach übernommener Bearbeitung und spätestens beim Beenden/Dateitausch erscheint Koordinaten speichern. Gerber-Projektbezeichnung aus TF.ProjectId, sonst Quell-Dateiname, plus aktuelles Datum yyyy-MM-dd sind als frei änderbarer Dateiname vorbelegt. Keine automatische Vergabe eines Namens neben der Quelle mehr. Nach erfolgreichem Speichern wird ausschließlich die gewählte CNC26-Projektadresse als neuer Startstand hinterlegt. Abbrechen hält das Werkstück offen; Quelldatei bleibt unverändert. Tests für Titel/Bezeichnung/Datum, eigenen Namen, Speicherdialog nach Editieren, reinen Import beim Beenden, Abbrechen und Neustart erfolgreich. Release-Build fehlerfrei. Aktueller Ablauf vollständig in Projektdateien.md beschrieben.

## Neues Werkstück und Arbeitsbereich

Datei > Neu (Strg+N) öffnet ein leeres, direkt editierbares Werkstück. Ungesicherte bisherige Arbeit wird vorher zum Speichern angeboten. Freie Zeichnungen werden ebenfalls als CNC26-Projekt gespeichert.

Einstellungen > Arbeitsbereich: Vorgabe X = 300 mm, Y = 200 mm; beide Maße sowie Rasterweite und Sichtbarkeit sind veränderbar und im gewählten Registry-Datenstamm speicherbar. Der zuletzt verwendete Datenstamm wird beim Start geladen. Millimetermaßstäbe und Raster beziehen sich auf den festen Arbeitsbereich, nicht auf die Zeichnungsgröße. Mausrad vergrößert/verkleinert um die Mausposition; mittlere Maustaste verschiebt die Ansicht; Einpassen zeigt den gesamten Rahmen. Raster ist eine Zeichenhilfe ohne Fangfunktion.

Statusanzeige: absolute Mausposition X/Y sowie B/H und Weglänge L für Entwurf, Auswahl oder Werkstück. Neue oder verschobene Koordinaten außerhalb des Bereichs werden abgewiesen. Für die Vorschau wird zusätzlich die Fräserbreite geprüft. Bereits gespeicherte oder importierte übergroße Zeichnungen bleiben zur Korrektur sichtbar; die Vorschau ist gesperrt. Noch keine Maschinenansteuerung.

Prüfung: leeres Werkstück, Speichern ohne Gerber, Einstellungs-Rundlauf, Bereichsgrenzen einschließlich Werkzeugradius, Rasterdarstellung, Mauskoordinaten und Zoomanker erfolgreich. Release-Build fehlerfrei.
## Speicherablauf ohne wiederholte Dialoge
Unbenannte Werkstücke bleiben beim Bearbeiten im Speicher; der Namensdialog erscheint erst bei Strg+S, Beenden oder Werkstückwechsel. Nach erster Namensvergabe werden Änderungen still in derselben Projektdatei gesichert. Strg+S sichert ebenfalls ohne Namensdialog; Speichern unter fragt ausdrücklich einen neuen Namen ab. Schreibfehler und Konflikte werden weiterhin angezeigt. Prüfungen für ausbleibende Dialoge, erste Namensvergabe, stilles Speichern und Neustart erfolgreich.

## Fräsfolge

Knopf Fräsfolge in der Bedienleiste beendet Bearbeiten und zeigt nummerierte Konturen. Konturen in gewünschter Reihenfolge anklicken; bereits angeklickte bleiben fest, übrige folgen in bisheriger Folge. Automatisch: innen zuerst setzt den Entwurf zurück. Übernehmen prüft geometrische Abhängigkeiten: innenliegende Konturen einschließlich offener Linien müssen vor umschließenden Konturen bearbeitet werden. Bei Konflikt wird eine automatische Korrektur angeboten; Nein hält den Entwurf offen. Korrektur erhält die Wunschfolge soweit die Abhängigkeiten es erlauben. Escape/Abbrechen, Ansichtswechsel und Start/Pause/Stopp verwerfen unbestätigte Änderungen.

Bestätigte Folge wird im CNC26-Werkstück gespeichert; Vorschau und Fahrtwege verwenden sie. Alte Dateien ohne Folge erhalten automatisch innen zuerst. Geometrieänderungen setzen die manuelle Folge zurück. Noch keine Maschinenansteuerung.

Prüfung: manuelle Folge durch Mausklick, Nummerndarstellung visuell, Abhängigkeiten/Korrektur, tatsächliche Fahrtwegfolge, Dateirundlauf, Übernehmen, Escape und Start erfolgreich. Gesamte Prüfreihe und Release-Build erfolgreich.
## Kürzere Leerfahrten
FahrPlan optimiert die Summe der An- und Weiterfahrten bei unveränderter Fräsfolge. Geschlossene Konturen beginnen an einem günstig gewählten vorhandenen Bahnpunkt; ihre Umlaufrichtung bleibt erhalten. Offene Wege können vom günstigeren Ende aus bearbeitet werden. Dynamische Programmierung wählt die insgesamt kürzeste Kombination aus diesen Kandidaten, keine bloße Nächster-Punkt-Heuristik. Keine freie Eintrittsposition zwischen Bahnpunkten und keine automatische Änderung der Konturfolge. Berechnung erfolgt beim Planaufbau auch für vorhandene Werkstücke. Prüfung gegen vollständig enumerierte Kandidaten, gewünschte Rechteckecke, durchgehende Wege und unveränderte Schnittlänge erfolgreich; gesamte Prüfreihe bestanden.

## Haltestege setzen

Bearbeiten zeigt Haltesteg in der Bedienleiste. LM auf eine Kontur setzt einen Steg mit der aktuellen Vorgabe aus Einstellungen > Werkzeug (halber/ganzer Durchmesser oder frei). Die Breite wird beim Setzen im Werkstück festgehalten; spätere Vorgabenänderungen gelten für neue Stege. Grüne weiß gefüllte Markierung zeigt die Stelle; die berechnete Überfahrt erscheint in Fahrwegfarbe. RM auf die Markierung bietet Haltesteg entfernen. Erneuter Werkzeugklick oder Escape beendet das Setzen. Mehrere Stege sind möglich.

Metadaten enthalten Kontur, relative Position entlang der Sollkontur und Materialbreite. Vollständige Sollkontur bleibt erhalten. Planaufbau projiziert die Stelle auf die korrigierte Werkzeugbahn und nimmt dort Breite plus Fräserdurchmesser vom Schnitt aus. Geschlossene Nahtstellen und überlappende Bereiche werden berücksichtigt. An Kurven/Ecken ist die verbleibende Materialform geometrieabhängig. Überfahrten tragen zusätzlich Haltesteg=True als Kennzeichen für die später nötige Z-Anhebung; derzeit keinerlei Maschinen-/Z-Aufträge. Fräsfolge und optimierte Rückfahrt bleiben erhalten. Beim Verschieben einer Kontur bleibt die relative Stegposition erhalten; Kopien erhalten derzeit keine zusätzlichen Stegkopien.

Prüfungen: Knopf/LM, Vorschau, Steg- und Werkzeugbreite, Naht/Ecken, Überlappung, Wegkontinuität, Entfernen und Dateirundlauf erfolgreich. Markierung visuell geprüft, gesamte Prüfreihe erfolgreich.
## 27.10.2026 – vollständiges VB.NET-Projekt unter VB.NET
Projektmappe, src mit beiden vollständigen Projekten, SDK-/Buildkonfiguration und .pruefung nach VB.NET verlegt. Quellen vor Entfernen der ursprünglichen Dateien per SHA256 verglichen; Programmausgabe neu erstellt. Release-Build am neuen Ort: 0 Fehler, 0 Warnungen. Neue Projektmappe VB.NET\CNC26.sln öffnen. Dokumentation und Sicherungen bleiben im Hauptordner. Projektablage.md beschreibt die neue Struktur.

## 30.10.2026 – Fräsfolge per Nummerntausch
Die einmalige Anklickfolge durch wiederholbares Ziehen/Tauschen ersetzt. LM auf Nummer halten, Zielnummer anfahren und loslassen tauscht beide Plätze. Quellnummer magenta, Ziel orange, mitlaufende Nummer als Ziehhinweis. Nummernschilder werden direkt getroffen; Konturlinien bleiben alternative Treffer. Geometrie bleibt unverändert. Freies Ablegen oder Verlust der Mausbindung verwirft den Zug. Übernehmen und Innen-vor-Außen-Prüfung bleiben erhalten; Escape verwirft den Entwurf. Wiederholter Tausch, freies Ablegen, einfacher Klick ohne Tausch, Übernehmen und Gesamttests erfolgreich.

## Fräsfolge sofort speichern
Übernehmen entfernt. Jeder gültige Nummerntausch sowie Automatisch: innen zuerst übernimmt den Plan sofort und sichert benannte Werkstücke still. Status meldet gespeichert, fehlenden Dateinamen oder Schreibfehler. Unsichere Tauschaktionen werden vor Änderung abgewiesen. Fertig/Escape beendet nur den Modus, bestätigte Tauschaktionen bleiben bestehen. Dateirundlauf und Laden in neuer Anwendungsinstanz sowie ausbleibender Namensdialog geprüft; gesamte Prüfreihe erfolgreich.

## LM-Handfunktion
In normaler Zeichnungsansicht aktiviert zwei Sekunden ruhiges Halten der linken Maustaste die Hand. Weiterhin gedrückt verschiebt die Ansicht in X/Y; Loslassen beendet. Nachfolgender Klick wird unterdrückt, damit kein Vorschau-Start ausgelöst wird. Vorzeitige Bewegung über 4 Pixel verwirft die Wartephase. Bearbeiten und Fräsfolge behalten ihre eigene LM-Bedienung. Mittlere Maustaste funktioniert weiterhin. Timer wird beim Freigeben entsorgt. Automatisierte Ereignisprüfung und gesamte Prüfreihe erfolgreich.

## Ansicht mit Strg + LM verschieben
Nach Benutzerrückmeldung MM funktioniert, Zwei-Sekunden-LM funktioniert praktisch nicht zuverlässig: Timer entfernt. Stattdessen Strg + LM aktiviert sofort die Hand. MM bleibt erhalten; reine LM bleibt Auswahl/Zeichenfunktion. Auch im Editor und in Fräsfolge möglich, sofern kein anderer Zug läuft. Nachklick wird unterdrückt. Prüfungen für Aktivierung, Verschiebung, Loslassen, normale LM, Editor und MM sowie Gesamttests erfolgreich.

## F5 und Konturrastung
F5 öffnet Rasterweite (0,1 bis 1000 mm); Wert wird über gemeinsamen Einstellungsstamm an Anzeige und Rastung übergeben. Dauerhafte Statusanzeige Rastung: n mm · F5. Verschieben/Kopieren rastet gemeinsamen linken unteren Bezugspunkt absolut ein, ohne Geometrieverformung. Strg während des Ziehens schaltet temporär frei; auch bereits markierte Konturen können mit Strg+LM direkt frei gezogen werden. Strg+LM auf freier Fläche bleibt Ansichtverschiebung. Normales Anklicken ohne Bewegung verändert keine Koordinaten. Prüfungen für Gruppenrastung, Strg, Klick, Konflikt mit Ansichtverschiebung, Wertübergabe/Status und gesamte Prüfreihe bestanden.

## 30.10.2026 – Werkstückgruppen
Automatische Gruppen anhand äußerster geschlossener Umrandung und ihrer Inhalte. Manuelle Gruppen und unterdrückte Automatikzuordnungen dauerhaft im Werkstück. Gruppieren/Gruppe auflösen in Bearbeiten; Gruppenschilder und gestrichelte Rahmen zeigen Zugehörigkeit. Auswahl erweitert auf Gruppe. Fräsfolge tauscht Gruppenschilder als Blöcke; Konturennummern bleiben einzeln tauschbar. Automatik arbeitet ganze Gruppen ab, nach Entfernung geordnet und mit Innen-vor-Außen innerhalb/zwischen Gruppen. Gespeicherte manuelle Reihenfolge hat Vorrang und bleibt bei Verschiebungen erhalten. Prüfungen für zwei Platten, Gruppe auswählen, Auflösen ohne automatische Wiedervereinigung nach Laden, erneutes Gruppieren, Haltestegerhalt, Blocktausch und Dateispeicherung bestanden. Darstellung visuell geprüft; Gesamttests erfolgreich.

## Nummerntausch über Gruppengrenzen
Nach Rückmeldung 5 auf 10: Zugehörigkeit wird beim Ablegen ausgewertet. Konturennummern verschiedener Gruppen lösen nun denselben Blocktausch wie die Gruppenschilder aus. Eine vorher vermischte manuelle Reihenfolge wird für diese beiden Gruppen als zusammenhängende Blöcke aufgebaut, interne Reihenfolge bleibt erhalten. Quelle/Ziel-Gruppen farbig hervorgehoben. Innerhalb einer Gruppe bleibt Einzeltausch mit Innen-vor-Außen-Prüfung. Integrationstest mit zuvor vermischter Folge und sofortigem Dateirundlauf erfolgreich; gesamte Prüfreihe bestanden.

## Konturtausch mit abhängigen Außenkonturen
Rückmeldung 8 zu 12: Direkter Tausch hätte den kleinen Kreis hinter seinen Außenkreis 9 gesetzt. Statt Ablehnen wird die Wunschfolge stabil nach Innen-vor-Außen korrigiert; das vorgezogene andere Innenteil bleibt vorne, die abhängige Außenkontur folgt ihrem Innenkreis. Speichern weiterhin sofort, Status ergänzt Anpassungshinweis. Ereignisprüfung mit sieben Konturen (Innenteil vorziehen) und Gesamttests erfolgreich.

## 30.10.2026 – kostenlose lokale Hilfe
Fragen und Antworten unter Hilfe/F1, modelloses Fenster mit Fragensuche, Trefferliste und Antwortfeld. 30 kuratierte Bedienfälle. Lokale JSON-Sammlung wird zur EXE kopiert und zusätzlich eingebettet. Fehlende oder defekte Datei wird abgefangen. Keine Netzwerkzugriffe, API-Abhängigkeit oder erzeugten Antworten. Suchtests, Reserve, defekte Datei, F1 und Fenster geprüft; TableLayoutPanel für stabile Darstellung. Pflegeanleitung Hilfesammlung-pflegen.md.

## Raster automatisch sichern; Entf und Strg+Z
Rasterweite/-anzeige werden direkt bei Änderung gesichert, auch über F5 und PropertyGrid. Neustart und Schreibfehler geprüft. Entf/Löschen entfernt die markierte Auswahl samt zugehörigen Haltestegen. Verbleibende Konturen, Gruppen, Einzelstatus und Fräsfolge werden neu zugeordnet. Leere Werkstücke werden sichtbar geleert und gespeichert. Sitzungshistorie bis 50 Änderungen ohne Originalbyte-Kopien; Strg+Z/Rückgängig stellt Geometrie, Haltestege, Gruppen, Einzelstatus, Reihenfolge, Fräserdurchmesser und Vorschautempo wieder her. Dateiwechsel/Neu löscht Historie. Benannte Werkstücke sichern auch Löschung und Rückgängig automatisch. Tests für Kernfunktion, Auswahlereignisse, Zuordnungen, vollständiges Leeren, Wiederherstellen, Dateiwechsel und Raster-Neustart/Fehler erfolgreich. Hilfetexte aktualisiert.

## Internes Prüfprogramm – Fehlerfang
Benutzer meldet Windows-Absturzdialog Pruefung.exe. Bei Prüfung kein Testprozess mehr aktiv; genaue Ausnahme des abgebildeten Altfensters nicht aus dem Screenshot ableitbar. Prüfprogramm besitzt jetzt zentralen Fehlerfang mit Rückgabewert 1 und lokalem Fehlerprotokoll statt unbehandelter Testausnahme. Absichtliche Fehlerprobe abgefangen/protokolliert; anschließende gesamte Prüfreihe einschließlich Rasterpersistenz und Entf/Strg+Z erfolgreich. Keine Änderung am CNC26-Maschinenverhalten.

## Strg+C/V und Haltestege mitkopieren
Standardablauf ergänzt: vollständiges unabhängiges Konturpaket in eigener Windows-Ablage; Strg+V/Einfügen aktiviert Mausvorschau und LM-Platzierung, Escape verwirft. Vorhandenes Ziehkopieren nutzt dasselbe Paket. Haltestege, Gruppen, Einzelstatus und wirksame Seiten bleiben erhalten, Nummern werden beim Einfügen neu zugeordnet. Originalbytes und private Quellpfade werden nicht in die Ablage aufgenommen. Bei belegter Windows-Ablage steht die aktuelle interne Kopie weiter bereit. Mehrfache Kopien, Platzierung, Grenzen, Quelllöschung, Haltestege/Gruppen, Seitenvorgabe, Ziehkopie und Rückgängig geprüft; eingefügte Haltestegmarkierungen visuell geprüft. Interne Hilfetexte aktualisiert.

## Rasterdialog – direkte Eingabe
Beim Öffnen des F5-Rasterdialogs erhält die Zahl nach Anzeigen des Fensters den Fokus; der gesamte Zahlenwert ist markiert und kann sofort überschrieben werden. Hilfetext entsprechend ergänzt. Aktuelle Hilfe enthält bereits Strg+C/V samt Haltestegen, Entf/Strg+Z, Raster-Autospeicherung, Gruppen und Fräsfolge. Release-Build erfolgreich, 0 Fehler/0 Warnungen.

## Rechte Kontur-/Eigenschaftenleiste entfernt
Auf Benutzerwunsch rechte Konturauswahl, PropertyGrid und Beschreibungsfeld vollständig entfernt; SplitContainer entfällt, Zeichnungsansicht erhält die volle Breite. Unsichtbare alte Auswahlverwaltung entfernt. Seitenwahl per RM direkt auf Kontur bleibt erhalten. Diagnoseanweisung und Hilfetext angepasst. Gesamte Prüfreihe erfolgreich.

## 01.11.2026 – automatische USB-Maschinensuche
Benutzerkorrektur umgesetzt: automatische Suche beim Programmstart und beim Öffnen der Auswahl. Je Port höchstens zwei ID-Abfragen mit jeweils 100 ms Antwortzeit, ohne Startpause und ohne selbst erzeugte TimeoutException bei ausbleibender Antwort. Nicht blockierendes ReadExisting und direkte Prüfung der sechs mit Doppelpunkt abgeschlossenen Felder. Nur tatsächlich erkannte CNC26-Maschinen werden angeboten. Kleine Auswahl statt manueller Port-/Baudbedienung und Diagnosefenster. Ein Auswahlwechsel übernimmt den bereits geprüften offenen Port ohne zusätzliche ID und speichert sofort Port, Baudrate, Typ, Model und Hersteller unter HKCU\Software\Bork\CNC26\Verbindung. Neustart stellt die gespeicherte Zuordnung automatisch her; Firmwarewechsel bleibt zulässig, mehrdeutiger COM-Wechsel erfordert Auswahl. Nicht ausgewählte Ports werden freigegeben. WMI-Suche und System.Management-Abhängigkeit entfernt. Protokoll-/Suchtests mit zwei simulierten Maschinen und UI-Auswahl erfolgreich; gesamte bisherige Prüfreihe und Release-Build erfolgreich. Kein Test an realer Hardware. Bedienung siehe USB-Verbindung.md.


## 01.11.2026 – Spindeltaste mit bestätigtem K1-Zustand
Aktuellen BASCOM-Stand im ursprünglichen Maschinenordner gelesen: SPINDEL mit Feld 2 gleich 1/0 schaltet K1 ohne direkte Antwort; SPINDEL? fragt K1 ab und antwortet über TxSet mit leerem INFO-Feld. VB.NET ergänzt eine Taste oben rechts, rot bei bestätigtem EIN, neutral bei AUS und Fragezeichen bei unbekanntem Zustand. Nach jeder erfolgreichen Verbindung wird der aktuelle Zustand automatisch abgefragt; keine Speicherung oder automatische Wiederherstellung eines Einschaltzustands. Ein Klick bei bekanntem Zustand sendet genau einen Schaltbefehl, danach mit 20 ms Abstand eine Statusabfrage. Statusabfrage höchstens zweimal mit jeweils 100 ms; keine Wiederholung des Schaltbefehls. Bei unbekanntem Zustand fragt der Klick ausschließlich ab. Zustände werden beim Maschinenwechsel und Trennen gelöscht. Simulierter Protokoll-/Manager-/UI-Test inklusive roter Anzeige erfolgreich; echte Hardware nicht geschaltet. Vor dem Hardwaretest das noch im gespeicherten BASCOM-Code vorhandene temporäre Wait 5 entfernen. Details in USB-Verbindung.md.


## 01.11.2026 – laufender Empfang der Spindelmeldung
Benutzer meldet wiederholtes SPINDEL? trotz sichtbarer K1-Antwort auf der Steuerkarte. Festgestellte Empfangslücke im VB-Ablauf: Empfang nur während der kurzen Anfragefenster, anschließend keine Auswertung; beim nächsten Klick wurde der Eingang verworfen. Bei unbekanntem Zustand fragte die Taste deshalb erneut ab. Laufenden nicht blockierenden Empfang auf dem verbundenen Port ergänzt (100-ms-UI-Takt, gemeinsame Zugriffssperre mit Befehlen), Telegrammreste über Lesevorgänge erhalten und DiscardInBuffer vor Spindelaktionen entfernt. Jede bestätigte Spindelmeldung aktualisiert Zustand und Oberfläche über SpindelNeu; beim Verbindungswechsel werden Puffer und Zustand gelöscht. ID-Suchregeln unverändert. Regression für späte Teilantworten sowie automatische rote Anzeige und nachfolgenden AUS-Klick mit echter WinForms-Nachrichtenschleife und simuliertem Gerät erfolgreich. Kein Hardwareeingriff. Hauptform erlaubt zur Prüfung die Übergabe einer Verbindungsinstanz im Konstruktor; parameterloser Programmstart bleibt erhalten.


## 01.11.2026 – tatsächliche Spindel-Rohantwort gemessen
Nach unverändertem Hardwareverhalten gezielte Rohmessung am gespeicherten COM14 durchgeführt, ausschließlich ID und SPINDEL? ohne Schalten. ID nach 83 ms sauber, Spindelantwort nach 15 ms mit unsichtbaren Bytes 04/05 in den als leer vorgesehenen Reservefeldern: 5350494E44454C3F3A313A0405043A3A043A3A0D0A. Damit war die vorher vermutete Verspätung nicht die Ursache dieses Falls; der strenge VB-Leerfeldvergleich verwarf die Antwort. SpindelLesen erlaubt nun C0/Leerzeichen nur in den unbenutzten Leerfeldern, behält Feldzahl, Abschluss, Länge, Kennung und K1-Wert 0/1 bei. Fehlercodes und Steuerzeichen im Zustandswert werden weiterhin abgelehnt. Regression mit den exakt gemessenen Bytes und Teilantwortverarbeitung erfolgreich. Rohmessung in .pruefung/Spindel-Rohmessung.txt. BASCOM-Datei unverändert.

## 08.11.2026 – erster Tastatur-Fahrversuch
Maschine → Tastatursteuerung öffnet einen eigenen Bedienbereich nach erfolgreicher Verbindung. Pfeil rechts/links sendet >/<, Pfeil auf/ab A/V, Bild auf/ab ZUp/ZDn. Feld 2 enthält die positive Anzahl Motorschritte, die vier restlichen Felder bleiben leer; sechs Schlussdoppelpunkte im Telegramm, anschließend LF. Beispiel: >:50::::: plus LF. BASCOM ordnet Befehlsrichtung und Vorzeichen zu.
Einstellungen → Achsen → Tastatur: Schritte je Tastendruck: Vorgabe 50, Bereich 1..65535, Speicherung mit den übrigen Grundeinstellungen über Speichern. Alte Einstellungen ohne diesen Wert erhalten 50. Der Bedienbereich übernimmt den Wert beim Öffnen.
Ein physischer Tastendruck sendet einen Auftrag. Windows-Tastenwiederholung wird unterdrückt; keine Vergrößerung bei gehaltenen Tasten, keine PC-Rampenberechnung. Kein Auftragsstau während belegter Schnittstelle. Gesendet ist keine bestätigte Bewegung oder Fertigmeldung; deren Abstimmung folgt mit Dieters BASCOM-Ausbau. Keine automatischen Fahrten beim Öffnen/Schließen des Fensters. Die Firmware wird von Dieter bearbeitet; diese Änderung schaltet keine reale Maschine.
Prüfung 08.11.2026: Release-Build erfolgreich, 0 Fehler/0 Warnungen. Separater Test mit simuliertem IGerPort prüft alle sechs exakten Befehle samt LF, Wertebereich, Altbestand mit Vorgabe 50, Einstellungs-Speicherrundlauf, Tastenbelegung, unterdrückte Windows-Wiederholung, keine Zusatzbefehle beim Öffnen/Schließen, belegten Sendeweg und Trennung bei Schreibfehler. Bedienfenster gerendert und visuell geprüft. Keine echten COM-Ports geöffnet, keine Hardware bewegt.

## 08.11.2026 – VB-Protokoll an BASCOM 7.1 angepasst
Dieser Eintrag ersetzt die alte Richtungskennzeichnung im ersten Tastaturversuch. Format: Befehl:X:Y:Z:Gkw:Info: plus LF. Die Tastatur sendet X/Y/Z mit Vorzeichen: rechts/links X +/-; auf/ab Y +/-; Bild auf/ab Z +/-. Nicht bewegte Achsen werden als 0 übertragen. Beispiele: X:50:0:0:50000:: und Y:0:-50:0:50000::. F mit XYZ-Schrittzahlen ist im gemeinsamen Telegrammaufbau vorbereitet; der Automatikbetrieb bleibt deaktiviert.
Einstellungen → Achsen enthält Schritte je Tastendruck (Vorgabe 50) und Tastatur: Gkw (Vorgabe 50000, Bereich 30000..63000). Höherer Gkw bedeutet schneller; der Wert wird in jedem Fahrauftrag erneut gesendet. Beide Werte werden beim Öffnen der Tastatursteuerung übernommen und mit Speichern in den gemeinsamen Grundeinstellungen gesichert. Die tatsächliche mechanische Richtung folgt den BASCOM-Richtungskonstanten. Gehaltene Tasten wiederholen weiterhin keine Fahrten. Keine Maschinenbewegungen durch diese Änderung.
Prüfung Protokoll 7.1: Release-Build 0 Fehler/0 Warnungen. Simulierte Tests für alle sechs Tastendrücke einschließlich Vorzeichen und Achsfeldern, F-Telegramm, Gkw-Grenzen, alte Befehle abweisen, Einstellungs-Speicherrundlauf und Altbestand, unterdrückte Tastenwiederholung sowie Verbindungsfehler erfolgreich. Bedienfenster gerendert. Keine echte Hardware angesteuert.

## 08.11.2026 – Fahrtrückmeldungen sichtbar
Nach Benutzerbefund Empfang an Steuerkarte, aber keine Bewegung: VB zeigt im Tastaturfenster jetzt neben Gesendet auch die empfangene BASCOM-Antwort einschließlich Rohtelegramm. E-, X-, Y-, Z-, F- und ERR-Antworten werden im laufenden Empfang erkannt, auch über mehrere Lesevorgänge verteilt. LIMIT, GKW, BUSY und weitere Ablehnungen sind direkt sichtbar. Schrittzählung ist keine unabhängige Messung einer tatsächlichen mechanischen Bewegung. Keine Hardware angesteuert; Ursache der ausbleibenden Bewegung noch offen.
Prüfung Fahrtrückmeldung: Release-Build 0 Fehler/0 Warnungen. Simulierter Empfang einer geteilten LIMIT-Antwort und unmittelbar folgenden E-Fertigmeldung erfolgreich; Anzeige aus Empfangsthread im Bedienfenster geprüft und gerendert. Keine reale Hardware angesteuert. Benutzer berichtet keine PB0-Terminalausgabe und prüft _Debug; Firmwareversion und Ursache der Bewegungsblockade sind noch nicht bestätigt.

## 08.11.2026 – Fahrttasten nur mit Strg
Im Tastaturfenster fahren ausschließlich Strg+Pfeil rechts/links/auf/ab sowie Strg+Bild auf/ab. Einzelne Tasten und Kombinationen mit Alt oder Umschalt senden keine Fahrbefehle. Hinweise im Bedienfenster angepasst. Windows-Tastenwiederholung weiterhin unterdrückt. Keine Änderung am BASCOM-Protokoll.

## 08.11.2026 – Zusatzfenster vollständig entfernt
Auf Benutzerwunsch FormHand und dessen Menüeintrag entfernt. Strg+Pfeile sowie Strg+Bild auf/ab wirken unmittelbar im aktiven Hauptfenster, einschließlich untergeordneter Bedienelemente. Ein nur auf dieses Hauptfenster begrenzter Nachrichtenfilter verhindert Konflikte mit anderen Fenstern; bei modalem Dialog ist Handfahrt nicht aktiv. Keine separate Freischaltung oder Fensteröffnung. Vorzeichen, Schritte und Gkw wie zuvor, Einstellungswerte werden bei jedem Tastendruck gelesen. Tasten allein sowie Wiederholung senden keine Fahrt. Sende- und Steuerungsantworten erscheinen im vorhandenen Diagnosefeld. Benutzerbild belegt inzwischen echte LIMIT-Antwort der Steuerkarte; Endschalterauswertung weiterhin zu klären.
Prüfung ohne Zusatzfenster: Release-Build 0 Fehler/0 Warnungen. Simulierter Hauptfenstertest prüft entfernten Fenstertyp und Menüeintrag, sechs Strg-Richtungen mit richtigen Telegrammen, keine Fahrt durch normale Tasten/Alt/Umschalt/Wiederholung, LIMIT im vorhandenen Diagnosefeld und sofortige Übernahme geänderter Schritte/Gkw. Hauptfenster bleibt nichtmodal und Einstellungen lassen sich bedienen. Keine echte Hardware angesteuert.

## 08.11.2026 – EN-Treiberfreigabe und BASCOM-Haltezeit
Neue EN-Taste im Hauptmenü: rot nur bei bestätigter Freigabe (GPIO EN Low), neutral bei AUS, ? bei unbekanntem Zustand. EN:1::::: gibt frei, EN:0::::: schaltet ab und stoppt gegebenenfalls eine Fahrt. EN?:::::: fragt den Zustand; Antwort EN?:1::::OK: beziehungsweise EN?:0::::OK:. Nach Verbindung wird abgefragt; automatische Firmwaremeldungen aktualisieren die Taste laufend. Keine optimistische Farbumschaltung und keine gespeicherte Einschaltvorgabe. Firmware 7.2 hält nach dem letzten Schritt drei Sekunden und schaltet dann eigenständig ab; manuell EIN ohne Fahrt hält ebenfalls drei Sekunden. Kein Flashen oder realer Hardwarezugriff bei der Implementierung.
Prüfung EN: VB Release-Build 0 Fehler/0 Warnungen. Simulierte EN-Startabfrage, EIN/AUS genau einmal, rote bestätigte Anzeige, spontane automatische Zustandsmeldungen, fehlende/späte Bestätigung und Trennen erfolgreich; Oberfläche gerendert und visuell geprüft. BASCOM 7.2 mit lokalem Compiler für _Debug=1 und 0 jeweils 0 Fehler; vorhandene Debug-Prints aus gespeichertem 17:46-Stand unverändert. Haltezeit rechnerisch an 299/300 Taktgrenze, während Fahrt, bei neuer Fahrt und manuellem Schalten geprüft. Firmware nur vorbereitet, nicht auf Steuerkarte übertragen; bestehende BASCOM-Datei unverändert.

## 12.11.2026 – Gerber-Vorschau vorgemerkt

Offen für einen späteren Arbeitsschritt: Unter Datei → Gerber importieren soll die Auswahl wie bei Projekt öffnen rechts sofort die rohe Sollkontur zeigen. Unterstützte Gerber-Dateien einschließlich .Mill und .Special* anzeigen. Änderungsdatum und zuletzt verwendeten Ordner beibehalten. Die Vorschau zeigt weder Werkzeug noch Radiuskorrektur oder Leerfahrten. Erst Öffnen übernimmt die Datei ins Werkstück.
