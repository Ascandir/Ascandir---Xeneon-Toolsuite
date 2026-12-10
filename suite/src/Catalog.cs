// Ascandir Xeneon Toolsuite – Update-Feed (modules.json auf GitHub) und Modul-Beschreibungen (module.json)
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace Ascandir.Toolsuite
{
    public static class Json
    {
        static readonly JavaScriptSerializer js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        public static Dictionary<string, object> Obj(string s) { return js.DeserializeObject(s) as Dictionary<string, object>; }
        public static string Write(object o) { return js.Serialize(o); }

        public static string Str(Dictionary<string, object> d, string k, string def = "")
        {
            object v;
            return d != null && d.TryGetValue(k, out v) && v != null ? Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) : def;
        }

        public static long Long(Dictionary<string, object> d, string k)
        {
            object v;
            if (d == null || !d.TryGetValue(k, out v) || v == null) return 0;
            try { return Convert.ToInt64(v); } catch { return 0; }
        }

        public static List<string> List(Dictionary<string, object> d, string k)
        {
            var r = new List<string>();
            object v;
            if (d != null && d.TryGetValue(k, out v) && v is object[])
                foreach (var x in (object[])v) if (x != null) r.Add(x.ToString());
            return r;
        }
    }

    /// <summary>Eintrag im Online-Katalog.</summary>
    public class RemoteModule
    {
        public string Id, Name, Description, Version, Type, Url, Sha256, Notes, Repo, Requires;
        /// <summary>true, wenn diese Toolsuite für das Modul zu alt ist.</summary>
        public bool NeedsNewerSuite { get { return !string.IsNullOrEmpty(Requires) && Versions.IsNewer(Program.Version, Requires); } }
        public long Size;
    }

    public class RemoteCatalog
    {
        public string SuiteVersion, SuiteUrl, SuiteSha256, SuiteNotes;
        public List<RemoteModule> Modules = new List<RemoteModule>();
        public DateTime Fetched;

        public RemoteModule Find(string id)
        {
            foreach (var m in Modules) if (string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase)) return m;
            return null;
        }

        public static RemoteCatalog Parse(string json)
        {
            var d = Json.Obj(json);
            if (d == null) throw new Exception("Katalog ist kein gültiges JSON.");
            var c = new RemoteCatalog { Fetched = DateTime.Now };
            object s;
            if (d.TryGetValue("suite", out s) && s is Dictionary<string, object>)
            {
                var sd = (Dictionary<string, object>)s;
                c.SuiteVersion = Json.Str(sd, "version");
                c.SuiteUrl = Json.Str(sd, "url");
                c.SuiteSha256 = Json.Str(sd, "sha256");
                c.SuiteNotes = Json.Str(sd, "notes");
            }
            object mods;
            if (d.TryGetValue("modules", out mods) && mods is object[])
            {
                foreach (var o in (object[])mods)
                {
                    var md = o as Dictionary<string, object>;
                    if (md == null) continue;
                    c.Modules.Add(new RemoteModule
                    {
                        Id = Json.Str(md, "id"), Name = Json.Str(md, "name"), Description = Json.Str(md, "description"),
                        Version = Json.Str(md, "version"), Type = Json.Str(md, "type", "module"), Url = Json.Str(md, "url"),
                        Sha256 = Json.Str(md, "sha256"), Notes = Json.Str(md, "notes"), Repo = Json.Str(md, "repo"), Requires = Json.Str(md, "requires"),
                        Size = Json.Long(md, "size")
                    });
                }
            }
            return c;
        }
    }

    /// <summary>module.json eines installierten Moduls.</summary>
    public class ModuleManifest
    {
        public string Id, Name, Description, Version, Type, Assembly, Class, Requires;
        public List<string> Widgets = new List<string>();
        public string Dir;

        public static ModuleManifest Load(string dir)
        {
            var f = Path.Combine(dir, "module.json");
            if (!File.Exists(f)) return null;
            var d = Json.Obj(File.ReadAllText(f, Encoding.UTF8));
            if (d == null) return null;
            return new ModuleManifest
            {
                Id = Json.Str(d, "id"), Name = Json.Str(d, "name"), Description = Json.Str(d, "description"),
                Version = Json.Str(d, "version"), Type = Json.Str(d, "type", "module"),
                Assembly = Json.Str(d, "assembly"), Class = Json.Str(d, "class"), Requires = Json.Str(d, "requires"),
                Widgets = Json.List(d, "widgets"), Dir = dir
            };
        }
    }

    public static class Versions
    {
        /// <summary>true, wenn b neuer als a ist.</summary>
        public static bool IsNewer(string a, string b)
        {
            Version va, vb;
            if (!System.Version.TryParse(Pad(a), out va)) return !string.IsNullOrEmpty(b);
            if (!System.Version.TryParse(Pad(b), out vb)) return false;
            return vb > va;
        }

        static string Pad(string v)
        {
            if (string.IsNullOrEmpty(v)) return "0.0";
            v = v.Trim().TrimStart('v', 'V');
            return v.IndexOf('.') < 0 ? v + ".0" : v;
        }
    }

    public static class Net
    {
        public const string FeedUrl = "https://raw.githubusercontent.com/Ascandir/Ascandir---Xeneon-Toolsuite/main/modules.json";
        public const string RepoUrl = "https://github.com/Ascandir/Ascandir---Xeneon-Toolsuite";

        static Net()
        {
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
        }

        static WebClient Client()
        {
            var wc = new WebClient();
            wc.Headers[HttpRequestHeader.UserAgent] = "Ascandir-Xeneon-Toolsuite";
            wc.Encoding = Encoding.UTF8;
            return wc;
        }

        /// <summary>Über die GitHub-API ist die Liste sofort aktuell (raw.githubusercontent.com hält sie bis zu 5 Minuten im Cache).</summary>
        public const string ApiFeedUrl = "https://api.github.com/repos/Ascandir/Ascandir---Xeneon-Toolsuite/contents/modules.json?ref=main";

        public static RemoteCatalog FetchCatalog()
        {
            try
            {
                using (var wc = Client())
                {
                    wc.Headers[HttpRequestHeader.Accept] = "application/vnd.github.raw+json";
                    return RemoteCatalog.Parse(wc.DownloadString(ApiFeedUrl));
                }
            }
            catch (Exception e)
            {
                Log.Write("Toolsuite", "GitHub-API nicht erreichbar (" + e.Message + "), nehme Ausweichadresse.");
            }
            using (var wc = Client())
            {
                wc.Headers[HttpRequestHeader.CacheControl] = "no-cache";
                string json = wc.DownloadString(FeedUrl + "?t=" + DateTime.UtcNow.Ticks);
                return RemoteCatalog.Parse(json);
            }
        }

        /// <summary>Lädt eine Datei herunter und prüft die SHA-256-Prüfsumme (falls angegeben).</summary>
        public static void Download(string url, string target, string sha256, Action<int> progress)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            string tmp = target + ".part";
            using (var wc = Client())
            {
                Exception err = null;
                var done = new System.Threading.ManualResetEvent(false);
                wc.DownloadProgressChanged += (s, e) => { if (progress != null) try { progress(e.ProgressPercentage); } catch { } };
                wc.DownloadFileCompleted += (s, e) => { err = e.Error; done.Set(); };
                wc.DownloadFileAsync(new Uri(url), tmp);
                done.WaitOne();
                if (err != null) { try { File.Delete(tmp); } catch { } throw new Exception("Download fehlgeschlagen: " + err.Message); }
            }
            if (!string.IsNullOrEmpty(sha256))
            {
                string actual = Sha256(tmp);
                if (!string.Equals(actual, sha256, StringComparison.OrdinalIgnoreCase))
                {
                    try { File.Delete(tmp); } catch { }
                    throw new Exception("Prüfsumme stimmt nicht – Download beschädigt. Bitte erneut versuchen.");
                }
            }
            if (File.Exists(target)) File.Delete(target);
            File.Move(tmp, target);
        }

        public static string Sha256(string file)
        {
            using (var sha = SHA256.Create())
            using (var fs = File.OpenRead(file))
            {
                var h = sha.ComputeHash(fs);
                var sb = new StringBuilder();
                foreach (var b in h) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
