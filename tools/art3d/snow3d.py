"""Snowballs (24 rolling frames), snowman head kits (face + hat), scarves, stick arm and coal, all rendered in 3D."""
import bpy, math, sys, os, random
sys.path.insert(0, os.path.dirname(__file__))
from b3d import *
from mathutils import Vector

KNIT = {'red': (0.70, 0.02, 0.04), 'blue': (0.05, 0.20, 0.75), 'green': (0.04, 0.45, 0.14)}

def snow_ball(r, m, seed=1, parent=None, loc=(0, 0, 0), lump=0.035):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=6, radius=r, location=loc)
    o = bpy.context.object
    tex = bpy.data.textures.new(f'cl{seed}', 'CLOUDS'); tex.noise_scale = r * 0.55; tex.noise_depth = 2
    d = o.modifiers.new('disp', 'DISPLACE'); d.texture = tex; d.strength = r * lump; d.mid_level = 0.5
    d.texture_coords = 'LOCAL'
    o.data.materials.append(m)
    for f in o.data.polygons: f.use_smooth = True
    if parent is not None: o.parent = parent
    return o

def snow_material(name='snow'):
    m = mat(name, (0.95, 0.97, 1.0), rough=0.6, sss=0.7, sss_radius=(0.5, 0.75, 1.0), sss_scale=0.05, spec=0.4)
    nt = m.node_tree; p = nt.nodes['Principled BSDF']
    tc = nt.nodes.new('ShaderNodeTexCoord')
    # fine grain bump + coarse packed patches (slightly bluer) so a rolling ball visibly turns
    n1 = nt.nodes.new('ShaderNodeTexNoise'); n1.inputs['Scale'].default_value = 40; n1.inputs['Detail'].default_value = 8
    n2 = nt.nodes.new('ShaderNodeTexNoise'); n2.inputs['Scale'].default_value = 3.2; n2.inputs['Detail'].default_value = 3
    nt.links.new(tc.outputs['Object'], n1.inputs['Vector']); nt.links.new(tc.outputs['Object'], n2.inputs['Vector'])
    add = nt.nodes.new('ShaderNodeMath'); add.operation = 'MULTIPLY_ADD'; add.inputs[1].default_value = 0.35
    nt.links.new(n2.outputs['Fac'], add.inputs[0]); nt.links.new(n1.outputs['Fac'], add.inputs[2])
    b = nt.nodes.new('ShaderNodeBump'); b.inputs['Strength'].default_value = 0.35; b.inputs['Distance'].default_value = 0.02
    nt.links.new(add.outputs['Value'], b.inputs['Height']); nt.links.new(b.outputs['Normal'], p.inputs['Normal'])
    ramp = nt.nodes.new('ShaderNodeValToRGB')
    ramp.color_ramp.elements[0].position = 0.45; ramp.color_ramp.elements[0].color = (0.80, 0.87, 0.98, 1)
    ramp.color_ramp.elements[1].position = 0.62; ramp.color_ramp.elements[1].color = (0.96, 0.98, 1.0, 1)
    nt.links.new(n2.outputs['Fac'], ramp.inputs['Fac']); nt.links.new(ramp.outputs['Color'], p.inputs['Base Color'])
    return m

def coal_mat():
    return mat('coal', (0.02, 0.02, 0.025), rough=0.35, coat=0.4, bump=(30, 0.6))

def on_sphere(c, r, yaw, pitch, out=0.0):
    """Point on a sphere of radius r around c; yaw 0 = facing the camera (-Y), + to the right; pitch + up."""
    y, p = math.radians(yaw), math.radians(pitch)
    d = Vector((math.sin(y) * math.cos(p), -math.cos(y) * math.cos(p), math.sin(p)))
    return Vector(c) + d * (r + out), d

def coal_bit(loc, size, m, parent=None, seed=0):
    rnd = random.Random(seed)
    o = sphere(loc, (size * rnd.uniform(0.85, 1.1), size * 0.8, size * rnd.uniform(0.85, 1.1)), m, parent=parent, seg=24, rings=12,
               rot=(rnd.random(), rnd.random(), rnd.random()))
    return o

