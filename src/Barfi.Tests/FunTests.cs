using Barfi.Core.Fun;
using Barfi.Core.Gfx;
using Barfi.Core.Weather;

namespace Barfi.Tests;

public class FunTests
{
    const int W = 1920, H = 1080;
    static string Out => RugTests.OutDir;

    static Sprite FakeIcon(int seed, string label = "")
    {
        var rnd = new Random(seed);
        var c = new Canvas(76, 76);
        float r = rnd.Next(60, 255) / 255f, g = rnd.Next(60, 255) / 255f, b = rnd.Next(60, 255) / 255f;
        if (seed % 3 == 0)
        {   // folder
            c.Polygon(new[] { (14f, 14f), (32f, 14f), (36f, 20f), (62f, 20f), (62f, 50f), (14f, 50f) }, 0.95f, 0.78f, 0.3f);
            c.Fill((x, y) => x > 14 && x < 62 && y > 24 && y < 50, 1f, 0.86f, 0.42f);
        }
        else
        {
            c.Fill((x, y) => x > 18 && x < 58 && y > 10 && y < 52 && (MathF.Min(x - 18, 58 - x) > 4 || MathF.Min(y - 10, 52 - y) > 4 || true), r, g, b);
            c.Fill((x, y) => x > 26 && x < 50 && y > 22 && y < 40, 1, 1, 1, 0.7f);
        }
        c.Fill((x, y) => x > 10 && x < 66 && y > 58 && y < 64, 0.95f, 0.95f, 0.95f, 0.9f);
        c.Fill((x, y) => x > 18 && x < 58 && y > 66 && y < 71, 0.95f, 0.95f, 0.95f, 0.9f);
        return c.ToSprite();
    }

    static List<DesktopItem> FakeItems(int n = 14)
    {
        var list = new List<DesktopItem>();
        for (int i = 0; i < n; i++)
            list.Add(new DesktopItem { Name = $"Item {i}", Image = FakeIcon(i), X = 50 + (i / 7) * 90, Y = 60 + (i % 7) * 96 });
        return list;
    }

    static void Composite(Surface desk, Surface over) { for (int i = 0; i < desk.Pixels.Length; i++) desk.Pixels[i] = Px.Over(desk.Pixels[i], over.Pixels[i]); }

    // ------------------------------------------------------------ detector
    [Theory]
    [InlineData("Tax Report 2024.pdf", "report", true)]
    [InlineData("Tax Report 2024.pdf", "tax 2024", true)]
    [InlineData("Tax Report 2024.pdf", "TAX REPORT", true)]
    [InlineData("Tax Report 2024.pdf", "reprot", true)]          // one typo
    [InlineData("Tax Report 2024.pdf", "invoice", false)]
    [InlineData("Résumé_final.docx", "resume final", true)]
    [InlineData("holiday-photos", "holiday photos", true)]
    [InlineData("عکس‌های سفر", "سفر", true)]
    [InlineData("كتاب", "کتاب", true)]                              // Arabic kaf vs Persian kaf
    [InlineData("Game", "", false)]
    [InlineData("cat.png", "dog", false)]
    public void DetectorMatchesNames(string name, string query, bool expected) => Assert.Equal(expected, Treasure.NameMatches(name, query));

    [Fact]
    public void DetectorBeepsFasterWhenCloser()
    {
        Assert.Equal(0, Treasure.BeepInterval(2000, 1));
        float far = Treasure.BeepInterval(450, 1), mid = Treasure.BeepInterval(200, 1), near = Treasure.BeepInterval(10, 1);
        Assert.True(far > mid && mid > near && near > 0.05f, $"{far} {mid} {near}");
    }

    [Fact]
    public void DetectorReadsSmallTextFilesOnly()
    {
        var dir = Directory.CreateTempSubdirectory("wt");
        var a = Path.Combine(dir.FullName, "notes.txt"); File.WriteAllText(a, "the treasure map is under the rug");
        var b = Path.Combine(dir.FullName, "img.png"); File.WriteAllText(b, "treasure");
        Assert.True(Treasure.ContentMatches(a, "treasure map"));
        Assert.False(Treasure.ContentMatches(a, "gold"));
        Assert.False(Treasure.ContentMatches(b, "treasure"));
        Assert.Equal("the treasure map is under the rug", File.ReadAllText(a));   // untouched
        dir.Delete(true);
    }

