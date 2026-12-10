using System;
using System.Drawing;
using System.Windows.Forms;
using Ascandir.Toolsuite;

namespace EdgeSwitcher
{
    /// <summary>Einstellungsseite des Edge Switchers innerhalb der Toolsuite.</summary>
    public class SwitcherPage : UserControl
    {
        readonly AppConfig cfg;
        readonly Switcher sw;
        readonly Module module;
        readonly ListView rules = new ListView();
        readonly ImageList ruleImages = new ImageList();
        readonly Label status = new Label();
        readonly TextBox log = new TextBox();
        readonly TargetPicker defaultTarget = new TargetPicker(true);
        readonly CheckBox cbPause = new CheckBox();
        readonly Timer uiTimer = new Timer();
        bool loading;

        readonly NumericUpDown numPages = new NumericUpDown { Minimum = 1, Maximum = 20, Width = 60 };
        readonly CheckBox cbWrap = new CheckBox { AutoSize = true };
        readonly HotkeyBox hkPrev = new HotkeyBox { Width = 230 };
        readonly HotkeyBox hkNext = new HotkeyBox { Width = 230 };
        readonly HotkeyBox hkMode = new HotkeyBox { Width = 230 };
        readonly NumericUpDown numKeyDelay = new NumericUpDown { Minimum = 30, Maximum = 2000, Increment = 10, Width = 70 };
        readonly NumericUpDown numModeDelay = new NumericUpDown { Minimum = 0, Maximum = 5000, Increment = 100, Width = 70 };
        readonly NumericUpDown numPoll = new NumericUpDown { Minimum = 500, Maximum = 10000, Increment = 250, Width = 70 };
        readonly CheckBox cbForeground = new CheckBox { AutoSize = true };
        readonly CheckBox cbAutoDetect = new CheckBox { AutoSize = true };
        readonly ComboBox cmbMonitor = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
        TargetPicker gotoPicker;

        public SwitcherPage(Module module, AppConfig cfg, Switcher sw)
        {
            this.module = module;
            this.cfg = cfg;
            this.sw = sw;

            var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(14, 5) };
            tabs.TabPages.Add(BuildRulesPage());
            tabs.TabPages.Add(BuildSettingsPage());
            tabs.TabPages.Add(BuildLogPage());

            status.Dock = DockStyle.Bottom;
            status.Height = 28;
            status.TextAlign = ContentAlignment.MiddleLeft;
            status.Padding = new Padding(8, 0, 0, 0);
            status.BackColor = Color.FromArgb(32, 34, 40);
            status.ForeColor = Color.FromArgb(230, 230, 235);

            Controls.Add(tabs);
            Controls.Add(status);

            LoadSettingsIntoUi();
            RefreshRules();
            UpdateStatus();

            uiTimer.Interval = 2000;
            uiTimer.Tick += (s, e) => { if (Visible) UpdateRunningMarks(); };
            uiTimer.Start();
        }

        public void OnStatus() { if (IsHandleCreated) BeginInvoke(new Action(UpdateStatus)); }
        public void OnLog(string s) { if (IsHandleCreated) BeginInvoke(new Action(() => AddLog(s))); }

        // ================= Regeln =================

