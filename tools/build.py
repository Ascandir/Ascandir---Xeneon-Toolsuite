"""Baut die Ascandir Xeneon Toolsuite samt Modulen und den Update-Feed.

  python3 tools/build.py              baut nach build/ und dist/
  python3 tools/build.py --publish    zusätzlich: neue Versionen nach packages/ legen und modules.json schreiben
  python3 tools/build.py --publish --releases   statt packages/ GitHub-Releases verwenden (braucht gh mit Release-Rechten)

Benötigt: mono-mcs (mcs), nsis (makensis), Python 3 mit Pillow, für --publish die GitHub-CLI (gh).
Das WoW-Modul liegt komplett unter modules/wow-forever/ (Addon, Begleit-App, Widget-Quellen).
Das Widget selbst baut modules/wow-forever/tools/build.py (braucht icuewidget-cli) nach modules/wow-forever/dist/.

Jedes Modul liegt unter modules/<id>/ mit module.json (Name, Version, Beschreibung, Klasse …) und src/*.cs.
Ablage: Standard ist packages/ im Repo (je Modul nur die neueste Version, Toolsuite-Installer zusätzlich unter festem Namen).
Mit --releases: ein GitHub-Release pro Modulversion (Tag <id>-v<version>) und eins pro Toolsuite-Version (Tag toolsuite-v<version>).
Bestehende Versionen werden nie neu hochgeladen (ihre Prüfsumme bleibt so gültig).
modules.json im Hauptzweig ist der Katalog, den die Toolsuite abfragt."""
import argparse, hashlib, json, os, re, shutil, subprocess, sys, zipfile, glob

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
BUILD = os.path.join(ROOT, "build")
DIST = os.path.join(ROOT, "dist")
REPO = "Ascandir/Ascandir---Xeneon-Toolsuite"
SUITE_EXE = "AscandirXeneonToolsuite.exe"

def run(cmd, **kw):
    r = subprocess.run(cmd, capture_output=True, text=True, **kw)
    if r.returncode != 0:
        print(r.stdout[-4000:], r.stderr[-4000:])
        raise SystemExit("Fehlgeschlagen: " + " ".join(cmd[:3]))
    return r.stdout

def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""): h.update(b)
    return h.hexdigest()

def suite_version():
    src = open(os.path.join(ROOT, "suite", "src", "Program.cs"), encoding="utf-8").read()
    return re.search(r'AssemblyInformationalVersion\("([^"]+)"\)', src).group(1)

# ------------------------------------------------------------ Toolsuite

