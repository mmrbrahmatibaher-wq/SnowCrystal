using System;
using System.Drawing;
using System.Windows.Forms;
using Barfi.Core.Weather;

namespace Barfi;

/// <summary>Notification-area icon with a quick menu.</summary>
internal sealed class Tray : IDisposable
{
    readonly App _app;
    readonly NotifyIcon _icon;
    readonly ToolStripMenuItem _weather, _lights, _rug, _pause, _shovel, _santa, _build, _vacuum, _detector, _music, _snowball, _widget;
    bool _toldHidden;

    public Tray(App app)
    {
        _app = app;
        var menu = new ContextMenuStrip { ShowImageMargin = false, Font = new Font("Segoe UI", 9.5f) };
        menu.Items.Add("Settings", null, S(() => _app.ShowSettings()));
        _widget = Check("Desktop widget", () => _app.Update(s => s.WidgetOn = !s.WidgetOn));
        menu.Items.Add(_widget);
        menu.Items.Add(new ToolStripSeparator());
        _weather = Check("Weather", () => _app.Update(s => s.WeatherOn = !s.WeatherOn));
        _lights = Check("Festive lights", () => _app.Update(s => s.LightsOn = !s.LightsOn));
        _rug = Check("Persian rug", () => _app.Update(s => s.RugOn = !s.RugOn));
        menu.Items.AddRange(new ToolStripItem[] { _weather, _lights, _rug, new ToolStripSeparator() });
        _shovel = new ToolStripMenuItem("Shovel snow", null, S(() => _app.Engine.BeginShovel()));
        menu.Items.Add(_shovel);
        menu.Items.Add("Clear all snow", null, S(() => _app.Engine.ClearSnow()));
        menu.Items.Add(new ToolStripSeparator());
        _santa = Check("Santa", () => _app.Update(s => s.SantaOn = !s.SantaOn));
        menu.Items.Add(_santa);
        menu.Items.Add("Call Santa now", null, S(() => { _app.Engine.CallSanta(); _app.Wake(); }));
        menu.Items.Add("Christmas music", null, S(() => _app.ShowMusic()));
        menu.Items.Add("Send the snowplow", null, S(() => _app.Engine.SendPlow()));
        menu.Items.Add("Add a Christmas tree", null, S(() => _app.Engine.AddTree()));
        _music = Check("Play music when Santa flies by", () => _app.Update(s => s.SantaMusic = !s.SantaMusic));
        menu.Items.Add(_music);
        _build = new ToolStripMenuItem("Build a snowman", null, S(() => { _app.Engine.BeginBuild(); _app.Wake(); }));
        menu.Items.Add(_build);
        _snowball = Check("Roll snowballs with the mouse", () => _app.Update(s => s.SnowballMouse = !s.SnowballMouse));
        menu.Items.Add(_snowball);
        menu.Items.Add("Clear snowmen", null, S(() => _app.Engine.ClearSnowmen()));
        menu.Items.Add(new ToolStripSeparator());
        _vacuum = Check("Robot vacuum", () => _app.ToggleVacuum());
        _detector = Check("Treasure detector", () => _app.ToggleDetector());
        menu.Items.AddRange(new ToolStripItem[] { _vacuum, _detector, new ToolStripSeparator() });
        int isz = (int)(SystemInformation.SmallIconSize.Width * 1.25f);
        _vacuum.Image = AppIcons.MenuImage("vacuum", isz);
        menu.ImageScalingSize = new Size(isz, isz);
        _pause = Check("Pause", () => _app.Update(s => s.Paused = !s.Paused));
        menu.Items.Add(_pause);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Quit", null, S(() => _app.Quit()));

        _icon = new NotifyIcon { Text = "Snow Crystal", ContextMenuStrip = menu, Visible = true, Icon = LoadIcon() };
        _icon.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) S(_app.ShowSettings)(null, EventArgs.Empty); };
        Refresh();
    }

    /// <summary>Wraps a tray command so a failure is logged and never leaves the menu dead.</summary>
    static EventHandler S(Action a) => (_, _) =>
    {
        try { a(); }
        catch (Exception e) { Log.Write("tray command: " + e); }
    };

    static ToolStripMenuItem Check(string text, Action onClick)
    {
        var i = new ToolStripMenuItem(text) { CheckOnClick = false };
        i.Click += S(onClick);
        return i;
    }

    static Icon LoadIcon()
    {
        try
        {
            var res = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Assets/snowcrystal.ico"));
            if (res != null) return new Icon(res.Stream, SystemInformation.SmallIconSize);
        }
        catch (Exception e) { Log.Write("icon: " + e.Message); }
        return SystemIcons.Application;
    }

    public void Refresh()
    {
        var s = _app.Settings;
        _widget.Checked = s.WidgetOn;
        _weather.Checked = s.WeatherOn; _lights.Checked = s.LightsOn; _rug.Checked = s.RugOn; _pause.Checked = s.Paused;
        _shovel.Enabled = s.WeatherOn && s.Theme == WeatherTheme.Snow;
        _build.Enabled = _shovel.Enabled;
        _santa.Checked = s.SantaOn; _music.Checked = s.SantaMusic; _snowball.Checked = s.SnowballMouse; _snowball.Enabled = _shovel.Enabled;
        _vacuum.Checked = _app.Engine.VacuumActive; _detector.Checked = _app.Engine.DetectorActive;
    }

    public void TellStillRunning()
    {
        if (_toldHidden) return;
        _toldHidden = true;
        _icon.ShowBalloonTip(4000, "Snow Crystal", "Snow Crystal keeps running in the tray. Click the tray icon to open settings.", ToolTipIcon.Info);
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }
}
