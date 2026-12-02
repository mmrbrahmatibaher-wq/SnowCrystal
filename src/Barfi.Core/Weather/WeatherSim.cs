using Barfi.Core.Fun;
using Barfi.Core.Gfx;

namespace Barfi.Core.Weather;

public enum WeatherTheme { Snow, Rain, Leaves, Petals, Fireflies, Custom }

public sealed class WeatherConfig
{
    public WeatherTheme Theme = WeatherTheme.Snow;
    public float Intensity = 0.5f, Size = 0.5f, Speed = 0.5f, Wind = 0.1f;
    public bool Accumulate = true, OnWindows = true;
    public bool Penguins = true, Snowman = true, Plow = true;
    public int TreeCount = 3;
    public Sprite? CustomImage;
}

/// <summary>Particle weather for one monitor: falling snow/rain/leaves/petals/fireflies, snow accumulation,
/// shovelling, and the little winter characters (penguins, snowman, snowplow).</summary>
public sealed class WeatherSim
{
    struct P
    {
        public float X, Y, VX, VY, Size, Depth, Angle, Spin, Phase, Life, Age;
        public int Variant;
        public byte State;   // 0 falling, 1 landed, 2 clump, 3 splash/puff
        public long Ledge;
        public float LandY;
    }

    sealed class Penguin { public float X, Speed, Timer, Anim, SlideT, IdleT, Walk, Target, ClimbX, Tilt, WalkV, Face; public int Dir = 1, WantDir = 1; public bool Sliding, Climbing, ReadySlide; }
    const float PenguinRunT = 0.45f;   // run-up (pose 4) before the belly slide

    public int Width { get; private set; }
    public int Height { get; private set; }
    public float Scale { get; private set; } = 1;
    public WeatherConfig Cfg { get; private set; } = new();
    public Art Art { get; private set; }
    public int ParticleCount => _ps.Count;
    public IReadOnlyDictionary<long, SnowPack> Packs => _packs;
    public Ledge? Ground => _ledges.FirstOrDefault(l => l.IsGround);
    /// <summary>Snowmen the user builds (persisted by the app).</summary>
    public readonly SnowmanYard Yard = new();
    public SnowPack? GroundPack { get { var g = Ground; return g == null ? null : _packs.GetValueOrDefault(g.Id); } }
    /// <summary>Screen y of the top of the ground snow at x.</summary>
    public float SurfaceY(float x) { var g = Ground; if (g == null) return Height; return g.Top - (_packs.GetValueOrDefault(g.Id)?.HeightAt(x) ?? 0); }
    /// <summary>The ground snow pack, created if needed (so a snowball can be rolled on fresh snow).</summary>
    public SnowPack? EnsureGroundPack() { var g = Ground; return g == null ? null : PackFor(g); }

    readonly List<P> _ps = new();
    readonly List<P> _fx = new();           // clumps, splashes, puffs
    readonly Dictionary<long, SnowPack> _packs = new();
    List<Ledge> _ledges = new();
    readonly Random _rnd;
    float _time;
    readonly List<Penguin> _penguins = new();
    float _treeGrow;          // 0 = hidden, 1 = fully grown decorated tree
    float _treePhase;
    public bool TreeVisible => _treeGrow > 0.02f;
    /// <summary>Demo mode: keeps the tree hidden until the scripted tour reaches it.</summary>
    public bool HoldTree;
    float _snowmanAlpha;
    float _plowX = float.NaN, _plowTimer = 25, _plowPile;
    Sprite[][]? _custom;
    Sprite? _customSrc;
    float _customSize = -1;

    public WeatherSim(int w, int h, float scale, int seed = 0)
    {
        _rnd = seed == 0 ? new Random() : new Random(seed);
        Width = w; Height = h; Scale = scale;
        Art = Art.For(scale);
        _ledges.Add(new Ledge { Id = -1, Left = 0, Right = w, Top = h, IsGround = true, Visible = { (0, w) } });
        Yard.Resize(w, scale);
    }

    public void Resize(int w, int h, float scale)
    {
        if (w == Width && h == Height && MathF.Abs(scale - Scale) < 0.01f) return;
        Width = w; Height = h; Scale = scale; Art = Art.For(scale);
        Yard.Resize(w, scale);
        _packs.Clear(); _ps.Clear(); _fx.Clear(); _custom = null;
    }

    public void Configure(WeatherConfig cfg)
    {
        bool themeChanged = cfg.Theme != Cfg.Theme;
        Cfg = cfg;
        TreeCount = Math.Clamp(cfg.TreeCount, 1, MaxTrees);
        if (themeChanged)
        {
            _ps.Clear();
            _fx.Clear();
            if (cfg.Theme != WeatherTheme.Snow) { _packs.Clear(); _penguins.Clear(); _snowmanAlpha = 0; _plowX = float.NaN; }
        }
        if (!cfg.Accumulate) _packs.Clear();
    }

    float R(float a, float b) => a + (float)_rnd.NextDouble() * (b - a);

    // ---------------------------------------------------------------- ledges
    public void UpdateLedges(List<Ledge> ledges)
    {
        foreach (var pk in _packs.Values) pk.Touched = false;
        var seen = new HashSet<long>();
        foreach (var l in ledges)
        {
            seen.Add(l.Id);
            if (_packs.TryGetValue(l.Id, out var pk) && !pk.Matches(l))
            {
                Drop(pk);
                _packs.Remove(l.Id);
            }
        }
        foreach (var id in _packs.Keys.ToList())
            if (!seen.Contains(id)) { Drop(_packs[id]); _packs.Remove(id); }
        // landed leaves on moved/gone ledges fall again
        var map = ledges.ToDictionary(l => l.Id);
        for (int i = 0; i < _ps.Count; i++)
        {
            var p = _ps[i];
            if (p.State != 1) continue;
            if (!map.TryGetValue(p.Ledge, out var l) || (!l.IsGround && MathF.Abs(l.Top - p.LandY) > 0.5f) || !l.IsVisibleAt(p.X))
            { p.State = 0; p.VY = 0; _ps[i] = p; }
        }
        _ledges = ledges;
    }

