# -*- coding: utf-8 -*-
"""Export des pièces de la maison vers le proto 2,5D Unity (Assets/Proto25D/Map/).
TOUJOURS sur une COPIE de la session partagée (jamais la session elle-même) :
    blender -b <copie>.blend -P export_unity_proto25d.py -- <dossier_sortie> [Nom1 Nom2 ...]
(29/12/2026) Noms facultatifs après le dossier : n'exporte que ces pièces (ex. RT_Route EG_Egouts pour le chapitre 2).
Pour chaque pièce : <Nom>.fbx (décor + calque gameplay + repères REF_O/X/Y/Z) et <Nom>_info.json
(couloir de jeu, départ, étendue en X, lumières, matériaux émissifs) — format lu par Proto25DBuilder.
"""
import bpy, json, math, os, sys
from mathutils import Vector

OUT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.path.dirname(bpy.data.filepath)
ONLY = set(sys.argv[sys.argv.index("--") + 2:]) if "--" in sys.argv else set()
os.makedirs(OUT, exist_ok=True)
SKIP_SUB = ("90_CAMERAS", "60_LD_ANNOTATIONS",       # caméras et annotations de level design : pas dans le jeu
            "BLENDER_ONLY")                          # effets procéduraux Blender (feu de cheminée…) : à refaire en particules Unity

# nom Unity, collection, couloir de jeu (Y Blender), départ (x, y, z), étendue en X
LEVELS = [
    ("N1_Chambre",     "N1_CHAMBRE",     0.38, None,               (0.0, 7.8)),
    ("N2_Couloir",     "N2_COULOIR",     2.15, (6.36, 2.15, 0.06), (6.3, 17.5)),
    ("CI_CouloirInf",  "CI_COULOIR_INF", 2.15, "CI_MECA_Depart",   (12.3, 29.0)),
    ("N3_Cuisine",     "N3_CUISINE",     2.15, "N3_MECA_Depart",   (29.0, 43.5)),
    ("SAL_Salon",      "SAL_SALON",      2.15, "SAL_MECA_Depart",  (43.5, 59.5)),
    # jardin (04/12/2026) : pas de repère de départ dans build_jardin.py -> départ par défaut (x0 + 0,3 ; couloir ; z 0)
    ("JD_Jardin",      "JD_JARDIN",      2.15, None,               (59.6, 75.5)),
    # chapitre 2 (29/12/2026) : rue de Mathis (poursuite du camion poubelle) et égouts (build_egouts.py)
    ("RT_Route",       "RT_ROUTE",       2.15, (75.8, 2.15, 0.0),   (75.5, 99.5)),
    ("EG_Egouts",      "EG_EGOUTS",      2.15, (100.0, 2.15, -1.4), (99.5, 232.0)),   # 3 zones (31/12/2026)
]

def collections_of(root):
    out = [root]
    for c in root.children:
        if any(s in c.name for s in SKIP_SUB): continue
        out += collections_of(c)
    return out

def principled(m):
    if not m or not m.use_nodes: return None
    return next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)

# tout visible et sélectionnable (copie : sans conséquence pour la session partagée)
for c in bpy.data.collections: c.hide_viewport = False; c.hide_render = False; c.hide_select = False
def unhide_layer(lc):
    lc.exclude = False; lc.hide_viewport = False
    for ch in lc.children: unhide_layer(ch)
unhide_layer(bpy.context.view_layer.layer_collection)
for o in bpy.data.objects: o.hide_set(False); o.hide_viewport = False; o.hide_select = False

refs_col = bpy.data.collections.new("REF_EXPORT"); bpy.context.scene.collection.children.link(refs_col)
report = []
for name, cname, lane, spawn, bx in LEVELS:
    if ONLY and name not in ONLY: continue
    root = bpy.data.collections.get(cname)
    if not root: report.append(f"{name}: collection {cname} absente"); continue
    objs = {o for c in collections_of(root) for o in c.objects if o.type in ("MESH", "EMPTY", "LIGHT")}
    # repères d'axes (le builder Unity en déduit la conversion Blender -> Unity)
    refs = []
    for rn, p in (("REF_O", (0, 0, 0)), ("REF_X", (1, 0, 0)), ("REF_Y", (0, 1, 0)), ("REF_Z", (0, 0, 1))):
        e = bpy.data.objects.new(rn, None); e.location = p; refs_col.objects.link(e); refs.append(e)
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")
    for o in list(objs) + refs:
        if o.type != "LIGHT": o.select_set(True)
    bpy.context.view_layer.objects.active = refs[0]
    fbx = os.path.join(OUT, name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={"MESH", "EMPTY"},
                             use_mesh_modifiers=True, mesh_smooth_type="FACE", add_leaf_bones=False,
                             bake_anim=False, path_mode="COPY", embed_textures=True,
                             use_custom_props=True)        # rôles du gameplay (role, nom) lus par Unity
    # départ
    if isinstance(spawn, str):
        so = bpy.data.objects.get(spawn); sp = list(so.matrix_world.translation) if so else [bx[0] + 0.3, lane, 0.0]
    elif spawn is None:
        so = bpy.data.objects.get("MECA_Depart_Spawn_Clic"); sp = [so.matrix_world.translation.x, lane, 0.23] if so else [0.3, lane, 0.23]
    else: sp = list(spawn)
    # lumières
    lights = []
    for o in objs:
        if o.type != "LIGHT": continue
        L = o.data; d = (o.matrix_world.to_3x3() @ Vector((0, 0, -1))).normalized()
        size = getattr(L, "size", 0.0) if L.type == "AREA" else getattr(L, "shadow_soft_size", 0.0)
        lights.append(dict(name=o.name, type=L.type, pos=list(o.matrix_world.translation), dir=list(d), color=list(L.color),
                           energy=L.energy, spot=math.degrees(L.spot_size) if L.type == "SPOT" else 0, size=size))
    # matériaux émissifs utilisés par la pièce
    emis, seen = [], set()
    for o in objs:
        if o.type != "MESH": continue
        for slot in o.material_slots:
            m = slot.material
            if not m or m.name in seen: continue
            seen.add(m.name); b = principled(m)
            if not b: continue
            s = b.inputs["Emission Strength"].default_value; c = b.inputs["Emission Color"].default_value
            if s > 0 and max(c[0], c[1], c[2]) > 0.01:
                emis.append(dict(name=m.name, color=[c[0], c[1], c[2]], strength=s))
    info = dict(lane_y=lane, spawn=[round(v, 4) for v in sp], lights=lights, emissive=emis,
                world=[0.012, 0.012, 0.045], bounds_x=list(bx))
    with open(os.path.join(OUT, name + "_info.json"), "w", encoding="utf-8") as f: json.dump(info, f, ensure_ascii=False, indent=1)
    report.append(f"{name}: {len(objs)} objets, {len(lights)} lumières, {len(emis)} émissifs, {os.path.getsize(fbx)//1024} Ko")
    for e in refs: bpy.data.objects.remove(e, do_unlink=True)
print("EXPORT\n" + "\n".join(report))
