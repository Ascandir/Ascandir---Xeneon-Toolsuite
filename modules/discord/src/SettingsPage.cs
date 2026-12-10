// Discord Sidekick – Einstellungsseite in der Toolsuite (Einrichtung Schritt für Schritt, Verbindung, Optionen).
using System;
using System.Drawing;
using System.Windows.Forms;
using Ascandir.Toolsuite;

namespace DiscordSidekick
{
    public class SettingsPage : UserControl, IThemeAware
    {
        readonly Module m;
        readonly Label status = new Label();
        readonly TextBox tbId = new TextBox { Width = 260 };
        readonly TextBox tbSecret = new TextBox { Width = 260, UseSystemPasswordChar = true };
        readonly Button btnConnect = new Button { AutoSize = true };
        readonly CheckBox cbMirror = new CheckBox { AutoSize = true, Text = "Discord-Benachrichtigungen zusätzlich als Sprechblase am Tray-Symbol zeigen" };
        readonly CheckBox cbPause = new CheckBox { AutoSize = true, Text = "Sidekick pausieren (keine Verbindung zu Discord)" };
        readonly TableLayoutPanel t = new TableLayoutPanel();
        static readonly Font Bold = new Font("Segoe UI Semibold", 10.5f);
        static readonly Font Head = new Font("Segoe UI Semibold", 12f);

        public SettingsPage(Module m)
        {
            this.m = m;
            Font = new Font("Segoe UI", 9.5f);

            status.Dock = DockStyle.Top; status.Height = 34; status.TextAlign = ContentAlignment.MiddleLeft;
            status.Padding = new Padding(10, 0, 0, 0); status.Font = Bold;

            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(16, 10, 16, 16) };
            t.AutoSize = true; t.ColumnCount = 1; t.Dock = DockStyle.Top;
            scroll.Controls.Add(t);
            Controls.Add(scroll);
            Controls.Add(status);

            Heading("Einrichtung (einmalig, ca. 3 Minuten)");
            Note("Discord lässt Programme nur über eine eigene „Discord-App“ an die Desktop-App. Die legst du einmal kostenlos an – nur du nutzt sie.");
            Step("1.", "Discord-Entwicklerportal öffnen, mit deinem Discord-Konto anmelden, oben rechts auf „New Application“ klicken, einen Namen eingeben (z. B. „Xeneon Sidekick“), Haken setzen und „Create“.",
                 Btn("Entwicklerportal öffnen", () => Module.Open("https://discord.com/developers/applications")));
            Step("2.", "Links auf „OAuth2“ klicken. Unter „Redirects“ auf „Add Redirect“ klicken, http://localhost eintragen und unten „Save Changes“ drücken.",
                 Btn("http://localhost kopieren", () => { try { Clipboard.SetText("http://localhost"); } catch { } }));
            Step("3.", "Auf derselben Seite oben die „Client ID“ kopieren und hier einfügen. Bei „Client Secret“ auf „Reset Secret“ klicken, kopieren und hier einfügen. Beides wird verschlüsselt im Toolsuite-Ordner gespeichert.", null);

