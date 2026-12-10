/* Discord Sidekick – Widget für die Xeneon Edge.
 * Aufbau wie der Discord-Client (Serverleiste oben, Kanalliste mit Kategorien und Spacern wie im Server),
 * Call-Bereich im Stil von „Flow“. Daten kommen vom Toolsuite-Modul „Discord Sidekick“ (http://localhost:47820). */
(function () {
  "use strict";

  var PORT = 47820;
  var BASE = (location.protocol === "http:" && location.port === String(PORT)) ? location.origin : "http://localhost:" + PORT;
  var DEMO = /[?&]demo\b/.test(location.search);
  var MENTIONS = "@erwaehnungen";

  var settings = { layoutMode: "Automatisch", mainPanel: "Chat", showToasts: true, streamerMode: false, accentColor: "#5865f2", ringColor: "#23a55a", bgOpacity: 94, uiScale: 100 };
  var S = null, guildData = {}, chat = null;
  var connected = false, everConnected = false;
  var expanded = null, lastNote = -1, busy = {};
  var revealed = {}, seenSnap = {};
  var ui = loadUi();

  // ------------------------------------------------------------------ Symbole
  var I = {
    home: '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M19.7 6.3A16 16 0 0 0 15.6 5l-.5 1a15 15 0 0 0-6.2 0L8.4 5a16 16 0 0 0-4.1 1.3C1.7 10.1 1 13.9 1.3 17.6A16 16 0 0 0 6.3 20l1-1.6c-.6-.2-1.1-.5-1.6-.8l.4-.3a11.5 11.5 0 0 0 11.8 0l.4.3c-.5.3-1 .6-1.6.8l1 1.6a16 16 0 0 0 5-2.4c.4-4.3-.7-8-3-11.3zM8.7 15.3c-1 0-1.8-.9-1.8-2s.8-2 1.8-2 1.8.9 1.8 2-.8 2-1.8 2zm6.6 0c-1 0-1.8-.9-1.8-2s.8-2 1.8-2 1.8.9 1.8 2-.8 2-1.8 2z"/></svg>',
    hash: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><path d="M10 3 8 21M16 3l-2 18M4 8.5h17M3 15.5h17"/></svg>',
    speaker: '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M12 3a1 1 0 0 0-1.6-.8L6 6H3a1 1 0 0 0-1 1v10a1 1 0 0 0 1 1h3l4.4 3.8A1 1 0 0 0 12 21zM15.1 8.5a1 1 0 0 1 1.4.1 5.5 5.5 0 0 1 0 6.8 1 1 0 1 1-1.5-1.3 3.5 3.5 0 0 0 0-4.2 1 1 0 0 1 .1-1.4zm3-3a1 1 0 0 1 1.4.1 10 10 0 0 1 0 12.8 1 1 0 0 1-1.5-1.3 8 8 0 0 0 0-10.2 1 1 0 0 1 .1-1.4z"/></svg>',
    mic: '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M12 2a4 4 0 0 0-4 4v5a4 4 0 0 0 8 0V6a4 4 0 0 0-4-4z"/><path d="M6 11a1 1 0 1 0-2 0 8 8 0 0 0 7 7.9V21H8.5a1 1 0 1 0 0 2h7a1 1 0 1 0 0-2H13v-2.1a8 8 0 0 0 7-7.9 1 1 0 1 0-2 0 6 6 0 0 1-12 0z"/></svg>',
    micOff: '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M3.3 2.3a1 1 0 0 0-1.4 1.4l18.4 18.4a1 1 0 0 0 1.4-1.4l-3.5-3.5A8 8 0 0 0 20 11a1 1 0 1 0-2 0c0 1.3-.4 2.5-1.1 3.4l-1.4-1.4c.3-.6.5-1.3.5-2V6a4 4 0 0 0-7.8-1.3zM8 10.8V11a4 4 0 0 0 4.9 3.9zm-2 .2a1 1 0 1 0-2 0 8 8 0 0 0 7 7.9V21H8.5a1 1 0 1 0 0 2h7a1 1 0 1 0 0-2H13v-2.1a8 8 0 0 0 2.3-.7l-1.5-1.5A6 6 0 0 1 6 11z"/></svg>',
    head: '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M12 3a9 9 0 0 0-9 9v5a3 3 0 0 0 3 3h1a2 2 0 0 0 2-2v-4a2 2 0 0 0-2-2H5a7 7 0 0 1 14 0h-2a2 2 0 0 0-2 2v4a2 2 0 0 0 2 2h1a3 3 0 0 0 3-3v-5a9 9 0 0 0-9-9z"/></svg>',
    headOff: '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M2.3 2.3a1 1 0 0 1 1.4 0l18 18a1 1 0 0 1-1.4 1.4l-1.6-1.6a3 3 0 0 1-.7.9H17a2 2 0 0 1-2-2v-2.6L5 6.4A7 7 0 0 0 5 12h2a2 2 0 0 1 2 2v4a2 2 0 0 1-2 2H6a3 3 0 0 1-3-3v-5c0-2.2.8-4.3 2.1-5.9L2.3 3.7a1 1 0 0 1 0-1.4zM12 3a9 9 0 0 1 9 9v4.2l-2-2V12h-1.2L8 2.2A9 9 0 0 1 12 3z"/></svg>',
    leave: '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M21.7 13.5c-.9-1.2-4.4-3.5-9.7-3.5s-8.8 2.3-9.7 3.5a1.6 1.6 0 0 0 .1 2l1.6 1.7c.5.5 1.3.6 1.9.2l2.3-1.5c.5-.3.7-.9.6-1.4L8.5 13a10 10 0 0 1 7 0l-.3 1.5c-.1.5.1 1.1.6 1.4l2.3 1.5c.6.4 1.4.3 1.9-.2l1.6-1.7a1.6 1.6 0 0 0 .1-2z"/></svg>',
    gear: '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M19.4 13a7.5 7.5 0 0 0 0-2l2.1-1.6a.5.5 0 0 0 .1-.6l-2-3.5a.5.5 0 0 0-.6-.2l-2.5 1a7.3 7.3 0 0 0-1.7-1l-.4-2.6a.5.5 0 0 0-.5-.4h-4a.5.5 0 0 0-.5.4l-.4 2.7a7.3 7.3 0 0 0-1.7 1l-2.5-1a.5.5 0 0 0-.6.2l-2 3.4a.5.5 0 0 0 .1.6L4.6 11a7.5 7.5 0 0 0 0 2l-2.1 1.6a.5.5 0 0 0-.1.6l2 3.5c.1.2.4.3.6.2l2.5-1c.5.4 1.1.7 1.7 1l.4 2.6c0 .3.2.5.5.5h4c.3 0 .5-.2.5-.4l.4-2.7c.6-.3 1.2-.6 1.7-1l2.5 1c.2.1.5 0 .6-.2l2-3.5a.5.5 0 0 0-.1-.6zM12 15.5a3.5 3.5 0 1 1 0-7 3.5 3.5 0 0 1 0 7z"/></svg>',
    star: '<svg viewBox="0 0 24 24" fill="currentColor"><path d="m12 2.5 2.9 6 6.6.9-4.8 4.6 1.2 6.5L12 17.4l-5.9 3.1 1.2-6.5L2.5 9.4l6.6-.9z"/></svg>',
    open: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M14 4h6v6M20 4l-9 9M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5"/></svg>',
    bell: '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M12 2a6 6 0 0 0-6 6v3.6L4.3 15A1 1 0 0 0 5.2 16.5h13.6a1 1 0 0 0 .9-1.5L18 11.6V8a6 6 0 0 0-6-6zm-2.8 16a3 3 0 0 0 5.6 0z"/></svg>',
    chat: '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M4 3h16a2 2 0 0 1 2 2v11a2 2 0 0 1-2 2H9l-5 4v-4a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2z"/></svg>',
    users: '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8zm7.5 0a3.5 3.5 0 1 0 0-7 3.5 3.5 0 0 0 0 7zM1 19c0-3.3 3.6-6 8-6s8 2.7 8 6v1H1zm16.5 1v-1c0-1.8-.8-3.4-2-4.6a8 8 0 0 1 1-.1c3.6 0 6.5 2.1 6.5 4.7v1z"/></svg>',
    list: '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M4 5h3v3H4zm5 .5h11v2H9zM4 10.5h3v3H4zm5 .5h11v2H9zM4 16h3v3H4zm5 .5h11v2H9z"/></svg>',
    file: '<svg viewBox="0 0 24 24" width="16" height="16" fill="currentColor"><path d="M6 2h8l6 6v12a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2zm7 1.5V9h5.5z"/></svg>',
    video: '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M4 5h11a2 2 0 0 1 2 2v2.5l4-3v11l-4-3V17a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V7a2 2 0 0 1 2-2z"/></svg>',
    plug: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><path d="M9 2v5M15 2v5M6 7h12v4a6 6 0 0 1-12 0zM12 17v5"/></svg>'
  };

  I.chev = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round"><path d="m6 9 6 6 6-6"/></svg>';
  I.at = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round"><circle cx="12" cy="12" r="4"/><path d="M16 8v5a3 3 0 0 0 6 0v-1a10 10 0 1 0-4 8"/></svg>';
  I.signal = '<svg viewBox="0 0 24 24" fill="currentColor"><rect x="3" y="14" width="4" height="7" rx="1"/><rect x="10" y="9" width="4" height="12" rx="1"/><rect x="17" y="3" width="4" height="18" rx="1"/></svg>';
  I.forum = '<svg viewBox="0 0 24 24" fill="currentColor"><path d="M3 4h12a2 2 0 0 1 2 2v7a2 2 0 0 1-2 2H8l-4 3v-3a2 2 0 0 1-1-1.7V6a2 2 0 0 1 2-2zm16 4h1a2 2 0 0 1 2 2v7a2 2 0 0 1-1 1.7V22l-4-3h-5a2 2 0 0 1-2-2h7a2 2 0 0 0 2-2z"/></svg>';

  // ------------------------------------------------------------------ Hilfen
  function $(id) { return document.getElementById(id); }
  function esc(s) { return String(s == null ? "" : s).replace(/[&<>"']/g, function (c) { return { "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]; }); }
  function img(url) { if (!url) return ""; return DEMO ? url : BASE + "/img?u=" + encodeURIComponent(url); }
  function av(url, cls, speak) { return '<span class="av' + (cls ? " " + cls : "") + (speak ? " speak" : "") + '" style="background-image:url(\'' + esc(img(url)) + '\')"></span>'; }
  function initials(name) { var w = String(name || "?").replace(/[^\p{L}\p{N} ]/gu, "").trim().split(/\s+/); return ((w[0] || "?")[0] + (w[1] ? w[1][0] : "")).toUpperCase(); }
  function pad(n) { return n < 10 ? "0" + n : "" + n; }
  function hm(d) { return pad(d.getHours()) + ":" + pad(d.getMinutes()); }
  function sameDay(a, b) { return a.getFullYear() === b.getFullYear() && a.getMonth() === b.getMonth() && a.getDate() === b.getDate(); }
  function when(t) {
    var d = new Date(t); if (isNaN(d)) return "";
    var now = new Date(), y = new Date(now); y.setDate(now.getDate() - 1);
    if (sameDay(d, now)) return hm(d);
    if (sameDay(d, y)) return "Gestern um " + hm(d);
    return pad(d.getDate()) + "." + pad(d.getMonth() + 1) + "." + d.getFullYear() + " " + hm(d);
  }
  function dayLabel(d) { return d.getDate() + ". " + ["Januar", "Februar", "März", "April", "Mai", "Juni", "Juli", "August", "September", "Oktober", "November", "Dezember"][d.getMonth()] + " " + d.getFullYear(); }
  function loadUi() {
    var d = { guild: "home", chat: null, view: "side", closed: {}, seen: {} };
    try { var s = JSON.parse(localStorage.getItem("ascandir.discord.ui") || "null"); if (s) for (var k in d) if (s[k] != null) d[k] = s[k]; } catch (e) { }
    return d;
  }
  function saveUi() { try { localStorage.setItem("ascandir.discord.ui", JSON.stringify(ui)); } catch (e) { } }
  function isFav(id) { return !!(S && S.favorites.some(function (f) { return f.id === id; })); }
  function guildById(id) { return S && S.guilds.filter(function (g) { return g.id === id; })[0]; }
  function online() { return connected && S && S.status.code === "Online"; }
  function setHtml(el, h) { if (el._h !== h) { el.innerHTML = h; el._h = h; } }
  function keepScroll(el, h) { if (el._h === h) return; var t = el.scrollTop; el.innerHTML = h; el._h = h; el.scrollTop = t; }

  // ------------------------------------------------------------------ Verbindung zum Modul
  function getJSON(path) {
    if (DEMO) return Demo.get(path);
    return fetch(BASE + path, { cache: "no-store" }).then(function (r) { if (!r.ok) throw new Error("HTTP " + r.status); return r.json(); });
  }
  function act(data) {
    if (DEMO) return Demo.act(data);
    return fetch(BASE + "/action", { method: "POST", body: JSON.stringify(data), headers: { "Content-Type": "application/json" } })
      .then(function (r) { return r.json(); })
      .then(function (r) { if (r && r.ok === false && r.error) toast({ title: "Discord", body: r.error, error: true }); return r; })
      .catch(function () { toast({ title: "Sidekick", body: "Toolsuite nicht erreichbar", error: true }); });
  }

  function pollState() {
    getJSON("/state" + (S ? "?v=" + S.v : "")).then(function (d) {
      var was = connected; connected = true; everConnected = true;
      if (!d.same) onState(d); else if (!was) renderAll();
    }).catch(function () {
      if (connected || !everConnected) { connected = false; S = null; renderAll(); }
    }).then(function () { setTimeout(pollState, document.hidden ? 2000 : 400); });
  }

  function fetchGuild() {
    var g = ui.guild;
    var go = online() && g && g !== "home" && (layout() !== "s" || ui.view === "side");
    if (!go) return Promise.resolve();
    return getJSON("/guild?id=" + encodeURIComponent(g)).then(function (d) {
      if (ui.guild !== g) return;
      var old = guildData[g]; guildData[g] = d;
      if (!old || old.v !== d.v || old.loading !== d.loading) renderSide();
    }).catch(function () { });
  }
  var guildTimer = null;
  function pollGuild() {
    clearTimeout(guildTimer);
    fetchGuild().then(function () { clearTimeout(guildTimer); guildTimer = setTimeout(pollGuild, guildData[ui.guild] && guildData[ui.guild].loading ? 600 : 2500); });
  }

  function pollChat() {
    var id = ui.chat;
    var go = online() && id && id !== MENTIONS;
    (go ? getJSON("/chat?id=" + encodeURIComponent(id) + "&v=" + (chat && chat.id === id ? chat.v : -1)).then(function (d) {
      if (d.same || ui.chat !== id) return;
      chat = d; renderChat();
    }).catch(function () { }) : Promise.resolve()).then(function () { setTimeout(pollChat, 700); });
  }

  function onState(d) {
    var prev = S; S = d;
    var top = S.notes.length ? S.notes[0].id : 0;
    if (lastNote >= 0 && settings.showToasts) S.notes.filter(function (n) { return n.id > lastNote; }).reverse().forEach(function (n) { toast(n); });
    lastNote = Math.max(lastNote, top);
    if (!prev || prev.status.code !== S.status.code) { guildData = {}; renderAll(); pollGuild(); return; }
    renderServers(); renderCall(); renderBars(); renderTabs(); renderOverlay();
    if (ui.guild === "home" || callChanged(prev, S) || JSON.stringify(prev.favorites) !== JSON.stringify(S.favorites)) renderSide();
    renderChatHead();
    if (ui.chat === MENTIONS) renderChat();
    if (S.unread && (ui.chat === MENTIONS || ui.guild === "home") && (layout() === "l" || ui.view !== "call")) act({ do: "notesRead" });
  }
  function callChanged(a, b) { return JSON.stringify(a.call && a.call.members.map(function (m) { return m.id + (m.speaking ? 1 : 0) + (m.selfMute ? 1 : 0); }).concat(a.call.id)) !== JSON.stringify(b.call && b.call.members.map(function (m) { return m.id + (m.speaking ? 1 : 0) + (m.selfMute ? 1 : 0); }).concat(b.call.id)); }

  // ------------------------------------------------------------------ Layout
  function layout() {
    var m = settings.layoutMode || "";
    if (m.indexOf("Groß") === 0) return "l";
    if (m.indexOf("Mittel") === 0) return "m";
    if (m.indexOf("Klein") === 0) return "s";
    var w = window.innerWidth / (settings.uiScale / 100);
    return w >= 1100 ? "l" : w >= 640 ? "m" : "s";
  }
  function applyLayout() {
    var l = layout(), b = document.body;
    b.classList.remove("size-l", "size-m", "size-s"); b.classList.add("size-" + l);
    b.classList.toggle("main-call", settings.mainPanel === "Call");
    if (l === "m" && ui.view === "side") ui.view = settings.mainPanel === "Call" ? "call" : "chat";
    b.setAttribute("data-view", ui.view);
    var call = $("call"); if (call) call.classList.toggle("narrow", !!call.offsetWidth && call.offsetWidth < 330);
  }
  function setView(v) { ui.view = v; saveUi(); applyLayout(); renderTabs(); pollGuild(); }

  // ------------------------------------------------------------------ Darstellung
  function renderAll() { applyLayout(); renderServers(); renderSide(); renderBars(); renderChat(); renderCall(); renderTabs(); renderOverlay(); }

  function renderOverlay() {
    var o = $("overlay");
    if (online()) { o.hidden = true; return; }
    o.hidden = false;
    var title, text;
    if (!connected) { title = "Toolsuite nicht erreichbar"; text = esc("Läuft die Ascandir Xeneon Toolsuite und ist das Modul „Discord Sidekick“ installiert und eingeschaltet?"); }
    else {
      var c = S.status.code;
      title = { NoApp: "Einrichtung nötig", NeedLogin: "Mit Discord verbinden", Authorizing: "In Discord bestätigen", NoDiscord: "Discord läuft nicht", Connecting: "Verbinde …", Off: "Sidekick pausiert", Error: "Problem mit Discord" }[c] || "Discord";
      text = esc(S.status.text);
      if (c === "NoApp" || c === "NeedLogin") text += "<br>Öffne die Toolsuite → Discord Sidekick.";
    }
    o.innerHTML = I.plug + "<b>" + esc(title) + "</b><p>" + text + "</p>";
  }

  // ---------- Serverleiste oben
  function renderServers() {
    var r = $("servers");
    if (!S) { setHtml(r, ""); return; }
    var callG = S.call && S.call.guildId;
    var h = '<button class="srv home' + (ui.guild === "home" ? " on" : "") + '" data-act="guild" data-id="home" title="Start">' + I.home +
      (S.unread ? '<span class="badge">' + (S.unread > 99 ? "99+" : S.unread) + "</span>" : "") + '</button><span class="srvsep"></span>';
    S.guilds.forEach(function (g) {
      h += '<button class="srv' + (ui.guild === g.id ? " on" : "") + '" data-act="guild" data-id="' + esc(g.id) + '" title="' + esc(g.name) + '">' +
        (g.icon ? '<img src="' + esc(img(g.icon)) + '" alt="" />' : esc(initials(g.name))) +
        (callG === g.id ? '<span class="vdot">' + I.speaker + "</span>" : "") + "</button>";
    });
    setHtml(r, h);
  }

  // ---------- Kanalliste wie im Server
  function renderSide() {
    var head = $("sideHead"), body = $("sideBody");
    if (!S) { setHtml(head, ""); setHtml(body, ""); return; }
    if (ui.guild === "home") { setHtml(head, '<span class="htitle">Start</span>'); keepScroll(body, homeHtml()); return; }
    var g = guildById(ui.guild);
    if (!g) { ui.guild = "home"; saveUi(); renderSide(); return; }
    setHtml(head, '<span class="htitle">' + esc(g.name) + "</span>" + I.chev.replace("<svg", '<svg class="hico" style="width:1rem;height:1rem"'));
    var d = guildData[g.id];
    if (!d || d.loading) { keepScroll(body, '<div class="empty">Lade Kanäle …</div>'); return; }
    if (d.error) { keepScroll(body, '<div class="empty">' + esc(d.error) + "</div>"); return; }
    var h = "", cat = null, closed = false, anyCat = d.channels.some(function (c) { return c.kind === "cat"; });
    var callId = S.call && S.call.id;
    d.channels.forEach(function (c) {
      if (c.kind === "cat") {
        cat = c.id; closed = !!ui.closed[c.id];
        h += '<button class="cat' + (closed ? " closed" : "") + '" data-act="cat" data-id="' + esc(c.id) + '"><span class="cn">' + esc(c.name) + "</span>" + I.chev.replace("<svg", '<svg class="chev"') + "</button>";
        return;
      }
      // Zugeklappt: wie im Client nur den offenen Chat und den eigenen Sprachkanal zeigen
      if (closed && c.id !== ui.chat && c.id !== callId) return;
      h += c.kind === "voice" ? voiceRow(c, g) : textRow(c, g);
    });
    if (!anyCat && d.channels.length) {
      // Discord hat keine Kategorien geliefert: wenigstens Text- und Sprachkanäle trennen
      var t = d.channels.filter(function (c) { return c.kind === "text"; }), v = d.channels.filter(function (c) { return c.kind === "voice"; });
      if (t.length && v.length && t.every(function (c, i) { return d.channels.indexOf(c) < d.channels.indexOf(v[0]); })) {
        h = '<div class="cat plain">Textkanäle</div>' + t.map(function (c) { return textRow(c, g); }).join("") + '<div class="cat plain">Sprachkanäle</div>' + v.map(function (c) { return voiceRow(c, g); }).join("");
      }
    }
    if (!h) h = '<div class="empty">Keine Kanäle sichtbar.</div>';
    keepScroll(body, h);
  }

  function starHtml(id, name, gid, type) {
    return '<span class="star' + (isFav(id) ? " fav" : "") + '" data-act="fav" data-id="' + esc(id) + '" data-name="' + esc(name) + '" data-guild="' + esc(gid || "") + '" data-type="' + type + '">' + I.star + "</span>";
  }

  function textRow(c, g, iconUrl) {
    var dm = c.type === 1 || c.type === 3;
    return '<button class="ch' + (ui.chat === c.id ? " on" : "") + '" data-act="chat" data-id="' + esc(c.id) + '">' +
      (iconUrl ? av(iconUrl) : '<span class="ico">' + (dm ? I.chat : I.hash) + "</span>") +
      '<span class="name">' + esc(c.name) + "</span>" + (c.sub ? '<span class="sub">' + esc(c.sub) + "</span>" : "") +
      starHtml(c.id, c.name, g ? g.id : "", c.type != null ? c.type : 0) + "</button>";
  }

  function voiceRow(c, g, sub) {
    var cur = S.call && S.call.id === c.id;
    var members = cur ? S.call.members : (c.members || []);
    var h = '<button class="ch voice' + (cur ? " current" : "") + (expanded === c.id ? " on" : "") + '" data-act="voice" data-id="' + esc(c.id) + '">' +
      '<span class="ico">' + I.speaker + '</span><span class="name">' + esc(c.name) + "</span>" +
      (sub ? '<span class="sub">' + esc(sub) + "</span>" : "") +
      (c.limit ? '<span class="sub limit">' + pad(members.length) + "/" + pad(c.limit) + "</span>" : "") +
      starHtml(c.id, c.name, g ? g.id : "", 2) + "</button>";
    if (expanded === c.id) {
      h += '<div class="joinbar">' + (cur ? '<button class="btn stop" data-act="leave">' + I.leave + "Verlassen</button>"
        : '<button class="btn go" data-act="join" data-id="' + esc(c.id) + '">' + I.speaker + (S.call ? "Wechseln" : "Beitreten") + "</button>") + "</div>";
    }
    if (members.length) {
      h += '<div class="vmembers">';
      members.forEach(function (m) {
        h += '<div class="vm' + (m.speaking ? " speak" : "") + '">' + av(m.avatar, "", m.speaking) + '<span class="n">' + esc(m.name) + "</span>" +
          '<span class="st">' + (m.stream ? '<span class="live-tag">LIVE</span>' : "") + stateIcons(m) + "</span></div>";
      });
      h += "</div>";
    }
    return h;
  }

  function stateIcons(m) {
    var h = "";
    if (m.video) h += "<span>" + I.video + "</span>";
    if (m.deaf || m.selfDeaf) h += '<span class="red">' + I.headOff + "</span>";
    else if (m.mute || m.selfMute) h += '<span class="red">' + I.micOff + "</span>";
    return h;
  }

  function homeHtml() {
    var h = "";
    if (S.favorites.length) {
      h += '<div class="cat plain">Favoriten</div>';
      S.favorites.forEach(function (f) {
        var g = guildById(f.guildId), sub = g ? g.name : (f.guildName || "");
        if (f.type === 2) h += voiceRow({ id: f.id, name: f.name, members: [] }, g, sub);
        else h += textRow({ id: f.id, name: f.name, sub: sub, type: f.type }, g, f.type === 1 ? f.icon : null);
      });
    }
    if (S.recent.length) {
      h += '<div class="cat plain">Direktnachrichten</div>';
      S.recent.slice(0, 12).forEach(function (f) { h += textRow({ id: f.id, name: f.name, type: f.type }, null, f.icon || null); });
    }
    if (!h) h = '<div class="empty">' + I.star + "Mit dem ★ neben einem Kanal landet er hier.<br>Leute, die dir schreiben, erscheinen hier als Direktnachricht.</div>";
    return h;
  }

  // ---------- Leisten unten links (Sprachverbindung, eigener Nutzer)
  function renderBars() {
    var vb = $("voiceBar"), ub = $("userBar");
    if (!online()) { setHtml(vb, ""); setHtml(ub, ""); return; }
    var c = S.call, v = S.voice;
    setHtml(vb, c ? '<div class="vt"><div class="vs">' + I.signal + 'Sprachverbindung hergestellt</div><div class="vc">' + esc(c.name) + (c.guildName ? " / " + esc(c.guildName) : "") + "</div></div>" +
      '<button class="ub danger hold" data-hold="leave" title="Gedrückt halten zum Auflegen">' + I.leave + "</button>" : "");
    setHtml(ub, (S.me ? av(S.me.avatar) + '<span class="un">' + esc(S.me.name) + "</span>" : '<span class="un"></span>') +
      '<button class="ub' + (v.mute ? " on" : "") + '" data-ptt="1" title="Mikrofon (halten = kurz sprechen)">' + (v.mute ? I.micOff : I.mic) + "</button>" +
      '<button class="ub' + (v.deaf ? " on" : "") + '" data-act="deaf" title="Ton">' + (v.deaf ? I.headOff : I.head) + "</button>" +
      '<button class="ub" data-act="self" title="Lautstärke">' + I.gear + "</button>");
  }

  // ---------- Chat
  function chatTabs() {
    var list = [];
    S.favorites.forEach(function (f) { if (f.type !== 2) list.push(f); });
    S.recent.slice(0, 4).forEach(function (f) { if (!list.some(function (x) { return x.id === f.id; })) list.push(f); });
    if (ui.chat && ui.chat !== MENTIONS && !list.some(function (x) { return x.id === ui.chat; }))
      list.unshift({ id: ui.chat, name: chat && chat.id === ui.chat ? chat.name : "…", type: chat && chat.id === ui.chat ? chat.type : 0 });
    var h = '<button class="ctab' + (ui.chat === MENTIONS ? " on" : "") + '" data-act="chat" data-id="' + MENTIONS + '">' + I.at + "<span>Erwähnungen</span>" + (S.unread ? '<span class="badge">' + S.unread + "</span>" : "") + "</button>";
    list.forEach(function (f) {
      var dm = f.type === 1 || f.type === 3;
      h += '<button class="ctab' + (ui.chat === f.id ? " on" : "") + '" data-act="chat" data-id="' + esc(f.id) + '">' + (dm && f.icon ? av(f.icon) : (dm ? I.chat : I.hash)) + "<span>" + esc(f.name || "…") + "</span></button>";
    });
    return h;
  }

  function renderChatHead() {
    var head = $("chatHead");
    if (!S) { setHtml(head, ""); return; }
    var h = '<div class="ctabs">' + chatTabs() + "</div>";
    if (ui.chat && ui.chat !== MENTIONS) {
      var dm = chat && (chat.type === 1 || chat.type === 3);
      h += '<button class="hbtn icon" data-act="fav" data-id="' + esc(ui.chat) + '" data-name="' + esc(chat && chat.name || "") + '" data-guild="' + esc(chat && chat.guildId || "") + '" data-type="' + (dm ? 1 : 0) + '" style="color:' + (isFav(ui.chat) ? "var(--yellow)" : "var(--dim)") + '">' + I.star + "</button>";
    }
    setHtml(head, h);
  }

  function fmt(text, mentions) {
    var map = {}; (mentions || []).forEach(function (m) { map[m.id] = m.name; });
    var codes = [];
    var s = String(text || "").replace(/```(?:[a-z0-9]+\n)?([\s\S]*?)```/gi, function (_, c) { codes.push("<pre>" + esc(c) + "</pre>"); return "\u0000" + (codes.length - 1) + "\u0000"; })
      .replace(/`([^`\n]+)`/g, function (_, c) { codes.push("<code>" + esc(c) + "</code>"); return "\u0000" + (codes.length - 1) + "\u0000"; });
    s = esc(s);
    s = s.replace(/&lt;@!?(\d+)&gt;/g, function (_, id) { return '<span class="mention">@' + esc(map[id] || "Nutzer") + "</span>"; })
      .replace(/&lt;@&amp;(\d+)&gt;/g, '<span class="mention">@Rolle</span>')
      .replace(/&lt;#(\d+)&gt;/g, '<span class="mention">#Kanal</span>')
      .replace(/&lt;(a?):(\w+):(\d+)&gt;/g, function (_, a, n, id) { return '<img class="emoji" alt=":' + n + ':" src="' + esc(img("https://cdn.discordapp.com/emojis/" + id + "." + (a ? "gif" : "png") + "?size=48")) + '" />'; })
      .replace(/&lt;t:(\d+)(?::\w)?&gt;/g, function (_, t) { return esc(when(Number(t) * 1000)); })
      .replace(/\|\|([\s\S]+?)\|\|/g, '<span class="spoiler" data-act="spoiler">$1</span>')
      .replace(/\*\*([^*]+)\*\*/g, "<b>$1</b>")
      .replace(/(^|[^*])\*([^*\n]+)\*/g, "$1<i>$2</i>")
      .replace(/__([^_]+)__/g, "<u>$1</u>")
      .replace(/~~([^~]+)~~/g, "<s>$1</s>")
      .replace(/(https?:\/\/[^\s<]+)/g, '<a>$1</a>')
      .replace(/@everyone|@here/g, '<span class="mention">$&</span>');
    return s.replace(/\u0000(\d+)\u0000/g, function (_, i) { return codes[+i]; });
  }

  function newer(a, b) { return a.length !== b.length ? a.length > b.length : a > b; }
  function onlyEmoji(t) { return /^(\s*(<a?:\w+:\d+>|\p{Extended_Pictographic}️?)\s*){1,3}$/u.test(t || ""); }

  function messageHtml(m, i) {
    var h = '<div class="m">';
    if (m.reply) h += '<div class="reply">' + av(m.reply.avatar) + "<b>@" + esc(m.reply.author) + "</b><span>" + esc(m.reply.content) + "</span></div>";
    var hide = settings.streamerMode && !revealed[m.id];
    if (m.content) h += '<div class="txt' + (onlyEmoji(m.content) ? " big-emoji" : "") + (hide ? " hidden" : "") + '"' + (hide ? ' data-act="reveal" data-id="' + esc(m.id) + '"' : "") + ">" + fmt(m.content, m.mentions) + (m.edited ? '<span class="edited">(bearbeitet)</span>' : "") + "</div>";
    (m.attachments || []).forEach(function (a) {
      h += '<div class="att">' + (a.image ? '<img src="' + esc(img(a.url)) + '" alt="" loading="lazy" />' : '<span class="file">' + I.file + esc(a.name) + "</span>") + "</div>";
    });
    (m.stickers || []).forEach(function (u) { h += '<div class="sticker"><img src="' + esc(img(u)) + '" alt="" /></div>'; });
    (m.embeds || []).forEach(function (e) {
      if (e.big && e.thumb) { h += '<div class="embed big"><img src="' + esc(img(e.thumb)) + '" alt="" loading="lazy" /></div>'; return; }
      if (!e.title && !e.description && !e.thumb) return;
      h += '<div class="embed"' + (e.color ? ' style="border-left-color:' + esc(e.color) + '"' : "") + '><div class="eb">' + (e.provider ? '<div class="ep">' + esc(e.provider) + "</div>" : "") +
        (e.title ? '<div class="et">' + esc(e.title) + "</div>" : "") + (e.description ? '<div class="ed">' + esc(e.description) + "</div>" : "") + "</div>" +
        (e.thumb ? '<img src="' + esc(img(e.thumb)) + '" alt="" loading="lazy" />' : "") + "</div>";
    });
    return h + "</div>";
  }

  function renderChat() {
    renderChatHead();
    var body = $("chatBody"), foot = $("chatFoot");
    if (!S) { setHtml(body, ""); setHtml(foot, ""); return; }
    if (ui.chat === MENTIONS) {
      var h0 = '<div class="spacer"></div>';
      if (!S.notes.length) h0 += '<div class="empty">' + I.bell + "Noch keine Erwähnungen oder Nachrichten an dich.</div>";
      S.notes.slice().reverse().forEach(function (n) {
        h0 += '<button class="note" data-act="note" data-id="' + esc(n.channelId) + '">' + av(n.icon) + '<span class="tb"><span class="tt"><span>' + esc(n.title) + '</span><span class="when">' + esc(when(n.time)) + '</span></span><span class="tx">' + esc(n.body) + "</span></span></button>";
      });
      setHtml(body, h0); body.scrollTop = body.scrollHeight;
      setHtml(foot, S.notes.length ? '<div class="readonly"><span>Tippe eine Benachrichtigung an, um den Chat zu öffnen.</span><button class="btn" data-act="notesClear">Leeren</button></div>' : "");
      return;
    }
    if (!ui.chat) {
      setHtml(body, '<div class="spacer"></div><div class="empty">' + I.chat + "Tippe links auf einen Textkanal, um mitzulesen.</div><div class=\"spacer\"></div>");
      setHtml(foot, ""); return;
    }
    if (!chat || chat.id !== ui.chat) { setHtml(body, '<div class="empty">Lade Nachrichten …</div>'); return; }
    setHtml(foot, '<div class="readonly"><span>Nachricht an ' + (chat.type === 1 || chat.type === 3 ? "@" : "#") + esc(chat.name || "") + ' – schreiben geht nur in Discord</span><button class="btn" data-act="open" data-id="' + esc(chat.id) + '">' + I.open + "In Discord</button></div>");
    var h = '<div class="spacer"></div>';
    if (chat.error) h += '<div class="empty">' + esc(chat.error) + "</div>";
    else if (!chat.messages.length) h += '<div class="empty">Keine Nachrichten (oder Discord gibt für diesen Kanal keine heraus).</div>';
    if (seenSnap.id !== chat.id) seenSnap = { id: chat.id, val: ui.seen[chat.id] };
    var seen = seenSnap.val, prev = null, newDone = false, group = "";
    function flush() { if (group) { h += group + "</div></div>"; group = ""; } }
    chat.messages.forEach(function (m, i) {
      var d = new Date(m.time);
      var newDay = !prev || !sameDay(new Date(prev.time), d);
      var isNew = !newDone && seen && newer(String(m.id), String(seen));
      if (newDay || isNew) flush();
      if (newDay) h += '<div class="daysep"><span>' + esc(dayLabel(d)) + "</span>" + (isNew ? '<span class="n" style="position:absolute;right:0;top:.05rem;padding:.08rem .6rem;border-radius:1rem;font-size:.72rem;font-weight:700;background:var(--accent);color:#fff">Neu</span>' : "") + "</div>";
      else if (isNew) h += '<div class="newsep"><span class="n">Neu</span></div>';
      if (isNew) newDone = true;
      var first = newDay || isNew || !prev || prev.authorId !== m.authorId || (d - new Date(prev.time)) > 7 * 60000 || m.reply;
      if (first) {
        flush();
        group = '<div class="mg">' + av(m.avatar) + '<div class="body"><div class="meta"><span class="who" style="' + (m.color ? "color:" + esc(m.color) : "") + '">' + esc(m.author) + "</span>" +
          (m.bot ? '<span class="bot">BOT</span>' : "") + '<span class="when">' + esc(when(m.time)) + "</span></div>";
      }
      group += messageHtml(m, i);
      prev = m;
    });
    flush();
    if (body._h === h) return;
    var atBottom = body.scrollHeight - body.scrollTop - body.clientHeight < 80 || body._chat !== chat.id;
    body.innerHTML = h; body._h = h; body._chat = chat.id;
    if (atBottom) body.scrollTop = body.scrollHeight;
    var imgs = body.querySelectorAll("img");
    for (var i = 0; i < imgs.length; i++) imgs[i].addEventListener("load", function () { if (atBottom) body.scrollTop = body.scrollHeight; });
    // gelesen bis zur letzten Nachricht (für die „Neu“-Linie beim nächsten Öffnen)
    var last = chat.messages.length ? chat.messages[chat.messages.length - 1].id : null;
    if (last && ui.seenPending !== chat.id + last) { ui.seenPending = chat.id + last; clearTimeout(renderChat._t); var cid = chat.id; renderChat._t = setTimeout(function () { ui.seen[cid] = last; saveUi(); }, 4000); }
  }

  // ---------- Call (Flow-Stil)
  function renderCall() {
    var head = $("callHead"), body = $("callBody"), ctl = $("callCtl");
    if (!S) { setHtml(head, ""); setHtml(body, ""); setHtml(ctl, ""); return; }
    var c = S.call;
    setHtml(head, c ? '<span class="hico" style="color:var(--green)">' + I.speaker + '</span><span class="htitle">' + esc(c.name) + (c.guildName ? ' <span class="hsub">· ' + esc(c.guildName) + "</span>" : "") + '</span><span class="hsub">' + c.members.length + "</span>" : '<span class="htitle">Kein Call</span>');
    var h;
    if (!c) {
      body.className = "scroll none";
      var favs = S.favorites.filter(function (f) { return f.type === 2; });
      h = '<div class="empty">' + I.users + "Du bist in keinem Sprachkanal." + (favs.length ? "" : "<br>Tippe links auf einen Sprachkanal und dann auf „Beitreten“.") + "</div>";
      favs.forEach(function (f) { var g = guildById(f.guildId); h += '<button class="ch voice" data-act="join" data-id="' + esc(f.id) + '"><span class="ico">' + I.speaker + '</span><span class="name">' + esc(f.name) + '</span><span class="sub">' + esc(g ? g.name : f.guildName) + "</span></button>"; });
    } else {
      body.className = "scroll";
      h = "";
      c.members.forEach(function (m) {
        var b = stateIcons(m);
        h += '<button class="pc' + (m.speaking ? " speak" : "") + '" data-act="member" data-id="' + esc(m.id) + '"><span class="ring">' + av(m.avatar) +
          (b ? '<span class="badges">' + b + "</span>" : "") + "</span>" + (m.stream ? '<span class="live-tag">LIVE</span>' : "") +
          '<span class="n">' + esc(m.name) + "</span>" + '<span class="vol">' + (!m.me && (m.volume !== 100 || m.localMute) ? (m.localMute ? "stumm für dich" : m.volume + " %") : "") + "</span></button>";
      });
    }
    setHtml(body, h);
    var v = S.voice;
    setHtml(ctl, '<button class="cbtn' + (v.mute ? " on" : "") + '" data-ptt="1" title="Tippen: stumm · Halten: kurz sprechen">' + (v.mute ? I.micOff : I.mic) + '<span class="lbl">' + (v.mute ? "Stumm" : "Mikro") + "</span></button>" +
      '<button class="cbtn' + (v.deaf ? " on" : "") + '" data-act="deaf">' + (v.deaf ? I.headOff : I.head) + '<span class="lbl">' + (v.deaf ? "Taub" : "Ton") + "</span></button>" +
      '<button class="cbtn icon" data-act="self" title="Lautstärke">' + I.gear + "</button>" +
      '<button class="cbtn leave hold" data-hold="leave"' + (c ? "" : " disabled") + ' title="Gedrückt halten zum Auflegen">' + I.leave + '<span class="lbl">Halten</span></button>');
  }

  function renderTabs() {
    var t = $("tabs"); if (!t) return;
    var n = S && S.call ? S.call.members.length : 0;
    var chatTab = '<button class="tab' + (ui.view === "chat" ? " on" : "") + '" data-act="view" data-v="chat">' + I.chat + "<span>Chat</span>" + (S && S.unread ? '<span class="badge">' + S.unread + "</span>" : "") + "</button>";
    var callTab = '<button class="tab' + (ui.view === "call" ? " on" : "") + '" data-act="view" data-v="call">' + I.users + "<span>Call" + (n ? " (" + n + ")" : "") + "</span></button>";
    var h = '<button class="tab' + (ui.view === "side" ? " on" : "") + '" data-act="view" data-v="side">' + I.list + "<span>Kanäle</span></button>" +
      (settings.mainPanel === "Call" ? callTab + chatTab : chatTab + callTab);
    setHtml(t, h);
  }

  // ------------------------------------------------------------------ Popover
  function closePop() { $("pop").hidden = true; var s = $("popShade"); if (s) s.remove(); }
  function openPop(anchor, html, bind) {
    closePop();
    var shade = document.createElement("div"); shade.id = "popShade"; shade.addEventListener("click", closePop); document.body.appendChild(shade);
    var p = $("pop"); p.innerHTML = html; p.hidden = false;
    var r = anchor.getBoundingClientRect(), W = window.innerWidth, H = window.innerHeight, pw = p.offsetWidth, ph = p.offsetHeight;
    var x = Math.min(Math.max(8, r.left + r.width / 2 - pw / 2), W - pw - 8);
    var y = r.bottom + 6; if (y + ph > H - 8) y = Math.max(8, r.top - ph - 6);
    p.style.left = x + "px"; p.style.top = y + "px";
    if (bind) bind(p);
  }
  function slider(p, id, cb) {
    var el = p.querySelector("#" + id), out = p.querySelector("#" + id + "V"), t = null;
    el.addEventListener("input", function () { out.textContent = el.value + " %"; clearTimeout(t); t = setTimeout(function () { cb(+el.value); }, 120); });
  }
  function memberPop(btn, m) {
    if (m.me) return selfPop(btn);
    openPop(btn, "<h4>" + av(m.avatar) + esc(m.name) + "</h4><label>Lautstärke für dich</label>" +
      '<div class="row"><input id="uv" type="range" min="0" max="200" step="5" value="' + m.volume + '" /><b id="uvV">' + m.volume + " %</b></div>" +
      '<div class="acts"><button class="btn" id="uvReset">100 %</button><button class="btn' + (m.localMute ? " stop" : "") + '" id="uvMute">' + (m.localMute ? "Stumm aufheben" : "Für mich stumm") + "</button></div>",
      function (p) {
        slider(p, "uv", function (v) { act({ do: "userVolume", id: m.id, value: v }); });
        p.querySelector("#uvReset").addEventListener("click", function () { p.querySelector("#uv").value = 100; p.querySelector("#uvV").textContent = "100 %"; act({ do: "userVolume", id: m.id, value: 100 }); });
        p.querySelector("#uvMute").addEventListener("click", function () { act({ do: "userMute", id: m.id, value: !m.localMute }); closePop(); });
      });
  }
  function selfPop(btn) {
    var v = S.voice;
    openPop(btn, "<h4>Deine Lautstärken</h4><label>Mikrofon (Eingang)</label>" +
      '<div class="row"><input id="iv" type="range" min="0" max="100" step="1" value="' + v.input + '" /><b id="ivV">' + v.input + " %</b></div>" +
      "<label>Ausgabe</label>" +
      '<div class="row"><input id="ov" type="range" min="0" max="200" step="5" value="' + v.output + '" /><b id="ovV">' + v.output + " %</b></div>",
      function (p) {
        slider(p, "iv", function (x) { act({ do: "inputVolume", value: x }); });
        slider(p, "ov", function (x) { act({ do: "outputVolume", value: x }); });
      });
  }

  // ------------------------------------------------------------------ Einblendungen
  function toast(n) {
    var box = $("toasts"), el = document.createElement("button");
    el.className = "toast";
    if (n.error) el.style.borderLeftColor = "var(--red)";
    var body = settings.streamerMode && !n.error ? "Neue Nachricht" : n.body;
    el.innerHTML = (n.icon ? av(n.icon) : "") + '<span class="tb"><span class="tt">' + esc(n.title) + '</span><span class="tx">' + esc(body) + "</span></span>";
    el.addEventListener("click", function () { if (n.channelId) openChat(n.channelId); el.remove(); });
    box.appendChild(el);
    while (box.children.length > 3) box.removeChild(box.firstChild);
    setTimeout(function () { el.classList.add("out"); setTimeout(function () { el.remove(); }, 260); }, n.error ? 4000 : 7000);
  }

  // ------------------------------------------------------------------ Bedienung
  function openChat(id) {
    if (ui.chat !== id) { ui.chat = id; chat = null; }
    saveUi();
    if (layout() !== "l") setView("chat");
    renderChat(); renderSide();
    if (id === MENTIONS && S && S.unread) act({ do: "notesRead" });
  }
  function findMember(id) { return S && S.call ? S.call.members.filter(function (m) { return m.id === id; })[0] : null; }

  document.addEventListener("click", function (e) {
    var el = e.target.closest("[data-act]"); if (!el) return;
    var a = el.getAttribute("data-act"), id = el.getAttribute("data-id");
    e.stopPropagation();
    switch (a) {
      case "guild":
        ui.guild = id; expanded = null; saveUi();
        renderServers(); renderSide();
        if (layout() === "s") setView("side"); else pollGuild();
        break;
      case "cat": ui.closed[id] = !ui.closed[id]; if (!ui.closed[id]) delete ui.closed[id]; saveUi(); renderSide(); break;
      case "chat": case "note": openChat(id); break;
      case "voice": expanded = expanded === id ? null : id; renderSide(); break;
      case "join":
        if (busy.join) return; busy.join = true;
        act({ do: "join", id: id }).then(function () { busy.join = false; expanded = null; renderSide(); if (layout() !== "l") setView("call"); });
        break;
      case "leave": act({ do: "leave" }); expanded = null; break;
      case "deaf": act({ do: "deaf" }); break;
      case "open": act({ do: "open", id: id }); break;
      case "fav": act({ do: "fav", id: id, name: el.getAttribute("data-name"), guildId: el.getAttribute("data-guild"), type: +(el.getAttribute("data-type") || 0) }); break;
      case "notesClear": act({ do: "notesClear" }); break;
      case "member": { var m = findMember(id); if (m) memberPop(el, m); break; }
      case "self": selfPop(el); break;
      case "view": setView(el.getAttribute("data-v")); break;
      case "spoiler": el.classList.toggle("show"); break;
      case "reveal": revealed[id] = true; el.classList.remove("hidden"); el.removeAttribute("data-act"); break;
    }
  });

  // Mikro: Tippen = stumm an/aus, Halten (wenn stumm) = sprechen solange gedrückt. Auflegen: gedrückt halten.
  var press = null;
  document.addEventListener("pointerdown", function (e) {
    var el = e.target.closest("[data-ptt],[data-hold]"); if (!el || el.disabled) return;
    e.preventDefault();
    press = { el: el, ptt: false, done: false };
    if (el.hasAttribute("data-hold")) {
      el.classList.add("holding");
      press.timer = setTimeout(function () { press.done = true; el.classList.remove("holding"); act({ do: "leave" }); }, 600);
    } else {
      press.timer = setTimeout(function () {
        if (S && S.voice.mute) { press.ptt = true; el.classList.add("ptt"); act({ do: "mute" }); }
      }, 350);
    }
  });
  function endPress() {
    if (!press) return;
    var p = press; press = null;
    clearTimeout(p.timer);
    p.el.classList.remove("holding", "ptt");
    if (p.el.hasAttribute("data-hold")) { if (!p.done) toast({ title: "Auflegen", body: "Zum Auflegen kurz gedrückt halten.", error: true }); return; }
    act({ do: "mute" });   // kurzer Tipp: umschalten · nach Halten: wieder stumm
  }
  document.addEventListener("pointerup", endPress);
  document.addEventListener("pointercancel", function () { if (press) { clearTimeout(press.timer); press.el.classList.remove("holding"); if (press.ptt) act({ do: "mute" }); press = null; } });

  window.addEventListener("resize", function () { applyLayout(); renderTabs(); });

  // ------------------------------------------------------------------ Einstellungen aus iCUE
  function readSetting(name, payload) {
    if (payload && payload[name] !== undefined) return payload[name];
    try { if (typeof window[name] !== "undefined") return window[name]; } catch (e) { }
    return settings[name];
  }
  function bool(v) { return v === true || v === "true" || v === 1 || v === "1"; }
  function rgba(hex, a) { var m = /^#?([0-9a-f]{6})$/i.exec(hex || ""); if (!m) return "rgba(35,165,90," + a + ")"; var n = parseInt(m[1], 16); return "rgba(" + (n >> 16) + "," + ((n >> 8) & 255) + "," + (n & 255) + "," + a + ")"; }
  var started = false;
  function applySettings(payload) {
    settings.layoutMode = String(readSetting("layoutMode", payload) || "Automatisch");
    settings.mainPanel = String(readSetting("mainPanel", payload) || "Chat");
    settings.showToasts = bool(readSetting("showToasts", payload));
    settings.streamerMode = bool(readSetting("streamerMode", payload));
    settings.accentColor = String(readSetting("accentColor", payload) || "#5865f2");
    settings.ringColor = String(readSetting("ringColor", payload) || "#23a55a");
    var op = Number(readSetting("bgOpacity", payload)); settings.bgOpacity = isNaN(op) ? 94 : op;
    settings.uiScale = Number(readSetting("uiScale", payload)) || 100;
    var r = document.documentElement.style;
    r.setProperty("--accent", settings.accentColor);
    r.setProperty("--ring", settings.ringColor);
    r.setProperty("--ring-glow", rgba(settings.ringColor, 0.45));
    r.setProperty("--bg-alpha", (settings.bgOpacity / 100).toFixed(2));
    r.fontSize = (16 * settings.uiScale / 100).toFixed(2) + "px";
    renderAll();
    if (!started) { started = true; pollState(); pollGuild(); pollChat(); }
  }

  window.Sidekick = { applySettings: applySettings };

  // ------------------------------------------------------------------ Vorschau ohne Discord (?demo)
  var Demo = (function () {
    var cdn = "https://cdn.discordapp.com/embed/avatars/";
    var people = [["1", "Splitterniko | Nik", 0, "#c9a227"], ["2", "DEADWULFF / Tim", 1, "#e8d9a8"], ["3", "DerAlexum/Alex", 2, "#79c0ff"], ["4", "NexInfinite", 3, "#b48ef7"], ["5", "Tim", 4, ""], ["6", "Not5oLethal", 5, "#7fd1b9"], ["7", "Crazylvanow | Ivan", 1, ""], ["8", "Knecht", 2, ""]];
    function P(i, extra) { var p = people[i]; var o = { id: p[0], name: p[1], avatar: cdn + p[2] + ".png", mute: false, deaf: false, selfMute: false, selfDeaf: false, stream: false, video: false, bot: false }; for (var k in extra) o[k] = extra[k]; return o; }
    var st = {
      v: 1, status: { code: "Online", text: "Verbunden als Tim" }, me: { id: "5", name: "Tim", avatar: cdn + "4.png" },
      voice: { mute: false, deaf: false, input: 100, output: 100 },
      call: { id: "v4", name: "Open Comlink #004", guildId: "g2", guildName: "Kerberos", members: [] },
      guilds: [{ id: "g1", name: "Ascandir D&D", icon: "" }, { id: "g2", name: "Kerberos", icon: "" }, { id: "g3", name: "WoW Forever", icon: "" }, { id: "g4", name: "Delta", icon: "" }, { id: "g5", name: "ISFA", icon: "" }],
      notes: [], unread: 0,
      favorites: [{ id: "t1", name: "🔎 | spieler-suche", guildId: "g2", guildName: "Kerberos", icon: "", type: 0 }, { id: "v1", name: "🍺 | Bar Citizen", guildId: "g2", guildName: "Kerberos", icon: "", type: 2 }],
      recent: [{ id: "dm1", name: "Joscha", icon: cdn + "1.png", type: 1 }]
    };
    function members() { return [P(0, { volume: 100 }), P(1, { selfMute: true, volume: 130 }), P(2, { volume: 100 }), P(3, { stream: true, volume: 100 }), P(4, { me: true, volume: 100 }), P(5, { volume: 60 })]; }
    st.call.members = members();
    var t = 0;
    setInterval(function () {
      t++; st.call && st.call.members.forEach(function (m, i) { m.speaking = !m.me && ((t + i * 3) % 7 < 2); });
      if (t === 6) { st.notes.unshift({ id: 1, time: Date.now(), title: "NexInfinite (#spieler-suche)", body: "@Tim Jemand Zeit und Lust heute Abend eine Harthor-Höhle leer zu minen?", channelId: "t1", icon: cdn + "3.png" }); st.unread++; }
      st.v++;
    }, 900);
    var now = Date.now();
    function msg(id, who, min, text, extra) { var p = people[who]; var m = { id: id, author: p[1], authorId: p[0], avatar: cdn + p[2] + ".png", color: p[3], time: new Date(now - min * 60000).toISOString(), content: text, attachments: [], embeds: [], stickers: [], mentions: [{ id: "5", name: "Tim" }], bot: false }; for (var k in extra) m[k] = extra[k]; return m; }
    var msgs = [
      msg("1001", 0, 33000, "hat was mit zuverlässigkeit zu tun"),
      msg("1002", 1, 32990, "Jo Chill 😅\nHab doch gesagt, dass ich erst ab 23 Uhr oder so kann.", { reply: { author: "Splitterniko | Nik", avatar: cdn + "0.png", content: "ja dann komm halt nicht. ich suche leute die helfen …" } }),
      msg("1003", 0, 32985, "die anfrage steht seit nem monat. eine einfache frage ob wer mit mag. ist ja nun nichts dramatisches 😉"),
      msg("1004", 2, 27000, "at jm einen großen frachter und lust mit mir Elespo von Chawla's Beach nach Ashland zu fliegen?"),
      msg("1005", 0, 26998, "ich kann dir ne Ironclad ausparken und geben wenn du willst."),
      msg("1006", 2, 26996, "gerne\ndas wäre echt nett"),
      msg("1007", 2, 18000, "jm lust mit mir Elespo von Chawla's Beach nach Ashland zu fliegen? müsste 138 scu sicher transportieren"),
      msg("1008", 3, 300, "Jemand Zeit und lust heute abend ab ca 18 uhr eine Harthor höhle leer zu minen?"),
      msg("1009", 5, 180, "Ja", { reply: { author: "NexInfinite", avatar: cdn + "3.png", content: "Jemand Zeit und lust heute abend ab ca 18 uhr eine Harthor höhle leer zu minen?" } })
    ];
    var g2 = [
      { id: "v1", name: "🍺 | Bar Citizen", kind: "voice", members: [] },
      { id: "c1", name: "—— | Stream | ——", kind: "cat" },
      { id: "v2", name: "⏳ | Wartebereich", kind: "voice", members: [] },
      { id: "c2", name: "—— | Events | ——", kind: "cat" },
      { id: "v3", name: "🚀 | Comlink Event", kind: "voice", members: [] },
      { id: "c3", name: "—— | Open Voice | ——", kind: "cat" },
      { id: "v5", name: "🍻 | Open4All Bar", kind: "voice", members: [] },
      { id: "v6", name: "➕ | Create Open Voice", kind: "voice", members: [] },
      { id: "v4", name: "Open Comlink #004", kind: "voice", members: [] },
      { id: "v7", name: "Open Comlink #003", kind: "voice", limit: 10, members: [P(6, {}), P(7, { selfDeaf: true }), P(3, { stream: true })] },
      { id: "c4", name: "—— | Text | ——", kind: "cat" },
      { id: "t1", name: "🔎 | spieler-suche", kind: "text" },
      { id: "t2", name: "📢 | ankündigungen", kind: "text" },
      { id: "c5", name: "—— | Intern Voice | ——", kind: "cat" },
      { id: "v8", name: "🔒 | Besprechung", kind: "voice", members: [] }
    ];
    var guilds = { g1: [{ id: "c9", name: "TEXTKANÄLE", kind: "cat" }, { id: "t9", name: "allgemein", kind: "text" }, { id: "c8", name: "SPRACHKANÄLE", kind: "cat" }, { id: "v9", name: "Taverne", kind: "voice", members: [] }], g2: g2 };
    function ok(x) { return new Promise(function (r) { setTimeout(function () { r(x); }, 30); }); }
    return {
      get: function (path) {
        var q = function (k) { var m = path.match(new RegExp("[?&]" + k + "=([^&]*)")); return m ? decodeURIComponent(m[1]) : null; };
        if (path.indexOf("/state") === 0) return ok(q("v") == st.v ? { same: true } : JSON.parse(JSON.stringify(st)));
        if (path.indexOf("/guild") === 0) return ok({ id: q("id"), v: 1, channels: guilds[q("id")] || [], loading: false });
        if (path.indexOf("/chat") === 0) {
          var id = q("id");
          if (id === "dm1") return ok({ id: id, v: 1, name: "Joscha", type: 1, messages: [msg("2001", 1, 3, "Bist du heute Abend dabei?")] });
          return ok({ id: id, v: 1, name: "🔎 | spieler-suche", guildId: "g2", type: 0, messages: msgs });
        }
      },
      act: function (a) {
        if (a.do === "mute") st.voice.mute = !st.voice.mute;
        if (a.do === "deaf") st.voice.deaf = !st.voice.deaf;
        if (a.do === "leave") st.call = null;
        if (a.do === "notesRead") st.unread = 0;
        if (a.do === "notesClear") st.notes = [];
        if (a.do === "join") st.call = { id: a.id, name: "Open Comlink #004", guildId: "g2", guildName: "Kerberos", members: members() };
        if (a.do === "fav") { var i = st.favorites.findIndex(function (f) { return f.id === a.id; }); if (i >= 0) st.favorites.splice(i, 1); else st.favorites.push({ id: a.id, name: a.name, guildId: a.guildId, type: a.type }); }
        if (a.do === "userVolume" && st.call) st.call.members.forEach(function (m) { if (m.id === a.id) m.volume = a.value; });
        st.v++;
        return ok({ ok: true });
      }
    };
  })();
})();
