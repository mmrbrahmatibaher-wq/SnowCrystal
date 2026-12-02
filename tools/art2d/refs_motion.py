"""Builds the animation frames for the user's own reference art (pixels are only resampled/rotated, never redrawn).
Input: /workspace/deskfx-r11/{santa_cut,peng_*,plow_cut,icon_cut}.png (from refs_matte.py). Output frames in the same dir."""
import math, numpy as np
from PIL import Image
O = '/workspace/deskfx-r11/'
def rs(im, w, h): return im.convert('RGBa').resize((w, h), Image.LANCZOS).convert('RGBA')
def rot(layer, ang, center):
    return layer.convert('RGBa').rotate(ang, resample=Image.BICUBIC, center=center).convert('RGBA')

# ---- Santa: 5 reindeer + sleigh are separate pieces that bob with a phase offset (gallop), whole team on a 16-frame loop
def santa():
    src = Image.open(O + 'santa_cut.png'); W = 800; k = W / src.width; H = round(src.height * k)
    big = rs(src, W, H); PAD = 18; CW, CH = W, H + 2 * PAD
    cuts = [0] + [round(c * k) for c in (84, 156, 224, 294, 378)] + [W]
    for f in range(16):
        t = 2 * math.pi * f / 16
        out = Image.new('RGBA', (CW, CH))
        for i in range(6):
            x0, x1 = cuts[i], cuts[i + 1]
            piece = Image.new('RGBA', (CW, CH)); piece.paste(big.crop((x0, 0, x1, H)), (x0, PAD))
            if i < 5:
                ph = t + i * 0.95; dy = 4.5 * math.sin(ph); ang = 2.6 * math.sin(ph + 1.2)
            else:
                ph = t + 0.4; dy = 2.2 * math.sin(ph); ang = 0.9 * math.sin(ph + 0.8)
            piece = rot(piece, ang, ((x0 + x1) / 2, PAD + H * 0.8))
            out.alpha_composite(piece, (0, round(dy)))
        out.save(O + f'team_{f}.png')

# ---- Penguins: stand -> 16 waddle frames, dive (single), slide -> 4 gently wobbling frames
def penguins():
    st = Image.open(O + 'peng_stand.png'); k = 112 / st.height
    def sc(n): im = Image.open(O + n + '.png'); return rs(im, round(im.width * k), round(im.height * k))
    stand, dive, slide = sc('peng_stand'), sc('peng_dive'), sc('peng_slide')
    PX, PT, PB = 14, 12, 4
    for f in range(16):
        t = 2 * math.pi * f / 16
        c = Image.new('RGBA', (stand.width + 2 * PX, stand.height + PT + PB)); c.alpha_composite(stand, (PX, PT))
        c = rot(c, 7 * math.sin(t), (c.width / 2, c.height - PB))
        sh = Image.new('RGBA', c.size); sh.alpha_composite(c, (round(1.6 * math.sin(t)), 0)); sh.save(O + f'penguin_{f}.png')
    c = Image.new('RGBA', (dive.width + 8, dive.height + 8)); c.alpha_composite(dive, (4, 6)); c.save(O + 'penguin_dive.png')
    for f in range(4):
        t = 2 * math.pi * f / 4
        c = Image.new('RGBA', (slide.width + 12, slide.height + 12)); c.alpha_composite(slide, (6, 7))
        c = rot(c, 1.4 * math.sin(t), (c.width * 0.5, c.height - 5))
        o = Image.new('RGBA', c.size); o.alpha_composite(c, (0, round(math.sin(t + 1)))); o.save(O + f'penguin_slide_{f}.png')

# ---- Snowplow: user's image, with the tracks' tread blocks shimmering along the loop (8 frames); bounce is done in code
def plow():
    src = Image.open(O + 'plow_cut.png'); a = np.array(src).astype(np.float32); H, W = a.shape[:2]
    mx = a[..., :3].max(2); mn = a[..., :3].min(2)
    yy, xx = np.mgrid[0:H, 0:W]
    m = (mx < 135) & (mx > 55) & ((mx - mn) < 28) & (yy > 0.55 * H) & (a[..., 3] > 200)
    sgn = np.where(yy < 0.78 * H, 1.0, -1.0)           # top run moves forward, ground run backward (relative to the body)
    pitch = 66.0 * W / 1543
    for f in range(8):
        g = 1 + 0.30 * np.sin(2 * np.pi * (xx / pitch - sgn * f / 8))
        b = a.copy(); b[..., :3] = np.where(m[..., None], np.clip(a[..., :3] * g[..., None], 0, 255), a[..., :3])
        rs(Image.fromarray(b.astype(np.uint8), 'RGBA'), 340, round(340 * H / W) // 2 * 2).save(O + f'plow_{f}.png')

def icon():
    im = Image.open(O + 'icon_cut.png'); im.convert('RGBa').resize((512, 512), Image.LANCZOS).convert('RGBA').save('/workspace/deskfx/src/Barfi/Assets/snowcrystal.png')
    im512 = Image.open('/workspace/deskfx/src/Barfi/Assets/snowcrystal.png')
    im512.save('/workspace/deskfx/src/Barfi/Assets/snowcrystal.ico', format='ICO', sizes=[(16,16),(20,20),(24,24),(32,32),(40,40),(48,48),(64,64),(128,128),(256,256)])

santa(); penguins(); plow(); icon(); print('motion frames done')
