namespace Barfi.Core.Gfx;

/// <summary>Small premultiplied BGRA image.</summary>
public sealed class Sprite
{
    public readonly int W, H;
    public readonly uint[] Pixels;
    public Sprite(int w, int h) { W = w; H = h; Pixels = new uint[w * h]; }
    public Sprite(int w, int h, uint[] px) { W = w; H = h; Pixels = px; }

    /// <summary>Rotated (and optionally horizontally squashed / scaled) copy with bilinear sampling.</summary>
    public Sprite Transform(float angle, float scaleX = 1, float scaleY = 1)
    {
        float c = MathF.Cos(angle), s = MathF.Sin(angle);
        float hw = W * 0.5f * MathF.Abs(scaleX), hh = H * 0.5f * MathF.Abs(scaleY);
        int nw = (int)MathF.Ceiling(MathF.Abs(hw * c) + MathF.Abs(hh * s)) * 2 + 2;
        int nh = (int)MathF.Ceiling(MathF.Abs(hw * s) + MathF.Abs(hh * c)) * 2 + 2;
        var o = new Sprite(nw, nh);
        float sx = scaleX == 0 ? 1e-3f : scaleX, sy = scaleY == 0 ? 1e-3f : scaleY;
        for (int y = 0; y < nh; y++)
            for (int x = 0; x < nw; x++)
            {
                float dx = x + 0.5f - nw * 0.5f, dy = y + 0.5f - nh * 0.5f;
                float u = (dx * c + dy * s) / sx + W * 0.5f - 0.5f;
                float v = (-dx * s + dy * c) / sy + H * 0.5f - 0.5f;
                o.Pixels[y * nw + x] = Sample(u, v);
            }
        return o;
    }

    public Sprite Crop(int x, int y, int w, int h)
    {
        var o = new Sprite(Math.Max(1, w), Math.Max(1, h));
        for (int j = 0; j < o.H; j++)
            for (int i = 0; i < o.W; i++)
            {
                int sx = x + i, sy = y + j;
                if (sx >= 0 && sy >= 0 && sx < W && sy < H) o.Pixels[j * o.W + i] = Pixels[sy * W + sx];
            }
        return o;
    }

    /// <summary>Burnt look: darkened with sooty blotches (deterministic per seed).</summary>
    public Sprite Charred(float k, int seed)
    {
        var o = new Sprite(W, H);
        var rnd = new Random(seed);
        int blotX = rnd.Next(Math.Max(1, W)), blotY = rnd.Next(Math.Max(1, H));
        for (int j = 0; j < H; j++)
            for (int i = 0; i < W; i++)
            {
                uint c = Pixels[j * W + i]; int a = Px.A(c); if (a == 0) continue;
                float d = MathF.Sqrt((i - blotX) * (i - blotX) + (j - blotY) * (j - blotY)) / MathF.Max(4, W * 0.5f);
                float m = k * (0.75f + 0.25f * MathF.Min(1, d)) * (((i * 7 + j * 13) % 5 == 0) ? 0.7f : 1f);
                o.Pixels[j * W + i] = (uint)(a << 24 | (int)(Px.R(c) * m) << 16 | (int)(Px.G(c) * m) << 8 | (int)(Px.B(c) * m));
            }
        return o;
    }

    public Sprite Scaled(float k)
    {
        int nw = Math.Max(1, (int)MathF.Round(W * k)), nh = Math.Max(1, (int)MathF.Round(H * k));
        var o = new Sprite(nw, nh);
        // box filter when shrinking a lot, bilinear otherwise
        int ss = k < 0.999f ? Math.Min(16, (int)MathF.Ceiling(1.5f / k)) : 1;
        for (int y = 0; y < nh; y++)
            for (int x = 0; x < nw; x++)
            {
                int a = 0, r = 0, g = 0, b = 0;
                for (int j = 0; j < ss; j++)
                    for (int i = 0; i < ss; i++)
                    {
                        uint p = Sample((x + (i + 0.5f) / ss) / k - 0.5f, (y + (j + 0.5f) / ss) / k - 0.5f);
                        a += Px.A(p); r += Px.R(p); g += Px.G(p); b += Px.B(p);
                    }
                int n = ss * ss;
                o.Pixels[y * nw + x] = (uint)((a / n) << 24 | (r / n) << 16 | (g / n) << 8 | (b / n));
            }
        return o;
    }

