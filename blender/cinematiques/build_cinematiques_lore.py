# -*- coding: utf-8 -*-
"""
OUT! — les 5 cinématiques Blender du lore (scènes n° 4, 5, 6, 6 bis et 10 de docs/LORE-PROPOSITION.md).

  CINE_04_Camion    (10 s) le carton de Hulo est jeté dans la benne du camion poubelle, à l'aube
  CINE_05_Grappins  ( 8 s) le carton tombe du camion, des rats le tirent au grappin dans la bouche d'égout
  CINE_06_RatKing   (10 s) dans son repaire, le Rat King reconnaît Hulo : « LE MOUCHARD... »
  CINE_06B_Flashback (10 s) souvenir du roi : Hulo hulule, Ginger se réveille et chasse les rats de la cuisine
  CINE_10_Epilogue  (10 s) Hulo hulule, le Rat King comprend, un rat regarde la maison par une grille, podium

Usage (headless, depuis la racine du dépôt) :
  "C:/Program Files/Blender Foundation/Blender 5.1/blender.exe" -b -P blender/cinematiques/build_cinematiques_lore.py -- blender/cinematiques/lore_cinematiques.blend
Aperçus (images-clés + animatics) : blender/cinematiques/render_apercus.py

Le script part d'un fichier vide et n'ouvre JAMAIS niveau_route_v1.blend ni Ma_session.blend
(session Blender partagée en direct). Les modèles sont importés depuis les GLB de blender/.
Storyboard : docs/cinematiques/STORYBOARD.md
"""
import bpy, bmesh, math, os, sys, random, json
from mathutils import Vector, Euler, Matrix, Quaternion
from bpy_extras import anim_utils

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BL = os.path.join(REPO, "blender")
FONT_PATH = "C:/Windows/Fonts/impact.ttf"
random.seed(4)

# ============================================================== outils
def clamp01(u): return max(0.0, min(1.0, u))
def smooth(u): u = clamp01(u); return u * u * (3 - 2 * u)
def ease_out(u): u = clamp01(u); return 1 - (1 - u) ** 2
def ease_in(u): u = clamp01(u); return u * u
def back_out(u):
    u = clamp01(u); c1 = 1.70158; c3 = c1 + 1
    return 1 + c3 * (u - 1) ** 3 + c1 * (u - 1) ** 2
def lerp(a, b, u): return a + (b - a) * u
def V(*a): return Vector(a)

def hand(f, amp=0.006, k=1.0):
    """caméra à l'épaule"""
    return Vector((amp * math.sin(f * 0.37 * k) + amp * 0.5 * math.sin(f * 1.13 * k),
                   amp * 0.6 * math.sin(f * 0.53 * k + 1.0),
                   amp * math.sin(f * 0.71 * k + 2.0) + amp * 0.4 * math.sin(f * 1.7 * k)))

# ---------------------------------------------------------------- fichier vide
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
for coll in (bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights,
             bpy.data.actions, bpy.data.curves):
    for x in list(coll): coll.remove(x)
SC0 = bpy.context.scene

# ---------------------------------------------------------------- le VRAI repaire du jeu (salle Z5 de build_egouts.py)
def charger_repaire():
    """Execute blender/niveaux/build_egouts.py dans ce fichier vide (niveau_route_v1.blend n'est pas ouvert), garde les
    maillages de la salle Z5 « LE REPAIRE » et jette le reste. Si le repaire du jeu change, la cinematique suit."""
    p = os.path.join(BL, "niveaux", "build_egouts.py")
    exec(compile(open(p, encoding="utf-8").read(), p, "exec"), {"__file__": p, "__name__": "build_egouts"})
    lots = {o.name: o.data for o in bpy.data.objects if o.name.startswith("EG_Lot_Z5_") and o.type == 'MESH'}
    if not lots: raise RuntimeError("salle Z5 introuvable dans build_egouts.py")
    for me in lots.values(): me.use_fake_user = True
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
    for c in list(bpy.data.collections): bpy.data.collections.remove(c)
    for coll in (bpy.data.meshes, bpy.data.cameras, bpy.data.lights, bpy.data.curves):
        for x in list(coll):
            if x.users == 0: coll.remove(x)
    return lots
_sel = next((a[7:].split(",") for a in sys.argv if a.startswith("scenes=")), None)      # essais : scenes=04,06b
def voulu(*codes): return not _sel or any(c in _sel for c in codes)

def charger_rue():
    """La rue de Mathis (build_route.py), preparee par decor_rue.py et gardee en cache dans decors/rue.blend."""
    import subprocess
    ici = os.path.join(BL, "cinematiques"); cache = os.path.join(ici, "decors", "rue.blend")
    sources = [os.path.join(BL, "niveaux", "build_route.py"), os.path.join(BL, "niveaux", "helpers_maison.py"), os.path.join(ici, "decor_rue.py")]
    if not os.path.exists(cache) or os.path.getmtime(cache) < max(map(os.path.getmtime, sources)):
        os.makedirs(os.path.dirname(cache), exist_ok=True)
        subprocess.run([bpy.app.binary_path, "-b", "-P", sources[2], "--", cache], check=True)
    with bpy.data.libraries.load(cache) as (src, dst): dst.objects = list(src.objects)
    for o in dst.objects:
        if o.type == 'LIGHT': o.data.energy *= 0.30; o.data.specular_factor = 0.15; o.data.use_shadow = o.data.type == 'SPOT'; o.data.shadow_maximum_resolution = 0.02          # regle pour AgX dans le jeu : brulait en « Standard »
    return {o.name: o for o in dst.objects}

def charger_cuisine():
    """La vraie cuisine du jeu, lue (jamais modifiee) dans derniereversionrafael.blend."""
    with bpy.data.libraries.load(os.path.join(BL, "derniereversionrafael.blend")) as (src, dst): dst.collections = ["N3_CUISINE"]
    c = dst.collections[0]
    for o in [x for k in [c] + list(c.children_recursive) for x in list(k.objects)]:
        groupes = " ".join(k.name for k in o.users_collection)
        if "GAMEPLAY" in groupes or "CAMERAS" in groupes or o.name.startswith("Icosphere") or "_GP_" in o.name: o.hide_render = True
        if o.type == 'LIGHT': o.data.energy *= 0.5            # cuisine de nuit, lampes baissees
    return c

REPAIRE = charger_repaire()
RUE = charger_rue() if voulu("04", "05", "10") else {}
CUISINE = charger_cuisine() if voulu("06b") else None
REP_O = Vector((-173.85, -1.15, 7.5))      # repere du jeu -> repere de la cinematique (estrade en x = 0, sol en z = 0)
H_EST = 1.02                               # dessus de l'estrade du Rat King
def EG(name): return bpy.data.materials[name]
random.seed(4)

# ---------------------------------------------------------------- cuisson des courbes (Blender 5 : actions à slots)
INTERP_LINEAR = bpy.types.Keyframe.bl_rna.properties['interpolation'].enum_items['LINEAR'].value

def bake(idblock, data_path, frames, values, id_type='OBJECT'):
    """values : une valeur (float ou tuple) par image de frames."""
    ad = idblock.animation_data or idblock.animation_data_create()
    if ad.action is None:
        act = bpy.data.actions.new("CI_" + idblock.name)
        ad.action = act
        slot = act.slots.new(id_type=id_type, name=idblock.name)
        ad.action_slot = slot
    act, slot = ad.action, ad.action_slot
    cb = anim_utils.action_ensure_channelbag_for_slot(act, slot)
    n = len(frames)
    dim = len(values[0]) if isinstance(values[0], (tuple, list, Vector, Euler)) else 1
    for i in range(dim):
        fc = cb.fcurves.find(data_path, index=i) or cb.fcurves.new(data_path, index=i)
        fc.keyframe_points.clear()
        fc.keyframe_points.add(n)
        co = []
        for f, v in zip(frames, values):
            co += [f, v[i] if dim > 1 else v]
        fc.keyframe_points.foreach_set('co', co)
        fc.keyframe_points.foreach_set('interpolation', [INTERP_LINEAR] * n)
        fc.update()

def frames(n): return list(range(1, n + 1))

# ---------------------------------------------------------------- matériaux
def principled(m): return next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')

def mat(name, color, rough=0.3, metal=0.0, emit=0.0, emit_color=None, coat=0.4, alpha_obj=False):
    m = bpy.data.materials.new(name)
    try: m.use_nodes = True
    except Exception: pass
    b = principled(m)
    b.inputs['Base Color'].default_value = (*color, 1)
    b.inputs['Roughness'].default_value = rough
    b.inputs['Metallic'].default_value = metal
    if coat:
        try:
            b.inputs['Coat Weight'].default_value = coat
            b.inputs['Coat Roughness'].default_value = 0.08
        except KeyError: pass
    if emit:
        b.inputs['Emission Color'].default_value = (*(emit_color or color), 1)
        b.inputs['Emission Strength'].default_value = emit
    if alpha_obj:
        oi = m.node_tree.nodes.new('ShaderNodeObjectInfo')
        m.node_tree.links.new(oi.outputs['Alpha'], b.inputs['Alpha'])
        try: m.surface_render_method = 'BLENDED'
        except Exception: pass
    m.diffuse_color = (*color, 1)
    return m

def emit_index(m):
    b = principled(m)
    for i, s in enumerate(b.inputs):
        if s.name == 'Emission Strength': return b, i
    raise KeyError

def bake_emission(m, FR, values):
    b, i = emit_index(m)
    bake(m.node_tree, f'nodes["{b.name}"].inputs[{i}].default_value', FR, values, id_type='NODETREE')

def juice_mats(objs, val=1.3, sat=1.2):
    """DA « Panique Mécanique » : couleurs plus claires et plus saturées, rendu plus brillant."""
    done = set()
    for o in objs:
        if o.type != 'MESH': continue
        for m in o.data.materials:
            if not m or m.name in done or 'utline' in m.name or not m.node_tree: continue
            done.add(m.name)
            try: b = principled(m)
            except StopIteration: continue
            nt = m.node_tree
            hs = nt.nodes.new('ShaderNodeHueSaturation')
            hs.inputs['Saturation'].default_value = sat
            hs.inputs['Value'].default_value = val
            lk = b.inputs['Base Color'].links
            if lk: nt.links.new(lk[0].from_socket, hs.inputs['Color'])
            else: hs.inputs['Color'].default_value = tuple(b.inputs['Base Color'].default_value)
            nt.links.new(hs.outputs['Color'], b.inputs['Base Color'])
            if not b.inputs['Roughness'].links:
                b.inputs['Roughness'].default_value = min(b.inputs['Roughness'].default_value, 0.42)

# ---------------------------------------------------------------- géométrie simple
def _obj(col, name, me, loc, rot, m):
    o = bpy.data.objects.new(name, me); col.objects.link(o)
    o.location = loc; o.rotation_euler = rot
    if m: me.materials.append(m)
    return o

def cube(col, name, size, loc, m, rot=(0, 0, 0), bevel=0.0):
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
    bm.to_mesh(me); bm.free()
    o = _obj(col, name, me, loc, rot, m)
    if bevel:
        md = o.modifiers.new('Bevel', 'BEVEL'); md.width = bevel; md.segments = 2
    return o

def cyl(col, name, r, h, loc, m, rot=(0, 0, 0), seg=28, r2=None, smooth_sh=True):
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=h)
    bm.to_mesh(me); bm.free()
    if smooth_sh:
        for p in me.polygons: p.use_smooth = abs(p.normal.z) < 0.5
    return _obj(col, name, me, loc, rot, m)

def sphere(col, name, r, loc, m, seg=24):
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=seg // 2, radius=r)
    bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    return _obj(col, name, me, loc, (0, 0, 0), m)

def ico(col, name, r, m):
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=r)
    bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    return _obj(col, name, me, (0, 0, -50), (0, 0, 0), m)

def torus(col, name, R, r, m, seg=40, rseg=10):
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    rings = []
    for i in range(seg):
        a = 2 * math.pi * i / seg
        ring = []
        for j in range(rseg):
            b = 2 * math.pi * j / rseg
            ring.append(bm.verts.new(((R + r * math.cos(b)) * math.cos(a), (R + r * math.cos(b)) * math.sin(a), r * math.sin(b))))
        rings.append(ring)
    for i in range(seg):
        for j in range(rseg):
            bm.faces.new((rings[i][j], rings[(i + 1) % seg][j], rings[(i + 1) % seg][(j + 1) % rseg], rings[i][(j + 1) % rseg]))
    bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    return _obj(col, name, me, (0, 0, -50), (0, 0, 0), m)

def prism(col, name, w, d, h, loc, m):
    """toit à deux pans : faîte le long de X"""
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    p = [(-w / 2, -d / 2, 0), (w / 2, -d / 2, 0), (w / 2, d / 2, 0), (-w / 2, d / 2, 0), (-w / 2, 0, h), (w / 2, 0, h)]
    v = [bm.verts.new(x) for x in p]
    for f in ((0, 1, 5, 4), (2, 3, 4, 5), (0, 4, 3), (1, 2, 5), (0, 3, 2, 1)): bm.faces.new([v[i] for i in f])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me); bm.free()
    return _obj(col, name, me, loc, (0, 0, 0), m)

FONT = [None]
def get_font():
    if FONT[0] is None:
        try: FONT[0] = bpy.data.fonts.load(FONT_PATH, check_existing=True)
        except Exception: FONT[0] = False
    return FONT[0] or None

