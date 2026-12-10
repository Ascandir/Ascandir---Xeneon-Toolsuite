// Discord Sidekick als Modul der Ascandir Xeneon Toolsuite.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;
using Ascandir.Toolsuite;

namespace DiscordSidekick
{
    public class Module : IXeneonModule, IModuleHealth
    {
        IModuleHost host;
        Config cfg;
        Sidekick sk;
        Web web;
        bool webOk;
        SettingsPage page;

        public IModuleHost Host { get { return host; } }
        public Config Cfg { get { return cfg; } }
        public Sidekick Sk { get { return sk; } }
        public bool WebOk { get { return webOk; } }
        public string WebError { get { return web == null ? null : web.Error; } }
        public string PreviewUrl { get { return "http://localhost:" + Web.Port + "/widget/index.html"; } }

        public void Init(IModuleHost host)
        {
            this.host = host;
            Config.Folder = host.DataDir;
            cfg = Config.Load();
            sk = new Sidekick(cfg, s => host.Log(s));
            sk.StateChanged += () => { host.StatusChanged(); if (page != null) page.OnState(); };
            sk.Notification += (t, b) => host.Notify(t, b, false);
        }

        public void Start()
        {
            web = new Web(sk, host.ModuleDir, host.DataDir, s => host.Log(s));
            webOk = web.Start();
            if (!cfg.Paused) sk.Start();
            host.StatusChanged();
        }

        public void Stop()
        {
            try { sk.Stop(); } catch { }
            try { if (web != null) web.Stop(); } catch { }
            webOk = false;
        }

        public void SetPaused(bool paused)
        {
            cfg.Paused = paused; cfg.Save();
            if (paused) sk.Stop(); else sk.Start();
            host.StatusChanged();
        }

        public bool HasProblem
        {
            get { return !webOk || (!cfg.Paused && (sk.State == Sidekick.Conn.Error || sk.State == Sidekick.Conn.NoApp || sk.State == Sidekick.Conn.NeedLogin)); }
        }

        public Control CreateSettingsPage()
        {
            page = new SettingsPage(this);
            return page;
        }

        public string Status
        {
            get
            {
                if (!webOk) return "Port " + Web.Port + " belegt – Widget bekommt keine Daten";
                if (cfg.Paused) return "Pausiert";
                if (sk.State != Sidekick.Conn.Online) return sk.StateText;
                string s = "Verbunden als " + sk.MeName;
                if (sk.InCall) s += "  ·  Call: " + sk.CallName + " (" + sk.CallCount + ")";
                if (sk.Muted) s += "  ·  stumm";
                return s;
            }
        }

        public IEnumerable<ToolStripItem> CreateTrayItems()
        {
            bool online = sk.State == Sidekick.Conn.Online;
            yield return new ToolStripMenuItem("Mikrofon stumm", null, (s, e) => sk.Do("mute")) { Checked = sk.Muted, Enabled = online };
            yield return new ToolStripMenuItem("Ton aus (taub)", null, (s, e) => sk.Do("deaf")) { Checked = sk.Deafened, Enabled = online };
            yield return new ToolStripMenuItem(sk.InCall ? "Call verlassen (" + sk.CallName + ")" : "Call verlassen", null, (s, e) => sk.Do("leave")) { Enabled = online && sk.InCall };
            yield return new ToolStripSeparator();
            yield return new ToolStripMenuItem("Widget-Vorschau im Browser", null, (s, e) => Open(PreviewUrl));
        }

        public static void Open(string what)
        {
            try { Process.Start(new ProcessStartInfo(what) { UseShellExecute = true }); } catch { }
        }
    }
}
