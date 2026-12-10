// Ascandir Xeneon Toolsuite – Module installieren, laden, starten, aktualisieren, entfernen
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

namespace Ascandir.Toolsuite
{
    /// <summary>Alle Dateien der Toolsuite liegen im Installationsordner: modules\, data\, downloads\, Einstellungen, Protokoll.
    /// Nur wenn der Ordner nicht beschreibbar ist (z. B. C:\Program Files ohne Adminrechte), weicht sie nach %LOCALAPPDATA% aus.</summary>
    public static class Paths
    {
        public static readonly string OldRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Ascandir Xeneon Toolsuite");
        public static string Root { get; private set; }
        public static bool UsingFallback { get; private set; }
        public static string Modules { get { return Path.Combine(Root, "modules"); } }
        public static string Data { get { return Path.Combine(Root, "data"); } }
        public static string Downloads { get { return Path.Combine(Root, "downloads"); } }
        public static string LogFile { get { return Path.Combine(Root, "protokoll.txt"); } }
        public static string SettingsFile { get { return Path.Combine(Root, "toolsuite.json"); } }
        static string pendingMigrationNote;

        public static void Ensure()
        {
            string appDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
            if (Writable(appDir)) Root = appDir;
            else { Root = OldRoot; UsingFallback = true; }
            Directory.CreateDirectory(Modules);
            Directory.CreateDirectory(Data);
            Directory.CreateDirectory(Downloads);
            MigrateOldRoot();
        }

        static bool Writable(string dir)
        {
            try
            {
                string t = Path.Combine(dir, ".schreibtest-" + Guid.NewGuid().ToString("N"));
                File.WriteAllText(t, "");
                File.Delete(t);
                return true;
            }
            catch { return false; }
        }

        /// <summary>Daten früherer Versionen (lagen in %LOCALAPPDATA%) einmalig in den Installationsordner holen.</summary>
        static void MigrateOldRoot()
        {
            if (UsingFallback || !Directory.Exists(OldRoot)) return;
            if (string.Equals(Path.GetFullPath(OldRoot).TrimEnd('\\'), Path.GetFullPath(Root).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return;
            int moved = 0;
            foreach (var sub in new[] { "modules", "data" })
            {
                string from = Path.Combine(OldRoot, sub);
                if (!Directory.Exists(from)) continue;
                foreach (var d in Directory.GetDirectories(from))
                {
                    string to = Path.Combine(Root, sub, Path.GetFileName(d));
                    if (Directory.Exists(to)) continue;
                    try { MoveDir(d, to); moved++; } catch { }
                }
                foreach (var f in Directory.GetFiles(from))
                {
                    string to = Path.Combine(Root, sub, Path.GetFileName(f));
                    if (!File.Exists(to)) try { File.Copy(f, to); } catch { }
                }
            }
            foreach (var f in new[] { "toolsuite.json", "protokoll.txt" })
            {
                string from = Path.Combine(OldRoot, f), to = Path.Combine(Root, f);
                if (File.Exists(from) && !File.Exists(to)) try { File.Copy(from, to); } catch { }
            }
            try { Directory.Delete(OldRoot, true); } catch { }
            if (moved > 0) pendingMigrationNote = moved + " Ordner aus %LOCALAPPDATA% in den Installationsordner verschoben";
        }

        /// <summary>Verschiebt einen Ordner, auch auf ein anderes Laufwerk.</summary>
        public static void MoveDir(string from, string to)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            if (string.Equals(Path.GetPathRoot(Path.GetFullPath(from)), Path.GetPathRoot(Path.GetFullPath(to)), StringComparison.OrdinalIgnoreCase))
            {
                Directory.Move(from, to);
                return;
            }
            CopyDir(from, to);
            Directory.Delete(from, true);
        }

        static void CopyDir(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (var f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true);
            foreach (var d in Directory.GetDirectories(from)) CopyDir(d, Path.Combine(to, Path.GetFileName(d)));
        }

        public static void LogStartup()
        {
            Log.Write("Toolsuite", "Datenordner: " + Root + (UsingFallback ? "  (Installationsordner nicht beschreibbar – Ausweichordner)" : ""));
            if (pendingMigrationNote != null) Log.Write("Toolsuite", pendingMigrationNote);
        }
    }

