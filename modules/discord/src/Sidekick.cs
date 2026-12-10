// Discord Sidekick – Kern: Anmeldung über die eigene Discord-App, Zustand (Server, Kanäle, Call, Chat, Benachrichtigungen) und Aktionen.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;

namespace DiscordSidekick
{
    public class Sidekick
    {
        // ------------------------------------------------ Zustand der Verbindung
        public enum Conn { Off, NoApp, NoDiscord, Connecting, NeedLogin, Authorizing, Online, Error }

        public Conn State { get; private set; }
        public string StateText { get; private set; }

        public static readonly string[] Scopes = { "rpc", "identify", "guilds", "messages.read", "rpc.notifications.read", "rpc.voice.read", "rpc.voice.write" };
        static readonly string[] MinimalScopes = { "rpc", "identify", "messages.read", "rpc.notifications.read" };

        readonly Config cfg;
        readonly Action<string> log;
        readonly object lk = new object();
        Ipc ipc;
        Thread loop;
        volatile bool running;
        volatile bool authWanted;
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        long version = 1;

        public event Action StateChanged;
        /// <summary>Neue Discord-Benachrichtigung (Titel, Text) – für die Sprechblase der Toolsuite.</summary>
        public event Action<string, string> Notification;

        // Daten
        Dictionary<string, object> me;
        List<Dictionary<string, object>> guilds = new List<Dictionary<string, object>>();
        readonly Dictionary<string, string> guildIcons = new Dictionary<string, string>();
        bool mute, deaf; int inVol = 100, outVol = 100;
        string callId, callGuild, callName;
        readonly Dictionary<string, Dictionary<string, object>> callMembers = new Dictionary<string, Dictionary<string, object>>();
        readonly List<string> callOrder = new List<string>();
        readonly HashSet<string> speaking = new HashSet<string>();
        readonly List<Dictionary<string, object>> notes = new List<Dictionary<string, object>>();
        int unread; long noteCounter;

        // Chat
        string chatId, chatName, chatGuild; int chatType;
        readonly List<Dictionary<string, object>> chatMessages = new List<Dictionary<string, object>>();
        long chatVersion = 1;
        string chatError;

        // Serveransicht (Kanäle + wer in welchem Sprachkanal ist)
        class GuildCache { public DateTime Loaded = DateTime.MinValue; public List<Dictionary<string, object>> Channels; public bool Busy; public string Error; public long Version; }
        readonly Dictionary<string, GuildCache> guildCache = new Dictionary<string, GuildCache>();
        string viewGuild; DateTime viewUntil;

        public Sidekick(Config cfg, Action<string> log)
        {
            this.cfg = cfg;
            this.log = log;
            State = Conn.Off; StateText = "Ausgeschaltet";
        }

        public string MeName { get { lock (lk) return me == null ? null : DisplayName(me, null); } }
        public bool Muted { get { return mute; } }
        public bool Deafened { get { return deaf; } }
        public string CallName { get { return callName; } }
        public bool InCall { get { return callId != null; } }
        public int CallCount { get { lock (lk) return callMembers.Count; } }

        void SetState(Conn s, string text)
        {
            bool changed = s != State || text != StateText;
            State = s; StateText = text;
            if (changed) { log(text); Bump(); }
        }

        void Bump()
        {
            Interlocked.Increment(ref version);
            var h = StateChanged; if (h != null) { try { h(); } catch { } }
        }

        // ------------------------------------------------ Lebenszyklus

        public void Start()
        {
            if (running) return;
            running = true;
            loop = new Thread(Loop) { IsBackground = true, Name = "Discord-Sidekick" };
            loop.Start();
        }

        public void Stop()
        {
            running = false;
            wake.Set();
            try { if (ipc != null) ipc.Close(); } catch { }
            SetState(Conn.Off, "Ausgeschaltet");
        }

        /// <summary>Client-ID/Secret wurden geändert oder der Nutzer will sich (neu) anmelden.</summary>
        public void Reconnect(bool login)
        {
            if (login) authWanted = true;
            // Wartet die Verbindung nur auf den Knopfdruck, bleibt sie offen; sonst neu verbinden (z. B. neue Client-ID)
            if (!(login && State == Conn.NeedLogin)) { try { if (ipc != null) ipc.Close(); } catch { } }
            wake.Set();
        }

        public void Logout()
        {
            cfg.AccessToken = ""; cfg.RefreshToken = ""; cfg.TokenExpiresUtc = DateTime.MinValue; cfg.Save();
            Reconnect(false);
        }

        void Loop()
        {
            int delay = 0;
            while (running)
            {
                if (delay > 0) wake.WaitOne(delay);
                if (!running) break;
                delay = 5000;
                if (!cfg.HasApp) { SetState(Conn.NoApp, "Einrichtung nötig: Client-ID und Client Secret eintragen"); delay = 3000; continue; }
                var c = new Ipc();
                var ready = new ManualResetEvent(false);
                Dictionary<string, object> readyData = null;
                string closeReason = null;
                c.Ready += d => { readyData = d; ready.Set(); };
                c.Closed += r => { closeReason = r; ready.Set(); wake.Set(); };
                c.Dispatch += OnDispatch;
                if (State != Conn.Online) SetState(Conn.Connecting, "Verbinde mit Discord …");
                if (!c.Connect(cfg.ClientId.Trim())) { SetState(Conn.NoDiscord, "Discord läuft nicht (Discord-Desktop-App starten)"); c.Dispose(); continue; }
                ipc = c;
                if (!ready.WaitOne(8000) || readyData == null)
                {
                    string r = closeReason ?? "Discord antwortet nicht";
                    if (r.Contains("4000") || r.Contains("Invalid Client ID") || r.Contains("4007")) r = "Discord kennt diese Client-ID nicht – bitte prüfen";
                    SetState(Conn.Error, r);
                    c.Dispose(); delay = 10000; continue;
                }
                try
                {
                    if (!Login(c)) { c.Dispose(); delay = 1500; continue; }
                    LoadInitial(c);
                    SetState(Conn.Online, "Verbunden als " + MeName);
                    // Solange die Verbindung steht: Serveransicht aktuell halten
                    while (running && c.IsOpen)
                    {
                        wake.WaitOne(1000);
                        if (!c.IsOpen || !running) break;
                        RefreshViewedGuild(c);
                    }
                    if (running)
                    {
                        if (closeReason == null) { delay = 500; SetState(Conn.Connecting, "Verbinde neu …"); }
                        else SetState(Conn.NoDiscord, closeReason);
                    }
                }
                catch (RpcException e)
                {
                    if (running) SetState(Conn.Error, "Discord-Fehler: " + e.Message);
                    delay = 8000;
                }
                catch (Exception e)
                {
                    if (running) SetState(Conn.Error, "Fehler: " + e.Message);
                    delay = 8000;
                }
                finally
                {
                    c.Dispose();
                    lock (lk) { callId = null; callMembers.Clear(); callOrder.Clear(); speaking.Clear(); chatId = null; guildCache.Clear(); }
                    Bump();
                }
            }
        }

