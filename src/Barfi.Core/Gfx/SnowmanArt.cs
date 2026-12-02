namespace Barfi.Core.Gfx;

/// <summary>Snowballs and snowmen built from 3D-rendered pieces in the art pack (tools/art3d): rolling snowball
/// frames, head kits (face, carrot and a top hat or knitted beanie), scarves, stick arms and coal.</summary>
public static class SnowmanArt
{
    static float Hash(int x, int y, int seed)
    {
        uint h = (uint)(x * 374761393 + y * 668265263 + seed * 2147483647);
        h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
        return (h & 0xFFFF) / 65535f;
    }

    static float Noise(float x, float y, int seed)
    {
        int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y); float fx = x - ix, fy = y - iy;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = Hash(ix, iy, seed), b = Hash(ix + 1, iy, seed), c = Hash(ix, iy + 1, seed), d = Hash(ix + 1, iy + 1, seed);
        return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
    }

    /// <summary>A packed-snow sphere: cool blue shadow side, warm bright top-left, rim light, lumpy edge and sparkles.</summary>
    public static void Ball(Canvas c, float cx, float cy, float r, int seed)
    {
        float lumpF = 5f / MathF.Max(6, r);
        c.Shade((x, y) =>
        {
            float dx = x - cx, dy = y - cy, d = MathF.Sqrt(dx * dx + dy * dy);
            float ang = MathF.Atan2(dy, dx);
            float rr = r * (1 + 0.035f * (Noise(MathF.Cos(ang) * 3 + 10, MathF.Sin(ang) * 3 + 10, seed) - 0.5f) * 2);
            if (d > rr + 1) return (0, 0, 0, 0);
            float edgeA = Math.Clamp(rr + 0.5f - d, 0, 1);
            float nx = dx / rr, ny = dy / rr, nz = MathF.Sqrt(MathF.Max(0, 1 - nx * nx - ny * ny));
            // bumpy normal from noise
            float n1 = Noise(x * lumpF, y * lumpF, seed) - 0.5f, n2 = Noise(x * lumpF * 2.3f + 7, y * lumpF * 2.3f + 3, seed) - 0.5f;
            float bx = nx + (n1 * 0.35f + n2 * 0.15f), by = ny + (n2 * 0.35f - n1 * 0.1f);
            float lit = Math.Clamp(-0.5f * bx - 0.62f * by + 0.6f * nz, 0, 1);
            float rim = MathF.Pow(1 - nz, 2.5f);
            // shadow tone (blue) -> mid -> highlight (warm white)
            float l = 0.25f + 0.75f * lit;
            float rC = 0.62f + 0.38f * l, gC = 0.70f + 0.30f * l, bC = 0.86f + 0.14f * l;
            // bounce light from the snow below
            float bounce = MathF.Max(0, ny) * 0.12f * (1 - lit);
            rC += bounce * 0.6f; gC += bounce * 0.8f; bC += bounce;
            // cool rim on the shadow side, soft dark edge for definition
            rC -= rim * 0.10f; gC -= rim * 0.06f; bC -= rim * 0.01f;
            // sparkles
            if (Hash((int)x, (int)y, seed + 99) > 0.985f && lit > 0.35f) { rC = gC = bC = 1.05f; }
            float spec = MathF.Pow(Math.Clamp(-0.45f * nx - 0.55f * ny + 0.7f * nz, 0, 1), 18) * 0.25f;
            return (MathF.Min(1, rC + spec), MathF.Min(1, gC + spec), MathF.Min(1, bC + spec), edgeA);
        });
    }

    public const int BallFrames = 16;
    const float BallSrcR = 128f;          // ball radius in the authored snowball sprites (px)
    const float HeadSrcR = 100f;          // head radius in the authored head kits (px)
    const float KitCX = 160f, KitCY = 240f; // head centre inside the 320x460 kit/scarf sprites (px)

    public static int BallFrame(float spin)
    {
        float t = spin / MathF.Tau; t -= MathF.Floor(t);
        return Math.Clamp((int)(t * BallFrames), 0, BallFrames - 1);
    }

    /// <summary>Snowball of radius r pixels (sprite centre = ball centre), rendered frame f.</summary>
    public static Sprite BallSprite(float r, int f) => ArtPack.GetScaled("snowball_" + (f % BallFrames), MathF.Max(0.01f, r / BallSrcR));

    static void PutAnchored(Surface s, Sprite sp, float k, float cx, float cy, float ax, float ay)
        => s.DrawSprite(sp, cx + (sp.W / 2f - ax * k), cy + (sp.H / 2f - ay * k));

    static void Put(Surface s, Sprite sp, float x, float y, float alpha = 1) => s.DrawSprite(sp, x + sp.W / 2f, y + sp.H / 2f, alpha);

    /// <summary>A snowman (or unfinished stack) from ball radii in pixels, bottom first. The sprite's bottom edge
    /// is where the bottom ball touches the snow; horizontally centred on the stack.</summary>
    public static Sprite Make(float[] radii, float s, int seed)
    {
        var rnd = new Random(seed);
        int n = radii.Length;
        float head = radii[n - 1], maxR = radii.Max();
        bool complete = n >= 3;
        float total = 0; for (int i = 0; i < n; i++) total += radii[i] * 2 * (i == n - 1 ? 1 : 0.86f);
        int w = (int)(MathF.Max(maxR * 2, radii.Length > 1 ? radii[1] * 2 + head * 4.6f : 0) + head * 1.4f + 8);
        int h = (int)(total + (complete ? head * 1.9f : 0) + 6);
        float cx = w / 2f;
        var centers = new float[n]; float y = h - 2;
        for (int i = 0; i < n; i++) { float r = radii[i]; centers[i] = y - r; y -= r * 2 * 0.86f; }
        using var surf = new Surface(w, h);
        surf.Clear();
        int hatKind = rnd.Next(4);           // 0 = top hat, 1..3 = beanie colours
        string scarfCol = new[] { "red", "blue", "green" }[rnd.Next(3)];
        if (complete)
        {
            // stick arms behind the middle ball
            float mr = radii[1], my = centers[1];
            var armR = ArtPack.GetScaled("sm_arm", mr / 140f);
            var armL = armR.FlipX();
            float ay = my - mr * 0.25f;
            Put(surf, armR, cx + mr * 0.55f, ay - armR.H * (50f / 60f) + rnd.Next(-2, 3) * 0.02f * mr);
            Put(surf, armL, cx - mr * 0.55f - armL.W, ay - armL.H * (50f / 60f) - mr * 0.12f);
        }
        // balls (3D renders, a random turn each) with a soft contact shadow where each sits on the one below
        int last = complete ? n - 1 : n;
        for (int i = 0; i < last; i++)
        {
            if (i > 0)
            {
                float sy = centers[i] + radii[i] * 0.9f;
                var sh = Shadow((int)(radii[i] * 2.0f), (int)MathF.Max(3, radii[i] * 0.45f));
                surf.DrawSprite(sh, cx, sy, 0.55f);
            }
            surf.DrawSprite(BallSprite(radii[i], rnd.Next(BallFrames)), cx, centers[i]);
        }
        if (complete)
        {
            float hy = centers[n - 1], hr = head;
            // coal buttons
            var coalB = ArtPack.GetScaled("sm_coal", radii[1] * 0.2f / 28f);
            for (int i = 0; i < 3; i++) surf.DrawSprite(coalB, cx + (i - 1) * radii[1] * 0.03f, centers[1] - radii[1] * 0.42f + i * radii[1] * 0.4f);
            if (n > 3 || radii[0] > 0) { var cb = ArtPack.GetScaled("sm_coal", radii[0] * 0.17f / 28f); surf.DrawSprite(cb, cx, centers[0] - radii[0] * 0.35f); surf.DrawSprite(cb, cx, centers[0] + radii[0] * 0.05f); }
            // contact shadow of the head on the middle ball
            var hs = Shadow((int)(hr * 2.0f), (int)MathF.Max(3, hr * 0.45f));
            surf.DrawSprite(hs, cx, hy + hr * 0.9f, 0.55f);
            // head kit: snow head with face, carrot and hat; then the scarf (rendered with the head as holdout)
            float kk = hr / HeadSrcR;
            string kit = hatKind == 0 ? "sm_head_top" : "sm_head_" + new[] { "red", "blue", "green" }[hatKind - 1];
            PutAnchored(surf, ArtPack.GetScaled(kit, kk), kk, cx, hy, KitCX, KitCY);
            PutAnchored(surf, ArtPack.GetScaled("sm_scarf_" + scarfCol, kk), kk, cx, hy, KitCX, KitCY);
        }
        return new Sprite(w, h, surf.Pixels.ToArray());
    }

    static Sprite Shadow(int w, int h)
    {
        var c = new Canvas(Math.Max(2, w), Math.Max(2, h));
        c.Shade((x, y) =>
        {
            float dx = (x - w / 2f) / (w / 2f), dy = (y - h / 2f) / (h / 2f); float d = dx * dx + dy * dy;
            return d >= 1 ? (0, 0, 0, 0) : (0.35f, 0.45f, 0.65f, (1 - d) * 0.6f);
        });
        return c.ToSprite();
    }
}
