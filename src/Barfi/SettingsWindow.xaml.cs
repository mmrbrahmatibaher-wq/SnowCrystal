using System;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Barfi.Core.Settings;
using Barfi.Core.Weather;

namespace Barfi;

public partial class SettingsWindow : Window
{
    readonly App _app;
    bool _loading;

    internal SettingsWindow(App app)
    {
        _app = app;
        InitializeComponent();
        UpdateCountdown();
        Refresh();
        Wire();
    }

    static string CountdownText()
    {
        var now = DateTime.Now;
        int year = now.Month == 12 && now.Day > 25 ? now.Year + 1 : now.Year;
        int d = (new DateTime(year, 12, 25).Date - now.Date).Days;
        if (d <= 0) return "Merry Christmas!";
        if (d == 1) return "1 day until Christmas";
        return d + " days until Christmas";
    }

    void UpdateCountdown() { if (Countdown != null) Countdown.Text = CountdownText(); }

    void ShowTab(int i)
    {
        PanelSnow.Visibility = i == 0 ? Visibility.Visible : Visibility.Collapsed;
        PanelSanta.Visibility = i == 1 ? Visibility.Visible : Visibility.Collapsed;
        PanelTools.Visibility = i == 2 ? Visibility.Visible : Visibility.Collapsed;
        PanelAdv.Visibility = i == 3 ? Visibility.Visible : Visibility.Collapsed;
    }

    internal void Refresh()
    {
        _loading = true;
        UpdateCountdown();
        var s = _app.Settings;
        WeatherOn.IsChecked = s.WeatherOn;
        (s.Theme switch
        {
            WeatherTheme.Rain => ThemeRain, WeatherTheme.Leaves => ThemeLeaves, WeatherTheme.Petals => ThemePetals,
            WeatherTheme.Fireflies => ThemeFireflies, WeatherTheme.Custom => ThemeCustom, _ => ThemeSnow,
        }).IsChecked = true;
        Intensity.Value = s.Intensity; SizeSlider.Value = s.Size; Speed.Value = s.Speed; Wind.Value = s.Wind;
        (s.OverWindows ? PlaceOver : PlaceDesktop).IsChecked = true;
        Accumulate.IsChecked = s.Accumulate; Penguins.IsChecked = s.Penguins; Snowman.IsChecked = s.Snowman; Plow.IsChecked = s.Plow; WidgetOn.IsChecked = s.WidgetOn;
        CustomName.Text = string.IsNullOrEmpty(s.CustomImagePath) ? "No image chosen yet" : Path.GetFileName(s.CustomImagePath);
        LightsOn.IsChecked = s.LightsOn;
        (s.LightsStyle switch
        {
            LightsStyle.Chase => LChase, LightsStyle.Alternate => LAlternate, LightsStyle.Steady => LSteady, LightsStyle.Warm => LWarm, _ => LTwinkle,
        }).IsChecked = true;
        RugOn.IsChecked = s.RugOn; RugSize.Value = s.RugSize;
        StartWithWindows.IsChecked = s.StartWithWindows; PauseFullscreen.IsChecked = s.PauseOnFullscreen; LowPower.IsChecked = s.LowPower;
        SnowballMouse.IsChecked = s.SnowballMouse;
        SantaOn.IsChecked = s.SantaOn; SantaJingle.IsChecked = s.SantaJingle; SantaMusic.IsChecked = s.SantaMusic;
        SantaPlayToEnd.IsChecked = s.SantaMusicPlayToEnd; SoundFx.IsChecked = s.SoundEffects;
        SantaSong.SelectedIndex = s.SantaSong switch
        {
            SantaSongChoice.ChristmasTree => 1, SantaSongChoice.AllIWant => 2, SantaSongChoice.Random => 3, _ => 0,
        };
        VacuumOn.IsChecked = _app.Engine.VacuumActive; DetectorOn.IsChecked = _app.Engine.DetectorActive;
        BuildBtn.IsEnabled = s.WeatherOn && s.Theme == WeatherTheme.Snow;
        PauseBtn.Content = s.Paused ? "Resume" : "Pause";
        WeatherPanel.IsEnabled = s.WeatherOn;
        bool snow = s.Theme == WeatherTheme.Snow;
        SnowExtras.Visibility = snow ? Visibility.Visible : Visibility.Collapsed;
        CustomRow.Visibility = s.Theme == WeatherTheme.Custom ? Visibility.Visible : Visibility.Collapsed;
        LightsPanel.IsEnabled = s.LightsOn;
        RugPanel.IsEnabled = s.RugOn;
        _loading = false;
    }

    void Set(Action<AppSettings> a) { if (!_loading) _app.Update(a); }

