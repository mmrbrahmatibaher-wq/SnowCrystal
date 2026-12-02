using Barfi.Core.Gfx;

namespace Barfi.Core.Fun;

/// <summary>An image of one desktop icon (icon + label) at its on-screen position (centre, monitor-local px).</summary>
public sealed class DesktopItem
{
    public string Name = "";
    public Sprite Image = new(1, 1);
    public float X, Y;
    internal int State;          // 0 on the desk, 1 being sucked in, 2 inside the vacuum
    internal float T, Spin, StartX, StartY;
    public bool Gone => State == 2;
}

public enum VacuumState { Off, Sweeping, Parked, Exploding, Done }

/// <summary>
/// The robot vacuum: drives around sucking up images of the desktop icons, then parks. Explode() blows it up
/// with a flash, flying parts and thick smoke; <see cref="RestoreRequested"/> fires while the smoke hides the
/// screen so the real icons can be shown again before it clears. Purely visual.
/// </summary>
public sealed class VacuumSim
{
    struct Bit { public float X, Y, VX, VY, A, VA, Life, Scale; public int Kind; public bool Rest; }
    struct Puff { public float X, Y, VX, VY, Size, Grow, Life, Delay; public int Kind; }
    struct Dust { public float X, Y, VX, VY, Life; }

    public int Width { get; private set; }
    public int Height { get; private set; }
    public float Scale { get; }
    public VacuumState State { get; private set; } = VacuumState.Off;
    public readonly List<DesktopItem> Items = new();
    public float X, Y, Heading;
    public float Radius => _art.VacuumRadius;
    /// <summary>True once (during the explosion) when the real icons should be made visible again.</summary>
    public bool RestoreRequested { get; private set; }
    public float ExplodeTime => _t;
    float _speed, _t, _led, _bump, _haze;
    DesktopItem? _target;
    (float x, float y) _park;
    readonly List<Bit> _bits = new();
    readonly List<Puff> _puffs = new();
    readonly List<Dust> _dust = new();
    readonly Random _rnd;
    readonly FunArt _art;
    readonly Sprite _dustSpr;
    Surface? _smoke;             // quarter-resolution smoke layer
    const int SmokeDiv = 4;
    public const float ExplosionLength = 7.5f;
    public const float RestoreAt = 1.3f;

    public VacuumSim(int w, int h, float scale, int seed = 0)
    {
        Width = w; Height = h; Scale = scale; _art = FunArt.For(scale);
        _rnd = seed == 0 ? new Random() : new Random(seed);
        _dustSpr = _art.Smoke[0].Scaled(MathF.Max(0.05f, 0.09f * scale));
    }

    float R(float a, float b) => a + (float)_rnd.NextDouble() * (b - a);

    public void Start(IEnumerable<DesktopItem> items)
    {
        Items.Clear(); Items.AddRange(items);
        // drive in from the bottom-left corner
        X = -Radius; Y = Height * 0.82f; Heading = -0.3f; _speed = 0;
        _park = (Width * 0.5f, Height * 0.55f);
        State = VacuumState.Sweeping; RestoreRequested = false; _t = 0; _haze = 0;
        _bits.Clear(); _puffs.Clear(); _dust.Clear();
    }

    public bool HitTest(float x, float y) =>
        State is VacuumState.Sweeping or VacuumState.Parked && (x - X) * (x - X) + (y - Y) * (y - Y) <= Radius * Radius * 1.1f;

    public bool Animating => State is VacuumState.Sweeping or VacuumState.Exploding || _dust.Count > 0 || State == VacuumState.Parked;

    public void Step(float dt)
    {
        dt = MathF.Min(dt, 0.05f);
        _led += dt;
        switch (State)
        {
            case VacuumState.Sweeping: Sweep(dt); break;
            case VacuumState.Parked: _bump = MathF.Max(0, _bump - dt); break;
            case VacuumState.Exploding: Boom(dt); break;
        }
        for (int i = _dust.Count - 1; i >= 0; i--)
        {
            var d = _dust[i]; d.Life -= dt; d.X += d.VX * dt; d.Y += d.VY * dt; d.VX *= 1 - 3 * dt; d.VY *= 1 - 3 * dt;
            if (d.Life <= 0) _dust.RemoveAt(i); else _dust[i] = d;
        }
    }

