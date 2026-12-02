"""App icon: a glossy 6-fold ice crystal on an icy-blue background."""
import bpy, math, sys, os
sys.path.insert(0, os.path.dirname(__file__))
from b3d import *
from mathutils import Vector

def arm(parent, length, width, ice, tip=0.012):
    # main spoke
    cylinder((0, 0, length / 2), width, length, ice, parent=parent, r2=tip, verts=8, rot=(0, 0, 0))
    # two side branches at 0.55 and 0.78
    for t, s, ang in ((0.42, 0.28, 0.95), (0.68, 0.20, 0.95), (0.85, 0.12, 1.05)):
        z = t * length
        for sgn in (-1, 1):
            piv = empty((0, 0, z), parent=parent, rot=(0, sgn * ang, 0))
            cylinder((0, 0, s / 2), width * 0.45, s, ice, parent=piv, r2=tip * 0.7, verts=6)

def flake():
    ice = mat('ice', (0.75, 0.90, 1.0), rough=0.08, coat=1.0, coat_rough=0.04, sss=0.35,
              sss_radius=(0.4, 0.7, 1.0), sss_scale=0.08, spec=0.9)
    ice2 = mat('ice2', (0.95, 0.98, 1.0), rough=0.06, coat=1.0, metal=0.15)
    root = empty()
    # hexagonal core
    bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=0.16, depth=0.07, location=(0, 0, 0))
    core = bpy.context.object; core.rotation_euler = (0, 0, math.pi / 6)
    _finish = __import__('b3d')
    core.data.materials.append(ice2)
    for f in core.data.polygons: f.use_smooth = True
    bevel(core, 0.012, 3)
    sphere((0, 0, 0.02), (0.11, 0.11, 0.055), ice2, parent=root, seg=24, rings=12)
    for k in range(6):
        a = k * math.tau / 6
        arm_r = empty((0, 0, 0), parent=root, rot=(0, a, 0))
        # rotate around Y so arms lie in XZ? Wait, icon is viewed from +Y or +Z?
        # We'll look from +Y slightly above, flake in XZ plane... better flake in XY, camera on +Z (top).
    # rebuild arms in XY plane (Z up is thickness)
    # actually use rotation around Z
    for k in range(6):
        a = k * math.tau / 6
        piv = empty((0, 0, 0), parent=root, rot=(math.pi / 2, 0, a))  # arm along +Z of piv, which is in XY
        arm(piv, 0.78, 0.032, ice)
    # inner hex ring
    torus((0, 0, 0), 0.22, 0.018, ice, parent=root, rot=(0, 0, 0))
    return root

def render_icon(out, bg=True):
    reset(96)
    s = bpy.context.scene
    flake()
    if bg:
        # icy backdrop plane
        icebg = mat('bg', (0.35, 0.62, 0.92), rough=0.4)
        nt = icebg.node_tree; p = nt.nodes['Principled BSDF']
        # a bit of emission so the bg is bright
        p.inputs['Emission Color'].default_value = (0.45, 0.72, 0.98, 1)
        p.inputs['Emission Strength'].default_value = 0.45
        bpy.ops.mesh.primitive_plane_add(size=3.2, location=(0, 0, -0.18))
        pl = bpy.context.object; pl.data.materials.append(icebg)
        s.render.film_transparent = False
        s.world.node_tree.nodes['Background'].inputs['Color'].default_value = (0.40, 0.68, 0.95, 1)
        s.world.node_tree.nodes['Background'].inputs['Strength'].default_value = 0.6
    area(( -1.2, -1.6, 1.6), (0, 0, 0), 400, 1.4, (1, 0.97, 0.95))
    area(( 1.6, 1.0, 1.2), (0, 0, 0), 160, 1.8, (0.7, 0.85, 1))
    area(( 0.2, -0.4, 2.2), (0, 0, 0), 220, 1.0, (1, 1, 1))
    cam = camera(128, 128, 64, top=True)
    cam.location = (0, 0, 3.2)
    cd = cam.data; cd.ortho_scale = 2.05
    s.render.resolution_x = 512; s.render.resolution_y = 512
    render(os.path.join(out, 'icon_crystal.png'))

if __name__ == '__main__':
    out = sys.argv[sys.argv.index('--') + 1]
    render_icon(out)
