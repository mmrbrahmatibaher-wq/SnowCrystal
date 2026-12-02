using Barfi.Core.Gfx;
using Barfi.Core.Weather;

namespace Barfi.Core.Fun;

/// <summary>Saved snowman: x as a fraction of the monitor width, ball radii in DIPs (bottom first).</summary>
public sealed class SnowmanData
{
    public float X { get; set; }
    public float[] Radii { get; set; } = Array.Empty<float>();
    public int Seed { get; set; }
}

/// <summary>User-built snowmen on the ground snow: roll a ball by dragging through the snow (it grows as it
/// picks snow up), drop it on another ball to stack (3 balls = a finished, decorated snowman).</summary>
public sealed class SnowmanYard
{
    sealed class Stack
    {
        public float X; public List<float> Radii = new(); public int Seed; public Sprite? Sprite;
        public float BottomR => Radii.Count > 0 ? Radii[0] : 0;
    }

    readonly List<Stack> _stacks = new();
    readonly Random _rnd = new();
    public float Scale { get; private set; } = 1;
    public int Width { get; private set; } = 1920;
    public bool Rolling { get; private set; }
    public float RollX { get; private set; }
    public float RollR { get; private set; }
    float _area, _spin;
    public const int MaxStacks = 12;
    /// <summary>Centre height of the held ball while it is lifted off the snow; NaN = rolling on the snow.</summary>
    public float HeldY { get; private set; } = float.NaN;
    float _offX, _offY;
    Stack? _drag; float _dragDX;
    public bool Dragging => _drag != null;
    public bool Busy => Rolling || _drag != null;
    public bool Crumbling => _crumbs.Count > 0;

    struct Crumb { public float X, Y, VX, VY, R, Spin, Life, Max; }
    readonly List<Crumb> _crumbs = new();
    float _curX = float.NaN, _curY = float.NaN, _orbAng, _orbAccum, _orbTime;
    int _orbIdx = -1;
    public enum GrabKind { None, NewBall, Ball, Snowman }

    public int Count => _stacks.Count;
    public int FinishedCount => _stacks.Count(s => s.Radii.Count >= 3);
    public event Action? Changed;

    public void Resize(int width, float scale)
    {
        if (Width == width && MathF.Abs(Scale - scale) < 0.01f) return;
        foreach (var st in _stacks) { st.X = st.X / Width * width; st.Radii = st.Radii.Select(r => r / Scale * scale).ToList(); st.Sprite = null; }
        Width = width; Scale = scale;
    }

    public float MinR => 7 * Scale;
    public float MaxR => 46 * Scale;

    public void BeginRoll(float x)
    {
        Rolling = true; RollX = x; RollR = MinR; _area = MathF.PI * RollR * RollR;
        HeldY = float.NaN; _offX = _offY = 0;
    }

    /// <summary>Bottom of the stack's sprite (where it touches the snow) and its ball centres, bottom first.</summary>
    float[] Centers(Stack st, Func<float, float> surfaceY, out float baseY)
    {
        baseY = surfaceY(st.X) + st.BottomR * 0.12f + 2;
        var c = new float[st.Radii.Count]; float y = baseY - 2;
        for (int i = 0; i < c.Length; i++) { c[i] = y - st.Radii[i]; y -= st.Radii[i] * 2 * 0.86f; }
        return c;
    }

    /// <summary>What a press at (x, y) would pick up, without changing anything.</summary>
    public GrabKind HitTest(float x, float y, Func<float, float> surfaceY, SnowPack? ground)
    {
        if (Busy) return GrabKind.None;
        for (int i = _stacks.Count - 1; i >= 0; i--)
        {
            var st = _stacks[i];
            var c = Centers(st, surfaceY, out float baseY);
            if (st.Radii.Count >= 3)
            {
                float top = c[^1] - st.Radii[^1] * 2.2f, maxR = st.Radii.Max();
                if (MathF.Abs(x - st.X) < maxR && y < baseY && y > top) return GrabKind.Snowman;
            }
            else
            {
                float r = st.Radii[^1], dx = x - st.X, dy = y - c[^1];
                if (dx * dx + dy * dy < r * r * 1.1f) return GrabKind.Ball;
                // lower balls of an unfinished stack also count (you grab the top one)
                if (MathF.Abs(dx) < st.BottomR && y < baseY && y > c[^1] - r) return GrabKind.Ball;
            }
        }
        if (ground != null && x >= ground.Left && x <= ground.Right && ground.HeightAt(x) >= 2.5f * Scale)
        {
            float sy = surfaceY(x);
            if (y >= sy - 8 * Scale && y <= ground.Top + 3 * Scale) return GrabKind.NewBall;
        }
        return GrabKind.None;
    }