    SnowPack PackFor(Ledge l)
    {
        float cap = l.IsGround ? Height / 9f : 16 * Scale;
        if (!_packs.TryGetValue(l.Id, out var pk))
            _packs[l.Id] = pk = new SnowPack(l, cap);
        else if (l.IsGround && MathF.Abs(pk.MaxH - cap) > 1)
            pk.SetMaxH(cap);
        return pk;
    }

    /// <summary>Turns a drift into falling clumps (window moved/closed).</summary>
    void Drop(SnowPack pk)
    {
        for (int i = 0; i < pk.H.Length; i += 2)
        {
            float h = pk.H[i];
            if (h < 1.2f || _fx.Count > 900) continue;
            _fx.Add(new P
            {
                X = pk.Left + i * SnowPack.Col, Y = pk.Top - h * 0.5f, VX = R(-25, 25) * Scale, VY = R(-20, 10) * Scale,
                Size = MathF.Min(7 * Scale, 1.2f + h * 0.35f), State = 2, Life = 6, Depth = 1, Age = h * SnowPack.Col * 2
            });
        }
    }

    // ---------------------------------------------------------------- particles
    int TargetCount()
    {
        float area = Width * Height / (Scale * Scale) / (1920f * 1080f);
        float k = MathF.Pow(Math.Clamp(Cfg.Intensity, 0.02f, 1), 1.25f);
        int basis = Cfg.Theme switch
        {
            WeatherTheme.Snow => 1100, WeatherTheme.Rain => 900, WeatherTheme.Leaves => 110, WeatherTheme.Petals => 190,
            WeatherTheme.Fireflies => 90, _ => 90
        };
        return Math.Min(3000, (int)(basis * k * MathF.Max(0.3f, area)));
    }

    float SizeK => 0.45f + Cfg.Size * 1.6f;
    /// <summary>Leaves/petals are pre-rendered; the size slider picks a differently scaled art set.</summary>
    Art LeafArt => Art.For(MathF.Max(0.5f, MathF.Round(Scale * (0.7f + Cfg.Size * 1.2f) * 4) / 4));
    float SpeedK => 0.3f + Cfg.Speed * 1.7f;

    P Spawn(bool anywhere)
    {
        var p = new P { Depth = R(0.35f, 1f), Phase = R(0, MathF.Tau), Angle = R(0, MathF.Tau), Spin = R(-2f, 2f) };
        float windDrift = Cfg.Wind * 200 * Scale;
        p.X = R(-60 * Scale - MathF.Max(0, windDrift) * 2, Width + 60 * Scale - MathF.Min(0, windDrift) * 2);
        p.Y = anywhere ? R(-20, Height) : R(-60 * Scale, -8 * Scale);
        switch (Cfg.Theme)
        {
            case WeatherTheme.Snow:
                p.Size = (1.0f + p.Depth * p.Depth * 3.6f) * SizeK * Scale * R(0.7f, 1.35f);
                p.VY = (24 + 58 * p.Depth) * SpeedK * Scale;
                p.Variant = _rnd.Next(8);
                p.Spin = R(-2.8f, 2.8f);
                break;
            case WeatherTheme.Rain:
                p.Size = (0.8f + p.Depth * 0.9f) * Scale * (0.7f + Cfg.Size * 0.6f);
                p.VY = (700 + 700 * p.Depth) * SpeedK * Scale;
                break;
            case WeatherTheme.Leaves:
            case WeatherTheme.Custom:
                p.Size = (0.55f + p.Depth * 0.6f) * SizeK;
                p.VY = (35 + 35 * p.Depth) * SpeedK * Scale;
                p.Variant = _rnd.Next(Art.Leaves.Length);
                break;
            case WeatherTheme.Petals:
                p.Size = (0.55f + p.Depth * 0.6f) * SizeK;
                p.VY = (25 + 30 * p.Depth) * SpeedK * Scale;
                p.Variant = _rnd.Next(Art.Petals.Length);
                break;
            case WeatherTheme.Fireflies:
                p.X = R(0, Width); p.Y = R(Height * 0.25f, Height);
                p.Size = (0.6f + p.Depth * 0.6f) * SizeK;
                p.Life = R(5, 14); p.Age = 0;
                p.VX = R(-20, 20) * Scale; p.VY = R(-15, 15) * Scale;
                break;
        }
        return p;
    }

    bool FindHit(float x, float y0, float y1, bool windows, out Ledge? hit, out float surf)
    {
        hit = null; surf = float.MaxValue;
        foreach (var l in _ledges)
        {
            if (!l.IsGround && !windows) continue;
            if (x < l.Left || x >= l.Right) continue;
            float sy = l.Top;
            if (Cfg.Theme == WeatherTheme.Snow && _packs.TryGetValue(l.Id, out var pk)) sy -= pk.HeightAt(x);
            if (y0 <= sy && y1 >= sy && sy < surf && l.IsVisibleAt(x)) { hit = l; surf = sy; }
        }
        return hit != null;
    }

