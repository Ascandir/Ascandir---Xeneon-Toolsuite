// Strata Monitor (Xeneon Toolsuite) – lokaler Webserver (localhost:47810) für das iCUE-Widget.
//
// Das Widget liest hier die Zahlen ab: /api/data (Strata und OpenCode, vom Poller vorbereitet).
// /widget/ zeigt dieselbe Seite im Browser (Vorschau), damit man sieht, was iCUE anzeigt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

namespace Ascandir.StrataMonitor
{
    public class Server
    {
        readonly SmModule mod;
        readonly HttpListener listener = new HttpListener();
        readonly string widgetDir;
        readonly object lk = new object();

        public string Error;
        public bool Running;
        public DateTime lastWidget = DateTime.MinValue;
        long widgetRev;

        public Server(SmModule mod)
        {
            this.mod = mod;
            widgetDir = Path.Combine(mod.Host.ModuleDir, "widget");
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        }

        public int Port { get { return mod.Config.Port; } }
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
            try { listener.Stop(); listener.Close(); } catch { }
        }

        void OnContext(IAsyncResult ar)
        {
            HttpListenerContext ctx;
            try { ctx = listener.EndGetContext(ar); } catch { return; }
            try { listener.BeginGetContext(OnContext, null); } catch { }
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

        static void SendJson(HttpListenerContext ctx, object o, int status = 200)
        {
            Send(ctx, Encoding.UTF8.GetBytes(Json.Write(o)), "application/json; charset=utf-8", status);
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
                case "/api/data":
                    {
                        lock (lk) lastWidget = DateTime.UtcNow;
                        var p = mod.Poller;
                        long known; long.TryParse(q["rev"], out known);
                        int wait = IntQ(q["wait"], 0, 20) * 1000;
                        string json = p == null ? "{}" : p.SnapshotJson;
                        long r = p == null ? 0 : p.Rev;
                        // Kurz warten, bis neue Zahlen da sind (Widget pollt sonst doppelt)
                        var until = DateTime.UtcNow.AddMilliseconds(wait);
                        while (p != null && p.Running && r == known && r != 0 && DateTime.UtcNow < until)
                        {
                            json = p.SnapshotJson; r = p.Rev;
                            if (r != known) break;
                            Thread.Sleep(150);
                        }
                        lock (lk)
                        {
                            lastWidget = DateTime.UtcNow;
                            widgetRev = r;
                            SendRaw(ctx, json);
                        }
                        return;
                    }
                case "/api/info":
                    {
                        var p = mod.Poller;
                        SendJson(ctx, new Dictionary<string, object>
                        {
                            { "ok", true },
                            { "port", Port },
                            { "strata", mod.Config.StrataUrl },
                            { "control", mod.Config.ControlUrl },
                            { "opencode", mod.Config.OpenCodeUrl },
                            { "interval", mod.Config.IntervalSec },
                            { "hasKey", p != null && (p.Key != null && p.Key.Length > 0) },
                            { "error", p != null ? p.Error : null },
                            { "widget", WidgetConnected }
                        });
                        return;
                    }
                case "/api/cmd":
                    {
                        var body = Json.ReadObj(BodyText(ctx));
                        string type = Json.Str(body, "type");
                        string action = Json.Str(body, "action");
                        if (type != "strata" || (action != "start" && action != "stop"))
                        {
                            SendJson(ctx, new Dictionary<string, object> { { "ok", false }, { "error", "Befehl muss 'start' oder 'stop' sein" } }, 400);
                            return;
                        }
                        var p = mod.Poller;
                        if (p == null) { SendJson(ctx, new Dictionary<string, object> { { "ok", false }, { "error", "Poller läuft nicht" } }, 500); return; }
                        Dictionary<string, object> res;
                        try { res = p.Cmd(action); }
                        catch (Exception e) { SendJson(ctx, new Dictionary<string, object> { { "ok", false }, { "error", e.Message } }, 500); return; }
                        string msg = action == "start" ? "Strata startet" : "Strata wird beendet";
                        if (res != null && !string.IsNullOrEmpty(Json.Str(res, "error"))) msg = Json.Str(res, "error");
                        mod.Host.Log("Strata Monitor: " + msg);
                        lock (lk) lastWidget = DateTime.UtcNow;
                        SendJson(ctx, new Dictionary<string, object> { { "ok", true }, { "message", msg } });
                        return;
                    }
            }

            if (path == "/" || path == "/widget" || path == "/widget/") { ctx.Response.Redirect("/widget/index.html"); ctx.Response.Close(); return; }
            if (path.StartsWith("/widget/")) { StaticFile(ctx, path.Substring(8)); return; }
            Send(ctx, Encoding.UTF8.GetBytes("Nicht gefunden"), "text/plain; charset=utf-8", 404);
        }

        static void SendRaw(HttpListenerContext ctx, string json)
        {
            Send(ctx, Encoding.UTF8.GetBytes(string.IsNullOrEmpty(json) ? "{}" : json), "application/json; charset=utf-8");
        }

        // ------------------------------------------------------------ Widget-Dateien (Vorschau)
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
    }
}

