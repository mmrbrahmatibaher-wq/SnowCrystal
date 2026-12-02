using System;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Barfi.Core.Settings;

namespace Barfi;

public partial class App : Application
{
    Mutex? _single;
    EventWaitHandle? _showSignal;
    internal Engine Engine { get; private set; } = null!;
    internal AppSettings Settings { get; private set; } = null!;
    FrameLoop? _loop;
    Tray? _tray;
    SettingsWindow? _settingsWindow;
    DispatcherTimer? _saveTimer;
    internal static new App Current => (App)Application.Current;
    internal Tray? TrayIcon => _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _single = new Mutex(true, @"Local\SnowCrystal.SingleInstance", out bool first);
        if (!first)
        {
            // already running: ask that instance to show its settings window
            string ev = HasArg(e, "--vacuum") ? @"Local\SnowCrystal.Vacuum" : @"Local\SnowCrystal.ShowSettings";
            try { EventWaitHandle.OpenExisting(ev).Set(); } catch { }
            Shutdown();
            return;
        }
        DispatcherUnhandledException += (_, ex) => { Log.Write("UI: " + ex.Exception); ex.Handled = true; };
        System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (_, ex) => { Log.Write("task: " + ex.Exception); ex.SetObserved(); };
        System.Windows.Forms.Application.SetUnhandledExceptionMode(System.Windows.Forms.UnhandledExceptionMode.CatchException);
        System.Windows.Forms.Application.ThreadException += (_, ex) => Log.Write("tray: " + ex.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, ex) => { Log.Write("Fatal: " + ex.ExceptionObject); DesktopIcons.Show(); };
        AppDomain.CurrentDomain.ProcessExit += (_, _) => DesktopIcons.Show();
        // if a previous run was killed while the robot vacuum had the icons hidden, bring them back now
        DesktopIcons.RestoreIfMarked();

        Autostart.MigrateSettings(AppSettings.DefaultPath);
        bool legacyAutostart = Autostart.RemoveLegacy();
        Settings = AppSettings.Load(AppSettings.DefaultPath, out bool existed);
        if (legacyAutostart) Autostart.Set(true);
        Settings.StartWithWindows = Autostart.IsSet() || (Settings.StartWithWindows && !existed);
        Engine = new Engine(Settings);
        Engine.SettingsChanged += ScheduleSave;
        Engine.ModesChanged += () => { _tray?.Refresh(); _settingsWindow?.Refresh(); };
        try { Engine.Apply(Settings); }
        catch (Exception ex) { Log.Write("apply: " + ex); }

        _loop = new FrameLoop(Dispatcher, () => Engine.WantsFrames, () =>
        {
            try { Engine.Tick(); }
            catch (Exception ex) { Log.Write("tick: " + ex); }
        }) { Fps = Settings.LowPower ? 30 : 60 };

        Engine.WakeLoop = () => _loop?.Wake();
        _tray = new Tray(this);

        _showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\SnowCrystal.ShowSettings");
        var t = new Thread(() =>
        {
            while (_showSignal.WaitOne()) Dispatcher.BeginInvoke(new Action(ShowSettings));
        }) { IsBackground = true };
        t.Start();

