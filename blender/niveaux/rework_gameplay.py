# -*- coding: utf-8 -*-
"""Rework : dalles de gameplay des pieces du rez-de-chaussee, generees depuis rework_layout.py (memes donnees
que les coupes 2D verifiees). Rejouable (etiquette rw_gp_<piece>). Collections *_40_GAMEPLAY non rendues."""
import bpy, math

F, LANE, LW = -2.60, 2.15, 0.22
DATA = {}
exec(open(r"C:\Users\eis95\Desktop\WSA501D\blender\niveaux\rework_layout.py", encoding="utf-8").read().split(
    "if __name__ ==")[0], DATA)
CIBLES = [("CI", DATA["COULOIR"], "CI_40_GAMEPLAY", "CI_50_MECANISMES"),
          ("N3", DATA["CUISINE"], "N3_40_GAMEPLAY", "N3_50_MECANISMES"),
          ("SAL", DATA["SALON"], "SAL_40_GAMEPLAY", "SAL_50_MECANISMES")]

def mat(name, col, s=1.0):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (*col, 1)
        b.inputs["Emission Color"].default_value = (*col, 1)
        b.inputs["Emission Strength"].default_value = s
        m.diffuse_color = (*col, 1)
    return m
MAT = {"plat": mat("RW_GP_Plateforme", (0.1, 0.9, 0.4)), "instable": mat("RW_GP_Instable", (1.0, 0.5, 0.0), 2),
       "lanceur": mat("RW_GP_Mecanisme", (0.9, 0.1, 1.0), 3), "levier": mat("RW_GP_Mecanisme", (0.9, 0.1, 1.0), 3),
       "piege": mat("RW_GP_Piege", (0.2, 0.7, 1.0), 2), "danger": mat("RW_GP_Danger", (1.0, 0.1, 0.05), 3),
       "sol": mat("RW_GP_Sol", (0.3, 0.6, 0.3), 0.5), "bloc": mat("RW_GP_Bloquant", (1.0, 0.05, 0.05)),
       "plafond": mat("RW_GP_Bloquant", (1.0, 0.05, 0.05)), "porte": mat("RW_GP_Bloquant", (1.0, 0.05, 0.05)),
       "obstacle": mat("RW_GP_Obstacle", (1.0, 0.55, 0.1), 2), "grappin": mat("RW_GP_Grappin", (1, 0.75, 0.1), 3),
       "cle": mat("RW_GP_Cle", (0.35, 1.0, 0.45), 3), "clic": mat("RW_GP_Echelle_Clic", (0.9, 0.05, 0.05), 0.5)}

def slab(name, x0, x1, h0, h1, m, col, tag, **props):
    me = bpy.data.meshes.new(name)
    y0, y1 = LANE - LW / 2, LANE + LW / 2
    v = [(x0, y0, F + h0), (x1, y0, F + h0), (x1, y1, F + h0), (x0, y1, F + h0),
         (x0, y0, F + h1), (x1, y0, F + h1), (x1, y1, F + h1), (x0, y1, F + h1)]
    me.from_pydata(v, [], [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)])
    me.materials.append(m)
    ob = bpy.data.objects.new(name, me)
    bpy.data.collections[col].objects.link(ob)
    ob["rw"] = tag
    for k, val in props.items():
        ob[k] = val
    return ob

def marker(name, x, h, m, col, tag, r=0.035, **props):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=6, radius=r, location=(x, LANE, F + h))
    ob = bpy.context.active_object
    ob.name = name
    for c in list(ob.users_collection):
        c.objects.unlink(ob)
    bpy.data.collections[col].objects.link(ob)
    ob.data.materials.append(m)
    ob["rw"] = tag
    ob.hide_render = True
    for k, val in props.items():
        ob[k] = val
    return ob

def palier(h):
    return "SOL" if h < 0.15 else "INTERMEDIAIRE" if h < 0.5 else "ELEVE" if h <= 1.0 else "SUPERIEUR"

for (cle, piece, cgp, cmeca) in CIBLES:
    tag = "rw_gp_" + cle
    for o in [o for o in bpy.data.objects if o.get("rw") == tag]:
        bpy.data.objects.remove(o, do_unlink=True)
    for o in [o for o in bpy.data.collections[cgp].objects]:          # anciennes dalles eventuelles
        bpy.data.objects.remove(o, do_unlink=True)
    for i, p in enumerate(piece["plateformes"]):
        slab("%s_GP_P%02d_%s" % (cle, i + 1, p["nom"].replace(" ", "_")[:28]), p["x0"], p["x1"], p["h"] - 0.005,
             p["h"] + 0.005, MAT[p["sorte"]], cgp, tag, hauteur_m=round(p["h"], 3), role=p["sorte"], nom=p["nom"],
             palier=palier(p["h"]))
    for i, b in enumerate(piece["blocs"]):
        if b["sorte"] in ("plafond", "porte", "obstacle"):
            slab("%s_GP_B%02d_%s" % (cle, i + 1, (b["nom"] or b["sorte"]).replace(" ", "_")[:24]), b["x0"], b["x1"],
                 b["h0"], b["h1"], MAT[b["sorte"]], cgp, tag, role=b["sorte"])
    for (n, x, h) in piece["grappins"]:
        marker("%s_GP_%s" % (cle, n.split(" ")[0]), x, h, MAT["grappin"], cgp, tag, role="grappin", nom=n, portee_m=0.62)
    for (n, x, h) in piece["leviers"]:
        marker("%s_MECA_Levier_%s" % (cle, n.split(" ")[0]), x, h, MAT["levier"], cmeca, tag, role="levier", nom=n)
    for (n, x, h) in piece["cles"]:
        marker("%s_MECA_%s" % (cle, n.split(" ")[0]), x, h, MAT["cle"], cmeca, tag, role="cle secrete", nom=n)
    for (n, a, b2, h) in piece["dangers"]:
        slab("%s_GP_Danger_%s" % (cle, n.replace(" ", "_")[:20]), a, b2, h - 0.01, h + 0.01, MAT["danger"], cgp, tag,
             role="danger", nom=n)
    chemin = list(piece["chemins"].values())[0][1]
    marker("%s_MECA_Depart" % cle, chemin[0][0], chemin[0][1] + 0.08, MAT["levier"], cmeca, tag, r=0.05, role="depart")
    marker("%s_MECA_Arrivee" % cle, chemin[-1][0], chemin[-1][1] + 0.08, MAT["levier"], cmeca, tag, r=0.05,
           role="arrivee")
    for k, (x, h, mv) in enumerate(chemin[::6]):
        slab("%s_GP_Echelle_Clic_%02d" % (cle, k), x - 0.03, x + 0.03, h, h + 0.15, MAT["clic"], cgp, tag)
    bpy.data.collections[cgp].hide_render = True
    print(cle, ":", sum(1 for o in bpy.data.objects if o.get("rw") == tag), "objets de gameplay")
