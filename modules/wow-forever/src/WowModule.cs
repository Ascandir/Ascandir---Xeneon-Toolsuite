// WoW Forever (Xeneon Edge) als Modul der Ascandir Xeneon Toolsuite.
// Die eigentliche Begleit-App (Core, Web, Strip, Config) kommt beim Bauen unverändert aus
// modules/wow-forever/companion/src; diese Datei ersetzt nur deren Program.cs (Tray).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Ascandir.Toolsuite;

namespace Ascandir.XeneonEdge
{
    public class WowModule : IXeneonModule, IModuleHealth
    {
        /// <summary>Installationsordner des Moduls (Web.cs liefert die Widget-Vorschau aus ModuleDir\widget).</summary>
        public static string ModuleDir = AppDomain.CurrentDomain.BaseDirectory;

        public const string AddonName = "Ascandir_XeneonEdge";

        public static readonly LegacyApp LegacyApp = new LegacyApp
        {
            DisplayName = "Ascandir Xeneon Edge (Begleit-App)",
            ProcessName = "AscandirXeneonEdge",
            RunValue = "Ascandir Xeneon Edge",
            UninstallKey = "AscandirXeneonEdge",
            StartMenuEntry = "Ascandir Xeneon Edge"
        };

        IModuleHost host;
        Core core;
        Web web;
        bool webOk;
        WowPage page;

        public IModuleHost Host { get { return host; } }
        public Core Core { get { return core; } }
        public bool WebOk { get { return webOk; } }

        public void Init(IModuleHost host)
        {
            this.host = host;
            ModuleDir = host.ModuleDir;
            // Karten, Zwischenspeicher, Einstellungen und Protokoll liegen im Datenordner des Moduls (im Installationsordner der Toolsuite)
            Core.DataDirOverride = host.DataDir;
            MigrateOldData();
        }

        /// <summary>Daten der früheren Einzel-App (%LOCALAPPDATA%\Ascandir Xeneon Edge) einmalig herüberholen – nur wenn die alte App nicht mehr läuft.</summary>
        void MigrateOldData()
        {
            string old = Core.DefaultDataDir, now = host.DataDir;
            try
            {
                if (!Directory.Exists(old) || string.Equals(Path.GetFullPath(old), Path.GetFullPath(now), StringComparison.OrdinalIgnoreCase)) return;
                if (LegacyApp.IsRunning) { host.Log("Alte Daten bleiben vorerst in " + old + " (alte Begleit-App läuft noch)."); return; }
                int n = 0;
                foreach (var d in Directory.GetDirectories(old))
                {
                    string to = Path.Combine(now, Path.GetFileName(d));
                    if (Directory.Exists(to)) continue;
                    Paths.MoveDir(d, to); n++;
                }
                foreach (var f in Directory.GetFiles(old))
                {
                    string to = Path.Combine(now, Path.GetFileName(f));
                    if (!File.Exists(to)) File.Copy(f, to);
                }
                Directory.Delete(old, true);
                host.Log("Karten und Zwischenspeicher übernommen aus " + old + " (" + n + " Ordner).");
            }
            catch (Exception e) { host.Log("Übernahme alter Daten: " + e.Message); }
        }

        public void Start()
        {
            if (LegacyApp.IsRunning)
            {
                host.Log("Alte Begleit-App läuft noch – sie belegt Port " + Web.Port + ".");
                host.Notify("WoW Forever", "Die alte Begleit-App „Ascandir Xeneon Edge“ läuft noch. Öffne das Modul und klick auf „Alte Begleit-App übernehmen“.", true);
            }
            core = new Core();
            StartWeb();
            core.Start();
            host.Log("gestartet" + (webOk ? "" : " (Webserver nicht gestartet: " + web.Error + ")"));
            AutoUpdateAddon();
        }

        void StartWeb()
        {
            if (web != null) web.Stop();
            web = new Web(core);
            webOk = web.Start();
            host.StatusChanged();
        }

        public void Stop()
        {
            try { if (core != null) core.Stop(); } catch { }
            try { if (web != null) web.Stop(); } catch { }
            webOk = false;
        }

        public Control CreateSettingsPage()
        {
            page = new WowPage(this);
            return page;
        }

        public bool HasProblem { get { return core != null && (!webOk || core.ForeverDir == null); } }

