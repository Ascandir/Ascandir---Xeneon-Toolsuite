// Ascandir Xeneon Toolsuite – Start, Tray-Symbol, Autostart, Neustart, Selbst-Update
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Ascandir Xeneon Toolsuite")]
[assembly: AssemblyProduct("Ascandir Xeneon Toolsuite")]
[assembly: AssemblyCompany("Ascandir")]
[assembly: AssemblyCopyright("Ascandir")]
[assembly: AssemblyVersion("1.3.0.0")]
[assembly: AssemblyFileVersion("1.3.0.0")]
[assembly: AssemblyInformationalVersion("1.3.0")]

namespace Ascandir.Toolsuite
{
    public static class Program
    {
        public const string Name = "Ascandir Xeneon Toolsuite";
        public static string Version
        {
            get
            {
                var a = (AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(typeof(Program).Assembly, typeof(AssemblyInformationalVersionAttribute));
                return a != null ? a.InformationalVersion : "1.0.0";
            }
        }
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunName = "Ascandir Xeneon Toolsuite";

        public static bool Exiting;
        static ModuleManager mgr;
        static MainForm form;
        static NotifyIcon tray;
        static System.Windows.Forms.Timer updateTimer;
        static Mutex mutex;

        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr v);
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main(string[] args)
        {
            bool created;
            mutex = new Mutex(true, "Ascandir.XeneonToolsuite.Single", out created);
            var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "Ascandir.XeneonToolsuite.Show");
            if (!created)
            {
                if (args.Contains("--restarted"))
                {
                    // alte Instanz beendet sich gerade
                    try { created = mutex.WaitOne(15000); } catch (AbandonedMutexException) { created = true; }
                }
                if (!created) { showEvent.Set(); return; }
            }

            try { if (!SetProcessDpiAwarenessContext(new IntPtr(-4))) SetProcessDPIAware(); } catch { try { SetProcessDPIAware(); } catch { } }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (s, e) => Log.Write("Toolsuite", "Unbehandelter Fehler: " + e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Log.Write("Toolsuite", "Absturz: " + e.ExceptionObject);
            // Module verweisen auf diese EXE – immer die bereits geladene Instanz liefern.
            AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
            {
                var n = new AssemblyName(e.Name).Name;
                if (n == typeof(Program).Assembly.GetName().Name) return typeof(Program).Assembly;
                return null;
            };

            Paths.Ensure();
            Log.Write("Toolsuite", "Start, Version " + Version);
            Paths.LogStartup();
            var settings = SuiteSettings.Load();
            mgr = new ModuleManager(settings);
            mgr.ApplyPending();

            bool firstRun = !settings.FirstRunDone;
            if (firstRun)
            {
                settings.FirstRunDone = true;
                settings.Save();
                try { Autostart = true; } catch { }
            }

            Theme.Set(settings.Theme);
            ToolStripManager.Renderer = Theme.MenuRenderer();
            form = new MainForm(mgr);
            var h = form.Handle; // für BeginInvoke auch ohne sichtbares Fenster
            mgr.UiInvoker = form;
            BuildTray();
            mgr.Notified += (t, x, e) => { try { tray.ShowBalloonTip(6000, t, x, e ? ToolTipIcon.Warning : ToolTipIcon.Info); } catch { } };
            mgr.LoadAll();

            var listener = new Thread(() => { while (true) { showEvent.WaitOne(); mgr.RunOnUi(() => form.ShowWindow()); } }) { IsBackground = true };
            listener.Start();

            bool trayOnly = args.Contains("--tray") || args.Contains("--restarted-tray");
            if (firstRun) trayOnly = false;
            if (!trayOnly || mgr.Modules.Count == 0) { form.Show(); if (mgr.Modules.Count == 0) form.SelectOverview(); }

            updateTimer = new System.Windows.Forms.Timer { Interval = 6 * 3600 * 1000 };
            updateTimer.Tick += (s, e) => BackgroundUpdateCheck(false);
            updateTimer.Start();
            // erster Check kurz nach dem Start
            var first = new System.Windows.Forms.Timer { Interval = 4000 };
            first.Tick += (s, e) => { first.Stop(); first.Dispose(); BackgroundUpdateCheck(true); };
            first.Start();

            Application.Run();

            Exiting = true;
            mgr.StopAll();
            try { tray.Visible = false; tray.Dispose(); } catch { }
            Log.Write("Toolsuite", "Beendet");
            try { mutex.ReleaseMutex(); } catch { }
        }