    public static class Log
    {
        public static event Action<string> Line;
        static readonly object gate = new object();

        public static void Write(string source, string msg)
        {
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  [" + source + "]  " + msg;
            lock (gate)
            {
                try
                {
                    var fi = new FileInfo(Paths.LogFile);
                    if (fi.Exists && fi.Length > 500000) { File.Delete(Paths.LogFile + ".alt"); File.Move(Paths.LogFile, Paths.LogFile + ".alt"); }
                    File.AppendAllText(Paths.LogFile, line + Environment.NewLine, Encoding.UTF8);
                }
                catch { }
            }
            var h = Line; if (h != null) try { h(line); } catch { }
        }
    }

    public class SuiteSettings
    {
        public Dictionary<string, bool> Enabled = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        public bool CheckUpdates = true;
        public bool AutoInstallUpdates = false;
        public bool FirstRunDone;
        public string Theme = Ascandir.Toolsuite.Theme.Dark;

        public static SuiteSettings Load()
        {
            var s = new SuiteSettings();
            try
            {
                if (!File.Exists(Paths.SettingsFile)) return s;
                var d = Json.Obj(File.ReadAllText(Paths.SettingsFile, Encoding.UTF8));
                if (d == null) return s;
                object v;
                if (d.TryGetValue("checkUpdates", out v) && v is bool) s.CheckUpdates = (bool)v;
                if (d.TryGetValue("autoInstallUpdates", out v) && v is bool) s.AutoInstallUpdates = (bool)v;
                if (d.TryGetValue("firstRunDone", out v) && v is bool) s.FirstRunDone = (bool)v;
                if (d.TryGetValue("theme", out v) && v is string) s.Theme = (string)v;
                if (d.TryGetValue("enabled", out v) && v is Dictionary<string, object>)
                    foreach (var kv in (Dictionary<string, object>)v) if (kv.Value is bool) s.Enabled[kv.Key] = (bool)kv.Value;
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                var d = new Dictionary<string, object>
                {
                    { "checkUpdates", CheckUpdates }, { "autoInstallUpdates", AutoInstallUpdates },
                    { "firstRunDone", FirstRunDone }, { "theme", Theme }, { "enabled", Enabled }
                };
                File.WriteAllText(Paths.SettingsFile, Json.Write(d), new UTF8Encoding(false));
            }
            catch { }
        }

        public bool IsEnabled(string id) { bool b; return !Enabled.TryGetValue(id, out b) || b; }
    }

    /// <summary>Ein installiertes Modul (auch reine Widget-Pakete) – zugleich sein IModuleHost.</summary>
    public class InstalledModule : IModuleHost
    {
        readonly ModuleManager mgr;
        public ModuleManifest Manifest;
        public IXeneonModule Instance;
        public string Error;
        public bool Running;
        public bool RestartNeeded;
        public string PendingVersion;
        Control page;

        public InstalledModule(ModuleManager mgr, ModuleManifest m) { this.mgr = mgr; Manifest = m; }

        public string Id { get { return Manifest.Id; } }
        public string Name { get { return string.IsNullOrEmpty(Manifest.Name) ? Manifest.Id : Manifest.Name; } }
        public bool IsWidgetOnly { get { return string.IsNullOrEmpty(Manifest.Assembly); } }

        public string StatusText
        {
            get
            {
                if (RestartNeeded) return "Neustart der Toolsuite nötig";
                if (Error != null) return "Fehler: " + Error;
                if (IsWidgetOnly) return "Widget – Einstellungen in iCUE";
                if (!Running) return "Ausgeschaltet";
                try { var s = Instance != null ? Instance.Status : null; return string.IsNullOrEmpty(s) ? "Läuft" : s; }
                catch (Exception e) { return "Fehler: " + e.Message; }
            }
        }

