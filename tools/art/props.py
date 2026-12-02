"""Snowman accessories, robot vacuum (top view + icon) and the closet (door frames + icon)."""
import math
from common import *

SM_DEFS = ''.join([
    lin('hatBlack', [(0, '#3a3f4a'), (0.35, '#1a1d24'), (1, '#07080b')], 0, 0, 1, 0),
    lin('hatTop', [(0, '#4a505c'), (1, '#16181e')]),
    lin('carrot', [(0, '#ffb04a'), (0.5, '#f57c1f'), (1, '#c4520c')]),
    lin('stick', [(0, '#7a5230'), (1, '#4a2f18')]),
    rad('coal', [(0, '#5a5e66'), (0.5, '#25272c'), (1, '#0b0c0e')], 0.35, 0.3, 0.7),
    lin('leaf', [(0, '#3fae4f'), (1, '#1d6b2a')]),
    rad('berry', [(0, '#ff8a8a'), (0.4, '#e01b24'), (1, '#8a0a10')], 0.35, 0.3, 0.7),
])

def knit(id, c1, c2, c3):
    return lin(id, [(0, c1), (0.55, c2), (1, c3)])

COLORS = {'red': ('#ff5a5f', '#d81e2b', '#8c0d16'), 'blue': ('#5aa2ff', '#2462d6', '#123a86'), 'green': ('#55d07a', '#1f9a48', '#0f5a29')}

def carrot():
    g = ('<path d="M2,5 C20,6 46,9 62,11 C46,13 20,16 2,17 C0,13 0,9 2,5 Z" fill="url(#carrot)" stroke="#8a3a08" stroke-width="0.9"/>'
         '<path d="M14,7.5 l2,3 M26,8.5 l-1.5,3 M38,9.4 l2,2 M20,15 l2,-2.5 M33,13.6 l-1.5,-2" stroke="#b5490b" stroke-width="0.9" stroke-linecap="round"/>'
         '<path d="M6,8 C20,8.5 40,10 54,11" stroke="#ffd8a0" stroke-width="1.2" opacity="0.6" fill="none" stroke-linecap="round"/>')
    return svg(64, 22, g, SM_DEFS)

def tophat():
    g = ('<ellipse cx="60" cy="96" rx="58" ry="11" fill="url(#hatBlack)" stroke="#000" stroke-width="1"/>'
         '<path d="M22,96 L26,22 C26,14 94,14 94,22 L98,96 C98,104 22,104 22,96 Z" fill="url(#hatBlack)" stroke="#000" stroke-width="1"/>'
         '<ellipse cx="60" cy="22" rx="34" ry="7" fill="url(#hatTop)" stroke="#000" stroke-width="0.8"/>'
         '<path d="M23.5,76 C40,82 80,82 96.5,76 L97.3,90 C80,96 40,96 22.8,90 Z" fill="#c8102e" stroke="#5a0010" stroke-width="0.8"/>'
         '<path d="M24,78 C40,84 80,84 96,78" stroke="#ff6a7a" stroke-width="1.2" fill="none" opacity="0.7"/>'
         '<path d="M36,24 L33,90" stroke="#fff" stroke-width="3" opacity="0.12" stroke-linecap="round"/>'
         # holly
         '<path d="M70,82 c6,-10 16,-12 22,-8 c-3,1 -4,4 -2,6 c-3,0 -5,2 -4,5 c-4,-2 -9,-1 -16,-3 z" fill="url(#leaf)" stroke="#0f3d17" stroke-width="0.7"/>'
         '<path d="M70,82 c-2,-10 4,-18 11,-20 c-1,3 0,5 3,6 c-2,2 -2,5 0,7 c-5,0 -9,3 -14,7 z" fill="url(#leaf)" stroke="#0f3d17" stroke-width="0.7"/>'
         '<circle cx="68" cy="82" r="4" fill="url(#berry)"/><circle cx="74" cy="85" r="3.6" fill="url(#berry)"/><circle cx="66" cy="88" r="3.4" fill="url(#berry)"/>')
    return svg(120, 110, g, SM_DEFS)

