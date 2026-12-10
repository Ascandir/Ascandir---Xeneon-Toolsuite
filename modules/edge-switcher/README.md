# Edge Switcher

Modul der [Ascandir Xeneon Toolsuite](../../README.md). Es schaltet die Corsair Xeneon Edge automatisch um, je nachdem, welches Programm läuft:

- **Regeln** wie „Wow.exe → Seite 2“ oder „StarCitizen.exe → Desktop-Modus“. Programme wählst du aus der Liste der laufenden Prozesse aus.
- **Standard-Seite**: Läuft keins der Programme, geht die Edge auf eine feste Seite, in den Desktop-Modus oder bleibt, wo sie ist.
- Laufen mehrere Programme, gewinnt die Regel, die weiter oben steht. Auf Wunsch hat stattdessen das Programm im Vordergrund Vorrang.

## Einrichten

1. In iCUE unter XENEON EDGE → Screen Setup drei Tastenkürzel eintragen:
   - Vorherige Seite: Strg+Alt+Umschalt+←
   - Nächste Seite: Strg+Alt+Umschalt+→
   - Anzeigemodus wechseln: Strg+Alt+Umschalt+D

   Oder eigene Kürzel nehmen und sie in der Toolsuite unter Edge Switcher → Einstellungen eintragen.
2. Dort die Anzahl deiner Seiten einstellen und mit den „Testen“-Knöpfen prüfen, ob die Edge reagiert.
3. Blättert iCUE von der letzten Seite mit „Nächste“ wieder auf Seite 1, den Haken bei „Blättern läuft im Kreis“ setzen.

## Wie es funktioniert

iCUE bietet keine Schnittstelle für „gehe zu Seite 3“, nur Tastenkürzel für vorherige und nächste Seite und für den Moduswechsel. Das Modul drückt diese Kürzel: Es blättert erst ganz nach links und dann zur Zielseite. So landet es auch dann richtig, wenn du zwischendurch selbst gewischt hast. Den Widget- oder Desktop-Modus merkt es sich selbst, eine experimentelle automatische Erkennung lässt sich in den Einstellungen einschalten. Falls es sich irrt, gleichst du es im Tray-Menü ab.

Läuft ein Spiel mit Adminrechten, blockiert Windows die Tastendrücke. Dann muss auch die Toolsuite als Administrator laufen.

`src/` enthält den Code (C#, .NET Framework 4.x), `module.json` die Modulbeschreibung.
