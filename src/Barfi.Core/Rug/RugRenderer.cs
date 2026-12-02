using System.Numerics;
using Barfi.Core.Gfx;

namespace Barfi.Core.Rug;

/// <summary>Software rasteriser for the cloth mesh: perspective projection, z-buffer, mip-mapped texture,
/// Lambert lighting for wrinkles/folds, a lighter woven backside, and a soft drop shadow.</summary>
public sealed class RugRenderer
{
    public readonly RugTexture Tex;
    public float CameraDistance = 2200;
    public Vector2 Center;
    Vector2[] _scr = Array.Empty<Vector2>();
    Vector3[] _n = Array.Empty<Vector3>();
    float[] _z = Array.Empty<float>();
    byte[] _shadow = Array.Empty<byte>();
    static readonly Vector3 Light = Vector3.Normalize(new Vector3(-0.45f, -0.55f, 0.85f));
    public IntRect LastRect { get; private set; }

    public RugRenderer(RugTexture tex) { Tex = tex; }

    public Vector2 Project(Vector3 p)
    {
        float k = CameraDistance / MathF.Max(200, CameraDistance - p.Z);
        return new Vector2(Center.X + (p.X - Center.X) * k, Center.Y + (p.Y - Center.Y) * k);
    }

    public Vector3 Unproject(Vector2 s, float z)
    {
        float k = CameraDistance / MathF.Max(200, CameraDistance - z);
        return new Vector3(Center.X + (s.X - Center.X) / k, Center.Y + (s.Y - Center.Y) / k, z);
    }

    public Vector2 ScreenOf(int node) => _scr[node];

    /// <summary>Nearest node in screen space (after the last render or a Prepare call).</summary>
    public int NearestScreen(Cloth c, Vector2 s)
    {
        Prepare(c);
        int best = 0; float bd = float.MaxValue;
        for (int k = 0; k < _scr.Length; k++)
        {
            float d = Vector2.DistanceSquared(_scr[k], s) - c.P[k].Z * 2;   // prefer the top layer of a fold
            if (d < bd) { bd = d; best = k; }
        }
        return best;
    }

    void Prepare(Cloth c)
    {
        int n = c.P.Length;
        if (_scr.Length != n) { _scr = new Vector2[n]; _n = new Vector3[n]; }
        for (int k = 0; k < n; k++) _scr[k] = Project(c.P[k]);
        for (int j = 0; j < c.NY; j++)
            for (int i = 0; i < c.NX; i++)
            {
                var dx = c.P[c.Idx(Math.Min(i + 1, c.NX - 1), j)] - c.P[c.Idx(Math.Max(i - 1, 0), j)];
                var dy = c.P[c.Idx(i, Math.Min(j + 1, c.NY - 1))] - c.P[c.Idx(i, Math.Max(j - 1, 0))];
                var nn = Vector3.Cross(dx, dy);
                _n[c.Idx(i, j)] = nn.LengthSquared() > 1e-8f ? Vector3.Normalize(nn) : Vector3.UnitZ;
            }
    }

    /// <summary>Screen rect the rug (and shadow) currently occupies.</summary>
    public IntRect Footprint(Cloth c, float pad = 24)
    {
        Prepare(c);
        float a = float.MaxValue, b = float.MaxValue, cc = float.MinValue, d = float.MinValue;
        for (int k = 0; k < _scr.Length; k++)
        {
            var s = _scr[k]; float z = c.P[k].Z;
            a = MathF.Min(a, s.X); b = MathF.Min(b, s.Y); cc = MathF.Max(cc, s.X + z * 0.3f + pad); d = MathF.Max(d, s.Y + z * 0.4f + pad);
        }
        int x0 = (int)MathF.Floor(a - pad), y0 = (int)MathF.Floor(b - pad);
        return new IntRect(x0, y0, (int)MathF.Ceiling(cc) - x0, (int)MathF.Ceiling(d) - y0);
    }

