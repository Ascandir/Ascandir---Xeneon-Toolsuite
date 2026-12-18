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
        readonly Label vcStatus = new Label { AutoSize = true, MaximumSize = new Size(760, 0), Margin = new Padding(0, 0, 0, 6) };
        readonly Button btnVc = new Button { AutoSize = true, Margin = new Padding(0, 0, 8, 0), Padding = new Padding(6, 2, 6, 2) };
        readonly Button btnVcRevert = new Button { AutoSize = true, Text = "Zurück zum normalen Vencord", Margin = new Padding(0, 0, 8, 0), Padding = new Padding(6, 2, 6, 2) };
        readonly TextBox vcLog = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Width = 760, Height = 150, Font = new Font("Consolas", 8.5f), Visible = false };
        readonly Timer vcTimer = new Timer { Interval = 2000 };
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

            Heading("Vencord-Begleitplugin (für die Ansicht wie im Client)");
            Note("Discords offizielle Schnittstelle gibt Server-Ordner, die Reihenfolge deiner Serverleiste, Kategorien, Threads, Ungelesenes und deine Direktnachrichten nicht heraus. " +
                 "Das Begleitplugin „AscandirSidekick“ läuft in deinem Vencord und schickt genau das an die Toolsuite – dann sieht das Widget aus wie dein Discord, und du kannst vom Widget aus schreiben.");
            Note("„Einrichten“ baut Vencord mit dem Plugin aus dem offiziellen Quellcode (dauert beim ersten Mal ein paar Minuten) und hängt es in Discord ein. Discord startet dabei einmal neu. " +
                  "Deine Vencord-Einstellungen, Plugins und Themes bleiben im normalen Vencord-Ordner. Node.js, Quellcode und Zwischenspeicher landen im Toolsuite-Ordner unter data\\discord\\vencord.");
            Note("Hinweis: Client-Mods wie Vencord verstoßen offiziell gegen Discords Nutzungsbedingungen – das gilt für dein Vencord schon heute, das Plugin ändert daran nichts.");
            Add(vcStatus);
            var vrow = Row();
            vrow.Controls.Add(btnVc);
            vrow.Controls.Add(btnVcRevert);
            vrow.Controls.Add(Btn("Vencord-Ordner öffnen", () => { System.IO.Directory.CreateDirectory(m.Vencord.NormalVencordDir); Module.Open(m.Vencord.NormalVencordDir); }));
            Add(vrow);
            Add(vcLog);
            btnVc.Click += (s, e) =>
            {
                if (MessageBox.Show(FindForm(), "Vencord wird mit dem Begleitplugin gebaut und in Discord eingehängt. Discord wird dabei beendet und neu gestartet.\n\nJetzt starten?",
                        "Discord Sidekick", MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK) return;
                vcLog.Clear(); vcLog.Visible = true;
                m.Vencord.StartInstall();
                UpdateVc();
            };
            btnVcRevert.Click += (s, e) =>
            {
                if (MessageBox.Show(FindForm(), "Das normale Vencord (ohne Begleitplugin) wieder einhängen? Discord startet dabei neu.", "Discord Sidekick", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
                vcLog.Clear(); vcLog.Visible = true;
                m.Vencord.StartRevert();
                UpdateVc();
            };
            m.Vencord.Progress += line => { if (IsHandleCreated) BeginInvoke(new Action(() => { vcLog.AppendText(line + Environment.NewLine); })); };
            m.Vencord.Finished += () => { if (IsHandleCreated) BeginInvoke(new Action(UpdateVc)); };
            vcTimer.Tick += (s, e) => { if (Visible) UpdateVc(); };
            vcTimer.Start();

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

        void UpdateVc()
        {
            var v = m.Vencord;
            string st;
            if (v.Running) st = "⏳ Läuft … (Fortschritt unten)";
            else if (m.Sk.PluginConnected) st = "✔ Begleitplugin verbunden" + (v.InstalledAt.HasValue ? " – eingerichtet am " + v.InstalledAt.Value.ToString("dd.MM.yyyy HH:mm") : "");
            else if (v.IsInstalled) st = "Eingerichtet, aber nicht verbunden – läuft Discord? Sonst in Discord unter Einstellungen → Vencord → Plugins „AscandirSidekick“ einschalten.";
            else st = "Noch nicht eingerichtet.";
            if (!v.Running && v.PluginOutdated) st += "  ·  Update fürs Plugin vorhanden";
            if (!v.Running && m.VencordUpdate != null) st += "  ·  neues Vencord verfügbar";
            vcStatus.Text = st;
            vcStatus.ForeColor = m.Sk.PluginConnected ? Theme.StatusText(Theme.Ok) : Theme.Text;
            btnVc.Text = v.IsInstalled ? "Aktualisieren (neu bauen)" : "Einrichten";
            btnVc.Enabled = !v.Running;
            btnVcRevert.Enabled = !v.Running && v.IsInstalled;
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

        public void ApplyTheme() { UpdateUi(); UpdateVc(); }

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
