#!/usr/bin/env python3
"""Snow Crystal promo: composited Windows-11-like desktop, 20 s, 1280x720@30 -> docs/promo.mp4 (+ gif, banner, screenshots)."""
import math, random, subprocess, sys, os, json
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
R = '/workspace/deskfx-r12/'; ROOT = '/workspace/deskfx/'; DOCS = ROOT + 'docs/'
W, H, FPS, DUR = 1280, 720, 30, 20.0
TB = 48; GROUND = H - TB
random.seed(7)
FN = '/usr/share/fonts/truetype/sand-box/google/Noto Sans/NotoSans-VariableFont_wdth,wght.ttf'
def font(sz, w='Regular'):
    f = ImageFont.truetype(FN, sz)
    try: f.set_variation_by_name(w)
    except Exception: pass
    return f
def L(n): return Image.open(R + n + '.png').convert('RGBA')
def crop(im): return im.crop(im.getbbox())
def sc(im, s): return im.resize((max(1, round(im.width * s)), max(1, round(im.height * s))), Image.LANCZOS)
def ease(t): t = min(1, max(0, t)); return t * t * (3 - 2 * t)
def eout(t): t = min(1, max(0, t)); return 1 - (1 - t) ** 3
def eback(t):
    t = min(1, max(0, t)); c = 1.70158; return 1 + (c + 1) * (t - 1) ** 3 + c * (t - 1) ** 2
def fade(im, a):
    if a >= 1: return im
    im = im.copy(); im.putalpha(im.getchannel('A').point(lambda v: int(v * max(0, a)))); return im
def paste(base, im, x, y, a=1.0):
    if a <= 0: return
    base.alpha_composite(fade(im, a), (int(round(x)), int(round(y))))

# ---------- wallpaper (Windows 11 "bloom"-like, procedural) ----------
def wallpaper():
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    g = np.zeros((H, W, 3), np.float32)
    top = np.array([12, 30, 72]); bot = np.array([4, 10, 32])
    t = (yy / H)[..., None]; g[:] = top * (1 - t) + bot * t
    img = Image.fromarray(g.clip(0, 255).astype(np.uint8)).convert('RGBA')
    lay = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(lay)
    cx, cy = W * 0.5, H * 0.62
    for i in range(7):
        a = math.radians(-90 + (i - 3) * 26)
        for k, (rx, ry, col) in enumerate([(250, 95, (40, 110, 230, 120)), (190, 70, (90, 170, 255, 120)), (120, 40, (170, 220, 255, 110))]):
            px = cx + math.cos(a) * (150 - k * 25); py = cy + math.sin(a) * (150 - k * 25)
            pet = Image.new('RGBA', (rx * 2 + 4, rx * 2 + 4)); ImageDraw.Draw(pet).ellipse((2, rx - ry + 2, rx * 2 + 2, rx + ry + 2), fill=col)
            pet = pet.rotate(-math.degrees(a), resample=Image.BICUBIC)
            lay.alpha_composite(pet, (int(px - pet.width / 2), int(py - pet.height / 2)))
    lay = lay.filter(ImageFilter.GaussianBlur(14))
    img.alpha_composite(lay)
    glow = Image.new('RGBA', (W, H)); ImageDraw.Draw(glow).ellipse((cx - 330, cy - 260, cx + 330, cy + 200), fill=(60, 140, 255, 60))
    img.alpha_composite(glow.filter(ImageFilter.GaussianBlur(80)))
    return img

