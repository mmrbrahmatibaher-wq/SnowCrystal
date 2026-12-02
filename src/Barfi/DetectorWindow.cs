using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Barfi.Core.Fun;
using Barfi.Core.Gfx;
using static Barfi.Native;

namespace Barfi;

/// <summary>
/// Treasure detector: a small click-through window that follows the mouse over the desktop and clicks like a
/// Geiger counter, faster as it nears an icon whose name (or, optionally, small text file contents) matches.
/// Over a match it beeps loudly and outlines the icon in red. Read-only: it only looks at names/positions.
/// </summary>
internal sealed class DetectorWindow : LayeredWindow
{
    readonly string _query;
    readonly bool _contents;
    readonly float _scale;
    readonly int _size;
    List<IconInfo> _icons = new();
    readonly ConcurrentDictionary<string, bool> _contentHits = new(StringComparer.OrdinalIgnoreCase);
    double _lastRefresh = -10, _clock, _nextBeep, _lastFound = -10;
    float _ring;
    bool _wasVisible;
    IconInfo? _hover;
    public event Action? Stopped;

    public DetectorWindow(string query, bool contents, float scale)
        : base(new IntRect(0, 0, (int)(400 * scale), (int)(400 * scale)), topmost: true, clickThrough: true)
    {
        _query = query; _contents = contents; _scale = scale; _size = (int)(400 * scale);
        Log.Write($"detector: start ({(contents ? "names + contents" : "names")})");
    }

    public int MatchCount => _icons.Count(IsMatch);

    bool IsMatch(IconInfo i) =>
        Treasure.NameMatches(i.Name, _query) || (_contents && i.Path != null && _contentHits.TryGetValue(i.Path, out bool hit) && hit);

    void Refresh()
    {
        try { _icons = DesktopIcons.Enumerate(images: false, _scale); }
        catch (Exception e) { Log.Write("detector icons: " + e.Message); }
        if (!_contents) return;
        var todo = _icons.Where(i => i.Path != null && !_contentHits.ContainsKey(i.Path)).Select(i => i.Path!).ToList();
        if (todo.Count == 0) return;
        foreach (var p in todo) _contentHits[p] = false;
        Task.Run(() => { foreach (var p in todo) _contentHits[p] = Treasure.ContentMatches(p, _query); });
    }

    static bool OverDesktop(POINT p)
    {
        var h = WindowFromPoint(p);
        if (h == IntPtr.Zero) return false;
        var root = GetAncestor(h, GA_ROOT);
        string cls = ClassName(root);
        if (cls is "Progman" or "WorkerW") return true;
        GetWindowThreadProcessId(root, out uint pid);
        return pid == (uint)Environment.ProcessId && (ExStyle(root) & WS_EX_LAYERED) != 0;   // our rug / closet / overlays
    }

