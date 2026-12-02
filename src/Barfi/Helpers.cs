using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Barfi.Core.Gfx;
using Microsoft.Win32;
using static Barfi.Native;

namespace Barfi;

internal static class Log
{
    static readonly string PathName = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SnowCrystal", "log.txt");
    public static void Write(string msg)
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PathName)!);
            if (File.Exists(PathName) && new FileInfo(PathName).Length > 512 * 1024) File.Delete(PathName);
            File.AppendAllText(PathName, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {msg}{Environment.NewLine}");
        }
        catch { }
    }
}

/// <summary>Loads a user image (PNG/JPG/GIF/BMP) as a premultiplied sprite for the custom weather theme.</summary>
internal static class ImageLoader
{
    public static Sprite? TryLoad(string? path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
        try
        {
            var bi = new BitmapImage();
            bi.BeginInit();
            bi.UriSource = new Uri(path);
            bi.CacheOption = BitmapCacheOption.OnLoad;
            bi.DecodePixelWidth = 160;
            bi.EndInit();
            var conv = new FormatConvertedBitmap(bi, PixelFormats.Pbgra32, null, 0);
            int w = conv.PixelWidth, h = conv.PixelHeight;
            var px = new uint[w * h];
            conv.CopyPixels(px, w * 4, 0);
            return new Sprite(w, h, px);
        }
        catch (Exception e) { Log.Write("custom image: " + e.Message); return null; }
    }
}

/// <summary>Builds the shovel mouse cursor from our procedurally drawn sprite.</summary>
internal static class CursorFactory
{
    public static IntPtr Shovel(float scale)
    {
        try { return FromSprite(Art.MakeShovel(MathF.Max(1, scale), out int hx, out int hy), hx, hy); }
        catch (Exception e) { Log.Write("cursor: " + e.Message); return LoadCursor(IntPtr.Zero, (IntPtr)IDC_HAND); }
    }

    public static IntPtr Mitten(float scale)
    {
        try { return FromSprite(FunArt.MakeMitten(MathF.Max(1, scale), out int hx, out int hy), hx, hy); }
        catch (Exception e) { Log.Write("cursor: " + e.Message); return LoadCursor(IntPtr.Zero, (IntPtr)IDC_HAND); }
    }

    static IntPtr FromSprite(Sprite spr, int hx, int hy)
    {
        try
        {
            var bmi = new BITMAPINFOHEADER { biSize = (uint)Marshal.SizeOf<BITMAPINFOHEADER>(), biWidth = spr.W, biHeight = -spr.H, biPlanes = 1, biBitCount = 32 };
            var hdc = GetDC(IntPtr.Zero);
            var color = CreateDIBSection(hdc, ref bmi, 0, out IntPtr bits, IntPtr.Zero, 0);
            ReleaseDC(IntPtr.Zero, hdc);
            var straight = new int[spr.Pixels.Length];
            for (int i = 0; i < straight.Length; i++)
            {
                uint c = spr.Pixels[i]; int a = Px.A(c);
                int r = Px.R(c), g = Px.G(c), b = Px.B(c);
                if (a > 0 && a < 255) { r = r * 255 / a; g = g * 255 / a; b = b * 255 / a; }
                straight[i] = (int)((uint)a << 24 | (uint)Math.Min(255, r) << 16 | (uint)Math.Min(255, g) << 8 | (uint)Math.Min(255, b));
            }
            Marshal.Copy(straight, 0, bits, straight.Length);
            var mask = CreateBitmap(spr.W, spr.H, 1, 1, IntPtr.Zero);
            var ii = new ICONINFO { fIcon = false, xHotspot = hx, yHotspot = hy, hbmMask = mask, hbmColor = color };
            var cur = CreateIconIndirect(ref ii);
            DeleteObject(color); DeleteObject(mask);
            return cur;
        }
        catch (Exception e) { Log.Write("cursor: " + e.Message); return LoadCursor(IntPtr.Zero, (IntPtr)IDC_HAND); }
    }
}

/// <summary>Start with Windows via HKCU\...\Run.</summary>
internal static class Autostart
{
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Name = "SnowCrystal";
    const string OldName = "WinTool";
    const string OlderName = "Barfi";

    /// <summary>Removes the pre-rename "Barfi" Run entry; returns true if it was there (so autostart carries over).</summary>
    public static bool RemoveLegacy()
    {
        bool found = false;
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(Key, writable: true);
            if (k == null) return false;
            foreach (var n in new[] { OldName, OlderName })
            {
                if (k.GetValue(n) != null) { k.DeleteValue(n); found = true; }
            }
        }
        catch { }
        return found;
    }

    /// <summary>Copies settings from a previous app name (WinTool, then Barfi) on first run after a rename.</summary>
    public static void MigrateSettings(string newPath)
    {
        try
        {
            if (System.IO.File.Exists(newPath)) return;
            var app = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            foreach (var folder in new[] { OldName, OlderName })
            {
                var old = System.IO.Path.Combine(app, folder, "settings.json");
                if (!System.IO.File.Exists(old)) continue;
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(newPath)!);
                System.IO.File.Copy(old, newPath);
                return;
            }
        }
        catch (Exception e) { Log.Write("migrate: " + e.Message); }
    }

    public static void Set(bool on)
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(Key, writable: true) ?? Registry.CurrentUser.CreateSubKey(Key);
            if (on) k.SetValue(Name, $"\"{Environment.ProcessPath}\" --startup");
            else if (k.GetValue(Name) != null) k.DeleteValue(Name);
        }
        catch (Exception e) { Log.Write("autostart: " + e.Message); }
    }

    public static bool IsSet()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(Key);
            return k?.GetValue(Name) is string s && s.Contains(Environment.ProcessPath ?? "\u0000", StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }
}
