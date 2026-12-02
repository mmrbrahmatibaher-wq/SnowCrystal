using System.Numerics;
using Barfi.Core.Gfx;
using Barfi.Core.Rug;

namespace Barfi.Tests;

public class RugTests
{
    static readonly RugTexture Tex = RugTexture.LoadEmbedded();
    internal static string OutDir => Environment.GetEnvironmentVariable("BARFI_PREVIEW_DIR") ?? Path.GetTempPath();

    static Cloth MakeRug(int sw, int sh, out RugRenderer r)
    {
        float w = sw * 0.36f, h = w * Tex.Height / Tex.Width;
        var c = new Cloth(w, h, new Vector2((sw - w) / 2, (sh - h) / 2));
        r = new RugRenderer(Tex) { Center = new Vector2(sw / 2f, sh / 2f) };
        return c;
    }

    [Fact]
    public void TextureLoadsWithFringeAndOpaqueBody()
    {
        Assert.Equal(1312, Tex.Width);
        Assert.Equal(800, Tex.Height);
        var f = Tex.Front[0];
        Assert.Equal(255, (int)(f.Px[400 * f.W + 600] >> 24));       // body opaque
        Assert.Contains(f.Px.Take(f.W * 10), p => p >> 24 == 0);      // fringe has gaps
        Assert.True(Tex.Front.Length >= 3);
    }

    [Fact]
    public void FlatRugStaysSettled()
    {
        var c = MakeRug(1920, 1080, out _);
        var before = c.P.ToArray();
        c.Step(1 / 60f);
        Assert.True(c.Settled);
        Assert.Equal(before, c.P);
    }

    [Fact]
    public void DraggingCornerFoldsAndFoldPersistsAfterRelease()
    {
        var c = MakeRug(1920, 1080, out var r);
        int corner = c.Idx(c.NX - 1, c.NY - 1);
        var start = c.P[corner];
        c.Grab(corner, start);
        // drag the bottom-right corner up and over towards the centre of the rug, lifting it
        for (int f = 0; f < 90; f++)
        {
            float t = (f + 1) / 90f;
            var target = Vector3.Lerp(start, new Vector3(c.Origin.X + c.Width * 0.45f, c.Origin.Y + c.Height * 0.35f, 0), t);
            target.Z = 20 + 60 * MathF.Sin(t * MathF.PI * 0.8f);
            c.MoveGrab(target);
            c.Step(1 / 60f);
        }
        Assert.True(c.BackFacingQuads() > 20, "fold should expose the backside");
        foreach (var p in c.P) Assert.True(p.Z >= 0 && float.IsFinite(p.X) && float.IsFinite(p.Y));
        // structural constraints should not stretch the cloth wildly
        float span = Vector3.Distance(c.P[c.Idx(0, 0)], c.P[c.Idx(c.NX - 1, 0)]);
        Assert.InRange(span, c.Width * 0.7f, c.Width * 1.15f);

        using (var s = new Surface(1920, 1080))
        {
            r.Render(s, c);
            Png.Save(s, Path.Combine(OutDir, "preview-rug-fold.png"), Px.Premul(40, 70, 140, 255));
        }

        int backBefore = c.BackFacingQuads();
        c.Release();
        int frames = 0;
        while (!c.Settled && frames < 600) { c.Step(1 / 60f); frames++; }
        Assert.True(c.Settled, "rug should come to rest after release");
        Assert.True(frames < 200, $"should settle quickly, took {frames} frames");
        AssertStaysFolded(c, corner, start);
        Assert.True(c.BackFacingQuads() > backBefore / 2, $"most of the fold remains ({c.BackFacingQuads()} vs {backBefore})");
        // and it stays like that: a frozen rug does not move at all
        var frozen = c.P.ToArray();
        for (int f = 0; f < 300; f++) c.Step(1 / 60f);
        Assert.Equal(frozen, c.P);
        foreach (var p in c.P) Assert.True(p.Z >= 0 && p.Z < c.Width * 0.08f);

        using (var s = new Surface(1920, 1080))
        {
            r.Render(s, c);
            Png.Save(s, Path.Combine(OutDir, "preview-wintool-fold.png"), Px.Premul(40, 70, 140, 255));
        }
    }

