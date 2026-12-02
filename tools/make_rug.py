"""Procedural Persian rug texture for Barfi.
Outputs: rug.png (preview) and rug.rgba.z (zlib-compressed raw RGBA, 8-byte header w,h little-endian)."""
import numpy as np, zlib, struct, sys
from PIL import Image

KN = 2                      # pixels per knot
BW, BH = 1200, 800          # rug body size (pixels)
FR = 56                     # fringe length each short end
W, H = BW + 2 * FR, BH
rng = np.random.default_rng(7)

PAL = {
    'red':    (150, 22, 30),
    'red2':   (178, 38, 40),
    'navy':   (22, 30, 66),
    'navy2':  (34, 48, 96),
    'gold':   (214, 164, 72),
    'gold2':  (184, 128, 48),
    'ivory':  (236, 220, 186),
    'sky':    (96, 138, 168),
    'brown':  (48, 24, 20),
    'green':  (62, 96, 70),
    'rose':   (204, 96, 92),
}
def C(n): return np.array(PAL[n], np.float32)

# knot grid coordinates (centre of each knot), body coordinates centred at 0
ky, kx = np.mgrid[0:BH // KN, 0:BW // KN].astype(np.float32)
X = (kx + 0.5) * KN - BW / 2
Y = (ky + 0.5) * KN - BH / 2
img = np.zeros(X.shape + (3,), np.float32)

def paint(mask, col):
    img[mask] = C(col) if isinstance(col, str) else col

ax, ay = np.abs(X), np.abs(Y)
# distance from outer edge
dEdge = np.minimum(BW / 2 - ax, BH / 2 - ay)

# ---------------- field ----------------
paint(np.ones_like(X, bool), 'red')
# mirrored coordinates for 4-fold symmetry
mx, my = ax, ay
# all-over lattice of small rosettes (diamond lattice)
s = 46.0
u = (mx + my) / s; v = (mx - my) / s
fu, fv = u - np.round(u), v - np.round(v)
r = np.sqrt(fu ** 2 + fv ** 2) * s
th = np.arctan2(fv, fu)
petal = r < 9 + 4 * np.cos(4 * th)
paint(petal, 'navy2')
paint(r < 5.0, 'gold')
paint(r < 2.2, 'ivory')
# secondary small buds on the other lattice
u2 = (mx + my) / s + 0.5; v2 = (mx - my) / s + 0.5
fu2, fv2 = u2 - np.round(u2), v2 - np.round(v2)
r2 = np.sqrt(fu2 ** 2 + fv2 ** 2) * s
th2 = np.arctan2(fv2, fu2)
paint((r2 < 6 + 2.5 * np.cos(6 * th2)) & (r2 > 2.5), 'ivory')
paint(r2 <= 2.5, 'rose')
# scrolling vines
vine1 = np.abs(np.sin(mx / 23.0) * 12 - ((my % 46) - 23)) < 1.8
vine2 = np.abs(np.sin(my / 23.0 + 1.3) * 12 - ((mx % 46) - 23)) < 1.6
vines = (vine1 | vine2) & ~petal & (r2 > 7)
paint(vines, 'gold2')
# leaves along vines (small ellipses)
leafu = ((mx + 11) % 46) - 23; leafv = ((my + 30) % 46) - 23
paint(((leafu / 7) ** 2 + (leafv / 3) ** 2 < 1) & ~petal, 'green')

# ---------------- corner spandrels ----------------
fx0, fy0 = BW / 2 - 132, BH / 2 - 132        # field half-size
cxp, cyp = fx0 - mx, fy0 - my                # distance from field corner (positive inside)
rc = np.sqrt(np.maximum(cxp, 0) ** 2 * 0.9 + np.maximum(cyp, 0) ** 2)
thc = np.arctan2(cyp, cxp)
Rc = 150 * (1 + 0.10 * np.cos(10 * thc))
inField = (cxp > 0) & (cyp > 0)
spand = inField & (rc < Rc)
paint(inField & (rc < Rc + 6) & ~spand, 'gold')
paint(spand, 'navy')
# spandrel inner decoration
paint(spand & (np.abs(rc - 95) < 2.2), 'gold')
pc = spand & (rc < 92) & (np.cos(thc * 12) > 0.55) & (rc > 30)
paint(pc, 'sky')
paint(spand & (rc < 28), 'red2')
paint(spand & (rc < 14), 'gold')
cr_r = np.sqrt(((mx % 28) - 14) ** 2 + ((my % 28) - 14) ** 2)
paint(spand & (rc > 100) & (cr_r < 4), 'gold')
paint(spand & (rc > 100) & (cr_r < 1.8), 'ivory')

# ---------------- central medallion ----------------
ex, ey = X / 1.28, Y           # elliptical
rm = np.sqrt(ex ** 2 + ey ** 2)
tm = np.arctan2(ey, ex)
Rm = 178 * (1 + 0.09 * np.cos(16 * tm) + 0.06 * np.cos(8 * tm))
# pendants along long axis
def pendant(cx):
    dx, dy = (X - cx), Y
    rr = np.sqrt((dx / 1.0) ** 2 + (dy / 0.75) ** 2)
    tt = np.arctan2(dy, dx)
    return rr, 46 * (1 + 0.15 * np.cos(8 * tt))
pr1, pR1 = pendant(-305); pr2, pR2 = pendant(305)
stem = (ax < 330) & (ay < 7) & (ax > 150)
med_out = (rm < Rm + 8) | (pr1 < pR1 + 6) | (pr2 < pR2 + 6) | (stem & (ay < 9))
med = (rm < Rm) | (pr1 < pR1) | (pr2 < pR2) | stem
paint(med_out & ~med, 'gold')
paint(med, 'navy')
# outline in dark brown just outside gold
ring_dark = ((rm >= Rm + 8) & (rm < Rm + 11)) & ~((pr1 < pR1 + 9) | (pr2 < pR2 + 9))
paint(ring_dark, 'brown')
# pendant inner
paint(((pr1 < pR1 * 0.55) | (pr2 < pR2 * 0.55)), 'red2')
paint(((pr1 < 9) | (pr2 < 9)), 'gold')
# medallion inner rings
mr = rm / (Rm / 178)
paint(med & (mr < 150) & (mr > 146), 'gold')
star = mr < 120 * (1 + 0.22 * np.abs(np.cos(4 * tm)) ** 3)
paint(med & star, 'red')
paint(med & star & (np.abs(mr - 112 * (1 + 0.22 * np.abs(np.cos(4 * tm)) ** 3)) < 3), 'gold')
# floral ring between 120 and 146: arabesque
arab = med & ~star & (mr < 146) & (np.cos(tm * 24) * 0.5 + 0.5 > (mr - 120) / 26)
paint(arab, 'sky')
# inner floral of star
paint(med & star & (mr < 95) & (np.cos(8 * tm) > 0.3) & (mr > 52), 'navy2')
paint(med & star & (mr < 70) & (np.cos(16 * tm + 0.5) > 0.6) & (mr > 52), 'gold')
cen = mr < 48 * (1 + 0.15 * np.cos(8 * tm))
paint(cen, 'ivory')
paint(mr < 36 * (1 + 0.2 * np.cos(8 * tm)), 'gold')
paint(mr < 22, 'red2')
paint((mr < 22) & (np.cos(6 * tm) > 0.4) & (mr > 8), 'gold')
paint(mr < 6, 'navy')
# dots in navy medallion ground
md = np.sqrt(((X % 22) - 11) ** 2 + ((Y % 22) - 11) ** 2)
paint(med & ~star & (mr >= 150) & (rm < Rm - 6) & (md < 2.6), 'gold')

# ---------------- borders ----------------
# outer guard
paint(dEdge < 16, 'red2')
gd = np.where(ax / (BW / 2) > ay / (BH / 2), my, mx)   # coordinate along border
paint((dEdge < 16) & (np.abs((gd % 16) - 8) < 3) & (np.abs(dEdge - 9) < 3), 'gold')
paint(dEdge < 5, 'brown')
paint((dEdge >= 5) & (dEdge < 7), 'gold2')
paint((dEdge >= 15) & (dEdge < 18), 'brown')
# main border
mb = (dEdge >= 18) & (dEdge < 104)
paint(mb, 'navy')
t = dEdge - 18          # 0..86 across
# along-border coordinate continuous around corner
along = np.where((BW / 2 - ax) < (BH / 2 - ay), Y, X)
rosettes_u = (np.abs(along) % 86) - 43
rr = np.sqrt(rosettes_u ** 2 + (t - 43) ** 2)
tr = np.arctan2(t - 43, rosettes_u)
ros = mb & (rr < 26 * (1 + 0.18 * np.cos(8 * tr)))
paint(mb & (rr < 26 * (1 + 0.18 * np.cos(8 * tr)) + 3) & ~ros, 'gold')
paint(ros, 'red')
paint(ros & (rr < 16 * (1 + 0.25 * np.cos(6 * tr))), 'ivory')
paint(ros & (rr < 8), 'gold')
paint(ros & (rr < 3.5), 'navy')
# meander vine across the border
mv = mb & (np.abs(t - 43 - 28 * np.sin(np.abs(along) / 86 * np.pi * 2 + np.pi / 2)) < 2.2) & (rr > 30)
paint(mv, 'gold')
# little palmettes between
pal_r = np.sqrt(((np.abs(along) + 43) % 86 - 43) ** 2 * 2 + (t - 43) ** 2)
paint(mb & (pal_r < 10) & (rr > 30), 'sky')
paint(mb & (pal_r < 4) & (rr > 30), 'rose')
# inner guard
ig = (dEdge >= 104) & (dEdge < 130)
paint(ig, 'ivory')
paint(ig & ((dEdge < 107) | (dEdge >= 127)), 'brown')
zig = ig & (np.abs(((gd % 20) - 10) * 0.9 - (dEdge - 117) * 1.0) < 3.0) & (dEdge >= 109) & (dEdge < 125)
paint(zig, 'red2')
paint(ig & (np.abs(((gd + 10) % 20) - 10) < 2) & (np.abs(dEdge - 117) < 2), 'navy')
paint((dEdge >= 130) & (dEdge < 133), 'gold')

# ---------------- knot texture & wear ----------------
# per-knot colour jitter + abrash (horizontal bands of dye variation)
jit = rng.normal(0, 0.035, X.shape)[..., None]
abr = (0.03 * np.sin(ky / 37.0 + 1.1) + 0.02 * np.sin(ky / 13.0))[..., None]
img = img * (1 + jit + abr)
# light wear patches
wear = rng.random(X.shape)
img = np.where((wear > 0.997)[..., None], img * 0.85 + 30, img)

# upscale knots to pixels, give each knot a small bevel
big = np.repeat(np.repeat(img, KN, 0), KN, 1)
yy, xx = np.mgrid[0:BH, 0:BW]
bevel = np.where(((xx % KN) == KN - 1) | ((yy % KN) == KN - 1), 0.88, 1.04)[..., None]
big = np.clip(big * bevel, 0, 255)
# soft vignette of pile shading
vig = 1 - 0.10 * ((xx - BW / 2) ** 2 / (BW / 2) ** 2 + (yy - BH / 2) ** 2 / (BH / 2) ** 2)
big *= vig[..., None]

out = np.zeros((H, W, 4), np.float32)
out[:, FR:FR + BW, :3] = big
out[:, FR:FR + BW, 3] = 255
# kilim end bands (flat weave) at short ends
for side in (0, 1):
    x0 = FR if side == 0 else FR + BW - 10
    band = out[:, x0:x0 + 10]
    band[..., :3] = C('ivory') * (0.92 + 0.08 * ((np.arange(H) % 4) < 2))[:, None, None]
    band[:, (0 if side == 0 else 9), :3] = C('brown')
# fringes: bundles of cream threads
cream = np.array([232, 222, 196], np.float32)
yb = np.arange(H)
for side in (0, 1):
    for y0 in range(2, H, 9):
        L = FR - 4 - rng.integers(0, 14)
        wav = rng.normal(0, 0.7)
        for k in range(5):
            yt = y0 + k * 1.3
            for i in range(L):
                x = FR - 1 - i if side == 0 else FR + BW + i
                yy_ = yt + wav * i * 0.12 + 1.6 * np.sin(i * 0.15 + y0)
                yi = int(yy_)
                if 0 <= yi < H:
                    shade = 0.85 + 0.15 * np.sin(k * 1.7) - 0.15 * (i / FR)
                    out[yi, x, :3] = cream * shade
                    out[yi, x, 3] = 255 * (1 - max(0, i - L + 6) / 6.0)
out = np.clip(out, 0, 255).astype(np.uint8)
Image.fromarray(out, 'RGBA').save(sys.argv[1] + '/rug.png')
raw = struct.pack('<ii', W, H) + out.tobytes()
open(sys.argv[2] + '/rug.rgba.z', 'wb').write(zlib.compress(raw, 9))
print(W, H, len(raw))
