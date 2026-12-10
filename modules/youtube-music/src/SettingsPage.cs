// YouTube Music (Xeneon Toolsuite) – Einstellungsseite im Hauptfenster der Toolsuite
using System;
using System.Drawing;
using System.Windows.Forms;
using Ascandir.Toolsuite;

namespace Ascandir.YouTubeMusic
{
    public class YtmPage : UserControl
    {
        readonly YtmModule mod;
        readonly Label lPlayer = new Label(), lAccount = new Label(), lNow = new Label(), lCodec = new Label(), lWidget = new Label(), lRuntime = new Label();
        readonly ComboBox cbQuality = new ComboBox(), cbLogin = new ComboBox();
        readonly CheckBox chkLoad = new CheckBox();
        readonly Button bLogin = new Button();
        readonly Timer t = new Timer();
        bool loading;

        public YtmPage(YtmModule mod)
        {
            this.mod = mod;
            Theme.Changed += () => { if (IsHandleCreated) try { BeginInvoke((Action)ReColor); } catch { } };
            AutoScroll = true;
            var stack = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };

            // --- Status
            var g1 = Group("Status");
            var t1 = Grid();
            Row(t1, "Player:", lPlayer);
            Row(t1, "Google-Konto:", lAccount, bLogin);
            Row(t1, "Läuft gerade:", lNow);
            Row(t1, "Verbindung zum Widget:", lWidget);
            bLogin.AutoSize = true;
            bLogin.Click += (s, e) =>
            {
                var p = mod.Player;
                if (p != null && p.LoggedIn)
                {
                    if (MessageBox.Show(FindForm(), "Im Player von Google abmelden? Cookies und Verlauf des Players werden gelöscht.", "YouTube Music",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) p.SignOut();
                }
                else mod.ShowPlayer(true);
            };
            var row1 = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            row1.Controls.Add(Btn("Player-Fenster öffnen", () => mod.ShowPlayer(false)));
            Row(t1, "", row1);
            Note(t1, "Der Player ist ein eigenes, unsichtbares Edge-Fenster mit YouTube Music. Melde dich dort einmal mit deinem Google-Konto an, " +
                     "dann gilt dein Premium (keine Werbung, Hintergrundwiedergabe, höhere Qualität). Schließt du das Fenster, läuft die Musik weiter. " +
                     "Die Anmeldung und alle Daten des Players liegen im Datenordner des Moduls.");
            g1.Controls.Add(t1);
            stack.Controls.Add(g1);

            // --- Qualität
            var g2 = Group("Wiedergabe");
            var t2 = Grid();
            cbQuality.DropDownStyle = ComboBoxStyle.DropDownList;
            cbQuality.Width = 220;
            cbQuality.Items.AddRange(new object[] { YtmConfig.QualityText("high"), YtmConfig.QualityText("medium"), YtmConfig.QualityText("low") });
            cbQuality.SelectedIndexChanged += (s, e) =>
            {
                if (loading) return;
                mod.Config.Quality = cbQuality.SelectedIndex == 2 ? "low" : cbQuality.SelectedIndex == 1 ? "medium" : "high";
                mod.SaveConfig(true, false);
            };
            Row(t2, "Audioqualität:", cbQuality);
            Row(t2, "Aktueller Stream:", lCodec);
            Note(t2, "„Immer höchste“ fordert bei jedem Titel die beste Qualität an, die dein Konto bekommt: mit Premium bis 256 kbit/s (AAC, itag 141), " +
                     "ohne Premium bis 160 kbit/s (Opus, itag 251). Musikvideos laufen in der höchsten Auflösung. Die Einstellung gilt ab dem nächsten Titel.");
            chkLoad.AutoSize = true;
            chkLoad.Text = "Player gleich beim Start der Toolsuite laden";
            chkLoad.CheckedChanged += (s, e) => { if (loading) return; mod.Config.LoadOnStart = chkLoad.Checked; mod.SaveConfig(false, false); };
            Row(t2, "", chkLoad);
            g2.Controls.Add(t2);
            stack.Controls.Add(g2);

            // --- Widget
            var g3 = Group("Widget „YouTube Music“");
            var t3 = Grid();
            var row3 = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            row3.Controls.Add(Btn("In iCUE importieren", () => mod.Host.ImportWidgets()));
            row3.Controls.Add(Btn("Vorschau im Browser", () => YtmModule.Open(mod.PreviewUrl)));
            Row(t3, "", row3);
            Note(t3, "In iCUE „YouTube Music“ auf die Xeneon Edge ziehen. Das Widget passt sich an die Größen S und M an: " +
                     "oben die Bereiche (Läuft, Start, Entdecken, Bibliothek, Suche, Warteschlange), unten die Steuerung. Wischen scrollt, Tippen spielt ab oder öffnet.");
            g3.Controls.Add(t3);
            stack.Controls.Add(g3);

            // --- Anmeldung klappt nicht?
            var g4 = Group("Falls die Google-Anmeldung nicht klappt");
            var t4 = Grid();
            cbLogin.DropDownStyle = ComboBoxStyle.DropDownList;
            cbLogin.Width = 220;
            cbLogin.Items.AddRange(new object[] { "Als Microsoft Edge (Standard)", "Als Firefox ausgeben" });
            cbLogin.SelectedIndexChanged += (s, e) =>
            {
                if (loading) return;
                mod.Config.LoginMode = cbLogin.SelectedIndex == 1 ? "firefox" : "edge";
                mod.SaveConfig(true, true);
            };
            Row(t4, "Browser-Kennung:", cbLogin);
            Row(t4, "WebView2 Runtime:", lRuntime);
            Note(t4, "Google blockiert manchmal Anmeldungen in eingebetteten Browsern („Dieser Browser oder diese App ist möglicherweise nicht sicher“). " +
                     "Dann hier „Als Firefox ausgeben“ wählen und die Anmeldung wiederholen. Nach dem Anmelden kannst du es so lassen.");
            g4.Controls.Add(t4);
            stack.Controls.Add(g4);

            Controls.Add(stack);
            LoadValues();
            UpdateUi();
            t.Interval = 1000;
            t.Tick += (s, e) => { if (Visible) UpdateUi(); };
            t.Start();
        }

