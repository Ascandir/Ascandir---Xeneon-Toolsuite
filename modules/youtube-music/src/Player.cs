// YouTube Music (Xeneon Toolsuite) – Player-Fenster: music.youtube.com in WebView2 (Edge), mit eigenem Profil im Datenordner.
// Läuft unsichtbar im Hintergrund; zum Anmelden oder Nachsehen kann das Fenster geöffnet werden.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;

namespace Ascandir.YouTubeMusic
{
    public class PlayerForm : Form
    {
        public const string Home = "https://music.youtube.com/";
        public const string LoginUrl = "https://accounts.google.com/ServiceLogin?ltmpl=music&service=youtube&uilel=3&passive=true&continue=" +
            "https%3A%2F%2Fwww.youtube.com%2Fsignin%3Faction_handle_signin%3Dtrue%26app%3Ddesktop%26next%3Dhttps%253A%252F%252Fmusic.youtube.com%252F";
        const string FirefoxUa = "Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:146.0) Gecko/20100101 Firefox/146.0";

        readonly YtmModule mod;
        readonly Panel bar = new Panel();
        readonly Label lInfo = new Label();
        CoreWebView2Environment env;
        CoreWebView2Controller ctl;
        CoreWebView2 wv;
        string scriptId, defaultUa, lastKey;
        bool quitting;
        int seq;
        readonly ConcurrentDictionary<string, TaskCompletionSource<Dictionary<string, object>>> pending =
            new ConcurrentDictionary<string, TaskCompletionSource<Dictionary<string, object>>>();

        /// <summary>Letzter Wiedergabe-Status als JSON (vom Bridge-Skript).</summary>
        public volatile string StateJson = "{}";
        public DateTime StateTime = DateTime.MinValue;
        /// <summary>Kurzer Zustand für Widget und Einstellungsseite.</summary>
        public volatile string Phase = "startet";
        public volatile string Error;
        public volatile bool RuntimeMissing;
        public string BrowserVersion = "";
        public bool LoggedIn, Premium, Playing;
        public string Title = "", Artist = "", Codec = "";
        public event Action StateChanged;

        [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr LoadLibrary(string path);

        public PlayerForm(YtmModule mod)
        {
            this.mod = mod;
            Text = "YouTube Music – Ascandir Xeneon Toolsuite";
            Size = new Size(1240, 820);
            MinimumSize = new Size(640, 420);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(3, 3, 3);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            bar.Dock = DockStyle.Top;
            bar.Height = 38;
            bar.BackColor = Color.FromArgb(24, 24, 28);
            bar.Padding = new Padding(6, 5, 6, 5);
            var flow = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false, BackColor = Color.Transparent };
            flow.Controls.Add(BarButton("◀", "Zurück", () => { if (wv != null && wv.CanGoBack) wv.GoBack(); }));
            flow.Controls.Add(BarButton("Startseite", null, () => Navigate(Home)));
            flow.Controls.Add(BarButton("Neu laden", null, () => { if (wv != null) wv.Reload(); }));
            flow.Controls.Add(BarButton("Bei Google anmelden", null, () => Navigate(LoginUrl)));
            bar.Controls.Add(flow);
            lInfo.Dock = DockStyle.Fill;
            lInfo.ForeColor = Color.FromArgb(170, 170, 180);
            lInfo.TextAlign = ContentAlignment.MiddleRight;
            lInfo.Font = new Font("Segoe UI", 9f);
            lInfo.Text = "Fenster schließen = Musik läuft im Hintergrund weiter";
            bar.Controls.Add(lInfo);
            lInfo.BringToFront();
            Controls.Add(bar);
        }

