using System;
using System.Numerics;
using System.Windows.Forms;
using Barfi.Core.Gfx;
using Barfi.Core.Rug;
using static Barfi.Native;

namespace Barfi;

/// <summary>
/// The Persian rug. A full-monitor layered window pinned just above the desktop icons and below all app windows.
/// Only rug pixels are opaque, so everywhere else clicks fall through to the desktop.
/// </summary>
internal sealed class RugWindow : LayeredWindow
{
    public MonitorInfo Monitor { get; private set; }
    readonly RugTexture _tex;
    Cloth _cloth = null!;
    RugRenderer _renderer = null!;
    IntRect _lastDirty;
    bool _needsRender = true;
    enum Mode { None, Move, Fold }
    Mode _mode;
    Vector2 _lastMouse, _grabOffset;
    float _dragDist;
    float _size;
    public event Action<float, float>? Moved;   // fractions of the monitor
    static readonly IntPtr CurHand = LoadCursor(IntPtr.Zero, (IntPtr)IDC_HAND);
    static readonly IntPtr CurMove = LoadCursor(IntPtr.Zero, (IntPtr)IDC_SIZEALL);

    public RugWindow(MonitorInfo m, RugTexture tex, float size, float fx, float fy, float[]? shape = null) : base(m.Bounds, topmost: false, clickThrough: false)
    {
        Monitor = m; _tex = tex;
        Build(size, fx, fy);
        _cloth.ImportShape(shape);
        Desktop.PinToDesktop(Handle);
    }

    public bool Animating => _mode != Mode.None || !_cloth.Settled || _needsRender;

    void Build(float size, float fx, float fy)
    {
        _size = size;
        float w = Monitor.Bounds.W * size, h = w * _tex.Height / _tex.Width;
        var origin = fx < 0 || fy < 0
            ? new Vector2((Monitor.Bounds.W - w) / 2, (Monitor.Bounds.H - h) / 2)
            : new Vector2(fx * Monitor.Bounds.W, fy * Monitor.Bounds.H);
        _cloth = new Cloth(w, h, origin);
        _renderer = new RugRenderer(_tex) { Center = new Vector2(Monitor.Bounds.W / 2f, Monitor.Bounds.H / 2f), CameraDistance = 2200 * Monitor.Scale };
        Clamp();
        _needsRender = true;
    }

    public void Reconfigure(MonitorInfo m, float size, float fx, float fy)
    {
        bool changed = m.Bounds != Monitor.Bounds || MathF.Abs(size - _size) > 0.001f;
        Monitor = m;
        if (m.Bounds != Bounds) SetBounds(m.Bounds);
        if (changed) { var shape = _cloth.IsFlat ? null : _cloth.ExportShape(); Surface.Clear(); _lastDirty = new IntRect(0, 0, m.Bounds.W, m.Bounds.H); Build(size, fx, fy); _cloth.ImportShape(shape); }
    }

    public float[]? Shape => _cloth.IsFlat ? null : _cloth.ExportShape();

    public void ResetPosition()
    {
        _cloth.SnapFlat();
        _cloth.SetOrigin(new Vector2((Monitor.Bounds.W - _cloth.Width) / 2, (Monitor.Bounds.H - _cloth.Height) / 2));
        _needsRender = true;
        Moved?.Invoke(-1, -1);
    }

    void Clamp()
    {
        // keep at least 35% of the rug on screen
        var o = _cloth.Origin;
        float minX = -_cloth.Width * 0.65f, maxX = Monitor.Bounds.W - _cloth.Width * 0.35f;
        float minY = -_cloth.Height * 0.65f, maxY = Monitor.Bounds.H - _cloth.Height * 0.35f;
        var c = new Vector2(Math.Clamp(o.X, minX, maxX), Math.Clamp(o.Y, minY, maxY));
        if (c != o) _cloth.Translate(c - o);
    }