    /// <summary>Pixel-art look: averages k×k blocks (alpha-weighted, then hard-edged alpha) and repeats them. Same size.</summary>
    public Sprite Pixelate(int k)
    {
        if (k <= 1) return this;
        var o = new Sprite(W, H);
        for (int by = 0; by < H; by += k)
            for (int bx = 0; bx < W; bx += k)
            {
                long a = 0, r = 0, g = 0, b = 0; int n = 0;
                for (int y = by; y < Math.Min(H, by + k); y++)
                    for (int x = bx; x < Math.Min(W, bx + k); x++)
                    {
                        uint p = Pixels[y * W + x]; a += Px.A(p); r += Px.R(p); g += Px.G(p); b += Px.B(p); n++;
                    }
                if (a == 0) continue;
                int av = (int)(a / n);
                if (av < 96) continue;                                   // crisp pixel edges
                // un-premultiply the block average, re-premultiply as opaque
                int rr = (int)Math.Min(255, r * 255 / a), gg = (int)Math.Min(255, g * 255 / a), bb2 = (int)Math.Min(255, b * 255 / a);
                uint c = (uint)(255 << 24 | rr << 16 | gg << 8 | bb2);
                for (int y = by; y < Math.Min(H, by + k); y++)
                    for (int x = bx; x < Math.Min(W, bx + k); x++) o.Pixels[y * W + x] = c;
            }
        return o;
    }

    public Sprite FlipX()
    {
        var o = new Sprite(W, H);
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) o.Pixels[y * W + x] = Pixels[y * W + W - 1 - x];
        return o;
    }

    public uint Sample(float u, float v)
    {
        int x0 = (int)MathF.Floor(u), y0 = (int)MathF.Floor(v);
        float fx = u - x0, fy = v - y0;
        uint p00 = At(x0, y0), p10 = At(x0 + 1, y0), p01 = At(x0, y0 + 1), p11 = At(x0 + 1, y0 + 1);
        if ((p00 | p10 | p01 | p11) == 0) return 0;
        float w00 = (1 - fx) * (1 - fy), w10 = fx * (1 - fy), w01 = (1 - fx) * fy, w11 = fx * fy;
        int Ch(int sh) => (int)(((p00 >> sh) & 255) * w00 + ((p10 >> sh) & 255) * w10 + ((p01 >> sh) & 255) * w01 + ((p11 >> sh) & 255) * w11 + 0.5f);
        return (uint)(Ch(24) << 24 | Ch(16) << 16 | Ch(8) << 8 | Ch(0));
    }

    private uint At(int x, int y) => (uint)x < (uint)W && (uint)y < (uint)H ? Pixels[y * W + x] : 0;
}

/// <summary>Floating point drawing canvas used to build sprites with smooth anti-aliasing (4x4 supersampling).</summary>
public sealed class Canvas
{
    public readonly int W, H;
    private readonly float[] _r, _g, _b, _a;
    private const int SS = 4;

    public Canvas(int w, int h) { W = w; H = h; _r = new float[w * h]; _g = new float[w * h]; _b = new float[w * h]; _a = new float[w * h]; }

    public delegate bool Shape(float x, float y);

    /// <summary>Fills an implicit shape with straight color; coverage by supersampling.</summary>
    public void Fill(Shape inside, float r, float g, float b, float a = 1, float x0 = 0, float y0 = 0, float x1 = float.MaxValue, float y1 = float.MaxValue)
    {
        int ix0 = Math.Max(0, (int)x0), iy0 = Math.Max(0, (int)y0);
        int ix1 = Math.Min(W, (int)MathF.Ceiling(MathF.Min(x1, W))), iy1 = Math.Min(H, (int)MathF.Ceiling(MathF.Min(y1, H)));
        for (int y = iy0; y < iy1; y++)
            for (int x = ix0; x < ix1; x++)
            {
                int n = 0;
                for (int j = 0; j < SS; j++)
                    for (int i = 0; i < SS; i++)
                        if (inside(x + (i + 0.5f) / SS, y + (j + 0.5f) / SS)) n++;
                if (n == 0) continue;
                float cov = a * n / (SS * SS);
                int k = y * W + x;
                float inv = 1 - cov;
                _r[k] = r * cov + _r[k] * inv; _g[k] = g * cov + _g[k] * inv; _b[k] = b * cov + _b[k] * inv; _a[k] = cov + _a[k] * inv;
            }
    }