        // ------------------------------------------------ Anmeldung (OAuth über die eigene App)

        bool Login(Ipc c)
        {
            // 1. vorhandenes Token
            if (!string.IsNullOrEmpty(cfg.AccessToken) && cfg.TokenExpiresUtc > DateTime.UtcNow.AddMinutes(5))
            {
                if (Authenticate(c)) return true;
            }
            // 2. auffrischen
            if (!string.IsNullOrEmpty(cfg.RefreshToken))
            {
                try { Token("grant_type=refresh_token&refresh_token=" + Uri.EscapeDataString(cfg.RefreshToken)); if (Authenticate(c)) return true; }
                catch (Exception e) { log("Token auffrischen fehlgeschlagen: " + e.Message); }
            }
            // 3. neu anmelden – nur auf Knopfdruck (Discord zeigt dann ein Fenster)
            if (!authWanted)
            {
                SetState(Conn.NeedLogin, "Anmeldung nötig – unter Discord Sidekick auf „Mit Discord verbinden“ klicken");
                while (running && c.IsOpen && !authWanted) wake.WaitOne(1000);
                if (!authWanted) return false;
            }
            authWanted = false;
            SetState(Conn.Authorizing, "Bitte in Discord auf „Autorisieren“ klicken …");
            string code;
            try { code = Authorize(c, Scopes); }
            catch (RpcException e) when (e.Message.IndexOf("scope", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                log("Volle Rechte abgelehnt (" + e.Message + "), versuche weniger.");
                code = Authorize(c, MinimalScopes);
            }
            catch (RpcException e)
            {
                string m = e.Code == -1 ? "Keine Bestätigung in Discord (Zeit abgelaufen)" : (e.Code == 5000 || e.Message.Contains("cancel") ? "Anmeldung in Discord abgebrochen" : "Anmeldung fehlgeschlagen: " + e.Message);
                SetState(Conn.NeedLogin, m + " – erneut auf „Mit Discord verbinden“ klicken");
                return false;
            }
            try
            {
                try { Token("grant_type=authorization_code&code=" + Uri.EscapeDataString(code)); }
                catch (WebException)
                {
                    Token("grant_type=authorization_code&code=" + Uri.EscapeDataString(code) + "&redirect_uri=" + Uri.EscapeDataString("http://localhost"));
                }
            }
            catch (Exception e)
            {
                SetState(Conn.NeedLogin, "Token-Abruf fehlgeschlagen (Client Secret und Redirect http://localhost prüfen): " + e.Message);
                return false;
            }
            return Authenticate(c);
        }

        string Authorize(Ipc c, string[] scopes)
        {
            var d = c.Call("AUTHORIZE", new Dictionary<string, object> { { "client_id", cfg.ClientId.Trim() }, { "scopes", scopes } }, 180000);
            var code = Json.S(d, "code");
            if (string.IsNullOrEmpty(code)) throw new RpcException(0, "Keine Freigabe erhalten");
            return code;
        }

        void Token(string body)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var req = (HttpWebRequest)WebRequest.Create("https://discord.com/api/oauth2/token");
            req.Method = "POST";
            req.ContentType = "application/x-www-form-urlencoded";
            req.UserAgent = "AscandirXeneonToolsuite-DiscordSidekick/1.0";
            req.Timeout = 15000;
            var bytes = Encoding.UTF8.GetBytes(body + "&client_id=" + Uri.EscapeDataString(cfg.ClientId.Trim()) + "&client_secret=" + Uri.EscapeDataString(cfg.ClientSecret.Trim()));
            using (var s = req.GetRequestStream()) s.Write(bytes, 0, bytes.Length);
            string text;
            try
            {
                using (var res = (HttpWebResponse)req.GetResponse())
                using (var r = new StreamReader(res.GetResponseStream(), Encoding.UTF8)) text = r.ReadToEnd();
            }
            catch (WebException e)
            {
                string detail = "";
                try { using (var r = new StreamReader(e.Response.GetResponseStream())) detail = r.ReadToEnd(); } catch { }
                log("Token-Antwort: " + (detail.Length > 300 ? detail.Substring(0, 300) : detail));
                throw;
            }
            var d = Json.Parse(text);
            string at = Json.S(d, "access_token");
            if (string.IsNullOrEmpty(at)) throw new Exception("Antwort ohne Token");
            cfg.AccessToken = at;
            var rt = Json.S(d, "refresh_token"); if (!string.IsNullOrEmpty(rt)) cfg.RefreshToken = rt;
            cfg.TokenExpiresUtc = DateTime.UtcNow.AddSeconds(Math.Max(60, Json.I(d, "expires_in", 604800)));
            cfg.Save();
        }

