"""Un GLB animé -> un FBX par animation (<Préfixe>@<Clip>.fbx), pour Unity (Generic). 11/12/2026.
Marche pour les modèles à pièces animées (Cosmo, aspirateur) comme pour les modèles à squelette (Ginger, pot de whey).

Lancer (Blender en arrière-plan, pas la session partagée) :
  blender -b --factory-startup --python export_glb_clips.py -- <fichier.glb> <Préfixe> <dossier de sortie>
Puis dans Unity : Anatidae > Proto 2,5D > 8. Boss (aspirateur, Ginger).
"""
import bpy, os, sys, json, mathutils

argv = sys.argv[sys.argv.index("--") + 1:]
GLB, PREFIX, OUT = argv[0], argv[1], argv[2]
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=GLB)
sc = bpy.context.scene
objs = list(bpy.data.objects)
names = sorted({s.name for o in objs if o.animation_data for t in o.animation_data.nla_tracks for s in t.strips})

# encombrement au repos (sert à mettre le modèle à l'échelle dans Unity)
mins = [9e9] * 3; maxs = [-9e9] * 3
dg = bpy.context.evaluated_depsgraph_get()
for o in objs:
    if o.type == 'MESH' and not o.name.endswith("_Outline"):
        oe = o.evaluated_get(dg)
        for c in oe.bound_box:
            w = o.matrix_world @ mathutils.Vector(c)
            for i in range(3): mins[i] = min(mins[i], w[i]); maxs[i] = max(maxs[i], w[i])
info = {"clips": {}, "bounds_min": mins, "bounds_max": maxs}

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
    sc.frame_start, sc.frame_end = int(f0), int(max(f1, f0 + 1))
    info["clips"][anim] = {"frames": [int(f0), int(f1)], "fps": sc.render.fps}
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, f"{PREFIX}@{anim}.fbx"), use_selection=True,
        object_types={'MESH', 'EMPTY', 'ARMATURE'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
        axis_forward='-Z', axis_up='Y', use_mesh_modifiers=True, mesh_smooth_type='FACE',
        use_armature_deform_only=False, add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',
        bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
        path_mode='COPY', embed_textures=True)
    print("EXPORT", anim, f0, f1)
json.dump(info, open(os.path.join(OUT, f"{PREFIX}_info.json"), "w"), indent=1)
print("FINI", PREFIX, names, "taille", [round(maxs[i] - mins[i], 3) for i in range(3)])
