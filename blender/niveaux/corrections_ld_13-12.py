# -*- coding: utf-8 -*-
"""Corrections de level design du 13/12/2026 (retours de test de Rafael, docs/niveaux/REWORK-MAISON.md).
À lancer UNE fois dans la map de Rahman (derniereversionpourraf.blend), dans Blender (onglet Scripting > Exécuter),
ou en ligne de commande :  blender -b derniereversionpourraf.blend -P corrections_ld_13-12.py -- --save
Le script est rejouable : chaque correction vérifie d'abord si elle est déjà faite.
Les collisions du rez-de-chaussée viennent de rework_layout.py (déjà corrigé) : ici, seulement le décor
et les dalles GP de la chambre et du couloir de l'étage.
"""
import bpy, sys
from mathutils import Vector

log = []

def obj(n):
    return bpy.data.objects.get(n)

def mw(o):
    # matrix_basis : une collection exclue du calque de vue (calque gameplay) garde un matrix_world périmé
    return o.matrix_basis.copy() if o.parent is None else o.parent.matrix_world @ o.matrix_basis

def world_bounds(o):
    m = mw(o); ws = [m @ v.co for v in o.data.vertices]
    return [min(w[i] for w in ws) for i in range(3)], [max(w[i] for w in ws) for i in range(3)]

def remap_axis(o, axis, a0, a1, b0, b1):
    """Étire les sommets (coordonnées monde) de [a0, a1] vers [b0, b1] le long d'un axe."""
    m = mw(o); inv = m.inverted()
    for v in o.data.vertices:
        w = m @ v.co
        w[axis] = b0 + (w[axis] - a0) * (b1 - b0) / (a1 - a0)
        v.co = inv @ w
    o.data.update()

def set_range(n, axis, b0, b1):
    o = obj(n)
    if not o: log.append(f"  ! {n} introuvable"); return
    mn, mx = world_bounds(o)
    if abs(mn[axis] - b0) < 0.005 and abs(mx[axis] - b1) < 0.005: log.append(f"  = {n} déjà fait"); return
    remap_axis(o, axis, mn[axis], mx[axis], b0, b1)
    log.append(f"  ok {n} : {'XYZ'[axis]} {mn[axis]:.2f}..{mx[axis]:.2f} -> {b0:.2f}..{b1:.2f}")

# 1. couloir inférieur : la cimaise démarre à X 19,00 (on se cognait dessous en montant depuis la lampe G1)
log.append("1. cimaise")
set_range("CI_Cimaise_Haute", 0, 19.00, 27.40)
set_range("CI_Cimaise_Haute_Consoles", 0, 19.20, 27.22)

# 2. cuisine : tablettes du mur du frigo supprimées
log.append("2. tablettes du frigo")
gone = [o for o in bpy.data.objects if o.name.startswith("N3_Mur_Tablette_T")]
for o in gone: bpy.data.objects.remove(o, do_unlink=True)
log.append(f"  ok {len(gone)} objets supprimés" if gone else "  = déjà fait")

# 3. cuisine : crochet mural au-dessus de la poêle (point de grappin G3 de rework_layout.py : X 36,40, h 2,55 -> Z -0,05)
log.append("3. crochet au-dessus de la poêle")
if obj("N3_Crochet_G3_Poele"):
    log.append("  = déjà fait")
else:
    col = obj("N3_Poele_G2").users_collection[0]
    gold = bpy.data.materials.get("LD_Grappin_Or") or bpy.data.materials.get("M_Or")
    bpy.ops.mesh.primitive_torus_add(major_radius=0.035, minor_radius=0.008, location=(36.40, 2.42, -0.05), rotation=(1.5708, 0, 0))
    hook = bpy.context.active_object; hook.name = "N3_Crochet_G3_Poele"
    bpy.ops.mesh.primitive_cylinder_add(radius=0.006, depth=0.06, location=(36.40, 2.45, -0.01), rotation=(1.5708, 0, 0))
    tige = bpy.context.active_object; tige.name = "N3_Crochet_G3_Poele_Tige"
    for o in (hook, tige):
        for c in list(o.users_collection): c.objects.unlink(o)
        col.objects.link(o)
        if gold: o.data.materials.append(gold)
    log.append(f"  ok ajouté dans {col.name}")

# 4. chambre : la pile de briques 1 avance de +0,10 pour toucher la pile 2
log.append("4. briques")
b = obj("BRIQUE_B1_Rouge")
if b and abs(b.location.x - 0.83) < 0.005:
    log.append("  = déjà fait")
elif b:
    moved = [o for o in bpy.data.objects if o.name.startswith("BRIQUE_B1_Rouge") or o.name == "GP_P03_Brique_B1"]
    for o in moved: o.location.x += 0.10
    log.append(f"  ok {len(moved)} objets avancés")

# 5. couloir de l'étage : tabouret plus haut (assise 0,49) et plus large (X 8,68-9,00) pour monter sur la commode (0,76)
log.append("5. tabouret")
a = obj("N2_Tabouret_Assise")
if a and world_bounds(a)[1][2] > 0.45:
    log.append("  = déjà fait")
elif a:
    a.location.z += 0.14; bpy.context.view_layer.update(); set_range("N2_Tabouret_Assise", 0, 8.68, 9.00)
    gp = obj("N2_GP_P04_Tabouret"); gp.location.z += 0.14; bpy.context.view_layer.update(); set_range("N2_GP_P04_Tabouret", 0, 8.68, 9.00)
    for o in bpy.data.objects:
        if o.name.startswith("N2_Tabouret_Pied"):
            mn, mx = world_bounds(o); remap_axis(o, 2, mn[2], mx[2], 0.0, 0.46)
    log.append("  ok assise 0,49, pieds 0,46")

# 6. plaques chaudes : rien à faire dans le décor (le danger est dans rework_layout.py, limité aux deux rangées de plaques)

print("\n".join(["CORRECTIONS LD 13/12"] + log))
if "--save" in sys.argv:
    bpy.ops.wm.save_mainfile()
    print("sauvé :", bpy.data.filepath)