        bool Authenticate(Ipc c)
        {
            try
            {
                var d = c.Call("AUTHENTICATE", new Dictionary<string, object> { { "access_token", cfg.AccessToken } });
                lock (lk) me = Json.O(d, "user");
                return true;
            }
            catch (RpcException e)
            {
                log("Anmeldung mit gespeichertem Token fehlgeschlagen: " + e.Message);
                cfg.AccessToken = ""; cfg.Save();
                return false;
            }
        }

        // ------------------------------------------------ Grunddaten

        void LoadInitial(Ipc c)
        {
            var g = c.Call("GET_GUILDS");
            lock (lk) guilds = Json.A(g, "guilds");
            foreach (var x in guilds) { var icon = Json.S(x, "icon_url"); if (!string.IsNullOrEmpty(icon)) lock (lk) guildIcons[Json.S(x, "id")] = icon; }
            try { ApplyVoiceSettings(c.Call("GET_VOICE_SETTINGS")); } catch (RpcException e) { log("Spracheinstellungen nicht lesbar: " + e.Message); }
            foreach (var evt in new[] { "VOICE_SETTINGS_UPDATE", "VOICE_CHANNEL_SELECT", "NOTIFICATION_CREATE" })
            {
                try { c.Subscribe(evt); } catch (RpcException e) { log("Abo " + evt + " nicht möglich: " + e.Message); }
            }
            try { SetCall(c, c.Call("GET_SELECTED_VOICE_CHANNEL")); } catch (RpcException e) { log("Aktueller Sprachkanal nicht lesbar: " + e.Message); }
            // Server-Icons nachladen (GET_GUILDS liefert sie nicht immer)
            ThreadPool.QueueUserWorkItem(_ =>
            {
                List<Dictionary<string, object>> list; lock (lk) list = guilds.ToList();
                foreach (var x in list)
                {
                    string id = Json.S(x, "id");
                    lock (lk) if (guildIcons.ContainsKey(id)) continue;
                    try
                    {
                        var d = c.Call("GET_GUILD", new Dictionary<string, object> { { "guild_id", id }, { "timeout", 5 } }, 6000);
                        var icon = Json.S(d, "icon_url");
                        lock (lk) guildIcons[id] = icon ?? "";
                    }
                    catch { }
                }
                Bump();
            });
        }

        void ApplyVoiceSettings(Dictionary<string, object> d)
        {
            if (d == null) return;
            lock (lk)
            {
                if (d.ContainsKey("mute")) mute = Json.B(d, "mute");
                if (d.ContainsKey("deaf")) deaf = Json.B(d, "deaf");
                var i = Json.O(d, "input"); if (i != null && i.ContainsKey("volume")) inVol = (int)Math.Round(Convert.ToDouble(i["volume"]));
                var o = Json.O(d, "output"); if (o != null && o.ContainsKey("volume")) outVol = (int)Math.Round(Convert.ToDouble(o["volume"]));
            }
            Bump();
        }

        static readonly string[] CallEvents = { "VOICE_STATE_CREATE", "VOICE_STATE_UPDATE", "VOICE_STATE_DELETE", "SPEAKING_START", "SPEAKING_STOP" };

        void SetCall(Ipc c, Dictionary<string, object> ch)
        {
            string newId = ch == null ? null : Json.S(ch, "id");
            string old;
            lock (lk) old = callId;
            if (old != null && old != newId)
                foreach (var e in CallEvents) c.Unsubscribe(e, new Dictionary<string, object> { { "channel_id", old } });
            lock (lk)
            {
                callId = newId;
                callName = ch == null ? null : Json.S(ch, "name");
                callGuild = ch == null ? null : Json.S(ch, "guild_id");
                callMembers.Clear(); callOrder.Clear(); speaking.Clear();
                if (ch != null)
                    foreach (var vs in Json.A(ch, "voice_states")) UpsertMember(vs);
            }
            if (newId != null && newId != old)
                foreach (var e in CallEvents)
                {
                    try { c.Subscribe(e, new Dictionary<string, object> { { "channel_id", newId } }); } catch (RpcException ex) { log("Abo " + e + ": " + ex.Message); }
                }
            Bump();
        }

        void UpsertMember(Dictionary<string, object> vs)
        {
            var u = Json.O(vs, "user"); if (u == null) return;
            string id = Json.S(u, "id");
            if (!callMembers.ContainsKey(id)) callOrder.Add(id);
            callMembers[id] = vs;
        }

        // ------------------------------------------------ Ereignisse von Discord

        void OnDispatch(string evt, Dictionary<string, object> d)
        {
            switch (evt)
            {
                case "VOICE_SETTINGS_UPDATE": ApplyVoiceSettings(d); break;
                case "VOICE_CHANNEL_SELECT":
                    {
                        string id = Json.S(d, "channel_id");
                        var c = ipc;
                        ThreadPool.QueueUserWorkItem(_ =>
                        {
                            try
                            {
                                if (id == null) SetCall(c, null);
                                else SetCall(c, c.Call("GET_CHANNEL", new Dictionary<string, object> { { "channel_id", id } }));
                            }
                            catch (Exception e) { log("Sprachkanal-Wechsel: " + e.Message); }
                            InvalidateGuilds();
                        });
                        break;
                    }
                case "VOICE_STATE_CREATE":
                case "VOICE_STATE_UPDATE":
                    lock (lk) UpsertMember(d);
                    Bump(); InvalidateGuilds();
                    break;
                case "VOICE_STATE_DELETE":
                    {
                        var u = Json.O(d, "user"); string id = Json.S(u, "id");
                        lock (lk) { callMembers.Remove(id ?? ""); callOrder.Remove(id); speaking.Remove(id ?? ""); }
                        Bump(); InvalidateGuilds();
                        break;
                    }
                case "SPEAKING_START":
                case "SPEAKING_STOP":
                    {
                        string id = Json.S(d, "user_id"); if (id == null) break;
                        lock (lk) { if (evt == "SPEAKING_START") speaking.Add(id); else speaking.Remove(id); }
                        Bump();
                        break;
                    }
                case "MESSAGE_CREATE":
                case "MESSAGE_UPDATE":
                case "MESSAGE_DELETE":
                    OnMessage(evt, d); break;
                case "NOTIFICATION_CREATE":
                    OnNotification(d); break;
            }
        }