def snowballs(out, n=16):
    for f in range(n):
        reset(40)
        m = snow_material()
        b = snow_ball(0.64, m, seed=3)
        b.rotation_euler = (0, f / n * math.tau, 0)
        rig((0, 0, 0), 0.9)
        camera(136, 136, 68, elev_deg=0)
        render(os.path.join(out, f'snowball_{f}.png'))

HEAD_R = 0.5
def face(head_c, parent, carrot=True):
    coal = coal_mat()
    for sx, yaw in ((-1, -17), (1, 17)):
        p, d = on_sphere(head_c, HEAD_R, yaw - 8, 12, 0.0)
        coal_bit(p, 0.06, coal, parent, seed=yaw + 50)
        hl = mat('hl', (1, 1, 1), emit=(1, 1, 1), emit_strength=2.5)
        sphere(p + d * 0.045 + Vector((-0.02, 0, 0.025)), (0.014, 0.01, 0.014), hl, parent=parent, seg=12, rings=8)
    for i in range(5):
        t = i / 4
        p, d = on_sphere(head_c, HEAD_R, -8 + (t - 0.5) * 48, -20 - math.sin(t * math.pi) * 9)
        coal_bit(p, 0.032, coal, parent, seed=i)
    pink = mat('blush', (1.0, 0.35, 0.42), rough=0.7, alpha=0.45)
    for yaw in (-40, 28):
        p, d = on_sphere(head_c, HEAD_R, yaw, -6, -0.03)
        o = sphere(p, (0.09, 0.05, 0.065), pink, parent=parent)
        o.rotation_euler = d.to_track_quat('Y', 'Z').to_euler()
    if carrot:
        orange = mat('carrot', (1.0, 0.33, 0.02), rough=0.45, sss=0.2, sss_radius=(1, 0.4, 0.1), sss_scale=0.02)
        nt = orange.node_tree; p_ = nt.nodes['Principled BSDF']
        w = nt.nodes.new('ShaderNodeTexWave'); w.inputs['Scale'].default_value = 9; w.wave_type = 'RINGS'
        tc = nt.nodes.new('ShaderNodeTexCoord'); nt.links.new(tc.outputs['Object'], w.inputs['Vector'])
        bb = nt.nodes.new('ShaderNodeBump'); bb.inputs['Strength'].default_value = 0.25
        nt.links.new(w.outputs['Fac'], bb.inputs['Height']); nt.links.new(bb.outputs['Normal'], p_.inputs['Normal'])
        p, d = on_sphere(head_c, HEAD_R, -2, -4, -0.05)
        dirv = Vector((0.82, -0.56, -0.06)).normalized(); L = 0.40
        c = cylinder(p + dirv * (L / 2), 0.075, L, orange, parent=parent, r2=0.008, verts=32)
        c.rotation_euler = dirv.to_track_quat('Z', 'Y').to_euler(); subsurf(c, 1)

def tophat(head_c, parent):
    black = mat('hat', (0.025, 0.025, 0.03), rough=0.3, coat=0.5, sheen=0.4)
    red = mat('band', (0.75, 0.02, 0.05), rough=0.4, sheen=0.3)
    leaf = mat('leaf', (0.05, 0.35, 0.08), rough=0.3, coat=0.5)
    berry = mat('berry', (0.85, 0.01, 0.02), rough=0.15, coat=1.0)
    top = Vector(head_c) + Vector((0.02, 0, HEAD_R * 0.80))
    hat = empty(top, parent=parent, rot=(0.08, -0.12, 0))
    brim = cylinder((0, 0, 0), 0.50, 0.035, black, parent=hat); bevel(brim, 0.012, 3)
    crown = cylinder((0, 0, 0.27), 0.30, 0.54, black, parent=hat, r2=0.32); bevel(crown, 0.02, 3)
    band = cylinder((0, 0, 0.09), 0.312, 0.11, red, parent=hat, r2=0.315)
    for a, s in ((-0.5, 1), (-0.15, -1)):
        lf = sphere((math.sin(a) * 0.33, -math.cos(a) * 0.33, 0.12 + 0.03 * s), (0.08, 0.02, 0.04), leaf, parent=hat, rot=(0, 0.4 * s, a))
    for k, (dx, dz) in enumerate(((0, 0), (0.05, -0.03), (-0.03, -0.05))):
        sphere((math.sin(-0.33) * 0.34 + dx, -math.cos(-0.33) * 0.34 - 0.01, 0.10 + dz), (0.035,) * 3, berry, parent=hat)

