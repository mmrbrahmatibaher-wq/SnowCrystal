"""Cute cartoon Santa in a sleigh with chubby friendly reindeer. 8 gallop/wave frames, side view facing right."""
import bpy, math, sys, os
sys.path.insert(0, os.path.dirname(__file__))
from b3d import *
from mathutils import Vector

W, H = 410, 132

def mats():
    M = {}
    M['fur'] = mat('fur', (0.42, 0.22, 0.10), rough=0.5, sheen=0.5, coat=0.15)
    M['fur2'] = mat('fur2', (0.32, 0.16, 0.07), rough=0.55, sheen=0.4)
    M['muzzle'] = mat('muzzle', (0.96, 0.86, 0.72), rough=0.5, sss=0.2, sss_scale=0.03)
    M['dark'] = mat('hoof', (0.08, 0.05, 0.03), rough=0.4, coat=0.3)
    M['eye'] = mat('eye', (0.08, 0.05, 0.04), rough=0.25)
    M['hl'] = mat('hl', (1, 1, 1), emit=(1, 1, 1), emit_strength=2)
    M['antler'] = mat('antler', (0.55, 0.32, 0.16), rough=0.45, coat=0.2)
    M['rednose'] = mat('rnose', (0.95, 0.12, 0.08), rough=0.2, coat=1.0, emit=(1.0, 0.15, 0.08), emit_strength=4)
    M['harness'] = mat('harness', (0.70, 0.05, 0.08), rough=0.35, coat=0.5)
    M['gold'] = mat('gold', (1.0, 0.62, 0.12), rough=0.22, metal=0.85, coat=0.3)
    M['sleigh'] = mat('sleigh', (0.78, 0.05, 0.08), rough=0.25, coat=0.8, coat_rough=0.08)
    M['inside'] = mat('inside', (0.35, 0.04, 0.06), rough=0.55)
    M['red'] = mat('coat', (0.82, 0.06, 0.08), rough=0.4, coat=0.45, sheen=0.3)
    M['cream'] = mat('cream', (0.98, 0.94, 0.86), rough=0.7, sheen=0.8, bump=(30, 0.25))
    M['skin'] = mat('skin', (1.0, 0.72, 0.60), rough=0.4, sss=0.45, sss_radius=(1, 0.4, 0.25), sss_scale=0.04)
    M['pink'] = mat('blush', (1.0, 0.42, 0.48), rough=0.55)
    M['nred'] = mat('nred', (0.92, 0.12, 0.10), rough=0.25, coat=0.6)
    M['lip'] = mat('lip', (0.75, 0.2, 0.22), rough=0.4)
    M['mitten'] = mat('mitten', (0.82, 0.06, 0.08), rough=0.4, coat=0.3)
    M['boot'] = mat('boot', (0.22, 0.12, 0.06), rough=0.45, coat=0.25)
    M['belt'] = mat('belt', (0.16, 0.08, 0.04), rough=0.4)
    M['sack'] = mat('sack', (0.78, 0.06, 0.08), rough=0.45, coat=0.3)
    M['rein'] = mat('rein', (0.35, 0.16, 0.05), rough=0.5)
    M['boxg'] = mat('boxg', (0.08, 0.55, 0.22), rough=0.3, coat=0.5)
    M['boxb'] = mat('boxb', (0.1, 0.3, 0.85), rough=0.3, coat=0.5)
    M['boxy'] = mat('boxy', (1.0, 0.72, 0.1), rough=0.3, coat=0.5)
    return M

def cute_leg(parent, hip, a_hip, a_knee, M, upper=0.07, lower=0.065, r=0.028):
    hp = empty(hip, parent=parent, rot=(0, a_hip, 0))
    sphere((0, 0, 0), (r * 1.3, r * 1.15, r * 1.3), M['fur'], parent=hp, seg=16, rings=8)
    cylinder((0, 0, -upper / 2), r, upper, M['fur'], parent=hp, r2=r * 0.85, verts=16)
    kn = empty((0, 0, -upper), parent=hp, rot=(0, a_knee, 0))
    cylinder((0, 0, -lower / 2), r * 0.75, lower, M['fur'], parent=kn, r2=r * 0.65, verts=16)
    sphere((0.006, 0, -lower - 0.01), (r * 0.85, r * 0.8, r * 0.55), M['dark'], parent=kn, seg=12, rings=6)

