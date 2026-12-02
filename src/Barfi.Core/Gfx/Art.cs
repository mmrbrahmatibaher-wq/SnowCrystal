namespace Barfi.Core.Gfx;

/// <summary>Procedurally drawn sprites (snowflakes, leaves, petals, bulbs, penguins, snowman, plow, shovel).
/// Everything is drawn once per DPI scale and cached.</summary>
public sealed class Art
{
    public readonly float Scale;
    public readonly Sprite[] Flakes;               // index = radius*2 (half-pixel steps), soft discs
    public readonly Sprite[][] Crystals;           // [shape 0..3][same radius index], 6-branch flakes
    public readonly Sprite[][][] Leaves;           // [variant][flip][rotation]
    public readonly Sprite[][][] Petals;
    public readonly Sprite Firefly;
    public readonly Sprite BeaconGlow, BeaconBeam, BeaconBeamL, Sparkle;
    public readonly Sprite[] BulbOn, BulbOff, BulbGlow;
    public readonly Sprite[] PenguinSlide, PenguinSlideL;
    public readonly Sprite? PenguinDive, PenguinDiveL;
    public readonly Sprite[] PlowFrames = System.Array.Empty<Sprite>();
    public readonly Sprite Snowman, Plow, Mound;
    public readonly Sprite[] PenguinWalk, PenguinWalkL;   // 8-frame waddle (3D renders), facing right / left
    public readonly Sprite[] Bokeh;                // out-of-focus near flakes, index = radius (DIP)
    public const int Rotations = 24;
    public static readonly float[] FlipScales = { 1f, 0.72f, 0.42f, 0.16f };

    public static readonly (float r, float g, float b)[] BulbColors =
    {
        (1.00f, 0.18f, 0.20f), (0.20f, 0.85f, 0.35f), (1.00f, 0.78f, 0.20f), (0.25f, 0.55f, 1.00f), (1.00f, 0.40f, 0.85f), (0.30f, 0.95f, 0.95f)
    };

    private static readonly Dictionary<int, Art> Cache = new();
    public static Art For(float scale)
    {
        int key = (int)MathF.Round(scale * 100);
        lock (Cache)
        {
            if (!Cache.TryGetValue(key, out var a)) Cache[key] = a = new Art(key / 100f);
            return a;
        }
    }

