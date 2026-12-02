"""Round 12: the user's HQ art (refs/penguins6, santa_full, tree) -> game sprites. Pixels are only cut, scaled and warped, never redrawn.
Writes into /workspace/deskfx-r12 (pack with tools/art3d/pack3d.py /workspace/deskfx-r12)."""
import math, os, shutil, glob, numpy as np, cv2
from PIL import Image
from scipy import ndimage as ndi
R = '/workspace/deskfx/refs/'; O = '/workspace/deskfx-r12/'; PREV = '/workspace/deskfx-r11/'
os.makedirs(O, exist_ok=True)
for f in glob.glob(PREV + '*.png'):
    n = os.path.basename(f)
    if n.startswith(('plow_', 'snowball_', 'sm_', 'vacuum_', 'icon_')) and not os.path.exists(O + n): shutil.copy(f, O + n)
def rs(im, w, h): return im.convert('RGBa').resize((w, h), Image.LANCZOS).convert('RGBA')
def rot(layer, ang, center): return layer.convert('RGBa').rotate(ang, resample=Image.BICUBIC, center=center).convert('RGBA')
def crop(im): return im.crop(im.getchannel('A').point(lambda v: 255 if v > 8 else 0).getbbox())

# ---------------- Santa: one continuous traveling-wave bob along the whole team, so the reins stay connected
def santa():
    src = crop(Image.open(R + 'santa_full.png').convert('RGBA')); src.save(O + 'santa_cut.png')
    W = 960; k = W / src.width; H = round(src.height * k); PAD = 16
    big = rs(src, W, H); canvas = Image.new('RGBA', (W, H + 2 * PAD)); canvas.alpha_composite(big, (0, PAD))
    a = np.array(canvas).astype(np.float32); a[..., :3] *= a[..., 3:] / 255          # premultiplied for interpolation
    CH = a.shape[0]; xs = np.arange(W, dtype=np.float32)
    lam = W / 6.4 / 0.95                                                      # ~0.95 rad of gallop phase per reindeer
    sleigh_x = W * 0.70                                                       # sleigh part rides more calmly
    amp = np.where(xs < sleigh_x, 5.0, 5.0 - 3.0 * np.clip((xs - sleigh_x) / (W * 0.08), 0, 1))
    yy = np.arange(CH, dtype=np.float32)[:, None] * np.ones((1, W), np.float32); xx = np.ones((CH, 1), np.float32) * xs[None]
    for f in range(16):
        t = 2 * math.pi * f / 16
        dy = amp * np.sin(t - xs / lam)
        dx = 1.6 * np.sin(t * 2 - xs / lam)[None] * 0                         # no horizontal warp (keeps pixels crisp)
        out = cv2.remap(a, xx, yy - dy[None], cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT, borderValue=0)
        al = out[..., 3:]; rgb = np.where(al > 0, out[..., :3] / np.maximum(al, 1e-3) * 255, 0)
        Image.fromarray(np.dstack([np.clip(rgb, 0, 255), al]).astype(np.uint8), 'RGBA').save(O + f'team_{f}.png')
    return k

