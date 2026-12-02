"""Shared Blender helpers for the 3D sprite renders (run inside `blender -b -P`)."""
import bpy, bmesh, math, os
from mathutils import Vector, Euler, Matrix

SS = int(os.environ.get("B3D_SS", "2"))            # supersampling factor (renders are downsampled by the packer)
SAMPLES = int(os.environ.get('B3D_SAMPLES', '32'))
ENGINE = os.environ.get('B3D_ENGINE', 'EEVEE')  # EEVEE (fast) or CYCLES
U = 0.01          # world units per DIP

VIEW = os.environ.get('B3D_VIEW', 'Standard')
def reset(samples=None):
    _fam.clear()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    eng = ENGINE.upper()
    if eng.startswith('EEVEE'):
        try:
            s.render.engine = 'BLENDER_EEVEE_NEXT'
        except Exception:
            s.render.engine = 'BLENDER_EEVEE'
        ee = s.eevee
        try: ee.taa_render_samples = samples or SAMPLES
        except Exception: pass
        try: ee.use_raytracing = True
        except Exception: pass
        try: ee.use_shadows = True
        except Exception: pass
        try: ee.use_volumetric_shadows = False
        except Exception: pass
    else:
        s.render.engine = 'CYCLES'
        s.cycles.device = 'CPU'
        s.cycles.samples = samples or SAMPLES
        s.cycles.use_denoising = False
        s.cycles.max_bounces = 6
        s.cycles.transparent_max_bounces = 8
        s.cycles.sample_clamp_indirect = 4
    s.render.film_transparent = True
    s.render.image_settings.file_format = 'PNG'
    s.render.image_settings.color_mode = 'RGBA'
    s.render.image_settings.color_depth = '8'
    s.render.threads_mode = 'FIXED'; s.render.threads = os.cpu_count() or 4
    try:
        s.view_settings.view_transform = VIEW
        if VIEW == 'AgX': s.view_settings.look = 'AgX - Punchy'
    except Exception:
        try: s.view_settings.view_transform = 'Filmic'
        except Exception: pass
    s.view_settings.exposure = 0.0
    w = bpy.data.worlds.new('W'); s.world = w; w.use_nodes = True
    bg = w.node_tree.nodes['Background']
    bg.inputs['Color'].default_value = (0.6, 0.68, 0.85, 1); bg.inputs['Strength'].default_value = 0.35
    return s

def mat(name, color, rough=0.5, metal=0.0, coat=0.0, coat_rough=0.08, sss=0.0, sss_radius=(1, 0.6, 0.4), sss_scale=0.05,
        emit=None, emit_strength=0.0, alpha=1.0, sheen=0.0, spec=0.5, bump=None):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; p = nt.nodes['Principled BSDF']
    p.inputs['Base Color'].default_value = (*color, 1)
    p.inputs['Roughness'].default_value = rough
    p.inputs['Metallic'].default_value = metal
    p.inputs['Coat Weight'].default_value = coat
    p.inputs['Coat Roughness'].default_value = coat_rough
    p.inputs['Subsurface Weight'].default_value = sss
    p.inputs['Subsurface Radius'].default_value = sss_radius
    p.inputs['Subsurface Scale'].default_value = sss_scale
    p.inputs['Sheen Weight'].default_value = sheen
    p.inputs['Specular IOR Level'].default_value = spec
    if emit is not None:
        p.inputs['Emission Color'].default_value = (*emit, 1); p.inputs['Emission Strength'].default_value = emit_strength
    if alpha < 1:
        p.inputs['Alpha'].default_value = alpha
        try: m.surface_render_method = 'BLENDED'
        except Exception: pass
    if bump:
        scale, strength = bump
        tc = nt.nodes.new('ShaderNodeTexCoord'); nz = nt.nodes.new('ShaderNodeTexNoise'); b = nt.nodes.new('ShaderNodeBump')
        nz.inputs['Scale'].default_value = scale; nz.inputs['Detail'].default_value = 6
        b.inputs['Strength'].default_value = strength
        nt.links.new(tc.outputs['Object'], nz.inputs['Vector']); nt.links.new(nz.outputs['Fac'], b.inputs['Height'])
        nt.links.new(b.outputs['Normal'], p.inputs['Normal'])
    return m

def snow_mat(name='snow', sparkle=True):
    m = mat(name, (0.93, 0.96, 1.0), rough=0.55, sss=0.6, sss_radius=(0.55, 0.75, 1.0), sss_scale=0.06, spec=0.35, bump=(9, 0.18))
    return m

def _finish(o, m, smooth=True, parent=None):
    if m is not None:
        o.data.materials.append(m)
    if smooth and o.type == 'MESH':
        for f in o.data.polygons: f.use_smooth = True
    if parent is not None: o.parent = parent
    return o

def sphere(loc, scale, m, parent=None, seg=64, rings=32, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, radius=1, location=loc, rotation=rot)
    o = bpy.context.object; o.scale = scale
    return _finish(o, m, parent=parent)

def cylinder(loc, r, depth, m, parent=None, rot=(0, 0, 0), verts=48, r2=None):
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=depth, location=loc, rotation=rot)
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r, radius2=r2, depth=depth, location=loc, rotation=rot)
    o = bpy.context.object
    return _finish(o, m, parent=parent)

def bevel(o, width, segs=4):
    md = o.modifiers.new('bev', 'BEVEL'); md.width = width; md.segments = segs; md.limit_method = 'ANGLE'
    return o

def subsurf(o, lv=2):
    md = o.modifiers.new('sub', 'SUBSURF'); md.levels = lv; md.render_levels = lv
    return o

