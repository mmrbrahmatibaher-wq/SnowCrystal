"""Glossy cartoon penguin (Pixar-ish): 8-frame waddle facing right + belly slide."""
import bpy, math, sys, os
sys.path.insert(0, os.path.dirname(__file__))
from b3d import *

NAVY = (0.018, 0.04, 0.16); CREAM = (1.0, 0.86, 0.66); ORANGE = (1.0, 0.36, 0.02)
W, H, GROUND = 46, 56, 3
SCALE = 0.43   # model is ~1 unit tall -> 44 DIP

def build():
    root = empty()
    body_pivot = empty(parent=root)                       # waddle roll around the ground point
    navy = mat('navy', NAVY, rough=0.33, coat=0.3, coat_rough=0.12)
    cream = mat('cream', CREAM, rough=0.45, sss=0.12, sss_radius=(1, 0.7, 0.5), sss_scale=0.03, sheen=0.1)
    orange = mat('orange', ORANGE, rough=0.3, coat=0.5, sss=0.2, sss_radius=(1, 0.4, 0.1), sss_scale=0.03)
    black = mat('eye', (0.01, 0.01, 0.015), rough=0.05, coat=1.0, coat_rough=0.02)
    white = mat('hl', (1, 1, 1), rough=0.2, emit=(1, 1, 1), emit_strength=3.0)
    pink = mat('blush', (1.0, 0.35, 0.42), rough=0.6, alpha=0.55)
    head = empty((0, 0, 0.50), parent=body_pivot)      # neck pivot; head parts are relative to it
    meta([((0, 0, 0.25), (0.32, 0.31, 0.25))], navy, parent=body_pivot, resolution=0.01, family='PgNavy')
    meta([((0.01, 0, 0.23), (0.365, 0.36, 0.315))], navy, parent=head, resolution=0.01, family='PgNavy')
    meta([((0.13, 0, 0.26), (0.23, 0.245, 0.22)), ((0.16, 0, 0.50), (0.15, 0.2, 0.13))], cream, parent=body_pivot, resolution=0.01, family='PgCream')
    meta([((0.18, 0.11, 0.25), (0.19, 0.165, 0.19)), ((0.18, -0.11, 0.25), (0.19, 0.165, 0.19)), ((0.17, 0, 0.12), (0.18, 0.2, 0.14))], cream, parent=head, resolution=0.01, family='PgCream')
    for sy in (1, -1):
        sphere((0.40, 0.12 * sy, 0.245), (0.04, 0.042, 0.062), black, parent=head, rot=(0, 0, 0.25 * sy))
        sphere((0.435, 0.12 * sy - 0.01, 0.268), (0.014, 0.016, 0.019), white, parent=head)
        sphere((0.44, 0.12 * sy + 0.015, 0.228), (0.006, 0.007, 0.008), white, parent=head)
        if sy < 0: sphere((0.345, 0.185 * sy, 0.12), (0.02, 0.055, 0.035), pink, parent=head, rot=(0, 0, 0.5 * sy))
    bk = cylinder((0.50, 0, 0.145), 0.085, 0.16, orange, parent=head, rot=(0, math.pi / 2, 0), r2=0.015)
    bk.scale = (0.8, 1.0, 1.0); subsurf(bk, 2)
    # wings on shoulder pivots
    wings = []
    for sy in (1, -1):
        piv = empty((0.0, 0.31 * sy, 0.47), parent=body_pivot)
        wg = sphere((0, 0.02 * sy, -0.17), (0.10, 0.045, 0.21), navy, parent=piv, rot=(0.22 * sy, 0, 0))
        wings.append((piv, sy))
    feet = []
    for sy in (1, -1):
        f = sphere((0.12, 0.13 * sy, 0.03), (0.13, 0.075, 0.035), orange, parent=root, rot=(0, 0, 0.2 * sy))
        feet.append((f, sy))
    root.scale = (SCALE,) * 3
    return root, body_pivot, wings, feet, head

