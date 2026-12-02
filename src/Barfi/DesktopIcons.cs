using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Barfi.Core.Gfx;
using static Barfi.Native;

namespace Barfi;

/// <summary>One desktop icon: display name, file-system path (if any) and its cell on screen (physical px).</summary>
internal sealed class IconInfo
{
    public string Name = "";
    public string? Path;
    public RECT Rect;
    public Sprite? Image;
    public int CenterX => (Rect.Left + Rect.Right) / 2;
    public int CenterY => (Rect.Top + Rect.Bottom) / 2;
}

/// <summary>
/// Read-only access to the desktop icons (names, positions, images) via the shell's IFolderView, with a
/// cross-process ListView fallback, plus the ONLY write we ever do: showing/hiding the icon ListView window
/// (exactly what "View > Show desktop icons" does). No file is touched and no icon position is ever changed.
/// </summary>
internal static class DesktopIcons
{
    static string Marker => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SnowCrystal", "icons-hidden.flag");
    static bool _hiddenByUs;

    public static IntPtr ListView()
    {
        var host = Desktop.DesktopHost();
        if (host == IntPtr.Zero) return IntPtr.Zero;
        var def = FindWindowEx(host, IntPtr.Zero, "SHELLDLL_DefView", null);
        return def == IntPtr.Zero ? IntPtr.Zero : FindWindowEx(def, IntPtr.Zero, "SysListView32", null);
    }

    public static bool HiddenByUs => _hiddenByUs;

