// YouTube Music als Modul der Ascandir Xeneon Toolsuite.
// Ein unsichtbares Player-Fenster (WebView2) spielt music.youtube.com mit deinem Google-Konto ab;
// das iCUE-Widget steuert es über einen lokalen Webserver (localhost:47801).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Ascandir.Toolsuite;

namespace Ascandir.YouTubeMusic
{
    public class YtmModule : IXeneonModule
    {
        IModuleHost host;
        YtmConfig cfg;
        Server server;
        PlayerForm player;
        YtmPage page;
        bool running;

        public IModuleHost Host { get { return host; } }
        public YtmConfig Config { get { return cfg; } }
        public PlayerForm Player { get { return player; } }
        public Server Server { get { return server; } }
        public bool Running { get { return running; } }
        public string PreviewUrl { get { return "http://localhost:" + cfg.Port + "/widget/index.html"; } }

        public void Init(IModuleHost host)
        {
            this.host = host;
            YtmConfig.Folder = host.DataDir;
            cfg = YtmConfig.Load();
        }

        public void Start()
        {
            running = true;
            if (server == null) server = new Server(this);
            if (!server.Running) server.Start();
            if (cfg.LoadOnStart) EnsurePlayer();
            host.StatusChanged();
        }

        public void Stop()
        {
            running = false;
            if (server != null) server.Stop();
            server = null;
            var p = player;
            player = null;
            if (p != null) host.RunOnUi(() => { try { p.Quit(); p.Dispose(); } catch { } });
            host.StatusChanged();
        }

        /// <summary>Player-Fenster anlegen, falls noch nicht geschehen (aus jedem Thread).</summary>
        public void EnsurePlayer()
        {
            if (!running || player != null) return;
            host.RunOnUi(() =>
            {
                if (!running || player != null) return;
                player = new PlayerForm(this);
                player.StateChanged += () => { host.StatusChanged(); if (page != null) page.OnPlayerState(); };
                player.Boot();
            });
        }

        public Control CreateSettingsPage()
        {
            page = new YtmPage(this);
            return page;
        }

        public string Status
        {
            get
            {
                if (!running) return "Aus";
                if (server != null && !server.Running) return "Port " + cfg.Port + " belegt";
                var p = player;
                if (p == null) return "Player wird beim ersten Zugriff geladen";
                if (p.RuntimeMissing) return "WebView2 Runtime fehlt";
                if (p.Phase != "bereit") return "Player: " + p.Phase;
                string who = p.LoggedIn ? (p.Premium ? "Premium" : "angemeldet") : "nicht angemeldet";
                if (!string.IsNullOrEmpty(p.Title)) return (p.Playing ? "▶ " : "❚❚ ") + p.Title + (string.IsNullOrEmpty(p.Artist) ? "" : " – " + p.Artist) + "  ·  " + who;
                return "Bereit  ·  " + who;
            }
        }

        public IEnumerable<ToolStripItem> CreateTrayItems()
        {
            var p = player;
            if (p != null && p.Phase == "bereit")
            {
                yield return new ToolStripMenuItem(p.Playing ? "Pause" : "Abspielen", null, (s, e) => Cmd("playPause"));
                yield return new ToolStripMenuItem("Nächster Titel", null, (s, e) => Cmd("next"));
                yield return new ToolStripMenuItem("Vorheriger Titel", null, (s, e) => Cmd("previous"));
                yield return new ToolStripSeparator();
            }
            yield return new ToolStripMenuItem("Player-Fenster öffnen", null, (s, e) => ShowPlayer(false));
            if (p == null || !p.LoggedIn) yield return new ToolStripMenuItem("Bei Google anmelden …", null, (s, e) => ShowPlayer(true));
        }

        void Cmd(string name)
        {
            var p = player;
            if (p == null) return;
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                try { p.Call("cmd", new Dictionary<string, object> { { "name", name } }); }
                catch (Exception e) { host.Log("Befehl " + name + ": " + e.Message); }
            });
        }

        public void ShowPlayer(bool login)
        {
            if (!running) { MessageBox.Show("Das Modul ist ausgeschaltet.", "YouTube Music"); return; }
            EnsurePlayer();
            host.RunOnUi(() =>
            {
                if (player == null) return;
                if (login) player.Navigate(PlayerForm.LoginUrl);
                player.ShowWindow();
            });
        }

        public void SaveConfig(bool qualityOrLoginChanged, bool loginModeChanged)
        {
            cfg.Save();
            if (qualityOrLoginChanged && player != null) player.SettingsChanged(loginModeChanged);
        }

        public static void Open(string target)
        {
            try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); } catch { }
        }
    }
}