    private Art(float scale)
    {
        Scale = scale;
        Flakes = new Sprite[24];
        for (int i = 1; i < Flakes.Length; i++) Flakes[i] = MakeFlake(i * 0.5f * scale);
        Flakes[0] = Flakes[1];
        Crystals = new Sprite[4][];
        for (int v = 0; v < 4; v++)
        {
            Crystals[v] = new Sprite[Flakes.Length];
            for (int i = 1; i < Flakes.Length; i++)
                Crystals[v][i] = i < 3 ? Flakes[i] : MakeCrystal(i * 0.5f * scale, v * 17 + i);
            Crystals[v][0] = Crystals[v][1];
        }
        Bokeh = new Sprite[16];
        for (int i = 1; i < Bokeh.Length; i++) Bokeh[i] = MakeBokeh(i * scale);
        Bokeh[0] = Bokeh[1];
        var leafCols = new (float, float, float)[] { (0.90f, 0.42f, 0.08f), (0.78f, 0.16f, 0.08f), (0.95f, 0.72f, 0.14f), (0.62f, 0.33f, 0.10f) };
        Leaves = new Sprite[leafCols.Length * 2][][];
        for (int i = 0; i < leafCols.Length; i++)
        {
            Leaves[i * 2] = Tumble(MakeMaple(22 * scale, leafCols[i]));
            Leaves[i * 2 + 1] = Tumble(MakeOval(20 * scale, leafCols[i]));
        }
        Petals = new[]
        {
            Tumble(MakePetal(12 * scale, (1.0f, 0.78f, 0.86f))),
            Tumble(MakePetal(11 * scale, (1.0f, 0.88f, 0.92f))),
            Tumble(MakePetal(12 * scale, (0.98f, 0.66f, 0.78f))),
        };
        Firefly = MakeGlow(16 * scale, (1.0f, 1.0f, 0.75f), (0.65f, 1.0f, 0.3f), 1.6f);
        BeaconGlow = MakeGlow(13 * scale, (1.0f, 0.85f, 0.45f), (1.0f, 0.45f, 0.05f), 0.9f);
        BeaconBeam = MakeBeam(scale); BeaconBeamL = BeaconBeam.FlipX();
        Sparkle = MakeGlow(11 * scale, (1.0f, 1.0f, 0.92f), (1.0f, 0.82f, 0.45f), 0.8f);
        BulbOn = new Sprite[BulbColors.Length]; BulbOff = new Sprite[BulbColors.Length]; BulbGlow = new Sprite[BulbColors.Length];
        for (int i = 0; i < BulbColors.Length; i++)
        {
            BulbOn[i] = MakeBulb(scale, BulbColors[i], true);
            BulbOff[i] = MakeBulb(scale, BulbColors[i], false);
            var c = BulbColors[i];
            BulbGlow[i] = MakeGlow(20 * scale, (1, 1, 1), c, 0.9f);
        }
        int px = PixelSize(scale);
        int nPg = 0; while (ArtPack.Has("penguin_" + nPg)) nPg++;
        if (nPg < 1) nPg = 1;
        PenguinWalk = new Sprite[nPg];
        for (int i = 0; i < nPg; i++) PenguinWalk[i] = ArtPack.Get("penguin_" + i, scale * 0.92f);
        PenguinWalkL = PenguinWalk.Select(p => p.FlipX()).ToArray();
        int nSlide = 0; while (ArtPack.Has("penguin_slide_" + nSlide)) nSlide++;
        if (nSlide > 0)
        {
            PenguinSlide = new Sprite[nSlide];
            for (int i = 0; i < nSlide; i++) PenguinSlide[i] = ArtPack.Get("penguin_slide_" + i, scale * 0.92f);
        }
        else
            PenguinSlide = new[] { ArtPack.Has("penguin_slide") ? ArtPack.Get("penguin_slide", scale * 0.92f) : ArtPack.Get("penguin_0", scale * 0.92f) };
        PenguinSlideL = System.Array.ConvertAll(PenguinSlide, x => x.FlipX());
        if (ArtPack.Has("penguin_dive")) { PenguinDive = ArtPack.Get("penguin_dive", scale * 0.92f); PenguinDiveL = PenguinDive.FlipX(); }
        Snowman = SnowmanArt.Make(new[] { 17 * scale, 13 * scale, 10 * scale }, scale, 7);
        Plow = ArtPack.Has("plow_0") ? ArtPack.Get("plow_0", scale) : MakePlow(scale).Pixelate(px);
        { int np = 0; while (ArtPack.Has("plow_" + np)) np++; if (np > 1) { PlowFrames = new Sprite[np]; for (int i = 0; i < np; i++) PlowFrames[i] = ArtPack.Get("plow_" + i, scale); } }
        Mound = MakeMound(scale);
    }

    /// <summary>Pixel size of the pixel-art characters (like the Wonderfall reference).</summary>
    public static int PixelSize(float scale) => Math.Max(2, (int)MathF.Round(2 * scale));

    public Sprite BokehFlake(float radius) => Bokeh[Math.Clamp((int)MathF.Round(radius / Scale), 1, Bokeh.Length - 1)];

    public Sprite Flake(float radius) => Flakes[Math.Clamp((int)MathF.Round(radius / Scale * 2), 1, Flakes.Length - 1)];

    /// <summary>A 6-branched crystal (or a soft disc if the flake is very small).</summary>
    public Sprite Crystal(float radius, int variant)
    {
        int i = Math.Clamp((int)MathF.Round(radius / Scale * 2), 1, Flakes.Length - 1);
        var set = Crystals[Math.Abs(variant) % Crystals.Length];
        return set[i];
    }

    public static Sprite[][] Tumble(Sprite basis)
    {
        var res = new Sprite[FlipScales.Length][];
        for (int f = 0; f < FlipScales.Length; f++)
        {
            res[f] = new Sprite[Rotations];
            for (int r = 0; r < Rotations; r++)
                res[f][r] = basis.Transform(r * MathF.Tau / Rotations, FlipScales[f], 1);
        }
        return res;
    }

    public static Sprite[][] TumbleCustom(Sprite img, float targetSize)
    {
        float k = targetSize / MathF.Max(img.W, img.H);
        return Tumble(img.Scaled(k));
    }

