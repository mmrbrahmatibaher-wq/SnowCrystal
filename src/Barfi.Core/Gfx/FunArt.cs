namespace Barfi.Core.Gfx;

/// <summary>Procedural sprites for the fun modes: Santa, snowballs/snowmen, robot vacuum + debris + smoke,
/// treasure detector and the closet. Drawn once per DPI scale and cached.</summary>
public sealed class FunArt
{
    public readonly float Scale;
    public readonly Sprite[] Sleigh;                 // Santa + galloping team, facing right
    public readonly Sprite[] SleighL;
    public readonly Sprite[] Presents;
    public readonly Sprite Sparkle, Bokeh;
    public readonly Sprite VacuumShadow;
    public readonly Sprite[] VacuumRot;              // body rotated in 64 steps (0 = facing right)
    public const int VacRotations = 64;
    public readonly Sprite[] Debris;
    public readonly Sprite[] Smoke;
    public readonly Sprite Flash;
    public readonly Sprite Detector;
    public readonly Sprite[] Tree;                   // Christmas tree growth 0..N, last frames twinkle
    public readonly System.Collections.Generic.Dictionary<string, Sprite> Ornaments = new();
    public readonly float VacuumRadius;
    readonly Dictionary<int, Sprite> _balls = new();

    static readonly Dictionary<int, FunArt> Cache = new();
    public static FunArt For(float scale)
    {
        int key = (int)MathF.Round(scale * 100);
        lock (Cache)
        {
            if (!Cache.TryGetValue(key, out var a)) Cache[key] = a = new FunArt(key / 100f);
            return a;
        }
    }

    FunArt(float s)
    {
        Scale = s;
        int nTeam = 0; while (ArtPack.Has("team_" + nTeam)) nTeam++;
        if (nTeam < 1) nTeam = 1;
        Sleigh = new Sprite[nTeam];
        for (int i = 0; i < nTeam; i++) Sleigh[i] = ArtPack.Get("team_" + i, s);
        // the reference sleigh flies to the LEFT; Sleigh[] (right-facing) is its mirror image
        SleighL = Sleigh;
        Sleigh = SleighL.Select(x => x.FlipX()).ToArray();
        Presents = new[]
        {
            MakePresent(s, (0.85f, 0.12f, 0.16f), (1f, 0.85f, 0.3f)), MakePresent(s, (0.15f, 0.55f, 0.25f), (0.95f, 0.15f, 0.2f)),
            MakePresent(s, (0.2f, 0.4f, 0.9f), (1f, 1f, 1f)), MakePresent(s, (0.95f, 0.75f, 0.2f), (0.8f, 0.1f, 0.2f)),
        };
        Sparkle = MakeGlow((int)(14 * s), (1f, 1f, 0.9f), (1f, 0.85f, 0.4f));
        Bokeh = MakeBokeh((int)(40 * s));
        VacuumRadius = 46 * s;
        VacuumShadow = MakeSoftEllipse((int)(VacuumRadius * 2.6f), (int)(VacuumRadius * 2.6f), 0.45f);
        var body = ArtPack.Get("vacuum_top", s);
        VacuumRot = new Sprite[VacRotations];
        for (int i = 0; i < VacRotations; i++) VacuumRot[i] = i == 0 ? body : body.Transform(i * MathF.Tau / VacRotations);
        Debris = MakeDebris(s);
        Smoke = new[] { MakeSmoke(128, 1), MakeSmoke(128, 2), MakeSmoke(128, 3) };
        Flash = MakeGlow(256, (1f, 1f, 0.95f), (1f, 0.7f, 0.25f));
        Detector = MakeDetector(s);
        int nTree = 0; while (ArtPack.Has("tree_" + nTree)) nTree++;
        Tree = new Sprite[nTree];
        for (int i = 0; i < nTree; i++) Tree[i] = ArtPack.Get("tree_" + i, s);
        foreach (var k in new[] { "red", "gold", "blue", "sil", "green", "star" })
            if (ArtPack.Has("orn_" + k)) Ornaments[k] = ArtPack.Get("orn_" + k, s);
    }

    public Sprite? Ornament(string kind) => Ornaments.TryGetValue(kind, out var sp) ? sp : null;


    public Sprite Vacuum(float angle)
    {
        float a = ((angle % MathF.Tau) + MathF.Tau) % MathF.Tau;
        return VacuumRot[(int)MathF.Round(a / MathF.Tau * VacRotations) % VacRotations];
    }

    /// <summary>Snowman (or unfinished stack) from ball radii in pixels, bottom first.</summary>
    public static Sprite MakeSnowman(float[] radii, float s, int seed) => SnowmanArt.Make(radii, s, seed);

