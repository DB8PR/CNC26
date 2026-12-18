# CNC26 – Grundlage für die Bedienungsanleitung

Stand: 22.11.2026 (XYZ-Automatik ergänzt). Zusammenfassung der mit Dieter Bork besprochenen Bedienung und des umgesetzten Entwicklungsstands. Maßgeblich sind die aktuellen Quellen. Entwicklungsstand.md enthält die ausführlichere Änderungshistorie, Pflichtenheft-V1.0.txt die ursprünglichen Anforderungen. Spätere Vereinbarungen in diesem Dokument ersetzen überholte Angaben im Pflichtenheft und älteren Entwicklungsnotizen.

## Zweck und derzeitiger Umfang

VB.NET-Windows-Forms-Programm zum Importieren, freien Zeichnen, Bearbeiten und Simulieren von Fräskonturen. Maschinensteuerung über USB/UART ist implementiert. Die Automatik enthält jetzt Z-Zustellung und Spindelansteuerung; der Hardwaretest dieser Erweiterung steht noch aus. Die blaue Bildschirmvorschau bewegt keine Maschine. Der rote Start führt die Maschinenfahrt aus. TARGET-Gerber (.Mill) wird unterstützt; PLT ist als spätere Erweiterung vereinbart. Unterstützte lineare Gerber-Befehle und Polygonkonturen haben technische Grenzen; unbekannte/ungeeignete Geometrien werden gemeldet.

## Z einrichten und Automatik fahren (22.11.2026)

1. Unter Einstellungen → Achsen Z-Schritte/mm eintragen und die Richtung
   prüfen: positives Z hebt an, negatives Z fährt zum Werkstück.
2. Eintauchen und Überfahrt unterhalb der G-Steller einstellen.
   Anfangsvorgaben sind -2,0 mm und +10,0 mm; Schrittweite jeweils 0,1 mm.
3. Die Werkzeugspitze manuell an die Werkstückoberfläche fahren. Die Taste
   Z-Null setzen übernimmt diese Stelle als Z 0 und hebt anschließend auf
   die eingestellte Überfahrhöhe an. Beim Nullsetzen wird Spindel AUS geprüft.
4. Roter Start fährt die Maschine: Leerfahrt mit G1, Spindel einschalten,
   Anlaufzeit aus Einstellungen → Spindel abwarten, mit G3 eintauchen,
   Kontur mit G2 fahren und mit G1 wieder abheben. Nach Rückkehr zum roten
   Start auf Überfahrhöhe wird die Spindel ausgeschaltet.
5. Bei Stillstand fährt eine Änderung von Überfahrt die neue Höhe sofort an,
   sofern Z-Null gesetzt ist. Eine Änderung von Eintauchen speichert nur
   die Tiefe für den nächsten Lauf. Das Laden eines Projekts bewegt Z nicht.

Die Taste Z-Null setzen ist ohne Bezug blau. Ein Startversuch ohne Z-Null
lässt sie blau/rot blinken. Nach erfolgreichem Nullsetzen leuchtet sie grün.
Bearbeiten und erneutes Laden derselben Datei erhalten den Nullpunkt;
eine andere Projektdatei erfordert das erneute Nullsetzen.

Die Z-Werte gehören zum Projekt und werden bei benannter Datei sofort
mitgespeichert. Registrywerte sind die Vorlage für neue Projekte; während
der Erprobung werden dort auch Änderungen fortgeschrieben. Nach einem
Projektwechsel oder einer neuen Maschinenverbindung ist Z-Null erneut
manuell festzulegen, ebenso nach einem Neustart der Steuerkarte.
Der erste Hardwaretest erfolgt ohne eingespannten Fräser; die Spindel
wird im Maschinenlauf eingeschaltet. Ein separater Kugelschreibermodus
mit ausgeschalteter Spindel ist noch nicht vorhanden.

## Stopp und Pause während der Automatik (22.11.2026)

- Stopp: Fahrt anhalten und die gemeldete Halteposition übernehmen; Z auf
  Überfahrhöhe anheben, Spindel ausschalten und XY zum roten Startpunkt
  zurückfahren. Ein weiterer Stopp hält auch die Rückfahrt an.
