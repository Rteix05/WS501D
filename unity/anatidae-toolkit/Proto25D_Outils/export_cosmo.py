"""Cosmo.glb -> un FBX par animation (Cosmo@<Clip>.fbx), pour Unity.
Lancer : blender -b --python export_cosmo.py -- <dossier de sortie>
Puis dans Unity : Anatidae > Proto 2,5D > 7. Animator de Cosmo (Blend Trees)."""
import bpy, os, sys, json, mathutils
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = argv[0] if argv else os.path.join(ROOT, "unity", "anatidae-toolkit", "Assets", "Proto25D", "Personnage")
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(ROOT, "blender", "Cosmo.glb"))
sc = bpy.context.scene
objs = list(bpy.data.objects)
names = sorted({s.name for o in objs if o.animation_data for t in o.animation_data.nla_tracks for s in t.strips})
info = {"clips": {}}
# hauteur au repos (Idle, image 1)
mins = [9e9]*3; maxs = [-9e9]*3
for o in objs:
    if o.type == 'MESH' and not o.name.endswith("_Outline"):
        for c in o.bound_box:
            w = o.matrix_world @ mathutils.Vector(c)
            for i in range(3): mins[i] = min(mins[i], w[i]); maxs[i] = max(maxs[i], w[i])
info["bounds_min"] = mins; info["bounds_max"] = maxs
for anim in names:
    f0, f1 = 1e9, -1e9
    for o in objs:
        ad = o.animation_data
        if not ad: continue
        for t in ad.nla_tracks: t.mute = True
        ad.action = None
        for t in ad.nla_tracks:
            for s in t.strips:
                if s.name == anim:
                    ad.action = s.action
                    try: ad.action_slot = s.action_slot
                    except Exception: pass
                    f0 = min(f0, s.frame_start); f1 = max(f1, s.frame_end)
    sc.frame_start, sc.frame_end = int(f0), int(f1)
    info["clips"][anim] = {"frames": [int(f0), int(f1)], "fps": sc.render.fps}
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, f"Cosmo@{anim}.fbx"), use_selection=True,
        object_types={'MESH', 'EMPTY'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
        axis_forward='-Z', axis_up='Y', use_mesh_modifiers=True, mesh_smooth_type='FACE',
        bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
        add_leaf_bones=False, path_mode='COPY', embed_textures=True)
    print("EXPORT", anim, f0, f1)
json.dump(info, open(os.path.join(OUT, "cosmo_info.json"), "w"), indent=1)
print("FINI", names)
