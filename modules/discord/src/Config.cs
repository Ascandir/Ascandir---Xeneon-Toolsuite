// Discord Sidekick – Einstellungen (data\discord\sidekick.json). Geheimnisse (Client Secret, Tokens) sind mit Windows (DPAPI) verschlüsselt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace DiscordSidekick
{
    public class Fav
    {
        public string Id, Name, GuildId, GuildName, Icon;
        public int Type;   // 0 Text, 1 DM, 2 Sprache, 3 Gruppe
    }

    public class Config
    {
        public static string Folder;
        public static string FilePath { get { return Path.Combine(Folder, "sidekick.json"); } }

        public string ClientId = "";
        public string ClientSecret = "";
        public string AccessToken = "", RefreshToken = "";
        public DateTime TokenExpiresUtc = DateTime.MinValue;
        public bool MirrorNotifications = false;
        public bool Paused = false;
        public List<Fav> Favorites = new List<Fav>();
        public List<Fav> Recent = new List<Fav>();

        public bool HasApp { get { return ClientId.Trim().Length > 0 && ClientSecret.Trim().Length > 0; } }

        static string Protect(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            try { return "dp:" + Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(s), null, DataProtectionScope.CurrentUser)); }
            catch { return ""; }
        }

        static string Unprotect(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (!s.StartsWith("dp:")) return s;
            try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(s.Substring(3)), null, DataProtectionScope.CurrentUser)); }
            catch { return ""; }
        }

        static List<Fav> ReadFavs(object v)
        {
            var res = new List<Fav>();
            foreach (var o in Json.List(v))
                res.Add(new Fav { Id = Json.S(o, "id"), Name = Json.S(o, "name"), GuildId = Json.S(o, "guildId"), GuildName = Json.S(o, "guildName"), Icon = Json.S(o, "icon"), Type = Json.I(o, "type") });
            res.RemoveAll(f => string.IsNullOrEmpty(f.Id));
            return res;
        }

        public static List<object> FavsOut(List<Fav> list)
        {
            var res = new List<object>();
            foreach (var f in list)
                res.Add(new Dictionary<string, object> { { "id", f.Id }, { "name", f.Name ?? "" }, { "guildId", f.GuildId ?? "" }, { "guildName", f.GuildName ?? "" }, { "icon", f.Icon ?? "" }, { "type", f.Type } });
            return res;
        }

        public static Config Load()
        {
            var c = new Config();
            try
            {
                if (!File.Exists(FilePath)) return c;
                var d = Json.Parse(File.ReadAllText(FilePath, Encoding.UTF8));
                if (d == null) return c;
                c.ClientId = Json.S(d, "clientId") ?? "";
                c.ClientSecret = Unprotect(Json.S(d, "clientSecret"));
                c.AccessToken = Unprotect(Json.S(d, "accessToken"));
                c.RefreshToken = Unprotect(Json.S(d, "refreshToken"));
                long exp; if (long.TryParse(Json.S(d, "tokenExpires"), out exp)) c.TokenExpiresUtc = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(exp);
                c.MirrorNotifications = Json.B(d, "mirrorNotifications");
                c.Paused = Json.B(d, "paused");
                c.Favorites = ReadFavs(Json.Get(d, "favorites"));
                c.Recent = ReadFavs(Json.Get(d, "recent"));
            }
            catch { }
            return c;
        }

        readonly object saveLock = new object();

        public void Save()
        {
            lock (saveLock)
            {
                try
                {
                    Directory.CreateDirectory(Folder);
                    var d = new Dictionary<string, object>
                    {
                        { "clientId", ClientId.Trim() },
                        { "clientSecret", Protect(ClientSecret.Trim()) },
                        { "accessToken", Protect(AccessToken) },
                        { "refreshToken", Protect(RefreshToken) },
                        { "tokenExpires", (long)(TokenExpiresUtc - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds },
                        { "mirrorNotifications", MirrorNotifications },
                        { "paused", Paused },
                        { "favorites", FavsOut(Favorites) },
                        { "recent", FavsOut(Recent) }
                    };
                    string tmp = FilePath + ".tmp";
                    File.WriteAllText(tmp, Json.Write(d), new UTF8Encoding(false));
                    if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null); else File.Move(tmp, FilePath);
                }
                catch { }
            }
        }
    }
}
