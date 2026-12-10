/* Ascandir Kalender: iCalendar (.ics) lesen und Serientermine auflösen */
(function (root) {
  "use strict";

  var DAY = 86400000;
  var WD = { SU: 0, MO: 1, TU: 2, WE: 3, TH: 4, FR: 5, SA: 6 };

  // ---------- Zeitzonen ----------
  var fmtCache = {};
  function tzFormatter(tz) {
    if (!(tz in fmtCache)) {
      try {
        fmtCache[tz] = new Intl.DateTimeFormat("en-US", {
          timeZone: tz, hourCycle: "h23",
          year: "numeric", month: "numeric", day: "numeric",
          hour: "numeric", minute: "numeric", second: "numeric"
        });
      } catch (e) { fmtCache[tz] = null; }
    }
    return fmtCache[tz];
  }
  function tzOffset(ts, tz) {
    var f = tzFormatter(tz);
    if (!f) return null;
    var p = {};
    f.formatToParts(new Date(ts)).forEach(function (x) { p[x.type] = +x.value; });
    var asUtc = Date.UTC(p.year, p.month - 1, p.day, p.hour % 24, p.minute, p.second);
    return asUtc - Math.floor(ts / 1000) * 1000;
  }
  // "Wanduhrzeit" (als UTC-Zahl kodiert) -> echter Zeitpunkt
  function wallToEpoch(wall, mode, tz) {
    var d = new Date(wall);
    if (mode === "utc") return wall;
    if (mode === "tz" && tzFormatter(tz)) {
      var off = tzOffset(wall, tz), t = wall - off;
      var off2 = tzOffset(t, tz);
      if (off2 !== off) t = wall - off2;
      return t;
    }
    // ganztägig oder "floating": lokale Zeit des PCs
    return new Date(d.getUTCFullYear(), d.getUTCMonth(), d.getUTCDate(),
      d.getUTCHours(), d.getUTCMinutes(), d.getUTCSeconds()).getTime();
  }

  // ---------- Einlesen ----------
  function unescapeText(s) {
    return s.replace(/\\([nN]|\\|;|,)/g, function (_, c) { return c === "n" || c === "N" ? "\n" : c; });
  }

  function parseLine(line) {
    var inQ = false, i, colon = -1;
    for (i = 0; i < line.length; i++) {
      var c = line[i];
      if (c === '"') inQ = !inQ;
      else if (c === ":" && !inQ) { colon = i; break; }
    }
    if (colon < 0) return null;
    var head = line.slice(0, colon).split(";");
    var params = {};
    head.slice(1).forEach(function (p) {
      var eq = p.indexOf("=");
      if (eq > 0) params[p.slice(0, eq).toUpperCase()] = p.slice(eq + 1).replace(/^"|"$/g, "");
    });
    return { name: head[0].toUpperCase(), params: params, value: line.slice(colon + 1) };
  }

  // Wert wie 20261209T190000Z / 20261209 -> {wall, mode, tz, allDay}
  function parseDate(prop, defaultTz) {
    if (!prop) return null;
    var v = prop.value.trim(), m;
    var tz = prop.params.TZID;
    if ((m = /^(\d{4})(\d{2})(\d{2})$/.exec(v)) || prop.params.VALUE === "DATE") {
      m = m || /^(\d{4})(\d{2})(\d{2})/.exec(v);
      if (!m) return null;
      return { wall: Date.UTC(+m[1], +m[2] - 1, +m[3]), mode: "local", allDay: true };
    }
    m = /^(\d{4})(\d{2})(\d{2})T(\d{2})(\d{2})(\d{2})?(Z)?$/.exec(v);
    if (!m) return null;
    var wall = Date.UTC(+m[1], +m[2] - 1, +m[3], +m[4], +m[5], +(m[6] || 0));
    if (m[7]) return { wall: wall, mode: "utc", allDay: false };
    if (tz) return { wall: wall, mode: "tz", tz: tz, allDay: false };
    if (defaultTz) return { wall: wall, mode: "tz", tz: defaultTz, allDay: false };
    return { wall: wall, mode: "local", allDay: false };
  }
  function epochOf(d) { return wallToEpoch(d.wall, d.mode, d.tz); }

  function parseDuration(v) {
    var m = /^([+-])?P(?:(\d+)W)?(?:(\d+)D)?(?:T(?:(\d+)H)?(?:(\d+)M)?(?:(\d+)S)?)?$/.exec((v || "").trim());
    if (!m) return null;
    var ms = (+(m[2] || 0) * 7 + +(m[3] || 0)) * DAY + (+(m[4] || 0) * 3600 + +(m[5] || 0) * 60 + +(m[6] || 0)) * 1000;
    return m[1] === "-" ? -ms : ms;
  }

  function parseRRule(v) {
    var r = {};
    v.split(";").forEach(function (part) {
      var kv = part.split("=");
      if (kv.length === 2) r[kv[0].toUpperCase()] = kv[1];
    });
    var out = {
      freq: r.FREQ, interval: Math.max(1, +(r.INTERVAL || 1)),
      count: r.COUNT ? +r.COUNT : null, untilRaw: r.UNTIL || null,
      wkst: WD[r.WKST] !== undefined ? WD[r.WKST] : 1,
      byday: null, bymonthday: null, bymonth: null, bysetpos: null
    };
    if (r.BYDAY) out.byday = r.BYDAY.split(",").map(function (s) {
      var m = /^([+-]?\d+)?(SU|MO|TU|WE|TH|FR|SA)$/.exec(s.trim());
      return m ? { n: m[1] ? +m[1] : 0, wd: WD[m[2]] } : null;
    }).filter(Boolean);
    if (r.BYMONTHDAY) out.bymonthday = r.BYMONTHDAY.split(",").map(Number);
    if (r.BYMONTH) out.bymonth = r.BYMONTH.split(",").map(Number);
    if (r.BYSETPOS) out.bysetpos = r.BYSETPOS.split(",").map(Number);
    return out;
  }

  function parse(text) {
    text = String(text || "").replace(/\r\n?/g, "\n").replace(/\n[ \t]/g, "");
    var lines = text.split("\n");
    var calName = "", calTz = null, events = [], cur = null, depth = [];
    lines.forEach(function (raw) {
      if (!raw) return;
      var p = parseLine(raw);
      if (!p) return;
      if (p.name === "BEGIN") {
        depth.push(p.value.toUpperCase());
        if (p.value.toUpperCase() === "VEVENT") cur = { props: {}, exdates: [], rdates: [] };
        return;
      }
      if (p.name === "END") {
        var what = depth.pop();
        if (what === "VEVENT" && cur) { events.push(cur); cur = null; }
        return;
      }
      if (!cur) {
        if (depth.length === 1) {
          if (p.name === "X-WR-CALNAME") calName = unescapeText(p.value);
          if (p.name === "X-WR-TIMEZONE") calTz = p.value.trim();
        }
        return;
      }
      if (depth[depth.length - 1] !== "VEVENT") return; // z. B. VALARM
      if (p.name === "EXDATE") cur.exdates.push(p);
      else if (p.name === "RDATE") cur.rdates.push(p);
      else cur.props[p.name] = p;
    });
    return { name: calName, tz: calTz, events: events };
  }

  // ---------- Serien ----------
  function wallParts(w) {
    var d = new Date(w);
    return { y: d.getUTCFullYear(), m: d.getUTCMonth(), d: d.getUTCDate(), wd: d.getUTCDay(),
      t: w - Date.UTC(d.getUTCFullYear(), d.getUTCMonth(), d.getUTCDate()) };
  }
  function daysInMonth(y, m) { return new Date(Date.UTC(y, m + 1, 0)).getUTCDate(); }

  function monthCandidates(y, m, rule, startDay) {
    var dim = daysInMonth(y, m), days = [], i;
    if (rule.byday && rule.byday.length) {
      rule.byday.forEach(function (b) {
        var list = [];
        for (i = 1; i <= dim; i++) if (new Date(Date.UTC(y, m, i)).getUTCDay() === b.wd) list.push(i);
        if (b.n > 0) { if (list[b.n - 1]) days.push(list[b.n - 1]); }
        else if (b.n < 0) { if (list[list.length + b.n] !== undefined) days.push(list[list.length + b.n]); }
        else days = days.concat(list);
      });
      if (rule.bymonthday) {
        var md = rule.bymonthday.map(function (x) { return x < 0 ? dim + x + 1 : x; });
        days = days.filter(function (x) { return md.indexOf(x) >= 0; });
      }
    } else if (rule.bymonthday) {
      rule.bymonthday.forEach(function (x) {
        var dd = x < 0 ? dim + x + 1 : x;
        if (dd >= 1 && dd <= dim) days.push(dd);
      });
    } else if (startDay <= dim) {
      days.push(startDay);
    }
    days = days.filter(function (x, idx) { return days.indexOf(x) === idx; }).sort(function (a, b) { return a - b; });
    if (rule.bysetpos) {
      var picked = [];
      rule.bysetpos.forEach(function (p) {
        var v = p > 0 ? days[p - 1] : days[days.length + p];
        if (v !== undefined && picked.indexOf(v) < 0) picked.push(v);
      });
      days = picked.sort(function (a, b) { return a - b; });
    }
    return days;
  }

  // liefert Wanduhrzeiten der Vorkommen (inkl. erstem) bis rangeEnd
  function expandRule(start, rule, rangeEndEpoch) {
    var out = [];
    var sp = wallParts(start.wall);
    var untilEpoch = null;
    if (rule.untilRaw) {
      var u = parseDate({ value: rule.untilRaw, params: {} }, null);
      if (u) untilEpoch = u.allDay ? epochOf(u) + DAY - 1 : epochOf(u);
    }
    var produced = 0, k, guard = 0;
    function push(wall) {
      if (wall < start.wall) return true;
      var ep = wallToEpoch(wall, start.mode, start.tz);
      if (untilEpoch !== null && ep > untilEpoch) return false;
      if (rule.count !== null && produced >= rule.count) return false;
      produced++;
      if (ep > rangeEndEpoch) return false;
      out.push(wall);
      return true;
    }
    function filterCommon(y, m, d) {
      if (rule.bymonth && rule.bymonth.indexOf(m + 1) < 0) return false;
      return true;
    }
    for (k = 0; guard < 40000; k++, guard++) {
      var cands = [], i;
      if (rule.freq === "DAILY") {
        var w = start.wall + k * rule.interval * DAY;
        var p = wallParts(w);
        var ok = filterCommon(p.y, p.m, p.d);
        if (ok && rule.byday) ok = rule.byday.some(function (b) { return b.wd === p.wd; });
        if (ok && rule.bymonthday) {
          var dim0 = daysInMonth(p.y, p.m);
          ok = rule.bymonthday.some(function (x) { return (x < 0 ? dim0 + x + 1 : x) === p.d; });
        }
        if (ok) cands.push(w);
      } else if (rule.freq === "WEEKLY") {
        var dayStart = start.wall - sp.t;
        var back = (sp.wd - rule.wkst + 7) % 7;
        var weekStart = dayStart - back * DAY + k * rule.interval * 7 * DAY;
        var wds = rule.byday && rule.byday.length ? rule.byday.map(function (b) { return b.wd; }) : [sp.wd];
        for (i = 0; i < 7; i++) {
          var dw = weekStart + i * DAY;
          var pw = wallParts(dw);
          if (wds.indexOf(pw.wd) >= 0 && filterCommon(pw.y, pw.m, pw.d)) cands.push(dw + sp.t);
        }
      } else if (rule.freq === "MONTHLY") {
        var mi = sp.m + k * rule.interval;
        var y = sp.y + Math.floor(mi / 12), mm = ((mi % 12) + 12) % 12;
        if (filterCommon(y, mm, 1)) {
          monthCandidates(y, mm, rule, sp.d).forEach(function (dd) { cands.push(Date.UTC(y, mm, dd) + sp.t); });
        }
      } else if (rule.freq === "YEARLY") {
        var yy = sp.y + k * rule.interval;
        var months = rule.bymonth || [sp.m + 1];
        var sub = { byday: rule.byday, bymonthday: rule.bymonthday, bysetpos: null };
        if (!rule.byday && !rule.bymonthday) sub.bymonthday = [sp.d];
        months.forEach(function (mo) {
          monthCandidates(yy, mo - 1, sub, sp.d).forEach(function (dd) { cands.push(Date.UTC(yy, mo - 1, dd) + sp.t); });
        });
        cands.sort(function (a, b) { return a - b; });
      } else {
        out.push(start.wall);
        break;
      }
      var cont = true;
      for (i = 0; i < cands.length && cont; i++) cont = push(cands[i]);
      if (!cont) break;
      // Sicherheitsnetz: weit über das Ende hinaus ohne Treffer
      var probe = rule.freq === "DAILY" ? start.wall + k * rule.interval * DAY :
        rule.freq === "WEEKLY" ? start.wall + k * rule.interval * 7 * DAY :
        rule.freq === "MONTHLY" ? Date.UTC(sp.y, sp.m + k * rule.interval, 1) :
        Date.UTC(sp.y + k * rule.interval, 0, 1);
      if (wallToEpoch(probe, start.mode, start.tz) > rangeEndEpoch + 2 * DAY) break;
    }
    return out;
  }

  // ---------- Termine im Zeitraum ----------
  function occurrences(cal, fromEpoch, toEpoch) {
    var res = [];
    var overrides = {}; // uid -> { recurrenceEpoch: true }
    var masters = [];
    cal.events.forEach(function (ev) {
      var P = ev.props;
      if (P.STATUS && /CANCELLED/i.test(P.STATUS.value)) {
        if (P["RECURRENCE-ID"]) {
          var rid0 = parseDate(P["RECURRENCE-ID"], cal.tz);
          if (rid0) (overrides[(P.UID || {}).value] = overrides[(P.UID || {}).value] || {})[epochOf(rid0)] = true;
        }
        return;
      }
      var start = parseDate(P.DTSTART, cal.tz);
      if (!start) return;
      var end = parseDate(P.DTEND, cal.tz);
      var durWall;
      if (end) durWall = end.wall - start.wall;
      else if (P.DURATION) durWall = parseDuration(P.DURATION.value) || 0;
      else durWall = start.allDay ? DAY : 0;
      if (end && end.mode !== start.mode && !start.allDay) durWall = epochOf(end) - epochOf(start);
      var base = {
        uid: (P.UID || {}).value || Math.random().toString(36),
        title: P.SUMMARY ? unescapeText(P.SUMMARY.value).trim() : "(ohne Titel)",
        location: P.LOCATION ? unescapeText(P.LOCATION.value).trim() : "",
        description: P.DESCRIPTION ? unescapeText(P.DESCRIPTION.value).trim() : "",
        allDay: start.allDay
      };
      if (P["RECURRENCE-ID"]) {
        var rid = parseDate(P["RECURRENCE-ID"], cal.tz);
        if (rid) (overrides[base.uid] = overrides[base.uid] || {})[epochOf(rid)] = true;
        addInstance(res, base, start, start.wall, durWall, fromEpoch, toEpoch);
        return;
      }
      masters.push({ base: base, start: start, durWall: durWall, ev: ev });
    });

    masters.forEach(function (mst) {
      var P = mst.ev.props, walls;
      if (P.RRULE) {
        walls = expandRule(mst.start, parseRRule(P.RRULE.value), toEpoch);
      } else {
        walls = [mst.start.wall];
      }
      mst.ev.rdates.forEach(function (rp) {
        rp.value.split(",").forEach(function (v) {
          var d = parseDate({ value: v, params: rp.params }, cal.tz);
          if (d) walls.push(d.mode === mst.start.mode ? d.wall : mst.start.wall + (epochOf(d) - epochOf(mst.start)));
        });
      });
      var ex = {};
      mst.ev.exdates.forEach(function (xp) {
        xp.value.split(",").forEach(function (v) {
          var d = parseDate({ value: v, params: xp.params }, cal.tz);
          if (!d) return;
          if (mst.start.allDay || d.allDay) ex["D" + new Date(d.wall).toISOString().slice(0, 10)] = true;
          else ex[epochOf(d)] = true;
        });
      });
      var ov = overrides[mst.base.uid] || {};
      walls.forEach(function (w) {
        var ep = wallToEpoch(w, mst.start.mode, mst.start.tz);
        if (ex[ep] || ov[ep]) return;
        if (ex["D" + new Date(w).toISOString().slice(0, 10)]) return;
        addInstance(res, mst.base, mst.start, w, mst.durWall, fromEpoch, toEpoch);
      });
    });
    res.sort(function (a, b) { return a.start - b.start || (b.allDay - a.allDay) || a.title.localeCompare(b.title); });
    return res;
  }

  function addInstance(res, base, start, wall, durWall, fromEpoch, toEpoch) {
    var s = wallToEpoch(wall, start.mode, start.tz);
    var e = wallToEpoch(wall + durWall, start.mode, start.tz);
    if (e <= s) e = s + (start.allDay ? DAY : 0);
    if (e <= fromEpoch && !(e === s && s >= fromEpoch)) return;
    if (s > toEpoch) return;
    res.push({
      uid: base.uid, title: base.title, location: base.location, description: base.description,
      allDay: base.allDay, start: s, end: e
    });
  }

  root.XICS = { parse: parse, occurrences: occurrences, _expandRule: expandRule, _parseRRule: parseRRule, _parseDate: parseDate };
})(typeof window !== "undefined" ? window : globalThis);
