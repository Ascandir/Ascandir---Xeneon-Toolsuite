// Discord Sidekick – kleine JSON-Hilfen auf Basis von JavaScriptSerializer (in .NET Framework enthalten).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Web.Script.Serialization;

namespace DiscordSidekick
{
    public static class Json
    {
        static JavaScriptSerializer New() { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 256 }; }

        public static Dictionary<string, object> Parse(string text)
        {
            try { return New().DeserializeObject(text) as Dictionary<string, object>; }
            catch { return null; }
        }

        public static object ParseAny(string text)
        {
            try { return New().DeserializeObject(text); } catch { return null; }
        }

        public static string Write(object o) { return New().Serialize(o); }

        public static object Get(Dictionary<string, object> d, string key)
        {
            object v;
            return d != null && d.TryGetValue(key, out v) ? v : null;
        }

        public static string S(Dictionary<string, object> d, string key)
        {
            var v = Get(d, key);
            if (v == null) return null;
            if (v is string) return (string)v;
            if (v is bool) return (bool)v ? "true" : "false";
            return Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        public static bool B(Dictionary<string, object> d, string key)
        {
            var v = Get(d, key);
            return v is bool && (bool)v;
        }

        public static int I(Dictionary<string, object> d, string key, int def = 0)
        {
            var v = Get(d, key);
            if (v == null) return def;
            try { return Convert.ToInt32(v, CultureInfo.InvariantCulture); } catch { return def; }
        }

        public static Dictionary<string, object> O(Dictionary<string, object> d, string key)
        {
            return Get(d, key) as Dictionary<string, object>;
        }

        public static List<Dictionary<string, object>> A(Dictionary<string, object> d, string key)
        {
            return List(Get(d, key));
        }

        public static List<Dictionary<string, object>> List(object v)
        {
            var res = new List<Dictionary<string, object>>();
            var e = v as IEnumerable;
            if (e == null || v is string) return res;
            foreach (var x in e) { var o = x as Dictionary<string, object>; if (o != null) res.Add(o); }
            return res;
        }
    }
}