        TabPage BuildRulesPage()
        {
            var page = new TabPage("Regeln") { Padding = new Padding(10) };
            var intro = new Label
            {
                Dock = DockStyle.Top, Height = 40,
                Text = "Läuft eines dieser Programme, wird die Xeneon Edge auf die gewählte Seite (oder den Desktop-Modus) umgeschaltet.\n" +
                       "Laufen mehrere, gewinnt die Regel, die weiter oben steht."
            };

            ruleImages.ColorDepth = ColorDepth.Depth32Bit;
            ruleImages.ImageSize = new Size(16, 16);
            rules.SmallImageList = ruleImages;
            rules.View = View.Details;
            rules.FullRowSelect = true;
            rules.CheckBoxes = true;
            rules.HideSelection = false;
            rules.MultiSelect = false;
            rules.Dock = DockStyle.Fill;
            rules.Columns.Add("Aktiv / Programm", 260);
            rules.Columns.Add("Edge zeigt", 160);
            rules.Columns.Add("Läuft gerade", 110);
            rules.DoubleClick += (s, e) => EditRule();
            rules.ItemChecked += (s, e) =>
            {
                if (loading) return;
                var r = e.Item.Tag as Rule;
                if (r != null && r.Enabled != e.Item.Checked) { r.Enabled = e.Item.Checked; SaveAndApply(); }
            };

            var side = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 200, FlowDirection = FlowDirection.TopDown, Padding = new Padding(10, 0, 0, 0), WrapContents = false };
            side.Controls.Add(Btn("➕  Laufendes Programm …", AddFromRunning));
            side.Controls.Add(Btn("➕  Neue Regel …", AddRule));
            side.Controls.Add(Btn("✏️  Bearbeiten", EditRule));
            side.Controls.Add(Btn("🗑  Entfernen", RemoveRule));
            side.Controls.Add(new Label { Height = 10 });
            side.Controls.Add(Btn("▲  Nach oben", () => MoveRule(-1)));
            side.Controls.Add(Btn("▼  Nach unten", () => MoveRule(1)));
            side.Controls.Add(new Label { Height = 20 });
            cbPause.Text = "Automatik pausieren";
            cbPause.AutoSize = true;
            cbPause.CheckedChanged += (s, e) => { if (!loading) module.SetPaused(cbPause.Checked); };
            side.Controls.Add(cbPause);

            var bottom = new GroupBox { Text = "Wenn keines der Programme läuft (Standard)", Dock = DockStyle.Bottom, Height = 64, Padding = new Padding(10, 6, 10, 6) };
            defaultTarget.Location = new Point(12, 24);
            defaultTarget.Changed += (s, e) => { if (loading) return; cfg.DefaultTarget = defaultTarget.Value; SaveAndApply(); };
            bottom.Controls.Add(defaultTarget);

