using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using Barfi.Core.Settings;

namespace Barfi;

/// <summary>Shared Christmas-music player for Santa fly-bys and the vinyl window.</summary>
internal static class Music
{
    public sealed record Track(string File, string Title, string Artist, string Cover, double SantaStartSeconds, double LengthSeconds);

    public static readonly Track[] Tracks =
    {
        new("christmas-tree.mp3", "Christmas Tree", "Lady Gaga & Space Cowboy", "cover-christmas-tree.png", 17.9, 142.34),
        new("all-i-want.mp3", "All I Want for Christmas Is You", "Mariah Carey", "cover-all-i-want.png", 69.2, 241.14),
    };

    // Santa's start points sit right on each song's beat drop. The old points (0:00 / 0:45) started in a quiet
    // intro/bridge whose loud part arrived just as Santa left the screen, which sounded like "fades, then jumps loud".

    public enum Src { None, Player, Santa }
    static void L(string m) => Log.Write($"music: {m} [src={_source} playing={IsPlaying} fade={_fade:0.00}->{_fadeTarget:0.00} env={_env:0.00} after={_after} track={_index}]");

    static MediaPlayer? _player;
    static string? _dir;
    static int _index;
    static int _nextAlt;
    static Src _source;
    /// <summary>Which side owns the sound right now. Only one source plays at a time.</summary>
    public static Src Source => _source;
    /// <summary>True while a song the user started from the player is loaded.</summary>
    public static bool UserSession => _source == Src.Player;
    /// <summary>What the player window should show as "playing": Santa's song does not count (pressing Play then takes over with a crossfade).</summary>
    public static bool ShowsPlaying => IsPlaying && _source != Src.Santa;
    /// <summary>True when the vinyl/gramophone player is playing or starting a song.
    /// Santa must not take over, fade, duck or stop this playback.</summary>
    public static bool PlayerOwnsPlayback =>
        (_source == Src.Player && (IsPlaying || _awaitOpen))
        || (_pending is { Santa: false });
    public static void Select(int index) { _index = ((index % Tracks.Length) + Tracks.Length) % Tracks.Length; Duration = TimeSpan.FromSeconds(Current.LengthSeconds); Changed?.Invoke(); }
    static bool _playToEnd;
    static bool _awaitOpen, _loaded;
    static TimeSpan _pendingStart;
    static readonly Random Rnd = new();

    public static bool Shuffle, Repeat;
    public static bool IsPlaying { get; private set; }
    public static int Index => _index;
    public static Track Current => Tracks[Math.Clamp(_index, 0, Tracks.Length - 1)];
    public static TimeSpan Position { get; private set; }
    public static TimeSpan Duration { get; private set; }
    public static event Action? Changed;

    // ---- gain stages: final volume = env * smooth(fade) * duck. All of them are slewed in Tick(), so nothing ever jumps.
    //   fade = source switch / pause / stop ramps, duck = quick dip around a seek, env = Santa fly-by level
    static float _fade, _fadeTarget = 1, _fadeRate = 3;
    static float _duck = 1, _duckTarget = 1;
    static float _env = 1, _envTarget = 1;
    enum After { None, Pause, Stop, Start }
    static After _after;
    sealed record PlayReq(int Index, double Start, bool Santa, bool ToEnd);
    static PlayReq? _pending;
    static readonly System.Diagnostics.Stopwatch Clock = System.Diagnostics.Stopwatch.StartNew();
    static double _lastT;
    static System.Windows.Threading.DispatcherTimer? _timer;

    // ---- seeking: duck the volume for a few ms, move the position, wait for the decoder to settle, bring the volume back
    static TimeSpan _seekTarget;
    static bool _seekDirty;
    static int _seekPhase;                 // 0 idle, 1 ducking, 2 hold, 3 un-ducking
    static double _seekHold, _lastSeekApply, _posHold;

    static string CacheDir()
    {
        if (_dir != null) return _dir;
        _dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SnowCrystal", "cache");
        Directory.CreateDirectory(_dir);
        return _dir;
    }