    public void Step(float dt)
    {
        dt = MathF.Min(dt, 0.05f);
        _time += dt;
        var theme = Cfg.Theme;
        int target = TargetCount();
        if (_ps.Count == 0) for (int i = 0; i < target; i++) _ps.Add(Spawn(true));
        // grow / shrink smoothly
        int add = Math.Min(target - _ps.Count, Math.Max(2, target / 30));
        for (int i = 0; i < add; i++) _ps.Add(Spawn(false));
        if (_ps.Count > target + 5) _ps.RemoveRange(target, Math.Min(_ps.Count - target, Math.Max(2, _ps.Count / 40)));

        float wind = Cfg.Wind * 140 * Scale * SpeedK;
        bool accumulate = Cfg.Accumulate && theme == WeatherTheme.Snow;
        bool landing = theme is WeatherTheme.Snow or WeatherTheme.Leaves or WeatherTheme.Petals or WeatherTheme.Custom or WeatherTheme.Rain;

        for (int i = 0; i < _ps.Count; i++)
        {
            var p = _ps[i];
            if (theme == WeatherTheme.Fireflies)
            {
                p.Age += dt;
                p.VX += R(-60, 60) * Scale * dt; p.VY += R(-60, 60) * Scale * dt;
                float maxV = 28 * Scale * SpeedK;
                float v = MathF.Sqrt(p.VX * p.VX + p.VY * p.VY);
                if (v > maxV) { p.VX *= maxV / v; p.VY *= maxV / v; }
                p.X += (p.VX + wind * 0.15f) * dt; p.Y += p.VY * dt;
                if (p.Y < Height * 0.2f) p.VY += 30 * Scale * dt;
                if (p.Age > p.Life || p.X < -40 || p.X > Width + 40 || p.Y > Height + 20) p = Spawn(true);
                _ps[i] = p;
                continue;
            }
            if (p.State == 1)
            {
                p.Age += dt;
                if (p.Age > p.Life) p = Spawn(false);
                _ps[i] = p;
                continue;
            }
            float y0 = p.Y;
            float sway = 0;
            switch (theme)
            {
                case WeatherTheme.Snow:
                    sway = MathF.Sin(_time * (0.55f + p.Depth) + p.Phase) * 16 * Scale * p.Depth
                         + MathF.Sin(_time * (1.6f + p.Depth * 1.1f) + p.Phase * 1.7f) * 6 * Scale * p.Depth;
                    p.X += (wind * (0.35f + 0.7f * p.Depth) + sway) * dt;
                    p.Y += p.VY * (0.92f + 0.08f * MathF.Sin(_time * 1.4f + p.Phase)) * dt;
                    p.Angle += p.Spin * 0.55f * dt;
                    break;
                case WeatherTheme.Rain:
                    p.VX = wind * 2.2f;
                    p.X += p.VX * dt; p.Y += p.VY * dt;
                    break;
                default: // leaves, petals, custom: flutter
                    sway = MathF.Sin(_time * (1.1f + p.Depth * 0.6f) + p.Phase) * (theme == WeatherTheme.Petals ? 45 : 55) * Scale;
                    p.X += (wind * (0.6f + 0.6f * p.Depth) + sway) * dt;
                    p.Y += p.VY * (0.75f + 0.35f * MathF.Cos(_time * 1.3f + p.Phase)) * dt;
                    p.Angle += p.Spin * dt;
                    p.Phase += dt * 0.3f;
                    break;
            }

            if (landing)
            {
                bool windows = p.Depth > 0.62f && Cfg.OnWindows;
                bool ground = p.Depth > 0.45f;
                if ((windows || ground) && FindHit(p.X, y0, p.Y, windows, out var l, out float surf))
                {
                    if (theme == WeatherTheme.Snow)
                    {
                        if (accumulate)
                        {
                            float vol = MathF.PI * p.Size * p.Size * 0.55f;
                            PackFor(l!).Deposit(p.X, vol, _rnd);
                        }
                        p = Spawn(false);
                    }
                    else if (theme == WeatherTheme.Rain)
                    {
                        for (int k = 0; k < 3 && _fx.Count < 600; k++)
                            _fx.Add(new P { X = p.X, Y = surf - 1, VX = R(-60, 60) * Scale, VY = R(-140, -60) * Scale, Size = p.Size * 0.8f, Life = R(0.2f, 0.4f), State = 3, Depth = p.Depth });
                        p = Spawn(false);
                    }
                    else
                    {
                        p.State = 1; p.Y = surf - 3 * Scale; p.LandY = l!.Top; p.Ledge = l.Id; p.Age = 0; p.Life = R(7, 14);
                    }
                }
            }
            if (p.Y > Height + 40 * Scale || p.X < -200 * Scale || p.X > Width + 200 * Scale) p = Spawn(false);
            _ps[i] = p;
        }

        // clumps & splashes
        for (int i = _fx.Count - 1; i >= 0; i--)
        {
            var p = _fx[i];
            float y0 = p.Y;
            p.VY += (p.State == 2 ? 900 : 700) * Scale * dt;
            p.X += p.VX * dt; p.Y += p.VY * dt;
            p.Life -= dt;
            if (p.State == 2 && p.VY > 0 && FindHit(p.X, y0, p.Y, Cfg.OnWindows, out var l, out _))
            {
                if (accumulate) PackFor(l!).Deposit(p.X, p.Age, _rnd);
                _fx.RemoveAt(i); continue;
            }
            if (p.Life <= 0 || p.Y > Height + 30) { _fx.RemoveAt(i); continue; }
            _fx[i] = p;
        }

        if (theme == WeatherTheme.Snow)
        {
            foreach (var pk in _packs.Values) pk.Relax();
            StepCharacters(dt);
        }
    }