def beanie(col):
    c1, c2, c3 = COLORS[col]
    d = SM_DEFS + knit('kn', c1, c2, c3) + lin('knB', [(0, '#ffffff'), (1, '#d9dee8')])
    ribs = ''.join(f'<path d="M{60+k*8},{30+abs(k)*1.8} Q{60+k*8.6},{60} {60+k*9.2},{82}" stroke="{c3}" stroke-width="1.6" opacity="0.45" fill="none"/>' for k in range(-5, 6))
    g = (f'<path d="M8,84 C6,40 30,22 60,22 C90,22 114,40 112,84 Z" fill="url(#kn)" stroke="{c3}" stroke-width="1.2"/>' + ribs +
         '<path d="M22,50 C30,34 44,28 56,27" stroke="#fff" stroke-width="4" opacity="0.25" fill="none" stroke-linecap="round"/>'
         '<rect x="4" y="76" width="112" height="20" rx="9" fill="url(#knB)" stroke="#9aa3b5" stroke-width="1"/>' +
         ''.join(f'<path d="M{10+k*7},{79} l0,14" stroke="#b8c0ce" stroke-width="1.2" opacity="0.7"/>' for k in range(15)) +
         # pompom: fluffy
         ''.join(f'<circle cx="{60+12*math.cos(a):.1f}" cy="{14+11*math.sin(a):.1f}" r="7" fill="url(#knB)"/>' for a in [i * math.tau / 9 for i in range(9)]) +
         '<circle cx="60" cy="14" r="12" fill="url(#knB)" stroke="#c4cbd8" stroke-width="0.6"/><circle cx="55" cy="9" r="4" fill="#fff"/>')
    return svg(120, 100, g, d)

def scarf(col):
    c1, c2, c3 = COLORS[col]
    d = SM_DEFS + knit('kn', c1, c2, c3)
    stripes = ''.join(f'<path d="M{14+k*16},6 l0,24" stroke="#fff" stroke-width="5" opacity="0.85"/>' for k in range(6))
    g = (# hanging tail
         f'<path d="M70,18 C74,40 76,60 74,80 L92,82 C94,60 90,38 86,16 Z" fill="url(#kn)" stroke="{c3}" stroke-width="1"/>'
         '<path d="M75,40 L89,38 M75.5,52 L90,50 M75.6,64 L91,62" stroke="#fff" stroke-width="4" opacity="0.85"/>' +
         ''.join(f'<path d="M{75+k*3.4},81 l-0.6,7" stroke="{c2}" stroke-width="1.6" stroke-linecap="round"/>' for k in range(6)) +
         # wrap around the neck
         f'<path d="M4,10 C30,2 90,2 116,10 C118,18 117,26 114,30 C90,36 30,36 6,30 C2,24 2,16 4,10 Z" fill="url(#kn)" stroke="{c3}" stroke-width="1.1"/>'
         f'<clipPath id="wc"><path d="M4,10 C30,2 90,2 116,10 C118,18 117,26 114,30 C90,36 30,36 6,30 C2,24 2,16 4,10 Z"/></clipPath>'
         f'<g clip-path="url(#wc)">{stripes}</g>'
         '<path d="M12,12 C40,6 80,6 108,12" stroke="#fff" stroke-width="2" opacity="0.35" fill="none"/>'
         f'<path d="M62,6 C70,12 70,26 62,34" stroke="{c3}" stroke-width="1.2" fill="none" opacity="0.6"/>')
    return svg(120, 90, g, d)

def arm():
    g = ('<path d="M2,52 C30,42 60,26 104,8" stroke="#2e1a0a" stroke-width="6.5" stroke-linecap="round" fill="none"/>'
         '<path d="M2,52 C30,42 60,26 104,8" stroke="url(#stick)" stroke-width="4.6" stroke-linecap="round" fill="none"/>'
         '<path d="M70,22 C74,12 76,6 80,1" stroke="#2e1a0a" stroke-width="4" stroke-linecap="round" fill="none"/>'
         '<path d="M70,22 C74,12 76,6 80,1" stroke="url(#stick)" stroke-width="2.6" stroke-linecap="round" fill="none"/>'
         '<path d="M90,14 C96,16 102,20 108,20" stroke="#2e1a0a" stroke-width="3.6" stroke-linecap="round" fill="none"/>'
         '<path d="M90,14 C96,16 102,20 108,20" stroke="url(#stick)" stroke-width="2.2" stroke-linecap="round" fill="none"/>'
         '<path d="M40,36 C42,30 41,26 44,22" stroke="#2e1a0a" stroke-width="3.2" stroke-linecap="round" fill="none"/>'
         '<path d="M40,36 C42,30 41,26 44,22" stroke="url(#stick)" stroke-width="1.8" stroke-linecap="round" fill="none"/>'
         '<path d="M10,47 C30,40 55,28 95,11" stroke="#a8784a" stroke-width="1" opacity="0.6" fill="none" stroke-linecap="round"/>'
         # a little snow on the stick
         '<path d="M58,26 c3,-3 8,-4 10,-3" stroke="#fff" stroke-width="2.4" stroke-linecap="round" fill="none"/>')
    return svg(110, 60, g, SM_DEFS)

