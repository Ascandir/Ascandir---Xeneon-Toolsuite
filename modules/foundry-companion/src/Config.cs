// FoundryVTT Companion (Xeneon Toolsuite) – Einstellungen (liegen im Datenordner des Moduls)
using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace Ascandir.FoundryCompanion
{
    public class FcConfig
    {
        /// <summary>Anschluss (localhost) für Foundry und das Widget</summary>
        public int Port = 47803;

        [ScriptIgnore] public static string Folder;
        [ScriptIgnore] public static string FilePath { get { return Path.Combine(Folder, "einstellungen.json"); } }

        public static FcConfig Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var c = new JavaScriptSerializer().Deserialize<FcConfig>(File.ReadAllText(FilePath));
                    if (c != null) { c.Fix(); return c; }
                }
            }
            catch { }
            var d = new FcConfig(); d.Fix(); return d;
        }

        void Fix()
        {
            if (Port < 1024 || Port > 65000) Port = 47803;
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
