using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Barfi.Core.Fun;
using Barfi.Core.Gfx;
using Barfi.Core.Rug;
using Barfi.Core.Settings;
using Barfi.Core.Weather;
using static Barfi.Native;

namespace Barfi;

/// <summary>Owns all effect windows and drives them each frame (UI thread only).</summary>
internal sealed class Engine : IDisposable
{
    public AppSettings S { get; private set; }
    readonly List<Overlay> _overlays = new();
    RugWindow? _rug;
    RugTexture? _rugTex;
    readonly Stopwatch _clock = Stopwatch.StartNew();
    double _last, _lastWindows, _lastMonitors, _lastZ;
    List<MonitorInfo> _monitors = new();
    Sprite? _custom; string? _customPath;
    ShovelHint? _hint;
    bool _shoveling, _building, _overlayDirty = true;
    VacuumWindow? _vacuum; bool _vacuumDone;
    DetectorWindow? _detector; bool _detectorStop;
    double _santaStepAt;
    bool _musicOn;
    public event Action? ModesChanged;
    public string LastQuery = ""; public bool LastContents;
    public event Action? SettingsChanged;
    public event Action? ShovelEnded;
    /// <summary>Wakes the frame pacer (it idles when nothing animates).</summary>
    public static Action? WakeLoop;

    public Engine(AppSettings s) { S = s; }

    public bool Shoveling => _shoveling;

    public bool Building => _building;
    public bool VacuumActive => _vacuum != null;
    public bool DetectorActive => _detector != null;

    Overlay? Primary => _overlays.FirstOrDefault(o => o.Monitor.Primary) ?? _overlays.FirstOrDefault();

    bool SantaDue
    {
        get
        {
            var sa = Primary?.Santa;
            if (sa == null || S.Paused) return false;
            if (sa.Animating) return true;
            return S.SantaOn && _clock.Elapsed.TotalSeconds - _santaStepAt >= sa.Countdown;
        }
    }

    public bool WantsFrames =>
        (!S.Paused && (S.WeatherOn || S.LightsOn) && _overlays.Count > 0) || _shoveling || _building || _overlayDirty || SantaDue
        || (_hook?.Holding ?? false) || (_rug?.Animating ?? false) || _vacuum != null || _detector != null || _overlays.Any(o => o.Sim.Yard.Crumbling);

    public void Apply(AppSettings s)
    {
        S = s;
        if (s.Theme == WeatherTheme.Custom && s.CustomImagePath != _customPath)
        {
            _customPath = s.CustomImagePath;
            _custom = ImageLoader.TryLoad(_customPath);
        }
        _monitors = Desktop.Monitors();
        Sound.Enabled = s.SoundEffects;
        SyncOverlays();
        SyncRug();
        SyncSnowballHook();
        _overlayDirty = true;
        _lastWindows = -1;
    }

    void SyncOverlays()
    {
        bool want = (S.WeatherOn || S.LightsOn || S.SantaOn || (S.Snowmen?.Count ?? 0) > 0) && _monitors.Count > 0;
        if (!want)
        {
            if (_shoveling) EndShovel();
            if (_building) EndBuild();
            foreach (var o in _overlays) o.Dispose();
            _overlays.Clear();
            return;
        }
        // one overlay per monitor, matched by device name
        foreach (var o in _overlays.ToList())
            if (!_monitors.Any(m => m.Device == o.Monitor.Device)) { o.Dispose(); _overlays.Remove(o); }
        foreach (var m in _monitors)
        {
            var o = _overlays.FirstOrDefault(x => x.Monitor.Device == m.Device);
            if (o == null)
            {
                o = new Overlay(m, S.OverWindows);
                o.EscapePressed += () => { EndShovel(); EndBuild(); };
                if (m.Primary)
                {
                    o.Sim.Yard.Import(S.Snowmen);
                    if (S.TreeOrnaments != null && S.TreeOrnaments.Count > 0)
                        o.Sim.Ornaments = S.TreeOrnaments.Select(t => new Barfi.Core.Settings.TreeOrnamentData { Kind = t.Kind, X = t.X, Y = t.Y }).ToList();
                    o.Sim.OrnamentsChanged += () => { S.TreeOrnaments = o.Sim.Ornaments; SettingsChanged?.Invoke(); };
                    var oo = o;
                    o.Sim.Yard.Changed += () => { S.Snowmen = oo.Sim.Yard.Export(); SettingsChanged?.Invoke(); };
                    o.Santa = new Barfi.Core.Fun.SantaSim(m.Bounds.W, m.Bounds.H, m.Scale);
                    _santaStepAt = _clock.Elapsed.TotalSeconds;
                }
                o.DisplayChanged += () => _lastMonitors = -10;
                _overlays.Add(o);
            }
            else { o.UpdateMonitor(m); o.Santa?.Resize(m.Bounds.W, m.Bounds.H, m.Scale); }
            if (o.Santa != null) o.Santa.Enabled = S.SantaOn;
            if (o.Topmost != S.OverWindows && !_shoveling && !_building)
            {
                if (S.OverWindows) { SetWindowLongPtr(o.Handle, GWLP_HWNDPARENT, IntPtr.Zero); o.SetTopmost(true); }
                else { o.SetTopmost(false); }
            }
            if (!S.OverWindows && !_shoveling && !_building) Desktop.PinToDesktop(o.Handle);
            o.Sim.Configure(S.ToWeatherConfig(_custom));
            o.Lights.Style = S.LightsStyle;
        }
        // the rug must sit below the desktop-level overlays
        if (!S.OverWindows && _rug != null) Desktop.PinToDesktop(_rug.Handle);
    }