DS = 1.25
def reindeer(loc, phase, M, idx, rudolph=False):
    root = empty(loc); root.scale = (DS,) * 3
    p = phase * math.tau
    body = empty((0, 0, 0.015 * math.sin(2 * p)), parent=root, rot=(0, -0.05 * math.cos(p), 0))
    fam = f'Deer{idx}'
    # chubby round body + chest + rump
    meta([((0, 0, 0.02), (0.15, 0.11, 0.11)), ((0.09, 0, 0.03), (0.10, 0.10, 0.11)),
          ((-0.10, 0, 0.02), (0.10, 0.10, 0.10))], M['fur'], parent=body, resolution=0.01, family=fam)
    headp = empty((0.18, 0, 0.16), parent=body, rot=(0, 0.1 * math.sin(p + 1), 0))
    # big cute head
    meta([((0.03, 0, 0.02), (0.09, 0.08, 0.08))], M['fur'], parent=headp, resolution=0.008, family=fam)
    meta([((0.10, 0, -0.01), (0.055, 0.05, 0.04))], M['muzzle'], parent=headp, resolution=0.007, family=f'Muz{idx}')
    if rudolph:
        sphere((0.155, 0, 0.005), (0.032, 0.032, 0.028), M['rednose'], parent=headp)
    else:
        sphere((0.148, 0, 0.004), (0.022, 0.022, 0.02), M['dark'], parent=headp)
    for sy in (1, -1):
        # simple friendly oval eyes
        sphere((0.08, -0.04 * sy, 0.04), (0.018, 0.014, 0.022), M['eye'], parent=headp, seg=12, rings=8)
        sphere((0.09, -0.046 * sy, 0.05), (0.006, 0.005, 0.006), M['hl'], parent=headp, seg=8, rings=6)
        # ear
        sphere((-0.01, 0.06 * sy, 0.07), (0.025, 0.012, 0.03), M['fur'], parent=headp, rot=(0.4 * sy, -0.3, 0.2 * sy))
        # short cute antlers
        b = Vector((0.0, 0.03 * sy, 0.08))
        curve([b, b + Vector((-0.01, 0.02 * sy, 0.06)), b + Vector((-0.03, 0.03 * sy, 0.10))], 0.01, M['antler'], parent=headp, taper=[1.1, 0.8, 0.4])
        t0 = b + Vector((-0.005, 0.018 * sy, 0.05))
        curve([t0, t0 + Vector((0.03, 0.008 * sy, 0.035))], 0.007, M['antler'], parent=headp, taper=[1, 0.4])
    sphere((-0.18, 0, 0.04), (0.03, 0.024, 0.03), M['muzzle'], parent=body, rot=(0, -0.5, 0))
    torus((0.08, 0, 0.02), 0.10, 0.014, M['harness'], parent=body, rot=(0, math.pi / 2 - 0.2, 0), scale=(1.05, 0.9, 1))
    for sy, off in ((-1, 0.0), (1, 0.12)):
        q = p + off * math.tau
        cute_leg(body, (0.09, 0.055 * sy, -0.04), -0.5 - 0.5 * math.sin(q), 0.2 + 0.8 * max(0.0, math.cos(q)), M)
        cute_leg(body, (-0.10, 0.055 * sy, -0.03), 0.5 + 0.45 * math.sin(q + 2.2), -0.2 - 0.7 * max(0.0, math.cos(q + 2.2)), M)
    return root, (loc[0] + 0.22 * DS, loc[2] + 0.16 * DS), (loc[0] + 0.10 * DS, loc[2] - 0.02 * DS)