        void OnMessage(string evt, Dictionary<string, object> d)
        {
            string ch = Json.S(d, "channel_id");
            var m = Json.O(d, "message"); if (m == null) return;
            string id = Json.S(m, "id");
            lock (lk)
            {
                if (ch != chatId) return;
                int idx = chatMessages.FindIndex(x => Json.S(x, "id") == id);
                if (evt == "MESSAGE_DELETE") { if (idx >= 0) chatMessages.RemoveAt(idx); }
                else if (idx >= 0) chatMessages[idx] = m;
                else { chatMessages.Add(m); while (chatMessages.Count > 80) chatMessages.RemoveAt(0); }
                chatVersion++;
            }
            Bump();
        }

        void OnNotification(Dictionary<string, object> d)
        {
            string ch = Json.S(d, "channel_id"), title = Json.S(d, "title") ?? "Discord", body = Json.S(d, "body") ?? "", icon = Json.S(d, "icon_url");
            var msg = Json.O(d, "message");
            lock (lk)
            {
                notes.Insert(0, new Dictionary<string, object>
                {
                    { "id", ++noteCounter }, { "time", NowMs() }, { "title", title }, { "body", body },
                    { "channelId", ch ?? "" }, { "icon", icon ?? "" }
                });
                while (notes.Count > 40) notes.RemoveAt(notes.Count - 1);
                unread++;
            }
            // Gesprächspartner merken (DMs tauchen in Discords Schnittstelle sonst nirgends auf)
            if (!string.IsNullOrEmpty(ch))
            {
                bool isGuild = msg != null && Json.Get(msg, "guild_id") != null;
                lock (lk)
                {
                    cfg.Recent.RemoveAll(f => f.Id == ch);
                    cfg.Recent.Insert(0, new Fav { Id = ch, Name = title, Icon = icon, Type = isGuild ? 0 : 1 });
                    while (cfg.Recent.Count > 16) cfg.Recent.RemoveAt(cfg.Recent.Count - 1);
                }
                cfg.Save();
            }
            Bump();
            var h = Notification; if (h != null && cfg.MirrorNotifications) { try { h(title, body); } catch { } }
        }

        static long NowMs() { return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds; }

        // ------------------------------------------------ Serveransicht

        void InvalidateGuilds() { lock (lk) foreach (var g in guildCache.Values) g.Loaded = DateTime.MinValue; }

        void RefreshViewedGuild(Ipc c)
        {
            string g;
            lock (lk) g = viewUntil > DateTime.UtcNow ? viewGuild : null;
            if (g == null) return;
            GuildCache gc;
            lock (lk) { if (!guildCache.TryGetValue(g, out gc)) guildCache[g] = gc = new GuildCache(); if (gc.Busy || (DateTime.UtcNow - gc.Loaded).TotalSeconds < 5) return; gc.Busy = true; }
            try { LoadGuild(c, g, gc); }
            finally { lock (lk) gc.Busy = false; }
        }

        bool loggedFields;
        readonly Dictionary<string, Tuple<int, string, DateTime>> chanMeta = new Dictionary<string, Tuple<int, string, DateTime>>();

        /// <summary>Position und Kategorie eines Kanals (aus GET_CHANNEL, 10 Minuten zwischengespeichert).</summary>
        Tuple<int, string> Meta(Ipc c, string id, Dictionary<string, object> full)
        {
            Tuple<int, string, DateTime> m;
            lock (lk) if (full == null && chanMeta.TryGetValue(id, out m) && (DateTime.UtcNow - m.Item3).TotalMinutes < 10) return Tuple.Create(m.Item1, m.Item2);
            try
            {
                if (full == null) full = c.Call("GET_CHANNEL", new Dictionary<string, object> { { "channel_id", id } }, 4000);
                int pos = full.ContainsKey("position") ? Json.I(full, "position") : int.MinValue;
                string parent = Json.S(full, "parent_id");
                lock (lk) chanMeta[id] = Tuple.Create(pos, parent, DateTime.UtcNow);
                return Tuple.Create(pos, parent);
            }
            catch (RpcException) { return Tuple.Create(int.MinValue, (string)null); }
        }

        void LoadGuild(Ipc c, string guildId, GuildCache gc)
        {
            try
            {
                var d = c.Call("GET_CHANNELS", new Dictionary<string, object> { { "guild_id", guildId } });
                var raw = Json.A(d, "channels");
                if (!loggedFields && raw.Count > 0)
                {
                    loggedFields = true;
                    log("Kanal-Felder von Discord: " + string.Join(", ", raw[0].Keys));
                }
                var list = new List<Dictionary<string, object>>();
                int order = 0;
                foreach (var ch in raw)
                {
                    int type = Json.I(ch, "type", -1);
                    string kind = type == 4 ? "cat" : (type == 2 || type == 13) ? "voice" : (type == 0 || type == 5 || type == 15 || type == 16) ? "text" : null;
                    if (kind == null) continue;
                    string id = Json.S(ch, "id");
                    var e = new Dictionary<string, object> { { "id", id }, { "name", Json.S(ch, "name") ?? "?" }, { "kind", kind }, { "order", order++ } };
                    int pos = ch.ContainsKey("position") ? Json.I(ch, "position") : int.MinValue;
                    string parent = Json.S(ch, "parent_id");
                    Dictionary<string, object> full = null;
                    if (kind == "voice")
                    {
                        try { full = c.Call("GET_CHANNEL", new Dictionary<string, object> { { "channel_id", id } }, 4000); } catch (RpcException) { }
                        var people = new List<object>();
                        if (full != null)
                        {
                            e["limit"] = Json.I(full, "user_limit");
                            foreach (var vs in Json.A(full, "voice_states")) people.Add(MemberOut(vs, false));
                        }
                        e["members"] = people;
                    }
                    if (pos == int.MinValue || (parent == null && !ch.ContainsKey("parent_id")))
                    {
                        var m = Meta(c, id, full);
                        if (pos == int.MinValue) pos = m.Item1;
                        if (parent == null) parent = m.Item2;
                    }
                    e["pos"] = pos == int.MinValue ? 100000 + (int)e["order"] : pos;
                    e["parent"] = parent;
                    list.Add(e);
                }
                list = Arrange(list);
                lock (lk) { gc.Channels = list; gc.Loaded = DateTime.UtcNow; gc.Error = null; gc.Version++; }
            }
            catch (RpcException e)
            {
                lock (lk) { gc.Error = e.Message; gc.Loaded = DateTime.UtcNow; gc.Version++; }
            }
        }

