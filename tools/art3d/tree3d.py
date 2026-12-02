"""Bare Christmas tree growth (no hanging ornaments — those are separate sprites)
plus a twinkle idle and individual ornament / star renders."""
import bpy, math, sys, os, random
sys.path.insert(0, os.path.dirname(__file__))
from b3d import *
from mathutils import Vector

W, H, GROUND = 150, 240, 6

def mats():
    M = {}
    M['bark'] = mat('bark', (0.22, 0.12, 0.05), rough=0.8, bump=(18, 0.5))
    M['need'] = mat('need', (0.035, 0.20, 0.065), rough=0.52, sheen=0.5, coat=0.18, bump=(28, 0.22))
    M['need2'] = mat('need2', (0.025, 0.15, 0.045), rough=0.58, sheen=0.35, bump=(22, 0.18))
    M['need3'] = mat('need3', (0.05, 0.26, 0.08), rough=0.5, sheen=0.45, coat=0.12)
    M['snow'] = snow_mat('tsnow')
    M['star'] = mat('star', (1.0, 0.84, 0.28), rough=0.18, metal=0.92, emit=(1.0, 0.88, 0.4), emit_strength=1.6)
    M['gold'] = mat('gold', (1.0, 0.74, 0.22), rough=0.2, metal=1.0)
    M['sil'] = mat('osil', (0.85, 0.88, 0.92), rough=0.16, metal=0.9, coat=0.4)
    M['ribbon'] = mat('rib', (0.7, 0.02, 0.05), rough=0.4)
    M['boxg'] = mat('boxg', (0.05, 0.4, 0.16), rough=0.35, coat=0.4)
    M['boxb'] = mat('boxb', (0.1, 0.2, 0.75), rough=0.35, coat=0.4)
    M['boxy'] = mat('boxy', (0.9, 0.7, 0.1), rough=0.35, coat=0.4)
    M['tinsel'] = mat('tinsel', (0.95, 0.82, 0.28), rough=0.18, metal=1.0, coat=0.5)
    M['tinsel2'] = mat('tinsel2', (0.85, 0.9, 1.0), rough=0.15, metal=0.95)
    cols = [(1.0, 0.18, 0.18), (1.0, 0.85, 0.2), (0.25, 0.75, 1.0), (0.35, 1.0, 0.4), (1.0, 0.45, 0.9), (1.0, 1.0, 1.0)]
    M['leds'] = [mat(f'led{i}', c, rough=0.25, emit=c, emit_strength=20) for i, c in enumerate(cols)]
    M['red'] = mat('ored', (0.75, 0.03, 0.05), rough=0.16, coat=1.0, coat_rough=0.06)
    M['blue'] = mat('oblue', (0.06, 0.22, 0.78), rough=0.16, coat=1.0)
    M['glass'] = mat('oglass', (0.92, 0.95, 1.0), rough=0.08, coat=1.0, metal=0.15)
    return M

def star_mesh(loc, size, m, parent):
    root = empty(loc, parent=parent)
    # 5-point star from tapered cones + a glowing core
    for k in range(5):
        a = -math.pi / 2 + k * math.tau / 5
        tip = (math.cos(a) * size, 0, math.sin(a) * size)
        cylinder((tip[0] * 0.42, 0, tip[2] * 0.42), 0.016 * size / 0.16, size * 0.9, m, parent=root, r2=0.0015,
                 verts=6, rot=(0, math.atan2(tip[0], tip[2]), 0))
        # inner pentagon points
        a2 = a + math.tau / 10
        tip2 = (math.cos(a2) * size * 0.42, 0, math.sin(a2) * size * 0.42)
        cylinder((tip2[0] * 0.5, 0, tip2[2] * 0.5), 0.012 * size / 0.16, size * 0.4, m, parent=root, r2=0.002,
                 verts=5, rot=(0, math.atan2(tip2[0], tip2[2]), 0))
    sphere((0, 0, 0), (0.045 * size / 0.16,) * 3, m, parent=root, seg=20, rings=10)
    return root

