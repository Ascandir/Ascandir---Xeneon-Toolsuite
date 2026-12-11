/* FoundryVTT Companion (Ascandir) – iCUE-Widget für die Xeneon Edge.
 * Spricht mit dem Modul „FoundryVTT Companion“ der Ascandir Xeneon Toolsuite (localhost:47803).
 * Die Daten schickt das Foundry-Modul „Ascandir - FoundryVTT Companion“ aus dem Browser dorthin. */
(function () {
  "use strict";

  var PORT = 47803;
  var BASE = (location.protocol === "http:" && location.port === String(PORT)) ? location.origin : "http://localhost:" + PORT;

  // ------------------------------------------------------------ Symbole
  var I = {
    shield: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M12 2 4 5v6c0 5 3.4 9.4 8 11 4.6-1.6 8-6 8-11V5z"/></svg>',
    bolt: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M13 2 4 14h6l-1 8 9-12h-6z"/></svg>',
    run: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><circle cx="14" cy="4.5" r="2" fill="currentColor"/><path d="M7 21l3-5 3 2 1 4M10 16l1-6 4 3 3 1M11 10 7 11l-2 3"/></svg>',
    cap: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M12 3 1 9l11 6 9-4.9V17h2V9zM5 13.2V17c0 1.7 3.1 3 7 3s7-1.3 7-3v-3.8l-7 3.8z"/></svg>',
    eye: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3" fill="currentColor"/></svg>',
    hat: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M12 1 7 13h10zM3 15h18l-2 4H5z"/><circle cx="11" cy="8" r="1" fill="#000" opacity=".35"/></svg>',
    user: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="8" r="4"/><path d="M4 21a8 8 0 0 1 16 0"/></svg>',
    wand: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><path d="M4 20 15 9"/><path d="M15 3v3M18.5 4.5l-2 2M21 9h-3M18.5 13.5l-2-2M12 4.5l2 2" /></svg>',
    star: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="m12 2 3 6.5 7 .8-5.2 4.8 1.5 7L12 17.6 5.7 21l1.5-7L2 9.3l7-.8z"/></svg>',
    bag: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M9 2h6l-1.5 3h-3zM8 6h8c3 2.5 5 6 5 9.5C21 19.6 17.4 22 12 22s-9-2.4-9-6.5C3 12 5 8.5 8 6z"/></svg>',
    back: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round"><path d="M15 5l-7 7 7 7"/></svg>',
    close: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round"><path d="M6 6l12 12M18 6 6 18"/></svg>',
    book: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linejoin="round"><path d="M4 5a2 2 0 0 1 2-2h13v16H6a2 2 0 0 0-2 2z"/><path d="M4 19V5"/></svg>',
    bookOpen: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M2 4c3.5-1 7-.6 9.5 1.5V21C9 19 5.5 18.6 2 19.5zM22 4c-3.5-1-7-.6-9.5 1.5V21c2.5-2 6-2.4 9.5-1.5z"/></svg>',
    pin: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M15 2l7 7-3 1-4 4 .5 5-2.5 2.5-4-4L4 22l-1-1 4.5-5-4-4L6 9.5l5 .5 4-4z"/></svg>',
    sun: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><circle cx="12" cy="12" r="4" fill="currentColor"/><path d="M12 2v2M12 20v2M2 12h2M20 12h2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4"/></svg>',
    bed: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M2 6h2v7h7V8h8a3 3 0 0 1 3 3v8h-2v-3H4v3H2z"/><circle cx="7.5" cy="10" r="2"/></svg>',
    skull: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M12 2C6.5 2 3 5.6 3 10.5c0 2.6 1.2 4.6 3 5.8V20a1 1 0 0 0 1 1h2v-2h2v2h2v-2h2v2h2a1 1 0 0 0 1-1v-3.7c1.8-1.2 3-3.2 3-5.8C21 5.6 17.5 2 12 2zM8.5 14a2 2 0 1 1 0-4 2 2 0 0 1 0 4zm7 0a2 2 0 1 1 0-4 2 2 0 0 1 0 4z"/></svg>',
    hand: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M8 13V5a1.5 1.5 0 0 1 3 0v6M11 11V3.5a1.5 1.5 0 0 1 3 0V11M14 11V5a1.5 1.5 0 0 1 3 0v7M17 12V8.5a1.5 1.5 0 0 1 3 0V15a7 7 0 0 1-7 7h-1a7 7 0 0 1-5.4-2.6L3.3 16a1.6 1.6 0 0 1 2.4-2.1L8 16"/></svg>',
    swap: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M7 4 3 8l4 4M3 8h14M17 20l4-4-4-4M21 16H7"/></svg>',
    plug: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><path d="M9 3v5M15 3v5M6 8h12v3a6 6 0 0 1-12 0zM12 17v4"/></svg>',
    die: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"><path d="M12 2 21 7v10l-9 5-9-5V7z"/><path d="M12 2 7.5 11h9zM7.5 11 3 7M16.5 11 21 7M7.5 11 12 22M16.5 11 12 22"/></svg>'
  };

  var TABS = [
    { id: "overview", label: "Übersicht", icon: I.user },
    { id: "spells", label: "Zauber", icon: I.wand },
    { id: "features", label: "Merkmale", icon: I.star },
    { id: "inventory", label: "Inventar", icon: I.bag }
  ];

  var settings = { accentColor: "#f0c983", bgOpacity: 100, uiScale: 100 };
  var S = {
    st: null, rev: 0, foundry: false, online: false, everOnline: false, fails: 0,
    tab: store("tab") || "overview", scroll: {}, rollMode: "normal", preparedOnly: store("prepOnly") === "1",
    sel: null, detail: null, detailBusy: false, picker: false
  };
  var $ = function (id) { return document.getElementById(id); };
  var started = false;

  // ------------------------------------------------------------ Hilfen
  function esc(s) {
    return String(s == null ? "" : s).replace(/[&<>"']/g, function (c) { return { "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]; });
  }
  function store(k, v) { try { if (v === undefined) return localStorage.getItem("ascfc." + k); localStorage.setItem("ascfc." + k, v); } catch (e) { } return null; }
  function img(path) { return path ? BASE + "/img?p=" + encodeURIComponent(path) : ""; }
  function pic(path, name, cls) {
    var letter = esc(String(name || "?").trim().charAt(0).toUpperCase() || "?");
    return '<span class="pic ' + (cls || "") + '" data-letter="' + letter + '">' + (path ? '<img src="' + esc(img(path)) + '" alt="" loading="lazy">' : "") + "</span>";
  }
  function signed(n) { n = Number(n) || 0; return n >= 0 ? "+" + n : "−" + Math.abs(n); }
  function hexToRgb(h) {
    var m = /^#?([0-9a-f]{2})([0-9a-f]{2})([0-9a-f]{2})/i.exec(String(h || "").trim());
    return m ? [parseInt(m[1], 16), parseInt(m[2], 16), parseInt(m[3], 16)] : [240, 201, 131];
  }
  var toastTimer;
  function toast(msg) {
    var t = $("toast"); t.textContent = msg; t.classList.add("show");
    clearTimeout(toastTimer); toastTimer = setTimeout(function () { t.classList.remove("show"); }, 2400);
  }

  function api(path, body, timeout) {
    var ctrl = typeof AbortController !== "undefined" ? new AbortController() : null;
    var to = setTimeout(function () { if (ctrl) ctrl.abort(); }, timeout || 15000);
    var opt = body !== undefined ? { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) } : { cache: "no-store" };
    if (ctrl) opt.signal = ctrl.signal;
    return fetch(BASE + path, opt).then(function (r) { return r.json(); }).then(function (j) {
      clearTimeout(to);
      if (j && j.ok === false) throw new Error(j.error || "Fehler");
      return j;
    }, function (e) { clearTimeout(to); throw new Error(e && e.name === "AbortError" ? "Zeitüberschreitung" : "Toolsuite nicht erreichbar"); });
  }
  function cmd(body, timeout) { return api("/api/cmd", body, timeout || 16000); }

  // ------------------------------------------------------------ Einstellungen und Größe
  function readSetting(name, payload) {
    if (payload && payload[name] !== undefined) return payload[name];
    try { if (typeof window[name] !== "undefined") return window[name]; } catch (e) { }
    return settings[name];
  }

  function applySettings(payload) {
    settings.accentColor = String(readSetting("accentColor", payload) || "#f0c983");
    var op = Number(readSetting("bgOpacity", payload)); settings.bgOpacity = isNaN(op) ? 100 : op;
    settings.uiScale = Number(readSetting("uiScale", payload)) || 100;
    var rgb = hexToRgb(settings.accentColor), root = document.documentElement.style;
    root.setProperty("--hi", settings.accentColor);
    root.setProperty("--hi-soft", "rgba(" + rgb.join(",") + ",0.16)");
    root.setProperty("--hi-glow", "rgba(" + rgb.join(",") + ",0.5)");
    root.setProperty("--bg-alpha", (settings.bgOpacity / 100).toFixed(2));
    layout();
    if (!started) start();
  }

  // S: niedrig (≈ 344 px), M: hoch und schmal, L/XL: hoch und breit (Liste + Beschreibung nebeneinander)
  function layout() {
    var w = innerWidth, h = innerHeight;
    var size = h < 470 ? "s" : (w >= 1100 ? "l" : "m");
    if (document.body.dataset.size !== size) {
      document.body.dataset.size = size;
      if (S.st) render();
    }
    var base = size === "s" ? Math.min(h / 344 * 12.5, w / 600 * 12.5) : Math.min(h / 696 * 15, (size === "l" ? w / 1100 : w / 640) * 15);
    base = Math.max(10, Math.min(base, 22));
    document.documentElement.style.fontSize = (base * settings.uiScale / 100).toFixed(2) + "px";
  }
  function split() { return document.body.dataset.size === "l"; }

  // ------------------------------------------------------------ Scrollen per Wischen (Touch und Maus)
  var drag = null, suppressClick = false, momentum = null;
  function scrollerFor(el) {
    while (el && el !== document.body) {
      if (el.classList && el.classList.contains("scroll-y")) return el;
      el = el.parentNode;
    }
    return null;
  }
  document.addEventListener("pointerdown", function (e) {
    if (momentum) { cancelAnimationFrame(momentum); momentum = null; }
    drag = { x: e.clientX, y: e.clientY, target: e.target, active: false, el: null, start: 0, samples: [], id: e.pointerId };
  }, true);
  document.addEventListener("pointermove", function (e) {
    if (!drag || e.pointerId !== drag.id) return;
    var dy = e.clientY - drag.y;
    if (!drag.active) {
      if (Math.abs(dy) < 8 && Math.abs(e.clientX - drag.x) < 8) return;
      var el = scrollerFor(drag.target);
      if (!el) { drag = null; return; }
      drag.active = true; drag.el = el; drag.start = el.scrollTop;
      suppressClick = true;
    }
    drag.el.scrollTop = drag.start - dy;
    drag.samples.push({ t: performance.now(), v: dy });
    if (drag.samples.length > 6) drag.samples.shift();
  }, true);
  function endDrag(e) {
    if (!drag || (e && e.pointerId !== drag.id)) return;
    var d = drag; drag = null;
    if (!d.active) return;
    setTimeout(function () { suppressClick = false; }, 60);
    var s = d.samples, vel = 0;
    if (s.length >= 2) {
      var a = s[0], b = s[s.length - 1], dt = b.t - a.t;
      if (dt > 0 && performance.now() - b.t < 80) vel = (b.v - a.v) / dt;
    }
    var el = d.el, last = performance.now();
    (function step() {
      var now = performance.now(), dt = now - last; last = now;
      if (Math.abs(vel) < 0.02) { momentum = null; return; }
      el.scrollTop -= vel * dt;
      vel *= Math.pow(0.994, dt);
      momentum = requestAnimationFrame(step);
    })();
  }
  document.addEventListener("pointerup", endDrag, true);
  document.addEventListener("pointercancel", endDrag, true);
  document.addEventListener("click", function (e) { if (suppressClick) { e.preventDefault(); e.stopPropagation(); suppressClick = false; } }, true);
  document.addEventListener("wheel", function (e) {
    var el = scrollerFor(e.target);
    if (!el) return;
    e.preventDefault();
    el.scrollTop += e.deltaY * (e.deltaMode === 1 ? 32 : 1);
  }, { passive: false });
  document.addEventListener("contextmenu", function (e) { e.preventDefault(); });
  // Kaputte Bilder ausblenden, dann sieht man den Anfangsbuchstaben
  document.addEventListener("error", function (e) { if (e.target && e.target.tagName === "IMG") e.target.classList.add("broken"); }, true);

  // ------------------------------------------------------------ Verbindung
  function poll() {
    api("/api/state?rev=" + S.rev + "&wait=20", undefined, 26000).then(function (j) {
      var wasOnline = S.online, wasFoundry = S.foundry;
      S.online = true; S.everOnline = true; S.fails = 0;
      S.foundry = !!j.foundry;
      if (!j.unchanged) {
        S.rev = j.rev;
        S.st = j.state || null;
        render();
        if (S.sel && S.foundry) loadDetail(S.sel, true);
      } else if (wasOnline !== S.online || wasFoundry !== S.foundry) {
        renderStatus();
      }
      setTimeout(poll, 50);
    }, function () {
      S.fails++;
      if (S.fails >= 2 && S.online) { S.online = false; renderStatus(); }
      if (!S.everOnline) { S.online = false; renderStatus(); }
      setTimeout(poll, Math.min(10000, 1500 * S.fails));
    });
  }

  function renderStatus() {
    var ov = $("overlay"), ban = $("banner");
    if (!S.online) {
      showOverlay(I.plug, "Toolsuite nicht erreichbar", "Läuft die Ascandir Xeneon Toolsuite und ist das Modul „FoundryVTT Companion“ eingeschaltet?");
      ban.classList.add("hidden");
      return;
    }
    if (!S.st || !S.st.actorId) {
      if (!S.foundry) showOverlay(I.die, "Warte auf Foundry …", "Foundry im Browser öffnen und im Modul „Ascandir - FoundryVTT Companion“ die Einstellung „Mit Xeneon Toolsuite verbinden“ einschalten.");
      else showOverlay(I.user, "Kein Charakter", "Dir gehört in dieser Foundry-Welt noch kein Charakter.");
      ban.classList.add("hidden");
      return;
    }
    if (!S.picker) { ov.classList.add("hidden"); ov.innerHTML = ""; }
    if (!S.foundry) { ban.innerHTML = I.plug + "<span>Foundry getrennt – angezeigt wird der letzte Stand</span>"; ban.classList.remove("hidden"); }
    else ban.classList.add("hidden");
  }

  function showOverlay(icon, title, text, buttons) {
    var ov = $("overlay");
    ov.innerHTML = '<div class="ov-box"><div class="ov-icon">' + icon + '</div><div class="ov-title">' + esc(title) + '</div><div class="ov-text">' + esc(text) + "</div>" + (buttons || "") + "</div>";
    ov.classList.remove("hidden");
  }

  // ------------------------------------------------------------ Darstellung
  function render() {
    renderStatus();
    var st = S.st;
    if (!st || !st.actorId || !st.overview) { $("top").innerHTML = ""; $("tabs").innerHTML = ""; $("list").innerHTML = ""; $("detail").innerHTML = ""; return; }
    var list = $("list");
    S.scroll[S.tab] = list.scrollTop;
    var hasSpells = (st.spells || []).some(function (g) { return g.items.length || g.slot || g.pact; });
    if (S.tab === "spells" && !hasSpells) S.tab = "overview";

    $("top").innerHTML = renderTop(st);
    $("tabs").innerHTML = TABS.filter(function (t) { return t.id !== "spells" || hasSpells; }).map(function (t) {
      return '<button class="tab' + (t.id === S.tab ? " active" : "") + '" data-tab="' + t.id + '">' + t.icon + "<span>" + t.label + "</span></button>";
    }).join("");

    var html = "";
    if (S.tab === "spells") html = renderSpells(st);
    else if (S.tab === "features") html = renderFeatures(st);
    else if (S.tab === "inventory") html = renderInventory(st);
    else html = renderOverview(st);
    list.innerHTML = html;
    list.scrollTop = S.scroll[S.tab] || 0;

    document.body.classList.toggle("has-detail", !!S.sel);
    renderDetail();
    if (S.picker) renderPicker();
  }

  function renderTop(st) {
    var ov = st.overview, hp = ov.hp;
    var pct = hp.max ? Math.max(0, Math.min(100, hp.value / hp.max * 100)) : 0;
    var tempPct = hp.max ? Math.min(100 - pct, hp.temp / hp.max * 100) : 0;
    var state = pct <= 25 ? "crit" : pct <= 50 ? "hurt" : "";
    var cls = (ov.classes || []).map(function (c) { return esc(c.name) + " " + c.levels; }).join(" / ");
    var sub = [ov.raceName ? esc(ov.raceName) : "", cls].filter(Boolean).join(" · ");
    function chip(icon, val, label) { return '<div class="chip">' + icon + "<b>" + esc(val) + "</b><small>" + esc(label) + "</small></div>"; }
    var flags = "";
    if (ov.inspiration) flags += '<span class="flag insp" title="Inspiration">' + I.sun + "</span>";
    if (ov.exhaustion) flags += '<span class="flag exh">' + I.bed + ov.exhaustion + "</span>";
    (ov.statuses || []).forEach(function (s) { flags += '<span class="flag st">' + (s.img ? '<img src="' + esc(img(s.img)) + '" alt="">' : "") + "<em>" + esc(s.name) + "</em></span>"; });
    var death = "";
    if (hp.value <= 0 && hp.max > 0) {
      var d = ov.death || {};
      var pips = function (n, c) { var o = ""; for (var i = 0; i < 3; i++) o += '<i class="' + (i < n ? c : "") + '"></i>'; return o; };
      death = '<button class="death" data-roll="death">' + I.skull + '<span class="ok">' + pips(d.success || 0, "on") + '</span><span class="bad">' + pips(d.failure || 0, "on") + "</span></button>";
    }
    var many = (st.characters || []).length > 1;
    return '' +
      '<div class="who' + (many ? " can-switch" : "") + '" data-act="picker">' + pic(st.img, st.name, "portrait") +
        '<div class="who-text"><div class="name">' + esc(st.name) + (many ? '<span class="swap">' + I.swap + "</span>" : "") + '</div><div class="sub">' + sub + "</div></div>" +
        (ov.level ? '<span class="lvl">' + ov.level + "</span>" : "") +
      "</div>" +
      '<div class="hp ' + state + '"><div class="hp-txt"><small>TP</small><b>' + hp.value + "</b><span>/ " + hp.max + "</span>" + (hp.temp ? "<em>+" + hp.temp + "</em>" : "") + "</div>" +
        '<div class="hp-bar"><i class="fill" style="width:' + pct + '%"></i><i class="temp" style="left:' + pct + "%;width:" + tempPct + '%"></i></div>' +
        (flags || death ? '<div class="flags">' + death + flags + "</div>" : "") +
      "</div>" +
      '<div class="chips">' +
        chip(I.shield, ov.ac, "RK") + chip(I.bolt, signed(ov.init), "Init") + chip(I.run, ov.speed || "–", "Bew.") +
        chip(I.cap, signed(ov.prof), "ÜB") + chip(I.eye, ov.passive, "Pass.") + (ov.spellDC ? chip(I.hat, ov.spellDC, "SG") : "") +
      "</div>";
  }

  function rollModeBar() {
    return '<div class="seg" role="group">' +
      ["normal", "adv", "dis"].map(function (m) {
        return '<button class="' + (S.rollMode === m ? "on " : "") + m + '" data-mode="' + m + '">' + (m === "adv" ? "Vorteil" : m === "dis" ? "Nachteil" : "Normal") + "</button>";
      }).join("") + "</div>";
  }

  function renderOverview(st) {
    var ov = st.overview;
    var ab = ov.abilities.map(function (a) {
      return '<div class="ab"><button class="ab-main" data-roll="check" data-key="' + a.key + '"><span class="abbr">' + esc(a.abbr) + '</span><span class="mod">' + signed(a.mod) +
        '</span><span class="score">' + a.value + '</span></button><button class="ab-save' + (a.saveProf ? " prof" : "") + '" data-roll="save" data-key="' + a.key + '"><i></i>RW ' + signed(a.save) + "</button></div>";
    }).join("");
    var sk = ov.skills.map(function (s) {
      var mark = s.prof >= 2 ? "exp" : s.prof >= 1 ? "prof" : s.prof > 0 ? "half" : "";
      return '<button class="skill ' + mark + '" data-roll="skill" data-key="' + s.key + '"><i></i><span class="n">' + esc(s.label) + '</span><span class="a">' + esc(s.ability) + '</span><span class="t">' + signed(s.total) + "</span></button>";
    }).join("");
    var extra = ov.hitDice ? '<div class="extra">Trefferwürfel <b>' + ov.hitDice.value + "/" + ov.hitDice.max + "</b></div>" : "";
    return '<div class="ov">' +
      '<div class="ov-head"><span class="hint">' + I.die + " Antippen würfelt in Foundry</span>" + rollModeBar() + "</div>" +
      '<section class="card abil"><h3>Attribute</h3><div class="abs">' + ab + "</div>" + extra + "</section>" +
      '<section class="card skills"><h3>Fertigkeiten</h3><div class="sks">' + sk + "</div></section>" +
    "</div>";
  }

  function row(item, opt) {
    opt = opt || {};
    var sel = S.sel && !S.sel.uuid && S.sel.id === item.id ? " selected" : "";
    return '<div class="row' + sel + (opt.cls ? " " + opt.cls : "") + '" data-item="' + item.id + '" style="--depth:' + (opt.depth || 0) + '">' +
      (opt.left || "") + pic(item.img, item.name, "ico") +
      '<div class="row-text"><span class="row-name">' + esc(item.name) + "</span>" + (opt.meta ? '<span class="row-meta">' + esc(opt.meta) + "</span>" : "") + "</div>" +
      (opt.right || "") + "</div>";
  }

  function pips(s, cls) {
    if (!s) return "";
    var o = '<span class="slots ' + (cls || "") + '">';
    for (var i = 0; i < s.max; i++) o += '<i class="' + (i < s.value ? "on" : "") + '"></i>';
    return o + "</span>";
  }

  function renderSpells(st) {
    var ov = st.overview;
    var head = '<div class="toolbar">' + (ov.spellDC ? '<span class="spellinfo">' + esc(ov.spellAbility) + " · SG <b>" + ov.spellDC + "</b> · Angriff <b>" + signed(ov.spellAtk) + "</b></span>" : "<span></span>") +
      '<button class="toggle' + (S.preparedOnly ? " on" : "") + '" data-act="prepOnly">Nur vorbereitete</button></div>';
    var body = st.spells.map(function (g) {
      var items = g.items.filter(function (s) { return !S.preparedOnly || s.level === 0 || s.method !== "spell" || s.prepared > 0; });
      if (!items.length && !g.slot && !g.pact) return "";
      var rows = items.map(function (s) {
        var left = "";
        if (s.method === "spell" && s.level > 0) {
          var icon = s.prepared === 2 ? I.pin : s.prepared ? I.bookOpen : I.book;
          left = '<button class="prep' + (s.prepared ? " on" : "") + '"' + (s.canPrepare && st.owner ? ' data-prep="' + s.id + '"' : " disabled") + ">" + icon + "</button>";
        } else left = '<span class="prep-sp"></span>';
        var badges = (s.conc ? '<b class="badge" title="Konzentration">K</b>' : "") + (s.ritual ? '<b class="badge" title="Ritual">R</b>' : "");
        return row(s, { left: left, meta: s.meta, right: badges ? '<span class="badges">' + badges + "</span>" : "", cls: (s.prepared || s.level === 0 || s.method !== "spell") ? "" : "dim" });
      }).join("");
      return '<section class="group"><h4><span>' + esc(g.label) + "</span>" + pips(g.slot) + (g.pact ? '<em class="pact">Pakt</em>' + pips(g.pact, "pact") : "") + "</h4>" +
        (rows || '<div class="none">Keine Zauber</div>') + "</section>";
    }).join("");
    return head + (body || '<div class="none">Keine Zauber</div>');
  }

  function renderFeatures(st) {
    var body = st.features.map(function (g) {
      return '<section class="group"><h4><span>' + esc(g.label) + "</span></h4>" + g.items.map(function (f) {
        return row(f, { meta: f.meta, right: f.uses ? '<span class="uses">' + esc(f.uses.label) + "</span>" : "" });
      }).join("") + "</section>";
    }).join("");
    return body || '<div class="none">Keine Merkmale</div>';
  }

  function renderInventory(st) {
    var inv = st.inventory || { groups: [], currency: [] };
    var coins = (inv.currency || []).filter(function (c) { return c.value || ["gp", "sp", "cp"].indexOf(c.key) >= 0; })
      .map(function (c) { return '<span class="coin c-' + esc(c.key) + '"><b>' + c.value + "</b>" + esc(c.abbr) + "</span>"; }).join("");
    var enc = inv.encumbrance ? '<span class="enc"><span class="bar"><i style="width:' + inv.encumbrance.pct + '%"></i></span><small>' + inv.encumbrance.value + "/" + inv.encumbrance.max + "</small></span>" : "";
    var body = inv.groups.map(function (g) {
      return '<section class="group"><h4><span>' + esc(g.label) + "</span></h4>" + g.items.map(function (i) {
        var right = (i.uses ? '<span class="uses">' + esc(i.uses.label) + "</span>" : "") +
          (i.qty !== 1 ? '<span class="qty">×' + i.qty + "</span>" : "") +
          (i.attuned ? '<span class="att">' + I.sun + "</span>" : "") +
          (i.equippable ? '<button class="equip' + (i.equipped ? " on" : "") + '"' + (st.owner ? ' data-equip="' + i.id + '"' : " disabled") + ">" + I.shield + "</button>" : '<span class="prep-sp"></span>');
        return row(i, { meta: i.weight, right: right, depth: i.depth, cls: i.depth ? "nested" : "" });
      }).join("") + "</section>";
    }).join("");
    return '<div class="purse">' + coins + enc + "</div>" + (body || '<div class="none">Inventar ist leer</div>');
  }

  // ------------------------------------------------------------ Beschreibung
  function renderDetail() {
    var el = $("detail");
    if (!S.sel) {
      el.innerHTML = split() ? '<div class="d-hint">' + I.hand + "<p>Einen Eintrag antippen, um nachzulesen, was er macht.</p></div>" : "";
      return;
    }
    var d = S.detail;
    if (!d) { el.innerHTML = '<div class="d-top"><button class="d-back" data-act="back">' + I.back + ' Zurück</button></div><div class="d-loading"><span class="spinner"></span></div>'; return; }
    var facts = d.facts || [];
    var sub = facts.length ? facts[0].value : "";
    el.innerHTML =
      '<div class="d-top"><button class="d-back" data-act="back">' + I.back + " Zurück</button>" + (split() ? '<button class="d-x" data-act="back">' + I.close + "</button>" : "") + "</div>" +
      '<div class="d-head">' + pic(d.img, d.name, "d-img") + '<div><h2>' + esc(d.name) + '</h2><div class="d-sub">' + esc(sub) + "</div></div></div>" +
      (facts.length > 1 ? '<dl class="facts">' + facts.slice(1).map(function (f) { return "<div><dt>" + esc(f.label) + "</dt><dd>" + esc(f.value) + "</dd></div>"; }).join("") + "</dl>" : "") +
      '<div class="desc">' + (d.html && d.html.trim() ? d.html : '<p class="none">Keine Beschreibung vorhanden.</p>') + "</div>" +
      (d.canUse ? '<div class="d-foot"><button class="btn primary" data-act="use">' + (d.type === "spell" ? I.wand : I.hand) + " " + esc(d.useLabel || "Benutzen") + "</button></div>" : "");
    // Bilder in der Beschreibung über die Toolsuite laden
    Array.prototype.forEach.call(el.querySelectorAll(".desc img"), function (im) {
      var src = im.getAttribute("src") || "";
      if (src && !/^(data:|blob:)/.test(src) && src.indexOf(BASE) !== 0) im.setAttribute("src", img(src));
    });
  }

  function loadDetail(sel, quiet) {
    S.sel = sel;
    if (!quiet) { S.detail = null; document.body.classList.add("has-detail"); renderDetail(); markSelected(); }
    var token = (S.detailToken = (S.detailToken || 0) + 1);
    cmd(sel.uuid ? { type: "describe", uuid: sel.uuid } : { type: "describe", itemId: sel.id }).then(function (j) {
      if (token !== S.detailToken || S.sel !== sel) return;
      var keep = $("detail").scrollTop;
      S.detail = j.data;
      renderDetail();
      if (quiet) $("detail").scrollTop = keep;
    }, function (e) {
      if (token !== S.detailToken) return;
      if (quiet) return;
      if (/nicht gefunden/i.test(e.message)) { closeDetail(); return; }
      $("detail").innerHTML = '<div class="d-top"><button class="d-back" data-act="back">' + I.back + ' Zurück</button></div><div class="d-hint"><p>' + esc(e.message) + "</p></div>";
    });
  }

  function closeDetail() {
    S.sel = null; S.detail = null; S.detailToken = (S.detailToken || 0) + 1;
    document.body.classList.remove("has-detail");
    markSelected();
    renderDetail();
  }

  function markSelected() {
    Array.prototype.forEach.call(document.querySelectorAll(".row.selected"), function (r) { r.classList.remove("selected"); });
    if (S.sel && !S.sel.uuid) {
      var r = document.querySelector('.row[data-item="' + S.sel.id + '"]');
      if (r) r.classList.add("selected");
    }
  }

  // ------------------------------------------------------------ Charakter wechseln
  function renderPicker() {
    var st = S.st;
    var list = (st.characters || []).map(function (c) {
      return '<button class="pick' + (c.id === st.actorId ? " on" : "") + '" data-actor="' + c.id + '">' + pic(c.img, c.name, "portrait") + "<span>" + esc(c.name) + "</span></button>";
    }).join("");
    var ov = $("overlay");
    ov.innerHTML = '<div class="ov-box picker"><div class="ov-title">Charakter wählen</div><div class="picks scroll-y">' + list + '</div><button class="btn" data-act="closePicker">Abbrechen</button></div>';
    ov.classList.remove("hidden");
  }

  // ------------------------------------------------------------ Bedienung
  document.addEventListener("click", function (e) {
    var t = e.target;
    var el;
    if ((el = t.closest("[data-tab]"))) {
      if (S.tab !== el.dataset.tab) { S.scroll[S.tab] = $("list").scrollTop; S.tab = el.dataset.tab; store("tab", S.tab); if (!split()) closeDetail(); render(); }
      return;
    }
    if ((el = t.closest("[data-mode]"))) { S.rollMode = el.dataset.mode; render(); return; }
    if ((el = t.closest("[data-roll]"))) {
      var mode = S.rollMode;
      el.classList.add("pulse"); setTimeout(function () { el.classList.remove("pulse"); }, 450);
      cmd({ type: "roll", kind: el.dataset.roll, key: el.dataset.key || "", advantage: mode === "adv", disadvantage: mode === "dis" }).then(function () {
        toast(mode === "adv" ? "Gewürfelt mit Vorteil" : mode === "dis" ? "Gewürfelt mit Nachteil" : "Gewürfelt");
      }, function (err) { toast(err.message); });
      if (mode !== "normal") { S.rollMode = "normal"; render(); }
      return;
    }
    if ((el = t.closest("[data-prep]"))) { cmd({ type: "prepare", itemId: el.dataset.prep }).catch(function (err) { toast(err.message); }); return; }
    if ((el = t.closest("[data-equip]"))) { cmd({ type: "equip", itemId: el.dataset.equip }).catch(function (err) { toast(err.message); }); return; }
    if ((el = t.closest("a.content-link[data-uuid]"))) { e.preventDefault(); loadDetail({ uuid: el.dataset.uuid }); return; }
    if ((el = t.closest("a.inline-roll[data-formula]"))) {
      e.preventDefault();
      cmd({ type: "formula", formula: el.dataset.formula, flavor: el.dataset.flavor || "" }).then(function () { toast("Gewürfelt: " + el.dataset.formula); }, function (err) { toast(err.message); });
      return;
    }
    if (t.closest(".desc a")) { e.preventDefault(); return; }
    if ((el = t.closest("[data-actor]"))) {
      S.picker = false; $("overlay").classList.add("hidden");
      closeDetail();
      cmd({ type: "actor", actorId: el.dataset.actor }).catch(function (err) { toast(err.message); });
      return;
    }
    if ((el = t.closest("[data-act]"))) {
      var act = el.dataset.act;
      if (act === "back") closeDetail();
      else if (act === "use") cmd({ type: "use", itemId: S.detail && S.detail.id }).then(function () { toast("In Foundry ausgelöst"); }, function (err) { toast(err.message); });
      else if (act === "prepOnly") { S.preparedOnly = !S.preparedOnly; store("prepOnly", S.preparedOnly ? "1" : "0"); render(); }
      else if (act === "picker") { if ((S.st.characters || []).length > 1) { S.picker = true; renderPicker(); } }
      else if (act === "closePicker") { S.picker = false; renderStatus(); }
      return;
    }
    if ((el = t.closest("[data-item]"))) {
      var id = el.dataset.item;
      if (S.sel && !S.sel.uuid && S.sel.id === id && split()) return;
      loadDetail({ id: id });
    }
  });

  window.addEventListener("resize", layout);

  function start() {
    started = true;
    renderStatus();
    poll();
  }

  window.Fc = { applySettings: applySettings };
})();