    /// <summary>Starts a drag at (x, y): rolls a new ball on the snow, lifts the top ball of a stack, or slides a finished snowman.</summary>
    public GrabKind Grab(float x, float y, Func<float, float> surfaceY, SnowPack? ground)
    {
        var kind = HitTest(x, y, surfaceY, ground);
        switch (kind)
        {
            case GrabKind.NewBall:
                BeginRoll(x);
                RollTo(x, ground);
                break;
            case GrabKind.Ball:
            case GrabKind.Snowman:
                for (int i = _stacks.Count - 1; i >= 0; i--)
                {
                    var st = _stacks[i];
                    var c = Centers(st, surfaceY, out float baseY);
                    bool hit = st.Radii.Count >= 3
                        ? MathF.Abs(x - st.X) < st.Radii.Max() && y < baseY && y > c[^1] - st.Radii[^1] * 2.2f
                        : MathF.Abs(x - st.X) < st.BottomR * 1.05f && y < baseY + 2 && y > c[^1] - st.Radii[^1] * 1.05f;
                    if (!hit) continue;
                    if (kind == GrabKind.Snowman) { _drag = st; _dragDX = st.X - x; return kind; }
                    float r = st.Radii[^1], cy = c[^1];
                    st.Radii.RemoveAt(st.Radii.Count - 1); st.Sprite = null;
                    if (st.Radii.Count == 0) _stacks.RemoveAt(i);
                    Rolling = true; RollR = r; _area = MathF.PI * r * r; RollX = st.X;
                    _offX = st.X - x; _offY = cy - y; HeldY = cy;
                    Changed?.Invoke();
                    return kind;
                }
                return GrabKind.None;
        }
        return kind;
    }

    /// <summary>Moves whatever is held to follow the pointer. On the snow the ball rolls and grows; above it, it is carried.</summary>
    public void MoveHeld(float x, float y, Func<float, float> surfaceY, SnowPack? ground)
    {
        if (_drag != null) { _drag.X = Math.Clamp(x + _dragDX, _drag.BottomR, Width - _drag.BottomR); return; }
        if (!Rolling) return;
        float cx = Math.Clamp(x + _offX, RollR, Width - RollR), cy = y + _offY;
        float groundCY = surfaceY(cx) - RollR * 0.88f;
        if (cy >= groundCY - RollR * 0.4f)
        {
            if (!float.IsNaN(HeldY)) { RollX = cx; _offY = 0; }     // just put down: no snow taken for the jump
            HeldY = float.NaN;
            RollTo(cx, ground);
        }
        else
        {
            _spin += (cx - RollX) / MathF.Max(1, RollR) * 0.3f;
            RollX = cx; HeldY = cy;
        }
    }

    /// <summary>Moves the rolling ball to x, scooping snow from the ground pack under it. Returns snow taken.</summary>
    public float RollTo(float x, SnowPack? ground)
    {
        if (!Rolling) return 0;
        float d = MathF.Abs(x - RollX);
        if (d < 0.01f) return 0;
        float taken = 0;
        if (ground != null)
        {
            float lo = MathF.Min(RollX, x) - RollR * 0.5f, hi = MathF.Max(RollX, x) + RollR * 0.5f;
            taken = ground.Take(lo, hi, MathF.Max(0.6f, RollR * 0.06f) * MathF.Min(1, d / (4 * Scale)));
        }
        // even a thin layer sticks: growth is mostly from the snow picked up, plus a little from rolling
        _area += taken * 1.6f + d * Scale * (taken > 0 ? 0.6f : 0.15f);
        RollR = Math.Clamp(MathF.Sqrt(_area / MathF.PI), MinR, MaxR);
        _area = MathF.PI * RollR * RollR;
        _spin += (x - RollX) / RollR;
        RollX = Math.Clamp(x, RollR, Width - RollR);
        return taken;
    }

