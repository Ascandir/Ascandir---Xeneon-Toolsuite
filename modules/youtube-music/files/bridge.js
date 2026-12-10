/* Ascandir YouTube Music – Brücke im Player-Fenster (läuft auf music.youtube.com).
 * Die Toolsuite ruft window.__asc.call(id, name, args) auf; Antworten und der Wiedergabe-Status gehen per
 * chrome.webview.postMessage zurück. Durchsuchen nutzt dieselbe interne Schnittstelle wie die Seite selbst
 * (youtubei/v1, mit deinem angemeldeten Konto), abgespielt wird über die Navigation der Seite. */
(function () {
  if (window.__asc) return;
  if (location.hostname !== "music.youtube.com") return;

  var cfg = Object.assign({ quality: "high" }, window.__ascCfg || {});   // quality: high | medium | low (von der Toolsuite gesetzt)
  var host = window.chrome && window.chrome.webview;
  function post(o) { try { host && host.postMessage(JSON.stringify(o)); } catch (e) { } }

  // ------------------------------------------------------------ Hilfen
  function yc(k) { try { return window.ytcfg && window.ytcfg.get(k); } catch (e) { return undefined; } }
  function cookie(name) {
    var m = document.cookie.match(new RegExp("(?:^|; )" + name.replace(/[.$?*|{}()[\]\\/+^]/g, "\\$&") + "=([^;]*)"));
    return m ? decodeURIComponent(m[1]) : null;
  }
  async function sha1(s) {
    var b = await crypto.subtle.digest("SHA-1", new TextEncoder().encode(s));
    return Array.prototype.map.call(new Uint8Array(b), function (x) { return ("0" + x.toString(16)).slice(-2); }).join("");
  }
  async function authHeader() {
    var origin = "https://music.youtube.com", ts = Math.floor(Date.now() / 1000), parts = [];
    var pairs = [["SAPISIDHASH", cookie("SAPISID") || cookie("__Secure-3PAPISID")],
                 ["SAPISID1PHASH", cookie("__Secure-1PAPISID")], ["SAPISID3PHASH", cookie("__Secure-3PAPISID")]];
    for (var i = 0; i < pairs.length; i++) {
      if (!pairs[i][1]) continue;
      parts.push(pairs[i][0] + " " + ts + "_" + await sha1(ts + " " + pairs[i][1] + " " + origin));
    }
    return parts.join(" ");
  }
  async function api(endpoint, body) {
    var ctx = yc("INNERTUBE_CONTEXT");
    if (!ctx) throw new Error("YouTube Music ist noch nicht geladen");
    body = Object.assign({ context: ctx }, body || {});
    var h = { "Content-Type": "application/json", "X-Goog-AuthUser": String(yc("SESSION_INDEX") || 0), "X-Origin": "https://music.youtube.com",
              "X-Youtube-Client-Name": String(yc("INNERTUBE_CONTEXT_CLIENT_NAME") || 67), "X-Youtube-Client-Version": String(yc("INNERTUBE_CLIENT_VERSION") || "") };
    var vd = yc("VISITOR_DATA"); if (vd) h["X-Goog-Visitor-Id"] = vd;
    var a = await authHeader(); if (a) h.Authorization = a;
    var r = await fetch("/youtubei/v1/" + endpoint + "?prettyPrint=false", { method: "POST", credentials: "include", headers: h, body: JSON.stringify(body) });
    if (!r.ok) throw new Error("YouTube antwortet mit " + r.status);
    return r.json();
  }

  function txt(o) {
    if (!o) return "";
    if (typeof o === "string") return o;
    if (o.simpleText) return o.simpleText;
    if (o.runs) return o.runs.map(function (r) { return r.text; }).join("");
    return "";
  }
  function bigThumb(o) {
    var list = null;
    (function find(x, d) {
      if (list || !x || typeof x !== "object" || d > 8) return;
      if (Array.isArray(x.thumbnails) && x.thumbnails.length) { list = x.thumbnails; return; }
      for (var k in x) if (k !== "navigationEndpoint" && k !== "menu") find(x[k], d + 1);
    })(o, 0);
    if (!list) return "";
    var best = list[list.length - 1].url || "";
    if (best.indexOf("//") === 0) best = "https:" + best;
    // Google-Bilder in passender Größe anfordern
    best = best.replace(/=w\d+-h\d+[^&?]*$/, "=w400-h400-l90-rj").replace(/=s\d+[^&?]*$/, "=s400");
    return best;
  }
  // Endpunkt ohne Tracking-Daten
  function ep(e) {
    if (!e) return null;
    if (e.watchEndpoint) return { watchEndpoint: pick(e.watchEndpoint, ["videoId", "playlistId", "params", "index", "playlistSetVideoId"]) };
    if (e.watchPlaylistEndpoint) return { watchPlaylistEndpoint: pick(e.watchPlaylistEndpoint, ["playlistId", "params"]) };
    if (e.browseEndpoint) {
      var b = pick(e.browseEndpoint, ["browseId", "params"]);
      var cfgs = e.browseEndpoint.browseEndpointContextSupportedConfigs;
      var pt = cfgs && cfgs.browseEndpointContextMusicConfig && cfgs.browseEndpointContextMusicConfig.pageType;
      return { browseEndpoint: b, pageType: pt || "" };
    }
    if (e.searchEndpoint) return { searchEndpoint: pick(e.searchEndpoint, ["query", "params"]) };
    return null;
  }
  function pick(o, keys) { var r = {}; keys.forEach(function (k) { if (o[k] !== undefined) r[k] = o[k]; }); return r; }
  function findEp(o, kinds, depth) {
    var hit = null;
    (function walk(x, d) {
      if (hit || !x || typeof x !== "object" || d > (depth || 10)) return;
      for (var i = 0; i < kinds.length; i++) if (x[kinds[i]]) { hit = ep(x); if (hit) return; }
      for (var k in x) if (k !== "menu" && k !== "trackingParams") walk(x[k], d + 1);
    })(o, 0);
    return hit;
  }
  function kindOf(open, play) {
    var pt = open && open.pageType || "";
    if (/ARTIST/.test(pt)) return "artist";
    if (/ALBUM/.test(pt)) return "album";
    if (/PLAYLIST/.test(pt)) return "playlist";
    if (/PODCAST|EPISODE/.test(pt)) return "podcast";
    if (open && open.browseEndpoint) return "page";
    return play ? "song" : "other";
  }

  // ------------------------------------------------------------ Einträge erkennen
  function parseItem(w) {
    var key = Object.keys(w)[0], r = w[key], it = null;
    if (key === "musicTwoRowItemRenderer") {
      var open = ep(r.navigationEndpoint);
      var play = findEp(r.thumbnailOverlay, ["watchEndpoint", "watchPlaylistEndpoint"]);
      if (open && !open.browseEndpoint) { play = play || open; open = null; }
      it = { t: txt(r.title), s: txt(r.subtitle), img: bigThumb(r.thumbnailRenderer), play: play, open: open };
    } else if (key === "musicResponsiveListItemRenderer") {
      var cols = (r.flexColumns || []).map(function (c) { return c.musicResponsiveListItemFlexColumnRenderer && c.musicResponsiveListItemFlexColumnRenderer.text; });
      var t = txt(cols[0]);
      var sub = cols.slice(1).map(txt).filter(Boolean).join(" • ");
      var open2 = ep(r.navigationEndpoint);
      var play2 = findEp(r.overlay, ["watchEndpoint", "watchPlaylistEndpoint"]) || (cols[0] && findEp(cols[0], ["watchEndpoint"]));
      if (!play2 && r.playlistItemData && r.playlistItemData.videoId) play2 = { watchEndpoint: { videoId: r.playlistItemData.videoId } };
      if (open2 && !open2.browseEndpoint) { play2 = play2 || open2; open2 = null; }
      var fixed = (r.fixedColumns || []).map(function (c) { return txt(c.musicResponsiveListItemFixedColumnRenderer && c.musicResponsiveListItemFixedColumnRenderer.text); }).filter(Boolean)[0];
      it = { t: t, s: sub, img: bigThumb(r.thumbnail), play: play2, open: open2, len: fixed || "" };
    } else if (key === "musicNavigationButtonRenderer") {
      it = { t: txt(r.buttonText), s: "", img: "", play: null, open: ep(r.clickCommand), color: r.solid && r.solid.leftStripeColor };
    } else if (key === "musicMultiRowListItemRenderer") {
      it = { t: txt(r.title), s: txt(r.subtitle), img: bigThumb(r.thumbnail), play: findEp(r.onTap || r.overlay, ["watchEndpoint"]), open: null };
    } else if (key === "playlistPanelVideoRenderer") {
      it = { t: txt(r.title), s: txt(r.longBylineText || r.shortBylineText), img: bigThumb(r.thumbnail), play: ep(r.navigationEndpoint), open: null, len: txt(r.lengthText) };
    } else if (key === "musicCardShelfRenderer") {
      it = { t: txt(r.title), s: txt(r.subtitle), img: bigThumb(r.thumbnail), play: findEp(r.buttons || r.thumbnailOverlay, ["watchEndpoint", "watchPlaylistEndpoint"]), open: ep(r.title && r.title.runs && r.title.runs[0] && r.title.runs[0].navigationEndpoint) };
      if (it.open && !it.open.browseEndpoint) { it.play = it.play || it.open; it.open = null; }
    }
    if (!it || !it.t) return null;
    it.k = kindOf(it.open, it.play);
    return it;
  }
  var ITEM_KEYS = ["musicTwoRowItemRenderer", "musicResponsiveListItemRenderer", "musicNavigationButtonRenderer", "musicMultiRowListItemRenderer", "playlistPanelVideoRenderer"];
  function isItem(o) { var k = o && typeof o === "object" && Object.keys(o)[0]; return ITEM_KEYS.indexOf(k) >= 0; }
  function contToken(r) {
    var c = r && r.continuations && r.continuations[0];
    if (c) return (c.nextContinuationData || c.reloadContinuationData || {}).continuation || null;
    var list = r && (r.contents || r.items);
    var last = list && list[list.length - 1];
    var ci = last && last.continuationItemRenderer;
    return ci ? ((ci.continuationEndpoint || {}).continuationCommand || {}).token || null : null;
  }
  function itemsOf(list) { return (list || []).filter(isItem).map(parseItem).filter(Boolean); }

  var SHELF_KEYS = ["musicCarouselShelfRenderer", "musicShelfRenderer", "gridRenderer", "musicPlaylistShelfRenderer", "musicCardShelfRenderer",
                    "musicImmersiveCarouselShelfRenderer", "musicDescriptionShelfRenderer"];
  var HEADER_KEYS = ["musicResponsiveHeaderRenderer", "musicImmersiveHeaderRenderer", "musicDetailHeaderRenderer", "musicVisualHeaderRenderer",
                     "musicEditablePlaylistDetailHeaderRenderer", "musicHeaderRenderer"];

  function parseShelf(key, r) {
    var title = "", more = null;
    var h = r.header && (r.header.musicCarouselShelfBasicHeaderRenderer || r.header.musicImmersiveCarouselShelfBasicHeaderRenderer || r.header.gridHeaderRenderer || r.header.musicSideAlignedItemRenderer);
    if (h) {
      title = txt(h.title);
      var st = txt(h.strapline); if (st && title) title = title; else if (st) title = st;
      more = ep(h.moreContentButton && h.moreContentButton.buttonRenderer && h.moreContentButton.buttonRenderer.navigationEndpoint) ||
             ep(h.title && h.title.runs && h.title.runs[0] && h.title.runs[0].navigationEndpoint);
    }
    if (!title) title = txt(r.title);
    if (!more && r.bottomEndpoint) more = ep(r.bottomEndpoint);
    if (more && !more.browseEndpoint) more = null;
    if (key === "musicCardShelfRenderer") {
      var top = parseItem({ musicCardShelfRenderer: r });
      return { t: txt(r.header && r.header.musicCardShelfHeaderBasicRenderer && r.header.musicCardShelfHeaderBasicRenderer.title) || "Top-Ergebnis",
               items: (top ? [top] : []).concat(itemsOf(r.contents)), more: null, cont: null, style: "list" };
    }
    if (key === "musicDescriptionShelfRenderer") return null;
    var items = itemsOf(r.contents || r.items);
    if (!items.length) return null;
    var style = key === "musicCarouselShelfRenderer" || key === "musicImmersiveCarouselShelfRenderer" ? "row" : key === "gridRenderer" ? "grid" : "list";
    if (style === "row" && items.every(function (i) { return !i.img; })) style = "chips";
    return { t: title, items: items, more: more, cont: contToken(r), style: style };
  }
  function parseHeader(key, r) {
    var play = null, shuffle = null;
    (function walk(x, d) {
      if (!x || typeof x !== "object" || d > 12) return;
      if (x.musicPlayButtonRenderer && !play) play = ep(x.musicPlayButtonRenderer.playNavigationEndpoint);
      var br = x.buttonRenderer;
      if (br) {
        var icon = br.icon && br.icon.iconType || "";
        var e = ep(br.navigationEndpoint || br.command);
        if (e && (e.watchEndpoint || e.watchPlaylistEndpoint)) {
          if (/SHUFFLE/.test(icon) || /shuffle|zufall/i.test(txt(br.text))) shuffle = shuffle || e; else play = play || e;
        }
      }
      for (var k in x) if (k !== "menu" || d < 2) walk(x[k], d + 1);
    })(r, 0);
    return { t: txt(r.title), s: [txt(r.subtitle), txt(r.straplineTextOne), txt(r.secondSubtitle)].filter(Boolean).join(" • "),
             img: bigThumb(r.thumbnail || r.foregroundThumbnail || r), play: play, shuffle: shuffle };
  }
  function parsePage(json, browseId) {
    var res = { header: null, shelves: [], chips: [], cont: null, items: [] }, loose = null;
    (function walk(x, d) {
      if (!x || typeof x !== "object" || d > 30) return;
      if (Array.isArray(x)) { x.forEach(function (v) { walk(v, d + 1); }); return; }
      for (var k in x) {
        var v = x[k];
        if (SHELF_KEYS.indexOf(k) >= 0) { var s = parseShelf(k, v); if (s) res.shelves.push(s); continue; }
        if (HEADER_KEYS.indexOf(k) >= 0) { if (!res.header) res.header = parseHeader(k, v); continue; }
        if (k === "itemSectionRenderer" && v && Array.isArray(v.contents)) {
          var li = itemsOf(v.contents);
          if (li.length) {
            if (!loose) { loose = { t: "Ergebnisse", items: [], more: null, cont: null, style: "list" }; res.shelves.push(loose); }
            loose.items = loose.items.concat(li);
          }
        }
        if (k === "chipCloudChipRenderer") {
          var ce = ep(v.navigationEndpoint);
          if (ce) res.chips.push({ t: txt(v.text), ep: ce, sel: !!v.isSelected });
          continue;
        }
        if (k === "sectionListRenderer" || k === "sectionListContinuation") { var tk = contToken(v); if (tk) res.cont = tk; }
        if (k === "continuationItems" && Array.isArray(v)) {
          var its = itemsOf(v);
          if (its.length) { res.items = res.items.concat(its); var tk2 = contToken({ contents: v }); if (tk2) res.cont = tk2; }
        }
        if ((k === "musicShelfContinuation" || k === "musicPlaylistShelfContinuation" || k === "gridContinuation") && v) {
          res.items = res.items.concat(itemsOf(v.contents || v.items)); var tk3 = contToken(v); if (tk3) res.cont = tk3; continue;
        }
        if (typeof v === "object" && k !== "frameworkUpdates" && k !== "responseContext" && k !== "trackingParams" && k !== "menu") walk(v, d + 1);
      }
    })(json, 0);
    // Abspielen/Zufall für Seiten, deren Knopf YouTube nur intern verknüpft (Playlists, Alben)
    if (res.header && (!res.header.play || !res.header.shuffle)) {
      var pid = browseId && /^VL/.test(browseId) ? browseId.slice(2) : null, first = null;
      res.shelves.some(function (sh) { return sh.items.some(function (it) { var w = it.play && it.play.watchEndpoint; if (w && w.videoId) { first = w; return true; } return false; }); });
      if (!pid && first && first.playlistId) pid = first.playlistId;
      if (pid) {
        if (!res.header.play) res.header.play = first ? { watchEndpoint: { videoId: first.videoId, playlistId: pid } } : { watchPlaylistEndpoint: { playlistId: pid } };
        if (!res.header.shuffle) res.header.shuffle = { watchPlaylistEndpoint: { playlistId: pid, params: "wAEB8gECKAE%3D" } };
      }
    }
    return res;
  }

  // ------------------------------------------------------------ Befehle
  function player() { return document.querySelector("#movie_player"); }
  function bar() { return document.querySelector("ytmusic-player-bar"); }
  function clickIn(sel) { var b = bar(); var el = b && b.querySelector(sel); if (el) { el.click(); return true; } return false; }

  function navigate(endpoint) {
    var app = document.querySelector("ytmusic-app");
    if (!app) throw new Error("YouTube Music ist noch nicht geladen");
    var e = {}; for (var k in endpoint) if (k !== "pageType") e[k] = endpoint[k];
    app.dispatchEvent(new CustomEvent("yt-navigate", { detail: { endpoint: e }, bubbles: true, composed: true }));
  }
  // Neuen Titel starten und dafür sorgen, dass er auch wirklich spielt: YouTube Music lädt ihn manchmal nur
  // (pausiert/„cued“), besonders im Hintergrund. Bis zu 10 s nachhelfen, bis der Player läuft.
  var playWatch = null;
  function play(endpoint) {
    if (!endpoint) throw new Error("Nichts zum Abspielen");
    var p0 = player();
    var before = (p0 && p0.getVideoData && p0.getVideoData().video_id) || "";
    var w = endpoint.watchEndpoint || endpoint.watchPlaylistEndpoint || {};
    var target = w.videoId || "";
    navigate(endpoint);
    if (playWatch) clearInterval(playWatch);
    var t0 = Date.now(), kicked = 0;
    playWatch = setInterval(function () {
      var p = player(); if (!p || !p.getVideoData) return;
      var vid = p.getVideoData().video_id || "";
      var arrived = target ? vid === target : (vid && vid !== before);
      var stt = p.getPlayerState ? p.getPlayerState() : -1;
      if (arrived && stt === 1) { clearInterval(playWatch); playWatch = null; return; }
      // geladen, aber nicht gestartet (-1 = unbegonnen, 2 = pausiert, 5 = bereit) -> abspielen
      if (arrived && (stt === -1 || stt === 2 || stt === 5) && Date.now() - t0 > 700) {
        if (kicked < 6) { kicked++; p.playVideo(); }
      }
      var waited = Date.now() - t0;
      // Rückfallebene: Navigation hat nicht gegriffen -> Seite direkt öffnen
      if (!arrived && waited > 6000 && waited < 6500 && (w.videoId || w.playlistId) && vid === before) {
        var q = [];
        if (w.videoId) q.push("v=" + encodeURIComponent(w.videoId));
        if (w.playlistId) q.push("list=" + encodeURIComponent(w.playlistId));
        location.href = "/watch?" + q.join("&");
      }
      if (waited > 10000) { clearInterval(playWatch); playWatch = null; }
    }, 300);
    return true;
  }
  function queueEls() { return Array.prototype.slice.call(document.querySelectorAll("ytmusic-player-queue #contents > ytmusic-player-queue-item, ytmusic-player-queue #contents > ytmusic-playlist-panel-video-wrapper-renderer ytmusic-player-queue-item")); }
  function queue() {
    return queueEls().map(function (el, i) {
      var d = el.data || {};
      return { i: i, t: txt(d.title), s: txt(d.shortBylineText || d.longBylineText), img: bigThumb(d.thumbnail), len: txt(d.lengthText), sel: el.hasAttribute("selected") || !!d.selected };
    });
  }
  function playQueue(i) {
    var el = queueEls()[i];
    if (!el) throw new Error("Titel nicht mehr in der Warteschlange");
    var btn = el.querySelector("ytmusic-play-button-renderer") || el.querySelector(".song-info") || el;
    btn.click();
    var t0 = Date.now(), iv = setInterval(function () {
      var p = player(); if (!p) return;
      var stt = p.getPlayerState();
      if (stt === 1 || Date.now() - t0 > 6000) { clearInterval(iv); return; }
      if ((stt === 2 || stt === 5) && Date.now() - t0 > 1000) p.playVideo();
    }, 400);
    return true;
  }
  function seek(sec) { var p = player(); if (p && p.seekTo) p.seekTo(Math.max(0, Number(sec) || 0), true); return true; }
  // Lautstärke über den Regler der Seite: YouTube Music rechnet ihn selbst in eine Kurve um und merkt ihn sich
  function volSlider() { return document.querySelector("ytmusic-player-bar #volume-slider"); }
  function setVolume(v) {
    v = Math.max(0, Math.min(100, Math.round(Number(v) || 0)));
    var p = player(); if (!p) return false;
    var sl = volSlider();
    if (sl) {
      sl.value = v;
      sl.dispatchEvent(new CustomEvent("value-change", { bubbles: true }));
      sl.dispatchEvent(new Event("change", { bubbles: true }));
    } else p.setVolume(v);
    if (v > 0 && p.isMuted && p.isMuted()) p.unMute();
    return true;
  }
  function like(kind) {
    var lb = document.querySelector("ytmusic-player-bar ytmusic-like-button-renderer");
    if (!lb) return false;
    var btn = lb.querySelector(kind === "dislike" ? "#button-shape-dislike button, #button-shape-dislike" : "#button-shape-like button, #button-shape-like");
    if (btn) { btn.click(); return true; }
    return false;
  }

  // ------------------------------------------------------------ Qualität
  function applyQuality() {
    try {
      var want = cfg.quality === "low" ? "AUDIO_QUALITY_LOW" : cfg.quality === "medium" ? "AUDIO_QUALITY_MEDIUM" : "AUDIO_QUALITY_HIGH";
      if (window.ytcfg && window.ytcfg.get("AUDIO_QUALITY") !== want) window.ytcfg.set("AUDIO_QUALITY", want);
      var p = player();
      // Videos (Musikvideo-Modus) in höchster bzw. niedriger Auflösung
      if (p && p.getAvailableQualityLevels) {
        var lv = p.getAvailableQualityLevels() || [];
        var target = cfg.quality === "low" ? lv[lv.length - 2] : lv[0];
        if (target && target !== "auto" && p.getPlaybackQuality && p.getPlaybackQuality() !== target && p.setPlaybackQualityRange) p.setPlaybackQualityRange(target, target);
      }
    } catch (e) { }
  }
  function codecInfo() {
    try {
      var s = player().getStatsForNerds();
      var m = /(\w[\w.]*) \((\d+)\)\s*$/.exec(String(s.codecs || "").split("/").pop().trim());
      if (!m) return "";
      var itag = Number(m[2]);
      var kb = { 139: 48, 140: 128, 141: 256, 171: 128, 249: 50, 250: 70, 251: 160, 599: 30, 600: 35, 774: 256 }[itag];
      return (m[1] === "mp4a.40.2" || m[1] === "mp4a" ? "AAC" : m[1].replace(/^opus$/, "Opus")) + (kb ? " " + kb + " kbit/s" : "") + " (itag " + itag + ")";
    } catch (e) { return ""; }
  }

  // ------------------------------------------------------------ Status
  var lastJson = "", lastVid = "";
  function state() {
    var p = player(), b = bar(), md = navigator.mediaSession && navigator.mediaSession.metadata;
    var vd = p && p.getVideoData ? p.getVideoData() : {};
    var st = p && p.getPlayerState ? p.getPlayerState() : -1;
    var art = "";
    if (md && md.artwork && md.artwork.length) art = md.artwork[md.artwork.length - 1].src;
    var lb = document.querySelector("ytmusic-player-bar ytmusic-like-button-renderer");
    var shuffleEl = b && b.querySelector(".shuffle");
    return {
      ready: !!(p && window.ytcfg && yc("INNERTUBE_CONTEXT")),
      logged: !!yc("LOGGED_IN"), premium: !!yc("IS_SUBSCRIBER"),
      vid: vd.video_id || "", t: (md && md.title) || vd.title || "", a: (md && md.artist) || vd.author || "", al: (md && md.album) || "",
      img: art, playing: st === 1 || st === 3, buffering: st === 3, ended: st === 0,
      pos: p && p.getCurrentTime ? Math.round(p.getCurrentTime() * 10) / 10 : 0, dur: p && p.getDuration ? Math.round(p.getDuration()) : 0,
      vol: volSlider() ? Number(volSlider().value) : (p && p.getVolume ? p.getVolume() : 100), muted: !!(p && p.isMuted && p.isMuted()),
      like: lb ? lb.getAttribute("like-status") || "INDIFFERENT" : "INDIFFERENT",
      repeat: b ? (b.getAttribute("repeat-mode") || b.repeatMode || "NONE") : "NONE",
      shuffle: !!(shuffleEl && (shuffleEl.classList.contains("style-default-active") || shuffleEl.getAttribute("aria-pressed") === "true")),
      codec: codecInfo(), aq: yc("AUDIO_QUALITY") || "", url: location.pathname
    };
  }
  // "Noch da?"-Nachfrage von YouTube verhindern: Aktivität melden und den Dialog ggf. bestätigen
  function keepAlive() {
    try { window._lact = Date.now(); } catch (e) { }
    var d = document.querySelector("ytmusic-you-there-renderer");
    if (d && d.offsetParent !== null) {
      var b = d.querySelector("button, yt-button-renderer, #button");
      if (b) b.click();
    }
  }
  function tick() {
    keepAlive();
    applyQuality();
    var s = state();
    if (s.vid !== lastVid) { lastVid = s.vid; setTimeout(applyQuality, 1500); }
    var j = JSON.stringify(s);
    if (j !== lastJson) { lastJson = j; post({ type: "state", state: s }); }
  }

  // ------------------------------------------------------------ Aufrufe der Toolsuite
  var calls = {
    config: function (a) { Object.assign(cfg, a || {}); applyQuality(); return true; },
    state: function () { return state(); },
    browse: async function (a) {
      var body = { browseId: a.browseId }; if (a.params) body.params = a.params;
      return parsePage(await api("browse", body), a.browseId);
    },
    cont: async function (a) {
      var j = await api("browse", { continuation: a.token });
      return parsePage(j);
    },
    search: async function (a) {
      var body = { query: a.query }; if (a.params) body.params = a.params;
      return parsePage(await api("search", body));
    },
    suggest: async function (a) {
      var j = await api("music/get_search_suggestions", { input: a.query });
      var out = [];
      (function walk(x) {
        if (!x || typeof x !== "object") return;
        if (x.searchSuggestionRenderer) { var s = txt(x.searchSuggestionRenderer.suggestion); if (s) out.push(s); return; }
        for (var k in x) walk(x[k]);
      })(j);
      return out.slice(0, 8);
    },
    play: function (a) { return play(a.endpoint); },
    queue: function () { return queue(); },
    playQueue: function (a) { return playQueue(a.index); },
    cmd: function (a) {
      var p = player(); if (!p) throw new Error("Player noch nicht bereit");
      switch (a.name) {
        case "playPause": if (p.getPlayerState() === 1 || p.getPlayerState() === 3) p.pauseVideo(); else p.playVideo(); return true;
        case "play": p.playVideo(); return true;
        case "pause": p.pauseVideo(); return true;
        case "next": return clickIn(".next-button") || (p.nextVideo(), true);
        case "previous": return clickIn(".previous-button") || (p.previousVideo(), true);
        case "seek": return seek(a.value);
        case "volume": return setVolume(a.value);
        case "mute": if (p.isMuted()) p.unMute(); else p.mute(); return true;
        case "shuffle": return clickIn(".shuffle");
        case "repeat": return clickIn(".repeat");
        case "like": return like("like");
        case "dislike": return like("dislike");
      }
      throw new Error("Unbekannter Befehl " + a.name);
    }
  };

  window.__asc = {
    call: function (id, name, args) {
      Promise.resolve().then(function () {
        if (!calls[name]) throw new Error("Unbekannt: " + name);
        return calls[name](args || {});
      }).then(function (r) { post({ type: "reply", id: id, ok: true, data: r }); },
              function (e) { post({ type: "reply", id: id, ok: false, error: String(e && e.message || e) }); });
      return id;
    },
    _parsePage: parsePage, _state: state
  };
  setInterval(tick, 500);
  post({ type: "hello" });
})();
