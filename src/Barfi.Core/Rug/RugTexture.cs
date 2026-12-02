using System.IO.Compression;
using Barfi.Core.Gfx;

namespace Barfi.Core.Rug;

/// <summary>The rug's front (pile) and back (woven) textures with mip levels. Pixels are premultiplied BGRA.</summary>
public sealed class RugTexture
{
    public sealed class Level { public int W, H; public uint[] Px = Array.Empty<uint>(); }
    public readonly Level[] Front, Back;
    public int Width => Front[0].W;
    public int Height => Front[0].H;
    /// <summary>Fraction of the texture width taken by each fringe.</summary>
    public readonly float FringeU;

    public RugTexture(int w, int h, byte[] rgba, int fringePx)
    {
        var f = new Level { W = w, H = h, Px = new uint[w * h] };
        for (int i = 0; i < w * h; i++)
            f.Px[i] = Px.Premul(rgba[i * 4], rgba[i * 4 + 1], rgba[i * 4 + 2], rgba[i * 4 + 3]);
        var b = MakeBack(f, fringePx);
        Front = Mips(f); Back = Mips(b);
        FringeU = fringePx / (float)w;
    }

    public static RugTexture LoadEmbedded()
    {
        using var s = typeof(RugTexture).Assembly.GetManifestResourceStream("Barfi.Core.rug.rgba.z")
            ?? throw new InvalidOperationException("rug texture resource missing");
        using var z = new ZLibStream(s, CompressionMode.Decompress);
        using var ms = new MemoryStream();
        z.CopyTo(ms);
        var all = ms.ToArray();
        int w = BitConverter.ToInt32(all, 0), h = BitConverter.ToInt32(all, 4);
        return new RugTexture(w, h, all.AsSpan(8).ToArray(), 56);
    }

    static Level MakeBack(Level f, int fringe)
    {
        var b = new Level { W = f.W, H = f.H, Px = new uint[f.Px.Length] };
        for (int y = 0; y < f.H; y++)
            for (int x = 0; x < f.W; x++)
            {
                uint c = f.Px[y * f.W + x];
                int a = Px.A(c);
                if (x < fringe || x >= f.W - fringe) { b.Px[y * f.W + x] = c; continue; }
                // the back: a dark jute/cotton woven backing; the knot design only shows through faintly
                float r = Px.R(c), g = Px.G(c), bl = Px.B(c);
                float l = 0.3f * r + 0.59f * g + 0.11f * bl;
                float design = (l - 110) * 0.28f;                       // faded, colourless ghost of the pattern
                uint hsh = (uint)((x / 3) * 73856093 ^ (y / 3) * 19349663); hsh ^= hsh >> 13; hsh *= 0x5bd1e995; hsh ^= hsh >> 15;
                float noise = ((hsh & 255) / 255f - 0.5f) * 14;
                bool warp = (x % 6) < 3, weft = (y % 6) < 3;
                float weave = (warp ^ weft) ? 10 : -10;                  // basket-weave checker of threads
                if (x % 6 == 0 || y % 6 == 0) weave -= 16;               // thread gaps
                float baseL = design + noise + weave;
                b.Px[y * f.W + x] = Px.Premul(Math.Clamp((int)(112 + baseL), 0, 255), Math.Clamp((int)(92 + baseL * 0.9f), 0, 255), Math.Clamp((int)(66 + baseL * 0.75f), 0, 255), a);
            }
        return b;
    }

    static Level[] Mips(Level l0)
    {
        var res = new List<Level> { l0 };
        var cur = l0;
        while (cur.W > 64 && res.Count < 6)
        {
            var n = new Level { W = cur.W / 2, H = cur.H / 2 };
            n.Px = new uint[n.W * n.H];
            for (int y = 0; y < n.H; y++)
                for (int x = 0; x < n.W; x++)
                {
                    uint a = cur.Px[(2 * y) * cur.W + 2 * x], b = cur.Px[(2 * y) * cur.W + 2 * x + 1];
                    uint c = cur.Px[(2 * y + 1) * cur.W + 2 * x], d = cur.Px[(2 * y + 1) * cur.W + 2 * x + 1];
                    int Avg(int sh) => (int)((((a >> sh) & 255) + ((b >> sh) & 255) + ((c >> sh) & 255) + ((d >> sh) & 255) + 2) / 4);
                    n.Px[y * n.W + x] = (uint)(Avg(24) << 24 | Avg(16) << 16 | Avg(8) << 8 | Avg(0));
                }
            res.Add(n); cur = n;
        }
        return res.ToArray();
    }

    public static uint SampleBilinear(Level l, float u, float v)
    {
        float fx = u * l.W - 0.5f, fy = v * l.H - 0.5f;
        int x0 = (int)MathF.Floor(fx), y0 = (int)MathF.Floor(fy);
        float tx = fx - x0, ty = fy - y0;
        int x1 = Math.Min(x0 + 1, l.W - 1), y1 = Math.Min(y0 + 1, l.H - 1);
        x0 = Math.Clamp(x0, 0, l.W - 1); y0 = Math.Clamp(y0, 0, l.H - 1);
        uint p00 = l.Px[y0 * l.W + x0], p10 = l.Px[y0 * l.W + x1], p01 = l.Px[y1 * l.W + x0], p11 = l.Px[y1 * l.W + x1];
        int itx = (int)(tx * 256), ity = (int)(ty * 256);
        uint Lerp(uint a, uint b, int t)
        {
            uint rb = (((a & 0xFF00FF) * (uint)(256 - t) + (b & 0xFF00FF) * (uint)t) >> 8) & 0xFF00FF;
            uint ag = ((((a >> 8) & 0xFF00FF) * (uint)(256 - t) + ((b >> 8) & 0xFF00FF) * (uint)t)) & 0xFF00FF00;
            return rb | ag;
        }
        return Lerp(Lerp(p00, p10, itx), Lerp(p01, p11, itx), ity);
    }
}
