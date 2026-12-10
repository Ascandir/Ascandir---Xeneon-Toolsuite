// YouTube Music (Xeneon Toolsuite) – Einstellungen (liegen im Datenordner des Moduls)
using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace Ascandir.YouTubeMusic
{
    public class YtmConfig
    {
        /// <summary>high = immer höchste Qualität, medium = normal, low = Daten sparen</summary>
        public string Quality = "high";
        /// <summary>Player schon beim Start der Toolsuite laden (sonst erst beim ersten Zugriff des Widgets)</summary>
        public bool LoadOnStart = true;
        /// <summary>edge = als Microsoft Edge ausgeben (Standard), firefox = Ausweich-Kennung für die Google-Anmeldung</summary>
        public string LoginMode = "edge";
        /// <summary>Anschluss (localhost) für das Widget</summary>
        public int Port = 47801;

        [ScriptIgnore] public static string Folder;
        [ScriptIgnore] public static string FilePath { get { return Path.Combine(Folder, "einstellungen.json"); } }

        public static YtmConfig Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var c = new JavaScriptSerializer().Deserialize<YtmConfig>(File.ReadAllText(FilePath));
                    if (c != null) { c.Fix(); return c; }
                }
            }
            catch { }
            var d = new YtmConfig(); d.Fix(); return d;
        }

        void Fix()
        {
            if (Quality != "high" && Quality != "medium" && Quality != "low") Quality = "high";
            if (LoginMode != "edge" && LoginMode != "firefox") LoginMode = "edge";
            if (Port < 1024 || Port > 65000) Port = 47801;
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

        public static string QualityText(string q)
        {
            return q == "low" ? "Niedrig (spart Daten)" : q == "medium" ? "Normal" : "Immer höchste";
        }
    }

    static class Json
    {
        static readonly JavaScriptSerializer js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 512 };
        public static string Write(object o) { lock (js) return js.Serialize(o); }
        public static object Read(string s) { lock (js) return js.DeserializeObject(s); }
        public static Dictionary<string, object> ReadObj(string s)
        {
            return Read(s) as Dictionary<string, object> ?? new Dictionary<string, object>();
        }
        public static string Str(Dictionary<string, object> d, string k)
        {
            object v; return d != null && d.TryGetValue(k, out v) && v != null ? Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) : null;
        }
    }
}
