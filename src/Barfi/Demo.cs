using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Barfi.Core.Settings;
using Barfi.Core.Weather;

namespace Barfi;

/// <summary>
/// --demo: a scripted ~22 s tour of the real app for screen recordings.
/// Everything on screen is the normal engine; the script only plays the part of the mouse
/// (rolling snowballs) and presses the same buttons a user would (music, Call Santa).
/// Settings are changed in memory only and are not saved.
/// </summary>
sealed class Demo
{
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    readonly App _app;
    readonly Stopwatch _clock = new();
    readonly DispatcherTimer _timer = new(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(15) };
    readonly Random _rnd = new(11);
    double _last;
    int _step;
    bool _down;

    public Demo(App app) { _app = app; }

    Engine E => _app.Engine;

    public void Start()
    {
        var s = E.S;
        s.WeatherOn = true; s.Theme = WeatherTheme.Snow; s.Intensity = 0.85f; s.Accumulate = true;
        s.Penguins = true; s.Snowman = false; s.Plow = false; s.TreeCount = 3; s.LightsOn = false; s.RugOn = false;
        s.SantaOn = true; s.SantaMusic = false; s.SantaJingle = false; s.SoundEffects = false;
        s.PauseOnFullscreen = false; s.Paused = false; s.SnowballMouse = true;
        s.WidgetOn = true;
        var wa = System.Windows.SystemParameters.WorkArea;
        s.WidgetX = wa.Right - 268 - 24; s.WidgetY = wa.Top + 24;
        E.Apply(s);
        _app.SyncWidget();
        E.ClearSnow(); E.ClearSnowmen(); E.PostponeSanta(600);
        var o = E.DemoOverlay; if (o != null) o.Sim.HoldTree = true;
        Log.Write("demo: start");
        _clock.Start();
        _timer.Tick += (_, _) => { try { Tick(); } catch (Exception ex) { Log.Write("demo: " + ex); _timer.Stop(); } };
        _timer.Start();
    }

    // roll/carry segments: (t0, t1, x0, y0 offset above snow, x1, y1 offset, action at end)
    void Tick()
    {
        double t = _clock.Elapsed.TotalSeconds, dt = Math.Min(0.05, t - _last); _last = t;
        var o = E.DemoOverlay; if (o == null) return;
        var sim = o.Sim; var pack = sim.EnsureGroundPack(); if (pack == null) return;
        float W = pack.Right - pack.Left;

        // the snow piles up a little faster than in normal use so the tour fits in 20 s
        if (t < 3.6) Feed(pack, pack.Left + W * 0.18f, pack.Left + W * 0.85f, 5f * (float)dt * W);
        if (t > 3.6 && t < 9.0) Feed(pack, pack.Left + W * 0.18f, pack.Left + W * 0.85f, 2f * (float)dt * W);
        if (t > 10.0 && t < 12.0 && pack.Average() < 4.5f * o.Monitor.Scale) Feed(pack, pack.Left, pack.Right, 2.5f * (float)dt * W);
        if (t > 3.0) sim.HoldTree = false;

        float sx = pack.Left + W * 0.70f;                // where the snowman is built
        // ball 1: roll a long way along the snow so it grows big, then back to the build spot
        Drag(o, t, 3.6, 5.6, pack.Left + W * 0.28f, 0, pack.Left + W * 0.80f, 0, lift: false, release: false);
        Drag(o, t, 5.6, 6.0, pack.Left + W * 0.80f, 0, sx, 0, lift: false);
        // ball 2: roll, lift, carry onto ball 1
        Drag(o, t, 6.2, 7.5, pack.Left + W * 0.20f, 0, pack.Left + W * 0.50f, 0, lift: false, release: false);
        Drag(o, t, 7.5, 8.3, pack.Left + W * 0.50f, 0, sx, 1, lift: true);
        // ball 3 (head)
        Drag(o, t, 8.5, 9.1, pack.Left + W * 0.40f, 0, pack.Left + W * 0.54f, 0, lift: false, release: false);
        Drag(o, t, 9.1, 9.9, pack.Left + W * 0.54f, 0, sx, 2, lift: true);

        if (_plow == 0 && t > 10.2) { _plow = 1; E.SendPlow(); }
        if (_step == 0 && t > 12.0) { _step = 1; Music.Select(1); _app.ShowMusic(); }
        if (_step == 1 && t > 12.4) { _step = 2; Music.Play(1, Music.Tracks[1].SantaStartSeconds); }   // same as pressing Play
        if (_step == 2 && t > 14.8) { _step = 3; E.CallSanta(); }
        if (_step == 3 && t > 21.5) { _step = 4; _app.CloseMusic(); }
        if (t > 30) { _timer.Stop(); Log.Write("demo: end"); }
    }

    void Feed(Barfi.Core.Weather.SnowPack pack, float x0, float x1, float volume)
    {
        for (int i = 0; i < 6; i++) pack.Deposit(x0 + (float)_rnd.NextDouble() * (x1 - x0), volume / 6, _rnd);
    }

