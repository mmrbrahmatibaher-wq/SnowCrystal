using System;
using System.IO;
using System.Runtime.InteropServices;
using static Barfi.Native;

namespace Barfi;

/// <summary>Tiny synthesized sound effects played with winmm PlaySound(SND_MEMORY | SND_ASYNC). No files are shipped.</summary>
internal static class Sound
{
    public enum Fx { Click, Found, Jingle, Boom, Suck, Thud }
    static readonly GCHandle[] Buffers = new GCHandle[6];
    static readonly object Lock = new();
    public static bool Enabled = true;
    const int Rate = 22050;

    public static void Play(Fx fx, bool force = false)
    {
        if (!Enabled && !force) return;
        try
        {
            IntPtr p;
            lock (Lock)
            {
                ref var h = ref Buffers[(int)fx];
                if (!h.IsAllocated) h = GCHandle.Alloc(Make(fx), GCHandleType.Pinned);   // pinned for the app's lifetime
                p = h.AddrOfPinnedObject();
            }
            PlaySound(p, IntPtr.Zero, 0x1 | 0x2 | 0x4 /* ASYNC | NODEFAULT | MEMORY */);
        }
        catch (Exception e) { Log.Write("sound: " + e.Message); }
    }

    static readonly System.Collections.Generic.Dictionary<string, GCHandle> Clips = new();

    /// <summary>Plays an embedded WAV (Assets/Voice/name) at a volume 0..1 (quantised to 8 levels, cached).</summary>
    public static void PlayClip(string name, float volume, bool force = false)
    {
        if (!Enabled && !force) return;
        try
        {
            int level = Math.Clamp((int)MathF.Round(volume * 7), 1, 7);
            string key = name + "#" + level;
            IntPtr p;
            lock (Lock)
            {
                if (!Clips.TryGetValue(key, out var h))
                {
                    var res = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Assets/Voice/" + name));
                    if (res == null) return;
                    using var ms = new MemoryStream(); res.Stream.CopyTo(ms);
                    var wav = ms.ToArray();
                    float g = level / 7f;
                    // 16-bit PCM samples after the 44-byte header
                    for (int i = 44; i + 1 < wav.Length; i += 2)
                    {
                        short v = (short)(wav[i] | wav[i + 1] << 8);
                        v = (short)(v * g);
                        wav[i] = (byte)v; wav[i + 1] = (byte)(v >> 8);
                    }
                    Clips[key] = h = GCHandle.Alloc(wav, GCHandleType.Pinned);
                }
                p = h.AddrOfPinnedObject();
            }
            PlaySound(p, IntPtr.Zero, 0x1 | 0x2 | 0x4);
        }
        catch (Exception e) { Log.Write("clip: " + e.Message); }
    }

    public static void Stop() { try { PlaySound(IntPtr.Zero, IntPtr.Zero, 0); } catch { } Music.Stop(); }

    public static void StartSantaMusic(bool force = false) { }
    public static void SetSantaMusicVolume(float volume) { }
    public static void StopSantaMusic() { Music.Stop(); }


    static byte[] Make(Fx fx)
    {
        var rnd = new Random(7 + (int)fx);
        float[] s;
        switch (fx)
        {
            case Fx.Click:
            {
                s = new float[(int)(Rate * 0.012)];
                for (int i = 0; i < s.Length; i++) { float t = i / (float)s.Length; s[i] = ((float)rnd.NextDouble() * 2 - 1) * MathF.Pow(1 - t, 3) * 0.9f; }
                break;
            }
            case Fx.Found:
            {
                s = new float[(int)(Rate * 0.42)];
                for (int i = 0; i < s.Length; i++)
                {
                    float t = i / (float)Rate; int beep = (int)(t / 0.14f); float bt = t - beep * 0.14f;
                    float f = beep == 1 ? 1760 : 1320;
                    float env = bt < 0.1f ? MathF.Min(1, bt * 200) * MathF.Min(1, (0.1f - bt) * 200) : 0;
                    float sq = MathF.Sin(MathF.Tau * f * t); sq = MathF.Sign(sq) * MathF.Min(1, MathF.Abs(sq) * 3);
                    s[i] = sq * env * 0.55f;
                }
                break;
            }
            case Fx.Jingle:
            {
                s = new float[(int)(Rate * 2.2)];
                float[] fr = { 2637, 3951, 5274, 3136 };
                for (int k = 0; k < 26; k++)
                {
                    int start = (int)((k * 0.075f + (float)rnd.NextDouble() * 0.03f) * Rate);
                    float f0 = fr[rnd.Next(fr.Length)] * (0.97f + (float)rnd.NextDouble() * 0.06f);
                    float amp = 0.18f * (k < 22 ? 1 : (26 - k) / 4f);
                    for (int i = 0; i < Rate * 0.35 && start + i < s.Length; i++)
                    {
                        float t = i / (float)Rate; float env = MathF.Exp(-t * 14);
                        s[start + i] += amp * env * (MathF.Sin(MathF.Tau * f0 * t) + 0.5f * MathF.Sin(MathF.Tau * f0 * 2.76f * t) + 0.25f * MathF.Sin(MathF.Tau * f0 * 5.4f * t));
                    }
                }
                break;
            }
            case Fx.Boom:
            {
                s = new float[(int)(Rate * 2.4)];
                float lp = 0, lp2 = 0;
                for (int i = 0; i < s.Length; i++)
                {
                    float t = i / (float)Rate;
                    float n = (float)rnd.NextDouble() * 2 - 1;
                    lp += (n - lp) * 0.08f; lp2 += (lp - lp2) * 0.15f;
                    float env = MathF.Min(1, t * 400) * MathF.Exp(-t * 2.2f);
                    float thump = MathF.Sin(MathF.Tau * (55 - 20 * t) * t) * MathF.Exp(-t * 5);
                    s[i] = (lp2 * 4.5f * env + thump * 0.8f + n * 0.25f * MathF.Exp(-t * 25)) * 0.8f;
                }
                break;
            }
            case Fx.Suck:
            {
                s = new float[(int)(Rate * 0.3)];
                float lp = 0;
                for (int i = 0; i < s.Length; i++)
                {
                    float t = i / (float)s.Length; float n = (float)rnd.NextDouble() * 2 - 1;
                    lp += (n - lp) * (0.05f + 0.4f * t);
                    s[i] = lp * MathF.Sin(MathF.PI * t) * 0.5f;
                }
                break;
            }
            default:   // Thud: closet door / item landing
            {
                s = new float[(int)(Rate * 0.32)];
                for (int i = 0; i < s.Length; i++)
                {
                    float t = i / (float)Rate;
                    s[i] = (MathF.Sin(MathF.Tau * 95 * t) * MathF.Exp(-t * 16) + MathF.Sin(MathF.Tau * 420 * t) * MathF.Exp(-t * 45) * 0.4f
                        + ((float)rnd.NextDouble() * 2 - 1) * MathF.Exp(-t * 70) * 0.3f) * 0.7f;
                }
                break;
            }
        }
        return Wav(s);
    }

    static byte[] Wav(float[] s)
    {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        int data = s.Length * 2;
        w.Write("RIFF"u8.ToArray()); w.Write(36 + data); w.Write("WAVE"u8.ToArray());
        w.Write("fmt "u8.ToArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data"u8.ToArray()); w.Write(data);
        foreach (var v in s) w.Write((short)Math.Clamp(v * 32767, -32767, 32767));
        w.Flush();
        return ms.ToArray();
    }
}
