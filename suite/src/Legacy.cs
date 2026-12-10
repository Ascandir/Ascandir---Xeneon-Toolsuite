// Ascandir Xeneon Toolsuite – alte Einzel-Apps erkennen und abbauen (Daten bleiben erhalten)
using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace Ascandir.Toolsuite
{
    /// <summary>Beschreibt eine frühere, eigenständig installierte App, die jetzt ein Modul ist.</summary>
    public class LegacyApp
    {
        public string DisplayName;    // für Meldungen
        public string ProcessName;    // ohne .exe
        public string RunValue;       // Name unter HKCU\...\Run
        public string UninstallKey;   // Name unter HKCU\...\Uninstall
        public string StartMenuEntry; // Datei oder Ordner relativ zu Startmenü\Programme

        const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string Uninst = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\";

        public bool IsRunning
        {
            get
            {
                var p = Process.GetProcessesByName(ProcessName);
                bool r = p.Length > 0;
                foreach (var x in p) x.Dispose();
                return r;
            }
        }

        public string InstallDir
        {
            get
            {
                try
                {
                    using (var k = Registry.CurrentUser.OpenSubKey(Uninst + UninstallKey))
                    {
                        if (k == null) return null;
                        var loc = k.GetValue("InstallLocation") as string;
                        if (!string.IsNullOrEmpty(loc)) return loc;
                        var un = k.GetValue("UninstallString") as string;
                        if (!string.IsNullOrEmpty(un)) return Path.GetDirectoryName(un.Trim('"'));
                    }
                }
                catch { }
                return null;
            }
        }

        public bool IsInstalled
        {
            get
            {
                try { using (var k = Registry.CurrentUser.OpenSubKey(Uninst + UninstallKey)) if (k != null) return true; } catch { }
                try { using (var k = Registry.CurrentUser.OpenSubKey(Run)) if (k != null && k.GetValue(RunValue) != null) return true; } catch { }
                return IsRunning;
            }
        }

        /// <summary>Beendet die alte App, entfernt Autostart, Startmenü, Programmdateien und den Eintrag unter „Apps“.
        /// Einstellungen und zwischengespeicherte Daten bleiben erhalten (die Module nutzen sie weiter).</summary>
        public string Remove()
        {
            var report = new System.Text.StringBuilder();
            foreach (var p in Process.GetProcessesByName(ProcessName))
            {
                try { p.Kill(); p.WaitForExit(3000); report.AppendLine("beendet"); } catch (Exception e) { report.AppendLine("beenden: " + e.Message); }
                finally { p.Dispose(); }
            }
            try { using (var k = Registry.CurrentUser.OpenSubKey(Run, true)) if (k != null) k.DeleteValue(RunValue, false); } catch { }
            string dir = InstallDir;
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir) && dir.IndexOf("Programs", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                try { Directory.Delete(dir, true); report.AppendLine("Programmordner gelöscht"); }
                catch (Exception e) { report.AppendLine("Programmordner: " + e.Message); }
            }
            try { Registry.CurrentUser.DeleteSubKeyTree(Uninst + UninstallKey, false); } catch { }
            if (!string.IsNullOrEmpty(StartMenuEntry))
            {
                string sm = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), StartMenuEntry);
                try { if (File.Exists(sm)) File.Delete(sm); else if (Directory.Exists(sm)) Directory.Delete(sm, true); } catch { }
            }
            Log.Write("Toolsuite", "Alte App entfernt: " + DisplayName + " – " + report.ToString().Replace(Environment.NewLine, "; "));
            return report.ToString();
        }
    }
}