    /// <summary>Hides the icon ListView (only if it is currently visible). A marker file guarantees a restore on next start.</summary>
    public static bool Hide()
    {
        try
        {
            var lv = ListView();
            if (lv == IntPtr.Zero || !IsWindowVisible(lv)) return false;
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Marker)!);
            File.WriteAllText(Marker, "Snow Crystal hid the desktop icons (robot vacuum). They are shown again on exit or next start.");
            _hiddenByUs = true;
            ShowWindow(lv, SW_HIDE);
            Log.Write("icons: hidden");
            return true;
        }
        catch (Exception e) { Log.Write("icons hide: " + e.Message); return false; }
    }

    /// <summary>Shows the icons again if we hid them (or if a previous run crashed while they were hidden).</summary>
    public static void Show()
    {
        try
        {
            bool marked = File.Exists(Marker);
            if (!_hiddenByUs && !marked) return;
            var lv = ListView();
            if (lv != IntPtr.Zero && !IsWindowVisible(lv)) ShowWindow(lv, SW_SHOWNA);
            _hiddenByUs = false;
            if (marked) File.Delete(Marker);   // our own marker in %APPDATA%\SnowCrystal, never a user file
            Log.Write("icons: shown");
        }
        catch (Exception e) { Log.Write("icons show: " + e.Message); }
    }

    public static void RestoreIfMarked() { if (File.Exists(Marker)) { Log.Write("icons: restoring after previous run"); Show(); } }

    // ------------------------------------------------------------------ enumeration

    public static List<IconInfo> Enumerate(bool images, float scale)
    {
        var lvItems = new List<IconInfo>();
        try { lvItems = EnumerateListView(); } catch (Exception e) { Log.Write("icons lv: " + e.Message); }
        List<IconInfo>? com = null;
        try { com = EnumerateShell(images, scale); } catch (Exception e) { Log.Write("icons shell: " + e.Message); }
        if (com == null || com.Count == 0)
        {
            if (images) foreach (var i in lvItems) i.Image = CaptureScreen(i.Rect);
            return lvItems;
        }
        // prefer the exact ListView item bounds when names match one-to-one
        var byName = new Dictionary<string, List<IconInfo>>(StringComparer.OrdinalIgnoreCase);
        foreach (var i in lvItems) { if (!byName.TryGetValue(i.Name, out var l)) byName[i.Name] = l = new(); l.Add(i); }
        foreach (var c in com)
        {
            if (byName.TryGetValue(c.Name, out var l) && l.Count == 1)
            {
                var r = l[0].Rect;
                if (r.Width > 4 && r.Height > 4 && r.Width < 600 && r.Height < 600) c.Rect = r;
            }
        }
        return com;
    }

    // IFolderView of the desktop: IShellWindows.FindWindowSW(SWC_DESKTOP) -> IShellBrowser -> IShellView -> IFolderView
    static List<IconInfo> EnumerateShell(bool images, float scale)
    {
        var res = new List<IconInfo>();
        var lv = ListView();
        if (lv == IntPtr.Zero) return res;
        var t = Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39"));
        if (t == null) return res;
        object? swObj = null, disp = null, browserObj = null, viewObj = null, folderObj = null;
        try
        {
            swObj = Activator.CreateInstance(t);
            var sw = (IShellWindows)swObj!;
            object loc = 0 /* CSIDL_DESKTOP */, root = null!;
            int hr = sw.FindWindowSW(ref loc, ref root, 8 /* SWC_DESKTOP */, out _, 1 /* SWFO_NEEDDISPATCH */, out disp);
            if (hr != 0 || disp == null) return res;
            var sid = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837");
            var iidBrowser = typeof(IShellBrowser).GUID;
            if (((IOleServiceProvider)disp).QueryService(ref sid, ref iidBrowser, out browserObj) != 0 || browserObj == null) return res;
            if (((IShellBrowser)browserObj).QueryActiveShellView(out viewObj) != 0 || viewObj == null) return res;
            var fv = (IFolderView)viewObj;
            var iidFolder = typeof(IShellFolder).GUID;
            if (fv.GetFolder(ref iidFolder, out folderObj) != 0 || folderObj == null) return res;
            var folder = (IShellFolder)folderObj;
            fv.GetSpacing(out var spacing);
            if (spacing.X <= 0 || spacing.Y <= 0) { spacing.X = (int)(75 * scale); spacing.Y = (int)(100 * scale); }
            if (fv.ItemCount(2 /* SVGIO_ALLVIEW */, out int count) != 0) return res;
            count = Math.Min(count, 400);
            for (int i = 0; i < count; i++)
            {
                if (fv.Item(i, out IntPtr pidl) != 0 || pidl == IntPtr.Zero) continue;
                try
                {
                    if (fv.GetItemPosition(pidl, out var pt) != 0) continue;
                    ClientToScreen(lv, ref pt);
                    var info = new IconInfo
                    {
                        Name = DisplayName(folder, pidl, 0 /* SHGDN_NORMAL */) ?? "",
                        Path = DisplayName(folder, pidl, 0x8000 /* SHGDN_FORPARSING */),
                        Rect = new RECT { Left = pt.X, Top = pt.Y, Right = pt.X + spacing.X, Bottom = pt.Y + spacing.Y },
                    };
                    if (info.Path != null && !(info.Path.Length > 2 && info.Path[1] == ':') && !info.Path.StartsWith(@"\\")) info.Path = null;
                    if (images) info.Image = ItemImage(folder, pidl, info.Name, info.Rect.Width, info.Rect.Height, scale);
                    res.Add(info);
                }
                finally { Marshal.FreeCoTaskMem(pidl); }
            }
        }
        finally
        {
            foreach (var o in new[] { folderObj, viewObj, browserObj, disp, swObj })
                if (o != null && Marshal.IsComObject(o)) try { Marshal.ReleaseComObject(o); } catch { }
        }
        return res;
    }

    static string? DisplayName(IShellFolder f, IntPtr pidl, uint flags)
    {
        IntPtr strret = Marshal.AllocCoTaskMem(1024);
        try
        {
            if (f.GetDisplayNameOf(pidl, flags, strret) != 0) return null;
            var sb = new StringBuilder(1024);
            return StrRetToBuf(strret, pidl, sb, (uint)sb.Capacity) == 0 ? sb.ToString() : null;
        }
        finally { Marshal.FreeCoTaskMem(strret); }
    }

    static Sprite? ItemImage(IShellFolder f, IntPtr pidl, string label, int w, int h, float scale)
    {
        Sprite? icon = null;
        try
        {
            var iid = typeof(IShellItemImageFactory).GUID;
            if (SHCreateItemWithParent(IntPtr.Zero, f, pidl, ref iid, out object fac) == 0 && fac != null)
            {
                try { icon = FactoryImage((IShellItemImageFactory)fac, (int)MathF.Round(48 * scale)); }
                finally { Marshal.ReleaseComObject(fac); }
            }
        }
        catch (Exception e) { Log.Write("icon image: " + e.Message); }
        return Compose(icon, label, w, h, scale);
    }

    /// <summary>An icon/thumbnail for any path (used by the closet's throw animation).</summary>
    public static Sprite? IconFor(string path, int size)
    {
        try
        {
            var iid = typeof(IShellItemImageFactory).GUID;
            if (SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out object fac) == 0 && fac != null)
            {
                try { return FactoryImage((IShellItemImageFactory)fac, size); }
                finally { Marshal.ReleaseComObject(fac); }
            }
        }
        catch (Exception e) { Log.Write("icon for: " + e.Message); }
        return null;
    }

    static Sprite? FactoryImage(IShellItemImageFactory fac, int size)
    {
        if (fac.GetImage(new SIZE(size, size), 0x1 /* BIGGERSIZEOK */, out IntPtr hbm) != 0 || hbm == IntPtr.Zero) return null;
        try { return FromHBitmap(hbm, size); }
        finally { DeleteObject(hbm); }
    }

    static Sprite? FromHBitmap(IntPtr hbm, int size)
    {
        if (GetObject(hbm, Marshal.SizeOf<BITMAP>(), out var bm) == 0 || bm.bmWidth <= 0 || bm.bmHeight <= 0) return null;
        int w = bm.bmWidth, h = Math.Abs(bm.bmHeight);
        var bmi = new BITMAPINFOHEADER { biSize = (uint)Marshal.SizeOf<BITMAPINFOHEADER>(), biWidth = w, biHeight = -h, biPlanes = 1, biBitCount = 32 };
        var px = new uint[w * h];
        var dc = GetDC(IntPtr.Zero);
        try { if (GetDIBits(dc, hbm, 0, (uint)h, px, ref bmi, 0) == 0) return null; }
        finally { ReleaseDC(IntPtr.Zero, dc); }
        bool anyAlpha = false, straight = false;
        foreach (var c in px)
        {
            uint a = c >> 24;
            if (a != 0) anyAlpha = true;
            if (((c >> 16) & 255) > a || ((c >> 8) & 255) > a || (c & 255) > a) straight = true;
        }
        for (int i = 0; i < px.Length; i++)
        {
            uint c = px[i];
            if (!anyAlpha) { px[i] = c | 0xFF000000; continue; }
            if (straight)
            {
                uint a = c >> 24;
                px[i] = a << 24 | (((c >> 16) & 255) * a / 255) << 16 | (((c >> 8) & 255) * a / 255) << 8 | ((c & 255) * a / 255);
            }
        }
        var spr = new Sprite(w, h, px);
        if (w != size && w > 0) spr = spr.Scaled(size / (float)w);
        return spr;
    }

    /// <summary>Icon on top, label below (white with a soft shadow, like the desktop), in a cell of w x h px.</summary>
    static Sprite Compose(Sprite? icon, string label, int w, int h, float scale)
    {
        w = Math.Clamp(w, 16, 400); h = Math.Clamp(h, 16, 400);
        using var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            int iconSize = Math.Min((int)(48 * scale), w - 4);
            if (icon != null)
            {
                using var ib = ToBitmap(icon);
                g.DrawImage(ib, new Rectangle((w - iconSize) / 2, (int)(3 * scale), iconSize, iconSize));
            }
            else
            {
                using var br = new SolidBrush(Color.FromArgb(220, 240, 200, 90));
                g.FillRectangle(br, (w - iconSize) / 2, (int)(3 * scale), iconSize, iconSize);
            }
            using var font = new Font("Segoe UI", 9f * scale, GraphicsUnit.Point);
            var rect = new RectangleF(1, iconSize + 6 * scale, w - 2, h - iconSize - 6 * scale);
            using var fmt = new StringFormat { Alignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
            using var shadow = new SolidBrush(Color.FromArgb(200, 0, 0, 0));
            g.DrawString(label, font, shadow, new RectangleF(rect.X + 1, rect.Y + 1, rect.Width, rect.Height), fmt);
            g.DrawString(label, font, Brushes.White, rect, fmt);
        }
        return FromBitmap(bmp);
    }

    static Bitmap ToBitmap(Sprite s)
    {
        var b = new Bitmap(s.W, s.H, PixelFormat.Format32bppPArgb);
        var d = b.LockBits(new Rectangle(0, 0, s.W, s.H), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
        var tmp = new int[s.Pixels.Length];
        Buffer.BlockCopy(s.Pixels, 0, tmp, 0, tmp.Length * 4);
        for (int y = 0; y < s.H; y++) Marshal.Copy(tmp, y * s.W, d.Scan0 + y * d.Stride, s.W);
        b.UnlockBits(d);
        return b;
    }

    static Sprite FromBitmap(Bitmap b)
    {
        var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
        var tmp = new int[b.Width * b.Height];
        for (int y = 0; y < b.Height; y++) Marshal.Copy(d.Scan0 + y * d.Stride, tmp, y * b.Width, b.Width);
        b.UnlockBits(d);
        var px = new uint[tmp.Length];
        Buffer.BlockCopy(tmp, 0, px, 0, tmp.Length * 4);
        return new Sprite(b.Width, b.Height, px);
    }

    static Sprite? CaptureScreen(RECT r)
    {
        try
        {
            if (r.Width <= 0 || r.Height <= 0 || r.Width > 600 || r.Height > 600) return null;
            using var bmp = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp)) g.CopyFromScreen(r.Left, r.Top, 0, 0, new Size(r.Width, r.Height));
            using var p = bmp.Clone(new Rectangle(0, 0, r.Width, r.Height), PixelFormat.Format32bppPArgb);
            return FromBitmap(p);
        }
        catch { return null; }
    }

    // ------------------------------------------------------------------ ListView fallback (read-only messages)

    const int LVM_GETITEMCOUNT = 0x1004, LVM_GETITEMRECT = 0x100E, LVM_GETITEMTEXTW = 0x1073;

    internal static List<IconInfo> EnumerateListView()
    {
        var res = new List<IconInfo>();
        var lv = ListView();
        if (lv == IntPtr.Zero) return res;
        if (!SendMessageTimeout(lv, LVM_GETITEMCOUNT, IntPtr.Zero, IntPtr.Zero, 0x2, 500, out var cnt)) return res;
        int count = Math.Min((int)(long)cnt, 400);
        if (count <= 0) return res;
        GetWindowThreadProcessId(lv, out uint pid);
        var proc = OpenProcess(0x0008 | 0x0010 | 0x0020 /* VM_OPERATION|VM_READ|VM_WRITE */, false, pid);
        if (proc == IntPtr.Zero) return res;
        const int bufSize = 4096;
        var mem = VirtualAllocEx(proc, IntPtr.Zero, (IntPtr)bufSize, 0x1000 | 0x2000, 0x04);
        try
        {
            if (mem == IntPtr.Zero) return res;
            for (int i = 0; i < count; i++)
            {
                // RECT (left = LVIR_BOUNDS)
                var rc = new byte[16];
                WriteProcessMemory(proc, mem, rc, (IntPtr)16, out _);
                if (!SendMessageTimeout(lv, LVM_GETITEMRECT, (IntPtr)i, mem, 0x2, 300, out var ok) || ok == IntPtr.Zero) continue;
                ReadProcessMemory(proc, mem, rc, (IntPtr)16, out _);
                var r = new RECT { Left = BitConverter.ToInt32(rc, 0), Top = BitConverter.ToInt32(rc, 4), Right = BitConverter.ToInt32(rc, 8), Bottom = BitConverter.ToInt32(rc, 12) };
                var tl = new POINT(r.Left, r.Top); var br = new POINT(r.Right, r.Bottom);
                ClientToScreen(lv, ref tl); ClientToScreen(lv, ref br);
                // LVITEMW at mem+64, text buffer at mem+512 (x64 layout)
                var item = new byte[88];
                BitConverter.GetBytes(0x1).CopyTo(item, 0);                        // mask = LVIF_TEXT
                BitConverter.GetBytes(i).CopyTo(item, 4);
                BitConverter.GetBytes((long)(mem + 512)).CopyTo(item, 24);         // pszText
                BitConverter.GetBytes(260).CopyTo(item, 32);                       // cchTextMax
                WriteProcessMemory(proc, mem + 64, item, (IntPtr)item.Length, out _);
                SendMessageTimeout(lv, LVM_GETITEMTEXTW, (IntPtr)i, mem + 64, 0x2, 300, out var len);
                var text = new byte[520];
                ReadProcessMemory(proc, mem + 512, text, (IntPtr)text.Length, out _);
                int n = Math.Clamp((int)(long)len, 0, 260);
                res.Add(new IconInfo
                {
                    Name = Encoding.Unicode.GetString(text, 0, n * 2),
                    Rect = new RECT { Left = tl.X, Top = tl.Y, Right = br.X, Bottom = br.Y },
                });
            }
        }
        finally
        {
            if (mem != IntPtr.Zero) VirtualFreeEx(proc, mem, IntPtr.Zero, 0x8000);
            CloseHandle(proc);
        }
        return res;
    }

    // ------------------------------------------------------------------ interop

    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int StrRetToBuf(IntPtr pstr, IntPtr pidl, StringBuilder buf, uint cch);
    [DllImport("shell32.dll")] static extern int SHCreateItemWithParent(IntPtr pidlParent, IShellFolder psfParent, IntPtr pidl, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object ppv);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string path, IntPtr pbc, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object ppv);

    [ComImport, Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellWindows
    {
        void _GetTypeInfoCount(); void _GetTypeInfo(); void _GetIDsOfNames(); void _Invoke();
        void _get_Count(); void _Item(); void _NewEnum(); void _Register(); void _RegisterPending(); void _Revoke(); void _OnNavigate(); void _OnActivated();
        [PreserveSig] int FindWindowSW([In, MarshalAs(UnmanagedType.Struct)] ref object pvarloc, [In, MarshalAs(UnmanagedType.Struct)] ref object pvarlocRoot,
            int swClass, out int phwnd, int swfwOptions, [MarshalAs(UnmanagedType.IDispatch)] out object ppdispOut);
    }

    [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IOleServiceProvider
    {
        [PreserveSig] int QueryService(ref Guid guidService, ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppv);
    }

    [ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellBrowser
    {
        void _GetWindow(); void _ContextSensitiveHelp(); void _InsertMenusSB(); void _SetMenuSB(); void _RemoveMenusSB(); void _SetStatusTextSB();
        void _EnableModelessSB(); void _TranslateAcceleratorSB(); void _BrowseObject(); void _GetViewStateStream(); void _GetControlWindow(); void _SendControlMsg();
        [PreserveSig] int QueryActiveShellView([MarshalAs(UnmanagedType.IUnknown)] out object ppshv);
    }

    [ComImport, Guid("CDE725B0-CCC9-4519-917E-325D72FAB4CE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFolderView
    {
        void _GetCurrentViewMode(); void _SetCurrentViewMode();
        [PreserveSig] int GetFolder(ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppv);
        [PreserveSig] int Item(int index, out IntPtr ppidl);
        [PreserveSig] int ItemCount(uint flags, out int count);
        void _Items(); void _GetSelectionMarkedItem(); void _GetFocusedItem();
        [PreserveSig] int GetItemPosition(IntPtr pidl, out POINT pt);
        [PreserveSig] int GetSpacing(out POINT pt);
    }

    [ComImport, Guid("000214E6-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellFolder
    {
        void _ParseDisplayName(); void _EnumObjects(); void _BindToObject(); void _BindToStorage(); void _CompareIDs(); void _CreateViewObject();
        void _GetAttributesOf(); void _GetUIObjectOf();
        [PreserveSig] int GetDisplayNameOf(IntPtr pidl, uint flags, IntPtr pName);
    }

    [ComImport, Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory
    {
        [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr phbm);
    }
}