def text(col, name, body, size, loc, m, rot=(0, 0, 0), extrude=0.0):
    cu = bpy.data.curves.new(name, 'FONT'); cu.body = body
    f = get_font()
    if f: cu.font = f
    cu.size = size; cu.align_x = 'CENTER'; cu.align_y = 'CENTER'; cu.extrude = extrude
    o = bpy.data.objects.new(name, cu); col.objects.link(o)
    o.location = loc; o.rotation_euler = rot
    cu.materials.append(m)
    return o

def sub(parent, name):
    c = bpy.data.collections.new(name); parent.children.link(c); return c

def light(col, name, kind, color, energy, loc, target=None, size=1.0, cutoff=None):
    ld = bpy.data.lights.new(name, kind); ld.color = color; ld.energy = energy
    ld.shadow_maximum_resolution = 0.01 if kind == 'SUN' else 0.004      # 1 mm par defaut : le soleil remplissait le tampon d'ombres
    if kind == 'AREA': ld.size = size
    elif kind in ('POINT', 'SPOT'): ld.shadow_soft_size = size
    elif kind == 'SUN': ld.angle = math.radians(size)
    if cutoff:
        try: ld.use_custom_distance = True; ld.cutoff_distance = cutoff
        except Exception: pass
    o = bpy.data.objects.new(name, ld); col.objects.link(o); o.location = loc
    if target is not None:
        o.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    return o

# ---------------------------------------------------------------- scènes
SCENES = []
def new_scene(name, n, code, stills):
    sc = SC0 if not SCENES else bpy.data.scenes.new(name)
    sc.name = name; SCENES.append(sc)
    sc.render.fps = 24; sc.frame_start = 1; sc.frame_end = n
    for eng in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT'):
        try: sc.render.engine = eng; break
        except TypeError: pass
    sc.eevee.shadow_pool_size = '512'         # 1024 sature une carte de 4 Go : on allege plutot les ombres (voir light et charger_rue)
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = 1920, 1080, 100
    sc.render.image_settings.file_format = 'PNG'
    try: sc.eevee.taa_render_samples = 32
    except Exception: pass
    try: sc.eevee.use_raytracing = True
    except Exception: pass
    try: sc.eevee.use_shadows = True
    except Exception: pass
    vs = sc.view_settings
    try: vs.view_transform = 'Standard'     # couleurs bonbon franches (AgX délavait trop)
    except TypeError: pass
    setup_bloom(sc)
    sc["cine_code"] = code
    sc["cine_stills"] = list(stills)
    root = sub(sc.collection, name)
    return sc, root

def setup_bloom(sc):
    """halo des néons et des fenêtres (compositeur de Blender 5 ; ignoré si l'API diffère)"""
    try:
        ng = bpy.data.node_groups.new("BLOOM_" + sc.name, 'CompositorNodeTree')
        ng.interface.new_socket('Image', in_out='OUTPUT', socket_type='NodeSocketColor')
        rl = ng.nodes.new('CompositorNodeRLayers'); rl.scene = sc
        gl = ng.nodes.new('CompositorNodeGlare')
        out = ng.nodes.new('NodeGroupOutput')
        if hasattr(gl, 'glare_type'):
            gl.glare_type = 'BLOOM'
            for k, v in (('threshold', 1.2), ('mix', -0.6), ('size', 7)):
                if hasattr(gl, k): setattr(gl, k, v)
        else:
            for s in gl.inputs:
                if s.name == 'Type':
                    try: s.default_value = 'Bloom'
                    except Exception: pass
                elif s.name == 'Threshold': s.default_value = 1.2
                elif s.name == 'Strength': s.default_value = 0.35
                elif s.name == 'Size':
                    try: s.default_value = 0.6
                    except Exception: pass
        ng.links.new(rl.outputs['Image'], gl.inputs['Image'])
        ng.links.new(gl.outputs['Image'], out.inputs[0])
        sc.compositing_node_group = ng
        sc.render.use_compositing = True
        print("bloom ok", sc.name, "glare_type" if hasattr(gl, "glare_type") else [(x.name, getattr(x, "default_value", None)) for x in gl.inputs])
    except Exception as e:
        print("bloom ignoré :", sc.name, e)

def world_grad(name, stops, strength=1.0):
    """ciel en dégradé selon la hauteur du regard. stops : [(pos 0..1, (r,g,b)), ...] ; 0 = sol, 0.2 ≈ horizon"""
    w = bpy.data.worlds.new(name)
    try: w.use_nodes = True
    except Exception: pass
    nt = w.node_tree
    bg = next(n for n in nt.nodes if n.type == 'BACKGROUND')
    tc = nt.nodes.new('ShaderNodeTexCoord'); sep = nt.nodes.new('ShaderNodeSeparateXYZ')
    mr = nt.nodes.new('ShaderNodeMapRange'); ramp = nt.nodes.new('ShaderNodeValToRGB')
    mr.inputs['From Min'].default_value = -0.25; mr.inputs['From Max'].default_value = 1.0
    nt.links.new(tc.outputs['Generated'], sep.inputs[0])
    nt.links.new(sep.outputs['Z'], mr.inputs['Value'])
    nt.links.new(mr.outputs['Result'], ramp.inputs['Fac'])
    nt.links.new(ramp.outputs['Color'], bg.inputs['Color'])
    els = ramp.color_ramp.elements
    els[0].position, els[0].color = stops[0][0], (*stops[0][1], 1)
    els[1].position, els[1].color = stops[-1][0], (*stops[-1][1], 1)
    for p, c in stops[1:-1]:
        e = els.new(p); e.color = (*c, 1)
    bg.inputs['Strength'].default_value = strength
    return w

DAWN = [(0.0, (0.30, 0.22, 0.40)), (0.19, (1.0, 0.55, 0.32)), (0.24, (1.0, 0.45, 0.50)),
        (0.40, (0.82, 0.45, 0.80)), (0.70, (0.40, 0.36, 0.85)), (1.0, (0.20, 0.22, 0.62))]

# ciel du jeu dans la rue : memes couleurs que RT_Ciel_Avant_Aube (build_route.py), plan a 26 m -> hauteur du regard
NUIT = [(0.0, (0.05, 0.03, 0.10)), (0.195, (1.0, 0.50, 0.14)), (0.235, (0.95, 0.20, 0.22)), (0.33, (0.55, 0.07, 0.32)),
        (0.47, (0.16, 0.04, 0.30)), (0.80, (0.02, 0.015, 0.10)), (1.0, (0.012, 0.012, 0.07))]
CIEL = {"04": "nuit", "05": "nuit", "05b": "nuit", "10": "aube"}      # « ciel=aube » ou « ciel=nuit » en argument : force toutes les scenes
_ciel = next((a[5:] for a in sys.argv if a.startswith("ciel=")), None)

def ciel_rue(sc, col, code, direction, energy, color=(1.0, 0.62, 0.40)):
    """aube claire, ou la nuit du jeu : ciel violet, etoiles, lune froide, reverberes plus presents"""
    if (_ciel or CIEL[code]) == "aube":
        sc.world = world_grad("CINE_Aube_" + code, DAWN, 0.6); sun(col, direction, color=color, energy=energy); return
    sc.world = world_grad("CINE_Nuit_" + code, NUIT, 0.75)
    # le ciel s'affiche tel quel ; l'ambiance qu'il donne est un bleu-violet doux (sinon tout vire au rouge)
    nt = sc.world.node_tree; out = next(n for n in nt.nodes if n.type == 'OUTPUT_WORLD'); bg = next(n for n in nt.nodes if n.type == 'BACKGROUND')
    b2 = nt.nodes.new('ShaderNodeBackground'); b2.inputs['Color'].default_value = (0.26, 0.25, 0.50, 1); b2.inputs['Strength'].default_value = 0.55
    lp = nt.nodes.new('ShaderNodeLightPath'); mx = nt.nodes.new('ShaderNodeMixShader')
    nt.links.new(lp.outputs['Is Camera Ray'], mx.inputs[0]); nt.links.new(b2.outputs[0], mx.inputs[1]); nt.links.new(bg.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], out.inputs['Surface'])
    l = sun(col, (-0.35, 0.60, -0.70), color=(0.50, 0.56, 1.0), energy=1.1); l.name = "LUNE_Froide"
    em = M_("etoile", (1, 0.95, 0.9), emit=3.0, coat=0); rnd = random.Random(7)
    me = bpy.data.meshes.new("CIEL_Etoiles"); bm = bmesh.new()
    for i in range(260):
        a = rnd.uniform(0, 6.283); h = rnd.uniform(0.22, 1.1); d = Vector((math.cos(a) * math.cos(h), math.sin(a) * math.cos(h), math.sin(h)))
        bmesh.ops.create_icosphere(bm, subdivisions=1, radius=rnd.uniform(0.08, 0.22), matrix=Matrix.Translation(d * 120))
    bm.to_mesh(me); bm.free(); o = _obj(col, "CIEL_Etoiles", me, (0, 0, 0), (0, 0, 0), em); o.visible_shadow = False

# ---------------------------------------------------------------- import des modèles GLB
class Char: pass

def import_glb(col, fname):
    before, before_a = set(bpy.data.objects), set(bpy.data.actions)
    bpy.ops.import_scene.gltf(filepath=os.path.join(BL, fname))
    new = [o for o in bpy.data.objects if o not in before]
    acts = [a for a in bpy.data.actions if a not in before_a]
    ico_ = [o for o in new if o.name.startswith('Icosphere')]       # repère parasite des rigs Roblox
    new = [o for o in new if o not in ico_]
    for o in ico_: bpy.data.objects.remove(o, do_unlink=True)
    bpy.context.view_layer.update()
    mn, mx = Vector((1e9,) * 3), Vector((-1e9,) * 3)
    for o in new:
        if o.type == 'MESH':
            for c in o.bound_box:
                p = o.matrix_world @ Vector(c)
                mn = Vector(map(min, mn, p)); mx = Vector(map(max, mx, p))
    for o in new:
        for c in list(o.users_collection): c.objects.unlink(o)
        col.objects.link(o)
    return new, acts, mn, mx

def setup_char(parent, key, fname, height=None, scale=None, yaw=0.0, recenter=False, ctrl=None, lift=0.0, juice=None):
    """Importe un GLB sous CTRL_<key> (à animer) > FIX_<key> (échelle, rotation, pieds au sol)."""
    col = sub(parent, key)
    new, acts, mn, mx = import_glb(col, fname)
    s = scale if scale else height / (mx.z - mn.z)
    ch = Char(); ch.key = key; ch.acts = {}
    for a in acts:
        base = a.name.split('.')[0]; a.name = key + "_" + base; ch.acts[base] = a
    ch.anim = []
    rest = {o: {'location': tuple(o.location), 'rotation_quaternion': tuple(o.rotation_quaternion),
                'rotation_euler': tuple(o.rotation_euler), 'scale': tuple(o.scale)} for o in new}
    for o in new:
        ad = o.animation_data
        if not ad: continue
        slot_id = ad.action_slot.identifier if ad.action_slot else None
        if slot_id is None:
            for t in ad.nla_tracks:
                for st in t.strips:
                    if st.action_slot: slot_id = st.action_slot.identifier
        while ad.nla_tracks: ad.nla_tracks.remove(ad.nla_tracks[0])
        ad.action = None
        if slot_id: ch.anim.append((o, slot_id))
    # chaque animation reçoit tous les canaux de la pièce (valeur de repos si absents),
    # sinon le NLA remet les canaux non animés à 0
    for o, slot_id in ch.anim:
        chans = set()
        for a in acts:
            sl = next((x for x in a.slots if x.identifier == slot_id), None)
            cb = anim_utils.action_get_channelbag_for_slot(a, sl) if sl else None
            if cb: chans |= {(fc.data_path, fc.array_index) for fc in cb.fcurves}
        for a in acts:
            sl = next((x for x in a.slots if x.identifier == slot_id), None)
            if not sl: continue
            cb = anim_utils.action_ensure_channelbag_for_slot(a, sl)
            for dp, i in chans:
                if cb.fcurves.find(dp, index=i) or dp not in rest[o]: continue
                fc = cb.fcurves.new(dp, index=i)
                fc.keyframe_points.insert(a.frame_range[0], rest[o][dp][i])
    if ctrl is None:
        ctrl = bpy.data.objects.new("CTRL_" + key, None); ctrl.empty_display_size = 0.2
        col.objects.link(ctrl)
    fix = bpy.data.objects.new("FIX_" + key, None); fix.empty_display_size = 0.1
    col.objects.link(fix); fix.parent = ctrl
    c = (mn + mx) / 2 if recenter else Vector((0, 0, 0))
    fix.matrix_basis = (Matrix.Rotation(math.radians(yaw), 4, 'Z') @ Matrix.Translation((0, 0, lift))
                        @ Matrix.Diagonal((s, s, s, 1)) @ Matrix.Translation((-c.x, -c.y, -mn.z)))
    for o in new:
        if o.parent is None: o.parent = fix
    ch.ctrl, ch.fix, ch.objs, ch.scale, ch.col = ctrl, fix, new, s, col
    ch.height = (mx.z - mn.z) * s
    ch.mn, ch.mx = mn, mx
    if juice: juice_mats(new, *juice)
    print("import", key, fname, "echelle", round(s, 4), "hauteur", round(ch.height, 3), "clips", sorted(ch.acts))
    return ch