def walk_frames(out):
    for f in range(16):
        reset()
        root, body, wings, feet, head = build()
        p = f / 16 * math.tau
        root.rotation_euler = (0, 0, -0.85)
        body.rotation_euler = (0.16 * math.sin(p), 0.04 * math.sin(2*p), 0.05 * math.sin(p))
        body.location = (0, 0, 0.04 * max(0, -math.cos(2*p)))
        head.rotation_euler = (-0.05 * math.sin(p), 0.03 * math.cos(2 * p), 0)
        for piv, sy in wings:
            piv.rotation_euler = (sy * (0.25 + 0.25 * max(0, math.sin(p) * sy)), 0.15 * math.sin(p + (0 if sy > 0 else math.pi)), 0)
        for ft, sy in feet:
            ph = math.sin(p) * sy
            ft.location.x = 0.12 + 0.07 * math.cos(p) * sy
            ft.location.z = 0.03 + 0.05 * max(0, ph)
            ft.rotation_euler = (0, -0.3 * max(0, ph), 0.2 * sy)
        rig((0, 0, 0.25), 0.5)
        shadow_catcher()
        camera(W, H, GROUND, elev_deg=10)
        render(os.path.join(out, f'penguin_{f}.png'))

def slide_frames(out, n=8):
    """Belly-slide cycle: body on the tummy, flippers paddle, slight wobble, feet kick."""
    for f in range(n):
        reset()
        root, body, wings, feet, head = build()
        p = f / n * math.tau
        root.rotation_euler = (0, 0, -0.85)
        # lie on belly, slight roll and yaw as they steer
        body.rotation_euler = (0.10 * math.sin(p), math.radians(78) + 0.06 * math.sin(2 * p), 0.08 * math.sin(p))
        body.location = (-0.32, 0.02 * math.sin(p), 0.22 + 0.03 * math.sin(2 * p))
        # head up, looking ahead, little bob
        head.rotation_euler = (0.05 * math.sin(p + 0.4), math.radians(-50) + 0.08 * math.sin(p), 0.04 * math.cos(p))
        for piv, sy in wings:
            # paddling flippers: one up, one down
            piv.rotation_euler = (sy * (0.15 + 0.7 * math.sin(p) * sy), -0.7 + 0.35 * math.sin(p + (0 if sy > 0 else math.pi)), 0.2 * math.sin(p) * sy)
        for ft, sy in feet:
            ft.location = (-0.52 + 0.04 * math.sin(p + sy), 0.12 * sy, 0.10 + 0.04 * max(0, math.sin(p) * sy))
            ft.rotation_euler = (0.2 * sy, -1.1 + 0.25 * math.sin(p + sy), 0.15 * sy)
        rig((0, 0, 0.12), 0.55)
        shadow_catcher()
        camera(72, 50, 4, elev_deg=14)
        render(os.path.join(out, f'penguin_slide_{f}.png'))
    # also write the first frame as penguin_slide.png for older packers
    import shutil
    src = os.path.join(out, 'penguin_slide_0.png')
    if os.path.exists(src):
        shutil.copyfile(src, os.path.join(out, 'penguin_slide.png'))

def slide(out):
    slide_frames(out)

if __name__ == '__main__':
    out = sys.argv[sys.argv.index('--') + 1]
    which = sys.argv[sys.argv.index('--') + 2:] or ['walk', 'slide']
    if 'walk' in which: walk_frames(out)
    if 'one' in which:
        import b3d
        reset(); root, body, wings, feet, head = build(); root.rotation_euler = (0, 0, -0.85)
        for piv, sy in wings: piv.rotation_euler = (sy * 0.25, 0, 0)
        rig((0, 0, 0.25), 0.5); shadow_catcher(); camera(W, H, GROUND, elev_deg=10)
        render(os.path.join(out, 'penguin_one.png'))
    if 'slide' in which: slide(out)