    MonitorInfo? RugMonitor() => _monitors.FirstOrDefault(m => m.Primary) ?? _monitors.FirstOrDefault();

    void SyncRug()
    {
        if (!S.RugOn)
        {
            _rug?.Dispose(); _rug = null;
            return;
        }
        var m = RugMonitor();
        if (m == null) return;
        try { _rugTex ??= RugTexture.LoadEmbedded(); }
        catch (Exception e) { Log.Write("rug texture: " + e); return; }
        if (_rug == null)
        {
            _rug = new RugWindow(m, _rugTex, S.RugSize, S.RugX, S.RugY, S.RugShape);
            _rug.Moved += (fx, fy) => { S.RugX = fx; S.RugY = fy; S.RugShape = _rug?.Shape; SettingsChanged?.Invoke(); };
        }
        else _rug.Reconfigure(m, S.RugSize, S.RugX, S.RugY);
    }

    public void ResetRug() { _rug?.ResetPosition(); WakeLoop?.Invoke(); }

    public void ClearSnow() { foreach (var o in _overlays) o.Sim.ClearAll(); WakeLoop?.Invoke(); }

    /// <summary>Adds a Christmas tree (up to 5; after 5 it goes back to 3).</summary>
    public void AddTree() { S.TreeCount = S.TreeCount >= 5 ? 3 : S.TreeCount + 1; Apply(S); SettingsChanged?.Invoke(); WakeLoop?.Invoke(); }
    public void SendPlow() { foreach (var o in _overlays) o.Sim.StartPlow(); WakeLoop?.Invoke(); }

    public void BeginShovel()
    {
        if (_shoveling || _overlays.Count == 0 || !S.WeatherOn) return;
        _shoveling = true;
        Log.Write("shovel: begin");
        if (Overlay.ShovelCursor == IntPtr.Zero) Overlay.ShovelCursor = CursorFactory.Shovel(RugMonitor()?.Scale ?? 1);
        foreach (var o in _overlays) o.BeginShovel();
        RegisterHotKey(_overlays[0].Handle, 1, MOD_NOREPEAT, VK_ESCAPE);
        _hint = new ShovelHint();
        var pm = RugMonitor();
        _hint.ShowAt(pm?.Work ?? new IntRect(0, 0, 1920, 1080));
        WakeLoop?.Invoke();
    }

    public void EndShovel()
    {
        if (!_shoveling) return;
        _shoveling = false;
        Log.Write("shovel: end");
        if (_overlays.Count > 0) UnregisterHotKey(_overlays[0].Handle, 1);
        foreach (var o in _overlays) o.EndShovel(S.OverWindows);
        if (!S.OverWindows && _rug != null) Desktop.PinToDesktop(_rug.Handle);
        // close (not just hide) so the click-through layered hint window is really gone
        _hint?.Close(); _hint = null;
        ShovelEnded?.Invoke();
    }

    // ------------------------------------------------------------ snowman building

    public void BeginBuild()
    {
        if (_building || _shoveling || _overlays.Count == 0 || !S.WeatherOn) return;
        _building = true;
        Log.Write("build: begin");
        if (Overlay.MittenCursor == IntPtr.Zero) Overlay.MittenCursor = CursorFactory.Mitten(RugMonitor()?.Scale ?? 1);
        foreach (var o in _overlays) o.BeginBuild();
        RegisterHotKey(_overlays[0].Handle, 1, MOD_NOREPEAT, VK_ESCAPE);
        _hint = new ShovelHint("Drag in the snow to roll a ball · drop it on another to stack (3 = snowman) · right-click a snowman to remove · Esc to finish");
        _hint.ShowAt(RugMonitor()?.Work ?? new IntRect(0, 0, 1920, 1080));
        WakeLoop?.Invoke();
        ModesChanged?.Invoke();
    }

