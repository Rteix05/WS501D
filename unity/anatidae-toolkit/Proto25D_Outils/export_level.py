"""Export d'un niveau Blender -> FBX + JSON pour le prototype Unity 2,5D (Assets/Proto25D/Map).
Usage :
  blender -b --factory-startup --python export_level.py -- <fichier.blend> <collection_racine> <nom_sortie> <lane_y> <spawn_x> <spawn_z> <x_min> <x_max> [collections_exclues,...]
Exemples :
  ... -- session.blend N1_CHAMBRE N1_Chambre 0.38 0.30 0.23 0.0 7.80 "70_ECHELLE_CLIC,60_LD_ANNOTATIONS,90_CAMERAS"
  ... -- session.blend N2_COULOIR N2_Couloir 2.15 6.36 0.06 6.30 17.50 "N2_90_CAMERAS"
Puis dans Unity : Anatidae > Proto 2,5D > 2. Construire la scène.
"""
import bpy, os, sys, json, math, mathutils
argv = sys.argv[sys.argv.index("--") + 1:]
SRC, ROOT, NAME = argv[0], argv[1], argv[2]
LANE, SX, SZ, XMIN, XMAX = (float(a) for a in argv[3:8])
EXCL = set(argv[8].split(",")) if len(argv) > 8 and argv[8] else set()
OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets", "Proto25D", "Map")
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=SRC)
root = bpy.data.collections[ROOT]
cols = [c for c in [root] + list(root.children_recursive) if c.name not in EXCL]
def walk(lc):
    yield lc
    for ch in lc.children: yield from walk(ch)
for lc in walk(bpy.context.view_layer.layer_collection):
    if lc.collection in cols: lc.exclude = False; lc.hide_viewport = False
for c in cols: c.hide_render = False; c.hide_viewport = False
objs = []
for c in cols:
    for o in c.objects:
        if o.type in {'MESH', 'CURVE', 'FONT', 'EMPTY'} and o not in objs: objs.append(o)
for o in objs:
    try: o.hide_set(False)
    except RuntimeError: pass
    o.hide_viewport = False; o.hide_render = False
dg = bpy.context.evaluated_depsgraph_get()
tmp = bpy.data.collections.new("EXPORT_TMP"); bpy.context.scene.collection.children.link(tmp)
export = []
for o in objs:
    if o.type in {'CURVE', 'FONT'}:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
        n = bpy.data.objects.new(o.name + "_M", me); tmp.objects.link(n); n.matrix_world = o.matrix_world.copy(); export.append(n)
    else:
        export.append(o)
for o in list(export):
    p = o.parent
    while p is not None:
        if p not in export: export.append(p)
        p = p.parent
for nm, p in {"REF_O": (0, 0, 0), "REF_X": (1, 0, 0), "REF_Y": (0, 1, 0), "REF_Z": (0, 0, 1)}.items():
    e = bpy.data.objects.new(nm, None); tmp.objects.link(e); e.location = p; export.append(e)
bpy.ops.object.select_all(action='DESELECT')
for o in export:
    try: o.select_set(True)
    except RuntimeError: pass
bpy.context.view_layer.objects.active = export[0]
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, NAME + ".fbx"), use_selection=True,
    object_types={'MESH', 'EMPTY'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
    axis_forward='-Z', axis_up='Y', use_mesh_modifiers=True, mesh_smooth_type='FACE',
    bake_anim=False, add_leaf_bones=False, path_mode='COPY', embed_textures=True)
lights = []
for c in cols:
    for o in c.objects:
        if o.type == 'LIGHT':
            l = o.data; fwd = o.matrix_world.to_quaternion() @ mathutils.Vector((0, 0, -1))
            lights.append({"name": o.name, "type": l.type, "pos": list(o.matrix_world.translation), "dir": list(fwd),
                           "color": list(l.color), "energy": l.energy,
                           "spot": math.degrees(getattr(l, "spot_size", 0.0)) if l.type == 'SPOT' else 0, "size": getattr(l, "size", 0.1)})
emis = []
for m in bpy.data.materials:
    if not m.use_nodes: continue
    b = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
    if not b: continue
    s = b.inputs["Emission Strength"].default_value
    if s > 0.05:
        c = b.inputs["Emission Color"].default_value
        emis.append({"name": m.name, "color": [c[0], c[1], c[2]], "strength": s})
info = {"lane_y": LANE, "spawn": [SX, LANE, SZ], "lights": lights, "emissive": emis, "world": [0.012, 0.012, 0.045], "bounds_x": [XMIN, XMAX]}
json.dump(info, open(os.path.join(OUT, NAME + "_info.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
print("FINI", NAME, len(export), "objets,", len(lights), "lumières,", len(emis), "émissifs")