    void Sweep(float dt)
    {
        // items being sucked in spiral into the vacuum
        foreach (var it in Items)
        {
            if (it.State != 1) continue;
            it.T += dt / 0.65f;
            if (it.T >= 1) { it.State = 2; _bump = 0.25f; }
        }
        if (_target == null || _target.State != 0)
            _target = Items.Where(i => i.State == 0).OrderBy(i => (i.X - X) * (i.X - X) + (i.Y - Y) * (i.Y - Y)).FirstOrDefault();
        float tx, ty;
        if (_target != null) { tx = _target.X; ty = _target.Y; }
        else
        {
            (tx, ty) = _park;
            if (Items.All(i => i.State == 2) && (tx - X) * (tx - X) + (ty - Y) * (ty - Y) < 16 * Scale * Scale) { State = VacuumState.Parked; _speed = 0; return; }
        }
        float want = MathF.Atan2(ty - Y, tx - X);
        float diff = MathF.IEEERemainder(want - Heading, MathF.Tau);
        float turn = 4.2f * dt;
        Heading += Math.Clamp(diff, -turn, turn);
        float dist = MathF.Sqrt((tx - X) * (tx - X) + (ty - Y) * (ty - Y));
        float top = 210 * Scale * (1 - MathF.Min(0.75f, MathF.Abs(diff) / 2f));
        if (_target == null) top = MathF.Min(top, dist * 2.5f + 20 * Scale);
        _speed += Math.Clamp(top - _speed, -500 * Scale * dt, 300 * Scale * dt);
        X += MathF.Cos(Heading) * _speed * dt; Y += MathF.Sin(Heading) * _speed * dt;
        X = Math.Clamp(X, -Radius * 2, Width + Radius); Y = Math.Clamp(Y, Radius, Height - Radius);
        // suck in anything under or just in front of the nozzle
        foreach (var it in Items)
        {
            if (it.State != 0) continue;
            float d2 = (it.X - X) * (it.X - X) + (it.Y - Y) * (it.Y - Y);
            if (d2 < Radius * Radius * 1.6f)
            {
                it.State = 1; it.T = 0; it.StartX = it.X; it.StartY = it.Y; it.Spin = R(-1, 1) > 0 ? 1 : -1;
                for (int k = 0; k < 6; k++)
                    _dust.Add(new Dust { X = it.X + R(-20, 20) * Scale, Y = it.Y + R(-20, 20) * Scale, VX = R(-40, 40) * Scale, VY = R(-40, 40) * Scale, Life = R(0.3f, 0.7f) });
            }
        }
        if (_rnd.NextDouble() < 0.3)
            _dust.Add(new Dust { X = X - MathF.Cos(Heading) * Radius, Y = Y - MathF.Sin(Heading) * Radius, VX = R(-15, 15) * Scale, VY = R(-15, 15) * Scale, Life = R(0.3f, 0.6f) });
    }

    public void Explode()
    {
        if (State is not (VacuumState.Sweeping or VacuumState.Parked)) return;
        State = VacuumState.Exploding; _t = 0; RestoreRequested = false;
        // anything still on the desk (or mid-suck) is part of the restore too
        foreach (var it in Items) it.State = 2;
        int nk = _art.Debris.Length;
        for (int i = 0; i < 34; i++)
        {
            float a = R(0, MathF.Tau), v = R(350, 1100) * Scale;
            _bits.Add(new Bit { X = X, Y = Y, VX = MathF.Cos(a) * v, VY = MathF.Sin(a) * v - 350 * Scale, A = R(0, 6), VA = R(-14, 14), Kind = i % nk, Scale = R(0.8f, 1.5f), Life = 0 });
        }
        // smoke: a burst that billows out to cover the whole screen
        float diag = MathF.Sqrt(Width * Width + Height * Height);
        for (int i = 0; i < 46; i++)
        {
            float a = R(0, MathF.Tau), v = R(0.15f, 1.1f) * diag;
            _puffs.Add(new Puff { X = X, Y = Y, VX = MathF.Cos(a) * v, VY = MathF.Sin(a) * v * 0.8f, Size = R(0.6f, 1.2f), Grow = R(1.2f, 2.4f), Kind = i % 3, Delay = R(0, 0.45f), Life = 0 });
        }
    }