    // ------------------------------------------------------------ closet


    // ------------------------------------------------------------ snowman
    [Fact]
    public void MouseGrabRollsCarriesAndStacksSnowballs()
    {
        var sim = new WeatherSim(W, H, 1, seed: 9);
        sim.Configure(new WeatherConfig { Intensity = 1f, Speed = 1f, Size = 0.6f });
        for (int i = 0; i < 60 * 60; i++) sim.Step(1 / 60f);
        var pack = sim.GroundPack!; var yard = sim.Yard;
        Func<float, float> sy = sim.SurfaceY;
        // presses away from the snow are ignored (the desktop keeps them)
        Assert.Equal(SnowmanYard.GrabKind.None, yard.HitTest(900, 200, sy, pack));
        Assert.Equal(SnowmanYard.GrabKind.None, yard.HitTest(900, sy(900) - 60, sy, pack));
        float[] starts = { 500, 1000, 1450 };
        for (int b = 0; b < 3; b++)
        {
            float x = starts[b], y = sy(x) + 2;
            Assert.Equal(SnowmanYard.GrabKind.NewBall, yard.Grab(x, y, sy, pack));
            float h0 = pack.HeightAt(x + 30);
            for (int k = 0; k < 150 - b * 40; k++) { x += (k / 25 % 2 == 0 ? 5 : -5); yard.MoveHeld(x, sy(x) + 2, sy, pack); }
            Assert.True(yard.RollR > yard.MinR * 1.8f, $"ball {b} grows: {yard.RollR}");
            Assert.True(float.IsNaN(yard.HeldY), "rolls on the snow");
            if (b == 0) { yard.EndRoll(); continue; }
            // lift it up (carry) and drop it on the first ball
            float tx = yard.Export()[0].X * W;
            yard.MoveHeld(x, sy(x) - 300, sy, pack);
            Assert.False(float.IsNaN(yard.HeldY), "lifted");
            float rBefore = yard.RollR;
            yard.MoveHeld(tx, sy(tx) - 300, sy, pack);
            Assert.Equal(rBefore, yard.RollR);        // carrying through the air doesn't pick up snow
            yard.EndRoll();
            Assert.Equal(1, yard.Count);
        }
        Assert.Equal(1, yard.FinishedCount);
        // a trail was left in the snow where the balls rolled
        Assert.True(pack.HeightAt(1000) < pack.MaxH);
        // drag the finished snowman along the ground
        var d0 = yard.Export()[0]; float sx = d0.X * W;
        Assert.Equal(SnowmanYard.GrabKind.Snowman, yard.Grab(sx, sy(sx) - 40, sy, pack));
        yard.MoveHeld(sx + 200, sy(sx) - 40, sy, pack); yard.EndRoll();
        Assert.InRange(yard.Export()[0].X * W - sx, 190, 210);
        // lift the top ball off an unfinished stack and put it back down on the snow
        Assert.Equal(SnowmanYard.GrabKind.NewBall, yard.Grab(300, sy(300) + 2, sy, pack));
        float xr = 300; for (int k = 0; k < 120; k++) { xr += k / 30 % 2 == 0 ? 5 : -5; yard.MoveHeld(xr, sy(xr) + 2, sy, pack); }
        yard.EndRoll();
        Assert.Equal(2, yard.Count);
        var ball = yard.Export().First(e => e.Radii.Length == 1); float bx = ball.X * W;
        Assert.Equal(SnowmanYard.GrabKind.Ball, yard.Grab(bx, sy(bx) - ball.Radii[0] * 0.8f, sy, pack));
        Assert.Equal(1, yard.Count);                 // it's in the hand now
        yard.MoveHeld(bx + 120, sy(bx) - 200, sy, pack);
        yard.EndRoll();
        Assert.Equal(2, yard.Count);

        // preview: a big ball being rolled through deep snow next to the finished snowman
        Assert.Equal(SnowmanYard.GrabKind.NewBall, yard.Grab(1300, sy(1300) + 2, sy, pack));
        float xx = 1300; for (int k = 0; k < 110; k++) { xx += 4; yard.MoveHeld(xx, sy(xx) + 2, sy, pack); }
        using var desk = new Surface(W, H);
        PreviewTests.Wallpaper(desk, icons: false);
        using var over = new Surface(W, H);
        sim.Render(over);
        Composite(desk, over);
        Png.Save(desk, Path.Combine(Out, "preview-snowball-rolling.png"));
        // close-up crop of the bottom band
        int cw = 760, ch = 300, cx0 = Math.Clamp((int)yard.RollX - 560, 0, W - cw), cy0 = H - ch;
        using var crop = new Surface(cw, ch);
        for (int y = 0; y < ch; y++) desk.Row(cy0 + y).Slice(cx0, cw).CopyTo(crop.Row(y));
        Png.Save(crop, Path.Combine(Out, "preview-snowball-closeup.png"));
        yard.CancelRoll();
    }

