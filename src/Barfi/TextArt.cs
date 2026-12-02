using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Barfi.Core.Gfx;

namespace Barfi;

/// <summary>Big outlined cartoon text rendered with GDI+ into a premultiplied sprite.</summary>
internal static class TextArt
{
    public static Sprite Big(string text, float scale)
    {
        float size = 46 * scale;
        using var font = new Font("Segoe UI Black", size, FontStyle.Bold, GraphicsUnit.Pixel);
        SizeF sz;
        using (var tmp = new Bitmap(1, 1)) using (var g0 = Graphics.FromImage(tmp)) sz = g0.MeasureString(text, font);
        int w = (int)sz.Width + (int)(20 * scale), h = (int)sz.Height + (int)(16 * scale);
        using var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Color.Transparent);
            using var path = new GraphicsPath();
            path.AddString(text, font.FontFamily, (int)FontStyle.Bold, size, new PointF(10 * scale, 8 * scale), StringFormat.GenericDefault);
            using var outline = new Pen(Color.FromArgb(255, 120, 10, 20), 7 * scale) { LineJoin = LineJoin.Round };
            g.DrawPath(outline, path);
            using var fill = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(255, 255, 250, 235), Color.FromArgb(255, 255, 70, 60), 90f);
            g.FillPath(fill, path);
        }
        var d = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
        var tmpPx = new int[w * h];
        for (int y = 0; y < h; y++) Marshal.Copy(d.Scan0 + y * d.Stride, tmpPx, y * w, w);
        bmp.UnlockBits(d);
        var px = new uint[w * h]; Buffer.BlockCopy(tmpPx, 0, px, 0, px.Length * 4);
        return new Sprite(w, h, px);
    }
}