        /// <summary>Reihenfolge wie im Discord-Client: erst Kanäle ohne Kategorie, dann jede Kategorie mit ihren Kanälen
        /// (Textkanäle vor Sprachkanälen, jeweils nach Position).</summary>
        static List<Dictionary<string, object>> Arrange(List<Dictionary<string, object>> list)
        {
            bool tree = list.Any(x => x["parent"] != null);
            if (!tree)
            {
                // Ohne Kategorie-Infos: Positionen nutzen, wenn Discord sie liefert, sonst Discords Reihenfolge
                bool hasPos = list.Any(x => (int)x["pos"] < 100000);
                if (!hasPos) return list;
                return list.Where(x => (string)x["kind"] != "cat").OrderBy(x => (string)x["kind"] == "voice" ? 1 : 0).ThenBy(x => (int)x["pos"]).ThenBy(x => (int)x["order"]).ToList();
            }
            Func<IEnumerable<Dictionary<string, object>>, IEnumerable<Dictionary<string, object>>> sort = xs =>
                xs.OrderBy(x => (string)x["kind"] == "voice" ? 1 : 0).ThenBy(x => (int)x["pos"]).ThenBy(x => (int)x["order"]);
            var cats = list.Where(x => (string)x["kind"] == "cat").OrderBy(x => (int)x["pos"]).ThenBy(x => (int)x["order"]).ToList();
            var catIds = new HashSet<string>(cats.Select(x => (string)x["id"]));
            var res = new List<Dictionary<string, object>>();
            res.AddRange(sort(list.Where(x => (string)x["kind"] != "cat" && (x["parent"] == null || !catIds.Contains((string)x["parent"])))));
            foreach (var cat in cats)
            {
                res.Add(cat);
                res.AddRange(sort(list.Where(x => (string)x["kind"] != "cat" && (string)x["parent"] == (string)cat["id"])));
            }
            return res;
        }

        /// <summary>Kanäle eines Servers samt Personen in Sprachkanälen (für das Widget).</summary>
        public string GuildJson(string guildId)
        {
            var c = ipc;
            GuildCache gc;
            bool loadNow = false;
            lock (lk)
            {
                viewGuild = guildId; viewUntil = DateTime.UtcNow.AddSeconds(15);
                if (!guildCache.TryGetValue(guildId, out gc)) guildCache[guildId] = gc = new GuildCache();
                if (gc.Channels == null && !gc.Busy && State == Conn.Online) { gc.Busy = true; loadNow = true; }
            }
            if (loadNow) { try { LoadGuild(c, guildId, gc); } finally { lock (lk) gc.Busy = false; } }
            else wake.Set();
            lock (lk)
            {
                var res = new Dictionary<string, object>
                {
                    { "id", guildId }, { "v", gc.Version }, { "channels", (object)gc.Channels ?? new List<object>() },
                    { "loading", gc.Channels == null }, { "error", gc.Error }
                };
                return Json.Write(res);
            }
        }

        // ------------------------------------------------ Chat

        public string ChatJson(string channelId, long since)
        {
            var c = ipc;
            bool load = false;
            lock (lk) { if (channelId != chatId) load = true; }
            if (load && c != null && State == Conn.Online) OpenChat(c, channelId);
            lock (lk)
            {
                if (since == chatVersion && channelId == chatId) return "{\"same\":true}";
                var msgs = new List<object>();
                foreach (var m in chatMessages) msgs.Add(MessageOut(m));
                return Json.Write(new Dictionary<string, object>
                {
                    { "id", chatId }, { "v", chatVersion }, { "name", chatName }, { "guildId", chatGuild }, { "type", chatType },
                    { "error", chatError }, { "messages", msgs }
                });
            }
        }

        void OpenChat(Ipc c, string channelId)
        {
            string old;
            lock (lk) { old = chatId; chatId = channelId; chatMessages.Clear(); chatName = null; chatGuild = null; chatType = 0; chatError = null; chatVersion++; }
            if (old != null && old != channelId)
                foreach (var e in new[] { "MESSAGE_CREATE", "MESSAGE_UPDATE", "MESSAGE_DELETE" }) c.Unsubscribe(e, new Dictionary<string, object> { { "channel_id", old } });
            try
            {
                var d = c.Call("GET_CHANNEL", new Dictionary<string, object> { { "channel_id", channelId } }, 6000);
                lock (lk)
                {
                    if (chatId != channelId) return;
                    chatName = Json.S(d, "name");
                    chatGuild = Json.S(d, "guild_id");
                    chatType = Json.I(d, "type");
                    if (string.IsNullOrEmpty(chatName))
                    {
                        var fav = cfg.Recent.Concat(cfg.Favorites).FirstOrDefault(f => f.Id == channelId);
                        chatName = fav != null ? fav.Name : "Direktnachricht";
                    }
                    var msgs = Json.A(d, "messages");
                    chatMessages.AddRange(msgs.Skip(Math.Max(0, msgs.Count - 80)));
                    chatVersion++;
                }
                foreach (var e in new[] { "MESSAGE_CREATE", "MESSAGE_UPDATE", "MESSAGE_DELETE" })
                {
                    try { c.Subscribe(e, new Dictionary<string, object> { { "channel_id", channelId } }); } catch (RpcException ex) { log("Abo " + e + ": " + ex.Message); }
                }
            }
            catch (RpcException e)
            {
                lock (lk) { chatError = e.Code == 4006 || e.Message.Contains("permission") ? "Kein Zugriff auf diesen Kanal" : e.Message; chatVersion++; }
            }
            Bump();
        }

