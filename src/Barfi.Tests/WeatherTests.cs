using Barfi.Core.Gfx;
using Barfi.Core.Weather;

namespace Barfi.Tests;

public class WeatherTests
{
    static readonly IntRect Mon = new(0, 0, 1920, 1080);

    [Fact]
    public void SubtractIntervals()
    {
        Assert.Equal(new List<(int, int)> { (0, 10), (20, 30) }, LedgeBuilder.Subtract(0, 30, new[] { (10, 20) }));
        Assert.Empty(LedgeBuilder.Subtract(0, 30, new[] { (-5, 40) }));
        Assert.Equal(new List<(int, int)> { (5, 8) }, LedgeBuilder.Subtract(0, 10, new[] { (0, 5), (8, 12), (3, 4) }));
    }

    [Fact]
    public void LedgesRespectZOrderAndTaskbar()
    {
        var wins = new List<WinRect>
        {
            new(1, 300, 200, 900, 700),                 // front window
            new(2, 100, 400, 1200, 900),                // behind; its top edge at y=400 is partly covered by window 1
            new(3, 0, 1032, 1920, 1080, IsTaskbar: true),
            new(4, 0, 0, 1920, 1032),                   // maximised: no ledge (top at screen top)
        };
        var ls = LedgeBuilder.Build(wins, Mon, includeWindows: true);
        var g = ls.Single(l => l.IsGround);
        Assert.Equal(1032, g.Top);
        var l1 = ls.Single(l => l.Id == 1);
        Assert.Equal(new List<(int, int)> { (300, 900) }, l1.Visible);
        var l2 = ls.Single(l => l.Id == 2);
        Assert.Equal(new List<(int, int)> { (100, 300), (900, 1200) }, l2.Visible);
        Assert.DoesNotContain(ls, l => l.Id == 4);
        // desktop-only placement: only the ground
        Assert.Single(LedgeBuilder.Build(wins, Mon, includeWindows: false));
    }

    [Fact]
    public void LedgesAreMonitorLocal()
    {
        var mon2 = new IntRect(1920, 0, 1920, 1080);
        var ls = LedgeBuilder.Build(new List<WinRect> { new(7, 2000, 300, 2600, 800) }, mon2, true);
        var l = ls.Single(x => x.Id == 7);
        Assert.Equal(80, l.Left); Assert.Equal(300, l.Top);
        Assert.Equal(1080, ls.Single(x => x.IsGround).Top);
    }

    [Fact]
    public void SnowPackCapsAndTapersAtEnds()
    {
        var l = new Ledge { Id = 1, Left = 100, Right = 400, Top = 300, Visible = { (100, 400) } };
        var pk = new SnowPack(l, 16);
        var rnd = new Random(1);
        for (int i = 0; i < 20000; i++) pk.Deposit(100 + (float)rnd.NextDouble() * 300, 20, rnd);
        for (int k = 0; k < 50; k++) pk.Relax();
        Assert.True(pk.H.Max() <= 16.001f);
        Assert.True(pk.HeightAt(250) > 14);
        Assert.True(pk.H[0] < 3, "snow slides off window corners");
        float removed = pk.Erase(250, 300 - 8, 20);
        Assert.True(removed > 0);
        Assert.True(pk.HeightAt(250) < 1);
        Assert.True(pk.HeightAt(350) > 14);
    }