    /// <summary>A soft snowflake: bright core, smooth falloff and a faint cool glow around it.</summary>
    static Sprite MakeFlake(float r)
    {
        float rr = MathF.Max(r, 0.6f);
        int s = (int)MathF.Ceiling(rr * 4.4f + 4);
        var c = new Canvas(s, s);
        float cx = s / 2f;
        c.Shade((x, y) =>
        {
            float d = MathF.Sqrt((x - cx) * (x - cx) + (y - cx) * (y - cx)) / rr;
            if (d >= 2.2f) return (0, 0, 0, 0);
            float core = d < 0.5f ? 1f : Math.Clamp(1 - (d - 0.5f) / 0.65f, 0, 1);
            core = core * core * (3 - 2 * core);
            float glow = MathF.Exp(-d * d * 0.9f) * 0.22f * (1 - d / 2.2f);
            float a = MathF.Min(1, core + glow);
            float tint = core / MathF.Max(a, 1e-4f);
            return (0.86f + 0.14f * tint, 0.92f + 0.08f * tint, 1f, a);
        });
        return c.ToSprite();
    }

    /// <summary>A hexagonal snow crystal with six arms, side branches and a soft glow.</summary>
    static Sprite MakeCrystal(float r, int seed)
    {
        float rr = MathF.Max(r, 1.1f);
        int s = (int)MathF.Ceiling(rr * 4.8f + 4);
        var c = new Canvas(s, s);
        float cx = s / 2f;
        var rnd = new Random(seed + 91);
        var len = new float[6]; var wid = new float[6];
        for (int i = 0; i < 6; i++) { len[i] = 0.78f + 0.22f * (float)rnd.NextDouble(); wid[i] = 0.07f + 0.05f * (float)rnd.NextDouble(); }
        float brAt = 0.50f + 0.12f * (float)rnd.NextDouble();
        c.Shade((x, y) =>
        {
            float dx = x - cx, dy = y - cx, dist = MathF.Sqrt(dx * dx + dy * dy);
            float d = dist / rr;
            if (d >= 2.05f) return (0, 0, 0, 0);
            float ang = MathF.Atan2(dy, dx);
            const float sec = MathF.Tau / 6;
            float a = (ang + MathF.Tau * 4) % sec;
            int si = (int)(((ang + MathF.Tau * 4) % MathF.Tau) / sec) % 6;
            float mid = sec / 2, da = MathF.Abs(a - mid);
            float L = len[si], w = wid[si];
            float taper = Math.Clamp(1 - d / (L * 1.05f), 0, 1);
            float arm = d < L * 1.08f ? Math.Clamp(1 - da * d / MathF.Max(0.02f, w * (0.18f + 0.82f * taper)), 0, 1) : 0;
            float br = 0;
            float bt = brAt * L;
            if (MathF.Abs(d - bt) < 0.22f)
            {
                float ba = MathF.Abs(da - 0.42f);
                br = Math.Clamp(1 - ba / 0.14f, 0, 1) * Math.Clamp(1 - MathF.Abs(d - bt) / 0.18f, 0, 1);
            }
            float core = d < 0.20f ? 1 : Math.Clamp((0.34f - d) / 0.14f, 0, 1);
            float glow = MathF.Exp(-d * d * 1.15f) * 0.22f;
            float k = MathF.Max(core, MathF.Max(arm, br * 0.9f));
            k = k * k * (3 - 2 * k);
            float ao = MathF.Min(1, k + glow);
            return (0.88f + 0.12f * k, 0.94f + 0.06f * k, 1f, ao);
        });
        return c.ToSprite();
    }

    /// <summary>An out-of-focus flake close to the camera: a translucent disc with a soft edge and a slightly
    /// brighter rim, like lens bokeh.</summary>
    static Sprite MakeBokeh(float r)
    {
        int s = (int)MathF.Ceiling(r * 2.6f + 4);
        var c = new Canvas(s, s);
        float cx = s / 2f;
        c.Shade((x, y) =>
        {
            float d = MathF.Sqrt((x - cx) * (x - cx) + (y - cx) * (y - cx)) / r;
            if (d >= 1.25f) return (0, 0, 0, 0);
            float edge = Math.Clamp((1.2f - d) / 0.4f, 0, 1); edge = edge * edge * (3 - 2 * edge);
            float rim = MathF.Exp(-MathF.Pow((d - 0.8f) / 0.2f, 2)) * 0.08f;
            float a = edge * (0.30f + rim + 0.12f * (1 - d));
            return (1f, 1f, 1f, MathF.Min(1, a));
        });
        return c.ToSprite();
    }