    /// <summary>3D-rendered snowball of radius r (pixels). <paramref name="spin"/> is the roll angle in radians
    /// (positive = rolled to the right); the 16 rendered frames turn the ball a full revolution.</summary>
    public Sprite Snowball(float r, float spin = 0)
    {
        int key = Math.Max(2, (int)MathF.Round(r));
        int f = SnowmanArt.BallFrame(spin);
        lock (_balls)
        {
            if (_balls.TryGetValue(key * 64 + f, out var sp)) return sp;
            if (_balls.Count > 800) _balls.Clear();
            return _balls[key * 64 + f] = SnowmanArt.BallSprite(key, f);
        }
    }









    /// <summary>Big text rendered elsewhere (the app draws it with a real font) can be outlined here.</summary>
    static Sprite MakePresent(float s, (float r, float g, float b) box, (float r, float g, float b) rib)
    {
        int w = (int)(26 * s) + 2; var c = new Canvas(w, w + (int)(6 * s));
        float o = 6 * s;
        c.Fill((x, y) => x > 2 * s && x < w - 2 * s && y > o + 4 * s && y < o + w - 2 * s, box.r, box.g, box.b);
        c.Fill((x, y) => x > 1 * s && x < w - 1 * s && y > o + 1 * s && y < o + 7 * s, box.r * 0.85f, box.g * 0.85f, box.b * 0.85f);
        c.Fill((x, y) => MathF.Abs(x - w / 2f) < 2.2f * s && y > o + 1 * s && y < o + w - 2 * s, rib.r, rib.g, rib.b);
        c.Fill((x, y) => MathF.Abs(y - (o + 4 * s)) < 1.6f * s && x > 1 * s && x < w - 1 * s, rib.r, rib.g, rib.b);
        c.Ellipse(w / 2f - 4 * s, o, 4.5f * s, 2.6f * s, -0.5f, rib.r, rib.g, rib.b);
        c.Ellipse(w / 2f + 4 * s, o, 4.5f * s, 2.6f * s, 0.5f, rib.r, rib.g, rib.b);
        return c.ToSprite();
    }

    public static Sprite MakeGlow(int size, (float r, float g, float b) core, (float r, float g, float b) halo)
    {
        int w = Math.Max(4, size); var c = new Canvas(w, w); float cx = w / 2f;
        c.Shade((x, y) =>
        {
            float d = MathF.Sqrt((x - cx) * (x - cx) + (y - cx) * (y - cx)) / cx;
            if (d >= 1) return (0, 0, 0, 0);
            float a = MathF.Pow(1 - d, 2.2f);
            float k = MathF.Pow(1 - d, 6);
            return (halo.r + (core.r - halo.r) * k, halo.g + (core.g - halo.g) * k, halo.b + (core.b - halo.b) * k, a);
        });
        return c.ToSprite();
    }

    static Sprite MakeBokeh(int size)
    {
        int w = Math.Max(8, size); var c = new Canvas(w, w); float cx = w / 2f;
        c.Shade((x, y) =>
        {
            float d = MathF.Sqrt((x - cx) * (x - cx) + (y - cx) * (y - cx)) / (cx - 1);
            if (d >= 1.05f) return (0, 0, 0, 0);
            float edge = Math.Clamp((1.05f - d) * 8, 0, 1);
            float a = (0.35f + 0.35f * MathF.Pow(d, 4)) * edge;
            return (0.95f, 0.97f, 1f, a);
        });
        return c.ToSprite();
    }

    static Sprite MakeSoftEllipse(int w, int h, float alpha)
    {
        var c = new Canvas(w, h); float cx = w / 2f, cy = h / 2f;
        c.Shade((x, y) =>
        {
            float dx = (x - cx) / cx, dy = (y - cy) / cy, d = MathF.Sqrt(dx * dx + dy * dy);
            return d >= 1 ? (0, 0, 0, 0) : (0, 0, 0, alpha * MathF.Pow(1 - d, 1.6f));
        });
        return c.ToSprite();
    }