    public static string Extract(string name)
    {
        string dest = Path.Combine(CacheDir(), name);
        var res = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/Music/" + name));
        if (res == null) throw new FileNotFoundException(name);
        long len;
        using (var ms = new MemoryStream()) { res.Stream.CopyTo(ms); len = ms.Length;
            if (!File.Exists(dest) || new FileInfo(dest).Length != len)
            {
                using var fs = File.Create(dest);
                ms.Position = 0; ms.CopyTo(fs);
            }
        }
        return dest;
    }

    static void BeginFade(float target, float seconds, After after)
    {
        _fadeTarget = target; _fadeRate = 1f / Math.Max(0.02f, seconds); _after = after;
    }

    /// <summary>Starts a song. If something else is audible it is faded out first (crossfade), then the new song fades in.</summary>
    public static void Play(int index, double startSeconds = 0, bool santa = false, bool playToEnd = false)
    {
        if (santa && PlayerOwnsPlayback)
        {
            L("skip santa play: gramophone is playing");
            return;
        }
        var req = new PlayReq(((index % Tracks.Length) + Tracks.Length) % Tracks.Length, startSeconds, santa, playToEnd);
        try
        {
            if (_player != null && _loaded && IsPlaying && !_awaitOpen && _fade > 0.02f)
            {
                bool sameSide = (_source == Src.Santa) == santa;
                _pending = req;
                BeginFade(0, sameSide ? 0.35f : 0.7f, After.Start);
                L($"crossfade out -> {(santa ? "santa" : "player")} track {req.Index} @{req.Start:0.0}s");
                Kick(); Changed?.Invoke();
                return;
            }
            StartNow(req);
        }
        catch (Exception e) { Log.Write("music: " + e.Message); Reset(); }
    }

    static void StartNow(PlayReq r)
    {
        try
        {
            _pending = null; _after = After.None;
            _index = r.Index;
            _source = r.Santa ? Src.Santa : Src.Player;
            Duration = TimeSpan.FromSeconds(Tracks[_index].LengthSeconds); Position = TimeSpan.Zero;
            _playToEnd = r.ToEnd;
            _pendingStart = TimeSpan.FromSeconds(Math.Max(0, r.Start));
            var p = Ensure();
            p.Stop();
            _seekPhase = 0; _seekDirty = false; _duck = _duckTarget = 1;
            _fade = 0; _fadeTarget = 1; _fadeRate = 1f / (r.Santa ? 0.8f : 0.45f);
            // Santa's level follows his fly-by; with "play to the end" it is a constant full volume from the start
            _env = _envTarget = r.Santa && !r.ToEnd ? 0.12f : 1f;
            ApplyVolume();
            _awaitOpen = true; _loaded = false;
            p.Open(new Uri(Extract(Tracks[_index].File)));
            L($"open {Tracks[_index].File} @{r.Start:0.0}s toEnd={r.ToEnd}");
            // Play starts in MediaOpened so Position can be applied while still silent
            Kick(); Changed?.Invoke();
        }
        catch (Exception e) { Log.Write("music: start failed " + e); Reset(); }
    }

    /// <summary>Throws away a player that got into a bad state; the next Play builds a new one.</summary>
    static void Reset()
    {
        var p = _player; _player = null;
        try { p?.Close(); } catch { }
    }

    public static void PlaySanta(SantaSongChoice choice, bool playToEnd)
    {
        if (PlayerOwnsPlayback)
        {
            L("skip santa song: gramophone is playing");
            return;
        }
        int i = choice switch
        {
            SantaSongChoice.ChristmasTree => 0,
            SantaSongChoice.AllIWant => 1,
            SantaSongChoice.Random => Rnd.Next(Tracks.Length),
            _ => _nextAlt++ % Tracks.Length,
        };
        Play(i, Tracks[i].SantaStartSeconds, santa: true, playToEnd: playToEnd);
    }

    /// <summary>Called every frame by the engine while Santa is around. Santa's level follows his fly-by,
    /// except with "play to the end": then the volume stays constant and nothing changes when he leaves the screen.</summary>
    public static void SantaFrame(float passVolume, bool flying, bool playToEnd)
    {
        if (_source != Src.Santa || _player == null || _pending != null) return;
        // "play to the end": the volume is never touched while Santa flies or leaves. Constant, centred, start to finish.
        if (playToEnd || _playToEnd) { _env = _envTarget = 1; return; }
        if (flying) { _envTarget = Math.Clamp(0.12f + 0.88f * passVolume, 0, 1); return; }
        if (IsPlaying && _after == After.None) { IsPlaying = false; BeginFade(0, 1.2f, After.Stop); L("santa left: fade out"); Changed?.Invoke(); }
    }