        // ------------------------------------------------ Vencord-Begleitplugin

        readonly object plk = new object();
        string plStructure = "null", plLive = "null";
        long plSv, plLv;
        DateTime plLast = DateTime.MinValue;
        readonly List<Dictionary<string, object>> plQueue = new List<Dictionary<string, object>>();
        readonly Dictionary<string, Tuple<ManualResetEvent, string[]>> plWait = new Dictionary<string, Tuple<ManualResetEvent, string[]>>();
        long plCmd;

        public bool PluginConnected { get { lock (plk) return (DateTime.UtcNow - plLast).TotalSeconds < 8; } }

        /// <summary>Datenstand vom Plugin: {"v":1,"structure":…,"live":…} (structure nur bei Änderungen). Antwort: wartende Befehle.</summary>
        public string PluginPush(string body)
        {
            bool wasConnected = PluginConnected;
            bool needStructure;
            List<Dictionary<string, object>> cmds;
            lock (plk)
            {
                const string lk2 = ",\"live\":";
                int li = body.LastIndexOf(lk2, StringComparison.Ordinal);
                if (li > 0 && body.EndsWith("}"))
                {
                    string live = body.Substring(li + lk2.Length, body.Length - li - lk2.Length - 1);
                    if (live != plLive) { plLive = live; plLv++; }
                    const string sk = ",\"structure\":";
                    int si = body.IndexOf(sk, StringComparison.Ordinal);
                    if (si > 0 && si < li) { plStructure = body.Substring(si + sk.Length, li - si - sk.Length); plSv++; }
                }
                plLast = DateTime.UtcNow;
                needStructure = plSv == 0;
                cmds = plQueue.ToList(); plQueue.Clear();
            }
            if (!wasConnected) { log("Vencord-Begleitplugin verbunden."); Bump(); }
            return Json.Write(new Dictionary<string, object> { { "needStructure", needStructure }, { "commands", cmds } });
        }

        public void PluginResult(string body)
        {
            var d = Json.Parse(body); if (d == null) return;
            string id = Json.S(d, "id");
            Tuple<ManualResetEvent, string[]> w;
            lock (plk) { if (!plWait.TryGetValue(id ?? "", out w)) return; plWait.Remove(id); }
            w.Item2[0] = Json.B(d, "ok") ? null : (Json.S(d, "error") ?? "Fehler");
            w.Item1.Set();
        }

        /// <summary>Für das Widget: Plugin-Daten, nur die Teile, die sich seit sv/lv geändert haben.</summary>
        public string PluginJson(long sv, long lv)
        {
            lock (plk)
            {
                bool con = (DateTime.UtcNow - plLast).TotalSeconds < 8;
                var sb = new StringBuilder("{\"connected\":").Append(con ? "true" : "false").Append(",\"sv\":").Append(plSv).Append(",\"lv\":").Append(plLv);
                if (con && sv != plSv) sb.Append(",\"structure\":").Append(plStructure);
                if (con && lv != plLv) sb.Append(",\"live\":").Append(plLive);
                return sb.Append('}').ToString();
            }
        }

        /// <summary>Befehl ans Plugin schicken und auf das Ergebnis warten. null = ok, sonst Fehlertext.</summary>
        string PluginCommand(Dictionary<string, object> c, int timeoutMs = 6000)
        {
            if (!PluginConnected) return "Vencord-Begleitplugin nicht verbunden";
            string id = Interlocked.Increment(ref plCmd).ToString();
            c["id"] = id;
            var w = Tuple.Create(new ManualResetEvent(false), new string[1]);
            lock (plk) { plWait[id] = w; plQueue.Add(c); }
            if (!w.Item1.WaitOne(timeoutMs)) { lock (plk) { plWait.Remove(id); plQueue.Remove(c); } return "Discord hat nicht reagiert"; }
            return w.Item2[0];
        }

        // ------------------------------------------------ Aktionen aus dem Widget