def box(loc, size, m, parent=None, rot=(0, 0, 0), bev=0.0, segs=4):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    o = bpy.context.object; o.scale = size
    bpy.ops.object.transform_apply(scale=True)
    if bev: bevel(o, bev, segs)
    _finish(o, m, parent=parent)
    if bev:
        for f in o.data.polygons: f.use_smooth = True
        try:
            o.data.set_sharp_from_angle(angle=math.radians(40))
        except Exception: pass
    return o

def torus(loc, R, r, m, parent=None, rot=(0, 0, 0), scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=64, minor_segments=24, location=loc, rotation=rot)
    o = bpy.context.object; o.scale = scale
    return _finish(o, m, parent=parent)

def empty(loc=(0, 0, 0), parent=None, rot=(0, 0, 0)):
    o = bpy.data.objects.new('E', None); bpy.context.scene.collection.objects.link(o)
    o.location = loc; o.rotation_euler = rot
    if parent is not None: o.parent = parent
    return o

_mbn = [0]
_fam = {}
def meta(elems, m, parent=None, resolution=0.012, threshold=0.6, family=None):
    """Smooth blob. elems: list of (loc, (a, b, c) semi-axes of the element on its own). Each call is its own
    metaball family (unique name) so blobs with different materials don't merge."""
    _mbn[0] += 1; nm = f'Blob{_mbn[0]}x'
    if family:                     # objects of one family melt into each other (Blender: same base name)
        k = _fam.get(family, 0); _fam[family] = k + 1
        nm = family if k == 0 else f'{family}.{k:03d}'
    mb = bpy.data.metaballs.new(nm); mb.resolution = resolution; mb.render_resolution = resolution; mb.threshold = threshold
    o = bpy.data.objects.new(nm, mb); bpy.context.scene.collection.objects.link(o)
    for e in elems:
        loc, ax = e[0], e[1]
        el = mb.elements.new(); el.co = loc; el.radius = 1.0
        el.type = 'ELLIPSOID'; el.size_x, el.size_y, el.size_z = (a / 0.575 for a in ax)
    mb.materials.append(m)
    if parent is not None: o.parent = parent
    return o

def curve(points, bevel_depth, m, parent=None, res=24, taper=None, closed=False):
    cu = bpy.data.curves.new('C', 'CURVE'); cu.dimensions = '3D'; cu.resolution_u = res
    cu.bevel_depth = bevel_depth; cu.bevel_resolution = 6; cu.use_fill_caps = True
    sp = cu.splines.new('BEZIER'); sp.bezier_points.add(len(points) - 1)
    for bp, p in zip(sp.bezier_points, points):
        bp.co = p; bp.handle_left_type = bp.handle_right_type = 'AUTO'
    sp.use_cyclic_u = closed
    if taper is not None:
        for bp, t in zip(sp.bezier_points, taper): bp.radius = t
    o = bpy.data.objects.new('C', cu); bpy.context.scene.collection.objects.link(o)
    cu.materials.append(m)
    if parent is not None: o.parent = parent
    return o

def area(loc, target, energy, size, color=(1, 1, 1)):
    l = bpy.data.lights.new('A', 'AREA'); l.energy = energy; l.size = size; l.color = color; l.shape = 'DISK'
    o = bpy.data.objects.new('A', l); bpy.context.scene.collection.objects.link(o)
    o.location = loc
    d = Vector(target) - Vector(loc); o.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    return o

def rig(center, size, key=1.0, rim=1.0, warm=True):
    """Soft three-point studio light scaled to the subject size (world units)."""
    c = Vector(center); s = size
    area(c + Vector((-1.6, -2.2, 2.0)) * s * 3, c, 1100 * key * s * s, 3.0 * s, (1.0, 0.96, 0.9) if warm else (1, 1, 1))
    area(c + Vector((2.4, -1.6, 0.6)) * s * 3, c, 320 * s * s, 4.0 * s, (0.8, 0.88, 1.0))
    area(c + Vector((1.0, 2.6, 2.2)) * s * 3, c, 900 * rim * s * s, 2.0 * s, (0.85, 0.92, 1.0))

def shadow_catcher(z=0.0, size=10):
    bpy.ops.mesh.primitive_plane_add(size=size, location=(0, 0, z))
    o = bpy.context.object; o.is_shadow_catcher = True
    return o

def camera(w_dip, h_dip, ground_px, elev_deg=8.0, x_px=None, top=False):
    """Orthographic camera framing a w x h DIP sprite; world origin lands ground_px DIP above the bottom edge
    (horizontally at x_px, default centre). top=True looks straight down (origin = sprite centre)."""
    s = bpy.context.scene
    cd = bpy.data.cameras.new('Cam'); cd.type = 'ORTHO'; cd.ortho_scale = max(w_dip, h_dip) * U
    cam = bpy.data.objects.new('Cam', cd); s.collection.objects.link(cam); s.camera = cam
    s.render.resolution_x = int(round(w_dip * 2 * SS)); s.render.resolution_y = int(round(h_dip * 2 * SS))
    s.render.resolution_percentage = 100
    if top:
        cam.rotation_euler = (0, 0, 0); cam.location = (0, 0, 20); return cam
    e = math.radians(elev_deg)
    cam.rotation_euler = (math.pi / 2 - e, 0, 0)
    M = cam.rotation_euler.to_matrix()
    fwd = M @ Vector((0, 0, -1)); up = M @ Vector((0, 1, 0)); right = M @ Vector((1, 0, 0))
    xo = 0 if x_px is None else (w_dip / 2 - x_px)
    tgt = up * ((h_dip / 2 - ground_px) * U) + right * (xo * U)
    cam.location = tgt - fwd * 20
    return cam

def render(path):
    s = bpy.context.scene; s.render.filepath = path
    bpy.ops.render.render(write_still=True)
