# -*- coding: utf-8 -*-
"""Rework, etape 1 : ranger les collections, puis DEPLACER la cuisine (N3) et le salon (SAL) a leur nouvelle place.

Pas de reconstruction : les meubles existants sont translates (et le plan de travail de la cuisine etire).
On supprime seulement ce qui doit etre refait aux nouvelles dimensions : murs/sols/plafonds (ARCHI),
dalles de gameplay, cameras, reperes, et quelques lumieres liees a l'ancienne architecture.

DRY_RUN = True  -> rapport seulement ; False -> applique (une seule fois : drapeau dans la scene).
"""
import bpy
from mathutils import Vector

DRY_RUN = globals().get("DRY_RUN", True)
scn = bpy.context.scene
rapport = []

# ------------------------------------------------------------------ 0. collections : N3_CUISINE.003 -> N3_CUISINE
def ranger():
    live = None
    for c in scn.collection.children:
        if c.name.startswith("N3_CUISINE"):
            live = c
    vides = [c for c in bpy.data.collections if c.name.startswith("N3_CUISINE") and c != live and not c.all_objects]
    rapport.append("collections : racine vivante = %s ; racines vides a supprimer = %s"
                   % (live.name if live else None, [c.name for c in vides]))
    if DRY_RUN:
        return
    for c in vides:
        bpy.data.collections.remove(c)
    if live and live.name != "N3_CUISINE":
        live.name = "N3_CUISINE"
    for ch in live.children:
        base = ch.name.split(".")[0]
        if ch.name != base and base not in bpy.data.collections:
            ch.name = base

# ------------------------------------------------------------------ 1. cuisine : remappage de X
DY_K = -1.55              # couloir de jeu 3,70 -> 2,15
def fx_cuisine(x):
    if x <= 20.98:
        return x + 12.0
    if x < 21.10:
        return 32.98 + (x - 20.98) * (0.92 / 0.12)      # le plan de travail A s'allonge de 0,8 m
    return x + 12.8

def bbox_x(o):
    xs = [(o.matrix_world @ Vector(v)).x for v in o.bound_box]
    return min(xs), max(xs)

def cols_de(prefixe):
    return [c for c in bpy.data.collections if c.name.split(".")[0].startswith(prefixe)]

def objets(prefixe_col):
    s = set()
    for c in cols_de(prefixe_col):
        for o in c.objects:
            s.add(o)
    return s

A_SUPPRIMER_N3 = ("N3_10_ARCHI", "N3_40_GAMEPLAY", "N3_90_CAMERAS")
GARDE_MECA_N3 = ("N3_MECA_Levier_Cuillere", "N3_MECA_Levier_Anneau", "N3_MECA_Lanceur_GrillePain")
LUM_SUPPR_N3 = ("N3_LUM_Aube_Chatiere", "N3_LUM_Aube_Sol", "N3_LUM_Lune_Fenetre", "N3_LUM_Station_Cyan")

def supprimer(o):
    rapport.append("  suppr. " + o.name)
    if not DRY_RUN:
        bpy.data.objects.remove(o, do_unlink=True)

def deplacer_cuisine():
    n_t = n_e = n_s = 0
    for o in sorted(objets("N3_"), key=lambda o: o.name):
        cname = o.users_collection[0].name.split(".")[0]
        if cname in A_SUPPRIMER_N3 or o.name in LUM_SUPPR_N3 or \
                (cname == "N3_50_MECANISMES" and not o.name.startswith(GARDE_MECA_N3)):
            supprimer(o); n_s += 1
            continue
        if o.parent:
            continue
        x0, x1 = bbox_x(o) if o.type in ("MESH", "CURVE", "FONT") else (o.location.x, o.location.x)
        if x0 >= 23.47:                       # coin du chat (gamelles, chat)
            dx = 18.05
        elif o.type == "MESH" and x0 < 21.10 and x1 > 20.98 and x1 - x0 > 0.5:
            dx = None                         # traverse la zone etiree : remappage des sommets
        else:
            dx = fx_cuisine((x0 + x1) / 2) - (x0 + x1) / 2 if x1 - x0 < 0.5 else fx_cuisine(x0) - x0
        if dx is None:
            n_e += 1
            rapport.append("  etire  " + o.name)
            if not DRY_RUN:
                M = o.matrix_world.copy(); Mi = M.inverted()
                for v in o.data.vertices:
                    w = M @ v.co
                    w.x = fx_cuisine(w.x)
                    v.co = Mi @ w
                o.data.update()
                o.location.y += DY_K
        else:
            n_t += 1
            if not DRY_RUN:
                o.location.x += dx
                o.location.y += DY_K
    rapport.append("cuisine : %d translates, %d etires, %d supprimes" % (n_t, n_e, n_s))

# ------------------------------------------------------------------ 2. salon : deux groupes de translation
GARDE_ARCHI_SAL = ("SAL_Fenetre_Fond_", "SAL_Dehors_")
SUR_ETAGERE = ("SAL_Pothos", "SAL_Etagere_Haute")
LUM_SUPPR_SAL = ("SAL_LUM_Vestibule", "SAL_LUM_Hall_Passage")

def deplacer_salon():
    n_t = n_s = 0
    for o in sorted(objets("SAL_"), key=lambda o: o.name):
        cname = o.users_collection[0].name.split(".")[0]
        if (cname == "SAL_10_ARCHI" and not o.name.startswith(GARDE_ARCHI_SAL)) or cname in (
                "SAL_40_GAMEPLAY", "SAL_50_MECANISMES", "SAL_90_CAMERAS") or o.name in LUM_SUPPR_SAL or \
                o.name == "SAL_Plafonnier":
            supprimer(o); n_s += 1
            continue
        if o.parent:
            continue
        x0, x1 = bbox_x(o) if o.type in ("MESH", "CURVE", "FONT") else (o.location.x, o.location.x)
        droite = x0 >= 10.055 and not o.name.startswith(SUR_ETAGERE)
        if o.type == "LIGHT" and o.name.startswith("SAL_LUM_Aube"):
            droite = False
        n_t += 1
        if not DRY_RUN:
            o.location.x += 44.45 if droite else 41.5
    rapport.append("salon : %d translates, %d supprimes" % (n_t, n_s))

if scn.get("rework_etape1") and not DRY_RUN:
    print("Etape 1 deja appliquee : rien a faire.")
else:
    ranger()
    deplacer_cuisine()
    deplacer_salon()
    if not DRY_RUN:
        scn["rework_etape1"] = True
    print("\n".join(r for r in rapport if not r.startswith("  suppr.")))
    print("suppressions :", ", ".join(r[9:] for r in rapport if r.startswith("  suppr."))[:3000])
