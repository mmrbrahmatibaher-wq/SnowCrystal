using Barfi.Core.Gfx;

namespace Barfi.Core.Fun;

/// <summary>Santa's sleigh and reindeer flying across the top of the screen now and then, leaving a
/// sparkle trail and dropping the odd present that lands on the snow.</summary>
public sealed class SantaSim
{
    struct Spark { public float X, Y, VX, VY, Life, Max; }
    struct Present { public float X, Y, VY, VX, Life, Angle, Spin; public int Kind; public bool Landed; }

    public bool Enabled = true;
    public float Scale { get; private set; } = 1;
    public int Width { get; private set; } = 1920;
    public int Height { get; private set; } = 1080;
    public bool Flying => !float.IsNaN(_x);
    /// <summary>Set when a flight starts; the app plays the jingle (if enabled) and clears it.</summary>
    public bool JingleRequested;
    float _x = float.NaN, _y, _baseY, _dir = 1, _anim, _timer, _dropTimer;
    readonly List<Spark> _sparks = new();
    readonly List<Present> _presents = new();
    readonly Random _rnd;
    FunArt _art;

    public SantaSim(int w, int h, float scale, int seed = 0)
    {
        _rnd = seed == 0 ? new Random() : new Random(seed);
        Width = w; Height = h; Scale = scale; _art = FunArt.For(scale);
        _timer = 8;   // first visit soon after it is switched on
    }

    public void Resize(int w, int h, float scale)
    {
        Width = w; Height = h;
        if (MathF.Abs(scale - Scale) > 0.01f) { Scale = scale; _art = FunArt.For(scale); }
    }

    float R(float a, float b) => a + (float)_rnd.NextDouble() * (b - a);

    public bool Animating => Flying || _sparks.Count > 0 || _presents.Count > 0;

    /// <summary>Seconds until the next automatic visit (when not flying).</summary>
    public float Countdown => _timer;
    /// <summary>Lets wall-clock time pass while nothing was being rendered.</summary>
    public void Idle(float seconds) { if (!Flying && seconds > 0) _timer = MathF.Max(0.01f, _timer - seconds); }

    public float X => _x;
    public float Y => _y;
    public float Dir => _dir;
    public float Speed => 230 * Scale;
    /// <summary>0 entering .. 1 in the middle of the screen .. 0 leaving. Used to fade Santa's music.</summary>
    public float PassVolume => Flying ? MathF.Pow(MathF.Max(0, MathF.Sin(MathF.PI * Math.Clamp(_x / MathF.Max(1, Width), 0, 1))), 1.3f) : 0;

    /// <summary>Delays the next automatic visit (demo mode calls Santa itself).</summary>
    public void Postpone(float seconds) { if (!Flying) _timer = seconds; }

    public void Launch()
    {
        _dir = _rnd.Next(2) == 0 ? 1 : -1;
        float w = _art.Sleigh[0].W;
        _x = _dir > 0 ? -w * 0.6f : Width + w * 0.6f;
        _baseY = R(0.08f, 0.2f) * Height + 40 * Scale;
        _dropTimer = R(1.2f, 2.5f);
        JingleRequested = true;
    }

    public void Step(float dt, Func<float, float> groundY)
    {
        dt = MathF.Min(dt, 0.05f);
        if (!Flying)
        {
            if (Enabled) { _timer -= dt; if (_timer <= 0) { Launch(); _timer = R(75, 150); } }
        }
        else
        {
            float speed = 230 * Scale;
            _x += _dir * speed * dt;
            _anim += dt;
            _y = _baseY + MathF.Sin(_x * 0.004f / Scale) * 26 * Scale + MathF.Sin(_anim * 6.0f) * 3.5f * Scale;
            var spr = _art.Sleigh[0];
            float tailX = _x - _dir * spr.W * 0.42f, tailY = _y + spr.H * 0.18f;
            for (int k = 0; k < 3; k++)
                _sparks.Add(new Spark { X = tailX + R(-6, 6) * Scale, Y = tailY + R(-8, 8) * Scale, VX = -_dir * R(10, 50) * Scale, VY = R(10, 60) * Scale, Life = 0, Max = R(0.6f, 1.4f) });
            _dropTimer -= dt;
            if (_dropTimer <= 0 && _x > Width * 0.08f && _x < Width * 0.92f)
            {
                _dropTimer = R(1.6f, 3.2f);
                _presents.Add(new Present { X = tailX, Y = tailY, VX = _dir * speed * 0.35f, VY = -40 * Scale, Kind = _rnd.Next(_art.Presents.Length), Life = 0, Angle = R(-0.3f, 0.3f), Spin = R(-3, 3) });
            }
            if ((_dir > 0 && _x > Width + spr.W * 0.6f) || (_dir < 0 && _x < -spr.W * 0.6f)) _x = float.NaN;
        }
        for (int i = _sparks.Count - 1; i >= 0; i--)
        {
            var s = _sparks[i];
            s.Life += dt; s.X += s.VX * dt; s.Y += s.VY * dt; s.VY += 20 * Scale * dt;
            if (s.Life > s.Max) _sparks.RemoveAt(i); else _sparks[i] = s;
        }
        for (int i = _presents.Count - 1; i >= 0; i--)
        {
            var p = _presents[i];
            p.Life += dt;
            if (!p.Landed)
            {
                p.VY += 700 * Scale * dt; p.VX *= 1 - 0.6f * dt;
                p.X += p.VX * dt; p.Y += p.VY * dt; p.Angle += p.Spin * dt;
                float gy = groundY(p.X) - _art.Presents[p.Kind].H * 0.42f;
                if (p.Y >= gy) { p.Y = gy; p.Landed = true; p.Life = 0; p.Angle = 0; }
            }
            if (p.Landed && p.Life > 14) { _presents.RemoveAt(i); continue; }
            if (p.X < -50 || p.X > Width + 50) { _presents.RemoveAt(i); continue; }
            _presents[i] = p;
        }
    }

    public void Render(Surface s)
    {
        foreach (var p in _presents)
        {
            float a = p.Landed ? Math.Clamp((14 - p.Life) / 2, 0, 1) : 1;
            s.DrawTransformed(_art.Presents[p.Kind], p.X, p.Y, p.Angle, 1, a);
        }
        foreach (var sp in _sparks)
        {
            float t = sp.Life / sp.Max;
            s.DrawSprite(_art.Sparkle, sp.X, sp.Y, (1 - t) * (0.6f + 0.4f * MathF.Sin(sp.Life * 25)), additive: true);
        }
        if (Flying)
        {
            int f = (int)(_anim * 14) % _art.Sleigh.Length;
            var spr = _dir > 0 ? _art.Sleigh[f] : _art.SleighL[f];
            // gentle roll that follows the arc of the flight path (nose up when climbing, down when diving) plus a slow sway
            float slope = MathF.Cos(_x * 0.004f / Scale) * 0.004f * 26f;
            float tilt = MathF.Atan(slope) + 0.012f * MathF.Sin(_anim * 3.1f);
            s.DrawTransformed(spr, _x, _y, tilt, 1f);
        }
    }

    public IntRect Bounds()
    {
        if (!Flying) return default;
        var spr = _art.Sleigh[0];
        return new IntRect((int)(_x - spr.W / 2f) - 16, (int)(_y - spr.H / 2f) - 24, spr.W + 32, spr.H + 48);
    }
}
