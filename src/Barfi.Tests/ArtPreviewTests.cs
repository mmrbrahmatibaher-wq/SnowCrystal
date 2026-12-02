using Barfi.Core.Fun;
using Barfi.Core.Gfx;
using Barfi.Core.Weather;

namespace Barfi.Tests;

/// <summary>Close-up previews of the characters and props (written to the preview folder for review).</summary>
public class ArtPreviewTests
{
    static string Out => RugTests.OutDir;

    static void Sky(Surface s)
    {
        for (int y = 0; y < s.Height; y++)
        {
            float t = y / (float)s.Height;
            uint c = Px.Premul((int)(22 + 30 * t), (int)(34 + 40 * t), (int)(78 + 50 * t), 255);
            s.Row(y).Fill(c);
        }
    }

    [Fact]
    public void ArtPackLoadsEverySprite()
    {
        foreach (var n in new[] { "team_0", "penguin_0", "penguin_slide_0", "snowball_0", "snowball_15", "sm_arm", "sm_coal",
                                  "sm_head_top", "sm_head_red", "sm_scarf_red",
                                  "vacuum_top", "tree_0", "tree_7" })
        {
            Assert.True(ArtPack.Has(n), n);
            var sp = ArtPack.Get(n, 1);
            Assert.True(sp.W > 4 && sp.H > 4);
            Assert.Contains(sp.Pixels, p => p >> 24 > 200);
        }
    }

    [Fact]
    public void RenderSantaPenguinSnowmanCloseups()
    {
        // Santa + reindeer at 2x, four gallop frames
        float sc = 2f; var fa = FunArt.For(sc);
        using (var s = new Surface(fa.Sleigh[0].W + 40, (fa.Sleigh[0].H + 10) * 4 + 10))
        {
            Sky(s);
            for (int i = 0; i < 4; i++) s.DrawSprite(fa.Sleigh[i * 2], s.Width / 2f, 10 + fa.Sleigh[0].H / 2f + i * (fa.Sleigh[0].H + 10));
            Png.Save(s, Path.Combine(Out, "preview-santa-closeup.png"));
        }
        // penguins at 3x: waddle frames + slide
        var art = Art.For(3f);
        int n = art.PenguinWalk.Length;
        int pw = Math.Max(1400, 80 + n * 140 + 280);
        using (var s = new Surface(pw, 330))
        {
            Sky(s); s.FillRect(0, 290, pw, 40, Px.Premul(235, 242, 252, 255));
            for (int i = 0; i < n; i++) s.DrawSprite(art.PenguinWalk[i], 70 + i * 140, 290 - art.PenguinWalk[i].H / 2f + 4);
            s.DrawSprite(art.PenguinSlide[0], 70 + n * 140 + 40, 290 - art.PenguinSlide[0].H / 2f + 4);
            s.DrawSprite(art.PenguinWalkL[0], 70 + n * 140 + 160, 150);
            Png.Save(s, Path.Combine(Out, "preview-penguins.png"));
        }
        // snowmen: several seeds and sizes, a 2-ball stack and a rolling snowball
        using (var s = new Surface(1200, 420))
        {
            Sky(s); s.FillRect(0, 380, 1200, 40, Px.Premul(235, 242, 252, 255));
            float[][] sets = { new[] { 60f, 46, 34 }, new[] { 48f, 38, 28 }, new[] { 70f, 52, 38 }, new[] { 40f, 32, 24 } };
            float x = 120;
            for (int i = 0; i < sets.Length; i++)
            {
                var sp = SnowmanArt.Make(sets[i], 2, 11 + i * 5);
                s.DrawSprite(sp, x, 384 - sp.H / 2f);
                x += sp.W * 0.75f + 90;
            }
            var two = SnowmanArt.Make(new[] { 50f, 40 }, 2, 3); s.DrawSprite(two, 1000, 384 - two.H / 2f);
            for (int i = 0; i < 4; i++) { var ball = FunArt.For(2).Snowball(30, i * 0.4f); s.DrawSprite(ball, 1090 + (i % 2) * 70, 384 - 30 - (i / 2) * 75); }
            Png.Save(s, Path.Combine(Out, "preview-snowman-closeup.png"));
        }
    }

    [Fact]
    public void RenderVacuumAndTreeArt()
    {
        var fa = FunArt.For(1.5f);
        int n = fa.Tree.Length;
        using var s = new Surface(Math.Max(1400, 280 + n * 200), 480);
        Sky(s);
        s.FillRect(0, 450, s.Width, 30, Px.Premul(235, 242, 252, 255));
        s.DrawSprite(fa.VacuumShadow, 130, 280);
        s.DrawSprite(fa.Vacuum(0.6f), 125, 272);
        for (int i = 0; i < n; i++) s.DrawSprite(fa.Tree[i], 280 + i * 180, 450 - fa.Tree[i].H / 2f);
        Png.Save(s, Path.Combine(Out, "preview-vacuum-tree-art.png"));
    }

    [Fact]
    public void RenderSnowmanCrumbleFrames()
    {
        var yard = new SnowmanYard();
        yard.Resize(800, 2);
        yard.Import(new[] { new SnowmanData { X = 0.5f, Radii = new[] { 28f, 22f, 16f }, Seed = 4 } });
        float sy(float x) => 360;
        // fake a circle around the snowman
        float cx = 400, cy = 250;
        for (int i = 0; i <= 24; i++)
        {
            float a = i / 24f * MathF.Tau;
            yard.NoteCursor(cx + MathF.Cos(a) * 120, cy + MathF.Sin(a) * 90);
            yard.StepCrumble(1 / 30f, sy, null);
        }
        Assert.True(yard.Crumbling || yard.Count == 0);
        using var s = new Surface(800, 400);
        Sky(s); s.FillRect(0, 360, 800, 40, Px.Premul(235, 242, 252, 255));
        var art = FunArt.For(2);
        // draw a few more steps as a filmstrip
        using var strip = new Surface(1600, 420);
        Sky(strip); strip.FillRect(0, 390, 1600, 30, Px.Premul(235, 242, 252, 255));
        // restart for the strip
        var y2 = new SnowmanYard(); y2.Resize(400, 2);
        y2.Import(new[] { new SnowmanData { X = 0.5f, Radii = new[] { 28f, 22f, 16f }, Seed = 4 } });
        float sy2(float x) => 390;
        for (int f = 0; f < 4; f++)
        {
            if (f == 0)
            {
                for (int i = 0; i <= 24; i++)
                {
                    float a = i / 24f * MathF.Tau;
                    y2.NoteCursor(200 + MathF.Cos(a) * 120, 250 + MathF.Sin(a) * 90);
                    y2.StepCrumble(1 / 40f, sy2, null);
                }
            }
            else
            {
                for (int k = 0; k < 8; k++) y2.StepCrumble(1 / 40f, sy2, null);
            }
            using var cell = new Surface(400, 420);
            Sky(cell); cell.FillRect(0, 390, 400, 30, Px.Premul(235, 242, 252, 255));
            y2.Render(cell, sy2, art);
            for (int y = 0; y < 420; y++)
                cell.Row(y).CopyTo(strip.Row(y).Slice(f * 400, 400));
        }
        Png.Save(s, Path.Combine(Out, "preview-snowman-crumble.png"));
        Png.Save(strip, Path.Combine(Out, "preview-snowman-crumble-strip.png"));
    }
}
