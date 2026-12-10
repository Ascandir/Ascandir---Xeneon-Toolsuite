// Ascandir Xeneon Toolsuite – Farbschema (Dunkel / Hell / wie Windows) für die Toolsuite und alle Modul-Seiten.
// Module rufen Theme.Apply(control) für eigene Fenster auf; Seiten im Hauptfenster werden automatisch eingefärbt.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Ascandir.Toolsuite
{
    /// <summary>Eigene Steuerelemente, die nach dem Einfärben selbst nacharbeiten wollen.</summary>
    public interface IThemeAware { void ApplyTheme(); }

    public static class Theme
    {
        // ---- Modus
        public const string Dark = "dark", Light = "light", System = "system";
        static string mode = Dark;
        public static event Action Changed;
        public static string Mode { get { return mode; } }
        public static bool IsDark { get; private set; }

        static Theme()
        {
            IsDark = true;
            try { SystemEvents.UserPreferenceChanged += (s, e) => { if (mode == System) Set(System); }; } catch { }
        }

        public static void Set(string m)
        {
            mode = (m == Light || m == System) ? m : Dark;
            bool dark = mode == Dark || (mode == System && WindowsUsesDark());
            bool changed = dark != IsDark;
            IsDark = dark;
            if (changed) { var h = Changed; if (h != null) h(); }
        }

        static bool WindowsUsesDark()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    var v = k == null ? null : k.GetValue("AppsUseLightTheme");
                    return v is int && (int)v == 0;
                }
            }
            catch { return false; }
        }

        // ---- Farben (Inhaltsbereich)
        public static Color Bg { get { return IsDark ? C(23, 24, 29) : C(243, 243, 246); } }
        public static Color Surface { get { return IsDark ? C(31, 33, 40) : C(255, 255, 255); } }
        public static Color Surface2 { get { return IsDark ? C(42, 45, 54) : C(255, 255, 255); } }
        public static Color Hover { get { return IsDark ? C(54, 58, 70) : C(232, 234, 240); } }
        public static Color Border { get { return IsDark ? C(56, 60, 72) : C(212, 214, 222); } }
        public static Color Text { get { return IsDark ? C(232, 233, 238) : C(28, 29, 34); } }
        public static Color Dim { get { return IsDark ? C(150, 155, 168) : C(108, 112, 124); } }
        public static Color Accent { get { return C(255, 200, 40); } }
        public static Color AccentBorder { get { return C(214, 160, 10); } }
        public static Color AccentText { get { return C(20, 20, 20); } }
        public static Color BannerBg { get { return IsDark ? C(58, 48, 18) : C(255, 244, 205); } }
        public static Color BannerText { get { return IsDark ? C(255, 220, 120) : C(90, 60, 0); } }

        // ---- Statusfarben (Punkte) und lesbare Schrift dazu
        public static readonly Color Ok = C(80, 200, 120);
        public static readonly Color Warn = C(240, 170, 40);
        public static readonly Color Bad = C(235, 85, 85);
        public static readonly Color Off = C(110, 114, 126);
        public static Color StatusText(Color c)
        {
            if (c == Off) return Dim;
            return IsDark ? c : C(c.R * 7 / 10, c.G * 7 / 10, c.B * 7 / 10);
        }

        // ---- Seitenleiste (immer dunkel)
        public static readonly Color Side = C(16, 17, 21);
        public static readonly Color SideHover = C(32, 35, 43);
        public static readonly Color SideSel = C(44, 48, 59);
        public static readonly Color SideText = C(232, 232, 238);
        public static readonly Color SideDim = C(140, 145, 158);

        // ---- Schriften
        public static Font Ui = new Font("Segoe UI", 9.5f);
        public static Font UiBold = new Font("Segoe UI Semibold", 9.5f);
        public static Font Title = new Font("Segoe UI Semibold", 15f);
        public static Font CardTitle = new Font("Segoe UI Semibold", 12f);

        static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }

        // ================================================================ Einfärben

        enum Role { None, Bg, Surface, Text, Dim, Border }

        /// <summary>Bekannte „Standardfarben“ (WinForms-Systemfarben und beide Paletten) → Rolle. Alles andere gilt als bewusst gesetzt und bleibt.</summary>
        static Role RoleOf(Color c)
        {
            int v = c.ToArgb();
            if (v == SystemColors.Control.ToArgb() || v == C(23, 24, 29).ToArgb() || v == C(243, 243, 246).ToArgb()) return Role.Bg;
            if (v == SystemColors.Window.ToArgb() || v == Color.White.ToArgb() || v == C(31, 33, 40).ToArgb() || v == C(42, 45, 54).ToArgb()) return Role.Surface;
            if (v == SystemColors.ControlText.ToArgb() || v == SystemColors.WindowText.ToArgb() || v == Color.Black.ToArgb()
                || v == C(232, 233, 238).ToArgb() || v == C(28, 29, 34).ToArgb()) return Role.Text;
            if (v == SystemColors.GrayText.ToArgb() || v == C(150, 155, 168).ToArgb() || v == C(108, 112, 124).ToArgb()) return Role.Dim;
            if (v == C(220, 220, 226).ToArgb() || v == C(214, 216, 224).ToArgb() || v == C(56, 60, 72).ToArgb() || v == C(212, 214, 222).ToArgb()) return Role.Border;
            return Role.None;
        }

        static Color ColorFor(Role r)
        {
            switch (r)
            {
                case Role.Bg: return Bg;
                case Role.Surface: return Surface;
                case Role.Text: return Text;
                case Role.Dim: return Dim;
                case Role.Border: return Border;
            }
            return Color.Empty;
        }

        static bool IsSet(Control c, string prop)
        {
            var p = TypeDescriptor.GetProperties(c)[prop];
            return p != null && p.ShouldSerializeValue(c);
        }

        static void MapExplicit(Control c)
        {
            if (IsSet(c, "ForeColor")) { var r = RoleOf(c.ForeColor); if (r != Role.None) c.ForeColor = r == Role.Surface ? Text : r == Role.Bg ? Text : ColorFor(r); }
            if (IsSet(c, "BackColor")) { var r = RoleOf(c.BackColor); if (r != Role.None) c.BackColor = r == Role.Text || r == Role.Dim ? Bg : ColorFor(r); }
        }

        static readonly ConditionalWeakTable<Control, object> hooked = new ConditionalWeakTable<Control, object>();

        /// <summary>Färbt ein Steuerelement samt allen Kindern ein – auch solche, die später hinzukommen.</summary>
        public static void Apply(Control root)
        {
            if (root == null) return;
            try { ApplyOne(root); } catch { }
            foreach (Control child in root.Controls) Apply(child);
            var aware = root as IThemeAware;
            if (aware != null) try { aware.ApplyTheme(); } catch { }
        }

        static void ApplyOne(Control c)
        {
            object dummy;
            bool first = !hooked.TryGetValue(c, out dummy);
            if (first)
            {
                hooked.Add(c, true);
                c.ControlAdded += (s, e) => Apply(e.Control);
                c.HandleCreated += (s, e) => NativeTheme(c);
            }

            if (c is Form)
            {
                var f = (Form)c;
                f.BackColor = Bg; f.ForeColor = Text;
                NativeTheme(f);
                return;
            }
            if (c is Button) { StyleButton((Button)c); return; }
            if (c is TextBoxBase)
            {
                var t = (TextBoxBase)c;
                t.BackColor = t.Multiline ? Surface : Surface2;
                t.ForeColor = Text;
                if (t.BorderStyle == BorderStyle.Fixed3D) t.BorderStyle = BorderStyle.FixedSingle;
                NativeTheme(t);
                return;
            }
            if (c is ListView) { StyleListView((ListView)c, first); return; }
            if (c is ListBox)
            {
                var l = (ListBox)c;
                if (l.DrawMode != DrawMode.Normal) return; // selbst gezeichnet (z. B. Seitenleiste)
                l.BackColor = Surface; l.ForeColor = Text; NativeTheme(l);
                return;
            }
            if (c is ComboBox)
            {
                var cb = (ComboBox)c;
                cb.FlatStyle = FlatStyle.Flat; cb.BackColor = Surface2; cb.ForeColor = Text; NativeTheme(cb);
                return;
            }
            if (c is NumericUpDown)
            {
                var n = (NumericUpDown)c;
                n.BackColor = Surface2; n.ForeColor = Text; n.BorderStyle = BorderStyle.FixedSingle;
                return;
            }
            if (c is TabPage)
            {
                var tp = (TabPage)c;
                tp.UseVisualStyleBackColor = false; tp.BackColor = Bg; tp.ForeColor = Text;
                return;
            }
            if (c is TabControl)
            {
                var tc = (TabControl)c;
                if (!(tc is ThemedTabControl) && first)
                {
                    tc.DrawMode = TabDrawMode.OwnerDrawFixed;
                    tc.DrawItem += (s, e) => ThemedTabControl.PaintTab(tc, e.Graphics, e.Index);
                }
                tc.Invalidate();
                return;
            }
            if (c is GroupBox)
            {
                var g = (GroupBox)c;
                MapExplicit(g);
                if (first) { g.Paint += PaintGroup; g.Resize += (s, e) => g.Invalidate(); }
                g.Invalidate();
                return;
            }
            if (c is CheckBox || c is RadioButton)
            {
                MapExplicit(c);
                return;
            }
            if (c is ScrollableControl && ((ScrollableControl)c).AutoScroll) NativeTheme(c);
            MapExplicit(c);
        }

        static void StyleButton(Button b)
        {
            bool primary = b.BackColor.ToArgb() == Accent.ToArgb();
            b.FlatStyle = FlatStyle.Flat;
            b.UseVisualStyleBackColor = false;
            if (primary)
            {
                b.ForeColor = AccentText;
                b.FlatAppearance.BorderColor = AccentBorder;
                b.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 214, 90);
                b.FlatAppearance.MouseDownBackColor = Color.FromArgb(230, 176, 20);
            }
            else
            {
                b.BackColor = Surface2;
                b.ForeColor = Text;
                b.FlatAppearance.BorderColor = Border;
                b.FlatAppearance.MouseOverBackColor = Hover;
                b.FlatAppearance.MouseDownBackColor = Border;
            }
            if (b.Height < 26 && b.AutoSize) b.MinimumSize = new Size(b.MinimumSize.Width, 28);
        }

        static void StyleListView(ListView l, bool first)
        {
            l.BackColor = Surface;
            l.ForeColor = Text;
            l.BorderStyle = BorderStyle.FixedSingle;
            if (first && l.View == View.Details)
            {
                l.OwnerDraw = true;
                l.DrawColumnHeader += (s, e) =>
                {
                    using (var b = new SolidBrush(Surface2)) e.Graphics.FillRectangle(b, e.Bounds);
                    using (var p = new Pen(Border)) { e.Graphics.DrawLine(p, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1); e.Graphics.DrawLine(p, e.Bounds.Right - 1, e.Bounds.Top + 4, e.Bounds.Right - 1, e.Bounds.Bottom - 5); }
                    var r = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 10, e.Bounds.Height);
                    TextRenderer.DrawText(e.Graphics, e.Header.Text, UiBold, r, Dim, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                };
                l.DrawItem += (s, e) => { e.DrawDefault = true; };
                l.DrawSubItem += (s, e) => { e.DrawDefault = true; };
                // letzte Spalte bis zum Rand ziehen, damit kein heller Rest im Kopf bleibt
                EventHandler fill = (s, e) =>
                {
                    if (l.Columns.Count == 0) return;
                    int used = 0;
                    for (int i = 0; i < l.Columns.Count - 1; i++) used += l.Columns[i].Width;
                    int w = l.ClientSize.Width - used;
                    var last = l.Columns[l.Columns.Count - 1];
                    if (w > 60 && last.Width != w) last.Width = w;
                };
                l.Resize += fill;
                l.HandleCreated += fill;
                fill(l, EventArgs.Empty);
            }
            NativeTheme(l);
            l.Invalidate();
        }

        static void PaintGroup(object sender, PaintEventArgs e)
        {
            var g = (GroupBox)sender;
            var gr = e.Graphics;
            Color bg = g.BackColor;
            gr.Clear(bg);
            var ts = TextRenderer.MeasureText(gr, g.Text, UiBold, Size.Empty, TextFormatFlags.NoPadding);
            int top = ts.Height / 2;
            gr.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Rounded(new Rectangle(0, top, g.Width - 1, g.Height - top - 1), 6))
            using (var p = new Pen(Border)) gr.DrawPath(p, path);
            if (!string.IsNullOrEmpty(g.Text))
            {
                var tr = new Rectangle(10, 0, ts.Width + 8, ts.Height);
                using (var b = new SolidBrush(bg)) gr.FillRectangle(b, tr);
                TextRenderer.DrawText(gr, g.Text, UiBold, new Point(14, 0), Text, bg, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }
        }

        public static GraphicsPath Rounded(Rectangle r, int radius)
        {
            var p = new GraphicsPath();
            int d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // ================================================================ Windows-eigene Teile (Titelleiste, Bildlaufleisten)

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr hwnd, string app, string idList);
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr w, IntPtr l);

        static void NativeTheme(Control c)
        {
            if (!c.IsHandleCreated) return;
            try
            {
                if (c is Form)
                {
                    int on = IsDark ? 1 : 0;
                    if (DwmSetWindowAttribute(c.Handle, 20, ref on, 4) != 0) DwmSetWindowAttribute(c.Handle, 19, ref on, 4);
                    return;
                }
                string t = c is ComboBox ? (IsDark ? "DarkMode_CFD" : "CFD") : (IsDark ? "DarkMode_Explorer" : "Explorer");
                SetWindowTheme(c.Handle, t, null);
                if (c is ListView)
                {
                    IntPtr header = SendMessage(c.Handle, 0x101F /*LVM_GETHEADER*/, IntPtr.Zero, IntPtr.Zero);
                    if (header != IntPtr.Zero) SetWindowTheme(header, IsDark ? "DarkMode_ItemsView" : "ItemsView", null);
                }
            }
            catch { }
        }

        // ================================================================ Menüs (Tray)

        public static ToolStripRenderer MenuRenderer() { return new MenuRender(); }

        class MenuRender : ToolStripProfessionalRenderer
        {
            public MenuRender() : base(new MenuColors()) { RoundedEdges = false; }
            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = e.Item.Enabled ? Text : Dim;
                base.OnRenderItemText(e);
            }
            protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { e.ArrowColor = Dim; base.OnRenderArrow(e); }
            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
            {
                var r = new Rectangle(e.ImageRectangle.X - 2, e.ImageRectangle.Y - 2, e.ImageRectangle.Width + 4, e.ImageRectangle.Height + 4);
                using (var b = new SolidBrush(Hover)) e.Graphics.FillRectangle(b, r);
                using (var p = new Pen(Accent, 2f))
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    e.Graphics.DrawLines(p, new[] { new Point(r.X + 4, r.Y + r.Height / 2), new Point(r.X + r.Width / 2 - 1, r.Bottom - 5), new Point(r.Right - 4, r.Y + 4) });
                }
            }
        }

        class MenuColors : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground { get { return Surface; } }
            public override Color ImageMarginGradientBegin { get { return Surface; } }
            public override Color ImageMarginGradientMiddle { get { return Surface; } }
            public override Color ImageMarginGradientEnd { get { return Surface; } }
            public override Color MenuBorder { get { return Border; } }
            public override Color MenuItemBorder { get { return Hover; } }
            public override Color MenuItemSelected { get { return Hover; } }
            public override Color MenuItemSelectedGradientBegin { get { return Hover; } }
            public override Color MenuItemSelectedGradientEnd { get { return Hover; } }
            public override Color MenuItemPressedGradientBegin { get { return Hover; } }
            public override Color MenuItemPressedGradientEnd { get { return Hover; } }
            public override Color SeparatorDark { get { return Border; } }
            public override Color SeparatorLight { get { return Border; } }
            public override Color CheckBackground { get { return Hover; } }
            public override Color CheckSelectedBackground { get { return Hover; } }
            public override Color CheckPressedBackground { get { return Hover; } }
        }
    }

    /// <summary>Reiter-Leiste, die im Dark Mode komplett dunkel ist (die Windows-Reiter bleiben sonst hell).</summary>
    public class ThemedTabControl : TabControl
    {
        public ThemedTabControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SizeMode = TabSizeMode.Fixed;
            ItemSize = new Size(140, 34);
            Font = Theme.Ui;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Theme.Bg);
            for (int i = 0; i < TabCount; i++) PaintTab(this, g, i);
            var strip = GetTabRect(0);
            using (var p = new Pen(Theme.Border)) g.DrawLine(p, 0, strip.Bottom, Width, strip.Bottom);
        }

        internal static void PaintTab(TabControl tc, Graphics g, int i)
        {
            if (i < 0 || i >= tc.TabCount) return;
            var r = tc.GetTabRect(i);
            bool sel = tc.SelectedIndex == i;
            using (var b = new SolidBrush(sel ? Theme.Surface : Theme.Bg)) g.FillRectangle(b, r);
            if (sel) using (var b = new SolidBrush(Theme.Accent)) g.FillRectangle(b, r.X + 10, r.Bottom - 3, r.Width - 20, 3);
            TextRenderer.DrawText(g, tc.TabPages[i].Text, sel ? Theme.UiBold : Theme.Ui, r, sel ? Theme.Text : Theme.Dim,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        protected override void OnSelectedIndexChanged(EventArgs e) { base.OnSelectedIndexChanged(e); Invalidate(); }
    }
}
