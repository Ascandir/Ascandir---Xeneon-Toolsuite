// YouTube Music (Xeneon Toolsuite) – lokaler Webserver (localhost:47801) für das iCUE-Widget
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Ascandir.YouTubeMusic
{
    public class Server
    {
        readonly YtmModule mod;
        readonly HttpListener listener = new HttpListener();
        readonly string imgDir, widgetDir;
        public string Error;
        public bool Running;
        public DateTime LastWidgetContact = DateTime.MinValue;

        public Server(YtmModule mod)
        {
            this.mod = mod;
            imgDir = Path.Combine(mod.Host.DataDir, "cache", "bilder");
            widgetDir = Path.Combine(mod.Host.ModuleDir, "widget");
            Directory.CreateDirectory(imgDir);
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            ServicePointManager.DefaultConnectionLimit = 12;
            ThreadPool.QueueUserWorkItem(_ => PruneCache());
        }

        public int Port { get { return mod.Config.Port; } }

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

        public void Stop() { Running = false; try { listener.Stop(); listener.Close(); } catch { } }

        void OnContext(IAsyncResult ar)
        {
            HttpListenerContext ctx;
            try { ctx = listener.EndGetContext(ar); } catch { return; }
            try { listener.BeginGetContext(OnContext, null); } catch { }
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { Handle(ctx); }
                catch (Exception e)
                {
                    try { SendJson(ctx, new Dictionary<string, object> { { "ok", false }, { "error", e.Message } }, 500); } catch { }
                }
            });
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

        static void SendJson(HttpListenerContext ctx, object o, int status = 200)
        {
            Send(ctx, Encoding.UTF8.GetBytes(Json.Write(o)), "application/json; charset=utf-8", status);
        }

        static void SendRaw(HttpListenerContext ctx, string json)
        {
            Send(ctx, Encoding.UTF8.GetBytes(json), "application/json; charset=utf-8");
        }

        static Dictionary<string, object> Body(HttpListenerContext ctx)
        {
            if (!ctx.Request.HasEntityBody) return new Dictionary<string, object>();
            using (var r = new StreamReader(ctx.Request.InputStream, Encoding.UTF8))
            {
                string s = r.ReadToEnd();
                return string.IsNullOrWhiteSpace(s) ? new Dictionary<string, object>() : Json.ReadObj(s);
            }
        }

        // ------------------------------------------------------------ Routen
        void Handle(HttpListenerContext ctx)
        {
            var req = ctx.Request;
            if (req.HttpMethod == "OPTIONS") { Send(ctx, new byte[0], "text/plain"); return; }
            string path = req.Url.AbsolutePath;
            var q = req.QueryString;

            if (path.StartsWith("/api/")) LastWidgetContact = DateTime.UtcNow;

            switch (path)
            {
                case "/api/state":
                    {
                        var p = mod.Player;
                        string phase = p == null ? (mod.Running ? "startet" : "aus") : p.Phase;
                        var sb = new StringBuilder("{\"ok\":true,\"phase\":");
                        sb.Append(Json.Write(phase));
                        sb.Append(",\"runtimeMissing\":").Append(p != null && p.RuntimeMissing ? "true" : "false");
                        sb.Append(",\"quality\":").Append(Json.Write(mod.Config.Quality));
                        sb.Append(",\"version\":").Append(Json.Write(mod.Host.Version));
                        sb.Append(",\"state\":").Append(p != null ? p.StateJson : "{}");
                        sb.Append("}");
                        if (p == null && mod.Running) mod.EnsurePlayer();
                        SendRaw(ctx, sb.ToString());
                        return;
                    }
                case "/api/cmd":
                    {
                        var b = Body(ctx);
                        var args = new Dictionary<string, object> { { "name", Json.Str(b, "name") } };
                        if (b.ContainsKey("value")) args["value"] = b["value"];
                        Reply(ctx, () => Player().Call("cmd", args));
                        return;
                    }
                case "/api/play":
                    {
                        var b = Body(ctx);
                        Reply(ctx, () => Player().Call("play", new Dictionary<string, object> { { "endpoint", b.ContainsKey("endpoint") ? b["endpoint"] : null } }));
                        return;
                    }
                case "/api/browse":
                    {
                        var args = new Dictionary<string, object> { { "browseId", q["id"] ?? "FEmusic_home" } };
                        if (!string.IsNullOrEmpty(q["params"])) args["params"] = q["params"];
                        Reply(ctx, () => Player().Call("browse", args, 30000));
                        return;
                    }
                case "/api/cont":
                    Reply(ctx, () => Player().Call("cont", new Dictionary<string, object> { { "token", q["token"] ?? "" } }, 30000));
                    return;
                case "/api/search":
                    {
                        var args = new Dictionary<string, object> { { "query", q["q"] ?? "" } };
                        if (!string.IsNullOrEmpty(q["params"])) args["params"] = q["params"];
                        Reply(ctx, () => Player().Call("search", args, 30000));
                        return;
                    }
                case "/api/suggest":
                    Reply(ctx, () => Player().Call("suggest", new Dictionary<string, object> { { "query", q["q"] ?? "" } }, 8000));
                    return;
                case "/api/queue":
                    Reply(ctx, () => Player().Call("queue", null));
                    return;
                case "/api/playQueue":
                    {
                        var b = Body(ctx);
                        Reply(ctx, () => Player().Call("playQueue", new Dictionary<string, object> { { "index", b.ContainsKey("index") ? b["index"] : 0 } }));
                        return;
                    }
                case "/api/show":
                    {
                        string what = Json.Str(Body(ctx), "page");
                        mod.Host.RunOnUi(() => { mod.EnsurePlayer(); if (mod.Player != null) { if (what == "login") mod.Player.Navigate(PlayerForm.LoginUrl); mod.Player.ShowWindow(); } });
                        SendJson(ctx, new Dictionary<string, object> { { "ok", true } });
                        return;
                    }
                case "/img":
                    Image(ctx, q["u"]);
                    return;
            }

            if (path == "/" || path == "/widget" || path == "/widget/") { ctx.Response.Redirect("/widget/index.html"); ctx.Response.Close(); return; }
            if (path.StartsWith("/widget/")) { StaticFile(ctx, path.Substring(8)); return; }
            Send(ctx, Encoding.UTF8.GetBytes("Nicht gefunden"), "text/plain; charset=utf-8", 404);
        }

        PlayerForm Player()
        {
            var p = mod.Player;
            if (p == null) { mod.EnsurePlayer(); throw new Exception("Player startet gerade"); }
            return p;
        }

        static void Reply(HttpListenerContext ctx, Func<object> f)
        {
            try { SendJson(ctx, new Dictionary<string, object> { { "ok", true }, { "data", f() } }); }
            catch (Exception e) { SendJson(ctx, new Dictionary<string, object> { { "ok", false }, { "error", e.Message } }); }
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

        // ------------------------------------------------------------ Bilder (Cover) zwischenspeichern
        static bool AllowedImageHost(string host)
        {
            host = host.ToLowerInvariant();
            return host.EndsWith(".googleusercontent.com") || host.EndsWith(".ytimg.com") || host.EndsWith(".ggpht.com") || host == "i.ytimg.com";
        }

        void Image(HttpListenerContext ctx, string url)
        {
            Uri u;
            if (string.IsNullOrEmpty(url) || !Uri.TryCreate(url, UriKind.Absolute, out u) || u.Scheme != "https" || !AllowedImageHost(u.Host))
            {
                Send(ctx, new byte[0], "text/plain", 400);
                return;
            }
            string file;
            using (var sha = SHA1.Create())
                file = Path.Combine(imgDir, BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(url))).Replace("-", "").ToLowerInvariant());
            byte[] data = null;
            string type = "image/jpeg";
            if (File.Exists(file))
            {
                try { data = File.ReadAllBytes(file); File.SetLastAccessTimeUtc(file, DateTime.UtcNow); } catch { }
            }
            if (data == null)
            {
                try
                {
                    var req = (HttpWebRequest)WebRequest.Create(u);
                    req.Timeout = 10000;
                    req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64)";
                    using (var res = (HttpWebResponse)req.GetResponse())
                    using (var s = res.GetResponseStream())
                    using (var ms = new MemoryStream())
                    {
                        s.CopyTo(ms);
                        data = ms.ToArray();
                        if (!string.IsNullOrEmpty(res.ContentType)) type = res.ContentType;
                    }
                    try { File.WriteAllBytes(file, data); } catch { }
                }
                catch
                {
                    Send(ctx, new byte[0], "text/plain", 502);
                    return;
                }
            }
            if (data.Length > 8 && data[0] == 0x89 && data[1] == 0x50) type = "image/png";
            else if (data.Length > 12 && data[8] == 'W' && data[9] == 'E' && data[10] == 'B' && data[11] == 'P') type = "image/webp";
            Send(ctx, data, type, 200, "max-age=86400");
        }

        void PruneCache()
        {
            try
            {
                var files = new DirectoryInfo(imgDir).GetFiles();
                if (files.Length <= 3000) return;
                Array.Sort(files, (a, b) => a.LastAccessTimeUtc.CompareTo(b.LastAccessTimeUtc));
                for (int i = 0; i < files.Length - 2000; i++) try { files[i].Delete(); } catch { }
            }
            catch { }
        }
    }
}
