"""Flat 2D vector art (SVG -> PNG via rsvg-convert) matching the user's round-10 references."""
import os, math, subprocess, sys
OUT = sys.argv[1] if len(sys.argv) > 1 else '/workspace/deskfx-r10'
TMP = '/tmp/r10svg'; os.makedirs(TMP, exist_ok=True); os.makedirs(OUT, exist_ok=True)
S, C = math.sin, math.cos
TAU = math.tau

def render(name, body, w, h, ow=None, oh=None, out=OUT):
    svg = f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">{body}</svg>'
    p = f'{TMP}/{name}.svg'; open(p, 'w').write(svg)
    subprocess.run(['rsvg-convert', '-w', str(ow or w), '-h', str(oh or h), '-o', f'{out}/{name}.png', p], check=True)

# ---------------------------------------------------------------- icon
def icon(path_png):
    B = '#3D8EF0'
    g = ''
    for k in range(6):
        g += (f'<g transform="rotate({k*60})">'
              '<line x1="0" y1="-58" x2="0" y2="-208"/>'
              '<polyline points="-24,-182 0,-208 24,-182"/>'
              '<polyline points="-38,-130 0,-90 38,-130"/>'
              '<polyline points="-28,-164 0,-132 28,-164"/>'
              '</g>')
    hexp = ' '.join(f'{58*C(math.radians(-90+60*i)):.1f},{58*S(math.radians(-90+60*i)):.1f}' for i in range(6))
    body = (f'<rect x="0" y="0" width="512" height="512" rx="112" fill="#E6F3FD"/>'
            f'<g transform="translate(256,256)" stroke="{B}" stroke-width="20" stroke-linecap="round" stroke-linejoin="round" fill="none">'
            f'{g}<polygon points="{hexp}"/></g>')
    d = os.path.dirname(path_png)
    render('icon', body, 512, 512, out=d)
    os.replace(f'{d}/icon.png', path_png)

# ---------------------------------------------------------------- plow (170x90 DIP -> 340x180)
def blobs(pts, fill='#FFFFFF'):
    return ''.join(f'<circle cx="{x}" cy="{y}" r="{r}" fill="{fill}"/>' for x, y, r in pts)

