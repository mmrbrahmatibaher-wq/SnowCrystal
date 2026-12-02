// Recording helper only (not part of Snow Crystal): a stand-in Windows 11 taskbar for headless Wine screen recordings.
// It registers the real taskbar window class "Shell_TrayWnd" so apps (and Snow Crystal) treat it as the taskbar.
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class P
{
    delegate IntPtr WndProc(IntPtr h, uint m, IntPtr w, IntPtr l);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct WNDCLASS { public uint style; public WndProc proc; public int cls, wnd; public IntPtr inst, icon, cursor, bg; public string menu, name; }
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern ushort RegisterClassW(ref WNDCLASS c);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowExW(uint ex, string cls, string title, uint style, int x, int y, int w, int h, IntPtr p, IntPtr m, IntPtr i, IntPtr a);
    [DllImport("user32")] static extern IntPtr DefWindowProcW(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32")] static extern bool InvalidateRect(IntPtr h, IntPtr r, bool e);
    [DllImport("user32")] static extern UIntPtr SetTimer(IntPtr h, UIntPtr id, uint ms, IntPtr f);
    static Bitmap _img; static WndProc _keep;
    [STAThread]
    static void Main(string[] a)
    {
        _img = new Bitmap(a.Length > 0 ? a[0] : "taskbar.png");
        int w = _img.Width, h = _img.Height, y = int.Parse(a.Length > 1 ? a[1] : "672");
        _keep = Proc;
        var c = new WNDCLASS { proc = _keep, name = "Shell_TrayWnd" };
        RegisterClassW(ref c);
        var hw = CreateWindowExW(0x8u | 0x80u, "Shell_TrayWnd", "", 0x80000000u | 0x10000000u, 0, y, w, h, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        SetTimer(hw, (UIntPtr)1, 1000, IntPtr.Zero);
        Application.Run();
    }
    static IntPtr Proc(IntPtr h, uint m, IntPtr w, IntPtr l)
    {
        if (m == 0x000F) // WM_PAINT
        {
            using (var g = Graphics.FromHwnd(h))
            {
                g.DrawImageUnscaled(_img, 0, 0);
                using var f = new Font("Tahoma", 9f);
                var now = DateTime.Now; string t1 = now.ToString("h:mm tt"), t2 = now.ToString("M/d/yyyy");
                var bg = new SolidBrush(_img.GetPixel(_img.Width - 52, 3));
                g.FillRectangle(bg, _img.Width - 96, 4, 90, 40);
                var s1 = g.MeasureString(t1, f); var s2 = g.MeasureString(t2, f);
                g.DrawString(t1, f, Brushes.White, _img.Width - 52 - s1.Width / 2, 7);
                g.DrawString(t2, f, Brushes.White, _img.Width - 52 - s2.Width / 2, 25);
            }
            DefWindowProcW(h, m, w, l);
            return IntPtr.Zero;
        }
        if (m == 0x0113) { InvalidateRect(h, IntPtr.Zero, false); return IntPtr.Zero; }
        return DefWindowProcW(h, m, w, l);
    }
}
