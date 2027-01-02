"""Personnages du chapitre 2 (modeles de Rafael) -> Unity, comme le Rat King (31/12/2026).
Ecrit un FBX par animation : unity/.../Proto25D/Boss/<Nom>/<Nom>@<Clip>.fbx
(Proto25DBossBuilder.Prepare en fait un Animator Generic avec un etat par clip ; le maillage est dans le clip d'avatar).
Deux cas :
  - modele a squelette (RAZOR, Bruiser, Rat King, moto, carton, hibou) : seul le squelette est anime ;
  - modele sans squelette (GenericBikerRat, facon Roblox : chaque piece a sa propre animation) : on garde
    l'animation des objets et chaque FBX contient le maillage (Unity anime les pieces par leur chemin).
Lancer : blender -b --factory-startup --python blender/export_persos_ch2.py -- <fichier.glb> <Nom> <ClipAvatar> [...]
Sans argument : exporte tous les personnages du chapitre 2 (table PERSOS)."""
import os, sys
import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
BOSS = os.path.normpath(os.path.join(HERE, "..", "unity", "anatidae-toolkit", "Assets", "Proto25D", "Boss"))
PERSOS = [
    ("RAZOR_Rigged.glb", "Razor", "Idle"),
    ("Bruiser_skinned.glb", "Bruiser", "Idle"),
    ("GenericBikerRat.glb", "RatSoldat", "Idle"),
    ("RatKing_Motorcycle_Skinned.glb", "RatKingMoto", "SpawnMoto"),
    ("MovingBox.glb", "CartonJouets", "EXIT_BOX"),
    ("MechaOwl.glb", "MechaOwl", "IDLE"),
]

def exporter(src, nom, clip_avatar):
    out = os.path.join(BOSS, nom)
    os.makedirs(out, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.join(HERE, src))
    ico = bpy.data.objects.get("Icosphere")                      # reste sans materiau a l'origine
    if ico and not ico.data.materials:
        bpy.data.objects.remove(ico, do_unlink=True)
    arm = next((o for o in bpy.data.objects if o.type == "ARMATURE"), None)
    scn = bpy.context.scene
    scn.render.fps = 24
    print(nom, "materiaux :", sorted({m.name for m in bpy.data.materials}))
    acts = list(bpy.data.actions)
    if arm:
        ad = arm.animation_data or arm.animation_data_create()
        for tr in list(ad.nla_tracks):
            ad.nla_tracks.remove(tr)
        for o in bpy.data.objects:
            if o is not arm and o.animation_data:
                o.animation_data_clear()
        animes = [(arm, ad)]
    else:                                                        # animation par objet : action a plusieurs « slots »
        animes = [(o, o.animation_data) for o in bpy.data.objects if o.animation_data]
        for o, ad in animes:
            for tr in list(ad.nla_tracks):
                ad.nla_tracks.remove(tr)
    for a in acts:
        for o, ad in animes:
            ad.action = None
            slots = list(getattr(a, "slots", []))
            slot = next((s for s in slots if s.identifier == "OB" + o.name or getattr(s, "name_display", "") == o.name), None)
            if slots and slot is None and o is not arm:
                continue                                         # cette piece ne bouge pas dans ce clip
            ad.action = a
            if hasattr(ad, "action_slot"):
                ad.action_slot = slot or (slots[0] if slots else None)
        f0, f1 = a.frame_range
        scn.frame_start, scn.frame_end = int(f0), max(int(f0) + 1, int(round(f1)))
        for o in bpy.data.objects:
            o.select_set(True)
        avec_maillage = (not arm) or a.name == clip_avatar
        path = os.path.join(out, f"{nom}@{a.name}.fbx")
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True,
                                 object_types={"ARMATURE", "MESH", "EMPTY"} if avec_maillage else {"ARMATURE"},
                                 add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=False,
                                 bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
                                 bake_anim_simplify_factor=0.0, colors_type="SRGB", use_armature_deform_only=False)
        print("clip", nom, a.name, scn.frame_start, scn.frame_end)
    print("OK ->", out, len(acts), "clips")

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
liste = [tuple(args[i:i + 3]) for i in range(0, len(args), 3)] if args else PERSOS
for src, nom, clip in liste:
    exporter(src, nom, clip)