    static Sprite[] MakeDebris(float s)
    {
        var list = new List<Sprite>();
        // shell shards (dark graphite arcs)
        for (int k = 0; k < 4; k++)
        {
            int w = (int)(26 * s); var c = new Canvas(w, w);
            float a0 = k * 0.7f;
            c.Polygon(new[] { (w * 0.1f, w * 0.3f), (w * 0.85f, w * 0.1f + k * s), (w * 0.9f, w * 0.65f), (w * 0.4f, w * 0.9f), (w * 0.15f, w * 0.7f - k * s) }, 0.18f, 0.18f, 0.2f);
            c.Stroke(w * 0.1f, w * 0.3f, w * 0.85f, w * 0.1f + k * s, 2 * s, 0.6f + a0 * 0.05f, 0.62f, 0.66f);
            list.Add(c.ToSprite());
        }
        // wheels
        for (int k = 0; k < 2; k++)
        {
            int w = (int)(20 * s); var c = new Canvas(w, w);
            c.Circle(w / 2f, w / 2f, w / 2f - 1, 0.08f, 0.08f, 0.09f);
            c.Circle(w / 2f, w / 2f, w / 4.5f, 0.6f, 0.62f, 0.66f);
            for (int i = 0; i < 8; i++) { float a = i * MathF.Tau / 8; c.Stroke(w / 2f + MathF.Cos(a) * w * 0.3f, w / 2f + MathF.Sin(a) * w * 0.3f, w / 2f + MathF.Cos(a) * w * 0.47f, w / 2f + MathF.Sin(a) * w * 0.47f, 1.2f * s, 0.2f, 0.2f, 0.22f); }
            list.Add(c.ToSprite());
        }
        // side brush
        {
            int w = (int)(30 * s); var c = new Canvas(w, w);
            for (int i = 0; i < 3; i++) { float a = i * MathF.Tau / 3; c.Stroke(w / 2f, w / 2f, w / 2f + MathF.Cos(a) * w * 0.46f, w / 2f + MathF.Sin(a) * w * 0.46f, 1.6f * s, 0.85f, 0.85f, 0.9f); }
            c.Circle(w / 2f, w / 2f, 3 * s, 0.2f, 0.2f, 0.22f);
            list.Add(c.ToSprite());
        }
        // circuit board
        {
            int w = (int)(22 * s), h = (int)(14 * s); var c = new Canvas(w, h);
            c.Fill((x, y) => x > 1 && x < w - 1 && y > 1 && y < h - 1, 0.1f, 0.45f, 0.22f);
            for (int i = 0; i < 3; i++) c.Fill((x, y) => x > 3 * s + i * 6 * s && x < 6 * s + i * 6 * s && y > 4 * s && y < 9 * s, 0.1f, 0.1f, 0.1f);
            c.Stroke(2 * s, 11 * s, w - 2 * s, 11 * s, 0.8f * s, 0.9f, 0.75f, 0.3f);
            list.Add(c.ToSprite());
        }
        // bolts / springs / dust bin lid
        for (int k = 0; k < 3; k++)
        {
            int w = (int)(12 * s); var c = new Canvas(w, w);
            if (k == 0) { c.Circle(w / 2f, w / 2f, w / 2.6f, 0.7f, 0.72f, 0.76f); c.Stroke(w * 0.3f, w / 2f, w * 0.7f, w / 2f, 1.2f * s, 0.3f, 0.3f, 0.32f); }
            else if (k == 1) { for (int i = 0; i < 4; i++) c.Stroke(w * 0.2f, w * (0.2f + i * 0.2f), w * 0.8f, w * (0.3f + i * 0.2f), 1.1f * s, 0.75f, 0.75f, 0.8f); }
            else { c.Fill((x, y) => x > 1 && x < w - 1 && y > w * 0.3f && y < w * 0.7f, 0.25f, 0.6f, 1f); }
            list.Add(c.ToSprite());
        }
        // dust clumps
        for (int k = 0; k < 2; k++)
        {
            int w = (int)(16 * s); var c = new Canvas(w, w);
            c.Circle(w / 2f, w / 2f, w / 2.4f, 0.45f, 0.42f, 0.38f, 0.9f);
            c.Circle(w / 2.5f, w / 2.3f, w / 4f, 0.55f, 0.52f, 0.48f, 0.9f);
            list.Add(c.ToSprite());
        }
        return list.ToArray();
    }

    static Sprite MakeSmoke(int size, int seed)
    {
        var c = new Canvas(size, size); float cx = size / 2f;
        var rnd = new Random(seed);
        var blobs = Enumerable.Range(0, 9).Select(_ => (x: cx + (float)(rnd.NextDouble() - 0.5) * size * 0.35f, y: cx + (float)(rnd.NextDouble() - 0.5) * size * 0.35f, r: size * (0.22f + (float)rnd.NextDouble() * 0.14f))).ToArray();
        c.Shade((x, y) =>
        {
            float sum = 0;
            foreach (var b in blobs)
            {
                float d2 = ((x - b.x) * (x - b.x) + (y - b.y) * (y - b.y)) / (b.r * b.r);
                sum += MathF.Exp(-d2 * 2.2f);
            }
            float edge = MathF.Sqrt((x - cx) * (x - cx) + (y - cx) * (y - cx)) / cx;
            float a = (1 - MathF.Exp(-sum * 1.3f)) * Math.Clamp((1 - edge) * 4, 0, 1);
            float l = 0.60f + 0.22f * (1 - y / size) + 0.06f * a;
            return (l, l, l * 1.02f, MathF.Min(1, a * 1.1f) * 0.85f);
        });
        return c.ToSprite();
    }

