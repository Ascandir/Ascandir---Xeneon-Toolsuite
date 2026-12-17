// Strata Monitor als Modul der Ascandir Xeneon Toolsuite.
// Das Modul fragt Strata (localhost:8080) und OpenCode (localhost:4096) ab und stellt die Zahlen
// dem iCUE-Widget auf localhost:47810 zur Verfügung.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;
using Ascandir.Toolsuite;

namespace Ascandir.StrataMonitor
{
    public class SmModule : IXeneonModule, IModuleHealth
    {
        IModuleHost host;
        SmConfig cfg;
        Server server;
        Poller poller;
        bool running;

        public IModuleHost Host { get { return host; } }
        public SmConfig Config { get { return cfg; } }
        public Server Server { get { return server; } }
        public Poller Poller { get { return poller; } }
        public bool Running { get { return running; } }
        public string PreviewUrl { get { return "http://localhost:" + cfg.Port + "/widget/index.html"; } }

        public void Init(IModuleHost host)
        {
            this.host = host;
            SmConfig.Folder = host.DataDir;
            cfg = SmConfig.Load();
        }

        public void Start()
        {
            running = true;
            if (poller == null) poller = new Poller(this);
            if (!poller.Running) poller.Start();
            if (server == null) server = new Server(this);
            if (!server.Running) server.Start();
            host.StatusChanged();
        }

        public void Stop()
        {
            running = false;
            if (poller != null) poller.Stop();
            if (server != null) server.Stop();
            poller = null;
            server = null;
            host.StatusChanged();
        }

        /// <summary>Nach Änderung von Port oder URLs: Poller und Server neu starten.</summary>
        public void Restart()
        {
            if (!running) return;
            Stop();
            Start();
        }

        public Control CreateSettingsPage() { return new SmPage(this); }

        public bool HasProblem { get { return running && (server == null || !server.Running); } }

        public string Status
        {
            get
            {
                if (!running) return "Aus";
                if (server == null || !server.Running) return "Port " + cfg.Port + " belegt";
                var p = poller;
                if (p == null) return "Wartet auf die ersten Zahlen";
                if (!string.IsNullOrEmpty(p.Error)) return p.Error;
                double t = p.LastTokS;
                string tok = t > 0 ? t.ToString("0.#", System.Globalization.CultureInfo.CurrentCulture) + " T/s" : "T/s: –";
                string sess = string.IsNullOrEmpty(p.SessionTitle) ? "keine Sitzung" : Trim(p.SessionTitle, 24);
                return "Strata " + tok + " – " + sess + (server.WidgetConnected ? " – Widget verbunden" : "");
            }
        }

        public static string Trim(string s, int max)
        {
            s = s == null ? "" : s.Trim();
            return s.Length > max ? s.Substring(0, max) + "…" : s;
        }

        public IEnumerable<ToolStripItem> CreateTrayItems()
        {
            yield return new ToolStripMenuItem("Widget-Vorschau im Browser", null, (s, e) => Open(PreviewUrl));
            yield return new ToolStripMenuItem("Zahlen jetzt abrufen", null, (s, e) =>
            {
                var p = poller;
                if (p == null || !p.Running) { host.Notify("Strata Monitor", "Modul ist ausgeschaltet.", true); return; }
                host.Notify("Strata Monitor", p.Error == null ? "Strata " + p.LastTokS.ToString("0.#", System.Globalization.CultureInfo.CurrentCulture) + " T/s" : p.Error, p.Error != null);
            });
        }

        public static void Open(string target)
        {
            try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); } catch { }
        }
    }
}