def beanie(head_c, parent, col):
    knit = mat('knit', KNIT[col], rough=0.8, sheen=0.25)
    nt = knit.node_tree; p_ = nt.nodes['Principled BSDF']
    w = nt.nodes.new('ShaderNodeTexWave'); w.inputs['Scale'].default_value = 14; w.bands_direction = 'X'
    w.inputs['Distortion'].default_value = 2
    tc = nt.nodes.new('ShaderNodeTexCoord'); nt.links.new(tc.outputs['Object'], w.inputs['Vector'])
    bb = nt.nodes.new('ShaderNodeBump'); bb.inputs['Strength'].default_value = 0.6
    nt.links.new(w.outputs['Fac'], bb.inputs['Height']); nt.links.new(bb.outputs['Normal'], p_.inputs['Normal'])
    white = mat('wool', (0.92, 0.92, 0.95), rough=0.9, sheen=1.0, bump=(60, 0.6))
    top = Vector(head_c)
    hat = empty(top, parent=parent, rot=(0.05, -0.18, 0))
    dome = sphere((0, 0, 0.26), (0.47, 0.47, 0.46), knit, parent=hat)
    # cut the dome below the cuff by squashing a boolean-free way: lower half hidden inside the head
    cuff = torus((0, 0, 0.27), 0.445, 0.08, white, parent=hat, scale=(1, 1, 1.1))
    pom = sphere((0.02, 0, 0.78), (0.14, 0.14, 0.13), white, parent=hat)
    d = pom.modifiers.new('fz', 'DISPLACE'); t = bpy.data.textures.new('fz', 'CLOUDS'); t.noise_scale = 0.03; d.texture = t; d.strength = 0.04
    return dome

def head_kit(out, name, hat, col=None):
    reset(96)
    root = empty()
    snow = snow_material()
    hc = (0, 0, 0)
    snow_ball(HEAD_R, snow, seed=7, parent=root)
    face(hc, root)
    if hat == 'top': tophat(hc, root)
    else:
        dome = beanie(hc, root, col)
    root.rotation_euler = (0, 0, 0.0)
    rig((0, 0, 0), 1.0)
    camera(160, 230, 110, elev_deg=6)
    render(os.path.join(out, f'{name}.png'))

