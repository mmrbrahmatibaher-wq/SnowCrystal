"""Santa's sleigh and a galloping reindeer team (side view, facing right)."""
import math
from common import *

OUT = '#3b200e'   # warm dark outline

DEFS = ''.join([
    lin('rdBody', [(0, '#5e3519'), (0.45, '#8b5a2f'), (0.8, '#a8763f'), (1, '#c99d66')]),
    lin('rdFar', [(0, '#4a2914'), (1, '#6e4524')]),
    lin('rdLeg', [(0, '#7a4c26'), (1, '#4f2e15')], 0, 0, 1, 0),
    lin('rdHead', [(0, '#6b4020'), (0.6, '#946234'), (1, '#b88a55')]),
    lin('antler', [(0, '#f0dcb4'), (1, '#b8915c')]),
    rad('rudGlow', [(0, '#ff6a5a', 0.95), (0.35, '#ff2a2a', 0.55), (1, '#ff0000', 0)]),
    rad('rudNose', [(0, '#ffb3a8'), (0.35, '#ff3b30'), (1, '#b3000c')], 0.4, 0.35, 0.6),
    rad('bell', [(0, '#fff6c8'), (0.4, '#f7c948'), (1, '#a8740e')], 0.35, 0.3, 0.7),
    lin('harness', [(0, '#e0303a'), (1, '#8c0f18')]),
    lin('sleighRed', [(0, '#f04a4f'), (0.35, '#d41f2a'), (1, '#7d0c14')]),
    lin('sleighIn', [(0, '#5c0a10'), (1, '#8e1119')]),
    lin('gold', [(0, '#fff1b0'), (0.35, '#f5c542'), (1, '#a3700f')]),
    lin('goldH', [(0, '#a3700f'), (0.5, '#ffe58a'), (1, '#a3700f')], 0, 0, 1, 0),
    lin('coat', [(0, '#ff4d4f'), (0.5, '#d61e28'), (1, '#8f0d16')], 0, 0, 1, 1),
    lin('fur', [(0, '#ffffff'), (1, '#d5dbe6')]),
    rad('beard', [(0, '#ffffff'), (0.7, '#eef1f6'), (1, '#c9d0dc')], 0.4, 0.3, 0.75),
    rad('skin', [(0, '#ffe0c9'), (0.7, '#f6c09e'), (1, '#e3a07c')], 0.4, 0.35, 0.7),
    rad('cheek', [(0, '#ff7f7f', 0.8), (1, '#ff7f7f', 0)]),
    lin('sack', [(0, '#b98a52'), (0.6, '#8a5d2c'), (1, '#5e3c17')], 0, 0, 1, 1),
    lin('glove', [(0, '#3c5a2e'), (1, '#1e3317')]),
    lin('boxG', [(0, '#3fb36b'), (1, '#1d6e3c')]),
    lin('boxB', [(0, '#4f8ff7'), (1, '#1f4fb0')]),
    lin('boxY', [(0, '#ffd75e'), (1, '#d39b12')]),
])