- Pause: Bewegung anhalten, Spindelzustand und Z-Höhe beibehalten. Dieselbe
  Taste erneut drücken: den Restweg des unterbrochenen Abschnitts fahren
  und die Bahn fortsetzen. Während der Pause werden keine neuen Fahrwege
  ausgeführt; die Zeit der Pause verbraucht nicht die Antwortfrist der Fahrt.
- Die ergänzte BASCOM V7.3 muss vor dem Test neu kompiliert und übertragen
  werden. Erst deren EN-Erneuerung hält die Treiber über die bisherige
  Dreisekundenabschaltung hinaus eingeschaltet.
- Fensterwechsel oder Schließen beendet weiterhin direkt, ohne Rückfahrt.

## Vorbereitete Maschinenfunktionen (22.11.2026)

Verfahrbereich ermitteln und Werkzeug Wechsel sind weiterhin deaktiviert.
XY-Nullpunkt ist jetzt mit der unten beschriebenen Nullfahrt verbunden.

## XY-Nullfahrt (22.11.2026)

XY-Nullpunkt fragt zunächst die drei Grenzzustände mit FG? ab. Die Spindel
wird ausgeschaltet, Z bleibt unverändert. X/Y fahren in negativer Richtung,
unter Berücksichtigung der Richtungsumkehr. Die ersten 5 mm je Achse werden
mit 30000 gefahren, danach wird G1 verwendet. Ein früher Grenztreffer wird
sofort behandelt, ohne zuerst die 5 mm zu vervollständigen.

Bei X=1 bzw. Y=1 in der gemeinsamen FG-Meldung muss BASCOM lokal stoppen. VB bestätigt den Halt mit
STOP, übernimmt die gemeldete Position und fährt die betroffenen Achsen
langsam in Gegenrichtung. Nach FG=0 wird erneut angehalten. Eine bereits
freigegebene Achse bleibt stehen, während die andere freifährt. Beide
Nullpunkte gelten erst nach erfolgreicher Freigabe beider Achsen.

Der Suchweg ist auf den eingestellten Arbeitsbereich begrenzt, die langsame
Freifahrt auf 5 mm. Ist bei Beginn bereits ein X/Y-Schalter betätigt, muss
zunächst manuell freigefahren werden; seine Seite ist noch nicht bekannt.
Stopp beendet die Nullfahrt ohne automatische Rückfahrt. Für die genaue
Nullpunktposition muss die Firmware den Öffnungspunkt lokal erfassen;
ein erst über USB angeforderter Stopp kann einen Nachlauf enthalten.

## Wo liegen die Dateien?

Projektordner: E:\OneDrive - JGU\onedrive\aktuelle Projekte -in Arbeit-\CNC26

- VB.NET\CNC26.sln: Projektmappe zum Öffnen in Visual Studio. Ihr Änderungsdatum sagt nichts über den Stand der einzelnen Quellen aus.
- VB.NET\src\CNC26.App: VB.NET-Bedienoberfläche, Editor, Vorschau und Einstellungen; CNC26.App.vbproj ist die Projektdatei.
- VB.NET\src\CNC26.Core: Gerberauswertung, Konturen, Radiuskorrektur, Fräsfolge, Fahrwegoptimierung und Werkstückformat; CNC26.Core.vbproj ist die Projektdatei.
- VB.NET\src\CNC26.App\bin\Debug\net9.0-windows: beim üblichen Visual-Studio-Debugstart erzeugtes Programm.
- VB.NET\src\CNC26.App\bin\Release\net9.0-windows: Release-Ausgabe. Alte net10-Ausgaben können noch vorhanden sein und gehören nicht zum aktuellen Zielsystem.
- Grundeinstellungen.json: neben der tatsächlich gestarteten EXE. Debug und Release haben daher unterschiedliche Ablageorte. Ohne Datei gelten die Programmgrundwerte; Speichern legt die Datei an.
- Werkstücke: frei gewählter Speicherort und Name, Endung .cnc26; Vorversion .cnc26.bak. Kein fester gemeinsamer Werkstückordner vorgegeben.
- %LOCALAPPDATA%\CNC26\LetzteDatei.txt: verweist auf das zuletzt erfolgreich gespeicherte/geöffnete Werkstück.
- docs: Dokumentation, ursprüngliches Pflichtenheft und Firmware-Original.
- VB.NET\.pruefung: interne Prüfprogramme und erzeugte Testdaten, keine reguläre Werkstückablage.
- Sicherungen: datierte Projektsicherungen und Prüfsummen.

