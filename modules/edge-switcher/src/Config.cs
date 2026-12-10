using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows.Forms;

namespace EdgeSwitcher
{
    [DataContract]
    public class Hotkey
    {
        [DataMember] public int Key;
        [DataMember] public bool Ctrl;
        [DataMember] public bool Alt;
        [DataMember] public bool Shift;
        [DataMember] public bool Win;

        public Hotkey() { }
        public Hotkey(Keys key, bool ctrl, bool alt, bool shift)
        {
            Key = (int)key; Ctrl = ctrl; Alt = alt; Shift = shift;
        }

        public bool IsEmpty { get { return Key == 0; } }

        public static string KeyName(Keys k)
        {
            switch (k)
            {
                case Keys.Left: return "Pfeil links";
                case Keys.Right: return "Pfeil rechts";
                case Keys.Up: return "Pfeil hoch";
                case Keys.Down: return "Pfeil runter";
                case Keys.PageUp: return "Bild hoch";
                case Keys.PageDown: return "Bild runter";
                case Keys.Home: return "Pos1";
                case Keys.End: return "Ende";
                case Keys.Insert: return "Einfg";
                case Keys.Delete: return "Entf";
                case Keys.Space: return "Leertaste";
                case Keys.Return: return "Enter";
                case Keys.Back: return "Rücktaste";
            }
            if (k >= Keys.D0 && k <= Keys.D9) return ((char)('0' + (k - Keys.D0))).ToString();
            if (k >= Keys.NumPad0 && k <= Keys.NumPad9) return "Num " + (k - Keys.NumPad0);
            return k.ToString();
        }

        public override string ToString()
        {
            if (IsEmpty) return "(nicht gesetzt)";
            var sb = new StringBuilder();
            if (Ctrl) sb.Append("Strg + ");
            if (Alt) sb.Append("Alt + ");
            if (Shift) sb.Append("Umschalt + ");
            if (Win) sb.Append("Win + ");
            sb.Append(KeyName((Keys)Key));
            return sb.ToString();
        }
    }

    [DataContract]
    public class Rule
    {
        /// <summary>z. B. "Wow.exe"</summary>
        [DataMember] public string ExeName = "";
        /// <summary>Optional: voller Pfad (nur für Icon/Anzeige).</summary>
        [DataMember] public string ExePath = "";
        /// <summary>0 = Desktop-Modus, 1..n = Seite</summary>
        [DataMember] public int Target = 1;
        [DataMember] public bool Enabled = true;

        public string MatchName
        {
            get
            {
                var n = (ExeName ?? "").Trim();
                if (n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) n = n.Substring(0, n.Length - 4);
                return n;
            }
        }

        public static string TargetText(int t)
        {
            if (t == Targets.Nothing) return "Nichts tun";
            if (t == Targets.Desktop) return "Desktop-Modus";
            return "Seite " + t;
        }
    }

    public static class Targets
    {
        public const int Nothing = -1;
        public const int Desktop = 0;
    }

    [DataContract]
    public class AppConfig
    {
        [DataMember] public List<Rule> Rules = new List<Rule>();
        /// <summary>Was passieren soll, wenn kein Programm aus der Liste läuft.</summary>
        [DataMember] public int DefaultTarget = 1;
        [DataMember] public int PageCount = 3;
        [DataMember] public bool PagesWrapAround = false;
        [DataMember] public Hotkey PrevPage = new Hotkey(Keys.Left, true, true, true);
        [DataMember] public Hotkey NextPage = new Hotkey(Keys.Right, true, true, true);
        [DataMember] public Hotkey ToggleMode = new Hotkey(Keys.D, true, true, true);
        [DataMember] public int KeyDelayMs = 150;
        [DataMember] public int ModeSwitchDelayMs = 900;
        [DataMember] public int StartDelayMs = 0;
        [DataMember] public int PollIntervalMs = 1500;
        [DataMember] public bool PreferForeground = false;
        [DataMember] public bool AutoDetectMode = false;
        /// <summary>"" = automatisch, sonst Screen.DeviceName</summary>
        [DataMember] public string EdgeMonitor = "";
        [DataMember] public bool StartMinimized = true;
        [DataMember] public bool Paused = false;
        [DataMember] public bool TrayHintShown = false;

        public void Normalize()
        {
            if (Rules == null) Rules = new List<Rule>();
            if (PrevPage == null) PrevPage = new Hotkey(Keys.Left, true, true, true);
            if (NextPage == null) NextPage = new Hotkey(Keys.Right, true, true, true);
            if (ToggleMode == null) ToggleMode = new Hotkey(Keys.D, true, true, true);
            if (PageCount < 1) PageCount = 1;
            if (PageCount > 20) PageCount = 20;
            if (KeyDelayMs < 30) KeyDelayMs = 30;
            if (PollIntervalMs < 500) PollIntervalMs = 500;
            if (EdgeMonitor == null) EdgeMonitor = "";
        }

        /// <summary>Wird vom Modul auf den Datenordner der Toolsuite gesetzt.</summary>
        public static string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Ascandir", "EdgeSwitcher");

        /// <summary>Konfiguration der früheren Einzel-App (wird beim ersten Start übernommen).</summary>
        public static string LegacyFile
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Ascandir", "EdgeSwitcher", "config.json"); }
        }

        public static string FilePath { get { return Path.Combine(Folder, "config.json"); } }

        public static AppConfig Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    using (var fs = File.OpenRead(FilePath))
                    {
                        var ser = new DataContractJsonSerializer(typeof(AppConfig));
                        var c = (AppConfig)ser.ReadObject(fs);
                        if (c != null) { c.Normalize(); return c; }
                    }
                }
            }
            catch { }
            var d = new AppConfig();
            d.Normalize();
            return d;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                var tmp = FilePath + ".tmp";
                using (var fs = File.Create(tmp))
                {
                    var ser = new DataContractJsonSerializer(typeof(AppConfig));
                    ser.WriteObject(fs, this);
                }
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch { }
        }
    }
}