# ---------------------------------------------------------------- NLA
def build_nla(ch, sched, ov=3):
    """sched : (clip, f0, f1, mode, vitesse[, fondu]). mode : loop | fit | hold_end"""
    sched = [e for e in sched if e[2] - e[1] >= 1]
    for o, slot_id in ch.anim:
        ad = o.animation_data
        tracks = [ad.nla_tracks.new(), ad.nla_tracks.new()]
        prev = None
        for i, e in enumerate(sched):
            an, f0, f1, mode, spd = e[:5]
            ovi = e[5] if len(e) > 5 else ov
            act = ch.acts[an]
            slot = next((s for s in act.slots if s.identifier == slot_id), None)
            rest = False
            if slot is None:
                for fb in ['Idle', 'IDLE'] + sorted(ch.acts):
                    if fb not in ch.acts: continue
                    sl2 = next((s for s in ch.acts[fb].slots if s.identifier == slot_id), None)
                    if sl2: act, slot, rest = ch.acts[fb], sl2, True; break
                if slot is None: prev = None; continue
            st0 = f0 - (ovi if i > 0 else 0)
            tr = tracks[i % 2]
            try: st = tr.strips.new(f"{an}_{i}", int(math.floor(st0)), act)
            except RuntimeError:
                tr = ad.nla_tracks.new(); st = tr.strips.new(f"{an}_{i}", int(math.floor(st0)), act)
            try: st.action_slot = slot
            except Exception: st.action_slot_handle = slot.handle
            a0, a1 = act.frame_range
            span = f1 - int(math.floor(st0))
            if rest:
                st.action_frame_start = a0; st.action_frame_end = a0 + 0.5; st.scale = span / 0.5
            elif mode == 'hold_end':
                st.action_frame_start = a1 - 0.5; st.action_frame_end = a1; st.scale = span / 0.5
            elif mode == 'hold_start':
                st.action_frame_start = a0; st.action_frame_end = a0 + 0.5; st.scale = span / 0.5
            elif mode == 'fit':
                st.scale = span / (a1 - a0)
            else:
                st.scale = 1.0 / spd
                st.repeat = max(0.05, span / ((a1 - a0) / spd))
            st.extrapolation = 'HOLD' if i == 0 else ('HOLD_FORWARD' if i == len(sched) - 1 else 'NOTHING')
            st.blend_type = 'REPLACE'
            if i > 0 and prev is not None and ovi > 0:
                try: st.blend_in = ovi
                except Exception: pass
            prev = st

# ---------------------------------------------------------------- effets
def bake_fx(o, FR, fn):
    """fn(f) -> (loc, scale, alpha[, rot]) ou None (caché)."""
    L, S, A, R = [], [], [], []
    for f in FR:
        r = fn(f)
        if r is None: L.append((0, 0, -50)); S.append((0, 0, 0)); A.append(0.0); R.append((0, 0, 0))
        else:
            sc_ = r[1] if isinstance(r[1], (tuple, list)) else (r[1],) * 3
            L.append(tuple(r[0])); S.append(tuple(sc_)); A.append(r[2]); R.append(tuple(r[3]) if len(r) > 3 else (0, 0, 0))
    bake(o, 'location', FR, L); bake(o, 'scale', FR, S); bake(o, 'rotation_euler', FR, R)
    bake(o, 'color', FR, [(1, 1, 1, a) for a in A])

def burst(col, FR, name, f0, center, m, n=12, speed=1.6, size=0.03, life=18, up=1.0, spread=1.0, grav=True):
    """poussière, étincelles : billes projetées qui retombent"""
    center = Vector(center)
    for i in range(n):
        o = ico(col, f"{name}_{i}", 1.0, m)
        a = random.uniform(0, 2 * math.pi)
        v = Vector((math.cos(a) * spread, math.sin(a) * spread, random.uniform(0.4, 1.0) * up)) * speed * random.uniform(0.5, 1.0)
        k0 = size * random.uniform(0.6, 1.2)
        def fn(f, v=v, k0=k0):
            t = f - f0
            if t < 0 or t > life: return None
            ts = t / 24
            p = center + v * ts + (Vector((0, 0, -4.0 * ts * ts)) if grav else Vector())
            p.z = max(p.z, center.z - 0.02)
            k = k0 * (1 - smooth((t - life * 0.5) / (life * 0.5)))
            return (p, k, 1.0)
        bake_fx(o, FR, fn)

def rings(col, FR, name, starts, center_fn, m, r0=0.04, r1=0.55, life=22, rot=(math.pi / 2, 0, 0)):
    """ondes du hululement"""
    for i, f0 in enumerate(starts):
        o = torus(col, f"{name}_{i}", 1.0, 0.045, m)
        def fn(f, f0=f0):
            t = f - f0
            if t < 0 or t > life: return None
            u = t / life
            k = lerp(r0, r1, ease_out(u))
            return (center_fn(f), k, (1 - u) ** 1.5, rot)
        bake_fx(o, FR, fn)

# ---------------------------------------------------------------- caméra, sous-titres, fondus
CAP_K = 0.1      # texte placé à CAP_K * focale / 36 devant l'objectif : largeur visible = CAP_K
M_CAP = mat("CINE_Texte", (1.0, 0.86, 0.18), rough=0.5, emit=1.4, emit_color=(1.0, 0.82, 0.15), coat=0)
M_CAP_SH = mat("CINE_Texte_Ombre", (0.16, 0.03, 0.22), rough=0.9, coat=0)
M_FADE = mat("CINE_Fondu", (1.0, 1.0, 1.0), rough=1.0, emit=3.0, coat=0, alpha_obj=True)

def make_cam(sc, col, name):
    cd = bpy.data.cameras.new(name); cd.sensor_width = 36; cd.sensor_fit = 'HORIZONTAL'
    cd.clip_start = 0.01; cd.clip_end = 300
    cam = bpy.data.objects.new(name, cd); col.objects.link(cam); sc.camera = cam
    return cam

def bake_cam(cam, N, shot, shakes=()):
    """shot(f) -> (position, cible, focale, roulis°) ; shakes : (image, amplitude m, amortissement)"""
    FR = frames(N); CL, CR, LENS = [], [], []; prev = Euler((0, 0, 0))
    for f in FR:
        pos, tgt, lens, roll = shot(f)
        for f0, amp, dec in shakes:
            t = f - f0
            if t < 0: continue
            a = amp * math.exp(-t / dec)
            pos = pos + Vector((a * math.sin(t * 7.3), a * 0.5 * math.sin(t * 5.1 + 1.3), a * math.cos(t * 6.2)))
            roll += a * 55 * math.sin(t * 4.1)
        q = (tgt - pos).to_track_quat('-Z', 'Y') @ Quaternion((0, 0, 1), math.radians(roll))
        e = q.to_euler('XYZ', prev); prev = e
        CL.append(tuple(pos)); CR.append(tuple(e)); LENS.append(lens)
    bake(cam, 'location', FR, CL); bake(cam, 'rotation_euler', FR, CR)
    bake(cam.data, 'lens', FR, LENS, id_type='CAMERA')
    return LENS

TEXTES = []
def caption(col, cam, N, LENS, body, f_in, f_out, y=-0.19, size=0.058):
    """Texte affiche par Unity, avec le style du jeu : la video sort SANS texte, on note seulement son minutage dans
    docs/cinematiques/textes.json. « textes » en argument du script : incruste quand meme un texte provisoire (reperage)."""
    TEXTES.append(dict(cinematique=SCENES[-1].name, texte=body, debut_s=round((f_in - 1) / 24, 2), fin_s=round(f_out / 24, 2)))
    if "textes" not in sys.argv: return None
    t = text(col, "TXT_" + body[:14], body, size, (0, 0, 0), M_CAP)
    t.parent = cam
    sh = text(col, "TXT_Ombre_" + body[:14], body, size, (0.004, -0.004, -0.002), M_CAP_SH)
    sh.parent = t
    FR = frames(N); L, S, R = [], [], []
    for f in FR:
        d = CAP_K * LENS[f - 1] / 36
        if f < f_in or f > f_out: k = 0.0
        elif f < f_in + 7: k = back_out((f - f_in) / 7)
        elif f > f_out - 4: k = 1 - smooth((f - (f_out - 4)) / 4)
        else: k = 1.0
        L.append((0, y * CAP_K, -d)); S.append((k * CAP_K,) * 3)
        R.append((0, 0, math.radians(1.2 * math.sin(f * 0.21))))
    bake(t, 'location', FR, L); bake(t, 'scale', FR, S); bake(t, 'rotation_euler', FR, R)
    return t

def fade_plane(col, cam, N, alpha_fn):
    """voile blanc devant l'objectif (flash, fondu au blanc)"""
    o = cube(col, "FONDU_Blanc", (0.2, 0.12, 0.0002), (0, 0, -0.011), M_FADE)
    o.parent = cam
    FR = frames(N)
    bake(o, 'color', FR, [(1, 1, 1, clamp01(alpha_fn(f))) for f in FR])
    bake(o, 'scale', FR, [(1, 1, 1) if alpha_fn(f) > 0.001 else (0, 0, 0) for f in FR])
    return o

# ============================================================== décors
M = {}
def M_(key, *a, **k):
    if key not in M: M[key] = mat("CINE_" + key, *a, **k)
    return M[key]

def build_street(col, origine, manhole=None, en=(0, 0, 0), leger=False):
    """La vraie rue du jeu. origine = point de la rue (repere du jeu) place en « en ». leger : sans maisons d'en face, terrain ni lampes."""
    o0 = Vector(origine) - Vector(en)
    def pose(nom, dx=0.0, face=False):
        o = bpy.data.objects.new("JEU_" + nom, RUE[nom].data); col.objects.link(o)
        o.visible_shadow = nom == "RUE_Sol_Mobilier"      # 3 millions de faces : les ombres des maisons coutaient 4x le temps de rendu
        if face:     # maisons d'en face : memes maisons, tournees de 180 deg autour de l'axe de la chaussee (Y 2,15)
            o.rotation_euler.z = math.pi; o.location = Vector((175.0 + dx, 4.3, 0)) - o0
        else: o.location = Vector((dx, 0, 0)) - o0
        return o
    pose("RUE_Sol_Mobilier"); pose("RUE_Lointain")
    for dx in (-24.6, 0.0, 24.6): pose("RUE_Maisons", dx)
    if leger: return
    for dx in (-24.6, 0.0, 24.6): pose("RUE_Maisons", dx, face=True)
    # la chaussee du jeu s'arrete a X 75 : prolongee pour l'arrivee du camion
    fl = o0.z + 2.6
    for nom, y0, y1, h0, h1, m in (("Chaussee", -0.15, 4.45, -0.06, 0.0, "RT_Bitume_Humide"), ("Trottoir", 4.45, 6.7, -0.06, 0.14, "RT_Dalle_Trottoir"),
                                   ("TrottoirFace", -2.4, -0.15, -0.06, 0.14, "RT_Dalle_Trottoir")):
        for x0, x1 in ((45.0, 75.0), (116.5, 140.0)):
            cube(col, "RUE_Suite_" + nom, (x1 - x0, y1 - y0, h1 - h0), ((x0 + x1) / 2 - o0.x, (y0 + y1) / 2 - o0.y, (h0 + h1) / 2 - fl), EG(m))
    cube(col, "RUE_Terrain", (200, 120, 0.1), (0, 0, -0.16 - fl), EG("RT_Herbe_Nuit"))
    for nom, src in RUE.items():
        if src.type != 'LIGHT' or "Aube" in nom or "Lune" in nom: continue
        l = bpy.data.objects.new("JEU_" + nom, src.data); col.objects.link(l)
        l.matrix_world = Matrix.Translation(-o0) @ src.matrix_basis
    if manhole is not None:
        mx_, my_ = manhole
        cyl(col, "EGOUT_Trou", MH_R, 0.004, (mx_, my_, 0.012), M_("trou", (0.03, 0.01, 0.06), rough=0.9, coat=0))
        t = torus(col, "EGOUT_Bord", MH_R + 0.02, 0.035, M_("bord", (0.25, 0.75, 0.78), rough=0.25, metal=0.7))
        t.location = (mx_, my_, 0.01); t.scale = (1, 1, 0.4)
MH_R = 0.50      # bouche d'egout (un peu plus large que dans le jeu : le carton doit y passer)

def sun(col, direction, color=(1.0, 0.62, 0.40), energy=5.0):
    o = light(col, "SOLEIL_Aube", 'SUN', color, energy, (0, 0, 10), target=Vector((0, 0, 10)) + Vector(direction), size=2.0)
    o.data.specular_factor = 0.0      # sinon le soleil fait un eblouissement blanc sur les objets vernis
    return o

def eau_mat(key, echelle, c1, c2, emit):
    """eau verte des egouts avec des reflets en bruit etire (echelle differente selon l'axe : courant ou chute)"""
    if key in M: return M[key]
    m = M_(key, c1, rough=0.08, emit=emit, coat=0.6); nt = m.node_tree; b = principled(m)
    tc = nt.nodes.new('ShaderNodeTexCoord'); mp = nt.nodes.new('ShaderNodeMapping')
    no = nt.nodes.new('ShaderNodeTexNoise'); ra = nt.nodes.new('ShaderNodeValToRGB')
    mp.inputs['Scale'].default_value = echelle; no.inputs['Scale'].default_value = 1.0
    nt.links.new(tc.outputs['Object'], mp.inputs['Vector']); nt.links.new(mp.outputs['Vector'], no.inputs['Vector'])
    nt.links.new(no.outputs[0], ra.inputs['Fac'])
    e = ra.color_ramp.elements
    e[0].position, e[0].color = 0.40, (*c1, 1); e[1].position, e[1].color = 0.66, (*c2, 1)
    nt.links.new(ra.outputs['Color'], b.inputs['Base Color']); nt.links.new(ra.outputs['Color'], b.inputs['Emission Color'])
    return m