    void Boom(float dt)
    {
        _t += dt;
        if (!RestoreRequested && _t >= RestoreAt) RestoreRequested = true;
        float floor = Height - 6 * Scale;
        for (int i = 0; i < _bits.Count; i++)
        {
            var b = _bits[i];
            b.Life += dt;
            if (!b.Rest)
            {
                b.VY += 1500 * Scale * dt;
                b.X += b.VX * dt; b.Y += b.VY * dt; b.A += b.VA * dt;
                if (b.X < 0 || b.X > Width) { b.VX = -b.VX * 0.5f; b.X = Math.Clamp(b.X, 0, Width); }
                if (b.Y > floor)
                {
                    b.Y = floor; b.VY = -b.VY * 0.38f; b.VX *= 0.6f; b.VA *= 0.5f;
                    if (MathF.Abs(b.VY) < 60 * Scale) { b.Rest = true; b.VY = 0; }
                }
            }
            _bits[i] = b;
        }
        for (int i = 0; i < _puffs.Count; i++)
        {
            var p = _puffs[i];
            if (_t < p.Delay) continue;
            p.Life += dt;
            float drag = MathF.Exp(-2.6f * dt);
            p.VX *= drag; p.VY *= drag; p.VY -= 18 * Scale * dt;
            p.X += p.VX * dt; p.Y += p.VY * dt;
            p.Size = MathF.Min(4.2f, p.Size + p.Grow * dt * MathF.Max(0.15f, 1 - p.Life / 4));
            _puffs[i] = p;
        }
        // overall haze: thick at the peak so the screen is hidden while the icons come back
        _haze = _t < 0.5f ? _t / 0.5f * 0.85f : _t < 2.6f ? 0.85f : MathF.Max(0, 0.85f * (1 - (_t - 2.6f) / 3.2f));
        if (_t >= ExplosionLength) { State = VacuumState.Done; _bits.Clear(); _puffs.Clear(); }
    }

    /// <summary>Smoke opacity (0..1) the explosion is currently showing; used by tests and the restore timing.</summary>
    public float Haze => _haze;

