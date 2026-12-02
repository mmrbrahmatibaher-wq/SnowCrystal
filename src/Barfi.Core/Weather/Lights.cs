using Barfi.Core.Gfx;

namespace Barfi.Core.Weather;

public enum LightsStyle { Twinkle, Chase, Steady, Alternate, Warm }

/// <summary>A string of glowing bulbs hanging along the top edge of a monitor.</summary>
public sealed class Lights
{
    public LightsStyle Style = LightsStyle.Twinkle;
    readonly Random _rnd = new(3);
    float _t;
    float[] _phase = Array.Empty<float>();
    int _w; float _scale;
    (float x, float y)[] _wire = Array.Empty<(float, float)>();
    (float x, float y)[] _bulbs = Array.Empty<(float, float)>();
    Art _art = Art.For(1);

    public int Height => (int)(48 * _scale);

    public void Layout(int width, float scale)
    {
        if (width == _w && MathF.Abs(scale - _scale) < 0.01f) return;
        _w = width; _scale = scale; _art = Art.For(scale);
        float spacing = 58 * scale, span = spacing * 5, sag = 16 * scale, y0 = 6 * scale;
        var wire = new List<(float, float)>();
        for (float x = 0; x <= width; x += 3)
        {
            float f = (x % span) / span;
            wire.Add((x, y0 + sag * MathF.Sin(f * MathF.PI) + 2 * scale * MathF.Sin(x * 0.02f)));
        }
        _wire = wire.ToArray();
        var b = new List<(float, float)>();
        for (float x = spacing / 2; x < width; x += spacing)
        {
            float f = (x % span) / span;
            b.Add((x, y0 + sag * MathF.Sin(f * MathF.PI)));
        }
        _bulbs = b.ToArray();
        _phase = _bulbs.Select(_ => (float)_rnd.NextDouble() * MathF.Tau).ToArray();
    }

    public void Step(float dt) => _t += dt;

    float Brightness(int i)
    {
        switch (Style)
        {
            case LightsStyle.Steady: return 1f;
            case LightsStyle.Warm: return 0.82f + 0.18f * MathF.Sin(_t * 3 + _phase[i]);
            case LightsStyle.Alternate: return ((int)(_t / 0.9f) + i) % 2 == 0 ? 1f : 0.12f;
            case LightsStyle.Chase:
            {
                float w = (_t * 6 - i) % 6; if (w < 0) w += 6;
                return w < 1.5f ? 1f : 0.18f + 0.1f * MathF.Max(0, 1 - (w - 1.5f));
            }
            default:
            {
                float s = MathF.Sin(_t * (0.9f + (i % 5) * 0.23f) + _phase[i]);
                return Math.Clamp(0.35f + 0.65f * (s * 0.5f + 0.5f) + (s > 0.97f ? 0.3f : 0), 0, 1);
            }
        }
    }

    public void Render(Surface s)
    {
        if (_bulbs.Length == 0) return;
        uint wire = Px.Premul(30, 52, 36, 255);
        for (int i = 0; i + 1 < _wire.Length; i++)
            s.Line(_wire[i].x, _wire[i].y, _wire[i + 1].x, _wire[i + 1].y, 1.6f * _scale, wire);
        for (int i = 0; i < _bulbs.Length; i++)
        {
            int c = Style == LightsStyle.Warm ? 2 : i % Art.BulbColors.Length;
            float b = Brightness(i);
            var (x, y) = _bulbs[i];
            var on = _art.BulbOn[c];
            float cy = y + on.H / 2f - 2 * _scale;
            s.DrawSprite(_art.BulbGlow[c], x, cy + 4 * _scale, b * 0.85f, additive: true);
            s.DrawSprite(_art.BulbOff[c], x, cy);
            s.DrawSprite(on, x, cy, b);
        }
    }
}
