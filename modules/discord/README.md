# Discord Sidekick

Discord auf der **Corsair Xeneon Edge**, als Modul der Ascandir Xeneon Toolsuite mit dem iCUE-Widget **„Discord Sidekick“**.

## Was es kann

- **Aufbau wie dein Discord-Client**: Serverleiste oben, darunter die Kanalliste genau wie im Server – Kategorien, Spacer-Namen („—— | Stream | ——“), Emojis und Reihenfolge 1:1, Kategorien auf-/zuklappbar
- Unten links wie im Client: „Sprachverbindung hergestellt“ und deine Leiste mit Mikro, Ton und Lautstärke
- **Sehen, wer in welchem Sprachkanal ist**, auch auf anderen Servern, mit Stumm/Taub/LIVE-Anzeige
- **Calls beitreten, wechseln und verlassen**: Sprachkanal antippen → „Beitreten“
- **Call im Stil von „Flow“**: große Avatare, ein Ring (Farbe einstellbar) zeigt, wer spricht; Auflegen per kurzem Gedrückthalten; Mikro gedrückt halten = kurz sprechen, solange du stumm bist
- **Lautstärke pro Person** (0–200 %) und „Für mich stumm“: Karte antippen
- **Mikrofon stumm, Ton aus (taub), Eingangs- und Ausgabelautstärke**
- **Chats mitlesen** wie im Client: Nachrichten-Karten, Datums-Trenner, „Neu“-Linie, Antworten, Bilder, Link-Vorschauen, Sticker, Emojis, Spoiler; oben Reiter für Favoriten, Direktnachrichten und „Erwähnungen“
- **Streamer-Modus**: Nachrichtentext erst nach Antippen sichtbar
- **„In Discord öffnen“** springt in der Discord-App direkt in den Kanal (zum Schreiben)
- **Benachrichtigungen**: Einblendung im Widget, Liste unter „Start“, auf Wunsch auch als Sprechblase am Tray-Symbol
- **Favoriten** (★) für Text- und Sprachkanäle, Unterhaltungen von Leuten, die dir schreiben, landen unter „Zuletzt“
- Passt sich der Widget-Größe an: groß alles nebeneinander, mittel mit Reitern, klein eine Ansicht mit Reitern unten

Nicht möglich, weil Discords lokale Schnittstelle es nicht erlaubt: Nachrichten schreiben, Bildschirm teilen, Soundboard und eine Liste aller Direktnachrichten.

## Einrichtung

1. In der Toolsuite unter **Module & Updates** bei „Discord Sidekick“ auf **Installieren** klicken. Danach öffnet sich der Widget-Import in iCUE.
2. Die Seite **Discord Sidekick** in der Toolsuite führt dich durch die einmalige Einrichtung (ca. 3 Minuten):
   1. Im [Discord-Entwicklerportal](https://discord.com/developers/applications) eine Anwendung anlegen („New Application“, Name z. B. „Xeneon Sidekick“).
   2. Unter **OAuth2 → Redirects** `http://localhost` eintragen und speichern.
   3. **Client ID** und **Client Secret** (über „Reset Secret“) kopieren und in der Toolsuite einfügen, dann „Speichern“.
   4. **Mit Discord verbinden** klicken und in Discord **Autorisieren** drücken.
3. In iCUE das Widget „Discord Sidekick“ auf eine Seite der Edge ziehen. In den Widget-Einstellungen findest du Layout, Hauptbereich (Chat oder Call groß), Benachrichtigungen, Akzentfarbe, Deckkraft und Textgröße.

Danach meldet sich der Sidekick bei jedem Start selbst an. Die Discord-Desktop-App muss laufen.

## Technisches

- Das Modul spricht über Discords lokale IPC-Schnittstelle (`\\.\pipe\discord-ipc-N`) mit der Desktop-App, angemeldet über deine eigene Discord-Anwendung (OAuth, Scopes `rpc`, `identify`, `guilds`, `messages.read`, `rpc.notifications.read`, `rpc.voice.read`, `rpc.voice.write`).
- Das Widget holt seine Daten von `http://localhost:47820` (`/state`, `/guild`, `/chat`, `/action`, `/img`). Vorschau im Browser: `http://localhost:47820/widget/index.html`, mit Testdaten `…/index.html?demo`.
- Einstellungen liegen in `data\discord\sidekick.json` im Toolsuite-Ordner. Client Secret und Tokens sind mit Windows (DPAPI) für dein Benutzerkonto verschlüsselt. Avatare und Bilder werden in `data\discord\bilder` zwischengespeichert und nach 14 Tagen gelöscht.
- Die Anwendung im Entwicklerportal gehört nur dir. Discord lässt die lokale Schnittstelle nur für den Besitzer und eingetragene „App Testers“ zu.
