"""Cute cartoon snowcat: blue rounded cab, tank tracks with 3 orange wheels, blue plow blade + snow wave."""
import bpy, math, sys, os
sys.path.insert(0, os.path.dirname(__file__))
from b3d import *

W, H, GROUND = 170, 90, 8

def mats():
    M = {}
    M['blue'] = mat('blue', (0.12, 0.42, 0.85), rough=0.28, coat=0.7, coat_rough=0.1)
    M['blue2'] = mat('blue2', (0.08, 0.30, 0.70), rough=0.35, coat=0.5)
    M['glass'] = mat('glass', (0.55, 0.82, 0.95), rough=0.08, coat=1.0, metal=0.05)
    M['orange'] = mat('orange', (1.0, 0.45, 0.05), rough=0.3, emit=(1.0, 0.4, 0.05), emit_strength=5)
    M['yellow'] = mat('yellow', (1.0, 0.85, 0.15), rough=0.25, emit=(1.0, 0.85, 0.2), emit_strength=3)
    M['wheel'] = mat('wheel', (1.0, 0.62, 0.08), rough=0.35, coat=0.4)
    M['track'] = mat('track', (0.18, 0.18, 0.20), rough=0.7, bump=(8, 0.35))
    M['dark'] = mat('dark', (0.06, 0.06, 0.07), rough=0.45)
    M['snow'] = snow_mat('psnow')
    M['chrome'] = mat('chrome', (0.85, 0.88, 0.92), rough=0.15, metal=0.9)
    return M

def build():
    M = mats()
    root = empty()
    # rounded cab body
    meta([((0.0, 0, 0.38), (0.42, 0.32, 0.32)), ((0.05, 0, 0.55), (0.34, 0.28, 0.22))], M['blue'], parent=root, resolution=0.012, family='Cab')
    # light-blue windows
    box((0.28, 0, 0.52), (0.06, 0.36, 0.22), M['glass'], parent=root, bev=0.02, rot=(0, -0.15, 0))
    box((0.05, 0.30, 0.52), (0.22, 0.04, 0.18), M['glass'], parent=root, bev=0.015)
    box((0.05, -0.30, 0.52), (0.22, 0.04, 0.18), M['glass'], parent=root, bev=0.015)
    # snow cap on roof
    meta([((0.0, 0, 0.74), (0.28, 0.22, 0.08)), ((0.12, 0.05, 0.72), (0.14, 0.14, 0.05))], M['snow'], parent=root, resolution=0.012, family='RoofSnow')
    # orange beacon
    cylinder((0.0, 0, 0.80), 0.045, 0.04, M['dark'], parent=root, verts=16)
    sphere((0.0, 0, 0.88), (0.07, 0.07, 0.06), M['orange'], parent=root, seg=16, rings=10)
    # headlights
    for sy in (-1, 1):
        sphere((0.40, 0.16 * sy, 0.32), (0.04, 0.035, 0.035), M['yellow'], parent=root, seg=12, rings=8)
    # tracks: dark band + 3 orange wheels each side
    for sy in (-1, 1):
        y = 0.28 * sy
        # track loop (flattened torus-ish via two cylinders + end caps)
        box((0.02, y, 0.16), (0.85, 0.10, 0.10), M['track'], parent=root, bev=0.04)
        for x in (-0.28, 0.02, 0.32):
            cylinder((x, y, 0.16), 0.11, 0.12, M['wheel'], parent=root, rot=(math.pi / 2, 0, 0), verts=24)
            cylinder((x, y, 0.16), 0.045, 0.13, M['dark'], parent=root, rot=(math.pi / 2, 0, 0), verts=12)
        # track pads hint
        torus((0.02, y, 0.16), 0.28, 0.035, M['track'], parent=root, rot=(math.pi / 2, 0, 0), scale=(1.55, 1, 0.55))
    # big blue plow blade
    blade = empty((0.62, 0, 0.32), parent=root, rot=(0, -0.45, 0))
    box((0, 0, 0), (0.10, 0.95, 0.58), M['blue'], parent=blade, bev=0.04, segs=4)
    box((0.05, 0, -0.24), (0.08, 0.98, 0.10), M['blue2'], parent=blade, bev=0.02)
    # wave of snow being pushed + spray
    meta([((0.78, 0, 0.22), (0.22, 0.42, 0.18)), ((0.90, 0.10, 0.28), (0.16, 0.28, 0.16)),
          ((0.88, -0.12, 0.20), (0.14, 0.22, 0.12))], M['snow'], parent=root, resolution=0.014, family='Wave')
    for (x, y, z, r) in ((1.05, 0.18, 0.42, 0.07), (1.12, -0.08, 0.50, 0.055), (1.00, 0.02, 0.58, 0.05),
                         (1.18, 0.22, 0.32, 0.045), (1.08, -0.22, 0.38, 0.05), (0.95, 0.28, 0.55, 0.04)):
        sphere((x, y, z), (r, r * 1.1, r * 0.85), M['snow'], parent=root, seg=10, rings=6)
    root.rotation_euler = (0, 0, -0.1)
    return root

def frame(out, name='plow_0.png'):
    reset(24)
    build()
    rig((0.25, 0, 0.38), 1.05)
    shadow_catcher()
    camera(W, H, GROUND, elev_deg=8)
    render(os.path.join(out, name))

if __name__ == '__main__':
    out = sys.argv[sys.argv.index('--') + 1]
    frame(out)