            var listHolder = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 4, 0, 8) };
            listHolder.Controls.Add(rules);

            page.Controls.Add(listHolder);
            page.Controls.Add(side);
            page.Controls.Add(bottom);
            page.Controls.Add(intro);
            return page;
        }

        static Button Btn(string text, Action a)
        {
            var b = new Button { Text = text, Width = 185, Height = 30, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0, 0, 0, 6) };
            b.Click += (s, e) => a();
            return b;
        }

        void RefreshRules()
        {
            loading = true;
            int sel = rules.SelectedIndices.Count > 0 ? rules.SelectedIndices[0] : -1;
            rules.BeginUpdate();
            rules.Items.Clear();
            ruleImages.Images.Clear();
            foreach (var r in cfg.Rules)
            {
                var it = new ListViewItem(r.ExeName) { Checked = r.Enabled, Tag = r };
                it.SubItems.Add(Rule.TargetText(r.Target));
                it.SubItems.Add("");
                var img = IconCache.Get(r.ExePath);
                if (img != null) { ruleImages.Images.Add(img); it.ImageIndex = ruleImages.Images.Count - 1; }
                rules.Items.Add(it);
            }
            rules.EndUpdate();
            if (sel >= 0 && sel < rules.Items.Count) rules.Items[sel].Selected = true;
            loading = false;
            UpdateRunningMarks();
        }

        void UpdateRunningMarks()
        {
            var running = sw.RunningNames();
            foreach (ListViewItem it in rules.Items)
            {
                var r = (Rule)it.Tag;
                string v = running.Contains(r.MatchName) ? "● läuft" : "";
                if (it.SubItems[2].Text != v) it.SubItems[2].Text = v;
            }
        }

        Rule Selected { get { return rules.SelectedItems.Count > 0 ? (Rule)rules.SelectedItems[0].Tag : null; } }

        void AddFromRunning()
        {
            using (var f = new ProcessPickerForm())
            {
                if (f.ShowDialog(FindForm()) != DialogResult.OK) return;
                var pre = new Rule { ExeName = f.SelectedExe, ExePath = f.SelectedPath, Target = 1 };
                using (var e = new RuleEditForm(pre, cfg.PageCount))
                {
                    if (e.ShowDialog(FindForm()) != DialogResult.OK) return;
                    cfg.Rules.Add(e.Result);
                }
            }
            RefreshRules();
            SaveAndApply();
        }

        void AddRule()
        {
            using (var e = new RuleEditForm(null, cfg.PageCount))
            {
                if (e.ShowDialog(FindForm()) != DialogResult.OK) return;
                cfg.Rules.Add(e.Result);
            }
            RefreshRules();
            SaveAndApply();
        }

        void EditRule()
        {
            var r = Selected;
            if (r == null) return;
            using (var e = new RuleEditForm(r, cfg.PageCount))
            {
                if (e.ShowDialog(FindForm()) != DialogResult.OK) return;
                var n = e.Result;
                r.ExeName = n.ExeName; r.ExePath = n.ExePath; r.Target = n.Target;
            }
            RefreshRules();
            SaveAndApply();
        }

        void RemoveRule()
        {
            var r = Selected;
            if (r == null) return;
            if (MessageBox.Show(FindForm(), "Regel für \"" + r.ExeName + "\" entfernen?", "Edge Switcher", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            cfg.Rules.Remove(r);
            RefreshRules();
            SaveAndApply();
        }

        void MoveRule(int d)
        {
            var r = Selected;
            if (r == null) return;
            int i = cfg.Rules.IndexOf(r), j = i + d;
            if (j < 0 || j >= cfg.Rules.Count) return;
            cfg.Rules.RemoveAt(i);
            cfg.Rules.Insert(j, r);
            RefreshRules();
            rules.Items[j].Selected = true;
            SaveAndApply();
        }

        void SaveAndApply()
        {
            cfg.Save();
            sw.Reevaluate();
        }

        // ================= Einstellungen =================

        TabPage BuildSettingsPage()
        {
            var page = new TabPage("Einstellungen") { Padding = new Padding(10), AutoScroll = true };
            var stack = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };

            var g1 = Group("1. Tastenkürzel aus iCUE  (iCUE → XENEON EDGE → Screen Setup)");
            var t1 = Grid();
            AddRow(t1, "Vorherige Seite:", hkPrev, TestBtn("Testen", () => Native.SendCombo(hkPrev.Value)));
            AddRow(t1, "Nächste Seite:", hkNext, TestBtn("Testen", () => Native.SendCombo(hkNext.Value)));
            AddRow(t1, "Anzeigemodus wechseln:", hkMode, TestBtn("Testen", () => Native.SendCombo(hkMode.Value)));
            AddNote(t1, "Trag in iCUE genau diese Kombinationen ein (oder klick hier ins Feld und drück die Kombination, die du in iCUE hast). " +
                        "Mit „Testen“ siehst du sofort, ob die Edge reagiert.");
            g1.Controls.Add(t1);
            stack.Controls.Add(g1);

            var g2 = Group("2. Seiten");
            var t2 = Grid();
            AddRow(t2, "Anzahl Seiten auf der Edge:", numPages, null);
            cbWrap.Text = "Blättern läuft im Kreis (von der letzten Seite mit „Nächste“ wieder auf Seite 1)";
            AddRow(t2, "", cbWrap, null);
            var gotoRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            gotoPicker = new TargetPicker(false);
            var gotoBtn = new Button { Text = "Jetzt dorthin", AutoSize = true };
            gotoBtn.Click += (s, e) => sw.GoToAsync(gotoPicker.Value);
            gotoRow.Controls.Add(gotoPicker);
            gotoRow.Controls.Add(gotoBtn);
            AddRow(t2, "Test:", gotoRow, null);
            g2.Controls.Add(t2);
            stack.Controls.Add(g2);

            var g3 = Group("3. Verhalten");
            var t3 = Grid();
            cbForeground.Text = "Programm im Vordergrund hat Vorrang (z. B. beim Alt-Tab zwischen Spiel und Discord)";
            AddRow(t3, "", cbForeground, null);
            AddRow(t3, "Pause zwischen Tastendrücken (ms):", numKeyDelay, null);
            AddRow(t3, "Wartezeit nach Moduswechsel (ms):", numModeDelay, null);
            AddRow(t3, "Prozesse prüfen alle (ms):", numPoll, null);
            g3.Controls.Add(t3);
            stack.Controls.Add(g3);

            var g4 = Group("4. Desktop-/Widget-Modus erkennen (experimentell)");
            var t4 = Grid();
            AddRow(t4, "Edge-Bildschirm:", cmbMonitor, null);
            cbAutoDetect.Text = "Modus vor dem Umschalten automatisch erkennen";
            var checkBtn = TestBtn("Jetzt prüfen", () =>
            {
                string info;
                sw.DetectMode(out info);
                MessageBox.Show(FindForm(), info, "Modus-Erkennung", MessageBoxButtons.OK, MessageBoxIcon.Information);
            });
            AddRow(t4, "", cbAutoDetect, checkBtn);
            var calib = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            var calibPicker = new TargetPicker(false);
            var calibBtn = new Button { Text = "Stimmt so", AutoSize = true };
            calibBtn.Click += (s, e) => { module.Calibrate(calibPicker.Value); };
            calib.Controls.Add(calibPicker);
            calib.Controls.Add(calibBtn);
            AddRow(t4, "Die Edge zeigt gerade:", calib, null);
            AddNote(t4, "Ohne Erkennung merkt sich das Modul selbst, in welchem Modus die Edge ist. Wenn du von Hand umschaltest, " +
                        "kann es sich irren – dann hier (oder im Tray-Menü) abgleichen. Klick „Jetzt prüfen“ einmal im Widget- und einmal " +
                        "im Desktop-Modus: Stimmt beides, kannst du den Haken setzen.");
            g4.Controls.Add(t4);
            stack.Controls.Add(g4);

            if (Module.LegacyApp.IsInstalled)
            {
                var g5 = Group("Alte Einzel-App");
                var t5 = Grid();
                var rm = TestBtn("Alte App entfernen", () => module.RemoveLegacy());
                AddRow(t5, "Edge Switcher (Einzel-App) gefunden:", rm, null);
                AddNote(t5, "Die frühere Einzel-App wird nicht mehr gebraucht – das Modul übernimmt ihre Regeln. Sonst schalten beide gleichzeitig.");
                g5.Controls.Add(t5);
                stack.Controls.Add(g5);
            }

            page.Controls.Add(stack);

            EventHandler changed = (s, e) => { if (!loading) ReadSettingsFromUi(); };
            numPages.ValueChanged += changed;
            cbWrap.CheckedChanged += changed;
            numKeyDelay.ValueChanged += changed;
            numModeDelay.ValueChanged += changed;
            numPoll.ValueChanged += changed;
            cbForeground.CheckedChanged += changed;
            cbAutoDetect.CheckedChanged += changed;
            cmbMonitor.SelectedIndexChanged += changed;
            hkPrev.HotkeyChanged += changed;
            hkNext.HotkeyChanged += changed;
            hkMode.HotkeyChanged += changed;
            numPages.ValueChanged += (s, e) =>
            {
                gotoPicker.MaxPage = (int)numPages.Value;
                calibPicker.MaxPage = (int)numPages.Value;
                defaultTarget.MaxPage = (int)numPages.Value;
            };
            calibPicker.MaxPage = cfg.PageCount;
            return page;
        }

        static GroupBox Group(string title)
        {
            return new GroupBox { Text = title, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Width = 740, MinimumSize = new Size(740, 0), Padding = new Padding(10, 8, 10, 10), Margin = new Padding(0, 0, 0, 10) };
        }

        static TableLayoutPanel Grid()
        {
            var t = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 3, Location = new Point(10, 22) };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            return t;
        }

        static void AddRow(TableLayoutPanel t, string label, Control c, Control extra)
        {
            int r = t.RowCount;
            t.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 6, 4) }, 0, r);
            c.Anchor = AnchorStyles.Left;
            c.Margin = new Padding(0, 3, 6, 3);
            t.Controls.Add(c, 1, r);
            if (extra != null) { extra.Anchor = AnchorStyles.Left; t.Controls.Add(extra, 2, r); }
            t.RowCount = r + 1;
        }

        static void AddNote(TableLayoutPanel t, string text)
        {
            var note = new Label { AutoSize = true, MaximumSize = new Size(700, 0), ForeColor = SystemColors.GrayText, Margin = new Padding(0, 6, 0, 0), Text = text };
            t.Controls.Add(note, 0, t.RowCount);
            t.SetColumnSpan(note, 3);
            t.RowCount++;
        }

        static Button TestBtn(string text, Action a)
        {
            var b = new Button { Text = text, AutoSize = true };
            b.Click += (s, e) => a();
            return b;
        }

        void LoadSettingsIntoUi()
        {
            loading = true;
            numPages.Value = cfg.PageCount;
            cbWrap.Checked = cfg.PagesWrapAround;
            hkPrev.Value = cfg.PrevPage;
            hkNext.Value = cfg.NextPage;
            hkMode.Value = cfg.ToggleMode;
            numKeyDelay.Value = Clamp(cfg.KeyDelayMs, numKeyDelay);
            numModeDelay.Value = Clamp(cfg.ModeSwitchDelayMs, numModeDelay);
            numPoll.Value = Clamp(cfg.PollIntervalMs, numPoll);
            cbForeground.Checked = cfg.PreferForeground;
            cbAutoDetect.Checked = cfg.AutoDetectMode;
            cbPause.Checked = cfg.Paused;
            defaultTarget.MaxPage = cfg.PageCount;
            defaultTarget.Value = cfg.DefaultTarget;
            gotoPicker.MaxPage = cfg.PageCount;

            cmbMonitor.Items.Clear();
            cmbMonitor.Items.Add(new MonitorItem("", "Automatisch (sehr breiter Bildschirm)"));
            int idx = 0;
            foreach (var s in Screen.AllScreens)
            {
                var it = new MonitorItem(s.DeviceName, s.DeviceName.Replace("\\\\.\\", "") + "  –  " + s.Bounds.Width + "×" + s.Bounds.Height + (s.Primary ? "  (Hauptbildschirm)" : ""));
                cmbMonitor.Items.Add(it);
                if (s.DeviceName == cfg.EdgeMonitor) idx = cmbMonitor.Items.Count - 1;
            }
            cmbMonitor.SelectedIndex = idx;
            loading = false;
        }

        public void SyncPause()
        {
            loading = true;
            cbPause.Checked = cfg.Paused;
            loading = false;
            UpdateStatus();
        }

        static decimal Clamp(int v, NumericUpDown n) { return Math.Min(n.Maximum, Math.Max(n.Minimum, v)); }

        class MonitorItem
        {
            public string Id, Name;
            public MonitorItem(string id, string name) { Id = id; Name = name; }
            public override string ToString() { return Name; }
        }

        void ReadSettingsFromUi()
        {
            cfg.PageCount = (int)numPages.Value;
            cfg.PagesWrapAround = cbWrap.Checked;
            cfg.PrevPage = hkPrev.Value;
            cfg.NextPage = hkNext.Value;
            cfg.ToggleMode = hkMode.Value;
            cfg.KeyDelayMs = (int)numKeyDelay.Value;
            cfg.ModeSwitchDelayMs = (int)numModeDelay.Value;
            int oldPoll = cfg.PollIntervalMs;
            cfg.PollIntervalMs = (int)numPoll.Value;
            cfg.PreferForeground = cbForeground.Checked;
            cfg.AutoDetectMode = cbAutoDetect.Checked;
            var mi = cmbMonitor.SelectedItem as MonitorItem;
            cfg.EdgeMonitor = mi != null ? mi.Id : "";
            cfg.Save();
            if (oldPoll != cfg.PollIntervalMs) sw.UpdateInterval();
            RefreshRules();
        }

        // ================= Protokoll =================

        TabPage BuildLogPage()
        {
            var page = new TabPage("Protokoll") { Padding = new Padding(10) };
            log.Multiline = true;
            log.ReadOnly = true;
            log.ScrollBars = ScrollBars.Vertical;
            log.Dock = DockStyle.Fill;
            log.Font = new Font("Consolas", 9f);
            log.BackColor = SystemColors.Window;
            page.Controls.Add(log);
            return page;
        }

        void AddLog(string s)
        {
            if (log.TextLength > 60000) log.Text = log.Text.Substring(30000);
            log.AppendText(s + Environment.NewLine);
        }

        public void UpdateStatus()
        {
            status.Text = (cfg.Paused ? "⏸ PAUSIERT   |   " : "▶ ") + module.Status;
        }
    }
}