    public void Step(float dt)
    {
        _clock += dt;
        if (_clock - _lastRefresh > 2.5) { _lastRefresh = _clock; Refresh(); }
        GetCursorPos(out var p);
        bool over = OverDesktop(p);
        if (over && (GetAsyncKeyState((int)VK_ESCAPE) & 0x8000) != 0) { Stopped?.Invoke(); return; }

        // nearest matching icon (distance to its cell, 0 inside)
        float best = float.MaxValue; _hover = null;
        foreach (var i in _icons)
        {
            if (!IsMatch(i)) continue;
            float dx = Math.Max(Math.Max(i.Rect.Left - p.X, p.X - i.Rect.Right), 0);
            float dy = Math.Max(Math.Max(i.Rect.Top - p.Y, p.Y - i.Rect.Bottom), 0);
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (d < best) best = d;
            if (d <= 0) _hover = i;
        }
        _ring = MathF.Max(0, _ring - dt * 2.5f);
        if (over)
        {
            if (_hover != null)
            {
                if (_clock - _lastFound > 0.75) { _lastFound = _clock; Sound.Play(Sound.Fx.Found); _ring = 1; }
            }
            else
            {
                float iv = Treasure.BeepInterval(best, _scale);
                if (iv > 0 && _clock >= _nextBeep) { _nextBeep = _clock + iv; Sound.Play(Sound.Fx.Click); _ring = MathF.Max(_ring, 0.6f); }
                else if (iv <= 0) _nextBeep = _clock;
            }
        }

        if (!over && !_wasVisible) return;
        MoveTo(p.X - _size / 2, p.Y - _size / 2);
        var s = Surface;
        s.Clear();
        if (over)
        {
            var art = FunArt.For(_scale);
            float cx = _size / 2f, cy = _size / 2f;
            float near = best == float.MaxValue ? 0 : Math.Clamp(1 - best / (520 * _scale), 0, 1);
            // other matches nearby: thin red outlines
            foreach (var i in _icons)
            {
                if (!IsMatch(i) || i == _hover) continue;
                float lx = i.Rect.Left - Bounds.X, ly = i.Rect.Top - Bounds.Y;
                if (lx > _size || ly > _size || lx + i.Rect.Width < 0 || ly + i.Rect.Height < 0) continue;
                s.RoundRectOutline(lx, ly, i.Rect.Width, i.Rect.Height, 8 * _scale, 1.5f * _scale, Px.Premul(0.95f, 0.15f, 0.15f, 0.45f));
            }
            if (_hover != null)
            {
                float lx = _hover.Rect.Left - Bounds.X, ly = _hover.Rect.Top - Bounds.Y;
                float pulse = 0.75f + 0.25f * MathF.Sin((float)_clock * 12);
                s.RoundRectOutline(lx - 3 * _scale, ly - 3 * _scale, _hover.Rect.Width + 6 * _scale, _hover.Rect.Height + 6 * _scale, 10 * _scale, 3.5f * _scale, Px.Premul(1f, 0.08f, 0.08f, pulse));
                s.RoundRectOutline(lx - 6 * _scale, ly - 6 * _scale, _hover.Rect.Width + 12 * _scale, _hover.Rect.Height + 12 * _scale, 13 * _scale, 2 * _scale, Px.Premul(1f, 0.2f, 0.2f, 0.35f * pulse));
            }
            // signal ring around the coil
            if (_ring > 0)
            {
                float r = (1 - _ring) * 70 * _scale + 22 * _scale;
                var col = _hover != null ? Px.Premul(1f, 0.2f, 0.15f, _ring * 0.8f) : Px.Premul(0.4f, 1f, 0.5f, _ring * 0.6f);
                s.RoundRectOutline(cx - r, cy - r * 0.7f, r * 2, r * 1.4f, r * 0.7f, 2 * _scale, col);
            }
            var off = art.DetectorCoil;
            s.DrawSprite(art.Detector, cx - off.X, cy - off.Y);
            // signal LED on the control box
            float lxs = cx - off.X - art.Detector.W / 2f + 82 * _scale, lys = cy - off.Y - art.Detector.H / 2f + 72 * _scale;
            var led = _hover != null ? (1f, 0.15f, 0.1f) : (0.2f + 0.8f * near, 0.9f - 0.3f * near, 0.25f);
            s.DrawSprite(art.Sparkle, lxs, lys, 0.6f + 0.4f * near);
            s.FillRect((int)(lxs - 2 * _scale), (int)(lys - 2 * _scale), (int)(4 * _scale), (int)(4 * _scale), Px.Premul(led.Item1, led.Item2, led.Item3, 1));
        }
        Present();
        _wasVisible = over;
    }
}

/// <summary>"What are you looking for?" prompt for the treasure detector.</summary>
internal sealed class DetectorPrompt : Window
{
    readonly TextBox _box;
    readonly CheckBox _contents;
    public string Query => _box.Text.Trim();
    public bool SearchContents => _contents.IsChecked == true;

    public DetectorPrompt(string last, bool contents)
    {
        Title = "Treasure detector"; Width = 420; SizeToContent = SizeToContent.Height; ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen; Topmost = true; ShowInTaskbar = true;
        Background = new SolidColorBrush(Color.FromRgb(0x14, 0x1B, 0x33));
        var stack = new StackPanel { Margin = new Thickness(22) };
        stack.Children.Add(new TextBlock { Text = "What are you looking for?", Foreground = Brushes.White, FontSize = 18, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6) });
        stack.Children.Add(new TextBlock
        {
            Text = "Move the detector over your desktop. It clicks faster as you get closer to a matching file or folder, and beeps with a red outline when you are on it.",
            Foreground = new SolidColorBrush(Color.FromRgb(0xB8, 0xC4, 0xE0)), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12),
        });
        _box = new TextBox { Text = last, FontSize = 16, Padding = new Thickness(8, 6, 8, 6) };
        stack.Children.Add(_box);
        _contents = new CheckBox
        {
            Content = "Also look inside small text files (read-only)", IsChecked = contents, Foreground = Brushes.White, Margin = new Thickness(0, 12, 0, 0),
        };
        stack.Children.Add(_contents);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
        var cancel = new Button { Content = "Cancel", Width = 90, Height = 32, IsCancel = true, Margin = new Thickness(0, 0, 10, 0) };
        var ok = new Button { Content = "Start detecting", Width = 130, Height = 32, IsDefault = true };
        ok.Click += (_, _) => { if (Query.Length > 0) DialogResult = true; else _box.Focus(); };
        buttons.Children.Add(cancel); buttons.Children.Add(ok);
        stack.Children.Add(buttons);
        Content = stack;
        Loaded += (_, _) => { _box.Focus(); _box.SelectAll(); };
    }
}