    /// <summary>Per-pixel shader: returns straight rgba to composite over.</summary>
    public void Shade(Func<float, float, (float r, float g, float b, float a)> f)
    {
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                var (r, g, b, a) = f(x + 0.5f, y + 0.5f);
                if (a <= 0) continue;
                int k = y * W + x; float inv = 1 - a;
                _r[k] = r * a + _r[k] * inv; _g[k] = g * a + _g[k] * inv; _b[k] = b * a + _b[k] * inv; _a[k] = a + _a[k] * inv;
            }
    }

    public void Circle(float cx, float cy, float rad, float r, float g, float b, float a = 1) =>
        Fill((x, y) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= rad * rad, r, g, b, a, cx - rad - 1, cy - rad - 1, cx + rad + 1, cy + rad + 1);

    public void Ellipse(float cx, float cy, float rx, float ry, float rot, float r, float g, float b, float a = 1)
    {
        float c = MathF.Cos(rot), s = MathF.Sin(rot); float m = MathF.Max(rx, ry) + 1;
        Fill((x, y) => { float dx = x - cx, dy = y - cy; float u = (dx * c + dy * s) / rx, v = (-dx * s + dy * c) / ry; return u * u + v * v <= 1; },
            r, g, b, a, cx - m, cy - m, cx + m, cy + m);
    }

    public void Polygon((float x, float y)[] pts, float r, float g, float b, float a = 1)
    {
        float minX = pts.Min(p => p.x), maxX = pts.Max(p => p.x), minY = pts.Min(p => p.y), maxY = pts.Max(p => p.y);
        Fill((x, y) => PointInPolygon(pts, x, y), r, g, b, a, minX - 1, minY - 1, maxX + 1, maxY + 1);
    }

    public void Stroke(float x0, float y0, float x1, float y1, float width, float r, float g, float b, float a = 1)
    {
        float hw = width / 2, dx = x1 - x0, dy = y1 - y0, l2 = dx * dx + dy * dy;
        Fill((x, y) =>
        {
            float t = l2 > 0 ? Math.Clamp(((x - x0) * dx + (y - y0) * dy) / l2, 0, 1) : 0;
            float ex = x - x0 - t * dx, ey = y - y0 - t * dy; return ex * ex + ey * ey <= hw * hw;
        }, r, g, b, a, MathF.Min(x0, x1) - hw - 1, MathF.Min(y0, y1) - hw - 1, MathF.Max(x0, x1) + hw + 1, MathF.Max(y0, y1) + hw + 1);
    }

    public static bool PointInPolygon((float x, float y)[] p, float x, float y)
    {
        bool c = false;
        for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            if ((p[i].y > y) != (p[j].y > y) && x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x) c = !c;
        return c;
    }

    public Sprite ToSprite()
    {
        var s = new Sprite(W, H);
        for (int i = 0; i < s.Pixels.Length; i++)
        {
            int a = (int)(Math.Clamp(_a[i], 0, 1) * 255 + 0.5f);
            int r = Math.Min(a, (int)(Math.Clamp(_r[i], 0, 1) * 255 + 0.5f));
            int g = Math.Min(a, (int)(Math.Clamp(_g[i], 0, 1) * 255 + 0.5f));
            int b = Math.Min(a, (int)(Math.Clamp(_b[i], 0, 1) * 255 + 0.5f));
            s.Pixels[i] = (uint)(a << 24 | r << 16 | g << 8 | b);
        }
        return s;
    }
}