        public Control Page
        {
            get
            {
                if (page != null || Instance == null) return page;
                try { page = Instance.CreateSettingsPage(); }
                catch (Exception e) { Log.Write(Name, "Einstellungsseite: " + e); page = new Label { Text = "Einstellungsseite konnte nicht geladen werden:\n" + e.Message, Dock = DockStyle.Fill }; }
                return page;
            }
        }

        // ---- IModuleHost
        public string ModuleDir { get { return Manifest.Dir; } }
        public string DataDir { get { var d = Path.Combine(Paths.Data, Manifest.Id); Directory.CreateDirectory(d); return d; } }
        public string Version { get { return Manifest.Version; } }
        void IModuleHost.Log(string message) { Log.Write(Name, message); }
        public void Notify(string title, string text, bool error) { mgr.RaiseNotify(title, text, error); }
        public void StatusChanged() { mgr.RaiseChanged(); }
        public void ShowSettings() { mgr.RaiseShowModule(this); }
        public void RunOnUi(Action a) { mgr.RunOnUi(a); }
        public void ImportWidgets() { mgr.ImportWidgets(this); }
    }

    public class ModuleManager
    {
        public readonly List<InstalledModule> Modules = new List<InstalledModule>();
        public readonly SuiteSettings Settings;
        public RemoteCatalog Catalog;
        public string CatalogError;
        public Control UiInvoker;

        public event Action Changed;
        public event Action<string, string, bool> Notified;
        public event Action<InstalledModule> ShowModuleRequested;

        public ModuleManager(SuiteSettings s) { Settings = s; }

        internal void RaiseChanged() { var h = Changed; if (h != null) RunOnUi(() => h()); }
        internal void RaiseNotify(string t, string x, bool e) { var h = Notified; if (h != null) RunOnUi(() => h(t, x, e)); }
        internal void RaiseShowModule(InstalledModule m) { var h = ShowModuleRequested; if (h != null) RunOnUi(() => h(m)); }

        public void RunOnUi(Action a)
        {
            var c = UiInvoker;
            if (c != null && c.IsHandleCreated && c.InvokeRequired) { try { c.BeginInvoke(a); } catch { } }
            else { try { a(); } catch (Exception e) { Log.Write("Toolsuite", "UI: " + e.Message); } }
        }

        public InstalledModule Find(string id)
        {
            foreach (var m in Modules) if (string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase)) return m;
            return null;
        }

        // ------------------------------------------------ Start

        /// <summary>Vor dem Laden: vorgemerkte Updates einspielen und vorgemerkte Löschungen ausführen.</summary>
        public void ApplyPending()
        {
            foreach (var dir in Directory.GetDirectories(Paths.Modules))
            {
                string name = Path.GetFileName(dir);
                try
                {
                    if (name.EndsWith(".pending"))
                    {
                        string target = Path.Combine(Paths.Modules, name.Substring(0, name.Length - 8));
                        if (Directory.Exists(target)) Directory.Delete(target, true);
                        Directory.Move(dir, target);
                        Log.Write("Toolsuite", "Update eingespielt: " + Path.GetFileName(target));
                    }
                }
                catch (Exception e) { Log.Write("Toolsuite", "Update für " + name + " nicht eingespielt: " + e.Message); }
            }
            foreach (var marker in Directory.GetFiles(Paths.Modules, "*.remove"))
            {
                string target = marker.Substring(0, marker.Length - 7);
                try
                {
                    if (Directory.Exists(target)) Directory.Delete(target, true);
                    File.Delete(marker);
                    Log.Write("Toolsuite", "Entfernt: " + Path.GetFileName(target));
                }
                catch (Exception e) { Log.Write("Toolsuite", "Entfernen fehlgeschlagen: " + e.Message); }
            }
        }