    // ---------------------------------------------------------------- characters
    void StepCharacters(float dt)
    {
        var g = Ground; if (g == null) return;
        var gp = _packs.GetValueOrDefault(g.Id);
        float avg = gp?.Average() ?? 0;

        // snowman fades in once there is a bit of snow on the ground
        float want = Cfg.Snowman && avg > 3.5f * Scale ? 1 : 0;
        _snowmanAlpha += MathF.Sign(want - _snowmanAlpha) * MathF.Min(MathF.Abs(want - _snowmanAlpha), dt * 0.5f);

        // a decorated Christmas tree grows as soon as a little snow has piled up
        float treeWant = HoldTree ? 0 : avg > 1.4f * Scale ? 1 : (avg < 0.35f * Scale ? 0 : _treeGrow);
        _treeGrow += Math.Clamp(treeWant - _treeGrow, -dt * 0.35f, dt * 0.45f);
        if (_treeGrow < 0.001f) _treeGrow = 0;
        _treePhase += dt;

        if (Cfg.Penguins)
        {   // at least three penguins, spread out along the taskbar
            while (_penguins.Count < 3)
            {
                float[] at = { 0.30f, 0.55f, 0.75f };
                var np = new Penguin { X = Width * at[_penguins.Count % 3] + R(-40, 40) * Scale, Timer = R(1.5f, 5), Face = 1 };
                np.Dir = np.WantDir = _rnd.Next(2) * 2 - 1;
                _penguins.Add(np);
            }
        }
        else _penguins.Clear();
        float SurfAt(float x) => g.Top - (gp?.HeightAt(Math.Clamp(x, 0, Width - 1)) ?? 0);
        float HAt(float x) => gp?.HeightAt(Math.Clamp(x, 0, Width - 1)) ?? 0;
        // slope along dir: > 0 means the ground gets lower ahead (downhill)
        float SlopeAhead(float x, int dir) { float e = 14 * Scale; return (SurfAt(x + dir * e) - SurfAt(x)) / e; }
        foreach (var pg in _penguins)
        {
            pg.Timer -= dt; pg.IdleT -= dt;
            if (pg.Walk <= 0) pg.Walk = R(16, 26) * Scale;
            float minX = 30 * Scale, maxX = Width - 30 * Scale;

            void BeginSlide()
            {   // walk -> short run (pose 4) -> belly slide; gravity then decides how far it goes
                pg.Climbing = false; pg.Sliding = true; pg.SlideT = 0; pg.WalkV = pg.Speed;
                bool downhill = SlopeAhead(pg.X, pg.Dir) > 0.015f;
                pg.Target = (downhill ? R(50, 75) : R(95, 130)) * Scale;
            }

            if (!pg.Sliding)
            {
                if (pg.ReadySlide)
                {
                    if (pg.IdleT <= 0 && pg.Dir == pg.WantDir) { pg.ReadySlide = false; BeginSlide(); }
                }
                else if (pg.Climbing)
                {   // walk up to the top of a snow slope first, so the slide starts high and runs down
                    if (MathF.Abs(pg.X - pg.ClimbX) < 6 * Scale || pg.Timer <= 0)
                    {   // at the top: stop, turn to face downhill, then go
                        float ahead = SurfAt(pg.X + 40 * Scale), behind = SurfAt(pg.X - 40 * Scale);   // bigger Y = lower ground
                        int down = ahead > behind + 0.5f ? 1 : behind > ahead + 0.5f ? -1 : pg.Dir;
                        if ((down > 0 && pg.X > maxX - 60 * Scale) || (down < 0 && pg.X < minX + 60 * Scale)) down = -down;
                        pg.WantDir = down; pg.Climbing = false; pg.ReadySlide = true; pg.IdleT = 0.45f;
                    }
                }
                else if (pg.Timer <= 0)
                {
                    if (_rnd.NextDouble() < 0.5)
                    {
                        float best = float.MinValue, bx = pg.X, h0 = HAt(pg.X);
                        for (float x = Math.Max(minX + 20 * Scale, pg.X - 260 * Scale); x <= Math.Min(maxX - 20 * Scale, pg.X + 260 * Scale); x += 8 * Scale)
                        {
                            float sc = HAt(x) - 0.02f * MathF.Abs(x - pg.X) / Scale;
                            if (HAt(x) > h0 + 1.5f * Scale && sc > best) { best = sc; bx = x; }
                        }
                        if (bx != pg.X)
                        {
                            pg.Climbing = true; pg.ClimbX = bx; pg.WantDir = bx > pg.X ? 1 : -1; pg.Timer = 8;
                            if (pg.WantDir != pg.Dir) pg.IdleT = 0.4f;
                        }
                        else
                        {   // flat ground: a short belly slide forward (never towards the edge)
                            if ((pg.Dir > 0 && pg.X > maxX - 90 * Scale) || (pg.Dir < 0 && pg.X < minX + 90 * Scale)) { pg.WantDir = -pg.Dir; pg.IdleT = 0.4f; }
                            else BeginSlide();
                        }
                    }
                    else
                    {
                        if (_rnd.NextDouble() < 0.3) { pg.WantDir = -pg.Dir; pg.IdleT = 0.4f; }   // stop, then turn around
                        pg.Walk = R(16, 26) * Scale; pg.Timer = R(2, 6);
                        if (_rnd.NextDouble() < 0.35) pg.IdleT = Math.Max(pg.IdleT, R(0.6f, 1.6f));   // stop and look around for a moment
                    }
                }
            }

            float v;
            if (pg.Sliding)
            {
                pg.SlideT += dt;
                if (pg.SlideT < PenguinRunT)
                {   // eased acceleration during the run-up
                    float k = pg.SlideT / PenguinRunT; k = k * k * (3 - 2 * k);
                    pg.Speed = pg.WalkV + (pg.Target - pg.WalkV) * k;
                }
                else
                {   // gravity along the slope (only ever pushes downhill) minus snow friction; on a rise it just loses speed
                    float sl = Math.Clamp(SlopeAhead(pg.X, pg.Dir), -1f, 1f);
                    pg.Speed = MathF.Max(0, pg.Speed + (320 * Scale * sl - (22 * Scale + 0.55f * pg.Speed)) * dt);
                }
                if ((pg.SlideT > PenguinRunT && pg.Speed < 10 * Scale) || pg.X <= minX && pg.Dir < 0 || pg.X >= maxX && pg.Dir > 0)
                {   // slide is over: get up, pause, walk on
                    pg.Sliding = false; pg.IdleT = 0.5f; pg.Speed = MathF.Min(pg.Speed, 6 * Scale); pg.Walk = R(16, 26) * Scale; pg.Timer = R(2, 5);
                    pg.Tilt = 0;
                }
                v = pg.Speed;
            }
            else
            {   // eased walking: accelerate and brake smoothly, turn only when (almost) standing
                float wantV = pg.IdleT > 0 || pg.Dir != pg.WantDir ? 0 : pg.Walk;
                float acc = (wantV > pg.Speed ? 38 : 70) * Scale * dt;
                pg.Speed = pg.Speed < wantV ? MathF.Min(wantV, pg.Speed + acc) : MathF.Max(wantV, pg.Speed - acc);
                if (pg.WantDir != pg.Dir && pg.Speed < 1.5f * Scale && pg.Face > 0.85f) pg.Dir = pg.WantDir;   // turn while facing the viewer: no mirror pop
                v = pg.Speed;
                if (pg.IdleT > 0 || v < 3 * Scale)
                {   // settle the feet onto a standing pose instead of freezing mid-step
                    float tgt = MathF.Round(pg.Anim * 2) / 2f;
                    pg.Anim += (tgt - pg.Anim) * MathF.Min(1, dt * 7);
                }
                if (v > 0.5f) pg.Anim += v * dt / (23 * Scale);       // stride length is constant: feet match the ground speed
            }
            pg.X += pg.Dir * v * dt;
            if (pg.X < minX) { pg.X = minX; pg.WantDir = 1; if (pg.Sliding) pg.Dir = 1; }
            if (pg.X > maxX) { pg.X = maxX; pg.WantDir = -1; if (pg.Sliding) pg.Dir = -1; }
            // body follows the slope (nose down when going downhill), smoothed
            float tiltT = pg.Sliding ? MathF.Atan(Math.Clamp(SlopeAhead(pg.X, pg.Dir), -0.8f, 0.8f)) * 0.9f * pg.Dir : 0;
            pg.Tilt += (tiltT - pg.Tilt) * MathF.Min(1, dt * 8);
            float faceT = !pg.Sliding && pg.Speed < 1.5f * Scale && (pg.IdleT > 0.15f || pg.Dir != pg.WantDir) ? 1 : 0;
            pg.Face += Math.Clamp(faceT - pg.Face, -dt * 6, dt * 4);
        }

        // snowplow
        float snowCap = Height / 9f;
        if (float.IsNaN(_plowX))
        {
            _plowTimer -= dt;
            bool full = avg >= snowCap * 0.88f;
            if (Cfg.Plow && full && (_plowTimer <= 0 || avg >= snowCap * 0.97f)) { _plowX = -100 * Scale; _plowPile = 0; _plowTimer = R(40, 80); }
            if (_plowTimer <= 0) _plowTimer = R(40, 80);
        }
        else
        {
            _plowX += 120 * Scale * dt;
            if (gp != null)
            {
                float bladeX = _plowX + 72 * Scale;
                float before = gp.Total();
                gp.ClearRange(_plowX - 85 * Scale, bladeX, 1.2f * Scale);
                _plowPile = MathF.Min(1.5f, _plowPile + (before - gp.Total()) / (400 * Scale * Scale));
                if (_rnd.NextDouble() < 0.5)
                    _fx.Add(new P { X = bladeX + R(0, 8) * Scale, Y = g.Top - R(4, 14) * Scale, VX = R(30, 90) * Scale, VY = R(-160, -60) * Scale, Size = R(1.2f, 2.6f) * Scale, Life = 0.6f, State = 3, Depth = 1 });
            }
            if (_plowX > Width + 160 * Scale) _plowX = float.NaN;
        }
    }

