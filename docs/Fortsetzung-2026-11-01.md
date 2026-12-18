# Fortsetzung am Sonntag, 01.11.2026

Vereinbarung mit Dieter vom 31.10.2026:
Zuerst die reine Kommunikation zwischen CNC26 und der vorhandenen BASCOM-Steuerung 7029 zuverlässig herstellen. Hardwareprüfungen benötigen anschließend die Bedienung über VB.NET.

1. UART-Empfang und ID-Abfrage prüfen und eindeutig festlegen.
2. Vorhandene Befehle für X, Y, Z dokumentieren: Schrittzahl, Vorzeichen/Richtung, Geschwindigkeit, Antwort und Fertigmeldung.
3. Danach eine einfache VB.NET-Testbedienung zur Verbindung und gezielten Achsansteuerung erstellen.
4. Erst mit angeschlossener Hardware Richtungen, Endschalter und Rampen prüfen. Weitere Firmwareverbesserungen aus diesen Ergebnissen ableiten.

Schrittgenerator und Rampensteuerung zunächst unverändert lassen. Keine umfassende Firmwareüberarbeitung vor der Kommunikationsprüfung.
Der am 31.10.2026 übergebene BASCOM-Code enthält ID im Selektor, 128000 Baud und eine durch Empfangspause ausgelöste Auswertung. CR/LF-Verhalten muss geprüft werden. SendeIdent() und Case ID haben unterschiedliche Antwortabschlüsse.
FTDI-Produktbezeichnung und Seriennummer sind keine Voraussetzung für die Erkennung; die Maschine soll durch ID und ihre Antwort identifiziert werden.

Diese Sicherung ist eine Dateisicherung des gespeicherten Standes, keine neue Bau- oder Hardwareprüfung. Nicht gespeicherte Editorinhalte sind nicht enthalten.