    static void AssertStaysFolded(Cloth c, int corner, Vector3 start)
    {
        Assert.True(c.BackFacingQuads() > 20, $"fold must persist after release (backfacing={c.BackFacingQuads()})");
        Assert.False(c.IsFlat);
        // the dragged corner stays near where it was dropped, far from its flat position
        Assert.True(Vector2.Distance(new Vector2(c.P[corner].X, c.P[corner].Y), new Vector2(start.X, start.Y)) > c.Width * 0.3f);
        // ...and it lies folded over on top of the rug, not flipped back out to its flat spot
        var q = c.P[corner];
        Assert.InRange(q.X, c.Origin.X + c.Width * 0.02f, c.Origin.X + c.Width * 0.98f);
        Assert.InRange(q.Y, c.Origin.Y + c.Height * 0.02f, c.Origin.Y + c.Height * 0.98f);
    }

    [Fact]
    public void FoldSurvivesExportImport()
    {
        var c = MakeRug(1920, 1080, out _);
        int corner = c.Idx(0, 0);
        var start = c.P[corner];
        c.Grab(corner, start);
        for (int f = 0; f < 90; f++)
        {
            float t = (f + 1) / 90f;
            var target = Vector3.Lerp(start, new Vector3(c.Origin.X + c.Width * 0.6f, c.Origin.Y + c.Height * 0.6f, 0), t);
            target.Z = 20 + 60 * MathF.Sin(t * MathF.PI * 0.8f);
            c.MoveGrab(target); c.Step(1 / 60f);
        }
        c.Release();
        for (int f = 0; f < 400 && !c.Settled; f++) c.Step(1 / 60f);
        var shape = c.ExportShape();
        var c2 = MakeRug(1920, 1080, out _);
        Assert.True(c2.ImportShape(shape));
        for (int f = 0; f < 400 && !c2.Settled; f++) c2.Step(1 / 60f);
        Assert.True(c2.Settled);
        AssertStaysFolded(c2, corner, start);
        Assert.False(c2.ImportShape(new float[5]));
    }


    static void Drag(Cloth c, int node, Vector3 to, int frames = 90, float lift = 60)
    {
        var start = c.P[node];
        c.Grab(node, start);
        for (int f = 0; f < frames; f++)
        {
            float t = (f + 1) / (float)frames;
            var target = Vector3.Lerp(start, to, t);
            target.Z = to.Z + 20 + lift * MathF.Sin(t * MathF.PI * 0.8f);
            c.MoveGrab(target);
            c.Step(1 / 60f);
        }
        c.Release();
        for (int f = 0; f < 600 && !c.Settled; f++) c.Step(1 / 60f);
    }

    [Fact]
    public void FoldedLayersNeverInterpenetrate()
    {
        var c = MakeRug(1920, 1080, out var r);
        // fold the right third over the rug
        Drag(c, c.Idx(c.NX - 1, c.NY / 2), new Vector3(c.Origin.X + c.Width * 0.35f, c.Origin.Y + c.Height * 0.5f, 0));
        Assert.True(c.Settled);
        float gap = c.MinLayerGap(0.5f);
        Assert.True(gap >= c.Thickness * 0.6f, $"layers must keep the rug thickness apart, min gap {gap} < {c.Thickness}");
        foreach (var p in c.P) Assert.True(float.IsFinite(p.X) && float.IsFinite(p.Z) && p.Z >= 0 && p.Z < c.Width * 0.1f);
        // the folded flap is on top: nodes of the flipped part are higher than the base under them
        int k = c.Idx(c.NX - 1, c.NY / 2);
        Assert.True(c.P[k].Z >= c.Thickness * 0.6f, "the folded-over edge lies on top of the rug");

        // now fold a corner of the base over the flap as well (double layer) and check again
        Drag(c, c.Idx(0, 0), new Vector3(c.Origin.X + c.Width * 0.45f, c.Origin.Y + c.Height * 0.45f, 0));
        Assert.True(c.Settled);
        gap = c.MinLayerGap(0.5f);
        Assert.True(gap >= c.Thickness * 0.6f, $"double fold min gap {gap}");
        foreach (var p in c.P) Assert.True(float.IsFinite(p.X) && float.IsFinite(p.Z) && p.Z >= 0 && p.Z < c.Width * 0.15f);
        using var s = new Surface(1920, 1080);
        r.Render(s, c);
        Png.Save(s, Path.Combine(OutDir, "preview-rug-layers.png"), Px.Premul(40, 70, 140, 255));
    }

