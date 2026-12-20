# CNC26 – automatische Maschinensuche

Stand 01.11.2026. CNC26 sucht beim Programmstart selbstständig nach angeschlossenen Maschinen. Die Baudrate beträgt ab Firmware 7.8 115200 Baud (bis 7.7: 128000) und wird aus der gespeicherten Zuordnung beziehungsweise den vorhandenen Einstellungen übernommen. Antwortet bei der gewünschten Rate keine Maschine, probiert CNC26 einmal die andere Rate; die erfolgreiche Rate wird mit der Zuordnung gespeichert.

## Bedienung

Ohne gespeicherte Zuordnung erscheint bei gefundenen Maschinen die kleine Maschinenauswahl. Angeboten werden ausschließlich Geräte, die sich mit einer gültigen CNC26-ID gemeldet haben. Die Liste zeigt Typ, Model, Hersteller, Firmware und COM-Port. Die Auswahl eines Eintrags verbindet sofort und speichert die Zuordnung in der Registry. Ein zusätzlicher Verbinden-Knopf und das gesonderte Speichern der Auswahl entfallen.

Beim nächsten Programmstart wird die gespeicherte Maschine automatisch wiedererkannt und verbunden. Bei mehreren Treffern bleibt die gespeicherte Auswahl maßgeblich. Hat sich die COM-Nummer geändert, ist die automatische Zuordnung nur bei eindeutig passenden Geräteangaben möglich; andernfalls wird die Auswahl angeboten. Eine neue Firmwareversion verhindert das Wiedererkennen nicht.

Über **Maschine → Maschine auswählen …** wird erneut gesucht oder eine andere Maschine gewählt. **Maschine → Trennen** gibt die Schnittstelle frei. Ein manuelles Trennen löscht die gespeicherte Auswahl nicht. Beim Programmende werden alle geöffneten Ports freigegeben. Nach USB-Portverlust erfolgt keine ungefragte laufende Wiederverbindung; beim nächsten Programmstart wird wieder automatisch gesucht.

## Suche und Protokoll

Je Port wird `ID::::::` mit LF gesendet und höchstens 100 ms auf eine gültige Antwort gewartet. Bleibt sie aus, wird genau einmal erneut gesendet und nochmals höchstens 100 ms gewartet. Einen dritten Versuch gibt es innerhalb einer Suche nicht. Eine sofortige Antwort beendet die Prüfung bereits nach dem ersten Versuch. Ausbleibende oder ungültige Antworten sind normale Suchergebnisse ohne selbst erzeugte Timeout-Ausnahme.

Beispielantwort: `ID:CNC26:7029:IT-BORK:0.1.3:OK:`

Der abschließende Doppelpunkt genügt zur Erkennung der vollständigen sechs Felder; zusätzliches CR/LF ist zulässig. Geprüft werden sechs Felder, Feldlänge bis zwölf druckbare ASCII-Zeichen, ID, Typ CNC26 und INFO OK. Die bereits erkannten Ports bleiben bis zur Auswahl offen. Die Auswahl sendet keine zusätzliche ID-Abfrage. Nicht gewählte Ports werden beim Schließen der Auswahl freigegeben.

Neben der ID-Abfrage sind die nachfolgend beschriebenen Spindelbefehle freigegeben. Automatik, Achsfahrten und sonstige Maschinenbefehle bleiben deaktiviert.

## Registry

`HKEY_CURRENT_USER\Software\Bork\CNC26\Verbindung`

Gespeichert werden Port, Baudrate, Typ, Model und Hersteller. Die erfolgreiche Auswahl speichert unmittelbar. Andere Grundeinstellungen werden dadurch nicht automatisch gespeichert.

## Prüfung

Mit simulierten Ports geprüft: ein erfolgreicher erster Versuch, Erfolg im zweiten Versuch, höchstens zwei Versuche ohne Antwort, fremde und ungültige Geräte ohne Ausnahme, zwei Maschinen, Auswahl ohne erneute ID, sofortiger Speicheraufruf nach Auswahl, Wiederzuordnung nach Firmware- und eindeutigem COM-Wechsel, mehrdeutige Zuordnung, Abbruch und Portfreigabe. Hardwaretest an der tatsächlichen Steuerkarte bleibt offen.

Gezielte Prüfung: `dotnet run --project .pruefung/Pruefung.csproj -c Debug --no-restore -- --verbindung` im Ordner VB.NET.


## Spindeltaste

