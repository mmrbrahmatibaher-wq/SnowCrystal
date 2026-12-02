"""Shared helpers for the WinTool art generator (SVG -> rsvg-convert -> RGBA)."""
import math, os, subprocess, tempfile
from PIL import Image

RS = 2  # art is authored in DIPs and rasterized at 2x; the app scales it down per monitor DPI

def svg(w, h, body, defs=""):
    return (f'<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" '
            f'width="{w*RS}" height="{h*RS}" viewBox="0 0 {w} {h}"><defs>{defs}</defs>{body}</svg>')

def render(svg_text, out_png=None):
    with tempfile.NamedTemporaryFile('w', suffix='.svg', delete=False) as f:
        f.write(svg_text); p = f.name
    o = out_png or p[:-4] + '.png'
    subprocess.run(['rsvg-convert', '-o', o, p], check=True)
    im = Image.open(o).convert('RGBA'); im.load()
    os.unlink(p)
    if not out_png: os.unlink(o)
    return im

def lin(id, stops, x1=0, y1=0, x2=0, y2=1, units=None):
    u = f' gradientUnits="{units}"' if units else ''
    s = ''.join(f'<stop offset="{o}" stop-color="{c}"' + (f' stop-opacity="{a}"' if a is not None else '') + '/>'
                for o, c, *r in stops for a in [r[0] if r else None])
    return f'<linearGradient id="{id}" x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}"{u}>{s}</linearGradient>'

def rad(id, stops, cx=0.5, cy=0.5, r=0.5, fx=None, fy=None, units=None):
    u = f' gradientUnits="{units}"' if units else ''
    f = f' fx="{fx}" fy="{fy}"' if fx is not None else ''
    s = ''.join(f'<stop offset="{o}" stop-color="{c}"' + (f' stop-opacity="{a}"' if a is not None else '') + '/>'
                for o, c, *r2 in stops for a in [r2[0] if r2 else None])
    return f'<radialGradient id="{id}" cx="{cx}" cy="{cy}" r="{r}"{f}{u}>{s}</radialGradient>'

def P(*pts):
    return ' '.join(f'{x:.2f},{y:.2f}' for x, y in pts)

def rot(x, y, a, cx=0, cy=0):
    c, s = math.cos(a), math.sin(a); x -= cx; y -= cy
    return cx + x * c - y * s, cy + x * s + y * c

def limb(x0, y0, a1, l1, a2, l2, w0, w1, w2):
    """Two-segment limb from (x0,y0): angle measured from straight down, positive = towards +x.
    Returns (polygon path, knee, foot)."""
    kx, ky = x0 + math.sin(a1) * l1, y0 + math.cos(a1) * l1
    fx, fy = kx + math.sin(a2) * l2, ky + math.cos(a2) * l2
    def side(px, py, dirx, diry, w):
        n = math.hypot(dirx, diry) or 1
        return (px - diry / n * w / 2, py + dirx / n * w / 2), (px + diry / n * w / 2, py - dirx / n * w / 2)
    d1 = (kx - x0, ky - y0); d2 = (fx - kx, fy - ky); dk = (d1[0] + d2[0], d1[1] + d2[1])
    a0, b0 = side(x0, y0, *d1, w0); ak, bk = side(kx, ky, *dk, w1); af, bf = side(fx, fy, *d2, w2)
    path = (f'M{a0[0]:.2f},{a0[1]:.2f} L{ak[0]:.2f},{ak[1]:.2f} L{af[0]:.2f},{af[1]:.2f} '
            f'A{w2/2:.2f},{w2/2:.2f} 0 0 1 {bf[0]:.2f},{bf[1]:.2f} L{bk[0]:.2f},{bk[1]:.2f} L{b0[0]:.2f},{b0[1]:.2f} Z')
    return path, (kx, ky), (fx, fy)
