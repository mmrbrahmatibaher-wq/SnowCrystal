"""Penguin (side/three-quarter view, facing right): 4 waddle frames + belly slide."""
import math
from common import *

W, H = 40, 48
DEFS = ''.join([
    lin('pgBack', [(0, '#3d4f70'), (0.5, '#1f2a3f'), (1, '#121a29')], 0, 0, 1, 1),
    lin('pgBelly', [(0, '#ffffff'), (0.7, '#eef2f8'), (1, '#c9d3e2')], 0, 0, 0, 1),
    rad('pgChest', [(0, '#ffd34d', 0.95), (0.6, '#ffb52e', 0.55), (1, '#ffb52e', 0)]),
    lin('pgBeak', [(0, '#ffb347'), (1, '#e0641a')]),
    lin('pgFoot', [(0, '#ffab3d'), (1, '#d9661a')]),
    lin('pgFlip', [(0, '#2b3a55'), (1, '#0e1522')], 0, 0, 1, 1),
    rad('pgShine', [(0, '#ffffff', 0.55), (1, '#ffffff', 0)]),
])
OUT = '#0a0f18'

def penguin(tilt=0.0, lift=0.0, flip=0.3, step=0):
    g = []
    cx, base = 20, 46
    g.append(f'<g transform="rotate({tilt:.2f} {cx} {base})">')
    # far flipper
    g.append(f'<ellipse cx="13" cy="27" rx="3" ry="9" transform="rotate({20+flip*25:.1f} 13 20)" fill="#0e1522"/>')
    # body
    body = ('M20,4 C27,4 31,9 31,15 C31,18 30,20 31,23 C34,30 34,38 30,42 C27,45.5 13,45.5 10,42 '
            'C6,38 6,30 9,23 C10,20 9,17 9,14 C9,8 13,4 20,4 Z')
    g.append(f'<path d="{body}" fill="url(#pgBack)" stroke="{OUT}" stroke-width="0.8"/>')
    # white belly + face mask
    g.append('<path d="M24,13 C28,13 30,16 29.5,20 C29,23 31,27 31.5,32 C32,38 29,43 23,43.5 C17,44 14,40 15,34 C16,28 19,24 19.5,20 C20,16 21,13 24,13 Z" fill="url(#pgBelly)"/>')
    g.append('<path d="M22,8 C26,7 29,9 29.6,12.5 C28,14 25,14 23,12.5 C21.5,11 21,9.5 22,8 Z" fill="#fff" opacity="0.95"/>')
    # yellow chest blush
    g.append('<path d="M21.5,11 C23.5,12 24,15 23,18 C21.5,17 20.5,14 21.5,11 Z" fill="url(#pgChest)"/>')
    g.append('<ellipse cx="26" cy="18.5" rx="4.5" ry="2.6" fill="#ffe8a0" opacity="0.45"/>')
    # rim light on the back
    g.append('<path d="M14,8 C11,11 10.5,15 11,19" fill="none" stroke="#7d93bf" stroke-width="1.1" opacity="0.6" stroke-linecap="round"/>')
    g.append('<ellipse cx="17" cy="9" rx="3.5" ry="2.2" fill="url(#pgShine)"/>')
    # eye
    g.append('<ellipse cx="25" cy="10" rx="1.9" ry="2.2" fill="#0b0b10"/><circle cx="25.7" cy="9.2" r="0.75" fill="#fff"/><circle cx="24.5" cy="10.9" r="0.35" fill="#fff" opacity="0.7"/>')
    # cheek
    g.append('<ellipse cx="26.8" cy="13.4" rx="1.8" ry="1.1" fill="#ff8fa0" opacity="0.65"/>')
    # beak
    g.append('<path d="M28.5,10.5 C31,10 34.5,11 36,12.4 C34,13.6 31,13.8 28.6,13.2 Z" fill="url(#pgBeak)" stroke="#9c4410" stroke-width="0.45"/>')
    g.append('<path d="M29,12.2 L35.2,12.5" stroke="#9c4410" stroke-width="0.35" opacity="0.7"/>')
    # near flipper
    g.append(f'<path d="M13,19 C9,23 8,30 9.5,36 C11,33 14,27 15.5,21 Z" transform="rotate({-flip*28:.1f} 14 19)" fill="url(#pgFlip)" stroke="{OUT}" stroke-width="0.6"/>')
    g.append('</g>')
    # feet (not tilted; one lifts)
    for k, (fx, up) in enumerate([(16, lift if step == 0 else 0), (24, lift if step == 1 else 0)]):
        g.append(f'<path d="M{fx-5:.2f},{base-up:.2f} C{fx-4:.2f},{base-3-up:.2f} {fx+2:.2f},{base-3.5-up:.2f} {fx+7:.2f},{base-1.5-up:.2f} '
                 f'C{fx+6:.2f},{base-0.3-up:.2f} {fx+4:.2f},{base+0.6-up:.2f} {fx:.2f},{base+0.6-up:.2f} Z" fill="url(#pgFoot)" stroke="#8a3c0c" stroke-width="0.5"/>')
    return svg(W, H, ''.join(g), DEFS)

