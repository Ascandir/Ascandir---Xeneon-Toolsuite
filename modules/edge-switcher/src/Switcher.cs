using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace EdgeSwitcher
{
    public enum EdgeMode { Unknown, Widgets, Desktop }

    /// <summary>Überwacht Prozesse und blättert die Xeneon Edge per iCUE-Tastenkürzel um.</summary>
    public class Switcher
    {
        readonly AppConfig cfg;
        readonly object gate = new object();
        System.Threading.Timer timer;
        volatile bool busy;

        int lastDesired = int.MinValue;
        public string ActiveRuleName { get; private set; }
        public int ActiveTarget { get; private set; }

        /// <summary>Vermuteter Zustand der Edge.</summary>
        public EdgeMode Mode = EdgeMode.Widgets;
        public int Page = 1;

        public event Action StatusChanged;
        public event Action<string> Log;

        public Switcher(AppConfig cfg)
        {
            this.cfg = cfg;
            ActiveTarget = Targets.Nothing;
        }

        public void Start()
        {
            timer = new System.Threading.Timer(_ => Tick(), null, Math.Max(500, cfg.StartDelayMs), cfg.PollIntervalMs);
        }

        public void Stop()
        {
            var t = timer;
            timer = null;
            if (t != null) t.Dispose();
            lastDesired = int.MinValue;
        }

        public void UpdateInterval()
        {
            if (timer != null) timer.Change(cfg.PollIntervalMs, cfg.PollIntervalMs);
        }

        /// <summary>Erzwingt beim nächsten Durchlauf eine Neuauswertung.</summary>
        public void Reevaluate()
        {
            lastDesired = int.MinValue;
            ThreadPool.QueueUserWorkItem(_ => Tick());
        }

        void Raise() { var h = StatusChanged; if (h != null) try { h(); } catch { } }
        void Write(string s) { var h = Log; if (h != null) try { h(DateTime.Now.ToString("HH:mm:ss") + "  " + s); } catch { } }

        // ---------------- Auswertung ----------------

        void Tick()
        {
            if (busy) return;
            if (!Monitor.TryEnter(gate)) return;
            try
            {
                string ruleName;
                int desired = ComputeDesired(out ruleName);
                ActiveRuleName = ruleName;
                ActiveTarget = desired;

                if (cfg.Paused) { Raise(); return; }

                if (desired != lastDesired)
                {
                    lastDesired = desired;
                    if (desired != Targets.Nothing)
                    {
                        Write((ruleName != null ? ruleName : "Keine Regel aktiv") + "  →  " + Rule.TargetText(desired));
                        busy = true;
                        try { GoTo(desired); }
                        finally { busy = false; }
                    }
                }
                Raise();
            }
            catch (Exception ex) { Write("Fehler: " + ex.Message); }
            finally { Monitor.Exit(gate); }
        }

        int ComputeDesired(out string ruleName)
        {
            ruleName = null;
            var running = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in Process.GetProcesses())
            {
                try { running.Add(p.ProcessName); } catch { }
                finally { p.Dispose(); }
            }

            if (cfg.PreferForeground)
            {
                string fg = ForegroundProcessName();
                if (fg != null)
                {
                    foreach (var r in cfg.Rules)
                        if (r.Enabled && string.Equals(r.MatchName, fg, StringComparison.OrdinalIgnoreCase))
                        { ruleName = r.ExeName; return r.Target; }
                }
            }

            foreach (var r in cfg.Rules)
            {
                if (!r.Enabled || r.MatchName.Length == 0) continue;
                if (running.Contains(r.MatchName)) { ruleName = r.ExeName; return r.Target; }
            }
            return cfg.DefaultTarget;
        }

        static string ForegroundProcessName()
        {
            try
            {
                uint pid;
                Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out pid);
                if (pid == 0) return null;
                using (var p = Process.GetProcessById((int)pid)) return p.ProcessName;
            }
            catch { return null; }
        }

        public HashSet<string> RunningNames()
        {
            var running = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in Process.GetProcesses())
            {
                try { running.Add(p.ProcessName); } catch { }
                finally { p.Dispose(); }
            }
            return running;
        }

        // ---------------- Umschalten ----------------

        /// <summary>Manuelles Umschalten (Testknöpfe). Läuft im Hintergrund.</summary>
        public void GoToAsync(int target)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                lock (gate)
                {
                    busy = true;
                    try { Write("Manuell  →  " + Rule.TargetText(target)); GoTo(target); }
                    catch (Exception ex) { Write("Fehler: " + ex.Message); }
                    finally { busy = false; }
                }
                Raise();
            });
        }

        void Press(Hotkey hk, string what)
        {
            if (hk == null || hk.IsEmpty) { Write("Kein Tastenkürzel für \"" + what + "\" eingestellt!"); return; }
            if (!Native.SendCombo(hk)) Write("Tastendruck wurde von Windows blockiert (läuft ein Programm als Administrator?)");
            Thread.Sleep(cfg.KeyDelayMs);
        }

        void GoTo(int target)
        {
            if (target == Targets.Nothing) return;

            EdgeMode mode = Mode;
            if (cfg.AutoDetectMode)
            {
                string info;
                var detected = DetectMode(out info);
                if (detected != EdgeMode.Unknown) mode = detected;
            }

            if (target == Targets.Desktop)
            {
                if (mode != EdgeMode.Desktop)
                {
                    Press(cfg.ToggleMode, "Anzeigemodus wechseln");
                    Thread.Sleep(cfg.ModeSwitchDelayMs);
                }
                Mode = EdgeMode.Desktop;
                Raise();
                return;
            }

            // Seite
            if (mode == EdgeMode.Desktop)
            {
                Press(cfg.ToggleMode, "Anzeigemodus wechseln");
                Thread.Sleep(cfg.ModeSwitchDelayMs);
            }
            Mode = EdgeMode.Widgets;

            int n = Math.Max(1, cfg.PageCount);
            int t = Math.Min(Math.Max(1, target), n);

            if (!cfg.PagesWrapAround)
            {
                // Sicher: erst ganz nach links (Seite 1), dann gezielt nach rechts.
                for (int i = 0; i < n - 1; i++) Press(cfg.PrevPage, "Vorherige Seite");
                for (int i = 0; i < t - 1; i++) Press(cfg.NextPage, "Nächste Seite");
            }
            else
            {
                // Blättern läuft im Kreis: relativ vom vermuteten Stand aus.
                int cur = Math.Min(Math.Max(1, Page), n);
                int fwd = ((t - cur) % n + n) % n;
                int back = n - fwd;
                if (fwd == 0) { }
                else if (fwd <= back) for (int i = 0; i < fwd; i++) Press(cfg.NextPage, "Nächste Seite");
                else for (int i = 0; i < back; i++) Press(cfg.PrevPage, "Vorherige Seite");
            }
            Page = t;
            Raise();
        }

        // ---------------- Modus-Erkennung (experimentell) ----------------

        public Screen FindEdgeScreen()
        {
            var screens = Screen.AllScreens;
            if (!string.IsNullOrEmpty(cfg.EdgeMonitor))
            {
                foreach (var s in screens) if (s.DeviceName == cfg.EdgeMonitor) return s;
            }
            // Automatisch: sehr breiter (oder sehr hoher) Bildschirm, z. B. 2560×720
            foreach (var s in screens)
            {
                double w = s.Bounds.Width, h = s.Bounds.Height;
                if (h <= 0 || w <= 0) continue;
                double ratio = w / h;
                if (ratio >= 3.0 || ratio <= 1.0 / 3.0) return s;
            }
            return null;
        }

        /// <summary>Prüft, ob ein iCUE-Fenster den Edge-Bildschirm füllt (= Widget-Modus).</summary>
        public EdgeMode DetectMode(out string info)
        {
            var screen = FindEdgeScreen();
            if (screen == null) { info = "Edge-Bildschirm nicht gefunden (in den Einstellungen auswählen)."; return EdgeMode.Unknown; }

            Rectangle sb = screen.Bounds;
            long screenArea = (long)sb.Width * sb.Height;
            var icuePids = new HashSet<uint>();
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    string n = p.ProcessName;
                    if (n.StartsWith("iCUE", StringComparison.OrdinalIgnoreCase) || n.IndexOf("Corsair", StringComparison.OrdinalIgnoreCase) >= 0)
                        icuePids.Add((uint)p.Id);
                }
                catch { }
                finally { p.Dispose(); }
            }
            if (icuePids.Count == 0) { info = "iCUE läuft nicht."; return EdgeMode.Unknown; }

            bool found = false;
            Native.EnumWindows((h, l) =>
            {
                if (!Native.IsWindowVisible(h) || Native.IsIconic(h) || Native.IsCloaked(h)) return true;
                uint pid;
                Native.GetWindowThreadProcessId(h, out pid);
                if (!icuePids.Contains(pid)) return true;
                Native.RECT r;
                if (!Native.GetWindowRect(h, out r)) return true;
                var wr = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
                var inter = Rectangle.Intersect(wr, sb);
                long a = (long)inter.Width * inter.Height;
                if (screenArea > 0 && a >= screenArea * 0.85) { found = true; return false; }
                return true;
            }, IntPtr.Zero);

            string scr = screen.DeviceName.Replace("\\\\.\\", "") + " (" + sb.Width + "×" + sb.Height + ")";
            if (found) { info = "Edge = " + scr + ": iCUE-Fenster gefunden → Widget-Modus"; return EdgeMode.Widgets; }
            info = "Edge = " + scr + ": kein iCUE-Fenster → Desktop-Modus";
            return EdgeMode.Desktop;
        }

        public string StateText()
        {
            if (Mode == EdgeMode.Desktop) return "Desktop-Modus";
            return "Seite " + Page + " (Widgets)";
        }
    }
}