def plow():
    b = '<ellipse cx="180" cy="166" rx="150" ry="6" fill="rgb(40,60,90)" fill-opacity="0.18"/>'
    # track loop + treads
    b += '<rect x="40" y="114" width="196" height="52" rx="26" fill="#23262C"/>'
    for x in range(52, 228, 14):
        b += f'<rect x="{x}" y="109" width="9" height="7" rx="2" fill="#2E3238"/><rect x="{x}" y="162" width="9" height="7" rx="2" fill="#2E3238"/>'
    for cx in (72, 138, 204):
        b += (f'<circle cx="{cx}" cy="140" r="22" fill="#F6B323" stroke="#D98A0E" stroke-width="3"/>'
              f'<circle cx="{cx}" cy="140" r="9" fill="#8A5A12"/><circle cx="{cx-6}" cy="133" r="4" fill="#FFFFFF" fill-opacity="0.35"/>')
    b += blobs([(x, 113 + (x % 3), 7 + (x % 2)) for x in range(48, 232, 11)])
    # engine block with vents
    b += '<rect x="32" y="70" width="80" height="50" rx="12" fill="#1E5BC6"/>'
    for i in range(4):
        b += f'<rect x="44" y="{80+i*9}" width="54" height="4" rx="2" fill="#143F8C"/>'
    b += '<rect x="38" y="74" width="66" height="5" rx="2.5" fill="#FFFFFF" fill-opacity="0.22"/>'
    # cab
    b += '<path d="M104,122 L104,52 Q104,38 118,38 L196,38 Q207,38 210,49 L223,98 Q225,122 210,122 Z" fill="#2468DC"/>'
    b += '<path d="M112,44 L194,44 Q200,44 201,48 L112,48 Z" fill="#FFFFFF" fill-opacity="0.3"/>'
    b += '<rect x="114" y="54" width="38" height="32" rx="7" fill="#BFF1FF"/>'
    b += '<path d="M160,54 L198,54 Q203,54 205,60 L213,86 L160,86 Z" fill="#BFF1FF"/>'
    b += '<path d="M118,58 L128,58 L118,72 Z M164,58 L176,58 L164,74 Z" fill="#FFFFFF" fill-opacity="0.7"/>'
    b += '<rect x="104" y="96" width="118" height="5" fill="#174BAA"/>'
    # snow caps (roof, engine)
    b += blobs([(x, 37 + (x % 4) * 0.5, 9 + (x * 7 % 4)) for x in range(106, 216, 10)])
    b += '<rect x="104" y="34" width="110" height="9" rx="4" fill="#FFFFFF"/>'
    b += blobs([(x, 70, 8 + (x * 5 % 3)) for x in range(36, 112, 10)])
    b += '<path d="M106,44 Q160,50 214,44" stroke="#D4E5F6" stroke-width="3" fill="none"/>'
    # beacon + headlights
    b += '<rect x="144" y="22" width="18" height="10" rx="2" fill="#3A3F48"/><circle cx="153" cy="20" r="10" fill="#FF8C1A"/><circle cx="149" cy="16" r="3" fill="#FFFFFF" fill-opacity="0.75"/>'
    for cx in (194, 208):
        b += f'<circle cx="{cx}" cy="30" r="6.5" fill="#FFE34D" stroke="#E0A400" stroke-width="2"/><circle cx="{cx-2}" cy="28" r="2" fill="#FFFFFF"/>'
    # hydraulic arm + blade + snow pile
    b += '<path d="M212,102 L262,92 L266,104 L216,114 Z" fill="#F5B921" stroke="#C98F00" stroke-width="2"/>'
    b += '<line x1="220" y1="88" x2="258" y2="86" stroke="#C98F00" stroke-width="5" stroke-linecap="round"/>'
    b += '<path d="M254,60 Q302,102 308,166 L290,168 Q284,118 244,70 Z" fill="#2468DC" stroke="#174BAA" stroke-width="3"/>'
    b += '<path d="M258,70 Q290,100 298,140" stroke="#FFFFFF" stroke-opacity="0.3" stroke-width="4" fill="none"/>'
    b += blobs([(318, 148, 18), (334, 158, 12), (302, 158, 13), (322, 130, 10), (308, 140, 9)])
    b += '<rect x="292" y="152" width="48" height="14" fill="#FFFFFF"/><path d="M294,163 Q318,158 340,164" stroke="#D4E5F6" stroke-width="3" fill="none"/>'
    render('plow_0', b, 340, 180)

# ---------------------------------------------------------------- Santa + 5 reindeer (410x132 DIP -> 820x264), facing right
TAN, TAN2, CREAM, HOOF, ANT, RED, GOLD = '#D8A56A', '#C08A52', '#F5E2C0', '#4A3426', '#7A4A22', '#D32F2F', '#F2B632'

def leg(hx, hy, ang, col):
    return (f'<g transform="translate({hx:.1f},{hy:.1f}) rotate({ang:.1f})">'
            f'<path d="M-3.5,0 L3.5,0 L2.8,25 L-2.8,25 Z" fill="{col}"/><rect x="-3.8" y="23" width="7.6" height="6" rx="2" fill="{HOOF}"/></g>')