def bouche(col, x, y, z, R, sens, eau, sol=0.0):
    """grosse bouche d'egout ronde : collerette, fond noir, barreaux, eau qui tombe. sens = -1 : ouverte vers -Y, +1 : vers +Y"""
    r90 = (math.pi / 2, 0, 0)
    t = torus(col, "EGOUT_Collerette", R, R * 0.14, EG("EG_Acier_Sale"))
    t.location = (x, y, z); t.rotation_euler = r90
    cyl(col, "EGOUT_Fond", R, 0.02, (x, y - sens * 0.01, z), M_("trou_noir", (0.01, 0.02, 0.03), rough=1, coat=0), rot=r90, seg=40)
    for i in range(-2, 3):
        dx = i * R * 0.36; h = 2 * math.sqrt(max(0.01, R * R - dx * dx))
        cyl(col, "EGOUT_Barreau", R * 0.045, h, (x + dx, y + sens * 0.03, z), M_("barreau"), seg=10)
    w = R * 1.15; top = z - R * 0.55
    cube(col, "EGOUT_Cascade", (w, 0.05, top - sol), (x, y + sens * 0.14, (top + sol) / 2), eau)
    cube(col, "EGOUT_CascadeHaut", (w, 0.18, 0.05), (x, y + sens * 0.07, top), eau)
    for i in range(7):
        sphere(col, "EGOUT_Ecume", R * random.uniform(0.12, 0.2), (x + random.uniform(-w, w) * 0.5, y + sens * random.uniform(0.14, 0.3), sol + 0.01),
               M_("ecume", (0.75, 1.0, 0.92), rough=0.4, emit=0.5, coat=0), seg=12)

def build_repaire(col, epilogue=False):
    """Le repaire du jeu (salle Z5), prolonge vers la camera : quai, canal, second quai et mur de briques (contrechamps)."""
    for nm, me in REPAIRE.items():
        o = bpy.data.objects.new("JEU_" + nm, me); col.objects.link(o); o.location = REP_O
    beton, brique = EG("EG_Beton_Mouille"), EG("EG_Brique_Sale")
    eau = eau_mat("eau_egout", (1.3, 6.0, 1.0), (0.01, 0.20, 0.15), (0.12, 0.85, 0.50), 0.45)
    chute = eau_mat("eau_chute", (16.0, 1.0, 1.1), (0.04, 0.42, 0.30), (0.55, 1.0, 0.80), 0.6)
    # quai avant, canal, quai d'en face, mur de briques et voute
    cube(col, "EGOUT_Quai", (16, 1.1, 0.4), (-1.8, -0.37, -0.2), beton)
    cube(col, "EGOUT_BordQuai", (16, 0.07, 0.02), (-1.8, -0.88, 0.005), M_("bord_jaune", (1.0, 0.72, 0.10), rough=0.35))
    cube(col, "EGOUT_Eau", (16, 1.5, 0.1), (-1.8, -1.66, -0.2), eau)
    cube(col, "EGOUT_Quai2", (16, 3.0, 0.4), (-1.8, -3.9, -0.2), beton)
    cube(col, "EGOUT_BordQuai2", (16, 0.07, 0.02), (-1.8, -2.45, 0.005), M_("bord_jaune"))
    cube(col, "EGOUT_Mur", (16, 0.4, 5), (-1.8, -5.5, 2.2), brique)
    cube(col, "EGOUT_Plafond", (16, 5.8, 0.3), (-1.8, -2.6, 4.75), brique)
    for x in (-9.9, 6.3): cube(col, "EGOUT_MurCote", (0.3, 9, 5.2), (x, -1.3, 2.3), brique)
    for i in range(18):      # dechets qui flottent
        x, y = random.uniform(-5, 4.5), random.uniform(-2.3, -1.05)
        cyl(col, "EGOUT_Flottant", 0.05, 0.16, (x, y, -0.13), M_(("canette", "tuyau_b")[i % 2], ((0.98, 0.22, 0.38), (1.0, 0.42, 0.66))[i % 2], rough=0.2, metal=0.6),
            rot=(math.pi / 2, 0, random.uniform(0, 3)), seg=14)
    M_("barreau", (0.16, 0.42, 0.46), rough=0.3, metal=0.7)
    bouche(col, -2.62, 2.95, 1.75, 0.42, -1, chute)                         # au fond, a gauche du trone
    bouche(col, 3.2, 2.95, 1.2, 0.36, -1, chute)
    for x in (-2.0, 1.2): bouche(col, x, -5.28, 1.5, 0.75, 1, chute)        # en face (contrechamps)
    for x, w in ((-2.62, 1.3), (3.2, 1.1)):                               # rigole au pied du mur
        cyl(col, "EGOUT_Flaque", w * 0.5, 0.012, (x, 2.7, 0.006), eau, seg=32)
    cyl(col, "EGOUT_GrosTuyau", 0.24, 16, (-1.8, 2.7, 3.35), EG("EG_Metal_Rouille"), rot=(0, math.pi / 2, 0))
    for x in range(-9, 6, 2): cyl(col, "EGOUT_Bride", 0.29, 0.08, (x, 2.7, 3.35), M_("barreau"), rot=(0, math.pi / 2, 0))
    # neons
    k = 4.0 if epilogue else 8.0
    neon_m = mat("CINE_NeonMagenta", (1.0, 0.25, 0.80), emit=k, coat=0)
    neon_t = mat("CINE_NeonTurquoise", (0.25, 1.0, 0.90), emit=k, coat=0)
    for x in (-1.62, 2.28): cyl(col, "REP_NeonV", 0.028, 1.5, (x, 2.74, 1.75), neon_t, seg=12)
    cyl(col, "REP_NeonFace", 0.03, 5.0, (-0.4, -5.25, 2.7), neon_m, rot=(0, math.pi / 2, 0), seg=12)
    # veilleuse en forme de hibou, suspendue au-dessus de l'estrade
    cyl(col, "VEILLEUSE_Fil", 0.008, 2.3, (0, 2.45, 3.35), M_("fil", (0.1, 0.1, 0.12), rough=0.8))
    lamp = mat("CINE_Veilleuse", (1.0, 0.82, 0.38), emit=6.0 if not epilogue else 9.0, emit_color=(1.0, 0.75, 0.30), coat=0)
    sphere(col, "VEILLEUSE_Globe", 0.12, (0, 2.45, 2.1), lamp)
    for x in (-0.065, 0.065): cyl(col, "VEILLEUSE_Oreille", 0.04, 0.1, (x, 2.45, 2.23), lamp, r2=0.0, seg=10)
    light(col, "VEILLEUSE_Lumiere", 'POINT', (1.0, 0.75, 0.35), 14 if not epilogue else 26, (0, 2.3, 1.98), size=0.12, cutoff=8)
    # affiches « LE MOUCHARD »
    paper = M_("affiche", (1.0, 0.90, 0.45), rough=0.7, coat=0)
    ink = M_("encre", (0.25, 0.05, 0.30), rough=0.8, coat=0)
    owlc = M_("affiche_hibou", (0.30, 0.62, 0.68), rough=0.6, coat=0)
    eyec = M_("affiche_oeil", (1.0, 0.75, 0.10), rough=0.6, emit=0.6, coat=0)
    r90 = (math.pi / 2, 0, 0)
    for x in (-0.75, 1.2):
        y = 3.02
        cube(col, "AFFICHE", (0.8, 0.02, 1.05), (x, y, 1.62), paper)
        text(col, "AFFICHE_Texte", "LE MOUCHARD", 0.13, (x, y - 0.015, 2.02), ink, rot=r90)
        cyl(col, "AFFICHE_Tete", 0.24, 0.01, (x, y - 0.015, 1.60), owlc, rot=r90)
        for dx in (-0.1, 0.1):
            cyl(col, "AFFICHE_Oeil", 0.08, 0.012, (x + dx, y - 0.02, 1.65), eyec, rot=r90)
            cyl(col, "AFFICHE_Pupille", 0.032, 0.014, (x + dx, y - 0.025, 1.65), ink, rot=r90)
        text(col, "AFFICHE_Bas", "RECHERCHÉ", 0.1, (x, y - 0.015, 1.22), ink, rot=r90)
    # lumieres : feux du jeu, neons, lueur verte du canal
    for i, (x, y) in enumerate(((169.0, 3.3), (171.4, 3.5), (176.3, 3.5), (178.6, 3.3))):
        light(col, f"FEU_Fut_{i}", 'POINT', (1.0, 0.42, 0.12), 22, (x + REP_O.x, y + REP_O.y - 0.15, 0.55), size=0.1, cutoff=6)
    light(col, "NEON_Magenta", 'AREA', (1.0, 0.25, 0.75), 110, (-3.6, 0.2, 3.0), target=(0, 2.0, 0.8), size=2.0)
    light(col, "NEON_Turquoise", 'AREA', (0.25, 1.0, 0.90), 110, (3.6, -0.4, 3.0), target=(0, 1.5, 0.6), size=2.0)
    light(col, "REP_Cle", 'AREA', (1.0, 0.86, 0.92), 60, (0.4, -2.6, 2.6), target=(0, 1.7, 0.8), size=2.0)
    light(col, "EGOUT_LueurEau", 'AREA', (0.10, 1.0, 0.55), 45, (-0.5, -1.66, 0.0), target=(-0.5, -1.6, 3.0), size=2.5)
    light(col, "EGOUT_Face", 'AREA', (0.35, 0.65, 1.0), 110, (-0.4, -2.6, 3.6), target=(-0.4, -5.3, 1.0), size=2.5)
    for o in col.objects:      # pas de reflet rectangulaire des projecteurs dans le beton mouille
        if o.type == 'LIGHT' and o.data.type == 'AREA': o.data.specular_factor = 0.0
    if epilogue:
        light(col, "REP_Aube", 'AREA', (1.0, 0.60, 0.55), 110, (0.5, 0.2, 4.2), target=(0, 1.6, 0), size=1.5)
    return neon_m, neon_t

def sewer_world(name):
    return world_grad(name, [(0.0, (0.03, 0.08, 0.10)), (0.4, (0.06, 0.10, 0.16)), (1.0, (0.10, 0.06, 0.16))], 1.0)

def carton_hulo(col, key, box_h=0.38, lift=0.12):
    """carton + hibou de Rafael : même origine, rapport d'échelle repris de Unity (carton 0,34 / hibou 0,16)"""
    box = setup_char(col, key + "_Carton", "MovingBox.glb", height=box_h)
    owl = setup_char(col, key + "_Hulo", "MechaOwl.glb", scale=box.scale / 2.18, ctrl=box.ctrl, lift=lift)
    eyes = owl_glow(owl, key)
    # petite lumière jaune au niveau des yeux (reflet dans le carton)
    lo = light(col, key + "_LueurYeux", 'POINT', (1.0, 0.80, 0.30), 0.0, (0, 0, 0), size=0.02, cutoff=2)
    lo.parent = box.ctrl; lo.location = (0, -2.5 * owl.scale + 0.03, lift + 1.45 * owl.scale)
    return box, owl, eyes, lo

# couronne du roi (le modele n'en a pas) : posee sur la tete, puis elle roule
def couronne(col, nom):
    m = M_("or_couronne", (1.0, 0.70, 0.10), rough=0.16, metal=0.85, emit=0.12); e = bpy.data.objects.new(nom, None); col.objects.link(e); r = 0.055
    t = torus(col, nom + "_Bas", r, 0.008, m); t.location = (0, 0, 0); t.parent = e; t2 = cyl(col, nom + "_Bande", r, 0.032, (0, 0, 0.014), m, seg=32); t2.parent = e
    bm = bmesh.new(); bm.from_mesh(t2.data); bmesh.ops.delete(bm, geom=[q for q in bm.faces if abs(q.normal.z) > 0.9], context='FACES'); bm.to_mesh(t2.data); bm.free()
    for i in range(6):
        a = i * math.pi / 3; q = cyl(col, nom + "_Pointe", 0.018, 0.045, (r * math.cos(a), r * math.sin(a), 0.048), m, r2=0.001, seg=10); q.parent = e
        b = sphere(col, nom + "_Bille", 0.009, (r * math.cos(a), r * math.sin(a), 0.074), M_(("rubis", "jade")[i % 2], ((1.0, 0.10, 0.25), (0.10, 0.90, 0.70))[i % 2], rough=0.1, emit=0.5), seg=12); b.parent = e
    return e

def owl_glow(owl, key):
    """les yeux de Hulo (EyeR + l'engrenage de l'œil gauche) : émission = couleur du sommet, à animer"""
    mats = {}
    for o in owl.objs:
        if o.type != 'MESH' or o.name.split('.')[0] not in ('EyeR_Mesh', 'EyeGearL_Mesh'): continue
        for i, m in enumerate(o.data.materials):
            if m is None or 'utline' in m.name: continue
            if m.name not in mats:
                mm = m.copy(); mm.name = key + "_Yeux"
                b = principled(mm)
                lk = b.inputs['Base Color'].links
                if lk: mm.node_tree.links.new(lk[0].from_socket, b.inputs['Emission Color'])
                else: b.inputs['Emission Color'].default_value = (1.0, 0.8, 0.2, 1)
                b.inputs['Emission Strength'].default_value = 0.0
                mats[m.name] = mm
            o.data.materials[i] = mats[m.name]
    return list(mats.values())