        public string Status
        {
            get
            {
                if (core == null) return "Ausgeschaltet";
                if (!webOk) return "Port " + Web.Port + " belegt – alte Begleit-App läuft?";
                if (core.ForeverDir == null) return "WoW-Ordner nicht gefunden";
                if (!core.WowRunning) return "Bereit – WoW läuft nicht";
                return core.StripVisible ? "WoW läuft – Live-Signal empfangen" : "WoW läuft – kein Live-Signal";
            }
        }

        public IEnumerable<ToolStripItem> CreateTrayItems()
        {
            yield return new ToolStripMenuItem("Widget-Vorschau im Browser", null, (s, e) => Open(PreviewUrl));
            yield return new ToolStripMenuItem("Protokoll der Begleit-App", null, (s, e) => { if (core != null && File.Exists(core.LogFile)) Open(core.LogFile); });
        }

        public string PreviewUrl { get { return "http://localhost:" + Web.Port + "/widget/wow/index.html"; } }

        // ------------------------------------------------ Addon

        public string BundledAddonZip { get { return Path.Combine(host.ModuleDir, AddonName + "-Addon.zip"); } }

        public string BundledAddonVersion
        {
            get
            {
                try
                {
                    using (var z = ZipFile.OpenRead(BundledAddonZip))
                    {
                        var e = z.GetEntry(AddonName + "/" + AddonName + ".toc");
                        if (e == null) return null;
                        using (var r = new StreamReader(e.Open())) return TocVersion(r.ReadToEnd());
                    }
                }
                catch { return null; }
            }
        }

        public string AddonDir { get { return core == null || core.ForeverDir == null ? null : Path.Combine(core.ForeverDir, "Interface", "AddOns", AddonName); } }

        public string InstalledAddonVersion
        {
            get
            {
                var d = AddonDir;
                if (d == null) return null;
                var toc = Path.Combine(d, AddonName + ".toc");
                try { return File.Exists(toc) ? TocVersion(File.ReadAllText(toc)) ?? "?" : null; } catch { return null; }
            }
        }

        static string TocVersion(string toc)
        {
            var m = Regex.Match(toc, @"##\s*Version:\s*(\S+)");
            return m.Success ? m.Groups[1].Value : null;
        }

        public void InstallAddon()
        {
            var d = AddonDir;
            if (d == null) throw new Exception("WoW-Ordner nicht gefunden. Bitte zuerst den WoW-Ordner wählen.");
            if (!File.Exists(BundledAddonZip)) throw new Exception("Addon-Paket fehlt im Modul.");
            string addons = Path.GetDirectoryName(d);
            Directory.CreateDirectory(addons);
            if (Directory.Exists(d)) Directory.Delete(d, true);
            ZipFile.ExtractToDirectory(BundledAddonZip, addons);
            host.Log("Ingame-Addon " + BundledAddonVersion + " installiert nach " + d);
        }

        /// <summary>Bereits installiertes Addon automatisch aktualisieren, wenn das Modul ein neueres mitbringt (nur wenn WoW nicht läuft).</summary>
        void AutoUpdateAddon()
        {
            var t = new System.Threading.Thread(() =>
            {
                // Core sucht den WoW-Ordner im Hintergrund – kurz warten
                for (int i = 0; i < 20 && core != null && core.ForeverDir == null; i++) System.Threading.Thread.Sleep(500);
                try
                {
                    string have = InstalledAddonVersion, bundled = BundledAddonVersion;
                    if (have == null || bundled == null || !Versions.IsNewer(have, bundled)) return;
                    if (Process.GetProcessesByName("Wow").Length > 0 || Process.GetProcessesByName("WowClassic").Length > 0)
                    {
                        host.Log("Addon-Update " + have + " → " + bundled + " wartet, bis WoW beendet ist.");
                        return;
                    }
                    InstallAddon();
                    host.Notify("WoW Forever", "Ingame-Addon auf Version " + bundled + " aktualisiert.", false);
                }
                catch (Exception e) { host.Log("Addon-Update: " + e.Message); }
            }) { IsBackground = true };
            t.Start();
        }

        // ------------------------------------------------ Alte App

