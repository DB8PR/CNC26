# Steuerkarte 7029 – Befund aus dem übergebenen BASCOM-Text

Original unverändert in 7029-CNC-Steuerung-Original.bas. Keine Firmwareänderung und noch keine Maschinenverbindung.

- ATmega16, 14,7456 MHz, UART 128000 Baud. Separater Diagnoseausgang COMB.0 mit 8N1.
- Relative Schrittanzahlen an StepMot; StepAbsPos zählt richtungsabhängig mit.
- G1=63000, G2=50000, G3=40000 sind Timer1-Vorladewerte, keine mm/min. Grenzen laut Konstanten 30000..65535, Rampenschwelle 46000, Rate 25. Diese Firmwarekonstanten werden durch die PC-Einstellungen nicht geändert.
- Start erwartet fünf durch Doppelpunkt getrennte Felder. FahrAuftrag wertet X/Y aus, setzt SZ jedoch unabhängig vom vierten Feld auf 0. Die kommentierte Z-Kodierung ist dort nicht implementiert.
- Einzelbefehle >, <, A, V, ZUp, ZDn übernehmen das Vorzeichen aus dem Zahlenfeld; der Befehlsname allein bestimmt die Richtung nicht.
- E liefert Fertigstatus und gezählte XYZ-Schrittpositionen. StepEnd meldet das Ende der Pulsfolge. Das ist kein Beleg, dass die angeforderte Strecke bei ausgelöstem Endschalter vollständig gefahren wurde.
- Spindel, Licht, Pumpe mit Zahlenwert oder ?. Drehzahl über DAC vorhanden; keine tatsächliche Motorlaufrückmeldung erkennbar.
- Not Halt stoppt Timer1; kein vollständiger bestätigter Wiederanlaufzustand und kein USB-Verbindungswächter erkennbar. Die beschriebene Todmannfunktion betrifft Treiberabschaltung im Stillstand.
- Empfang wird über Schleifen-Timeout ausgewertet. LF setzt RXWn zunächst, unmittelbar anschließend wird RXWn aber wieder auf 0 gesetzt. Telegrammtrennung daher vor Maschinenbetrieb prüfen.
- Timer1 pulst alle aktiven Achsen gleichzeitig, bis deren jeweilige Schrittzahl erreicht ist. Eine proportionale Interpolation für unterschiedliche Achsstrecken ist nicht erkennbar. Gerade Bahnen mit beliebiger Steigung können deshalb nicht einfach als ein Start-Auftrag übertragen werden. Eine geeignete PC-Segmentierung oder Firmwareergänzung ist noch zu entwickeln und zu prüfen.
- Schritte/mm und Verfahrbereiche sind nicht aus diesem Text bestimmbar. Sie bleiben im PC-Maschinenstamm vorerst 0 (= unbekannt).

## Einstellungen

Eigener Reiter in CNC26 mit Kommunikation, Achskalibrierung/-richtung/-verfahrbereichen, G-Vorgaben und Spindelparametern. Benutzer benennt den Registry-Schlüssel unter HKEY_CURRENT_USER\Software selbst. Laden und Speichern erfolgen ausdrücklich; Versionskennung im Registry-Wert CNC26.Maschinenstamm.V1. Noch kein automatischer Abruf oder Abgleich mit der Platine. Werkstückdaten bleiben davon getrennt. Weitere Parameter werden mit den jeweiligen Funktionsphasen ergänzt.