        Button BarButton(string text, string tip, Action a)
        {
            var b = new Button
            {
                Text = text, AutoSize = true, FlatStyle = FlatStyle.Flat, ForeColor = Color.FromArgb(235, 235, 240),
                BackColor = Color.FromArgb(40, 40, 46), Font = new Font("Segoe UI", 9f), Margin = new Padding(0, 0, 6, 0), Height = 28, Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderColor = Color.FromArgb(60, 60, 68);
            b.Click += (s, e) => a();
            if (tip != null) new ToolTip().SetToolTip(b, tip);
            return b;
        }

        protected override bool ShowWithoutActivation { get { return !Visible; } }

        /// <summary>WebView2 starten (im UI-Thread aufrufen). Das Fenster bleibt dabei unsichtbar.</summary>
        public async void Boot()
        {
            try
            {
                Phase = "startet";
                CreateHandle();
                string dir = mod.Host.ModuleDir;
                string arch = Environment.Is64BitProcess ? "" : "x86";
                string loader = Path.Combine(dir, arch, "WebView2Loader.dll");
                if (File.Exists(loader)) LoadLibrary(loader);
                try { CoreWebView2Environment.SetLoaderDllFolderPath(Path.GetDirectoryName(loader)); } catch { }

                try { BrowserVersion = CoreWebView2Environment.GetAvailableBrowserVersionString(); }
                catch (Exception) { BrowserVersion = null; }
                if (string.IsNullOrEmpty(BrowserVersion))
                {
                    RuntimeMissing = true;
                    Fail("Microsoft Edge WebView2 Runtime fehlt");
                    return;
                }

                var opts = new CoreWebView2EnvironmentOptions(
                    "--autoplay-policy=no-user-gesture-required --disable-background-timer-throttling --disable-renderer-backgrounding " +
                    "--disable-backgrounding-occluded-windows --disable-features=CalculateNativeWinOcclusion,msSmartScreenProtection");
                opts.Language = "de-DE";
                string profile = Path.Combine(mod.Host.DataDir, "webview2");
                Directory.CreateDirectory(profile);
                env = await CoreWebView2Environment.CreateAsync(null, profile, opts);
                ctl = await env.CreateCoreWebView2ControllerAsync(Handle);
                ctl.DefaultBackgroundColor = Color.FromArgb(255, 3, 3, 3);
                ctl.IsVisible = true;
                LayoutWebView();
                wv = ctl.CoreWebView2;
                defaultUa = wv.Settings.UserAgent;
                wv.Settings.IsStatusBarEnabled = false;
                wv.Settings.AreDevToolsEnabled = true;
                wv.Settings.IsZoomControlEnabled = true;

                wv.WebMessageReceived += OnMessage;
                wv.NewWindowRequested += OnNewWindow;
                wv.NavigationCompleted += (s, e) => { if (!e.IsSuccess && Phase != "bereit") Phase = "Seite lädt nicht (" + e.WebErrorStatus + ")"; Fire(); };
                wv.SourceChanged += (s, e) => UpdateInfo();
                wv.DocumentTitleChanged += (s, e) => UpdateInfo();
                wv.AddWebResourceRequestedFilter("https://accounts.google.com/*", CoreWebView2WebResourceContext.All);
                wv.WebResourceRequested += OnRequest;
                ApplyLoginMode();
                await InstallScript();

                Phase = "lädt";
                Fire();
                wv.Navigate(Home);
            }
            catch (Exception e)
            {
                Fail(e.Message);
            }
        }

        void Fail(string msg)
        {
            Error = msg;
            Phase = "Fehler: " + msg;
            mod.Host.Log("Player: " + msg);
            Fire();
        }

        void Fire() { var h = StateChanged; if (h != null) try { h(); } catch { } }

        void UpdateInfo()
        {
            if (wv == null) return;
            string src = wv.Source ?? "";
            bool onGoogle = src.StartsWith("https://accounts.google.com", StringComparison.OrdinalIgnoreCase);
            lInfo.Text = onGoogle ? "Google-Anmeldung – danach geht es automatisch zurück zu YouTube Music"
                                  : (LoggedIn ? (Premium ? "Angemeldet (Premium)" : "Angemeldet") : "Nicht angemeldet") + "   ·   Fenster schließen = Musik läuft weiter";
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); LayoutWebView(); }

