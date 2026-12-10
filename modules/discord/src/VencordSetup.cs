// Discord Sidekick – richtet das Vencord-Begleitplugin ein: Vencord aus dem Quellcode bauen (mit Plugin) und in Discord einhängen.
// Alles liegt im Datenordner des Moduls (data\discord\vencord): Node.js (falls nicht installiert), Vencord, Zwischenspeicher.
// Vencords eigene Einstellungen (Plugins, Themes wie MaterialDiscord) bleiben, wo Vencord sie immer ablegt.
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
        public bool IsInstalled { get { return File.Exists(InfoFile) && File.Exists(Path.Combine(SrcDir, "dist", "patcher.js")); } }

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

            // 1. Node.js
            string node = FindNode();
            if (node == null)
            {
                Say("Lade Node.js (wird nur für den Bau gebraucht, landet in " + NodeDir + ") …");
                DownloadNode();
                node = Path.Combine(NodeDir, "node.exe");
            }
            string nodeDir = Path.GetDirectoryName(node);
            string npx = Path.Combine(nodeDir, "node_modules", "npm", "bin", "npx-cli.js");
            if (!File.Exists(npx)) throw new Exception("npx nicht gefunden neben " + node);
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
            // node_modules vom letzten Bau übernehmen, das spart Zeit
            string oldModules = Path.Combine(SrcDir, "node_modules");
            if (Directory.Exists(oldModules)) { try { Directory.Move(oldModules, Path.Combine(extracted, "node_modules")); } catch { } }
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
                { "npm_config_store_dir", Path.Combine(CacheDir, "pnpm-store") },
                { "npm_config_cache_dir", Path.Combine(CacheDir, "pnpm-cache") },
                { "npm_config_update_notifier", "false" },
                { "PNPM_HOME", Path.Combine(CacheDir, "pnpm") },
                { "COREPACK_HOME", Path.Combine(CacheDir, "corepack") },
                { "VENCORD_HASH", hash != null ? hash.Substring(0, 7) : "ascandir" },
                { "VENCORD_REMOTE", "Vendicated/Vencord" },
                { "CI", "true" }
            };
            Say("Installiere Bauwerkzeuge (" + pnpm + ") – das dauert beim ersten Mal ein paar Minuten …");
            if (Run(node, Q(npx) + " --yes " + pnpm + " install --frozen-lockfile", SrcDir, env) != 0)
            {
                Say("Erneuter Versuch ohne festgelegte Versionen …");
                if (Run(node, Q(npx) + " --yes " + pnpm + " install", SrcDir, env) != 0) throw new Exception("Abhängigkeiten konnten nicht installiert werden (siehe Protokoll).");
            }
            Say("Baue Vencord mit Begleitplugin …");
            if (Run(node, Q(npx) + " --yes " + pnpm + " build", SrcDir, env) != 0) throw new Exception("Bau fehlgeschlagen (siehe Protokoll).");
            if (!File.Exists(Path.Combine(SrcDir, "dist", "patcher.js"))) throw new Exception("Bau ohne Ergebnis (dist\\patcher.js fehlt).");

            // 5. In Discord einhängen (beendet und startet Discord neu)
            DownloadInstaller();
            Say("Hänge Vencord in Discord ein – Discord startet dabei neu …");
            var ienv = new Dictionary<string, string> { { "VENCORD_USER_DATA_DIR", SrcDir }, { "VENCORD_DEV_INSTALL", "1" } };
            int code = Run(InstallerExe, "--install --branch auto", Path.GetDirectoryName(InstallerExe), ienv);
            if (code != 0) throw new Exception("Vencord-Installer meldet Fehler " + code + " (läuft Discord als Administrator?)");

            File.WriteAllText(InfoFile, Json.Write(new Dictionary<string, object>
            {
                { "hash", hash ?? "" }, { "plugin", BundledPluginHash ?? "" },
                { "time", (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds }
            }));
        }

        string FindNode()
        {
            string local = Path.Combine(NodeDir, "node.exe");
            if (File.Exists(local)) return local;
            foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
            {
                try
                {
                    string p = Path.Combine(dir.Trim('"'), "node.exe");
                    if (!File.Exists(p)) continue;
                    var psi = new ProcessStartInfo(p, "--version") { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true };
                    using (var pr = Process.Start(psi))
                    {
                        string v = pr.StandardOutput.ReadToEnd().Trim(); pr.WaitForExit(5000);
                        var mm = Regex.Match(v, @"v(\d+)");
                        if (mm.Success && int.Parse(mm.Groups[1].Value) >= 22 && File.Exists(Path.Combine(dir.Trim('"'), "node_modules", "npm", "bin", "npx-cli.js"))) return p;
                    }
                }
                catch { }
            }
            return null;
        }

        void DownloadNode()
        {
            string idx;
            using (var r = new StreamReader(Req("https://nodejs.org/dist/index.json").GetResponse().GetResponseStream())) idx = r.ReadToEnd();
            var list = Json.ParseAny(idx) as object[];
            string ver = null;
            foreach (var o in list ?? new object[0])
            {
                var d = o as Dictionary<string, object>;
                if (d == null) continue;
                var lts = Json.Get(d, "lts");
                bool isLts = lts is string || (lts is bool && (bool)lts);
                var files = Json.Get(d, "files") as object[];
                if (isLts && files != null && files.Contains("win-x64-zip")) { ver = Json.S(d, "version"); break; }
            }
            if (ver == null) throw new Exception("Keine passende Node.js-Version gefunden.");
            string zip = Path.Combine(root, "node.zip");
            Download("https://nodejs.org/dist/" + ver + "/node-" + ver + "-win-x64.zip", zip);
            string tmp = Path.Combine(root, "node-entpacken");
            if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
            ZipFile.ExtractToDirectory(zip, tmp);
            File.Delete(zip);
            if (Directory.Exists(NodeDir)) DeleteDir(NodeDir);
            Directory.Move(Directory.GetDirectories(tmp).First(), NodeDir);
            Directory.Delete(tmp, true);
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
            // node_modules enthält schreibgeschützte Dateien und sehr lange Pfade
            foreach (var f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories)) { try { File.SetAttributes(f, FileAttributes.Normal); } catch { } }
            for (int i = 0; i < 3; i++) { try { Directory.Delete(dir, true); return; } catch { Thread.Sleep(500); } }
            Run2("cmd.exe", "/c rd /s /q \"" + dir + "\"");
        }

        static void Run2(string exe, string args)
        {
            try { using (var p = Process.Start(new ProcessStartInfo(exe, args) { CreateNoWindow = true, UseShellExecute = false })) p.WaitForExit(60000); } catch { }
        }
    }
}