Visual Studio: VB.NET\CNC26.sln öffnen; CNC26.App als Startprojekt verwenden. Aktuelles Ziel .NET 9; Umstellung erfolgte wegen fehlender .NET-10-Unterstützung der vorhandenen Visual-Studio-Installation. Vor Neuerstellung die laufende CNC26-Anwendung schließen, wenn Dateien gesperrt sind. Quellen liegen in .vb-Dateien und nicht direkt in der .sln.

Beispieldaten: E:\OneDrive - JGU\onedrive\! IMB Projekte\IMB CNC Maschine\CNC Fräsmaschine\XGerber\FräsT1 100x80+KQD.Mill

## Grundbedienung

LM bedeutet linke Maustaste, RM rechte Maustaste. Hauptmenü: Datei, Maschine, Zeichnung, Bearbeiten, Quelldaten, Einstellungen, Hilfe, Beenden. Beenden wirkt wie das Fenster-X. Fensterposition, Größe und maximierter Zustand sowie der zuletzt verwendete Einstellungsreiter werden gemerkt. Diese Ansichtsmerker liegen weiterhin in der Registry; die sichtbare Registry-Pfadauswahl für Maschinenwerte wurde entfernt.

Datei > Neu (Strg+N) erzeugt eine leere, frei editierbare Zeichnung. Datei > Gerber importieren übernimmt eine Quelldatei ausdrücklich als neue Vorlage. Datei > Projekt öffnen lädt einen gespeicherten Arbeitsstand. Quelldaten zeigt den importierten Inhalt, Zeichnung die grafische Ansicht.

## Speichern und Neustart

Unbenannte Werkstücke lösen beim Bearbeiten keine wiederholten Speicherfragen aus. Erst Strg+S, Beenden oder Werkstückwechsel fordert einen Namen an. Gerber-Projektname beziehungsweise Quellname plus aktuelles Datum ist vorbelegt und frei änderbar. Nach einmaliger Namensvergabe werden übernommene Änderungen still in derselben Datei gesichert. Speichern unter fragt ausdrücklich nach einem anderen Namen. Abbrechen beim notwendigen ersten Speichern hält das Werkstück offen. Schreibfehler werden gemeldet und erhalten die Änderungen im Speicher.

Das Projekt speichert Arbeitskoordinaten, ursprüngliche Quelldaten, Bearbeitungsseiten, Fräsfolge, Haltestege, Werkzeugdurchmesser und Vorschautempo. Originaldateien werden nicht überschrieben. Der Neustart verwendet den gespeicherten CNC26-Arbeitsstand. Eine geänderte Quelle wird erkannt; sie ersetzt die Bearbeitung nicht ungefragt. Werkstücke bleiben auch ohne erreichbare Quelle lesbar.

## Arbeitsbereich und Ansicht

Vorgabe X = 300 mm, Y = 200 mm. Unter Einstellungen > Arbeitsbereich sind Größe, Rasterweite und Rasteranzeige änderbar. F5 öffnet die Eingabe für Raster- und Rastweite (0,1 bis 1000 mm). Beim Verschieben und Kopieren rastet die linke untere Ecke der gesamten Auswahl auf das absolute Raster ein; die Konturen behalten ihre Maße und relativen Abstände. Strg hebt die Rastung während des Ziehens vorübergehend auf. Strg+LM direkt auf einer bereits markierten Kontur verschiebt diese frei; auf freier Fläche verschiebt es die Ansicht. Die Statusleiste zeigt die Rastweite dauerhaft. Rasteranzeige ausblenden lässt die Rastung aktiv. Rasterweite und Rasteranzeige werden bei Änderung automatisch in Grundeinstellungen.json gespeichert, auch bei F5. Ein Schreibfehler wird gemeldet. Millimetermaßstäbe skalieren mit der Ansicht. Neue/verschobene Geometrien müssen im Bereich liegen; für die korrigierte Vorschau wird zusätzlich die Fräserbreite geprüft. Übermaß kann zur Korrektur sichtbar bleiben, während die Vorschau gesperrt ist.

