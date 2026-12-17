// Strata Monitor (Xeneon Toolsuite) – Einstellungsseite im Hauptfenster der Toolsuite
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Ascandir.Toolsuite;

namespace Ascandir.StrataMonitor
{
    public class SmPage : UserControl
    {
        readonly SmModule mod;
        readonly Label lServer = new Label(), lStrata = new Label(), lOpenCode = new Label(), lKey = new Label(), lSession = new Label();
        readonly TextBox tStrata = new TextBox(), tControl = new TextBox(), tOpenCode = new TextBox(), tKey = new TextBox();
        readonly NumericUpDown nPort = new NumericUpDown(), nInterval = new NumericUpDown();
        readonly CheckBox cSession = new CheckBox(), cHardware = new CheckBox(), cSpark = new CheckBox();
        readonly Timer t = new Timer();
        readonly List<Label> notes = new List<Label>();

        public SmPage(SmModule mod)
        {
            this.mod = mod;
            Theme.Changed += () => { if (IsHandleCreated) try { BeginInvoke((Action)ReColor); } catch { } };
            AutoScroll = true;
            var stack = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };

            // --- Status
            var g1 = Group("Status");
            var t1 = Grid();
            Row(t1, "Webserver:", lServer);
            Row(t1, "Strata:", lStrata);
            Row(t1, "OpenCode:", lOpenCode);
            Row(t1, "API-Key:", lKey);
            Row(t1, "Letzte Zahlen:", lSession);
            g1.Controls.Add(t1);
            stack.Controls.Add(g1);

            // --- Anschluss
            var g2 = Group("Anschluss");
            var t2 = Grid();
            nPort.Minimum = 1024; nPort.Maximum = 65000; nPort.Width = 90;
            nPort.Value = mod.Config.Port;
            Row(t2, "Port (localhost):", nPort);
            tStrata.Width = 260; tStrata.Text = mod.Config.StrataUrl;
            Row(t2, "Strata-URL:", tStrata);
            tControl.Width = 260; tControl.Text = mod.Config.ControlUrl;
            Row(t2, "Control-Center (nur für den Key):", tControl);
            tOpenCode.Width = 260; tOpenCode.Text = mod.Config.OpenCodeUrl;
            Row(t2, "OpenCode-URL:", tOpenCode);
            tKey.Width = 260; tKey.Text = mod.Config.ApiKey;
            Row(t2, "API-Key (notfalls manuell):", tKey);
            nInterval.Minimum = 1; nInterval.Maximum = 30; nInterval.Width = 70;
            nInterval.Value = mod.Config.IntervalSec;
            Row(t2, "Abstand (Sekunden):", nInterval, Btn("Übernehmen", Apply));
            Note(t2, "Der Key kommt automatisch vom Control-Center. Wenn das nicht läuft,trag den Key hier ein – du findest ihn im Control-Center unter „Netzwerk“. " +
                     "Das Widget in iCUE nutzt fest 47810; ändere den Port nur, wenn er belegt ist, und importiere das Widget danach neu.");
            g2.Controls.Add(t2);
            stack.Controls.Add(g2);

            // --- Widget
            var g3 = Group("Widget „Strata Monitor“");
            var t3 = Grid();
            var row3 = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            row3.Controls.Add(Btn("In iCUE importieren", () => mod.Host.ImportWidgets()));
            row3.Controls.Add(Btn("Vorschau im Browser", () => SmModule.Open(mod.PreviewUrl)));
            Row(t3, "", row3);
            cSession.Checked = mod.Config.ShowSession; cSession.Text = "Bilanz der Chat-Sitzung zeigen";
            cHardware.Checked = mod.Config.ShowHardware; cHardware.Text = "GPU und Arbeitsspeicher zeigen";
            cSpark.Checked = mod.Config.ShowSparkline; cSpark.Text = "Verlauf der letzten Sekunden zeigen";
            foreach (var c in new Control[] { cSession, cHardware, cSpark }) { c.AutoSize = true; c.Margin = new Padding(0, 4, 0, 4); }
            Row(t3, "Anzeige:", cSession);
            Row(t3, "", cHardware);
            Row(t3, "", cSpark);
            Note(t3, "Oben im Widget steht die Zahl der Tokens pro Sekunde (live), darunter die Bilanz der zuletzt geöffneten OpenCode-Sitzung: " +
                     "Eingabe, Ausgabe, Gedanken und Zwischenspeicher. In iCUE zusätzlich: Akzentfarbe, Hintergrund-Deckkraft, Textgröße.");
            g3.Controls.Add(t3);
            stack.Controls.Add(g3);

