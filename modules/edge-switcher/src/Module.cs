// Edge Switcher als Modul der Ascandir Xeneon Toolsuite
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using Ascandir.Toolsuite;

namespace EdgeSwitcher
{
    public class Module : IXeneonModule
    {
        IModuleHost host;
        AppConfig cfg;
        Switcher sw;
        SwitcherPage page;

        public static readonly LegacyApp LegacyApp = new LegacyApp
        {
            DisplayName = "Ascandir - Edge Switcher",
            ProcessName = "AscandirEdgeSwitcher",
            RunValue = "AscandirEdgeSwitcher",
            UninstallKey = "AscandirEdgeSwitcher",
            StartMenuEntry = "Ascandir Edge Switcher.lnk"
        };

        public void Init(IModuleHost host)
        {
            this.host = host;
            AppConfig.Folder = host.DataDir;
            // Regeln der früheren Einzel-App übernehmen
            if (!File.Exists(AppConfig.FilePath) && File.Exists(AppConfig.LegacyFile))
            {
                try { File.Copy(AppConfig.LegacyFile, AppConfig.FilePath); host.Log("Regeln der Einzel-App übernommen."); } catch { }
            }
            cfg = AppConfig.Load();
            sw = new Switcher(cfg);
            sw.StatusChanged += () => { host.StatusChanged(); if (page != null) page.OnStatus(); };
            sw.Log += s => { if (page != null) page.OnLog(s); host.Log(s.Length > 10 ? s.Substring(10) : s); };
        }

        public void Start()
        {
            if (LegacyApp.IsRunning)
                host.Notify("Edge Switcher", "Die alte Einzel-App läuft noch. Unter Edge Switcher → Einstellungen kannst du sie entfernen, sonst schalten beide.", true);
            sw.Start();
        }

        public void Stop() { sw.Stop(); }

        public Control CreateSettingsPage()
        {
            page = new SwitcherPage(this, cfg, sw);
            return page;
        }

        public string Status
        {
            get
            {
                if (cfg.Paused) return "Pausiert";
                string active = sw.ActiveRuleName != null
                    ? sw.ActiveRuleName + " → " + Rule.TargetText(sw.ActiveTarget)
                    : "Standard → " + Rule.TargetText(cfg.DefaultTarget);
                return active + "  ·  Edge: " + sw.StateText();
            }
        }

        public IEnumerable<ToolStripItem> CreateTrayItems()
        {
            var pause = new ToolStripMenuItem("Automatik pausieren") { Checked = cfg.Paused };
            pause.Click += (s, e) => SetPaused(!cfg.Paused);
            yield return pause;

            var calib = new ToolStripMenuItem("Abgleichen: Die Edge zeigt gerade …");
            for (int i = 1; i <= Math.Min(10, cfg.PageCount); i++)
            {
                int p = i;
                calib.DropDownItems.Add(new ToolStripMenuItem("Seite " + p, null, (s, e) => Calibrate(p)));
            }
            calib.DropDownItems.Add(new ToolStripSeparator());
            calib.DropDownItems.Add(new ToolStripMenuItem("Desktop-Modus", null, (s, e) => Calibrate(Targets.Desktop)));
            yield return calib;
        }

        public void SetPaused(bool p)
        {
            cfg.Paused = p;
            cfg.Save();
            if (!p) sw.Reevaluate();
            if (page != null) page.SyncPause();
            host.StatusChanged();
        }

        public void Calibrate(int target)
        {
            if (target == Targets.Desktop) sw.Mode = EdgeMode.Desktop;
            else { sw.Mode = EdgeMode.Widgets; sw.Page = target; }
            host.Log("Abgeglichen: " + Rule.TargetText(target));
            if (page != null) page.UpdateStatus();
            host.StatusChanged();
        }

        public void RemoveLegacy()
        {
            if (MessageBox.Show("Die alte Einzel-App „Edge Switcher“ beenden und deinstallieren?\nDeine Regeln bleiben im Modul erhalten.",
                "Edge Switcher", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            LegacyApp.Remove();
            MessageBox.Show("Erledigt. Die Einzel-App ist entfernt.", "Edge Switcher");
        }
    }
}