    public void EndBuild()
    {
        if (!_building) return;
        _building = false;
        Log.Write("build: end");
        if (_overlays.Count > 0) UnregisterHotKey(_overlays[0].Handle, 1);
        foreach (var o in _overlays) o.EndBuild(S.OverWindows);
        if (!S.OverWindows && _rug != null) Desktop.PinToDesktop(_rug.Handle);
        _hint?.Close(); _hint = null;
        _overlayDirty = true;
        ShovelEnded?.Invoke();
        ModesChanged?.Invoke();
    }

    // ------------------------------------------------------------ snowball rolling straight on the desktop

    MouseHook? _hook;
    Overlay? _grab;
    List<RECT> _iconRects = new();
    double _iconRectsAt = -100;
    bool _iconRefreshing;

    bool SnowballHookWanted => S.WeatherOn && S.Theme == WeatherTheme.Snow && _overlays.Count > 0;

    void SyncSnowballHook()
    {
        if (SnowballHookWanted)
        {
            if (_hook != null) return;
            _hook = new MouseHook { Down = HookDown, Move = HookMove, Up = HookUp };
            if (!_hook.Installed) { _hook.Dispose(); _hook = null; return; }
            Log.Write("snowball hook: on");
        }
        else if (_hook != null)
        {
            if (_grab != null) { _grab.Sim.Yard.EndRoll(); _grab = null; }
            _hook.Dispose(); _hook = null;
            Log.Write("snowball hook: off");
        }
    }

    static bool IsBareDesktop(int x, int y)
    {
        var h = WindowFromPoint(new POINT { X = x, Y = y });
        if (h == IntPtr.Zero) return false;
        var root = GetAncestor(h, 2 /* GA_ROOT */);
        string cls = ClassName(root == IntPtr.Zero ? h : root);
        return cls is "Progman" or "WorkerW" or "#32769";
    }

    bool HookDown(int x, int y)
    {
        if (_building || _shoveling || _grab != null) return false;
        Overlay? o = null;
        foreach (var ov in _overlays)
        {
            var b = ov.Monitor.Bounds;
            if (x >= b.X && x < b.Right && y >= b.Y && y < b.Bottom) { o = ov; break; }
        }
        if (o == null || o.SuspendedForFullscreen || !o.SnowAvailable) return false;
        // only over the bare desktop (not over an app window, the taskbar, or our own windows) ...
        if (!IsBareDesktop(x, y)) return false;
        // ... and never on a desktop icon
        foreach (var r in _iconRects) if (x >= r.Left && x < r.Right && y >= r.Top && y < r.Bottom) return false;
        var mb = o.Monitor.Bounds;
        o.AllowNewBall = S.SnowballMouse;
        if (!o.HookDown(x - mb.X, y - mb.Y)) return false;
        _grab = o;
        WakeLoop?.Invoke();
        return true;
    }

    void HookMove(int x, int y)
    {
        var o = _grab; if (o == null) return;
        var mb = o.Monitor.Bounds;
        o.HookMove(x - mb.X, y - mb.Y);
        WakeLoop?.Invoke();
    }

    void HookUp(int x, int y)
    {
        var o = _grab; _grab = null; if (o == null) return;
        var mb = o.Monitor.Bounds;
        o.HookUp(x - mb.X, y - mb.Y);
        _overlayDirty = true;
        WakeLoop?.Invoke();
    }

    /// <summary>Keeps a copy of the desktop icon cells so presses on icons are never taken (refreshed in the background).</summary>
    void RefreshIconRects(double now)
    {
        if (_hook == null || _iconRefreshing || now - _iconRectsAt < 4) return;
        _iconRectsAt = now; _iconRefreshing = true;
        System.Threading.Tasks.Task.Run(() =>
        {
            try
            {
                var list = DesktopIcons.EnumerateListView().Select(i => i.Rect).ToList();
                System.Windows.Application.Current?.Dispatcher.BeginInvoke(new Action(() => { _iconRects = list; _iconRefreshing = false; }));
            }
            catch (Exception e) { Log.Write("icon rects: " + e.Message); _iconRefreshing = false; }
        });
    }

