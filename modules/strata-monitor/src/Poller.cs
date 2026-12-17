// Strata Monitor (Xeneon Toolsuite) – holt die Zahlen von Strata und OpenCode und legt sie fürs Widget ab.
//
// Strata braucht einen API-Key. Den holt das Modul vom Control-Center (http://127.0.0.1:4100/api/network).
// Läuft das Control-Center nicht, kann der Key in den Einstellungen eingetragen werden.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

namespace Ascandir.StrataMonitor
{
    public class Poller
    {
        readonly SmModule mod;
        readonly object lk = new object();
        string snapshotJson;
        long rev;

        public bool Running;
        public string Error;              // letzter Fehler (leer = alles ok)
        public string Key = "";
        public DateTime LastData = DateTime.MinValue;
        public string Model = "", SessionTitle = "";
        public double LastTokS;

        DateTime lastKeyTry = DateTime.MinValue;
        string lastLogged = "";
        int fails;

        public Poller(SmModule mod) { this.mod = mod; }

        public long Rev { get { lock (lk) return rev; } }
        public string SnapshotJson { get { lock (lk) return snapshotJson; } }

        public void Start()
        {
            Running = true;
            var th = new Thread(Loop) { IsBackground = true };
            th.Start();
        }

        public void Stop() { Running = false; }

        void Loop()
        {
            while (Running)
            {
                try { Once(); }
                catch (Exception e) { Report(e.Message); }
                int ms = Math.Max(1, mod.Config.IntervalSec) * 1000;
                for (int i = 0; i < ms / 100 && Running; i++) Thread.Sleep(100);
            }
        }

        void Once()
        {
            string key = KeyOrFetch();
            var errs = new List<string>();

            var metrics = Get(mod.Config.StrataUrl + "/metrics", key);
            var status = Get(mod.Config.StrataUrl + "/status", key);

            Dictionary<string, object> session = null;
            try
            {
                var oc = Get(mod.Config.OpenCodeUrl + "/api/session?limit=1", null);
                var list = AsList(oc["data"]);
                if (list != null && list.Count > 0) session = list[0] as Dictionary<string, object>;
                else errs.Add("OpenCode hat keine Sitzung");
            }
            catch (Exception e) { errs.Add("OpenCode: " + Short(e.Message)); }

            var eng = Sub(metrics, "engine");
            var live = Sub(metrics, "live");
            var act = Sub(metrics, "activity");
            var tot = Sub(metrics, "totals");
            var hw = Sub(metrics, "hardware");
            var hst = Sub(metrics, "hardware_static");

            var strata = new Dictionary<string, object>
            {
                { "url", mod.Config.StrataUrl },
                { "model", Json.Str(eng, "model") },
                { "up", true },
                { "busy", IsTrue(status, "busy") },
                { "state", Json.Str(live, "state") },
                { "phase", Json.Str(status, "phase") ?? Json.Str(live, "phase") },
                { "tool", Json.Str(status, "tool") },
                { "queued", NumL(status, "queued", NumL(live, "queued", 0)) },
                { "tok_s", NumD(live, "tok_s", 0) },
                { "tok_s_mean", NumD(live, "tok_s_mean", 0) },
                { "prefill_tok_s_mean", NumD(live, "prefill_tok_s_mean", 0) },
                { "elapsed_s", NumD(live, "elapsed_s", 0) },
                { "prompt_tokens", NumL(live, "prompt_tokens", 0) },
                { "generated", NumL(live, "generated", 0) },
                { "reused", NumL(live, "reused", 0) },
                { "max_tokens", NumL(live, "max_tokens", 0) },
                { "context", NumL(eng, "context", 0) },
                { "requests", NumL(act, "requests", NumL(metrics, "requests_kept", 0)) }
            };
            double ctx = NumD(eng, "context", 0);
            strata["context_pct"] = ctx > 0 ? Math.Round(NumD(live, "prompt_tokens", 0) * 100.0 / ctx, 1) : 0;

            var totals = new Dictionary<string, object>
            {
                { "requests", NumL(tot, "requests", 0) },
                { "prompt_tokens", NumL(tot, "prompt_tokens", 0) },
                { "output_tokens", NumL(tot, "output_tokens", 0) },
                { "reused", NumL(tot, "reused", 0) },
                { "hit_pct", NumD(tot, "prompt_tokens", 0) > 0 ? Math.Round(NumD(tot, "reused", 0) * 100.0 / NumD(tot, "prompt_tokens", 1), 1) : 0 }
            };

            var sess = new Dictionary<string, object> { { "found", session != null } };
            if (session != null)
            {
                var tk = Sub(session, "tokens");
                var cache = Sub(tk, "cache");
                var time = Sub(session, "time");
                long input = NumL(tk, "input", 0), output = NumL(tk, "output", 0), reasoning = NumL(tk, "reasoning", 0), read = NumL(cache, "read", 0);
                sess["id"] = Json.Str(session, "id");
                sess["title"] = Json.Str(session, "title");
                sess["model"] = Json.Str(Sub(session, "model"), "id");
                sess["input"] = input;
                sess["output"] = output;
                sess["reasoning"] = reasoning;
                sess["cache_read"] = read;
                sess["total"] = input + output + reasoning;
                sess["updated_at"] = NumD(time, "updated", 0);
            }

            var hard = new Dictionary<string, object>
            {
                { "gpu_name", Json.Str(hst, "gpu_name") },
                { "gpu_util", NumD(hw, "gpu_util", 0) },
                { "gpu_temp", NumD(hw, "gpu_temp", 0) },
                { "gpu_power_w", NumD(hw, "gpu_power", 0) },
                { "cpu_pct", NumD(hw, "cpu", 0) },
                { "ram_used_gib", Math.Round(NumD(hw, "ram_used", 0) / 1073741824.0, 1) },
                { "ram_total_gib", Math.Round(NumD(hw, "ram_total", 0) / 1073741824.0, 1) }
            };

            var spark = new List<double>();
            var hist = Sub(metrics, "history");
            var arr = hist != null ? AsList(hist["tok_s"]) : null;
            if (arr != null)
            {
                for (int i = Math.Max(0, arr.Count - 40); i < arr.Count; i++)
                {
                    double v = 0;
                    if (arr[i] != null) double.TryParse(Convert.ToString(arr[i], CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out v);
                    spark.Add(Math.Round(v, 1));
                }
            }

            lock (lk)
            {
                rev++;
                LastData = DateTime.UtcNow;
                Model = (string)strata["model"];
                SessionTitle = Json.Str(sess, "title") ?? "";
                LastTokS = (double)strata["tok_s"];
                fails = 0;
                Error = errs.Count > 0 ? string.Join("; ", errs.ToArray()) : null;
                if (!string.IsNullOrEmpty(Error) && Error != lastLogged) { lastLogged = Error; mod.Host.Log("Strata Monitor: " + Error); }
                var snap = new Dictionary<string, object>
                {
                    { "ok", true },
                    { "rev", rev },
                    { "error", Error },
                    { "strata", strata },
                    { "total", totals },
                    { "session", sess },
                    { "hardware", hard },
                    { "spark", spark },
                    { "settings", new Dictionary<string, object>
                        { { "session", mod.Config.ShowSession }, { "hardware", mod.Config.ShowHardware }, { "sparkline", mod.Config.ShowSparkline } } }
                };
                snapshotJson = Json.Write(snap);
            }
            mod.Host.StatusChanged();
        }

        // ------------------------------------------------------------ API-Key
        string KeyOrFetch()
        {
            if (!string.IsNullOrEmpty(mod.Config.ApiKey)) return mod.Config.ApiKey;
            if ((DateTime.UtcNow - lastKeyTry).TotalSeconds < 60) return Key;
            lastKeyTry = DateTime.UtcNow;
            try
            {
                var n = Get(mod.Config.ControlUrl + "/api/network", null);
                string k = Json.Str(n, "key");
                if (!string.IsNullOrEmpty(k)) Key = k;
            }
            catch (Exception e) { throw new Exception("Control-Center (" + mod.Config.ControlUrl + "): " + Short(e.Message)); }
            return Key;
        }

        // ------------------------------------------------------------ HTTP
        Dictionary<string, object> Get(string url, string key)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Timeout = 6000;
            req.ReadWriteTimeout = 6000;
            req.UserAgent = "Ascandir Xeneon Toolsuite Strata Monitor";
            if (!string.IsNullOrEmpty(key)) req.Headers["Authorization"] = "Bearer " + key;
            try
            {
                using (var res = (HttpWebResponse)req.GetResponse())
                using (var r = new StreamReader(res.GetResponseStream(), Encoding.UTF8))
                    return Json.ReadObj(r.ReadToEnd());
            }
            catch (WebException e)
            {
                if (e.Response != null && ((HttpWebResponse)e.Response).StatusCode == HttpStatusCode.Unauthorized)
                    throw new Exception("401 – API-Key fehlt oder ist falsch");
                throw;
            }
        }