    /// <summary>Lets go of the rolling ball: stacks on a nearby unfinished snowman or starts a new one.</summary>
    public void EndRoll() => EndRoll(null, null);

    public void EndRoll(Func<float, float>? surfaceY, SnowPack? pack)
    {
        if (_drag != null) { _drag = null; Changed?.Invoke(); return; }
        if (!Rolling) return;
        float r0 = RollR, x0 = RollX, y0 = float.IsNaN(HeldY) ? float.NaN : HeldY;
        Rolling = false; HeldY = float.NaN; _offX = _offY = 0;
        float r = r0;
        if (surfaceY != null && SquashIfBallHits(x0, float.IsNaN(y0) ? surfaceY(x0) - r : y0, r, surfaceY, pack))
        {
            if (pack != null) pack.Deposit(x0, r * r * 0.7f, _rnd);
            Changed?.Invoke();
            return;
        }
        var target = _stacks.Where(s => s.Radii.Count < 3 && MathF.Abs(s.X - RollX) < s.BottomR * 1.1f + r * 0.5f)
                            .OrderBy(s => MathF.Abs(s.X - RollX)).FirstOrDefault();
        if (target != null)
        {
            // each ball sits on a bigger one: clamp to just under the one below
            float below = target.Radii[^1];
            target.Radii.Add(MathF.Min(r, below * 0.88f));
            target.Sprite = null;
        }
        else
        {
            if (_stacks.Count >= MaxStacks) _stacks.RemoveAt(0);
            _stacks.Add(new Stack { X = RollX, Radii = { r }, Seed = _rnd.Next() });
        }
        Changed?.Invoke();
    }

    public void CancelRoll() { Rolling = false; HeldY = float.NaN; _drag = null; }

    public bool SquashAt(float x, float y, Func<float, float> surfaceY, SnowPack? pack)
    {
        if (Busy) return false;
        for (int i = _stacks.Count - 1; i >= 0; i--)
        {
            var st = _stacks[i];
            if (st.Radii.Count < 3) continue;
            var c = Centers(st, surfaceY, out float baseY);
            float top = c[^1] - st.Radii[^1] * 2.2f, maxR = st.Radii.Max();
            if (MathF.Abs(x - st.X) < maxR * 1.15f && y < baseY + 8 * Scale && y > top)
            { BeginCrumble(i, surfaceY, pack); return true; }
        }
        return false;
    }

    public bool SquashIfBallHits(float x, float y, float r, Func<float, float> surfaceY, SnowPack? pack)
    {
        if (Busy) return false;
        for (int i = _stacks.Count - 1; i >= 0; i--)
        {
            var st = _stacks[i];
            if (st.Radii.Count < 3) continue;
            var c = Centers(st, surfaceY, out float baseY);
            float mid = (c[0] + c[^1]) / 2, reach = st.Radii.Max() + r;
            if (MathF.Abs(x - st.X) < reach && MathF.Abs(y - mid) < reach * 1.2f)
            { BeginCrumble(i, surfaceY, pack); return true; }
        }
        return false;
    }

    /// <summary>Removes the snowman under (x, y). surfaceY is the snow surface height function.</summary>
    public bool RemoveAt(float x, float y, Func<float, float> surfaceY)
    {
        for (int i = _stacks.Count - 1; i >= 0; i--)
        {
            var st = _stacks[i];
            float h = st.Radii.Sum(r => r * 2 * 0.86f) + (st.Radii.Count >= 3 ? st.Radii[^1] * 1.5f : 0);
            float maxR = st.Radii.Max() * 1.6f;
            float baseY = surfaceY(st.X);
            if (MathF.Abs(x - st.X) < maxR && y < baseY + 6 * Scale && y > baseY - h)
            {
                _stacks.RemoveAt(i); Changed?.Invoke(); return true;
            }
        }
        return false;
    }