ICON = crop(L('icon_cut'))
F11, F12, F13 = font(11), font(12), font(13)
def desktop_icons(base):
    d = ImageDraw.Draw(base)
    items = [('This PC', 'pc'), ('Recycle Bin', 'bin'), ('Snow Crystal', 'app'), ('Documents', 'dir')]
    for i, (name, kind) in enumerate(items):
        x, y = 22, 18 + i * 92
        if kind == 'pc':
            d.rounded_rectangle((x + 8, y + 6, x + 48, y + 36), 3, fill=(70, 160, 240), outline=(220, 235, 255), width=2); d.rectangle((x + 22, y + 37, x + 34, y + 42), fill=(200, 210, 225)); d.rectangle((x + 16, y + 42, x + 40, y + 45), fill=(200, 210, 225))
        elif kind == 'bin':
            d.polygon([(x + 14, y + 10), (x + 42, y + 10), (x + 38, y + 46), (x + 18, y + 46)], fill=(205, 220, 235), outline=(150, 170, 190)); d.rectangle((x + 11, y + 6, x + 45, y + 10), fill=(180, 195, 215))
        elif kind == 'dir':
            d.rounded_rectangle((x + 8, y + 10, x + 48, y + 44), 3, fill=(250, 196, 60)); d.rounded_rectangle((x + 8, y + 6, x + 28, y + 14), 3, fill=(235, 170, 40))
        else:
            base.alpha_composite(sc(ICON, 44 / ICON.width), (x + 6, y + 2))
        tw = d.textlength(name, font=F12)
        for ox, oy in ((1, 1), (0, 1)): d.text((x + 28 - tw / 2 + ox, y + 52 + oy), name, font=F12, fill=(0, 0, 0, 160))
        d.text((x + 28 - tw / 2, y + 52), name, font=F12, fill=(255, 255, 255))

def taskbar(base, t, tray_flake=True):
    bar = Image.new('RGBA', (W, TB), (28, 32, 44, 222)); d = ImageDraw.Draw(bar)
    d.line((0, 0, W, 0), fill=(255, 255, 255, 30))
    icons = ['win', 'search', 'files', 'edge', 'store', 'app']
    n = len(icons); x0 = W / 2 - (n * 44) / 2
    for i, k in enumerate(icons):
        x = x0 + i * 44; c = (x + 22, TB / 2)
        if k == 'win':
            for dx in (-1, 1):
                for dy in (-1, 1):
                    q = (c[0] + (dx - 1) * 6 + (1 if dx > 0 else 0), c[1] + (dy - 1) * 6 + (1 if dy > 0 else 0))
                    d.rectangle((q[0] + 1, q[1] + 1, q[0] + 10, q[1] + 10), fill=(80, 170, 255))
        elif k == 'search':
            d.ellipse((c[0] - 8, c[1] - 9, c[0] + 5, c[1] + 4), outline=(235, 235, 240), width=2); d.line((c[0] + 3, c[1] + 2, c[0] + 9, c[1] + 8), fill=(235, 235, 240), width=2)
        elif k == 'files':
            d.rounded_rectangle((c[0] - 11, c[1] - 7, c[0] + 11, c[1] + 9), 2, fill=(250, 196, 60)); d.rectangle((c[0] - 11, c[1] - 10, c[0] - 2, c[1] - 6), fill=(235, 170, 40))
        elif k == 'edge':
            d.ellipse((c[0] - 11, c[1] - 11, c[0] + 11, c[1] + 11), fill=(30, 150, 210)); d.ellipse((c[0] - 4, c[1] - 6, c[0] + 9, c[1] + 6), fill=(70, 210, 120))
        elif k == 'store':
            d.rounded_rectangle((c[0] - 10, c[1] - 8, c[0] + 10, c[1] + 10), 3, fill=(60, 120, 230)); d.arc((c[0] - 5, c[1] - 14, c[0] + 5, c[1] - 2), 180, 360, fill=(220, 230, 255), width=2)
        else:
            bar.alpha_composite(sc(ICON, 26 / ICON.width), (int(c[0] - 13), int(c[1] - 13)))
            d.rounded_rectangle((c[0] - 8, TB - 5, c[0] + 8, TB - 3), 1, fill=(120, 190, 255))
    # tray
    d.text((W - 210, TB / 2 - 8), '^', font=F13, fill=(230, 230, 235))
    if tray_flake: bar.alpha_composite(sc(ICON, 18 / ICON.width), (W - 188, int(TB / 2 - 9)))
    d.text((W - 160, TB / 2 - 9), 'ENG', font=F12, fill=(230, 230, 235))
    for j in range(3): d.arc((W - 124 + 0, TB / 2 - 2 - j * 3, W - 124 + 8 + j * 3 * 0, TB / 2 + 6), 0, 0)
    d.polygon([(W - 122, TB / 2 - 3), (W - 118, TB / 2 - 3), (W - 112, TB / 2 - 8), (W - 112, TB / 2 + 8), (W - 118, TB / 2 + 3), (W - 122, TB / 2 + 3)], fill=(230, 230, 235))
    mins = 24 * 60 + int(t / 20 * 1)
    clock = '9:41 AM'; date = '12/24/2026'
    tw = d.textlength(clock, font=F12); d.text((W - 52 - tw / 2, 7), clock, font=F12, fill=(240, 240, 245))
    tw = d.textlength(date, font=F12); d.text((W - 52 - tw / 2, 25), date, font=F12, fill=(240, 240, 245))
    base.alpha_composite(bar, (0, GROUND))

