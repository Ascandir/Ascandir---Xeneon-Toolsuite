# Ascandir – WoW Forever – Xeneon Edge

Ein Widget **„WoW Forever“** für die **Corsair Xeneon Edge**, das live zeigt, was in WoW Forever passiert. In den Widget-Einstellungen von iCUE wählst du unter **Anzeige**, was es zeigt. Für mehrere Ansichten gleichzeitig platzierst du das Widget einfach mehrmals:

| Anzeige | Inhalt |
|---|---|
| **Charakter** | Charakterfenster wie im Spiel: Charakterbild aus dem Spiel (8 Blickwinkel, per Wischen drehbar), Ausrüstung mit Gegenstandsstufe, Reiter für **Werte, Ruf, Fertigkeiten, Währungen** |
| **Taschen** | alle Taschen live in einem Raster, Bank vom letzten Besuch |
| **Karte** | **OpenMap-Karte** (OpenMaps echte nahtlose Karte, kachelweise übertragen), **nahtlos aus WoW-Karten** oder einzelne Zone – frei verschieb- und zoombar, mit Live-Position, Blickrichtung, Laufspur und Quest-Markierungen |
| **Damage-Meter** | Schaden und Heilung der Gruppe live, pro Kampf und gesamt |
| **Quests** | Questlog live mit Fortschritt, abgeschlossen und verfolgt |

## Installation

WoW Forever ist ein Modul der **[Ascandir Xeneon Toolsuite](../../README.md)**.

