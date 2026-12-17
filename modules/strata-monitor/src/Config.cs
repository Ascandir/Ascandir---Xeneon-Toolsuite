// Strata Monitor (Xeneon Toolsuite) – Einstellungen (liegen im Datenordner des Moduls)
using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace Ascandir.StrataMonitor
{
    public class SmConfig
    {
        /// <summary>Anschluss (localhost) für das Widget. Das Widget in iCUE nutzt fest 47810.</summary>
        public int Port = 47810;

        /// <summary>Strata selbst (Tokens pro Sekunde, Gesamtzahlen, GPU)</summary>
        public string StrataUrl = "http://127.0.0.1:8080";

        /// <summary>Control-Center – hier holt das Modul den API-Key und die Ports</summary>
        public string ControlUrl = "http://127.0.0.1:4100";

        /// <summary>OpenCode – hier steht die Token-Bilanz der laufenden Chat-Sitzung</summary>
        public string OpenCodeUrl = "http://127.0.0.1:4096";

        /// <summary>Nur nötig, wenn das Control-Center nicht läuft. Sonst wird der Key automatisch geholt.</summary>
        public string ApiKey = "";

        /// <summary>Wie oft das Modul fragt (Sekunden)</summary>
        public int IntervalSec = 2;

        public bool ShowSession = true;
        public bool ShowHardware = true;
        public bool ShowSparkline = true;

        [ScriptIgnore] public static string Folder;
        [ScriptIgnore] public static string FilePath { get { return Path.Combine(Folder, "einstellungen.json"); } }

        public static SmConfig Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var c = new JavaScriptSerializer().Deserialize<SmConfig>(File.ReadAllText(FilePath));
                    if (c != null) { c.Fix(); return c; }
                }
            }
            catch { }
            var d = new SmConfig(); d.Fix(); return d;
        }

        void Fix()
        {
            if (Port < 1024 || Port > 65000) Port = 47810;
            if (IntervalSec < 1 || IntervalSec > 30) IntervalSec = 2;
            if (string.IsNullOrEmpty(StrataUrl)) StrataUrl = "http://127.0.0.1:8080";
            if (string.IsNullOrEmpty(ControlUrl)) ControlUrl = "http://127.0.0.1:4100";
            if (string.IsNullOrEmpty(OpenCodeUrl)) OpenCodeUrl = "http://127.0.0.1:4096";
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllText(FilePath, new JavaScriptSerializer().Serialize(this));
            }
            catch { }
        }
    }

    static class Json
    {
        static readonly JavaScriptSerializer js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 512 };
        public static string Write(object o) { lock (js) return js.Serialize(o); }
        public static object Read(string s) { lock (js) return js.DeserializeObject(s); }
        public static Dictionary<string, object> ReadObj(string s)
        {
            try { return Read(s) as Dictionary<string, object> ?? new Dictionary<string, object>(); }
            catch { return new Dictionary<string, object>(); }
        }
        public static string Str(Dictionary<string, object> d, string k)
        {
            object v; return d != null && d.TryGetValue(k, out v) && v != null ? Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) : null;
        }
    }
}