    void Wire()
    {
        TabSnow.Checked += (_, _) => ShowTab(0);
        TabSanta.Checked += (_, _) => ShowTab(1);
        TabTools.Checked += (_, _) => ShowTab(2);
        TabAdv.Checked += (_, _) => ShowTab(3);

        WeatherOn.Click += (_, _) => Set(s => s.WeatherOn = WeatherOn.IsChecked == true);
        void Theme(RadioButton r, WeatherTheme t) => r.Checked += (_, _) => Set(s => s.Theme = t);
        Theme(ThemeSnow, WeatherTheme.Snow); Theme(ThemeRain, WeatherTheme.Rain); Theme(ThemeLeaves, WeatherTheme.Leaves);
        Theme(ThemePetals, WeatherTheme.Petals); Theme(ThemeFireflies, WeatherTheme.Fireflies); Theme(ThemeCustom, WeatherTheme.Custom);
        ThemeCustom.Checked += (_, _) => { if (!_loading && string.IsNullOrEmpty(_app.Settings.CustomImagePath)) PickImage(); };
        ChooseImage.Click += (_, _) => PickImage();
        Intensity.ValueChanged += (_, e) => Set(s => s.Intensity = (float)e.NewValue);
        SizeSlider.ValueChanged += (_, e) => Set(s => s.Size = (float)e.NewValue);
        Speed.ValueChanged += (_, e) => Set(s => s.Speed = (float)e.NewValue);
        Wind.ValueChanged += (_, e) => Set(s => s.Wind = (float)e.NewValue);
        PlaceOver.Checked += (_, _) => Set(s => s.OverWindows = true);
        PlaceDesktop.Checked += (_, _) => Set(s => s.OverWindows = false);
        Accumulate.Click += (_, _) => Set(s => s.Accumulate = Accumulate.IsChecked == true);
        Penguins.Click += (_, _) => Set(s => s.Penguins = Penguins.IsChecked == true);
        WidgetOn.Click += (_, _) => Set(s => s.WidgetOn = WidgetOn.IsChecked == true);
        Snowman.Click += (_, _) => Set(s => s.Snowman = Snowman.IsChecked == true);
        Plow.Click += (_, _) => Set(s => s.Plow = Plow.IsChecked == true);
        ShovelBtn.Click += (_, _) => { _app.Engine.BeginShovel(); _app.Wake(); };
        ClearBtn.Click += (_, _) => _app.Engine.ClearSnow();
        PlowBtn.Click += (_, _) => _app.Engine.SendPlow();
        LightsOn.Click += (_, _) => Set(s => s.LightsOn = LightsOn.IsChecked == true);
        void L(RadioButton r, LightsStyle st) => r.Checked += (_, _) => Set(s => s.LightsStyle = st);
        L(LTwinkle, LightsStyle.Twinkle); L(LChase, LightsStyle.Chase); L(LAlternate, LightsStyle.Alternate); L(LSteady, LightsStyle.Steady); L(LWarm, LightsStyle.Warm);
        RugOn.Click += (_, _) => Set(s => s.RugOn = RugOn.IsChecked == true);
        RugSize.ValueChanged += (_, e) => Set(s => s.RugSize = (float)e.NewValue);
        RugCenter.Click += (_, _) => { _app.Engine.ResetRug(); _app.Wake(); };
        SantaOn.Click += (_, _) => Set(s => s.SantaOn = SantaOn.IsChecked == true);
        SantaJingle.Click += (_, _) => Set(s => s.SantaJingle = SantaJingle.IsChecked == true);
        SantaMusic.Click += (_, _) => Set(s => s.SantaMusic = SantaMusic.IsChecked == true);
        SantaPlayToEnd.Click += (_, _) => Set(s => s.SantaMusicPlayToEnd = SantaPlayToEnd.IsChecked == true);
        SantaSong.SelectionChanged += (_, _) =>
        {
            if (_loading || SantaSong.SelectedItem is not ComboBoxItem it || it.Tag is not string tag) return;
            if (Enum.TryParse<SantaSongChoice>(tag, out var c)) Set(s => s.SantaSong = c);
        };
        SoundFx.Click += (_, _) => Set(s => s.SoundEffects = SoundFx.IsChecked == true);
        SantaNow.Click += (_, _) => { _app.Engine.CallSanta(); _app.Wake(); };
        MusicBtn.Click += (_, _) => _app.ShowMusic();
        BuildBtn.Click += (_, _) => { _app.Engine.BeginBuild(); _app.Wake(); };
        ClearSnowmenBtn.Click += (_, _) => _app.Engine.ClearSnowmen();
        SnowballMouse.Click += (_, _) => Set(s => s.SnowballMouse = SnowballMouse.IsChecked == true);
        VacuumOn.Click += (_, _) => { _app.ToggleVacuum(); Refresh(); };
        DetectorOn.Click += (_, _) => { _app.ToggleDetector(); Refresh(); };
        ShortcutsBtn.Click += (_, _) =>
        {
            var a = AppIcons.CreateDesktopShortcut("vacuum", "Robot Vacuum", "--vacuum");
            MessageBox.Show(this, a != null
                ? "Added a \"Robot Vacuum\" shortcut to your Desktop."
                : "Could not create the shortcut (see the log).", "Snow Crystal");
        };
        StartWithWindows.Click += (_, _) => Set(s => s.StartWithWindows = StartWithWindows.IsChecked == true);
        PauseFullscreen.Click += (_, _) => Set(s => s.PauseOnFullscreen = PauseFullscreen.IsChecked == true);
        LowPower.Click += (_, _) => Set(s => s.LowPower = LowPower.IsChecked == true);
        PauseBtn.Click += (_, _) => Set(s => s.Paused = !s.Paused);
        HideBtn.Click += (_, _) => Close();
        QuitBtn.Click += (_, _) => _app.Quit();
    }

    void PickImage()
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Choose an image",
            Filter = "Images|*.png;*.jpg;*.jpeg;*.gif;*.bmp|All files|*.*",
        };
        if (dlg.ShowDialog(this) == true)
            _app.Update(s => { s.CustomImagePath = dlg.FileName; s.Theme = WeatherTheme.Custom; });
        else if (string.IsNullOrEmpty(_app.Settings.CustomImagePath))
            Refresh();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        e.Cancel = true;
        Hide();
        _app.TrayIcon?.TellStillRunning();
        base.OnClosing(e);
    }
}