def build_bare(grow, twinkle=0):
    """Tree only: branches, snow, lights, tinsel, gifts. No hanging baubles or star."""
    M = mats()
    root = empty()
    g = max(0.06, grow)
    th = 0.28 + 1.72 * g
    cylinder((0, 0, th / 2), 0.048 + 0.022 * g, th, M['bark'], parent=root, verts=28, r2=0.032 + 0.012 * g)
    n = 8
    for i in range(n):
        t = (i + 0.12) / n
        if t > g + 0.06: continue
        vis = min(1, (g + 0.06 - t) / 0.18)
        z = 0.26 + t * (th - 0.12)
        rad = (0.70 - 0.58 * t) * min(1, vis * 1.35) * (0.42 + 0.58 * g)
        ht = (0.30 - 0.035 * t) * vis
        matl = (M['need'], M['need2'], M['need3'])[i % 3]
        cylinder((0, 0, z + ht * 0.12), rad, ht, matl, parent=root, r2=0.016 + 0.02 * (1 - t), verts=48)
        # slightly smaller darker under-layer for volume
        cylinder((0, 0, z + ht * 0.02), rad * 0.92, ht * 0.85, M['need2'], parent=root, r2=0.02, verts=36)
        if g > 0.22 and vis > 0.7:
            cylinder((0, 0, z + ht * 0.55), rad * 0.68, 0.035, M['snow'], parent=root, r2=0.01, verts=36)
    # tinsel garland (only when the tree is mostly grown so it follows existing branches)
    if g > 0.55:
        pts = []
        for k in range(28):
            t = 0.12 + 0.8 * (k / 27)
            if t > g: break
            ang = k * 1.15
            rad = (0.62 - 0.48 * t) * 0.95
            z = 0.32 + t * (th - 0.2)
            pts.append((math.cos(ang) * rad * 0.88, math.sin(ang) * rad * 0.52, z + 0.03))
        if len(pts) >= 4:
            curve(pts, 0.012, M['tinsel'], parent=root)
            # a second looser strand
            pts2 = [(p[0] * 0.9, p[1] * 0.9, p[2] - 0.04) for p in pts[2:]]
            if len(pts2) >= 4:
                curve(pts2, 0.009, M['tinsel2'], parent=root)
    # string lights, only on existing layers
    if g > 0.35:
        for k in range(24):
            t = 0.10 + 0.82 * (k / 23)
            if t > g: continue
            ang = k * 1.55 + 0.2
            rad = (0.62 - 0.48 * t) * 0.92
            z = 0.30 + t * (th - 0.18)
            loc = (math.cos(ang) * rad * 0.84, math.sin(ang) * rad * 0.5, z + 0.03)
            on = ((k + twinkle * 3) % 4) != 0
            m = M['leds'][k % len(M['leds'])]
            if not on:
                m = mat(f'dim{k}_{twinkle}', (0.35, 0.35, 0.35), rough=0.3, emit=(0.4, 0.3, 0.2), emit_strength=0.35)
            sphere(loc, (0.028,) * 3, m, parent=root, seg=10, rings=6)
    # gifts at the base
    if g > 0.62:
        s = min(1, (g - 0.62) / 0.2)
        for (x, y, edge, mm, a) in ((-0.24, 0.14, 0.17, 'boxg', 0.3), (0.22, 0.10, 0.14, 'boxb', -0.25), (0.0, 0.24, 0.12, 'boxy', 0.5)):
            box((x, y, 0.02 + edge * s / 2), (edge * s, edge * s, edge * s), M[mm], parent=root, rot=(0, 0, a), bev=0.01)
            box((x, y, 0.02 + edge * s / 2), (edge * s * 0.18, edge * s * 1.02, edge * s * 1.02), M['ribbon'], parent=root, rot=(0, 0, a))
            box((x, y, 0.02 + edge * s * 0.92), (edge * s * 1.02, edge * s * 1.02, edge * s * 0.12), M['gold'], parent=root, rot=(0, 0, a), bev=0.008)
    root.rotation_euler = (0, 0, -0.18)
    return root

def frame(out, name, grow, twinkle=0):
    reset(16)
    build_bare(grow, twinkle)
    rig((0, 0, 1.05), 1.25)
    shadow_catcher()
    camera(W, H, GROUND, elev_deg=6)
    render(os.path.join(out, name))

def ornament(out, name, color, metal=0.15, hook=True):
    reset(16)
    if color == 'gold':
        m = mat('og', (1.0, 0.74, 0.22), rough=0.18, metal=1.0, coat=0.4)
    elif color == 'sil':
        m = mat('os', (0.88, 0.90, 0.94), rough=0.14, metal=0.95, coat=0.5)
    elif color == 'blue':
        m = mat('ob', (0.06, 0.22, 0.78), rough=0.14, coat=1.0, coat_rough=0.06)
    elif color == 'green':
        m = mat('ogn', (0.05, 0.45, 0.18), rough=0.16, coat=1.0)
    else:
        m = mat('or', (0.78, 0.03, 0.05), rough=0.14, coat=1.0, coat_rough=0.06)
    cap = mat('cap', (1.0, 0.78, 0.22), rough=0.25, metal=1.0)
    root = empty()
    sphere((0, 0, 0), (0.09, 0.09, 0.09), m, parent=root, seg=32, rings=20)
    # highlight fleck
    hl = mat('ohl', (1, 1, 1), rough=0.1, emit=(1, 1, 1), emit_strength=1.2)
    sphere((0.035, -0.03, 0.04), (0.018, 0.014, 0.016), hl, parent=root, seg=12, rings=8)
    if hook:
        cylinder((0, 0, 0.10), 0.016, 0.03, cap, parent=root, verts=16)
        torus((0, 0, 0.125), 0.018, 0.005, cap, parent=root, rot=(math.pi / 2, 0, 0))
    root.rotation_euler = (0.15, 0.4, 0.1)
    rig((0, 0, 0.02), 0.28)
    camera(36, 44, 4, elev_deg=8)
    render(os.path.join(out, name))

def star_sprite(out, name):
    reset(16)
    M = mats()
    star_mesh((0, 0, 0), 0.22, M['star'], None)
    rig((0, 0, 0), 0.4)
    camera(56, 56, 28, elev_deg=8)
    render(os.path.join(out, name))

if __name__ == '__main__':
    out = sys.argv[sys.argv.index('--') + 1]
    which = sys.argv[sys.argv.index('--') + 2:] or ['all']
    grows = [0.12, 0.26, 0.40, 0.55, 0.70, 0.84, 0.94, 1.0]
    if 'all' in which or 'grow' in which:
        for i, g in enumerate(grows):
            frame(out, f'tree_{i}.png', g, 0)
        frame(out, 'tree_8.png', 1.0, 1)
    if 'orn' in which or 'all' in which:
        ornament(out, 'orn_red.png', 'red')
        ornament(out, 'orn_gold.png', 'gold')
        ornament(out, 'orn_blue.png', 'blue')
        ornament(out, 'orn_sil.png', 'sil')
        ornament(out, 'orn_green.png', 'green')
        star_sprite(out, 'orn_star.png')
