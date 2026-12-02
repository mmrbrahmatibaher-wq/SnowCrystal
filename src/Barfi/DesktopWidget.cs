using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Barfi;

/// <summary>
/// Snow Crystal's own desktop widget: Christmas countdown, a little snowman, a mini music control and quick buttons.
/// Borderless and draggable; it lives on the desktop (kept at the bottom of the z-order, never over other apps).
/// </summary>
sealed class DesktopWidget : Window
{
    readonly App _app;
    readonly TextBlock _days, _daysLabel, _track;
    readonly Path _playIcon;
    readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(30) };
    static readonly Geometry PlayGeo = Geometry.Parse("M0,0 L9,5.5 L0,11 Z");
    static readonly Geometry PauseGeo = Geometry.Parse("M0,0 H3.2 V11 H0 Z M5.8,0 H9 V11 H5.8 Z");
    static readonly Geometry NextGeo = Geometry.Parse("M0,0 L7,5.5 L0,11 Z M7,0 H9.5 V11 H7 Z");
    static readonly Brush Fg = new SolidColorBrush(Color.FromRgb(0xF4, 0xF8, 0xFF));
    static readonly Brush Dim = new SolidColorBrush(Color.FromArgb(0xB0, 0xE0, 0xEA, 0xFF));

    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [StructLayout(LayoutKind.Sequential)] struct WINDOWPOS { public IntPtr hwnd, hwndInsertAfter; public int x, y, cx, cy; public uint flags; }

    public DesktopWidget(App app)
    {
        _app = app;
        Title = "Snow Crystal widget";
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ShowInTaskbar = false; Topmost = false; ResizeMode = ResizeMode.NoResize; ShowActivated = false;
        Width = 268; SizeToContent = SizeToContent.Height;
        FontFamily = new FontFamily("Segoe UI, Tahoma");

        var card = new Border
        {
            CornerRadius = new CornerRadius(18), Padding = new Thickness(14, 12, 14, 12),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x55, 0xFF, 0xFF, 0xFF)), BorderThickness = new Thickness(1),
            Background = new LinearGradientBrush(Color.FromArgb(0xE6, 0x1B, 0x2C, 0x52), Color.FromArgb(0xE6, 0x0E, 0x16, 0x2E), 90),
        };
        var root = new StackPanel();
        card.Child = root;
        Content = card;

        // header: snowman + countdown + close
        var head = new Grid();
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition());
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var man = Snowman(); Grid.SetColumn(man, 0); head.Children.Add(man);
        var txt = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        _days = new TextBlock { FontSize = 34, FontWeight = FontWeights.Bold, Foreground = Fg };
        _daysLabel = new TextBlock { FontSize = 13, Foreground = Dim, TextWrapping = TextWrapping.Wrap };
        txt.Children.Add(_days); txt.Children.Add(_daysLabel);
        Grid.SetColumn(txt, 1); head.Children.Add(txt);
        var close = new Button { Content = new Path { Data = Geometry.Parse("M0,0 L8,8 M8,0 L0,8"), Stroke = Dim, StrokeThickness = 1.6, Width = 8, Height = 8 }, Width = 22, Height = 22, FontSize = 14, Padding = new Thickness(0), VerticalAlignment = VerticalAlignment.Top, ToolTip = "Hide widget" };
        Style(close, transparent: true);
        close.Click += (_, _) => Safe(() => _app.Update(s => s.WidgetOn = false));
        Grid.SetColumn(close, 2); head.Children.Add(close);
        root.Children.Add(head);

        // music row
        var music = new Grid { Margin = new Thickness(0, 10, 0, 0) };
        music.ColumnDefinitions.Add(new ColumnDefinition());
        music.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        music.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _track = new TextBlock { Foreground = Fg, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Cursor = Cursors.Hand, ToolTip = "Open the music player" };
        _track.MouseLeftButtonUp += (_, e) => { e.Handled = true; Safe(_app.ShowMusic); };
        music.Children.Add(_track);
        _playIcon = new Path { Data = PlayGeo, Fill = Fg, Width = 10, Height = 11, Stretch = Stretch.Fill };
        var play = new Button { Content = _playIcon, Width = 30, Height = 30, Margin = new Thickness(6, 0, 0, 0), ToolTip = "Play / pause" };
        Style(play, round: true);
        play.Click += (_, _) => Safe(Music.Toggle);
        Grid.SetColumn(play, 1); music.Children.Add(play);
        var next = new Button { Content = new Path { Data = NextGeo, Fill = Fg, Width = 10, Height = 11, Stretch = Stretch.Fill }, Width = 30, Height = 30, Margin = new Thickness(6, 0, 0, 0), ToolTip = "Next song" };
        Style(next, round: true);
        next.Click += (_, _) => Safe(Music.Next);
        Grid.SetColumn(next, 2); music.Children.Add(next);
        root.Children.Add(music);

        // quick buttons
        var quick = new UniformGrid3();
        quick.Add(QuickButton("Call Santa", () => { _app.Engine.CallSanta(); _app.Wake(); }));
        quick.Add(QuickButton("Snowplow", () => _app.Engine.SendPlow()));
        quick.Add(QuickButton("Add tree", () => _app.Engine.AddTree()));
        root.Children.Add(quick.Panel);

        MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) try { DragMove(); } catch { } };
        LocationChanged += (_, _) => { _app.Settings.WidgetX = Left; _app.Settings.WidgetY = Top; _app.SaveSoon(); };
        Music.Changed += OnMusic;
        Closed += (_, _) => { Music.Changed -= OnMusic; _clock.Stop(); };
        _clock.Tick += (_, _) => Paint();
        _clock.Start();
        SourceInitialized += (_, _) =>
        {
            var src = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
            src?.AddHook(WndProc);
            // tool window: no Alt+Tab entry
            var h = new WindowInteropHelper(this).Handle;
            int ex = GetWindowLong(h, -20); SetWindowLong(h, -20, ex | 0x80 /* TOOLWINDOW */);
            SendToBottom();
        };
        Activated += (_, _) => SendToBottom();
        Place();
        Paint();
    }

    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int i, int v);

    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string? cls, string? title);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);

    /// <summary>The window that draws the desktop icons (Progman, or the WorkerW holding SHELLDLL_DefView). Zero if none is visible.</summary>
    static IntPtr DesktopWindow()
    {
        IntPtr found = IntPtr.Zero;
        try
        {
            EnumWindows((h, _) => { if (FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) { found = h; return false; } return true; }, IntPtr.Zero);
        }
        catch { }
        return found != IntPtr.Zero && IsWindowVisible(found) ? found : IntPtr.Zero;
    }

    /// <summary>Where to insert the widget so it sits right above the desktop and below every app window
    /// (HWND_BOTTOM alone would put it under the desktop itself, where it is invisible).</summary>
    IntPtr InsertAfter(IntPtr self)
    {
        var desk = DesktopWindow();
        if (desk == IntPtr.Zero) return IntPtr.Zero;               // no shell desktop: behave like a normal window
        var prev = GetWindow(desk, 3 /* GW_HWNDPREV */);
        if (prev == self) return self;
        return prev == IntPtr.Zero ? IntPtr.Zero : prev;
    }

    void SendToBottom()
    {
        try
        {
            var me = new WindowInteropHelper(this).Handle;
            var after = InsertAfter(me);
            if (after != IntPtr.Zero && after != me) SetWindowPos(me, after, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010 /* NOSIZE|NOMOVE|NOACTIVATE */);
        }
        catch { }
    }

    // keep the widget on the desktop layer: z-order changes are redirected to just above the desktop
    IntPtr WndProc(IntPtr hwnd, int msg, IntPtr w, IntPtr l, ref bool handled)
    {
        if (msg == 0x0046 /* WM_WINDOWPOSCHANGING */)
        {
            var p = Marshal.PtrToStructure<WINDOWPOS>(l);
            if ((p.flags & 0x0004 /* NOZORDER */) == 0)
            {
                var after = InsertAfter(hwnd);
                if (after == hwnd) { p.flags |= 0x0004; Marshal.StructureToPtr(p, l, false); }
                else if (after != IntPtr.Zero) { p.hwndInsertAfter = after; Marshal.StructureToPtr(p, l, false); }
            }
        }
        return IntPtr.Zero;
    }

    void Place()
    {
        var wa = SystemParameters.WorkArea;
        double x = _app.Settings.WidgetX, y = _app.Settings.WidgetY;
        if (x < SystemParameters.VirtualScreenLeft - 50 || y < SystemParameters.VirtualScreenTop - 50 ||
            x > SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 60 || y > SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 60)
        { x = wa.Right - Width - 24; y = wa.Top + 24; }
        Left = x; Top = y;
    }

    void OnMusic() => Dispatcher.BeginInvoke(new Action(Paint));

    public static int DaysToChristmas(DateTime today)
    {
        var xmas = new DateTime(today.Year, 12, 25);
        if (today.Date > xmas) xmas = xmas.AddYears(1);
        return (int)(xmas - today.Date).TotalDays;
    }

    void Paint()
    {
        try
        {
            int d = DaysToChristmas(DateTime.Now);
            if (d == 0) { _days.Text = "Merry"; _daysLabel.Text = "Christmas!"; }
            else { _days.Text = d.ToString(); _daysLabel.Text = d == 1 ? "day until Christmas" : "days until Christmas"; }
            var t = Music.Current;
            _track.Text = (Music.ShowsPlaying ? "Playing: " : "") + t.Title;
            _playIcon.Data = Music.ShowsPlaying ? PauseGeo : PlayGeo;
        }
        catch (Exception e) { Log.Write("widget paint: " + e.Message); }
    }

    static void Safe(Action a) { try { a(); } catch (Exception e) { Log.Write("widget: " + e); } }

    Button QuickButton(string text, Action a)
    {
        var b = new Button { Content = text, Height = 30, Margin = new Thickness(3, 0, 3, 0), FontSize = 12 };
        Style(b);
        b.Click += (_, _) => Safe(a);
        return b;
    }

    static void Style(Button b, bool round = false, bool transparent = false)
    {
        b.Foreground = Fg; b.BorderThickness = new Thickness(0); b.Cursor = Cursors.Hand; b.Focusable = false;
        var normal = transparent ? Brushes.Transparent : new SolidColorBrush(Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF));
        var hover = new SolidColorBrush(Color.FromArgb(0x5A, 0xFF, 0xFF, 0xFF));
        var bd = new FrameworkElementFactory(typeof(Border));
        bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(round ? 15 : 10));
        bd.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        var cp = new FrameworkElementFactory(typeof(ContentPresenter));
        cp.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
        cp.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
        bd.AppendChild(cp);
        b.Template = new ControlTemplate(typeof(Button)) { VisualTree = bd };
        b.Background = normal;
        b.MouseEnter += (_, _) => b.Background = hover;
        b.MouseLeave += (_, _) => b.Background = normal;
    }

    static FrameworkElement Snowman()
    {
        var c = new Canvas { Width = 46, Height = 62 };
        void Ell(double x, double y, double w, double h, Brush f) { var e = new Ellipse { Width = w, Height = h, Fill = f }; Canvas.SetLeft(e, x); Canvas.SetTop(e, y); c.Children.Add(e); }
        var snow = new RadialGradientBrush(Colors.White, Color.FromRgb(0xC9, 0xDA, 0xF2)) { GradientOrigin = new Point(0.35, 0.3) };
        Ell(5, 30, 36, 32, snow);       // body
        Ell(10, 12, 26, 24, snow);      // head
        Ell(17, 21, 3.5, 3.5, Brushes.Black); Ell(26, 21, 3.5, 3.5, Brushes.Black);
        var nose = new Polygon { Points = new PointCollection { new(22, 25), new(32, 27), new(22, 28.5) }, Fill = new SolidColorBrush(Color.FromRgb(0xF2, 0x84, 0x1E)) };
        c.Children.Add(nose);
        var scarf = new Rectangle { Width = 28, Height = 5, RadiusX = 2, RadiusY = 2, Fill = new SolidColorBrush(Color.FromRgb(0xD6, 0x2B, 0x3A)) }; Canvas.SetLeft(scarf, 9); Canvas.SetTop(scarf, 33); c.Children.Add(scarf);
        var hat = new Rectangle { Width = 18, Height = 11, Fill = new SolidColorBrush(Color.FromRgb(0x22, 0x22, 0x2A)) }; Canvas.SetLeft(hat, 14); Canvas.SetTop(hat, 2); c.Children.Add(hat);
        var brim = new Rectangle { Width = 26, Height = 3.5, Fill = new SolidColorBrush(Color.FromRgb(0x22, 0x22, 0x2A)) }; Canvas.SetLeft(brim, 10); Canvas.SetTop(brim, 12); c.Children.Add(brim);
        Ell(20, 40, 3, 3, Brushes.Black); Ell(20, 48, 3, 3, Brushes.Black);
        return c;
    }

    /// <summary>Three equal columns.</summary>
    sealed class UniformGrid3
    {
        public readonly Grid Panel = new() { Margin = new Thickness(-3, 10, -3, 0) };
        int _n;
        public UniformGrid3() { for (int i = 0; i < 3; i++) Panel.ColumnDefinitions.Add(new ColumnDefinition()); }
        public void Add(UIElement e) { Grid.SetColumn(e, _n++); Panel.Children.Add(e); }
    }
}
