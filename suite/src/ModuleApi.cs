// Ascandir Xeneon Toolsuite – Schnittstelle zwischen Toolsuite und Modulen.
// Ein Modul ist eine DLL, die genau eine öffentliche Klasse mit IXeneonModule enthält.
// Die Toolsuite lädt sie, ruft Init/Start auf und zeigt ihre Einstellungsseite und Tray-Einträge an.
using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Ascandir.Toolsuite
{
    public interface IXeneonModule
    {
        /// <summary>Einmalig nach dem Laden. Hier noch nichts Schweres starten.</summary>
        void Init(IModuleHost host);

        /// <summary>Modul einschalten (Hintergrundarbeit starten).</summary>
        void Start();

        /// <summary>Modul ausschalten. Muss schnell zurückkehren.</summary>
        void Stop();

        /// <summary>Einstellungsseite für das Hauptfenster (wird einmal erzeugt und dann wiederverwendet).</summary>
        Control CreateSettingsPage();

        /// <summary>Kurze Statuszeile, z. B. "WoW läuft – Live-Signal ok".</summary>
        string Status { get; }

        /// <summary>Zusätzliche Einträge für das Untermenü des Moduls im Tray (darf leer sein).</summary>
        IEnumerable<ToolStripItem> CreateTrayItems();
    }

    public interface IModuleHost
    {
        /// <summary>Installationsordner des Moduls (Dateien aus dem Modul-Paket). Nur lesen.</summary>
        string ModuleDir { get; }

        /// <summary>Eigener Datenordner des Moduls (bleibt bei Updates erhalten).</summary>
        string DataDir { get; }

        /// <summary>Installierte Version des Moduls.</summary>
        string Version { get; }

        /// <summary>Zeile ins Toolsuite-Protokoll schreiben.</summary>
        void Log(string message);

        /// <summary>Sprechblase am Tray-Symbol.</summary>
        void Notify(string title, string text, bool error);

        /// <summary>Status hat sich geändert (Hauptfenster/Tray neu zeichnen).</summary>
        void StatusChanged();

        /// <summary>Hauptfenster öffnen und die Seite dieses Moduls zeigen.</summary>
        void ShowSettings();

        /// <summary>Code im UI-Thread ausführen.</summary>
        void RunOnUi(Action action);

        /// <summary>Öffnet alle .icuewidget-Dateien des Moduls, damit iCUE sie importiert.</summary>
        void ImportWidgets();
    }

    /// <summary>Optional: Modul meldet ein Problem (Punkt wird gelb), z. B. „Ordner nicht gefunden“.</summary>
    public interface IModuleHealth
    {
        bool HasProblem { get; }
    }
}
