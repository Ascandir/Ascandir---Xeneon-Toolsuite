# FoundryVTT Companion (Modul der Xeneon Toolsuite)

Dein D&D-Charakter aus Foundry VTT auf der Xeneon Edge: Trefferpunkte, Werte, Zauber mit Zauberplätzen, Merkmale und Inventar. Antippen zeigt die volle Beschreibung, würfeln, Zauber wirken und Gegenstände benutzen geht direkt vom Widget. Alles, was ihr per Plutonium importiert habt, ist dabei.

## So funktioniert es

- In Foundry läuft das Modul **„Ascandir - FoundryVTT Companion“** ([Repo](https://github.com/Ascandir/Ascandir---FoundryVTT-Companion)). Es schickt deinen Charakter aus dem Browser an die Toolsuite auf deinem PC (`localhost:47803`).
- Das **Widget „FoundryVTT Companion (Ascandir)“** in iCUE zeigt ihn an. Tippst du etwas an, geht der Befehl denselben Weg zurück nach Foundry: der Wurf landet ganz normal im Chat.
- Bilder (Porträt, Symbole) holt Foundry selbst und gibt sie an die Toolsuite weiter, weil euer Server hinter dem Cloudflare-Login liegt. Sie werden im Datenordner zwischengespeichert.

## Einrichten

1. In der Toolsuite unter **Module & Updates** bei *FoundryVTT Companion* auf **Installieren** klicken. iCUE öffnet danach den Widget-Import.
2. In Foundry das Modul über die Manifest-URL installieren und in der Welt aktivieren (die URL kopiert die Modulseite mit einem Klick):
   `https://github.com/Ascandir/Ascandir---FoundryVTT-Companion/releases/latest/download/module.json`
3. In Foundry: *Spieleinstellungen → Module konfigurieren → Ascandir - FoundryVTT Companion →* **Mit Xeneon Toolsuite verbinden** einschalten. Das gilt nur für deinen Browser.
4. Chrome/Edge fragen einmal, ob die Seite auf Apps auf diesem Gerät zugreifen darf: **Zulassen**.
5. In iCUE das Widget auf die Edge ziehen. Auf der Modulseite steht dann „Foundry verbunden – *dein Charakter*“.

Der Browser mit Foundry muss offen bleiben, darf aber im Hintergrund oder auf einem anderen Monitor sein.

## Widget

- **Oben** kleines Porträt, Name (antippen = Charakter wechseln, wenn dir mehrere gehören), Trefferpunkte mit temporären TP, RK, Initiative, Bewegung, Übungsbonus, passive Wahrnehmung, Zauber-SG, Inspiration, Erschöpfung, Zustände. Bei 0 TP die Todesrettungswürfe (antippen würfelt).
- **Übersicht**: Attribute, Rettungswürfe, Fertigkeiten. Antippen würfelt in Foundry. Mit *Vorteil*/*Nachteil* oben gilt der nächste Wurf entsprechend.
- **Zauber**: Liste auf Pergament nach Grad, mit Zauberplätzen als Edelsteinen (Paktmagie violett), Komponenten, Zeitaufwand, Reichweite, Konzentration (K) und Ritual (R). Buch-Symbol = vorbereiten, *Nur vorbereitete* filtert.
- **Merkmale**: Herkunft & Klassen, Klassen-, Volks- und Hintergrundmerkmale, Talente, mit Nutzungen.
- **Inventar**: Geld, Traglast, Gegenstände als Liste, Behälter-Inhalt eingerückt, Schild-Symbol = ausrüsten.
- **Gruppe**: alle Mitglieder untereinander mit Porträt, RK, TP, Zuständen und Zauberplätzen. Gruppe und SL-Vorgaben (TP genau / Balken / Verletzungsgrad, Zauberplätze, Todesrettungswürfe) kommen aus **Ascandir - Groupoverview**. Eigenen Charakter antippen = zu ihm wechseln.
- **Optik** wie das Ascandir Combat HUD; Farben, Texturen und Schrift (Modesto Condensed) übernimmt das Widget live aus deinem Foundry und dem dort gewählten HUD-Design.
- **Antippen** eines Eintrags öffnet die Beschreibung auf Pergament, mit *Wirken*/*Benutzen*. Verweise im Text öffnen den verlinkten Eintrag, Würfelformeln würfeln.
- Größen: **S** kompakt (Kopf und Werte in einer Zeile), **M** Liste mit aufklappender Beschreibung, **L/XL** Liste und Beschreibung nebeneinander.
- Einstellungen in iCUE: Hintergrund-Deckkraft, Textgröße.

## Daten

`data\foundry-companion\`: `einstellungen.json` (Port) und `cache\bilder\` (zwischengespeicherte Bilder, auf der Modulseite leerbar).

## Technik

- `src/Server.cs` – Webserver: `/foundry/state`, `/foundry/poll` (Long-Poll für Befehle), `/foundry/result` für Foundry; `/api/state` (Long-Poll), `/api/cmd`, `/img` fürs Widget; `/widget/` als Vorschau
- `src/Module.cs`, `src/SettingsPage.cs` – Modul und Einstellungsseite
- `widget/styles/hud.css` – Kopie von `styles/companion.css` aus dem Foundry-Modul (gleiche Bausteine), `widget/styles/main.css` – Widget-Ergänzungen
- `widget/` – iCUE-Widget, wird beim Bauen zu `FoundryVTT Companion.icuewidget` gepackt