        static void BackgroundUpdateCheck(bool startup)
        {
            bool needCatalog = startup || mgr.Settings.CheckUpdates;
            if (!needCatalog) return;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                mgr.RefreshCatalog();
                if (!mgr.Settings.CheckUpdates) return;
                var ups = mgr.AvailableUpdates();
                if (mgr.Settings.AutoInstallUpdates)
                {
                    foreach (var rm in ups)
                    {
                        if (rm.NeedsNewerSuite) continue;
                        try { mgr.Install(rm, null, false); }
                        catch (Exception e) { Log.Write("Toolsuite", "Auto-Update " + rm.Name + ": " + e.Message); }
                    }
                    ups = mgr.AvailableUpdates();
                }
                int n = ups.Count + (mgr.SuiteUpdateAvailable ? 1 : 0);
                if (n > 0)
                {
                    string names = string.Join(", ", ups.Select(x => x.Name + " " + x.Version).ToArray());
                    if (mgr.SuiteUpdateAvailable) names = "Toolsuite " + mgr.Catalog.SuiteVersion + (names.Length > 0 ? ", " + names : "");
                    mgr.RunOnUi(() => tray.ShowBalloonTip(8000, "Updates verfügbar", names + "\nKlicken zum Öffnen.", ToolTipIcon.Info));
                }
                else if (mgr.AnyRestartNeeded && mgr.Settings.AutoInstallUpdates)
                {
                    mgr.RunOnUi(() => tray.ShowBalloonTip(6000, "Updates bereit", "Werden beim nächsten Start der Toolsuite aktiv.", ToolTipIcon.Info));
                }
            });
        }

        // ------------------------------------------------ Tray

        static void BuildTray()
        {
            tray = new NotifyIcon();
            try { tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { tray.Icon = SystemIcons.Application; }
            tray.Text = "Xeneon Toolsuite";
            var menu = new ContextMenuStrip { Renderer = Theme.MenuRenderer(), Font = Theme.Ui };
            menu.Opening += (s, e) => FillMenu(menu);
            FillMenu(menu);
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += (s, e) => form.ShowWindow();
            tray.BalloonTipClicked += (s, e) => { form.ShowWindow(); form.SelectOverview(); };
            tray.Visible = true;
        }

        static void FillMenu(ContextMenuStrip menu)
        {
            menu.Items.Clear();
            var open = new ToolStripMenuItem("Toolsuite öffnen", null, (s, e) => form.ShowWindow()) { Font = new Font(SystemFonts.MenuFont, FontStyle.Bold) };
            menu.Items.Add(open);
            menu.Items.Add(new ToolStripSeparator());
            foreach (var m in mgr.Modules)
            {
                var sub = new ToolStripMenuItem(m.Name) { Image = Dot(MainForm.StatusColor(m)) };
                sub.DropDownItems.Add(new ToolStripMenuItem(m.StatusText) { Enabled = false });
                sub.DropDownItems.Add(new ToolStripSeparator());
                if (m.Instance != null && m.Running)
                {
                    try
                    {
                        var extra = m.Instance.CreateTrayItems();
                        if (extra != null)
                        {
                            int c = 0;
                            foreach (var it in extra) { sub.DropDownItems.Add(it); c++; }
                            if (c > 0) sub.DropDownItems.Add(new ToolStripSeparator());
                        }
                    }
                    catch (Exception ex) { Log.Write(m.Name, "Tray-Menü: " + ex.Message); }
                }
                var mod = m;
                if (mod.Instance != null)
                {
                    var on = new ToolStripMenuItem("Eingeschaltet") { Checked = mgr.Settings.IsEnabled(mod.Id) };
                    on.Click += (s, e) => mgr.SetEnabled(mod, !mgr.Settings.IsEnabled(mod.Id));
                    sub.DropDownItems.Add(on);
                }
                if (mod.Manifest.Widgets.Count > 0) sub.DropDownItems.Add(new ToolStripMenuItem("Widget in iCUE importieren", null, (s, e) => mgr.ImportWidgets(mod)));
                sub.DropDownItems.Add(new ToolStripMenuItem("Einstellungen …", null, (s, e) => mod.ShowSettings()));
                menu.Items.Add(sub);
            }
            if (mgr.Modules.Count == 0) menu.Items.Add(new ToolStripMenuItem("Noch keine Module – jetzt installieren …", null, (s, e) => { form.ShowWindow(); form.SelectOverview(); }));
            menu.Items.Add(new ToolStripSeparator());
            int ups = mgr.AvailableUpdates().Count + (mgr.SuiteUpdateAvailable ? 1 : 0);
            menu.Items.Add(new ToolStripMenuItem(ups > 0 ? "Updates verfügbar (" + ups + ") …" : "Module & Updates …", null, (s, e) => { form.ShowWindow(); form.SelectOverview(); }));
            if (mgr.AnyRestartNeeded) menu.Items.Add(new ToolStripMenuItem("Neu starten, um Updates zu aktivieren", null, (s, e) => Restart()));
            menu.Items.Add(new ToolStripMenuItem("Beenden", null, (s, e) => Quit()));
        }

        static Bitmap Dot(Color c)
        {
            var b = new Bitmap(16, 16);
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var br = new SolidBrush(c)) g.FillEllipse(br, 4, 4, 8, 8);
            }
            return b;
        }

        // ------------------------------------------------ Steuerung

        public static void Quit()
        {
            Exiting = true;
            try { form.Close(); } catch { }
            Application.Exit();
        }

        public static void Restart()
        {
            Log.Write("Toolsuite", "Neustart …");
            Exiting = true;
            mgr.StopAll();
            try { tray.Visible = false; } catch { }
            try { mutex.ReleaseMutex(); } catch { }
            try { Process.Start(Application.ExecutablePath, "--restarted" + (form.Visible ? "" : " --restarted-tray")); } catch { }
            Application.Exit();
        }

        public static bool Autostart
        {
            get
            {
                try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue(RunName) != null; }
                catch { return false; }
            }
            set
            {
                using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (value) k.SetValue(RunName, "\"" + Application.ExecutablePath + "\" --tray");
                    else k.DeleteValue(RunName, false);
                }
            }
        }

        /// <summary>Lädt den neuen Toolsuite-Installer und startet ihn still. Der Installer startet die Toolsuite danach neu.</summary>
        public static void UpdateSuite(bool ask)
        {
            var c = mgr.Catalog;
            if (c == null || string.IsNullOrEmpty(c.SuiteUrl)) return;
            if (ask && MessageBox.Show("Toolsuite auf Version " + c.SuiteVersion + " aktualisieren?\n\nDie Toolsuite wird dafür kurz beendet und startet danach von selbst neu.",
                Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try { tray.ShowBalloonTip(4000, "Toolsuite-Update", "Version " + c.SuiteVersion + " wird heruntergeladen – die Toolsuite startet gleich neu.", ToolTipIcon.Info); } catch { }
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    string f = Path.Combine(Paths.Downloads, "AscandirXeneonToolsuite-Setup-" + c.SuiteVersion + ".exe");
                    Net.Download(c.SuiteUrl, f, c.SuiteSha256, null);
                    Log.Write("Toolsuite", "Starte Installer " + c.SuiteVersion);
                    Process.Start(new ProcessStartInfo(f, "/S /RESTART") { UseShellExecute = true });
                    mgr.RunOnUi(() => { Exiting = true; mgr.StopAll(); try { tray.Visible = false; } catch { } Application.Exit(); });
                }
                catch (Exception e)
                {
                    Log.Write("Toolsuite", "Selbst-Update: " + e);
                    mgr.RunOnUi(() => MessageBox.Show("Update fehlgeschlagen:\n" + e.Message, Name, MessageBoxButtons.OK, MessageBoxIcon.Warning));
                }
            });
        }
    }
}
