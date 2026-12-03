using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Pr00f;

static class Native
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

    /// Name des Programms, dessen Fenster gerade vorne ist (ohne .exe).
    public static string ForegroundProcess()
    {
        try
        {
            GetWindowThreadProcessId(GetForegroundWindow(), out uint pid);
            if (pid == 0 || pid == Environment.ProcessId) return "";
            using var p = Process.GetProcessById((int)pid);
            return p.ProcessName;
        }
        catch { return ""; }
    }
}

/// Blockiert Windows-Taste, Alt+Tab, Alt+Esc, Alt+F4 und Strg+Esc, solange der ganze PC gesperrt ist.
static class KeyHook
{
    delegate IntPtr Proc(int nCode, IntPtr w, IntPtr l);
    static Proc? proc;
    static IntPtr hook = IntPtr.Zero;

    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, Proc fn, IntPtr mod, uint thread);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string? name);

    public static void On()
    {
        if (hook != IntPtr.Zero) return;
        proc = Hook;
        hook = SetWindowsHookEx(13, proc, GetModuleHandle(null), 0);
    }

    public static void Off()
    {
        if (hook == IntPtr.Zero) return;
        UnhookWindowsHookEx(hook);
        hook = IntPtr.Zero;
    }

    static IntPtr Hook(int n, IntPtr w, IntPtr l)
    {
        if (n >= 0)
        {
            int vk = Marshal.ReadInt32(l);
            int flags = Marshal.ReadInt32(l, 8);
            bool alt = (flags & 0x20) != 0;
            bool ctrl = (Control.ModifierKeys & Keys.Control) != 0;
            if (vk is 0x5B or 0x5C) return (IntPtr)1;
            if (alt && vk is 0x09 or 0x1B or 0x73) return (IntPtr)1;
            if (ctrl && vk == 0x1B) return (IntPtr)1;
        }
        return CallNextHookEx(hook, n, w, l);
    }
}