        public void LoadAll()
        {
            foreach (var dir in Directory.GetDirectories(Paths.Modules))
            {
                string name = Path.GetFileName(dir);
                if (name.Contains(".")) continue;
                if (File.Exists(dir + ".remove")) continue;
                ModuleManifest man = null;
                try { man = ModuleManifest.Load(dir); } catch (Exception e) { Log.Write("Toolsuite", name + ": module.json fehlerhaft: " + e.Message); }
                if (man == null || string.IsNullOrEmpty(man.Id)) continue;
                var m = new InstalledModule(this, man);
                Modules.Add(m);
                Load(m);
            }
            Modules.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
        }

        void Load(InstalledModule m)
        {
            if (m.IsWidgetOnly) return;
            if (!string.IsNullOrEmpty(m.Manifest.Requires) && Versions.IsNewer(Program.Version, m.Manifest.Requires))
            {
                m.Error = "Benötigt Toolsuite " + m.Manifest.Requires + " – bitte erst die Toolsuite aktualisieren.";
                Log.Write(m.Name, m.Error);
                return;
            }
            try
            {
                var asm = Assembly.LoadFrom(Path.Combine(m.ModuleDir, m.Manifest.Assembly));
                Type t = null;
                if (!string.IsNullOrEmpty(m.Manifest.Class)) t = asm.GetType(m.Manifest.Class, false);
                if (t == null) t = asm.GetTypes().FirstOrDefault(x => typeof(IXeneonModule).IsAssignableFrom(x) && !x.IsAbstract);
                if (t == null) throw new Exception("Keine Modul-Klasse gefunden.");
                m.Instance = (IXeneonModule)Activator.CreateInstance(t);
                m.Instance.Init(m);
                Log.Write(m.Name, "geladen (Version " + m.Version + ")");
                if (Settings.IsEnabled(m.Id)) StartModule(m);
            }
            catch (Exception e)
            {
                m.Error = (e is ReflectionTypeLoadException) ? "Modul passt nicht zu dieser Toolsuite-Version. Bitte Toolsuite aktualisieren." : e.Message;
                Log.Write(m.Name, "Laden fehlgeschlagen: " + e);
            }
        }

        public void StartModule(InstalledModule m)
        {
            if (m.Instance == null || m.Running) return;
            try { m.Instance.Start(); m.Running = true; m.Error = null; }
            catch (Exception e) { m.Error = e.Message; Log.Write(m.Name, "Start fehlgeschlagen: " + e); }
            RaiseChanged();
        }

        public void StopModule(InstalledModule m)
        {
            if (m.Instance == null || !m.Running) return;
            try { m.Instance.Stop(); } catch (Exception e) { Log.Write(m.Name, "Stopp: " + e.Message); }
            m.Running = false;
            RaiseChanged();
        }

        public void SetEnabled(InstalledModule m, bool on)
        {
            Settings.Enabled[m.Id] = on;
            Settings.Save();
            if (on) StartModule(m); else StopModule(m);
        }

        public void StopAll()
        {
            foreach (var m in Modules) StopModule(m);
        }

        // ------------------------------------------------ Katalog

        public void RefreshCatalog()
        {
            try { Catalog = Net.FetchCatalog(); CatalogError = null; Log.Write("Toolsuite", "Katalog geladen: " + Catalog.Modules.Count + " Module"); }
            catch (Exception e) { CatalogError = e.Message; Log.Write("Toolsuite", "Katalog nicht erreichbar: " + e.Message); }
            RaiseChanged();
        }

        public List<RemoteModule> AvailableUpdates()
        {
            var r = new List<RemoteModule>();
            if (Catalog == null) return r;
            foreach (var m in Modules)
            {
                var rm = Catalog.Find(m.Id);
                string have = m.PendingVersion ?? m.Version;
                if (rm != null && Versions.IsNewer(have, rm.Version)) r.Add(rm);
            }
            return r;
        }

        public bool SuiteUpdateAvailable
        {
            get { return Catalog != null && !string.IsNullOrEmpty(Catalog.SuiteUrl) && Versions.IsNewer(Program.Version, Catalog.SuiteVersion); }
        }

        // ------------------------------------------------ Installieren / Update / Entfernen

