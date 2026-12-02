using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Barfi;

/// <summary>Vinyl player: cover on the left, spinning record behind it, timeline and round buttons below.
/// Panel and record colours follow the dominant colour of the album cover.</summary>
public partial class MusicWindow : Window
{
    readonly App _app;
    readonly DispatcherTimer _tick = new() { Interval = TimeSpan.FromMilliseconds(200) };
    bool _spinning, _userSeek, _setting;
    string? _paintedCover;
    static readonly Dictionary<string, (Color panel, Color disc)> Colors = new();
    static readonly Geometry PlayGeo = Geometry.Parse("M0,0 L14,8 L0,16 Z");
    static readonly Geometry PauseGeo = Geometry.Parse("M0,0 H5 V16 H0 Z M9,0 H14 V16 H9 Z");

    internal MusicWindow(App app)
    {
        _app = app;
        InitializeComponent();
        PrevBtn.Click += (_, _) => Music.Prev();
        NextBtn.Click += (_, _) => Music.Next();
        PlayBtn.Click += (_, _) => Music.Toggle();
        // click anywhere on the timeline jumps there; dragging seeks live
        Seek.PreviewMouseLeftButtonDown += (_, _) => _userSeek = true;
        Seek.PreviewMouseLeftButtonUp += (_, _) => { Music.SeekRatio(Seek.Value); _userSeek = false; };
        Seek.LostMouseCapture += (_, _) => { if (_userSeek && System.Windows.Input.Mouse.LeftButton == System.Windows.Input.MouseButtonState.Released) _userSeek = false; };
        Seek.ValueChanged += (_, e) => { if (_userSeek && !_setting) { Music.SeekRatio(e.NewValue); ShowTime(); } };
        Music.Changed += OnChanged;
        _tick.Tick += (_, _) =>
        {
            Music.Poll();
            if (!_userSeek && Music.Duration.TotalSeconds > 0)
            {
                _setting = true;
                Seek.Value = Math.Clamp(Music.Position.TotalSeconds / Music.Duration.TotalSeconds, 0, 1);
                _setting = false;
            }
            ShowTime();
        };
        _tick.Start();
        Paint();
    }

    void OnChanged() => Dispatcher.BeginInvoke(new Action(Paint));

    protected override void OnClosing(CancelEventArgs e)
    {
        Music.Changed -= OnChanged;
        _tick.Stop();
        base.OnClosing(e);
    }

    static string Fmt(TimeSpan t) => $"{(int)t.TotalMinutes}:{t.Seconds:00}";

    void ShowTime()
    {
        var pos = _userSeek ? TimeSpan.FromSeconds(Seek.Value * Music.Duration.TotalSeconds) : Music.Position;
        TimeText.Text = $"{Fmt(pos)} / {Fmt(Music.Duration)}";
    }

    void Paint()
    {
        var t = Music.Current;
        SongTitle.Text = t.Title;
        SongArtist.Text = t.Artist;
        if (_paintedCover != t.Cover)
        {
            _paintedCover = t.Cover;
            try
            {
                var img = new BitmapImage(new Uri("pack://application:,,,/Assets/Music/" + t.Cover));
                CoverBrush.ImageSource = img;
                LabelBrush.ImageSource = img;
                if (!Colors.TryGetValue(t.Cover, out var c)) Colors[t.Cover] = c = Dominant(img);
                ApplyColors(c.panel, c.disc);
            }
            catch (Exception e)
            {
                Log.Write("cover: " + e.Message);
                // fallback colours if the cover can't be decoded
                if (t.Cover.Contains("all-i-want")) ApplyColors(Color.FromRgb(58, 24, 32), Color.FromRgb(200, 30, 40));
                else ApplyColors(Color.FromRgb(12, 12, 14), Color.FromRgb(22, 22, 24));
            }
        }
        PlayIcon.Data = Music.ShowsPlaying ? PauseGeo : PlayGeo;
        PlayIcon.Margin = Music.ShowsPlaying ? new Thickness(0) : new Thickness(3, 0, 0, 0);
        SetSpin(Music.ShowsPlaying);
        ShowTime();
    }

    void ApplyColors(Color panel, Color disc)
    {
        Panel.Background = new SolidColorBrush(panel);
        Color Mul(Color c, double k) => Color.FromRgb((byte)Math.Clamp(c.R * k, 0, 255), (byte)Math.Clamp(c.G * k, 0, 255), (byte)Math.Clamp(c.B * k, 0, 255));
        var rb = new RadialGradientBrush { GradientOrigin = new Point(0.42, 0.38) };
        rb.GradientStops.Add(new GradientStop(Mul(disc, 1.18), 0));
        rb.GradientStops.Add(new GradientStop(disc, 0.6));
        rb.GradientStops.Add(new GradientStop(Mul(disc, 0.55), 1));
        DiscBase.Fill = rb;
        Grooves.Children.Clear();
        for (int i = 0; i < 17; i++)
        {
            double d = 136 + i * 11;
            Grooves.Children.Add(new Ellipse
            {
                Width = d, Height = d, StrokeThickness = 0.9,
                Stroke = new SolidColorBrush(i % 2 == 0 ? Color.FromArgb(34, 255, 255, 255) : Color.FromArgb(46, 0, 0, 0)),
            });
        }
        Grooves.Children.Add(new Ellipse { Width = 324, Height = 324, StrokeThickness = 3, Stroke = new SolidColorBrush(Mul(disc, 0.45)) });
    }

    /// <summary>Saturation-weighted average colour of the cover. Greyscale covers give a black record.</summary>
    static (Color panel, Color disc) Dominant(BitmapSource src)
    {
        var b = new FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0);
        int w = b.PixelWidth, h = b.PixelHeight;
        var px = new byte[w * h * 4];
        b.CopyPixels(px, w * 4, 0);
        double sr = 0, sg = 0, sb = 0, sw = 0; int n = 0;
        for (int i = 0; i + 3 < px.Length; i += 16)
        {
            double B = px[i] / 255.0, G = px[i + 1] / 255.0, R = px[i + 2] / 255.0;
            double mx = Math.Max(R, Math.Max(G, B)), mn = Math.Min(R, Math.Min(G, B));
            double s = mx <= 0 ? 0 : (mx - mn) / mx;
            double wt = s * s * mx;
            sr += R * wt; sg += G * wt; sb += B * wt; sw += wt; n++;
        }
        if (n == 0 || sw / n < 0.02) return (Color.FromRgb(12, 12, 14), Color.FromRgb(22, 22, 24));
        var disc = Color.FromRgb((byte)(sr / sw * 255), (byte)(sg / sw * 255), (byte)(sb / sw * 255));
        var panel = Color.FromRgb((byte)(disc.R * 0.22 + 14), (byte)(disc.G * 0.22 + 12), (byte)(disc.B * 0.22 + 16));
        return (panel, disc);
    }

    void SetSpin(bool on)
    {
        if (on == _spinning) return;
        _spinning = on;
        double a = DiscRot.Angle % 360;
        DiscRot.BeginAnimation(RotateTransform.AngleProperty, null);
        DiscRot.Angle = a;
        if (on)
            DiscRot.BeginAnimation(RotateTransform.AngleProperty,
                new DoubleAnimation(a, a + 360, TimeSpan.FromSeconds(1.8)) { RepeatBehavior = RepeatBehavior.Forever });
        ArmRot.BeginAnimation(RotateTransform.AngleProperty,
            new DoubleAnimation(on ? 0 : -24, TimeSpan.FromSeconds(0.6)) { EasingFunction = new QuadraticEase(), FillBehavior = FillBehavior.HoldEnd });
    }
}