Mausrad zoomt um die Mausposition. Einstellungen > Darstellung > Zoom-Schrittweite: -12 bis +12; +3 bisherige Richtung, -3 umgekehrt, größerer Betrag stärkere Änderung, 0 deaktiviert Mausradzoom. Mittlere Taste halten verschiebt die Ansicht. Alternativ Strg gedrückt halten und mit LM die Ansicht ziehen; die Hand erscheint sofort. Loslassen der LM beendet die Verschiebung. Die Zwei-Sekunden-LM-Funktion entfällt. Strg+LM funktioniert auch beim Bearbeiten und in der Fräsfolge, sofern gerade kein anderer Ziehvorgang läuft. Gesamtansicht zeigt den vollständigen Arbeitsbereich. Raster schaltet das Raster um. Status zeigt absolute Mauswerte X/Y sowie B/H und Weglänge L für Entwurf, Auswahl oder Werkstück.

## Zeichnen und Auswählen

Bearbeiten blendet Linie, Kreis, Rechteck, Kopieren und Haltesteg in der unteren Bedienleiste ein. Start, Pause, Stopp und ein Klick auf Zeichnung beenden Bearbeiten automatisch. Bestätigte Linienpunkte werden dabei übernommen; unfertige Kreis-/Rechteckentwürfe verworfen.

Linie: LM setzt Anfang und weitere Punkte; RM wechselt 90 Grad, frei und 45 Grad. Escape übernimmt bestätigte Strecken und beendet den Entwurf. Kreis: erster LM-Klick Mitte, Maus bestimmt Radius, zweiter LM-Klick bestätigt. Rechteck: zwei gegenüberliegende Ecken per LM. Laufende Entwürfe sind grün; übernommene Sollkonturen erhalten die normale Konturfarbe.

Ohne aktives Zeichenwerkzeug: Kontur anklicken markiert sie; danach mit gedrückter LM ziehen verschiebt sie. LM auf freier Fläche halten und ziehen spannt einen Auswahlrahmen auf. Vollständig eingeschlossene Konturen werden gemeinsam markiert. Eine markierte Kontur mit LM ziehen verschiebt die gesamte Auswahl. Kopieren oder Strg+C, danach LM ziehen, platziert eine Kopie und erhält die Originale. Escape bricht den laufenden Vorgang ab. Kopien übernehmen Haltestege, Gruppen und die wirksame Bearbeitungsseite.

## Bearbeitungsseite und Fräser

Einstellungen > Werkzeug: Fräserdurchmesser, Vorgabe 2 mm. Neue Kreise/Rechtecke werden innen gefräst; offene neue Linien mittig. RM auf Kontur im Auswahlmodus bietet Innen fräsen, Außen fräsen oder Mittig fräsen; offene Wege unterstützen derzeit nur Mittig. Automatische geschlossene Konturen werden nach Verschachtelung erkannt. Unsichere, berührende oder nicht unterstützte konkave Geometrien können die korrigierte Vorschau sperren.

Fräserkonturen schaltet die Werkzeugspur aus/ein; Originalkontur und Werkzeugkreis bleiben sichtbar. Der Werkzeugkreis kann wie Start angeklickt werden. Farben, Kontrast, Linienstärke und Einfassung liegen unter Einstellungen > Darstellung. Namen: Fahrweg, Fräsweg ohne Maschine, Fräsweg mit Maschine (vorbereitet), Fräser; zusätzlich Sollkontur und Hintergrund. Grunddarstellung: Soll blau, Fahrweg hellblau, Frässpur gelb, Hintergrund grau, Rahmen olivgrün.