def coal():
    g = ('<path d="M7,1 C11,1 13,4 13,7 C13.5,11 10,13 7,13 C3,13 1,10 1,7 C1,3.5 3.5,1 7,1 Z" fill="url(#coal)"/>'
         '<circle cx="5" cy="4.6" r="1.4" fill="#9aa0aa" opacity="0.8"/>')
    return svg(14, 14, g, SM_DEFS)

# ---------------------------------------------------------------- robot vacuum (top view, facing right)
VAC_DEFS = ''.join([
    rad('vBody', [(0, '#5b6270'), (0.55, '#2b3039'), (0.9, '#181b21'), (1, '#0c0e12')], 0.42, 0.38, 0.62),
    lin('vBumper', [(0, '#e8ecf2'), (0.5, '#9aa3b1'), (1, '#5d6573')], 0, 0, 1, 1),
    rad('vLidar', [(0, '#7f8898'), (0.5, '#3a404b'), (1, '#1a1d23')], 0.35, 0.3, 0.7),
    rad('vLed', [(0, '#c9fbff'), (0.4, '#34d6ff'), (1, '#0a7bd6', 0)]),
    rad('vGloss', [(0, '#ffffff', 0.45), (1, '#ffffff', 0)]),
    rad('vShadow', [(0, '#000', 0.5), (1, '#000', 0)]),
])

def vacuum_top(R=46, pad=4):
    w = 2 * R + 2 * pad; c = w / 2
    brush = lambda bx, by, a0: ''.join(
        f'<path d="M{bx},{by} L{bx+math.cos(a0+k*math.tau/3)*11:.2f},{by+math.sin(a0+k*math.tau/3)*11:.2f}" stroke="#c9ced8" stroke-width="1.1" stroke-linecap="round" opacity="0.9"/>'
        for k in range(3)) + f'<circle cx="{bx}" cy="{by}" r="2.4" fill="#3a404b" stroke="#111" stroke-width="0.5"/>'
    g = (brush(c + R * 0.62, c - R * 0.72, 0.3) + brush(c + R * 0.62, c + R * 0.72, -0.3) +
         f'<circle cx="{c}" cy="{c}" r="{R}" fill="url(#vBody)" stroke="#07080a" stroke-width="1.2"/>'
         # front bumper arc (right side)
         f'<path d="M{c+R*math.cos(-1.25):.2f},{c+R*math.sin(-1.25):.2f} A{R},{R} 0 0 1 {c+R*math.cos(1.25):.2f},{c+R*math.sin(1.25):.2f} '
         f'L{c+(R-6)*math.cos(1.2):.2f},{c+(R-6)*math.sin(1.2):.2f} A{R-6},{R-6} 0 0 0 {c+(R-6)*math.cos(-1.2):.2f},{c+(R-6)*math.sin(-1.2):.2f} Z" fill="url(#vBumper)" stroke="#2a2f38" stroke-width="0.7"/>'
         f'<circle cx="{c}" cy="{c}" r="{R-9}" fill="none" stroke="#454c59" stroke-width="0.8"/>'
         f'<circle cx="{c}" cy="{c}" r="{R-10}" fill="none" stroke="#0c0e12" stroke-width="0.8" opacity="0.8"/>'
         # lidar turret, slightly towards the back
         f'<circle cx="{c-R*0.18}" cy="{c}" r="{R*0.27}" fill="url(#vLidar)" stroke="#07080a" stroke-width="0.9"/>'
         f'<circle cx="{c-R*0.18}" cy="{c}" r="{R*0.17}" fill="none" stroke="#5c6575" stroke-width="0.7"/>'
         f'<path d="M{c-R*0.18+R*0.27},{c-3} l3,0 0,6 -3,0 z" fill="#111"/>'
         # control buttons + LED ring
         f'<circle cx="{c+R*0.38}" cy="{c}" r="5.5" fill="url(#vLed)"/>'
         f'<circle cx="{c+R*0.38}" cy="{c}" r="3.6" fill="#1b1f26" stroke="#7fe6ff" stroke-width="0.9"/>'
         f'<circle cx="{c+R*0.38}" cy="{c-11}" r="2.4" fill="#262a33" stroke="#5d6573" stroke-width="0.6"/>'
         f'<circle cx="{c+R*0.38}" cy="{c+11}" r="2.4" fill="#262a33" stroke="#5d6573" stroke-width="0.6"/>'
         # gloss
         f'<ellipse cx="{c-R*0.3}" cy="{c-R*0.45}" rx="{R*0.55}" ry="{R*0.28}" transform="rotate(-25 {c-R*0.3} {c-R*0.45})" fill="url(#vGloss)"/>'
         f'<path d="M{c-R*0.8},{c+R*0.4} A{R*0.9},{R*0.9} 0 0 0 {c+R*0.2},{c+R*0.88}" stroke="#fff" stroke-width="1" opacity="0.15" fill="none"/>')
    return svg(w, w, g, VAC_DEFS)

