using Barfi.Core.Settings;
using Barfi.Core.Weather;

namespace Barfi.Tests;

public class SettingsTests
{
    [Fact]
    public void RoundTripAndNormalize()
    {
        var p = Path.Combine(Path.GetTempPath(), "barfi-test-" + Guid.NewGuid(), "settings.json");
        var s = new AppSettings { Theme = WeatherTheme.Petals, Intensity = 3, RugOn = true, RugX = 0.25f, RugY = 0.5f, LightsStyle = LightsStyle.Chase };
        s.Normalize();
        s.Save(p);
        Assert.Contains("\"Petals\"", File.ReadAllText(p));
        var l = AppSettings.Load(p, out bool existed);
        Assert.True(existed);
        Assert.Equal(WeatherTheme.Petals, l.Theme);
        Assert.Equal(1f, l.Intensity);
        Assert.Equal(0.25f, l.RugX);
        Assert.Equal(LightsStyle.Chase, l.LightsStyle);
        File.WriteAllText(p, "{ not json");
        var d = AppSettings.Load(p, out _);
        Assert.Equal(WeatherTheme.Snow, d.Theme);
    }

    [Fact]
    public void OldSettingsWithRemovedKeysStillLoad()
    {
        var dir = Path.Combine(Path.GetTempPath(), "barfi-test-" + Guid.NewGuid()); Directory.CreateDirectory(dir);
        var p = Path.Combine(dir, "settings.json");
        File.WriteAllText(p, "{\"WeatherOn\":true,\"AirDefenseOn\":true,\"SantaShouts\":true,\"ShoutPhrase\":\"xx\",\"ShoutText\":\"YY\",\"ClosetOn\":true,\"SantaOn\":true,\"SomethingElse\":42}");
        var s = Barfi.Core.Settings.AppSettings.Load(p, out bool existed);
        Assert.True(existed);
        Assert.True(s.WeatherOn && s.SantaOn);
        Assert.True(s.SnowballMouse);
        var json = File.ReadAllText(p); // Load rewrites the file to drop retired keys
        Assert.DoesNotContain("AirDefense", json);
        Assert.DoesNotContain("ShoutPhrase", json);
        Assert.DoesNotContain("ShoutText", json);
        Assert.DoesNotContain("SantaShouts", json);
        Assert.DoesNotContain("ClosetOn", json);
        Assert.True(s.SantaMusic);
    }
}