def reindeer(cx, cy, phase, rudolph=False, flip_far=True):
    """One reindeer centred on its body at (cx, cy). phase 0..1 drives the gallop."""
    t = phase * math.tau
    bob = math.sin(t * 2) * 1.2
    cy += bob
    pitch = math.sin(t) * 0.06           # body rocks with the stride
    g = []
    # --- leg poses (rotary gallop): front pair reaches forward and folds, hind pair pushes back
    def U(off):
        return 0.5 + 0.5 * math.sin(t + off)          # 1 = fully stretched, 0 = gathered
    def lerp(a, b, k): return a + (b - a) * k
    def front(off):
        u = U(off); up = lerp(0.1, 1.15, u)
        return up, up - lerp(2.2, 0.15, u)            # knee tucks the hoof under the chest when gathered
    def hind(off):
        u = U(off); up = lerp(0.55, -0.95, u)
        return up, up - lerp(1.0, 0.35, u)
    def leg(hx, hy, a1, a2, far, thick):
        col = 'url(#rdFar)' if far else 'url(#rdLeg)'
        path, k, f = limb(hx, hy, a1, 11.5, a2, 11.5, thick, 3.4, 2.6)
        out = f'<path d="{path}" fill="{col}" stroke="{OUT}" stroke-width="0.7" stroke-linejoin="round"/>'
        # hoof
        dx, dy = f[0] - k[0], f[1] - k[1]; n = math.hypot(dx, dy) or 1
        hx2, hy2 = f[0] + dx / n * 1.6, f[1] + dy / n * 1.6
        out += f'<ellipse cx="{hx2:.2f}" cy="{hy2:.2f}" rx="2.1" ry="1.6" transform="rotate({-math.degrees(math.atan2(dx, dy)):.1f} {hx2:.2f} {hy2:.2f})" fill="#2a1a10"/>'
        # white fetlock tuft
        out += f'<circle cx="{f[0]:.2f}" cy="{f[1]:.2f}" r="1.5" fill="#efe3cf" opacity="0.9"/>'
        return out
    body_t = f'rotate({math.degrees(pitch):.2f} {cx:.2f} {cy:.2f})'
    # far legs (behind the body)
    a, b = front(0.5); g.append(f'<g transform="{body_t}">' + leg(cx + 12, cy + 3, a, b, True, 4.6))
    a, b = hind(0.5); g.append(leg(cx - 14, cy + 2, a, b, True, 6.0) + '</g>')
    # tail
    g.append(f'<g transform="{body_t}"><path d="M{cx-21:.2f},{cy-4:.2f} c-4,-3 -6,-1 -5,2 c1,2 3,3 5,1 z" fill="#f5ecdc" stroke="{OUT}" stroke-width="0.6"/>')
    # body
    g.append(f'<path d="M{cx-20:.2f},{cy-3:.2f} C{cx-21:.2f},{cy-10:.2f} {cx-10:.2f},{cy-11:.2f} {cx+2:.2f},{cy-10:.2f} '
             f'C{cx+12:.2f},{cy-10:.2f} {cx+19:.2f},{cy-9:.2f} {cx+20:.2f},{cy-2:.2f} C{cx+21:.2f},{cy+6:.2f} {cx+14:.2f},{cy+9:.2f} {cx+6:.2f},{cy+8:.2f} '
             f'C{cx-2:.2f},{cy+9:.2f} {cx-10:.2f},{cy+10:.2f} {cx-17:.2f},{cy+7:.2f} C{cx-21:.2f},{cy+5:.2f} {cx-20:.2f},{cy+1:.2f} {cx-20:.2f},{cy-3:.2f} Z" '
             f'fill="url(#rdBody)" stroke="{OUT}" stroke-width="0.8"/>')
    # belly + rump highlights
    g.append(f'<ellipse cx="{cx-1:.2f}" cy="{cy+5.5:.2f}" rx="13" ry="3.2" fill="#e8d2ad" opacity="0.85"/>')
    g.append(f'<ellipse cx="{cx-4:.2f}" cy="{cy-7:.2f}" rx="12" ry="2" fill="#c08a52" opacity="0.55"/>')
    g.append(f'<ellipse cx="{cx-16:.2f}" cy="{cy-1:.2f}" rx="4" ry="5" fill="#f2e6d0" opacity="0.7"/>')
    # neck + head
    nx, ny = cx + 15, cy - 6
    g.append(f'<path d="M{cx+10:.2f},{cy-8:.2f} C{cx+14:.2f},{cy-16:.2f} {cx+18:.2f},{cy-20:.2f} {cx+22:.2f},{cy-22:.2f} '
             f'L{cx+27:.2f},{cy-17:.2f} C{cx+24:.2f},{cy-12:.2f} {cx+22:.2f},{cy-6:.2f} {cx+19:.2f},{cy+1:.2f} Z" fill="url(#rdBody)" stroke="{OUT}" stroke-width="0.8"/>')
    # chest ruff
    g.append(f'<path d="M{cx+18:.2f},{cy-8:.2f} q3,3 1,7 q-2,-1 -3,-3 q1,-2 2,-4 z" fill="#f0e2c8" opacity="0.9"/>')
    hx, hy = cx + 27, cy - 22
    # antlers (behind head)
    def antler(bx, by, sgn, col='url(#antler)'):
        d = (f'M{bx:.2f},{by:.2f} C{bx-2*sgn:.2f},{by-6:.2f} {bx-6*sgn:.2f},{by-10:.2f} {bx-10*sgn:.2f},{by-12:.2f} '
             f'M{bx-2.5*sgn:.2f},{by-5:.2f} L{bx+1*sgn:.2f},{by-10:.2f} '
             f'M{bx-6*sgn:.2f},{by-9.5:.2f} L{bx-5*sgn:.2f},{by-15:.2f} '
             f'M{bx-8.5*sgn:.2f},{by-11.2:.2f} L{bx-12.5*sgn:.2f},{by-15.5:.2f}')
        return (f'<path d="{d}" fill="none" stroke="{OUT}" stroke-width="2.6" stroke-linecap="round"/>'
                f'<path d="{d}" fill="none" stroke="{col}" stroke-width="1.5" stroke-linecap="round"/>')
    g.append(antler(hx - 1, hy - 3, -1, '#a98557'))
    g.append(antler(hx - 3, hy - 3, 1))
    # ear
    g.append(f'<path d="M{hx-4:.2f},{hy-2:.2f} c-6,-3 -9,-1 -9,1 c3,2 6,2 9,0 z" fill="#8b5a2f" stroke="{OUT}" stroke-width="0.6"/>')
    g.append(f'<path d="M{hx-5:.2f},{hy-1.6:.2f} c-4,-1.6 -6,-0.6 -7,0.6 c2,1 4,1 7,-0.6 z" fill="#e7b9a0"/>')
    # head with muzzle
    g.append(f'<path d="M{hx-6:.2f},{hy+1:.2f} C{hx-6:.2f},{hy-5:.2f} {hx:.2f},{hy-6:.2f} {hx+3:.2f},{hy-4:.2f} '
             f'C{hx+7:.2f},{hy-2:.2f} {hx+11:.2f},{hy+1:.2f} {hx+11:.2f},{hy+4:.2f} C{hx+11:.2f},{hy+7:.2f} {hx+6:.2f},{hy+7:.2f} {hx+2:.2f},{hy+6:.2f} '
             f'C{hx-2:.2f},{hy+6:.2f} {hx-6:.2f},{hy+5:.2f} {hx-6:.2f},{hy+1:.2f} Z" fill="url(#rdHead)" stroke="{OUT}" stroke-width="0.8"/>')
    g.append(f'<ellipse cx="{hx+7:.2f}" cy="{hy+4.6:.2f}" rx="4" ry="2.2" fill="#d9bb93" opacity="0.8"/>')
    # eye
    g.append(f'<ellipse cx="{hx+1.5:.2f}" cy="{hy-1:.2f}" rx="1.5" ry="1.7" fill="#1a0f08"/><circle cx="{hx+2:.2f}" cy="{hy-1.6:.2f}" r="0.55" fill="#fff"/>')
    g.append(f'<path d="M{hx-0.5:.2f},{hy-3:.2f} q2,-1.2 4,0" fill="none" stroke="{OUT}" stroke-width="0.5" stroke-linecap="round"/>')
    # nose
    if rudolph:
        g.append(f'<circle cx="{hx+11:.2f}" cy="{hy+3:.2f}" r="8" fill="url(#rudGlow)"/>')
        g.append(f'<circle cx="{hx+11:.2f}" cy="{hy+3:.2f}" r="2.6" fill="url(#rudNose)" stroke="#6d0008" stroke-width="0.5"/>')
        g.append(f'<circle cx="{hx+10.2:.2f}" cy="{hy+2.1:.2f}" r="0.8" fill="#fff" opacity="0.9"/>')
    else:
        g.append(f'<ellipse cx="{hx+10.6:.2f}" cy="{hy+3.2:.2f}" rx="1.6" ry="1.3" fill="#24150c"/><circle cx="{hx+10.1:.2f}" cy="{hy+2.7:.2f}" r="0.45" fill="#fff" opacity="0.6"/>')
    # near legs (in front of the body)
    a, b = front(0.0); g.append(leg(cx + 12, cy + 3, a, b, False, 4.8))
    a, b = hind(0.0); g.append(leg(cx - 14, cy + 2, a, b, False, 6.4))
    g.append(f'<ellipse cx="{cx-13:.2f}" cy="{cy+0.5:.2f}" rx="6.5" ry="7.5" fill="url(#rdBody)" stroke="{OUT}" stroke-width="0.5" stroke-opacity="0.35"/>')
    g.append(f'<ellipse cx="{cx+11:.2f}" cy="{cy+1:.2f}" rx="4.6" ry="6.5" fill="url(#rdBody)" stroke="{OUT}" stroke-width="0.5" stroke-opacity="0.35"/>')
    # harness: chest strap + bells, and a belly band
    g.append(f'<path d="M{cx+9:.2f},{cy-9:.2f} C{cx+13:.2f},{cy-5:.2f} {cx+15:.2f},{cy+2:.2f} {cx+13:.2f},{cy+8:.2f}" fill="none" stroke="{OUT}" stroke-width="3.6"/>'
             f'<path d="M{cx+9:.2f},{cy-9:.2f} C{cx+13:.2f},{cy-5:.2f} {cx+15:.2f},{cy+2:.2f} {cx+13:.2f},{cy+8:.2f}" fill="none" stroke="url(#harness)" stroke-width="2.6"/>')
    g.append(f'<path d="M{cx-3:.2f},{cy-10:.2f} L{cx-4:.2f},{cy+9:.2f}" stroke="{OUT}" stroke-width="3.4"/><path d="M{cx-3:.2f},{cy-10:.2f} L{cx-4:.2f},{cy+9:.2f}" stroke="url(#harness)" stroke-width="2.4"/>')
    for k, (bx, by) in enumerate([(cx + 13.6, cy - 3), (cx + 14.2, cy + 2), (cx + 13, cy + 6.5)]):
        g.append(f'<circle cx="{bx:.2f}" cy="{by:.2f}" r="1.5" fill="url(#bell)" stroke="#7a5208" stroke-width="0.35"/>')
    g.append(f'<circle cx="{cx-3.5:.2f}" cy="{cy-1:.2f}" r="1.6" fill="url(#bell)" stroke="#7a5208" stroke-width="0.35"/>')
    g.append(f'<path d="M{cx-17:.2f},{cy-3:.2f} q3,-3 7,-1" fill="none" stroke="#c99d66" stroke-width="1" opacity="0.7" stroke-linecap="round"/>')
    g.append('</g>')
    harness_pt = (cx + 12, cy - 1)
    return ''.join(g), harness_pt