def deer(x, y, p, rednose):
    fa, ba = 38 * S(p), -38 * S(p + 1.2)
    s = leg(x + 18, y + 8, fa + 12, TAN2) + leg(x - 22, y + 8, ba - 12, TAN2)          # far legs
    s += f'<ellipse cx="{x-34}" cy="{y-8}" rx="6" ry="4" fill="{CREAM}"/>'
    s += f'<ellipse cx="{x}" cy="{y}" rx="34" ry="17" fill="{TAN}"/>'
    s += f'<ellipse cx="{x+2}" cy="{y+8}" rx="24" ry="8" fill="{CREAM}"/>'
    s += f'<path d="M{x+18},{y-8} L{x+34},{y-30} L{x+46},{y-24} L{x+32},{y+2} Z" fill="{TAN}"/>'
    s += f'<ellipse cx="{x+28}" cy="{y-12}" rx="5" ry="9" fill="none" stroke="{RED}" stroke-width="4" transform="rotate(32 {x+28} {y-12})"/>'
    s += f'<circle cx="{x+31}" cy="{y-4}" r="3" fill="{GOLD}"/>'
    s += f'<ellipse cx="{x+44}" cy="{y-31}" rx="13" ry="10" fill="{TAN}"/>'
    s += f'<ellipse cx="{x+55}" cy="{y-27}" rx="8" ry="6" fill="#E9C495"/>'
    s += f'<circle cx="{x+62}" cy="{y-28}" r="{4.5 if rednose else 3.2}" fill="{"#E8262B" if rednose else "#3A2A20"}"/>'
    s += f'<circle cx="{x+47}" cy="{y-34}" r="2.2" fill="#222"/><circle cx="{x+47.7}" cy="{y-34.8}" r="0.8" fill="#fff"/>'
    s += f'<ellipse cx="{x+35}" cy="{y-38}" rx="6" ry="3" fill="{TAN2}" transform="rotate(-30 {x+35} {y-38})"/>'
    s += (f'<path d="M{x+41},{y-39} l-5,-13 l-9,-5 M{x+38},{y-48} l6,-7 M{x+46},{y-40} l2,-14 l8,-6 M{x+48},{y-50} l-6,-6" '
          f'stroke="{ANT}" stroke-width="3" stroke-linecap="round" fill="none"/>')
    s += leg(x + 22, y + 9, fa - 6, TAN) + leg(x - 18, y + 9, ba + 6, TAN)            # near legs
    return s

def team(f, n=8):
    ph = f / n * TAU
    bob = 4 * S(ph)
    b = f'<g transform="translate(0,{bob*0.6:.1f})">'
    # gifts + sack behind Santa
    b += '<rect x="48" y="60" width="26" height="24" rx="3" fill="#2E9E4F" transform="rotate(-12 61 72)"/><rect x="58" y="60" width="5" height="24" fill="#F4C430" transform="rotate(-12 61 72)"/>'
    b += '<rect x="82" y="54" width="24" height="28" rx="3" fill="#2F6FD6" transform="rotate(10 94 68)"/><rect x="82" y="64" width="24" height="5" fill="#E53935" transform="rotate(10 94 68)"/>'
    b += '<rect x="64" y="44" width="20" height="18" rx="3" fill="#F4C430" transform="rotate(-4 74 53)"/><rect x="72" y="44" width="4" height="18" fill="#E53935" transform="rotate(-4 74 53)"/>'
    b += '<ellipse cx="78" cy="112" rx="46" ry="38" fill="#C62230"/><path d="M50,92 Q78,80 106,92" stroke="#A81B27" stroke-width="5" fill="none"/>'
    b += '<path d="M44,110 Q48,138 70,146" stroke="#FFFFFF" stroke-opacity="0.18" stroke-width="7" fill="none" stroke-linecap="round"/>'
    # Santa
    w = -150 + 22 * S(ph * 2)
    b += f'<g transform="translate(186,94) rotate({w:.1f})"><line x1="0" y1="0" x2="36" y2="0" stroke="#E33B3B" stroke-width="12" stroke-linecap="round"/><circle cx="40" cy="0" r="8" fill="#1E1E22"/></g>'
    b += '<circle cx="160" cy="112" r="37" fill="#E33B3B"/>'
    b += '<rect x="124" y="114" width="74" height="10" fill="#222"/><rect x="153" y="111" width="16" height="16" rx="2" fill="none" stroke="#F2B632" stroke-width="3"/>'
    b += '<circle cx="162" cy="66" r="19" fill="#FFD2B3"/>'
    b += '<path d="M142,64 Q142,102 162,106 Q182,102 182,64 Q172,80 162,78 Q152,80 142,64 Z" fill="#FFFFFF"/>'
    b += '<ellipse cx="156" cy="75" rx="7" ry="4" fill="#FFFFFF"/><ellipse cx="168" cy="75" rx="7" ry="4" fill="#FFFFFF"/>'
    b += '<circle cx="162" cy="71" r="4" fill="#F49A8C"/>'
    b += '<path d="M152,63 q3,-3 6,0 M166,63 q3,-3 6,0" stroke="#333" stroke-width="2" fill="none" stroke-linecap="round"/>'
    b += '<ellipse cx="151" cy="70" rx="4" ry="2.5" fill="#F7A5B5"/><ellipse cx="173" cy="70" rx="4" ry="2.5" fill="#F7A5B5"/>'
    b += '<path d="M142,54 Q140,28 164,26 Q148,30 130,42 Q126,48 120,46 L142,56 Z" fill="#E33B3B"/>'
    b += '<path d="M144,56 Q150,26 172,28 Q186,34 184,56 Z" fill="#E33B3B"/>'
    b += '<rect x="139" y="50" width="48" height="11" rx="5.5" fill="#FFFFFF"/><circle cx="122" cy="44" r="7" fill="#FFFFFF"/>'
    b += '<line x1="180" y1="112" x2="204" y2="122" stroke="#E33B3B" stroke-width="11" stroke-linecap="round"/><circle cx="207" cy="123" r="7" fill="#1E1E22"/>'
    # sleigh
    b += '<path d="M28,150 C26,118 46,104 70,108 L200,116 L238,112 C252,110 256,126 248,140 L236,170 Q232,180 220,180 L62,180 Q36,180 28,150 Z" fill="#D32F2F"/>'
    b += '<path d="M30,138 C40,112 60,108 80,112 L240,115" stroke="#F2B632" stroke-width="5" fill="none" stroke-linecap="round"/>'
    b += '<path d="M244,124 C264,116 268,142 252,146 C242,149 238,138 246,136" stroke="#F2B632" stroke-width="5" fill="none" stroke-linecap="round"/>'
    b += '<path d="M40,170 C26,166 28,148 40,150 C48,152 46,160 40,160" stroke="#F2B632" stroke-width="4" fill="none" stroke-linecap="round"/>'
    sf = ''.join(f'<line x1="0" y1="0" x2="0" y2="-15" transform="rotate({k*60})"/>' for k in range(6))
    sf += ''.join(f'<polyline points="-5,-14 0,-9 5,-14" transform="rotate({k*60})"/>' for k in range(6))
    b += f'<g transform="translate(146,148)" stroke="#FFFFFF" stroke-width="3" stroke-linecap="round" fill="none">{sf}</g>'
    b += '<path d="M18,198 L226,198 C254,198 268,182 255,170 C246,162 235,172 244,179 M18,198 C6,198 4,186 14,184" stroke="#F2B632" stroke-width="6" fill="none" stroke-linecap="round"/>'
    for x in (64, 132, 200):
        b += f'<line x1="{x}" y1="178" x2="{x}" y2="198" stroke="#F2B632" stroke-width="5"/>'
    b += '</g>'
    # reindeer in a single line + red rein
    pts = [(207, 123 + bob * 0.6)]
    deers = ''
    for i in range(5):
        x = 320 + i * 100; y = 150 - i * 7 + 3 * S(ph + i * 0.8)
        deers += deer(x, y, ph + i * 0.7, i == 4)
        pts.append((x + 28, y - 10))
    b += f'<polyline points="{" ".join(f"{a:.1f},{c:.1f}" for a, c in pts)}" stroke="#C62828" stroke-width="2.2" fill="none"/>'
    b += deers
    render(f'team_{f}', b, 820, 264)

