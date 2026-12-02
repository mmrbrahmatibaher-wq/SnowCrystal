using System.Numerics;

namespace Barfi.Core.Rug;

/// <summary>
/// Verlet mass-spring cloth lying on the desktop plane (z = height above the desk, pointing at the viewer).
/// The user can grab a node and lift/drag it (folds), or move the whole rug. On release it drops
/// and stays exactly as left (folded or not), like a real rug on the floor.
/// </summary>
public sealed class Cloth
{
    public readonly int NX, NY;
    public readonly Vector3[] P, Prev;
    readonly Vector2[] _restLocal;
    public Vector2 Origin;          // world position of the rug's top-left corner when flat
    public readonly float Width, Height, Spacing;
    readonly (int a, int b, float len, float k)[] _cons;

    public int Grabbed { get; private set; } = -1;
    Vector3 _grabTarget;
    public bool Settled { get; private set; } = true;

    public float Gravity = 2600;
    public int Iterations = 14;
    /// <summary>Rug thickness: layers of a fold keep at least this far apart (no z-fighting, no passing through).</summary>
    public float Thickness;
    public bool SelfCollision = true;

    public Cloth(float width, float height, Vector2 origin, int nx = 33, int ny = 21)
    {
        NX = nx; NY = ny; Width = width; Height = height; Origin = origin;
        Spacing = width / (nx - 1);
        Thickness = MathF.Max(3f, Spacing * 0.28f);
        P = new Vector3[nx * ny]; Prev = new Vector3[nx * ny]; _restLocal = new Vector2[nx * ny];
        for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++)
            {
                var l = new Vector2(i * width / (nx - 1), j * height / (ny - 1));
                _restLocal[Idx(i, j)] = l;
                P[Idx(i, j)] = Prev[Idx(i, j)] = new Vector3(origin + l, 0);
            }
        var cons = new List<(int, int, float, float)>();
        void Add(int i0, int j0, int i1, int j1, float k)
        {
            if (i0 < 0 || j0 < 0 || i0 >= nx || j0 >= ny || i1 < 0 || j1 < 0 || i1 >= nx || j1 >= ny) return;
            int a = Idx(i0, j0), b = Idx(i1, j1);
            cons.Add((a, b, Vector2.Distance(_restLocal[a], _restLocal[b]), k));
        }
        for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++)
            {
                Add(i, j, i + 1, j, 1f); Add(i, j, i, j + 1, 1f);           // structural
                Add(i, j, i + 1, j + 1, 0.6f); Add(i + 1, j, i, j + 1, 0.6f); // shear
                Add(i, j, i + 2, j, 0.12f); Add(i, j, i, j + 2, 0.12f);     // bending (soft: rugs fold)
            }
        _cons = cons.ToArray();
    }

    public int Idx(int i, int j) => j * NX + i;
    public Vector2 RestLocal(int k) => _restLocal[k];
    public Vector3 RestWorld(int k) => new(Origin + _restLocal[k], 0);

    public static Vector2 ToUv(int i, int j, int nx, int ny) => new(i / (float)(nx - 1), j / (float)(ny - 1));

    /// <summary>Nearest node to a world xy point.</summary>
    public int Nearest(Vector2 p)
    {
        int best = 0; float bd = float.MaxValue;
        for (int k = 0; k < P.Length; k++)
        {
            float d = Vector2.DistanceSquared(new Vector2(P[k].X, P[k].Y), p) - P[k].Z * 0.01f;
            if (d < bd) { bd = d; best = k; }
        }
        return best;
    }

    public void Grab(int node, Vector3 target)
    {
        Grabbed = node; _grabTarget = target; Settled = false; _settleT = 0; _calm = 0;
    }

    public void MoveGrab(Vector3 target) => _grabTarget = target;

    /// <summary>Lets go of the rug. There is no restoring force: it drops, grips the floor and stays as left.</summary>
    public void Release()
    {
        if (Grabbed < 0) return;
        Grabbed = -1;
        _settleT = 0; _calm = 0; Settled = false;
        // re-anchor the logical position on the part of the rug still lying on the floor (for clamping/saving)
        var dx = new List<float>(); var dy = new List<float>();
        for (int k = 0; k < P.Length; k++)
            if (P[k].Z < 1.5f) { dx.Add(P[k].X - Origin.X - _restLocal[k].X); dy.Add(P[k].Y - Origin.Y - _restLocal[k].Y); }
        if (dx.Count > P.Length / 3)
        {
            dx.Sort(); dy.Sort();
            Origin += new Vector2(dx[dx.Count / 2], dy[dy.Count / 2]);
        }
    }

    /// <summary>Rigidly translates the rug (dragging from the middle). Keeps any folds.</summary>
    public void Translate(Vector2 d)
    {
        Origin += d;
        var d3 = new Vector3(d, 0);
        for (int k = 0; k < P.Length; k++) { P[k] += d3; Prev[k] += d3; }
    }

    public void SetOrigin(Vector2 o) => Translate(o - Origin);

    public void SnapFlat()
    {
        for (int k = 0; k < P.Length; k++) P[k] = Prev[k] = RestWorld(k);
        Settled = true; Grabbed = -1;
    }

    /// <summary>Node positions relative to Origin, in rug widths (x,y,z per node). Used to persist folds.</summary>
    public float[] ExportShape()
    {
        var r = new float[P.Length * 3];
        for (int k = 0; k < P.Length; k++)
        {
            r[3 * k] = (P[k].X - Origin.X) / Width; r[3 * k + 1] = (P[k].Y - Origin.Y) / Width; r[3 * k + 2] = P[k].Z / Width;
        }
        return r;
    }

    public bool ImportShape(float[]? s)
    {
        if (s == null || s.Length != P.Length * 3) return false;
        foreach (var v in s) if (!float.IsFinite(v) || MathF.Abs(v) > 4) return false;
        for (int k = 0; k < P.Length; k++)
            P[k] = Prev[k] = new Vector3(Origin.X + s[3 * k] * Width, Origin.Y + s[3 * k + 1] * Width, MathF.Max(0, s[3 * k + 2] * Width));
        Settled = false; _settleT = 0; _calm = 0;   // let it drop/settle once, then it freezes
        return true;
    }

    public bool IsFlat
    {
        get { for (int k = 0; k < P.Length; k++) if (Vector3.DistanceSquared(P[k], RestWorld(k)) > 1f) return false; return true; }
    }

    float _settleT; int _calm;

    public void Step(float dt)
    {
        if (Settled) return;
        dt = MathF.Min(dt, 1 / 30f);
        int sub = 3;
        float h = dt / sub;
        var before = (Vector3[])P.Clone();
        for (int s = 0; s < sub; s++) SubStep(h);
        if (Grabbed >= 0) return;

        _settleT += dt;
        float maxV = 0;
        for (int k = 0; k < P.Length; k++) maxV = MathF.Max(maxV, Vector3.Distance(P[k], before[k]));
        _calm = maxV < 0.08f ? _calm + 1 : 0;
        if (_calm >= 8 || _settleT > 2.5f)
        {
            // freeze exactly where it lies (sleep); nothing pulls it back to flat
            for (int k = 0; k < P.Length; k++) { if (P[k].Z < 0.5f) P[k].Z = 0; Prev[k] = P[k]; }
            Settled = true;
        }
    }

    void SubStep(float h)
    {
        bool held = Grabbed >= 0;
        float damping = held ? 0.985f : 0.93f;   // after release: heavy rug, dies down fast
        for (int k = 0; k < P.Length; k++)
        {
            var p = P[k];
            var v = (p - Prev[k]) * damping;
            var acc = new Vector3(0, 0, -Gravity);
            Prev[k] = p;
            P[k] = p + v + acc * h * h;
        }
        if (held) P[Grabbed] = _grabTarget;

        for (int it = 0; it < Iterations; it++)
        {
            if (SelfCollision && (it == Iterations / 2)) Collide();
            foreach (var (a, b, len, kk) in _cons)
            {
                // bending springs (flat rest length) only give the rug body while it is being held;
                // once released they would unfold it, so they are off
                if (!held && kk < 0.5f) continue;
                var d = P[b] - P[a];
                float l = d.Length();
                if (l < 1e-5f) continue;
                float diff = (l - len) / l * 0.5f * kk;
                var corr = d * diff;
                bool pa = a == Grabbed, pb = b == Grabbed;
                if (pa && pb) continue;
                if (pa) P[b] -= corr * 2;
                else if (pb) P[a] += corr * 2;
                else { P[a] += corr; P[b] -= corr; }
            }
        }
        if (SelfCollision) Collide();

        // desk collision + friction: the rug grips the floor
        float mu = held ? 0.75f : 0.95f;
        for (int k = 0; k < P.Length; k++)
        {
            if (k == Grabbed) continue;
            if (P[k].Z < 0)
            {
                P[k].Z = 0;
                Prev[k].X += (P[k].X - Prev[k].X) * mu;
                Prev[k].Y += (P[k].Y - Prev[k].Y) * mu;
                Prev[k].Z = 0;
            }
        }
    }

    // ---------------------------------------------------------------- self-collision
    readonly Dictionary<long, List<int>> _hash = new();
    readonly Stack<List<int>> _pool = new();
    bool[] _flipped = Array.Empty<bool>();

    /// <summary>
    /// Cloth-cloth contact between layers. Nodes that are close in the desk plane but not grid neighbours are
    /// kept at least <see cref="Thickness"/> apart in height, and their stacking order from the previous step is
    /// preserved, so a flap can never pass through the layer under it. Corrections are inelastic.
    /// </summary>
    public void Collide()
    {
        int n = P.Length;
        float R = Spacing * 1.1f, R2 = R * R, T = Thickness;
        foreach (var l in _hash.Values) { l.Clear(); _pool.Push(l); }
        _hash.Clear();
        static long Key(int cx, int cy) => ((long)cx << 32) ^ (uint)cy;
        for (int k = 0; k < n; k++)
        {
            int cx = (int)MathF.Floor(P[k].X / R), cy = (int)MathF.Floor(P[k].Y / R);
            long key = Key(cx, cy);
            if (!_hash.TryGetValue(key, out var list)) _hash[key] = list = _pool.Count > 0 ? _pool.Pop() : new List<int>(8);
            list.Add(k);
        }
        if (_flipped.Length != n) _flipped = new bool[n];
        for (int j = 0; j < NY; j++)
            for (int i = 0; i < NX; i++)
            {
                var dx = P[Idx(Math.Min(i + 1, NX - 1), j)] - P[Idx(Math.Max(i - 1, 0), j)];
                var dy = P[Idx(i, Math.Min(j + 1, NY - 1))] - P[Idx(i, Math.Max(j - 1, 0))];
                _flipped[Idx(i, j)] = dx.X * dy.Y - dx.Y * dy.X < 0;
            }
        for (int a = 0; a < n; a++)
        {
            int ia = a % NX, ja = a / NX;
            int cx = (int)MathF.Floor(P[a].X / R), cy = (int)MathF.Floor(P[a].Y / R);
            for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    if (!_hash.TryGetValue(Key(cx + ox, cy + oy), out var list)) continue;
                    foreach (int b in list)
                    {
                        if (b <= a) continue;
                        int ib = b % NX, jb = b / NX;
                        if (Math.Abs(ia - ib) <= 2 && Math.Abs(ja - jb) <= 2) continue;   // same sheet, nearby: handled by springs
                        float ddx = P[b].X - P[a].X, ddy = P[b].Y - P[a].Y;
                        float d2 = ddx * ddx + ddy * ddy;
                        if (d2 >= R2) continue;
                        float need = T * MathF.Min(1, 2 * (1 - MathF.Sqrt(d2) / R));
                        // who is on top? keep last step's order; on a tie the flipped (folded-over) sheet is the upper one
                        float prevDz = Prev[b].Z - Prev[a].Z;
                        bool bUp;
                        if (MathF.Abs(prevDz) > 0.01f) bUp = prevDz > 0;
                        else if (_flipped[a] != _flipped[b]) bUp = _flipped[b];
                        else if (MathF.Abs(P[b].Z - P[a].Z) > 0.01f) bUp = P[b].Z > P[a].Z;
                        else bUp = b > a;
                        int up = bUp ? b : a, lo = bUp ? a : b;
                        float gap = P[up].Z - P[lo].Z;
                        if (gap >= need) continue;
                        float corr = need - gap;
                        bool upFixed = up == Grabbed, loFixed = lo == Grabbed || P[lo].Z <= 0.001f;
                        if (upFixed && loFixed) continue;
                        if (upFixed) { P[lo].Z = MathF.Max(0, P[lo].Z - corr); }
                        else if (loFixed) { P[up].Z += corr; }
                        else
                        {
                            float down = MathF.Min(corr * 0.5f, P[lo].Z);
                            P[lo].Z -= down; P[up].Z += corr - down;
                        }
                        // inelastic: kill the vertical velocity of the pair
                        if (up != Grabbed) Prev[up].Z = P[up].Z;
                        if (lo != Grabbed) Prev[lo].Z = P[lo].Z;
                    }
                }
        }
    }

    /// <summary>Smallest vertical gap between overlapping non-neighbour nodes (test/diagnostic helper).</summary>
    public float MinLayerGap(float xyRadiusFactor = 0.5f)
    {
        float best = float.MaxValue, R = Spacing * xyRadiusFactor;
        for (int a = 0; a < P.Length; a++)
            for (int b = a + 1; b < P.Length; b++)
            {
                if (Math.Abs(a % NX - b % NX) <= 2 && Math.Abs(a / NX - b / NX) <= 2) continue;
                float dx = P[b].X - P[a].X, dy = P[b].Y - P[a].Y;
                if (dx * dx + dy * dy >= R * R) continue;
                best = MathF.Min(best, MathF.Abs(P[b].Z - P[a].Z));
            }
        return best;
    }

    /// <summary>World-space bounding box of the cloth including lifted parts.</summary>
    public (float minX, float minY, float maxX, float maxY, float maxZ) Bounds()
    {
        float a = float.MaxValue, b = float.MaxValue, c = float.MinValue, d = float.MinValue, z = 0;
        foreach (var p in P) { a = MathF.Min(a, p.X); b = MathF.Min(b, p.Y); c = MathF.Max(c, p.X); d = MathF.Max(d, p.Y); z = MathF.Max(z, p.Z); }
        return (a, b, c, d, z);
    }

    /// <summary>Signed area of each quad's projection, &lt;0 means its back faces the viewer.</summary>
    public int BackFacingQuads()
    {
        int n = 0;
        for (int j = 0; j + 1 < NY; j++)
            for (int i = 0; i + 1 < NX; i++)
            {
                var a = P[Idx(i, j)]; var b = P[Idx(i + 1, j)]; var c = P[Idx(i, j + 1)];
                float cross = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
                if (cross < 0) n++;
            }
        return n;
    }
}