    /// <summary>Sends the snowplow across now, starting at x (used by previews and the tray menu).</summary>
    public void StartPlow(float x = float.NaN) { _plowX = float.IsNaN(x) ? -60 * Scale : x; _plowPile = 0; }

    // ---------------------------------------------------------------- interaction
    public void Shovel(float x, float y, float radius)
    {
        foreach (var l in _ledges)
        {
            if (!_packs.TryGetValue(l.Id, out var pk)) continue;
            float removed = pk.Erase(x, y, radius);
            int puffs = Math.Min(10, (int)(removed / (20 * Scale)));
            for (int k = 0; k < puffs && _fx.Count < 800; k++)
                _fx.Add(new P { X = x + R(-radius, radius) * 0.6f, Y = y + R(-radius, radius) * 0.4f, VX = R(-110, 110) * Scale, VY = R(-220, -60) * Scale, Size = R(1.2f, 3f) * Scale, Life = R(0.4f, 0.8f), State = 3, Depth = 1 });
        }
    }

    public void ClearAll()
    {
        foreach (var pk in _packs.Values) Drop(pk);
        _packs.Clear();
        for (int i = 0; i < _ps.Count; i++) if (_ps[i].State == 1) { var p = _ps[i]; p.State = 0; _ps[i] = p; }
    }