SL = 0.95
def santa_sleigh(loc, M, wave):
    root = empty(loc); root.scale = (SL,) * 3
    # rounder cute sleigh
    box((0.0, 0, 0.02), (0.95, 0.58, 0.34), M['sleigh'], parent=root, bev=0.12, segs=5)
    box((-0.34, 0, 0.20), (0.34, 0.58, 0.58), M['sleigh'], parent=root, bev=0.14, segs=5)
    box((0.04, 0, 0.14), (0.78, 0.44, 0.10), M['inside'], parent=root, bev=0.03)
    curve([(0.48, -0.30, 0.06), (0.58, -0.30, 0.20), (0.52, -0.30, 0.32)], 0.02, M['gold'], parent=root)
    curve([(0.48, 0.30, 0.06), (0.58, 0.30, 0.20), (0.52, 0.30, 0.32)], 0.02, M['gold'], parent=root)
    for sy in (-1, 1):
        y = 0.24 * sy
        curve([(-0.58, y, -0.26), (-0.15, y, -0.30), (0.48, y, -0.30), (0.70, y, -0.18), (0.68, y, -0.06)], 0.022, M['gold'], parent=root)
    # presents in back
    for (x, z, s, m_, a) in ((-0.40, 0.58, 0.10, 'boxg', 0.3), (-0.26, 0.56, 0.085, 'boxb', -0.4), (-0.34, 0.68, 0.07, 'boxy', 0.1)):
        box((x, 0.02, z), (s, s, s), M[m_], parent=root, rot=(0.15, a, 0.25), bev=0.01)
    # --- cute Santa ---
    s = empty((0.02, 0, 0.14), parent=root, rot=(0, 0, -0.5))
    # chubby round body
    meta([((0.02, 0, 0.16), (0.28, 0.24, 0.24)), ((0.0, 0, 0.34), (0.18, 0.18, 0.14))], M['red'], parent=s, resolution=0.01, family='SantaRed')
    # cream fur hem + front trim
    torus((0.02, 0, 0.02), 0.26, 0.045, M['cream'], parent=s, rot=(0.1, 0, 0), scale=(1.05, 1.0, 0.65))
    curve([(0.22, 0.0, 0.40), (0.28, 0.0, 0.22), (0.28, 0.0, 0.05)], 0.04, M['cream'], parent=s)
    # dark brown belt + big gold/orange square buckle
    torus((0.03, 0, 0.14), 0.26, 0.04, M['belt'], parent=s, rot=(0.06, 0, 0), scale=(1.04, 0.98, 1))
    box((0.28, 0.0, 0.14), (0.07, 0.10, 0.09), M['gold'], parent=s, rot=(0, 0, -0.15), bev=0.008)
    # head
    hd = empty((0.06, 0, 0.52), parent=s, rot=(0, -0.04 * wave, 0.08 * wave))
    sphere((0, 0, 0), (0.14, 0.13, 0.14), M['skin'], parent=hd, seg=32, rings=16)
    # closed happy smiling eyes (arcs)
    for sy in (-1, 1):
        curve([(0.10, 0.045 * sy, 0.04), (0.12, 0.062 * sy, 0.055), (0.105, 0.078 * sy, 0.04)], 0.011, M['eye'], parent=hd)
        # rosy cheeks
        sphere((0.08, 0.10 * sy, -0.01), (0.035, 0.045, 0.03), M['pink'], parent=hd, seg=16, rings=8)
    # big round red nose
    sphere((0.15, 0, 0.01), (0.045, 0.042, 0.04), M['nred'], parent=hd, seg=20, rings=12)
    # small open smiling mouth
    curve([(0.11, -0.03, -0.04), (0.125, 0, -0.055), (0.11, 0.03, -0.04)], 0.012, M['lip'], parent=hd)
    # fluffy cream beard + mustache
    meta([((0.06, 0, -0.12), (0.14, 0.15, 0.13)), ((0.04, 0, -0.22), (0.12, 0.13, 0.12)),
          ((0.00, 0, -0.16), (0.10, 0.14, 0.10))], M['cream'], parent=hd, resolution=0.008, family='Beard')
    for sy in (-1, 1):
        # mustache
        sphere((0.13, 0.05 * sy, -0.025), (0.04, 0.05, 0.025), M['cream'], parent=hd, rot=(0.5 * sy, 0.1, 0.2 * sy), seg=16, rings=8)
    # hat: red with cream brim + pom-pom
    torus((0, 0, 0.09), 0.125, 0.042, M['cream'], parent=hd, rot=(0, -0.2, 0))
    curve([(0.0, 0, 0.10), (-0.05, 0, 0.22), (-0.16, 0, 0.24), (-0.24, 0, 0.16)], 0.11, M['red'], parent=hd, taper=[1.0, 0.7, 0.35, 0.12])
    sphere((-0.26, 0, 0.14), (0.05,) * 3, M['cream'], parent=hd, seg=16, rings=8)
    # red sack over left shoulder
    meta([((-0.16, 0.16, 0.32), (0.16, 0.14, 0.16)), ((-0.12, 0.16, 0.46), (0.07, 0.07, 0.08))], M['sack'], parent=s, resolution=0.01, family='Sack')
    # waving right arm (in front) + mitten
    sh = Vector((0.10, -0.18, 0.34))
    wave_hand = Vector((0.32 + 0.02 * wave, -0.22, 0.55 + 0.06 * wave))
    curve([sh, (sh + wave_hand) / 2 + Vector((0.04, -0.04, 0.06)), wave_hand], 0.055, M['red'], parent=s, taper=[1, 0.9, 0.85])
    torus(wave_hand - Vector((0.03, 0, 0.02)), 0.04, 0.02, M['cream'], parent=s, rot=(0, math.pi / 2, 0))
    sphere(wave_hand + Vector((0.03, 0, 0.01)), (0.05, 0.045, 0.045), M['mitten'], parent=s, seg=16, rings=8)
    # other arm toward reins
    sh2 = Vector((0.08, 0.16, 0.30)); hand2 = Vector((0.28, 0.12, 0.22))
    curve([sh2, (sh2 + hand2) / 2, hand2], 0.05, M['red'], parent=s, taper=[1, 0.9, 0.85])
    torus(hand2, 0.035, 0.016, M['cream'], parent=s, rot=(0, math.pi / 2, 0))
    sphere(hand2 + Vector((0.03, 0, 0)), (0.04, 0.035, 0.035), M['mitten'], parent=s, seg=12, rings=8)
    from mathutils import Matrix
    hw = Vector(loc) + (Vector((0.02, 0, 0.14)) + Matrix.Rotation(-0.5, 3, 'Z') @ (hand2 + Vector((0.04, 0, 0)))) * SL
    return root, hw