    public static void Toggle()
    {
        if (_source == Src.Santa && IsPlaying) Play(_index, 0);     // the user wants their own song: Santa's fades out, theirs fades in
        else if (IsPlaying) Pause();
        else if (_player != null && _loaded) Resume();
        else Play(_index, Position.TotalSeconds);
    }

    public static void Pause()
    {
        IsPlaying = false; L("pause");
        BeginFade(0, 0.15f, After.Pause);
        Kick(); Changed?.Invoke();
    }

    public static void Resume()
    {
        try
        {
            if (_source == Src.Santa) { _source = Src.Player; _envTarget = 1; }
            _after = After.None; _pending = null;
            _player?.Play(); IsPlaying = true;
            _fadeTarget = 1; _fadeRate = 1f / 0.25f;
            Kick();
        }
        catch { }
        Changed?.Invoke();
    }

    static void StopNow()
    {
        L("stop");
        try { _player?.Stop(); _player?.Close(); } catch { }
        IsPlaying = false; _loaded = false; _source = Src.None; Position = TimeSpan.Zero;
        _after = After.None; _pending = null; _seekPhase = 0; _seekDirty = false;
        Changed?.Invoke();
    }

    public static void Stop() => StopNow();

    public static void Next()
    {
        int i = Shuffle ? Rnd.Next(Tracks.Length) : _index + 1;
        if (i >= Tracks.Length) { if (Repeat) i = 0; else { Stop(); return; } }
        Play(i, 0);
    }

    public static void Prev()
    {
        if (Position.TotalSeconds > 3) { Seek(TimeSpan.Zero); return; }
        int i = Shuffle ? Rnd.Next(Tracks.Length) : _index - 1;
        if (i < 0) i = Repeat ? Tracks.Length - 1 : 0;
        Play(i, 0);
    }

    /// <summary>Seeks without clicks: the volume dips for a few ms, the position is moved (coalesced and throttled while dragging),
    /// and the volume comes back once the decoder has settled.</summary>
    public static void Seek(TimeSpan t)
    {
        try
        {
            if (_player == null) return;
            if (t < TimeSpan.Zero) t = TimeSpan.Zero;
            if (Duration > TimeSpan.Zero && t > Duration - TimeSpan.FromMilliseconds(300)) t = Duration - TimeSpan.FromMilliseconds(300);
            if (t < TimeSpan.Zero) t = TimeSpan.Zero;
            Position = t;
            if (_awaitOpen) { _pendingStart = t; Changed?.Invoke(); return; }
            _seekTarget = t; _seekDirty = true;
            if (_seekPhase == 0 || _seekPhase == 3) { _seekPhase = 1; _duckTarget = 0; }
            Kick(); Changed?.Invoke();
        }
        catch { }
    }

    public static void SeekRatio(double r) => Seek(TimeSpan.FromSeconds(Math.Clamp(r, 0, 1) * Duration.TotalSeconds));

    static void ApplySeek(double now)
    {
        _seekDirty = false; _lastSeekApply = now; _posHold = now + 0.25;
        L($"seek {_seekTarget.TotalSeconds:0.0}s");
        try { if (_player != null) _player.Position = _seekTarget; } catch { }
    }

    public static void Poll()
    {
        try
        {
            if (_player == null) return;
            if (_seekPhase == 0 && !_awaitOpen && Clock.Elapsed.TotalSeconds > _posHold) Position = _player.Position;
            if (_player.NaturalDuration.HasTimeSpan && _player.NaturalDuration.TimeSpan.TotalSeconds > 1) Duration = _player.NaturalDuration.TimeSpan;
            if (Duration <= TimeSpan.Zero) Duration = TimeSpan.FromSeconds(Current.LengthSeconds);
        }
        catch { }
    }

    static void Approach(ref float v, float target, float step)
    {
        if (v < target) v = Math.Min(target, v + step); else if (v > target) v = Math.Max(target, v - step);
    }