    // ---------------------------------------------------------------- render
    public void Render(Surface s)
    {
        var theme = Cfg.Theme;
        if (theme == WeatherTheme.Snow) RenderGroundCharacters(s, behind: true);
        foreach (var l in _ledges)
            if (_packs.TryGetValue(l.Id, out var pk)) pk.Draw(s, l.Visible);
        if (Yard.Count > 0 || Yard.Rolling) Yard.Render(s, SurfaceY, FunArt.For(Scale));
        if (theme == WeatherTheme.Snow) RenderGroundCharacters(s, behind: false);

        if (theme == WeatherTheme.Custom) EnsureCustom();
        foreach (var p in _ps)
        {
            switch (theme)
            {
                case WeatherTheme.Snow:
                    if (p.Depth > 0.86f)   // nearest flakes are out of focus: big soft bokeh discs
                        s.DrawSprite(Art.BokehFlake(p.Size * 1.7f), p.X, p.Y, 0.55f + 0.3f * (p.Depth - 0.86f) / 0.14f);
                    else if (p.Size > 2.1f * Scale && p.Depth > 0.42f)
                        s.DrawTransformed(Art.Crystal(p.Size, p.Variant), p.X, p.Y, p.Angle, 1, 0.45f + 0.55f * p.Depth);
                    else
                        s.DrawSprite(Art.Flake(p.Size), p.X, p.Y, 0.40f + 0.60f * p.Depth);
                    break;
                case WeatherTheme.Rain:
                {
                    float len = p.VY * 0.022f;
                    float k = len / MathF.Max(1, p.VY);
                    uint c = Px.Premul(200, 222, 255, (int)(70 + 110 * p.Depth));
                    s.Line(p.X, p.Y, p.X - p.VX * k, p.Y - len, p.Size, c);
                    break;
                }
                case WeatherTheme.Leaves:
                    DrawTumbler(s, LeafArt.Leaves[p.Variant % LeafArt.Leaves.Length], p);
                    break;
                case WeatherTheme.Petals:
                    DrawTumbler(s, LeafArt.Petals[p.Variant % LeafArt.Petals.Length], p);
                    break;
                case WeatherTheme.Custom:
                    DrawTumbler(s, _custom ?? Art.Leaves[p.Variant % Art.Leaves.Length], p);
                    break;
                case WeatherTheme.Fireflies:
                {
                    float fade = Math.Clamp(MathF.Min(p.Age, p.Life - p.Age) / 1.2f, 0, 1);
                    float pulse = MathF.Pow(MathF.Max(0, MathF.Sin(_time * (1.4f + p.Depth) + p.Phase)), 2);
                    s.DrawSprite(Art.Firefly, p.X, p.Y, fade * (0.12f + 0.88f * pulse) * (0.5f + 0.5f * p.Depth), additive: true);
                    break;
                }
            }
        }
        foreach (var p in _fx)
        {
            float a = p.State == 2 ? 1f : Math.Clamp(p.Life * 2.5f, 0, 1);
            if (theme == WeatherTheme.Rain) s.DrawSprite(Art.Flake(p.Size * 0.6f), p.X, p.Y, a * 0.6f);
            else s.DrawSprite(Art.Flake(p.Size), p.X, p.Y, a);
        }
    }

    void DrawTumbler(Surface s, Sprite[][] set, P p)
    {
        float flip = MathF.Abs(MathF.Cos(p.Phase * 3));
        int f = Math.Clamp((int)((1 - flip) * Art.FlipScales.Length), 0, Art.FlipScales.Length - 1);
        if (p.State == 1) f = 0;
        float ang = ((p.Angle % MathF.Tau) + MathF.Tau) % MathF.Tau;
        int r = (int)(ang / MathF.Tau * Art.Rotations) % Art.Rotations;
        var spr = set[f][r];
        float alpha = p.State == 1 ? Math.Clamp((p.Life - p.Age) / 1.5f, 0, 1) : 1;
        // size buckets are handled by depth alpha; scale is baked into the art at ~1.0
        s.DrawSprite(spr, p.X, p.Y, alpha * (0.6f + 0.4f * p.Depth));
    }

    void EnsureCustom()
    {
        var img = Cfg.CustomImage;
        float size = (18 + Cfg.Size * 40) * Scale;
        if (img == null) { _custom = null; return; }
        if (_custom != null && ReferenceEquals(img, _customSrc) && MathF.Abs(size - _customSize) < 0.5f) return;
        _custom = Art.TumbleCustom(img, size); _customSrc = img; _customSize = size;
    }

