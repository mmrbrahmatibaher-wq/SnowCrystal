using System;
using System.Collections.Generic;
using System.Diagnostics;
using Barfi.Core.Gfx;
using Barfi.Core.Weather;
using static Barfi.Native;

namespace Barfi;

internal sealed record MonitorInfo(IntPtr Handle, string Device, IntRect Bounds, IntRect Work, float Scale, bool Primary);

/// <summary>Monitors, top-level windows and the desktop (icons) window.</summary>
internal static class Desktop
{
    static readonly uint OurPid = (uint)Environment.ProcessId;

    public static List<MonitorInfo> Monitors()
    {
        var list = new List<MonitorInfo>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr h, IntPtr hdc, ref RECT rc, IntPtr d) =>
        {
            var mi = new MONITORINFOEX { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<MONITORINFOEX>() };
            if (GetMonitorInfo(h, ref mi))
            {
                float scale = 1;
                if (GetDpiForMonitor(h, 0, out uint dx, out _) == 0 && dx > 0) scale = dx / 96f;
                list.Add(new MonitorInfo(h, mi.szDevice ?? "",
                    new IntRect(mi.rcMonitor.Left, mi.rcMonitor.Top, mi.rcMonitor.Width, mi.rcMonitor.Height),
                    new IntRect(mi.rcWork.Left, mi.rcWork.Top, mi.rcWork.Width, mi.rcWork.Height), scale, (mi.dwFlags & 1) != 0));
            }
            return true;
        }, IntPtr.Zero);
        return list;
    }

    static readonly HashSet<string> SkipClasses = new()
    {
        "Progman", "WorkerW", "#32768", "tooltips_class32", "Shell_InputSwitchTopLevelWindow", "XamlExplorerHostIslandWindow",
        "ForegroundStaging", "MultitaskingViewFrame", "Windows.UI.Composition.DesktopWindowContentBridge",
    };

    /// <summary>Visible top-level windows in z-order (topmost first), in physical virtual-screen pixels.</summary>
    public static List<WinRect> Windows()
    {
        var res = new List<WinRect>();
        EnumWindows((h, _) =>
        {
            try
            {
                if (!IsWindowVisible(h) || IsIconic(h)) return true;
                GetWindowThreadProcessId(h, out uint pid);
                int ex = ExStyle(h);
                // our own overlays/rug/hint are layered; the settings window is not, so snow can pile on it too
                if (pid == OurPid && (ex & WS_EX_LAYERED) != 0) return true;
                string cls = ClassName(h);
                bool taskbar = cls is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd";
                if (!taskbar)
                {
                    if (SkipClasses.Contains(cls)) return true;
                    if ((ex & WS_EX_TOOLWINDOW) != 0) return true;
                    if ((ex & WS_EX_TRANSPARENT) != 0 && (ex & WS_EX_LAYERED) != 0) return true;   // click-through overlays
                }
                if (IsCloaked(h)) return true;
                var r = taskbar ? GetRect(h) : FrameBounds(h);
                if (r.Width <= 0 || r.Height <= 0) return true;
                res.Add(new WinRect((long)h, r.Left, r.Top, r.Right, r.Bottom, taskbar));
            }
            catch { }
            return true;
        }, IntPtr.Zero);
        return res;
    }

    static RECT GetRect(IntPtr h) { GetWindowRect(h, out var r); return r; }

    /// <summary>The top-level window that hosts the desktop icons (Progman, or a WorkerW after wallpaper changes).</summary>
    public static IntPtr DesktopHost()
    {
        IntPtr found = IntPtr.Zero;
        EnumWindows((h, _) =>
        {
            if (FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) { found = h; return false; }
            return true;
        }, IntPtr.Zero);
        return found != IntPtr.Zero ? found : FindWindow("Progman", null);
    }

    /// <summary>Makes a window live on the desktop: owned by the icon host (so it is always above the icons)
    /// and placed directly above it, i.e. below every normal window.</summary>
    public static void PinToDesktop(IntPtr hwnd)
    {
        var host = DesktopHost();
        if (host == IntPtr.Zero) { SetWindowPos(hwnd, HWND_BOTTOM, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE); return; }
        SetWindowLongPtr(hwnd, GWLP_HWNDPARENT, host);
        var above = GetWindow(host, GW_HWNDPREV);
        if (above == hwnd) return;
        SetWindowPos(hwnd, above == IntPtr.Zero ? HWND_TOP : above, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER);
        // if the call was ignored (e.g. 'above' is topmost), fall back to just above the host via HWND_BOTTOM semantics
    }

    public static bool IsDirectlyAboveDesktop(IntPtr hwnd)
    {
        var host = DesktopHost();
        return host == IntPtr.Zero || GetWindow(host, GW_HWNDPREV) == hwnd;
    }

    /// <summary>True when the foreground window covers the whole monitor (games, videos, presentations).</summary>
    public static bool FullscreenOn(MonitorInfo m)
    {
        var fg = GetForegroundWindow();
        if (fg == IntPtr.Zero) return false;
        GetWindowThreadProcessId(fg, out uint pid);
        if (pid == OurPid) return false;
        string cls = ClassName(fg);
        if (cls is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "#32769") return false;   // #32769 = the desktop window itself
        // real fullscreen apps (games, videos, F11 browsers) drop the caption; a maximised window keeps it
        if ((Style(fg) & WS_CAPTION) == WS_CAPTION) return false;
        GetWindowRect(fg, out var r);
        return r.Left <= m.Bounds.X && r.Top <= m.Bounds.Y && r.Right >= m.Bounds.Right && r.Bottom >= m.Bounds.Bottom;
    }
}
