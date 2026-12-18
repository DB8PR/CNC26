# CNC26 Code-Regeln

Vom Benutzer am 26.10.2026 ausdrücklich vorgegeben. Quelle: `E:\OneDrive - JGU\onedrive\VB-Net Projekte\!!Auftrag831 ZellRad\Dokumentation\ZellRad_Code_Regeln.docx`.

- Deutsch kommunizieren, Dieter mit du ansprechen.
- Vor Änderungen vorhandenen Stil lesen; kompakt ergänzen; anschließend bauen.
- Keine unnötigen Leerzeilen in Code und Remarks; nur logische Gruppen trennen.
- Kommentare vollständig, knapp und auf Aufgabe, Zweck oder Besonderheit konzentrieren.
- Sichtbare Texte und Kommentare in normalem Deutsch mit echten Umlauten.
- Eigene Code-Bezeichner ohne Umlaute, kurz und deutsch lesbar. Eindeutige Abkürzungen sind erwünscht. Menu statt Menue, Ger statt Geraete, Lang statt Laenge sind erlaubt.
- Keine Bandwurmnamen. Klassen und Forms klar benennen und nicht unnötig kürzen.
- Methoden beispielsweise EinstLaden, GerAnzeigeAkt, VerbAnzeige. Variablen beispielsweise StdMenu, StdStatus, TxtPort, BtnOrdner. Menüeinträge beispielsweise MenuEinst, GerSuchen, VerbTrennen.
- Wichtige Befehlszeilen bei Bedarf mit kurzen Inline-Remarks ungefähr ab Spalte 100 erläutern.
- Windows-Zeilenenden CRLF verwenden.
- Vorgegebene .NET-API-Bezeichner und generierte Designer-/Projektbezeichner bleiben erhalten.
- Firmware-Original unter docs/Firmware nicht stilistisch umschreiben.


## BASCOM-Vorgaben und aktueller Stand (08.11.2026)

- Vor BASCOM-Änderungen das Original E:\OneDrive - JGU\onedrive\AVRKit\A16 Software BASCOM\! Liesmich\BASCOM_Programmiervorgaben_08-11-2026.docx lesen; Abschnitt 12 legt den Gesamtaufbau fest. Declare-Blöcke vor dem Hauptprogramm enthalten direkt darunter die zugehörigen Const und globalen Dim. ISR/Gosub und Implementierungen stehen nach dem Hauptprogramm.
- Zum Wiedereinstieg den obersten Abschnitt in docs/Entwicklungsstand.md lesen. Für Firmwarearbeiten den gespeicherten BASCOM-Dateistand mit Dieter abgleichen.