# ---------------------------------------------------------------- penguins
SL, SL2, PC, OR = '#3F5A80', '#34507A', '#FBEFD8', '#F79A2A'

def peng_face(fx=0):
    return (f'<ellipse cx="{43+fx}" cy="44" rx="11" ry="10" fill="{PC}"/><ellipse cx="{57+fx}" cy="44" rx="11" ry="10" fill="{PC}"/>'
            f'<circle cx="{42+fx}" cy="42" r="4.3" fill="#1B1B22"/><circle cx="{57+fx}" cy="42" r="4.3" fill="#1B1B22"/>'
            f'<circle cx="{43.5+fx}" cy="40.5" r="1.5" fill="#fff"/><circle cx="{58.5+fx}" cy="40.5" r="1.5" fill="#fff"/>'
            f'<ellipse cx="{37+fx}" cy="49" rx="4" ry="2.5" fill="#F7A5B5"/><ellipse cx="{63+fx}" cy="49" rx="4" ry="2.5" fill="#F7A5B5"/>'
            f'<path d="M{46+fx},46 L{56+fx},46 L{51+fx},53 Z" fill="{OR}"/>')

def peng_stand(rot=0, liftl=0, liftr=0, flap=0):
    b = f'<g transform="rotate({rot:.1f} 47 104)">'
    b += f'<ellipse cx="36" cy="{104-liftl:.1f}" rx="10" ry="4" fill="{OR}"/><ellipse cx="58" cy="{104-liftr:.1f}" rx="10" ry="4" fill="{OR}"/>'
    b += f'<ellipse cx="20" cy="68" rx="7" ry="19" fill="{SL2}" transform="rotate({28-flap:.1f} 22 52)"/>'
    b += f'<ellipse cx="74" cy="68" rx="7" ry="19" fill="{SL2}" transform="rotate({-28+flap:.1f} 72 52)"/>'
    b += f'<ellipse cx="47" cy="63" rx="27" ry="40" fill="{SL}"/>'
    b += f'<path d="M44,25 q1,-9 6,-8 M49,24 q4,-7 9,-3" stroke="{SL}" stroke-width="3.5" fill="none" stroke-linecap="round"/>'
    b += f'<ellipse cx="49" cy="74" rx="19" ry="26" fill="{PC}"/>' + peng_face() + '</g>'
    return b