    static string Diag(Cloth c)
    {
        float best = float.MaxValue; string w = "";
        for (int a = 0; a < c.P.Length; a++)
            for (int b = a + 1; b < c.P.Length; b++)
            {
                if (Math.Abs(a % c.NX - b % c.NX) <= 2 && Math.Abs(a / c.NX - b / c.NX) <= 2) continue;
                float dx = c.P[b].X - c.P[a].X, dy = c.P[b].Y - c.P[a].Y;
                if (dx * dx + dy * dy >= c.Spacing * c.Spacing * 0.25f) continue;
                float g = MathF.Abs(c.P[b].Z - c.P[a].Z);
                if (g < best) { best = g; w = $"a=({a % c.NX},{a / c.NX}) z={c.P[a].Z} b=({b % c.NX},{b / c.NX}) z={c.P[b].Z}"; }
            }
        return w;
    }

    [Fact]
    public void LegacyFlatSavedFoldIsSeparatedOnImport()
    {
        // an old save where the flap lies exactly at z=0 on top of the base (pre self-collision)
        var c = MakeRug(1920, 1080, out _);
        Drag(c, c.Idx(c.NX - 1, c.NY - 1), new Vector3(c.Origin.X + c.Width * 0.45f, c.Origin.Y + c.Height * 0.4f, 0));
        var shape = c.ExportShape();
        for (int i = 2; i < shape.Length; i += 3) shape[i] = 0;
        var c2 = MakeRug(1920, 1080, out _);
        Assert.True(c2.ImportShape(shape));
        for (int f = 0; f < 600 && !c2.Settled; f++) c2.Step(1 / 60f);
        Assert.True(c2.Settled);
        Assert.True(c2.MinLayerGap(0.5f) >= c2.Thickness * 0.4f, $"legacy gap {c2.MinLayerGap(0.5f)} T={c2.Thickness} orig {c.MinLayerGap(0.5f)} {Diag(c2)}");
        Assert.True(c2.BackFacingQuads() > 20);
    }

    [Fact]
    public void TranslateMovesRigidly()
    {
        var c = MakeRug(1920, 1080, out _);
        var o = c.Origin;
        c.Translate(new Vector2(100, -50));
        Assert.Equal(o + new Vector2(100, -50), c.Origin);
        Assert.Equal(c.RestWorld(5), c.P[5]);
        Assert.True(c.Settled);
    }

    [Fact]
    public void RenderFlatRugAndHitPixels()
    {
        var c = MakeRug(1920, 1080, out var r);
        using var s = new Surface(1920, 1080);
        var rect = r.Render(s, c);
        Assert.False(rect.IsEmpty);
        // centre of the rug is opaque, the screen corner stays transparent (clicks pass to the desktop)
        Assert.Equal(255, Px.A(s.Get(960, 540)));
        Assert.Equal(0, Px.A(s.Get(5, 5)));
        Png.Save(s, Path.Combine(OutDir, "preview-rug-flat.png"), Px.Premul(40, 70, 140, 255));
    }

    [Fact]
    public void RenderIsFastEnough()
    {
        var c = MakeRug(1920, 1080, out var r);
        int corner = c.Idx(0, 0);
        c.Grab(corner, c.P[corner] + new Vector3(200, 120, 60));
        using var s = new Surface(1920, 1080);
        var times = new List<double>();
        for (int i = 0; i < 30; i++)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            c.Step(1 / 60f); s.ClearRect(r.LastRect); r.Render(s, c);
            times.Add(sw.Elapsed.TotalMilliseconds);
        }
        times.Sort();
        double ms = times[times.Count / 2];
        Console.WriteLine($"rug frame median {ms:F2} ms");
        Assert.True(ms < 40, $"frame took {ms:F1} ms");
    }
}
