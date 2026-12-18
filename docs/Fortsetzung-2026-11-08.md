# CNC26 – Fortsetzung nach dem 08.11.2026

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

## Beim nächsten Mal

1. Zuerst Dieters vereinfachten Ansatz für EN besprechen; den verworfenen 7.2-Entwurf nicht als Grundlage ungefragt fortsetzen. Gewünscht bleibt: Treiber vor Fahrt einschalten, nach Leerlauf abschalten und EN über CNC26 schalten/anzeigen. Die bisher genannten drei Sekunden sind ein Ausgangswert, noch keine abgenommene Umsetzung.
2. Tatsächlich verwendeten BASCOM-Quellstand mit Dieter abgleichen. Gespeicherte Datei und bestätigter Maschinenstand sind derzeit nicht gleichzusetzen.
3. Bei der nächsten BASCOM-Überarbeitung die neue Gesamtstruktur anwenden. Schrittzählung und Absolutschritte bleiben zeitkritisch in der ISR; unnötige Prüfungen und Ausgaben gehören außerhalb.
4. Endschaltereingänge und Richtungen gezielt prüfen; danach Richtungsprüfung mit Freifahren ergänzen. Endschalterprüfung heute nicht wieder aktivieren.
5. Später Geschwindigkeit/Rampe und Maßstab verfeinern. Startabfrage aller Parameter und weitere Komfortfunktionen kommen zum letzten Schliff.

## Originalpfade

- Visual Studio: E:\OneDrive - JGU\onedrive\aktuelle Projekte -in Arbeit-\CNC26\VB.NET\CNC26.sln
- Gespeicherte BASCOM-Datei (enthält verworfenen 7.2-Entwurf): E:\OneDrive - JGU\onedrive\! IMB Projekte\IMB CNC Maschine\CNC Fräsmaschine\CNC Steuerung\BASCOM\7029 CNC Steuerkarte\7029CNC V7.1.bas
- Verbindliche Vorgaben: E:\OneDrive - JGU\onedrive\AVRKit\A16 Software BASCOM\! Liesmich\BASCOM_Programmiervorgaben_08-11-2026.docx, insbesondere Abschnitt 12.

Heute nur Dokumentation und Sicherung aktualisiert. Keine Maschinenbefehle, kein Flashen und keine neue Firmwarefreigabe.