1. Die Toolsuite installieren: [AscandirXeneonToolsuite-Setup.exe](https://github.com/Ascandir/Ascandir---Xeneon-Toolsuite/releases/latest/download/AscandirXeneonToolsuite-Setup.exe).
2. In der Toolsuite unter **Module & Updates** bei **WoW Forever** auf **Installieren** klicken. iCUE öffnet den Import für das Widget „WoW Forever“.
3. Links auf **WoW Forever** klicken und **Ingame-Addon → Installieren** wählen. Dein `_forever_`-Ordner wird automatisch gesucht, sonst wählst du ihn mit **Ordner wählen …**.
4. WoW starten (bzw. `/reload`), in iCUE „WoW Forever“ auf die Xeneon Edge ziehen und in den Widget-Einstellungen die **Anzeige** wählen.

Die Begleit-App läuft in der Toolsuite, ein eigenes Tray-Symbol gibt es nicht mehr. Updates von Widget, Begleit-App und Addon kommen über die Toolsuite.
Hattest du vorher die Einzel-App „Ascandir Xeneon Edge“ installiert, klick auf der Modulseite auf **Alte Begleit-App übernehmen**. Karten, Einstellungen, Addon und Widget bleiben erhalten.

## Wie es funktioniert

WoW lässt Addons nichts nach außen schicken und keine Dateien schreiben (außer beim `/reload`/Ausloggen). Deshalb:

- Das **Addon** zeigt oben links im Spiel einen **winzigen Farbstreifen** (256 × 8 Pixel). Darin stecken Position, Gold, Stufe und reihum alle Taschenplätze, Ausrüstung, Werte, Ruf, Fertigkeiten und Quests. Geändertes kommt sofort, der Rest alle paar Sekunden.
- Die **Begleit-App** liest nur diesen Streifen, etwa 8-mal pro Sekunde, und gibt die Daten an die Widgets. Läuft WoW nicht, ruht sie fast vollständig. Sie ist 50 KB groß und nutzt das in Windows eingebaute .NET.
- Das **Damage-Meter** liest das WoW-Kampflog. Das Addon schaltet es automatisch ein.
- **Kartenbilder:** Betrittst du eine Zone zum ersten Mal, zeichnet das Addon die Zonenkarte etwa 1 Sekunde in die Bildschirmmitte und die App fotografiert sie. Die Kontinentkarte kommt beim ersten Mal mit. Danach liegt alles im Zwischenspeicher. OpenMap & Co. bleiben dabei unberührt.
- **Charakterbild:** Beim Login und nach jedem Ausrüstungswechsel zeigt das Addon deinen Charakter etwa 2 Sekunden aus 8 Blickwinkeln in der Bildschirmmitte (WoWs eigenes Modell mit Gesicht, Frisur, Transmog). Die App macht daraus Bilder mit durchsichtigem Hintergrund. Nie im Kampf.
- **Icons und Gegenstandsnamen** kommen von Wowhead und werden zwischengespeichert. Dafür braucht die App Internet.

## Befehle im Spiel

| Befehl | Wirkung |
|---|---|
| `/xew karte` | Karte der aktuellen Zone (neu) übertragen |
| `/xew kontinent` | alle Zonen des Kontinents übertragen (für die nahtlose Karte, ca. 30 Sekunden) |
| `/xew openmap` | OpenMaps Karte des Kontinents übertragen (Karten-Stil „OpenMap-Karte“, braucht das Addon OpenMap) |
| `/xew bild` | Charakterbild neu aufnehmen |
| `/xew stopp` | laufende Bildübertragung abbrechen |
| `/xew autokarte` | neue Zonen automatisch übertragen (an/aus, Standard: an) |
| `/xew pixel` | Live-Streifen an/aus |
| `/xew log` | Kampflog fürs Damage-Meter an/aus |
| `/xew sync` | Namen, Gilde, Bank, Questtexte sofort speichern (lädt die UI neu) |
| `/xew status` | Status |

## Gut zu wissen

- **Live-Streifen:** Nichts darf die linke obere Ecke von WoW verdecken. **HDR funktioniert** (Windows-HDR und HDR im Spiel): Der Streifen trägt einen Graukeil mit, die App misst ihn in jedem Bild und liest die Daten relativ dazu. Kartenbilder werden dabei auf ihre normalen Farben zurückgerechnet.
- **OpenMap-Karte:** `/xew openmap` öffnet die Weltkarte mit goldenem Rahmen um den Aufnahmebereich und einem Fenster „Aufnahme starten“. Erst nach dem Klick (und 3 Sekunden Countdown) schiebt OpenMaps Ansicht Stück für Stück über den Kontinent (über OpenMaps offizielle Schnittstelle `OpenMapAPI`) und fotografiert jede Kachel. Danach kommt die Weltkarte wieder an ihren Platz. Symbole, die OpenMap gerade zeigt (Städte, Questie-Symbole), sind mit im Bild; dein Pfeil wird dafür kurz ausgeblendet.
- **Ansicht-Buttons:** Unten im Widget wechselst du per Touch zwischen Charakter, Taschen, Karte, Damage-Meter und Quests (abschaltbar in den Widget-Einstellungen).
- **Nahtlose Karte:** Zonen, die noch nie übertragen wurden, zeigen nur die gröbere Kontinentkarte. `/xew kontinent` holt alle auf einmal. An den Zonengrenzen überlappen sich die Zonenbilder leicht.
- **Namen neuer Gegenstände und Quests** holt die App von Wowhead. Die Questzieltexte kommen beim nächsten Login oder mit `/xew sync`.
- **Andere Addons** (OpenMap, Questie, Baganator, FlareUI): Das Addon liest nur Daten und verändert keine fremden Fenster.
- **Blizzards Regeln:** Es wird nichts automatisiert und kein Spielspeicher gelesen. Das Auslesen eines Bildschirmbereichs durch ein Fremdprogramm ist trotzdem eine Grauzone. Nutzung auf eigenes Risiko.

## Probleme?

| Anzeige im Widget | Lösung |
|---|---|
| „Begleit-App nicht gestartet“ | Toolsuite starten und prüfen, ob das Modul WoW Forever eingeschaltet ist |
| „WoW läuft nicht“ | WoW starten |
| „Kein Live-Signal“ | linke obere Ecke frei? `/xew` → Live-Streifen an, ggf. Streifengröße „Groß“. Sonst in der Toolsuite → WoW Forever → Diagnose erstellen |
| Karte fehlt | `/xew karte` bzw. `/xew kontinent` |
| Charakterbild fehlt | `/xew bild` (nicht im Kampf) |

Auf der Modulseite in der Toolsuite zeigt **Protokoll öffnen**, was die Begleit-App gerade macht. **Diagnose erstellen** sammelt alles für eine Fehlersuche.

## Für Entwickler

```
addon/Ascandir_XeneonEdge/   Ingame-Addon (Lua): Records.lua (Live-Datensätze), Pixel.lua (Streifen), Capture.lua (Karten, Charakterbild)
companion/src/               Begleit-App (C#, .NET Framework 4.x): Core (Streifen, Dateien, Kampflog), Web (localhost:47800)
                             Program.cs ist die frühere Einzel-App; in der Toolsuite ersetzt sie src/WowModule.cs
src/WowModule.cs             Anbindung an die Toolsuite (Einstellungsseite, Addon-Installation, Übernahme der Einzel-App)
widgets/                     Ansichten (charakter, taschen, karte, damage, quests) + shared/
tools/build.py               baut das Widget nach dist/WoW Forever.icuewidget (benötigt icuewidget-cli)
tests/test_e2e.py            Ende-zu-Ende-Test: Addon (lupa) -> App (Mono) -> Widgets (Playwright)
module.json                  Modulbeschreibung; die Version ist die Addon-Version aus der .toc
```

Neue Version: Version in `addon/Ascandir_XeneonEdge/Ascandir_XeneonEdge.toc` erhöhen, bei Widget-Änderungen `python3 modules/wow-forever/tools/build.py` ausführen, dann pushen – der Release-Ablauf veröffentlicht die neue Version.

Spielgrafiken gehören Blizzard Entertainment; Icons und Gegenstandsdaten kommen von Wowhead.