        /// <summary>Lädt ein Modul herunter und installiert es. Läuft im Hintergrund-Thread.</summary>
        public void Install(RemoteModule rm, Action<int> progress, bool importWidgets)
        {
            if (rm.NeedsNewerSuite) throw new Exception(rm.Name + " " + rm.Version + " benötigt Toolsuite " + rm.Requires + ". Bitte erst die Toolsuite aktualisieren.");
            string zip = Path.Combine(Paths.Downloads, rm.Id + "-" + rm.Version + ".zip");
            Log.Write("Toolsuite", "Lade " + rm.Name + " " + rm.Version + " …");
            Net.Download(rm.Url, zip, rm.Sha256, progress);

            var existing = Find(rm.Id);
            bool locked = existing != null && existing.Instance != null; // geladene DLL kann nicht ersetzt werden
            string target = Path.Combine(Paths.Modules, rm.Id);
            string stage = target + ".pending";
            if (Directory.Exists(stage)) Directory.Delete(stage, true);
            ZipFile.ExtractToDirectory(zip, stage);
            var man = ModuleManifest.Load(stage);
            if (man == null) { Directory.Delete(stage, true); throw new Exception("Paket enthält keine module.json."); }
            try { File.Delete(zip); } catch { }
            try { if (File.Exists(target + ".remove")) File.Delete(target + ".remove"); } catch { }

            if (locked)
            {
                RunOnUi(() => { existing.RestartNeeded = true; existing.PendingVersion = man.Version; });
                Log.Write("Toolsuite", rm.Name + " " + man.Version + " bereit – wird beim nächsten Start der Toolsuite aktiv.");
                RaiseChanged();
                return;
            }

            if (Directory.Exists(target)) Directory.Delete(target, true);
            Directory.Move(stage, target);
            man.Dir = target;
            Log.Write("Toolsuite", rm.Name + " " + man.Version + " installiert.");

            RunOnUi(() =>
            {
                if (existing != null) Modules.Remove(existing);
                var m = new InstalledModule(this, man);
                Modules.Add(m);
                Modules.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
                Load(m);
                if (importWidgets && m.Manifest.Widgets.Count > 0) ImportWidgets(m);
                RaiseChanged();
            });
        }

        public void Uninstall(InstalledModule m)
        {
            bool wasLoaded = m.Instance != null;
            StopModule(m);
            try { if (Directory.Exists(m.ModuleDir + ".pending")) Directory.Delete(m.ModuleDir + ".pending", true); } catch { }
            if (wasLoaded)
            {
                File.WriteAllText(m.ModuleDir + ".remove", "");
                m.RestartNeeded = true;
                Log.Write("Toolsuite", m.Name + " wird beim nächsten Start entfernt.");
            }
            else
            {
                try { Directory.Delete(m.ModuleDir, true); } catch (Exception e) { Log.Write("Toolsuite", "Entfernen: " + e.Message); }
                Modules.Remove(m);
                Log.Write("Toolsuite", m.Name + " entfernt.");
            }
            RaiseChanged();
        }

        public bool AnyRestartNeeded { get { return Modules.Any(x => x.RestartNeeded); } }

        public void ImportWidgets(InstalledModule m)
        {
            var t = new System.Threading.Thread(() => ImportWidgetsNow(m)) { IsBackground = true };
            t.Start();
        }

        void ImportWidgetsNow(InstalledModule m)
        {
            foreach (var w in m.Manifest.Widgets)
            {
                string f = Path.Combine(m.ModuleDir, w);
                if (!File.Exists(f)) { Log.Write(m.Name, "Widget-Datei fehlt: " + w); continue; }
                try
                {
                    Process.Start(new ProcessStartInfo(f) { UseShellExecute = true });
                    Log.Write(m.Name, "Widget an iCUE übergeben: " + w);
                }
                catch (Exception e)
                {
                    Log.Write(m.Name, "Widget-Import: " + e.Message);
                    RaiseNotify("Widget-Import", "iCUE konnte nicht geöffnet werden. Ist iCUE installiert?\n" + e.Message, true);
                }
                System.Threading.Thread.Sleep(800);
            }
        }
    }
}