    public void Step(float dt)
    {
        if (_mode == Mode.None && _cloth.Settled && !_needsRender) return;
        bool wasSettled = _cloth.Settled;
        _cloth.Step(dt);
        var s = Surface;
        s.ClearRect(_lastDirty);
        var r = _renderer.Render(s, _cloth);
        var dirty = r.Union(_lastDirty);
        _lastDirty = r;
        Present(dirty.Inflate(2));
        _needsRender = false;
        if (!wasSettled && _cloth.Settled && _mode == Mode.None) SavePosition();
    }

    void SavePosition()
    {
        Clamp();
        _needsRender = true;
        Moved?.Invoke(_cloth.Origin.X / Monitor.Bounds.W, _cloth.Origin.Y / Monitor.Bounds.H);
    }

    bool IsEdge(int node)
    {
        int i = node % _cloth.NX, j = node / _cloth.NX;
        float sp = _cloth.Spacing;
        float d = MathF.Min(MathF.Min(i, _cloth.NX - 1 - i) * sp, MathF.Min(j, _cloth.NY - 1 - j) * _cloth.Height / (_cloth.NY - 1));
        float zone = Math.Clamp(MathF.Min(_cloth.Width, _cloth.Height) * 0.22f, 28 * Monitor.Scale, 140 * Monitor.Scale);
        return d < zone;
    }

    protected override bool OnMessage(ref Message m)
    {
        switch (m.Msg)
        {
            case WM_SETCURSOR:
            {
                if (_mode == Mode.Move) { SetCursor(CurMove); m.Result = (IntPtr)1; return true; }
                if (_mode == Mode.Fold) { SetCursor(CurHand); m.Result = (IntPtr)1; return true; }
                GetCursorPos(out var p);
                var local = new Vector2(p.X - Bounds.X, p.Y - Bounds.Y);
                int n = _renderer.NearestScreen(_cloth, local);
                SetCursor(IsEdge(n) || !_cloth.Settled ? CurHand : CurMove);
                m.Result = (IntPtr)1; return true;
            }
            case WM_LBUTTONDOWN:
            {
                var p = new Vector2(LoWord(m.LParam), HiWord(m.LParam));
                SetCapture(Handle);
                Engine.WakeLoop?.Invoke();
                _lastMouse = p; _dragDist = 0;
                int n = _renderer.NearestScreen(_cloth, p);
                if (IsEdge(n) || !_cloth.Settled)
                {
                    _mode = Mode.Fold;
                    var np = _cloth.P[n];
                    _grabOffset = _renderer.ScreenOf(n) - p;
                    _cloth.Grab(n, np with { Z = MathF.Max(np.Z, 4) });
                }
                else _mode = Mode.Move;
                return true;
            }
            case WM_MOUSEMOVE when _mode != Mode.None:
            {
                var p = new Vector2(LoWord(m.LParam), HiWord(m.LParam));
                if (_mode == Mode.Move)
                {
                    _cloth.Translate(p - _lastMouse);
                    _needsRender = true;
                }
                else
                {
                    _dragDist += Vector2.Distance(p, _lastMouse);
                    // the further you pull, the higher the corner is lifted (like a hand picking up the rug)
                    float lift = MathF.Min(_cloth.Height * 0.35f, 6 + _dragDist * 0.4f);
                    _cloth.MoveGrab(_renderer.Unproject(p + _grabOffset * 0.5f, lift));
                }
                _lastMouse = p;
                return true;
            }
            case WM_LBUTTONUP:
            case WM_CAPTURECHANGED when _mode != Mode.None:
            {
                var mode = _mode;
                _mode = Mode.None;
                if (m.Msg == WM_LBUTTONUP) ReleaseCapture();
                if (mode == Mode.Fold) _cloth.Release();
                else if (mode == Mode.Move) SavePosition();
                _needsRender = true;
                return true;
            }
        }
        return false;
    }
}