def vacuum_icon():
    # 128x128 units: a glossy robot vacuum seen slightly from above, with a cleaning sparkle
    d = VAC_DEFS + lin('vSide', [(0, '#3a404b'), (1, '#0f1115')]) + rad('spark', [(0, '#ffffff'), (1, '#9fe8ff', 0)])
    g = ('<ellipse cx="64" cy="98" rx="54" ry="14" fill="url(#vShadow)"/>'
         '<path d="M10,66 L10,78 C10,96 118,96 118,78 L118,66 Z" fill="url(#vSide)" stroke="#07080a" stroke-width="1.4"/>'
         '<path d="M14,74 C30,88 98,88 114,74" stroke="#34d6ff" stroke-width="2" fill="none" opacity="0.8"/>'
         '<ellipse cx="64" cy="66" rx="54" ry="30" fill="url(#vBody)" stroke="#07080a" stroke-width="1.4"/>'
         '<path d="M14,70 C24,90 104,90 114,70 C110,80 94,88 64,88 C34,88 18,80 14,70 Z" fill="url(#vBumper)" opacity="0.9"/>'
         '<ellipse cx="64" cy="64" rx="44" ry="23" fill="none" stroke="#4b5260" stroke-width="1"/>'
         '<ellipse cx="54" cy="60" rx="15" ry="9" fill="url(#vLidar)" stroke="#07080a" stroke-width="1"/>'
         '<ellipse cx="54" cy="57" rx="10" ry="5" fill="#5c6575" opacity="0.6"/>'
         '<ellipse cx="84" cy="68" rx="8" ry="5" fill="url(#vLed)"/><ellipse cx="84" cy="68" rx="4.5" ry="2.8" fill="#1b1f26" stroke="#7fe6ff" stroke-width="1"/>'
         '<ellipse cx="44" cy="50" rx="30" ry="9" transform="rotate(-8 44 50)" fill="url(#vGloss)"/>'
         # sparkles
         '<path d="M104,18 l3,9 9,3 -9,3 -3,9 -3,-9 -9,-3 9,-3 z" fill="#ffffff" stroke="#7fe6ff" stroke-width="0.8"/>'
         '<path d="M20,22 l2,5 5,2 -5,2 -2,5 -2,-5 -5,-2 5,-2 z" fill="#ffffff" stroke="#7fe6ff" stroke-width="0.6"/>')
    return svg(128, 128, g, d)