    [Fact]
    public void RollingSnowballsGrowAndStackIntoASnowman()
    {
        var sim = new WeatherSim(W, H, 1, seed: 5);
        sim.Configure(new WeatherConfig { Intensity = 1f, Speed = 1f, Size = 0.6f });
        for (int i = 0; i < 60 * 60; i++) sim.Step(1 / 60f);
        var pack = sim.GroundPack!;
        float before = pack.Total();
        Assert.True(sim.GroundPack!.Average() > 3, "need snow on the ground");
        var yard = sim.Yard;
        float[] xs = { 600, 1000, 1400 };
        float lastR = 0;
        for (int b = 0; b < 3; b++)
        {
            yard.BeginRoll(xs[b]);
            float x = xs[b];
            for (int k = 0; k < 160 - b * 45; k++) { x += (k / 20 % 2 == 0 ? 6 : -6); yard.RollTo(x, pack); }
            Assert.True(yard.RollR > yard.MinR * 1.8f, $"ball {b} should grow, r={yard.RollR}");
            lastR = yard.RollR;
            yard.RollTo(800, pack);                  // carry it to the first ball
            if (b == 0) { yard.EndRoll(); continue; }
            // move onto the stack and let go
            for (float t = yard.RollX; MathF.Abs(t - xsFirst(yard)) > 5; t += MathF.Sign(xsFirst(yard) - t) * 4) yard.RollTo(t, null);
            yard.EndRoll();
        }
        Assert.True(pack.Total() < before, "rolling picks the snow up");
        Assert.Equal(1, yard.Count);
        Assert.Equal(1, yard.FinishedCount);
        var data = yard.Export();
        Assert.Single(data);
        Assert.Equal(3, data[0].Radii.Length);
        Assert.True(data[0].Radii[0] >= data[0].Radii[1] && data[0].Radii[1] >= data[0].Radii[2]);

        // second, unfinished snowman being rolled + render preview
        yard.BeginRoll(1500); float xx = 1500; for (int k = 0; k < 80; k++) { xx -= 4; yard.RollTo(xx, pack); }
        using var desk = new Surface(W, H);
        PreviewTests.Wallpaper(desk, icons: false);
        using var over = new Surface(W, H);
        sim.Render(over);
        Composite(desk, over);
        Png.Save(desk, Path.Combine(Out, "preview-snowman.png"));

        var y2 = new SnowmanYard(); y2.Resize(W, 1); y2.Import(data);
        Assert.Equal(1, y2.FinishedCount);
        Assert.True(yard.RemoveAt(data[0].X * W, sim.SurfaceY(data[0].X * W) - 20, sim.SurfaceY));
        yard.CancelRoll();
        Assert.Equal(0, yard.Count);
    }