        // Hinweistexte nach einem Wechsel Dunkel/Hell nachfärben
        void ReColor()
        {
            foreach (var l in notes) l.ForeColor = Theme.Dim;
            UpdateUi();
        }

        void LoadValues()
        {
            loading = true;
            var c = mod.Config;
            cbQuality.SelectedIndex = c.Quality == "low" ? 2 : c.Quality == "medium" ? 1 : 0;
            cbLogin.SelectedIndex = c.LoginMode == "firefox" ? 1 : 0;
            chkLoad.Checked = c.LoadOnStart;
            loading = false;
        }

        public void OnPlayerState()
        {
            if (IsHandleCreated && Visible) try { BeginInvoke((Action)UpdateUi); } catch { }
        }

        void UpdateUi()
        {
            var p = mod.Player;
            var srv = mod.Server;
            if (!mod.Running)
            {
                lPlayer.Text = "Modul ist ausgeschaltet"; lAccount.Text = lNow.Text = lCodec.Text = lWidget.Text = "–"; bLogin.Visible = false;
                lRuntime.Text = "–";
                lPlayer.ForeColor = lWidget.ForeColor = Theme.Text;
                return;
            }
            bLogin.Visible = true;
            if (p == null)
            {
                lPlayer.Text = "wird beim ersten Zugriff des Widgets geladen";
                lAccount.Text = "–"; lNow.Text = "–"; lCodec.Text = "–"; bLogin.Text = "Anmelden …";
            }
            else
            {
                lPlayer.Text = p.RuntimeMissing ? "Microsoft Edge WebView2 Runtime fehlt – bitte von Microsoft installieren (bei Windows 11 normalerweise vorhanden)"
                             : p.Phase == "bereit" ? "bereit" : p.Phase;
                lPlayer.ForeColor = p.Error != null ? Theme.StatusText(Theme.Bad) : Theme.Text;
                lAccount.Text = p.LoggedIn ? (p.Premium ? "angemeldet – Premium aktiv" : "angemeldet (ohne Premium)") : "nicht angemeldet";
                bLogin.Text = p.LoggedIn ? "Abmelden" : "Anmelden …";
                lNow.Text = string.IsNullOrEmpty(p.Title) ? "–" : (p.Playing ? "▶ " : "❚❚ ") + p.Title + (string.IsNullOrEmpty(p.Artist) ? "" : " – " + p.Artist);
                lCodec.Text = string.IsNullOrEmpty(p.Codec) ? "–" : p.Codec;
                lRuntime.Text = string.IsNullOrEmpty(p.BrowserVersion) ? "–" : p.BrowserVersion;
            }
            if (srv == null || !srv.Running) { lWidget.Text = "Port " + mod.Config.Port + " belegt" + (srv != null && srv.Error != null ? " (" + srv.Error + ")" : ""); lWidget.ForeColor = Theme.StatusText(Theme.Bad); }
            else
            {
                bool seen = (DateTime.UtcNow - srv.LastWidgetContact).TotalSeconds < 10;
                lWidget.Text = "bereit (localhost:" + mod.Config.Port + ")" + (seen ? " – Widget verbunden" : "");
                lWidget.ForeColor = Theme.Text;
            }
        }

        static GroupBox Group(string title)
        {
            return new GroupBox { Text = title, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Width = 760, MinimumSize = new Size(760, 0), Padding = new Padding(10, 8, 10, 10), Margin = new Padding(0, 0, 0, 10) };
        }

        static TableLayoutPanel Grid()
        {
            var t = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 3, Location = new Point(10, 22) };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            return t;
        }

        static void Row(TableLayoutPanel t, string label, Control c, Control extra = null)
        {
            int r = t.RowCount;
            t.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 6, 4) }, 0, r);
            if (c is Label) { ((Label)c).AutoSize = true; ((Label)c).MaximumSize = new Size(400, 0); }
            c.Anchor = AnchorStyles.Left;
            c.Margin = new Padding(0, 5, 10, 3);
            t.Controls.Add(c, 1, r);
            if (extra != null) { extra.Anchor = AnchorStyles.Left; t.Controls.Add(extra, 2, r); }
            t.RowCount = r + 1;
        }

        readonly System.Collections.Generic.List<Label> notes = new System.Collections.Generic.List<Label>();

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