# ---------- snow ----------
def flake(r):
    s = int(r * 4 + 4); im = Image.new('RGBA', (s, s)); ImageDraw.Draw(im).ellipse((s / 2 - r, s / 2 - r, s / 2 + r, s / 2 + r), fill=(255, 255, 255, 235))
    return im.filter(ImageFilter.GaussianBlur(max(0.5, r * 0.35)))
FLAKES = [flake(r) for r in (1.2, 1.8, 2.5, 3.3, 4.2)]
class Snow:
    def __init__(s, n=260):
        s.p = [[random.uniform(0, W), random.uniform(-H, H), random.randrange(5), random.uniform(0, 6.28)] for _ in range(n)]
    def draw(s, base, t, dt, density):
        n = int(len(s.p) * density)
        for i, q in enumerate(s.p):
            sz = q[2]; q[1] += (28 + sz * 14) * dt; q[3] += dt * (0.6 + sz * 0.15)
            x = q[0] + math.sin(q[3]) * (6 + sz * 3) + 10 * t * 0.6
            if q[1] > GROUND: q[1] = random.uniform(-40, -5); q[0] = random.uniform(-60, W)
            if i < n and q[1] > -10:
                fl = FLAKES[sz]; base.alpha_composite(fl, (int(x % (W + 40)) - 20, int(q[1])))

def drift(base, amt):
    if amt <= 0: return
    lay = Image.new('RGBA', (W, 40)); d = ImageDraw.Draw(lay)
    pts = [(0, 40)]
    for x in range(0, W + 16, 16):
        hgt = amt * (7 + 3 * math.sin(x * 0.013) + 2 * math.sin(x * 0.041 + 1))
        pts.append((x, 40 - hgt))
    pts.append((W, 40)); d.polygon(pts, fill=(248, 251, 255, 255))
    lay = lay.filter(ImageFilter.GaussianBlur(1.2))
    base.alpha_composite(lay, (0, GROUND - 38))

# ---------- assets ----------
BALLS = [crop(L(f'snowball_{i}')) for i in range(16)]
HEAD = crop(L('sm_head_red')); SCARF = crop(L('sm_scarf_red')); ARM = crop(L('sm_arm')); COAL = crop(L('sm_coal'))
TREES = [L(f'tree_{i}') for i in range(9)]
ORN = {c: L('orn_' + c) for c in ('red', 'gold', 'green')}
ORNS = json.load(open(R + 'orn.json'))['orn']
TEAM = [L(f'team_{i}') for i in range(16)]
COVER = Image.open(ROOT + 'src/Barfi/Assets/Music/cover-all-i-want.png').convert('RGBA')

