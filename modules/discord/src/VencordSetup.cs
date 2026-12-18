// Discord Sidekick – richtet das Vencord-Begleitplugin ein: Vencord aus dem Quellcode bauen (mit Plugin) und in Discord einhängen.
// Alles liegt im Datenordner des Moduls (data\discord\vencord): Node.js (falls nicht installiert), Vencord, Zwischenspeicher.
// Vencords eigene Einstellungen (Plugins, Themes wie MaterialDiscord) bleiben, wo Vencord sie immer ablegt.
// Das gebaute Plugin wird in den normalen Vencord-Ordner kopiert, damit Discord nicht im Toolsuite-Ordner sucht.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace DiscordSidekick
{
    public class VencordSetup
    {
        readonly string moduleDir, root;
        readonly Action<string> log;
        public bool Running { get; private set; }
        public event Action<string> Progress;     // Zeile für die Einstellungsseite
        public event Action Finished;

        public string Root { get { return root; } }
        string NodeDir { get { return Path.Combine(root, "node"); } }
        string SrcDir { get { return Path.Combine(root, "Vencord"); } }
        string CacheDir { get { return Path.Combine(root, "cache"); } }
        string InstallerExe { get { return Path.Combine(root, "installer", "VencordInstallerCli.exe"); } }
        string InfoFile { get { return Path.Combine(root, "installiert.json"); } }
        string PluginSrc { get { return Path.Combine(moduleDir, "vencord-plugin"); } }

        public string NormalVencordDir
        {
            get
            {
                string d = Environment.GetEnvironmentVariable("DISCORD_USER_DATA_DIR");
                if (!string.IsNullOrEmpty(d)) return Path.Combine(Path.GetDirectoryName(d), "VencordData");
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Vencord");
            }
        }
        string NormalDist { get { return Path.Combine(NormalVencordDir, "dist"); } }

        public VencordSetup(string moduleDir, string dataDir, Action<string> log)
        {
            this.moduleDir = moduleDir;
            this.log = log;
            root = Path.Combine(dataDir, "vencord");
        }

        // ------------------------------------------------ Stand

        public string InstalledHash { get { var d = Info(); return d == null ? null : Json.S(d, "hash"); } }
        public string InstalledPluginHash { get { var d = Info(); return d == null ? null : Json.S(d, "plugin"); } }
        public DateTime? InstalledAt
        {
            get
            {
                var d = Info(); long t;
                if (d == null || !long.TryParse(Json.S(d, "time"), out t)) return null;
                return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(t).ToLocalTime();
            }
        }
        public bool IsInstalled
        {
            get { return File.Exists(InfoFile) &&
                (File.Exists(Path.Combine(NormalDist, "patcher.js")) || File.Exists(Path.Combine(SrcDir, "dist", "patcher.js"))); }
        }

        Dictionary<string, object> Info()
        {
            try { return File.Exists(InfoFile) ? Json.Parse(File.ReadAllText(InfoFile)) : null; } catch { return null; }
        }

        /// <summary>Prüfsumme der mitgelieferten Plugin-Dateien (zeigt, ob nach einem Modul-Update neu gebaut werden muss).</summary>
        public string BundledPluginHash
        {
            get
            {
                try
                {
                    using (var sha = SHA1.Create())
                    {
                        var sb = new StringBuilder();
                        foreach (var f in Directory.GetFiles(PluginSrc, "*.ts").OrderBy(x => x)) sb.Append(File.ReadAllText(f));
                        return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()))).Replace("-", "").Substring(0, 12);
                    }
                }
                catch { return null; }
            }
        }

        public bool PluginOutdated { get { return IsInstalled && BundledPluginHash != null && BundledPluginHash != InstalledPluginHash; } }

        /// <summary>Neuester Stand von Vencord auf GitHub (oder null).</summary>
        public string LatestVencordHash()
        {
            try
            {
                var req = Req("https://api.github.com/repos/Vendicated/Vencord/commits/main");
                req.Accept = "application/vnd.github.sha";
                using (var res = req.GetResponse())
                using (var r = new StreamReader(res.GetResponseStream())) return r.ReadToEnd().Trim();
            }
            catch { return null; }
        }

        // ------------------------------------------------ Einrichten / Aktualisieren

        public void StartInstall()
        {
            if (Running) return;
            Running = true;
            new Thread(() =>
            {
                try { Install(); Say("✔ Fertig. Discord wurde neu gestartet – das Plugin „AscandirSidekick“ ist aktiv."); }
                catch (Exception e) { Say("✖ Abgebrochen: " + e.Message); log("Vencord-Einrichtung fehlgeschlagen: " + e); }
                finally { Running = false; var f = Finished; if (f != null) f(); }
            }) { IsBackground = true, Name = "Vencord-Setup" }.Start();
        }

        public void StartRevert()
        {
            if (Running) return;
            Running = true;
            new Thread(() =>
            {
                try
                {
                    Say("Hänge das normale Vencord wieder ein (ohne Begleitplugin) …");
                    DownloadInstaller();
                    var env = new Dictionary<string, string>();
                    int code = Run(InstallerExe, "--install --branch auto", Path.GetDirectoryName(InstallerExe), env);
                    if (code != 0) throw new Exception("Vencord-Installer meldet Fehler " + code);
                    try { File.Delete(InfoFile); } catch { }
                    Say("✔ Normales Vencord ist wieder aktiv. Der Bauordner kann gelöscht werden: " + SrcDir);
                }
                catch (Exception e) { Say("✖ " + e.Message); }
                finally { Running = false; var f = Finished; if (f != null) f(); }
            }) { IsBackground = true, Name = "Vencord-Revert" }.Start();
        }

        void Say(string s) { log("Vencord: " + s); var p = Progress; if (p != null) p(s); }

        void Install()
        {
            Directory.CreateDirectory(root);
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            // 1. Node.js (bewährte LTS-Version, mit Selbsttest)
            string node = FindNode();
            if (node == null)
            {
                foreach (int major in new[] { 24, 22 })
                {
                    Say("Lade Node.js " + major + " (wird nur für den Bau gebraucht, landet in " + NodeDir + ") …");
                    try { DownloadNode(major); }
                    catch (Exception e) { Say("Node.js " + major + " konnte nicht geladen werden: " + e.Message); continue; }
                    string local = Path.Combine(NodeDir, "node.exe");
                    if (NodeWorks(local, true)) { node = local; break; }
                    Say("Node.js " + major + " startet npm nicht – versuche eine andere Version …");
                }
                if (node == null) throw new Exception("Node.js lässt sich auf diesem PC nicht starten (Details im Protokoll). Blockiert ein Virenschutz den Ordner " + NodeDir + "?");
            }
            string nodeDir = Path.GetDirectoryName(node);
            string npx = Path.Combine(nodeDir, "node_modules", "npm", "bin", "npx-cli.js");
            Say("Node.js: " + node);

            // 2. Vencord-Quellcode
            string hash = LatestVencordHash();
            Say("Lade Vencord" + (hash != null ? " (Stand " + hash.Substring(0, 7) + ")" : "") + " …");
            string zip = Path.Combine(root, "vencord.zip");
            Download("https://codeload.github.com/Vendicated/Vencord/zip/refs/heads/main", zip);
            string tmp = Path.Combine(root, "entpacken");
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
            ZipFile.ExtractToDirectory(zip, tmp);
            File.Delete(zip);
            string extracted = Directory.GetDirectories(tmp).First();
            // Nichts vom letzten Versuch übernehmen: ein abgebrochener Bau hinterlässt Dateien voller Nullen
            if (Directory.Exists(SrcDir)) DeleteDir(SrcDir);
            Directory.Move(extracted, SrcDir);
            Directory.Delete(tmp, true);

            // 3. Plugin hineinlegen
            string pdir = Path.Combine(SrcDir, "src", "userplugins", "ascandirSidekick");
            Directory.CreateDirectory(pdir);
            foreach (var f in Directory.GetFiles(PluginSrc, "*.ts")) File.Copy(f, Path.Combine(pdir, Path.GetFileName(f)), true);
            Say("Begleitplugin eingefügt.");

            // 4. Abhängigkeiten + Bau
            string pkg = File.ReadAllText(Path.Combine(SrcDir, "package.json"));
            var m = Regex.Match(pkg, "\"packageManager\"\\s*:\\s*\"(pnpm@[^\"+]+)");
            string pnpm = m.Success ? m.Groups[1].Value : "pnpm@latest";
            var env = new Dictionary<string, string>
            {
                { "PATH", nodeDir + ";" + Environment.GetEnvironmentVariable("PATH") },
                { "npm_config_cache", Path.Combine(CacheDir, "npm") },
                { "npm_config_update_notifier", "false" },
                { "PNPM_HOME", Path.Combine(CacheDir, "pnpm") },
                { "COREPACK_HOME", Path.Combine(CacheDir, "corepack") },
                { "LOCALAPPDATA", Path.Combine(CacheDir, "localappdata") },
                { "XDG_CACHE_HOME", Path.Combine(CacheDir, "xdg-cache") },
                { "XDG_STATE_HOME", Path.Combine(CacheDir, "xdg-state") },
                { "VENCORD_HASH", hash != null ? hash.Substring(0, 7) : "ascandir" },
                { "VENCORD_REMOTE", "Vendicated/Vencord" },
                { "CI", "true" }
            };
            // pnpm 12 kennt nur noch --store-dir; Cache/Zustand landen über LOCALAPPDATA/XDG ebenfalls im Toolsuite-Ordner
            string pnpmDirs = " --store-dir " + Q(Path.Combine(CacheDir, "pnpm-store"));
            Say("Installiere Bauwerkzeuge (" + pnpm + ") – das dauert beim ersten Mal ein paar Minuten …");
            if (Run(node, Q(npx) + " --yes " + pnpm + " install --frozen-lockfile" + pnpmDirs, SrcDir, env) != 0)
            {
                // Häufigste Ursache: beschädigte Reste in den Zwischenspeichern (z. B. nach einem abgebrochenen Versuch)
                Say("Lösche alle Zwischenspeicher und versuche es einmal ganz frisch …");
                foreach (var d in new[] { CacheDir, Path.Combine(SrcDir, "node_modules") })
                    if (Directory.Exists(d)) { try { DeleteDir(d); } catch (Exception e) { Say("Konnte " + d + " nicht löschen: " + e.Message); } }
                if (Run(node, Q(npx) + " --yes " + pnpm + " install --frozen-lockfile" + pnpmDirs, SrcDir, env) != 0)
                    throw new Exception("Abhängigkeiten konnten nicht installiert werden (siehe Protokoll).");
            }
            Say("Baue Vencord mit Begleitplugin …");
            if (Run(node, Q(npx) + " --yes " + pnpm + " build", SrcDir, env) != 0) throw new Exception("Bau fehlgeschlagen (siehe Protokoll).");
            if (!File.Exists(Path.Combine(SrcDir, "dist", "patcher.js"))) throw new Exception("Bau ohne Ergebnis (dist\\patcher.js fehlt).");

            Say("Kopiere das gebaute Vencord in den normalen Vencord-Ordner: " + NormalVencordDir);
            Directory.CreateDirectory(NormalDist);
            foreach (var f in Directory.GetFiles(Path.Combine(SrcDir, "dist")))
                File.Copy(f, Path.Combine(NormalDist, Path.GetFileName(f)), true);

            // 5. In Discord einhängen (beendet und startet Discord neu)
            DownloadInstaller();
            Say("Hänge Vencord in Discord ein – Discord startet dabei neu …");
            var ienv = new Dictionary<string, string> { { "VENCORD_DEV_INSTALL", "1" } };
            int code = Run(InstallerExe, "--install --branch auto", Path.GetDirectoryName(InstallerExe), ienv);
            if (code != 0) throw new Exception("Vencord-Installer meldet Fehler " + code + " (läuft Discord als Administrator?)");

            File.WriteAllText(InfoFile, Json.Write(new Dictionary<string, object>
            {
                { "hash", hash ?? "" }, { "plugin", BundledPluginHash ?? "" },
                { "time", (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds }
            }));
        }

        static readonly int[] GoodMajors = { 24, 22 };

        static int NodeMajor(string node)
        {
            try
            {
                var psi = new ProcessStartInfo(node, "--version") { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true };
                using (var pr = Process.Start(psi))
                {
                    string v = pr.StandardOutput.ReadToEnd().Trim(); pr.WaitForExit(10000);
                    var mm = Regex.Match(v, @"v(\d+)");
                    return mm.Success ? int.Parse(mm.Groups[1].Value) : 0;
                }
            }
            catch { return 0; }
        }

        /// <summary>Startet npx einmal testweise (ohne Netz). Bei Fehler: Ursache ins Protokoll.</summary>
        bool NodeWorks(string node, bool report)
        {
            string dir = Path.GetDirectoryName(node);
            string npx = Path.Combine(dir, "node_modules", "npm", "bin", "npx-cli.js");
            string pkg = Path.Combine(dir, "node_modules", "npm", "package.json");
            if (!File.Exists(npx)) { if (report) Say("npm fehlt neben " + node); return false; }
            try
            {
                var psi = new ProcessStartInfo(node, Q(npx) + " --version")
                {
                    UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8, WorkingDirectory = dir
                };
                using (var pr = Process.Start(psi))
                {
                    var errTask = pr.StandardError.ReadToEndAsync();
                    string outp = pr.StandardOutput.ReadToEnd();
                    if (!pr.WaitForExit(60000)) { try { pr.Kill(); } catch { } return false; }
                    if (pr.ExitCode == 0) { log("Node-Selbsttest ok: " + node + " (npm " + outp.Trim() + ")"); return true; }
                    log("Node-Selbsttest fehlgeschlagen (" + pr.ExitCode + "): " + errTask.Result);
                }
            }
            catch (Exception e) { log("Node-Selbsttest: " + e.Message); }
            if (report)
            {
                try
                {
                    var bytes = File.ReadAllBytes(pkg);
                    string head = Encoding.UTF8.GetString(bytes, 0, Math.Min(bytes.Length, 160)).Replace("\r", "\\r").Replace("\n", "\\n");
                    bool json = Json.Parse(Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF')) != null;
                    Say("Diagnose: npm/package.json " + bytes.Length + " Bytes, " + (json ? "gültiges JSON" : "KEIN gültiges JSON") + ", Anfang: " + head);
                }
                catch (Exception e) { Say("Diagnose: npm/package.json nicht lesbar: " + e.Message); }
            }
            return false;
        }

        string FindNode()
        {
            string local = Path.Combine(NodeDir, "node.exe");
            if (File.Exists(local))
            {
                if (Array.IndexOf(GoodMajors, NodeMajor(local)) >= 0 && NodeWorks(local, false)) return local;
                Say("Ersetze das vorhandene Node.js in " + NodeDir + " …");
                try { DeleteDir(NodeDir); } catch { }
            }
            foreach (var d in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
            {
                try
                {
                    string dir = d.Trim().Trim('"');
                    if (dir.Length == 0) continue;
                    string p = Path.Combine(dir, "node.exe");
                    if (!File.Exists(p)) continue;
                    if (NodeMajor(p) >= 22 && NodeWorks(p, false)) return p;
                }
                catch { }
            }
            return null;
        }

        void DownloadNode(int major)
        {
            string idx;
            using (var r = new StreamReader(Req("https://nodejs.org/dist/index.json").GetResponse().GetResponseStream())) idx = r.ReadToEnd();
            var list = Json.ParseAny(idx) as object[];
            string ver = null;
            foreach (var o in list ?? new object[0])
            {
                var d = o as Dictionary<string, object>;
                if (d == null) continue;
                string v = Json.S(d, "version") ?? "";
                var files = Json.Get(d, "files") as object[];
                if (v.StartsWith("v" + major + ".") && files != null && files.Contains("win-x64-zip")) { ver = v; break; }
            }
            if (ver == null) throw new Exception("Keine Node.js-Version " + major + " gefunden.");
            string zip = Path.Combine(root, "node.zip");
            Download("https://nodejs.org/dist/" + ver + "/node-" + ver + "-win-x64.zip", zip);
            string tmp = Path.Combine(root, "node-entpacken");
            if (Directory.Exists(tmp)) DeleteDir(tmp);
            ZipFile.ExtractToDirectory(zip, tmp);
            File.Delete(zip);
            if (Directory.Exists(NodeDir)) DeleteDir(NodeDir);
            Directory.Move(Directory.GetDirectories(tmp).First(), NodeDir);
            DeleteDir(tmp);
            Say("Node.js " + ver + " bereit.");
        }

        void DownloadInstaller()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(InstallerExe));
            if (File.Exists(InstallerExe) && (DateTime.UtcNow - File.GetLastWriteTimeUtc(InstallerExe)).TotalDays < 7) return;
            Say("Lade den offiziellen Vencord-Installer …");
            Download("https://github.com/Vencord/Installer/releases/latest/download/VencordInstallerCli.exe", InstallerExe);
        }

        // ------------------------------------------------ Hilfen

        static string Q(string s) { return "\"" + s + "\""; }

        static HttpWebRequest Req(string url)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "AscandirXeneonToolsuite-DiscordSidekick";
            req.Timeout = 60000;
            req.AllowAutoRedirect = true;
            return req;
        }

        void Download(string url, string file)
        {
            string tmp = file + ".part";
            using (var res = Req(url).GetResponse())
            using (var s = res.GetResponseStream())
            using (var f = File.Create(tmp)) s.CopyTo(f);
            if (File.Exists(file)) File.Delete(file);
            File.Move(tmp, file);
        }

        int Run(string exe, string args, string cwd, Dictionary<string, string> env)
        {
            var psi = new ProcessStartInfo(exe, args)
            {
                WorkingDirectory = cwd, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
            };
            foreach (var kv in env) psi.EnvironmentVariables[kv.Key] = kv.Value;
            using (var p = new Process { StartInfo = psi })
            {
                DataReceivedEventHandler h = (s, e) =>
                {
                    if (string.IsNullOrWhiteSpace(e.Data)) return;
                    string line = Regex.Replace(e.Data, @"\x1B\[[0-9;?]*[A-Za-z]", "").Trim();
                    if (line.Length == 0) return;
                    log("  " + line);
                    if (line.Length < 160 && !line.StartsWith("Progress:")) { var pr = Progress; if (pr != null) pr("   " + line); }
                };
                p.OutputDataReceived += h; p.ErrorDataReceived += h;
                p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
                if (!p.WaitForExit(20 * 60 * 1000)) { try { p.Kill(); } catch { } throw new Exception("Zeitüberschreitung bei " + Path.GetFileName(exe)); }
                p.WaitForExit();
                return p.ExitCode;
            }
        }

        static void DeleteDir(string dir)
        {
            // rd folgt keinen Verknüpfungen (pnpm legt viele an) und kommt mit langen Pfaden klar
            Run2("cmd.exe", "/c rd /s /q \"" + dir + "\"");
            if (!Directory.Exists(dir)) return;
            for (int i = 0; i < 3; i++)
            {
                try { ClearReadOnly(new DirectoryInfo(dir)); Directory.Delete(dir, true); return; }
                catch { Thread.Sleep(700); Run2("cmd.exe", "/c rd /s /q \"" + dir + "\""); if (!Directory.Exists(dir)) return; }
            }
            if (Directory.Exists(dir)) throw new IOException("Ordner lässt sich nicht löschen: " + dir);
        }

        static void ClearReadOnly(DirectoryInfo d)
        {
            foreach (var f in d.GetFiles()) { try { f.Attributes = FileAttributes.Normal; } catch { } }
            foreach (var sub in d.GetDirectories())
                if ((sub.Attributes & FileAttributes.ReparsePoint) == 0) ClearReadOnly(sub);
        }

        static void Run2(string exe, string args)
        {
            try { using (var p = Process.Start(new ProcessStartInfo(exe, args) { CreateNoWindow = true, UseShellExecute = false })) p.WaitForExit(60000); } catch { }
        }
    }
}