    void RenderGroundCharacters(Surface s, bool behind)
    {
        var g = Ground; if (g == null) return;
        var gp = _packs.GetValueOrDefault(g.Id);
        float SurfY(float x) => g.Top - (gp?.HeightAt(x) ?? 0);
        if (behind)
        {
            if (_snowmanAlpha > 0.01f)
            {
                float x = Width * 0.83f;
                s.DrawSprite(Art.Snowman, x, SurfY(x) + 4 * Scale - Art.Snowman.H / 2f, _snowmanAlpha);
            }
            if (_treeGrow > 0.02f)
                for (int t = 0; t < TreeCount; t++) DrawTree(s, SurfY, t, ornaments: _treeGrow >= 0.78f);
            return;
        }
        foreach (var pg in _penguins)
        {
            float footY = SurfY(pg.X) + 2 * Scale;
            if (pg.Sliding)
            {
                var sl = pg.Dir > 0 ? Art.PenguinSlide : Art.PenguinSlideL;
                var dive = pg.Dir > 0 ? Art.PenguinDive : Art.PenguinDiveL;
                Sprite spr, spr2 = null; float blend = 0, bob;
                if (dive != null && pg.SlideT < PenguinRunT) { spr = dive; bob = -MathF.Abs(MathF.Sin(pg.SlideT * MathF.PI * 7f)) * 1.6f * Scale; }
                else
                {
                    float fi = pg.SlideT * 8f; int i0 = (int)fi;
                    spr = sl[i0 % sl.Length]; spr2 = sl[(i0 + 1) % sl.Length]; blend = fi - i0;
                    bob = MathF.Sin(pg.SlideT * 9f) * 0.5f * Scale * MathF.Min(1, pg.Speed / (60 * Scale));
                }
                // pivot on the belly contact point so the tilt follows the slope
                float h2 = spr.H / 2f, cx = pg.X + MathF.Sin(pg.Tilt) * h2, cy = footY + bob - MathF.Cos(pg.Tilt) * h2;
                s.DrawSmooth(spr, cx, cy, pg.Tilt, 1f);
                if (spr2 != null && blend > 0.04f) s.DrawSmooth(spr2, cx, cy, pg.Tilt, 1f, blend);
            }
            else
            {
                // one walking pose with a procedural waddle (no pose popping): the body rocks side to side around the feet,
                // with a small lift synced to every step. Standing still it turns to face the viewer.
                var walk = pg.Dir > 0 ? Art.PenguinWalk : Art.PenguinWalkL;
                var side = walk[Math.Min(6, walk.Length - 1)];
                var front = walk[0];
                float wk = Math.Clamp(pg.Speed / MathF.Max(1, 14 * Scale), 0, 1);
                wk = wk * wk * (3 - 2 * wk);
                float ph = pg.Anim * MathF.Tau;
                float roll = MathF.Sin(ph) * 0.11f * wk;
                float bob = -(1 - MathF.Abs(MathF.Sin(ph))) * 1.4f * Scale * wk;
                void Draw(Sprite sp, float alpha)
                {
                    if (alpha <= 0.01f) return;
                    float h2 = sp.H / 2f;
                    s.DrawSmooth(sp, pg.X + MathF.Sin(roll) * h2, footY + bob - MathF.Cos(roll) * h2, roll, 1f, alpha);
                }
                float f = pg.Face * pg.Face * (3 - 2 * pg.Face);
                if (f < 0.99f) Draw(side, 1);
                Draw(front, f);
            }
        }
        if (!float.IsNaN(_plowX))
        {
            float x = _plowX;
            var ps = Art.PlowFrames.Length > 0 ? Art.PlowFrames[(((int)MathF.Floor(_plowX / (5.5f * Scale))) % Art.PlowFrames.Length + Art.PlowFrames.Length) % Art.PlowFrames.Length] : Art.Plow;
            float bounce = MathF.Sin(_plowX * 0.19f) * 0.9f * Scale + MathF.Sin(_plowX * 0.047f) * 0.6f * Scale;
            float pitch = MathF.Sin(_plowX * 0.11f + 1f) * 0.006f;
            float py = g.Top - ps.H / 2f + 1 - MathF.Abs(bounce);
            s.DrawTransformed(ps, x, py, pitch, 1f);
            DrawBeacon(s, x + (0.375f - 0.5f) * ps.W, py + (0.062f - 0.5f) * ps.H);
            if (_plowPile > 0.05f)
            {
                var m = Art.Mound;
                float k = Math.Clamp(_plowPile, 0.3f, 1.5f);
                s.DrawSprite(m, x + Art.Plow.W / 2f + m.W * 0.25f * k, g.Top - m.H / 2f * k + 2, 0.95f);
            }
        }
    }

    /// <summary>Small amber rotating beacon on the plow's roof: a soft halo plus two opposite beams that sweep past sideways. Kept dim on purpose.</summary>
    void DrawBeacon(Surface s, float bx, float by)
    {
        float ang = _time * 3.4f;
        float c = MathF.Cos(ang);
        float halo = 0.30f + 0.20f * c * c;
        s.DrawSprite(Art.BeaconGlow, bx, by, halo, additive: true);
        float r = MathF.Max(0, c), l = MathF.Max(0, -c);
        r *= r; l *= l;
        if (r > 0.02f) s.DrawSprite(Art.BeaconBeam, bx + Art.BeaconBeam.W / 2f - 2, by, 0.32f * r, additive: true);
        if (l > 0.02f) s.DrawSprite(Art.BeaconBeamL, bx - Art.BeaconBeam.W / 2f + 2, by, 0.32f * l, additive: true);
    }

    public List<Barfi.Core.Settings.TreeOrnamentData> Ornaments { get; set; } = DefaultOrnaments();
    int _dragOrn = -1;

    public static List<Barfi.Core.Settings.TreeOrnamentData> DefaultOrnaments() => new()
    {
        new() { Kind = "gold", X = 0.4517f, Y = 0.2245f },
        new() { Kind = "red", X = 0.5627f, Y = 0.2647f },
        new() { Kind = "red", X = 0.3822f, Y = 0.3432f },
        new() { Kind = "green", X = 0.6525f, Y = 0.3773f },
        new() { Kind = "gold", X = 0.5068f, Y = 0.3908f },
        new() { Kind = "green", X = 0.3253f, Y = 0.4491f },
        new() { Kind = "red", X = 0.7307f, Y = 0.4591f },
        new() { Kind = "green", X = 0.6197f, Y = 0.4879f },
        new() { Kind = "red", X = 0.3996f, Y = 0.4980f },
        new() { Kind = "red", X = 0.7799f, Y = 0.5777f },
        new() { Kind = "gold", X = 0.5569f, Y = 0.5798f },
        new() { Kind = "red", X = 0.2548f, Y = 0.5905f },
        new() { Kind = "green", X = 0.6660f, Y = 0.6307f },
        new() { Kind = "green", X = 0.4701f, Y = 0.6381f },
        new() { Kind = "gold", X = 0.8388f, Y = 0.6602f },
        new() { Kind = "red", X = 0.3214f, Y = 0.6796f },
        new() { Kind = "gold", X = 0.2085f, Y = 0.6863f },
        new() { Kind = "red", X = 0.6091f, Y = 0.7024f },
        new() { Kind = "red", X = 0.7403f, Y = 0.7614f },
        new() { Kind = "green", X = 0.2674f, Y = 0.7634f },
        new() { Kind = "red", X = 0.3649f, Y = 0.8210f },
        new() { Kind = "red", X = 0.8456f, Y = 0.8217f },
        new() { Kind = "green", X = 0.5917f, Y = 0.8311f },
        new() { Kind = "gold", X = 0.2027f, Y = 0.8633f },
    };

    public event Action? OrnamentsChanged;
    public bool OrnamentBusy => _dragOrn >= 0;
    public float TreeX => Width * TreeSlots[0].x;

