using System.IO.Compression;

namespace Barfi.Core.Gfx;

/// <summary>Minimal PNG encoder (RGBA8) for previews and diagnostics.</summary>
public static class Png
{
    public static unsafe void Save(Surface s, string path, uint? background = null)
    {
        var px = new uint[s.Width * s.Height];
        s.Pixels.CopyTo(px);
        Save(px, s.Width, s.Height, path, background);
    }

    public static void Save(uint[] premul, int w, int h, string path, uint? background = null)
    {
        var raw = new byte[(w * 4 + 1) * h];
        for (int y = 0; y < h; y++)
        {
            int o = y * (w * 4 + 1);
            raw[o++] = 0;
            for (int x = 0; x < w; x++)
            {
                uint c = premul[y * w + x];
                if (background is uint bg) c = Px.Over(bg, c);
                int a = Px.A(c);
                int r = Px.R(c), g = Px.G(c), b = Px.B(c);
                if (a > 0 && a < 255) { r = Math.Min(255, r * 255 / a); g = Math.Min(255, g * 255 / a); b = Math.Min(255, b * 255 / a); }
                raw[o++] = (byte)r; raw[o++] = (byte)g; raw[o++] = (byte)b; raw[o++] = (byte)a;
            }
        }
        using var fs = File.Create(path);
        fs.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var ihdr = new byte[13];
        WriteBE(ihdr, 0, (uint)w); WriteBE(ihdr, 4, (uint)h);
        ihdr[8] = 8; ihdr[9] = 6;
        Chunk(fs, "IHDR", ihdr);
        using (var ms = new MemoryStream())
        {
            using (var z = new ZLibStream(ms, CompressionLevel.Fastest, true)) z.Write(raw);
            Chunk(fs, "IDAT", ms.ToArray());
        }
        Chunk(fs, "IEND", Array.Empty<byte>());
    }

    static void WriteBE(byte[] b, int o, uint v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }

    static void Chunk(Stream s, string type, byte[] data)
    {
        var len = new byte[4]; WriteBE(len, 0, (uint)data.Length); s.Write(len);
        var t = System.Text.Encoding.ASCII.GetBytes(type);
        s.Write(t); s.Write(data);
        uint crc = Crc(t, 0xFFFFFFFF); crc = Crc(data, crc) ^ 0xFFFFFFFF;
        var c = new byte[4]; WriteBE(c, 0, crc); s.Write(c);
    }

    static uint[]? _table;
    static uint Crc(byte[] d, uint crc)
    {
        _table ??= Enumerable.Range(0, 256).Select(n => { uint c = (uint)n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; return c; }).ToArray();
        foreach (var b in d) crc = _table[(crc ^ b) & 0xFF] ^ (crc >> 8);
        return crc;
    }
}