    /// <summary>Primary-monitor overlay (used by the --demo tour).</summary>
    internal Overlay? DemoOverlay => Primary;
    internal void PostponeSanta(float s) => Primary?.Santa?.Postpone(s);
    internal void MarkDirty() { _overlayDirty = true; WakeLoop?.Invoke(); }

    public void ClearSnowmen()
    {
        foreach (var o in _overlays) o.Sim.Yard.Clear();
        S.Snowmen = null; SettingsChanged?.Invoke();
        _overlayDirty = true; WakeLoop?.Invoke();
    }

    bool _santaManual;   // the visit was asked for with the button (his song still yields to a playing gramophone)

    public void CallSanta()
    {
        if (_overlays.Count == 0) { S.SantaOn = true; Apply(S); }
        var sa = Primary?.Santa;
        if (sa != null && !sa.Flying) { _santaManual = true; sa.Launch(); }
        WakeLoop?.Invoke();
    }

    // ------------------------------------------------------------ robot vacuum

    public void StartVacuum()
    {
        if (_vacuum != null) return;
        var m = RugMonitor();
        if (m == null) return;
        List<IconInfo> icons;
        try { icons = DesktopIcons.Enumerate(images: true, m.Scale); }
        catch (Exception e) { Log.Write("vacuum icons: " + e); icons = new(); }
        try
        {
            _vacuum = new VacuumWindow(m, icons);
            _vacuum.Finished += () => _vacuumDone = true;
        }
        catch (Exception e) { Log.Write("vacuum: " + e); DesktopIcons.Show(); _vacuum = null; }
        WakeLoop?.Invoke();
        ModesChanged?.Invoke();
    }

    public void StopVacuum()
    {
        if (_vacuum == null) { DesktopIcons.Show(); return; }
        try { _vacuum.Dispose(); } finally { _vacuum = null; DesktopIcons.Show(); }
        ModesChanged?.Invoke();
    }

    // ------------------------------------------------------------ treasure detector

    public void StartDetector(string query, bool contents)
    {
        StopDetector();
        LastQuery = query; LastContents = contents;
        float scale = RugMonitor()?.Scale ?? 1;
        _detector = new DetectorWindow(query, contents, scale);
        _detector.Stopped += () => _detectorStop = true;
        _hint?.Close();
        _hint = new ShovelHint($"Treasure detector: looking for \"{query}\" · move over the desktop · Esc to stop");
        _hint.ShowAt(RugMonitor()?.Work ?? new IntRect(0, 0, 1920, 1080));
        var h = _hint;
        var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
        t.Tick += (_, _) => { t.Stop(); if (_hint == h && !_shoveling && !_building) { h.Close(); _hint = null; } };
        t.Start();
        WakeLoop?.Invoke();
        ModesChanged?.Invoke();
    }

    public void StopDetector()
    {
        if (_detector == null) return;
        _detector.Dispose(); _detector = null; _detectorStop = false;
        Log.Write("detector: stop");
        ModesChanged?.Invoke();
    }

