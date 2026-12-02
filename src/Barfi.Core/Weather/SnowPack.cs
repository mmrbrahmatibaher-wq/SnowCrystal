using Barfi.Core.Gfx;

namespace Barfi.Core.Weather;

/// <summary>Accumulated snow on one ledge, as a column height map.</summary>
public sealed class SnowPack
{
    public const int Col = 3;
    public readonly long Id;
    public readonly int Left, Right, Top;
    public readonly bool IsGround;
    public float MaxH { get; private set; }
    public readonly float[] H;
    public bool Touched;

    public SnowPack(Ledge l, float maxH)
    {
        Id = l.Id; Left = l.Left; Right = l.Right; Top = l.Top; IsGround = l.IsGround; MaxH = maxH;
        H = new float[Math.Max(2, (Right - Left) / Col + 2)];
    }

    public void SetMaxH(float h) { MaxH = MathF.Max(1, h); }


    public bool Matches(Ledge l) => l.Left == Left && l.Right == Right && l.Top == Top;

    public float HeightAt(float x)
    {
        float f = (x - Left) / Col;
        if (f < 0 || f > H.Length - 1) return 0;
        int i = (int)f; float t = f - i;
        return i + 1 < H.Length ? H[i] * (1 - t) + H[i + 1] * t : H[i];
    }

    public float Total() { float s = 0; foreach (var h in H) s += h; return s * Col; }
    public float Average() => Total() / Math.Max(1, Right - Left);

    private float Cap(int i)
    {
        if (IsGround) return MaxH;
        float distEnd = Math.Min(i, H.Length - 1 - i) * Col;   // snow slides off at the ends of a window
        return MathF.Min(MaxH, distEnd * 0.55f + 1.0f);
    }

    /// <summary>Adds snow volume (px²) around x with some randomness so drifts look irregular.</summary>
    public void Deposit(float x, float volume, Random rnd)
    {
        int i = (int)MathF.Round((x - Left) / Col);
        if (i < 0 || i >= H.Length) return;
        float h = volume / Col;
        float n = 0.6f + (float)rnd.NextDouble() * 0.9f;
        Add(i, h * 0.5f * n); Add(i - 1, h * 0.25f * n); Add(i + 1, h * 0.25f * n);
        Touched = true;
    }

    private void Add(int i, float v)
    {
        if (i < 0 || i >= H.Length) return;
        H[i] = MathF.Min(Cap(i), H[i] + v);
    }

    /// <summary>Angle-of-repose relaxation: steep steps slump towards the neighbours.</summary>
    public void Relax(float slope = 1.1f)
    {
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i + 1 < H.Length; i++)
            {
                float d = H[i] - H[i + 1];
                if (MathF.Abs(d) > slope)
                {
                    float m = (MathF.Abs(d) - slope) * 0.25f * MathF.Sign(d);
                    H[i] -= m; H[i + 1] += m;
                }
            }
        for (int i = 0; i < H.Length; i++) if (H[i] > Cap(i)) H[i] = Cap(i);
    }

    /// <summary>Removes snow inside a circle (shovel). Returns removed volume.</summary>
    public float Erase(float cx, float cy, float r)
    {
        float removed = 0;
        for (int i = 0; i < H.Length; i++)
        {
            float x = Left + i * Col;
            float dx = x - cx;
            if (MathF.Abs(dx) > r) continue;
            float dy = MathF.Sqrt(r * r - dx * dx);
            float bottomOfCircle = cy + dy;            // everything above this y inside the column gets removed
            float topOfCircle = cy - dy;
            float snowTop = Top - H[i];
            if (bottomOfCircle < snowTop || topOfCircle > Top) continue;
            float newH = MathF.Max(0, Top - bottomOfCircle);
            if (topOfCircle > snowTop) newH = MathF.Max(newH, 0); // circle inside drift: still dig down to its bottom
            if (newH < H[i]) { removed += (H[i] - newH) * Col; H[i] = newH; }
        }
        return removed;
    }

    /// <summary>Scoops up to <paramref name="depth"/> of snow from every column in [x0,x1]; returns the volume (px²).</summary>
    public float Take(float x0, float x1, float depth)
    {
        int i0 = Math.Max(0, (int)((x0 - Left) / Col)), i1 = Math.Min(H.Length - 1, (int)((x1 - Left) / Col));
        float v = 0;
        for (int i = i0; i <= i1; i++) { float d = MathF.Min(depth, H[i]); H[i] -= d; v += d * Col; }
        return v;
    }

    public void ClearRange(float x0, float x1, float keep)
    {
        int i0 = Math.Max(0, (int)((x0 - Left) / Col)), i1 = Math.Min(H.Length - 1, (int)((x1 - Left) / Col));
        for (int i = i0; i <= i1; i++) H[i] = MathF.Min(H[i], keep);
    }

    public void Draw(Surface s, List<(int a, int b)> visible)
    {
        uint body = Px.Premul(236, 243, 255, 250);
        uint top = Px.Premul(255, 255, 255, 255);
        uint shade = Px.Premul(196, 212, 236, 255);
        foreach (var (a, b) in visible)
        {
            int x0 = Math.Max(Math.Max(a, Left), 0), x1 = Math.Min(Math.Min(b, Right), s.Width);
            for (int x = x0; x < x1; x++)
            {
                float h = HeightAt(x);
                if (h < 0.35f) continue;
                s.VSpan(x, Top - h, Top, body, top);
                if (h > 3) { s.Blend(x, Top - 1, shade, 150); s.Blend(x, Top - 2, shade, 80); }
            }
        }
    }
}