        public void TakeOverLegacy()
        {
            if (MessageBox.Show("Die alte Begleit-App „Ascandir Xeneon Edge“ beenden und deinstallieren?\n\n" +
                "Karten, Zwischenspeicher, Einstellungen, das Ingame-Addon und das Widget in iCUE bleiben erhalten – Karten und Zwischenspeicher wandern in den Ordner der Toolsuite.",
                "WoW Forever", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            LegacyApp.Remove();
            System.Threading.Thread.Sleep(500);
            if (core != null) { core.Stop(); MigrateOldData(); core = new Core(); core.Start(); }
            if (core != null) StartWeb();
            MessageBox.Show(webOk ? "Erledigt. Das Modul hat übernommen." : "Alte App entfernt, aber der Webserver startet noch nicht:\n" + web.Error,
                "WoW Forever", MessageBoxButtons.OK, webOk ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        public static void Open(string target)
        {
            try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); } catch { }
        }
    }

    /// <summary>Einstellungsseite des WoW-Moduls.</summary>
    public class WowPage : UserControl
    {
        readonly WowModule mod;
        readonly Label lWow = new Label(), lLive = new Label(), lData = new Label(), lLog = new Label(), lWeb = new Label();
        readonly Label lDir = new Label(), lAddon = new Label();
        readonly Button bAddon = new Button();
        readonly GroupBox gLegacy;
        readonly Timer t = new Timer();

        public WowPage(WowModule mod)
        {
            this.mod = mod;
            AutoScroll = true;
            var stack = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };

            var g1 = Group("Status");
            var t1 = Grid();
            Row(t1, "World of Warcraft:", lWow);
            Row(t1, "Live-Signal:", lLive);
            Row(t1, "Addon-Daten:", lData);
            Row(t1, "Kampflog (Damage-Meter):", lLog);
            Row(t1, "Verbindung zu den Widgets:", lWeb);
            g1.Controls.Add(t1);
            stack.Controls.Add(g1);

            var g2 = Group("WoW und Ingame-Addon");
            var t2 = Grid();
            var choose = Btn("Ordner wählen …", ChooseWow);
            Row(t2, "WoW-Forever-Ordner:", lDir, choose);
            bAddon.AutoSize = true;
            bAddon.Click += (s, e) =>
            {
                try { mod.InstallAddon(); UpdateUi(); MessageBox.Show(FindForm(), "Addon installiert. Starte WoW neu oder tippe /reload im Spiel.", "WoW Forever"); }
                catch (Exception ex) { MessageBox.Show(FindForm(), ex.Message, "WoW Forever", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };
            Row(t2, "Ingame-Addon:", lAddon, bAddon);
            Note(t2, "Neue Addon-Versionen kommen mit Modul-Updates und werden automatisch eingespielt, sobald WoW nicht läuft. " +
                     "Im Spiel öffnet /xew die Addon-Einstellungen.");
            g2.Controls.Add(t2);
            stack.Controls.Add(g2);

            var g3 = Group("Widget „WoW Forever“");
            var t3 = Grid();
            var row3 = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            row3.Controls.Add(Btn("In iCUE importieren", () => mod.Host.ImportWidgets()));
            row3.Controls.Add(Btn("Vorschau im Browser", () => WowModule.Open(mod.PreviewUrl)));
            Row(t3, "", row3);
            Note(t3, "In iCUE „WoW Forever“ auf die Xeneon Edge ziehen und in den Widget-Einstellungen die Anzeige wählen " +
                     "(Charakter, Taschen, Karte, Damage-Meter, Quests). Für mehrere Ansichten das Widget mehrmals hinzufügen.");
            g3.Controls.Add(t3);
            stack.Controls.Add(g3);

            var g4 = Group("Werkzeuge");
            var t4 = Grid();
            var row4 = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            row4.Controls.Add(Btn("Kartenordner öffnen", () => { if (mod.Core != null) WowModule.Open(mod.Core.MapDir); }));
            row4.Controls.Add(Btn("Protokoll öffnen", () => { if (mod.Core != null && File.Exists(mod.Core.LogFile)) WowModule.Open(mod.Core.LogFile); }));
            row4.Controls.Add(Btn("Diagnose erstellen", () =>
            {
                try { if (mod.Core != null) WowModule.Open(mod.Core.Diagnose()); }
                catch (Exception ex) { MessageBox.Show(FindForm(), ex.Message, "WoW Forever"); }
            }));
            Row(t4, "", row4);
            g4.Controls.Add(t4);
            stack.Controls.Add(g4);

            gLegacy = Group("Alte Begleit-App");
            var t5 = Grid();
            Row(t5, "", Btn("Alte Begleit-App übernehmen", () => { mod.TakeOverLegacy(); UpdateUi(); }));
            Note(t5, "Die frühere Einzel-App „Ascandir Xeneon Edge“ ist noch installiert. Sie wird nicht mehr gebraucht und blockiert " +
                     "den Anschluss für die Widgets, solange sie läuft. Daten, Addon und Widget bleiben erhalten.");
            gLegacy.Controls.Add(t5);
            stack.Controls.Add(gLegacy);

            Controls.Add(stack);
            UpdateUi();
            t.Interval = 1500;
            t.Tick += (s, e) => { if (Visible) UpdateUi(); };
            t.Start();
        }

        void UpdateUi()
        {
            var c = mod.Core;
            gLegacy.Visible = WowModule.LegacyApp.IsInstalled;
            if (c == null)
            {
                lWow.Text = "Modul ist ausgeschaltet"; lLive.Text = lData.Text = lLog.Text = lWeb.Text = "–";
                lDir.Text = "–"; lAddon.Text = "–"; bAddon.Visible = false;
                return;
            }
            lWow.Text = c.WowRunning ? "läuft" + (string.IsNullOrEmpty(c.WowProcess) ? "" : " (" + c.WowProcess + ")") : "nicht gestartet";
            lLive.Text = c.StripVisible ? "empfangen (" + c.CaptureMode + ")" : (c.WowRunning ? "kein Signal – linke obere Ecke frei? /xew im Spiel" : "–");
            lData.Text = c.SnapshotJson != null ? "Stand " + new DateTime(1970, 1, 1).AddSeconds(c.SnapshotTime).ToLocalTime().ToString("dd.MM. HH:mm") : "noch keine (einmal einloggen)";
            lLog.Text = (DateTime.UtcNow - c.LastLogLine).TotalSeconds < 20 ? "aktiv" : "–";
            lWeb.Text = mod.WebOk ? "bereit (localhost:" + Web.Port + ")" : "Port " + Web.Port + " belegt – alte Begleit-App beenden";
            lWeb.ForeColor = mod.WebOk ? Theme.Text : Theme.StatusText(Theme.Bad);
            lDir.Text = c.ForeverDir ?? "nicht gefunden – bitte wählen";

            string have = mod.InstalledAddonVersion, bundled = mod.BundledAddonVersion;
            bAddon.Visible = c.ForeverDir != null;
            if (have == null) { lAddon.Text = "nicht installiert" + (bundled != null ? " (Modul bringt " + bundled + " mit)" : ""); bAddon.Text = "Installieren"; }
            else if (bundled != null && Versions.IsNewer(have, bundled)) { lAddon.Text = "Version " + have + " – neu: " + bundled; bAddon.Text = "Aktualisieren"; }
            else { lAddon.Text = "Version " + have + " (aktuell)"; bAddon.Text = "Neu installieren"; }
        }

        void ChooseWow()
        {
            if (mod.Core == null) return;
            using (var dlg = new FolderBrowserDialog { Description = "Ordner \"_forever_\" in deinem World-of-Warcraft-Ordner wählen", ShowNewFolderButton = false })
            {
                if (mod.Core.ForeverDir != null) dlg.SelectedPath = mod.Core.ForeverDir;
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK) mod.Core.SetWowPath(dlg.SelectedPath);
            }
        }

        static GroupBox Group(string title)
        {
            return new GroupBox { Text = title, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Width = 760, MinimumSize = new Size(760, 0), Padding = new Padding(10, 8, 10, 10), Margin = new Padding(0, 0, 0, 10) };
        }

        static TableLayoutPanel Grid()
        {
            var t = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 3, Location = new Point(10, 22) };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            return t;
        }

        static void Row(TableLayoutPanel t, string label, Control c, Control extra = null)
        {
            int r = t.RowCount;
            t.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 6, 4) }, 0, r);
            if (c is Label) { ((Label)c).AutoSize = true; ((Label)c).MaximumSize = new Size(380, 0); }
            c.Anchor = AnchorStyles.Left;
            c.Margin = new Padding(0, 5, 10, 3);
            t.Controls.Add(c, 1, r);
            if (extra != null) { extra.Anchor = AnchorStyles.Left; t.Controls.Add(extra, 2, r); }
            t.RowCount = r + 1;
        }

        static void Note(TableLayoutPanel t, string text)
        {
            var n = new Label { AutoSize = true, MaximumSize = new Size(720, 0), ForeColor = Theme.Dim, Margin = new Padding(0, 6, 0, 0), Text = text };
            t.Controls.Add(n, 0, t.RowCount);
            t.SetColumnSpan(n, 3);
            t.RowCount++;
        }

        static Button Btn(string text, Action a)
        {
            var b = new Button { Text = text, AutoSize = true, Margin = new Padding(0, 0, 8, 0) };
            b.Click += (s, e) => a();
            return b;
        }
    }
}
