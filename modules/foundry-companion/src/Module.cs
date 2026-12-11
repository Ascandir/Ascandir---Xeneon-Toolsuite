// FoundryVTT Companion als Modul der Ascandir Xeneon Toolsuite.
// Das Foundry-Modul „Ascandir - FoundryVTT Companion“ (im Browser) schickt deinen Charakter an einen lokalen
// Webserver (localhost:47803); das iCUE-Widget zeigt ihn an und schickt Befehle (würfeln, wirken …) zurück.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;
using Ascandir.Toolsuite;

namespace Ascandir.FoundryCompanion
{
    public class FcModule : IXeneonModule, IModuleHealth
    {
        public const string Manifest = "https://github.com/Ascandir/Ascandir---FoundryVTT-Companion/releases/latest/download/module.json";

        IModuleHost host;
        FcConfig cfg;
        Server server;
        bool running;

        public IModuleHost Host { get { return host; } }
        public FcConfig Config { get { return cfg; } }
        public Server Server { get { return server; } }
        public bool Running { get { return running; } }
        public string PreviewUrl { get { return "http://localhost:" + cfg.Port + "/widget/index.html"; } }

        public void Init(IModuleHost host)
        {
            this.host = host;
            FcConfig.Folder = host.DataDir;
            cfg = FcConfig.Load();
        }

        public void Start()
        {
            running = true;
            if (server == null) server = new Server(this);
            if (!server.Running) server.Start();
            host.StatusChanged();
        }

        public void Stop()
        {
            running = false;
            if (server != null) server.Stop();
            server = null;
            host.StatusChanged();
        }

        /// <summary>Nach Änderung des Ports: Server neu starten.</summary>
        public void Restart()
        {
            if (!running) return;
            Stop();
            Start();
        }

        public Control CreateSettingsPage() { return new FcPage(this); }

        public bool HasProblem { get { return running && server != null && !server.Running; } }

        public string Status
        {
            get
            {
                if (!running) return "Aus";
                var s = server;
                if (s == null || !s.Running) return "Port " + cfg.Port + " belegt";
                if (!s.FoundryConnected) return "Wartet auf Foundry";
                string who = string.IsNullOrEmpty(s.Character) ? "kein Charakter" : s.Character;
                return "Foundry verbunden – " + who + (string.IsNullOrEmpty(s.World) ? "" : " (" + s.World + ")");
            }
        }

        public IEnumerable<ToolStripItem> CreateTrayItems()
        {
            yield return new ToolStripMenuItem("Widget-Vorschau im Browser", null, (s, e) => Open(PreviewUrl));
            yield return new ToolStripMenuItem("Foundry-Manifest-URL kopieren", null, (s, e) => CopyManifest());
        }

        public void CopyManifest()
        {
            host.RunOnUi(() =>
            {
                try { Clipboard.SetText(Manifest); host.Notify("FoundryVTT Companion", "Manifest-URL kopiert. In Foundry unter Add-on-Module → Modul installieren einfügen.", false); }
                catch { }
            });
        }

        public static void Open(string target)
        {
            try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); } catch { }
        }
    }
}
