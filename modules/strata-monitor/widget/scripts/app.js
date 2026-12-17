/* Strata Monitor (Ascandir) – iCUE-Widget für die Xeneon Edge.
 * Spricht mit dem Modul „Strata Monitor“ der Ascandir Xeneon Toolsuite (localhost:47810).
 * Das Modul holt die Zahlen von Strata (localhost:8080), OpenCode (localhost:4096) und dem Control-Center (localhost:4100). */
(function () {
  "use strict";

  var PORT = 47810;
  var BASE = (location.protocol === "http:" && location.port === String(PORT)) ? location.origin : "http://localhost:" + PORT;

  var settings = { accentColor: "#8b7bff", bgOpacity: 94, uiScale: 100 };
  var S = { data: null, rev: 0, online: false, fails: 0, started: false, confirmUntil: 0, msg: "", msgUntil: 0 };
  var $ = function (id) { return document.getElementById(id); };

  function esc(s) {
    return String(s == null ? "" : s).replace(/[&<>"']/g, function (c) {
      return { "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c];
    });
  }
  function num(n) {
    n = Number(n) || 0;
    return n.toLocaleString("de-DE", { maximumFractionDigits: n < 100 ? 1 : 0 });
  }
  function dec(n, d) {
    n = Number(n) || 0;
    return n.toLocaleString("de-DE", { minimumFractionDigits: d, maximumFractionDigits: d });
  }
  function api(path, body) {
    var ctrl = typeof AbortController !== "undefined" ? new AbortController() : null;
    var to = setTimeout(function () { if (ctrl) ctrl.abort(); }, 26000);
    var opt = { cache: "no-store" };
    if (body !== undefined) {
      opt.method = "POST";
      opt.headers = { "Content-Type": "application/json" };
      opt.body = JSON.stringify(body);
    }
    if (ctrl) opt.signal = ctrl.signal;
    return fetch(BASE + path, opt).then(function (r) { return r.json(); }).then(function (j) {
      clearTimeout(to);
      if (j && j.ok === false) throw new Error(j.error || "Fehler");
      return j;
    }, function (e) {
      clearTimeout(to);
      throw new Error(e && e.name === "AbortError" ? "Zeitüberschreitung" : "Toolsuite nicht erreichbar");
    });
  }

  // ------------------------------------------------------------ Aufbau
  function hexToRgb(h) {
    var m = /^#?([0-9a-f]{2})([0-9a-f]{2})([0-9a-f]{2})/i.exec(String(h || "").trim());
    return m ? [parseInt(m[1], 16), parseInt(m[2], 16), parseInt(m[3], 16)] : [139, 123, 255];
  }

  function layout() {
    var w = innerWidth, h = innerHeight;
    var size = h < 470 ? "s" : (w >= 1100 ? "l" : "m");
    if (document.body.dataset.size !== size) document.body.dataset.size = size;
    var base = size === "s" ? Math.min(h / 344 * 12, w / 600 * 12) : Math.min(h / 696 * 15, (size === "l" ? w / 1100 : w / 640) * 15);
    base = Math.max(9, Math.min(base, 22));
    document.documentElement.style.fontSize = (base * settings.uiScale / 100).toFixed(2) + "px";
  }

  function applySettings(payload) {
    var get = function (name) {
      if (payload && payload[name] !== undefined) return payload[name];
      try { if (typeof window[name] !== "undefined") return window[name]; } catch (e) { }
      return settings[name];
    };
    var op = Number(get("bgOpacity"));
    settings.bgOpacity = isNaN(op) ? 94 : op;
    settings.accentColor = get("accentColor") || settings.accentColor;
    settings.uiScale = Number(get("uiScale")) || 100;
    var rgb = hexToRgb(settings.accentColor);
    document.documentElement.style.setProperty("--bg-alpha", (settings.bgOpacity / 100).toFixed(2));
    document.documentElement.style.setProperty("--accent", settings.accentColor);
    document.documentElement.style.setProperty("--accent-rgb", rgb.join(","));
    layout();
    if (!S.started) { S.started = true; render(); poll(); }
  }

  function poll() {
    api("/api/data?rev=" + S.rev + "&wait=20").then(function (j) {
      S.online = true; S.fails = 0;
      S.rev = j.rev || S.rev;
      S.data = j;
      render();
      setTimeout(poll, 400);
    }, function (e) {
      S.fails++;
      S.online = false;
      render();
      setTimeout(poll, Math.min(10000, 1500 * S.fails));
    });
  }

  // ------------------------------------------------------------ Helpers
  function cell(label, value) {
    return '<div class="cell"><small>' + esc(label) + "</small><b>" + esc(value) + "</b></div>";
  }

  function card(label, value, extra, cls) {
    return '<div class="card' + (cls ? " " + cls : "") + '"><span class="lbl">' + esc(label) + "</span><b>" + esc(value) + "</b>" +
      (extra ? "<small>" + esc(extra) + "</small>" : "") + "</div>";
  }

  function phaseDe(p) {
    if (!p) return "arbeitet";
    var map = [
      ["reading the prompt", "liest den Auftrag"],
      ["writing", "schreibt"],
      ["thinking", "denkt nach"],
      ["generating", "schreibt"],
      ["saving the session", "speichert"]
    ];
    var low = String(p).toLowerCase();
    for (var i = 0; i < map.length; i++) if (low.indexOf(map[i][0]) >= 0) return map[i][1];
    return String(p);
  }

  function sparkline(values) {
    var n = values.length;
    if (!n) return "";
    var max = 10;
    for (var i = 0; i < n; i++) max = Math.max(max, Number(values[i]) || 0);
    max *= 1.15;
    var pts = [];
    for (var j = 0; j < n; j++) {
      var x = (j / (n - 1 || 1)) * 100;
      var y = 40 - (Number(values[j]) || 0) / max * 34;
      pts.push(x.toFixed(2) + "," + y.toFixed(2));
    }
    var last = Number(values[n - 1]) || 0;
    var ly = 40 - last / max * 34;
    var fill = "M0,42 L" + pts.join(" ") + " L100,42 Z";
    return '<svg class="spark" viewBox="0 0 100 44" preserveAspectRatio="none">' +
      '<defs><linearGradient id="sg" x1="0" y1="0" x2="0" y2="1">' +
      '<stop offset="0" stop-color="var(--accent)" stop-opacity="0.45"/>' +
      '<stop offset="1" stop-color="var(--accent2)" stop-opacity="0"/>' +
      "</linearGradient></defs>" +
      '<line x1="0" y1="42.5" x2="100" y2="42.5" stroke="var(--line)" stroke-width="0.6"/>' +
      '<path d="' + fill + '" fill="url(#sg)"/>' +
      '<polyline points="' + pts.join(" ") + '" fill="none" stroke="var(--accent)" stroke-width="1.6" stroke-linejoin="round" stroke-linecap="round"/>' +
      '<circle cx="100" cy="' + ly.toFixed(2) + '" r="1.6" fill="var(--accent)"/>' +
      "</svg>";
  }

  // ------------------------------------------------------------ Knopf
  function cmdLabel(s) {
    if (S.confirmUntil > Date.now()) return "■ Wirklich beenden? Nochmals tippen";
    if (s.stopping) return "Strata wird beendet …";
    if (s.starting) return "Strata startet …";
    if (s.up) return "■ Strata beenden";
    return "▶ Strata starten";
  }

  function renderButton(s) {
    var b = $("cmd");
    var busy = !!s.busy, confirm = S.confirmUntil > Date.now();
    b.textContent = cmdLabel(s);
    b.className = "cmd " + (!s.up ? "start" : "stop") + (s.starting || s.stopping ? " wait" : "");
    b.disabled = !S.online || s.starting || s.stopping || confirm;
    b.onclick = function () {
      if (!s.up) { send("start"); return; }
      if (busy && !confirm) { S.confirmUntil = Date.now() + 6000; render(); return; }
      send("stop");
    };
  }

  function send(action) {
    S.confirmUntil = 0;
    api("/api/cmd", { type: "strata", action: action }).then(function (j) {
      S.msg = j.message || (action === "start" ? "Strata startet" : "Strata wird beendet");
      S.msgUntil = Date.now() + 6000;
      render();
    }, function (e) {
      S.msg = e.message;
      S.msgUntil = Date.now() + 6000;
      render();
    });
  }

  // ------------------------------------------------------------ Anzeige
  function render() {
    var d = S.data;

    if (!S.online || !d) {
      $("chips").innerHTML = "";
      $("meter").innerHTML = '<div class="meter-head"><span>Schreibtempo</span><span class="phase">–</span></div>' +
        '<div class="meter-big"><b>–</b><small>Token/s</small></div>';
      $("grid").innerHTML = "";
      $("spark").innerHTML = "";
      var b = $("cmd");
      b.textContent = "Toolsuite nicht erreichbar";
      b.className = "cmd wait";
      b.disabled = true;
      b.onclick = null;
      $("cards").innerHTML = "";
      $("banner").classList.add("hidden");
      $("overlay").classList.remove("hidden");
      $("overlay").innerHTML = '<div class="ov-box"><div class="ov-title">Toolsuite nicht erreichbar</div>' +
        "<p>Läuft die Ascandir Xeneon Toolsuite und ist das Modul „Strata Monitor“ eingeschaltet?</p></div>";
      return;
    }
    $("overlay").classList.add("hidden");

    var st = d.strata || {}, tot = d.total || {}, sess = d.session || {}, hard = d.hardware || {}, ctrl = d.control || {}, cfg = d.settings || {};
    var busy = !!st.busy;
    var tps = busy && st.tok_s ? Number(st.tok_s) : 0;

    var phase = ctrl.starting ? "startet …" :
      !st.up ? (st.auth ? "kein Zugriff (API-Key)" : "Strata aus") :
      busy ? phaseDe(st.phase) : (st.queued ? st.queued + " wartend" : "bereit");

    var model = ctrl.model ? ((ctrl.family ? ctrl.family + " " : "") + ctrl.model) : (st.model || "kein Modell");

    $("chips").innerHTML = '<span class="chip"><span class="dot ' + (busy ? "busy" : (st.up ? "ok" : "off")) + '"></span>Strata ' +
      esc(st.up ? (busy ? "arbeitet" : "bereit") : "aus") + "</span>" +
      '<span class="chip">' + esc(model) + "</span>";

    $("meter").innerHTML = '<div class="meter-head"><span>Schreibtempo</span><span class="phase ' + (busy ? "busy" : "") + '">' + esc(phase) + "</span></div>" +
      '<div class="meter-big"><b>' + (busy ? dec(tps, 1) : "0") + "</b><small>Token/s</small></div>";

    var sp = d.spark || [];
    if (cfg.sparkline && sp.length) {
      $("spark").innerHTML = '<div class="spark-wrap">' + sparkline(sp) + "<small>Verlauf der letzten " + sp.length + " Sekunden</small></div>";
    } else $("spark").innerHTML = "";

    $("grid").innerHTML = cell("geschrieben", num(st.generated) + (st.max_tokens ? " / " + num(st.max_tokens) : "")) +
      cell("Ø Tempo", st.tok_s_mean ? dec(st.tok_s_mean, 1) + " T/s" : "–") +
      cell("Prompt", num(st.prompt_tokens)) +
      cell("Dauer", st.elapsed_s ? Number(st.elapsed_s).toFixed(0) + " s" : "–");

    renderButton({ up: st.up, busy: busy, starting: ctrl.starting, stopping: ctrl.stopping });

    var html = "";
    if (cfg.session && sess.found) {
      html += card("Chat-Sitzung", num(sess.output) + " Token", esc(sess.title || "") + " · Eingabe " + num(sess.input) + ", Gedanken " + num(sess.reasoning) + ", Cache " + num(sess.cache_read), "session");
    }
    html += card("Gesamt", num(tot.output_tokens) + " Token", num(tot.requests) + " Anfragen · " + num(tot.hit_pct) + "% Trefferquote");
    if (cfg.hardware && hard.gpu_name) {
      html += card("Hardware", hard.gpu_util + "% GPU", esc(hard.gpu_name) + " · " + hard.gpu_temp + " °C · " + num(hard.gpu_power_w) + " W · RAM " + num(hard.ram_used_gib) + "/" + num(hard.ram_total_gib) + " GiB", "hardware");
    }
    $("cards").innerHTML = html;

    var ban = $("banner");
    var text = S.msgUntil > Date.now() ? S.msg : (d.error || "");
    if (text) {
      ban.innerHTML = "<span>" + esc(text) + "</span>";
      ban.classList.remove("hidden");
      ban.classList.toggle("ok", S.msgUntil > Date.now());
    } else {
      ban.classList.add("hidden");
    }
  }

  window.addEventListener("resize", layout);

  window.Sm = { applySettings: applySettings };
})();