def penguins():
    for f in range(16):
        t = f / 16 * TAU
        b = '<ellipse cx="47" cy="106" rx="22" ry="3" fill="rgb(30,50,80)" fill-opacity="0.18"/>'
        b += peng_stand(6 * S(t), max(0, S(t)) * 5, max(0, -S(t)) * 5, 10 * S(t))
        render(f'penguin_{f}', b, 92, 112)
    # dive (72x56 DIP -> 144x112)
    b = '<ellipse cx="74" cy="106" rx="30" ry="3" fill="rgb(30,50,80)" fill-opacity="0.18"/>'
    b += f'<g transform="translate(-2,2) rotate(48 47 104)">{peng_stand(0, 0, 0, -22)}</g>'
    render('penguin_dive', b, 144, 112)
    # belly slide, 4 frames (72x50 DIP -> 144x100)
    for f in range(4):
        k = f / 4 * TAU; bob = 0.8 * S(k)
        b = '<ellipse cx="72" cy="93" rx="46" ry="4" fill="rgb(30,50,80)" fill-opacity="0.18"/>'
        b += f'<g transform="translate(0,{bob:.1f})">'
        b += f'<ellipse cx="22" cy="{52-3*S(k):.1f}" rx="10" ry="4" fill="{OR}" transform="rotate({-40+12*S(k):.1f} 22 52)"/>'
        b += f'<ellipse cx="30" cy="{44+3*S(k):.1f}" rx="10" ry="4" fill="{OR}" transform="rotate({-55-12*S(k):.1f} 30 44)"/>'
        b += f'<ellipse cx="70" cy="68" rx="44" ry="22" fill="{SL}"/><ellipse cx="74" cy="78" rx="36" ry="11" fill="{PC}"/>'
        b += f'<circle cx="108" cy="58" r="19" fill="{SL}"/>'
        b += f'<path d="M102,40 q1,-8 6,-7 M107,40 q4,-6 9,-2" stroke="{SL}" stroke-width="3.5" fill="none" stroke-linecap="round"/>'
        b += f'<ellipse cx="58" cy="62" rx="20" ry="6" fill="{SL2}" transform="rotate(-8 58 62)"/>'
        b += (f'<ellipse cx="106" cy="60" rx="9" ry="8" fill="{PC}"/><ellipse cx="117" cy="60" rx="9" ry="8" fill="{PC}"/>'
              '<circle cx="106" cy="58" r="3.6" fill="#1B1B22"/><circle cx="117" cy="58" r="3.6" fill="#1B1B22"/>'
              '<circle cx="107.2" cy="56.8" r="1.2" fill="#fff"/><circle cx="118.2" cy="56.8" r="1.2" fill="#fff"/>'
              '<ellipse cx="101" cy="64" rx="3.5" ry="2" fill="#F7A5B5"/><ellipse cx="122" cy="64" rx="3.5" ry="2" fill="#F7A5B5"/>'
              f'<path d="M121,61 L132,63 L121,67 Z" fill="{OR}"/>')
        b += '</g>'
        render(f'penguin_slide_{f}', b, 144, 100)

# ---------------------------------------------------------------- tree (150x240 DIP -> 300x480), ornaments, star
TIERS = [(300, 430, 136), (230, 352, 118), (162, 278, 96), (98, 204, 72), (40, 134, 46)]

