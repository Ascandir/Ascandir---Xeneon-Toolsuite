# Strata Monitor

Modul der Ascandir Xeneon Toolsuite. Es zeigt auf der Xeneon Edge die laufenden Zahlen von Strata:
**Tokens pro Sekunde**, dazu die Token-Bilanz der aktuellen OpenCode-Chat-Sitzung und die Begleitzahlen
(Phase, Kontextfüllung, GPU und Arbeitsspeicher).

## Voraussetzungen

- Ascandir Xeneon Toolsuite mit diesem Modul installiert (Modul eingeschaltet).
- Strata läuft auf `http://127.0.0.1:8080`, OpenCode auf `http://127.0.0.1:4096`.
- Für die Zahlen von Strata braucht das Modul einen API-Key. Er wird automatisch vom Control-Center
  (`http://127.0.0.1:4100/api/network`) geholt. Läuft das Control-Center nicht, kann der Key in den
  Moduleinstellungen eingetragen werden. Der Key wird nur im Einstellungsordner des Moduls gespeichert.

## Widget in iCUE

Nach dem Installieren öffnet die Toolsuite den Import in iCUE. Das Widget heißt **Strata Monitor** und
spricht mit dem Modul über `http://localhost:47810` (feste Permission im Widget-Manifest).

Anzeige (optisch an die Schreibübersicht der Strata Suite angelehnt):
- großer Wert: Tokens pro Sekunde (live)
- Zustand der Anfrage: beschäftigt, wartet, Warteschlange, Phase
- Karten: geschrieben / Ø Tempo / Prompt / Dauer
- Chat-Sitzung: Ausgabe, Eingabe, Gedanken, Zwischenspeicher der zuletzt geöffneten OpenCode-Sitzung
- Hardware: GPU-Auslastung, Temperatur, Leistung, CPU, Arbeitsspeicher
- Verlauf der letzten Sekunden als kleiner Sparklines-Streifen
- Knopf: **▶ Strata starten** bzw. **■ Strata beenden**. Wenn Strata gerade arbeitet, fragt der
  zweite Tipp nach („Wirklich beenden?“). Der Knopf braucht das Control-Center, weil Start und
  Beenden dort laufen (`/api/strata/start`, `/api/strata/stop`).

In iCUE zusätzlich einstellbar: Akzentfarbe, Hintergrund-Deckkraft, Textgröße. Was gezeigt wird
(Sitzung, Hardware, Verlauf) steht in den Moduleinstellungen.

## Einstellungen im Modul

| Feld | Bedeutung |
|---|---|
| Port | localhost-Port des Moduls (Standard 47810); ändern, wenn belegt, danach Widget neu importieren |
| Strata-URL | Standard `http://127.0.0.1:8080` |
| Control-Center | Standard `http://127.0.0.1:4100`, für den API-Key und den Start-/Beenden-Knopf |
| OpenCode-URL | Standard `http://127.0.0.1:4096` |
| API-Key | nur nötig, wenn das Control-Center nicht läuft |
| Abstand | wie oft gefragt wird, 1–30 Sekunden (Standard 2) |

## Für Entwickler

```
modules/strata-monitor/
  module.json          Moduldaten (Version, Klasse, Widget-Quellen)
  src/Config.cs        Einstellungen und JSON-Helfer
  src/Poller.cs        holt die Zahlen und baut die Snapshot-JSON für das Widget
  src/Server.cs        lokaler Webserver auf localhost:47810 (/api/data, /api/cmd, /api/info, Vorschau)
  src/Module.cs        IXeneonModule: Start/Stop, Status, Einstellungsseite, Tray-Menü
  src/SettingsPage.cs  Einstellungsseite im Hauptfenster
  widget/              iCUE-Widget (manifest.json, index.html, scripts, styles, translation, Ressourcen)
```

Das Modul fragt Strata und OpenCode im eingestellten Abstand ab. Das Widget pollt `/api/data` und
bekommt dieselbe Snapshot-JSON, die das Modul vorbereitet hat (mit `rev`, damit nichts doppelt
gezeichnet wird). Im Browser zeigt `http://localhost:47810/widget/index.html` dieselbe Seite wie in iCUE.

Befehle für den Knopf: `POST /api/cmd` mit `{"type":"strata","action":"start"}` oder `stop`. Das Modul
schickt das an das Control-Center und antwortet mit `{"ok":true,"message":"…"}`. Der Snapshot enthält
dafür den Block `control` (Control-Center erreichbar, Modell, startet/beendet gerade).
