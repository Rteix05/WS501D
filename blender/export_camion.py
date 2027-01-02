"""Camion poubelle de Rafael (blender/GarbageTruck_RobloxRig.glb, rig TruckRig + Rolling / ThrowGarbage) -> Unity (29/12/2026).
Meme chaine que le rat (export_ratking.py) : un FBX par animation, unity/.../Proto25D/Boss/GarbageTruck/GarbageTruck@<Clip>.fbx,
maillage dans Rolling seulement (source du modele et de l'avatar). Proto25DBossBuilder.Prepare en fait un Animator Generic.
Lancer : blender -b --factory-startup --python blender/export_camion.py"""
import os
import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "GarbageTruck_RobloxRig.glb")
OUT = os.path.normpath(os.path.join(HERE, "..", "unity", "anatidae-toolkit", "Assets", "Proto25D", "Boss", "GarbageTruck"))
os.makedirs(OUT, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=SRC)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
ad = arm.animation_data or arm.animation_data_create()
for tr in list(ad.nla_tracks):
    ad.nla_tracks.remove(tr)
for o in bpy.data.objects:
    if o.type != "ARMATURE" and o.animation_data:
        o.animation_data_clear()

scn = bpy.context.scene
scn.render.fps = 24                      # comme a l import glTF (les cles sont posees a 24 i/s)
for a in list(bpy.data.actions):
    ad.action = a
    if hasattr(ad, "action_slot") and ad.action_slot is None and len(a.slots):
        ad.action_slot = a.slots[0]
    f0, f1 = a.frame_range
    scn.frame_start, scn.frame_end = int(f0), max(int(f0) + 1, int(round(f1)))
    for o in bpy.data.objects:
        o.select_set(True)
    path = os.path.join(OUT, f"GarbageTruck@{a.name}.fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True,
                             object_types={"ARMATURE", "MESH"} if a.name == "Rolling" else {"ARMATURE"},
                             add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=False,
                             bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
                             bake_anim_simplify_factor=0.0, colors_type="SRGB", use_armature_deform_only=False)
    print("clip", a.name, scn.frame_start, scn.frame_end)
print("OK ->", OUT)
