using Barfi.Core.Gfx;

namespace Barfi.Core.Weather;

/// <summary>A horizontal surface snow can land on: the top edge of a window, the taskbar or the bottom of the screen.
/// Coordinates are monitor-local physical pixels.</summary>
public sealed class Ledge
{
    public long Id;
    public int Left, Right, Top;
    public bool IsGround;
    /// <summary>Unoccluded x-ranges [a,b) of the edge.</summary>
    public List<(int a, int b)> Visible = new();

    public bool IsVisibleAt(float x)
    {
        foreach (var (a, b) in Visible) if (x >= a && x < b) return true;
        return false;
    }
}

/// <summary>A top-level window as seen by the tracker. Z-order is given by list order (topmost first).</summary>
public readonly record struct WinRect(long Id, int Left, int Top, int Right, int Bottom, bool IsTaskbar = false, bool CanHoldSnow = true)
{
    public int Width => Right - Left;
    public int Height => Bottom - Top;
}

public static class LedgeBuilder
{
    /// <summary>Subtracts intervals from [a,b). Result is sorted and non-overlapping.</summary>
    public static List<(int a, int b)> Subtract(int a, int b, IEnumerable<(int a, int b)> holes)
    {
        var res = new List<(int a, int b)>();
        if (b <= a) return res;
        var hs = holes.Where(h => h.b > a && h.a < b).OrderBy(h => h.a).ToList();
        int cur = a;
        foreach (var (ha, hb) in hs)
        {
            if (ha > cur) res.Add((cur, Math.Min(ha, b)));
            cur = Math.Max(cur, hb);
            if (cur >= b) break;
        }
        if (cur < b) res.Add((cur, b));
        return res;
    }

    /// <summary>
    /// Builds the ledges for one monitor. <paramref name="windows"/> must be in z-order, topmost first, in virtual-screen coordinates.
    /// A window edge is visible where no window above it covers the row just above the edge.
    /// </summary>
    public static List<Ledge> Build(IReadOnlyList<WinRect> windows, IntRect monitor, bool includeWindows, long groundId = -1, int minWidth = 60)
    {
        var res = new List<Ledge>();
        int monL = monitor.X, monT = monitor.Y, monR = monitor.Right, monB = monitor.Bottom;

        // ground: top of a bottom taskbar on this monitor, else the screen bottom
        int groundY = monB;
        foreach (var w in windows)
        {
            if (!w.IsTaskbar) continue;
            bool onThis = w.Left < monR && w.Right > monL && w.Bottom >= monB - 2 && w.Top < monB && w.Top > monT + monitor.H / 2;
            if (onThis && w.Width >= monitor.W / 2) { groundY = Math.Min(groundY, Math.Max(w.Top, monT)); }
        }
        res.Add(new Ledge { Id = groundId, Left = 0, Right = monitor.W, Top = groundY - monT, IsGround = true, Visible = { (0, monitor.W) } });
        if (!includeWindows) return res;

        for (int i = 0; i < windows.Count; i++)
        {
            var w = windows[i];
            if (w.IsTaskbar || !w.CanHoldSnow) continue;
            if (w.Width < minWidth || w.Height < 30) continue;
            int y = w.Top;
            if (y <= monT + 4 || y >= groundY - 8) continue;          // maximised windows / off-screen / at the bottom
            if (w.Right <= monL || w.Left >= monR) continue;
            int a = Math.Max(w.Left, monL), b = Math.Min(w.Right, monR);
            var holes = new List<(int, int)>();
            for (int j = 0; j < i; j++)
            {
                var o = windows[j];
                // a window above covers the edge row (look a few pixels above the edge so drifts are hidden too)
                if (o.Top <= y - 2 && o.Bottom > y - 2 && o.Right > a && o.Left < b) holes.Add((o.Left, o.Right));
            }
            var vis = Subtract(a, b, holes);
            if (vis.Count == 0) continue;
            var l = new Ledge { Id = w.Id, Left = w.Left - monL, Right = w.Right - monL, Top = y - monT, IsGround = false };
            foreach (var (va, vb) in vis) if (vb - va >= 4) l.Visible.Add((va - monL, vb - monL));
            if (l.Visible.Count > 0) res.Add(l);
        }
        return res;
    }
}