def sleigh(ox, oy, wave=0.0):
    """Sleigh with Santa; (ox, oy) is the top-left of a 130x86 box."""
    g = []
    T = lambda d: d  # paths written in local coords; group translated
    g.append(f'<g transform="translate({ox:.2f},{oy:.2f})">')
    # sack of presents (behind Santa)
    g.append('<path d="M14,40 C8,28 12,14 24,10 C34,7 44,14 46,26 C47,34 44,40 40,42 Z" fill="url(#sack)" stroke="#3b2410" stroke-width="0.9"/>')
    g.append('<path d="M18,22 C22,18 28,17 32,19" fill="none" stroke="#d9b07a" stroke-width="1.2" opacity="0.7" stroke-linecap="round"/>')
    g.append('<path d="M24,30 C27,27 31,27 34,29" fill="none" stroke="#5e3c17" stroke-width="0.9" opacity="0.6" stroke-linecap="round"/>')
    # presents peeking out of the sack
    g.append('<g transform="rotate(-12 26 10)"><rect x="19" y="2" width="13" height="11" rx="1.2" fill="url(#boxG)" stroke="#123d22" stroke-width="0.7"/>'
             '<rect x="24.6" y="2" width="2" height="11" fill="#ffd34d"/><path d="M25.6,2 c-3,-4 -6,-2 -4,0 z M25.6,2 c3,-4 6,-2 4,0 z" fill="#ffd34d" stroke="#a37a10" stroke-width="0.4"/></g>')
    g.append('<g transform="rotate(10 38 8)"><rect x="32" y="1" width="11" height="12" rx="1.2" fill="url(#boxB)" stroke="#132e6b" stroke-width="0.7"/>'
             '<rect x="32" y="6" width="11" height="2" fill="#fff"/><rect x="36.6" y="1" width="2" height="12" fill="#fff"/></g>')
    g.append('<rect x="9" y="12" width="10" height="9" rx="1" transform="rotate(-25 14 16)" fill="url(#boxY)" stroke="#8a620a" stroke-width="0.7"/>')
    # Santa: torso
    g.append('<path d="M50,44 C48,30 52,18 64,16 C76,15 82,24 82,36 L82,46 Z" fill="url(#coat)" stroke="#5a0710" stroke-width="0.9"/>')
    g.append('<path d="M66,18 L66,44" stroke="#f3f5f9" stroke-width="3.2"/>')                     # coat fur strip
    g.append('<rect x="50" y="36" width="32" height="4.4" fill="#1c1414"/><rect x="62.5" y="35.3" width="7" height="5.8" rx="1" fill="none" stroke="url(#gold)" stroke-width="1.4"/>')
    # arm reaching forward with the reins
    ang = -8 + wave * 6
    g.append(f'<g transform="rotate({ang:.1f} 74 24)"><path d="M70,22 C80,22 90,25 96,30 L94,35 C88,32 80,31 72,31 Z" fill="url(#coat)" stroke="#5a0710" stroke-width="0.9"/>'
             '<ellipse cx="94.5" cy="32.5" rx="3" ry="4.2" transform="rotate(-30 94.5 32.5)" fill="url(#fur)"/>'
             '<circle cx="98.5" cy="34" r="3.6" fill="url(#glove)" stroke="#0f1c0b" stroke-width="0.6"/></g>')
    # head
    g.append('<circle cx="70" cy="7" r="8.4" fill="url(#skin)" stroke="#9c5b3c" stroke-width="0.6"/>')
    g.append('<path d="M58,6 C57,14 60,24 68,27 C76,28 82,22 82,13 C80,15 77,15 76,12 C73,15 66,15 63,11 C61,11 59,9 58,6 Z" fill="url(#beard)" stroke="#a9b2c2" stroke-width="0.6"/>')
    g.append('<path d="M66,11 C68,9 71,9 72,11 C74,9 77,9 79,11 C77,13.5 74,13 72,12 C70,13 67,13.5 66,11 Z" fill="#fff" stroke="#b8c0cc" stroke-width="0.4"/>')  # moustache
    g.append('<circle cx="75.6" cy="9" r="2.1" fill="#f19a86" stroke="#b5604c" stroke-width="0.4"/><circle cx="75" cy="8.3" r="0.6" fill="#fff" opacity="0.8"/>')  # nose
    g.append('<circle cx="76" cy="12" r="3" fill="url(#cheek)"/>')
    g.append('<path d="M70.5,4.4 q1.6,-1.4 3.2,0" fill="none" stroke="#2a1a14" stroke-width="0.9" stroke-linecap="round"/>')  # happy closed eye
    g.append('<path d="M69,1.6 q2.6,-1.6 5.4,-0.2" fill="none" stroke="#fff" stroke-width="1.5" stroke-linecap="round"/>')    # eyebrow
    # hat: floppy cone falling backwards with fur band and pompom
    g.append('<path d="M61,2 C61,-7 70,-10 78,-4 L79,1 C72,-3 66,-3 61,2 Z" fill="url(#coat)" stroke="#5a0710" stroke-width="0.8"/>')
    g.append('<path d="M62,-2 C58,-9 52,-10 47,-6 C51,-6 54,-4 56,-1 Z" fill="url(#coat)" stroke="#5a0710" stroke-width="0.8"/>')
    g.append('<path d="M59.5,2.6 C64,-1.5 73,-2 80,1.6 L80,4.6 C73,1.4 65,1.6 60,5.4 Z" fill="url(#fur)" stroke="#b8c0cc" stroke-width="0.5"/>')
    g.append('<circle cx="46.5" cy="-5.5" r="3.4" fill="url(#fur)" stroke="#b8c0cc" stroke-width="0.5"/>')
    # sleigh body
    body = ('M12,34 C4,30 4,18 13,17 C20,16 22,24 18,28 C16,30 13,29 13,27 '   # back scroll
            'L22,42 L84,42 C92,42 98,34 106,32 C114,30 120,36 116,42 C113,46 108,45 108,42 '  # front scroll
            'C104,46 102,52 98,58 C94,64 88,66 80,66 L30,66 C22,66 18,60 17,52 Z')
    g.append(f'<path d="{body}" fill="url(#sleighRed)" stroke="#4a050b" stroke-width="1.1" stroke-linejoin="round"/>')
    g.append('<path d="M22,46 L82,46 C90,46 96,40 101,38" fill="none" stroke="url(#gold)" stroke-width="1.8" stroke-linecap="round"/>')
    g.append('<path d="M24,61 L80,61 C88,61 93,56 96,51" fill="none" stroke="url(#gold)" stroke-width="1.4" stroke-linecap="round"/>')
    # ornament swirls
    g.append('<path d="M44,54 c-4,-6 4,-9 6,-4 c1,3 -3,4 -3,2 M58,54 c4,-6 -4,-9 -6,-4 c-1,3 3,4 3,2" fill="none" stroke="url(#gold)" stroke-width="1.2" stroke-linecap="round"/>')
    g.append('<circle cx="51" cy="56" r="1.8" fill="url(#bell)"/>')
    g.append('<path d="M14,24 c3,-3 6,0 4,2" fill="none" stroke="url(#gold)" stroke-width="1.3"/><path d="M112,37 c3,1 2,5 -1,4" fill="none" stroke="url(#gold)" stroke-width="1.3"/>')
    # glossy highlight on the body
    g.append('<path d="M26,45 L80,45 C86,45 90,42 94,40 C88,48 80,49 72,49 L28,49 Z" fill="#fff" opacity="0.22"/>')
    # runners
    g.append('<path d="M28,66 L26,76 M84,66 L86,76 M56,66 L56,76" stroke="url(#goldH)" stroke-width="2.4" stroke-linecap="round"/>')
    g.append('<path d="M10,78 L104,78 C116,78 124,72 122,64 C121,60 116,60 116,64 C117,67 114,70 110,70" fill="none" stroke="#6b4a08" stroke-width="4" stroke-linecap="round"/>')
    g.append('<path d="M10,78 L104,78 C116,78 124,72 122,64 C121,60 116,60 116,64 C117,67 114,70 110,70" fill="none" stroke="url(#goldH)" stroke-width="2.6" stroke-linecap="round"/>')
    g.append('<path d="M14,77 L100,77" stroke="#fff6c8" stroke-width="0.7" opacity="0.8"/>')
    g.append('</g>')
    hand = (ox + 98.5, oy + 34)
    return ''.join(g), hand