    static Sprite MakeMaple(float size, (float r, float g, float b) col)
    {
        int s = (int)(size * 1.3f) + 4; var c = new Canvas(s, s); float cx = s / 2f, cy = s / 2f;
        var pts = new List<(float, float)>();
        for (int i = 0; i < 180; i++)
        {
            float t = i / 180f * MathF.Tau;
            float lobes = 0.55f + 0.45f * MathF.Pow(MathF.Abs(MathF.Cos(2.5f * (t + MathF.PI / 2))), 0.6f);
            float spikes = 1 + 0.12f * MathF.Pow(MathF.Abs(MathF.Cos(7.5f * (t + MathF.PI / 2))), 6);
            float bottomCut = MathF.Sin(t) > 0.75f ? 0.45f : 1f;
            float r = size * 0.5f * lobes * spikes * bottomCut;
            pts.Add((cx + r * MathF.Cos(t), cy + r * MathF.Sin(t) - size * 0.05f));
        }
        var arr = pts.ToArray();
        c.Polygon(arr, col.r * 0.80f, col.g * 0.80f, col.b * 0.80f);
        // lighter interior gradient
        c.Shade((x, y) => Canvas.PointInPolygon(arr, x, y) ? (MathF.Min(1, col.r * 1.12f), MathF.Min(1, col.g * 1.12f), col.b, 0.55f * Math.Clamp(1 - MathF.Sqrt((x - cx + 2) * (x - cx + 2) + (y - cy + 2) * (y - cy + 2)) / (size * 0.5f), 0, 1)) : (0, 0, 0, 0));
        for (int k = 0; k < 5; k++)
        {
            float a = -MathF.PI / 2 + (k - 2) * 0.75f;
            c.Stroke(cx, cy + size * 0.08f, cx + MathF.Cos(a) * size * 0.4f, cy + MathF.Sin(a) * size * 0.4f, MathF.Max(0.6f, size * 0.03f), col.r * 0.55f, col.g * 0.45f, col.b * 0.4f, 0.8f);
        }
        c.Stroke(cx, cy + size * 0.08f, cx, cy + size * 0.55f, MathF.Max(0.8f, size * 0.05f), 0.45f, 0.25f, 0.1f);
        return c.ToSprite();
    }

    static Sprite MakeOval(float size, (float r, float g, float b) col)
    {
        int s = (int)(size * 1.2f) + 4; var c = new Canvas(s, s); float cx = s / 2f, cy = s / 2f;
        var pts = new List<(float, float)>();
        for (int i = 0; i < 100; i++)
        {
            float t = i / 100f * MathF.Tau;
            float w = size * 0.26f * MathF.Pow(MathF.Abs(MathF.Sin(t)), 0.8f);
            pts.Add((cx + w * MathF.Sign(MathF.Sin(t)) , cy + size * 0.48f * MathF.Cos(t)));
        }
        var arr = pts.ToArray();
        c.Polygon(arr, col.r * 0.85f, col.g * 0.85f, col.b * 0.85f);
        c.Stroke(cx, cy - size * 0.45f, cx, cy + size * 0.55f, MathF.Max(0.7f, size * 0.04f), col.r * 0.5f, col.g * 0.4f, col.b * 0.35f);
        for (int k = -2; k <= 2; k++)
        {
            if (k == 0) continue;
            float y = cy + k * size * 0.12f;
            c.Stroke(cx, y, cx + MathF.Sign(k) * size * 0.18f, y - size * 0.12f, MathF.Max(0.5f, size * 0.025f), col.r * 0.55f, col.g * 0.45f, col.b * 0.4f, 0.7f);
            c.Stroke(cx, y, cx - MathF.Sign(k) * size * 0.18f, y - size * 0.12f, MathF.Max(0.5f, size * 0.025f), col.r * 0.55f, col.g * 0.45f, col.b * 0.4f, 0.7f);
        }
        return c.ToSprite();
    }

