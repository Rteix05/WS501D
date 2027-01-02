# -*- coding: utf-8 -*-
"""Decor de la vraie rue du jeu (niveau ROUTE de Mathis) pour les cinematiques 4 et 5.

Execute blender/niveaux/build_route.py dans un fichier vide (niveau_route_v1.blend n'est pas ouvert, rien n'est ecrit dans
docs/niveaux/route), retire le camion, les reperes de gameplay et la brume, puis regroupe les 3 400 objets en 3 maillages :
  RUE_Sol_Mobilier   chaussee, trottoirs, lampadaires, abribus, voiture, bacs, cartons...
  RUE_Maisons        maisons, jardinets, haie, muret (repete par la cinematique pour prolonger la rue)
  RUE_Lointain       immeubles, lune, nuages
Lance tout seul par build_cinematiques_lore.py quand le cache manque ou quand build_route.py a change :
  blender -b -P decor_rue.py -- <sortie.blend>"""
import bpy, os, sys
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
HERE = os.path.dirname(os.path.abspath(__file__))
p = os.path.abspath(os.path.join(HERE, "..", "niveaux", "build_route.py"))
src = open(p, encoding="utf-8").read()
fin = src.find("# ================================================================== INFOS pour Unity")
if fin < 0: raise RuntimeError("repere de fin introuvable dans build_route.py")      # la suite ecrirait route_info.json
exec(compile(src[:fin], p, "exec"), {"__file__": p, "__name__": "build_route"})
bpy.context.view_layer.update()
HORS = {"RT_40_GAMEPLAY", "RT_50_MECANISMES", "RT_90_CAMERAS"}
groupes = {"RUE_Sol_Mobilier": [], "RUE_Maisons": [], "RUE_Lointain": []}
dg = bpy.context.evaluated_depsgraph_get()
for o in list(bpy.data.objects):
    if o.type not in ('MESH', 'CURVE', 'FONT') or o.hide_render or any(c.name in HORS for c in o.users_collection): continue
    if any(k in o.name for k in ("Brume", "RT_Ciel", "Faisceau", "Egout_Ouvert", "Plaque_Egout_Decalee")): continue
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
    if not me or not me.vertices: continue
    me.transform(o.matrix_world)
    ys = [v.co.y for v in me.vertices]
    g = "RUE_Lointain" if min(ys) > 14 else ("RUE_Maisons" if min(ys) > 6.1 else "RUE_Sol_Mobilier")
    groupes[g].append(me)
sortie = []
for nom, mes in groupes.items():
    obs = []
    for me in mes:
        ob = bpy.data.objects.new(nom, me); bpy.context.scene.collection.objects.link(ob); obs.append(ob)
    if not obs: continue
    with bpy.context.temp_override(active_object=obs[0], selected_editable_objects=obs, selected_objects=obs):
        bpy.ops.object.join()
    obs[0].name = obs[0].data.name = nom; sortie.append(obs[0])
    print("[decor_rue]", nom, len(mes), "pieces,", len(obs[0].data.polygons), "faces")
lums = [o for o in bpy.data.objects if o.type == 'LIGHT' and not any(k in o.name for k in ("Phare", "Gyro", "Feux"))]
bpy.data.libraries.write(sys.argv[-1], set(sortie) | set(lums), compress=True)
print("[decor_rue] OK", sys.argv[-1])