    public void Render(Surface s)
    {
        if (State == VacuumState.Off || State == VacuumState.Done) return;
        if (State != VacuumState.Exploding)
        {
            foreach (var it in Items)
            {
                if (it.State == 0) s.DrawSprite(it.Image, it.X, it.Y);
                else if (it.State == 1)
                {
                    float t = it.T, e = t * t;
                    float sx = it.StartX + (X - it.StartX) * e, sy = it.StartY + (Y - it.StartY) * e;
                    // spiral path
                    float r = (1 - t) * 18 * Scale;
                    sx += MathF.Cos(t * 9 * it.Spin) * r; sy += MathF.Sin(t * 9 * it.Spin) * r;
                    s.DrawTransformed(it.Image, sx, sy, t * 5 * it.Spin, MathF.Max(0.05f, 1 - t * 0.95f), 1 - t * 0.6f);
                }
            }
            foreach (var d in _dust) s.DrawSprite(_dustSpr, d.X, d.Y, Math.Clamp(d.Life * 1.5f, 0, 0.5f));
            float bump = MathF.Sin(_bump * 40) * _bump * 4 * Scale;
            s.DrawSprite(_art.VacuumShadow, X + 4 * Scale, Y + 7 * Scale);
            s.DrawSprite(_art.Vacuum(Heading), X + bump, Y);
            // status LED: blinking green while sweeping, slow breathing when parked
            float led = State == VacuumState.Parked ? 0.4f + 0.6f * (0.5f + 0.5f * MathF.Sin(_led * 2)) : ((int)(_led * 4) % 2 == 0 ? 1f : 0.3f);
            float lx = X + MathF.Cos(Heading) * Radius * 0.42f, ly = Y + MathF.Sin(Heading) * Radius * 0.42f;
            s.DrawSprite(_art.Sparkle, lx, ly, led * 0.7f, additive: true);
            return;
        }
        // explosion
        foreach (var b in _bits)
        {
            float a = Math.Clamp((ExplosionLength - 0.5f - _t) / 1.5f, 0, 1);
            s.DrawTransformed(_art.Debris[b.Kind], b.X, b.Y, b.A, b.Scale, a);
        }
        if (_haze > 0.01f) s.Tint(new IntRect(0, 0, s.Width, s.Height), Px.Premul(150, 150, 155, (int)(_haze * 255 * 0.9f)));
        _smoke ??= new Surface(Math.Max(1, s.Width / SmokeDiv + 1), Math.Max(1, s.Height / SmokeDiv + 1));
        _smoke.Clear();
        bool any = false;
        foreach (var p in _puffs)
        {
            if (_t < p.Delay) continue;
            float fade = _t < 3 ? Math.Clamp(p.Life * 4, 0, 1) : Math.Clamp(1 - (_t - 3) / 3.5f, 0, 1);
            if (fade <= 0.01f) continue;
            float sz = p.Size * 1.4f * Scale / SmokeDiv;
            _smoke.DrawTransformed(_art.Smoke[p.Kind], p.X / SmokeDiv, p.Y / SmokeDiv, p.Life * 0.3f + 0.01f, sz, fade * 0.9f);
            any = true;
        }
        if (any) CompositeUpscaled(s, _smoke, SmokeDiv);
        if (_t < 0.45f)
        {
            float f = 1 - _t / 0.45f;
            s.DrawTransformed(_art.Flash, X, Y, 0, (1.5f + _t * 10) * Scale, f, additive: true);
            if (_t < 0.12f) s.Tint(new IntRect(0, 0, s.Width, s.Height), Px.Premul(255, 250, 230, (int)(f * 120)));
        }
    }

    static unsafe void CompositeUpscaled(Surface dst, Surface src, int div)
    {
        float inv = 1f / div;
        for (int y = 0; y < dst.Height; y++)
        {
            float fy = (y + 0.5f) * inv - 0.5f; int y0 = Math.Clamp((int)MathF.Floor(fy), 0, src.Height - 1), y1 = Math.Min(src.Height - 1, y0 + 1);
            float ty = Math.Clamp(fy - y0, 0, 1);
            uint* r0 = src.Ptr + y0 * src.Width, r1 = src.Ptr + y1 * src.Width;
            uint* d = dst.Ptr + y * dst.Width;
            for (int x = 0; x < dst.Width; x++, d++)
            {
                float fx = (x + 0.5f) * inv - 0.5f; int x0 = Math.Clamp((int)MathF.Floor(fx), 0, src.Width - 1), x1 = Math.Min(src.Width - 1, x0 + 1);
                uint a = r0[x0], b = r0[x1], c = r1[x0], e = r1[x1];
                if ((a | b | c | e) == 0) continue;
                float tx = Math.Clamp(fx - x0, 0, 1);
                float w00 = (1 - tx) * (1 - ty), w10 = tx * (1 - ty), w01 = (1 - tx) * ty, w11 = tx * ty;
                int Ch(int sh) => (int)(((a >> sh) & 255) * w00 + ((b >> sh) & 255) * w10 + ((c >> sh) & 255) * w01 + ((e >> sh) & 255) * w11 + 0.5f);
                uint p = (uint)(Ch(24) << 24 | Ch(16) << 16 | Ch(8) << 8 | Ch(0));
                *d = Px.Over(*d, p);
            }
        }
    }
}