    public IntRect Render(Surface s, Cloth c, float shadowStrength = 0.42f)
    {
        var rect = Footprint(c).Intersect(new IntRect(0, 0, s.Width, s.Height));
        LastRect = rect;
        if (rect.IsEmpty) return rect;
        int rw = rect.W, rh = rect.H;
        if (_z.Length < rw * rh) { _z = new float[rw * rh]; _shadow = new byte[rw * rh]; }
        Array.Fill(_z, float.MinValue, 0, rw * rh);
        Array.Clear(_shadow, 0, rw * rh);

        // --- shadow mask
        float sc = c.Spacing / 20f;
        Vector2 off = new(2.0f * sc + 1, 3.0f * sc + 1);
        for (int j = 0; j + 1 < c.NY; j++)
            for (int i = 0; i + 1 < c.NX; i++)
            {
                Vector2 S(int ii, int jj) { var p = c.P[c.Idx(ii, jj)]; return new Vector2(p.X + p.Z * 0.28f, p.Y + p.Z * 0.38f) + off - new Vector2(rect.X, rect.Y); }
                var a = S(i, j); var b = S(i + 1, j); var d = S(i, j + 1); var e = S(i + 1, j + 1);
                FillMask(a, b, e, rw, rh); FillMask(a, e, d, rw, rh);
            }
        BoxBlur(_shadow, rw, rh, Math.Max(2, (int)(4 * sc)));
        BoxBlur(_shadow, rw, rh, Math.Max(2, (int)(4 * sc)));
        int shK = (int)(shadowStrength * 256);
        unsafe
        {
            for (int y = 0; y < rh; y++)
            {
                uint* row = s.Ptr + (rect.Y + y) * s.Width + rect.X;
                for (int x = 0; x < rw; x++)
                {
                    int m = _shadow[y * rw + x];
                    if (m == 0) continue;
                    row[x] = Px.Over(row[x], (uint)((m * shK >> 8) << 24));
                }
            }
        }

        // --- cloth
        float texelsPerPixel = Tex.Width / MathF.Max(1, c.Width);
        int level = Math.Clamp((int)MathF.Floor(MathF.Log2(MathF.Max(1, texelsPerPixel * 0.9f))), 0, Tex.Front.Length - 1);
        var front = Tex.Front[level]; var back = Tex.Back[level];
        for (int j = 0; j + 1 < c.NY; j++)
            for (int i = 0; i + 1 < c.NX; i++)
            {
                int k00 = c.Idx(i, j), k10 = c.Idx(i + 1, j), k01 = c.Idx(i, j + 1), k11 = c.Idx(i + 1, j + 1);
                var uv00 = Cloth.ToUv(i, j, c.NX, c.NY); var uv11 = Cloth.ToUv(i + 1, j + 1, c.NX, c.NY);
                var uv10 = new Vector2(uv11.X, uv00.Y); var uv01 = new Vector2(uv00.X, uv11.Y);
                Tri(s, rect, c, k00, k10, k11, uv00, uv10, uv11, front, back);
                Tri(s, rect, c, k00, k11, k01, uv00, uv11, uv01, front, back);
            }
        return rect;
    }