def team(out, f, n=8):
    reset(20)
    M = mats()
    ph = f / n
    world = empty()
    sl, hand = santa_sleigh((-1.40, 0, -0.16), M, math.sin(ph * math.tau))
    sl.parent = world
    ends = []
    for i in range(4):
        x = -0.30 + i * 0.6; z = -0.12 + i * 0.03
        d, head, chest = reindeer((x, 0.02 if i % 2 else -0.02, z), (ph + i * 0.27) % 1, M, i, rudolph=(i == 3))
        d.parent = world; ends.append((head, chest))
    for i, (head, chest) in enumerate(ends):
        a = Vector((hand.x, hand.y, hand.z)); b = Vector((head[0] - 0.02, -0.06, head[1] - 0.04))
        mid = (a + b) / 2 + Vector((0, 0, -0.06 - 0.01 * i))
        curve([a, mid, b], 0.006, M['rein'], parent=world)
    prev = Vector((-0.80, -0.03, -0.20))
    for i, (head, chest) in enumerate(ends):
        cur = Vector((chest[0] - 0.28, -0.03, chest[1] + 0.01))
        curve([prev, (prev + cur) / 2 + Vector((0, 0, -0.02)), cur], 0.009, M['harness'], parent=world)
        prev = Vector((chest[0] - 0.05, -0.03, chest[1] + 0.0))
    world.rotation_euler = (0, 0, -0.12)
    rig((0, 0, 0), 1.6)
    camera(W, H, H / 2, elev_deg=7)
    render(os.path.join(out, f'team_{f}.png'))

if __name__ == '__main__':
    out = sys.argv[sys.argv.index('--') + 1]
    fr = [int(a) for a in sys.argv[sys.argv.index('--') + 2:]] or list(range(8))
    for f in fr: team(out, f)
