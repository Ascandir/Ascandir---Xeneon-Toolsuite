# Ascandir – Xeneon Toolsuite

Eine App für alle Ascandir-Tools rund um die **Corsair Xeneon Edge**. Die Toolsuite zeigt alle Xeneon-Tools an, installiert und aktualisiert sie als **Module** und bündelt ihre Einstellungen in einem Fenster. Im Infobereich der Taskleiste gibt es dafür nur noch **ein** Symbol.

## Module

| Modul | Was es macht |
|---|---|
| **[WoW Forever](modules/wow-forever/README.md)** | Widget „WoW Forever“ für iCUE (Charakter, Taschen, Karte, Damage-Meter, Quests) mit Begleit-App und Ingame-Addon. Die Begleit-App läuft in der Toolsuite, das Addon wird automatisch aktuell gehalten. |
| **[Edge Switcher](modules/edge-switcher/README.md)** | Schaltet die Edge automatisch auf eine iCUE-Seite oder in den Desktop-Modus, je nachdem, welches Programm läuft. Läuft keins, springt sie auf eine Standard-Seite. |
| **Ascandir Kalender** | iCUE-Widget mit den nächsten Terminen aus deinem öffentlichen Google-Kalender, mit Countdown. Eingestellt wird es in iCUE (Kalender-URL, Zeitraum, Farben). |
| **[Discord Sidekick](modules/discord/README.md)** | Discord auf der Edge: Server und Kanäle, wer in welchem Sprachkanal ist, Calls beitreten/verlassen, Chats mitlesen, Benachrichtigungen, Lautstärke pro Person, Stumm/Taub. Braucht die Discord-Desktop-App und eine eigene Discord-Anwendung, die Einrichtung im Modul führt Schritt für Schritt. |
| **[YouTube Music](modules/youtube-music/README.md)** | Player im Hintergrund mit Google-Anmeldung (dein Premium gilt) und einstellbarer Qualität, dazu ein Widget für S und M: Abspielen/Pause/Weiter/Zurück und Durchblättern von Startseite, Bibliothek, Suche und Warteschlange direkt auf der Edge. |
| **[FoundryVTT Companion](modules/foundry-companion/README.md)** | Dein D&D-Charakter aus Foundry VTT auf der Edge: Trefferpunkte, Werte, Zauber mit Zauberplätzen, Merkmale und Inventar. Antippen zeigt die Beschreibung, würfeln, wirken und benutzen direkt vom Widget. Braucht das Foundry-Modul [Ascandir - FoundryVTT Companion](https://github.com/Ascandir/Ascandir---FoundryVTT-Companion). |
| **[Strata Monitor](modules/strata-monitor/README.md)** | KI-Posten auf der Edge im Look der Schreibübersicht: Tokens pro Sekunde live, geschrieben/Prompt/Dauer, Bilanz der aktuellen OpenCode-Chat-Sitzung (Eingabe, Ausgabe, Gedanken, Zwischenspeicher), Phase, GPU und Arbeitsspeicher, dazu ein Knopf für Strata starten/beenden. Braucht Strata (localhost:8080), OpenCode (localhost:4096) und das Control-Center (localhost:4100) für API-Key und Befehle. |

Alle Quellen liegen hier im Repo unter `modules/`.

## Installation

1. **[AscandirXeneonToolsuite-Setup.exe](https://github.com/Ascandir/Ascandir---Xeneon-Toolsuite/releases/latest/download/AscandirXeneonToolsuite-Setup.exe)** herunterladen und starten. Alle Versionen findest du unter [Releases](https://github.com/Ascandir/Ascandir---Xeneon-Toolsuite/releases).
   Windows warnt eventuell, weil die Datei nicht signiert ist: **Weitere Informationen → Trotzdem ausführen**.
2. Die Toolsuite öffnet sich bei **Module & Updates**. Dort auf **Installieren** klicken, und zwar bei jedem Modul, das du willst.
   Module mit Widget öffnen danach den Import in iCUE.
3. Fertig. Die Toolsuite startet mit Windows und läuft im Infobereich.
   Standard ist ein **Dark Mode**. Unter **Toolsuite → Design** kannst du auf **Hell** oder **Wie Windows** umstellen, das greift sofort. Mit einem Doppelklick aufs Symbol öffnest du sie, ein Rechtsklick zeigt Status und Schnellzugriffe für jedes Modul.

Adminrechte sind nicht nötig. Die Toolsuite nutzt das in Windows eingebaute .NET Framework 4.8.

### Umstieg von den Einzel-Apps

Hast du vorher die Begleit-App **„Ascandir Xeneon Edge“** oder den **„Edge Switcher“** einzeln installiert, zeigt das jeweilige Modul den Knopf **„Alte Begleit-App übernehmen“** bzw. **„Alte App entfernen“**. Er beendet die alte App und entfernt sie samt Autostart.
**Karten, Zwischenspeicher, Einstellungen, Regeln, das Ingame-Addon und das Widget in iCUE bleiben erhalten**, denn das Modul nutzt sie weiter.

## Updates

- Die Toolsuite sucht beim Start und danach alle 6 Stunden nach neuen Versionen. Gibt es welche, erscheint eine Sprechblase am Tray-Symbol und eine Zahl bei **Module & Updates**.
- **Aktualisieren** lädt das Modul herunter und prüft die Prüfsumme. Ein Modul, das gerade läuft, wird beim nächsten Neustart der Toolsuite ersetzt. Der gelbe Balken oben bietet dafür **Jetzt neu starten** an.
- Unter **Toolsuite** kannst du einstellen, dass Modul-Updates automatisch heruntergeladen werden.
- **Die Toolsuite selbst aktualisierst du mit einem Klick**: in der obersten Karte unter **Module & Updates**, unter **Toolsuite** („Auf X aktualisieren“) oder über den gelben Hinweis unten links. Sie lädt die neue Version, beendet sich kurz und startet von selbst neu. Ordner und Daten bleiben dabei, wo sie sind.

Deinstallieren: Windows-Einstellungen → Apps → „Ascandir Xeneon Toolsuite“.

## Wo liegt was?

**Alles liegt in dem Ordner, den du beim Installieren wählst**, z. B. `D:\Ascandir\Xeneon Toolsuite`. Auf C: landet nichts weiter, außer drei kleinen Registry-Einträgen (Autostart, Eintrag unter „Apps“, gewählter Ordner).

| Unterordner | Inhalt |
|---|---|
| *(Hauptordner)* | die Toolsuite, `toolsuite.json` (Einstellungen), `protokoll.txt` |
| `modules\` | installierte Module |
| `data\` | Einstellungen und Zwischenspeicher der Module, z. B. `data\wow-forever\karten` |
| `downloads\` | kurzzeitig: heruntergeladene Updates |

Nicht nach `C:\Program Files` installieren: Dort darf die Toolsuite ohne Adminrechte nichts speichern und würde auf `%LOCALAPPDATA%` ausweichen. Unter **Toolsuite** siehst du, welcher Ordner gerade benutzt wird.
Daten älterer Versionen (aus `%LOCALAPPDATA%\Ascandir Xeneon Toolsuite` und `%LOCALAPPDATA%\Ascandir Xeneon Edge`) holt die Toolsuite beim ersten Start automatisch in den Installationsordner.

---|---|
| `%LOCALAPPDATA%\Programs\Ascandir Xeneon Toolsuite` | die Toolsuite |
| `%LOCALAPPDATA%\Ascandir Xeneon Toolsuite\modules` | installierte Module |
| `%LOCALAPPDATA%\Ascandir Xeneon Toolsuite\data` | Einstellungen der Module |
| `%LOCALAPPDATA%\Ascandir Xeneon Toolsuite\protokoll.txt` | Protokoll (auch live unter **Toolsuite**) |
| `%LOCALAPPDATA%\Ascandir Xeneon Edge` | Karten und Zwischenspeicher von WoW Forever (wie bisher) |

---

## Für Entwickler

```
suite/src/            Toolsuite (C#, .NET Framework 4.x): Modul-API, Modulverwaltung, Update-Feed, Fenster, Tray
suite/installer.nsi   Installer (NSIS)
modules/<id>/         ein Ordner pro Modul: module.json + src/*.cs (+ files/ für Beilagen, widget/ für Widget-Quellen)
modules/wow-forever/  komplettes WoW-Projekt: Addon, Begleit-App, Widget-Quellen, Tests (eigenes README)
modules/kalender/     Kalender-Widget (Quellordner widget/, wird beim Bauen zur .icuewidget gepackt)
modules/youtube-music/  YouTube Music: Modul (src/), Bridge-Skript (files/), Widget (widget/); WebView2 kommt beim Bauen von NuGet
modules/foundry-companion/  FoundryVTT Companion: Modul (src/) mit Webserver für Foundry und Widget, Widget (widget/)
modules/strata-monitor/   Strata Monitor: Modul (src/) mit Poller für Strata/OpenCode und Webserver, Widget (widget/)
.github/workflows/release.yml   baut bei jedem Push auf main und legt für neue Versionen GitHub-Releases an
.github/workflows/build-check.yml  baut Arbeitszweige (nicht main) zur Kontrolle, ohne zu veröffentlichen
modules.json          Katalog (Update-Feed), den die Toolsuite von hier abruft – schreibt der Release-Ablauf
tools/build.py        baut alles nach build/ und dist/; --publish --releases legt Releases an und schreibt modules.json
```

Lokal bauen braucht `mono-mcs`, `mono-devel`, `nsis` und Python 3 mit Pillow. Veröffentlichen übernimmt GitHub: Der Ablauf `Release` läuft bei jedem Push auf `main` (oder von Hand unter Actions → Release → Run workflow). Er legt für jede **neue** Version ein Release an (Tags `toolsuite-v…` und `<modul>-v…`) und schreibt `modules.json`. Ohne GitHub geht es auch: `--publish` ohne `--releases` legt die Pakete in einen Ordner `packages/` im Repo.
Beim WoW-Modul wird die Begleit-App aus `modules/wow-forever/companion/src` übernommen, nur `Program.cs` (das frühere eigene Tray-Symbol) wird durch `modules/wow-forever/src/WowModule.cs` ersetzt. Das Widget kommt aus `modules/wow-forever/dist/WoW Forever.icuewidget` (gebaut von `modules/wow-forever/tools/build.py`), das Addon aus `addon/`. Die Modulversion ist die Addon-Version aus der `.toc`.

### Neues Modul hinzufügen

1. Ordner `modules/<id>/` mit `module.json` anlegen:
   ```json
   { "id": "mein-tool", "name": "Mein Tool", "version": "1.0.0", "type": "module",
     "assembly": "MeinTool.Module.dll", "class": "MeinTool.Module",
     "description": "…", "notes": "Was ist neu", "repo": "https://github.com/…",
     "references": ["System.Windows.Forms.dll", "System.Drawing.dll"], "widgets": [] }
   ```
2. In `src/` eine Klasse schreiben, die `Ascandir.Toolsuite.IXeneonModule` umsetzt (optional zusätzlich `IModuleHealth`, dann wird der Status-Punkt bei Problemen gelb) (`suite/src/ModuleApi.cs`): `Init`, `Start`, `Stop`, `CreateSettingsPage` (ein beliebiges WinForms-Control), `Status` und `CreateTrayItems`. Letzteres wird bei jedem Öffnen des Menüs aufgerufen und muss neue Einträge liefern.
   Farben: Seiten im Hauptfenster werden automatisch an Dunkel/Hell angepasst. Eigene Fenster (Dialoge) rufen am Ende des Konstruktors `Theme.Apply(this)` auf, für Reiter `ThemedTabControl` statt `TabControl` verwenden, und für Textfarben `Theme.Text` bzw. `Theme.Dim` statt fester Farben. Braucht ein Modul eine neue Toolsuite-Funktion, `"requires": "1.3.0"` in `module.json` setzen, dann bietet eine ältere Toolsuite zuerst ihr eigenes Update an.
3. **Reines iCUE-Widget**: `"type": "widget"`, kein `src/`. Entweder den Widget-Quellordner unter `"widget_sources"` eintragen (wie bei `modules/kalender`, mit `"version": "from-widget"` übernimmt das Modul die Version aus dem Widget-`manifest.json`), oder eine fertige `.icuewidget` nach `files/` legen. In beiden Fällen den Dateinamen unter `"widgets"` eintragen.
4. Version erhöhen und auf `main` pushen. Der Release-Ablauf veröffentlicht nur Module mit neuer Version, die anderen bleiben unverändert. Beim WoW-Modul ist die Version die des Addons (`.toc`).

Spielgrafiken in den WoW-Widgets gehören Blizzard Entertainment.