def snowman(base, t):  # t = seconds since scene start (persistent afterwards)
    sx = 300
    bB, bM = 116, 86
    # bottom ball rolls in from the left and grows
    k = ease(t / 1.6); size = 24 + (bB - 24) * k; x = -40 + (sx + 40) * k
    rot = int((x / (math.pi * max(size, 1))) * 16 * 1.2) % 16
    b = sc(BALLS[rot], size / BALLS[0].width); paste(base, b, x - b.width / 2, GROUND - b.height + 6)
    if t > 1.5:
        k2 = eout((t - 1.5) / 0.6); m = sc(BALLS[3], bM / BALLS[0].width)
        y = (GROUND - bB + 18 - m.height) - (1 - k2) * 260
        paste(base, m, sx - m.width / 2, y, min(1, (t - 1.5) / 0.15))
    if t > 2.1:
        k3 = eout((t - 2.1) / 0.5); h = sc(HEAD, 74 / HEAD.width)
        y = GROUND - bB + 18 - bM + 14 - h.height + 14 - (1 - k3) * 260
        paste(base, h, sx - h.width / 2 + 2, y, min(1, (t - 2.1) / 0.15))
    if t > 2.6:
        a = min(1, (t - 2.6) / 0.3); sca = sc(SCARF, 66 / SCARF.width)
        paste(base, sca, sx - sca.width / 2 + 3, GROUND - bB + 18 - bM + 6, a)
        arm = sc(ARM, 92 / ARM.width); armL = arm.transpose(Image.FLIP_LEFT_RIGHT)
        sw = math.sin(t * 3) * 3
        paste(base, arm.rotate(sw, resample=Image.BICUBIC, expand=True), sx + 30, GROUND - bB + 18 - bM + 18, a)
        paste(base, armL.rotate(-sw, resample=Image.BICUBIC, expand=True), sx - 30 - arm.width, GROUND - bB + 18 - bM + 18, a)
    if t > 2.9:
        c = sc(COAL, 11 / COAL.width)
        for j in range(3):
            if t > 2.9 + j * 0.1: paste(base, c, sx - 5, GROUND - bB + 18 - bM + 34 + j * 18)

TS = 0.6; TX = 1040
def tree(base, t):
    fi = min(8, int(t / 1.3 * 8)); tr = sc(TREES[fi], TS)
    pop = 1 + 0.04 * math.sin(min(1, t / 1.3) * math.pi)
    if pop != 1: tr = sc(tr, pop)
    tx, ty = TX - tr.width / 2, GROUND + 6 - tr.height
    paste(base, tr, tx, ty)
    if t > 1.4:
        for i, (c, fx, fy) in enumerate(ORNS):
            tt = t - 1.4 - i * 0.055
            if tt <= 0: continue
            s = TS * 0.95 * eback(tt / 0.3); o = sc(ORN[c], max(0.05, s))
            paste(base, o, tx + fx * tr.width - o.width / 2, ty + fy * tr.height - o.height / 2)
    if t > 2.6:  # star twinkle
        a = 0.5 + 0.5 * math.sin(t * 6)
        gl = Image.new('RGBA', (80, 80)); ImageDraw.Draw(gl).ellipse((20, 20, 60, 60), fill=(255, 230, 120, int(150 * a)))
        paste(base, gl.filter(ImageFilter.GaussianBlur(9)), TX - 40, ty - 22)

def dominant(im):
    a = np.asarray(im.convert('RGB').resize((48, 48))).reshape(-1, 3).astype(float)
    mx, mn = a.max(1), a.min(1); sat = (mx - mn) / (mx + 1)
    sel = a[(sat > 0.35) & (mx > 60)]; c = (sel if len(sel) > 20 else a).mean(0)
    return tuple(int(v * 0.62) for v in c)
DOM = dominant(COVER)
def disc(cov, d):
    c = sc(cov.crop((0, 0, min(cov.size), min(cov.size))), d / min(cov.size))
    m = Image.new('L', c.size); md = ImageDraw.Draw(m); md.ellipse((0, 0, d - 1, d - 1), fill=255); md.ellipse((d / 2 - 7, d / 2 - 7, d / 2 + 7, d / 2 + 7), fill=0)
    c.putalpha(m)
    ring = Image.new('RGBA', c.size); ImageDraw.Draw(ring).ellipse((d / 2 - 13, d / 2 - 13, d / 2 + 13, d / 2 + 13), outline=(20, 20, 20, 200), width=4)
    c.alpha_composite(ring); return c
