/*
 * Ascandir Sidekick – Vencord-Begleitplugin für die Ascandir Xeneon Toolsuite.
 * Läuft im Hauptprozess von Discord und reicht Daten an das Toolsuite-Modul „Discord Sidekick“ weiter
 * (die Discord-Oberfläche selbst darf wegen ihrer Sicherheitsregeln nicht direkt mit localhost sprechen).
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

import { IpcMainInvokeEvent } from "electron";

const BASE = "http://localhost:47820";

/** Schickt einen Datenstand an die Toolsuite und liefert deren Antwort (wartende Befehle) als Text. */
export async function push(_: IpcMainInvokeEvent, body: string): Promise<string> {
    try {
        const res = await fetch(BASE + "/plugin/push", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body,
            signal: AbortSignal.timeout(3000)
        });
        if (!res.ok) return "";
        return await res.text();
    } catch {
        return "";
    }
}

/** Ergebnis eines Befehls zurückmelden. */
export async function report(_: IpcMainInvokeEvent, body: string): Promise<void> {
    try {
        await fetch(BASE + "/plugin/result", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body,
            signal: AbortSignal.timeout(3000)
        });
    } catch { }
}
