# YouTube Music (Modul der Xeneon Toolsuite)

YouTube Music direkt auf der Xeneon Edge: abspielen, pausieren, weiter, zurück, und auf dem Widget durch Startseite, Entdecken, deine Bibliothek, die Suche und die Warteschlange blättern, ohne die Seite im Browser zu öffnen.

## So funktioniert es

- Das Modul startet einen **eigenen, unsichtbaren Player**: ein Edge-Fenster (WebView2) mit music.youtube.com. Dort läuft die Musik.
- Das **Widget „YouTube Music (Ascandir)“** in iCUE steuert diesen Player über `localhost:47801`.
- Schließt du das Player-Fenster, läuft die Musik weiter. Öffnen kannst du es über die Toolsuite (Seite *YouTube Music* oder Rechtsklick aufs Tray-Symbol).

## Einrichten

1. In der Toolsuite unter **Module & Updates** bei *YouTube Music* auf **Installieren** klicken. iCUE öffnet danach den Widget-Import.
2. Auf der Seite **YouTube Music** auf **Anmelden …** klicken. Im Player-Fenster mit deinem Google-Konto anmelden, damit dein **Premium** gilt. Beim ersten Mal fragt YouTube eventuell nach Cookies.
3. In iCUE das Widget auf die Edge ziehen, Größe **S** oder **M**.

Klappt die Google-Anmeldung nicht („Dieser Browser oder diese App ist möglicherweise nicht sicher“), unter *Falls die Google-Anmeldung nicht klappt* auf **Als Firefox ausgeben** stellen und erneut anmelden.

## Qualität

Unter **Wiedergabe → Audioqualität**:

| Einstellung | Was passiert |
|---|---|
| **Immer höchste** (Standard) | Fordert bei jedem Titel die beste Qualität an. Mit Premium bis 256 kbit/s (AAC, itag 141), sonst bis 160 kbit/s (Opus, itag 251). Musikvideos in höchster Auflösung. |
| Normal | Die Standardqualität von YouTube Music |
| Niedrig | spart Daten |

Welcher Stream gerade läuft, steht auf der Modulseite und im Widget unter „Läuft“ (Größe M).

## Widget

- **Oben** die Bereiche: *Läuft*, *Start*, *Entdecken*, *Bibliothek* (Playlists, Songs, Alben, Künstler, Verlauf), *Suche*, *Warteschlange*.
- **Unten** der Mini-Player mit Zurück, Abspielen/Pause, Weiter. Tippen auf Titel oder Cover öffnet *Läuft* mit Spulen, Lautstärke, Wiederholen, Zufallsmix und Daumen hoch/runter.
- **Wischen** scrollt (auch die Reihen seitwärts), **Tippen** spielt ab oder öffnet Playlist, Album oder Künstler. Auf Karten startet der kleine Play-Knopf direkt.
- **Suche** mit eigener Bildschirmtastatur (oder echter Tastatur), Vorschlägen und Filtern (Titel, Alben, Künstler …).
- Einstellungen in iCUE: Akzentfarbe, Hintergrund-Deckkraft, Cover als Hintergrund, Textgröße.

## Daten

Alles liegt im Datenordner der Toolsuite unter `data\youtube-music\`: `einstellungen.json`, das Browser-Profil des Players (`webview2\`, enthält die Anmeldung) und zwischengespeicherte Cover (`cache\bilder\`). **Abmelden** auf der Modulseite löscht Cookies und Verlauf des Players.

## Technik

- `src/` – Modul (C#): Player-Fenster (`Player.cs`, WebView2), Webserver fürs Widget (`Server.cs`), Einstellungsseite
- `files/bridge.js` – läuft im Player auf music.youtube.com: liest den Wiedergabe-Status, steuert den Player und holt Seiten über dieselbe interne Schnittstelle wie die Webseite selbst
- `widget/` – iCUE-Widget, wird beim Bauen zu `YouTube Music.icuewidget` gepackt
- Die WebView2-Bibliothek (Microsoft.Web.WebView2, feste Version samt Prüfsumme in `module.json`) lädt `tools/build.py` beim Bauen von NuGet.