DISC = disc(COVER, 132)
FT, FA, FS = font(19, 'Bold'), font(14), font(11)
def player(base, t, a):
    pw, ph = 470, 200
    card = Image.new('RGBA', (pw, ph)); d = ImageDraw.Draw(card)
    d.rounded_rectangle((0, 0, pw - 1, ph - 1), 14, fill=DOM + (245,), outline=(255, 255, 255, 50))
    top = Image.new('RGBA', (pw, ph)); ImageDraw.Draw(top).rounded_rectangle((0, 0, pw - 1, ph - 1), 14, fill=(255, 255, 255, 18))
    d.text((16, 9), 'Christmas Music', font=FS, fill=(255, 255, 255, 190))
    d.text((pw - 70, 7), '—   ✕', font=F12, fill=(255, 255, 255, 200))
    dk = DISC.rotate(-t * 70, resample=Image.BICUBIC)
    card.alpha_composite(dk, (20, 40))
    d.text((172, 50), 'All I Want for Christmas Is You', font=FT, fill='white')
    d.text((172, 78), 'Mariah Carey', font=FA, fill=(255, 255, 255, 200))
    for j in range(14):  # equalizer
        hgt = 4 + 16 * abs(math.sin(t * (5 + j * 0.7) + j))
        d.rounded_rectangle((172 + j * 8, 122 - hgt, 177 + j * 8, 122), 2, fill=(255, 255, 255, 150))
    pos = 45 + t; ln = 241
    d.rounded_rectangle((172, 134, pw - 20, 138), 2, fill=(255, 255, 255, 70))
    px = 172 + (pw - 192) * pos / ln
    d.rounded_rectangle((172, 134, px, 138), 2, fill='white'); d.ellipse((px - 6, 130, px + 6, 142), fill='white')
    d.text((172, 144), f'{int(pos)//60}:{int(pos)%60:02d}', font=FS, fill=(255, 255, 255, 200))
    d.text((pw - 50, 144), '4:01', font=FS, fill=(255, 255, 255, 200))
    cx, cy = 172 + (pw - 192) / 2, 176
    d.polygon([(cx - 52, cy), (cx - 40, cy - 8), (cx - 40, cy + 8)], fill='white'); d.rectangle((cx - 55, cy - 8, cx - 53, cy + 8), fill='white')
    d.ellipse((cx - 16, cy - 16, cx + 16, cy + 16), fill='white'); d.rectangle((cx - 6, cy - 7, cx - 2, cy + 7), fill=DOM); d.rectangle((cx + 2, cy - 7, cx + 6, cy + 7), fill=DOM)
    d.polygon([(cx + 52, cy), (cx + 40, cy - 8), (cx + 40, cy + 8)], fill='white'); d.rectangle((cx + 53, cy - 8, cx + 55, cy + 8), fill='white')
    card.alpha_composite(top)
    sh = Image.new('RGBA', (pw + 60, ph + 60)); ImageDraw.Draw(sh).rounded_rectangle((30, 36, pw + 30, ph + 36), 16, fill=(0, 0, 0, 120))
    k = eout(a) if a < 1 else 1
    y = 250 + (1 - k) * 60
    paste(base, sh.filter(ImageFilter.GaussianBlur(14)), W / 2 - pw / 2 - 30, y - 30, a)
    paste(base, card, W / 2 - pw / 2, y, a)

def santa(base, t):  # 3 s pass, right -> left (sprite faces left)
    k = t / 3.0
    x = W + 40 - (W + 560) * k
    y = 70 + 40 * math.sin(k * math.pi * 1.6) + 18 * math.sin(t * 2.2)
    tilt = -6 * math.cos(k * math.pi * 1.6)
    s = sc(TEAM[int(t * 14) % 16], 0.52).rotate(tilt, resample=Image.BICUBIC, expand=True)
    paste(base, s, x, y)
    # sparkle trail
    d = ImageDraw.Draw(base)
    for j in range(18):
        q = (t * 97 + j * 13.7) % 1
        sx = x + s.width - 30 + j * 14 + 8 * math.sin(j * 3.1); sy = y + s.height * 0.55 + 10 * math.sin(j * 1.7 + t * 4)
        r = 2.2 * (1 - j / 18)
        d.ellipse((sx - r, sy - r, sx + r, sy + r), fill=(255, 240, 190, int(230 * (1 - j / 18))))

FC = font(26, 'SemiBold')
def caption(base, text, a):
    if a <= 0: return
    tw = FC.getbbox(text)[2]; pw, ph = tw + 48, 50
    cap = Image.new('RGBA', (pw, ph)); d = ImageDraw.Draw(cap)
    d.rounded_rectangle((0, 0, pw - 1, ph - 1), 25, fill=(10, 20, 45, 190), outline=(160, 210, 255, 90), width=1)
    d.text((24, 8), text, font=FC, fill='white')
    k = eout(a); paste(base, cap, W / 2 - pw / 2, 150 - (1 - k) * 14, a)