def blink(f, base, peaks=(), period=30, off=3):
    """intensité des yeux : clignement régulier + pics"""
    v = base
    if period and (f % period) < off: v *= 0.08
    for f0, amp, dur in peaks:
        t = f - f0
        if 0 <= t <= dur: v = max(v, amp * (1 - 0.5 * t / dur))
    return v

DECHETS = {f"{n}_{i:02d}" for n, k in (("CardboardBox", 3), ("CrushedCan", 3), ("GarbageBag", 4),
                                          ("PlasticBottle", 3), ("WastePiece", 5)) for i in range(1, k + 1)}

# ============================================================== CINE_04 — le camion
CAMION_H = 2.6           # a l'echelle de la vraie rue (portes de 2 m)
def cine04():
    N = 240; FR = frames(N)
    sc, root = new_scene("CINE_04_Camion", N, "04", (40, 100, 160))
    dec = sub(root, "04_Decor"); build_street(dec, (84.0, 3.9, -2.6))
    ciel_rue(sc, root, "04", (-0.85, 0.40, -0.30), 3.0)
    act = sub(root, "04_Acteurs")
    truck = setup_char(act, "Camion04", "GarbageTruck_RobloxRig_Rolling.glb", height=CAMION_H, yaw=90, juice=(1.55, 1.3))
    for o in truck.objs:      # benne vide : le carton de Hulo doit se voir
        if o.name.split('.')[0].split('_Outline')[0] in DECHETS: o.hide_render = True; o.hide_viewport = True
    TY = -2.25; REAR = 3.57 * CAMION_H / 3.6
    def tx(f):
        if f <= 70: return lerp(-16, 0, ease_out((f - 1) / 69))
        if f <= 190: return 0.0
        return 17 * ease_in((f - 190) / 50)
    F_LAND = 112
    def pitch(f):
        p = 0.0
        t = f - 62
        if t > 0: p += 0.022 * math.exp(-t / 8) * math.sin(t * 0.35)          # freinage
        t = f - F_LAND
        if t > 0: p += -0.008 * math.exp(-t / 5) * math.sin(t * 0.9)         # le carton tombe dans la benne
        t = f - 190
        if t > 0: p += -0.016 * math.exp(-t / 10) * math.sin(t * 0.3)        # démarrage
        return p
    bake(truck.ctrl, 'location', FR, [(tx(f), TY, 0) for f in FR])
    bake(truck.ctrl, 'rotation_euler', FR, [(0, pitch(f), 0) for f in FR])
    build_nla(truck, [('Rolling', 1, 58, 'loop', 1.0), ('Rolling', 58, 72, 'loop', 0.45),
                      ('Rolling', 72, 190, 'hold_end', 1), ('Rolling', 190, N + 1, 'loop', 0.75)])
    phares = light(act, "CAMION_Phares", 'SPOT', (1.0, 0.92, 0.7), 120, (0, 0, 0), size=0.3)
    phares.parent = truck.ctrl; phares.location = (3.4, 0, 0.6); phares.rotation_euler = (0, math.radians(-82), 0); phares.data.specular_factor = 0.0      # vers l'avant (+X)

    box, owl, eyes, glow = carton_hulo(act, "C04")
    START = V(-1.5, 3.3, 1.35); LAND = V(-REAR + 0.40, TY, 0.76)
    F0 = 80
    def carton(f):
        """position, rotation"""
        if f < F0: return V(-1.5, 4.0, 0.2), (0, 0, 0.3)
        if f < F_LAND:
            u = (f - F0) / (F_LAND - F0)
            p = START.lerp(LAND, u); p.z += 1.9 * 4 * u * (1 - u)
            return p, (-2 * math.pi * ease_out(u) + 0.12 * u, 0, 0.3 + 0.9 * u)
        t = f - F_LAND
        p = LAND.copy(); p.z += 0.07 * math.exp(-t / 3) * abs(math.sin(t * 0.9))
        p.x += tx(f) - tx(F_LAND)
        return p, (0.12, 0, 1.2)
    bake(box.ctrl, 'location', FR, [tuple(carton(f)[0]) for f in FR])
    bake(box.ctrl, 'rotation_euler', FR, [carton(f)[1] for f in FR])
    build_nla(owl, [('CRYING_IN_BOX', 1, F0, 'loop', 1), ('PANIC', F0, 120, 'loop', 1.2), ('CRYING_IN_BOX', 120, N + 1, 'loop', 1)])
    ev = lambda f: blink(f, 2.5 if f > 124 else 0.6, peaks=((F0, 6, 10), (F_LAND, 8, 8), (150, 9, 6), (168, 9, 6)), period=26)
    for m in eyes: bake_emission(m, FR, [ev(f) for f in FR])
    bake(glow.data, 'energy', FR, [0.15 * ev(f) for f in FR], id_type='LIGHT')
    burst(act, FR, "FX_Poussiere04", F_LAND, LAND + V(0, 0, 0.2), M_("poussiere", (1.0, 0.92, 0.95), emit=0.6, coat=0), n=10, speed=1.2, size=0.06, life=16)

    light(act, "BENNE_Lueur", 'AREA', (1.0, 0.66, 0.50), 9, (LAND.x - 1.3, LAND.y + 0.9, 1.9), target=tuple(LAND), size=0.8, cutoff=4).data.specular_factor = 0.1
    # les 3 jouets surgissent de la haie et sautent sur le couvercle du bac jaune (X 82,3 dans le jeu)
    me = RUE["RUE_Sol_Mobilier"].data
    from mathutils.bvhtree import BVHTree
    hit = BVHTree.FromPolygons([v.co for v in me.vertices], [tuple(q.vertices) for q in me.polygons]).ray_cast(Vector((82.3, 5.2, 0.5)), Vector((0, 0, -1)))
    TOP = hit[0].z + 2.6
    toys = [setup_char(act, "Cosmo04", "Cosmo.glb", height=0.16, yaw=0),
            setup_char(act, "Duck04", "DuckBot.glb", height=0.16, yaw=180),
            setup_char(act, "Banana04", "BananaAgent.glb", height=0.17, yaw=180)]
    for i, ch in enumerate(toys):
        x = -1.78 + 0.05 * i; by = 1.12 + 0.19 * i; jf = 188 + 4 * i
        def tp(f, x=x, jf=jf, by=by):
            if f < jf: return (x, 3.25, 0.9)
            u = (f - jf) / 10
            if u < 1: return (x, lerp(3.25, by, u), lerp(0.9, TOP, u) + 0.4 * 4 * u * (1 - u))
            return (x, by, TOP)
        bake(ch.ctrl, 'location', FR, [tp(f) for f in FR]); bake(ch.ctrl, 'rotation_euler', FR, [(0, 0, 0.75)] * N)
        build_nla(ch, [('Idle', 1, jf, 'loop', 1), ('Jump', jf, jf + 10, 'fit', 1), ('Landing', jf + 10, jf + 20, 'fit', 1),
                       ('PanickedLookBack', jf + 20, N + 1, 'loop', 1)])

    cam = make_cam(sc, root, "CAM_04")
    def shot(f):
        if f < 75:      # A. au ras de la chaussee : le camion arrive et freine
            u = smooth((f - 1) / 74); x = tx(f)
            return V(lerp(4.3, 3.8, u), 0.15, 0.35), V(lerp(x * 0.6, x, u), lerp(-0.6, -1.3, u), 1.25), lerp(20, 24, u), lerp(-3, 0, u)
        if f < 124:     # B. trois-quarts arriere : le carton passe par-dessus la haie et tombe dans la benne
            u = smooth((f - 75) / 49); c = carton(f)[0]
            return V(lerp(-6.6, -6.1, u), lerp(-0.3, -0.5, u), 1.25), V(-2.0, -0.2, 1.15).lerp(c, 0.45), 26, 0
        if f < 186:     # C. gros plan : les yeux de Hulo entre les rabats
            u = smooth((f - 124) / 62); c = carton(f)[0] + V(0, 0, 0.22)
            h = c + V(0.20, -0.08, -0.05)
            return c + V(lerp(-1.25, -1.05, u), lerp(0.42, 0.36, u), lerp(0.62, 0.55, u)) + hand(f, 0.005), h, lerp(50, 58, u), -3
        u = smooth((f - 186) / 54)   # D. avec les jouets, sur le muret : le camion s'en va
        return V(lerp(-2.75, -2.62, u), lerp(1.62, 1.66, u), TOP + 0.24), V(0.0, lerp(0.75, 0.85, u), TOP + 0.10), lerp(25, 29, u), 0
    LENS = bake_cam(cam, N, shot, shakes=((F_LAND, 0.05, 5), (66, 0.015, 8)))
    caption(root, cam, N, LENS, "LE CAMION ! HULO EST DEDANS !", 130, 184)
    return sc

