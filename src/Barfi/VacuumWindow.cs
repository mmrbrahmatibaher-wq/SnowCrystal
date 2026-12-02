using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Barfi.Core.Fun;
using Barfi.Core.Gfx;
using static Barfi.Native;

namespace Barfi;

/// <summary>
/// Robot vacuum: a full-monitor layered window on the desktop. It draws pictures of the icons (the real icon
/// view is merely hidden), sweeps them up, parks, and explodes on double-click; while the smoke covers the screen
/// the real icons are shown again, untouched and exactly where they were.
/// </summary>
internal sealed class VacuumWindow : LayeredWindow
{
    public readonly VacuumSim Sim;
    public MonitorInfo Monitor { get; }
    bool _restored, _iconsHidden, _finished;
    uint _lastClick; int _lastClickX, _lastClickY;
    float _parkedAcc;
    int _sucked;
    public event Action? Finished;
    static readonly IntPtr CurHand = LoadCursor(IntPtr.Zero, (IntPtr)IDC_HAND);

    public VacuumWindow(MonitorInfo m, List<IconInfo> icons) : base(m.Bounds, topmost: false, clickThrough: false)
    {
        Monitor = m;
        Desktop.PinToDesktop(Handle);
        AppIcons.SetWindowIcon(Handle, "vacuum");
        Sim = new VacuumSim(m.Bounds.W, m.Bounds.H, m.Scale);
        var items = new List<DesktopItem>();
        foreach (var i in icons)
        {
            if (i.Image == null) continue;
            float cx = i.CenterX - m.Bounds.X, cy = i.CenterY - m.Bounds.Y;
            if (cx < 0 || cy < 0 || cx >= m.Bounds.W || cy >= m.Bounds.H) continue;   // icons on other monitors simply hide/show
            items.Add(new DesktopItem { Name = i.Name, Image = i.Image, X = cx, Y = cy });
        }
        Sim.Start(items);
        // draw the icon pictures first, then hide the real ones underneath, so nothing visibly jumps
        Render();
        if (icons.Count > 0) _iconsHidden = DesktopIcons.Hide();
        Log.Write($"vacuum: start, {items.Count} icons");
    }

    public bool Animating => !_finished;

    public void Step(float dt)
    {
        if (_finished) return;
        Sim.Step(dt);
        int sucked = Sim.Items.Count(i => i.Gone);
        if (sucked > _sucked && Sim.State == VacuumState.Sweeping) Sound.Play(Sound.Fx.Suck);
        _sucked = sucked;
        if (Sim.State == VacuumState.Exploding && Sim.ExplodeTime >= VacuumSim.RestoreAt && !_restored) RestoreIcons();
        if (Sim.State == VacuumState.Done)
        {
            RestoreIcons();
            _finished = true;
            Surface.Clear(); Present(); Hide();
            Log.Write("vacuum: done");
            Finished?.Invoke();
            return;
        }
        if (Sim.State == VacuumState.Parked)
        {
            // parked: just the blinking LED, 10 fps is plenty
            _parkedAcc += dt;
            if (_parkedAcc < 0.1f) return;
            _parkedAcc = 0;
        }
        Render();
    }

    void Render()
    {
        Surface.Clear();
        Sim.Render(Surface);
        Present();
    }

    public void RestoreIcons()
    {
        if (_restored) return;
        _restored = true;
        if (_iconsHidden || DesktopIcons.HiddenByUs) DesktopIcons.Show();
    }

    public void Explode()
    {
        if (Sim.State is not (VacuumState.Sweeping or VacuumState.Parked)) return;
        Log.Write("vacuum: boom");
        // float above everything so the smoke really fills the screen
        SetWindowLongPtr(Handle, GWLP_HWNDPARENT, IntPtr.Zero);
        SetTopmost(true);
        Sim.Explode();
        Sound.Play(Sound.Fx.Boom);
        Engine.WakeLoop?.Invoke();
    }

    protected override bool OnMessage(ref Message m)
    {
        switch (m.Msg)
        {
            case WM_SETCURSOR:
            {
                GetCursorPos(out var p);
                if (Sim.HitTest(p.X - Bounds.X, p.Y - Bounds.Y)) { SetCursor(CurHand); m.Result = (IntPtr)1; return true; }
                return false;
            }
            case WM_LBUTTONDOWN:
            case WM_LBUTTONDBLCLK:
            {
                int x = LoWord(m.LParam), y = HiWord(m.LParam);
                uint now = (uint)Environment.TickCount;
                bool dbl = m.Msg == WM_LBUTTONDBLCLK
                    || (now - _lastClick <= GetDoubleClickTime() && Math.Abs(x - _lastClickX) < 8 && Math.Abs(y - _lastClickY) < 8);
                _lastClick = now; _lastClickX = x; _lastClickY = y;
                if (dbl && Sim.HitTest(x, y)) { _lastClick = 0; Explode(); }
                return true;
            }
        }
        return false;
    }

    public new void Dispose()
    {
        RestoreIcons();
        base.Dispose();
    }
}