FL, FL2, FL3 = font(64, 'Bold'), font(24), font(18)
def logo(base, a, t, sub='Christmas magic for your Windows desktop', ver=False):
    if a <= 0: return
    ov = Image.new('RGBA', (W, H), (4, 12, 32, int(185 * a))); base.alpha_composite(ov)
    s = 0.85 + 0.15 * eout(a)
    ic = sc(ICON, 150 * s / ICON.width).rotate(math.sin(t * 1.5) * 4, resample=Image.BICUBIC)
    gl = Image.new('RGBA', (300, 300)); ImageDraw.Draw(gl).ellipse((50, 50, 250, 250), fill=(120, 200, 255, 110))
    paste(base, gl.filter(ImageFilter.GaussianBlur(30)), W / 2 - 150, 230 - 150, a)
    paste(base, ic, W / 2 - ic.width / 2, 230 - ic.height / 2, a)
    lay = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(lay)
    tt = 'Snow Crystal'; tw = d.textlength(tt, font=FL); d.text((W / 2 - tw / 2, 320), tt, font=FL, fill='white')
    tw = d.textlength(sub, font=FL2); d.text((W / 2 - tw / 2, 404), sub, font=FL2, fill=(200, 225, 255))
    if ver:
        v = 'v1.8.0  ·  Free & open source  ·  Windows 10 / 11'; tw = d.textlength(v, font=FL3); d.text((W / 2 - tw / 2, 448), v, font=FL3, fill=(170, 200, 235))
    paste(base, lay, 0, 0, a)

def window(t, a, b): return (t >= a) * min(1, (t - a) / 0.35, (b - t) / 0.35) if t < b else 0

def render(out_raw):
    WP = wallpaper(); desktop_icons(WP)
    snow = Snow(); dt = 1 / FPS
    caps = [(2.2, 5.4, 'Gentle, natural snowfall on your desktop'), (5.6, 9.0, 'Build a snowman right on your taskbar'),
            (9.1, 12.4, 'A Christmas tree that grows and decorates itself'), (12.6, 15.4, 'Built-in Christmas music player'),
            (15.6, 18.4, 'Santa and his reindeer fly across your screen')]
    shots = {4.3: 'snow', 8.8: 'snowman', 12.2: 'tree', 14.6: 'music', 17.0: 'santa'}
    for f in range(int(DUR * FPS)):
        t = f / FPS
        fr = WP.copy()
        dens = 0.35 + 0.65 * ease((t - 1.5) / 1.5)
        drift(fr, ease((t - 2.0) / 4.0))
        if t > 5.5: snowman(fr, t - 5.5)
        if t > 9.0: tree(fr, t - 9.0)
        if 12.5 <= t < 16.0: player(fr, t - 12.5, min(1, (t - 12.5) / 0.45, (16.0 - t) / 0.45))
        if 15.5 <= t < 18.6: santa(fr, t - 15.5)
        snow.draw(fr, t, dt, dens)
        taskbar(fr, t)
        for a, b, txt in caps: caption(fr, txt, window(t, a, b))
        if t < 2.2: logo(fr, min(1, t / 0.4, (2.2 - t) / 0.45), t)
        if t > 18.5: logo(fr, min(1, (t - 18.5) / 0.4), t, ver=True)
        if t > DUR - 0.35:
            fr.alpha_composite(Image.new('RGBA', (W, H), (0, 0, 0, int(255 * (t - (DUR - 0.35)) / 0.35))))
        rgb = fr.convert('RGB')
        for st, nm in shots.items():
            if abs(t - st) < dt / 2: rgb.save(DOCS + f'screenshot-{nm}.png')
        out_raw.write(rgb.tobytes())
        if f % 60 == 0: print('frame', f, file=sys.stderr, flush=True)