        public string Action(Dictionary<string, object> a)
        {
            var c = ipc;
            string what = Json.S(a, "do") ?? "";
            try
            {
                if (what == "fav") { ToggleFav(a); return Ok(); }
                if (what == "notesRead") { lock (lk) unread = 0; Bump(); return Ok(); }
                if (what == "notesClear") { lock (lk) { notes.Clear(); unread = 0; } Bump(); return Ok(); }
                if (what == "forgetRecent") { lock (lk) cfg.Recent.RemoveAll(f => f.Id == Json.S(a, "id")); cfg.Save(); Bump(); return Ok(); }
                if (what == "send")
                {
                    string r = PluginCommand(new Dictionary<string, object> { { "type", "send" }, { "channelId", Json.S(a, "id") }, { "content", Json.S(a, "content") ?? "" } });
                    return r == null ? Ok() : Err(r);
                }
                if (c == null || State != Conn.Online)
                {
                    // Ohne RPC-Verbindung, aber mit Plugin: Kanal öffnen / Sprachkanal über das Plugin
                    if (PluginConnected && (what == "open" || what == "join" || what == "leave"))
                    {
                        string r = PluginCommand(new Dictionary<string, object> { { "type", what == "open" ? "navigate" : what }, { "channelId", Json.S(a, "id") } });
                        return r == null ? Ok() : Err(r);
                    }
                    return Err("Nicht mit Discord verbunden");
                }
                switch (what)
                {
                    case "join":
                        c.Call("SELECT_VOICE_CHANNEL", new Dictionary<string, object> { { "channel_id", Json.S(a, "id") }, { "force", true }, { "timeout", 10 } }, 12000);
                        return Ok();
                    case "leave":
                        c.Call("SELECT_VOICE_CHANNEL", new Dictionary<string, object> { { "channel_id", null } });
                        return Ok();
                    case "open":
                        c.Call("SELECT_TEXT_CHANNEL", new Dictionary<string, object> { { "channel_id", Json.S(a, "id") }, { "timeout", 10 } }, 12000);
                        return Ok();
                    case "mute":
                        ApplyVoiceSettings(c.Call("SET_VOICE_SETTINGS", new Dictionary<string, object> { { "mute", !mute } }));
                        return Ok();
                    case "deaf":
                        ApplyVoiceSettings(c.Call("SET_VOICE_SETTINGS", new Dictionary<string, object> { { "deaf", !deaf } }));
                        return Ok();
                    case "inputVolume":
                        ApplyVoiceSettings(c.Call("SET_VOICE_SETTINGS", new Dictionary<string, object> { { "input", new Dictionary<string, object> { { "volume", Clamp(Json.I(a, "value", 100), 0, 100) } } } }));
                        return Ok();
                    case "outputVolume":
                        ApplyVoiceSettings(c.Call("SET_VOICE_SETTINGS", new Dictionary<string, object> { { "output", new Dictionary<string, object> { { "volume", Clamp(Json.I(a, "value", 100), 0, 200) } } } }));
                        return Ok();
                    case "userVolume":
                    case "userMute":
                        {
                            string uid = Json.S(a, "id");
                            var args = new Dictionary<string, object> { { "user_id", uid } };
                            if (what == "userVolume") args["volume"] = Clamp(Json.I(a, "value", 100), 0, 200);
                            else args["mute"] = Json.B(a, "value");
                            var r = c.Call("SET_USER_VOICE_SETTINGS", args);
                            lock (lk)
                            {
                                Dictionary<string, object> vs;
                                if (callMembers.TryGetValue(uid, out vs))
                                {
                                    if (r.ContainsKey("volume")) vs["volume"] = r["volume"];
                                    if (r.ContainsKey("mute")) vs["mute"] = r["mute"];
                                }
                            }
                            Bump();
                            return Ok();
                        }
                }
                return Err("Unbekannte Aktion");
            }
            catch (RpcException e)
            {
                log("Aktion " + what + ": " + e.Message);
                return Err(e.Code == 5003 ? "Du bist schon in einem Sprachkanal" : e.Message);
            }
        }

        // Für Tray-Menü / Einstellungen
        public void Do(string what) { ThreadPool.QueueUserWorkItem(_ => Action(new Dictionary<string, object> { { "do", what } })); }

        void ToggleFav(Dictionary<string, object> a)
        {
            string id = Json.S(a, "id"); if (string.IsNullOrEmpty(id)) return;
            lock (lk)
            {
                if (cfg.Favorites.RemoveAll(f => f.Id == id) == 0)
                {
                    string gid = Json.S(a, "guildId");
                    var g = guilds.FirstOrDefault(x => Json.S(x, "id") == gid);
                    cfg.Favorites.Add(new Fav { Id = id, Name = Json.S(a, "name"), GuildId = gid, GuildName = g != null ? Json.S(g, "name") : Json.S(a, "guildName"), Icon = Json.S(a, "icon"), Type = Json.I(a, "type") });
                }
            }
            cfg.Save();
            Bump();
        }

        static int Clamp(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }
        static string Ok() { return "{\"ok\":true}"; }
        static string Err(string m) { return Json.Write(new Dictionary<string, object> { { "ok", false }, { "error", m } }); }

        // ------------------------------------------------ Ausgabe fürs Widget

        public long Version { get { return Interlocked.Read(ref version); } }

        public string StateJson(long since)
        {
            long v = Version;
            if (since == v) return "{\"same\":true}";
            lock (lk)
            {
                var members = new List<object>();
                foreach (var id in callOrder) { Dictionary<string, object> vs; if (callMembers.TryGetValue(id, out vs)) members.Add(MemberOut(vs, true)); }
                var gl = new List<object>();
                foreach (var g in guilds)
                {
                    string id = Json.S(g, "id"), icon; guildIcons.TryGetValue(id, out icon);
                    gl.Add(new Dictionary<string, object> { { "id", id }, { "name", Json.S(g, "name") }, { "icon", icon ?? "" } });
                }
                string callGuildName = null;
                if (callGuild != null) { var g = guilds.FirstOrDefault(x => Json.S(x, "id") == callGuild); if (g != null) callGuildName = Json.S(g, "name"); }
                var res = new Dictionary<string, object>
                {
                    { "v", v },
                    { "status", new Dictionary<string, object> { { "code", State.ToString() }, { "text", StateText } } },
                    { "me", me == null ? null : new Dictionary<string, object> { { "id", Json.S(me, "id") }, { "name", DisplayName(me, null) }, { "avatar", Avatar(me) } } },
                    { "voice", new Dictionary<string, object> { { "mute", mute }, { "deaf", deaf }, { "input", inVol }, { "output", outVol } } },
                    { "call", callId == null ? null : new Dictionary<string, object> { { "id", callId }, { "name", callName }, { "guildId", callGuild }, { "guildName", callGuildName }, { "members", members } } },
                    { "guilds", gl },
                    { "notes", notes.ToList() },
                    { "unread", unread },
                    { "favorites", Config.FavsOut(cfg.Favorites) },
                    { "recent", Config.FavsOut(cfg.Recent) },
                    { "plugin", PluginConnected }
                };
                return Json.Write(res);
            }
        }

