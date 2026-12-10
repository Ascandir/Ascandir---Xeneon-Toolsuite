using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace EdgeSwitcher
{
    internal static class Native
    {
        // ---------- Tastatur ----------
        [StructLayout(LayoutKind.Sequential)]
        struct MOUSEINPUT { public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }

        [StructLayout(LayoutKind.Sequential)]
        struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }

        [StructLayout(LayoutKind.Explicit)]
        struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct INPUT { public uint type; public InputUnion u; }

        const uint INPUT_KEYBOARD = 1;
        const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
        const uint KEYEVENTF_KEYUP = 0x0002;

        [DllImport("user32.dll", SetLastError = true)]
        static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        static extern uint MapVirtualKey(uint uCode, uint uMapType);

        static bool IsExtended(int vk)
        {
            switch (vk)
            {
                case 0x21: case 0x22: case 0x23: case 0x24: // PgUp PgDn End Home
                case 0x25: case 0x26: case 0x27: case 0x28: // Pfeiltasten
                case 0x2D: case 0x2E:                       // Einfg Entf
                case 0x5B: case 0x5C: case 0x5D:            // Win Win Apps
                case 0x6F: case 0x90:                       // Num / , NumLock
                case 0xA3: case 0xA5:                       // RCtrl RAlt
                    return true;
            }
            return false;
        }

        static INPUT Key(int vk, bool up)
        {
            var i = new INPUT();
            i.type = INPUT_KEYBOARD;
            i.u.ki.wVk = (ushort)vk;
            i.u.ki.wScan = (ushort)MapVirtualKey((uint)vk, 0);
            uint flags = 0;
            if (IsExtended(vk)) flags |= KEYEVENTF_EXTENDEDKEY;
            if (up) flags |= KEYEVENTF_KEYUP;
            i.u.ki.dwFlags = flags;
            return i;
        }

        /// <summary>Drückt eine Tastenkombination (Modifier runter, Taste, alles wieder hoch).</summary>
        public static bool SendCombo(Hotkey hk)
        {
            if (hk == null || hk.Key == 0) return false;
            var list = new List<INPUT>();
            var mods = new List<int>();
            if (hk.Ctrl) mods.Add(0xA2);   // LCtrl
            if (hk.Alt) mods.Add(0xA4);    // LAlt
            if (hk.Shift) mods.Add(0xA0);  // LShift
            if (hk.Win) mods.Add(0x5B);    // LWin
            foreach (var m in mods) list.Add(Key(m, false));
            list.Add(Key(hk.Key, false));
            list.Add(Key(hk.Key, true));
            for (int k = mods.Count - 1; k >= 0; k--) list.Add(Key(mods[k], true));
            var arr = list.ToArray();
            uint sent = SendInput((uint)arr.Length, arr, Marshal.SizeOf(typeof(INPUT)));
            return sent == arr.Length;
        }

        // ---------- Fenster / Prozesse ----------
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr hWnd, StringBuilder sb, int max);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowTextLength(IntPtr hWnd);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT r);

        [DllImport("dwmapi.dll")]
        static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out int value, int size);

        public static bool IsCloaked(IntPtr hWnd)
        {
            try
            {
                int v;
                if (DwmGetWindowAttribute(hWnd, 14 /*DWMWA_CLOAKED*/, out v, 4) == 0) return v != 0;
            }
            catch { }
            return false;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder sb, ref int size);

        /// <summary>Voller Pfad der EXE eines Prozesses (funktioniert auch bei vielen geschützten Prozessen).</summary>
        public static string GetProcessPath(int pid)
        {
            IntPtr h = OpenProcess(0x1000 /*PROCESS_QUERY_LIMITED_INFORMATION*/, false, (uint)pid);
            if (h == IntPtr.Zero) return null;
            try
            {
                var sb = new StringBuilder(1024);
                int size = sb.Capacity;
                if (QueryFullProcessImageName(h, 0, sb, ref size)) return sb.ToString();
            }
            finally { CloseHandle(h); }
            return null;
        }

        // ---------- DPI ----------
        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr v);
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        public static void EnableDpiAwareness()
        {
            try { if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return; } catch { }
            try { SetProcessDPIAware(); } catch { }
        }
    }
}