    void FillMask(Vector2 a, Vector2 b, Vector2 c, int w, int h)
    {
        int x0 = Math.Max(0, (int)MathF.Floor(MathF.Min(a.X, MathF.Min(b.X, c.X)))), x1 = Math.Min(w - 1, (int)MathF.Ceiling(MathF.Max(a.X, MathF.Max(b.X, c.X))));
        int y0 = Math.Max(0, (int)MathF.Floor(MathF.Min(a.Y, MathF.Min(b.Y, c.Y)))), y1 = Math.Min(h - 1, (int)MathF.Ceiling(MathF.Max(a.Y, MathF.Max(b.Y, c.Y))));
        float area = Edge(a, b, c);
        if (MathF.Abs(area) < 1e-4f) return;
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float w0 = Edge(b, c, p) / area, w1 = Edge(c, a, p) / area, w2 = Edge(a, b, p) / area;
                if (w0 >= 0 && w1 >= 0 && w2 >= 0) _shadow[y * w + x] = 255;
            }
    }

    static float Edge(Vector2 a, Vector2 b, Vector2 p) => (b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X);

    static void BoxBlur(byte[] m, int w, int h, int r)
    {
        var tmp = new byte[w * h];
        for (int y = 0; y < h; y++)
        {
            int sum = 0, row = y * w;
            for (int x = -r; x <= r; x++) sum += m[row + Math.Clamp(x, 0, w - 1)];
            for (int x = 0; x < w; x++)
            {
                tmp[row + x] = (byte)(sum / (2 * r + 1));
                sum += m[row + Math.Min(x + r + 1, w - 1)] - m[row + Math.Max(x - r, 0)];
            }
        }
        for (int x = 0; x < w; x++)
        {
            int sum = 0;
            for (int y = -r; y <= r; y++) sum += tmp[Math.Clamp(y, 0, h - 1) * w + x];
            for (int y = 0; y < h; y++)
            {
                m[y * w + x] = (byte)(sum / (2 * r + 1));
                sum += tmp[Math.Min(y + r + 1, h - 1) * w + x] - tmp[Math.Max(y - r, 0) * w + x];
            }
        }
    }

    unsafe void Tri(Surface s, IntRect rect, Cloth c, int ia, int ib, int ic, Vector2 ua, Vector2 ub, Vector2 uc, RugTexture.Level front, RugTexture.Level back)
    {
        Vector2 a = _scr[ia] - new Vector2(rect.X, rect.Y), b = _scr[ib] - new Vector2(rect.X, rect.Y), cc = _scr[ic] - new Vector2(rect.X, rect.Y);
        float area = Edge(a, b, cc);
        if (MathF.Abs(area) < 1e-5f) return;
        bool isBack = area < 0;
        var tex = isBack ? back : front;
        float za = c.P[ia].Z, zb = c.P[ib].Z, zc = c.P[ic].Z;
        float bias = isBack ? 0.6f : 0f;   // layers are physically separated (self-collision); tiny tie-break only
        Vector3 na = _n[ia], nb = _n[ib], nc = _n[ic];
        if (isBack) { na = -na; nb = -nb; nc = -nc; }
        // when viewed from behind the normal faces away: flip so lighting matches the visible side
        int rw = rect.W, rh = rect.H;
        int x0 = Math.Max(0, (int)MathF.Floor(MathF.Min(a.X, MathF.Min(b.X, cc.X)))), x1 = Math.Min(rw - 1, (int)MathF.Ceiling(MathF.Max(a.X, MathF.Max(b.X, cc.X))));
        int y0 = Math.Max(0, (int)MathF.Floor(MathF.Min(a.Y, MathF.Min(b.Y, cc.Y)))), y1 = Math.Min(rh - 1, (int)MathF.Ceiling(MathF.Max(a.Y, MathF.Max(b.Y, cc.Y))));
        float inv = 1 / area;
        const float flat = 0.58f + 0.52f * 0.85f / 1.0f;
        for (int y = y0; y <= y1; y++)
        {
            uint* row = s.Ptr + (rect.Y + y) * s.Width + rect.X;
            for (int x = x0; x <= x1; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float w0 = Edge(b, cc, p) * inv, w1 = Edge(cc, a, p) * inv, w2 = Edge(a, b, p) * inv;
                if (w0 < -1e-4f || w1 < -1e-4f || w2 < -1e-4f) continue;
                float z = w0 * za + w1 * zb + w2 * zc + bias;
                int zi = y * rw + x;
                if (z <= _z[zi]) continue;
                float u = w0 * ua.X + w1 * ub.X + w2 * uc.X, v = w0 * ua.Y + w1 * ub.Y + w2 * uc.Y;
                uint t = RugTexture.SampleBilinear(tex, u, v);
                int ta = (int)(t >> 24);
                if (ta < 8) continue;
                var n = w0 * na + w1 * nb + w2 * nc;
                float len = n.Length();
                float d = len > 1e-5f ? Vector3.Dot(n / len, Light) : 0.85f;
                float shade = (0.58f + 0.52f * MathF.Max(0, d)) / flat;
                // slight darkening of lifted parts that face away from the light, slight sheen on ridges
                shade = Math.Clamp(shade, 0.35f, 1.25f);
                int k = (int)(shade * 256);
                uint r = Math.Min((uint)ta, ((t >> 16) & 255) * (uint)k >> 8), g = Math.Min((uint)ta, ((t >> 8) & 255) * (uint)k >> 8), bb = Math.Min((uint)ta, (t & 255) * (uint)k >> 8);
                uint col = (uint)ta << 24 | r << 16 | g << 8 | bb;
                row[x] = ta >= 250 ? col : Px.Over(row[x], col);
                if (ta > 128) _z[zi] = z;
            }
        }
    }
}