# ============================================================== CINE_05 — les grappins
def cine05():
    N = 192; FR = frames(N)
    sc, root = new_scene("CINE_05_Grappins", N, "05", (50, 125, 163))
    MH = V(0.0, -1.2, 0.0)
    dec = sub(root, "05_Decor"); build_street(dec, (98.3, 3.35, -2.6), manhole=(MH.x, MH.y))      # la bouche d'egout du jeu (X 98,3)
    light(dec, "AUBE_Douce", 'AREA', (1.0, 0.62, 0.55), 40, (1.8, 1.2, 2.4), target=(0.2, -1.3, 0), size=2.0)
    ciel_rue(sc, root, "05", (-0.80, 0.45, -0.32), 3.0)
    act = sub(root, "05_Acteurs")
    truck = setup_char(act, "Camion05", "GarbageTruck_RobloxRig_ThrowGarbage.glb", height=CAMION_H, yaw=90, juice=(1.55, 1.3))
    TY = -2.45; REAR = 3.57 * CAMION_H / 3.6
    tx = lambda f: 4.6 + 0.05 * (f - 45)
    bake(truck.ctrl, 'location', FR, [(tx(f), TY, 0) for f in FR])
    build_nla(truck, [('ThrowGarbage', 1, 14, 'hold_start', 1), ('ThrowGarbage', 14, 74, 'fit', 1), ('ThrowGarbage', 74, N + 1, 'hold_end', 1)])

    box, owl, eyes, glow = carton_hulo(act, "C05")
    F_OUT, F_HIT = 40, 56
    P0 = V(tx(F_OUT) - REAR - 0.2, TY, 0.9); P1 = V(0.9, -1.9, 0.0); REST = V(0.66, -1.55, 0.0)
    TUGS = ((124, 0.33), (136, 0.66), (148, 1.0))
    EDGE = MH + V(0.30, -0.10, 0.0)
    F_SINK = 158
    def carton(f):
        if f < F_OUT: return P0 + V(0.05 * (f - F_OUT), 0, 0), (0, 0, 0)
        if f < F_HIT:
            u = (f - F_OUT) / (F_HIT - F_OUT)
            p = P0.lerp(P1, u); p.z = lerp(P0.z, 0, u) + 0.7 * 4 * u * (1 - u)
            return p, (-2 * math.pi * ease_out(u), 0, 0.5 * u)
        if f < 66:
            u = (f - F_HIT) / 10
            p = P1.lerp(REST, ease_out(u)); p.z = 0.14 * 4 * u * (1 - u)
            return p, (0, 0, 0.5 + 0.1 * u)
        if f < TUGS[0][0]:
            return REST.copy(), (0, 0, 0.6)
        frac = 0.0
        for f0, fr in TUGS:
            if f >= f0: frac = lerp(frac, fr, 1.0) if f >= f0 + 7 else lerp(frac, fr, ease_out((f - f0) / 7))
        p = REST.lerp(EDGE, frac)
        jit = 0.04 * math.sin(f * 2.3) if f < F_SINK else 0
        if f < F_SINK: return p, (jit, 0, 0.6 + jit)
        u = (f - F_SINK) / 12
        p = EDGE.lerp(MH, ease_in(u)); p.z = -0.7 * ease_in(u)
        return p, (0.9 * ease_in(u), 0.5 * ease_in(u), 0.6)
    bake(box.ctrl, 'location', FR, [tuple(carton(f)[0]) for f in FR])
    bake(box.ctrl, 'rotation_euler', FR, [carton(f)[1] for f in FR])
    bake(box.ctrl, 'scale', FR, [(0, 0, 0) if f < F_OUT - 1 else (1, 1, 1) for f in FR])   # caché dans le camion
    build_nla(owl, [('CRYING_IN_BOX', 1, F_OUT, 'loop', 1), ('PANIC', F_OUT, 70, 'loop', 1.3),
                    ('CRYING_IN_BOX', 70, 118, 'loop', 1), ('PANIC', 118, N + 1, 'loop', 1.4)])
    ev = lambda f: blink(f, 1.5 if f < 118 else 4.0, peaks=((F_HIT, 7, 8), (122, 9, 10), (148, 9, 8)), period=22)
    for m in eyes: bake_emission(m, FR, [ev(f) for f in FR])
    bake(glow.data, 'energy', FR, [0.15 * ev(f) for f in FR], id_type='LIGHT')
    dust = M_("poussiere", (1.0, 0.92, 0.95), emit=0.6, coat=0)
    burst(act, FR, "FX_Choc05", F_HIT, P1 + V(0, 0, 0.05), dust, n=10, speed=1.0, size=0.05, life=16)

    # plaque d'égout qui saute, puis revient
    cover_m = M_("plaque", (0.22, 0.78, 0.80), rough=0.22, metal=0.8)
    cover = cyl(act, "EGOUT_Plaque", MH_R - 0.03, 0.05, (0, 0, 0), cover_m, seg=40)
    for i in range(5): cube(act, "EGOUT_Rainure", (2 * math.sqrt((MH_R - 0.06) ** 2 - (-0.36 + i * 0.18) ** 2), 0.05, 0.02), (0, -0.36 + i * 0.18, 0.03), cover_m).parent = cover
    SIDE = MH + V(-0.95, 0.55, 0)
    def cov(f):
        base = MH + V(0, 0, 0.025)
        if f < 78: return base, (0, 0, 0)
        if f < 84: return base + V(0, 0, 0.02 * abs(math.sin(f * 3))), (0.03 * math.sin(f * 4), 0, 0)
        if f < 98:
            u = (f - 84) / 14
            p = base.lerp(SIDE + V(0, 0, 0.025), ease_out(u)); p.z += 0.45 * 4 * u * (1 - u)
            return p, (1.4 * math.sin(math.pi * u), 0, 2.0 * u)
        if f < 174: return SIDE + V(0, 0, 0.025), (0, 0, 2.0)
        if f < 184:
            u = (f - 174) / 10
            return (SIDE + V(0, 0, 0.025)).lerp(base, ease_in(u)), (0, 0, lerp(2.0, 0.2, u))
        t = f - 184
        return base + V(0, 0, 0.03 * math.exp(-t / 2) * abs(math.sin(t * 1.5))), (0, 0, 0.2)
    bake(cover, 'location', FR, [tuple(cov(f)[0]) for f in FR])
    bake(cover, 'rotation_euler', FR, [cov(f)[1] for f in FR])
    burst(act, FR, "FX_Plaque05", 98, SIDE + V(0, 0, 0.03), dust, n=8, speed=0.8, size=0.04, life=14)
    spark = mat("CINE_Etincelle", (1.0, 0.85, 0.30), emit=8.0, coat=0)
    burst(act, FR, "FX_Claque05", 184, MH + V(0, 0, 0.06), spark, n=14, speed=1.6, size=0.018, life=12)

    # yeux des rats dans le noir
    eye_m = mat("CINE_YeuxRats", (1.0, 0.25, 0.70), emit=10.0, coat=0)
    for i, (dx, dy) in enumerate(((-0.2, 0.1), (0.05, 0.22), (-0.05, -0.2))):
        for s in (-1, 1):
            o = sphere(act, f"FX_YeuxRat_{i}", 0.014, (0, 0, -50), eye_m, seg=10)
            def fn(f, dx=dx, dy=dy, s=s, i=i):
                if not (86 + i <= f <= 97): return None
                k = 1 if (f + i) % 7 else 0.2
                return (MH + V(dx + 0.025 * s, dy, 0.02), k, 1.0)
            bake_fx(o, FR, fn)

    # les rats et leurs grappins
    rat_pos = [MH + V(-0.34, 0.12, 0), MH + V(-0.28, -0.26, 0), MH + V(-0.10, 0.36, 0)]
    hook_off = [V(-0.18, 0.1, 0.36), V(-0.05, -0.2, 0.36), V(0.15, 0.18, 0.36)]
    hook_m = mat("CINE_Corde", (1.0, 0.40, 0.70), rough=0.5, emit=0.5, coat=0)
    for i, rp in enumerate(rat_pos):
        rat = setup_char(act, f"Rat05_{i}", "GenericBikerRat.glb", height=0.22, juice=(1.6, 1.15))
        d = REST - rp; yaw = math.atan2(d.y, d.x) + math.pi / 2
        up0 = 92 + 3 * i
        def rz(f, up0=up0):
            if f < up0: return -0.32
            if f < up0 + 8: return lerp(-0.32, -0.04, back_out((f - up0) / 8))
            if f < F_SINK + 2: return -0.04
            return lerp(-0.04, -0.4, ease_in((f - F_SINK - 2) / 8))
        bake(rat.ctrl, 'location', FR, [(rp.x, rp.y, rz(f)) for f in FR])
        bake(rat.ctrl, 'rotation_euler', FR, [(0, 0, yaw) for f in FR])
        build_nla(rat, [('Idle', 1, up0, 'loop', 1), ('Jump', up0, up0 + 10, 'fit', 1), ('Idle', up0 + 10, 104, 'loop', 1),
                        ('Grapple', 104, 142, 'fit', 1), ('LosingBalance', 142, F_SINK, 'loop', 1.3),
                        ('Falling', F_SINK, N + 1, 'loop', 1)])
        hk = setup_char(act, f"Grappin05_{i}", "GenericBikerRat_GrappleHook.glb", height=0.075)
        handp = lambda f, rp=rp, rz=rz: V(rp.x, rp.y, rz(f) + 0.2)
        ft = 112 + 2 * i
        def hp(f, ft=ft, i=i, handp=handp):
            tgt = carton(f)[0] + hook_off[i]
            if f < ft: return handp(f)
            if f < ft + 8:
                u = (f - ft) / 8; p = handp(f).lerp(tgt, u); p.z += 0.35 * 4 * u * (1 - u); return p
            return tgt
        def hfn(f, ft=ft, hp=hp, handp=handp):
            if f < ft or f > F_SINK + 14: return None
            p = hp(f)
            dv = (p - handp(f)); dv = dv if dv.length > 1e-4 else V(1, 0, 0)
            rot = V(dv.x, dv.y, -0.6).to_track_quat('-Z', 'Y').to_euler() if f < ft + 8 else (0.25, 0, 0)
            return (p, 1.0, 1.0, rot)
        bake_fx(hk.ctrl, FR, hfn)
        # corde : cylindre étiré entre la main et le grappin
        rope = cyl(act, f"FX_Corde05_{i}", 0.006, 1.0, (0, 0, 0), hook_m, seg=8)
        for v in rope.data.vertices: v.co.z += 0.5
        prev = Euler((0, 0, 0)); L, R, S = [], [], []
        for f in FR:
            if ft <= f <= F_SINK + 14:
                a, b = handp(f), hp(f) + V(0, 0, 0.06); dv = b - a
                e = dv.to_track_quat('Z', 'Y').to_euler('XYZ', prev); prev = e
                L.append(tuple(a)); R.append(tuple(e)); S.append((1, 1, max(dv.length, 0.001)))
            else:
                L.append((0, 0, -50)); R.append(tuple(prev)); S.append((0, 0, 0))
        bake(rope, 'location', FR, L); bake(rope, 'rotation_euler', FR, R); bake(rope, 'scale', FR, S)

    cam = make_cam(sc, root, "CAM_05")
    def shot(f):
        if f < 60:      # A. au ras de la route : le camion jette ses déchets, le carton vole vers nous
            u = smooth((f - 1) / 59); c = carton(f)[0]
            tgt = V(tx(f) - REAR, TY, 0.9).lerp(c + V(0, 0, 0.2), smooth((f - 36) / 22))
            return V(-2.4, 0.05, 0.26), tgt, lerp(20, 24, u), 2
        if f < 104:     # B. la plaque saute, des yeux brillent dans le trou
            u = smooth((f - 60) / 44)
            return V(lerp(1.75, 1.5, u), lerp(0.5, 0.35, u), lerp(0.62, 0.55, u)), V(0.15, -1.35, 0.08), lerp(26, 30, u), 0
        if f < 160:     # C. les rats lancent les grappins et tirent le carton
            u = smooth((f - 104) / 56); c = carton(f)[0]
            tgt = (c.lerp(MH, 0.5)) + V(0, 0, 0.15)
            return V(lerp(1.35, 1.1, u), lerp(-0.2, -0.35, u), 0.36) + hand(f, 0.006, 1.5), tgt, 24, -4
        u = smooth((f - 160) / 32)   # D. plongée : le carton disparaît, la plaque claque
        return V(0.45, lerp(-0.35, -0.5, u), lerp(2.0, 1.75, u)), MH + V(0.05, 0, 0), 28, 0
    LENS = bake_cam(cam, N, shot, shakes=((F_HIT, 0.03, 5), (86, 0.01, 4), (122, 0.02, 5), (124, 0.015, 4),
                                           (136, 0.015, 4), (148, 0.02, 4), (184, 0.06, 4)))
    caption(root, cam, N, LENS, "HULO !", 126, 158, size=0.075)
    return sc

# ============================================================== CINE_06 — le Rat King
def cine06():
    N = 240; FR = frames(N)
    sc, root = new_scene("CINE_06_RatKing", N, "06", (58, 95, 205))
    sc.world = sewer_world("CINE_Egout_06")
    dec = sub(root, "06_Repaire"); neon_m, neon_t = build_repaire(dec)
    bake_emission(neon_t, FR, [8.0 * (0.25 if (f in (37, 38, 39, 131, 133, 190)) else 1.0) for f in FR])
    act = sub(root, "06_Acteurs")
    king = setup_char(act, "RatKing06", "RatKing.glb", height=0.40, juice=(1.45, 1.15))
    KP = V(0, 2.1, H_EST)
    bake(king.ctrl, 'location', FR, [tuple(KP)] * N)
    F_HIT, F_SMASH = 110, 140
    F_IMP = F_SMASH + 13
    build_nla(king, [('Idle', 1, F_HIT, 'loop', 1), ('Hit', F_HIT, F_HIT + 14, 'fit', 1), ('Idle', F_HIT + 14, F_SMASH, 'loop', 1),
                     ('BatSmash', F_SMASH, F_SMASH + 26, 'fit', 1), ('Idle', F_SMASH + 26, N + 1, 'loop', 0.8, 6)])
    # sa couronne (elle roulera au K.O.) : posee sur la tete a l'image 1, puis elle suit la tete
    if bpy.context.window: bpy.context.window.scene = sc
    sc.frame_set(1); bpy.context.view_layer.update(); tete = next(o for o in king.objs if o.name.split(".")[0] == "Head")
    bb = [tete.matrix_world @ Vector(c) for c in tete.bound_box]; cour = couronne(act, "COURONNE_06"); cour.parent = tete; cour.matrix_parent_inverse = tete.matrix_world.inverted()
    cour.matrix_basis = Matrix.Translation(((min(v.x for v in bb) + max(v.x for v in bb)) / 2, (min(v.y for v in bb) + max(v.y for v in bb)) / 2, max(v.z for v in bb) - 0.028))
    print("COURONNE 06", [round(v, 2) for v in cour.matrix_basis.translation])
    spark = mat("CINE_Etincelle06", (1.0, 0.85, 0.30), emit=8.0, coat=0)
    burst(act, FR, "FX_Batte06", F_IMP, KP + V(0.05, -0.32, 0.02), spark, n=16, speed=1.3, size=0.014, life=12)

    box, owl, eyes, glow = carton_hulo(act, "C06")
    C0, C1 = V(-3.6, -0.3, 0), V(-0.05, 0.7, 0)
    cpos = lambda f: C0.lerp(C1, ease_out((f - 1) / 66)) if f < 67 else C1.copy()
    def crot(f):
        if f < 67: return (0, 0, 0.03 * math.sin(f * 0.9))
        t = f - F_IMP
        return (0, 0, 0.05 * math.exp(-t / 4) * math.sin(t * 2)) if t > 0 else (0, 0, 0)
    bake(box.ctrl, 'location', FR, [tuple(cpos(f)) for f in FR])
    bake(box.ctrl, 'rotation_euler', FR, [crot(f) for f in FR])
    build_nla(owl, [('CRYING_IN_BOX', 1, F_IMP, 'loop', 1), ('PANIC', F_IMP, F_IMP + 30, 'loop', 1.2),
                    ('CRYING_IN_BOX', F_IMP + 30, N + 1, 'loop', 1)])
    ev = lambda f: blink(f, 0.8 if f < 70 else 3.0, peaks=((84, 10, 14), (F_IMP, 9, 10)), period=28)
    for m in eyes: bake_emission(m, FR, [ev(f) for f in FR])
    bake(glow.data, 'energy', FR, [0.15 * ev(f) for f in FR], id_type='LIGHT')

    # deux rats poussent le carton jusqu'au trône
    for i, dy in enumerate((-0.2, 0.22)):
        rat = setup_char(act, f"Rat06_{i}", "GenericBikerRat.glb", height=0.22, yaw=90, juice=(1.6, 1.15))
        def rp(f, dy=dy, i=i):
            c = cpos(f)
            if f < 74: return (c.x - 0.5, c.y + dy, 0)
            u = ease_out((f - 74) / 16)
            return (c.x - 0.5 - 0.12 * u, c.y + dy + (0.35 if dy > 0 else -0.35) * u, 0)
        bake(rat.ctrl, 'location', FR, [rp(f) for f in FR])
        bake(rat.ctrl, 'rotation_euler', FR, [(0, 0, math.radians(lerp(0, 35 if dy > 0 else -35, smooth((f - 74) / 14)))) for f in FR])
        build_nla(rat, [('NormalRun', 1, 66, 'loop', 0.7), ('Idle', 66, F_IMP, 'loop', 1),
                        ('LosingBalance', F_IMP, F_IMP + 24, 'loop', 1.2), ('PanickedLookBack', F_IMP + 24, N + 1, 'loop', 1)])

    cam = make_cam(sc, root, "CAM_06")
    owl_head = lambda f: cpos(f) + V(0, -2.5 * owl.scale, 0.12 + 1.5 * owl.scale)
    def shot(f):
        if f < 64:      # A. plan large du repaire, travelling avant : on amène le carton au roi
            u = smooth((f - 1) / 63)
            c = cpos(f)
            k = smooth((f - 16) / 44)       # la camera suit le carton, puis monte sur le Rat King : c'est sa presentation
            return V(lerp(-1.5, -0.42, u), lerp(-1.9, 0.62, u), lerp(0.55, 1.02, u)), V(lerp(c.x * 0.75, 0.0, k), lerp(0.9, 2.1, k), lerp(0.45, 1.25, k)), lerp(24, 33, u), 0
        if f < 112:     # B. gros plan sur le hibou, vu du trône : ses yeux s'allument
            u = smooth((f - 64) / 48); h = owl_head(f)
            return h + V(lerp(0.22, 0.16, u), lerp(0.75, 0.55, u), lerp(0.32, 0.24, u)) + hand(f, 0.003, 2), h, 32, 3
        if f < 170:     # C. contre-plongée sur le Rat King : il reconnaît Hulo, coup de batte
            u = smooth((f - 112) / 58)
            return V(lerp(0.55, 0.38, u), lerp(0.95, 1.15, u), lerp(0.86, 0.92, u)), V(0, 2.1, lerp(1.27, 1.31, u)), lerp(28, 34, u), -4
        u = smooth((f - 170) / 70)   # D. par-dessus l'épaule du roi, le carton en bas
        return V(lerp(-0.42, -0.36, u), lerp(2.78, 2.7, u), lerp(1.72, 1.66, u)), V(lerp(-0.12, -0.16, u), 0.8, lerp(0.36, 0.34, u)), lerp(31, 33, u), 2
    LENS = bake_cam(cam, N, shot, shakes=((F_HIT + 2, 0.01, 4), (F_IMP, 0.045, 5)))
    caption(root, cam, N, LENS, "LE MOUCHARD...", 178, 236, size=0.07)
    return sc