def banner():
    WP = wallpaper(); b = WP.crop((0, 160, W, 160 + 400)).copy()
    d = ImageDraw.Draw(b)
    gnd = 400
    snowlay = Image.new('RGBA', (W, 60)); sd = ImageDraw.Draw(snowlay)
    sd.polygon([(0, 60)] + [(x, 60 - (26 + 8 * math.sin(x * 0.01) + 4 * math.sin(x * 0.037))) for x in range(0, W + 10, 10)] + [(W, 60)], fill=(248, 251, 255))
    tr = sc(TREES[8], 0.62); b.alpha_composite(tr, (1010, gnd - 30 - tr.height + 8))
    for c, fx, fy in ORNS:
        o = sc(ORN[c], 0.6); b.alpha_composite(o, (int(1010 + fx * tr.width - o.width / 2), int(gnd - 30 - tr.height + 8 + fy * tr.height - o.height / 2)))
    # snowman
    sx, g = 860, gnd - 26
    bb = sc(BALLS[0], 100 / BALLS[0].width); b.alpha_composite(bb, (sx - bb.width // 2, g - bb.height + 6))
    mm = sc(BALLS[3], 74 / BALLS[0].width); b.alpha_composite(mm, (sx - mm.width // 2, g - 100 + 16 - mm.height))
    hh = sc(HEAD, 64 / HEAD.width); b.alpha_composite(hh, (sx - hh.width // 2 + 2, g - 100 + 16 - 74 + 12 - hh.height + 12))
    ss = sc(SCARF, 56 / SCARF.width); b.alpha_composite(ss, (sx - ss.width // 2 + 3, g - 100 + 16 - 74 + 5))
    am = sc(ARM, 80 / ARM.width); b.alpha_composite(am, (sx + 26, g - 100 + 16 - 74 + 16)); b.alpha_composite(am.transpose(Image.FLIP_LEFT_RIGHT), (sx - 26 - am.width, g - 100 + 16 - 74 + 16))
    b.alpha_composite(snowlay, (0, gnd - 60))
    pg = L('penguin_0'); pg = sc(pg, 0.8); b.alpha_composite(pg, (720, gnd - 34 - pg.height + 10))
    st = sc(TEAM[3], 0.42).rotate(-4, resample=Image.BICUBIC, expand=True); b.alpha_composite(st, (600, 6))
    rnd = random.Random(3)
    for _ in range(170):
        r = rnd.choice([1.2, 1.8, 2.5, 3.3]); fl = FLAKES[[1.2, 1.8, 2.5, 3.3].index(r)]; b.alpha_composite(fl, (rnd.randrange(W), rnd.randrange(400)))
    ic = sc(ICON, 150 / ICON.width)
    gl = Image.new('RGBA', (300, 300)); ImageDraw.Draw(gl).ellipse((50, 50, 250, 250), fill=(120, 200, 255, 100)); b.alpha_composite(gl.filter(ImageFilter.GaussianBlur(30)), (10, 30))
    b.alpha_composite(ic, (85, 105))
    d = ImageDraw.Draw(b)
    d.text((262, 120), 'Snow Crystal', font=font(72, 'Bold'), fill='white')
    d.text((268, 212), 'Christmas magic for your Windows desktop', font=font(26), fill=(205, 228, 255))
    d.text((268, 256), 'Snow · Snowman · Tree · Santa · Music', font=font(20), fill=(170, 205, 240))
    b.convert('RGB').save(DOCS + 'banner.png', optimize=True)

if __name__ == '__main__':
    banner()
    mp4 = DOCS + 'promo.mp4'
    music = ROOT + 'src/Barfi/Assets/Music/all-i-want.mp3'
    cmd = ['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{W}x{H}', '-r', str(FPS), '-i', '-',
           '-ss', '45', '-t', str(DUR), '-i', music, '-map', '0:v', '-map', '1:a',
           '-af', f'afade=t=in:st=0:d=1.5,afade=t=out:st={DUR-2.2}:d=2.2', '-c:v', 'libx264', '-preset', 'slow', '-crf', '21', '-pix_fmt', 'yuv420p',
           '-c:a', 'aac', '-b:a', '160k', '-movflags', '+faststart', '-shortest', mp4]
    p = subprocess.Popen(cmd, stdin=subprocess.PIPE); render(p.stdin); p.stdin.close(); p.wait()
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', mp4, '-vf', 'fps=12,scale=720:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=192:stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle', DOCS + 'promo.gif'], check=True)
    print('done')
