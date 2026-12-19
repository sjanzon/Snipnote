# Snipnote

[English](README.md) · **Deutsch**

Ein schlankes Screenshot-Tool für Windows. Snipnote sitzt im Infobereich der Taskleiste, nimmt mit `Druck` einen Bereich,
ein Fenster oder den ganzen Bildschirm auf und öffnet das Ergebnis sofort in einem Editor.

![Editor von Snipnote mit markierter Zeile, verpixelter Kartennummer, Nummern, Pfeil und Sprechblase](docs/images/de/editor.png)

**Inhalt:** [Funktionen](#funktionen) · [Installation](#installation) · [Erste Schritte](#erste-schritte) ·
[Tastatur und Maus](#tastatur-und-maus) · [Einstellungen](#einstellungen) · [Datenschutz](#datenschutz) ·
[Bekannte Einschränkungen](#bekannte-einschränkungen) · [Selbst bauen](#selbst-bauen) · [Lizenz](#lizenz)

## Funktionen

### Pixelgenau aufnehmen

Ziehe einen Bereich auf oder klicke ein Fenster an. Eine Lupe zeigt das genaue Pixel unter dem Mauszeiger und die Größe
der Auswahl. Auf Wunsch helfen Linien über den ganzen Bildschirm beim Ausrichten. Du kannst auch den letzten Bereich
wiederholen, den ganzen Bildschirm aufnehmen oder mit einer Wartezeit geöffnete Menüs festhalten.

![Auswahl eines Bereichs mit der Lupe](docs/images/de/capture.png)

### Beschriften und unkenntlich machen

- Pfeile, Linien, Rechtecke, Ellipsen und Freihandzeichnen
- Text, Sprechblasen und automatische Nummerierung, jeweils mit eigener Farbe für Schrift, Hintergrund und Rahmen; der Rahmen ist abgerundet, eckig, gestrichelt oder gepunktet
- Drei Formen für Sprechblasen (eckig, oval, Wolke) und drei Arten von Ankern, die du frei ausrichten kannst
- Textmarker, Verpixeln und Formen, die eine Fläche mit Farbe abdecken oder aus dem Bild entfernen
- Zuschneiden, Skalieren, Drehen um beliebige Winkel, Spiegeln, unbegrenztes Rückgängig und Wiederholen
- Elemente bleiben bearbeitbar: Du kannst sie später auswählen und verschieben, umfärben oder löschen
- Elemente dürfen über den Screenshot hinausragen, das Bild wächst mit
- In die Zwischenablage kopieren oder als PNG oder JPG speichern
- Auf Wunsch ohne Editor direkt kopieren oder jedes Mal auswählen

Neue Flächen neben dem Screenshot sind in PNG-Dateien transparent und in JPG-Dateien weiß.

### Beim Scrollen anhängen

Nimm einen Bereich auf, scrolle nach unten und hänge den nächsten Abschnitt an. Snipnote findet die Überlappung und fügt
beide Aufnahmen zusammen. Das geht beliebig oft hintereinander. Ohne Überlappung steht die neue Aufnahme vollständig darunter.

![Aus zwei Aufnahmen einer gescrollten Seite wird ein zusammenhängendes Bild](docs/images/de/scrolling.png)

### Text aus Bildern kopieren

Die Texterkennung nutzt die in Windows eingebaute Funktion. Ziehe einen Bereich auf oder lies das ganze Bild aus, danach liegt
der Text in der Zwischenablage. Sie arbeitet offline, nichts verlässt deinen Rechner. Verpixelte und entfernte Flächen
bleiben unlesbar.

![Texterkennung in einem ausgewählten Bereich](docs/images/de/ocr.png)

### Nach deinen Wünschen

Helles und dunkles Design, dazu bekannte Farbschemata wie Nord, Dracula, Gruvbox, Catppuccin und Solarized, Deutsch und
Englisch, frei wählbare Tastenkürzel, Lupe, Werkzeug und Farbe beim Öffnen, Dateiformat und mehr.

![Auswahl des Designs in den Einstellungen, hier mit Nord](docs/images/de/themes.png)

## Installation

Benötigt wird Windows 10 (ab Version 2004) oder Windows 11, jeweils 64 Bit.

1. `Snipnote-Setup-<Version>.exe` unter [Releases](../../releases) herunterladen.
2. Starten und wählen, ob nur für dich oder für alle Benutzer installiert wird, danach die Sprache. Nur die Installation
   für alle Benutzer braucht Adminrechte. .NET ist enthalten.

Der Installer ist nicht signiert, deshalb kann Windows eine Warnung anzeigen. Klicke dann auf „Weitere Informationen“ und
„Trotzdem ausführen“.

**Aktualisieren:** Starte den neueren Installer. Er behält deine Einstellungen und die Wahl zwischen „nur für mich“ und
„für alle Benutzer“ bei. Um diese Wahl zu ändern, Snipnote zuerst deinstallieren.

**Deinstallieren:** In den Windows-Einstellungen unter „Apps“. Deine Einstellungen für Snipnote bleiben in `%AppData%\Snipnote`
liegen. Brauchst du sie nicht mehr, lösche den Ordner.

## Erste Schritte

1. Starte Snipnote. Das Symbol erscheint im Infobereich der Taskleiste, eventuell hinter dem kleinen Pfeil.
2. Drücke `Druck` oder klicke auf das Symbol. Ziehe einen Bereich auf oder klicke ein Fenster an, um es ganz aufzunehmen.
3. Der Editor öffnet sich. Links wählst du ein Werkzeug, seine Optionen stehen in der Leiste unten.
4. Mit `Strg+C` kopierst du das Bild, mit `Strg+S` speicherst du es.

Ein Rechtsklick auf das Symbol zeigt alle Aufnahmearten, die Einstellungen und den Start mit Windows.

Reagiert `Druck` nicht, belegt ein anderes Programm die Taste. Snipnote übernimmt sie, sobald sie frei ist.

## Tastatur und Maus

### Aufnehmen

Diese Tastenkürzel gelten überall in Windows und lassen sich in den Einstellungen ändern.

| Kürzel | Aktion |
|---|---|
| `Druck` | Bereich oder Fenster aufnehmen |
| `Umschalt+Druck` | Letzten Bereich erneut aufnehmen |
| `Strg+Druck` | Verzögerte Aufnahme |
| `Strg+Umschalt+Druck` | Ganzen Bildschirm aufnehmen |
| `Strg+Alt+Druck` | Nach dem Scrollen anhängen |
| `Esc` oder Rechtsklick | Auswahl abbrechen |

### Werkzeuge im Editor

Jedes Werkzeug hat eine eigene Taste, sie steht auch im Tooltip. Die Tasten richten sich nach der Sprache der Oberfläche, die
englischen stehen in der [englischen README](README.md#tools-in-the-editor).

| Taste | Werkzeug |
|---|---|
| `A` | Auswahl |
| `P` | Pfeil |
| `L` | Linie |
| `R` | Rechteck |
| `E` | Ellipse |
| `F` | Freihand |
| `T` | Text |
| `S` | Sprechblase |
| `N` | Nummerierung |
| `M` | Textmarker |
| `V` | Verpixeln |
| `Z` | Zuschneiden/Skalieren |
| `D` | Drehen/Spiegeln |
| `O` | Text erkennen und kopieren |

### Bearbeiten

| Kürzel | Aktion |
|---|---|
| `Strg+C` | Bild in die Zwischenablage kopieren |
| `Strg+S` | Als PNG oder JPG speichern |
| `Strg+Z` | Rückgängig |
| `Strg+Y` oder `Strg+Umschalt+Z` | Wiederholen |
| `Entf` | Ausgewähltes Element löschen |
| Pfeiltasten | Ausgewähltes Element um 1 Pixel verschieben |
| `Umschalt`+Pfeiltasten | Ausgewähltes Element um 10 Pixel verschieben |
| `Umschalt` beim Zeichnen oder Ändern der Größe | Quadrate, Kreise und Linien in Schritten von 45° |
| `Enter` oder `F2` | Ausgewählten Text oder ausgewählte Sprechblase bearbeiten |
| Doppelklick mit dem Werkzeug „Auswahl“ | Text oder Sprechblase bearbeiten |
| `Enter` beim Schreiben | Neue Zeile |
| `Strg+Enter` oder `Esc` beim Schreiben | Text übernehmen |
| `Enter` oder Doppelklick beim Zuschneiden | Zuschnitt übernehmen |
| `Esc` | Nacheinander: laufende Aktion abbrechen, Zuschnitt verwerfen, Auswahl aufheben, zum Werkzeug „Auswahl“ wechseln |

### Ansicht

| Kürzel | Aktion |
|---|---|
| `Strg`+Mausrad | Am Mauszeiger vergrößern oder verkleinern |
| Mausrad | Senkrecht scrollen |
| `Umschalt`+Mausrad | Waagerecht scrollen |
| Ziehen mit der mittleren Maustaste | Ansicht verschieben |
| Klick auf die Prozentzahl | Zwischen Originalgröße und eingepasster Ansicht wechseln |

## Einstellungen

| Seite | Was du ändern kannst |
|---|---|
| Allgemein | Design, Sprache, Start mit Windows |
| Aufnahme | Tastenkürzel, Wartezeit (3, 5 oder 10 Sekunden), Mauszeiger mit aufnehmen, nach der Aufnahme: Editor öffnen, zusätzlich kopieren, nur kopieren oder jedes Mal fragen |
| Lupe | Größe, Vergrößerung, Fadenkreuz in der Lupe und über den ganzen Bildschirm |
| Editor | Werkzeugleiste unten oder oben, Werkzeug und Farbe beim Öffnen, Dateiformat, JPG-Qualität, Schließen nach dem Kopieren oder Speichern |

Für Tastenkürzel eignen sich `Druck`, `Pause`, `Rollen` und `F1` bis `F24`, mit oder ohne Zusatztasten. Andere Tasten brauchen
`Strg+Umschalt` oder `Alt+Umschalt`, damit Kürzel nie beim Schreiben stören.

![Einstellungen mit den Tastenkürzeln](docs/images/de/settings.png)

## Datenschutz

Snipnote braucht weder Konto noch Internetverbindung und überträgt keine Daten. Screenshots liegen nur im Arbeitsspeicher, bis du
sie speicherst oder kopierst, einen Verlauf gibt es nicht. Die Einstellungen stehen in `%AppData%\Snipnote\settings.json`.

## Bekannte Einschränkungen

- Nimmst du ein Fenster per Klick auf, landen Fenster, die es überdecken, mit im Bild.
- Anhängen geht nur beim Scrollen nach unten und nicht mehr nach dem Zuschneiden oder Drehen.
- Freihandstriche lassen sich verschieben, aber nicht in der Größe ändern.
- Nach dem Drehen um einen freien Winkel sind vorhandene Elemente Teil des Bildes. Bei Schritten von 90° und beim Spiegeln bleiben sie bearbeitbar.
- Die Texterkennung braucht eine Windows-Sprache mit OCR-Unterstützung. Fehlt sie, zeigt Snipnote, wo du sie ergänzt.

## Selbst bauen

Du brauchst Windows und das [.NET 10 SDK](https://dotnet.microsoft.com/download). Führe die Befehle im Ordner des Repositorys aus.

```powershell
dotnet run --project src\Snipnote
```

Für den Installer brauchst du außerdem [Inno Setup 6](https://jrsoftware.org/isinfo.php). Das Ergebnis liegt danach in `installer\out`.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File installer\bauen.ps1
```

`neustart.ps1` beendet ein laufendes Snipnote, baut es neu und startet es wieder. Das ist beim Entwickeln praktisch.

Die Prüfprogramme laufen in Git Bash mit `bash tests/run.sh` oder einzeln mit `bash tests/run.sh Editor`. Sie öffnen kurz echte
Fenster.

| Ordner | Inhalt |
|---|---|
| `src/Snipnote` | Die Anwendung |
| `tests` | Prüfprogramme sowie `Readmebilder`, das die Bilder dieser README erzeugt |
| `installer` | Skript für Inno Setup und Build-Skript |
| `docs/images` | Bilder für die READMEs |

Snipnote ist in C# mit WPF geschrieben und kommt ohne NuGet-Pakete aus.

## Mitmachen

Fehlerberichte und Vorschläge sind unter [Issues](../../issues) willkommen. Nenne bei Fehlern bitte deine Windows-Version, die
Skalierung deiner Monitore und die Schritte, die zum Problem führen.

## Lizenz

Copyright © 2026 Sven Janzon

Snipnote ist freie Software. Du darfst es unter den Bedingungen der GNU General Public License der Free Software Foundation
weitergeben und verändern, entweder nach Version 3 der Lizenz oder (nach deiner Wahl) jeder späteren Version.
Es gibt keinerlei Gewährleistung. Einzelheiten stehen in der Datei [LICENSE](LICENSE).

Der Installer enthält außerdem die .NET-Laufzeit von Microsoft mit eigenen Lizenzbedingungen. Sie liegen im Ordner `licenses` der
Installation.