        void LayoutWebView()
        {
            if (ctl == null) return;
            var r = ClientRectangle;
            ctl.Bounds = new Rectangle(0, bar.Height, Math.Max(1, r.Width), Math.Max(1, r.Height - bar.Height));
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!quitting && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); return; }
            base.OnFormClosing(e);
        }

        public void Quit()
        {
            quitting = true;
            foreach (var p in pending.Values) p.TrySetException(new Exception("Player beendet"));
            try { if (ctl != null) ctl.Close(); } catch { }
            ctl = null; wv = null;
            Close();
        }

        public void ShowWindow()
        {
            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
        }

        public void Navigate(string url) { if (wv != null) wv.Navigate(url); }

        // ------------------------------------------------------------ Skripte und Anmeldung
        async Task InstallScript()
        {
            if (wv == null) return;
            if (scriptId != null) { try { wv.RemoveScriptToExecuteOnDocumentCreated(scriptId); } catch { } scriptId = null; }
            string bridge = File.ReadAllText(Path.Combine(mod.Host.ModuleDir, "bridge.js"), Encoding.UTF8);
            string cfg = "window.__ascCfg=" + Json.Write(new Dictionary<string, object> { { "quality", mod.Config.Quality } }) + ";\n";
            scriptId = await wv.AddScriptToExecuteOnDocumentCreatedAsync(cfg + BrandScript() + "\n" + bridge);
        }

        /// <summary>Entfernt die Kennung „WebView2“ aus navigator.userAgentData, damit Google die Anmeldung wie in Edge zulässt.</summary>
        string BrandScript()
        {
            if (mod.Config.LoginMode == "firefox")
                return "(function(){try{Object.defineProperty(Navigator.prototype,'userAgentData',{get:function(){return undefined;},configurable:true});}catch(e){}})();";
            return @"(function(){try{
  var u=navigator.userAgentData; if(!u) return;
  var fix=function(l){return (l||[]).filter(function(b){return !/webview/i.test(b.brand);});};
  var fake={brands:fix(u.brands),mobile:u.mobile,platform:u.platform,
    getHighEntropyValues:function(h){return u.getHighEntropyValues(h).then(function(r){if(r.brands)r.brands=fix(r.brands);if(r.fullVersionList)r.fullVersionList=fix(r.fullVersionList);return r;});},
    toJSON:function(){return {brands:fix(u.brands),mobile:u.mobile,platform:u.platform};}};
  Object.defineProperty(Navigator.prototype,'userAgentData',{get:function(){return fake;},configurable:true});
}catch(e){}})();";
        }

        void ApplyLoginMode()
        {
            if (wv == null) return;
            // Ausweich-Modus: komplett als Firefox ausgeben (YouTube Music läuft auch so)
            wv.Settings.UserAgent = mod.Config.LoginMode == "firefox" ? FirefoxUa : defaultUa;
        }

        void OnRequest(object sender, CoreWebView2WebResourceRequestedEventArgs e)
        {
            try
            {
                var h = e.Request.Headers;
                bool ff = mod.Config.LoginMode == "firefox";
                foreach (var name in new[] { "sec-ch-ua", "sec-ch-ua-full-version-list" })
                {
                    if (!h.Contains(name)) continue;
                    if (ff) { h.RemoveHeader(name); continue; }
                    h.SetHeader(name, StripWebView(h.GetHeader(name)));
                }
                if (ff)
                {
                    foreach (var name in new[] { "sec-ch-ua-mobile", "sec-ch-ua-platform", "sec-ch-ua-platform-version", "sec-ch-ua-arch", "sec-ch-ua-bitness", "sec-ch-ua-model", "sec-ch-ua-wow64", "sec-ch-ua-full-version" })
                        if (h.Contains(name)) h.RemoveHeader(name);
                }
            }
            catch { }
        }

        static string StripWebView(string v)
        {
            if (string.IsNullOrEmpty(v)) return v;
            var keep = new List<string>();
            foreach (var part in v.Split(','))
                if (part.IndexOf("WebView", StringComparison.OrdinalIgnoreCase) < 0) keep.Add(part.Trim());
            return string.Join(", ", keep.ToArray());
        }

        void OnNewWindow(object sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.Handled = true;
            string u = e.Uri ?? "";
            if (u.Contains("google.com") || u.Contains("youtube.com")) wv.Navigate(u);
            else try { Process.Start(u); } catch { }
        }

        public async void SettingsChanged(bool loginModeChanged)
        {
            try
            {
                await InstallScript();
                ApplyLoginMode();
                // Qualität sofort auf der laufenden Seite anwenden
                if (wv != null)
                    await wv.ExecuteScriptAsync("window.__asc&&window.__asc.call('cfg','config'," + Json.Write(new Dictionary<string, object> { { "quality", mod.Config.Quality } }) + ")");
            }
            catch (Exception e) { mod.Host.Log("Player-Einstellungen: " + e.Message); }
        }

        public async void SignOut()
        {
            if (wv == null) return;
            try
            {
                wv.CookieManager.DeleteAllCookies();
                await wv.Profile.ClearBrowsingDataAsync();
            }
            catch { }
            LoggedIn = Premium = false;
            wv.Navigate(Home);
            Fire();
        }

        // ------------------------------------------------------------ Nachrichten vom Bridge-Skript
        void OnMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            string raw;
            try { raw = e.TryGetWebMessageAsString(); } catch { return; }
            if (string.IsNullOrEmpty(raw) || !(e.Source ?? "").StartsWith("https://music.youtube.com")) return;
            Dictionary<string, object> m;
            try { m = Json.ReadObj(raw); } catch { return; }
            string type = Json.Str(m, "type");
            if (type == "state")
            {
                var st = m.ContainsKey("state") ? m["state"] as Dictionary<string, object> : null;
                if (st == null) return;
                StateJson = Json.Write(st);
                StateTime = DateTime.UtcNow;
                bool ready = Json.Str(st, "ready") == "True";
                LoggedIn = Json.Str(st, "logged") == "True";
                Premium = Json.Str(st, "premium") == "True";
                Playing = Json.Str(st, "playing") == "True";
                Title = Json.Str(st, "t") ?? ""; Artist = Json.Str(st, "a") ?? ""; Codec = Json.Str(st, "codec") ?? "";
                Phase = ready ? "bereit" : "lädt";
                string key = Phase + LoggedIn + Premium + Playing + Title + Artist + Codec;
                if (key != lastKey) { lastKey = key; Fire(); UpdateInfo(); }
            }
            else if (type == "reply")
            {
                TaskCompletionSource<Dictionary<string, object>> tcs;
                if (pending.TryRemove(Json.Str(m, "id") ?? "", out tcs)) tcs.TrySetResult(m);
            }
            else if (type == "hello")
            {
                if (Phase != "bereit") Phase = "lädt";
                Fire();
            }
        }

        /// <summary>Funktion im Bridge-Skript aufrufen (aus jedem Thread). Liefert das Ergebnis (data) oder wirft.</summary>
        public object Call(string name, object args, int timeoutMs = 20000)
        {
            if (RuntimeMissing) throw new Exception("WebView2 Runtime fehlt");
            if (wv == null) throw new Exception("Player startet noch");
            string id = "c" + Interlocked.Increment(ref seq);
            var tcs = new TaskCompletionSource<Dictionary<string, object>>();
            pending[id] = tcs;
            string js = "window.__asc ? window.__asc.call(" + Json.Write(id) + "," + Json.Write(name) + "," + Json.Write(args ?? new Dictionary<string, object>()) + ") : null";
            try
            {
                BeginInvoke((Action)(async () =>
                {
                    try
                    {
                        if (wv == null) { tcs.TrySetException(new Exception("Player beendet")); return; }
                        string r = await wv.ExecuteScriptAsync(js);
                        if (r == null || r == "null") tcs.TrySetException(new Exception(Phase == "bereit" ? "YouTube Music lädt gerade neu" : "YouTube Music ist noch nicht geladen"));
                    }
                    catch (Exception ex) { tcs.TrySetException(ex); }
                }));
                if (!tcs.Task.Wait(timeoutMs)) throw new Exception("Zeitüberschreitung – YouTube Music antwortet nicht");
            }
            catch (AggregateException ae) { throw ae.InnerException ?? ae; }
            finally { TaskCompletionSource<Dictionary<string, object>> x; pending.TryRemove(id, out x); }
            var m = tcs.Task.Result;
            if (Json.Str(m, "ok") != "True") throw new Exception(Json.Str(m, "error") ?? "Fehler");
            object data; m.TryGetValue("data", out data);
            return data;
        }
    }
}