            var grid = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Margin = new Padding(28, 0, 0, 6) };
            grid.Controls.Add(new Label { Text = "Client ID", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 10, 0) }, 0, 0);
            grid.Controls.Add(tbId, 1, 0);
            grid.Controls.Add(new Label { Text = "Client Secret", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 10, 0) }, 0, 1);
            grid.Controls.Add(tbSecret, 1, 1);
            var save = Btn("Speichern", SaveApp);
            grid.Controls.Add(save, 1, 2);
            Add(grid);

            Step("4.", "Auf „Mit Discord verbinden“ klicken. In Discord erscheint ein Fenster – dort „Autorisieren“ drücken. Danach meldet sich der Sidekick bei jedem Start von selbst an.", btnConnect);
            btnConnect.Click += (s, e) => { SaveApp(); m.Sk.Reconnect(true); };

            Heading("Widget");
            Note("Das Widget „Discord Sidekick“ ziehst du in iCUE auf eine Seite der Xeneon Edge. Am besten groß (L/XL) für Server, Kanäle, Call und Chat nebeneinander; kleiner geht auch, dann mit Reitern.");
            var wrow = Row();
            wrow.Controls.Add(Btn("Widget in iCUE importieren", () => m.Host.ImportWidgets()));
            wrow.Controls.Add(Btn("Vorschau im Browser", () => Module.Open(m.PreviewUrl)));
            Add(wrow);

            Heading("Optionen");
            cbMirror.Checked = m.Cfg.MirrorNotifications;
            cbMirror.CheckedChanged += (s, e) => { m.Cfg.MirrorNotifications = cbMirror.Checked; m.Cfg.Save(); };
            Add(cbMirror);
            cbPause.Checked = m.Cfg.Paused;
            cbPause.CheckedChanged += (s, e) => m.SetPaused(cbPause.Checked);
            Add(cbPause);
            var orow = Row();
            orow.Controls.Add(Btn("Abmelden", () => m.Sk.Logout()));
            Add(orow);

            Heading("Gut zu wissen");
            Note("• Kanal wechseln, Calls beitreten/verlassen, sehen wer wo ist, Chats mitlesen, Lautstärke pro Person, Stummschalten und Benachrichtigungen laufen über Discords offizielle lokale Schnittstelle.\n" +
                 "• Nachrichten schreiben, Bildschirm teilen und Soundboard erlaubt diese Schnittstelle nicht. „In Discord öffnen“ im Widget springt in der Discord-App direkt in den Kanal.\n" +
                 "• Direktnachrichten listet Discord über die Schnittstelle nicht auf. Wer dir schreibt, landet automatisch unter „Zuletzt“ im Widget.\n" +
                 "• Stumm/Taub und Lautstärken, die der Sidekick setzt, nimmt Discord zurück, wenn die Toolsuite beendet wird.\n" +
                 "• Die Discord-App gehört nur dir. Wollen Freunde den Sidekick nutzen, legen sie eine eigene an (oder du trägst sie im Portal unter „App Testers“ ein).");

            OnState();
        }

        void SaveApp()
        {
            string id = tbId.Text.Trim(), sec = tbSecret.Text.Trim();
            bool changed = id != m.Cfg.ClientId || (sec.Length > 0 && sec != m.Cfg.ClientSecret);
            if (!changed) return;
            if (id != m.Cfg.ClientId) { m.Cfg.AccessToken = ""; m.Cfg.RefreshToken = ""; }
            m.Cfg.ClientId = id;
            if (sec.Length > 0) m.Cfg.ClientSecret = sec;
            m.Cfg.Save();
            m.Sk.Reconnect(false);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            tbId.Text = m.Cfg.ClientId;
            tbSecret.Text = m.Cfg.ClientSecret;
        }

        public void OnState()
        {
            if (!IsHandleCreated) { UpdateUi(); return; }
            try { BeginInvoke(new Action(UpdateUi)); } catch { }
        }

        void UpdateUi()
        {
            var st = m.Sk.State;
            status.Text = m.WebOk ? m.Status : "Port " + Web.Port + " belegt: " + m.WebError;
            Color c = Theme.Warn;
            if (st == Sidekick.Conn.Online && m.WebOk) c = Theme.Ok;
            else if (st == Sidekick.Conn.Error || !m.WebOk) c = Theme.Bad;
            else if (st == Sidekick.Conn.Off) c = Theme.Off;
            Color bg = Theme.Surface2, fg = Theme.StatusText(c);
            status.BackColor = bg; status.ForeColor = fg;
            btnConnect.Text = st == Sidekick.Conn.Online ? "Neu verbinden" : "Mit Discord verbinden";
            btnConnect.Enabled = m.Cfg.HasApp && st != Sidekick.Conn.Authorizing && !m.Cfg.Paused;
        }

        public void ApplyTheme() { UpdateUi(); }

        // ------------------------------------------------ Bausteine

        void Add(Control c) { t.Controls.Add(c, 0, t.RowCount++); }

        void Heading(string text)
        {
            Add(new Label { Text = text, AutoSize = true, Font = Head, Margin = new Padding(0, t.RowCount == 0 ? 0 : 16, 0, 6) });
        }

        void Note(string text)
        {
            Add(new Label { Text = text, AutoSize = true, MaximumSize = new Size(760, 0), ForeColor = Theme.Dim, Margin = new Padding(0, 0, 0, 8) });
        }

        void Step(string num, string text, Control action)
        {
            var row = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Margin = new Padding(0, 0, 0, 8) };
            row.Controls.Add(new Label { Text = num, AutoSize = true, Font = Bold, Margin = new Padding(0, 0, 8, 0) }, 0, 0);
            var inner = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = new Padding(0) };
            inner.Controls.Add(new Label { Text = text, AutoSize = true, MaximumSize = new Size(720, 0), Margin = new Padding(0, 2, 0, 4) });
            if (action != null) inner.Controls.Add(action);
            row.Controls.Add(inner, 1, 0);
            Add(row);
        }

        static FlowLayoutPanel Row() { return new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, 6) }; }

        static Button Btn(string text, Action a)
        {
            var b = new Button { Text = text, AutoSize = true, Margin = new Padding(0, 0, 8, 0), Padding = new Padding(6, 2, 6, 2) };
            b.Click += (s, e) => a();
            return b;
        }
    }
}
