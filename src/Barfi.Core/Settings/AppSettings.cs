using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Barfi.Core.Weather;

namespace Barfi.Core.Settings;

public enum SantaSongChoice { Alternate, ChristmasTree, AllIWant, Random }

public sealed class TreeOrnamentData
{
    public string Kind { get; set; } = "red";
    public float X { get; set; }
    public float Y { get; set; }
}


/// <summary>User settings, stored as JSON in %APPDATA%\SnowCrystal\settings.json.</summary>
public sealed class AppSettings
{
    // weather
    public bool WeatherOn { get; set; } = true;
    public WeatherTheme Theme { get; set; } = WeatherTheme.Snow;
    public float Intensity { get; set; } = 0.5f;
    public float Size { get; set; } = 0.5f;
    public float Speed { get; set; } = 0.45f;
    public float Wind { get; set; } = 0.12f;
    /// <summary>true = over all windows (snow piles on windows), false = on the desktop only, behind windows.</summary>
    public bool OverWindows { get; set; } = true;
    public bool Accumulate { get; set; } = true;
    public bool Penguins { get; set; } = true;
    public bool Snowman { get; set; } = true;
    public bool Plow { get; set; } = true;
    public string? CustomImagePath { get; set; }

    // lights
    public bool LightsOn { get; set; } = true;
    public LightsStyle LightsStyle { get; set; } = LightsStyle.Twinkle;

    // rug
    public bool RugOn { get; set; } = false;
    /// <summary>Rug width as a fraction of the monitor width.</summary>
    public float RugSize { get; set; } = 0.34f;
    /// <summary>Top-left of the flat rug as a fraction of the monitor size; negative = centred.</summary>
    public float RugX { get; set; } = -1;
    public float RugY { get; set; } = -1;
    /// <summary>Saved cloth shape (folds), node offsets in rug widths; null = flat.</summary>
    public float[]? RugShape { get; set; }

    // fun
    public bool SantaOn { get; set; } = true;
    public bool SantaJingle { get; set; } = false;
    public bool SoundEffects { get; set; } = true;
    /// <summary>Play a Christmas song (fading in and out) when Santa flies by.</summary>
    public bool SantaMusic { get; set; } = true;
    public List<Barfi.Core.Fun.SnowmanData>? Snowmen { get; set; }
    /// <summary>Hold the left mouse button on the desktop snow to roll a snowball (no mode needed).</summary>
    public bool SnowballMouse { get; set; } = true;
    public SantaSongChoice SantaSong { get; set; } = SantaSongChoice.Alternate;
    public bool SantaMusicPlayToEnd { get; set; } = true;
    public bool V10Migrated { get; set; } = true;
    public bool V12Migrated { get; set; } = true;
    public List<TreeOrnamentData>? TreeOrnaments { get; set; }
    /// <summary>Number of Christmas trees on the taskbar (1..5).</summary>
    public int TreeCount { get; set; } = 3;
    /// <summary>Desktop widget (countdown, music, quick buttons).</summary>
    public bool WidgetOn { get; set; } = true;
    public double WidgetX { get; set; } = -1;
    public double WidgetY { get; set; } = -1;

    // general
    public bool StartWithWindows { get; set; } = false;
    public bool PauseOnFullscreen { get; set; } = true;
    public bool LowPower { get; set; } = false;
    public bool Paused { get; set; } = false;

    static readonly JsonSerializerOptions Opts = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };

    public static string DefaultPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SnowCrystal", "settings.json");

    public AppSettings Clone() => JsonSerializer.Deserialize<AppSettings>(JsonSerializer.Serialize(this, Opts), Opts)!;

    public void Normalize()
    {
        Intensity = Math.Clamp(Intensity, 0, 1); Size = Math.Clamp(Size, 0, 1); Speed = Math.Clamp(Speed, 0, 1);
        Wind = Math.Clamp(Wind, -1, 1); RugSize = Math.Clamp(RugSize, 0.15f, 0.7f);
        if (RugX > 1 || RugY > 1) { RugX = RugY = -1; }
        if (!Enum.IsDefined(Theme)) Theme = WeatherTheme.Snow;
        if (!Enum.IsDefined(LightsStyle)) LightsStyle = LightsStyle.Twinkle;
        if (!Enum.IsDefined(SantaSong)) SantaSong = SantaSongChoice.Alternate;
        TreeCount = Math.Clamp(TreeCount <= 0 ? 3 : TreeCount, 1, 5);
    }


    static readonly string[] RetiredKeys =
    {
        "ShoutPhrase", "ShoutText", "SantaShouts", "ClosetOn", "ClosetX", "ClosetY",
        "AirDefenseOn", "AirDefense",
    };

    static bool HasRetiredKeys(string json) =>
        RetiredKeys.Any(k => json.Contains('"' + k + '"', StringComparison.OrdinalIgnoreCase));

    public static AppSettings Load(string path, out bool existed)
    {
        existed = File.Exists(path);
        try
        {
            if (existed)
            {
                string raw = File.ReadAllText(path);
                var s = JsonSerializer.Deserialize<AppSettings>(raw, Opts) ?? new AppSettings();
                s.Normalize();
                if (!raw.Contains("\"V12Migrated\"", StringComparison.OrdinalIgnoreCase))
                {
                    // v1.5: songs play to the end by default; tree art changed so ornament spots reset.
                    s.TreeOrnaments = null; s.V10Migrated = true; s.V12Migrated = true;
                    try { s.Save(path); } catch { }
                }
                // Drop removed keys (shout phrase, closet, air defense) so leftover text is not kept on disk.
                if (HasRetiredKeys(raw))
                {
                    try { s.Save(path); } catch { }
                }
                return s;
            }
        }
        catch { /* corrupt file: fall back to defaults */ }
        return new AppSettings();
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(this, Opts));
        File.Move(tmp, path, true);
    }

    public WeatherConfig ToWeatherConfig(Barfi.Core.Gfx.Sprite? custom) => new()
    {
        Theme = Theme, Intensity = Intensity, Size = Size, Speed = Speed, Wind = Wind, Accumulate = Accumulate,
        OnWindows = OverWindows, Penguins = Penguins, Snowman = Snowman, Plow = Plow, CustomImage = custom, TreeCount = TreeCount,
    };
}
