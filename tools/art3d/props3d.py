"""Robot vacuum (top view sprite + icon) and the wooden wardrobe (5 door frames + icon), rendered in 3D."""
import bpy, math, sys, os
sys.path.insert(0, os.path.dirname(__file__))
import b3d
from b3d import *
from mathutils import Vector

def vac_mats():
    M = {}
    M['body'] = mat('vbody', (0.02, 0.022, 0.03), rough=0.3, coat=0.5, coat_rough=0.08)
    M['plate'] = mat('vplate', (0.035, 0.04, 0.05), rough=0.45, coat=0.25, coat_rough=0.2)
    M['bumper'] = mat('vbump', (0.40, 0.43, 0.48), rough=0.35, coat=0.3)
    M['rubber'] = mat('vrub', (0.03, 0.03, 0.035), rough=0.7)
    M['led'] = mat('vled', (0.2, 0.85, 1.0), emit=(0.2, 0.85, 1.0), emit_strength=8)
    M['bristle'] = mat('vbr', (0.85, 0.87, 0.9), rough=0.5)
    M['hub'] = mat('vhub', (0.25, 0.27, 0.3), rough=0.3, metal=0.6)
    return M

def vacuum(M, root=None):
    root = root or empty()
    b = cylinder((0, 0, 0.06), 0.46, 0.09, M['body'], parent=root, verts=96); bevel(b, 0.03, 5)
    for f in b.data.polygons: f.use_smooth = True
    p = cylinder((0, 0, 0.108), 0.40, 0.012, M['plate'], parent=root, verts=96); bevel(p, 0.004, 2)
    # front bumper arc (+X)
    pts = [(0.462 * math.cos(a), 0.462 * math.sin(a), 0.055) for a in [(-1.25 + 2.5 * k / 8) for k in range(9)]]
    curve(pts, 0.035, M['bumper'], parent=root)
    # lidar turret towards the back
    t = cylinder((-0.08, 0, 0.14), 0.12, 0.06, M['body'], parent=root, verts=64); bevel(t, 0.015, 3)
    cylinder((-0.08, 0, 0.172), 0.085, 0.008, M['plate'], parent=root, verts=64)
    torus((-0.08, 0, 0.12), 0.122, 0.006, M['led'], parent=root)
    # buttons with an LED ring
    cylinder((0.20, 0, 0.116), 0.045, 0.012, M['hub'], parent=root, verts=48)
    torus((0.20, 0, 0.118), 0.05, 0.007, M['led'], parent=root)
    for sy in (-1, 1):
        cylinder((0.20, 0.11 * sy, 0.116), 0.022, 0.01, M['hub'], parent=root, verts=32)
    # side brushes peeking out at the front corners
    for sy in (-1, 1):
        hub = Vector((0.29, 0.33 * sy, 0.012))
        cylinder(hub, 0.03, 0.012, M['hub'], parent=root, verts=24)
        for k in range(3):
            a = 0.3 * sy + k * math.tau / 3
            e = hub + Vector((math.cos(a) * 0.12, math.sin(a) * 0.12, -0.004))
            curve([hub, (hub + e) / 2 + Vector((0, 0, 0.004)), e], 0.004, M['bristle'], parent=root)
    return root

def vacuum_top(out):
    reset(96)
    M = vac_mats(); vacuum(M)
    area((-2.2, -1.6, 2.2), (0, 0, 0), 450, 1.2, (1, 0.97, 0.92))
    area((2.0, 1.8, 1.6), (0, 0, 0), 160, 1.5, (0.85, 0.9, 1.0))
    sc = shadow_catcher()
    camera(100, 100, 50, top=True)
    render(os.path.join(out, 'vacuum_top.png'))

def vacuum_icon(out):
    reset(128)
    M = vac_mats(); r = vacuum(M); r.rotation_euler = (0, 0, -0.5)
    rig((0, 0, 0.05), 0.6)
    shadow_catcher()
    s = bpy.context.scene
    cam = camera(84, 84, 24, elev_deg=32)
    render(os.path.join(out, 'icon_vacuum.png'))

# ---------------------------------------------------------------- wardrobe
def wood_mat(name, c1, c2, scale=3.0):
    m = mat(name, c1, rough=0.38, coat=0.5, coat_rough=0.15)
    nt = m.node_tree; p = nt.nodes['Principled BSDF']
    tc = nt.nodes.new('ShaderNodeTexCoord'); mp = nt.nodes.new('ShaderNodeMapping')
    mp.inputs['Scale'].default_value = (1, 1, 0.12)
    w = nt.nodes.new('ShaderNodeTexWave'); w.inputs['Scale'].default_value = scale; w.inputs['Distortion'].default_value = 9
    w.inputs['Detail'].default_value = 3; w.bands_direction = 'X'
    nt.links.new(tc.outputs['Object'], mp.inputs['Vector']); nt.links.new(mp.outputs['Vector'], w.inputs['Vector'])
    r = nt.nodes.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].color = (*c1, 1); r.color_ramp.elements[1].color = (*c2, 1)
    nt.links.new(w.outputs['Fac'], r.inputs['Fac']); nt.links.new(r.outputs['Color'], p.inputs['Base Color'])
    b = nt.nodes.new('ShaderNodeBump'); b.inputs['Strength'].default_value = 0.08
    nt.links.new(w.outputs['Fac'], b.inputs['Height']); nt.links.new(b.outputs['Normal'], p.inputs['Normal'])
    return m