    // stage: 0 = on the snow, 1 = above ball 1, 2 = above the 2-ball stack
    void Drag(Overlay o, double t, double t0, double t1, float x0, int stage0, float x1, int stage1, bool lift, bool release = true)
    {
        if (t < t0 || (t > t1 && !_downFor(t0))) return;
        var sim = o.Sim; var mb = o.Monitor.Bounds; float sc = o.Monitor.Scale;
        float Y(float x, int stage)
        {
            float sy = sim.SurfaceY(x);
            return stage switch { 0 => sy - 2 * sc, 1 => sy - 150 * sc, _ => sy - 205 * sc };
        }
        if (!_down)
        {
            float y = Y(x0, stage0);
            if (_carry) _carry = false;                     // still holding the ball rolled in the previous segment
            else if (!o.HookDown(x0, y)) return;
            _down = true; _active = t0;
            SetCursorPos(mb.X + (int)x0, mb.Y + (int)y);
        }
        double k = Math.Clamp((t - t0) / (t1 - t0), 0, 1);
        double e = k * k * (3 - 2 * k);
        float x = (float)(x0 + (x1 - x0) * e);
        float yy;
        if (lift) { float ya = Y(x0, 0) - 20 * sc, yb = Y(x1, stage1); float hop = (float)Math.Sin(Math.PI * Math.Min(1, k * 1.6)) * 60 * sc; yy = (float)(ya + (yb - ya) * Math.Min(1, k * 1.6)) - (k < 0.62 ? hop : 0); }
        else yy = Y(x, 0);
        o.HookMove(x, yy);
        SetCursorPos(mb.X + (int)x, mb.Y + (int)yy);
        if (k >= 1)
        {
            if (release) o.HookUp(x, yy);
            _down = false; _active = -1;
            if (!release) _carry = true;
        }
        E.MarkDirty();
    }
    double _active = -1; bool _carry; int _plow;
    bool _downFor(double t0) => _down && Math.Abs(_active - t0) < 1e-6;
}

/// <summary>--soak[=minutes]: a few minutes of rough use (Santa calls, play/seek/crossfade, windows opening and closing)
/// to shake out exceptions; everything goes to the log. Settings are not saved. Quits at the end.</summary>
sealed class Soak
{
    readonly App _app;
    readonly double _minutes;
    readonly Stopwatch _clock = new();
    readonly DispatcherTimer _timer = new(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(120) };
    readonly Random _rnd = new(5);
    double _next, _nextSanta = 2;
    int _n, _burst;

    public Soak(App app, double minutes) { _app = app; _minutes = minutes; }

    public void Start()
    {
        var s = _app.Engine.S;
        s.WeatherOn = true; s.Penguins = true; s.SantaOn = true; s.SantaMusic = true; s.SantaMusicPlayToEnd = _rnd.Next(2) == 0;
        s.PauseOnFullscreen = false; s.Paused = false; s.WidgetOn = true;
        _app.Engine.Apply(s); _app.SyncWidget();
        Log.Write($"soak: start {_minutes} min");
        _clock.Start();
        _timer.Tick += (_, _) => { try { Tick(); } catch (Exception ex) { Log.Write("soak EXCEPTION: " + ex); } };
        _timer.Start();
    }

    void Tick()
    {
        double t = _clock.Elapsed.TotalSeconds;
        if (t > _minutes * 60) { _timer.Stop(); Log.Write($"soak: done, {_n} actions"); _app.Quit(); return; }
        if (_burst > 0) { _burst--; Music.SeekRatio(_rnd.NextDouble()); return; }   // a fast slider drag
        if (t >= _nextSanta) { _nextSanta = t + 9 + _rnd.NextDouble() * 8; _app.Engine.S.SantaMusicPlayToEnd = _rnd.Next(2) == 0; _app.Engine.CallSanta(); _app.Wake(); _n++; Log.Write($"soak: call santa (toEnd={_app.Engine.S.SantaMusicPlayToEnd})"); return; }
        if (t < _next) return;
        _next = t + 0.4 + _rnd.NextDouble() * 1.6;
        _n++;
        switch (_rnd.Next(11))
        {
            case 0: Music.Play(_rnd.Next(Music.Tracks.Length), _rnd.NextDouble() * 60); break;
            case 1: Music.Toggle(); break;
            case 2: Music.SeekRatio(_rnd.NextDouble()); break;
            case 3: _burst = 8; break;
            case 4: Music.Next(); break;
            case 5: _app.ShowMusic(); break;
            case 6: _app.CloseMusic(); break;
            case 7: _app.ShowSettings(); break;
            case 8: _app.Update(s => s.WidgetOn = !s.WidgetOn); break;
            case 9: _app.Engine.AddTree(); break;
            default: _app.Engine.SendPlow(); break;
        }
    }
}