    public void Clear() { _stacks.Clear(); Rolling = false; _drag = null; HeldY = float.NaN; _crumbs.Clear(); _orbIdx = -1; Changed?.Invoke(); }

    /// <summary>Tell the yard where the cursor is so it can notice a circle drawn around a snowman.</summary>
    public void NoteCursor(float x, float y) { _curX = x; _curY = y; }

    /// <summary>Advances crumbling bits and detects a circle around a finished snowman (~one full loop).</summary>
    public void StepCrumble(float dt, Func<float, float> surfaceY, SnowPack? pack)
    {
        if (!float.IsNaN(_curX) && !Busy)
        {
            int best = -1; float bestD = float.MaxValue, cx = 0, cy = 0, reach = 0;
            for (int i = 0; i < _stacks.Count; i++)
            {
                var st = _stacks[i];
                if (st.Radii.Count < 3) continue;
                var c = Centers(st, surfaceY, out float baseY);
                float mid = (c[0] + c[^1]) / 2, r = st.Radii.Max() * 1.15f;
                float d = MathF.Sqrt((_curX - st.X) * (_curX - st.X) + (_curY - mid) * (_curY - mid));
                if (d > r * 0.85f && d < r * 5.2f && d < bestD) { best = i; bestD = d; cx = st.X; cy = mid; reach = r; }
            }
            if (best < 0) _orbIdx = -1;
            else
            {
                float ang = MathF.Atan2(_curY - cy, _curX - cx);
                if (_orbIdx != best) { _orbIdx = best; _orbAng = ang; _orbAccum = 0; _orbTime = 0; }
                else
                {
                    float dAng = ang - _orbAng;
                    while (dAng > MathF.PI) dAng -= MathF.Tau;
                    while (dAng < -MathF.PI) dAng += MathF.Tau;
                    _orbAng = ang; _orbAccum += dAng; _orbTime += dt;
                    if (MathF.Abs(_orbAccum) >= 1.65f * MathF.PI && _orbTime < 4.5f)
                    {
                        BeginCrumble(best, surfaceY, pack);
                        _orbIdx = -1;
                    }
                    else if (_orbTime > 4.5f) { _orbAccum = 0; _orbTime = 0; }
                }
            }
        }
        for (int i = _crumbs.Count - 1; i >= 0; i--)
        {
            var b = _crumbs[i];
            b.Life += dt; b.VY += 900 * Scale * dt; b.VX *= 1 - 1.2f * dt;
            b.X += b.VX * dt; b.Y += b.VY * dt; b.Spin += b.VX * 0.02f;
            float gy = surfaceY(b.X) - b.R * 0.7f;
            if (b.Y >= gy) { b.Y = gy; b.VY *= -0.18f; b.VX *= 0.5f; if (MathF.Abs(b.VY) < 20 * Scale) b.VY = 0; }
            if (b.Life > b.Max) _crumbs.RemoveAt(i); else _crumbs[i] = b;
        }
    }

    void BeginCrumble(int index, Func<float, float> surfaceY, SnowPack? pack)
    {
        var st = _stacks[index];
        var c = Centers(st, surfaceY, out float baseY);
        float volume = 0;
        for (int i = 0; i < st.Radii.Count; i++)
        {
            float r = st.Radii[i], cx = st.X, cy = c[i];
            volume += r * r;
            int n = 8 + (int)(r / (4 * Scale));
            for (int k = 0; k < n; k++)
            {
                float a = (k + 0.3f) / n * MathF.Tau + (float)_rnd.NextDouble() * 0.4f;
                float sp = (30 + (float)_rnd.NextDouble() * 90) * Scale;
                float rr = r * (0.18f + 0.28f * (float)_rnd.NextDouble());
                _crumbs.Add(new Crumb {
                    X = cx + MathF.Cos(a) * r * 0.3f, Y = cy + MathF.Sin(a) * r * 0.25f,
                    VX = MathF.Cos(a) * sp, VY = -40 * Scale + MathF.Sin(a) * sp * 0.4f,
                    R = MathF.Max(3 * Scale, rr), Spin = (float)_rnd.NextDouble() * 4,
                    Life = 0, Max = 1.1f + (float)_rnd.NextDouble() * 0.8f
                });
            }
        }
        if (pack != null) pack.Deposit(st.X, volume * 0.55f, _rnd);
        _stacks.RemoveAt(index);
        Changed?.Invoke();
    }


