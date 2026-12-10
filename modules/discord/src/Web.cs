// Discord Sidekick – lokaler Webserver (http://localhost:47820) für das iCUE-Widget.
//   GET  /state?v=N        Gesamtzustand (oder {"same":true}, wenn unverändert)
//   GET  /guild?id=G       Kanäle eines Servers samt Personen in Sprachkanälen
//   GET  /chat?id=C&v=N    Nachrichten eines Kanals
//   POST /action           {"do":"join|leave|open|mute|deaf|…", …}
//   GET  /img?u=URL        Bilder von Discord (Avatare, Server-Icons, Anhänge), zwischengespeichert
//   GET  /widget/…         Widget-Vorschau im Browser (direkt aus der .icuewidget-Datei)
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace DiscordSidekick
{
    public class Web
    {
        public const int Port = 47820;
        public const string WidgetFile = "Discord Sidekick.icuewidget";
        readonly Sidekick sk;
        readonly HttpListener listener = new HttpListener();
        readonly string imgDir, moduleDir;
        readonly Action<string> log;
        public string Error;

        public Web(Sidekick sk, string moduleDir, string dataDir, Action<string> log)
        {
            this.sk = sk;
            this.moduleDir = moduleDir;
            this.log = log;
            imgDir = Path.Combine(dataDir, "bilder");
            Directory.CreateDirectory(imgDir);
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            ServicePointManager.DefaultConnectionLimit = 8;
        }

        public bool Start()
        {
            try
            {
                listener.Prefixes.Add("http://localhost:" + Port + "/");
                listener.Start();
                listener.BeginGetContext(OnContext, null);
                CleanImages();
                return true;
            }
            catch (Exception e)
            {
                Error = e.Message;
                log("Webserver startet nicht: " + e.Message);
                return false;
            }
        }

        public void Stop() { try { listener.Stop(); listener.Close(); } catch { } }

        void OnContext(IAsyncResult ar)
        {
            HttpListenerContext ctx;
            try { ctx = listener.EndGetContext(ar); } catch { return; }
            try { listener.BeginGetContext(OnContext, null); } catch { }
            try { Handle(ctx); }
            catch (Exception e)
            {
                log("Anfrage-Fehler " + ctx.Request.Url.AbsolutePath + ": " + e.Message);
                try { ctx.Response.StatusCode = 500; ctx.Response.Close(); } catch { }
            }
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
                res.Headers["Cache-Control"] = cache;
                res.ContentLength64 = body.Length;
                if (body.Length > 0) res.OutputStream.Write(body, 0, body.Length);
            }
            catch { }
            finally { try { res.OutputStream.Close(); } catch { } }
        }

        static void Text(HttpListenerContext ctx, string text, int status = 200)
        { Send(ctx, Encoding.UTF8.GetBytes(text), "application/json; charset=utf-8", status); }

        static readonly Dictionary<string, string> Mime = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            {".html","text/html; charset=utf-8"},{".js","application/javascript; charset=utf-8"},{".css","text/css; charset=utf-8"},
            {".json","application/json; charset=utf-8"},{".png","image/png"},{".jpg","image/jpeg"},{".webp","image/webp"},
            {".svg","image/svg+xml"},{".gif","image/gif"},{".ico","image/x-icon"}
        };

        void Handle(HttpListenerContext ctx)
        {
            var req = ctx.Request;
            string path = Uri.UnescapeDataString(req.Url.AbsolutePath);
            if (req.HttpMethod == "OPTIONS") { Send(ctx, new byte[0], "text/plain", 204); return; }
            long v;
            switch (path)
            {
                case "/state":
                    long.TryParse(req.QueryString["v"], out v);
                    Text(ctx, sk.StateJson(v)); return;
                case "/guild":
                    Text(ctx, sk.GuildJson(req.QueryString["id"] ?? "")); return;
                case "/chat":
                    if (!long.TryParse(req.QueryString["v"], out v)) v = -1;
                    Text(ctx, sk.ChatJson(req.QueryString["id"] ?? "", v)); return;
                case "/action":
                    {
                        string body;
                        using (var r = new StreamReader(req.InputStream, Encoding.UTF8)) body = r.ReadToEnd();
                        var a = Json.Parse(body);
                        Text(ctx, a == null ? "{\"ok\":false,\"error\":\"ungültig\"}" : sk.Action(a));
                        return;
                    }
                case "/plugin/push":
                    Text(ctx, sk.PluginPush(Body(req))); return;
                case "/plugin/result":
                    sk.PluginResult(Body(req)); Text(ctx, "{\"ok\":true}"); return;
                case "/plugin":
                    {
                        long sv, lv;
                        if (!long.TryParse(req.QueryString["sv"], out sv)) sv = -1;
                        if (!long.TryParse(req.QueryString["lv"], out lv)) lv = -1;
                        Text(ctx, sk.PluginJson(sv, lv)); return;
                    }
                case "/img":
                    Image(ctx, req.QueryString["u"]); return;
                case "/":
                    ctx.Response.Redirect("/widget/index.html"); ctx.Response.Close(); return;
            }
            if (path.StartsWith("/widget/")) { WidgetFileOut(ctx, path.Substring(8)); return; }
            Text(ctx, "{\"error\":\"not found\"}", 404);
        }

        static string Body(HttpListenerRequest req)
        {
            using (var r = new StreamReader(req.InputStream, Encoding.UTF8)) return r.ReadToEnd();
        }

        // ------------------------------------------------ Widget-Vorschau

        void WidgetFileOut(HttpListenerContext ctx, string rel)
        {
            string zip = Path.Combine(moduleDir, WidgetFile);
            if (rel == "") rel = "index.html";
            try
            {
                using (var z = ZipFile.OpenRead(zip))
                {
                    var e = z.GetEntry(rel.Replace('\\', '/'));
                    if (e == null) { Text(ctx, "{\"error\":\"not found\"}", 404); return; }
                    using (var s = e.Open())
                    using (var ms = new MemoryStream())
                    {
                        s.CopyTo(ms);
                        string type; if (!Mime.TryGetValue(Path.GetExtension(rel), out type)) type = "application/octet-stream";
                        Send(ctx, ms.ToArray(), type);
                    }
                }
            }
            catch (Exception ex) { Text(ctx, Json.Write(new Dictionary<string, object> { { "error", ex.Message } }), 500); }
        }

        // ------------------------------------------------ Bilder von Discord

        static bool AllowedHost(Uri u)
        {
            if (u.Scheme != "https") return false;
            string h = u.Host.ToLowerInvariant();
            return h == "cdn.discordapp.com" || h == "media.discordapp.net" || h.EndsWith(".discordapp.net") || h.EndsWith(".discordapp.com");
        }

        void Image(HttpListenerContext ctx, string url)
        {
            Uri u;
            if (string.IsNullOrEmpty(url) || !Uri.TryCreate(url, UriKind.Absolute, out u) || !AllowedHost(u)) { Text(ctx, "{\"error\":\"bad url\"}", 400); return; }
            // Anhänge haben wechselnde Signatur-Parameter – für den Dateinamen nur Pfad + size verwenden
            string key = u.Host + u.AbsolutePath + (u.Query.Contains("size=") ? "?" + u.Query : "");
            string name;
            using (var sha = SHA1.Create()) name = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(key))).Replace("-", "").ToLowerInvariant();
            string file = Path.Combine(imgDir, name);
            bool avatar = u.AbsolutePath.StartsWith("/avatars/") || u.AbsolutePath.StartsWith("/embed/") || u.AbsolutePath.StartsWith("/icons/");
            if (File.Exists(file) && (!avatar || (DateTime.UtcNow - File.GetLastWriteTimeUtc(file)).TotalDays < 3))
            {
                Send(ctx, File.ReadAllBytes(file), TypeOf(file), 200, "max-age=3600");
                return;
            }
            try
            {
                var req = (HttpWebRequest)WebRequest.Create(u);
                req.UserAgent = "AscandirXeneonToolsuite-DiscordSidekick/1.0";
                req.Timeout = 10000;
                using (var res = (HttpWebResponse)req.GetResponse())
                using (var s = res.GetResponseStream())
                using (var ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    if (ms.Length > 8 * 1024 * 1024) { Text(ctx, "{\"error\":\"zu groß\"}", 413); return; }
                    var bytes = ms.ToArray();
                    string type = res.ContentType ?? "image/png";
                    try { File.WriteAllBytes(file, bytes); File.WriteAllText(file + ".type", type); } catch { }
                    Send(ctx, bytes, type, 200, "max-age=3600");
                }
            }
            catch (Exception)
            {
                if (File.Exists(file)) { Send(ctx, File.ReadAllBytes(file), TypeOf(file), 200, "max-age=60"); return; }
                Text(ctx, "{\"error\":\"nicht geladen\"}", 502);
            }
        }

        static string TypeOf(string file)
        {
            try { return File.ReadAllText(file + ".type"); } catch { return "image/png"; }
        }

        /// <summary>Bilder-Zwischenspeicher klein halten (älter als 14 Tage löschen).</summary>
        void CleanImages()
        {
            try
            {
                foreach (var f in Directory.GetFiles(imgDir))
                    if ((DateTime.UtcNow - File.GetLastWriteTimeUtc(f)).TotalDays > 14) File.Delete(f);
            }
            catch { }
        }
    }
}
