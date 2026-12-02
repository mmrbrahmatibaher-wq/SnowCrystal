using System.Runtime.InteropServices;

namespace Barfi.Core.Gfx;

/// <summary>Premultiplied BGRA32 pixel helpers (memory layout B,G,R,A = uint 0xAARRGGBB).</summary>
public static class Px
{
    public static uint Premul(int r, int g, int b, int a)
    {
        a = Math.Clamp(a, 0, 255);
        r = Math.Clamp(r, 0, 255) * a / 255; g = Math.Clamp(g, 0, 255) * a / 255; b = Math.Clamp(b, 0, 255) * a / 255;
        return (uint)(a << 24 | r << 16 | g << 8 | b);
    }
    public static uint Premul(float r, float g, float b, float a) =>
        Premul((int)(r * 255 + 0.5f), (int)(g * 255 + 0.5f), (int)(b * 255 + 0.5f), (int)(a * 255 + 0.5f));
    public static int A(uint c) => (int)(c >> 24);
    public static int R(uint c) => (int)(c >> 16) & 255;
    public static int G(uint c) => (int)(c >> 8) & 255;
    public static int B(uint c) => (int)c & 255;

    /// <summary>src OVER dst, both premultiplied; src scaled by alpha k (0..256).</summary>
    public static uint Over(uint dst, uint src, int k = 256)
    {
        if (k < 256)
        {
            uint rb = ((src & 0x00FF00FF) * (uint)k >> 8) & 0x00FF00FF;
            uint ag = ((src >> 8) & 0x00FF00FF) * (uint)k & 0xFF00FF00;
            src = rb | ag;
        }
        uint sa = src >> 24;
        if (sa == 0) return dst;
        if (sa == 255) return src;
        uint inv = 255 - sa;
        uint drb = (dst & 0x00FF00FF) * inv;
        uint dag = ((dst >> 8) & 0x00FF00FF) * inv;
        drb = ((drb + 0x00800080 + ((drb >> 8) & 0x00FF00FF)) >> 8) & 0x00FF00FF;
        dag = (dag + 0x00800080 + ((dag >> 8) & 0x00FF00FF)) & 0xFF00FF00;
        return src + (drb | dag);
    }

    /// <summary>Additive (saturating) blend, used for glows.</summary>
    public static uint Add(uint dst, uint src, int k = 256)
    {
        int a = Math.Min(255, A(dst) + (A(src) * k >> 8));
        int r = Math.Min(a, R(dst) + (R(src) * k >> 8));
        int g = Math.Min(a, G(dst) + (G(src) * k >> 8));
        int b = Math.Min(a, B(dst) + (B(src) * k >> 8));
        return (uint)(a << 24 | r << 16 | g << 8 | b);
    }
}

/// <summary>A BGRA premultiplied framebuffer. Either owns its memory or wraps an external buffer (e.g. a DIB section).</summary>
public sealed unsafe class Surface : IDisposable
{
    public int Width { get; }
    public int Height { get; }
    public uint* Ptr { get; private set; }
    private readonly bool _owned;

    public Surface(int w, int h)
    {
        Width = w; Height = h;
        Ptr = (uint*)NativeMemory.AllocZeroed((nuint)(w * h), 4);
        _owned = true;
    }

    public Surface(IntPtr bits, int w, int h)
    {
        Width = w; Height = h; Ptr = (uint*)bits; _owned = false;
    }

    public Span<uint> Pixels => new(Ptr, Width * Height);
    public Span<uint> Row(int y) => new(Ptr + (long)y * Width, Width);

    public void Clear(uint c = 0) => Pixels.Fill(c);

    public void ClearRect(IntRect r, uint c = 0)
    {
        r = r.Intersect(new IntRect(0, 0, Width, Height));
        for (int y = r.Y; y < r.Bottom; y++) Row(y).Slice(r.X, r.W).Fill(c);
    }