    public List<SnowmanData> Export() =>
        _stacks.Select(s => new SnowmanData { X = s.X / Math.Max(1, Width), Radii = s.Radii.Select(r => r / Scale).ToArray(), Seed = s.Seed }).ToList();

    public void Import(IEnumerable<SnowmanData>? data)
    {
        _stacks.Clear();
        if (data == null) return;
        foreach (var d in data.Take(MaxStacks))
        {
            if (d.Radii == null || d.Radii.Length == 0 || !float.IsFinite(d.X)) continue;
            var radii = d.Radii.Take(3).Where(float.IsFinite).Select(r => Math.Clamp(r, 5, 60) * Scale).ToList();
            if (radii.Count == 0) continue;
            _stacks.Add(new Stack { X = Math.Clamp(d.X, 0, 1) * Width, Radii = radii, Seed = d.Seed });
        }
    }

    public void Render(Surface s, Func<float, float> surfaceY, FunArt art)
    {
        foreach (var st in _stacks)
        {
            st.Sprite ??= FunArt.MakeSnowman(st.Radii.ToArray(), Scale, st.Seed);
            float by = surfaceY(st.X) + st.BottomR * 0.12f;      // sinks into the snow a little
            s.DrawSprite(st.Sprite, st.X, by - st.Sprite.H / 2f + 2);
        }
        foreach (var b in _crumbs)
        {
            float a = Math.Clamp(1 - b.Life / b.Max, 0, 1);
            s.DrawSprite(art.Snowball(b.R, b.Spin), b.X, b.Y, 0.35f + 0.65f * a);
        }
        if (Rolling)
        {
            var b = art.Snowball(RollR, _spin);
            bool lifted = !float.IsNaN(HeldY);
            float gy = surfaceY(RollX);
            float y = lifted ? HeldY : gy - RollR * 0.88f;
            if (lifted)
            {
                // soft shadow on the snow under a carried ball
                float h = MathF.Max(0, gy - (y + RollR));
                float k = Math.Clamp(1 - h / (RollR * 8), 0.15f, 1);
                ShadowUnder(s, RollX, gy, RollR * (0.7f + 0.3f * k), k * 0.35f);
            }
            else ShadowUnder(s, RollX, gy, RollR * 0.9f, 0.3f);
            s.DrawSprite(b, RollX, y);
            if (!lifted)
            {
                // snow crumbs flicking off the rolling ball
                for (int k = 0; k < 3; k++)
                {
                    float a = _spin * 1.3f + k * 2.1f;
                    s.DrawSprite(art.Snowball(MathF.Max(2, RollR * 0.1f)), RollX - MathF.Sign(MathF.Cos(_spin)) * RollR * (0.9f + 0.2f * k), gy - RollR * (0.15f + 0.25f * MathF.Abs(MathF.Sin(a))), 0.85f);
                }
            }
        }
    }

    static void ShadowUnder(Surface s, float x, float y, float r, float alpha)
    {
        if (alpha <= 0.01f) return;
        uint c = Px.Premul(0.25f, 0.33f, 0.55f, alpha);
        for (int i = 0; i < 3; i++) s.Line(x - r * (1 - i * 0.25f), y + i * 0.6f, x + r * (1 - i * 0.25f), y + i * 0.6f, MathF.Max(1, r * 0.12f), c);
    }
}