def wardrobe(open_, root=None):
    root = root or empty()
    wood = wood_mat('wood', (0.15, 0.065, 0.022), (0.30, 0.14, 0.05))
    woodd = wood_mat('woodd', (0.09, 0.04, 0.015), (0.18, 0.08, 0.03))
    inner = mat('inner', (0.10, 0.05, 0.025), rough=0.8)
    gold = mat('gold', (1.0, 0.75, 0.3), rough=0.2, metal=1.0)
    W2, D, Z0, Z1 = 0.60, 0.55, 0.12, 2.10
    # carcass: sides, top, bottom, back
    for sx in (-1, 1): box((sx * (W2 - 0.03), 0, (Z0 + Z1) / 2), (0.06, D, Z1 - Z0), wood, parent=root, bev=0.01)
    box((0, 0.25, (Z0 + Z1) / 2), (2 * W2 - 0.06, 0.04, Z1 - Z0), inner, parent=root)
    box((0, 0, Z0 + 0.03), (2 * W2, D, 0.06), wood, parent=root, bev=0.01)
    box((0, 0, Z1 - 0.03), (2 * W2, D, 0.06), wood, parent=root, bev=0.01)
    # crown + plinth + feet
    box((0, -0.01, Z1 + 0.05), (2 * W2 + 0.14, D + 0.10, 0.10), woodd, parent=root, bev=0.03)
    box((0, -0.01, Z1 + 0.12), (2 * W2 + 0.08, D + 0.06, 0.05), wood, parent=root, bev=0.015)
    box((0, -0.005, Z0 - 0.02), (2 * W2 + 0.06, D + 0.04, 0.10), woodd, parent=root, bev=0.02)
    for sx in (-1, 1):
        for sy in (-1, 1):
            cylinder((sx * (W2 - 0.08), sy * 0.2, 0.035), 0.04, 0.07, woodd, parent=root, r2=0.03, verts=24)
    # inside: rail and a few hangers with clothes
    cylinder((0, 0.05, 1.82), 0.015, 2 * W2 - 0.1, gold, parent=root, rot=(0, math.pi / 2, 0), verts=16)
    cols = [(0.75, 0.10, 0.12), (0.10, 0.35, 0.7), (0.9, 0.8, 0.3), (0.15, 0.5, 0.25)]
    for k, c in enumerate(cols):
        x = -0.36 + k * 0.24
        cl = mat(f'cloth{k}', c, rough=0.85, sheen=0.6)
        curve([(x - 0.09, 0.05, 1.70), (x, 0.05, 1.76), (x + 0.09, 0.05, 1.70)], 0.006, gold, parent=root)
        box((x, 0.05, 1.32), (0.20, 0.10, 0.75), cl, parent=root, bev=0.04)
    # doors on hinges at the outer edges, opening towards the viewer
    a = open_ * math.radians(108)
    for sx in (-1, 1):
        hinge = empty((sx * W2, -D / 2, 0), parent=root, rot=(0, 0, a if sx > 0 else -a))
        dx = -sx * 0.30
        box((dx, -0.02, (Z0 + Z1) / 2), (0.595, 0.04, Z1 - Z0 - 0.02), wood, parent=hinge, bev=0.012)
        for zc, hh in ((0.62, 0.78), (1.55, 0.78)):
            box((dx, -0.045, zc), (0.44, 0.02, hh), woodd, parent=hinge, bev=0.03)
            box((dx, -0.05, zc), (0.38, 0.02, hh - 0.07), wood, parent=hinge, bev=0.02)
        sphere((-sx * 0.55, -0.075, 1.10), (0.028,) * 3, gold, parent=hinge)
    return root

def closet_frames(out):
    for k in range(5):
        reset(96)
        r = wardrobe(k / 4); r.rotation_euler = (0, 0, -0.10)
        rig((0, 0, 1.1), 1.4)
        shadow_catcher()
        camera(170, 240, 8, elev_deg=5)
        # bring the 2.25 tall wardrobe into the 240-DIP frame: 1 world unit = 100 DIP (U=0.01) is too tall, scale down
        r.scale = (0.97,) * 3
        render(os.path.join(out, f'closet_{k}.png'))

def closet_icon(out):
    reset(128)
    r = wardrobe(0.35); r.rotation_euler = (0, 0, -0.35); r.scale = (0.53,) * 3
    rig((0, 0, 0.5), 0.8); shadow_catcher()
    camera(128, 128, 6, elev_deg=12)
    render(os.path.join(out, 'icon_closet.png'))

if __name__ == '__main__':
    out = sys.argv[sys.argv.index('--') + 1]
    which = sys.argv[sys.argv.index('--') + 2:] or ['vac', 'vicon', 'closet', 'cicon']
    if 'vac' in which: vacuum_top(out)
    if 'vicon' in which: vacuum_icon(out)
    if 'closet' in which: closet_frames(out)
    if 'c2' in which:
        for k in (0, 4):
            reset(48); r = wardrobe(k / 4); r.rotation_euler = (0, 0, -0.10); r.scale = (0.97,) * 3
            rig((0, 0, 1.1), 1.4); shadow_catcher(); camera(170, 240, 8, elev_deg=5)
            render(os.path.join(out, f'closet_{k}.png'))
    if 'cicon' in which: closet_icon(out)