    /// <summary>Everything together the way the user sees it: snow piled on windows and the taskbar, 3D penguins,
    /// two finished snowmen, a ball being rolled, Santa's sleigh overhead and the lights.</summary>
    [Fact]
    public void RenderComposedWinterScene()
    {
        var front = new WinRect(1, 1150, 300, 1760, 700);
        var back = new WinRect(2, 140, 220, 760, 620);
        var taskbar = new WinRect(3, 0, H - 48, W, H, IsTaskbar: true);
        var sim = new WeatherSim(W, H, 1.5f, seed: 21);
        sim.Configure(new WeatherConfig { Intensity = 0.9f, Speed = 0.9f, Size = 0.6f, Wind = 0.1f });
        sim.UpdateLedges(LedgeBuilder.Build(new List<WinRect> { front, back, taskbar }, new IntRect(0, 0, W, H), true));
        for (int i = 0; i < 60 * 150; i++) sim.Step(1 / 60f);
        sim.Yard.Import(new[]
        {
            new SnowmanData { X = 0.58f, Radii = new[] { 30f, 23, 17 }, Seed = 4 },
            new SnowmanData { X = 0.80f, Radii = new[] { 26f, 20, 15 }, Seed = 1 },
        });
        // leave lots of snow so the Christmas tree grows
        for (int i = 0; i < 60 * 40; i++) sim.Step(1 / 60f);
        var pack = sim.GroundPack!;
        Func<float, float> sy = sim.SurfaceY;
        sim.Yard.Grab(820, sy(820) + 2, sy, pack);
        float xx = 820; for (int k = 0; k < 90; k++) { xx += 4; sim.Yard.MoveHeld(xx, sy(xx) + 2, sy, pack); }
        for (int i = 0; i < 20; i++) sim.Step(1 / 60f);
        var santa = new SantaSim(W, H, 1.5f, seed: 3); santa.Launch();
        for (int f = 0; f < 60 * 30 && santa.Flying && santa.Bounds().X < W * 0.25f; f++) santa.Step(1 / 60f, x => H - 40);
        var lights = new Lights(); lights.Layout(W, 1.5f); lights.Step(1.3f);

        using var desk = new Surface(W, H);
        PreviewTests.Wallpaper(desk, icons: false);
        PreviewTests.Window(desk, back, "light");
        PreviewTests.Window(desk, front, "dark");
        PreviewTests.Taskbar(desk, taskbar);
        using var over = new Surface(W, H);
        sim.Render(over);
        lights.Render(over);
        santa.Render(over);
        Composite(desk, over);
        Png.Save(desk, Path.Combine(Out, "preview-scene-3d.png"));
        int cw = 960, ch = 420, cx0 = 600, cy0 = H - ch;
        using var crop = new Surface(cw, ch);
        for (int y = 0; y < ch; y++) desk.Row(cy0 + y).Slice(cx0, cw).CopyTo(crop.Row(y));
        Png.Save(crop, Path.Combine(Out, "preview-scene-3d-ground.png"));
        sim.Yard.CancelRoll();
    }

    static float xsFirst(SnowmanYard y) => y.Export()[0].X * y.Width;

    // ------------------------------------------------------------ santa
    [Fact]
    public void SantaFliesAcrossAndDropsPresents()
    {
        var santa = new SantaSim(W, H, 1, seed: 2);
        santa.Launch();
        Assert.True(santa.Flying && santa.JingleRequested);
        int frames = 0; bool rendered = false;
        using var desk = new Surface(W, H);
        while (santa.Flying && frames < 60 * 30)
        {
            santa.Step(1 / 60f, x => H - 40);
            frames++;
            if (!rendered && santa.Bounds().X > W * 0.45f && santa.Bounds().X < W * 0.55f || (!rendered && santa.Bounds().Right < W * 0.55f && santa.Bounds().Right > W * 0.45f))
            {
                for (int k = 0; k < 90; k++) santa.Step(1 / 60f, x => H - 40);
                PreviewTests.Wallpaper(desk, icons: false);
                var l = new Lights(); l.Layout(W, 1); l.Step(1); l.Render(desk);
                santa.Render(desk);
                Png.Save(desk, Path.Combine(Out, "preview-santa.png"));
                rendered = true;
            }
        }
        Assert.True(rendered);
        Assert.False(santa.Flying, "Santa leaves the screen");
        Assert.True(santa.Animating, "presents are still lying on the snow");
    }

