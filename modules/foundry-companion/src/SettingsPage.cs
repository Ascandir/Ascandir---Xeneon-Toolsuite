// FoundryVTT Companion (Xeneon Toolsuite) – Einstellungsseite im Hauptfenster der Toolsuite
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Ascandir.Toolsuite;

namespace Ascandir.FoundryCompanion
{
    public class FcPage : UserControl
    {
        readonly FcModule mod;
        readonly Label lServer = new Label(), lFoundry = new Label(), lChar = new Label(), lWidget = new Label();
        readonly NumericUpDown nPort = new NumericUpDown();
        readonly Timer t = new Timer();
        readonly List<Label> notes = new List<Label>();

        public FcPage(FcModule mod)
        {
            this.mod = mod;
            Theme.Changed += () => { if (IsHandleCreated) try { BeginInvoke((Action)ReColor); } catch { } };
            AutoScroll = true;
            var stack = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };

            // --- Status
            var g1 = Group("Status");
            var t1 = Grid();
            Row(t1, "Webserver:", lServer);
            Row(t1, "Foundry:", lFoundry);
            Row(t1, "Charakter:", lChar);
            Row(t1, "Widget:", lWidget);
            g1.Controls.Add(t1);
            stack.Controls.Add(g1);

            // --- Einrichtung in Foundry
            var g2 = Group("Einrichten in Foundry (einmalig)");
            var t2 = Grid();
            Note(t2, "1. In Foundry unter „Add-on-Module → Modul installieren“ diese Manifest-URL einfügen und das Modul „Ascandir - FoundryVTT Companion“ in deiner Welt aktivieren:");
            var url = new TextBox { Text = FcModule.Manifest, ReadOnly = true, Width = 520 };
            Row(t2, "Manifest-URL:", url, Btn("Kopieren", () => mod.CopyManifest()));
            Note(t2, "2. In Foundry: Spieleinstellungen → Module konfigurieren → Ascandir - FoundryVTT Companion → „Mit Xeneon Toolsuite verbinden“ einschalten. " +
                     "Das ist eine Einstellung nur für diesen Browser, deine Mitspieler merken davon nichts.");
            Note(t2, "3. Chrome bzw. Edge fragen beim ersten Mal, ob die Foundry-Seite auf Apps auf diesem Gerät zugreifen darf: Zulassen. " +
                     "Danach steht oben bei „Foundry“ verbunden. Der Browser mit Foundry muss offen bleiben (er darf im Hintergrund oder auf einem anderen Monitor sein).");
            g2.Controls.Add(t2);
            stack.Controls.Add(g2);

            // --- Widget
            var g3 = Group("Widget „FoundryVTT Companion“");
            var t3 = Grid();
            var row3 = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            row3.Controls.Add(Btn("In iCUE importieren", () => mod.Host.ImportWidgets()));
            row3.Controls.Add(Btn("Vorschau im Browser", () => FcModule.Open(mod.PreviewUrl)));
            row3.Controls.Add(Btn("Bilder-Zwischenspeicher leeren", () => { if (mod.Server != null) mod.Server.ClearCache(); }));
            Row(t3, "", row3);
            Note(t3, "In iCUE „FoundryVTT Companion“ auf die Xeneon Edge ziehen. Das Widget passt sich an S, M, L und XL an. " +
                     "Oben Trefferpunkte und Werte, darunter Übersicht, Zauber, Merkmale und Inventar. Antippen zeigt die Beschreibung, " +
                     "Attribute, Rettungswürfe und Fertigkeiten würfeln direkt in Foundry (Vorteil/Nachteil oben umschaltbar).");
            g3.Controls.Add(t3);
            stack.Controls.Add(g3);

            // --- Anschluss
            var g4 = Group("Anschluss");
            var t4 = Grid();
            nPort.Minimum = 1024; nPort.Maximum = 65000; nPort.Width = 90;
            nPort.Value = mod.Config.Port;
            Row(t4, "Port (localhost):", nPort, Btn("Übernehmen", () =>
            {
                mod.Config.Port = (int)nPort.Value;
                mod.Config.Save();
                mod.Restart();
            }));
            Note(t4, "Nur ändern, wenn 47803 schon belegt ist. Dann denselben Port in Foundry unter „Toolsuite-Port“ eintragen. " +
                     "Das Widget in iCUE nutzt fest 47803.");
            g4.Controls.Add(t4);
            stack.Controls.Add(g4);

            Controls.Add(stack);
            UpdateUi();
            t.Interval = 1000;
            t.Tick += (s, e) => { if (Visible) UpdateUi(); };
            t.Start();
        }

        void ReColor()
        {
            foreach (var l in notes) l.ForeColor = Theme.Dim;
            UpdateUi();
        }

        void UpdateUi()
        {
            var srv = mod.Server;
            lServer.ForeColor = lFoundry.ForeColor = Theme.Text;
            if (!mod.Running) { lServer.Text = "Modul ist ausgeschaltet"; lFoundry.Text = lChar.Text = lWidget.Text = "–"; return; }
            if (srv == null || !srv.Running)
            {
                lServer.Text = "Port " + mod.Config.Port + " belegt" + (srv != null && srv.Error != null ? " (" + srv.Error + ")" : "");
                lServer.ForeColor = Theme.StatusText(Theme.Bad);
                lFoundry.Text = lChar.Text = lWidget.Text = "–";
                return;
            }
            lServer.Text = "bereit (localhost:" + mod.Config.Port + ")";
            if (srv.FoundryConnected)
            {
                lFoundry.Text = "verbunden" + (string.IsNullOrEmpty(srv.World) ? "" : " – Welt „" + srv.World + "“") + (string.IsNullOrEmpty(srv.User) ? "" : ", Spieler " + srv.User);
                lChar.Text = string.IsNullOrEmpty(srv.Character) ? "keiner (dir gehört in Foundry kein Charakter)" : srv.Character;
            }
            else
            {
                lFoundry.Text = "nicht verbunden – Foundry im Browser öffnen und die Verbindung einschalten (siehe unten)";
                lChar.Text = "–";
            }
            lWidget.Text = srv.WidgetConnected ? "verbunden" : "noch nicht gesehen";
        }

        static GroupBox Group(string title)
        {
            return new GroupBox { Text = title, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Width = 760, MinimumSize = new Size(760, 0), Padding = new Padding(10, 8, 10, 10), Margin = new Padding(0, 0, 0, 10) };
        }

        static TableLayoutPanel Grid()
        {
            var t = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 3, Location = new Point(10, 22) };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            return t;
        }

        static void Row(TableLayoutPanel t, string label, Control c, Control extra = null)
        {
            int r = t.RowCount;
            t.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 6, 4) }, 0, r);
            if (c is Label) { ((Label)c).AutoSize = true; ((Label)c).MaximumSize = new Size(520, 0); }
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