def tier(top, bot, hw):
    pts = [(150, top)]
    n = 7
    for i in range(1, 4):                      # jagged right side
        t = i / 4; pts += [(150 + hw * t + 6, top + (bot - top) * t), (150 + hw * t - 4, top + (bot - top) * t + 6)]
    xs = [150 + hw - (2 * hw) * j / n for j in range(n + 1)]
    for j, x in enumerate(xs):
        pts.append((x, bot - (10 if j % 2 else 0)))
    for i in range(3, 0, -1):
        t = i / 4; pts += [(150 - hw * t + 4, top + (bot - top) * t + 6), (150 - hw * t - 6, top + (bot - top) * t)]
    poly = ' '.join(f'{x:.1f},{y:.1f}' for x, y in pts)
    shade = f'{150},{top} {150+hw},{bot} {150+hw*0.1:.1f},{bot}'
    return f'<polygon points="{poly}" fill="#1F6B3C"/><polygon points="{shade}" fill="#185832"/>'

def garland(top, bot, hw, tw):
    s = ''
    x0, y0 = 150 - hw * 0.62, top + (bot - top) * 0.42
    x1, y1 = 150 + hw * 0.72, bot - 14
    n = int(math.hypot(x1 - x0, y1 - y0) / 9)
    for i in range(n + 1):
        t = i / max(1, n)
        x = x0 + (x1 - x0) * t; y = y0 + (y1 - y0) * t + 8 * S(t * math.pi)
        c = ('#FFE680' if (i + tw) % 2 == 0 else '#E0A82E') if tw >= 0 else '#F4C542'
        s += f'<circle cx="{x:.1f}" cy="{y:.1f}" r="4" fill="{c}"/>'
    return s

def tree():
    grows = [0.12, 0.26, 0.40, 0.55, 0.70, 0.84, 0.94, 1.0]
    for f, g in enumerate(grows + [1.0]):
        tw = 1 if f == 8 else (0 if f == 7 else -1)
        sc = 0.3 + 0.7 * g
        b = '<ellipse cx="150" cy="468" rx="120" ry="6" fill="rgb(30,50,80)" fill-opacity="0.18"/>'
        b += f'<g transform="translate(150,468) scale({sc:.3f}) translate(-150,-468)">'
        b += '<rect x="136" y="420" width="28" height="48" rx="3" fill="#7A4A26"/><rect x="150" y="420" width="14" height="48" fill="#5E3719"/>'
        for top, bot, hw in TIERS:
            b += tier(top, bot, hw)
        for top, bot, hw in TIERS[:-1]:
            b += garland(top, bot, hw, tw)
        b += '</g>'
        render(f'tree_{f}', b, 300, 480)
    cols = {'red': '#D7263D', 'gold': '#F5B82E', 'blue': '#F28C28', 'sil': '#FFD84A', 'green': '#2EA44F'}
    for k, c in cols.items():
        b = (f'<circle cx="36" cy="18" r="4" fill="none" stroke="#E2B23A" stroke-width="2.5"/><rect x="29" y="21" width="14" height="9" rx="2" fill="#E2B23A"/>'
             f'<circle cx="36" cy="56" r="26" fill="{c}"/><path d="M52,40 A26,26 0 0 1 36,82 A22,26 0 0 0 52,40 Z" fill="#000" fill-opacity="0.18"/>'
             '<ellipse cx="27" cy="46" rx="7" ry="5" fill="#fff" fill-opacity="0.7"/>')
        render(f'orn_{k}', b, 72, 88)
    pts = ' '.join(f'{56+(50 if i%2==0 else 21)*C(math.radians(-90+36*i)):.1f},{58+(50 if i%2==0 else 21)*S(math.radians(-90+36*i)):.1f}' for i in range(10))
    render('orn_star', f'<polygon points="{pts}" fill="#FFD23F" stroke="#E8A912" stroke-width="4" stroke-linejoin="round"/><circle cx="46" cy="44" r="5" fill="#fff" fill-opacity="0.6"/>', 112, 112)

if __name__ == '__main__':
    icon('/workspace/deskfx/src/Barfi/Assets/snowcrystal.png')
    plow(); [team(f) for f in range(8)]; penguins(); tree()
    print('art done')
