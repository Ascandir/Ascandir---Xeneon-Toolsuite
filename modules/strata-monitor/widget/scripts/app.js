/* Strata Monitor (Ascandir) – iCUE-Widget für die Xeneon Edge.
 * Spricht mit dem Modul „Strata Monitor“ der Ascandir Xeneon Toolsuite (localhost:47810).
 * Das Modul holt die Zahlen von Strata (localhost:8080), OpenCode (localhost:4096) und dem Control-Center (localhost:4100). */
(function () {
  "use strict";

  var PORT = 47810;
  var BASE = (location.protocol === "http:" && location.port === String(PORT)) ? location.origin : "http://localhost:" + PORT;

  var settings = { accentColor: "#34d399", bgOpacity: 94, uiScale: 100 };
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
    return m ? [parseInt(m[1], 16), parseInt(m[2], 16), parseInt(m[3], 16)] : [52, 211, 153];
  }

  function layout() {
    var w = innerWidth, h = innerHeight;
    var size = h < 470 ? "s" : (w >= 1100 ? "l" : "m");
    if (document.body.dataset.size !== size) document.body.dataset.size = size;
    var base = size === "s" ? Math.min(h / 310 * 15, w / 530 * 15) : Math.min(h / 610 * 18, (size === "l" ? w / 980 : w / 500) * 18);
    base = Math.max(14, Math.min(base, 24));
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

  // ------------------------------------------------------------ Helfer
  function cell(label, value) {
    return '<div class="cell"><span class="label">' + esc(label) + "</span><b>" + esc(value) + "</b></div>";
  }

  function fact(label, value) {
    return '<div class="fact"><span class="label">' + esc(label) + "</span> <b>" + esc(value) + "</b></div>";
  }

  function bars(values) {
    var v = values.slice(-24);
    if (!v.length) return "";
    var max = 10;
    for (var i = 0; i < v.length; i++) max = Math.max(max, Number(v[i]) || 0);
    max *= 1.15;
    var out = "";
    for (var j = 0; j < v.length; j++) {
      var p = Math.max(6, (Number(v[j]) || 0) / max * 100);
      var cls = j === v.length - 1 ? " last" : (p > 70 ? " hot" : "");
      out += '<i style="height:' + p.toFixed(0) + '%' + cls + '"></i>';
    }
    return out;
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

  // ------------------------------------------------------------ Knopf
  function renderButton(s) {
    var b = $("cmd");
    var confirm = S.confirmUntil > Date.now();
    var text = confirm ? "■ Wirklich beenden? Nochmals tippen" :
      s.stopping ? "Strata wird beendet …" :
      s.starting ? "Strata startet …" :
      s.up ? "■ Strata beenden" : "▶ Strata starten";
    b.textContent = text;
    b.className = "btn " + (!s.up ? "primary" : "danger") + (s.starting || s.stopping ? " wait" : "");
    b.disabled = !S.online || s.starting || s.stopping || confirm;
    b.onclick = function () {
      if (!s.up) { send("start"); return; }
      if (s.busy && !confirm) { S.confirmUntil = Date.now() + 6000; render(); return; }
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
      $("phase").textContent = "–";
      $("dot").className = "dot off";
      $("model").textContent = "–";
      $("big").textContent = "–";
      $("bars").innerHTML = "";
      $("grid").innerHTML = "";
      $("facts").innerHTML = "";
      var b = $("cmd");
      b.textContent = "Toolsuite nicht erreichbar";
      b.className = "btn wait";
      b.disabled = true;
      b.onclick = null;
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

    $("phase").textContent = phase;
    $("dot").className = "dot " + (busy ? "busy" : (st.up ? "ok" : "off"));
    $("model").textContent = ctrl.model ? ((ctrl.family ? ctrl.family + " " : "") + ctrl.model) : (st.model || "kein Modell");
    $("big").textContent = busy ? dec(tps, 1) : "0";
    $("bars").innerHTML = bars(d.spark || []);

    $("grid").innerHTML = cell("geschrieben", num(st.generated) + (st.max_tokens ? " / " + num(st.max_tokens) : "")) +
      cell("Ø Tempo", st.tok_s_mean ? dec(st.tok_s_mean, 1) + " T/s" : "–") +
      cell("Prompt", num(st.prompt_tokens)) +
      cell("Dauer", st.elapsed_s ? dec(st.elapsed_s, 0) + " s" : "–");

    var lines = "";
    if (cfg.session && sess.found) {
      lines += fact("Sitzung", num(sess.output) + " Ausgabe · " + num(sess.input) + " Eingabe · " + num(sess.reasoning) + " Gedanken");
    }
    lines += fact("Gesamt", num(tot.output_tokens) + " Token · " + num(tot.requests) + " Anfragen · " + num(tot.hit_pct) + "% Trefferquote");
    if (cfg.hardware && hard.gpu_name) {
      lines += fact("Hardware", hard.gpu_util + "% GPU · " + hard.gpu_temp + " °C · RAM " + num(hard.ram_used_gib) + "/" + num(hard.ram_total_gib) + " GiB");
    }
    $("facts").innerHTML = lines;

    renderButton({ up: st.up, busy: busy, starting: ctrl.starting, stopping: ctrl.stopping });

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
