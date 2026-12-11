/* YouTube Music (Ascandir) – iCUE-Widget für die Xeneon Edge.
 * Spricht mit dem Modul „YouTube Music“ der Ascandir Xeneon Toolsuite (localhost:47801), das den eigentlichen
 * Player (music.youtube.com mit deinem Google-Konto) im Hintergrund laufen lässt. */
(function () {
  "use strict";

  var PORT = 47801;
  var BASE = (location.protocol === "http:" && location.port === String(PORT)) ? location.origin : "http://localhost:" + PORT;

  // ------------------------------------------------------------ Symbole
  var I = {
    play: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M8 5.6v12.8c0 .8.9 1.3 1.6.9l10-6.4c.6-.4.6-1.4 0-1.8l-10-6.4C8.9 4.3 8 4.8 8 5.6z"/></svg>',
    pause: '<svg viewBox="0 0 24 24"><rect fill="currentColor" x="6" y="5" width="4.2" height="14" rx="1.2"/><rect fill="currentColor" x="13.8" y="5" width="4.2" height="14" rx="1.2"/></svg>',
    next: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M5 6.6v10.8c0 .8.9 1.3 1.6.8l7.6-5.4c.6-.4.6-1.2 0-1.6L6.6 5.8C5.9 5.3 5 5.8 5 6.6z"/><rect fill="currentColor" x="16" y="5.5" width="3" height="13" rx="1.2"/></svg>',
    prev: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M19 6.6v10.8c0 .8-.9 1.3-1.6.8l-7.6-5.4c-.6-.4-.6-1.2 0-1.6l7.6-5.4c.7-.5 1.6 0 1.6.8z"/><rect fill="currentColor" x="5" y="5.5" width="3" height="13" rx="1.2"/></svg>',
    shuffle: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M16 4h4v4M4 20 20 4M20 16v4h-4M15 15l5 5M4 4l5 5"/></svg>',
    repeat: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M17 2l3 3-3 3"/><path d="M4 11V9a4 4 0 0 1 4-4h12"/><path d="M7 22l-3-3 3-3"/><path d="M20 13v2a4 4 0 0 1-4 4H4"/></svg>',
    repeat1: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M17 2l3 3-3 3"/><path d="M4 11V9a4 4 0 0 1 4-4h12"/><path d="M7 22l-3-3 3-3"/><path d="M20 13v2a4 4 0 0 1-4 4H4"/><path d="M11 10l1.5-1v6" stroke-width="1.8"/></svg>',
    like: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linejoin="round"><path d="M7 10v11H4a1 1 0 0 1-1-1v-9a1 1 0 0 1 1-1h3zm0 0 4-7.5c1.4 0 2.5 1.2 2.3 2.6L12.8 9H19a2 2 0 0 1 2 2.3l-1.2 7.6a2.5 2.5 0 0 1-2.5 2.1H7"/></svg>',
    likeOn: '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M3 11a1 1 0 0 1 1-1h3v11H4a1 1 0 0 1-1-1v-9zm5.5-1 3.6-7.5c1.5 0 2.7 1.3 2.4 2.8L13.9 9H19a2 2 0 0 1 2 2.3l-1.2 7.6a2.5 2.5 0 0 1-2.5 2.1H8.5V10z"/></svg>',
    dislike: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linejoin="round" style="transform:rotate(180deg)"><path d="M7 10v11H4a1 1 0 0 1-1-1v-9a1 1 0 0 1 1-1h3zm0 0 4-7.5c1.4 0 2.5 1.2 2.3 2.6L12.8 9H19a2 2 0 0 1 2 2.3l-1.2 7.6a2.5 2.5 0 0 1-2.5 2.1H7"/></svg>',
    dislikeOn: '<svg viewBox="0 0 24 24" style="transform:rotate(180deg)"><path fill="currentColor" d="M3 11a1 1 0 0 1 1-1h3v11H4a1 1 0 0 1-1-1v-9zm5.5-1 3.6-7.5c1.5 0 2.7 1.3 2.4 2.8L13.9 9H19a2 2 0 0 1 2 2.3l-1.2 7.6a2.5 2.5 0 0 1-2.5 2.1H8.5V10z"/></svg>',
    vol: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M11 5 6 9H3v6h3l5 4V5z" fill="currentColor"/><path d="M15.5 8.5a5 5 0 0 1 0 7M18.5 5.5a9 9 0 0 1 0 13"/></svg>',
    mute: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M11 5 6 9H3v6h3l5 4V5z" fill="currentColor"/><path d="m16 9 5 6M21 9l-5 6"/></svg>',
    back: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round"><path d="M15 5l-7 7 7 7"/></svg>',
    chevron: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M9 5l7 7-7 7"/></svg>',
    now: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><circle cx="12" cy="12" r="9"/><path d="M10 8.5v7l5.5-3.5z" fill="currentColor"/></svg>',
    home: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linejoin="round"><path d="M4 10.5 12 4l8 6.5V20a1 1 0 0 1-1 1h-4.5v-6h-5v6H5a1 1 0 0 1-1-1z"/></svg>',
    explore: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linejoin="round"><circle cx="12" cy="12" r="9"/><path d="m15.5 8.5-2 5-5 2 2-5z" fill="currentColor"/></svg>',
    library: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><path d="M5 4v16M9.5 4v16"/><rect x="13" y="4" width="6" height="16" rx="1.2" transform="rotate(-12 16 12)"/></svg>',
    search: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round"><circle cx="11" cy="11" r="6.5"/><path d="m16 16 4.5 4.5"/></svg>',
    queue: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><path d="M4 6h12M4 11h12M4 16h7"/><path d="M15 14.5v5.8l4.5-2.9z" fill="currentColor"/></svg>',
    note: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6"><path d="M9 18V6l10-2v12"/><circle cx="6.5" cy="18" r="2.5"/><circle cx="16.5" cy="16" r="2.5"/></svg>',
    backspace: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linejoin="round" stroke-linecap="round"><path d="M8.5 5H20a1 1 0 0 1 1 1v12a1 1 0 0 1-1 1H8.5L3 12z"/><path d="m11 9 6 6M17 9l-6 6"/></svg>',
    plug: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><path d="M9 3v5M15 3v5M6 8h12v3a6 6 0 0 1-12 0zM12 17v4"/></svg>',
    user: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="8" r="4"/><path d="M4 21a8 8 0 0 1 16 0"/></svg>',
    hist: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><path d="M3 12a9 9 0 1 0 3-6.7L3 8"/><path d="M3 3v5h5M12 7v5l3 2"/></svg>'
  };

  var TABS = [
    { id: "now", label: "Läuft", icon: I.now },
    { id: "home", label: "Start", icon: I.home, root: { id: "FEmusic_home" } },
    { id: "explore", label: "Entdecken", icon: I.explore, root: { id: "FEmusic_explore" } },
    { id: "library", label: "Bibliothek", icon: I.library, root: { library: true } },
    { id: "search", label: "Suche", icon: I.search },
    { id: "queue", label: "Warteschlange", icon: I.queue }
  ];
  var LIB = [
    { id: "FEmusic_liked_playlists", label: "Playlists" },
    { id: "FEmusic_liked_videos", label: "Songs" },
    { id: "FEmusic_liked_albums", label: "Alben" },
    { id: "FEmusic_library_corpus_track_artists", label: "Künstler" },
    { id: "FEmusic_history", label: "Verlauf" }
  ];

  var settings = { accentColor: "#ff3d5e", bgOpacity: 92, coverGlow: true, uiScale: 100 };
  var S = {
    tab: "now", stacks: {}, libSel: 0,
    st: null, phase: "", stTime: 0, lastOk: 0, everOk: false, failCount: 0, runtimeMissing: false,
    search: { text: "", results: null, params: null, query: "", suggest: [], kb: false, busy: false },
    queue: [], queueVid: "", optimisticPlay: null
  };
  var $ = function (id) { return document.getElementById(id); };

  // ------------------------------------------------------------ Hilfen
  function esc(s) {
    return String(s == null ? "" : s).replace(/[&<>"']/g, function (c) { return { "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]; });
  }
  function img(url) { return url ? BASE + "/img?u=" + encodeURIComponent(url) : ""; }
  function fmt(sec) {
    sec = Math.max(0, Math.floor(sec || 0));
    var h = Math.floor(sec / 3600), m = Math.floor(sec / 60) % 60, s = sec % 60;
    return (h ? h + ":" + (m < 10 ? "0" : "") : "") + m + ":" + (s < 10 ? "0" : "") + s;
  }
  function store(k, v) { try { if (v === undefined) return localStorage.getItem("ascytm." + k); localStorage.setItem("ascytm." + k, v); } catch (e) { } return null; }
  function hexToRgb(h) {
    var m = /^#?([0-9a-f]{2})([0-9a-f]{2})([0-9a-f]{2})/i.exec(String(h || "").trim());
    return m ? [parseInt(m[1], 16), parseInt(m[2], 16), parseInt(m[3], 16)] : [255, 61, 94];
  }
  var toastTimer;
  function toast(msg) {
    var t = $("toast"); t.textContent = msg; t.classList.add("show");
    clearTimeout(toastTimer); toastTimer = setTimeout(function () { t.classList.remove("show"); }, 2200);
  }

  function api(path, body, timeout) {
    var ctrl = typeof AbortController !== "undefined" ? new AbortController() : null;
    var to = setTimeout(function () { if (ctrl) ctrl.abort(); }, timeout || 15000);
    var opt = body !== undefined ? { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) } : {};
    if (ctrl) opt.signal = ctrl.signal;
    return fetch(BASE + path, opt).then(function (r) { return r.json(); }).then(function (j) {
      clearTimeout(to);
      if (j && j.ok === false) throw new Error(j.error || "Fehler");
      return j;
    }, function (e) { clearTimeout(to); throw new Error(e && e.name === "AbortError" ? "Zeitüberschreitung" : "Toolsuite nicht erreichbar"); });
  }
  function cmd(name, value) {
    var b = { name: name }; if (value !== undefined) b.value = value;
    return api("/api/cmd", b).catch(function (e) { toast(e.message); });
  }
  function play(endpoint, label) {
    if (!endpoint) return;
    if (label) toast("▶ " + label);
    S.optimisticPlay = Date.now();
    return api("/api/play", { endpoint: endpoint }).then(function () { setTimeout(poll, 600); }, function (e) { toast(e.message); });
  }
  function showPlayer(login) { api("/api/show", { page: login ? "login" : "" }).then(function () { toast(login ? "Anmeldung im Player-Fenster auf dem Hauptmonitor" : "Player-Fenster geöffnet"); }, function (e) { toast(e.message); }); }

  // ------------------------------------------------------------ Einstellungen und Größe
  function readSetting(name, payload) {
    if (payload && payload[name] !== undefined) return payload[name];
    try { if (typeof window[name] !== "undefined") return window[name]; } catch (e) { }
    return settings[name];
  }
  function bool(v) { return v === true || v === "true" || v === 1 || v === "1"; }

  function applySettings(payload) {
    settings.accentColor = String(readSetting("accentColor", payload) || "#ff3d5e");
    var op = Number(readSetting("bgOpacity", payload)); settings.bgOpacity = isNaN(op) ? 92 : op;
    settings.coverGlow = bool(readSetting("coverGlow", payload));
    settings.uiScale = Number(readSetting("uiScale", payload)) || 100;
    var rgb = hexToRgb(settings.accentColor), root = document.documentElement.style;
    root.setProperty("--accent", settings.accentColor);
    root.setProperty("--accent-soft", "rgba(" + rgb.join(",") + ",0.17)");
    root.setProperty("--bg-alpha", (settings.bgOpacity / 100).toFixed(2));
    document.body.classList.toggle("glow", settings.coverGlow);
    layout();
    if (!started) start();
  }

  function layout() {
    var w = innerWidth, h = innerHeight;
    var size = h < 470 ? "s" : "m";
    document.body.dataset.size = size;
    var base = size === "s" ? Math.min(h / 344 * 13, w / 640 * 13) : Math.min(h / 696 * 16, w / 700 * 16);
    base = Math.max(10, Math.min(base, 22));
    document.documentElement.style.fontSize = (base * settings.uiScale / 100).toFixed(2) + "px";
    sizeCover();
  }

  // Cover quadratisch neben den Knöpfen: höchstens gut ein Drittel der Breite
  function sizeCover() {
    var main = document.querySelector(".now-main"), c = document.querySelector(".now-cover");
    if (!main || !c || !main.offsetParent) return;
    var small = document.body.dataset.size === "s";
    var size = Math.min(main.clientHeight, main.clientWidth * (small ? 0.27 : 0.36));
    size = Math.max(60, Math.floor(size));
    c.style.width = c.style.height = size + "px";
  }

  // ------------------------------------------------------------ Scrollen per Wischen (Touch und Maus)
  var drag = null, suppressClick = false, momentum = null;
  function scrollerFor(el, axis) {
    while (el && el !== document.body) {
      if (el.classList && el.classList.contains(axis === "x" ? "scroll-x" : "scroll-y")) return el;
      el = el.parentNode;
    }
    return null;
  }
  function setScroll(el, axis, v) {
    if (axis === "x") el.scrollLeft = v; else { el.scrollTop = v; onScrolled(el); }
  }
  document.addEventListener("pointerdown", function (e) {
    if (momentum) { cancelAnimationFrame(momentum); momentum = null; }
    if (e.target.closest && e.target.closest(".seek, .vol-track")) return;
    drag = { x: e.clientX, y: e.clientY, target: e.target, axis: null, el: null, start: 0, samples: [], id: e.pointerId };
  }, true);
  document.addEventListener("pointermove", function (e) {
    if (!drag || e.pointerId !== drag.id) return;
    var dx = e.clientX - drag.x, dy = e.clientY - drag.y;
    if (!drag.axis) {
      if (Math.abs(dx) < 8 && Math.abs(dy) < 8) return;
      var ax = Math.abs(dx) > Math.abs(dy) ? "x" : "y";
      var el = scrollerFor(drag.target, ax) || scrollerFor(drag.target, ax === "x" ? "y" : "x");
      if (!el) { drag = null; return; }
      drag.axis = el.classList.contains("scroll-x") ? "x" : "y";
      drag.el = el;
      drag.start = drag.axis === "x" ? el.scrollLeft : el.scrollTop;
      suppressClick = true;
    }
    var d = drag.axis === "x" ? dx : dy;
    setScroll(drag.el, drag.axis, drag.start - d);
    drag.samples.push({ t: performance.now(), v: d });
    if (drag.samples.length > 6) drag.samples.shift();
  }, true);
  function endDrag(e) {
    if (!drag || (e && e.pointerId !== drag.id)) return;
    var d = drag; drag = null;
    if (!d.axis) return;
    setTimeout(function () { suppressClick = false; }, 60);
    var s = d.samples, vel = 0;
    if (s.length >= 2) {
      var a = s[0], b = s[s.length - 1], dt = b.t - a.t;
      if (dt > 0 && performance.now() - b.t < 80) vel = (b.v - a.v) / dt; // px/ms
    }
    var el = d.el, axis = d.axis;
    var last = performance.now();
    (function step() {
      var now = performance.now(), dt = now - last; last = now;
      if (Math.abs(vel) < 0.02) { momentum = null; return; }
      var cur = axis === "x" ? el.scrollLeft : el.scrollTop;
      setScroll(el, axis, cur - vel * dt);
      vel *= Math.pow(0.994, dt);
      momentum = requestAnimationFrame(step);
    })();
  }
  document.addEventListener("pointerup", endDrag, true);
  document.addEventListener("pointercancel", endDrag, true);
  document.addEventListener("click", function (e) { if (suppressClick) { e.preventDefault(); e.stopPropagation(); suppressClick = false; } }, true);
  document.addEventListener("wheel", function (e) {
    var horiz = Math.abs(e.deltaX) > Math.abs(e.deltaY) || e.shiftKey;
    var el = scrollerFor(e.target, horiz ? "x" : "y") || scrollerFor(e.target, "y");
    if (!el) return;
    e.preventDefault();
    var axis = el.classList.contains("scroll-x") ? "x" : "y";
    var delta = (horiz ? (e.deltaX || e.deltaY) : e.deltaY) * (e.deltaMode === 1 ? 32 : 1);
    setScroll(el, axis, (axis === "x" ? el.scrollLeft : el.scrollTop) + delta);
  }, { passive: false });
  document.addEventListener("contextmenu", function (e) { e.preventDefault(); });

  // ------------------------------------------------------------ Reiter
  function buildTabs() {
    $("tabs").innerHTML = TABS.map(function (t) {
      return '<button class="tab" data-tab="' + t.id + '">' + t.icon + "<span>" + t.label + "</span></button>";
    }).join("");
    $("tabs").addEventListener("click", function (e) {
      var b = e.target.closest(".tab"); if (!b) return;
      var id = b.dataset.tab;
      if (id === S.tab && S.stacks[id] && S.stacks[id].length > 1) { S.stacks[id].length = 1; showTab(id); return; } // nochmal tippen = zurück zur Wurzel
      showTab(id);
    });
    $("back").innerHTML = I.back;
    $("back").addEventListener("click", goBack);
  }

  function showTab(id) {
    var prev = S.tab;
    if (prev !== id) saveScroll(prev);
    S.tab = id;
    store("tab", id);
    Array.prototype.forEach.call(document.querySelectorAll(".tab"), function (b) { b.classList.toggle("active", b.dataset.tab === id); });
    var viewId = id === "now" ? "v-now" : id === "search" ? "v-search" : id === "queue" ? "v-queue" : "v-browse";
    Array.prototype.forEach.call(document.querySelectorAll(".view"), function (v) { v.classList.toggle("active", v.id === viewId); });
    document.body.classList.toggle("view-now", id === "now");
    if (id === "now") sizeCover();
    if (id !== "search") setKb(false);
    if (viewId === "v-browse") {
      var t = TABS.filter(function (x) { return x.id === id; })[0];
      if (!S.stacks[id]) S.stacks[id] = [makePage(t.root)];
      renderBrowse();
    } else if (id === "queue") loadQueue(true);
    else if (id === "search") renderSearch();
    updateBack();
  }

  function updateBack() {
    var st = S.stacks[S.tab];
    var can = (st && st.length > 1) || (S.tab === "search" && S.search.stack && S.search.stack.length);
    document.body.classList.toggle("has-back", !!can);
  }

  function goBack() {
    if (S.tab === "search" && S.search.stack && S.search.stack.length) { S.search.stack.pop(); renderSearch(); updateBack(); return; }
    var st = S.stacks[S.tab];
    if (st && st.length > 1) { st.pop(); renderBrowse(); updateBack(); }
  }

  function saveScroll(tab) {
    var st = S.stacks[tab];
    if (st && st.length) st[st.length - 1].scroll = $("browseScroll").scrollTop;
  }

  // ------------------------------------------------------------ Seiten laden und zeigen
  function makePage(spec) {
    return { spec: spec, data: null, loading: false, error: null, scroll: 0, loadingMore: false };
  }

  function curPage() {
    if (S.tab === "search") { var ss = S.search.stack; return ss && ss.length ? ss[ss.length - 1] : null; }
    var st = S.stacks[S.tab]; return st && st[st.length - 1];
  }

  function openPage(endpoint, title) {
    var be = endpoint && endpoint.browseEndpoint; if (!be) return;
    var page = makePage({ id: be.browseId, params: be.params, title: title || "", pageType: endpoint.pageType || "" });
    if (S.tab === "search") {
      S.search.stack = S.search.stack || [];
      S.search.stack.push(page);
      renderSearch();
    } else {
      if (S.tab === "now" || S.tab === "queue") { showTab("home"); }
      saveScroll(S.tab);
      S.stacks[S.tab].push(page);
      renderBrowse();
    }
    updateBack();
  }

  function pageContainer() { return S.tab === "search" ? $("searchResults") : $("browse"); }
  function pageScroller() { return S.tab === "search" ? $("searchScroll") : $("browseScroll"); }

  function loadPage(page) {
    if (page.loading) return;
    var spec = page.spec;
    if (spec.library) spec = { id: LIB[S.libSel].id };
    page.loading = true; page.error = null;
    var q = "/api/browse?id=" + encodeURIComponent(spec.id) + (spec.params ? "&params=" + encodeURIComponent(spec.params) : "");
    api(q, undefined, 30000).then(function (j) {
      page.loading = false; page.data = j.data; page.libKey = spec.id;
      if (curPage() === page) rerender();
    }, function (e) {
      page.loading = false; page.error = e.message;
      if (curPage() === page) rerender();
    });
  }

  function rerender() { if (S.tab === "search") renderSearch(); else renderBrowse(true); }

  function renderBrowse(keepScroll) {
    var page = curPage(); if (!page) return;
    var el = $("browse"), sc = $("browseScroll");
    var keep = keepScroll ? sc.scrollTop : page.scroll || 0;
    el.innerHTML = "";
    if (page.spec.library) el.appendChild(libTabs());
    if (needsLogin(page)) { el.appendChild(loginBox()); return; }
    if (!page.data) {
      if (page.error) el.appendChild(errorBox(page.error, function () { loadPage(page); renderBrowse(); }));
      else { el.insertAdjacentHTML("beforeend", '<div class="loading"><div class="spinner"></div></div>'); loadPage(page); }
      sc.scrollTop = 0;
      return;
    }
    if (S.st && S.st.ready && !S.st.logged && (S.tab === "home") && S.stacks.home.length === 1) el.appendChild(loginBanner());
    renderPageInto(el, page);
    sc.scrollTop = keep;
    onScrolled(sc);
  }

  function needsLogin(page) {
    return page.spec.library && S.st && S.st.ready && !S.st.logged;
  }

  function libTabs() {
    var d = document.createElement("div");
    d.className = "sub-tabs scroll-x";
    d.innerHTML = LIB.map(function (l, i) { return '<button class="pill' + (i === S.libSel ? " sel" : "") + '" data-i="' + i + '">' + l.label + "</button>"; }).join("");
    d.addEventListener("click", function (e) {
      var b = e.target.closest(".pill"); if (!b) return;
      S.libSel = Number(b.dataset.i); store("lib", S.libSel);
      var root = S.stacks.library[0]; root.data = null; root.error = null; root.scroll = 0;
      S.stacks.library.length = 1;
      renderBrowse();
    });
    return d;
  }

  function loginBox() {
    var d = document.createElement("div");
    d.className = "empty";
    d.innerHTML = "Für deine Bibliothek (Playlists, Songs, Alben) musst du im Player mit deinem Google-Konto angemeldet sein.<br>" +
      '<button class="pill accent">' + I.user + "Im Player anmelden</button>";
    d.querySelector(".pill").addEventListener("click", function () { showPlayer(true); });
    return d;
  }
  function loginBanner() {
    var d = document.createElement("div");
    d.className = "banner";
    d.innerHTML = "<span>Nicht angemeldet – ohne Google-Konto gibt es kein Premium und keine Bibliothek.</span>" + '<button class="pill accent">Anmelden</button>';
    d.querySelector(".pill").addEventListener("click", function () { showPlayer(true); });
    return d;
  }
  function errorBox(msg, retry) {
    var d = document.createElement("div");
    d.className = "empty";
    d.innerHTML = esc(msg) + '<br><button class="pill">Nochmal versuchen</button>';
    d.querySelector(".pill").addEventListener("click", retry);
    return d;
  }

  function isRound(it) { return it.k === "artist"; }

  function renderPageInto(el, page) {
    var data = page.data;
    if (data.header) el.appendChild(headerEl(data.header, page));
    if (!data.shelves.length && !data.header) {
      el.insertAdjacentHTML("beforeend", '<div class="empty">Hier ist nichts.</div>');
      return;
    }
    var fallbackImg = data.header && data.header.img;
    data.shelves.forEach(function (sh, i) { el.appendChild(shelfEl(sh, fallbackImg, i)); });
    if (page.loadingMore) el.insertAdjacentHTML("beforeend", '<div class="more-loader"><div class="spinner"></div></div>');
  }

  function headerEl(h, page) {
    var d = document.createElement("div");
    d.className = "page-head";
    var round = /ARTIST/.test(page.spec.pageType || "");
    d.innerHTML = (h.img ? '<div class="ph-img' + (round ? " round" : "") + '"><img src="' + esc(img(h.img)) + '" alt=""></div>' : "") +
      '<div class="ph-meta"><h1>' + esc(h.t || page.spec.title || "") + "</h1>" + (h.s ? '<div class="ph-sub">' + esc(h.s) + "</div>" : "") +
      '<div class="ph-btns">' + (h.play ? '<button class="pill primary" data-a="play">' + I.play + "Abspielen</button>" : "") +
      (h.shuffle ? '<button class="pill" data-a="shuffle">' + I.shuffle + "Zufall</button>" : "") + "</div></div>";
    d.addEventListener("click", function (e) {
      var b = e.target.closest("[data-a]"); if (!b) return;
      play(b.dataset.a === "play" ? h.play : h.shuffle, h.t);
    });
    return d;
  }

  function shelfEl(sh, fallbackImg, idx) {
    var d = document.createElement("div");
    d.className = "shelf";
    var head = sh.t || sh.more ? '<div class="shelf-head"><h2>' + esc(sh.t || "") + "</h2>" + (sh.more ? '<button class="pill" data-more="1">Mehr</button>' : "") + "</div>" : "";
    var body = "";
    if (sh.style === "row") {
      body = '<div class="scroll-x"><div class="row">' + sh.items.map(function (it, i) { return cardHtml(it, i); }).join("") + "</div></div>";
    } else if (sh.style === "grid") {
      var allImg = sh.items.every(function (it) { return it.img; });
      body = allImg ? '<div class="grid">' + sh.items.map(function (it, i) { return cardHtml(it, i); }).join("") + "</div>"
                    : '<div class="chips">' + sh.items.map(function (it, i) { return '<button class="chip-cat" data-i="' + i + '"' + chipColor(it) + ">" + esc(it.t) + "</button>"; }).join("") + "</div>";
    } else if (sh.style === "chips") {
      body = '<div class="chips">' + sh.items.map(function (it, i) { return '<button class="chip-cat" data-i="' + i + '"' + chipColor(it) + ">" + esc(it.t) + "</button>"; }).join("") + "</div>";
    } else {
      body = '<div class="list">' + sh.items.map(function (it, i) { return itemHtml(it, i, fallbackImg); }).join("") + "</div>";
    }
    d.innerHTML = head + body;
    d.addEventListener("click", function (e) {
      if (e.target.closest("[data-more]")) { openPage(sh.more, sh.t); return; }
      var el = e.target.closest("[data-i]"); if (!el) return;
      var it = sh.items[Number(el.dataset.i)]; if (!it) return;
      if (e.target.closest(".c-play")) { play(it.play, it.t); return; }
      activate(it);
    });
    return d;
  }

  function chipColor(it) {
    if (it.color === undefined || it.color === null) return "";
    var c = (Number(it.color) >>> 0) & 0xffffff;
    return ' style="--chip:#' + ("000000" + c.toString(16)).slice(-6) + '"';
  }

  function activate(it) {
    if (it.open) openPage(it.open, it.t);
    else if (it.play) play(it.play, it.t);
  }

  function cardHtml(it, i) {
    return '<div class="card' + (isRound(it) ? " round" : "") + '" data-i="' + i + '"><div class="c-img">' +
      (it.img ? '<img loading="lazy" src="' + esc(img(it.img)) + '" alt="">' : "") +
      (it.play && it.open ? '<button class="c-play" aria-label="Abspielen">' + I.play + "</button>" : "") +
      '</div><div class="c-t">' + esc(it.t) + '</div><div class="c-s">' + esc(it.s) + "</div></div>";
  }

  function itemHtml(it, i, fallbackImg) {
    var cur = S.st && it.play && it.play.watchEndpoint && it.play.watchEndpoint.videoId === S.st.vid;
    var thumb = it.img ? '<img loading="lazy" src="' + esc(img(it.img)) + '" alt="">' : (cur ? eqHtml() : String(i + 1));
    return '<div class="item' + (isRound(it) ? " round" : "") + (cur ? " cur" : "") + '" data-i="' + i + '"><div class="i-img">' + thumb + "</div>" +
      '<div class="i-meta"><div class="i-t">' + esc(it.t) + '</div><div class="i-s">' + esc(it.s) + "</div></div>" +
      (it.len ? '<div class="i-len">' + esc(it.len) + "</div>" : "") + (it.open ? '<div class="i-go">' + I.chevron + "</div>" : "") + "</div>";
  }
  function eqHtml() { return '<span class="eq"><i></i><i></i><i></i></span>'; }

  // Weiterladen, wenn unten angekommen
  function onScrolled(sc) {
    if (sc.scrollHeight - sc.scrollTop - sc.clientHeight > 500) return;
    var page = curPage();
    if (!page || !page.data || page.loadingMore) return;
    var shelves = page.data.shelves, last = shelves[shelves.length - 1];
    var token = null, mode = null;
    if (last && last.cont && last.style === "list") { token = last.cont; mode = "shelf"; }
    else if (page.data.cont) { token = page.data.cont; mode = "page"; }
    if (!token) return;
    page.loadingMore = true;
    api("/api/cont?token=" + encodeURIComponent(token), undefined, 30000).then(function (j) {
      var r = j.data;
      if (mode === "shelf") {
        last.items = last.items.concat(r.items || []);
        (r.shelves || []).forEach(function (s) { if (s.style === "list" && !s.t) last.items = last.items.concat(s.items); });
        last.cont = r.cont || null;
      } else {
        page.data.shelves = shelves.concat(r.shelves || []);
        if (r.items && r.items.length) page.data.shelves.push({ t: "", items: r.items, style: "list", cont: null });
        page.data.cont = r.cont || null;
      }
      page.loadingMore = false;
      if (curPage() === page) rerender();
    }, function () {
      page.loadingMore = false;
      if (mode === "shelf") last.cont = null; else page.data.cont = null;
    });
  }

  // ------------------------------------------------------------ Suche
  var KB = [
    ["1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "ß"],
    ["q", "w", "e", "r", "t", "z", "u", "i", "o", "p", "ü"],
    ["a", "s", "d", "f", "g", "h", "j", "k", "l", "ö", "ä"],
    ["y", "x", "c", "v", "b", "n", "m", "-", "'", "&", "BS"],
    ["CLR", "SPACE", "GO"]
  ];
  function buildKb() {
    $("kb").innerHTML = KB.map(function (row) {
      return '<div class="kb-row">' + row.map(function (k) {
        if (k === "BS") return '<button class="key wide" data-k="BS" aria-label="Löschen">' + I.backspace + "</button>";
        if (k === "CLR") return '<button class="key wide" data-k="CLR">Leeren</button>';
        if (k === "SPACE") return '<button class="key space" data-k=" ">Leerzeichen</button>';
        if (k === "GO") return '<button class="key wide go" data-k="GO">Suchen</button>';
        return '<button class="key" data-k="' + esc(k) + '">' + esc(k) + "</button>";
      }).join("") + "</div>";
    }).join("");
    $("kb").addEventListener("click", function (e) {
      var b = e.target.closest(".key"); if (!b) return;
      typeKey(b.dataset.k);
    });
    $("searchField").addEventListener("click", function () { setKb(true); });
    $("kbToggle").addEventListener("click", function () { setKb(!S.search.kb); });
    document.addEventListener("keydown", function (e) {
      if (S.tab !== "search" || e.ctrlKey || e.altKey || e.metaKey) return;
      if (e.key === "Backspace") typeKey("BS");
      else if (e.key === "Enter") typeKey("GO");
      else if (e.key === "Escape") setKb(false);
      else if (e.key.length === 1) typeKey(e.key);
      else return;
      e.preventDefault();
    });
  }
  function setKb(open) {
    S.search.kb = !!open;
    document.body.classList.toggle("kb-open", S.search.kb);
    $("kbToggle").textContent = S.search.kb ? "Fertig" : "Tastatur";
    if (S.search.kb) { S.search.stack = []; updateBack(); renderSearch(); }
  }
  var suggestTimer;
  function typeKey(k) {
    var s = S.search;
    if (k === "GO") { runSearch(s.text, null); return; }
    if (k === "BS") s.text = s.text.slice(0, -1);
    else if (k === "CLR") s.text = "";
    else s.text += k;
    if (!s.kb) setKb(true);
    updateSearchField();
    clearTimeout(suggestTimer);
    if (!s.text.trim()) { s.suggest = []; renderSearch(); return; }
    suggestTimer = setTimeout(function () {
      var q = s.text;
      api("/api/suggest?q=" + encodeURIComponent(q), undefined, 8000).then(function (j) {
        if (q !== s.text) return;
        s.suggest = j.data || []; renderSearch();
      }, function () { });
    }, 280);
  }
  function updateSearchField() {
    $("searchText").textContent = S.search.text;
    $("searchField").classList.toggle("has-text", !!S.search.text);
  }
  function runSearch(q, params) {
    var s = S.search;
    q = String(q || "").trim(); if (!q) return;
    s.text = q; s.query = q; s.params = params; s.results = null; s.busy = true; s.error = null; s.stack = [];
    updateSearchField(); setKb(false); updateBack();
    renderSearch();
    var url = "/api/search?q=" + encodeURIComponent(q) + (params ? "&params=" + encodeURIComponent(params) : "");
    api(url, undefined, 30000).then(function (j) {
      if (s.query !== q) return;
      s.busy = false; s.results = j.data; renderSearch(); $("searchScroll").scrollTop = 0;
    }, function (e) { s.busy = false; s.error = e.message; renderSearch(); });
  }
  function renderSearch() {
    var s = S.search, el = $("searchResults"), sc = $("searchScroll");
    updateSearchField();
    el.innerHTML = "";
    if (s.stack && s.stack.length) {
      var page = s.stack[s.stack.length - 1];
      if (!page.data) {
        if (page.error) el.appendChild(errorBox(page.error, function () { loadPage(page); renderSearch(); }));
        else { el.innerHTML = '<div class="loading"><div class="spinner"></div></div>'; loadPage(page); }
        return;
      }
      renderPageInto(el, page);
      return;
    }
    if (s.kb) {
      if (s.suggest.length) {
        el.innerHTML = '<div class="suggest list">' + s.suggest.map(function (t, i) {
          return '<div class="item" data-s="' + i + '"><div class="i-img">' + I.search + '</div><div class="i-meta"><div class="i-t">' + esc(t) + "</div></div></div>";
        }).join("") + "</div>";
        el.firstChild.addEventListener("click", function (e) { var it = e.target.closest("[data-s]"); if (it) runSearch(s.suggest[Number(it.dataset.s)], null); });
      }
      sc.scrollTop = 0;
      return;
    }
    if (s.busy) { el.innerHTML = '<div class="loading"><div class="spinner"></div></div>'; return; }
    if (s.error) { el.appendChild(errorBox(s.error, function () { runSearch(s.query, s.params); })); return; }
    if (!s.results) {
      el.innerHTML = '<div class="empty">Tippe oben ins Suchfeld. Die Bildschirmtastatur öffnet sich, eine echte Tastatur geht auch.</div>';
      return;
    }
    var r = s.results;
    if (r.chips && r.chips.length) {
      var chips = document.createElement("div");
      chips.className = "sub-tabs scroll-x";
      chips.innerHTML = '<button class="pill' + (!s.params ? " sel" : "") + '" data-c="-1">Alle</button>' + r.chips.map(function (c, i) {
        var p = c.ep && c.ep.searchEndpoint && c.ep.searchEndpoint.params;
        return '<button class="pill' + (s.params && p === s.params ? " sel" : "") + '" data-c="' + i + '">' + esc(c.t) + "</button>";
      }).join("");
      chips.addEventListener("click", function (e) {
        var b = e.target.closest("[data-c]"); if (!b) return;
        var i = Number(b.dataset.c);
        if (i < 0) runSearch(s.query, null);
        else { var c = r.chips[i]; runSearch(s.query, c.ep && c.ep.searchEndpoint && c.ep.searchEndpoint.params); }
      });
      el.appendChild(chips);
    }
    var page = { data: r, spec: {}, loadingMore: false };
    s.page = page;
    renderPageInto(el, page);
  }

  // ------------------------------------------------------------ Warteschlange
  function loadQueue(scrollToCurrent) {
    var el = $("queue");
    if (!S.queue.length) el.innerHTML = '<div class="loading"><div class="spinner"></div></div>';
    api("/api/queue").then(function (j) {
      S.queue = j.data || []; S.queueVid = S.st ? S.st.vid : "";
      renderQueue(scrollToCurrent);
    }, function (e) { el.innerHTML = ""; el.appendChild(errorBox(e.message, function () { loadQueue(true); })); });
  }
  function renderQueue(scrollToCurrent) {
    var el = $("queue"), sc = $("queueScroll");
    if (!S.queue.length) { el.innerHTML = '<div class="empty">Die Warteschlange ist leer. Spiel etwas ab, dann stehen hier die nächsten Titel.</div>'; return; }
    var keep = sc.scrollTop;
    el.innerHTML = '<div class="list' + (S.st && !S.st.playing ? " paused" : "") + '">' + S.queue.map(function (q, i) {
      return '<div class="item' + (q.sel ? " cur" : "") + '" data-q="' + i + '"><div class="i-img">' + (q.img ? '<img loading="lazy" src="' + esc(img(q.img)) + '" alt="">' : String(i + 1)) + "</div>" +
        '<div class="i-meta"><div class="i-t">' + esc(q.t) + '</div><div class="i-s">' + esc(q.s) + "</div></div>" +
        (q.sel ? eqHtml() : "") + (q.len ? '<div class="i-len">' + esc(q.len) + "</div>" : "") + "</div>";
    }).join("") + "</div>";
    if (scrollToCurrent) {
      var cur = el.querySelector(".cur");
      sc.scrollTop = cur ? Math.max(0, cur.offsetTop - sc.clientHeight * 0.3) : 0;
    } else sc.scrollTop = keep;
  }
  $("queue").addEventListener("click", function (e) {
    var it = e.target.closest("[data-q]"); if (!it) return;
    var q = S.queue[Number(it.dataset.q)];
    api("/api/playQueue", { index: Number(it.dataset.q) }).then(function () { if (q) toast("▶ " + q.t); setTimeout(function () { poll(); loadQueue(false); }, 800); }, function (e2) { toast(e2.message); });
  });

  // ------------------------------------------------------------ Wiedergabe-Status
  var started = false, pollTimer = null;
  function poll() {
    clearTimeout(pollTimer);
    api("/api/state", undefined, 4000).then(function (j) {
      S.lastOk = Date.now(); S.everOk = true; S.failCount = 0;
      S.phase = j.phase; S.runtimeMissing = !!j.runtimeMissing;
      var st = j.state || {};
      // Nach Play/Pause den gewünschten Zustand kurz festhalten, bis der Player ihn meldet –
      // sonst springt das Symbol durch veraltete Zwischenstände hin und her.
      var pp = S.pendingPlay;
      if (pp) {
        if (st.playing === pp.want || performance.now() > pp.until) S.pendingPlay = null;
        else { st.playing = pp.want; st.buffering = false; if (S.st) st.pos = curPos(); }
      }
      var prevVid = S.st && S.st.vid, prevLogged = S.st && S.st.logged;
      S.st = st; S.stTime = performance.now();
      renderNow();
      if (prevLogged !== undefined && prevLogged !== st.logged) { // An-/Abmeldung: Seiten neu laden
        Object.keys(S.stacks).forEach(function (k) { S.stacks[k].forEach(function (p) { p.data = null; }); });
        if (S.tab !== "now" && S.tab !== "search" && S.tab !== "queue") renderBrowse();
      }
      if (st.vid && st.vid !== prevVid) {
        if (S.tab === "queue") loadQueue(true);
        markCurrent();
      }
      overlay();
    }, function () {
      S.failCount++;
      overlay();
    }).then(function () { pollTimer = setTimeout(poll, document.hidden ? 3000 : 1000); });
  }

  function markCurrent() {
    // „läuft gerade“ in sichtbaren Listen nachziehen
    var page = curPage();
    if (S.tab !== "now" && S.tab !== "queue" && page && page.data) rerender();
  }

  var lastImg = "";
  function renderNow() {
    var st = S.st || {};
    var has = !!st.vid;
    $("nowTitle").textContent = has ? st.t || "Unbekannter Titel" : (st.ready ? "Nichts läuft" : "YouTube Music lädt …");
    $("nowArtist").textContent = has ? st.a || "" : (st.ready ? "Wähle unter Start, Bibliothek oder Suche etwas aus." : "");
    $("nowAlbum").textContent = has ? st.al || "" : "";
    $("miniTitle").textContent = has ? st.t : (st.ready ? "Nichts läuft" : "YouTube Music lädt …");
    $("miniArtist").textContent = has ? st.a || "" : "";
    if (st.img !== lastImg) {
      lastImg = st.img || "";
      var u = img(lastImg);
      $("nowImg").src = u || ""; $("miniImg").src = u || "";
      $("nowImg").style.visibility = u ? "visible" : "hidden"; $("miniImg").style.visibility = u ? "visible" : "hidden";
      $("nowFallback").style.display = u ? "none" : "flex";
      $("glow").style.backgroundImage = u ? 'url("' + u + '")' : "none";
      $("glow").classList.toggle("on", !!u);
    }
    var playIcon = st.playing ? I.pause : I.play;
    setHtml($("bPlay"), playIcon); setHtml($("mPlay"), playIcon);
    $("bPlay").classList.toggle("busy", !!st.buffering); $("mPlay").classList.toggle("busy", !!st.buffering);
    $("bShuffle").classList.toggle("on", !!st.shuffle);
    setHtml($("bRepeat"), st.repeat === "ONE" ? I.repeat1 : I.repeat);
    $("bRepeat").classList.toggle("on", st.repeat === "ALL" || st.repeat === "ONE");
    setHtml($("bLike"), st.like === "LIKE" ? I.likeOn : I.like); $("bLike").classList.toggle("on", st.like === "LIKE");
    setHtml($("bDislike"), st.like === "DISLIKE" ? I.dislikeOn : I.dislike); $("bDislike").classList.toggle("on", st.like === "DISLIKE");
    setHtml($("bMute"), st.muted || st.vol === 0 ? I.mute : I.vol);
    if (!volDrag) $("volFill").style.width = (st.muted ? 0 : (st.vol == null ? 100 : st.vol)) + "%";
    var info = [];
    if (st.codec) info.push("Stream: <b>" + esc(st.codec) + "</b>");
    if (st.ready) info.push(st.logged ? (st.premium ? "Premium" : "angemeldet") : "nicht angemeldet");
    if (st.al && document.body.dataset.size === "s") info.unshift(esc(st.al));
    $("nowInfo").innerHTML = info.join("  ·  ");
    ["bPrev", "bNext", "mPrev", "mNext", "bLike", "bDislike", "bShuffle", "bRepeat"].forEach(function (id) { $(id).classList.toggle("dim", !has); });
    tickProgress();
    var ql = document.querySelector("#queue .list"); if (ql) ql.classList.toggle("paused", !st.playing);
  }
  function setHtml(el, html) { if (el._h !== html) { el._h = html; el.innerHTML = html; } }

  function curPos() {
    var st = S.st; if (!st) return 0;
    var p = st.pos || 0;
    if (st.playing && !st.buffering) p += (performance.now() - S.stTime) / 1000;
    return Math.min(p, st.dur || p);
  }
  function tickProgress() {
    var st = S.st || {}, dur = st.dur || 0;
    var pos = seekDrag != null ? seekDrag : curPos();
    var pct = dur ? Math.max(0, Math.min(100, pos / dur * 100)) : 0;
    $("seekFill").style.width = pct + "%"; $("seekKnob").style.left = pct + "%";
    $("miniFill").style.width = pct + "%";
    $("tPos").textContent = fmt(pos); $("tDur").textContent = fmt(dur);
  }
  setInterval(function () { if (S.st && S.st.playing) tickProgress(); }, 250);

  // Spulen
  var seekDrag = null;
  (function () {
    var el = $("seek");
    function at(e) { var r = el.querySelector(".seek-track").getBoundingClientRect(); return Math.max(0, Math.min(1, (e.clientX - r.left) / r.width)); }
    el.addEventListener("pointerdown", function (e) {
      if (!S.st || !S.st.dur) return;
      el.setPointerCapture(e.pointerId);
      seekDrag = at(e) * S.st.dur; tickProgress();
    });
    el.addEventListener("pointermove", function (e) { if (seekDrag == null) return; seekDrag = at(e) * S.st.dur; tickProgress(); });
    function up(e) {
      if (seekDrag == null) return;
      var v = seekDrag; seekDrag = null;
      S.st.pos = v; S.stTime = performance.now(); tickProgress();
      cmd("seek", Math.round(v));
    }
    el.addEventListener("pointerup", up); el.addEventListener("pointercancel", function () { seekDrag = null; tickProgress(); });
  })();

  // Lautstärke
  var volDrag = false;
  (function () {
    var el = $("volTrack"), lastSent = 0, timer = null;
    function at(e) { var r = el.getBoundingClientRect(); return Math.round(Math.max(0, Math.min(1, (e.clientX - r.left) / r.width)) * 100); }
    function send(v, now) {
      clearTimeout(timer);
      var go = function () { lastSent = Date.now(); cmd("volume", v); if (S.st) { S.st.vol = v; S.st.muted = false; } };
      if (now || Date.now() - lastSent > 160) go(); else timer = setTimeout(go, 160);
    }
    el.addEventListener("pointerdown", function (e) { el.setPointerCapture(e.pointerId); volDrag = true; var v = at(e); $("volFill").style.width = v + "%"; send(v); });
    el.addEventListener("pointermove", function (e) { if (!volDrag) return; var v = at(e); $("volFill").style.width = v + "%"; send(v); });
    el.addEventListener("pointerup", function (e) { if (!volDrag) return; volDrag = false; send(at(e), true); });
    el.addEventListener("pointercancel", function () { volDrag = false; });
  })();

  // Knöpfe mit data-cmd
  document.addEventListener("click", function (e) {
    var b = e.target.closest("[data-cmd]"); if (!b) return;
    var name = b.dataset.cmd;
    if (name === "playPause" && S.st) {
      var want = !S.st.playing;
      S.st.pos = curPos(); S.stTime = performance.now(); S.st.playing = want;
      S.pendingPlay = { want: want, until: performance.now() + 3000 };
      renderNow();
    }
    cmd(name).then(function () { setTimeout(poll, 350); });
  });
  $("miniMeta").addEventListener("click", function () { showTab("now"); });
  $("miniCover").addEventListener("click", function () { showTab("now"); });

  // ------------------------------------------------------------ Hinweise (Verbindung, Player)
  function overlay() {
    var o = $("overlay"), show = false, icon = I.plug, title = "", text = "", buttons = [];
    if (!S.everOk && S.failCount >= 2 || S.everOk && Date.now() - S.lastOk > 6000) {
      show = true; title = "Keine Verbindung zur Toolsuite";
      text = "Läuft die Ascandir Xeneon Toolsuite und ist das Modul „YouTube Music“ installiert und eingeschaltet?";
    } else if (S.runtimeMissing) {
      show = true; title = "WebView2 fehlt";
      text = "Für den Player braucht Windows die „Microsoft Edge WebView2 Runtime“. Bitte bei Microsoft herunterladen und installieren.";
    } else if (S.everOk && /^Fehler/.test(S.phase || "")) {
      show = true; title = "Player-Problem"; text = S.phase;
      buttons.push(["Player öffnen", function () { showPlayer(false); }]);
    } else if (S.everOk && S.phase !== "bereit" && !(S.st && S.st.ready)) {
      show = true; icon = I.note; title = "YouTube Music lädt …";
      text = "Einen Moment. Beim ersten Start musst du im Player-Fenster eventuell Cookies bestätigen oder dich anmelden.";
      buttons.push(["Player öffnen", function () { showPlayer(false); }]);
    }
    o.classList.toggle("hidden", !show);
    if (!show) return;
    var key = title + text + buttons.length;
    if (o._k === key) return;
    o._k = key;
    $("ovIcon").innerHTML = icon; $("ovTitle").textContent = title; $("ovText").textContent = text;
    var bx = $("ovButtons"); bx.innerHTML = "";
    buttons.forEach(function (b) { var el = document.createElement("button"); el.className = "pill accent"; el.textContent = b[0]; el.addEventListener("click", b[1]); bx.appendChild(el); });
  }

  // ------------------------------------------------------------ Start
  function start() {
    started = true;
    buildTabs();
    buildKb();
    ["bShuffle", "bPrev", "bNext", "bRepeat", "bLike", "bDislike", "bMute", "mPrev", "mNext"].forEach(function (id) {
      var map = { bShuffle: I.shuffle, bPrev: I.prev, bNext: I.next, bRepeat: I.repeat, bLike: I.like, bDislike: I.dislike, bMute: I.vol, mPrev: I.prev, mNext: I.next };
      setHtml($(id), map[id]);
    });
    setHtml($("bPlay"), I.play); setHtml($("mPlay"), I.play);
    $("nowFallback").innerHTML = I.note;
    document.querySelector(".search-icon").innerHTML = I.search;
    S.libSel = Math.min(LIB.length - 1, Number(store("lib")) || 0);
    var t = store("tab");
    showTab(TABS.some(function (x) { return x.id === t; }) ? t : "now");
    window.addEventListener("resize", layout);
    poll();
  }

  window.Ytm = { applySettings: applySettings };
})();