## Fräsfolge und kürzere Fahrwege

Fräsfolge zeigt Konturen mit Nummern. Nummer mit LM halten, auf eine andere Nummer ziehen und loslassen: Beide Fräsplätze werden getauscht. Quelle erscheint magenta, Ziel orange; die Konturen bewegen sich nicht. Wiederholtes Tauschen ist möglich. Loslassen auf freier Fläche ändert nichts. Jeder gültige Tausch wird sofort wirksam und bei benannten Werkstücken still gespeichert; die Statusleiste zeigt das Ergebnis. Übernehmen entfällt. Fertig oder Escape beendet nur den Modus. Automatisch: innen zuerst wird ebenfalls sofort gesichert. Innenliegende Konturen müssen vor ihrer umschließenden Kontur bleiben; Bei einem Konturtausch werden nötige Innen-vor-Außen-Abhängigkeiten automatisch nachgeordnet; ein Hinweis erscheint zusätzlich zur Speichermeldung. So lässt sich ein anderes Innenteil vorziehen, ohne seinen bisherigen Tauschpartner vor dessen Innenbearbeitung zu fräsen. Noch unbenannte Werkstücke müssen einmal mit Strg+S oder beim Beenden gespeichert werden. Die Folge wird im Werkstück gespeichert. Beim Verschieben bleibt die manuelle Fräsfolge erhalten. Neu ergänzte Konturen werden aufgenommen; nötige Innen-vor-Außen-Abhängigkeiten werden dabei berücksichtigt.

Die An- und Weiterfahrten werden bei fester Konturfolge gemeinsam optimiert. Geschlossene Konturen können an einem anderen vorhandenen Bahnpunkt beginnen; die Umlaufrichtung bleibt erhalten. Offene Wege können vom günstigeren Ende angefahren werden. Nach der letzten Kontur führt eine Leerfahrt zum Startpunkt zurück (derzeit X0/Y0). Auch diese Rückfahrt geht in die Optimierung ein. Keine automatische freie Umordnung der festgelegten Konturfolge.

## Haltestege

Einstellungen > Werkzeug > Fräsunterbrechung: halber Fräserdurchmesser, ganzer Fräserdurchmesser oder frei wählbare mm-Breite. Die wirksame Vorgabe wird angezeigt. Bearbeiten > Haltesteg: LM auf eine Konturstelle setzt einen Steg. Grüne, weiß gefüllte Markierung zeigt die Stelle. RM direkt auf die Markierung öffnet das Menü; Haltesteg entfernen mit LM anklicken. Der Eintrag wird beim Darüberfahren blau; ein zweiter RM-Klick ist nicht nötig. Genau diese Entfernung wurde von Dieter zuletzt noch als nicht ganz einwandfrei gemeldet und sollte praktisch nachgeprüft werden.

Mehrere Stege sind möglich. Neue Stege übernehmen die aktuelle Breite; vorhandene behalten ihre gespeicherte Breite. Die geplante Überfahrt ist um den Fräserdurchmesser länger als die gewünschte Materialbreite. An Kurven/Ecken ist die Restform geometrieabhängig. Haltestege sind Zusatzdaten; Originalkontur bleibt vollständig. Vorschau berücksichtigt sie als Überfahrten mit eigenem Kennzeichen für die spätere Z-Anhebung. Noch keine tatsächlichen Z-Befehle. Stege werden gespeichert und bleiben bei Konturverschiebung relativ auf der Kontur.

## Vorschau und Einstellungen

Start beginnt/fortsetzt, Pause hält an, Stopp setzt zum Anfang zurück. Simulation ohne Maschinenansteuerung. Vorschautempo ist einstellbar, Vorgabe 25 mm/s. Wahrgenommene Ruckler wurden von Dieter auf die Fernbedienung über RustDesk zwischen Institut und Seesbach zurückgeführt. Firmware-Rampen und tatsächliche Rückmeldungen sind später praktisch abzugleichen; derzeit meldet BASCOM das Ende eines Fahrwegs, keine kontinuierlichen Zwischenpositionen.