def scarf(out, col):
    reset(96)
    snow = snow_material()
    h = snow_ball(HEAD_R, snow, seed=7)
    h.is_holdout = True
    knit = mat('knit', KNIT[col], rough=0.85, sheen=0.8)
    nt = knit.node_tree; p_ = nt.nodes['Principled BSDF']
    tc = nt.nodes.new('ShaderNodeTexCoord')
    w = nt.nodes.new('ShaderNodeTexWave'); w.inputs['Scale'].default_value = 22; w.bands_direction = 'Z'; w.inputs['Distortion'].default_value = 1.5
    nt.links.new(tc.outputs['Object'], w.inputs['Vector'])
    bb = nt.nodes.new('ShaderNodeBump'); bb.inputs['Strength'].default_value = 0.5
    nt.links.new(w.outputs['Fac'], bb.inputs['Height']); nt.links.new(bb.outputs['Normal'], p_.inputs['Normal'])
    # white stripes
    st = nt.nodes.new('ShaderNodeTexWave'); st.inputs['Scale'].default_value = 2.2; st.wave_profile = 'SAW'; st.bands_direction = 'X'
    nt.links.new(tc.outputs['Object'], st.inputs['Vector'])
    ramp = nt.nodes.new('ShaderNodeValToRGB'); ramp.color_ramp.interpolation = 'CONSTANT'
    ramp.color_ramp.elements[0].color = (*KNIT[col], 1); ramp.color_ramp.elements[1].position = 0.72; ramp.color_ramp.elements[1].color = (0.93, 0.93, 0.95, 1)
    nt.links.new(st.outputs['Fac'], ramp.inputs['Fac']); nt.links.new(ramp.outputs['Color'], p_.inputs['Base Color'])
    neck_z = -HEAD_R * 0.88
    t = torus((0, 0, neck_z), 0.36, 0.11, knit, rot=(0.12, 0, 0), scale=(1.12, 1.0, 1.0))
    sd = t.modifiers.new('d', 'DISPLACE'); tx = bpy.data.textures.new('sc', 'CLOUDS'); tx.noise_scale = 0.25; sd.texture = tx; sd.strength = 0.04
    # hanging tail at the front-right
    tail = box((0.20, -0.40, neck_z - 0.25), (0.15, 0.05, 0.42), knit, rot=(0.25, -0.18, 0.15), bev=0.02)
    subsurf(tail, 2)
    for k in range(5):
        cylinder((0.155 + k * 0.024, -0.47, neck_z - 0.48), 0.009, 0.07, knit, rot=(0.25, -0.18, 0), verts=8)
    rig((0, 0, 0), 1.0)
    camera(160, 230, 110, elev_deg=6)
    render(os.path.join(out, f'sm_scarf_{col}.png'))

def arm(out):
    reset(64)
    wood = mat('wood', (0.20, 0.10, 0.04), rough=0.7, bump=(25, 0.8))
    snowm = snow_material()
    P = lambda x, y, z=0.0: (x * U, z, (60 - y) * U)
    curve([P(2, 52), P(30, 42), P(60, 27), P(104, 8)], 2.6 * U, wood, taper=[1.15, 1.0, 0.85, 0.6])
    curve([P(70, 22), P(74, 12), P(80, 1)], 1.6 * U, wood, taper=[1, 0.8, 0.5])
    curve([P(90, 14), P(99, 17), P(108, 20)], 1.4 * U, wood, taper=[1, 0.8, 0.5])
    curve([P(40, 36), P(42, 29), P(44, 22)], 1.3 * U, wood, taper=[1, 0.8, 0.5])
    sphere(P(62, 24.5, 0), (5 * U, 2.5 * U, 2 * U), snowm, rot=(0, 0.35, 0))
    rig((0.55, 0, 0.3), 0.6)
    camera(110, 60, 0, elev_deg=0, x_px=0)
    render(os.path.join(out, 'sm_arm.png'))

def coal(out):
    reset(64)
    coal_bit((0, 0, 0), 6 * U, coal_mat(), seed=3)
    rig((0, 0, 0), 0.1)
    camera(14, 14, 7, elev_deg=0)
    render(os.path.join(out, 'sm_coal.png'))

if __name__ == '__main__':
    out = sys.argv[sys.argv.index('--') + 1]
    which = sys.argv[sys.argv.index('--') + 2:] or ['balls', 'heads', 'scarves', 'arm', 'coal']
    if 'balls' in which: snowballs(out)
    if 'ball1' in which: snowballs(out, 1)
    if 'heads' in which:
        head_kit(out, 'sm_head_top', 'top')
        for c in KNIT: head_kit(out, f'sm_head_{c}', 'beanie', c)
    if 'head1' in which: head_kit(out, 'sm_head_top', 'top'); head_kit(out, 'sm_head_red', 'beanie', 'red')
    if 'scarves' in which:
        for c in KNIT: scarf(out, c)
    if 'scarf1' in which: scarf(out, 'red')
    if 'arm' in which: arm(out)
    if 'coal' in which: coal(out)
