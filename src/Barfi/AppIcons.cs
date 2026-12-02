using System;
using System.Drawing;
using System.IO;

namespace Barfi;

/// <summary>The robot-vacuum and closet icons (embedded .ico/.png): tray menu images, window icons and desktop shortcuts.</summary>
internal static class AppIcons
{
    static Stream? Res(string name) =>
        System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Assets/" + name))?.Stream;

    public static Icon? Icon(string name, int size)
    {
        try { using var s = Res(name + ".ico"); return s == null ? null : new Icon(s, size, size); }
        catch (Exception e) { Log.Write("icon " + name + ": " + e.Message); return null; }
    }

    public static Image? MenuImage(string name, int size)
    {
        try
        {
            using var s = Res(name + ".png"); if (s == null) return null;
            using var src = new Bitmap(s);
            var bmp = new Bitmap(size, size);
            using var g = Graphics.FromImage(bmp);
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.DrawImage(src, 0, 0, size, size);
            return bmp;
        }
        catch (Exception e) { Log.Write("menu image " + name + ": " + e.Message); return null; }
    }

    public static System.Windows.Media.ImageSource? WpfImage(string name)
    {
        try { return new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Assets/" + name + ".png")); }
        catch { return null; }
    }

    /// <summary>Gives a native window the icon (title bar / Alt+Tab).</summary>
    public static void SetWindowIcon(IntPtr hwnd, string name)
    {
        var small = Icon(name, 16); var big = Icon(name, 32);
        if (small != null) Native.SendMessage(hwnd, 0x80 /* WM_SETICON */, (IntPtr)0, small.Handle);
        if (big != null) Native.SendMessage(hwnd, 0x80, (IntPtr)1, big.Handle);
        // keep the Icon objects alive with the process (handles must stay valid)
        Keep.Add(small); Keep.Add(big);
    }
    static readonly System.Collections.Generic.List<Icon?> Keep = new();

    /// <summary>Creates (or refreshes) a desktop shortcut that starts Snow Crystal with the given switch.
    /// Only ever writes this one .lnk on the Desktop plus its icon file under %APPDATA%\SnowCrystal\icons.</summary>
    public static string? CreateDesktopShortcut(string name, string title, string args)
    {
        try
        {
            string exe = Environment.ProcessPath ?? throw new InvalidOperationException("no exe path");
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SnowCrystal", "icons");
            Directory.CreateDirectory(dir);
            string ico = Path.Combine(dir, name + ".ico");
            using (var s = Res(name + ".ico")) if (s != null) using (var f = File.Create(ico)) s.CopyTo(f);
            string lnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), title + ".lnk");
            var t = Type.GetTypeFromProgID("WScript.Shell") ?? throw new InvalidOperationException("WScript.Shell missing");
            dynamic sh = Activator.CreateInstance(t)!;
            dynamic sc = sh.CreateShortcut(lnk);
            sc.TargetPath = exe; sc.Arguments = args; sc.IconLocation = ico + ",0";
            sc.Description = title + " (Snow Crystal)"; sc.WorkingDirectory = Path.GetDirectoryName(exe);
            sc.Save();
            Log.Write("shortcut: " + lnk);
            return lnk;
        }
        catch (Exception e) { Log.Write("shortcut " + name + ": " + e.Message); return null; }
    }
}