Einstellungsreiter: Kommunikation, Achsen, Arbeitsbereich, Geschwindigkeit, Spindel, Werkzeug, Darstellung, Vorschau. Speichern/Laden gilt für alle Reiter zusammen. Grundeinstellungen.json wird neben der gestarteten EXE gespeichert, Vorfassung .bak. Ohne Datei gelten integrierte Vorgaben. Vorhandene Registry-Maschinenwerte werden einmalig übernommen. Bei Weitergabe des Programms die passende Grundeinstellungen.json mitnehmen, wenn individuelle Werte erhalten bleiben sollen.

## Offene Punkte und nächste Sitzung

1. Dieter die Projektordner und Ablageorte von Quellcode, EXE, Grundeinstellungen und Werkstücken am Rechner zeigen.
2. Haltesteg-Entfernung mit RM/LM praktisch nachprüfen und gegebenenfalls Bedienung verbessern.
3. Vollständiges Löschen mit Entf und Rückgängig mit Strg+Z sind implementiert; bis zu 50 Änderungen im aktuellen Werkstück werden im Sitzungsspeicher gehalten.
4. Haltestege werden beim Kopieren mitgenommen. Verschieben/individuelles Ändern vorhandener Stege ist noch offen.
5. Z-Sicherheitshöhe, Frästiefe, Rampen, serielle Protokollabstimmung, Rückmeldungen, manuelle Maschinenbedienung, Not-Halt und Wiederanlauf bleiben spätere Arbeit.
6. PLT-Import und weitergehende Geometrieunterstützung sind spätere Erweiterungen.
7. Die endgültige Bedienungsanleitung nach praktischer Erprobung mit Bildschirmbildern, Beispielen und überprüftem Maschinenablauf erstellen.

## Sicherungsgrenzen

Eine Projektsicherung enthält gespeicherte Dateien, nicht ungesicherte Daten im Arbeitsspeicher einer laufenden CNC26-Instanz. Externe Werkstücke sind nur enthalten, wenn sie ausdrücklich in der Sicherungsliste stehen. ZIP im selben OneDrive-Projekt ist ein datierter Wiederherstellungsstand, aber kein räumlich getrenntes Backup. Sicherungsprotokoll und Prüfsumme liegen bei der ZIP.
## Werkstückgruppen (30.10.2026)

Bei der Konturerkennung bildet jede äußerste geschlossene Umrandung mit den darin enthaltenen Konturen eine automatische Werkstückgruppe. In Bearbeiten und Fräsfolge sind die Gruppen durch gestrichelte Rahmen und Schilder Gr. 1, Gr. 2 usw. sichtbar. Ohne umschließende Außenkontur entstehen keine automatischen Gruppen; solche Konturen können manuell gruppiert werden.

Bearbeiten: Eine Kontur oder das Gruppenschild anklicken markiert die gesamte Gruppe. Die Auswahl lässt sich gemeinsam verschieben und kopieren. Gruppieren fasst die per Auswahlrahmen markierten Konturen zusammen. Gruppe auflösen trennt markierte Gruppen wieder in einzelne Konturen; Geometrie und Haltestege bleiben erhalten. Die automatische Wiedervereinigung dieser Konturen wird dauerhaft im CNC26-Werkstück unterbunden. Nach Auflösen neu anklicken, um eine einzelne Kontur zu wählen. Auch erneut manuell Gruppieren ist möglich.

Fräsfolge: Ganze Werkstücke tauschen, indem Gr. 1 mit LM auf Gr. 2 gezogen wird. Innerhalb der Gruppen bleibt die bestehende Reihenfolge erhalten. Auch der Zug einer Konturennummer auf eine Nummer der anderen Gruppe tauscht die ganzen Werkstückgruppen; eine bereits vermischte Folge wird dabei in zusammenhängende Werkstückblöcke gebracht. Innerhalb derselben Gruppe tauschen die Nummern einzelne Konturen. Jeder gültige Tausch wird sofort gespeichert. Innen-vor-Außen bleibt verbindlich. Automatisch: innen zuerst plant nun werkstückweise, eine Platte nach der anderen, innerhalb jeder Platte die Außenumrandung zuletzt. Bestehende manuell gespeicherte Folgen werden nicht ungefragt überschrieben; bei älteren Werkstücken den Automatikknopf einmal ausdrücklich drücken, wenn die neue werkstückweise Planung gewünscht ist.

