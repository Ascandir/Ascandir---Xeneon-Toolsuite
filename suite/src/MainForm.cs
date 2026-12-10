// Ascandir Xeneon Toolsuite – Hauptfenster: Modulübersicht, Modul-Einstellungen, Toolsuite-Einstellungen
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace Ascandir.Toolsuite
{
    public class MainForm : Form, IThemeAware
    {
        readonly ModuleManager mgr;
        readonly ListBox nav = new ListBox();
        readonly Panel content = new Panel();
        readonly Label header = new Label();
        readonly Panel banner = new Panel();
        readonly Label bannerText = new Label();
        readonly Button bannerBtn = new Button();
        readonly OverviewPage overview;
        readonly SuitePage suitePage;
        readonly System.Windows.Forms.Timer refresh = new System.Windows.Forms.Timer();
        Label ver;
        int hover = -1;

        class NavItem
        {
            public string Text; public InstalledModule Module; public Control Page; public string Kind;
            public override string ToString() { return Text; }
        }

        public MainForm(ModuleManager mgr)
        {
            this.mgr = mgr;
            Text = "Ascandir – Xeneon Toolsuite";
            Font = Theme.Ui;
            Size = new Size(1080, 720);
            MinimumSize = new Size(860, 560);
            StartPosition = FormStartPosition.CenterScreen;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            overview = new OverviewPage(mgr);
            suitePage = new SuitePage(mgr);

            // Seitenleiste
            var side = new Panel { Dock = DockStyle.Left, Width = 230, BackColor = Theme.Side };
            var logo = new Label
            {
                Dock = DockStyle.Top, Height = 64, Text = "XENEON TOOLSUITE", ForeColor = Theme.Accent,
                Font = new Font("Segoe UI Semibold", 12.5f), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(18, 0, 0, 0)
            };
            ver = new Label
            {
                Dock = DockStyle.Bottom, Height = 30, Text = "Ascandir · Version " + Program.Version, ForeColor = Theme.SideDim,
                TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(18, 0, 0, 0)
            };
            ver.Click += (s, e) => { if (mgr.SuiteUpdateAvailable) Program.UpdateSuite(true); };
            nav.Dock = DockStyle.Fill;
            nav.BorderStyle = BorderStyle.None;
            nav.BackColor = Theme.Side;
            nav.ForeColor = Theme.SideText;
            nav.DrawMode = DrawMode.OwnerDrawFixed;
            nav.ItemHeight = 44;
            nav.IntegralHeight = false;
            nav.DrawItem += DrawNav;
            nav.SelectedIndexChanged += (s, e) => ShowSelected();
            nav.MouseMove += (s, e) => { int i = nav.IndexFromPoint(e.Location); if (i != hover) { hover = i; nav.Invalidate(); } };
            nav.MouseLeave += (s, e) => { hover = -1; nav.Invalidate(); };
            side.Controls.Add(nav);
            side.Controls.Add(ver);
            side.Controls.Add(logo);

            // Kopf + Hinweisleiste
            header.Dock = DockStyle.Top;
            header.UseMnemonic = false;
            header.Height = 58;
            header.Font = Theme.Title;
            header.Padding = new Padding(22, 0, 0, 0);
            header.TextAlign = ContentAlignment.MiddleLeft;

            banner.Dock = DockStyle.Top;
            banner.Height = 44;
            banner.BackColor = Theme.BannerBg;
            banner.Visible = false;
            bannerText.Dock = DockStyle.Fill;
            bannerText.TextAlign = ContentAlignment.MiddleLeft;
            bannerText.Padding = new Padding(22, 0, 0, 0);
            bannerBtn.Dock = DockStyle.Right;
            bannerBtn.Width = 170;
            bannerBtn.Text = "Jetzt neu starten";
            bannerBtn.Click += (s, e) => Program.Restart();
            banner.Controls.Add(bannerText);
            banner.Controls.Add(bannerBtn);

            content.Dock = DockStyle.Fill;
            content.Padding = new Padding(22, 6, 22, 16);

            Controls.Add(content);
            Controls.Add(banner);
            Controls.Add(header);
            Controls.Add(side);

            mgr.Changed += () => { RebuildNav(); overview.Rebuild(); UpdateBanner(); UpdateVersionLabel(); suitePage.UpdateVersionRow(); };
            mgr.ShowModuleRequested += m => { ShowWindow(); SelectModule(m); };
            RebuildNav();
            UpdateBanner();

            refresh.Interval = 2000;
            refresh.Tick += (s, e) => { if (Visible) { nav.Invalidate(); overview.RefreshStatus(); } };
            refresh.Start();

            Theme.Apply(this);
            Theme.Changed += () => mgr.RunOnUi(() => { Theme.Apply(this); Theme.Apply(overview); Theme.Apply(suitePage); foreach (var m in mgr.Modules) if (m.Instance != null && m.Page != null) Theme.Apply(m.Page); Invalidate(true); });
        }

        public void ApplyTheme()
        {
            banner.BackColor = Theme.BannerBg;
            bannerText.ForeColor = Theme.BannerText;
            header.ForeColor = Theme.Text;
            content.BackColor = Theme.Bg;
        }

        string navSig;

        void RebuildNav()
        {
            string sig = string.Join("|", mgr.Modules.Select(x => x.Id + ":" + (x.Instance != null) + ":" + x.RestartNeeded).ToArray());
            if (sig == navSig) { nav.Invalidate(); return; }
            navSig = sig;
            object sel = nav.SelectedItem;
            string selKey = sel is NavItem ? ((NavItem)sel).Kind + ":" + (((NavItem)sel).Module != null ? ((NavItem)sel).Module.Id : "") : "overview:";
            nav.BeginUpdate();
            nav.Items.Clear();
            nav.Items.Add(new NavItem { Text = "Module & Updates", Page = overview, Kind = "overview" });
            foreach (var m in mgr.Modules)
                nav.Items.Add(new NavItem { Text = m.Name, Module = m, Kind = "module" });
            nav.Items.Add(new NavItem { Text = "Toolsuite", Page = suitePage, Kind = "suite" });
            int idx = 0;
            for (int i = 0; i < nav.Items.Count; i++)
            {
                var it = (NavItem)nav.Items[i];
                if (it.Kind + ":" + (it.Module != null ? it.Module.Id : "") == selKey) idx = i;
            }
            nav.EndUpdate();
            nav.SelectedIndex = idx;
        }

        void DrawNav(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            var it = (NavItem)nav.Items[e.Index];
            bool sel = (e.State & DrawItemState.Selected) != 0;
            var bg = sel ? Theme.SideSel : (e.Index == hover ? Theme.SideHover : Theme.Side);
            using (var b = new SolidBrush(bg)) e.Graphics.FillRectangle(b, e.Bounds);
            if (sel) using (var b = new SolidBrush(Theme.Accent)) e.Graphics.FillRectangle(b, e.Bounds.X, e.Bounds.Y + 8, 4, e.Bounds.Height - 16);

            int x = e.Bounds.X + 20;
            if (it.Module != null)
            {
                Color dot = StatusColor(it.Module);
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(dot)) e.Graphics.FillEllipse(b, x, e.Bounds.Y + e.Bounds.Height / 2 - 4, 9, 9);
                x += 18;
            }
            else if (it.Kind == "overview")
            {
                int n = mgr.AvailableUpdates().Count + (mgr.SuiteUpdateAvailable ? 1 : 0);
                if (n > 0)
                {
                    var r = new Rectangle(e.Bounds.Right - 40, e.Bounds.Y + 12, 24, 20);
                    e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    using (var b = new SolidBrush(Theme.Accent)) e.Graphics.FillEllipse(b, r);
                    TextRenderer.DrawText(e.Graphics, n.ToString(), Theme.UiBold, r, Color.Black, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }
            var tr = new Rectangle(x, e.Bounds.Y, e.Bounds.Width - x - 44, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, it.Text, sel ? Theme.UiBold : Theme.Ui, tr, Theme.SideText,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        public static Color StatusColor(InstalledModule m)
        {
            if (m.RestartNeeded) return Theme.Warn;
            if (m.Error != null) return Theme.Bad;
            if (m.IsWidgetOnly) return Theme.Accent;
            if (!m.Running) return Theme.Off;
            var h = m.Instance as IModuleHealth;
            try { if (h != null && h.HasProblem) return Theme.Warn; } catch { }
            return Theme.Ok;
        }

        void ShowSelected()
        {
            var it = nav.SelectedItem as NavItem;
            if (it == null) return;
            Control page = it.Page;
            if (it.Module != null) page = new ModulePage(mgr, it.Module);
            header.Text = it.Kind == "overview" ? "Module & Updates" : it.Text;
            foreach (Control c in content.Controls.Cast<Control>().ToList())
            {
                content.Controls.Remove(c);
                if (c is ModulePage) ((ModulePage)c).Detach();
            }
            page.Dock = DockStyle.Fill;
            content.Controls.Add(page);
            if (page == overview) overview.Rebuild();
        }

        void SelectModule(InstalledModule m)
        {
            for (int i = 0; i < nav.Items.Count; i++)
                if (((NavItem)nav.Items[i]).Module == m) { nav.SelectedIndex = i; return; }
        }

        public void SelectOverview() { if (nav.Items.Count > 0) nav.SelectedIndex = 0; }

        void UpdateVersionLabel()
        {
            bool up = mgr.SuiteUpdateAvailable;
            ver.Text = up ? "⬆  Update auf " + mgr.Catalog.SuiteVersion + " – hier klicken" : "Ascandir · Version " + Program.Version;
            ver.ForeColor = up ? Theme.Accent : Theme.SideDim;
            ver.Cursor = up ? Cursors.Hand : Cursors.Default;
            ver.Font = up ? Theme.UiBold : Theme.Ui;
        }

        void UpdateBanner()
        {
            bool restart = mgr.AnyRestartNeeded;
            banner.Visible = restart;
            if (restart)
            {
                var names = string.Join(", ", mgr.Modules.Where(x => x.RestartNeeded).Select(x => x.Name).ToArray());
                bannerText.Text = "Änderungen an " + names + " werden nach einem Neustart der Toolsuite aktiv.";
            }
        }

        public void ShowWindow()
        {
            Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && !Program.Exiting)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnFormClosing(e);
        }
    }

    /// <summary>Rahmen um die Einstellungsseite eines Moduls: Kopfzeile mit Status, An/Aus, Widget-Import.</summary>
    public class ModulePage : Panel
    {
        readonly ModuleManager mgr;
        readonly InstalledModule m;
        readonly Label status = new Label();
        readonly CheckBox enabled = new CheckBox();
        readonly System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
        readonly Panel host = new Panel();

        public ModulePage(ModuleManager mgr, InstalledModule m)
        {
            this.mgr = mgr;
            this.m = m;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, WrapContents = false, Padding = new Padding(0, 4, 0, 0) };
            status.AutoSize = true;
            status.Margin = new Padding(0, 7, 18, 0);
            top.Controls.Add(status);
            if (!m.IsWidgetOnly && m.Instance != null)
            {
                enabled.Text = "Modul eingeschaltet";
                enabled.AutoSize = true;
                enabled.Margin = new Padding(0, 6, 18, 0);
                enabled.Checked = mgr.Settings.IsEnabled(m.Id);
                enabled.CheckedChanged += (s, e) => mgr.SetEnabled(m, enabled.Checked);
                top.Controls.Add(enabled);
            }
            if (m.Manifest.Widgets.Count > 0)
            {
                var imp = new Button { Text = m.Manifest.Widgets.Count == 1 ? "Widget in iCUE importieren" : "Widgets in iCUE importieren", AutoSize = true };
                imp.Click += (s, e) => mgr.ImportWidgets(m);
                top.Controls.Add(imp);
            }

            var line = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Theme.Border };
            host.Dock = DockStyle.Fill;
            host.Padding = new Padding(0, 12, 0, 0);

            Control page = null;
            if (m.RestartNeeded && m.Instance == null) page = Info("Wird nach dem Neustart der Toolsuite geladen.");
            else if (m.Instance != null) page = m.Page;
            else if (m.IsWidgetOnly)
                page = Info((string.IsNullOrEmpty(m.Manifest.Description) ? "" : m.Manifest.Description + "\n\n") +
                            "Dieses Modul ist ein reines iCUE-Widget. Du stellst es in iCUE ein: Widget auf die Xeneon Edge ziehen und anklicken.\n" +
                            "Falls es in iCUE noch fehlt: oben auf „Widget in iCUE importieren“ klicken.");
            else page = Info("Das Modul konnte nicht geladen werden.\n\n" + m.Error + "\n\nDetails stehen im Protokoll (Toolsuite → Protokoll öffnen).");
            if (page != null) { page.Dock = DockStyle.Fill; host.Controls.Add(page); }

            Controls.Add(host);
            Controls.Add(line);
            Controls.Add(top);

            Update1();
            t.Interval = 1000;
            t.Tick += (s, e) => Update1();
            t.Start();
        }

        static Control Info(string text)
        {
            return new Label { Text = text, Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 0) };
        }

        void Update1()
        {
            status.Text = "●  " + m.StatusText + "      Version " + (m.PendingVersion != null ? m.Version + " → " + m.PendingVersion : m.Version);
            status.ForeColor = Theme.StatusText(MainForm.StatusColor(m));
        }


        /// <summary>Die Modul-Seite wird wiederverwendet – vor dem Verwerfen des Rahmens herauslösen.</summary>
        public void Detach()
        {
            t.Stop();
            host.Controls.Clear();
        }
    }

    /// <summary>Alle verfügbaren und installierten Module als Karten.</summary>
    public class OverviewPage : Panel
    {
        readonly ModuleManager mgr;
        readonly FlowLayoutPanel cards = new FlowLayoutPanel();
        readonly Label info = new Label();
        readonly Button check = new Button();
        readonly Button updateAll = new Button();
        readonly Dictionary<string, Card> byId = new Dictionary<string, Card>();
        bool busy;

        public OverviewPage(ModuleManager mgr)
        {
            this.mgr = mgr;
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, WrapContents = false };
            check.Text = "Nach Updates suchen";
            check.AutoSize = true;
            check.Click += (s, e) => CheckNow();
            updateAll.Text = "Alle aktualisieren";
            updateAll.AutoSize = true;
            updateAll.Click += (s, e) => UpdateAll();
            info.AutoSize = true;
            info.Margin = new Padding(12, 8, 0, 0);
            info.ForeColor = Theme.Dim;
            top.Controls.Add(check);
            top.Controls.Add(updateAll);
            top.Controls.Add(info);

            cards.Dock = DockStyle.Fill;
            cards.AutoScroll = true;
            cards.FlowDirection = FlowDirection.TopDown;
            cards.WrapContents = false;
            cards.Resize += (s, e) => { foreach (Control c in cards.Controls) c.Width = Math.Max(400, cards.ClientSize.Width - 24); };

            Controls.Add(cards);
            Controls.Add(top);
        }

        public void CheckNow()
        {
            if (busy) return;
            busy = true;
            check.Enabled = false;
            info.Text = "Suche nach Updates …";
            ThreadPool.QueueUserWorkItem(_ =>
            {
                mgr.RefreshCatalog();
                mgr.RunOnUi(() => { busy = false; check.Enabled = true; Rebuild(); });
            });
        }

        void UpdateAll()
        {
            foreach (var rm in mgr.AvailableUpdates())
            {
                if (rm.NeedsNewerSuite) continue;
                Card c;
                if (byId.TryGetValue(rm.Id, out c)) c.Install(rm, false);
            }
            if (mgr.SuiteUpdateAvailable) Program.UpdateSuite(true);
        }

        public void Rebuild()
        {
            // Katalog + installierte zusammenführen
            var ids = new List<string>();
            if (mgr.Catalog != null) foreach (var rm in mgr.Catalog.Modules) if (!ids.Contains(rm.Id)) ids.Add(rm.Id);
            foreach (var m in mgr.Modules) if (!ids.Contains(m.Id)) ids.Add(m.Id);

            var keep = new HashSet<string>(ids);
            keep.Add("__suite");
            foreach (var k in byId.Keys.ToList()) if (!keep.Contains(k)) { cards.Controls.Remove(byId[k]); byId.Remove(k); }
            int i = 0;
            {
                Card sc;
                if (!byId.TryGetValue("__suite", out sc)) { sc = new Card(mgr, "__suite", CheckNow); byId["__suite"] = sc; cards.Controls.Add(sc); }
                cards.Controls.SetChildIndex(sc, i++);
                sc.Width = Math.Max(400, cards.ClientSize.Width - 24);
                sc.Refresh1();
            }

            foreach (var id in ids)
            {
                Card c;
                if (!byId.TryGetValue(id, out c)) { c = new Card(mgr, id, CheckNow); byId[id] = c; cards.Controls.Add(c); }
                cards.Controls.SetChildIndex(c, i++);
                c.Width = Math.Max(400, cards.ClientSize.Width - 24);
                c.Refresh1();
            }

            int n = mgr.AvailableUpdates().Count + (mgr.SuiteUpdateAvailable ? 1 : 0);
            updateAll.Visible = n > 1;
            if (busy) return;
            if (mgr.CatalogError != null) info.Text = "Online-Katalog nicht erreichbar: " + mgr.CatalogError;
            else if (mgr.Catalog == null) info.Text = "Noch nicht nach Updates gesucht.";
            else info.Text = (n == 0 ? (mgr.Modules.Count == 0 ? "Katalog geladen" : "Alles aktuell") : n + (n == 1 ? " Update verfügbar" : " Updates verfügbar")) + "  ·  geprüft " + mgr.Catalog.Fetched.ToString("HH:mm");
        }

        public void RefreshStatus() { foreach (var c in byId.Values) c.RefreshStatusOnly(); }

        /// <summary>Eine Modul-Karte.</summary>
        class Card : Panel, IThemeAware
        {
            readonly ModuleManager mgr;
            readonly string id;
            readonly Label title = new Label();
            readonly Label meta = new Label();
            readonly Label desc = new Label();
            readonly Label status = new Label();
            readonly FlowLayoutPanel buttons = new FlowLayoutPanel();
            readonly ProgressBar bar = new ProgressBar();
            readonly Action checkNow;
            bool working;

            public Card(ModuleManager mgr, string id, Action checkNow)
            {
                this.mgr = mgr;
                this.id = id;
                this.checkNow = checkNow;
                Height = 132;
                Margin = new Padding(0, 0, 0, 12);
                BackColor = Theme.Surface;
                Padding = new Padding(16, 12, 16, 12);
                DoubleBuffered = true;
                Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    using (var path = Theme.Rounded(new Rectangle(0, 0, Width - 1, Height - 1), 8)) using (var p = new Pen(Theme.Border)) e.Graphics.DrawPath(p, path);
                };

                title.Font = Theme.CardTitle; title.AutoSize = true; title.Location = new Point(16, 10);
                meta.AutoSize = true; meta.ForeColor = Theme.Dim; meta.Location = new Point(18, 38);
                desc.Location = new Point(18, 60); desc.Height = 36; desc.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
                status.AutoSize = true; status.Location = new Point(18, 102);
                buttons.FlowDirection = FlowDirection.RightToLeft; buttons.WrapContents = false; buttons.AutoSize = true;
                buttons.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                bar.Anchor = AnchorStyles.Bottom | AnchorStyles.Right; bar.Size = new Size(220, 14); bar.Visible = false;
                Controls.AddRange(new Control[] { title, meta, desc, status, buttons, bar });
                desc.BringToFront();
                Resize += (s, e) => Layout1();
            }

            public void ApplyTheme()
            {
                BackColor = Theme.Surface;
                meta.ForeColor = Theme.Dim;
                RefreshStatusOnly();
                Invalidate();
            }

            void Layout1()
            {
                desc.Width = Width - 36;
                buttons.Location = new Point(Width - buttons.Width - 12, 10);
                bar.Location = new Point(Width - bar.Width - 16, Height - bar.Height - 14);
            }

            RemoteModule Remote { get { return mgr.Catalog != null ? mgr.Catalog.Find(id) : null; } }
            InstalledModule Local { get { return mgr.Find(id); } }

            public void Refresh1()
            {
                buttons.Controls.Clear();
                if (id == "__suite")
                {
                    title.Text = "Xeneon Toolsuite";
                    bool up = mgr.SuiteUpdateAvailable;
                    meta.Text = "Programm   ·   installiert " + Program.Version + (up ? "   ·   verfügbar " + mgr.Catalog.SuiteVersion : "");
                    desc.Text = up && !string.IsNullOrEmpty(mgr.Catalog.SuiteNotes) ? "Neu: " + mgr.Catalog.SuiteNotes
                        : "Die Toolsuite selbst. Sie aktualisiert sich hier mit einem Klick: Sie lädt die neue Version, beendet sich kurz und startet von selbst neu.";
                    if (up) { status.Text = "●  Update verfügbar"; status.ForeColor = Theme.StatusText(Theme.Warn); }
                    else if (mgr.Catalog != null) { status.Text = "●  Aktuell"; status.ForeColor = Theme.StatusText(Theme.Ok); }
                    else { status.Text = mgr.CatalogError != null ? "Update-Server nicht erreichbar" : "Noch nicht nach Updates gesucht"; status.ForeColor = Theme.Dim; }
                    if (up) AddBtn("Toolsuite aktualisieren", true, () => Program.UpdateSuite(true));
                    AddBtn("Nach Updates suchen", false, () => { if (checkNow != null) checkNow(); });
                    Layout1();
                    return;
                }
                var rm = Remote; var lm = Local;
                title.Text = lm != null ? lm.Name : (rm != null ? rm.Name : id);
                string type = (rm != null ? rm.Type : (lm != null && lm.IsWidgetOnly ? "widget" : "module")) == "widget" ? "iCUE-Widget" : "Modul";
                string m = type;
                if (lm != null) m += "   ·   installiert " + (lm.PendingVersion ?? lm.Version);
                if (rm != null && (lm == null || Versions.IsNewer(lm.PendingVersion ?? lm.Version, rm.Version))) m += "   ·   verfügbar " + rm.Version;
                if (rm != null && rm.Size > 0) m += "   ·   " + (rm.Size >= 1048576 ? (rm.Size / 1048576.0).ToString("0.0") + " MB" : (rm.Size / 1024) + " KB");
                meta.Text = m;
                string d = rm != null ? rm.Description : lm.Manifest.Description;
                if (rm != null && !string.IsNullOrEmpty(rm.Notes) && lm != null && Versions.IsNewer(lm.Version, rm.Version)) d = "Neu: " + rm.Notes;
                desc.Text = d;

                bool tooOld = rm != null && rm.NeedsNewerSuite && (lm == null || Versions.IsNewer(lm.PendingVersion ?? lm.Version, rm.Version));
                if (tooOld) desc.Text = "Diese Version braucht Toolsuite " + rm.Requires + ". Aktualisiere zuerst oben die Toolsuite.";
                if (!working)
                {
                    if (tooOld) AddBtn("Erst Toolsuite aktualisieren", true, () => Program.UpdateSuite(true));
                    else if (lm == null && rm != null) AddBtn("Installieren", true, () => Install(rm, true));
                    if (!tooOld && lm != null && rm != null && Versions.IsNewer(lm.PendingVersion ?? lm.Version, rm.Version)) AddBtn("Aktualisieren", true, () => Install(rm, false));
                    if (lm != null)
                    {
                        AddBtn("Entfernen", false, () => Remove(lm));
                        if (!lm.RestartNeeded) AddBtn(lm.IsWidgetOnly ? "Anzeigen" : "Einstellungen", false, () => lm.ShowSettings());
                    }
                    if (rm != null && !string.IsNullOrEmpty(rm.Repo)) AddBtn("GitHub", false, () => { try { Process.Start(rm.Repo); } catch { } });
                }
                RefreshStatusOnly();
                Layout1();
            }

            public void RefreshStatusOnly()
            {
                if (id == "__suite" || working) return;
                var lm = Local;
                if (lm == null) { status.Text = "Nicht installiert"; status.ForeColor = Theme.Dim; return; }
                status.Text = "●  " + lm.StatusText;
                var c = MainForm.StatusColor(lm);
                status.ForeColor = Theme.StatusText(c);
            }

            void AddBtn(string text, bool primary, Action a)
            {
                var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(96, 30), Margin = new Padding(6, 0, 0, 0) };
                if (primary) { b.BackColor = Theme.Accent; b.Font = Theme.UiBold; }
                b.Click += (s, e) => a();
                buttons.Controls.Add(b);
            }

            public void Install(RemoteModule rm, bool fresh)
            {
                if (working) return;
                working = true;
                buttons.Controls.Clear();
                bar.Value = 0; bar.Visible = true;
                status.Text = "Wird heruntergeladen …"; status.ForeColor = Theme.Text;
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    string err = null;
                    try
                    {
                        mgr.Install(rm, p => mgr.RunOnUi(() => { bar.Value = Math.Max(0, Math.Min(100, p)); }), fresh);
                    }
                    catch (Exception e) { err = e.Message; Log.Write("Toolsuite", "Installation " + rm.Name + ": " + e); }
                    mgr.RunOnUi(() =>
                    {
                        working = false;
                        bar.Visible = false;
                        if (err != null) MessageBox.Show(FindForm(), rm.Name + " konnte nicht installiert werden:\n\n" + err, "Xeneon Toolsuite", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        Refresh1();
                    });
                });
            }

            void Remove(InstalledModule lm)
            {
                if (MessageBox.Show(FindForm(), lm.Name + " entfernen?\n\nEinstellungen des Moduls bleiben erhalten, falls du es später wieder installierst." +
                    (lm.Manifest.Widgets.Count > 0 ? "\nDas Widget in iCUE entfernst du bei Bedarf in iCUE selbst." : ""),
                    "Xeneon Toolsuite", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                mgr.Uninstall(lm);
                Refresh1();
            }
        }
    }

    /// <summary>Einstellungen der Toolsuite selbst + Protokoll.</summary>
    public class SuitePage : Panel
    {
        readonly ModuleManager mgr;
        readonly TextBox log = new TextBox();
        readonly Label verText = new Label();
        readonly Button checkBtn = new Button();
        readonly Button updateBtn = new Button();
        bool checking;

        void CheckNow()
        {
            if (checking) return;
            checking = true;
            checkBtn.Enabled = false;
            verText.Text = "Version " + Program.Version + "  –  suche nach Updates …";
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                mgr.RefreshCatalog();
                mgr.RunOnUi(() => { checking = false; checkBtn.Enabled = true; UpdateVersionRow(); });
            });
        }

        public void UpdateVersionRow()
        {
            if (checking) return;
            bool up = mgr.SuiteUpdateAvailable;
            updateBtn.Visible = up;
            if (up) updateBtn.Text = "Auf " + mgr.Catalog.SuiteVersion + " aktualisieren";
            verText.Text = "Version " + Program.Version + "  –  " + (up ? "neue Version " + mgr.Catalog.SuiteVersion + " verfügbar"
                : mgr.Catalog != null ? "aktuell (geprüft " + mgr.Catalog.Fetched.ToString("HH:mm") + ")"
                : mgr.CatalogError != null ? "Update-Server nicht erreichbar" : "noch nicht geprüft");
            verText.ForeColor = up ? Theme.StatusText(Theme.Warn) : Theme.Text;
        }

        public SuitePage(ModuleManager mgr)
        {
            this.mgr = mgr;
            var opts = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(0, 0, 0, 10) };

            var vrow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, 12) };
            verText.AutoSize = true; verText.Font = Theme.UiBold; verText.Margin = new Padding(0, 7, 14, 0);
            checkBtn.Text = "Nach Updates suchen"; checkBtn.AutoSize = true; checkBtn.MinimumSize = new Size(0, 30); checkBtn.Margin = new Padding(0, 0, 8, 0);
            checkBtn.Click += (s, e) => CheckNow();
            updateBtn.Text = "Toolsuite aktualisieren"; updateBtn.AutoSize = true; updateBtn.MinimumSize = new Size(0, 30);
            updateBtn.BackColor = Theme.Accent; updateBtn.Font = Theme.UiBold;
            updateBtn.Click += (s, e) => Program.UpdateSuite(true);
            vrow.Controls.Add(verText); vrow.Controls.Add(checkBtn); vrow.Controls.Add(updateBtn);
            opts.Controls.Add(vrow);
            UpdateVersionRow();

            var drow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, 10) };
            drow.Controls.Add(new Label { Text = "Design:", AutoSize = true, Margin = new Padding(0, 6, 10, 0) });
            var design = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
            design.Items.AddRange(new object[] { "Dunkel", "Hell", "Wie Windows" });
            design.SelectedIndex = mgr.Settings.Theme == Theme.Light ? 1 : mgr.Settings.Theme == Theme.System ? 2 : 0;
            design.SelectedIndexChanged += (s, e) =>
            {
                mgr.Settings.Theme = design.SelectedIndex == 1 ? Theme.Light : design.SelectedIndex == 2 ? Theme.System : Theme.Dark;
                mgr.Settings.Save();
                Theme.Set(mgr.Settings.Theme);
            };
            drow.Controls.Add(design);
            opts.Controls.Add(drow);

            var auto = new CheckBox { Text = "Mit Windows starten (nur im Infobereich)", AutoSize = true, Checked = Program.Autostart };
            auto.CheckedChanged += (s, e) => { try { Program.Autostart = auto.Checked; } catch (Exception ex) { MessageBox.Show(ex.Message); } };
            var upd = new CheckBox { Text = "Beim Start und alle 6 Stunden nach Updates suchen", AutoSize = true, Checked = mgr.Settings.CheckUpdates };
            upd.CheckedChanged += (s, e) => { mgr.Settings.CheckUpdates = upd.Checked; mgr.Settings.Save(); };
            var inst = new CheckBox { Text = "Modul-Updates automatisch herunterladen (aktiv nach dem nächsten Neustart)", AutoSize = true, Checked = mgr.Settings.AutoInstallUpdates };
            inst.CheckedChanged += (s, e) => { mgr.Settings.AutoInstallUpdates = inst.Checked; mgr.Settings.Save(); };
            opts.Controls.Add(auto);
            opts.Controls.Add(upd);
            opts.Controls.Add(inst);

            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 10, 0, 0) };
            row.Controls.Add(Btn("Protokoll öffnen", () => Open(Paths.LogFile)));
            row.Controls.Add(Btn("Installationsordner öffnen", () => Open(Paths.Root)));
            row.Controls.Add(Btn("GitHub-Seite", () => Open(Net.RepoUrl)));
            row.Controls.Add(Btn("Toolsuite neu starten", Program.Restart));
            opts.Controls.Add(row);

            var where = new Label
            {
                AutoSize = true, MaximumSize = new Size(900, 0), Margin = new Padding(0, 12, 0, 0),
                Text = "Speicherort für Toolsuite, Module und alle ihre Daten:  " + Paths.Root +
                       (Paths.UsingFallback ? "\nAchtung: Der Installationsordner ist nicht beschreibbar (z. B. C:\\Program Files). Installiere die Toolsuite in einen anderen Ordner, damit alles dort landet." : "")
            };
            if (Paths.UsingFallback) where.ForeColor = Theme.Bad;
            opts.Controls.Add(where);
            var lbl = new Label { Text = "Protokoll (live):", AutoSize = true, Margin = new Padding(0, 12, 0, 4) };
            opts.Controls.Add(lbl);

            log.Multiline = true; log.ReadOnly = true; log.ScrollBars = ScrollBars.Vertical; log.Dock = DockStyle.Fill;
            log.Font = new Font("Consolas", 9f); log.BorderStyle = BorderStyle.FixedSingle;
            try { if (System.IO.File.Exists(Paths.LogFile)) { var all = System.IO.File.ReadAllLines(Paths.LogFile); log.Lines = all.Skip(Math.Max(0, all.Length - 300)).ToArray(); } } catch { }
            Log.Line += s => mgr.RunOnUi(() =>
            {
                if (log.TextLength > 80000) log.Text = log.Text.Substring(40000);
                log.AppendText(Environment.NewLine + s);
            });

            Controls.Add(log);
            Controls.Add(opts);
        }

        static Button Btn(string t, Action a)
        {
            var b = new Button { Text = t, AutoSize = true, MinimumSize = new Size(0, 30), Margin = new Padding(0, 0, 8, 0) };
            b.Click += (s, e) => a();
            return b;
        }

        static void Open(string target) { try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); } catch { } }
    }
}
