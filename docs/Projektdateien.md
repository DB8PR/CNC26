# CNC26 Koordinaten speichern

Datei > Gerber importieren lädt eine Originaldatei ausdrücklich als neue Vorlage. Bereits ein reiner Import ohne Bearbeitung gilt als noch nicht gespeichertes Werkstück. Es wird beim Import keine neue Gerber-Adresse für den nächsten Programmstart hinterlegt.

Unbenannte Werkstücke fragen während der Bearbeitung nicht nach einem Namen. Der Dialog Koordinaten speichern erscheint bei Strg+S, beim Beenden oder vor einem Dateitausch. Nach einmaliger Namensvergabe werden übernommene Änderungen still in derselben Datei gespeichert. Strg+S speichert dann ebenfalls ohne Dialog; Speichern unter öffnet ausdrücklich einen Namensdialog.

Der Dateiname ist mit der Gerber-Projektbezeichnung und dem aktuellen Datum vorbelegt, beispielsweise FräsT1 100x80+KQD_2026-10-26.cnc26. Fehlt die Projektbezeichnung im Gerber-Inhalt, wird der Dateiname der Quelle verwendet. Name und Speicherort sind frei wählbar. Bei gespeicherten Werkstücken wird der bestehende Name weiterverwendet und ein abschließendes Datum auf das heutige Datum aktualisiert. Beim Überschreiben einer vorhandenen Datei fragt der Standarddialog nach.

Abbrechen verwirft keine Koordinaten. Beim Schließen oder Wechseln bleibt das Werkstück in diesem Fall geöffnet. Nach erfolgreichem Speichern lädt der nächste Programmstart die gewählte CNC26-Datei, nicht die Gerber-Vorlage. Datei > Projekt öffnen ruft vorhandene Werkstücke auch nach Wochen erneut auf.

Die Projektdatei enthält Formatkennung und Version, sämtliche Arbeitskoordinaten einschließlich Fahr-/Fräskennung und Seitenvorgabe, Originaldatei als unveränderte Bytes, Quellpfad mit UTC-Datum und SHA-256-Prüfsumme, Fräserdurchmesser, Vorschautempo, bestätigte Fräsfolge, Haltestege und Speicherzeit. Maschinenkalibrierung und Anzeigeeinstellungen bleiben im Einstellungsstamm. Korrigierte Bahnen werden neu berechnet. Weitere Fertigungsparameter kommen mit ihrer späteren Implementierung hinzu.

Ein Linienentwurf wird mit Escape oder beim Verlassen des Bearbeitungsmodus übernommen. Ein unbestätigter Kreis-/Rechteckentwurf wird verworfen. Grün zeigt ausschließlich den laufenden Entwurf.

Das CNC26-Projekt ist auch ohne erreichbare Quelle lesbar. Geänderte Quelldaten werden per Inhalt und Datum erkannt. Die gespeicherte Bearbeitung wird nicht automatisch ersetzt. Eine neue Quelle kann ausdrücklich als neues Werkstück importiert und unter einem frei gewählten Namen gespeichert werden. Änderungen werden nicht automatisch auf andere Geometrien übertragen.

Speichern schreibt zunächst eine vollständige temporäre Datei und ersetzt anschließend die Projektdatei. Die vorherige vollständige Fassung bleibt als .cnc26.bak erhalten. Schreibsperre und Inhaltsvergleich schützen vor ungefragtem Überschreiben zwischenzeitlich geänderter Dateien. Fehler werden gemeldet; die Änderungen bleiben im Arbeitsspeicher. Bei beschädigtem Projekt kann die Sicherung ausdrücklich geladen und als eigenes Projekt gespeichert werden.

Der neue Speicherdialog ersetzt die frühere automatische Vergabe einer Datei neben der Gerber-Quelle. Alte CNC26-Dateien bleiben lesbar. Für früher gespeicherte Gerber-Startpfade wird ein vorhandenes altes Begleitprojekt weiterhin erkannt; ein ausdrücklicher Gerber-Import lädt immer die gewählte Quelle.