Manuelle Gruppenzugehörigkeit und bewusstes Auflösen sind Zusatzdaten des Werkstücks. Automatische Gruppen werden aus der jeweiligen Geometrie neu erkannt; manuelle Angaben haben Vorrang. Manuelle Gruppen mit widersprüchlichen Abhängigkeiten werden nicht angelegt. Verschieben erhält die manuelle Fräsfolge und vorhandene Haltestege.
## Kostenlose Fragen-und-Antworten-Hilfe
Hilfe > Fragen und Antworten oder F1 öffnet eine lokale durchsuchbare Sammlung aus den mit Dieter besprochenen Bedienfällen (Startbestand: 30 Themen). Frage eingeben, Enter/Suchen, links Thema wählen und rechts Antwort lesen. Alle Themen zeigt den Gesamtbestand. Kein Internet, keine API-Nutzung, keine laufenden Dienstkosten. Es werden gespeicherte Antworten gefunden, keine KI-Antworten erzeugt. Neue Erkenntnisse werden redaktionell ergänzt. Die Suche liest nicht selbstständig das aktuelle Werkstück. Pflegeschritte stehen in Hilfesammlung-pflegen.md.

## Konturen löschen und Rückgängig
Unter Bearbeiten ein Zeichenwerkzeug zunächst mit Escape beenden. Konturen oder Gruppen markieren, dann Entf oder Löschen drücken. Die ganze Auswahl wird entfernt; Haltestege gelöschter Konturen entfallen, verbleibende Gruppenzuordnungen und Fräsnummern werden angepasst. Auch die letzte Kontur kann entfernt und das leere Werkstück gespeichert werden. Strg+Z oder Rückgängig stellt den vorherigen Arbeitsstand einschließlich Haltestegen, Gruppen und Reihenfolge wieder her. Benannte Werkstücke werden nach Löschen und Rückgängig still gespeichert. Die bis zu 50 Rückgängig-Schritte gelten nur für das aktuelle Werkstück und die laufende Sitzung; Neu und Dateiwechsel setzen die Liste zurück. Originaldaten des Gerber-Imports bleiben unverändert.

## Strg+C / Strg+V mit vollständigen Konturdaten
Unter Bearbeiten Konturen oder eine Gruppe markieren. Strg+C (oder Kopieren) legt eine unabhängige Kopie einschließlich Haltestegen, Gruppenzuordnung, Einzelstatus und wirksamer Bearbeitungsseite ab. Strg+V (oder Einfügen) startet eine mitlaufende Konturvorschau. Der Mauspunkt bestimmt die linke untere Ecke der Kopie; Rasterrastung gilt, Strg erlaubt freie Positionierung. LM bestätigt, Escape verwirft nur den Platzierungsentwurf. Mehrfaches Einfügen bleibt möglich, auch nach Löschen der Originalauswahl. Der bisherige Kopieren-und-Ziehen-Ablauf bleibt mit denselben Zusatzdaten erhalten. Eingefügte Konturen werden markiert und als neuer Arbeitsschritt gespeichert; Strg+Z entfernt sie wieder vollständig. Ungültige/überlappende oder übergroße Positionen werden nicht übernommen. Die Windows-Ablage verwendet ein eigenes CNC26-Datenformat und enthält keine ursprünglichen Gerberdateien oder Quellpfade.

## Zeichnungsfläche ohne rechte Eigenschaftenleiste
Die frühere rechte Leiste mit Konturauswahl, Eigenschaften und Beschreibung ist entfernt. Die Zeichnung, Quelldaten und Einstellungen nutzen die volle verfügbare Breite. Die Bearbeitungsseite wird unter Bearbeiten direkt per RM auf einer Kontur gewählt. Diagnose, Status und Bedienleiste bleiben unter der Zeichnung.
