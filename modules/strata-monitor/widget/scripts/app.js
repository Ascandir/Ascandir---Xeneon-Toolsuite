/* Strata Monitor (Ascandir) – iCUE-Widget für die Xeneon Edge.
 * Spricht mit dem Modul „Strata Monitor“ der Ascandir Xeneon Toolsuite (localhost:47810).
 * Das Modul holt die Zahlen von Strata (localhost:8080) und OpenCode (localhost:4096). */
(function () {
  "use strict";

  var PORT = 47810;
  var BASE = (location.protocol === "http:" && location.port === String(PORT)) ? location.origin : "http://localhost:" + PORT;

  var settings = { accentColor: "#7c5cff", bgOpacity: 94, uiScale: 100 };
  var S = { data: null, rev: 0, online: false, fails: 0, started: false };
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
  function api(path) {
    var ctrl = typeof AbortController !== "undefined" ? new AbortController() : null;
    var to = setTimeout(function () { if (ctrl) ctrl.abort(); }, 26000);
    var opt = { cache: "no-store" };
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
    return m ? [parseInt(m[1], 16), parseInt(m[2], 16), parseInt(m[3], 16)] : [124, 92, 255];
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

  function card(label, value, extra, cls) {
    return '<div class="card' + (cls ? " " + cls : "") + '"><span class="lbl">' + esc(label) + '</span><b>' + esc(value) + "</b>" +
      (extra ? '<small>' + esc(extra) + "</small>" : "") + "</div>";
  }

  function sparkline(values) {
    var n = values.length;
    if (!n) return "";
    var max = 0;
    for (var i = 0; i < n; i++) max = Math.max(max, Number(values[i]) || 0);
    if (max <= 0) max = 1;
    var pts = [];
    for (var j = 0; j < n; j++) {
      var x = (j / (n - 1 || 1)) * 100;
      var y = 38 - (Number(values[j]) || 0) / max * 34;
      pts.push(x.toFixed(2) + "," + y.toFixed(2));
    }
    var last = Number(values[n - 1]) || 0;
    var lx = 100, ly = 38 - last / max * 34;
    return '<svg class="spark" viewBox="0 0 100 42" preserveAspectRatio="none">' +
      '<polyline points="' + pts.join(" ") + '" fill="none" stroke="var(--accent)" stroke-width="1.6" stroke-linejoin="round" stroke-linecap="round"/>' +
      '<circle cx="' + lx.toFixed(2) + '" cy="' + ly.toFixed(2) + '" r="1.8" fill="var(--accent)"/>' + "</svg>";
  }

  function render() {
    var d = S.data;
    var head = $("head"), big = $("big"), cards = $("cards"), sp = $("spark"), ov = $("overlay"), ban = $("banner");

    if (!S.online || !d) {
      head.innerHTML = '<span class="dot off"></span><span>Strata Monitor</span>';
      big.innerHTML = "";
      cards.innerHTML = "";
      sp.innerHTML = "";
      ban.classList.add("hidden");
      ov.classList.remove("hidden");
      ov.innerHTML = '<div class="ov-box"><div class="ov-title">Toolsuite nicht erreichbar</div>' +
        '<p>Läuft die Ascandir Xeneon Toolsuite und ist das Modul „Strata Monitor“ eingeschaltet?</p></div>';
      return;
    }
    ov.classList.add("hidden");
    if (d.error) {
      ban.innerHTML = '<span>' + esc(d.error) + "</span>";
      ban.classList.remove("hidden");
    } else ban.classList.add("hidden");

    var st = d.strata || {}, tot = d.total || {}, sess = d.session || {}, hard = d.hardware || {}, cfg = d.settings || {};
    var state = st.busy ? "läuft" : (st.up ? "bereit" : "Strata offline");
    head.innerHTML = '<span class="dot ' + (st.busy ? "busy" : (st.up ? "ok" : "off")) + '"></span>' +
      '<span class="model">' + esc(st.model || "Strata") + "</span>" +
      '<span class="state">' + esc(state) + (st.queued ? " · " + st.queued + " in der Warteschlange" : "") + "</span>";

    var tps = Number(st.tok_s) || 0;
    big.innerHTML = '<div class="big-num"><b>' + num(tps) + '</b><span>Tokens / Sekunde</span></div>' +
      '<div class="phase">' + esc(st.phase || (st.busy ? "gerade arbeitet Strata" : "wartet")) + "</div>";

    var html = card("Moment", num(tps) + " T/s", st.busy ? num(st.elapsed_s || 0) + " s" : "", "accent");
    if (st.max_tokens) html += card("Kontext", num(st.prompt_tokens) + " Token", num(st.context_pct) + "% vom Fenster");
    html += card("Gesamt", num(tot.output_tokens) + " Token", num(tot.requests) + " Anfragen · " + num(tot.hit_pct) + "% Trefferquote");
    if (cfg.session && sess.found) {
      html += card("Chat-Sitzung", num(sess.output) + " Token", esc(sess.title || "") + " · Eingabe " + num(sess.input) + ", Gedanken " + num(sess.reasoning) + ", Zwischenspeicher " + num(sess.cache_read), "session");
    }
    if (cfg.hardware && hard.gpu_name) {
      html += card("Hardware", hard.gpu_util + "% GPU", esc(hard.gpu_name) + " · " + hard.gpu_temp + " °C · " + num(hard.gpu_power_w) + " W · CPU " + num(hard.cpu_pct) + "% · RAM " + num(hard.ram_used_gib) + "/" + num(hard.ram_total_gib) + " GiB", "hardware");
    }
    cards.innerHTML = html;

    var spark = d.spark || [];
    if (cfg.sparkline && spark.length) {
      sp.innerHTML = '<div class="spark-wrap">' + sparkline(spark) + '<small>Verlauf der letzten ' + spark.length + " Sekunden</small></div>";
    } else sp.innerHTML = "";
  }

  window.addEventListener("resize", layout);

  window.Sm = { applySettings: applySettings };
})();