        Dictionary<string, object> MemberOut(Dictionary<string, object> vs, bool inCall)
        {
            var u = Json.O(vs, "user") ?? new Dictionary<string, object>();
            var st = Json.O(vs, "voice_state") ?? new Dictionary<string, object>();
            string id = Json.S(u, "id");
            var m = new Dictionary<string, object>
            {
                { "id", id }, { "name", DisplayName(u, Json.S(vs, "nick")) }, { "avatar", Avatar(u) },
                { "mute", Json.B(st, "mute") || Json.B(st, "suppress") }, { "deaf", Json.B(st, "deaf") },
                { "selfMute", Json.B(st, "self_mute") }, { "selfDeaf", Json.B(st, "self_deaf") },
                { "stream", Json.B(st, "self_stream") }, { "video", Json.B(st, "self_video") },
                { "bot", Json.B(u, "bot") }
            };
            if (inCall)
            {
                m["speaking"] = speaking.Contains(id ?? "");
                m["localMute"] = Json.B(vs, "mute");
                m["volume"] = vs.ContainsKey("volume") ? (int)Math.Round(Convert.ToDouble(vs["volume"])) : 100;
                m["me"] = me != null && Json.S(me, "id") == id;
            }
            return m;
        }

        Dictionary<string, object> MessageOut(Dictionary<string, object> m)
        {
            var a = Json.O(m, "author") ?? new Dictionary<string, object>();
            var atts = new List<object>();
            foreach (var x in Json.A(m, "attachments"))
            {
                string fn = Json.S(x, "filename") ?? "";
                string url = Json.S(x, "proxy_url") ?? Json.S(x, "url");
                string ct = Json.S(x, "content_type") ?? "";
                bool img = ct.StartsWith("image/") || (ct == "" && (Json.Get(x, "width") != null || System.Text.RegularExpressions.Regex.IsMatch(fn, @"\.(png|jpe?g|gif|webp)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase)));
                atts.Add(new Dictionary<string, object> { { "name", fn }, { "url", url }, { "image", img } });
            }
            var embeds = new List<object>();
            foreach (var x in Json.A(m, "embeds"))
            {
                var th = Json.O(x, "thumbnail") ?? Json.O(x, "image");
                var vid = Json.O(x, "video");
                var prov = Json.O(x, "provider");
                string type = Json.S(x, "type") ?? "rich";
                embeds.Add(new Dictionary<string, object>
                {
                    { "type", type }, { "title", Json.S(x, "title") }, { "description", Cut(Json.S(x, "description"), 400) }, { "url", Json.S(x, "url") },
                    { "thumb", th == null ? null : (Json.S(th, "proxy_url") ?? Json.S(th, "url")) },
                    { "big", type == "image" || type == "gifv" || Json.O(x, "image") != null },
                    { "color", x.ContainsKey("color") ? "#" + Json.I(x, "color").ToString("x6") : null },
                    { "provider", prov == null ? null : Json.S(prov, "name") }, { "hasVideo", vid != null }
                });
            }
            Dictionary<string, object> reply = null;
            var rm = Json.O(m, "referenced_message");
            if (rm != null)
            {
                var ra = Json.O(rm, "author") ?? new Dictionary<string, object>();
                reply = new Dictionary<string, object> { { "author", DisplayName(ra, null) }, { "avatar", Avatar(ra) }, { "content", Cut(Json.S(rm, "content") ?? "", 160) } };
            }
            var stickers = new List<object>();
            foreach (var st in Json.A(m, "sticker_items").Concat(Json.A(m, "stickers")))
            {
                string sid = Json.S(st, "id"); int fmt = Json.I(st, "format_type", 1);
                if (sid != null && fmt != 3) stickers.Add("https://media.discordapp.net/stickers/" + sid + (fmt == 4 ? ".gif" : ".png") + "?size=160");
            }
            var mentions = new List<object>();
            foreach (var u in Json.A(m, "mentions")) mentions.Add(new Dictionary<string, object> { { "id", Json.S(u, "id") }, { "name", DisplayName(u, null) } });
            return new Dictionary<string, object>
            {
                { "id", Json.S(m, "id") }, { "author", DisplayName(a, Json.S(m, "nick")) }, { "authorId", Json.S(a, "id") }, { "avatar", Avatar(a) },
                { "color", Json.S(m, "author_color") }, { "time", Json.S(m, "timestamp") }, { "edited", Json.Get(m, "edited_timestamp") != null },
                { "content", Json.S(m, "content") ?? "" }, { "attachments", atts }, { "embeds", embeds }, { "reply", reply }, { "stickers", stickers },
                { "type", Json.I(m, "type") }, { "pinned", Json.B(m, "pinned") },
                { "mentions", mentions }, { "bot", Json.B(a, "bot") }
            };
        }

        static string Cut(string s, int n) { return s == null || s.Length <= n ? s : s.Substring(0, n) + "…"; }

        static string DisplayName(Dictionary<string, object> u, string nick)
        {
            if (!string.IsNullOrEmpty(nick)) return nick;
            var g = Json.S(u, "global_name"); if (!string.IsNullOrEmpty(g)) return g;
            return Json.S(u, "username") ?? "?";
        }

        static string Avatar(Dictionary<string, object> u)
        {
            string id = Json.S(u, "id"), hash = Json.S(u, "avatar");
            if (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(hash)) return "https://cdn.discordapp.com/avatars/" + id + "/" + hash + ".png?size=64";
            long n; int idx = 0;
            string disc = Json.S(u, "discriminator");
            if (!string.IsNullOrEmpty(disc) && disc != "0" && long.TryParse(disc, out n)) idx = (int)(n % 5);
            else if (long.TryParse(id, out n)) idx = (int)((n >> 22) % 6);
            return "https://cdn.discordapp.com/embed/avatars/" + idx + ".png";
        }
    }
}
