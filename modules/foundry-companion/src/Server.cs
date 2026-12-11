// FoundryVTT Companion (Xeneon Toolsuite) – lokaler Webserver (localhost:47803)
//
// Zwei Seiten sprechen hier miteinander:
//   Foundry (Modul „Ascandir - FoundryVTT Companion“ im Browser) schickt den Charakter (/foundry/state)
//   und holt per Long-Poll Befehle ab (/foundry/poll), die Antworten kommen über /foundry/result.
//   Das iCUE-Widget liest den Charakter (/api/state) und schickt Befehle (/api/cmd), z. B. würfeln oder
//   eine Beschreibung holen. Bilder (/img) holt Foundry selbst, weil der Server hinter dem Cloudflare-Login liegt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Ascandir.FoundryCompanion
{
    public class Server
    {
        readonly FcModule mod;
        readonly HttpListener listener = new HttpListener();
        readonly string imgDir, widgetDir;
        public string Error;
        public bool Running;

        // ---- gemeinsamer Zustand (alles unter lk)
        readonly object lk = new object();
        string stateJson;
        long rev;
        DateTime lastFoundry = DateTime.MinValue, lastWidget = DateTime.MinValue, stateTime = DateTime.MinValue;
        readonly List<Cmd> queue = new List<Cmd>();
        readonly Dictionary<string, Cmd> inflight = new Dictionary<string, Cmd>();
        readonly Dictionary<string, Pending> pending = new Dictionary<string, Pending>();
        public string World = "", User = "", Character = "";

        class Cmd { public Dictionary<string, object> Data; public DateTime Time; public DateTime Sent; public string Id; }
        class Pending { public readonly ManualResetEventSlim Done = new ManualResetEventSlim(false); public string Result; }

        public Server(FcModule mod)
        {
            this.mod = mod;
            imgDir = Path.Combine(mod.Host.DataDir, "cache", "bilder");
            widgetDir = Path.Combine(mod.Host.ModuleDir, "widget");
            Directory.CreateDirectory(imgDir);
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            ThreadPool.QueueUserWorkItem(_ => PruneCache());
        }

        public int Port { get { return mod.Config.Port; } }

        /// <summary>Foundry hat sich in den letzten 40 s gemeldet (Long-Poll läuft alle 25 s neu).</summary>
        public bool FoundryConnected { get { return (DateTime.UtcNow - lastFoundry).TotalSeconds < 40; } }
        public bool WidgetConnected { get { return (DateTime.UtcNow - lastWidget).TotalSeconds < 30; } }

        public bool Start()
        {
            try
            {
                listener.Prefixes.Add("http://localhost:" + Port + "/");
                listener.Start();
                listener.BeginGetContext(OnContext, null);
                Running = true;
                Error = null;
                return true;
            }
            catch (Exception e)
            {
                Error = e.Message;
                mod.Host.Log("Webserver startet nicht (Port " + Port + "): " + e.Message);
                return false;
            }
        }

        public void Stop()
        {
            Running = false;
            lock (lk) Monitor.PulseAll(lk);
            try { listener.Stop(); listener.Close(); } catch { }
        }

        void OnContext(IAsyncResult ar)
        {
            HttpListenerContext ctx;
            try { ctx = listener.EndGetContext(ar); } catch { return; }
            try { listener.BeginGetContext(OnContext, null); } catch { }
            // Long-Polls blockieren: eigener Thread statt Threadpool, damit nichts anderes verhungert
            var th = new Thread(() =>
            {
                try { Handle(ctx); }
                catch (Exception e)
                {
                    try { SendJson(ctx, new Dictionary<string, object> { { "ok", false }, { "error", e.Message } }, 500); } catch { }
                }
            });
            th.IsBackground = true;
            th.Start();
        }

        // ------------------------------------------------------------ Antworten
        static void Send(HttpListenerContext ctx, byte[] body, string type, int status = 200, string cache = "no-store")
        {
            var res = ctx.Response;
            try
            {
                res.StatusCode = status;
                res.ContentType = type;
                res.Headers["Access-Control-Allow-Origin"] = "*";
                res.Headers["Access-Control-Allow-Headers"] = "Content-Type";
                res.Headers["Access-Control-Allow-Methods"] = "GET, POST, OPTIONS";
                res.Headers["Access-Control-Allow-Private-Network"] = "true";
                res.Headers["Cache-Control"] = cache;
                res.ContentLength64 = body.Length;
                res.OutputStream.Write(body, 0, body.Length);
            }
            catch { }
            finally { try { res.Close(); } catch { } }
        }

        /// <summary>Wie Send, meldet aber, ob die Antwort wirklich rausging.</summary>
        static bool TrySend(HttpListenerContext ctx, byte[] body)
        {
            var res = ctx.Response;
            try
            {
                res.StatusCode = 200;
                res.ContentType = "application/json; charset=utf-8";
                res.Headers["Access-Control-Allow-Origin"] = "*";
                res.Headers["Access-Control-Allow-Headers"] = "Content-Type";
                res.Headers["Access-Control-Allow-Methods"] = "GET, POST, OPTIONS";
                res.Headers["Access-Control-Allow-Private-Network"] = "true";
                res.Headers["Cache-Control"] = "no-store";
                res.ContentLength64 = body.Length;
                res.OutputStream.Write(body, 0, body.Length);
                res.OutputStream.Flush();
                res.Close();
                return true;
            }
            catch
            {
                try { res.Abort(); } catch { }
                return false;
            }
        }

        static void SendJson(HttpListenerContext ctx, object o, int status = 200)
        {
            Send(ctx, Encoding.UTF8.GetBytes(Json.Write(o)), "application/json; charset=utf-8", status);
        }

        static void SendRaw(HttpListenerContext ctx, string json)
        {
            Send(ctx, Encoding.UTF8.GetBytes(json), "application/json; charset=utf-8");
        }

        static string BodyText(HttpListenerContext ctx)
        {
            if (!ctx.Request.HasEntityBody) return "";
            using (var r = new StreamReader(ctx.Request.InputStream, Encoding.UTF8)) return r.ReadToEnd();
        }

        static int IntQ(string s, int def, int max)
        {
            int v; return int.TryParse(s, out v) ? Math.Max(0, Math.Min(v, max)) : def;
        }

        // ------------------------------------------------------------ Routen
        void Handle(HttpListenerContext ctx)
        {
            var req = ctx.Request;
            if (req.HttpMethod == "OPTIONS") { Send(ctx, new byte[0], "text/plain"); return; }
            string path = req.Url.AbsolutePath;
            var q = req.QueryString;

            switch (path)
            {
                // ---------------- Foundry
                case "/foundry/state":
                    SetState(BodyText(ctx));
                    SendJson(ctx, new Dictionary<string, object> { { "ok", true } });
                    return;
                case "/foundry/poll":
                    {
                        var cmds = WaitCommands(IntQ(q["wait"], 15, 15) * 1000);
                        // Ist die Verbindung inzwischen tot (Foundry neu geladen), Befehle nicht verlieren
                        if (!TrySend(ctx, Encoding.UTF8.GetBytes(Json.Write(new Dictionary<string, object> { { "ok", true }, { "commands", cmds } }))) && cmds.Count > 0)
                            Requeue(cmds);
                        return;
                    }
                case "/foundry/result":
                    {
                        string body = BodyText(ctx);
                        Complete(Json.Str(Json.ReadObj(body), "id"), body);
                        SendJson(ctx, new Dictionary<string, object> { { "ok", true } });
                        return;
                    }

                // ---------------- Widget
                case "/api/state":
                    {
                        long known; long.TryParse(q["rev"], out known);
                        WidgetState(ctx, known, IntQ(q["wait"], 0, 25) * 1000);
                        return;
                    }
                case "/api/cmd":
                    {
                        lock (lk) lastWidget = DateTime.UtcNow;
                        var cmd = Json.ReadObj(BodyText(ctx));
                        string type = Json.Str(cmd, "type");
                        int timeout = type == "describe" ? 15000 : 10000;
                        try { SendRaw(ctx, Execute(cmd, timeout)); }
                        catch (Exception e) { SendJson(ctx, new Dictionary<string, object> { { "ok", false }, { "error", e.Message } }); }
                        return;
                    }
                case "/img":
                    Image(ctx, q["p"]);
                    return;
            }

            if (path == "/" || path == "/widget" || path == "/widget/") { ctx.Response.Redirect("/widget/index.html"); ctx.Response.Close(); return; }
            if (path.StartsWith("/widget/")) { StaticFile(ctx, path.Substring(8)); return; }
            Send(ctx, Encoding.UTF8.GetBytes("Nicht gefunden"), "text/plain; charset=utf-8", 404);
        }

        // ------------------------------------------------------------ Zustand
        void SetState(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return;
            var o = Json.ReadObj(json);
            lock (lk)
            {
                stateJson = json;
                rev++;
                stateTime = DateTime.UtcNow;
                lastFoundry = DateTime.UtcNow;
                World = Json.Str(o, "world") ?? "";
                User = Json.Str(o, "user") ?? "";
                Character = Json.Str(o, "name") ?? "";
                Monitor.PulseAll(lk);
            }
            mod.Host.StatusChanged();
        }

        void WidgetState(HttpListenerContext ctx, long known, int waitMs)
        {
            string json; long r; bool foundry;
            lock (lk)
            {
                lastWidget = DateTime.UtcNow;
                var until = DateTime.UtcNow.AddMilliseconds(waitMs);
                bool wasConnected = FoundryConnected;
                // Warten, bis sich etwas ändert (neuer Stand oder Foundry verbindet/trennt sich)
                while (Running && known == rev && FoundryConnected == wasConnected)
                {
                    int left = (int)(until - DateTime.UtcNow).TotalMilliseconds;
                    if (left <= 0) break;
                    Monitor.Wait(lk, Math.Min(left, 2000));
                }
                json = stateJson; r = rev; foundry = FoundryConnected;
                lastWidget = DateTime.UtcNow;
            }
            var sb = new StringBuilder("{\"ok\":true,\"rev\":");
            sb.Append(r);
            sb.Append(",\"foundry\":").Append(foundry ? "true" : "false");
            sb.Append(",\"version\":").Append(Json.Write(mod.Host.Version));
            if (r == known && known != 0) sb.Append(",\"unchanged\":true");
            else sb.Append(",\"state\":").Append(string.IsNullOrEmpty(json) ? "null" : json);
            sb.Append("}");
            SendRaw(ctx, sb.ToString());
        }

        // ------------------------------------------------------------ Befehle an Foundry
        List<Dictionary<string, object>> WaitCommands(int waitMs)
        {
            lock (lk)
            {
                bool was = FoundryConnected;
                lastFoundry = DateTime.UtcNow;
                if (!was) { Monitor.PulseAll(lk); mod.Host.StatusChanged(); }
                var until = DateTime.UtcNow.AddMilliseconds(waitMs);
                while (Running)
                {
                    // Liegengebliebene Befehle (Foundry war weg) verwerfen
                    queue.RemoveAll(c => (DateTime.UtcNow - c.Time).TotalSeconds > 20);
                    // Unbeantwortete Befehle nach 3 s erneut schicken (z. B. an eine tote Verbindung gegangen)
                    foreach (var c in inflight.Values.ToList())
                    {
                        if (!pending.ContainsKey(c.Id)) { inflight.Remove(c.Id); continue; }
                        if ((DateTime.UtcNow - c.Sent).TotalSeconds > 3) { inflight.Remove(c.Id); queue.Add(c); }
                    }
                    if (queue.Count > 0) break;
                    int left = (int)(until - DateTime.UtcNow).TotalMilliseconds;
                    if (left <= 0) break;
                    Monitor.Wait(lk, Math.Min(left, 1000));
                    lastFoundry = DateTime.UtcNow;
                }
                var now = DateTime.UtcNow;
                foreach (var c in queue) { c.Sent = now; inflight[c.Id] = c; }
                var list = queue.Select(c => c.Data).ToList();
                queue.Clear();
                lastFoundry = DateTime.UtcNow;
                return list;
            }
        }

        void Requeue(List<Dictionary<string, object>> cmds)
        {
            lock (lk)
            {
                for (int i = cmds.Count - 1; i >= 0; i--)
                {
                    string cid = Json.Str(cmds[i], "id");
                    if (cid != null) inflight.Remove(cid);
                    queue.Insert(0, new Cmd { Data = cmds[i], Time = DateTime.UtcNow, Id = cid });
                }
                Monitor.PulseAll(lk);
            }
        }

        /// <summary>Befehl an Foundry geben und auf die Antwort warten. Gibt die Antwort als JSON zurück.</summary>
        public string Execute(Dictionary<string, object> cmd, int timeoutMs)
        {
            if (!FoundryConnected) throw new Exception("Foundry ist nicht verbunden");
            string id = Guid.NewGuid().ToString("N");
            cmd["id"] = id;
            var p = new Pending();
            lock (lk)
            {
                pending[id] = p;
                queue.Add(new Cmd { Data = cmd, Time = DateTime.UtcNow, Id = id });
                Monitor.PulseAll(lk);
            }
            bool done = p.Done.Wait(timeoutMs);
            lock (lk) { pending.Remove(id); inflight.Remove(id); }
            if (!done) throw new Exception(FoundryConnected ? "Foundry antwortet nicht" : "Foundry ist nicht verbunden");
            return p.Result;
        }

        void Complete(string id, string json)
        {
            if (string.IsNullOrEmpty(id)) return;
            lock (lk)
            {
                lastFoundry = DateTime.UtcNow;
                Pending p;
                inflight.Remove(id);
                if (pending.TryGetValue(id, out p)) { p.Result = json; p.Done.Set(); }
            }
        }

        // ------------------------------------------------------------ Widget-Vorschau
        static readonly Dictionary<string, string> Types = new Dictionary<string, string>
        {
            { ".html", "text/html; charset=utf-8" }, { ".js", "text/javascript; charset=utf-8" }, { ".css", "text/css; charset=utf-8" },
            { ".svg", "image/svg+xml" }, { ".png", "image/png" }, { ".json", "application/json; charset=utf-8" }
        };

        void StaticFile(HttpListenerContext ctx, string rel)
        {
            rel = Uri.UnescapeDataString(rel).Replace('/', Path.DirectorySeparatorChar);
            string full = Path.GetFullPath(Path.Combine(widgetDir, rel));
            if (!full.StartsWith(Path.GetFullPath(widgetDir), StringComparison.OrdinalIgnoreCase) || !File.Exists(full))
            {
                Send(ctx, Encoding.UTF8.GetBytes("Nicht gefunden"), "text/plain; charset=utf-8", 404);
                return;
            }
            string t;
            if (!Types.TryGetValue(Path.GetExtension(full).ToLowerInvariant(), out t)) t = "application/octet-stream";
            Send(ctx, File.ReadAllBytes(full), t);
        }

        // ------------------------------------------------------------ Bilder (Porträts, Symbole) zwischenspeichern
        static string Sniff(byte[] d)
        {
            if (d.Length > 8 && d[0] == 0x89 && d[1] == 0x50) return "image/png";
            if (d.Length > 12 && d[8] == 'W' && d[9] == 'E' && d[10] == 'B' && d[11] == 'P') return "image/webp";
            if (d.Length > 3 && d[0] == 0xFF && d[1] == 0xD8) return "image/jpeg";
            if (d.Length > 4 && d[0] == 'G' && d[1] == 'I' && d[2] == 'F') return "image/gif";
            string head = Encoding.UTF8.GetString(d, 0, Math.Min(d.Length, 300)).TrimStart();
            if (head.StartsWith("<svg") || head.StartsWith("<?xml")) return "image/svg+xml";
            return "application/octet-stream";
        }

        void Image(HttpListenerContext ctx, string path)
        {
            if (string.IsNullOrEmpty(path) || path.Length > 2000) { Send(ctx, new byte[0], "text/plain", 400); return; }
            string file;
            using (var sha = SHA1.Create())
                file = Path.Combine(imgDir, BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(path))).Replace("-", "").ToLowerInvariant());
            byte[] data = null;
            if (File.Exists(file))
            {
                try { data = File.ReadAllBytes(file); File.SetLastAccessTimeUtc(file, DateTime.UtcNow); } catch { }
            }
            if (data == null)
            {
                Uri u;
                // Öffentliche Bilder (z. B. von Plutonium/5etools) direkt laden
                if (Uri.TryCreate(path, UriKind.Absolute, out u) && (u.Scheme == "https" || u.Scheme == "http"))
                {
                    try
                    {
                        var req = (HttpWebRequest)WebRequest.Create(u);
                        req.Timeout = 10000;
                        req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64)";
                        using (var res = (HttpWebResponse)req.GetResponse())
                        using (var s = res.GetResponseStream())
                        using (var ms = new MemoryStream()) { s.CopyTo(ms); data = ms.ToArray(); }
                        if (Sniff(data) == "application/octet-stream") data = null; // z. B. Login-Seite statt Bild
                    }
                    catch { data = null; }
                }
                // Sonst (oder wenn das nicht ging): Foundry holt es
                if (data == null)
                {
                    try
                    {
                        var res = Json.ReadObj(Execute(new Dictionary<string, object> { { "type", "image" }, { "path", path } }, 15000));
                        var d = res.ContainsKey("data") ? res["data"] as Dictionary<string, object> : null;
                        string url = Json.Str(d, "dataUrl");
                        int comma = url == null ? -1 : url.IndexOf(',');
                        if (comma > 0 && url.Substring(0, comma).Contains(";base64")) data = Convert.FromBase64String(url.Substring(comma + 1));
                    }
                    catch { data = null; }
                }
                if (data == null || data.Length == 0) { Send(ctx, new byte[0], "text/plain", 404, "no-store"); return; }
                try { File.WriteAllBytes(file, data); } catch { }
            }
            Send(ctx, data, Sniff(data), 200, "max-age=86400");
        }

        public void ClearCache()
        {
            try { foreach (var f in new DirectoryInfo(imgDir).GetFiles()) try { f.Delete(); } catch { } } catch { }
        }

        void PruneCache()
        {
            try
            {
                var files = new DirectoryInfo(imgDir).GetFiles();
                if (files.Length <= 4000) return;
                Array.Sort(files, (a, b) => a.LastAccessTimeUtc.CompareTo(b.LastAccessTimeUtc));
                for (int i = 0; i < files.Length - 3000; i++) try { files[i].Delete(); } catch { }
            }
            catch { }
        }
    }
}