    static Sprite MakeDetector(float s)
    {
        int w = (int)(120 * s), h = (int)(120 * s); var c = new Canvas(w, h);
        float cx = 30 * s, cy = 30 * s;     // coil centre (the sprite is drawn so this point is at the cursor)
        // shaft
        c.Stroke(cx + 10 * s, cy + 8 * s, 100 * s, 100 * s, 4.5f * s, 0.55f, 0.57f, 0.6f);
        c.Stroke(cx + 10 * s, cy + 8 * s, 100 * s, 100 * s, 1.5f * s, 0.85f, 0.87f, 0.9f, 0.7f);
        // control box with screen
        c.Polygon(new[] { (70 * s, 66 * s), (86 * s, 60 * s), (96 * s, 80 * s), (80 * s, 86 * s) }, 0.12f, 0.12f, 0.14f);
        c.Polygon(new[] { (74 * s, 68 * s), (84 * s, 64 * s), (90 * s, 76 * s), (80 * s, 80 * s) }, 0.25f, 0.85f, 0.45f);
        // handle grip
        c.Stroke(96 * s, 96 * s, 112 * s, 112 * s, 7 * s, 0.1f, 0.1f, 0.1f);
        // coil
        c.Ellipse(cx, cy, 24 * s, 17 * s, -0.4f, 0.1f, 0.1f, 0.12f);
        c.Ellipse(cx, cy, 20 * s, 13.5f * s, -0.4f, 0.98f, 0.8f, 0.15f);
        c.Ellipse(cx, cy, 15 * s, 9.5f * s, -0.4f, 0, 0, 0, 0);
        c.Shade((x, y) =>
        {
            float dx = x - cx, dy = y - cy; float cs = MathF.Cos(-0.4f), sn = MathF.Sin(-0.4f);
            float u = (dx * cs + dy * sn) / (15 * s), v = (-dx * sn + dy * cs) / (9.5f * s);
            return u * u + v * v < 1 ? (0.1f, 0.1f, 0.12f, 0.35f) : (0, 0, 0, 0);
        });
        return c.ToSprite();
    }
    /// <summary>Blue knitted mitten (snowman-building cursor), pixel art. Hotspot at the fingertips.</summary>
    public static Sprite MakeMitten(float s, out int hotX, out int hotY)
    {
        int w = (int)(32 * s); var c = new Canvas(w, w);
        float k = w / 32f;
        c.Ellipse(15 * k, 13 * k, 9 * k, 10 * k, 0.15f, 0.12f, 0.45f, 0.95f);
        c.Ellipse(6 * k, 16 * k, 3.5f * k, 6 * k, -0.6f, 0.12f, 0.45f, 0.95f);
        c.Fill((x, y) => x > 7 * k && x < 24 * k && y > 20 * k && y < 29 * k, 0.12f, 0.45f, 0.95f);
        c.Fill((x, y) => x > 6 * k && x < 25 * k && y > 24 * k && y < 30 * k, 0.85f, 0.92f, 1f);
        for (int i = 0; i < 4; i++) c.Stroke((8 + i * 5) * k, 24.5f * k, (8 + i * 5) * k, 29.5f * k, 1.2f * k, 0.55f, 0.7f, 0.95f);
        // snowflake motif
        for (int i = 0; i < 3; i++) { float a = i * MathF.PI / 3; c.Stroke(15 * k - MathF.Cos(a) * 4 * k, 13 * k - MathF.Sin(a) * 4 * k, 15 * k + MathF.Cos(a) * 4 * k, 13 * k + MathF.Sin(a) * 4 * k, 1.3f * k, 0.9f, 0.95f, 1f); }
        hotX = (int)(14 * k); hotY = (int)(3 * k);
        return c.ToSprite().Pixelate(Math.Max(2, (int)MathF.Round(2 * s)));
    }

    /// <summary>Offset from the detector sprite centre to the coil centre.</summary>
    public Vector2Like DetectorCoil => new(30 * Scale - Detector.W / 2f, 30 * Scale - Detector.H / 2f);
    public readonly record struct Vector2Like(float X, float Y);

}