# ============================================================== CINE_06B — flashback : pourquoi « le mouchard »
def cine06b():
    N = 240; FR = frames(N)
    sc, root = new_scene("CINE_06B_Flashback", N, "06b", (40, 100, 185))
    sc.world = world_grad("CINE_Nuit_06b", [(0.0, (0.05, 0.04, 0.14)), (1.0, (0.10, 0.08, 0.30))], 0.8)
    dec = sub(root, "06b_Cuisine")
    inst = bpy.data.objects.new("JEU_CUISINE", None); inst.instance_type = 'COLLECTION'; inst.instance_collection = CUISINE
    dec.objects.link(inst); inst.location = (-35.0, 0, 2.6)          # facade des meubles en y = 1,93 ; sol en z = 0
    light(dec, "NUIT_Lune", 'AREA', (0.42, 0.50, 1.0), 120, (-3.5, -2.6, 2.6), target=(-1, 1.2, 0), size=2.5)
    light(dec, "NUIT_Chaud", 'AREA', (1.0, 0.55, 0.30), 45, (2.6, -1.0, 1.4), target=(0.3, 1.0, 0.1), size=1.0)
    act = sub(root, "06b_Acteurs")
    HOLE = V(-2.55, 1.90, 0.0)          # trou de souris, dans la plinthe des meubles
    dark = M_("trou_souris", (0.008, 0.004, 0.015), rough=1, coat=0); rim = M_("trou_bord", (1.0, 0.72, 0.42), rough=0.6, coat=0)
    for r, y, m in ((0.20, 0.0, rim), (0.17, -0.012, dark)):
        cyl(dec, "TROU_Arche", r, 0.02, (HOLE.x, HOLE.y + y, 0.13), m, rot=(math.pi / 2, 0, 0), seg=32)
        cube(dec, "TROU_Bas", (2 * r, 0.02, 0.13), (HOLE.x, HOLE.y + y, 0.065), m)
    # fromage et miettes
    CH = V(0.55, 1.05, 0.0)
    cheese = M_("fromage", (1.0, 0.74, 0.14), rough=0.3, coat=0.6)
    w = cyl(dec, "FROMAGE", 0.17, 0.12, tuple(CH + V(0, 0, 0.06)), cheese, seg=3, smooth_sh=False); w.scale = (0.75, 1.15, 1); w.rotation_euler.z = 0.9
    trou_f = M_("fromage_trou", (0.80, 0.48, 0.05), rough=0.5, coat=0.2)
    for a, z, r in ((-1.9, 0.075, 0.024), (-1.55, 0.04, 0.016), (-1.2, 0.08, 0.02), (-2.4, 0.045, 0.02)):
        sphere(dec, "FROMAGE_Trou", r, (CH.x + 0.075 * math.cos(a), CH.y + 0.085 * math.sin(a), z), trou_f, seg=14)
    for i in range(16):
        cube(dec, "MIETTE", (0.018, 0.014, 0.012), (CH.x + random.uniform(-0.4, 0.3), CH.y + random.uniform(-0.25, 0.25), 0.006), cheese, rot=(0, 0, random.uniform(0, 3)))

    # Hulo, perche sur un bocal retourne au bord du plan de travail
    OP = V(-0.55, 1.98, 0.90)
    owl = setup_char(act, "Hulo06b", "MechaOwl.glb", height=0.22, yaw=180, recenter=True)
    HOOTS = (84, 102)
    def owl_scale(f):
        for h in HOOTS:
            t = f - h
            if 0 <= t < 16:
                k = math.sin(math.pi * t / 16) * 0.14
                return (1 - k * 0.4, 1 - k * 0.4, 1 + k)
        return (1, 1, 1)
    bake(owl.ctrl, 'location', FR, [tuple(OP)] * N); bake(owl.ctrl, 'scale', FR, [owl_scale(f) for f in FR])
    bake(owl.ctrl, 'rotation_euler', FR, [(0, 0, lerp(-0.5, 0.0, smooth((f - 66) / 10))) for f in FR])
    build_nla(owl, [('IDLE', 1, N + 1, 'loop', 1)])
    eyes = owl_glow(owl, "H06b")
    ev = lambda f: 0.3 if f < 76 else blink(f, 5.0, peaks=((76, 12, 12), (HOOTS[0], 12, 14), (HOOTS[1], 12, 14)), period=0)
    for m in eyes: bake_emission(m, FR, [ev(f) for f in FR])
    lo = light(act, "HULO_Veilleuse", 'POINT', (1.0, 0.75, 0.30), 0, tuple(OP + V(0, -0.25, 0.14)), size=0.05, cutoff=5)
    bake(lo.data, 'energy', FR, [0.35 * ev(f) for f in FR], id_type='LIGHT')
    ring_m = mat("CINE_Hululement06b", (1.0, 0.80, 0.25), emit=1.6, coat=0, alpha_obj=True)
    rings(act, FR, "FX_Hulule06b", [h + d for h in HOOTS for d in (2, 7, 12)], lambda f: OP + V(0, -0.05, 0.15), ring_m, r1=0.34)

    # les rats : ils grignotent, puis fuient vers leur trou
    RUN = 140
    for i, (dx, dy, lag) in enumerate(((-0.24, 0.10, 0), (-0.10, -0.24, 5), (0.20, -0.20, 11))):
        rat = setup_char(act, f"Rat06b_{i}", "GenericBikerRat.glb", height=0.22, juice=(2.2, 1.2))
        home = CH + V(dx, dy, 0); st = V(-3.3 - 0.35 * i, 0.55 + 0.25 * i, 0); f_in = 48 + 5 * i; f0 = RUN + lag; f1 = f0 + 58
        mid = V(-1.9, 0.75 + 0.18 * (i - 1), 0)
        def rp(f, home=home, st=st, f_in=f_in, f0=f0, f1=f1, mid=mid):
            if f < f_in: return st.lerp(home, (f - 1) / (f_in - 1))
            if f < f0: return home.copy()
            u = (f - f0) / (f1 - f0)
            if u < 0.75: return home.lerp(mid, u / 0.75)
            return mid.lerp(HOLE + V(0, 0.25, 0), min(1.0, (u - 0.75) / 0.25))
        prev = [math.pi / 2]; R = []
        for f in FR:          # regarde vers ou il va (le rat regarde vers -Y au repos)
            d = rp(min(f + 1, N)) - rp(f)
            if d.length > 0.003: a = math.atan2(d.y, d.x) + math.pi / 2
            elif f < f0: c_ = CH - home; a = math.atan2(c_.y, c_.x) + math.pi / 2
            else: a = prev[0]
            while a - prev[0] > math.pi: a -= 2 * math.pi
            while a - prev[0] < -math.pi: a += 2 * math.pi
            prev[0] = lerp(prev[0], a, 0.35); R.append((0, 0, prev[0]))
        bake(rat.ctrl, 'location', FR, [tuple(rp(f)) for f in FR]); bake(rat.ctrl, 'rotation_euler', FR, R)
        bake(rat.ctrl, 'scale', FR, [(1, 1, 1) if f < f1 else (0, 0, 0) for f in FR])
        build_nla(rat, [('NormalRun', 1, f_in, 'loop', 0.8), ('Idle', f_in, 104, 'loop', 1.3), ('PanickedLookBack', 104, f0, 'loop', 1),
                        ('NormalRun', f0, N + 1, 'loop', 1.5)])

    # Ginger : tapie dans l'ombre, elle dresse la tete, puis charge
    cat = setup_char(act, "Ginger06b", "Ginger.glb", scale=0.16, yaw=180, juice=(1.15, 1.1))
    G0 = V(2.1, 0.75, 0); G1 = V(-2.15, 1.15, 0); CHG = 146; POU = 196; END = 212
    def gp(f):
        if f < CHG: return G0.copy()
        if f < POU: return G0.lerp(V(-1.2, 0.85, 0), ((f - CHG) / (POU - CHG)) ** 1.1)
        u = clamp01((f - POU) / (END - POU)); p = V(-1.2, 0.85, 0).lerp(G1, ease_out(u)); p.z = 0.12 * 4 * u * (1 - u); return p
    bake(cat.ctrl, 'location', FR, [tuple(gp(f)) for f in FR])
    # yaw 0 = vers la camera (-Y) ; -90 deg = vers -X
    bake(cat.ctrl, 'rotation_euler', FR, [(0, 0, math.radians(lerp(lerp(-55, -90, smooth((f - 138) / 8)), -130, smooth((f - POU) / 12)))) for f in FR])
    build_nla(cat, [('Idle', 1, 112, 'loop', 1), ('LookAround', 112, 138, 'loop', 2.2), ('Sneak', 138, CHG, 'loop', 1.5), ('Sprint', CHG, POU, 'loop', 1),
                    ('PounceAttack', POU, END, 'fit', 1), ('ScratchAttack', END, N + 1, 'loop', 1)])
    dust = M_("poussiere", (1.0, 0.92, 0.95), emit=0.6, coat=0)
    burst(act, FR, "FX_Poussiere06b", END - 2, HOLE + V(0, -0.15, 0.05), dust, n=12, speed=1.0, size=0.04, life=18)

    cam = make_cam(sc, root, "CAM_06B")
    def shot(f):
        if f < 68:      # A. au ras du damier : les rats viennent chercher des miettes
            u = smooth((f - 1) / 67)
            return V(lerp(0.85, 1.15, u), lerp(-0.45, -0.10, u), lerp(0.28, 0.24, u)), V(lerp(-0.9, 0.38, u), 1.0, lerp(0.22, 0.13, u)), lerp(24, 30, u), 0
        if f < 118:     # B. Hulo les voit : ses yeux s'allument, il hulule
            u = smooth((f - 68) / 50)
            return OP + V(lerp(0.45, 0.28, u), lerp(-1.05, -0.80, u), lerp(-0.06, 0.02, u)) + hand(f, 0.002), OP + V(0.02, 0, 0.13), 34, 2
        if f < 146:     # C. Ginger dresse la tete
            u = smooth((f - 118) / 28); g = gp(f)
            return g + V(lerp(-1.15, -0.95, u), lerp(-0.75, -0.62, u), 0.22), g + V(-0.05, 0, 0.27), 32, -4
        if f < 200:     # D. la chasse, face camera : les rats fuient, Ginger derriere
            u = smooth((f - 146) / 54)
            return V(lerp(-2.2, -3.2, u), lerp(0.45, 0.35, u), 0.16) + hand(f, 0.008, 2), V(lerp(0.6, -1.0, u), 0.95, 0.20), 29, 3
        u = smooth((f - 200) / 40)   # E. le dernier rat disparait dans le trou, Ginger griffe le meuble
        return V(lerp(-3.5, -3.35, u), lerp(0.05, 0.2, u), lerp(0.42, 0.38, u)), V(-2.35, 1.5, 0.20), 28, 0
    LENS = bake_cam(cam, N, shot, shakes=((CHG, 0.012, 6), (END - 2, 0.05, 5), (END + 14, 0.02, 4)))
    caption(root, cam, N, LENS, "AUTREFOIS, DANS LA MAISON...", 10, 62, size=0.055)
    caption(root, cam, N, LENS, "IL PRÉVENAIT GINGER !", 150, 198, size=0.07)
    def fade(f):        # flash blanc d'entree et de sortie : c'est un souvenir
        if f <= 12: return 1 - (f - 1) / 11
        if f >= 230: return (f - 230) / 10
        return 0.0
    fade_plane(root, cam, N, fade)
    return sc

