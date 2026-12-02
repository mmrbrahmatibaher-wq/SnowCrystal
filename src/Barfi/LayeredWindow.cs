using System;
using System.Windows.Forms;
using Barfi.Core.Gfx;
using static Barfi.Native;

namespace Barfi;

/// <summary>
/// A borderless per-pixel-alpha window (WS_EX_LAYERED + UpdateLayeredWindow) backed by a 32-bit DIB section
/// that our software renderer draws into directly. Fully transparent pixels let the mouse through.
/// </summary>
internal class LayeredWindow : NativeWindow, IDisposable
{
    public Core.Gfx.IntRect Bounds { get; private set; }
    public Surface Surface { get; private set; } = null!;
    IntPtr _memDC, _bmp, _oldBmp;
    bool _shown, _disposed;
    public bool Topmost { get; private set; }
    public bool ClickThrough { get; private set; }

    public LayeredWindow(Core.Gfx.IntRect bounds, bool topmost, bool clickThrough)
    {
        Topmost = topmost; ClickThrough = clickThrough;
        var cp = new CreateParams
        {
            Caption = "Snow Crystal",
            X = bounds.X, Y = bounds.Y, Width = bounds.W, Height = bounds.H,
            Style = WS_POPUP,
            ExStyle = WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | (topmost ? WS_EX_TOPMOST : 0) | (clickThrough ? WS_EX_TRANSPARENT : 0),
        };
        CreateHandle(cp);
        SetBounds(bounds);
    }

    public void SetBounds(Core.Gfx.IntRect b)
    {
        if (Surface != null && b == Bounds) return;
        Bounds = b;
        FreeBuffer();
        _memDC = CreateCompatibleDC(IntPtr.Zero);
        var bmi = new BITMAPINFOHEADER
        {
            biSize = (uint)System.Runtime.InteropServices.Marshal.SizeOf<BITMAPINFOHEADER>(),
            biWidth = b.W, biHeight = -b.H, biPlanes = 1, biBitCount = 32, biCompression = 0,
        };
        _bmp = CreateDIBSection(_memDC, ref bmi, 0, out IntPtr bits, IntPtr.Zero, 0);
        if (_bmp == IntPtr.Zero || bits == IntPtr.Zero) throw new InvalidOperationException("CreateDIBSection failed");
        _oldBmp = SelectObject(_memDC, _bmp);
        Surface = new Surface(bits, b.W, b.H);
        Surface.Clear();
        SetWindowPos(Handle, IntPtr.Zero, b.X, b.Y, b.W, b.H, SWP_NOZORDER | SWP_NOACTIVATE);
        if (_shown) Present();
    }

    /// <summary>Moves the window without reallocating its buffer (same size).</summary>
    public void MoveTo(int x, int y)
    {
        if (x == Bounds.X && y == Bounds.Y) return;
        Bounds = Bounds with { X = x, Y = y };
        if (!_shown) SetWindowPos(Handle, IntPtr.Zero, x, y, 0, 0, SWP_NOZORDER | SWP_NOACTIVATE | SWP_NOSIZE);
    }

    public void SetClickThrough(bool on)
    {
        if (on == ClickThrough) return;
        ClickThrough = on;
        int ex = ExStyle(Handle);
        ex = on ? ex | WS_EX_TRANSPARENT : ex & ~WS_EX_TRANSPARENT;
        SetWindowLongPtr(Handle, GWL_EXSTYLE, (IntPtr)ex);
    }

    public void SetTopmost(bool on)
    {
        Topmost = on;
        SetWindowPos(Handle, on ? HWND_TOPMOST : HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }

    public void ReassertTopmost()
    {
        if (Topmost) SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER);
    }

    /// <summary>Pushes the DIB to the screen. With a dirty rect only that region is re-read.</summary>
    public unsafe void Present(Core.Gfx.IntRect? dirty = null)
    {
        if (_disposed) return;
        var dst = new POINT(Bounds.X, Bounds.Y);
        var size = new SIZE(Bounds.W, Bounds.H);
        var src = new POINT(0, 0);
        var blend = new BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };
        bool ok = false;
        if (dirty is { } d && _shown)
        {
            var r = d.Intersect(new Core.Gfx.IntRect(0, 0, Bounds.W, Bounds.H));
            if (r.IsEmpty) return;
            var rc = new RECT { Left = r.X, Top = r.Y, Right = r.Right, Bottom = r.Bottom };
            var info = new UPDATELAYEREDWINDOWINFO
            {
                cbSize = (uint)sizeof(UPDATELAYEREDWINDOWINFO), hdcDst = IntPtr.Zero, pptDst = &dst, psize = &size, hdcSrc = _memDC,
                pptSrc = &src, crKey = 0, pblend = &blend, dwFlags = ULW_ALPHA, prcDirty = &rc,
            };
            ok = UpdateLayeredWindowIndirect(Handle, &info);
        }
        if (!ok) UpdateLayeredWindow(Handle, IntPtr.Zero, ref dst, ref size, _memDC, ref src, 0, ref blend, ULW_ALPHA);
        if (!_shown) { ShowWindow(Handle, SW_SHOWNOACTIVATE); _shown = true; }
    }

    public void Hide() { if (_shown) { ShowWindow(Handle, SW_HIDE); _shown = false; } }
    public bool Visible => _shown;

    protected virtual bool OnMessage(ref Message m) => false;

    protected override void WndProc(ref Message m)
    {
        switch (m.Msg)
        {
            case WM_MOUSEACTIVATE:
                m.Result = (IntPtr)MA_NOACTIVATE; return;
            case WM_DPICHANGED:
                m.Result = IntPtr.Zero; return;     // we size ourselves in physical pixels
        }
        if (OnMessage(ref m)) return;
        base.WndProc(ref m);
    }

    void FreeBuffer()
    {
        if (_memDC != IntPtr.Zero)
        {
            SelectObject(_memDC, _oldBmp);
            DeleteObject(_bmp);
            DeleteDC(_memDC);
            _memDC = _bmp = _oldBmp = IntPtr.Zero;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { DestroyHandle(); } catch { }
        FreeBuffer();
    }
}