    static Sprite MakePetal(float size, (float r, float g, float b) col)
    {
        int s = (int)(size * 1.3f) + 4; var c = new Canvas(s, s); float cx = s / 2f, cy = s / 2f;
        c.Shade((x, y) =>
        {
            float u = (x - cx) / (size * 0.42f), v = (y - cy) / (size * 0.55f);
            // rounded petal with a small notch at the top
            float notch = MathF.Abs(u) < 0.18f && v < -0.75f ? 1 : 0;
            float inside = u * u + MathF.Pow(v + 0.15f * u * u, 2) * (v > 0 ? 1.6f : 1f);
            if (inside > 1 || notch > 0) return (0, 0, 0, 0);
            float t = Math.Clamp((v + 1) / 2, 0, 1);
            return (col.r, col.g * (0.92f + 0.08f * t), col.b * (0.95f + 0.05f * t), 0.95f);
        });
        c.Circle(cx, cy + size * 0.38f, size * 0.08f, 0.95f, 0.55f, 0.65f, 0.6f);
        return c.ToSprite();
    }

    /// <summary>Horizontal light beam that starts at the sprite's left edge and fades out to the right.</summary>
    static Sprite MakeBeam(float scale)
    {
        int w = (int)MathF.Ceiling(54 * scale), h = (int)MathF.Ceiling(15 * scale);
        var c = new Canvas(w, h);
        c.Shade((x, y) =>
        {
            float u = x / (float)w, v = MathF.Abs(y + 0.5f - h / 2f) / (h / 2f);
            float a = MathF.Pow(1 - u, 1.6f) * MathF.Pow(Math.Clamp(1 - v, 0, 1), 1.8f) * (0.25f + 0.75f * MathF.Min(1, u * 8));
            return (1.0f, 0.62f + 0.2f * (1 - u), 0.18f, Math.Clamp(a, 0, 1));
        });
        return c.ToSprite();
    }

    static Sprite MakeGlow(float r, (float r, float g, float b) core, (float r, float g, float b) halo, float strength = 1f)
    {
        int s = (int)MathF.Ceiling(r * 2) + 2; var c = new Canvas(s, s); float cx = s / 2f;
        c.Shade((x, y) =>
        {
            float d = MathF.Sqrt((x - cx) * (x - cx) + (y - cx) * (y - cx)) / r;
            if (d >= 1) return (0, 0, 0, 0);
            float h = MathF.Pow(1 - d, 2.2f) * 0.75f * strength;
            float k = MathF.Pow(Math.Clamp(1 - d * 4.5f, 0, 1), 1.5f);
            float a = Math.Clamp(h + k, 0, 1);
            float t = k / MathF.Max(a, 1e-4f);
            return (halo.r + (core.r - halo.r) * t, halo.g + (core.g - halo.g) * t, halo.b + (core.b - halo.b) * t, a);
        });
        return c.ToSprite();
    }

    static Sprite MakeBulb(float sc, (float r, float g, float b) col, bool on)
    {
        float w = 9 * sc, h = 15 * sc;
        int sw = (int)MathF.Ceiling(w + 6), sh = (int)MathF.Ceiling(h + 9 * sc + 4);
        var c = new Canvas(sw, sh); float cx = sw / 2f;
        float capH = 6 * sc, top = 2;
        c.Fill((x, y) => MathF.Abs(x - cx) < w * 0.32f && y > top && y < top + capH, 0.16f, 0.26f, 0.18f);
        c.Fill((x, y) => MathF.Abs(x - cx) < w * 0.32f && y > top + capH * 0.25f && y < top + capH * 0.45f, 0.35f, 0.45f, 0.35f);
        float by = top + capH - 1 + h / 2;
        float k = on ? 1f : 0.42f;
        c.Shade((x, y) =>
        {
            float u = (x - cx) / (w / 2), v = (y - by) / (h / 2);
            float taper = v < 0 ? 1 - 0.25f * (-v) : 1;
            if (u * u / (taper * taper) + v * v > 1 || y < top + capH - 1) return (0, 0, 0, 0);
            float sh2 = 0.75f + 0.25f * (1 - MathF.Abs(u));
            float hl = MathF.Max(0, 1 - MathF.Sqrt((u + 0.35f) * (u + 0.35f) + (v + 0.3f) * (v + 0.3f)) * 2.2f);
            return (MathF.Min(1, col.r * k * sh2 + hl * 0.8f), MathF.Min(1, col.g * k * sh2 + hl * 0.8f), MathF.Min(1, col.b * k * sh2 + hl * 0.8f), on ? 0.97f : 0.9f);
        });
        return c.ToSprite();
    }