    public uint Get(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height ? Ptr[y * Width + x] : 0;

    public void Blend(int x, int y, uint c, int k = 256)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) return;
        uint* p = Ptr + y * Width + x; *p = Px.Over(*p, c, k);
    }

    public void FillRect(int x, int y, int w, int h, uint c)
    {
        var r = new IntRect(x, y, w, h).Intersect(new IntRect(0, 0, Width, Height));
        for (int yy = r.Y; yy < r.Bottom; yy++)
        {
            uint* p = Ptr + yy * Width + r.X;
            for (int xx = 0; xx < r.W; xx++, p++) *p = Px.Over(*p, c);
        }
    }

    /// <summary>Vertical span with fractional top coverage (used for snow drifts).</summary>
    public void VSpan(int x, float yTop, int yBottom, uint c, uint topTint)
    {
        if ((uint)x >= (uint)Width) return;
        int yt = (int)MathF.Floor(yTop);
        float frac = 1 - (yTop - yt);
        int y0 = Math.Max(0, yt);
        int y1 = Math.Min(Height, yBottom);
        for (int y = y0; y < y1; y++)
        {
            uint* p = Ptr + y * Width + x;
            if (y == yt) *p = Px.Over(*p, topTint, (int)(frac * 256));
            else if (y < yt + 2) *p = Px.Over(*p, topTint);
            else *p = Px.Over(*p, c);
        }
    }

    public void DrawSprite(Sprite s, float cx, float cy, float alpha = 1f, bool additive = false)
    {
        int k = (int)(Math.Clamp(alpha, 0, 1) * 256);
        if (k <= 0) return;
        int x0 = (int)MathF.Round(cx - s.W * 0.5f), y0 = (int)MathF.Round(cy - s.H * 0.5f);
        int sx0 = Math.Max(0, -x0), sy0 = Math.Max(0, -y0);
        int sx1 = Math.Min(s.W, Width - x0), sy1 = Math.Min(s.H, Height - y0);
        if (sx0 >= sx1 || sy0 >= sy1) return;
        fixed (uint* sp = s.Pixels)
        {
            for (int sy = sy0; sy < sy1; sy++)
            {
                uint* d = Ptr + (y0 + sy) * Width + x0 + sx0;
                uint* src = sp + sy * s.W + sx0;
                if (additive)
                    for (int sx = sx0; sx < sx1; sx++, d++, src++) { if (*src != 0) *d = Px.Add(*d, *src, k); }
                else
                    for (int sx = sx0; sx < sx1; sx++, d++, src++) { if (*src != 0) *d = Px.Over(*d, *src, k); }
            }
        }
    }

    /// <summary>Draws a sprite rotated by <paramref name="angle"/> and scaled by <paramref name="scale"/> around (cx,cy), bilinear.</summary>
    public void DrawTransformed(Sprite s, float cx, float cy, float angle, float scale, float alpha = 1f, bool additive = false)
    {
        if (scale <= 0.01f || alpha <= 0.004f) return;
        if (MathF.Abs(angle) < 1e-3f && MathF.Abs(scale - 1) < 1e-3f) { DrawSprite(s, cx, cy, alpha, additive); return; }
        DrawSmooth(s, cx, cy, angle, scale, alpha, additive);
    }

    /// <summary>Bilinear draw at a sub-pixel position (no rounding to whole pixels), for slow smooth motion.</summary>
    public void DrawSmooth(Sprite s, float cx, float cy, float angle, float scale, float alpha = 1f, bool additive = false)
    {
        if (scale <= 0.01f || alpha <= 0.004f) return;
        int k = (int)(Math.Clamp(alpha, 0, 1) * 256);
        float c = MathF.Cos(angle), sn = MathF.Sin(angle);
        float hw = s.W * 0.5f * scale, hh = s.H * 0.5f * scale;
        float ex = MathF.Abs(hw * c) + MathF.Abs(hh * sn) + 1, ey = MathF.Abs(hw * sn) + MathF.Abs(hh * c) + 1;
        int x0 = Math.Max(0, (int)(cx - ex)), x1 = Math.Min(Width - 1, (int)(cx + ex));
        int y0 = Math.Max(0, (int)(cy - ey)), y1 = Math.Min(Height - 1, (int)(cy + ey));
        float inv = 1 / scale;
        for (int y = y0; y <= y1; y++)
        {
            uint* d = Ptr + y * Width + x0;
            for (int x = x0; x <= x1; x++, d++)
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                float u = (dx * c + dy * sn) * inv + s.W * 0.5f - 0.5f;
                float v = (-dx * sn + dy * c) * inv + s.H * 0.5f - 0.5f;
                if (u < -1 || v < -1 || u > s.W || v > s.H) continue;
                uint p = s.Sample(u, v);
                if (p == 0) continue;
                *d = additive ? Px.Add(*d, p, k) : Px.Over(*d, p, k);
            }
        }
    }

    /// <summary>Anti-aliased rounded-rectangle outline.</summary>
    public void RoundRectOutline(float x, float y, float w, float h, float radius, float width, uint c)
    {
        float r = MathF.Min(radius, MathF.Min(w, h) / 2);
        Line(x + r, y, x + w - r, y, width, c); Line(x + r, y + h, x + w - r, y + h, width, c);
        Line(x, y + r, x, y + h - r, width, c); Line(x + w, y + r, x + w, y + h - r, width, c);
        const int seg = 6;
        void Arc(float cx, float cy, float a0)
        {
            for (int i = 0; i < seg; i++)
            {
                float t0 = a0 + i * MathF.PI / 2 / seg, t1 = a0 + (i + 1) * MathF.PI / 2 / seg;
                Line(cx + MathF.Cos(t0) * r, cy + MathF.Sin(t0) * r, cx + MathF.Cos(t1) * r, cy + MathF.Sin(t1) * r, width, c);
            }
        }
        Arc(x + w - r, y + r, -MathF.PI / 2); Arc(x + w - r, y + h - r, 0); Arc(x + r, y + h - r, MathF.PI / 2); Arc(x + r, y + r, MathF.PI);
    }

    /// <summary>Fills the whole surface (or a rect) with a translucent colour over existing pixels.</summary>
    public void Tint(IntRect r, uint c)
    {
        r = r.Intersect(new IntRect(0, 0, Width, Height));
        for (int y = r.Y; y < r.Bottom; y++)
        {
            uint* d = Ptr + y * Width + r.X;
            for (int x = 0; x < r.W; x++, d++) *d = Px.Over(*d, c);
        }
    }

    /// <summary>Anti-aliased thick line (distance-to-segment coverage). For short segments.</summary>
    public void Line(float x0, float y0, float x1, float y1, float width, uint c)
    {
        float hw = width * 0.5f;
        int minX = (int)MathF.Floor(MathF.Min(x0, x1) - hw - 1), maxX = (int)MathF.Ceiling(MathF.Max(x0, x1) + hw + 1);
        int minY = (int)MathF.Floor(MathF.Min(y0, y1) - hw - 1), maxY = (int)MathF.Ceiling(MathF.Max(y0, y1) + hw + 1);
        minX = Math.Max(0, minX); minY = Math.Max(0, minY); maxX = Math.Min(Width - 1, maxX); maxY = Math.Min(Height - 1, maxY);
        float dx = x1 - x0, dy = y1 - y0, len2 = dx * dx + dy * dy;
        for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                float px = x + 0.5f - x0, py = y + 0.5f - y0;
                float t = len2 > 0 ? Math.Clamp((px * dx + py * dy) / len2, 0, 1) : 0;
                float ex = px - t * dx, ey = py - t * dy;
                float d = MathF.Sqrt(ex * ex + ey * ey);
                float cov = Math.Clamp(hw + 0.5f - d, 0, 1);
                if (cov > 0) Blend(x, y, c, (int)(cov * 256));
            }
    }

    public void Dispose()
    {
        if (_owned && Ptr != null) { NativeMemory.Free(Ptr); Ptr = null; }
    }
}

public readonly record struct IntRect(int X, int Y, int W, int H)
{
    public int Right => X + W;
    public int Bottom => Y + H;
    public bool IsEmpty => W <= 0 || H <= 0;
    public IntRect Intersect(IntRect o)
    {
        int x = Math.Max(X, o.X), y = Math.Max(Y, o.Y);
        int r = Math.Min(Right, o.Right), b = Math.Min(Bottom, o.Bottom);
        return r > x && b > y ? new IntRect(x, y, r - x, b - y) : new IntRect(0, 0, 0, 0);
    }
    public IntRect Union(IntRect o)
    {
        if (IsEmpty) return o; if (o.IsEmpty) return this;
        int x = Math.Min(X, o.X), y = Math.Min(Y, o.Y);
        return new IntRect(x, y, Math.Max(Right, o.Right) - x, Math.Max(Bottom, o.Bottom) - y);
    }
    public IntRect Inflate(int d) => new(X - d, Y - d, W + 2 * d, H + 2 * d);
}
