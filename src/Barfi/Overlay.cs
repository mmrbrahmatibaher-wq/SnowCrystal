using System;
using System.Windows.Forms;
using Barfi.Core.Gfx;
using Barfi.Core.Weather;
using static Barfi.Native;

namespace Barfi;

/// <summary>One full-monitor transparent window that draws weather + festive lights for that monitor.</summary>
internal sealed class Overlay : LayeredWindow
{
    public MonitorInfo Monitor { get; private set; }
    public readonly WeatherSim Sim;
    public readonly Lights Lights = new();
    public bool Shoveling { get; private set; }
    public bool SuspendedForFullscreen;
    bool _mouseDown;
    float _lastX = float.NaN, _lastY;
    public event Action? EscapePressed;
    public event Action? DisplayChanged;
    public static IntPtr ShovelCursor, MittenCursor;
    public bool Building { get; private set; }
    public Barfi.Core.Fun.SantaSim? Santa;
    bool _buildDown;

    public Overlay(MonitorInfo m, bool topmost) : base(m.Bounds, topmost, clickThrough: true)
    {
        Monitor = m;
        Sim = new WeatherSim(m.Bounds.W, m.Bounds.H, m.Scale);
        Lights.Layout(m.Bounds.W, m.Scale);
    }

    public void UpdateMonitor(MonitorInfo m)
    {
        Monitor = m;
        SetBounds(m.Bounds);
        Sim.Resize(m.Bounds.W, m.Bounds.H, m.Scale);
        Lights.Layout(m.Bounds.W, m.Scale);
    }

    public void Render(bool weather, bool lights)
    {
        var s = Surface;
        // during shovel/build mode every pixel gets alpha 1 so the whole monitor receives the mouse
        s.Clear(Shoveling || Building ? 0x01000000u : 0u);
        if (weather) Sim.Render(s);
        else if (Sim.Yard.Count > 0 || Sim.Yard.Rolling) Sim.Yard.Render(s, Sim.SurfaceY, Barfi.Core.Gfx.FunArt.For(Monitor.Scale));
        if (lights) Lights.Render(s);
        if (Santa != null && Santa.Animating) Santa.Render(s);
        Present();
    }

    public void BeginShovel()
    {
        Shoveling = true;
        SetClickThrough(false);
        SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }

