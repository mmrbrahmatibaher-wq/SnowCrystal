using System.IO.Compression;

namespace Barfi.Core.Gfx;

/// <summary>Hand-drawn vector art (tools/art/*.py), rasterized at 2x DIP and embedded as one zlib blob.
/// <see cref="Get"/> returns a sprite resampled for a monitor scale (1 = 96 dpi).</summary>
public static class ArtPack
{
    public const float AuthoredScale = 2f;
    static Dictionary<string, Sprite>? _src;
    static readonly Dictionary<(string, int), Sprite> Scaled = new();
    static readonly object Lock = new();

    static Dictionary<string, Sprite> Load()
    {
        var d = new Dictionary<string, Sprite>();
        using var s = typeof(ArtPack).Assembly.GetManifestResourceStream("Barfi.Core.art.pak.z")
            ?? throw new InvalidOperationException("art resource missing");
        using var z = new ZLibStream(s, CompressionMode.Decompress);
        using var ms = new MemoryStream(); z.CopyTo(ms);
        var b = ms.ToArray(); int p = 4;
        int n = BitConverter.ToInt32(b, p); p += 4;
        for (int i = 0; i < n; i++)
        {
            int len = b[p++]; string name = System.Text.Encoding.UTF8.GetString(b, p, len); p += len;
            int w = BitConverter.ToInt32(b, p), h = BitConverter.ToInt32(b, p + 4); p += 8;
            var px = new uint[w * h];
            for (int k = 0; k < px.Length; k++, p += 4) px[k] = Px.Premul((int)b[p], b[p + 1], b[p + 2], b[p + 3]);
            d[name] = new Sprite(w, h, px);
        }
        return d;
    }

    public static bool Has(string name) { lock (Lock) { _src ??= Load(); return _src.ContainsKey(name); } }

    /// <summary>The sprite at its authored (2x) resolution.</summary>
    public static Sprite Source(string name) { lock (Lock) { _src ??= Load(); return _src[name]; } }

    /// <summary>The sprite resampled so that 1 authored DIP = <paramref name="scale"/> pixels.</summary>
    public static Sprite Get(string name, float scale) => GetScaled(name, scale / AuthoredScale);

    /// <summary>The sprite resampled by factor k relative to its authored pixels (cached per 1/1000).</summary>
    public static Sprite GetScaled(string name, float k)
    {
        int key = Math.Max(1, (int)MathF.Round(k * 1000));
        lock (Lock)
        {
            _src ??= Load();
            if (Scaled.TryGetValue((name, key), out var sp)) return sp;
            var src = _src[name];
            sp = key == 1000 ? src : src.Scaled(key / 1000f);
            if (Scaled.Count > 600) Scaled.Clear();
            return Scaled[(name, key)] = sp;
        }
    }
}