Oben rechts im Hauptmenü befindet sich die Taste **Spindel**. Nach erfolgreicher Verbindung wird K1 automatisch abgefragt, auch beim automatischen Wiederverbinden nach einem Programmneustart. Der Einschaltzustand wird nicht in der Registry gespeichert oder beim Start wiederhergestellt; maßgeblich ist die aktuelle Rückmeldung der Steuerkarte.

- **Spindel EIN, rot:** Relaisausgang K1 ist bestätigt eingeschaltet. Klicken fordert AUS an.
- **Spindel AUS, neutral:** K1 ist bestätigt ausgeschaltet. Klicken fordert EIN an.
- **Spindel ?, neutral:** Zustand unbekannt. Klicken fragt nur den Zustand erneut ab.
- Ohne Verbindung ist die Taste deaktiviert.

Die Befehle entsprechen dem am 01.11.2026 gespeicherten Quellcode `7029CNC V7.0.bas` im ursprünglichen Maschinenordner:

| Zweck | Telegramm ohne LF |
|---|---|
| Einschalten | `SPINDEL:1:::::` |
| Ausschalten | `SPINDEL:0:::::` |
| K1 abfragen | `SPINDEL?::::::` |
| Antwort eingeschaltet | `SPINDEL?:1:::::` |
| Antwort ausgeschaltet | `SPINDEL?:0:::::` |

An jede Anfrage wird LF angehängt. Im BASCOM-Stand quittiert SPINDEL nicht selbst; SPINDEL? antwortet mit K1 im zweiten Feld und leerem INFO-Feld. VB.NET akzeptiert auch INFO OK und Leerzeichen um den Zustandswert. Nach einem einzelnen Schaltbefehl folgt mit 20 ms Abstand die Statusabfrage. Nur diese wird bei Bedarf einmal nach 100 ms wiederholt; der Schaltbefehl wird nicht wiederholt. Die Taste zeigt ausschließlich den bestätigten Zustand von K1, keine gemessene Motordrehzahl. Fehlende Bestätigung ergibt zunächst unbekannt. Der verbundene Port wird zusätzlich alle 100 ms ohne neue Anfrage gelesen. Später eintreffende Antworten bleiben erhalten und aktualisieren den Zustand sowie die Taste über ein UI-Ereignis. Der nächste Klick verwirft keine bereits eingetroffenen Antworten. Die ID-Suche bleibt auf zwei Versuche mit je 100 ms beschränkt.

Die gespeicherte BASCOM-Datei enthielt bei der Prüfung noch das vorübergehende `Wait 5` hinter PrintOut. Dieses muss für den Bedientest entfernt werden. Die Firmware wurde durch diese VB.NET-Erweiterung nicht verändert.

Die Prüfungen mit simulierten Geräten umfassen Startabfrage ohne Schalten, EIN/AUS, ausbleibende Bestätigung, abweichenden Istzustand, zwei Statusversuche, Maschinenwechsel, USB-Fehler und die rote Tastenanzeige. Keine reale Hardware wurde geschaltet.


## Gemessene Spindelantwort vom 01.11.2026

Direkte Abfrage am COM14: ID beim Lesen nach 83 ms vollständig, SPINDEL? nach 15 ms vollständig. Die Spindelantwort enthält allerdings in den unbenutzten Feldern 3 und 5 unsichtbare Bytes 04 und 05. Diese erscheinen nicht sichtbar in der BASCOM-Terminalausgabe. Die vorherige Prüfung auf exakt leere Felder hat die Antwort deshalb verworfen; die vermutete Verspätung war in diesem Fall nicht die Ursache.

VB.NET akzeptiert nun ausschließlich in den als leer vorgesehenen Reserve-/INFO-Feldern zusätzlich C0-Steuerzeichen und Leerzeichen, weiterhin maximal zwölf Zeichen. Kennung, sechs Felder, Schlussdoppelpunkt und der tatsächliche Zustandswert 0/1 bleiben geprüft. Druckbarer fremder Inhalt oder ein Fehlercode wird nicht ignoriert; im Zustandswert werden keine Steuerzeichen entfernt. Die echte Rohantwort ist als Regressionstest hinterlegt, einschließlich Verarbeitung über den laufenden Empfang. Rohmessung: VB.NET/.pruefung/Spindel-Rohmessung.txt. Die Ursache der gesendeten Leerfeld-Steuerbytes im BASCOM-Code wurde nicht verändert oder abschließend untersucht.


## Tagesabschluss 08.11.2026 – maßgeblicher Stand

Die folgenden Angaben haben Vorrang vor älteren Entwicklungsnotizen.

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
