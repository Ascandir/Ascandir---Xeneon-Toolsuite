using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Ascandir.Toolsuite;

namespace EdgeSwitcher
{
    /// <summary>Textfeld, das eine Tastenkombination aufnimmt.</summary>
    public class HotkeyBox : TextBox
    {
        Hotkey value = new Hotkey();
        public event EventHandler HotkeyChanged;

        public HotkeyBox()
        {
            ReadOnly = true;
            BackColor = SystemColors.Window;
            Cursor = Cursors.Hand;
            ShortcutsEnabled = false;
        }

        public Hotkey Value
        {
            get { return value; }
            set { this.value = value ?? new Hotkey(); Text = this.value.ToString(); }
        }

        protected override bool IsInputKey(Keys keyData) { return true; }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Text = "Kombination drücken …";
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Text = value.ToString();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            OnCombo(keyData);
            return true;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            e.SuppressKeyPress = true;
            e.Handled = true;
        }

        void OnCombo(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            if (key == Keys.ControlKey || key == Keys.ShiftKey || key == Keys.Menu || key == Keys.LWin || key == Keys.RWin
                || key == Keys.LControlKey || key == Keys.RControlKey || key == Keys.LShiftKey || key == Keys.RShiftKey
                || key == Keys.LMenu || key == Keys.RMenu)
            {
                return; // nur Modifier – warten
            }
            if (key == Keys.Escape && (keyData & Keys.Modifiers) == 0)
            {
                Parent.SelectNextControl(this, true, true, true, true);
                return;
            }
            var hk = new Hotkey();
            hk.Key = (int)key;
            hk.Ctrl = (keyData & Keys.Control) != 0;
            hk.Alt = (keyData & Keys.Alt) != 0;
            hk.Shift = (keyData & Keys.Shift) != 0;
            value = hk;
            Text = hk.ToString();
            var h = HotkeyChanged; if (h != null) h(this, EventArgs.Empty);
        }
    }

    /// <summary>Kleine Helfer für Icons von EXE-Dateien.</summary>
    public static class IconCache
    {
        static readonly Dictionary<string, Image> cache = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);

        public static Image Get(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            Image img;
            if (cache.TryGetValue(path, out img)) return img;
            try
            {
                if (File.Exists(path))
                {
                    using (var ico = Icon.ExtractAssociatedIcon(path))
                        if (ico != null) img = new Icon(ico, 16, 16).ToBitmap();
                }
            }
            catch { }
            cache[path] = img;
            return img;
        }
    }

    /// <summary>Liste der laufenden Programme zum Auswählen.</summary>
    public class ProcessPickerForm : Form
    {
        class Entry { public string Exe; public string Path; public string Title; public bool HasWindow; }

        readonly ListView list = new ListView();
        readonly TextBox search = new TextBox();
        readonly CheckBox showAll = new CheckBox();
        readonly ImageList images = new ImageList();
        List<Entry> entries = new List<Entry>();

        public string SelectedExe { get; private set; }
        public string SelectedPath { get; private set; }

        public ProcessPickerForm()
        {
            Text = "Laufendes Programm auswählen";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(760, 520);
            MinimumSize = new Size(500, 300);
            Font = new Font("Segoe UI", 9f);
            ShowInTaskbar = false;
            MinimizeBox = false;

            var top = new TableLayoutPanel { Dock = DockStyle.Top, Height = 34, ColumnCount = 4, Padding = new Padding(6, 6, 6, 0) };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            top.Controls.Add(new Label { Text = "Suchen:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 4, 4, 0) }, 0, 0);
            search.Dock = DockStyle.Fill;
            search.TextChanged += (s, e) => Fill();
            top.Controls.Add(search, 1, 0);
            showAll.Text = "Auch Hintergrund-Prozesse";
            showAll.AutoSize = true;
            showAll.Margin = new Padding(10, 3, 6, 0);
            showAll.CheckedChanged += (s, e) => Fill();
            top.Controls.Add(showAll, 2, 0);
            var refresh = new Button { Text = "Aktualisieren", AutoSize = true };
            refresh.Click += (s, e) => Reload();
            top.Controls.Add(refresh, 3, 0);

            images.ColorDepth = ColorDepth.Depth32Bit;
            images.ImageSize = new Size(16, 16);
            list.SmallImageList = images;
            list.View = View.Details;
            list.FullRowSelect = true;
            list.MultiSelect = false;
            list.HideSelection = false;
            list.Dock = DockStyle.Fill;
            list.Columns.Add("Programm", 170);
            list.Columns.Add("Fenstertitel", 260);
            list.Columns.Add("Pfad", 300);
            list.DoubleClick += (s, e) => Accept();

            var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 42, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(6) };
            var cancel = new Button { Text = "Abbrechen", DialogResult = DialogResult.Cancel, AutoSize = true };
            var ok = new Button { Text = "Übernehmen", AutoSize = true };
            ok.Click += (s, e) => Accept();
            bottom.Controls.Add(cancel);
            bottom.Controls.Add(ok);
            AcceptButton = ok;
            CancelButton = cancel;

            var pad = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6) };
            pad.Controls.Add(list);
            Controls.Add(pad);
            Controls.Add(top);
            Controls.Add(bottom);

            Shown += (s, e) => { Reload(); search.Focus(); };
            Theme.Apply(this);
        }

        void Reload()
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                // Fenstertitel pro Prozess sammeln
                var titles = new Dictionary<uint, string>();
                try { Native.EnumWindows((h, l) =>
                {
                    if (!Native.IsWindowVisible(h)) return true;
                    int len = Native.GetWindowTextLength(h);
                    if (len <= 0) return true;
                    var sb = new StringBuilder(len + 1);
                    Native.GetWindowText(h, sb, sb.Capacity);
                    uint pid;
                    Native.GetWindowThreadProcessId(h, out pid);
                    if (!titles.ContainsKey(pid)) titles[pid] = sb.ToString();
                    return true;
                }, IntPtr.Zero); } catch { }

                var byExe = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
                int self = Process.GetCurrentProcess().Id;
                foreach (var p in Process.GetProcesses())
                {
                    try
                    {
                        if (p.Id == self || p.Id <= 4) continue;
                        string path = Native.GetProcessPath(p.Id);
                        string exe = path != null ? System.IO.Path.GetFileName(path) : p.ProcessName + ".exe";
                        string title;
                        bool hasWin = titles.TryGetValue((uint)p.Id, out title);
                        Entry e;
                        if (byExe.TryGetValue(exe, out e))
                        {
                            if (hasWin && !e.HasWindow) { e.HasWindow = true; e.Title = title; }
                            if (e.Path == null) e.Path = path;
                        }
                        else byExe[exe] = new Entry { Exe = exe, Path = path, Title = title ?? "", HasWindow = hasWin };
                    }
                    catch { }
                    finally { p.Dispose(); }
                }
                entries = new List<Entry>(byExe.Values);
                entries.Sort((a, b) =>
                {
                    int c = b.HasWindow.CompareTo(a.HasWindow);
                    return c != 0 ? c : string.Compare(a.Exe, b.Exe, StringComparison.OrdinalIgnoreCase);
                });
                Fill();
            }
            finally { Cursor = Cursors.Default; }
        }

        void Fill()
        {
            list.BeginUpdate();
            list.Items.Clear();
            images.Images.Clear();
            string q = search.Text.Trim();
            foreach (var e in entries)
            {
                if (!showAll.Checked && !e.HasWindow) continue;
                if (q.Length > 0 && e.Exe.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0
                    && (e.Title ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
                var it = new ListViewItem(e.Exe);
                it.SubItems.Add(e.Title ?? "");
                it.SubItems.Add(e.Path ?? "(kein Zugriff)");
                it.Tag = e;
                var img = IconCache.Get(e.Path);
                if (img != null) { images.Images.Add(img); it.ImageIndex = images.Images.Count - 1; }
                list.Items.Add(it);
            }
            list.EndUpdate();
            if (list.Items.Count > 0) list.Items[0].Selected = true;
        }

        void Accept()
        {
            if (list.SelectedItems.Count == 0) return;
            var e = (Entry)list.SelectedItems[0].Tag;
            SelectedExe = e.Exe;
            SelectedPath = e.Path ?? "";
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    /// <summary>Auswahl des Ziels: Seite 1..n oder Desktop-Modus.</summary>
    public class TargetPicker : FlowLayoutPanel
    {
        readonly RadioButton rbPage = new RadioButton { Text = "Seite", AutoSize = true, Checked = true, Margin = new Padding(0, 5, 2, 0) };
        readonly NumericUpDown num = new NumericUpDown { Minimum = 1, Maximum = 20, Value = 1, Width = 55 };
        readonly RadioButton rbDesk = new RadioButton { Text = "Desktop-Modus", AutoSize = true, Margin = new Padding(16, 5, 2, 0) };
        readonly RadioButton rbNothing;
        public event EventHandler Changed;

        public TargetPicker(bool allowNothing)
        {
            AutoSize = true;
            WrapContents = false;
            Margin = new Padding(0);
            Controls.Add(rbPage);
            Controls.Add(num);
            Controls.Add(rbDesk);
            if (allowNothing)
            {
                rbNothing = new RadioButton { Text = "Nichts tun", AutoSize = true, Margin = new Padding(16, 5, 2, 0) };
                Controls.Add(rbNothing);
                rbNothing.CheckedChanged += Fire;
            }
            rbPage.CheckedChanged += Fire;
            rbDesk.CheckedChanged += Fire;
            num.ValueChanged += (s, e) => { rbPage.Checked = true; Fire(s, e); };
        }

        void Fire(object s, EventArgs e)
        {
            num.Enabled = rbPage.Checked;
            var h = Changed; if (h != null) h(this, EventArgs.Empty);
        }

        public int MaxPage { set { num.Maximum = Math.Max(1, value); } }

        public int Value
        {
            get
            {
                if (rbNothing != null && rbNothing.Checked) return Targets.Nothing;
                if (rbDesk.Checked) return Targets.Desktop;
                return (int)num.Value;
            }
            set
            {
                if (value == Targets.Nothing && rbNothing != null) rbNothing.Checked = true;
                else if (value == Targets.Desktop) rbDesk.Checked = true;
                else
                {
                    rbPage.Checked = true;
                    num.Value = Math.Min(num.Maximum, Math.Max(1, value));
                }
                num.Enabled = rbPage.Checked;
            }
        }
    }

    /// <summary>Regel anlegen / bearbeiten.</summary>
    public class RuleEditForm : Form
    {
        readonly TextBox exe = new TextBox { Width = 260 };
        readonly TargetPicker target = new TargetPicker(false);
        string path = "";

        public RuleEditForm(Rule r, int pageCount)
        {
            Text = r == null ? "Neue Regel" : "Regel bearbeiten";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            Font = new Font("Segoe UI", 9f);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(12);

            var t = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Fill };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            t.Controls.Add(new Label { Text = "Wenn dieses Programm läuft:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 10, 6) }, 0, 0);
            var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            row.Controls.Add(exe);
            var pick = new Button { Text = "Laufende Programme …", AutoSize = true };
            pick.Click += (s, e) =>
            {
                using (var f = new ProcessPickerForm())
                    if (f.ShowDialog(this) == DialogResult.OK) { exe.Text = f.SelectedExe; path = f.SelectedPath; }
            };
            var browse = new Button { Text = "Durchsuchen …", AutoSize = true };
            browse.Click += (s, e) =>
            {
                using (var d = new OpenFileDialog { Filter = "Programme (*.exe)|*.exe", Title = "Programm auswählen" })
                    if (d.ShowDialog(this) == DialogResult.OK) { exe.Text = Path.GetFileName(d.FileName); path = d.FileName; }
            };
            row.Controls.Add(pick);
            row.Controls.Add(browse);
            t.Controls.Add(row, 1, 0);

            t.Controls.Add(new Label { Text = "… dann auf der Edge zeigen:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 10, 6) }, 0, 1);
            target.MaxPage = pageCount;
            t.Controls.Add(target, 1, 1);

            var hint = new Label
            {
                Text = "Tipp: Nur der Dateiname zählt (z. B. Wow.exe). Groß/Kleinschreibung ist egal.",
                AutoSize = true, ForeColor = Theme.Dim, Margin = new Padding(0, 8, 0, 8)
            };
            t.Controls.Add(hint, 0, 2);
            t.SetColumnSpan(hint, 2);

            var btns = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill, Margin = new Padding(0) };
            var cancel = new Button { Text = "Abbrechen", DialogResult = DialogResult.Cancel, AutoSize = true };
            var ok = new Button { Text = "OK", AutoSize = true, MinimumSize = new Size(80, 0) };
            ok.Click += (s, e) =>
            {
                if (exe.Text.Trim().Length == 0) { MessageBox.Show(this, "Bitte ein Programm angeben.", Text); return; }
                DialogResult = DialogResult.OK;
                Close();
            };
            btns.Controls.Add(cancel);
            btns.Controls.Add(ok);
            t.Controls.Add(btns, 0, 3);
            t.SetColumnSpan(btns, 2);

            Controls.Add(t);
            Theme.Apply(this);
            AcceptButton = ok;
            CancelButton = cancel;

            if (r != null) { exe.Text = r.ExeName; path = r.ExePath ?? ""; target.Value = r.Target; }
        }

        public Rule Result
        {
            get
            {
                string name = exe.Text.Trim();
                if (!name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name += ".exe";
                return new Rule { ExeName = name, ExePath = path, Target = target.Value, Enabled = true };
            }
        }
    }
}
