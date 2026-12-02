using System;
using System.Runtime.InteropServices;

namespace Barfi;

/// <summary>
/// Low-level mouse hook used ONLY for rolling snowballs on the desktop snow. It never blocks mouse movement;
/// it swallows a left-button press (and its matching release) only when <see cref="Down"/> says the press
/// landed on the snow / a snowball over the bare desktop. Everything else passes straight through.
/// The callback runs on the UI thread and does almost no work, so Windows never times it out.
/// </summary>
internal sealed class MouseHook : IDisposable
{
    delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)] struct MSLLHOOKSTRUCT { public int X, Y; public uint MouseData, Flags, Time; public IntPtr Extra; }
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, LowLevelMouseProc fn, IntPtr mod, uint thread);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string? name);
    const int WH_MOUSE_LL = 14, WM_MOUSEMOVE = 0x200, WM_LBUTTONDOWN = 0x201, WM_LBUTTONUP = 0x202;

    readonly LowLevelMouseProc _proc;   // kept alive for the hook's lifetime
    IntPtr _hook;
    bool _held;
    /// <summary>Press at screen (x, y): return true to take it (start rolling / carrying).</summary>
    public Func<int, int, bool>? Down;
    public Action<int, int>? Move;
    public Action<int, int>? Up;
    public bool Holding => _held;

    public MouseHook()
    {
        _proc = Proc;
        _hook = SetWindowsHookEx(WH_MOUSE_LL, _proc, GetModuleHandle(null), 0);
        if (_hook == IntPtr.Zero) Log.Write("mouse hook: failed " + Marshal.GetLastWin32Error());
    }

    public bool Installed => _hook != IntPtr.Zero;

    IntPtr Proc(int code, IntPtr w, IntPtr l)
    {
        if (code >= 0)
        {
            try
            {
                int msg = (int)w;
                var info = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(l);
                if (msg == WM_LBUTTONDOWN && !_held && (info.Flags & 1) == 0 && Down != null && Down(info.X, info.Y))
                {
                    _held = true; return (IntPtr)1;
                }
                if (msg == WM_MOUSEMOVE && _held) Move?.Invoke(info.X, info.Y);
                else if (msg == WM_LBUTTONUP && _held)
                {
                    _held = false; Up?.Invoke(info.X, info.Y); return (IntPtr)1;
                }
            }
            catch (Exception e) { Log.Write("mouse hook: " + e.Message); _held = false; }
        }
        return CallNextHookEx(_hook, code, w, l);
    }

    /// <summary>Ends a hold without a button-up (e.g. the feature was switched off mid-drag).</summary>
    public void Release() => _held = false;

    public void Dispose()
    {
        if (_hook != IntPtr.Zero) { UnhookWindowsHookEx(_hook); _hook = IntPtr.Zero; }
        _held = false;
    }
}