def slide():
    g = []
    w, h = 50, 26
    g.append('<g transform="translate(0,0)">')
    g.append('<path d="M4,15 C2,13 1,11 2,10 C4,11 7,13 8,15 Z" fill="url(#pgFoot)" stroke="#8a3c0c" stroke-width="0.5"/>')
    g.append('<path d="M3,18 C1,17 0.5,15.5 1,14.5 C3,15 6,16.5 7,18 Z" fill="url(#pgFoot)" stroke="#8a3c0c" stroke-width="0.5"/>')
    body = 'M6,15 C6,9 14,6 24,6 C34,6 40,6 43,9 C47,12 47,17 43,20 C38,23.5 16,24 10,21 C7,19.5 6,17.5 6,15 Z'
    g.append(f'<path d="{body}" fill="url(#pgBack)" stroke="{OUT}" stroke-width="0.8"/>')
    g.append('<path d="M10,19 C16,22.5 36,22.5 42,19.5 C44,18 44,16 42.5,15 C36,17 18,17.5 10,16 Z" fill="url(#pgBelly)"/>')
    g.append('<path d="M38,10 C41,9 44,10 45,12.6 C43,14 40,14 38.5,12.6 Z" fill="#fff"/>')
    g.append('<ellipse cx="38" cy="14.5" rx="4" ry="2.4" fill="url(#pgChest)"/>')
    g.append('<ellipse cx="40.5" cy="10.8" rx="1.4" ry="1.6" fill="#0b0b10"/><circle cx="41" cy="10.2" r="0.55" fill="#fff"/>')
    g.append('<path d="M44,11 C46.5,10.6 49,11.6 49.8,12.6 C48,13.5 46,13.6 44,13 Z" fill="url(#pgBeak)" stroke="#9c4410" stroke-width="0.45"/>')
    g.append('<path d="M26,11 C20,10 14,10.5 9,12.5 C14,13.5 20,13.5 26,13 Z" fill="url(#pgFlip)" stroke="{0}" stroke-width="0.6"/>'.format(OUT))
    g.append('<ellipse cx="22" cy="8" rx="8" ry="1.4" fill="#7d93bf" opacity="0.45"/>')
    # snow spray under the belly
    for i, (x, y, r) in enumerate([(9, 22, 1.4), (5, 21, 1.1), (2.5, 19.5, 0.8), (12, 23.5, 1.0)]):
        g.append(f'<circle cx="{x}" cy="{y}" r="{r}" fill="#ffffff" opacity="0.85"/>')
    g.append('</g>')
    return svg(w, h, ''.join(g), DEFS)

FRAMES = [dict(tilt=-7, lift=1.6, flip=0.2, step=0), dict(tilt=0, lift=0, flip=0.5, step=0),
          dict(tilt=7, lift=1.6, flip=0.2, step=1), dict(tilt=0, lift=0, flip=0.5, step=1)]

if __name__ == '__main__':
    import common
    common.RS = 6
    from PIL import Image
    o = Image.new('RGBA', (5 * 300, 300), (40, 60, 110, 255))
    for i, f in enumerate(FRAMES): o.alpha_composite(render(penguin(**f)), (i * 300, 0))
    o.alpha_composite(render(slide()), (4 * 300 - 20, 100))
    o.save('/tmp/peng.png')