# ============================================================== CINE_10 — épilogue
def cine10():
    N = 240; FR = frames(N)
    sc, root = new_scene("CINE_10_Epilogue", N, "10", (40, 115, 215))
    dec = sub(root, "10_Repaire"); build_repaire(dec, epilogue=True)
    act = sub(root, "10_Acteurs")
    # --- le repaire : Hulo hulule sur le trône, le Rat King K.O. se relève
    king = setup_char(act, "RatKing10", "RatKing.glb", height=0.40, yaw=180, juice=(1.45, 1.15))
    KP = V(0.35, 0.95, 0)
    bake(king.ctrl, 'location', FR, [tuple(KP)] * N)
    F_RISE = 104
    build_nla(king, [('KO', 1, F_RISE, 'hold_end', 1), ('Idle', F_RISE, N + 1, 'loop', 0.7, 24)])
    owl = setup_char(act, "Hulo10", "MechaOwl.glb", height=0.20, yaw=180, recenter=True)
    OP = V(0, 1.95, H_EST)
    HOOTS = (24, 100)
    def owl_scale(f):
        s = (1, 1, 1)
        for h in HOOTS:
            t = f - h
            if 0 <= t < 18:
                k = math.sin(math.pi * t / 18) * (0.14 if t < 9 else 0.1)
                s = (1 - k * 0.4, 1 - k * 0.4, 1 + k)
        return s
    bake(owl.ctrl, 'location', FR, [tuple(OP)] * N)
    bake(owl.ctrl, 'scale', FR, [owl_scale(f) for f in FR])
    build_nla(owl, [('IDLE', 1, N + 1, 'loop', 1)])
    eyes = owl_glow(owl, "H10")
    ev = lambda f: blink(f, 2.5, peaks=((HOOTS[0], 12, 30), (HOOTS[1], 12, 30)), period=40)
    for m in eyes: bake_emission(m, FR, [ev(f) for f in FR])
    ring_m = mat("CINE_Hululement", (1.0, 0.85, 0.35), emit=5.0, coat=0, alpha_obj=True)
    head = lambda f: OP + V(0, -0.04, 0.15)
    rings(act, FR, "FX_Hulule10", [HOOTS[0] + d for d in (2, 8, 14)] + [HOOTS[1] + d for d in (2, 8, 14)], head, ring_m)
    cour = couronne(act, "COURONNE_10"); cour.location = (0.35 - 0.20, 0.95 + 0.62 - 0.95 - 0.0, 0.008)      # la ou elle s'arrete a la fin du K.O.
    box = setup_char(act, "Carton10", "MovingBox.glb", height=0.38, yaw=-25)
    bake(box.ctrl, 'location', FR, [(-1.05, 0.95, 0)] * N)
    build_nla(box, [('EXIT_BOX', 1, N + 1, 'hold_end', 1)])

    for nom, fic, h, yw, pos, rz in (("Cosmo", "Cosmo.glb", 0.16, 0, (-0.15, 1.10, 0), 0.70), ("Duck", "DuckBot.glb", 0.16, 180, (-0.31, 1.05, 0), 0.55), ("Banane", "BananaAgent.glb", 0.17, 180, (-0.47, 1.00, 0), 0.85)):
        j = setup_char(act, nom + "Repaire10", fic, height=h, yaw=yw)      # memes places qu'a la fin du K.O. du roi
        bake(j.ctrl, 'location', FR, [pos] * N); bake(j.ctrl, 'rotation_euler', FR, [(0, 0, rz)] * N); build_nla(j, [('Idle', 1, N + 1, 'loop', 1)])

    # --- plan C : un rat regarde la maison à travers une grille (décor à part, X = 40)
    g = sub(root, "10_Grille")
    GX = 40.0
    wall = EG("EG_Brique_Sale")
    cube(g, "TUN_Sol", (6, 6, 0.2), (GX, 0, -0.1), EG("EG_Beton_Mouille"))
    cube(g, "TUN_MurG", (2.4, 0.4, 4.0), (GX - 1.8, 2.4, 2.0), wall)
    cube(g, "TUN_MurD", (2.4, 0.4, 4.0), (GX + 1.8, 2.4, 2.0), wall)
    cube(g, "TUN_MurBas", (1.2, 0.4, 0.7), (GX, 2.4, 0.35), wall)
    cube(g, "TUN_MurHaut", (1.2, 0.4, 2.4), (GX, 2.4, 2.8), wall)
    for x in (GX - 3.0, GX + 3.0): cube(g, "TUN_Cote", (0.4, 6, 4), (x, 0, 2), wall)
    cube(g, "TUN_Plafond", (6, 6, 0.3), (GX, 0, 4.1), wall)
    bar = M_("barreau")
    for i in range(8): cyl(g, "TUN_Barreau", 0.028, 0.95, (GX - 0.49 + i * 0.14, 2.3, 1.15), bar, seg=10)
    for z in (0.75, 1.55): cyl(g, "TUN_Traverse", 0.028, 1.1, (GX, 2.3, z), bar, rot=(0, math.pi / 2, 0), seg=10)
    cube(g, "TUN_Caisse", (0.5, 0.42, 0.6), (GX, 1.85, 0.3), M_("caisse", (1.0, 0.55, 0.35), rough=0.5, coat=0.2), bevel=0.03)
    build_street(g, (88.4, -2.6, -2.46), en=(GX, 2.75, 0.66), leger=True)      # dehors : la vraie rue du jeu
    light(g, "TUN_Ambiance", 'AREA', (0.25, 0.85, 0.85), 30, (GX + 0.5, -1.0, 2.5), target=(GX, 1.8, 0.6), size=2)
    rat = setup_char(g, "RatGrille10", "GenericBikerRat.glb", height=0.22, yaw=180, juice=(1.6, 1.15))
    bake(rat.ctrl, 'location', FR, [(GX, 1.9, 0.6)] * N)
    build_nla(rat, [('Idle', 1, N + 1, 'loop', 0.6)])
    ciel_rue(sc, root, "10", (0.15, -0.90, -0.33), 4.5, color=(1.0, 0.62, 0.42))

    # --- plan D : le podium (X = 80), transition vers l'écran de victoire du jeu
    p = sub(root, "10_Podium")
    PX = 80.0
    build_street(p, (86.2, 2.2, -2.6), en=(PX, 0.5, 0))      # podium dans la rue, a la sortie des egouts, au lever du jour
    steps = [((PX, 0.5), 0.20, (1.0, 0.78, 0.18), "1"), ((PX - 0.27, 0.5), 0.13, (1.0, 0.45, 0.66), "2"),
             ((PX + 0.27, 0.5), 0.085, (0.25, 0.88, 0.85), "3")]
    white = M_("blanc", (1.0, 1.0, 1.0), rough=0.3)
    for (x, y), h, c, num in steps:
        cube(p, "POD_Marche" + num, (0.265, 0.26, h), (x, y, h / 2), M_("pod" + num, c, rough=0.2, coat=0.8), bevel=0.012)
        text(p, "POD_Num" + num, num, 0.065, (x, y - 0.133, h * 0.5), white, rot=(math.pi / 2, 0, 0), extrude=0.003)
    light(p, "POD_Cle", 'AREA', (1.0, 0.88, 0.85), 60, (PX - 0.6, -2.4, 2.0), target=(PX, 0.5, 0.4), size=2.0)
    light(p, "POD_Contre", 'AREA', (1.0, 0.45, 0.75), 50, (PX + 1.5, 2.0, 1.6), target=(PX, 0.5, 0.4), size=2.0)
    owl2 = setup_char(p, "HuloPodium10", "MechaOwl.glb", height=0.20, yaw=180, recenter=True)
    bake(owl2.ctrl, 'location', FR, [(PX, 0.5, 0.20 + 0.04 * abs(math.sin(f * 0.26))) for f in FR])
    build_nla(owl2, [('IDLE', 1, N + 1, 'loop', 1.3)])
    e2 = owl_glow(owl2, "H10P")
    for m in e2: bake_emission(m, FR, [blink(f, 3.0, period=36) for f in FR])
    cos = setup_char(p, "CosmoPodium10", "Cosmo.glb", height=0.16, yaw=0)
    bake(cos.ctrl, 'location', FR, [(PX - 0.27, 0.5, 0.13)] * N)
    build_nla(cos, [('Gangnam', 1, N + 1, 'loop', 1)])
    duck = setup_char(p, "DuckPodium10", "DuckBot.glb", height=0.16, yaw=180)
    bake(duck.ctrl, 'location', FR, [(PX + 0.27, 0.5, 0.085)] * N)
    build_nla(duck, [('SixSeven', 1, N + 1, 'loop', 1)])
    ban = setup_char(p, "BananaPodium10", "BananaAgent.glb", height=0.17, yaw=180)
    bake(ban.ctrl, 'location', FR, [(PX - 0.50, 0.42, 0.06 * abs(math.sin(math.pi * (f % 12) / 12))) for f in FR])
    bake(ban.ctrl, 'rotation_euler', FR, [(0, 0, math.radians(360 * smooth((f % 24) / 12)) if (f // 24) % 2 else 0) for f in FR])
    build_nla(ban, [('Jump', 1, N + 1, 'loop', 1.2)])
    conf_m = [mat(f"CINE_Confetti{i}", c, rough=0.3, emit=0.6, coat=0) for i, c in enumerate(
        ((1.0, 0.35, 0.6), (0.3, 0.95, 0.85), (1.0, 0.85, 0.2), (0.6, 0.45, 1.0), (1.0, 0.55, 0.25)))]
    for i in range(46):
        o = cube(p, f"FX_Confetti_{i}", (0.03, 0.018, 0.002), (0, 0, -50), conf_m[i % 5])
        x0, y0 = PX + random.uniform(-1.2, 1.2), random.uniform(-0.4, 1.2)
        t0 = random.uniform(150, 200); sp = random.uniform(0.018, 0.03); ph = random.uniform(0, 6)
        def fn(f, x0=x0, y0=y0, t0=t0, sp=sp, ph=ph):
            if f < 188: return None
            z = 1.8 - sp * (f - t0)
            if z < 0.01: z = 0.01
            return (V(x0 + 0.08 * math.sin(f * 0.15 + ph), y0, z), 1.0, 1.0, (f * 0.2 + ph, f * 0.13, ph))
        bake_fx(o, FR, fn)

    cam = make_cam(sc, root, "CAM_10")
    def shot(f):
        if f < 72:      # A. derrière le roi K.O. : Hulo hulule sur le trône
            u = smooth((f - 1) / 71)
            return V(lerp(0.95, 0.8, u), lerp(-0.45, -0.2, u), 0.22), V(lerp(0.15, 0.08, u), 1.9, lerp(0.72, 0.78, u)), lerp(27, 32, u), -2
        if f < 140:     # B. profil du roi : il se relève, lève la tête vers Hulo et comprend
            u = smooth((f - 72) / 68); r = smooth((f - F_RISE) / 28)
            return V(lerp(1.15, 1.05, u), lerp(0.55, 0.62, u), lerp(0.2, 0.26, u)), V(lerp(0.3, 0.15, r), lerp(0.95, 1.45, r), lerp(0.12, 0.5, r)), 28, 0
        if f < 190:     # C. un rat regarde la maison à travers la grille, à l'aube
            u = smooth((f - 140) / 50)
            return V(GX + lerp(0.26, 0.18, u), lerp(1.05, 1.25, u), lerp(0.86, 0.9, u)), V(GX - 0.02, 3.5, 1.08), lerp(26, 30, u), 0
        u = smooth((f - 190) / 50)   # D. podium : les jouets dansent avec Hulo
        return V(PX + lerp(0.10, -0.04, u), lerp(-0.25, -0.66, u), lerp(0.24, 0.33, u)), V(PX + lerp(0, -0.05, u), 0.5, lerp(0.25, 0.22, u)), 32, lerp(3, 0, u)
    LENS = bake_cam(cam, N, shot, shakes=((HOOTS[0], 0.006, 8),))
    caption(root, cam, N, LENS, "IL PRÉVENAIT AUSSI LES RATS...", 106, 138, size=0.05)
    caption(root, cam, N, LENS, "HULO EST SAUVÉ !", 202, 238, size=0.075)
    def fade(f):
        if 186 <= f <= 190: return (f - 186) / 4
        if 190 < f <= 200: return 1 - (f - 190) / 10
        if f >= 228: return (f - 228) / 12
        return 0.0
    fade_plane(root, cam, N, fade)
    return sc

# ============================================================== construction et sauvegarde
# essais rapides : « scenes=06,10 » apres le nom du fichier ne construit que ces cinematiques (vers un fichier temporaire)
for _code, _fn in (("04", cine04), ("05", cine05), ("06", cine06), ("06b", cine06b), ("10", cine10)):
    if not _sel or _code in _sel: _fn()
for sc in SCENES:
    sc.frame_set(1)
out = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.path.join(BL, "cinematiques", "lore_cinematiques.blend")
if not os.path.isabs(out): out = os.path.join(REPO, out)
os.makedirs(os.path.dirname(out), exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=out, relative_remap=False)
# docs/cinematiques/textes.json est tenu a la main depuis le 02/01/2027 (dialogues) : il n'est plus reecrit ici
print("SAVED", out, [s.name for s in SCENES])
