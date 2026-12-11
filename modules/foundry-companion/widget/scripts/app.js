/* FoundryVTT Companion (Ascandir) – iCUE-Widget für die Xeneon Edge.
 * Spricht mit dem Modul „FoundryVTT Companion“ der Ascandir Xeneon Toolsuite (localhost:47803).
 * Die Daten schickt das Foundry-Modul „Ascandir - FoundryVTT Companion“ aus dem Browser dorthin.
 * Optik und Bausteine wie das Ascandir Combat HUD (styles/hud.css = Stylesheet des Foundry-Moduls). */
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
    hat: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M12 1 7 13h10zM3 15h18l-2 4H5z"/></svg>',
    user: '<svg viewBox="0 0 24 24"><circle cx="12" cy="7.5" r="4.5" fill="currentColor"/><path fill="currentColor" d="M3 21a9 8 0 0 1 18 0z"/></svg>',
    users: '<svg viewBox="0 0 24 24"><circle cx="9" cy="8" r="3.6" fill="currentColor"/><circle cx="17" cy="9" r="2.8" fill="currentColor"/><path fill="currentColor" d="M2 20a7 6.5 0 0 1 14 0zM15 20a6 6 0 0 0-1.6-4.2A5.5 5 0 0 1 22 20z"/></svg>',
    wand: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round"><path d="M4 20 15 9"/><path d="M15 3v3M18.5 4.5l-2 2M21 9h-3M18.5 13.5l-2-2M12 4.5l2 2"/></svg>',
    star: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="m12 2 3 6.5 7 .8-5.2 4.8 1.5 7L12 17.6 5.7 21l1.5-7L2 9.3l7-.8z"/></svg>',
    bag: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M9 2h6l-1.5 3h-3zM8 6h8c3 2.5 5 6 5 9.5C21 19.6 17.4 22 12 22s-9-2.4-9-6.5C3 12 5 8.5 8 6z"/></svg>',
    back: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round"><path d="M15 5l-7 7 7 7"/></svg>',
    close: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round"><path d="M6 6l12 12M18 6 6 18"/></svg>',
    book: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M5 3h13a1 1 0 0 1 1 1v15H7a2 2 0 0 0 0 2h12v1H7a3 3 0 0 1-3-3V4a1 1 0 0 1 1-1z"/></svg>',
    bookOpen: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M2 4c3.5-1 7-.6 9.5 1.5V21C9 19 5.5 18.6 2 19.5zM22 4c-3.5-1-7-.6-9.5 1.5V21c2.5-2 6-2.4 9.5-1.5z"/></svg>',
    pin: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M15 2l7 7-3 1-4 4 .5 5-2.5 2.5-4-4L4 22l-1-1 4.5-5-4-4L6 9.5l5 .5 4-4z"/></svg>',
    sun: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round"><circle cx="12" cy="12" r="4" fill="currentColor"/><path d="M12 2v2M12 20v2M2 12h2M20 12h2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4"/></svg>',
    bed: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M2 6h2v7h7V8h8a3 3 0 0 1 3 3v8h-2v-3H4v3H2z"/><circle cx="7.5" cy="10" r="2"/></svg>',
    skull: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M12 2C6.5 2 3 5.6 3 10.5c0 2.6 1.2 4.6 3 5.8V20a1 1 0 0 0 1 1h2v-2h2v2h2v-2h2v2h2a1 1 0 0 0 1-1v-3.7c1.8-1.2 3-3.2 3-5.8C21 5.6 17.5 2 12 2zM8.5 14a2 2 0 1 1 0-4 2 2 0 0 1 0 4zm7 0a2 2 0 1 1 0-4 2 2 0 0 1 0 4z"/></svg>',
    hand: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M8 13V5a1.5 1.5 0 0 1 3 0v6M11 11V3.5a1.5 1.5 0 0 1 3 0V11M14 11V5a1.5 1.5 0 0 1 3 0v7M17 12V8.5a1.5 1.5 0 0 1 3 0V15a7 7 0 0 1-7 7h-1a7 7 0 0 1-5.4-2.6L3.3 16a1.6 1.6 0 0 1 2.4-2.1L8 16"/></svg>',
    swap: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M7 4 3 8l4 4M3 8h14M17 20l4-4-4-4M21 16H7"/></svg>',
    plug: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><path d="M9 3v5M15 3v5M6 8h12v3a6 6 0 0 1-12 0zM12 17v4"/></svg>',
    die: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M12 1.5 21.5 7v10L12 22.5 2.5 17V7zm0 2.3L7.6 11h8.8zM6 12.3 4.5 15.4l5.8 3.3zm12 0-4.3 6.4 5.8-3.3zM4.5 8.6v4.6l1.6-2.6zm15 0-1.6 2 1.6 2.6z"/></svg>',
    dot: '<svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="7" fill="currentColor"/></svg>',
    ring: '<svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="6.5" fill="none" stroke="currentColor" stroke-width="2.5"/></svg>',
    half: '<svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="6.5" fill="none" stroke="currentColor" stroke-width="2.5"/><path d="M12 5.5a6.5 6.5 0 0 0 0 13z" fill="currentColor"/></svg>',
    check: '<svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="9" fill="currentColor"/><path d="m7.5 12.2 3 3 6-6.2" fill="none" stroke="#e8d5a8" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round"/></svg>',
    coins: '<svg viewBox="0 0 24 24"><ellipse cx="9" cy="7" rx="6" ry="3" fill="currentColor"/><path fill="currentColor" d="M3 9c0 1.7 2.7 3 6 3s6-1.3 6-3v3c0 1.7-2.7 3-6 3s-6-1.3-6-3zM9 17c3.3 0 6-1.3 6-3v3c0 1.7-2.7 3-6 3s-6-1.3-6-3v-3c0 1.7 2.7 3 6 3z"/><circle cx="17.5" cy="15" r="4.5" fill="currentColor" opacity=".8"/></svg>',
    weight: '<svg viewBox="0 0 24 24"><circle cx="12" cy="5" r="2.5" fill="none" stroke="currentColor" stroke-width="2"/><path fill="currentColor" d="M6 8h12l3 13H3z"/></svg>',
    scroll: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M6 3h12a3 3 0 0 1 0 6h-1v9a3 3 0 0 1-3 3H6a3 3 0 0 1 0-6h1V6a3 3 0 0 1-1-3zm3 3v9h5a3 3 0 0 1 0 0V6zm9 0a1 1 0 0 0 0-2h-.2c.1.3.2.7.2 1zM5 17a1 1 0 0 0 0 2h7.2a3 3 0 0 1-.2-1 3 3 0 0 1 .2-1z"/></svg>',
    seal: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M12 3c1.2 2.4 3.6 3 3.6 6 0 2-1.6 3.6-3.6 3.6S8.4 11 8.4 9c0-1.6.8-2.6 1.6-3.4.2 1.4 1 2 1.6 2 .8 0 .9-1.2.4-4.6zM5 15h14l-1.5 6h-11z"/></svg>'
  };

  var TABS = [
    { id: "overview", label: "Übersicht", icon: I.user, tint: "action" },
    { id: "spells", label: "Zauber", icon: I.wand, tint: "special" },
    { id: "features", label: "Merkmale", icon: I.star, tint: "bonus" },
    { id: "inventory", label: "Inventar", icon: I.bag, tint: "mount" },
    { id: "party", label: "Gruppe", icon: I.users, tint: "reaction" }
  ];
  var TINT = {}; TABS.forEach(function (t) { TINT[t.id] = t; });

  var settings = { accentColor: "#f0c983", bgOpacity: 100, uiScale: 100 };
  var S = {
    st: null, rev: 0, foundry: false, online: false, everOnline: false, fails: 0,
    tab: store("tab") || "overview", scroll: {}, rollMode: "normal", preparedOnly: store("prepOnly") === "1",
    sel: null, detail: null, picker: false, fontsKey: ""
  };
  var $ = function (id) { return document.getElementById(id); };
  var started = false;

  // ------------------------------------------------------------ Hilfen
  function esc(s) {
    return String(s == null ? "" : s).replace(/[&<>"']/g, function (c) { return { "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]; });
  }
  function store(k, v) { try { if (v === undefined) return localStorage.getItem("ascfc." + k); localStorage.setItem("ascfc." + k, v); } catch (e) { } return null; }
  function img(path) { return path ? BASE + "/img?p=" + encodeURIComponent(path) : ""; }
  /** Bild mit Anfangsbuchstaben dahinter (falls es nicht lädt) */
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

  // ------------------------------------------------------------ Design und Schrift aus Foundry übernehmen
  function applyTheme(st) {
    var app = $("app");
    var theme = (st && st.theme) || {};
    // Variablen, die das Combat HUD gerade verwendet (Rustikal, Gotik, Themer …)
    Object.keys(theme).forEach(function (k) { if (k.indexOf("--ach-") === 0) app.style.setProperty(k, theme[k]); });
    var fonts = (st && st.fonts) || {};
    var key = JSON.stringify(fonts);
    if (key === S.fontsKey) return;
    S.fontsKey = key;
    var css = "";
    [["head", "Ascandir Head"], ["body", "Ascandir Body"]].forEach(function (pair) {
      (fonts[pair[0]] || []).forEach(function (f) {
        css += '@font-face{font-family:"' + pair[1] + '";src:url("' + img(f.url) + '");font-weight:' + (f.weight || "400") + ";font-style:" + (f.style || "normal") + ";font-display:swap;}\n";
      });
    });
    var el = $("fcFonts");
    if (!el) { el = document.createElement("style"); el.id = "fcFonts"; document.head.appendChild(el); }
    el.textContent = css;
  }

  // ------------------------------------------------------------ Einstellungen und Größe
  function readSetting(name, payload) {
    if (payload && payload[name] !== undefined) return payload[name];
    try { if (typeof window[name] !== "undefined") return window[name]; } catch (e) { }
    return settings[name];
  }

  function applySettings(payload) {
    var op = Number(readSetting("bgOpacity", payload)); settings.bgOpacity = isNaN(op) ? 100 : op;
    settings.uiScale = Number(readSetting("uiScale", payload)) || 100;
    document.documentElement.style.setProperty("--bg-alpha", (settings.bgOpacity / 100).toFixed(2));
    layout();
    if (!started) start();
  }

  // S: niedrig (≈ 344 px), M: hoch und schmal, L/XL: hoch und breit (Portrait links, Beschreibung rechts)
  function layout() {
    var w = innerWidth, h = innerHeight;
    var size = h < 470 ? "s" : (w >= 1100 ? "l" : "m");
    var app = $("app");
    app.classList.toggle("acomp-split", size === "l" || (size === "s" && w >= 700));
    app.classList.toggle("acomp-wide", size === "l" && w >= 2000);
    app.classList.toggle("acomp-short", size === "s");
    if (document.body.dataset.size !== size) {
      document.body.dataset.size = size;
      if (S.st) render();
    }
    var base = size === "s" ? Math.min(h / 344 * 11.5, w / 600 * 11.5) : Math.min(h / 696 * 14, (size === "l" ? w / 1100 : w / 640) * 14);
    base = Math.max(9, Math.min(base, 21));
    document.documentElement.style.fontSize = (base * settings.uiScale / 100).toFixed(2) + "px";
  }
  function split() { return $("app").classList.contains("acomp-split"); }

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
    ov.innerHTML = '<div class="ov-box acomp-tip"><div class="ov-icon">' + icon + '</div><div class="acomp-tip-title">' + esc(title) + '</div><div class="ov-text">' + esc(text) + "</div>" + (buttons || "") + '<div class="acomp-seal">' + I.seal + "</div></div>";
    ov.classList.remove("hidden");
  }

  // ------------------------------------------------------------ Darstellung (Bausteine wie im Combat HUD)
  function render() {
    renderStatus();
    var st = S.st;
    var shell = $("shell");
    if (!st || !st.actorId || !st.overview) { shell.innerHTML = ""; return; }
    applyTheme(st);
    var body = shell.querySelector(".acomp-body");
    if (body) S.scroll[S.tab] = body.scrollTop;
    var hasSpells = (st.spells || []).some(function (g) { return g.items.length || g.slot || g.pact; });
    if (S.tab === "spells" && !hasSpells) S.tab = "overview";
    if (S.tab === "party" && !(st.party && st.party.members)) S.tab = "overview";

    var content;
    if (S.tab === "spells") content = renderSpells(st);
    else if (S.tab === "features") content = renderFeatures(st);
    else if (S.tab === "inventory") content = renderInventory(st);
    else if (S.tab === "party") content = renderParty(st);
    else content = renderOverview(st);

    var app = $("app");
    TABS.forEach(function (t) { app.classList.toggle("acomp-tab-" + t.id, t.id === S.tab); });
    app.classList.toggle("acomp-has-detail", !!S.sel && S.tab !== "party");

    shell.innerHTML =
      renderPortrait(st) +
      '<nav class="acomp-tabs">' + TABS.filter(function (t) { return t.id !== "spells" || hasSpells; }).map(function (t) {
        return '<button class="acomp-tab' + (t.id === S.tab ? " active" : "") + '" data-tab="' + t.id + '">' + t.icon + "<span>" + t.label + "</span></button>";
      }).join("") + "</nav>" +
      '<div class="acomp-main"><section class="acomp-body scroll-y">' + content + '</section><aside class="acomp-detail scroll-y" id="detail"></aside></div>';
    var nb = shell.querySelector(".acomp-body");
    nb.scrollTop = S.scroll[S.tab] || 0;
    renderDetail();
    if (S.picker) renderPicker();
  }

  function chip(icon, val, label, extra) {
    return '<div class="acomp-chip ' + (extra || "") + '">' + icon + "<b>" + esc(val) + "</b>" + (label ? "<small>" + esc(label) + "</small>" : "") + "</div>";
  }

  function renderPortrait(st) {
    var ov = st.overview, hp = ov.hp;
    var pct = hp.max ? Math.max(0, Math.min(1, hp.value / hp.max)) : 0;
    var cls = (ov.classes || []).map(function (c) { return esc(c.name) + " " + c.levels + (c.sub ? " (" + esc(c.sub) + ")" : ""); }).join(" / ");
    var desc = [ov.level ? "Stufe " + ov.level : "", cls].filter(Boolean).join(" · ");
    var desc2 = [ov.raceName, ov.bgName].filter(Boolean).map(esc).join(" · ");
    var effects = "";
    if (ov.inspiration) effects += '<span class="acomp-effect acomp-effect-icon insp">' + I.sun + "</span>";
    if (ov.exhaustion) effects += '<span class="acomp-effect acomp-effect-icon exh">' + I.bed + "<b>" + ov.exhaustion + "</b></span>";
    (ov.statuses || []).forEach(function (s) { if (s.img) effects += '<img class="acomp-effect" src="' + esc(img(s.img)) + '" alt="">'; });
    var dying = hp.value <= 0 && hp.max > 0;
    var death = "";
    if (dying) {
      var d = ov.death || {};
      var mk = function (n) { var o = ""; for (var i = 0; i < 3; i++) o += '<i class="dot' + (i < n ? " on" : "") + '">' + I.dot + "</i>"; return o; };
      death = '<div class="acomp-death-row"><span class="ok">' + mk(d.success || 0) + '</span><button class="acomp-death-btn" data-roll="death">' + I.skull + '</button><span class="bad">' + mk(d.failure || 0) + "</span></div>";
    }
    var many = (st.characters || []).length > 1;
    return '<header class="acomp-portrait' + (dying ? " is-dying" : "") + '">' +
      '<div class="acomp-portrait-img">' + pic(st.img, st.name, "fill") + "</div>" +
      '<div class="acomp-effects">' + effects + "</div>" +
      (many ? '<button class="acomp-corner" data-act="picker">' + I.swap + "</button>" : "") +
      '<div class="acomp-portrait-info"><div class="acomp-who"><div class="acomp-desc">' + desc + '</div><div class="acomp-name"' + (many ? ' data-act="picker"' : "") + ">" + esc(st.name) + "</div>" +
        (desc2 ? '<div class="acomp-desc">' + desc2 + "</div>" : "") + "</div>" + death +
        '<div class="acomp-stats"><div class="acomp-chip acomp-chip-hp" style="--pct:' + pct + '"><span class="acomp-hp-bar"></span><small>TP</small><b>' + hp.value + '</b><span class="acomp-sep">/</span><b class="max">' + hp.max + "</b>" + (hp.temp ? '<b class="temp">+' + hp.temp + "</b>" : "") + "</div>" +
          chip(I.shield, ov.ac, "RK") + (ov.spellDC ? chip(I.hat, ov.spellDC, "SG") : "") + "</div>" +
        '<div class="acomp-stats">' + chip(I.bolt, signed(ov.init), "Init") + chip(I.run, ov.speed || "–", "Bew.") + chip(I.cap, signed(ov.prof), "ÜB") + chip(I.eye, ov.passive, "Pass.") + "</div>" +
      "</div></header>";
  }

  function panel(tab, inner, extra) {
    var t = TINT[tab];
    return '<div class="acomp-panel tint-' + t.tint + '"><div class="acomp-panel-label">' + t.icon + "<span>" + t.label + "</span>" + (extra || "") + '</div><div class="acomp-panel-tiles">' + inner + "</div></div>";
  }

  function rollModeBar() {
    return '<div class="seg">' + ["normal", "adv", "dis"].map(function (m) {
      return '<button class="' + (S.rollMode === m ? "on " : "") + m + '" data-mode="' + m + '">' + (m === "adv" ? "Vorteil" : m === "dis" ? "Nachteil" : "Normal") + "</button>";
    }).join("") + "</div>";
  }

  function renderOverview(st) {
    var ov = st.overview;
    var ab = ov.abilities.map(function (a) {
      return '<div class="acomp-arow"><span class="acomp-aname">' + esc(a.label) + "<small>" + a.value + "</small></span>" +
        '<button class="acomp-roll" data-roll="check" data-key="' + a.key + '">' + I.die + signed(a.mod) + "</button>" +
        '<button class="acomp-roll' + (a.saveProf ? " prof" : "") + '" data-roll="save" data-key="' + a.key + '">' + (a.saveProf ? I.dot : I.shield) + signed(a.save) + "</button></div>";
    }).join("");
    var icon = function (p) { return p >= 2 ? I.check : p >= 1 ? I.dot : p > 0 ? I.half : I.ring; };
    var sk = ov.skills.map(function (s) {
      return '<button class="acomp-row-btn' + (s.prof > 0 ? " prof" : "") + '" data-roll="skill" data-key="' + s.key + '"><i>' + icon(s.prof) + "</i><span>" + esc(s.label) + "</span><small>" + esc(s.ability) + '</small><b class="acomp-roll">' + signed(s.total) + "</b></button>";
    }).join("");
    var extra = ov.hitDice ? '<div class="acomp-arow acomp-arow-plain"><span class="acomp-aname">Trefferwürfel</span><b>' + ov.hitDice.value + "/" + ov.hitDice.max + "</b></div>" : "";
    return '<div class="acomp-toolbar fc-rollbar"><span class="fc-hint">' + I.die + " Antippen würfelt in Foundry</span>" + rollModeBar() + "</div>" +
      '<div class="acomp-drawer"><div class="acomp-drawer-cols">' +
        '<div class="acomp-drawer-abilities"><div class="acomp-col-head"><span>Attribute</span><span>Probe</span><span>RW</span></div>' + ab + extra + "</div>" +
        '<div class="acomp-drawer-skills"><div class="acomp-col-head"><span>Fertigkeiten</span><span>Wert</span></div>' + sk + "</div>" +
      "</div></div>";
  }

  function tile(item, opt) {
    opt = opt || {};
    var sel = S.sel && !S.sel.uuid && S.sel.id === item.id ? " selected" : "";
    return '<div class="acomp-tile' + (opt.cls ? " " + opt.cls : "") + sel + '" data-item="' + item.id + '">' +
      pic(item.img, item.name, "fill") +
      (opt.qty !== undefined && opt.qty !== "" ? '<span class="acomp-qty">' + esc(opt.qty) + "</span>" : "") +
      (opt.corner ? '<span class="acomp-tile-corner">' + opt.corner + "</span>" : "") +
      '<span class="acomp-tile-label">' + esc(item.name) + "</span></div>";
  }

  function group(label, tiles, extra) {
    return '<section class="acomp-group"><div class="acomp-group-head"><span>' + esc(label) + "</span>" + (extra ? '<span class="acomp-group-extra">' + extra + "</span>" : "") + '</div><div class="acomp-group-grid">' + (tiles || '<span class="acomp-none">Nichts vorhanden</span>') + "</div></section>";
  }

  function gems(s, cls) {
    if (!s) return "";
    var o = '<span class="acomp-pips">';
    for (var i = 0; i < s.max; i++) o += '<i class="acomp-gem ' + (cls || "spell") + (i < s.value ? " on" : "") + '"></i>';
    return o + "</span>";
  }

  function renderSpells(st) {
    var ov = st.overview;
    var head = '<div class="acomp-toolbar"><span class="fc-hint"></span><button class="fc-toggle' + (S.preparedOnly ? " on" : "") + '" data-act="prepOnly">Nur vorbereitete</button></div>';
    var info = ov.spellDC ? '<div class="acomp-spellinfo"><span>' + esc(ov.spellAbility) + "</span><span>SG <b>" + ov.spellDC + "</b></span><span>Zauberangriff <b>" + signed(ov.spellAtk) + "</b></span></div>" : "";
    var body = st.spells.map(function (g) {
      var items = g.items.filter(function (s) { return !S.preparedOnly || s.level === 0 || s.method !== "spell" || s.prepared > 0; });
      if (!items.length && !g.slot && !g.pact) return "";
      var rows = items.map(function (s) {
        var left = '<span class="acomp-prep-sp"></span>';
        if (s.method === "spell" && s.level > 0) {
          var icon = s.prepared === 2 ? I.pin : s.prepared ? I.bookOpen : I.book;
          left = '<button class="acomp-prep' + (s.prepared ? " on" : "") + '"' + (s.canPrepare && st.owner ? ' data-prep="' + s.id + '"' : " disabled") + ">" + icon + "</button>";
        }
        var badges = (s.conc ? '<span class="acomp-badge">K</span>' : "") + (s.ritual ? '<span class="acomp-badge">R</span>' : "");
        var dim = !(s.prepared || s.level === 0 || s.method !== "spell");
        var sel = S.sel && !S.sel.uuid && S.sel.id === s.id ? " selected" : "";
        return '<div class="acomp-spell-row' + (dim ? " dim" : "") + sel + '" data-item="' + s.id + '">' + left + pic(s.img, s.name, "fc-spell-img") +
          '<div class="acomp-spell-text"><span class="acomp-spell-name">' + esc(s.name) + "</span>" + (s.meta ? '<span class="acomp-spell-meta">' + esc(s.meta) + "</span>" : "") + "</div>" +
          (badges ? '<span class="acomp-badges">' + badges + "</span>" : "") + "</div>";
      }).join("");
      var g2 = gems(g.slot, "spell") + (g.pact ? '<span class="acomp-pact">Pakt</span>' + gems(g.pact, "pact") : "");
      return '<section class="acomp-spell-group"><div class="acomp-col-head acomp-spell-head"><span>' + esc(g.label) + "</span>" + (g2 ? '<span class="acomp-group-extra">' + g2 + "</span>" : "") + "</div>" +
        (rows || '<div class="acomp-none ink">Keine Zauber</div>') + "</section>";
    }).join("");
    return head + '<div class="acomp-drawer acomp-spells">' + info + (body || '<p class="acomp-none ink">Keine Zauber</p>') + "</div>";
  }

  function renderFeatures(st) {
    var body = st.features.map(function (g) {
      return group(g.label, g.items.map(function (f) {
        return tile(f, { qty: f.uses ? f.uses.label : "", cls: f.uses && f.uses.value <= 0 ? "is-empty" : "" });
      }).join(""));
    }).join("");
    return panel("features", body || '<p class="acomp-none">Keine Merkmale</p>');
  }

  function renderInventory(st) {
    var inv = st.inventory || { groups: [], currency: [] };
    var coins = (inv.currency || []).filter(function (c) { return c.value || ["gp", "sp", "cp"].indexOf(c.key) >= 0; })
      .map(function (c) { return chip(I.coins, c.value, c.abbr, "acomp-coin coin-" + esc(c.key)); }).join("");
    var enc = inv.encumbrance ? '<div class="acomp-chip acomp-chip-hp acomp-enc" style="--pct:' + (inv.encumbrance.pct / 100) + '"><span class="acomp-hp-bar"></span>' + I.weight + "<b>" + inv.encumbrance.value + '</b><span class="acomp-sep">/</span><b class="max">' + inv.encumbrance.max + "</b></div>" : "";
    var tileOf = function (i) {
      var corner = "";
      if (i.equippable) corner += '<button class="acomp-mini' + (i.equipped ? " on" : "") + '"' + (st.owner ? ' data-equip="' + i.id + '"' : " disabled") + ">" + I.shield + "</button>";
      if (i.attuned) corner += '<span class="acomp-badge sun">' + I.sun + "</span>";
      return tile(i, { qty: i.uses ? i.uses.label : (i.qty !== 1 ? i.qty : ""), corner: corner, cls: i.uses && i.uses.value <= 0 ? "is-empty" : "" });
    };
    var html = "";
    inv.groups.forEach(function (g) {
      html += group(g.label, g.items.filter(function (i) { return !i.depth; }).map(tileOf).join(""));
      var nested = {}, order = [];
      g.items.filter(function (i) { return i.depth; }).forEach(function (i) { if (!nested[i.parent]) { nested[i.parent] = []; order.push(i.parent); } nested[i.parent].push(i); });
      order.forEach(function (p) { html += group("Inhalt: " + p, nested[p].map(tileOf).join("")); });
    });
    return '<div class="acomp-purse">' + coins + enc + "</div>" + panel("inventory", html || '<p class="acomp-none">Inventar ist leer</p>');
  }

  function renderParty(st) {
    var party = st.party || { members: [] };
    if (!party.members.length) return panel("party", '<p class="acomp-none">' + (party.source === "groupoverview" ? "In Ascandir - Groupoverview ist noch keine Gruppe festgelegt (macht der SL)." : "Keine Gruppe gefunden.") + "</p>");
    var cards = party.members.map(function (m) {
      var hp;
      if (m.mode === "status") hp = '<div class="acomp-chip acomp-injury injury-' + m.injury.level + '"><b>' + esc(m.injury.label) + "</b></div>";
      else {
        var txt = m.mode === "exact" ? "<b>" + m.hp.value + '</b><span class="acomp-sep">/</span><b class="max">' + m.hp.max + "</b>" + (m.hp.temp ? '<b class="temp">+' + m.hp.temp + "</b>" : "") : "";
        hp = '<div class="acomp-chip acomp-chip-hp hp-' + m.hpClass + '" style="--pct:' + (m.hp.pct / 100) + '"><span class="acomp-hp-bar"></span><small>TP</small>' + txt + "</div>";
      }
      var slots = m.slots.length ? '<div class="acomp-member-slots">' + m.slots.map(function (s) { return '<span class="acomp-slot"><b>' + (s.pact ? "P" : s.level) + "</b>" + gems(s, s.pact ? "pact" : "spell") + "</span>"; }).join("") + "</div>" : "";
      var effects = m.effects.length ? '<div class="acomp-member-effects">' + m.effects.map(function (e) { return '<img src="' + esc(img(e.img)) + '" alt="">'; }).join("") + "</div>" : "";
      var death = "";
      if (m.death) {
        var mk = function (n) { var o = ""; for (var i = 0; i < 3; i++) o += '<i class="dot' + (i < n ? " on" : "") + '">' + I.dot + "</i>"; return o; };
        death = '<div class="acomp-death-row small"><span class="ok">' + mk(m.death.success) + "</span>" + I.skull + '<span class="bad">' + mk(m.death.failure) + "</span></div>";
      }
      return '<div class="acomp-member' + (m.active ? " active" : "") + (m.id === st.actorId ? " self" : "") + " hp-" + m.hpClass + '"' + (m.owned ? ' data-actor="' + m.id + '"' : "") + ">" +
        '<div class="acomp-member-img">' + pic(m.img, m.name, "fill") + "</div>" +
        '<div class="acomp-member-body"><div class="acomp-member-head"><span class="acomp-member-name">' + esc(m.name) + "</span>" + chip(I.shield, m.ac, "") + "</div>" + hp + effects + death + slots + "</div></div>";
    }).join("");
    return panel("party", '<div class="acomp-party">' + cards + "</div>");
  }

  // ------------------------------------------------------------ Beschreibung = Pergament-Tooltip
  function hint() {
    return '<div class="acomp-tip acomp-tip-hint">' + I.scroll + "<p>Einen Eintrag antippen, um nachzulesen, was er macht.</p></div>";
  }

  function renderDetail() {
    var el = $("detail");
    if (!el) return;
    if (!S.sel) { el.innerHTML = hint(); return; }
    var top = '<div class="acomp-detail-top"><button class="acomp-back" data-act="back">' + I.back + " Zurück</button></div>";
    var d = S.detail;
    if (!d) { el.innerHTML = top + '<div class="acomp-tip"><div class="acomp-loading"><span class="spinner"></span></div></div>'; return; }
    var facts = d.facts || [];
    var tint = d.type === "spell" ? "special" : d.type === "feat" ? "bonus" : "action";
    el.innerHTML = top +
      '<div class="acomp-tip"><div class="acomp-tip-head">' + pic(d.img, d.name, "tip-img") + '<div><div class="acomp-tip-title">' + esc(d.name) + '</div><div class="acomp-tip-sub">' + esc(facts.length ? facts[0].value : "") + "</div></div></div>" +
        '<div class="acomp-tip-desc">' + (d.html && d.html.trim() ? d.html : '<p class="acomp-none">Keine Beschreibung vorhanden.</p>') + "</div>" +
        (facts.length > 1 ? '<dl class="acomp-tip-details">' + facts.slice(1).map(function (f) { return "<dt>" + esc(f.label) + "</dt><dd>" + esc(f.value) + "</dd>"; }).join("") + "</dl>" : "") +
        '<div class="acomp-seal">' + I.seal + "</div></div>" +
      (d.canUse ? '<div class="acomp-detail-foot"><button class="acomp-banner-btn tint-' + tint + '" data-act="use">' + (d.type === "spell" ? I.wand : I.hand) + "<span>" + esc(d.useLabel || "Benutzen") + "</span></button></div>" : "");
    Array.prototype.forEach.call(el.querySelectorAll(".acomp-tip-desc img"), function (im) {
      var src = im.getAttribute("src") || "";
      if (src && !/^(data:|blob:)/.test(src) && src.indexOf(BASE) !== 0) im.setAttribute("src", img(src));
    });
  }

  function loadDetail(sel, quiet) {
    S.sel = sel;
    if (!quiet) { S.detail = null; $("app").classList.add("acomp-has-detail"); renderDetail(); markSelected(); }
    var token = (S.detailToken = (S.detailToken || 0) + 1);
    cmd(sel.uuid ? { type: "describe", uuid: sel.uuid } : { type: "describe", itemId: sel.id }).then(function (j) {
      if (token !== S.detailToken || S.sel !== sel) return;
      var el = $("detail"), keep = el ? el.scrollTop : 0;
      S.detail = j.data;
      renderDetail();
      if (quiet && el) $("detail").scrollTop = keep;
    }, function (e) {
      if (token !== S.detailToken || quiet) return;
      if (/nicht gefunden/i.test(e.message)) { closeDetail(); return; }
      $("detail").innerHTML = '<div class="acomp-detail-top"><button class="acomp-back" data-act="back">' + I.back + ' Zurück</button></div><div class="acomp-tip acomp-tip-hint"><p>' + esc(e.message) + "</p></div>";
    });
  }

  function closeDetail() {
    S.sel = null; S.detail = null; S.detailToken = (S.detailToken || 0) + 1;
    $("app").classList.remove("acomp-has-detail");
    markSelected();
    renderDetail();
  }

  function markSelected() {
    Array.prototype.forEach.call(document.querySelectorAll("[data-item].selected"), function (r) { r.classList.remove("selected"); });
    if (S.sel && !S.sel.uuid) {
      var r = document.querySelector('[data-item="' + S.sel.id + '"]');
      if (r) r.classList.add("selected");
    }
  }

  // ------------------------------------------------------------ Charakter wechseln
  function renderPicker() {
    var st = S.st;
    var list = (st.characters || []).map(function (c) {
      return '<button class="fc-pick' + (c.id === st.actorId ? " on" : "") + '" data-actor="' + c.id + '">' + pic(c.img, c.name, "fc-pick-img") + "<span>" + esc(c.name) + "</span></button>";
    }).join("");
    var ov = $("overlay");
    ov.innerHTML = '<div class="ov-box acomp-tip picker"><div class="acomp-tip-title">Charakter wählen</div><div class="fc-picks scroll-y">' + list + '</div><button class="acomp-back" data-act="closePicker">Abbrechen</button></div>';
    ov.classList.remove("hidden");
  }

  // ------------------------------------------------------------ Bedienung
  document.addEventListener("click", function (e) {
    var t = e.target;
    var el;
    if ((el = t.closest("[data-tab]"))) {
      if (S.tab !== el.dataset.tab) {
        var b = document.querySelector(".acomp-body"); if (b) S.scroll[S.tab] = b.scrollTop;
        S.tab = el.dataset.tab; store("tab", S.tab);
        if (!split() || S.tab === "party") { S.sel = null; S.detail = null; }
        render();
      }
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
    if (t.closest(".acomp-tip-desc a")) { e.preventDefault(); return; }
    if ((el = t.closest("[data-actor]"))) {
      S.picker = false; $("overlay").classList.add("hidden");
      if (el.dataset.actor === (S.st && S.st.actorId)) return;
      closeDetail();
      cmd({ type: "actor", actorId: el.dataset.actor }).then(function () { toast("Charakter gewechselt"); }, function (err) { toast(err.message); });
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