# ---------------------------------------------------------------- closet
CL_DEFS = ''.join([
    lin('wood', [(0, '#8a5530'), (0.5, '#a86a3c'), (1, '#6e4122')], 0, 0, 1, 0),
    lin('woodV', [(0, '#b67a48'), (1, '#6a3e1f')]),
    lin('woodDark', [(0, '#5a3418'), (1, '#3a200e')]),
    lin('doorL', [(0, '#7c4a27'), (0.5, '#b07443'), (1, '#8a5630')], 0, 0, 1, 0),
    lin('panel', [(0, '#6e4122'), (0.5, '#9a6337'), (1, '#7a4a28')], 0, 0, 1, 1),
    rad('brass', [(0, '#fff3c4'), (0.45, '#e4b343'), (1, '#8a620e')], 0.35, 0.3, 0.7),
    lin('inside', [(0, '#1e120a'), (1, '#3a2414')]),
    rad('floorSh', [(0, '#000', 0.45), (1, '#000', 0)]),
])

def grain(x0, y0, x1, y1, seed, n=7, op=0.18):
    import random
    r = random.Random(seed); out = ''
    for k in range(n):
        x = x0 + (k + 0.5) * (x1 - x0) / n + r.uniform(-2, 2)
        out += f'<path d="M{x:.1f},{y0} C{x+r.uniform(-3,3):.1f},{y0+(y1-y0)*0.3:.1f} {x+r.uniform(-3,3):.1f},{y0+(y1-y0)*0.7:.1f} {x+r.uniform(-1.5,1.5):.1f},{y1}" stroke="#3a1f0c" stroke-width="0.6" opacity="{op}" fill="none"/>'
    return out