    static void ApplyVolume()
    {
        if (_player == null) return;
        float f = Math.Clamp(_fade, 0, 1); f = f * f * (3 - 2 * f);
        float d = Math.Clamp(_duck, 0, 1);
        try { _player.Volume = Math.Clamp(_env * f * d, 0, 1); } catch { }
    }

    static void Kick()
    {
        if (_timer == null)
        {
            _timer = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(15) };
            _timer.Tick += (_, _) => { try { Tick(); } catch (Exception e) { Log.Write("music tick: " + e.Message); } };
            _lastT = Clock.Elapsed.TotalSeconds;
        }
        if (!_timer.IsEnabled) { _lastT = Clock.Elapsed.TotalSeconds; _timer.Start(); }
    }

    /// <summary>Extra pump from the frame loop, so fades also complete if the timer were ever starved.</summary>
    public static void Pump() { try { if (_player != null && (_after != After.None || _fade != _fadeTarget || _seekPhase != 0 || _env != _envTarget)) Tick(); } catch (Exception e) { Log.Write("music pump: " + e.Message); } }

    static void Tick()
    {
        double now = Clock.Elapsed.TotalSeconds;
        float dt = (float)Math.Clamp(now - _lastT, 0, 0.05); _lastT = now;
        if (_player == null) { _timer?.Stop(); return; }

        Approach(ref _fade, _fadeTarget, _fadeRate * dt);
        if (_fade <= 0.001f && _fadeTarget <= 0 && _after != After.None)
        {
            var a = _after; _after = After.None;
            if (a == After.Pause) { try { _player.Pause(); } catch { } }
            else if (a == After.Stop) { StopNow(); _timer?.Stop(); return; }
            else if (a == After.Start && _pending != null) { try { _player.Stop(); } catch { } StartNow(_pending); }
        }
        Approach(ref _env, _envTarget, 3.5f * dt);

        switch (_seekPhase)
        {
            case 1:
                if (_duck <= 0.02f) { ApplySeek(now); _seekPhase = 2; _seekHold = now + 0.05; }
                break;
            case 2:
                if (_seekDirty && now - _lastSeekApply > 0.07) { ApplySeek(now); _seekHold = now + 0.05; }   // throttled while dragging
                else if (!_seekDirty && now >= _seekHold) { _seekPhase = 3; _duckTarget = 1; }
                break;
            case 3:
                if (_seekDirty) { _seekPhase = 1; _duckTarget = 0; }
                else if (_duck >= 0.999f) _seekPhase = 0;
                break;
        }
        Approach(ref _duck, _duckTarget, dt / (_duckTarget < _duck ? 0.03f : 0.07f));
        ApplyVolume();

        bool steady = _fade == _fadeTarget && _env == _envTarget && _seekPhase == 0 && _after == After.None && !_awaitOpen;
        if (steady && now - _lastT >= 0) { if (_idleTicks++ > 20) { _idleTicks = 0; _timer?.Stop(); } } else _idleTicks = 0;
    }
    static int _idleTicks;

    static MediaPlayer Ensure()
    {
        if (_player != null) return _player;
        var p = new MediaPlayer();
        p.MediaFailed += (_, e) => { Log.Write("music: FAILED " + e.ErrorException); IsPlaying = false; _loaded = false; Reset(); Changed?.Invoke(); };
        p.MediaOpened += (_, _) =>
        {
            try
            {
                if (_player?.NaturalDuration.HasTimeSpan == true && _player.NaturalDuration.TimeSpan.TotalSeconds > 1) Duration = _player.NaturalDuration.TimeSpan;
                if (_awaitOpen && _pendingStart > TimeSpan.Zero) p.Position = _pendingStart;     // still silent (fade is 0)
                _awaitOpen = false; _loaded = true;
                p.Play();
                IsPlaying = true;
                L("opened, playing");
                Kick();
                Changed?.Invoke();
            }
            catch (Exception e) { Log.Write("music open: " + e.Message); }
        };
        p.MediaEnded += (_, _) =>
        {
            IsPlaying = false; L("ended");
            if (_source == Src.Santa) { _source = Src.None; Changed?.Invoke(); return; }   // Santa's song just ends; the player does not start another one
            if (Repeat) Play(_index, 0);
            else Next();
        };
        return _player = p;
    }
}
