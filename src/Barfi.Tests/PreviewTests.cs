using System.Numerics;
using Barfi.Core.Gfx;
using Barfi.Core.Rug;
using Barfi.Core.Weather;

namespace Barfi.Tests;

/// <summary>Renders a mock desktop frame (wallpaper, windows, taskbar, rug, snow overlay, lights) for the README.</summary>
public class PreviewTests
{
    const int W = 1920, H = 1080;

    internal static void Wallpaper(Surface s, bool icons = true)
    {
        for (int y = 0; y < H; y++)
        {
            float t = y / (float)H;
            uint c = Px.Premul((int)(18 + 40 * t), (int)(30 + 50 * t), (int)(78 + 70 * t), 255);
            s.Row(y).Fill(c);
        }
        // mountains
        for (int x = 0; x < W; x++)
        {
            float m1 = 700 - 160 * MathF.Abs(MathF.Sin(x * 0.0021f + 0.7f)) - 60 * MathF.Sin(x * 0.011f);
            float m2 = 820 - 90 * MathF.Abs(MathF.Sin(x * 0.0037f + 2.1f)) - 25 * MathF.Sin(x * 0.03f);
            for (int y = (int)m1; y < H; y++) s.Blend(x, y, Px.Premul(46, 62, 110, 255));
            for (int y = (int)m1; y < m1 + 18 && y < H; y++) s.Blend(x, y, Px.Premul(220, 230, 250, 200));
            for (int y = (int)m2; y < H; y++) s.Blend(x, y, Px.Premul(30, 42, 80, 255));
        }
        if (!icons) return;
        // desktop icons (the mess the rug hides)
        var rnd = new Random(3);
        for (int i = 0; i < 40; i++)
        {
            int x = 700 + rnd.Next(0, 520), y = 400 + rnd.Next(0, 320);
            uint c = Px.Premul(rnd.Next(80, 255), rnd.Next(80, 255), rnd.Next(80, 255), 255);
            s.FillRect(x, y, 34, 34, c);
            s.FillRect(x + 4, y + 38, 26, 4, Px.Premul(230, 230, 230, 200));
        }
    }

    internal static void Window(Surface s, WinRect w, string kind)
    {
        s.FillRect(w.Left + 6, w.Top + 10, w.Width, w.Height, Px.Premul(0, 0, 0, 70));
        s.FillRect(w.Left, w.Top, w.Width, w.Height, kind == "dark" ? Px.Premul(32, 33, 38, 255) : Px.Premul(246, 246, 248, 255));
        s.FillRect(w.Left, w.Top, w.Width, 34, kind == "dark" ? Px.Premul(44, 45, 52, 255) : Px.Premul(226, 230, 238, 255));
        for (int i = 0; i < 3; i++) s.FillRect(w.Right - 40 - i * 46, w.Top + 14, 14, 2, Px.Premul(120, 120, 130, 255));
        var rnd = new Random((int)w.Id);
        for (int y = w.Top + 60; y < w.Bottom - 30; y += 28)
            s.FillRect(w.Left + 30, y, rnd.Next(w.Width / 3, w.Width - 60), 10, kind == "dark" ? Px.Premul(90, 200, 120, 255) : Px.Premul(190, 196, 210, 255));
    }

    internal static void Taskbar(Surface s, WinRect t)
    {
        s.FillRect(t.Left, t.Top, t.Width, t.Height, Px.Premul(28, 30, 40, 235));
        int n = 9, x0 = W / 2 - n * 24;
        for (int i = 0; i < n; i++)
            s.FillRect(x0 + i * 48 + 8, t.Top + 10, 30, 30, Px.Premul(60 + i * 20, 120 + (i * 37) % 120, 230 - i * 15, 255));
    }

    [Fact]
    public void RenderMockDesktop()
    {
        var front = new WinRect(1, 1290, 250, 1850, 640);
        var back = new WinRect(2, 70, 170, 640, 600);
        var taskbar = new WinRect(3, 0, H - 48, W, H, IsTaskbar: true);
        var wins = new List<WinRect> { front, back, taskbar };

        var sim = new WeatherSim(W, H, 1, seed: 11);
        sim.Configure(new WeatherConfig { Intensity = 0.85f, Speed = 0.9f, Size = 0.55f, Wind = 0.15f });
        sim.UpdateLedges(LedgeBuilder.Build(wins, new IntRect(0, 0, W, H), true));
        for (int i = 0; i < 60 * 150; i++) sim.Step(1 / 60f);
        sim.StartPlow(W * 0.30f);
        for (int i = 0; i < 60 * 2; i++) sim.Step(1 / 60f);
        var lights = new Lights(); lights.Layout(W, 1); lights.Step(1.3f);

        // rug on the desktop, one corner folded back
        var tex = RugTexture.LoadEmbedded();
        float rw = W * 0.30f, rh = rw * tex.Height / tex.Width;
        var cloth = new Cloth(rw, rh, new Vector2(690, 390));
        var rr = new RugRenderer(tex) { Center = new Vector2(W / 2f, H / 2f) };
        int corner = cloth.Idx(cloth.NX - 1, 0);
        var st = cloth.P[corner];
        cloth.Grab(corner, st);
        for (int f = 0; f < 70; f++)
        {
            float t = (f + 1) / 70f;
            var tg = Vector3.Lerp(st, new Vector3(st.X - rw * 0.42f, st.Y + rh * 0.55f, 0), t); tg.Z = 30 + 50 * MathF.Sin(t * 2.4f);
            cloth.MoveGrab(tg); cloth.Step(1 / 60f);
        }

        using var desk = new Surface(W, H);
        Wallpaper(desk);
        rr.Render(desk, cloth);
        Window(desk, back, "light");
        Window(desk, front, "dark");
        Taskbar(desk, taskbar);
        using var overlay = new Surface(W, H);
        sim.Render(overlay);
        lights.Render(overlay);
        for (int i = 0; i < desk.Pixels.Length; i++) desk.Pixels[i] = Px.Over(desk.Pixels[i], overlay.Pixels[i]);
        Png.Save(desk, Path.Combine(RugTests.OutDir, "preview-desktop.png"));

        Assert.True(sim.Packs[1].Average() > 2);
        Assert.True(sim.Packs[-1].Average() > 3);
    }
}