    // ------------------------------------------------------------ vacuum
    [Fact]
    public void VacuumSweepsEverythingThenExplodesAndRestores()
    {
        var vac = new VacuumSim(W, H, 1, seed: 4);
        var items = FakeItems();
        vac.Start(items);
        using var desk = new Surface(W, H);
        using var over = new Surface(W, H);
        bool shot = false;
        int f = 0;
        for (; f < 60 * 90 && vac.State == VacuumState.Sweeping; f++)
        {
            vac.Step(1 / 60f);
            if (!shot && items.Count(i => i.Gone) >= 5 && items.Any(i => !i.Gone))
            {
                PreviewTests.Wallpaper(desk, icons: false); over.Clear(); vac.Render(over); Composite(desk, over);
                Png.Save(desk, Path.Combine(Out, "preview-vacuum.png"));
                shot = true;
            }
        }
        Assert.True(shot);
        Assert.Equal(VacuumState.Parked, vac.State);
        Assert.All(items, i => Assert.True(i.Gone));
        Assert.True(vac.HitTest(vac.X, vac.Y));
        Assert.False(vac.HitTest(vac.X + vac.Radius * 3, vac.Y));

        vac.Explode();
        Assert.Equal(VacuumState.Exploding, vac.State);
        float hazeAtRestore = -1; bool shot2 = false, shot3 = false;
        for (f = 0; f < 60 * 10 && vac.State == VacuumState.Exploding; f++)
        {
            bool before = vac.RestoreRequested;
            vac.Step(1 / 60f);
            if (!before && vac.RestoreRequested) hazeAtRestore = vac.Haze;
            if (!shot2 && vac.ExplodeTime > 0.25f)
            {
                PreviewTests.Wallpaper(desk, icons: false); over.Clear(); vac.Render(over); Composite(desk, over);
                Png.Save(desk, Path.Combine(Out, "preview-explosion.png")); shot2 = true;
            }
            if (!shot3 && vac.ExplodeTime > 1.6f)
            {
                PreviewTests.Wallpaper(desk, icons: false); over.Clear(); vac.Render(over); Composite(desk, over);
                Png.Save(desk, Path.Combine(Out, "preview-explosion-smoke.png")); shot3 = true;
            }
        }
        Assert.True(hazeAtRestore > 0.7f, $"icons come back only while the smoke hides the screen (haze {hazeAtRestore})");
        Assert.Equal(VacuumState.Done, vac.State);
    }

    [Fact]
    public void ExplosionFrameIsFastEnough()
    {
        var vac = new VacuumSim(W, H, 1, seed: 4);
        vac.Start(FakeItems(3)); vac.Explode();
        using var over = new Surface(W, H);
        for (int i = 0; i < 90; i++) vac.Step(1 / 60f);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 10; i++) { over.Clear(); vac.Render(over); vac.Step(1 / 60f); }
        Assert.True(sw.ElapsedMilliseconds / 10.0 < 120, $"explosion frame {sw.ElapsedMilliseconds / 10.0} ms");
    }

    // ------------------------------------------------------------ previews for the detector and closet
    [Fact]
    public void RenderDetectorPreview()
    {
        var art = FunArt.For(1);
        using var desk = new Surface(W, H);
        PreviewTests.Wallpaper(desk, icons: false);
        var items = FakeItems();
        foreach (var it in items) desk.DrawSprite(it.Image, it.X, it.Y);
        var hit = items[9];
        desk.RoundRectOutline(hit.X - 40, hit.Y - 40, 80, 80, 10, 6, Px.Premul(255, 40, 40, 90));
        desk.RoundRectOutline(hit.X - 38, hit.Y - 38, 76, 76, 9, 3, Px.Premul(255, 30, 30, 255));
        var co = art.DetectorCoil;
        desk.DrawSprite(art.Detector, hit.X + 10 - co.X, hit.Y + 6 - co.Y);
        Png.Save(desk, Path.Combine(Out, "preview-detector.png"));
    }

    // ------------------------------------------------------------ air defense
    [Fact]
    public void PassVolumeIsLoudestInTheMiddle()
    {
        var santa = new SantaSim(W, H, 1, seed: 1) { Enabled = false };
        santa.Launch();
        float max = 0, first = santa.PassVolume; float atMax = 0;
        while (santa.Flying) { santa.Step(1 / 60f, x => H); if (santa.PassVolume > max) { max = santa.PassVolume; atMax = santa.X; } }
        Assert.True(first < 0.1f && max > 0.95f && MathF.Abs(atMax - W / 2f) < W * 0.1f);
    }
}