# ---------------- Penguins: 6 poses
def penguins():
    pg = Image.open(R + 'penguins6.png').convert('RGBA'); a = np.array(pg)[..., 3] > 20
    lab, n = ndi.label(ndi.binary_dilation(a, iterations=5)); comps = []
    for i in range(1, n + 1):
        m = (lab == i) & a
        if m.sum() < 3000: continue
        ys, xs = np.where(m); comps.append((xs.min(), m))
    comps.sort(key=lambda t: t[0]); assert len(comps) == 6, len(comps)
    poses = []
    for _, m in comps:
        arr = np.array(pg).copy(); arr[..., 3] = np.where(ndi.binary_dilation(m, iterations=2), arr[..., 3], 0)
        poses.append(crop(Image.fromarray(arr, 'RGBA')))
    for i, p in enumerate(poses): p.save(O + f'peng_pose{i+1}.png')
    k = 112 / poses[0].height
    P = [rs(p, round(p.width * k), round(p.height * k)) for p in poses]
    def place(canvas_wh, im, bottom_pad):
        c = Image.new('RGBA', canvas_wh); c.alpha_composite(im, ((canvas_wh[0] - im.width) // 2, canvas_wh[1] - bottom_pad - im.height)); return c
    PX, PT, PB = 14, 12, 4
    cw = max(p.width for p in P[:3]) + 2 * PX; ch = max(p.height for p in P[:3]) + PT + PB
    # round 13: eased waddle synced to the steps - stance(1) / step(2) / stance(1) / step(3), forward lean, foot-plant squash
    for f in range(16):
        ph = 2 * math.pi * (f % 8) / 8; sn = math.sin(ph)
        pose = 0 if abs(sn) < 0.5 else (1 if sn > 0 else 2)
        plant = (1 - abs(sn)) ** 3
        im = P[pose]; im = rs(im, round(im.width * (1 + 0.018 * plant)), round(im.height * (1 - 0.035 * plant)))
        c = place((cw, ch), im, PB)
        tilt = 4.5 * math.copysign(abs(sn) ** 1.3, sn)
        c = rot(c, tilt - 3.0, (cw / 2, ch - PB))           # PIL: positive = counter-clockwise; -3 deg leans forward (sprite faces right)
        lift = round(2.2 * abs(sn) ** 1.5)
        o = Image.new('RGBA', c.size); o.alpha_composite(c, (round(0.8 * sn), -lift if lift else 0) if False else (round(0.8 * sn), 0))
        if lift: o2 = Image.new('RGBA', c.size); o2.alpha_composite(o.crop((0, lift, o.width, o.height)), (0, 0)); o = o2
        o.save(O + f'penguin_{f}.png')
    place((P[3].width + 8, P[3].height + 8), P[3], 4).save(O + 'penguin_dive.png')
    sw = max(P[4].width, P[5].width) + 12; sh = max(P[4].height, P[5].height) + 12
    seq = [4, 4, 4, 4, 4, 5, 5, 5, 4, 4, 4, 4]
    for f, s in enumerate(seq):
        t = 2 * math.pi * f / len(seq)
        c = place((sw, sh), P[s], 5)
        c = rot(c, 1.2 * math.sin(t * 2), (sw / 2, sh - 5))
        o = Image.new('RGBA', c.size); o.alpha_composite(c, (0, round(0.8 * math.sin(t * 3)))); o.save(O + f'penguin_slide_{f}.png')

# ---------------- Tree: baubles become draggable pieces; the holes are filled from the surrounding foliage
def tree():
    im = Image.open(R + 'tree.png').convert('RGBA'); im = im.crop((0, 0, 1036, 1492)); a = np.array(im); rgb = a[..., :3]
    g = cv2.medianBlur(cv2.cvtColor(rgb, cv2.COLOR_RGB2GRAY), 5)
    c = cv2.HoughCircles(g, cv2.HOUGH_GRADIENT, dp=1.2, minDist=60, param1=120, param2=34, minRadius=34, maxRadius=52)[0]
    c = [tuple(map(float, x)) for x in c]
    c = [x for x in c if not (abs(x[0] - 533) < 30 and abs(x[1] - 258) < 30)]          # false hit on foliage under the first garland
    c += [(757.0, 702.0, 40.0), (277.0, 1156.0, 40.0)]                                  # two baubles the detector missed
    def colour(x, y, r):
        p = rgb[int(y - r * .3):int(y + r * .5), int(x - r * .4):int(x + r * .4)].reshape(-1, 3).astype(int)
        r_, g_, b_ = np.median(p, 0)
        return 'red' if r_ > 150 and g_ < 110 else ('gold' if r_ > 180 and g_ > 120 else 'green')
    R0 = 40
    mask_all = np.zeros(a.shape[:2], np.uint8); items = []
    for x, y, r in c:
        x, y = int(x), int(y); k = colour(x, y, R0)
        yy, xx = np.ogrid[:a.shape[0], :a.shape[1]]
        circ = (xx - x) ** 2 + (yy - y) ** 2 <= (R0 + 3) ** 2
        cap = (abs(xx - x) <= 15) & (yy >= y - R0 - 34) & (yy <= y - R0 + 8) & (rgb[..., 0] > 150) & (rgb[..., 1] > 110) & (rgb[..., 2] < 120) & (a[..., 3] > 200)
        m = circ | cap
        mask_all |= m.astype(np.uint8); items.append((k, x, y, m))
    filled = cv2.inpaint(rgb, cv2.dilate(mask_all, np.ones((9, 9), np.uint8)), 7, cv2.INPAINT_TELEA)
    base = np.dstack([np.where(mask_all[..., None] > 0, filled, rgb), a[..., 3]])
    base = np.where(cv2.dilate(mask_all, np.ones((9, 9), np.uint8))[..., None] > 0, np.dstack([filled, a[..., 3]]), np.dstack([rgb, a[..., 3]])).astype(np.uint8)
    Image.fromarray(base, 'RGBA').save(O + 'tree_bare_full.png')
    TH = 540; TW = round(1036 * TH / 1492); kk = TH / 1492
    bare = Image.fromarray(base, 'RGBA'); full = rs(bare, TW, TH)
    sc = [0.22, 0.36, 0.5, 0.64, 0.78, 0.88, 0.95, 1.0]
    for i, s in enumerate(sc):
        w, h = max(2, round(TW * s)), max(2, round(TH * s)); c_ = Image.new('RGBA', (TW, TH)); c_.alpha_composite(rs(full, w, h), ((TW - w) // 2, TH - h)); c_.save(O + f'tree_{i}.png')
    tw = np.array(full).astype(np.float32); gold = (tw[..., 0] > 190) & (tw[..., 1] > 130) & (tw[..., 2] < 120)
    tw[..., :3] = np.where(gold[..., None], np.clip(tw[..., :3] * 1.12 + 8, 0, 255), tw[..., :3])
    Image.fromarray(tw.astype(np.uint8), 'RGBA').save(O + 'tree_8.png')
    # ornament sprites (one per colour, taken from real baubles) + default positions
    pick = {}
    for k, x, y, m in items:
        if k not in pick and 120 < y < 1300: pick[k] = (x, y, m)
    for k, (x, y, m) in pick.items():
        box = (x - R0 - 6, y - R0 - 40, x + R0 + 6, y + R0 + 6)
        sub = np.array(im.crop(box)); mm = m[box[1]:box[3], box[0]:box[2]]
        al = ndi.gaussian_filter(mm.astype(np.float32), 0.8); sub[..., 3] = (np.clip(al * 1.3, 0, 1) * sub[..., 3]).astype(np.uint8)
        sp = Image.fromarray(sub, 'RGBA'); rs(sp, round(sp.width * kk), round(sp.height * kk)).save(O + f'orn_{k}.png')
        print('orn', k, sp.size, '->', round(sp.width * kk), round(sp.height * kk))
    lines = []
    for k, x, y, m in sorted(items, key=lambda t: t[2]):
        # ornament sprite is anchored on the bauble's centre; the sprite centre is (R0+6, R0+40+... ) so store the bauble centre shifted
        lines.append((k, x / 1036, (y - 17) / 1492))   # sprite centre sits 17 source px above the bauble centre
    return lines, pick, R0

if __name__ == '__main__':
    santa(); penguins(); L, pick, R0 = tree()
    import json; json.dump({'orn': L, 'R0': R0}, open(O + 'orn.json', 'w'))
    print(len(L), 'ornaments')