def closet(open_):
    w, h = 170, 240
    bx, bw, top, bot = 25, 120, 22, h - 8
    ix, iw, it, ib = bx + 6, bw - 12, top + 6, bot - 12
    g = [f'<ellipse cx="{w/2}" cy="{bot+1}" rx="{bw*0.66}" ry="7" fill="url(#floorSh)"/>']
    # feet
    g.append(f'<path d="M{bx+4},{bot-2} l8,0 -1,7 -6,0 z M{bx+bw-12},{bot-2} l8,0 -1,7 -6,0 z" fill="url(#woodDark)"/>')
    # carcass
    g.append(f'<rect x="{bx}" y="{top}" width="{bw}" height="{bot-6-top}" fill="url(#wood)" stroke="#2e180a" stroke-width="1"/>')
    g.append(grain(bx, top, bx + bw, bot - 6, 1, 10, 0.12))
    # crown moulding
    g.append(f'<path d="M{bx-8},{top} L{bx+bw+8},{top} L{bx+bw+4},{top-6} L{bx+bw+6},{top-9} L{bx+bw+2},{top-13} L{bx-2},{top-13} L{bx-6},{top-9} L{bx-4},{top-6} Z" fill="url(#woodV)" stroke="#2e180a" stroke-width="1"/>')
    g.append(f'<path d="M{bx-6},{top-3} L{bx+bw+6},{top-3}" stroke="#d9a068" stroke-width="1" opacity="0.6"/>')
    # plinth
    g.append(f'<rect x="{bx-4}" y="{bot-9}" width="{bw+8}" height="9" rx="1.5" fill="url(#woodV)" stroke="#2e180a" stroke-width="1"/>')
    # interior
    g.append(f'<rect x="{ix}" y="{it}" width="{iw}" height="{ib-it}" fill="url(#inside)"/>')
    if open_ > 0.05:
        g.append(f'<path d="M{ix+4},{it+14} L{ix+iw-4},{it+14}" stroke="#cfd3da" stroke-width="2"/>')
        cols = [('#e0444d', '#9c1d26'), ('#4f86e8', '#1f4fa8'), ('#f5cf4a', '#b38a12'), ('#4fb36e', '#1f6e3a')]
        for i, (c1, c2) in enumerate(cols):
            hx = ix + 16 + i * 24; ln = 75 + (i % 2) * 12
            g.append(f'<linearGradient id="cl{i}" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="{c2}"/><stop offset="0.5" stop-color="{c1}"/><stop offset="1" stop-color="{c2}"/></linearGradient>')
            g.append(f'<path d="M{hx},{it+14} l0,5 M{hx-9},{it+23} L{hx},{it+19} L{hx+9},{it+23}" stroke="#cfd3da" stroke-width="1.2" fill="none"/>')
            g.append(f'<path d="M{hx-9},{it+23} L{hx+9},{it+23} L{hx+11},{it+ln} L{hx-11},{it+ln} Z" fill="url(#cl{i})" stroke="#1a0f08" stroke-width="0.6"/>')
        g.append(f'<rect x="{ix+6}" y="{ib-22}" width="{iw-12}" height="9" rx="2" fill="#7a6a62"/><rect x="{ix+10}" y="{ib-13}" width="{iw-20}" height="10" rx="2" fill="#5d6b82"/>')
        g.append(f'<rect x="{ix}" y="{it}" width="{iw}" height="{ib-it}" fill="url(#inside)" opacity="{0.55*(1-open_):.2f}"/>')
    # doors
    dw = bw / 2 - 4
    for side in (0, 1):
        hinge = bx + 2 if side == 0 else bx + bw - 2
        ang = open_ * 1.9
        wproj = dw * math.cos(ang)
        x0, x1 = hinge, (hinge + wproj if side == 0 else hinge - wproj)
        if abs(x1 - x0) < 1.5: x1 = x0 + (1.5 if side == 0 else -1.5)
        skew = math.sin(ang) * 10
        yt, yb = it - 2, ib + 2
        inner = wproj < 0
        quad = P((x0, yt), (x1, yt - skew), (x1, yb + skew), (x0, yb))
        fill = 'url(#woodDark)' if inner else 'url(#doorL)'
        g.append(f'<polygon points="{quad}" fill="{fill}" stroke="#2e180a" stroke-width="1"/>')
        if not inner and abs(x1 - x0) > 10:
            # raised panels drawn in the door's projected frame
            def pt(u, v):
                x = x0 + (x1 - x0) * u
                ytop = yt + (-skew) * u; ybot = yb + skew * u
                return x, ytop + (ybot - ytop) * v
            for (v0, v1) in [(0.06, 0.46), (0.54, 0.94)]:
                q = P(pt(0.18, v0), pt(0.82, v0), pt(0.82, v1), pt(0.18, v1))
                g.append(f'<polygon points="{q}" fill="url(#panel)" stroke="#3a200e" stroke-width="0.9"/>')
                q2 = P(pt(0.22, v0 + 0.015), pt(0.78, v0 + 0.015), pt(0.78, v0 + 0.03), pt(0.22, v0 + 0.03))
                g.append(f'<polygon points="{q2}" fill="#e0a872" opacity="0.4"/>')
            kx, ky = pt(0.88, 0.5)
            g.append(f'<circle cx="{kx:.1f}" cy="{ky:.1f}" r="3.4" fill="url(#brass)" stroke="#5a3e08" stroke-width="0.6"/>')
            g.append(f'<circle cx="{kx-1:.1f}" cy="{ky-1:.1f}" r="1" fill="#fff" opacity="0.8"/>')
    # gloss stripe on the carcass sides
    g.append(f'<rect x="{bx+1}" y="{top+1}" width="3" height="{bot-8-top}" fill="#fff" opacity="0.12"/>')
    return svg(w, h, ''.join(g), CL_DEFS)

def closet_icon():
    import re
    s = closet(0.32)
    # crop to the wardrobe and square it: wrap the closet in a 128 viewBox
    inner = re.search(r'<defs>(.*)</defs>(.*)</svg>', s, re.S)
    body = f'<g transform="translate(17.5,-4.5) scale(0.555)">{inner.group(2)}</g>'
    return svg(128, 128, body, inner.group(1))

if __name__ == '__main__':
    import common
    from PIL import Image
    common.RS = 4
    o = Image.new('RGBA', (1500, 560), (40, 60, 110, 255))
    x = 0
    for name, f in [('carrot', carrot), ('tophat', tophat), ('beanie', lambda: beanie('red')), ('scarf', lambda: scarf('blue')), ('arm', arm), ('coal', coal)]:
        im = render(f()); o.alpha_composite(im, (x, 0)); x += im.width + 10
    common.RS = 2
    x = 0
    for f in [vacuum_top, vacuum_icon, closet_icon] + [lambda k=k: closet(k / 4) for k in range(5)]:
        im = render(f()); o.alpha_composite(im, (x, 560 - im.height)); x += im.width + 6
    o.save('/tmp/props.png')
