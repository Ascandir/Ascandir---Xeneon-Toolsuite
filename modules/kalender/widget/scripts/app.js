/* Ascandir Kalender: Abruf, Einstellungen und Anzeige */
(function () {
  "use strict";

  var MIN = 60000, HOUR = 60 * MIN, DAY = 24 * HOUR;
  var PALETTE = ["#7c9cff", "#2dd4bf", "#f59e0b", "#f472b6", "#a78bfa", "#34d399", "#fb7185", "#38bdf8"];
  var PROXIES = [
    { name: "codetabs", url: function (u) { return "https://api.codetabs.com/v1/proxy/?quest=" + encodeURIComponent(u); } },
    { name: "allorigins", url: function (u) { return "https://api.allorigins.win/raw?url=" + encodeURIComponent(u); } },
    { name: "corsproxy", url: function (u) { return "https://corsproxy.io/?url=" + encodeURIComponent(u); } }
  ];
  var GAPI = "https://www.googleapis.com/calendar/v3/calendars/";

  var settings = {
    calendarUrl: "",
    apiKey: "",
    daysAhead: 14,
    refreshMinutes: 1,
    warnMinutes: 15,
    accentColor: "#7c9cff",
    bgOpacity: 88,
    showLocation: true,
    useProxy: true,
    uiScale: 100
  };

  // Standardwerte aus den iCUE-Meta-Tags übernehmen (wichtig für die Browser-Vorschau)
  try {
    Array.prototype.forEach.call(document.querySelectorAll('meta[name="x-icue-property"]'), function (m) {
      var key = m.getAttribute("content"), def = m.getAttribute("data-default");
      if (!(key in settings) || def === null) return;
      var v = def.trim();
      if (/^'.*'$/.test(v)) v = v.slice(1, -1);
      else if (v === "true" || v === "false") v = v === "true";
      else if (!isNaN(Number(v))) v = Number(v);
      settings[key] = v;
    });
  } catch (e) { }

  var state = {
    sources: [],      // [{url, color}]
    events: [],       // alle Termine aller Kalender
    names: [],
    lastOk: 0,
    error: "",
    loading: false,
    usedProxy: false,
    lastUrlKey: ""
  };

  var $ = function (id) { return document.getElementById(id); };
  var refreshTimer = null;

  // ---------- Einstellungen ----------
  function readSetting(name, payload) {
    if (payload && payload[name] !== undefined) return payload[name];
    try { if (typeof window[name] !== "undefined") return window[name]; } catch (e) { }
    return settings[name];
  }
  function bool(v) { return v === true || v === "true" || v === 1 || v === "1"; }

  function applySettings(payload) {
    settings.calendarUrl = String(readSetting("calendarUrl", payload) || "").trim();
    settings.apiKey = String(readSetting("apiKey", payload) || "").trim();
    settings.daysAhead = Number(readSetting("daysAhead", payload)) || 14;
    settings.refreshMinutes = Math.max(1, Number(readSetting("refreshMinutes", payload)) || 1);
    var wm = Number(readSetting("warnMinutes", payload));
    settings.warnMinutes = isNaN(wm) ? 15 : Math.max(0, wm);
    settings.accentColor = String(readSetting("accentColor", payload) || "#7c9cff");
    var op = Number(readSetting("bgOpacity", payload));
    settings.bgOpacity = isNaN(op) ? 88 : op;
    settings.showLocation = bool(readSetting("showLocation", payload));
    settings.useProxy = bool(readSetting("useProxy", payload));
    settings.uiScale = Number(readSetting("uiScale", payload)) || 100;

    var rootStyle = document.documentElement.style;
    rootStyle.setProperty("--accent", settings.accentColor);
    rootStyle.setProperty("--bg-alpha", (settings.bgOpacity / 100).toFixed(2));
    document.body.classList.toggle("no-location", !settings.showLocation);

    state.sources = parseSources(settings.calendarUrl);
    var key = state.sources.map(function (s) { return s.url; }).join("|") + (settings.apiKey ? "#k" : "");
    layout();
    if (key !== state.lastUrlKey) {
      state.lastUrlKey = key;
      state.events = [];
      state.error = "";
      loadCache(key);
      refresh();
    } else {
      render();
    }
    scheduleRefresh();
  }

  // ---------- URL -> iCal-Adressen ----------
  function icalFor(id) {
    return "https://calendar.google.com/calendar/ical/" + encodeURIComponent(id) + "/public/basic.ics";
  }
  function gsrc(id, color) { return { url: icalFor(id), gid: id, color: color }; }
  function parseSources(input) {
    var out = [];
    if (!input) return out;
    input.split(/[\s,;]+/).forEach(function (part) {
      if (!part) return;
      part = part.replace(/^webcal:\/\//i, "https://");
      var url = null;
      try { url = new URL(part); } catch (e) { }
      if (!url) {
        if (part.indexOf("@") > 0) out.push(gsrc(decodeURIComponent(part), null));
        return;
      }
      if (/^script\.google(usercontent)?\.com$/i.test(url.hostname)) { out.push({ url: url.href, script: true, color: null }); return; }
      if (/calendar\.google\.com$/i.test(url.hostname)) {
        var im = /\/calendar\/ical\/([^/]+)\//.exec(url.pathname);
        if (im) { var g = gsrc(decodeURIComponent(im[1]), null); g.url = url.href; if (!/\/public\//.test(url.pathname)) g.gid = null; out.push(g); return; }
        var srcs = url.searchParams.getAll("src");
        var colors = url.searchParams.getAll("color");
        srcs.forEach(function (s, i) { out.push(gsrc(s, colors[i] || null)); });
        var cid = url.searchParams.get("cid");
        if (cid) {
          var id = cid;
          if (cid.indexOf("@") < 0) { try { id = atob(cid.replace(/-/g, "+").replace(/_/g, "/")); } catch (e) { } }
          out.push(gsrc(id, null));
        }
        return;
      }
      out.push({ url: url.href, color: null }); // andere öffentliche .ics-Adresse
    });
    return out;
  }

  // ---------- Abruf ----------
  function fetchText(url) {
    return fetch(url, { cache: "no-store" }).then(function (r) {
      if (!r.ok) throw new Error("HTTP " + r.status);
      return r.text();
    }).then(function (t) {
      if (t.indexOf("BEGIN:VCALENDAR") < 0) throw new Error("keine Kalenderdaten");
      return t;
    });
  }
  function errText(e) {
    var m = String((e && e.message) || e || "");
    if (/failed to fetch|networkerror|load failed/i.test(m)) return "blockiert";
    return m || "Fehler";
  }

  // Google-Kalender-API (erlaubt Widgets den Zugriff) -> als .ics-Text weiterreichen
  function icsDate(o) {
    if (o.date) return ";VALUE=DATE:" + o.date.replace(/-/g, "");
    return ":" + new Date(o.dateTime).toISOString().replace(/[-:]/g, "").replace(/\.\d+/, "");
  }
  function icsText(s) { return String(s || "").replace(/\\/g, "\\\\").replace(/;/g, "\\;").replace(/,/g, "\\,").replace(/\r?\n/g, "\\n"); }
  function itemsToIcs(name, items) {
    var out = ["BEGIN:VCALENDAR", "VERSION:2.0", "X-WR-CALNAME:" + icsText(name)];
    (items || []).forEach(function (it, n) {
      if (it.status === "cancelled" || !it.start) return;
      out.push("BEGIN:VEVENT", "UID:" + (it.id || "e") + "-" + n, "DTSTART" + icsDate(it.start), "DTEND" + icsDate(it.end || it.start),
        "SUMMARY:" + icsText(it.summary || "(ohne Titel)"));
      if (it.location) out.push("LOCATION:" + icsText(it.location));
      out.push("END:VEVENT");
    });
    out.push("END:VCALENDAR");
    return out.join("\r\n");
  }

  // eigenes Google-Apps-Script (läuft mit dem Google-Konto, kein Cloud-Projekt nötig)
  function fetchScript(src) {
    var u = src.url + (src.url.indexOf("?") < 0 ? "?" : "&") + "days=" + (settings.daysAhead + 1) + "&_=" + Date.now();
    return fetch(u, { cache: "no-store", redirect: "follow" }).then(function (r) {
      if (!r.ok) throw new Error("HTTP " + r.status);
      return r.text();
    }).then(function (t) {
      var j;
      try { j = JSON.parse(t); } catch (e) { throw new Error(/<html/i.test(t) ? "Script nicht für \u201eJeder\u201c freigegeben" : "keine Kalenderdaten"); }
      if (j.error) throw new Error(j.error);
      return itemsToIcs(j.name, (j.events || []).map(function (e) {
        return {
          id: e.id, summary: e.title, location: e.location,
          start: e.allDay ? { date: e.start } : { dateTime: e.start },
          end: e.allDay ? { date: e.end } : { dateTime: e.end }
        };
      }));
    });
  }

  function fetchApi(src) {
    var now = Date.now();
    var q = "?key=" + encodeURIComponent(settings.apiKey) + "&singleEvents=true&orderBy=startTime&maxResults=250" +
      "&timeMin=" + encodeURIComponent(new Date(startOfDay(now) - DAY).toISOString()) +
      "&timeMax=" + encodeURIComponent(new Date(now + (settings.daysAhead + 1) * DAY).toISOString());
    return fetch(GAPI + encodeURIComponent(src.gid) + "/events" + q, { cache: "no-store" }).then(function (r) {
      return r.json().catch(function () { return {}; }).then(function (j) {
        if (!r.ok) {
          var msg = (j.error && j.error.message) || ("HTTP " + r.status);
          if (r.status === 400 && /key/i.test(msg)) msg = "API-Schlüssel ungültig";
          else if (r.status === 403) msg = "API-Schlüssel ohne Kalender-Freigabe";
          else if (r.status === 404) msg = "Kalender nicht gefunden oder nicht öffentlich";
          throw new Error(msg);
        }
        return itemsToIcs(j.summary, j.items);
      });
    });
  }

  function fetchIcs(src) {
    var url = src.url, attempts = [], tried = [];
    if (src.script) {
      return fetchScript(src).then(function (t) { return { text: t, proxy: false, via: "Apps Script" }; }, function (err) {
        var e = new Error("nicht erreichbar"); e.tried = ["Apps Script: " + errText(err)]; throw e;
      });
    }
    if (settings.apiKey && src.gid) attempts.push({ name: "Google-API", run: function () { return fetchApi(src); } });
    attempts.push({ name: "direkt", run: function () { return fetchText(url); } });
    if (settings.useProxy) PROXIES.forEach(function (p) {
      attempts.push({ name: p.name, proxy: true, run: function () { return fetchText(p.url(url) + "&_=" + Date.now()); } });
    });
    var i = 0;
    function next() {
      if (i >= attempts.length) {
        var e = new Error("nicht erreichbar");
        e.tried = tried;
        return Promise.reject(e);
      }
      var a = attempts[i++];
      return a.run().then(function (t) { return { text: t, proxy: !!a.proxy, via: a.name }; }, function (err) {
        tried.push(a.name + ": " + errText(err));
        return next();
      });
    }
    return next();
  }

  function refresh() {
    if (!state.sources.length) { render(); return; }
    state.loading = true;
    renderStatus();
    var key = state.lastUrlKey;
    Promise.all(state.sources.map(function (src, idx) {
      return fetchIcs(src).then(function (res) {
        return { ok: true, text: res.text, proxy: res.proxy, via: res.via, idx: idx };
      }, function (err) { return { ok: false, err: err, idx: idx }; });
    })).then(function (results) {
      if (key !== state.lastUrlKey) return;
      state.loading = false;
      var good = results.filter(function (r) { return r.ok; });
      state.diag = results.filter(function (r) { return !r.ok; }).map(function (r) {
        return (r.err && r.err.tried || []).join(" · ");
      }).join(" | ");
      state.via = good.map(function (r) { return r.via; }).filter(function (v, i, a) { return a.indexOf(v) === i; }).join(", ");
      if (!good.length) {
        state.error = state.events.length
          ? "Offline – zeige letzten Stand"
          : "Kalender nicht erreichbar";
        render();
        return;
      }
      var texts = [];
      results.forEach(function (r) { texts[r.idx] = r.ok ? r.text : null; });
      buildEvents(texts);
      state.usedProxy = good.some(function (r) { return r.proxy; });
      state.error = good.length < results.length ? "Ein Kalender ist gerade nicht erreichbar" : "";
      state.lastOk = Date.now();
      saveCache(key, texts);
      render();
    });
  }

  function buildEvents(texts) {
    var now = Date.now();
    var from = startOfDay(now) - DAY;
    var to = now + settings.daysAhead * DAY;
    var all = [], names = [];
    texts.forEach(function (t, idx) {
      if (!t) return;
      var cal = XICS.parse(t);
      var src = state.sources[idx] || {};
      var color = src.color || (idx === 0 ? null : PALETTE[idx % PALETTE.length]);
      names.push(cal.name || "Kalender");
      XICS.occurrences(cal, from, to).forEach(function (o) {
        o.color = color;
        o.calendar = cal.name;
        all.push(o);
      });
    });
    all.sort(function (a, b) { return a.start - b.start || (b.allDay - a.allDay); });
    state.events = all;
    state.names = names;
    state.rawTexts = texts;
  }

  // Rohdaten zwischenspeichern, damit nach Neustart sofort etwas da ist
  function saveCache(key, texts) {
    try { localStorage.setItem("ascCal", JSON.stringify({ key: key, texts: texts, t: Date.now() })); } catch (e) { }
  }
  function loadCache(key) {
    try {
      var c = JSON.parse(localStorage.getItem("ascCal") || "null");
      if (c && c.key === key && c.texts) { buildEvents(c.texts); state.lastOk = c.t; }
    } catch (e) { }
  }

  function scheduleRefresh() {
    if (refreshTimer) clearInterval(refreshTimer);
    refreshTimer = setInterval(refresh, settings.refreshMinutes * MIN);
  }

  // ---------- Formatierung ----------
  var fTime = new Intl.DateTimeFormat("de-DE", { hour: "2-digit", minute: "2-digit" });
  var fDayLong = new Intl.DateTimeFormat("de-DE", { weekday: "long", day: "numeric", month: "long" });
  var fDayShort = new Intl.DateTimeFormat("de-DE", { weekday: "short", day: "numeric", month: "short" });
  var fWeekday = new Intl.DateTimeFormat("de-DE", { weekday: "short" });
  var fClockDate = new Intl.DateTimeFormat("de-DE", { weekday: "long", day: "numeric", month: "long" });

  function startOfDay(t) { var d = new Date(t); d.setHours(0, 0, 0, 0); return d.getTime(); }
  function dayDiff(t, now) { return Math.round((startOfDay(t) - startOfDay(now)) / DAY); }
  function time(t) { return fTime.format(new Date(t)); }
  function cleanDay(s) { return s.replace(/\.(?=,)/, "").replace(/\s+/g, " "); }

  function dayLabel(t, now, long) {
    var d = dayDiff(t, now);
    if (d === 0) return "Heute";
    if (d === 1) return "Morgen";
    if (d === 2 && long) return "Übermorgen";
    return cleanDay((long ? fDayLong : fDayShort).format(new Date(t)));
  }

  function duration(ms) {
    var m = Math.max(1, Math.round(ms / MIN));
    if (m < 60) return m + " Min";
    var h = Math.floor(m / 60), r = m % 60;
    if (h < 24) return h + " Std" + (r ? " " + r + " Min" : "");
    var d = Math.floor(h / 24), rh = h % 24;
    return d + (d === 1 ? " Tag" : " Tage") + (rh && d < 3 ? " " + rh + " Std" : "");
  }

  function lastAllDayEnd(ev) { return ev.end - 1; }

  function timeRange(ev, now) {
    if (ev.allDay) {
      var days = Math.round((ev.end - ev.start) / DAY);
      if (days > 1) return "bis " + cleanDay(fWeekday.format(new Date(lastAllDayEnd(ev))));
      return "Ganztägig";
    }
    var sameDay = dayDiff(ev.start, ev.end - 1) === 0;
    return time(ev.start) + (ev.end > ev.start ? " – " + time(ev.end) + (sameDay ? "" : " (" + cleanDay(fWeekday.format(new Date(ev.end))) + ")") : "");
  }

  function esc(s) {
    return String(s).replace(/[&<>"']/g, function (c) {
      return { "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c];
    });
  }

  // ---------- Layout ----------
  function layout() {
    var w = innerWidth, h = innerHeight;
    var ratio = w / h;
    var mode = h < 230 ? "tiny" : (h < 470 && ratio >= 1.5) ? "compact" : ratio >= 2.6 ? "ultrawide" : ratio >= 1.45 ? "wide" : "tall";
    document.body.dataset.mode = mode;
    var base = Math.max(9, Math.min(h / 696 * 16, w / 600 * 16));
    if (mode === "tiny") base = Math.max(9, Math.min(h / 180 * 15, w / 520 * 15));
    if (mode === "compact") base = Math.max(9, Math.min(h / 344 * 13, w / 840 * 13));
    document.documentElement.style.fontSize = (base * settings.uiScale / 100).toFixed(2) + "px";
  }

  // ---------- Anzeige ----------
  function upcoming(now) {
    return state.events.filter(function (e) { return e.end > now; });
  }

  function nextEvent(list, now) {
    // laufender zeitgebundener Termin zuerst, sonst der nächste; ganztägige nur, wenn nichts anderes heute
    var timed = list.filter(function (e) { return !e.allDay; });
    var running = timed.filter(function (e) { return e.start <= now; });
    if (running.length) return running[0];
    if (timed.length && dayDiff(timed[0].start, now) <= 0) return timed[0];
    var allDayToday = list.filter(function (e) { return e.allDay && e.start <= now; });
    if (allDayToday.length && !timed.length) return allDayToday[0];
    return timed[0] || list[0] || null;
  }

  function renderHero(ev, now) {
    var hero = $("hero");
    hero.classList.remove("soon", "urgent");
    document.body.classList.remove("soon");
    if (!ev && state.error && !state.events.length && state.sources.length) {
      hero.innerHTML =
        '<div class="hero-empty">' +
        '<div class="hero-kicker">Verbindung</div>' +
        '<div class="hero-title">Kalender nicht erreichbar</div>' +
        '<div class="hero-sub">' + (settings.apiKey
          ? "Prüfe den Google-API-Schlüssel und ob der Kalender öffentlich ist."
          : state.sources.some(function (x) { return x.script; })
            ? "Prüfe, ob das Apps Script als Web-App für \u201eJeder\u201c bereitgestellt ist."
            : "Google lässt Widgets den Kalender nicht direkt lesen. Trag als Kalender-URL die Adresse deines Apps Scripts ein (siehe Anleitung) oder einen Google-API-Schlüssel.") +
        ' Neuer Versuch in ' + settings.refreshMinutes + ' Min.</div>' +
        (state.diag ? '<div class="hero-diag">' + esc(state.diag) + '</div>' : "") +
        '</div>';
      hero.style.removeProperty("--ev");
      return;
    }
    if (!ev) {
      hero.innerHTML =
        '<div class="hero-empty">' +
        '<div class="hero-kicker">Nächster Termin</div>' +
        '<div class="hero-title">' + (state.sources.length ? (state.loading && !state.lastOk ? "Lade Kalender …" : "Keine Termine") : "Kein Kalender eingetragen") + '</div>' +
        '<div class="hero-sub">' + (state.sources.length
          ? (state.loading && !state.lastOk ? "Einen Moment" : "in den nächsten " + settings.daysAhead + " Tagen")
          : "Trag die öffentliche Google-Kalender-URL in den Widget-Einstellungen in iCUE ein.") + '</div>' +
        '</div>';
      hero.style.removeProperty("--ev");
      return;
    }
    var running = !ev.allDay && ev.start <= now;
    var kicker, big, progress = 0;
    if (running) {
      kicker = '<span class="live-dot"></span>Läuft gerade';
      big = "noch " + duration(ev.end - now);
      progress = (now - ev.start) / Math.max(1, ev.end - ev.start);
    } else if (ev.allDay) {
      kicker = "Nächster Termin";
      big = ev.start <= now ? "Heute" : dayDiff(ev.start, now) === 1 ? "Morgen" : "in " + dayDiff(ev.start, now) + " Tagen";
    } else {
      kicker = "Nächster Termin";
      var diff = ev.start - now;
      if (diff < 36 * HOUR) big = "in " + (diff < DAY ? duration(diff) : Math.round(diff / HOUR) + " Std");
      else big = "in " + dayDiff(ev.start, now) + " Tagen";
      progress = diff < DAY ? Math.max(0, 1 - diff / DAY) : -1;
      var warn = settings.warnMinutes * MIN;
      if (warn > 0 && diff <= warn) {
        // Vorwarnung: Karte leuchtet ruhig, Balken läuft bis zum Start voll
        hero.classList.add("soon");
        document.body.classList.add("soon");
        if (diff <= MIN) { hero.classList.add("urgent"); big = "jetzt"; }
        kicker = bellIcon() + (diff <= MIN ? "Startet jetzt" : "Gleich geht\u2019s los");
        progress = Math.max(0, Math.min(1, 1 - diff / warn));
      }
    }
    var when = ev.allDay ? timeRange(ev, now) : dayLabel(ev.start, now, true) + " · " + timeRange(ev, now);
    hero.style.setProperty("--ev", ev.color || "var(--accent)");
    hero.innerHTML =
      '<div class="hero-kicker' + (running ? " live" : "") + (hero.classList.contains("soon") ? " soon" : "") + '">' + kicker + '</div>' +
      '<div class="hero-title">' + esc(ev.title) + '</div>' +
      '<div class="hero-when">' + esc(when) + '</div>' +
      (ev.location ? '<div class="hero-loc">' + pinIcon() + '<span>' + esc(ev.location) + '</span></div>' : "") +
      '<div class="hero-count">' +
      '<div class="hero-big">' + esc(big) + '</div>' +
      (ev.allDay || progress < 0 ? "" : '<div class="bar"><i style="width:' + (progress * 100).toFixed(1) + '%"></i></div>') +
      '</div>';
  }

  function bellIcon() {
    return '<svg class="bell" viewBox="0 0 24 24" aria-hidden="true"><path d="M6 16V11a6 6 0 0 1 12 0v5l1.5 2h-15z"/><path d="M10 20a2 2 0 0 0 4 0"/></svg>';
  }

  function pinIcon() {
    return '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M12 22s7-6.2 7-12a7 7 0 1 0-14 0c0 5.8 7 12 7 12z"/><circle cx="12" cy="10" r="2.6"/></svg>';
  }

  function renderAgendaCompact(list, hero, now) {
    var items = list.filter(function (ev) { return ev !== hero; });
    var el = $("agenda");
    if (!items.length) {
      el.innerHTML = state.sources.length && state.lastOk ? '<div class="agenda-empty">Danach ist erstmal frei. ✦</div>' : "";
      return;
    }
    el.innerHTML = items.map(function (ev) {
      var running = !ev.allDay && ev.start <= now;
      var d = dayDiff(Math.max(ev.start, startOfDay(now)), now);
      var day = d === 0 ? "Heute" : d === 1 ? "Morgen" : cleanDay(fDayShort.format(new Date(ev.start))).replace(/\s\S+$/, "").replace(",", "");
      var t = ev.allDay ? (Math.round((ev.end - ev.start) / DAY) > 1 ? timeRange(ev, now) : "Ganztags") : time(ev.start) + (ev.end > ev.start ? " – " + time(ev.end) : "");
      return '<div class="crow' + (running ? " running" : "") + (d === 0 ? " today" : "") + '" style="--ev:' + (ev.color || "var(--accent)") + '">' +
        '<div class="crow-when"><span class="crow-day">' + esc(day) + '</span><span class="crow-time">' + esc(t) + '</span></div>' +
        '<div class="crow-body"><div class="crow-title">' + (running ? '<span class="live-dot"></span>' : "") + esc(ev.title) + '</div>' +
        (ev.location ? '<div class="crow-loc">' + esc(ev.location) + '</div>' : "") + '</div></div>';
    }).join("");
  }

  function renderAgenda(list, hero, now) {
    var groups = [], map = {};
    list.forEach(function (ev) {
      if (ev === hero) return;
      var anchor = Math.max(ev.start, startOfDay(now));
      var k = startOfDay(anchor);
      if (!map[k]) { map[k] = { day: k, items: [] }; groups.push(map[k]); }
      map[k].items.push(ev);
    });
    groups.sort(function (a, b) { return a.day - b.day; });
    var el = $("agenda");
    if (!groups.length) {
      el.innerHTML = state.sources.length && state.lastOk
        ? '<div class="agenda-empty">Danach ist erstmal frei. ✦</div>' : "";
      return;
    }
    el.innerHTML = groups.map(function (g) {
      var d = dayDiff(g.day, now);
      var head = '<div class="day-head' + (d === 0 ? " today" : "") + '">' +
        '<span class="day-name">' + esc(dayLabel(g.day, now, false)) + '</span>' +
        (d <= 1 ? '<span class="day-date">' + esc(cleanDay(fDayShort.format(new Date(g.day)))) + '</span>' : "") +
        '</div>';
      var items = g.items.map(function (ev) {
        var running = !ev.allDay && ev.start <= now;
        return '<div class="ev' + (running ? " running" : "") + (ev.allDay ? " allday" : "") + '" style="--ev:' + (ev.color || "var(--accent)") + '">' +
          '<div class="ev-time">' + (ev.allDay ? esc(timeRange(ev, now)) : esc(time(ev.start)) + (ev.end > ev.start ? '<small>' + esc(time(ev.end)) + '</small>' : "")) + '</div>' +
          '<div class="ev-body">' +
          '<div class="ev-title">' + (running ? '<span class="live-dot"></span>' : "") + esc(ev.title) + '</div>' +
          (ev.location ? '<div class="ev-loc">' + esc(ev.location) + '</div>' : "") +
          '</div></div>';
      }).join("");
      return '<section class="day">' + head + '<div class="day-items">' + items + '</div></section>';
    }).join("");
  }

  function renderHeader(now) {
    $("clock").textContent = time(now);
    $("date").textContent = fClockDate.format(new Date(now));
    $("calName").textContent = state.names.length ? state.names.join(" · ") : "Kalender";
  }

  function renderStatus() {
    var s = $("status");
    var txt = "", cls = "";
    if (state.error) { txt = state.error; cls = "warn"; }
    else if (state.loading && !state.lastOk) { txt = "Lade …"; }
    else if (state.lastOk) { txt = "Stand " + time(state.lastOk) + (state.via ? " · " + state.via : ""); }
    s.textContent = txt;
    s.className = "status " + cls + (state.loading ? " loading" : "");
  }

  function render() {
    var now = Date.now();
    var list = upcoming(now);
    var hero = nextEvent(list, now);
    renderHeader(now);
    renderHero(hero, now);
    renderAgenda(list, hero, now);
    renderStatus();
  }

  // ---------- Start ----------
  window.addEventListener("resize", function () { layout(); render(); });
  // Antippen von Kopf- oder Fußzeile lädt sofort neu (Touchscreen der Edge)
  ["top", "status", "hero"].forEach(function (id) {
    var el = $(id);
    if (el) el.addEventListener("click", function () { if (!state.loading) refresh(); });
  });
  setInterval(render, 20000);
  // Mitternacht / langer Ruhezustand: Zeitraum neu berechnen
  var lastDay = startOfDay(Date.now());
  setInterval(function () {
    var d = startOfDay(Date.now());
    if (d !== lastDay) { lastDay = d; if (state.rawTexts) buildEvents(state.rawTexts); render(); }
  }, MIN);

  window.AscCal = { applySettings: applySettings, refresh: refresh, _parseSources: parseSources };
})();