def build_suite():
    os.makedirs(BUILD, exist_ok=True)
    exe = os.path.join(BUILD, SUITE_EXE)
    run(["mcs", "-sdk:4.5", "-target:winexe", "-optimize+", "-out:" + exe, "-win32icon:" + os.path.join(ROOT, "suite", "app.ico"),
         "-r:System.Windows.Forms.dll", "-r:System.Drawing.dll", "-r:System.Web.Extensions.dll", "-r:System.IO.Compression.dll",
         "-r:System.IO.Compression.FileSystem.dll", "-r:System.Core.dll"] + sorted(glob.glob(os.path.join(ROOT, "suite", "src", "*.cs"))))
    with open(exe + ".config", "w", encoding="utf-8") as f:
        f.write('<?xml version="1.0" encoding="utf-8"?>\n<configuration>\n  <startup><supportedRuntime version="v4.0" sku=".NETFramework,Version=v4.8"/></startup>\n'
                '  <runtime><loadFromRemoteSources enabled="true"/></runtime>\n</configuration>\n')
    print("Toolsuite:", os.path.getsize(exe) // 1024, "KB")
    return exe

def build_installer(version):
    os.makedirs(DIST, exist_ok=True)
    run(["makensis", "-V2", "-DVERSION=" + version, os.path.join(ROOT, "suite", "installer.nsi")])
    out = os.path.join(DIST, "AscandirXeneonToolsuite-Setup.exe")
    print("Installer:", os.path.getsize(out) // 1024, "KB")
    return out

# ------------------------------------------------------------ Module

def nuget_fetch(pkg):
    """Lädt ein NuGet-Paket (feste Version) einmal nach build/nuget/<id>.<version>/ und entpackt es."""
    import urllib.request
    d = os.path.join(BUILD, "nuget", "%s.%s" % (pkg["id"], pkg["version"]))
    if os.path.isdir(d) and os.listdir(d): return d
    url = "https://www.nuget.org/api/v2/package/%s/%s" % (pkg["id"], pkg["version"])
    os.makedirs(d, exist_ok=True)
    nupkg = d + ".nupkg"
    for attempt in range(4):
        try:
            with urllib.request.urlopen(url, timeout=120) as r, open(nupkg, "wb") as f: shutil.copyfileobj(r, f)
            break
        except Exception as e:
            if attempt == 3: raise SystemExit("NuGet-Paket %s %s nicht ladbar: %s" % (pkg["id"], pkg["version"], e))
    h = sha256(nupkg)
    print("NuGet %s %s (sha256 %s)" % (pkg["id"], pkg["version"], h))
    if pkg.get("sha256") and pkg["sha256"] != h:
        shutil.rmtree(d, ignore_errors=True)
        raise SystemExit("NuGet-Paket %s %s: Prüfsumme stimmt nicht" % (pkg["id"], pkg["version"]))
    with zipfile.ZipFile(nupkg) as z: z.extractall(d)
    return d

def compile_module(meta, sources, outdir, extra_refs=()):
    os.makedirs(outdir, exist_ok=True)
    dll = os.path.join(outdir, meta["assembly"])
    refs = ["-r:" + os.path.join(BUILD, SUITE_EXE)] + ["-r:" + r for r in meta.get("references", [])] + ["-r:" + r for r in extra_refs]
    run(["mcs", "-sdk:4.5", "-target:library", "-optimize+", "-nowarn:618", "-out:" + dll] + refs + sources)
    return dll

def package_module(meta, stage):
    manifest = {k: meta[k] for k in ("id", "name", "version", "type", "assembly", "class", "description", "widgets", "requires") if k in meta}
    json.dump(manifest, open(os.path.join(stage, "module.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=2)
    os.makedirs(DIST, exist_ok=True)
    zpath = os.path.join(DIST, "%s-%s.zip" % (meta["id"], meta["version"]))
    if os.path.exists(zpath): os.remove(zpath)
    with zipfile.ZipFile(zpath, "w", zipfile.ZIP_DEFLATED) as z:
        for base, _, files in os.walk(stage):
            for f in sorted(files):
                p = os.path.join(base, f)
                z.write(p, os.path.relpath(p, stage))
    print("Modul %s %s: %d KB" % (meta["id"], meta["version"], os.path.getsize(zpath) // 1024))
    return zpath

def build_generic(d):
    """Normales Modul (src/*.cs) oder reines Widget-Paket (type "widget"). Alles in files/ kommt mit ins Paket."""
    meta = json.load(open(os.path.join(d, "module.json"), encoding="utf-8"))
    stage = os.path.join(BUILD, "modules", meta["id"]); shutil.rmtree(stage, ignore_errors=True); os.makedirs(stage)
    # NuGet-Bibliotheken (z. B. WebView2): als Verweis zum Kompilieren und ins Paket
    extra = []
    for pkg in meta.get("nuget", []):
        nd = nuget_fetch(pkg)
        extra += [os.path.join(nd, r) for r in pkg.get("reference", [])]
        for src, dst in pkg.get("files", {}).items():
            target = os.path.join(stage, dst); os.makedirs(os.path.dirname(target), exist_ok=True)
            shutil.copy(os.path.join(nd, src), target)
    if meta.get("type", "module") != "widget":
        compile_module(meta, sorted(glob.glob(os.path.join(d, "src", "*.cs"))), stage, extra)
    files = os.path.join(d, "files")
    if os.path.isdir(files): shutil.copytree(files, stage, dirs_exist_ok=True)
    # Widgets aus Quellordnern packen (.icuewidget = unkomprimiertes ZIP des Widget-Ordners)
    for name, folder in meta.get("widget_sources", {}).items():
        src = os.path.join(d, folder)
        wm = json.load(open(os.path.join(src, "manifest.json"), encoding="utf-8"))
        if meta.get("version") == "from-widget": meta["version"] = wm["version"]
        with zipfile.ZipFile(os.path.join(stage, name), "w", zipfile.ZIP_STORED) as z:
            for base, _, fs in os.walk(src):
                for f in sorted(fs):
                    p = os.path.join(base, f)
                    z.write(p, os.path.relpath(p, src).replace(os.sep, "/"))
    # Widget-Ordner zusätzlich entpackt beilegen (Vorschau im Browser über den Webserver des Moduls)
    if meta.get("widget_preview"):
        shutil.copytree(os.path.join(d, meta["widget_preview"]), os.path.join(stage, "widget"), dirs_exist_ok=True)
    for w in meta.get("widgets", []):
        if not os.path.exists(os.path.join(stage, w)): raise SystemExit("%s: Widget-Datei fehlt in files/: %s" % (meta["id"], w))
    return meta, package_module(meta, stage)

def find_wow_repo(arg):
    cands = [arg, os.environ.get("WOW_REPO"), os.path.join(ROOT, "modules", "wow-forever"),
             os.path.join(os.path.dirname(ROOT), "Ascandir---WoW-Forever---Xeneon-Edge-Addon"),
             os.path.join(os.path.dirname(ROOT), "ascandir---wow-forever---xeneon-edge-addon"),
             os.path.join(os.path.dirname(ROOT), "ascandir", "ascandir---wow-forever---xeneon-edge-addon")]
    for c in cands:
        if c and os.path.isdir(os.path.join(c, "companion", "src")): return c
    raise SystemExit("WoW-Repo nicht gefunden (--wow PFAD angeben).")

def build_wow(wow_repo):
    """WoW Forever: Begleit-App (ohne Program.cs) + WowModule.cs, Widget aus dist/, Addon frisch gepackt."""
    d = os.path.join(ROOT, "modules", "wow-forever")
    meta = json.load(open(os.path.join(d, "module.json"), encoding="utf-8"))
    toc = open(os.path.join(wow_repo, "addon", "Ascandir_XeneonEdge", "Ascandir_XeneonEdge.toc"), encoding="utf-8").read()
    if meta.get("version", "from-addon-toc") == "from-addon-toc":
        meta["version"] = re.search(r"## Version: (\S+)", toc).group(1)
    stage = os.path.join(BUILD, "modules", meta["id"]); shutil.rmtree(stage, ignore_errors=True)
    # Begleit-App ohne ihr Program.cs (Tray) übernehmen; Widget-Vorschau aus dem Modulordner liefern
    vend = os.path.join(BUILD, "vendor-wow"); shutil.rmtree(vend, ignore_errors=True); os.makedirs(vend)
    for f in glob.glob(os.path.join(wow_repo, "companion", "src", "*.cs")):
        if os.path.basename(f) == "Program.cs": continue
        s = open(f, encoding="utf-8-sig").read()
        if os.path.basename(f) == "Web.cs":
            old = 'Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "widget")'
            if old not in s: raise SystemExit("Web.cs hat sich geändert – Widget-Pfad nicht gefunden.")
            s = s.replace(old, 'Path.Combine(WowModule.ModuleDir, "widget")')
        open(os.path.join(vend, os.path.basename(f)), "w", encoding="utf-8").write(s)
    # Program.cs enthielt Autostart & Name, die Core evtl. nutzt -> kleine Ersatzklasse
    open(os.path.join(vend, "ProgramShim.cs"), "w", encoding="utf-8").write(
        'namespace Ascandir.XeneonEdge { static class Program { public const string Name = "WoW Forever (Xeneon Toolsuite)"; public static bool Autostart { get { return false; } set { } } } }\n')
    compile_module(meta, sorted(glob.glob(os.path.join(vend, "*.cs"))) + sorted(glob.glob(os.path.join(d, "src", "*.cs"))), stage)
    # Widget + Vorschau
    widget = os.path.join(wow_repo, "dist", "WoW Forever.icuewidget")
    shutil.copy(widget, os.path.join(stage, "WoW Forever.icuewidget"))
    with zipfile.ZipFile(widget) as z: z.extractall(os.path.join(stage, "widget", "wow"))
    # Ingame-Addon frisch aus dem Quellordner
    with zipfile.ZipFile(os.path.join(stage, "Ascandir_XeneonEdge-Addon.zip"), "w", zipfile.ZIP_DEFLATED) as z:
        base = os.path.join(wow_repo, "addon", "Ascandir_XeneonEdge")
        for f in sorted(os.listdir(base)): z.write(os.path.join(base, f), "Ascandir_XeneonEdge/" + f)
    return meta, package_module(meta, stage)

# ------------------------------------------------------------ Veröffentlichen

def release_url(tag, asset): return "https://github.com/%s/releases/download/%s/%s" % (REPO, tag, asset)

def release_exists(tag):
    r = subprocess.run(["gh", "api", "repos/%s/releases/tags/%s" % (REPO, tag)], capture_output=True, text=True)
    return r.returncode == 0

def publish(tag, title, notes, asset, latest):
    if release_exists(tag):
        print("  Release vorhanden:", tag)
        return
    cmd = ["gh", "release", "create", tag, asset, "--repo", REPO, "--title", title, "--notes", notes or title, "--target", "main"]
    cmd.append("--latest" if latest else "--latest=false")
    run(cmd)
    print("  Release angelegt:", tag)

RAW = "https://raw.githubusercontent.com/%s/main/packages/" % REPO
PKG = os.path.join(ROOT, "packages")

def store(asset, tag, title, notes, latest, use_releases, keep_prefix=None):
    """Legt eine neue Version ab und liefert ihre Download-URL."""
    name = os.path.basename(asset)
    if use_releases:
        publish(tag, title, notes, asset, latest)
        return release_url(tag, name)
    os.makedirs(PKG, exist_ok=True)
    if keep_prefix:
        for old in glob.glob(os.path.join(PKG, keep_prefix + "*")): os.remove(old)
    shutil.copy(asset, os.path.join(PKG, name))
    print("  abgelegt: packages/" + name)
    return RAW + name

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--wow", help="Pfad zum WoW-Forever-Repo")
    ap.add_argument("--publish", action="store_true")
    ap.add_argument("--releases", action="store_true", help="GitHub-Releases statt packages/ verwenden")
    a = ap.parse_args()

    shutil.rmtree(DIST, ignore_errors=True)
    version = suite_version()
    build_suite()
    setup = build_installer(version)
    mods = []
    for d in sorted(glob.glob(os.path.join(ROOT, "modules", "*"))):
        if not os.path.exists(os.path.join(d, "module.json")): continue
        mods.append(build_wow(find_wow_repo(a.wow)) if os.path.basename(d) == "wow-forever" else build_generic(d))

    def entry(meta, z, url):
        return {"id": meta["id"], "name": meta["name"], "version": meta["version"], "type": meta.get("type", "module"),
                "description": meta.get("description", ""), "notes": meta.get("notes", ""), "repo": meta.get("repo", ""),
                "requires": meta.get("requires", ""), "url": url, "sha256": sha256(z), "size": os.path.getsize(z)}

    if not a.publish:
        cat = {"suite": {"version": version, "url": "", "sha256": sha256(setup), "notes": ""},
               "modules": [entry(m, z, "") for m, z in mods]}
        json.dump(cat, open(os.path.join(DIST, "modules.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=2)
        return

    old = {}
    try:
        oc = json.load(open(os.path.join(ROOT, "modules.json"), encoding="utf-8"))
        old = {m["id"]: m for m in oc.get("modules", [])}
        old["__suite"] = oc.get("suite", {})
    except Exception:
        pass

    def released(tag, asset, title, notes, latest):
        """Release-Modus: vorhandenes Release übernehmen (Prüfsumme der hochgeladenen Datei) oder neu anlegen."""
        name = os.path.basename(asset)
        if release_exists(tag):
            tmp = os.path.join(BUILD, "released", tag); shutil.rmtree(tmp, ignore_errors=True); os.makedirs(tmp)
            run(["gh", "release", "download", tag, "--repo", REPO, "--pattern", name, "--dir", tmp])
            f = os.path.join(tmp, name)
            print("  Release vorhanden:", tag)
            return release_url(tag, name), sha256(f), os.path.getsize(f)
        publish(tag, title, notes, asset, latest)
        return release_url(tag, name), sha256(asset), os.path.getsize(asset)

    def unchanged(o, version, url):
        return o and o.get("version") == version and o.get("url") and (not a.releases or o.get("url") == url)

    cat = {"suite": None, "modules": []}
    o = old.get("__suite", {})
    stag = "toolsuite-v" + version
    if unchanged(o, version, release_url(stag, os.path.basename(setup))):
        cat["suite"] = o
        print("  Toolsuite %s unverändert" % version)
    elif a.releases:
        url, h, _ = released(stag, setup, "Xeneon Toolsuite " + version, "Installer der Ascandir Xeneon Toolsuite " + version, True)
        cat["suite"] = {"version": version, "url": url, "sha256": h, "notes": ""}
    else:
        vsetup = os.path.join(DIST, "AscandirXeneonToolsuite-Setup-%s.exe" % version)
        shutil.copy(setup, vsetup)
        url = store(vsetup, stag, "", "", True, False, "AscandirXeneonToolsuite-Setup")
        shutil.copy(setup, os.path.join(PKG, "AscandirXeneonToolsuite-Setup.exe"))  # fester Name für den README-Link
        cat["suite"] = {"version": version, "url": url, "sha256": sha256(setup), "notes": ""}

    for meta, z in mods:
        o = old.get(meta["id"])
        tag = "%s-v%s" % (meta["id"], meta["version"])
        if unchanged(o, meta["version"], release_url(tag, os.path.basename(z))):
            o.update({k: meta.get(k, o.get(k, "")) for k in ("name", "description", "notes", "repo", "requires")})
            cat["modules"].append(o)
            print("  %s %s unverändert" % (meta["id"], meta["version"]))
            continue
        if a.releases:
            url, h, size = released(tag, z, "%s %s" % (meta["name"], meta["version"]), meta.get("notes", ""), False)
            e = entry(meta, z, url); e["sha256"] = h; e["size"] = size
            cat["modules"].append(e)
        else:
            cat["modules"].append(entry(meta, z, store(z, tag, "", "", False, False, meta["id"] + "-")))

    json.dump(cat, open(os.path.join(ROOT, "modules.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=2)
    print("modules.json geschrieben.")

if __name__ == "__main__":
    main()