    /// <summary>One frame.</summary>
    public void Tick()
    {
        double now = _clock.Elapsed.TotalSeconds;
        float dt = (float)Math.Clamp(now - _last, 0, 0.05);
        _last = now;

        if (now - _lastMonitors > 3)
        {
            _lastMonitors = now;
            var mons = Desktop.Monitors();
            if (!mons.SequenceEqual(_monitors)) { _monitors = mons; SyncOverlays(); SyncRug(); }
            foreach (var o in _overlays) o.ReassertTopmost();
        }
        if (now - _lastZ > 4 && !S.OverWindows)
        {
            _lastZ = now;
            if (_rug != null && _overlays.Count == 0 && !Desktop.IsDirectlyAboveDesktop(_rug.Handle)) Desktop.PinToDesktop(_rug.Handle);
        }

        // Esc ends shovel mode (the global hotkey is the primary path; polling is a fallback)
        if (_shoveling && (GetAsyncKeyState((int)VK_ESCAPE) & 0x8000) != 0) EndShovel();
        if (_building && (GetAsyncKeyState((int)VK_ESCAPE) & 0x8000) != 0) EndBuild();

        if (_vacuum != null)
        {
            try { _vacuum.Step(dt); } catch (Exception e) { Log.Write("vacuum step: " + e); _vacuumDone = true; }
            if (_vacuumDone) { _vacuumDone = false; StopVacuum(); }
        }
        if (_detector != null)
        {
            try { _detector.Step(dt); } catch (Exception e) { Log.Write("detector step: " + e); _detectorStop = true; }
            if (_detectorStop) StopDetector();
        }
        RefreshIconRects(now);

        // cursor circling a snowman (works even without a held click)
        if (!S.Paused && S.WeatherOn && S.Theme == WeatherTheme.Snow && GetCursorPos(out var cur))
        {
            foreach (var o in _overlays)
            {
                var mb = o.Monitor.Bounds;
                if (cur.X < mb.X || cur.Y < mb.Y || cur.X >= mb.Right || cur.Y >= mb.Bottom) continue;
                float lx = cur.X - mb.X, ly = cur.Y - mb.Y;
                o.Sim.Yard.NoteCursor(lx, ly);
                o.Sim.Yard.StepCrumble(dt, o.Sim.SurfaceY, o.Sim.GroundPack);
            }
        }

        // Santa (primary overlay): let wall-clock time pass while we were idle, then step
        var santa = Primary?.Santa;
        bool santaWas = santa?.Animating ?? false;
        if (santa != null && !S.Paused)
        {
            float real = (float)(now - _santaStepAt);
            santa.Idle(real - dt);
            var po = Primary!;
            santa.Step(dt, po.Sim.SurfaceY);
            if (santa.JingleRequested)
            {
                santa.JingleRequested = false;
                // If the gramophone is playing, leave it alone (no fade, duck, stop, or ho-ho-ho).
                // Santa still flies; his song and jingle wait until the player is free.
                bool playerOn = Music.PlayerOwnsPlayback;
                if (SantaMusicPolicy.PlayJingle(playerOn, S.SantaJingle)) Sound.Play(Sound.Fx.Jingle, force: true);
                Log.Write($"santa: appeared manual={_santaManual} music={S.SantaMusic} song={S.SantaSong} toEnd={S.SantaMusicPlayToEnd} src={Music.Source} playing={Music.IsPlaying} playerOn={playerOn}");
                if (SantaMusicPolicy.PlaySantaSong(playerOn, S.SantaMusic)) { Music.PlaySanta(S.SantaSong, S.SantaMusicPlayToEnd); _musicOn = true; }
                _santaManual = false;
            }
            if (Music.Source == Music.Src.Santa) Music.SantaFrame(santa.PassVolume, santa.Flying, S.SantaMusicPlayToEnd);
        }
        else if (Music.Source == Music.Src.Santa && !S.SantaMusicPlayToEnd) { Music.SantaFrame(0, false, false); _musicOn = false; }
        _santaStepAt = now;
        Music.Pump();
        bool santaNow = santa?.Animating ?? false;

        bool weather = S.WeatherOn, lights = S.LightsOn;
        bool anim = (!S.Paused && (weather || lights)) || _shoveling || _building || (_hook?.Holding ?? false) || _overlayDirty || santaNow || santaWas;
        _overlayDirty = false;
        if (_overlays.Count > 0 && anim)
        {
            if (now - _lastWindows > 0.1 || _lastWindows < 0)
            {
                _lastWindows = now;
                var wins = weather ? Desktop.Windows() : new List<WinRect>();
                foreach (var o in _overlays)
                {
                    bool fs = S.PauseOnFullscreen && Desktop.FullscreenOn(o.Monitor);
                    if (fs != o.SuspendedForFullscreen)
                    {
                        o.SuspendedForFullscreen = fs;
                        if (fs) o.Hide();
                    }
                    if (weather) o.Sim.UpdateLedges(LedgeBuilder.Build(wins, o.Monitor.Bounds, S.OverWindows, groundId: -1));
                }
            }
            foreach (var o in _overlays)
            {
                if (o.SuspendedForFullscreen) continue;
                if (!S.Paused)
                {
                    if (weather) o.Sim.Step(dt);
                    if (lights) o.Lights.Step(dt);
                }
                o.Render(weather, lights);
            }
        }
        _rug?.Step(dt);
    }

    public void Dispose()
    {
        EndShovel();
        EndBuild();
        _hook?.Dispose(); _hook = null;
        try { StopVacuum(); } catch { DesktopIcons.Show(); }
        StopDetector();
        foreach (var o in _overlays) o.Dispose();
        _overlays.Clear();
        _rug?.Dispose(); _rug = null;
        if (Overlay.ShovelCursor != IntPtr.Zero) { DestroyIcon(Overlay.ShovelCursor); Overlay.ShovelCursor = IntPtr.Zero; }
        _hint?.Close();
    }
}