TEAM_W, TEAM_H = 410, 132

def team(frame, nframes):
    p = frame / nframes
    parts_back, parts_front = [], []
    s_svg, hand = sleigh(4, 40, wave=math.sin(p * math.tau))
    deer = []
    for i in range(4):
        cx = 166 + i * 62; cy = 70 - i * 5
        svg_, hp = reindeer(cx, cy, (p + i * 0.27) % 1, rudolph=(i == 3))
        deer.append((svg_, hp))
    reins = []
    for i, (_, hp) in enumerate(deer):
        mx, my = (hand[0] + hp[0]) / 2, max(hand[1], hp[1]) + 6 + i * 1.5
        reins.append(f'<path d="M{hand[0]:.1f},{hand[1]:.1f} Q{mx:.1f},{my:.1f} {hp[0]:.1f},{hp[1]:.1f}" fill="none" stroke="#5a3a12" stroke-width="1.3"/>')
        reins.append(f'<path d="M{hand[0]:.1f},{hand[1]:.1f} Q{mx:.1f},{my:.1f} {hp[0]:.1f},{hp[1]:.1f}" fill="none" stroke="#d9a441" stroke-width="0.6" opacity="0.8"/>')
    # traces linking the team at belly height
    traces = []
    for i in range(3):
        a = deer[i][1]; b = deer[i + 1][1]
        traces.append(f'<path d="M{a[0]+2:.1f},{a[1]+6:.1f} L{b[0]-26:.1f},{b[1]+6:.1f}" stroke="#7a1018" stroke-width="1.6"/>')
    body = ''.join(reins) + ''.join(traces) + ''.join(d for d, _ in deer) + s_svg
    return svg(TEAM_W, TEAM_H, body, DEFS)

if __name__ == '__main__':
    import sys
    for f in range(8):
        render(team(f, 8), f'/tmp/team{f}.png')
    print('ok')