    public void EndShovel(bool restoreTopmost)
    {
        Shoveling = false; _mouseDown = false;
        SetClickThrough(true);
        if (!restoreTopmost)
        {
            SetWindowPos(Handle, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            Desktop.PinToDesktop(Handle);
        }
    }

    public void BeginBuild()
    {
        Building = true;
        SetClickThrough(false);
        SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }

    public void EndBuild(bool restoreTopmost)
    {
        Building = false;
        if (_buildDown) { _buildDown = false; Sim.Yard.EndRoll(); ReleaseCapture(); }
        EndShovel(restoreTopmost);
    }

    // ---- snowball rolling with the desktop mouse hook (overlay-local physical pixels)
    public bool SnowAvailable => Sim.GroundPack != null || Sim.Yard.Count > 0;

    float _downX, _downY;
    Barfi.Core.Fun.SnowmanYard.GrabKind _downKind;
    public bool AllowNewBall = true;

    public bool HookDown(float x, float y)
    {
        if (Shoveling || Building) return false;
        if (Sim.TryGrabOrnament(x, y)) { _downKind = Barfi.Core.Fun.SnowmanYard.GrabKind.None; return true; }
        var pack = Sim.GroundPack;
        var kind = Sim.Yard.HitTest(x, y, Sim.SurfaceY, pack);
        if (kind == Barfi.Core.Fun.SnowmanYard.GrabKind.None) return false;
        if (kind == Barfi.Core.Fun.SnowmanYard.GrabKind.NewBall && !AllowNewBall) return false;
        _downX = x; _downY = y; _downKind = kind;
        return Sim.Yard.Grab(x, y, Sim.SurfaceY, pack) != Barfi.Core.Fun.SnowmanYard.GrabKind.None;
    }

    public void HookMove(float x, float y)
    {
        if (Sim.OrnamentBusy) { Sim.DragOrnament(x, y); return; }
        Sim.Yard.MoveHeld(x, y, Sim.SurfaceY, Sim.GroundPack);
    }

    public void HookUp(float x, float y)
    {
        if (Sim.OrnamentBusy) { Sim.EndOrnamentDrag(); return; }
        Sim.Yard.MoveHeld(x, y, Sim.SurfaceY, Sim.GroundPack);
        float dx = x - _downX, dy = y - _downY;
        if (_downKind == Barfi.Core.Fun.SnowmanYard.GrabKind.Snowman && dx * dx + dy * dy < 12 * 12 * Monitor.Scale)
        {
            Sim.Yard.CancelRoll();
            Sim.Yard.SquashAt(_downX, _downY, Sim.SurfaceY, Sim.GroundPack);
            _downKind = Barfi.Core.Fun.SnowmanYard.GrabKind.None;
            return;
        }
        Sim.Yard.EndRoll(Sim.SurfaceY, Sim.GroundPack);
        _downKind = Barfi.Core.Fun.SnowmanYard.GrabKind.None;
    }

    void ShovelAt(float x, float y)
    {
        float r = 26 * Monitor.Scale;
        if (!float.IsNaN(_lastX))
        {
            // interpolate so fast drags leave a continuous trench
            float dx = x - _lastX, dy = y - _lastY;
            int n = (int)MathF.Min(40, MathF.Sqrt(dx * dx + dy * dy) / (r * 0.5f));
            for (int i = 1; i <= n; i++) Sim.Shovel(_lastX + dx * i / (n + 1), _lastY + dy * i / (n + 1), r);
        }
        Sim.Shovel(x, y, r);
        _lastX = x; _lastY = y;
    }

    protected override bool OnMessage(ref Message m)
    {
        switch (m.Msg)
        {
            case WM_SETCURSOR when Shoveling && ShovelCursor != IntPtr.Zero:
                SetCursor(ShovelCursor); m.Result = (IntPtr)1; return true;
            case WM_LBUTTONDOWN when Shoveling:
                _mouseDown = true; _lastX = float.NaN; SetCapture(Handle);
                ShovelAt(LoWord(m.LParam), HiWord(m.LParam)); return true;
            case WM_MOUSEMOVE when Shoveling && _mouseDown:
                ShovelAt(LoWord(m.LParam), HiWord(m.LParam)); return true;
            case WM_LBUTTONUP when Shoveling:
                _mouseDown = false; ReleaseCapture(); return true;
            case WM_RBUTTONUP when Shoveling:
                EscapePressed?.Invoke(); return true;
            case WM_SETCURSOR when Building && MittenCursor != IntPtr.Zero:
                SetCursor(MittenCursor); m.Result = (IntPtr)1; return true;
            case WM_LBUTTONDOWN when Building:
                Sim.EnsureGroundPack(); _buildDown = true; SetCapture(Handle);
                Sim.Yard.BeginRoll(LoWord(m.LParam)); Sim.Yard.RollTo(LoWord(m.LParam), Sim.GroundPack); Engine.WakeLoop?.Invoke(); return true;
            case WM_MOUSEMOVE when Building && _buildDown:
                Sim.Yard.RollTo(LoWord(m.LParam), Sim.GroundPack); return true;
            case WM_LBUTTONUP when Building:
                if (_buildDown) { _buildDown = false; ReleaseCapture(); Sim.Yard.EndRoll(); }
                return true;
            case WM_RBUTTONUP when Building:
                if (!Sim.Yard.RemoveAt(LoWord(m.LParam), HiWord(m.LParam), Sim.SurfaceY)) EscapePressed?.Invoke();
                return true;
            case WM_HOTKEY:
                EscapePressed?.Invoke(); return true;
            case WM_DISPLAYCHANGE:
            case WM_SETTINGCHANGE:
                DisplayChanged?.Invoke(); return false;
        }
        return false;
    }
}