    /// <summary>How many Christmas trees stand on the taskbar (1..5). Tree 0 is the big one whose baubles are saved.</summary>
    public int TreeCount { get; set; } = 3;
    public const int MaxTrees = 5;
    static readonly (float x, float size)[] TreeSlots = { (0.22f, 1f), (0.085f, 0.55f), (0.37f, 0.75f), (0.50f, 0.62f), (0.63f, 0.86f) };
    readonly List<Barfi.Core.Settings.TreeOrnamentData>?[] _extraOrn = new List<Barfi.Core.Settings.TreeOrnamentData>?[MaxTrees];
    int _dragTree;
    readonly Dictionary<(Sprite, int), Sprite> _scaledTree = new();

    List<Barfi.Core.Settings.TreeOrnamentData> OrnamentsOf(int t)
    {
        if (t == 0) return Ornaments;
        return _extraOrn[t] ??= DefaultOrnaments();
    }

    Sprite ScaledTree(Sprite src, float size)
    {
        if (size >= 0.999f) return src;
        var key = (src, (int)(size * 100));
        if (!_scaledTree.TryGetValue(key, out var sp)) { if (_scaledTree.Count > 64) _scaledTree.Clear(); _scaledTree[key] = sp = src.Scaled(size); }
        return sp;
    }

    void TreeSprite(int t, out Sprite? spr, out float tx, out float ty, out float sc, Func<float, float> surfY)
    {
        var slot = TreeSlots[Math.Clamp(t, 0, MaxTrees - 1)];
        spr = null; tx = Width * slot.x; ty = 0; sc = 1;
        var tree = FunArt.For(Scale).Tree;
        if (tree.Length == 0 || tree[0] == null) return;
        int lastGrow = Math.Max(0, tree.Length - 2);
        int fi = _treeGrow < 0.97f
            ? Math.Clamp((int)(_treeGrow * (lastGrow + 0.99f)), 0, lastGrow)
            : (((_treePhase + t * 0.37f) % 1.2f) < 0.6f ? lastGrow : tree.Length - 1);
        spr = ScaledTree(tree[Math.Clamp(fi, 0, tree.Length - 1)], slot.size);
        ty = surfY(tx) + 3 * Scale * slot.size - spr.H / 2f;
        sc = _treeGrow < 0.15f ? 0.4f + 4f * _treeGrow : 1f;
    }

    void DrawTree(Surface s, Func<float, float> surfY, int t, bool ornaments)
    {
        TreeSprite(t, out var spr, out float tx, out float ty, out float sc, surfY);
        if (spr == null) return;
        float a = Math.Clamp(_treeGrow * 2, 0, 1);
        if (MathF.Abs(sc - 1) < 0.02f) s.DrawSprite(spr, tx, ty, a);
        else s.DrawTransformed(spr, tx, ty, 0, sc, a);
        if (!ornaments) return;
        var art = FunArt.For(Scale);
        float size = TreeSlots[t].size;
        var orn = OrnamentsOf(t);
        for (int i = 0; i < orn.Count; i++)
        {
            var o = orn[i];
            var os = art.Ornament(o.Kind);
            if (os == null) continue;
            OrnamentPos(spr, tx, ty, sc, o, out float ox, out float oy);
            // each bauble fades softly on and off on its own rhythm (dragging one keeps it lit)
            float v = MathF.Sin(_treePhase * (1.05f + 0.11f * (i % 5)) + i * 2.37f + t * 1.7f);
            float tw = Math.Clamp((v + 0.25f) / 0.7f, 0, 1); tw = tw * tw * (3 - 2 * tw);
            if (_dragOrn == i && _dragTree == t) tw = 1;
            s.DrawTransformed(os, ox, oy, 0, size, a * (0.2f + 0.8f * tw));
            if (tw > 0.05f) s.DrawTransformed(Art.Sparkle, ox, oy, 0, size, a * 0.5f * tw * tw, additive: true);
        }
    }

    static void OrnamentPos(Sprite tree, float tx, float ty, float sc, Barfi.Core.Settings.TreeOrnamentData o, out float ox, out float oy)
    {
        ox = tx + (o.X - 0.5f) * tree.W * sc;
        oy = ty + (o.Y - 0.5f) * tree.H * sc;
    }

    public bool TryGrabOrnament(float x, float y)
    {
        if (_treeGrow < 0.78f) return false;
        var art = FunArt.For(Scale);
        for (int t = TreeCount - 1; t >= 0; t--)
        {
            TreeSprite(t, out var spr, out float tx, out float ty, out float sc, SurfaceY);
            if (spr == null) continue;
            float size = TreeSlots[t].size;
            var orn = OrnamentsOf(t);
            for (int i = orn.Count - 1; i >= 0; i--)
            {
                var o = orn[i];
                var os = art.Ornament(o.Kind); if (os == null) continue;
                OrnamentPos(spr, tx, ty, sc, o, out float ox, out float oy);
                float hw = MathF.Max(os.W * 0.6f * size, 9 * Scale), hh = MathF.Max(os.H * 0.6f * size, 9 * Scale);
                if (MathF.Abs(x - ox) <= hw && MathF.Abs(y - oy) <= hh) { _dragOrn = i; _dragTree = t; return true; }
            }
        }
        return false;
    }

    public void DragOrnament(float x, float y)
    {
        var orn = OrnamentsOf(_dragTree);
        if (_dragOrn < 0 || _dragOrn >= orn.Count) return;
        TreeSprite(_dragTree, out var spr, out float tx, out float ty, out float sc, SurfaceY);
        if (spr == null) return;
        var o = orn[_dragOrn];
        o.X = Math.Clamp((x - tx) / MathF.Max(1, spr.W * sc) + 0.5f, 0.08f, 0.92f);
        o.Y = Math.Clamp((y - ty) / MathF.Max(1, spr.H * sc) + 0.5f, 0.06f, 0.90f);
    }

    public void EndOrnamentDrag()
    {
        if (_dragOrn < 0) return;
        _dragOrn = -1;
        if (_dragTree == 0) OrnamentsChanged?.Invoke();
    }
}