        Listen(@"Local\SnowCrystal.Vacuum", StartVacuumFromShortcut);
        bool demo = HasArg(e, "--demo");
        var soakArg = e.Args.FirstOrDefault(x => x.StartsWith("--soak", StringComparison.OrdinalIgnoreCase));
        DemoMode = demo || soakArg != null;
        bool startup = HasArg(e, "--startup") || demo;
        if (HasArg(e, "--vacuum")) Dispatcher.BeginInvoke(new Action(StartVacuumFromShortcut), DispatcherPriority.ApplicationIdle);
        else if (!startup || !existed) ShowSettings();
        if (HasArg(e, "--music"))
        {
            var ta = e.Args.FirstOrDefault(x => x.StartsWith("--track=", StringComparison.OrdinalIgnoreCase));
            if (ta != null && int.TryParse(ta[8..], out int ti)) Music.Select(ti);
            Dispatcher.BeginInvoke(new Action(ShowMusic), DispatcherPriority.ApplicationIdle);
        }
        if (demo) Dispatcher.BeginInvoke(new Action(() => new Demo(this).Start()), DispatcherPriority.ApplicationIdle);
        if (soakArg != null)
        {
            double min = soakArg.Contains('=') && double.TryParse(soakArg[(soakArg.IndexOf('=') + 1)..], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var m) ? m : 3;
            Dispatcher.BeginInvoke(new Action(() => new Soak(this, min).Start()), DispatcherPriority.ApplicationIdle);
        }
        Dispatcher.BeginInvoke(new Action(SyncWidget), DispatcherPriority.ApplicationIdle);
        if (!existed) ScheduleSave();
    }

    static bool HasArg(StartupEventArgs e, string a) => e.Args.Any(x => x.Equals(a, StringComparison.OrdinalIgnoreCase));

    readonly System.Collections.Generic.List<EventWaitHandle> _events = new();
    void Listen(string name, Action act)
    {
        var h = new EventWaitHandle(false, EventResetMode.AutoReset, name);
        _events.Add(h);
        new Thread(() => { while (h.WaitOne()) Dispatcher.BeginInvoke(act); }) { IsBackground = true }.Start();
    }

    void StartVacuumFromShortcut() { if (!Engine.VacuumActive) { Engine.StartVacuum(); _loop?.Wake(); _tray?.Refresh(); } }

    MusicWindow? _musicWindow;
    internal void CloseMusic() { try { if (_musicWindow != null && !_musicClosed) _musicWindow.Close(); } catch (Exception ex) { Log.Write("close music: " + ex.Message); } }
    bool _musicClosed;
    internal void ShowMusic()
    {
        try
        {
            // a closed WPF window can never be shown again: build a fresh one (this was why the music button stopped working)
            if (_musicWindow == null || _musicClosed)
            {
                var w = new MusicWindow(this);
                w.Closed += (_, _) => { if (ReferenceEquals(_musicWindow, w)) { _musicClosed = true; _musicWindow = null; } };
                _musicWindow = w; _musicClosed = false;
            }
            BringUp(_musicWindow);
        }
        catch (Exception e)
        {
            Log.Write("show music: " + e);
            try { _musicWindow = new MusicWindow(this); _musicClosed = false; _musicWindow.Closed += (_, _) => _musicClosed = true; BringUp(_musicWindow); }
            catch (Exception e2) { Log.Write("show music retry: " + e2); }
        }
    }

    internal void ShowSettings()
    {
        try
        {
            if (_settingsWindow == null || !_settingsAlive)
            {
                var w = new SettingsWindow(this);
                w.Closed += (_, _) => { if (ReferenceEquals(_settingsWindow, w)) { _settingsAlive = false; _settingsWindow = null; } };
                _settingsWindow = w; _settingsAlive = true;
            }
            BringUp(_settingsWindow);
        }
        catch (Exception e)
        {
            Log.Write("show settings: " + e);
            try { _settingsWindow = new SettingsWindow(this); _settingsAlive = true; BringUp(_settingsWindow); }
            catch (Exception e2) { Log.Write("show settings retry: " + e2); }
        }
    }
    bool _settingsAlive;

    static void BringUp(Window w)
    {
        if (!w.IsVisible) w.Show();
        if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal;
        // Activate alone is often refused by Windows when the call comes from the tray; a short Topmost flip brings it to front
        w.Activate();
        bool top = w.Topmost; w.Topmost = true; w.Topmost = top;
        w.Focus();
    }

    /// <summary>Applies a settings change from the UI or tray, then saves shortly after.</summary>
    internal void Update(Action<AppSettings> change)
    {
        bool autostartBefore = Settings.StartWithWindows;
        change(Settings);
        Settings.Normalize();
        if (Settings.StartWithWindows != autostartBefore) Autostart.Set(Settings.StartWithWindows);
        if (_loop != null) _loop.Fps = Settings.LowPower ? 30 : 60;
        try { Engine.Apply(Settings); } catch (Exception ex) { Log.Write("apply: " + ex); }
        _loop?.Wake();
        _tray?.Refresh();
        _settingsWindow?.Refresh();
        SyncWidget();
        ScheduleSave();
    }

    internal void Wake() => _loop?.Wake();
    internal void SaveSoon() => ScheduleSave();

    DesktopWidget? _widget;
    /// <summary>Shows or hides the desktop widget to match the setting. A closed window is never reused.</summary>
    internal void SyncWidget()
    {
        try
        {
            if (Settings.WidgetOn)
            {
                if (_widget == null)
                {
                    var w = new DesktopWidget(this);
                    w.Closed += (_, _) => { if (ReferenceEquals(_widget, w)) _widget = null; };
                    _widget = w;
                    w.Show();
                    Log.Write("widget: shown");
                }
            }
            else if (_widget != null) { var w = _widget; _widget = null; w.Close(); Log.Write("widget: hidden"); }
        }
        catch (Exception e) { Log.Write("widget: " + e); _widget = null; }
    }

    /// <summary>Asks what to look for, then starts the treasure detector (or stops it if running).</summary>
    internal void ToggleDetector()
    {
        if (Engine.DetectorActive) { Engine.StopDetector(); return; }
        var dlg = new DetectorPrompt(Engine.LastQuery, Engine.LastContents);
        if (dlg.ShowDialog() == true) Engine.StartDetector(dlg.Query, dlg.SearchContents);
        _loop?.Wake();
    }

    internal void ToggleVacuum()
    {
        if (Engine.VacuumActive) Engine.StopVacuum(); else Engine.StartVacuum();
        _loop?.Wake();
    }

    internal bool DemoMode;   // --demo: never write the scripted settings to disk

    void ScheduleSave()
    {
        if (DemoMode) return;
        _saveTimer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(600), DispatcherPriority.Background, (_, _) =>
        {
            _saveTimer!.Stop();
            try { Settings.Save(AppSettings.DefaultPath); } catch (Exception ex) { Log.Write("save: " + ex.Message); }
        }, Dispatcher);
        _saveTimer.Stop(); _saveTimer.Start();
    }

    internal void Quit()
    {
        if (!DemoMode) try { Settings.Save(AppSettings.DefaultPath); } catch { }
        _loop?.Dispose();
        try { Engine?.Dispose(); } finally { DesktopIcons.Show(); }
        _tray?.Dispose();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        base.OnExit(e);
    }
}