            Controls.Add(stack);
            UpdateUi();
            t.Interval = 1000;
            t.Tick += (s, e) => { if (Visible) UpdateUi(); };
            t.Start();
        }

        void Apply()
        {
            mod.Config.Port = (int)nPort.Value;
            mod.Config.StrataUrl = tStrata.Text.Trim();
            mod.Config.ControlUrl = tControl.Text.Trim();
            mod.Config.OpenCodeUrl = tOpenCode.Text.Trim();
            mod.Config.ApiKey = tKey.Text.Trim();
            mod.Config.IntervalSec = (int)nInterval.Value;
            mod.Config.ShowSession = cSession.Checked;
            mod.Config.ShowHardware = cHardware.Checked;
            mod.Config.ShowSparkline = cSpark.Checked;
            mod.Config.Save();
            mod.Restart();
        }

        void ReColor()
        {
            foreach (var l in notes) l.ForeColor = Theme.Dim;
            UpdateUi();
        }

        void UpdateUi()
        {
            var srv = mod.Server;
            var p = mod.Poller;
            lServer.ForeColor = lStrata.ForeColor = lOpenCode.ForeColor = lKey.ForeColor = Theme.Text;
            if (!mod.Running) { lServer.Text = "Modul ist ausgeschaltet"; lStrata.Text = lOpenCode.Text = lKey.Text = lSession.Text = "–"; return; }
            if (srv == null || !srv.Running)
            {
                lServer.Text = "Port " + mod.Config.Port + " belegt" + (srv != null && srv.Error != null ? " (" + srv.Error + ")" : "");
                lServer.ForeColor = Theme.StatusText(Theme.Bad);
                lStrata.Text = lOpenCode.Text = lKey.Text = lSession.Text = "–";
                return;
            }
            lServer.Text = "bereit (localhost:" + mod.Config.Port + ")" + (srv.WidgetConnected ? " – Widget gesehen" : "");
            if (p == null) { lStrata.Text = lOpenCode.Text = lSession.Text = "–"; return; }
            bool ok = string.IsNullOrEmpty(p.Error);
            lStrata.Text = ok ? "antwortet (" + mod.Config.StrataUrl + ")" : p.Error;
            if (!ok) lStrata.ForeColor = Theme.StatusText(Theme.Bad);
            lOpenCode.Text = ok || p.Error != null ? "Bilanz aus " + mod.Config.OpenCodeUrl : "–";
            lKey.Text = mod.Config.ApiKey.Length > 0 ? "manuell eingetragen" : (p.Key != null && p.Key.Length > 0 ? "geholt (" + mod.Config.ControlUrl + ")" : "kein Key – Strata gibt nichts her");
            if (p.Key != null && p.Key.Length > 0) lKey.ForeColor = Theme.StatusText(Theme.Ok);
            lSession.Text = ok ? "Sitzung: " + SmModule.Trim(p.SessionTitle, 60) : "–";
        }

        static GroupBox Group(string title)
        {
            return new GroupBox { Text = title, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Width = 760, MinimumSize = new Size(760, 0), Padding = new Padding(10, 8, 10, 10), Margin = new Padding(0, 0, 0, 10) };
        }

        static TableLayoutPanel Grid()
        {
            var t = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 3, Location = new Point(10, 22) };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            return t;
        }

        static void Row(TableLayoutPanel t, string label, Control c, Control extra = null)
        {
            int r = t.RowCount;
            t.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 6, 4) }, 0, r);
            if (c is Label) { ((Label)c).AutoSize = true; ((Label)c).MaximumSize = new Size(500, 0); }
            c.Anchor = AnchorStyles.Left;
            c.Margin = new Padding(0, 5, 10, 3);
            t.Controls.Add(c, 1, r);
            if (extra != null) { extra.Anchor = AnchorStyles.Left; t.Controls.Add(extra, 2, r); }
            t.RowCount = r + 1;
        }

        void Note(TableLayoutPanel t, string text)
        {
            var n = new Label { AutoSize = true, MaximumSize = new Size(720, 0), ForeColor = Theme.Dim, Margin = new Padding(0, 6, 0, 0), Text = text };
            t.Controls.Add(n, 0, t.RowCount);
            t.SetColumnSpan(n, 3);
            t.RowCount++;
            notes.Add(n);
        }

        static Button Btn(string text, Action a)
        {
            var b = new Button { Text = text, AutoSize = true, Margin = new Padding(0, 0, 8, 0) };
            b.Click += (s, e) => a();
            return b;
        }
    }
}