    [Fact]
    public void SnowAccumulatesOnVisibleLedgesAndDropsWhenWindowMoves()
    {
        var sim = new WeatherSim(1920, 1080, 1, seed: 42);
        sim.Configure(new WeatherConfig { Intensity = 1, Speed = 1 });
        var wins = new List<WinRect> { new(1, 400, 300, 1300, 800), new(9, 0, 1032, 1920, 1080, IsTaskbar: true) };
        sim.UpdateLedges(LedgeBuilder.Build(wins, Mon, true));
        for (int i = 0; i < 60 * 40; i++) sim.Step(1 / 60f);
        Assert.True(sim.Packs.ContainsKey(1));
        Assert.True(sim.Packs[1].Average() > 1.5f, $"window drift {sim.Packs[1].Average()}");
        Assert.True(sim.Packs[-1].Average() > 3f, $"ground drift {sim.Packs[-1].Average()}");
        // move the window: its drift falls off
        wins[0] = new WinRect(1, 450, 320, 1350, 820);
        sim.UpdateLedges(LedgeBuilder.Build(wins, Mon, true));
        Assert.True(!sim.Packs.ContainsKey(1) || sim.Packs[1].Average() < 0.5f);
        sim.ClearAll();
        Assert.Empty(sim.Packs);
    }

    [Fact]
    public void ShovelRemovesSnow()
    {
        var sim = new WeatherSim(1920, 1080, 1, seed: 1);
        sim.Configure(new WeatherConfig { Intensity = 1, Speed = 1 });
        sim.UpdateLedges(LedgeBuilder.Build(new List<WinRect>(), Mon, true));
        for (int i = 0; i < 60 * 60; i++) sim.Step(1 / 60f);
        var g = sim.Packs[-1];
        float before = g.HeightAt(500);
        Assert.True(before > 3);
        for (int x = 400; x < 600; x += 10) sim.Shovel(x, 1080 - 5, 30);
        Assert.True(g.HeightAt(500) < 0.5f);
    }

    [Theory]
    [InlineData(WeatherTheme.Snow)]
    [InlineData(WeatherTheme.Rain)]
    [InlineData(WeatherTheme.Leaves)]
    [InlineData(WeatherTheme.Petals)]
    [InlineData(WeatherTheme.Fireflies)]
    [InlineData(WeatherTheme.Custom)]
    public void AllThemesRunAndRender(WeatherTheme theme)
    {
        var sim = new WeatherSim(1280, 720, 1, seed: 5);
        sim.Configure(new WeatherConfig { Theme = theme, Intensity = 0.7f, Wind = 0.4f, CustomImage = theme == WeatherTheme.Custom ? MakeStar() : null });
        sim.UpdateLedges(LedgeBuilder.Build(new List<WinRect> { new(1, 200, 300, 900, 600) }, new IntRect(0, 0, 1280, 720), true));
        using var s = new Surface(1280, 720);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 300; i++) { sim.Step(1 / 60f); s.Clear(); sim.Render(s); }
        Assert.True(sim.ParticleCount > 10);
        int nonEmpty = 0; foreach (var p in s.Pixels) if (p != 0) nonEmpty++;
        Assert.True(nonEmpty > 200, $"{theme} drew {nonEmpty} px");
        Assert.True(sw.Elapsed.TotalMilliseconds / 300 < 25, $"{theme}: {sw.Elapsed.TotalMilliseconds / 300:F1} ms/frame");
        Png.Save(s, Path.Combine(RugTests.OutDir, $"theme-{theme}.png"), Px.Premul(25, 35, 70, 255));
    }

    static Sprite MakeStar()
    {
        var c = new Canvas(40, 40);
        var pts = Enumerable.Range(0, 10).Select(i => { float a = i * MathF.PI / 5 - MathF.PI / 2; float r = i % 2 == 0 ? 19 : 8; return (20 + r * MathF.Cos(a), 20 + r * MathF.Sin(a)); }).ToArray();
        c.Polygon(pts, 1, 0.85f, 0.2f);
        return c.ToSprite();
    }

    [Fact]
    public void LightsRenderAllStyles()
    {
        var l = new Lights();
        l.Layout(1280, 1);
        using var s = new Surface(1280, 80);
        foreach (LightsStyle st in Enum.GetValues<LightsStyle>())
        {
            l.Style = st; s.Clear();
            for (int i = 0; i < 30; i++) l.Step(1 / 30f);
            l.Render(s);
            int lit = 0; foreach (var p in s.Pixels) if (p >> 24 > 100) lit++;
            Assert.True(lit > 500, st.ToString());
        }
    }
}