    static Sprite MakePlow(float sc)
    {
        float s = sc; int w = (int)(96 * s) + 2, h = (int)(56 * s) + 2; var c = new Canvas(w, h); float g = h - 1;
        // body + cab (facing right)
        c.Fill((x, y) => x > 8 * s && x < 70 * s && y > g - 26 * s && y < g - 9 * s, 0.45f, 0.70f, 0.98f);
        c.Fill((x, y) => x > 28 * s && x < 58 * s && y > g - 44 * s && y <= g - 26 * s, 0.45f, 0.70f, 0.98f);
        c.Fill((x, y) => x > 33 * s && x < 54 * s && y > g - 40 * s && y < g - 29 * s, 0.55f, 0.80f, 0.95f);
        c.Fill((x, y) => x > 8 * s && x < 70 * s && y > g - 15 * s && y < g - 12 * s, 0.25f, 0.25f, 0.28f);
        c.Fill((x, y) => x > 40 * s && x < 46 * s && y > g - 49 * s && y < g - 44 * s, 1f, 0.35f, 0.05f);
        // blade
        c.Polygon(new[] { (72 * s, g - 30 * s), (84 * s, g - 33 * s), (93 * s, g - 1 * s), (74 * s, g - 3 * s) }, 0.55f, 0.58f, 0.62f);
        c.Stroke(68 * s, g - 17 * s, 78 * s, g - 17 * s, 3 * s, 0.3f, 0.3f, 0.32f);
        // wheels
        foreach (var wx in new[] { 20f, 56f })
        {
            c.Circle(wx * s, g - 9 * s, 9 * s, 0.1f, 0.1f, 0.12f);
            c.Circle(wx * s, g - 9 * s, 4 * s, 0.55f, 0.55f, 0.6f);
        }
        return c.ToSprite();
    }

    static Sprite MakeMound(float sc)
    {
        int w = (int)(40 * sc) + 2, h = (int)(24 * sc) + 2; var c = new Canvas(w, h);
        c.Ellipse(w / 2f, h, w / 2f - 1, h - 2, 0, 0.93f, 0.96f, 1f);
        c.Ellipse(w / 2f - 4 * sc, h - 4 * sc, w / 3f, h / 2.5f, 0, 1, 1, 1, 0.7f);
        return c.ToSprite();
    }

    /// <summary>32x32 (scaled) shovel cursor image; hotspot near the blade tip.</summary>
    public static Sprite MakeShovel(float sc, out int hotX, out int hotY)
    {
        int n = (int)(32 * sc); var c = new Canvas(n, n); float s = sc;
        c.Stroke(26 * s, 3 * s, 15 * s, 15 * s, 3.2f * s, 0.15f, 0.08f, 0.04f);
        c.Stroke(26 * s, 3 * s, 15 * s, 15 * s, 2.2f * s, 0.62f, 0.40f, 0.20f);
        c.Stroke(24 * s, 1 * s, 30 * s, 6.5f * s, 2.6f * s, 0.15f, 0.08f, 0.04f);
        var blade = new[] { (13 * s, 12 * s), (19 * s, 18 * s), (11 * s, 29 * s), (5 * s, 29.5f * s), (2.5f * s, 27 * s), (3 * s, 21 * s) };
        c.Polygon(blade, 0.15f, 0.17f, 0.22f);
        var inner = new[] { (13 * s, 13.6f * s), (17.6f * s, 18.2f * s), (10.4f * s, 27.8f * s), (5.4f * s, 28.2f * s), (3.8f * s, 26.4f * s), (4.3f * s, 21.4f * s) };
        c.Polygon(inner, 0.70f, 0.75f, 0.82f);
        c.Ellipse(8.5f * s, 25 * s, 3.5f * s, 2.2f * s, -0.8f, 1, 1, 1, 0.9f);
        hotX = (int)(6 * s); hotY = (int)(27 * s);
        return c.ToSprite();
    }
}