        void Report(string msg)
        {
            lock (lk)
            {
                Error = msg;
                fails++;
                if (fails == 1) mod.Host.Log("Strata Monitor: " + msg);
            }
        }

        static string Short(string s)
        {
            if (string.IsNullOrEmpty(s)) return "Fehler";
            int i = s.IndexOf('\n');
            return i > 0 ? s.Substring(0, i) : s;
        }

        // ------------------------------------------------------------ JSON-Hilfen
        static List<object> AsList(object o)
        {
            if (o is List<object>) return (List<object>)o;
            if (o is object[]) return new List<object>((object[])o);
            return null;
        }

        static Dictionary<string, object> Sub(Dictionary<string, object> d, string k)
        {
            object v; return d != null && d.TryGetValue(k, out v) ? v as Dictionary<string, object> : null;
        }

        static double NumD(Dictionary<string, object> d, string k, double def = 0)
        {
            object v; return d != null && d.TryGetValue(k, out v) && v != null ? ToNum(v, def) : def;
        }

        static long NumL(Dictionary<string, object> d, string k, long def = 0)
        {
            object v; return d != null && d.TryGetValue(k, out v) && v != null ? (long)Math.Round(ToNum(v, def)) : def;
        }

        static bool IsTrue(Dictionary<string, object> d, string k)
        {
            object v;
            if (d == null || !d.TryGetValue(k, out v) || v == null) return false;
            if (v is bool) return (bool)v;
            try { return Convert.ToDouble(v, CultureInfo.InvariantCulture) > 0; } catch { return false; }
        }

        static double ToNum(object v, double def)
        {
            try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); }
            catch { return def; }
        }
    }
}
