# -*- coding: utf-8 -*-
"""Niveau 3 — La cuisine : blockout (v1, 26/11/2026).

A executer dans la session Blender partagee :
    exec(open(r"<depot>/blender/niveaux/build_n3_cuisine.py", encoding="utf-8").read())

Rejouable : supprime puis reconstruit uniquement la collection N3_CUISINE.
Ne touche a aucun objet N1_ / N2_ (l'apercu de cuisine du N2 reste en place :
la cuisine du N3 le prolonge vers la droite, le frigo sert de depart).

Conventions (comme N1/N2) : 1 unite = 1 m, Clic = 0,15 m.
Couloir de jeu 2,5D : Y = LANE (+/- 0,11). Sol de la cuisine : Z = F.
Les hauteurs h des fonctions sont relatives au sol de la cuisine.
"""
import bpy, bmesh, math
from mathutils import Vector, Matrix

F = -2.60          # sol du rez-de-chaussee
LANE = 3.70        # couloir de jeu
LW = 0.20          # epaisseur des dalles de gameplay (en Y)
ROOT = "N3_CUISINE"
SUBS = ["N3_10_ARCHI", "N3_20_MOBILIER", "N3_30_ACCESSOIRES", "N3_40_GAMEPLAY",
        "N3_50_MECANISMES", "N3_80_LUMIERES", "N3_90_CAMERAS"]

# ------------------------------------------------------------------ nettoyage
def purge():
    root = bpy.data.collections.get(ROOT)
    if not root:
        return
    def all_cols(c):
        yield c
        for ch in c.children:
            yield from all_cols(ch)
    cols = list(all_cols(root))
    store = {bpy.types.Mesh: bpy.data.meshes, bpy.types.Curve: bpy.data.curves,
             bpy.types.TextCurve: bpy.data.curves, bpy.types.Camera: bpy.data.cameras}
    for c in cols:
        for o in list(c.objects):
            data = o.data
            bpy.data.objects.remove(o, do_unlink=True)
            if data is not None and data.users == 0:
                if isinstance(data, bpy.types.Light):
                    bpy.data.lights.remove(data)
                else:
                    for t, coll in store.items():
                        if isinstance(data, t):
                            coll.remove(data)
                            break
    for c in reversed(cols):
        bpy.data.collections.remove(c)

purge()
root = bpy.data.collections.new(ROOT)
bpy.context.scene.collection.children.link(root)
C = {}
for s in SUBS:
    c = bpy.data.collections.new(s)
    root.children.link(c)
    C[s[3:]] = c          # "10_ARCHI" -> collection

# ------------------------------------------------------------------ materiaux
def mat(name, color, rough=0.35, metal=0.0, emit=None, strength=0.0, transm=0.0, coat=0.0, alpha=1.0):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    def setin(key, val):
        if key in bsdf.inputs:
            bsdf.inputs[key].default_value = val
    setin("Base Color", (*color, 1.0))
    setin("Roughness", rough)
    setin("Metallic", metal)
    setin("Transmission Weight", transm)
    setin("Coat Weight", coat)
    setin("Alpha", alpha)
    if emit:
        setin("Emission Color", (*emit, 1.0))
        setin("Emission Strength", strength)
    m.diffuse_color = (*color, 1.0)
    if alpha < 1.0 and hasattr(m, "surface_render_method"):
        m.surface_render_method = "BLENDED"
    return m

def checker_mat(name, c1, c2, scale):
    m = mat(name, c1, rough=0.6)
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    for n in [n for n in nt.nodes if n.type in ("TEX_CHECKER", "TEX_COORD")]:
        nt.nodes.remove(n)
    tc = nt.nodes.new("ShaderNodeTexCoord")
    ck = nt.nodes.new("ShaderNodeTexChecker")
    ck.inputs["Scale"].default_value = scale
    ck.inputs["Color1"].default_value = (*c1, 1)
    ck.inputs["Color2"].default_value = (*c2, 1)
    nt.links.new(tc.outputs["Object"], ck.inputs["Vector"])
    nt.links.new(ck.outputs["Color"], bsdf.inputs["Base Color"])
    return m

def reuse(name, fallback):
    return bpy.data.materials.get(name) or fallback

M = dict(
    tile_d = reuse("N2_Cuisine_Carrelage_Damier_Fonce", mat("N3_Carrelage_Fonce", (0.03, 0.16, 0.30), 0.15, coat=0.6)),
    tile_c = reuse("N2_Cuisine_Carrelage_Damier_Clair", mat("N3_Carrelage_Clair", (0.85, 0.78, 0.70), 0.15, coat=0.6)),
    mur    = reuse("N2_Cuisine_Mur_Jaune", mat("N3_Mur_Jaune", (0.85, 0.62, 0.25), 0.7)),
    plafond= reuse("N2_Plafond", mat("N3_Plafond", (0.6, 0.55, 0.6), 0.9)),
    blanc  = mat("N3_Blanc_Laque", (0.85, 0.83, 0.78), 0.25, coat=0.5),
    faience= mat("N3_Faience_Blanche", (0.80, 0.82, 0.84), 0.12, coat=1.0),
    teal   = mat("N3_Meuble_Sarcelle", (0.04, 0.30, 0.32), 0.28, coat=0.7),
    teal_f = mat("N3_Meuble_Sarcelle_Fonce", (0.02, 0.17, 0.19), 0.35),
    plan   = mat("N3_PlanTravail_Bois_Miel", (0.70, 0.33, 0.07), 0.3, coat=0.8),
    laiton = mat("N3_Laiton", (1.0, 0.62, 0.18), 0.2, metal=1.0),
    chrome = mat("N3_Chrome", (0.85, 0.87, 0.9), 0.08, metal=1.0),
    bois   = mat("N3_Bois_Table", (0.36, 0.11, 0.03), 0.35, coat=0.6),
    bois_ch= mat("N3_Bois_Chaise", (0.55, 0.16, 0.04), 0.35, coat=0.6),
    nappe  = checker_mat("N3_Nappe_Vichy", (0.75, 0.02, 0.03), (0.9, 0.88, 0.85), 14.0),
    torchon= checker_mat("N3_Torchon_Vichy", (0.75, 0.02, 0.03), (0.9, 0.88, 0.85), 40.0),
    jaune  = mat("N3_Plastique_Jaune", (1.0, 0.62, 0.0), 0.2, coat=0.8),
    rose   = mat("N3_Plastique_Rose", (1.0, 0.18, 0.45), 0.2, coat=0.8),
    bleu_p = mat("N3_Plastique_Bleu_Ciel", (0.25, 0.65, 1.0), 0.2, coat=0.8),
    bleu   = mat("N3_Gamelle_Bleue", (0.02, 0.15, 0.75), 0.2, coat=0.8),
    rouge  = mat("N3_Rouge_Bonbon", (0.85, 0.02, 0.03), 0.18, coat=1.0),
    noir   = mat("N3_Noir_Brillant", (0.02, 0.02, 0.025), 0.2, coat=0.6),
    inox   = mat("N3_Inox_Brosse", (0.35, 0.37, 0.4), 0.35, metal=1.0),
    verre  = mat("N3_Verre", (0.8, 0.95, 1.0), 0.03, alpha=0.28, coat=1.0),
    croq   = mat("N3_Croquettes", (0.45, 0.20, 0.05), 0.6),
    miette = mat("N3_Miettes_Dorees", (0.95, 0.60, 0.15), 0.5),
    chat   = mat("N3_Chat_Roux", (0.90, 0.30, 0.04), 0.7),
    chat_r = mat("N3_Chat_Rayure", (0.55, 0.12, 0.02), 0.7),
    chat_b = mat("N3_Chat_Blanc", (0.9, 0.85, 0.8), 0.7),
    vert   = mat("N3_Plante_Verte", (0.05, 0.45, 0.08), 0.4),
    terre  = mat("N3_Terre_Cuite", (0.65, 0.20, 0.07), 0.6),
    gris   = mat("N3_Gris_Plastique", (0.25, 0.26, 0.28), 0.4),
    meche  = mat("N3_Serpilliere_Bleue", (0.2, 0.45, 0.9), 0.9),
    ciel   = mat("N3_Ciel_Nuit", (0.01, 0.02, 0.06), 1.0, emit=(0.03, 0.06, 0.25), strength=1.5),
    lune   = mat("N3_Lune", (1, 1, 0.9), 0.5, emit=(1.0, 0.95, 0.8), strength=8.0),
    aube   = mat("N3_Aube_Dehors", (1.0, 0.5, 0.3), 1.0, emit=(1.0, 0.45, 0.28), strength=6.0),
    vitre_a= mat("N3_Vitre_Aube", (1.0, 0.6, 0.4), 0.05, emit=(1.0, 0.55, 0.35), strength=2.5),
    led_ch = mat("N3_LED_Chaude", (1, 0.7, 0.4), 0.5, emit=(1.0, 0.65, 0.35), strength=12.0),
    led_cy = mat("N3_LED_Cyan", (0.2, 0.9, 1), 0.5, emit=(0.15, 0.85, 1.0), strength=10.0),
    rabat  = mat("N3_Chatiere_Rabat_Fume", (0.15, 0.12, 0.1), 0.1, transm=0.6),
    bonbon = [mat("N3_Bonbon_%d" % i, c, 0.15, coat=1.0) for i, c in enumerate(
              [(1, 0.1, 0.4), (0.1, 0.7, 1), (1, 0.8, 0.05), (0.3, 0.9, 0.2), (0.7, 0.2, 1)])],
    # gameplay (reprend les materiaux du N2 s'ils existent)
    gp_p  = reuse("N2_GP_Plateforme", mat("N3_GP_Plateforme", (0.1, 0.9, 0.4), 0.5, emit=(0.1, 0.9, 0.4), strength=1)),
    gp_g  = reuse("N2_GP_Grappin", mat("N3_GP_Grappin", (1, 0.75, 0.1), 0.3, emit=(1, 0.75, 0.1), strength=3)),
    gp_b  = reuse("N2_GP_Bloquant", mat("N3_GP_Bloquant", (1, 0.05, 0.05), 0.5, emit=(1, 0.05, 0.05), strength=1)),
    gp_m  = mat("N3_GP_Mecanisme", (0.9, 0.1, 1.0), 0.4, emit=(0.9, 0.1, 1.0), strength=3),
    gp_k  = mat("N3_GP_Cle_Secrete", (1.0, 0.8, 0.2), 0.2, metal=1.0, emit=(1, 0.7, 0.1), strength=2),
)

# ------------------------------------------------------------------ primitives
def _obj(name, me, col, m, smooth=False):
    if isinstance(m, (list, tuple)):
        for mm in m:
            me.materials.append(mm)
    elif m is not None:
        me.materials.append(m)
    if smooth:
        for p in me.polygons:
            p.use_smooth = True
    ob = bpy.data.objects.new(name, me)
    C[col].objects.link(ob)
    return ob

def bevel(ob, w=0.006, seg=2):
    md = ob.modifiers.new("Bevel", "BEVEL")
    md.width = w
    md.segments = seg
    md.limit_method = "ANGLE"
    return ob

def box(name, x0, x1, y0, y1, h0, h1, m, col, bev=0.0, absz=False):
    """Pave aligne. h0/h1 relatifs au sol (ou absolus si absz)."""
    z0, z1 = (h0, h1) if absz else (F + h0, F + h1)
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=(x1 - x0, y1 - y0, z1 - z0), verts=bm.verts)
    bm.to_mesh(me); bm.free()
    ob = _obj(name, me, col, m)
    ob.location = ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)
    if bev:
        bevel(ob, bev)
    return ob

def boxes(name, lst, m, col, bev=0.0):
    """Plusieurs paves fusionnes en un seul objet (moins d'objets a synchroniser)."""
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    for (x0, x1, y0, y1, h0, h1) in lst:
        r = bmesh.ops.create_cube(bm, size=1.0)
        bmesh.ops.scale(bm, vec=(x1 - x0, y1 - y0, h1 - h0), verts=r["verts"])
        bmesh.ops.translate(bm, vec=((x0 + x1) / 2, (y0 + y1) / 2, F + (h0 + h1) / 2), verts=r["verts"])
    bm.to_mesh(me); bm.free()
    ob = _obj(name, me, col, m)
    if bev:
        bevel(ob, bev)
    return ob

def cyl(name, x, y, h0, h1, r, m, col, r2=None, seg=32, rot=None):
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r,
                          radius2=r if r2 is None else r2, depth=h1 - h0)
    bm.to_mesh(me); bm.free()
    ob = _obj(name, me, col, m, smooth=True)
    ob.location = (x, y, F + (h0 + h1) / 2)
    if rot:
        ob.rotation_euler = rot
    bevel(ob, min(0.004, (h1 - h0) / 4, r / 4), 2)
    return ob

def sphere(name, center_h, radii, m, col, seg=24):
    x, y, h = center_h
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=seg // 2, radius=1.0)
    bmesh.ops.scale(bm, vec=radii, verts=bm.verts)
    bm.to_mesh(me); bm.free()
    ob = _obj(name, me, col, m, smooth=True)
    ob.location = (x, y, F + h)
    return ob

def tube(name, pts_h, r, m, col):
    """Tube (courbe biseautee) passant par des points (x, y, h)."""
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = r
    cu.bevel_resolution = 4
    sp = cu.splines.new("NURBS")
    sp.points.add(len(pts_h) - 1)
    for p, (x, y, h) in zip(sp.points, pts_h):
        p.co = (x, y, F + h, 1)
    sp.use_endpoint_u = True
    sp.order_u = 3
    cu.materials.append(m)
    ob = bpy.data.objects.new(name, cu)
    C[col].objects.link(ob)
    return ob

def gp(name, x0, x1, h, role, palier, col="40_GAMEPLAY", m=None):
    ob = box("N3_GP_" + name, x0, x1, LANE - LW / 2, LANE + LW / 2, h - 0.005, h + 0.005, m or M["gp_p"], col)
    ob["hauteur_m"] = round(h, 3)
    ob["role"] = role
    ob["palier"] = palier
    return ob

def marker(name, x, h, m, col="40_GAMEPLAY", r=0.03, **props):
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=8, radius=r)
    bm.to_mesh(me); bm.free()
    ob = _obj(name, me, col, m, smooth=True)
    ob.location = (x, LANE, F + h)
    for k, v in props.items():
        ob[k] = v
    ob.hide_render = True          # repere de level design, pas de rendu
    return ob

def palier(h):
    return "SOL" if h < 0.15 else "INTERMEDIAIRE" if h < 0.5 else "HAUT" if h <= 0.9 else "SUPERIEUR"

# ================================================================== 10 ARCHI
# Sol en damier : un seul objet, carreaux de 0,25 alignes sur l'apercu du N2
me = bpy.data.meshes.new("N3_Sol_Damier")
bm = bmesh.new()
T, X0, Y0 = 0.25, 15.8, 2.57
cells = [(i, j) for j in range(0, 6) for i in range(8, 37)] + \
        [(i, j) for j in range(-8, 0) for i in range(7, 37)]
for (i, j) in cells:
    x, y = X0 + i * T, Y0 + j * T
    vs = [bm.verts.new((x, y, F)), bm.verts.new((x + T, y, F)),
          bm.verts.new((x + T, y + T, F)), bm.verts.new((x, y + T, F))]
    f = bm.faces.new(vs)
    f.material_index = 0 if (i + j) % 2 == 0 else 1
bm.to_mesh(me); bm.free()
_obj("N3_Sol_Damier", me, "10_ARCHI", [M["tile_d"], M["tile_c"]])

# Mur du fond (Y 4,07-4,15), percé d'une fenêtre au-dessus de l'évier
WX0, WX1, WH0, WH1 = 21.72, 22.42, 1.15, 2.05
boxes("N3_Mur_Fond", [
    (18.00, WX0, 4.07, 4.15, 0, 2.6),
    (WX1, 25.08, 4.07, 4.15, 0, 2.6),
    (WX0, WX1, 4.07, 4.15, 0, WH0),
    (WX0, WX1, 4.07, 4.15, WH1, 2.6)], M["mur"], "10_ARCHI")
# Mur de droite (X 25,00-25,08), percé de la porte du jardin
DY0, DY1, DH = 3.25, 4.05, 2.05
boxes("N3_Mur_Droit", [
    (25.0, 25.08, 0.49, DY0, 0, 2.6),
    (25.0, 25.08, DY1, 4.15, 0, 2.6),
    (25.0, 25.08, DY0, DY1, DH, 2.6)], M["mur"], "10_ARCHI")
box("N3_Mur_Avant", 17.62, 25.08, 0.49, 0.57, 0, 2.6, M["mur"], "10_ARCHI")
box("N3_Mur_Gauche_Raccord", 17.62, 17.70, 0.49, 0.77, 0, 2.6, M["mur"], "10_ARCHI")
boxes("N3_Plafond", [(17.62, 25.08, 0.49, 2.57, 2.6, 2.66),
                     (18.00, 25.08, 2.57, 4.15, 2.6, 2.66)], M["plafond"], "10_ARCHI")
boxes("N3_Plinthes", [(18.00, 20.25, 4.05, 4.07, 0, 0.08),
                      (23.40, 25.00, 4.05, 4.07, 0, 0.08),
                      (24.98, 25.00, 0.57, DY0, 0, 0.08)], M["blanc"], "10_ARCHI")
box("N3_Credence_Faience", 20.25, 23.44, 4.06, 4.07, 0.90, 1.50, M["faience"], "10_ARCHI")

# Fenêtre (nuit, lune) au-dessus de l'évier
boxes("N3_Fenetre_Cadre", [
    (WX0, WX1, 4.04, 4.12, WH0 - 0.02, WH0 + 0.02),
    (WX0, WX1, 4.04, 4.12, WH1 - 0.03, WH1),
    (WX0, WX0 + 0.03, 4.04, 4.12, WH0, WH1),
    (WX1 - 0.03, WX1, 4.04, 4.12, WH0, WH1),
    ((WX0 + WX1) / 2 - 0.015, (WX0 + WX1) / 2 + 0.015, 4.06, 4.10, WH0, WH1),
    (WX0 - 0.03, WX1 + 0.03, 3.98, 4.07, WH0 - 0.03, WH0)], M["blanc"], "10_ARCHI", bev=0.004)
box("N3_Fenetre_Vitre", WX0, WX1, 4.095, 4.10, WH0, WH1, M["verre"], "10_ARCHI")
box("N3_Dehors_Ciel_Nuit", 21.2, 23.0, 4.80, 4.82, 0.6, 2.55, M["ciel"], "10_ARCHI")
cyl("N3_Dehors_Lune", 22.25, 4.78, 1.70, 1.72, 0.09, M["lune"], "10_ARCHI",
    rot=(math.pi / 2, 0, 0)).location = (22.25, 4.78, F + 1.80)

# Porte du jardin, avec fenêtre (aube) et chatière à hauteur de Clic
CY0, CY1, CH0, CH1 = LANE - 0.11, LANE + 0.11, 0.06, 0.28
boxes("N3_Porte_Jardin_Battant", [
    (25.0, 25.05, DY0, DY1, 0, CH0),
    (25.0, 25.05, DY0, CY0, CH0, CH1),
    (25.0, 25.05, CY1, DY1, CH0, CH1),
    (25.0, 25.05, DY0, DY1, CH1, 1.20),
    (25.0, 25.05, DY0, 3.40, 1.20, 1.85),
    (25.0, 25.05, 3.90, DY1, 1.20, 1.85),
    (25.0, 25.05, DY0, DY1, 1.85, DH)], M["blanc"], "10_ARCHI", bev=0.004)
box("N3_Porte_Jardin_Vitre", 25.02, 25.03, 3.40, 3.90, 1.20, 1.85, M["vitre_a"], "10_ARCHI")
boxes("N3_Porte_Jardin_Chambranle", [
    (24.97, 25.0, DY0 - 0.05, DY0, 0, DH + 0.05),
    (24.97, 25.0, DY1, DY1 + 0.02, 0, DH + 0.05),
    (24.97, 25.0, DY0 - 0.05, DY1 + 0.02, DH, DH + 0.05)], M["blanc"], "10_ARCHI", bev=0.003)
sphere("N3_Porte_Jardin_Poignee", (24.97, 3.36, 1.00), (0.02, 0.02, 0.02), M["laiton"], "10_ARCHI")
boxes("N3_Chatiere_Cadre", [
    (24.98, 25.0, CY0 - 0.025, CY1 + 0.025, CH0 - 0.025, CH0),
    (24.98, 25.0, CY0 - 0.025, CY1 + 0.025, CH1, CH1 + 0.025),
    (24.98, 25.0, CY0 - 0.025, CY0, CH0, CH1),
    (24.98, 25.0, CY1, CY1 + 0.025, CH0, CH1)], M["gris"], "10_ARCHI", bev=0.004)
fl = box("N3_Chatiere_Rabat", 25.016, 25.024, CY0 + 0.005, CY1 - 0.005, CH0 + 0.005, CH1, M["rabat"], "10_ARCHI")
hh = (CH1 - CH0 - 0.005) / 2               # origine sur la charniere (en haut)
fl.data.transform(Matrix.Translation((0, 0, -hh)))
fl.location.z += hh
fl.rotation_euler = (0, math.radians(-18), 0)   # entrouvert vers le dehors
box("N3_Chatiere_Lueur_Aube", 25.08, 25.09, CY0, CY1, CH0, CH1, M["aube"], "10_ARCHI")   # repere de sortie
box("N3_Dehors_Aube", 25.70, 25.72, 2.6, 4.7, -0.2, 2.6, M["aube"], "10_ARCHI")

# ================================================================== 20 MOBILIER
# -- Chaise (face caméra : le dossier est derrière le couloir de jeu)
CX0, CX1 = 18.55, 18.97
box("N3_Chaise_Assise", CX0, CX1, 3.40, 3.88, 0.43, 0.46, M["bois_ch"], "20_MOBILIER", bev=0.008)
boxes("N3_Chaise_Pieds", [(x - 0.018, x + 0.018, y - 0.018, y + 0.018, 0, 0.43)
                          for x in (CX0 + 0.02, CX1 - 0.02) for y in (3.42, 3.86)] +
      [(x - 0.018, x + 0.018, 3.845, 3.88, 0.46, 0.92) for x in (CX0 + 0.02, CX1 - 0.02)],
      M["bois_ch"], "20_MOBILIER", bev=0.005)
boxes("N3_Chaise_Dossier", [(CX0, CX1, 3.845, 3.88, 0.84, 0.92)] +
      [(x - 0.012, x + 0.012, 3.85, 3.875, 0.50, 0.84) for x in (18.68, 18.76, 18.84)],
      M["bois_ch"], "20_MOBILIER", bev=0.005)
# barreaux : les traverses avant-arrière coupent le couloir (petits obstacles de la route basse)
boxes("N3_Chaise_Barreaux", [(x - 0.014, x + 0.014, 3.42, 3.86, 0.10, 0.13) for x in (CX0 + 0.02, CX1 - 0.02)] +
      [(CX0 + 0.02, CX1 - 0.02, 3.405, 3.435, 0.16, 0.185)], M["bois_ch"], "20_MOBILIER", bev=0.006)
box("N3_Chaise_Rehausseur", 18.64, 18.90, 3.50, 3.82, 0.46, 0.58, M["bleu_p"], "20_MOBILIER", bev=0.025)
box("N3_Chaise_Rehausseur_Sangle", 18.755, 18.785, 3.49, 3.50, 0.47, 0.57, M["rose"], "20_MOBILIER")

# -- Table (contre le mur, nappe vichy courte pour garder le dessous lisible)
TX0, TX1 = 18.98, 19.85
box("N3_Table_Plateau", TX0, TX1, 3.10, 4.06, 0.72, 0.75, M["bois"], "20_MOBILIER", bev=0.006)
boxes("N3_Table_Pieds", [(x - 0.025, x + 0.025, y - 0.025, y + 0.025, 0, 0.72)
                         for x in (TX0 + 0.04, TX1 - 0.04) for y in (3.14, 4.02)], M["bois"], "20_MOBILIER", bev=0.006)
boxes("N3_Table_Ceinture", [(TX0 + 0.02, TX1 - 0.02, 3.13, 3.15, 0.64, 0.72),
                            (TX0 + 0.02, TX1 - 0.02, 4.01, 4.03, 0.64, 0.72),
                            (TX0 + 0.02, TX0 + 0.04, 3.15, 4.01, 0.64, 0.72),
                            (TX1 - 0.04, TX1 - 0.02, 3.15, 4.01, 0.64, 0.72)], M["bois"], "20_MOBILIER")
boxes("N3_Table_Nappe", [(TX0 - 0.04, TX1 + 0.04, 3.04, 4.07, 0.75, 0.755),
                         (TX0 - 0.04, TX1 + 0.04, 3.04, 3.045, 0.60, 0.755),
                         (TX0 - 0.04, TX0 - 0.035, 3.04, 4.07, 0.60, 0.755),
                         (TX1 + 0.035, TX1 + 0.04, 3.04, 4.07, 0.60, 0.755)], M["nappe"], "20_MOBILIER")

# -- Meubles bas (X 20,25 -> 23,44), corps Y 3,50-4,07, plan à 0,90
K0, K1 = 20.25, 23.44
SX0, SX1 = 21.45, 22.25                   # évier
boxes("N3_Meubles_Bas_Caissons", [(K0, SX0, 3.50, 4.07, 0.10, 0.86),
                                  (SX0, SX1, 3.50, 4.07, 0.10, 0.66),
                                  (SX1, K1 - 0.04, 3.50, 4.07, 0.10, 0.86)], M["teal"], "20_MOBILIER")
box("N3_Meubles_Bas_Socle", K0 + 0.02, K1 - 0.02, 3.56, 4.07, 0, 0.10, M["teal_f"], "20_MOBILIER")
box("N3_Meubles_Bas_Joue_Droite", K1 - 0.04, K1, 3.48, 4.07, 0, 0.86, M["teal"], "20_MOBILIER", bev=0.004)
box("N3_Evier_Bandeau", SX0, SX1, 3.50, 3.55, 0.66, 0.86, M["teal"], "20_MOBILIER")
# portes de façade (côté caméra) avec cadre en relief et boutons laiton
doors = [(K0, 20.85), (20.85, SX0), (SX0, 21.85), (21.85, SX1), (SX1, 22.80)]
fr = []
for (a, b) in doors:
    a2, b2 = a + 0.01, b - 0.01
    fr += [(a2, b2, 3.48, 3.50, 0.12, 0.15), (a2, b2, 3.48, 3.50, 0.81, 0.84),
           (a2, a2 + 0.03, 3.48, 3.50, 0.12, 0.84), (b2 - 0.03, b2, 3.48, 3.50, 0.12, 0.84)]
boxes("N3_Meubles_Bas_Portes", fr, M["teal"], "20_MOBILIER", bev=0.004)
for k, (a, b) in enumerate(doors):
    sphere("N3_Bouton_Porte_%d" % k, ((b - 0.06) if k % 2 == 0 else (a + 0.06), 3.47, 0.76),
           (0.016, 0.016, 0.016), M["laiton"], "20_MOBILIER")
# lave-vaisselle
box("N3_LaveVaisselle_Facade", 22.80, K1 - 0.04, 3.47, 3.50, 0.10, 0.86, M["inox"], "20_MOBILIER", bev=0.004)
box("N3_LaveVaisselle_Bandeau", 22.80, K1 - 0.04, 3.465, 3.47, 0.78, 0.84, M["noir"], "20_MOBILIER")
box("N3_LaveVaisselle_Poignee", 22.90, 23.30, 3.45, 3.465, 0.74, 0.76, M["chrome"], "20_MOBILIER", bev=0.004)
# plan de travail (évidé pour l'évier)
boxes("N3_PlanTravail", [(K0 - 0.04, SX0, 3.44, 4.07, 0.86, 0.90),
                         (SX1, K1 + 0.02, 3.44, 4.07, 0.86, 0.90),
                         (SX0, SX1, 3.44, 3.55, 0.86, 0.90),
                         (SX0, SX1, 4.00, 4.07, 0.86, 0.90)], M["plan"], "20_MOBILIER", bev=0.006)
# évier (cuve inox, fond à 0,70)
boxes("N3_Evier_Cuve", [(SX0, SX1, 3.55, 4.00, 0.66, 0.70),
                        (SX0, SX0 + 0.05, 3.55, 4.00, 0.70, 0.895),
                        (SX1 - 0.05, SX1, 3.55, 4.00, 0.70, 0.895),
                        (SX0, SX1, 3.55, 3.57, 0.70, 0.895),
                        (SX0, SX1, 3.98, 4.00, 0.70, 0.895)], M["chrome"], "20_MOBILIER", bev=0.003)
cyl("N3_Evier_Bonde", 21.85, 3.78, 0.700, 0.705, 0.025, M["noir"], "20_MOBILIER")
cyl("N3_Robinet_Pied", 21.85, 4.02, 0.90, 1.18, 0.018, M["chrome"], "20_MOBILIER")
tube("N3_Robinet_Col", [(21.85, 4.02, 1.17), (21.85, 4.01, 1.27), (21.85, 3.90, 1.28), (21.85, 3.87, 1.20)],
     0.014, M["chrome"], "20_MOBILIER")
box("N3_Robinet_Manette", 21.83, 21.87, 3.98, 4.06, 1.10, 1.12, M["chrome"], "20_MOBILIER", bev=0.004)

# -- Tiroirs en escalier sur la joue gauche des meubles (façades tournées vers -X)
def tiroir(name, x_out, h0, h1, ouvert=True):
    lst = [(x_out, K0, 3.55, 4.00, h0, h0 + 0.015),          # fond
           (x_out, K0, 3.55, 3.565, h0, h1 - 0.02),         # flancs
           (x_out, K0, 3.985, 4.00, h0, h1 - 0.02)]
    ob = boxes(name + "_Caisson", lst, M["blanc"], "20_MOBILIER", bev=0.003)
    fa = box(name + "_Facade", x_out - 0.025, x_out, 3.52, 4.03, h0 - 0.01, h1, M["teal"], "20_MOBILIER", bev=0.006)
    sphere(name + "_Bouton", (x_out - 0.035, 3.775, h1 - 0.06), (0.016, 0.016, 0.016), M["laiton"], "20_MOBILIER")
    return fa
box("N3_Tiroirs_Joue", K0, K0 + 0.02, 3.50, 4.07, 0.0, 0.86, M["teal"], "20_MOBILIER")
tiroir("N3_Tiroir_Bas_Ouvert", 19.89, 0.04, 0.21)
fm = tiroir("N3_Tiroir_Milieu_Ferme", K0, 0.24, 0.45)     # s'ouvre avec la cuillère
tiroir("N3_Tiroir_Haut_Entrouvert", 20.13, 0.48, 0.68)
# fantôme de la position ouverte du tiroir du milieu (repère de level design)
gh = box("N3_GP_Tiroir_Milieu_PositionOuverte", 20.01, K0, 3.52, 4.03, 0.24, 0.45, M["gp_m"], "40_GAMEPLAY")
gh.display_type = "WIRE"
gh["role"] = "tiroir ouvert par le levier-cuillere"

# -- Placards hauts (gauche) + étagère et barre à ustensiles (droite)
UX0, UX1 = 19.95, 21.65
box("N3_Placard_Haut_Caisson", UX0, UX1, 3.75, 4.07, 1.50, 2.25, M["teal"], "20_MOBILIER", bev=0.006)
pf = []
for (a, b) in [(UX0, 20.80), (20.80, UX1)]:
    a2, b2 = a + 0.01, b - 0.01
    pf += [(a2, b2, 3.73, 3.75, 1.52, 1.55), (a2, b2, 3.73, 3.75, 2.20, 2.23),
           (a2, a2 + 0.03, 3.73, 3.75, 1.52, 2.23), (b2 - 0.03, b2, 3.73, 3.75, 1.52, 2.23)]
boxes("N3_Placard_Haut_Portes", pf, M["teal"], "20_MOBILIER", bev=0.004)
box("N3_Placard_Haut_Poignee_G0", 20.74, 20.76, 3.71, 3.73, 1.56, 1.66, M["laiton"], "20_MOBILIER", bev=0.004)
# poignée G1 : anse laiton au coin bas droit, au-dessus de l'évier
tube("N3_Placard_Haut_Poignee_G1", [(21.56, 3.73, 1.535), (21.56, 3.69, 1.52), (21.62, 3.69, 1.52),
                                     (21.62, 3.73, 1.535)], 0.008, M["laiton"], "20_MOBILIER")
box("N3_LED_SousPlacard", UX0 + 0.03, UX1 - 0.03, 3.95, 3.99, 1.49, 1.50, M["led_ch"], "20_MOBILIER")
box("N3_Etagere_Murale", 22.50, 23.60, 3.86, 4.07, 1.80, 1.83, M["plan"], "20_MOBILIER", bev=0.004)
boxes("N3_Etagere_Consoles", [(x, x + 0.02, 4.0, 4.07, 1.72, 1.80) for x in (22.58, 23.50)], M["laiton"], "20_MOBILIER")
box("N3_Barre_Ustensiles", 22.45, 23.15, 4.01, 4.03, 1.555, 1.575, M["chrome"], "20_MOBILIER", bev=0.004)

# ================================================================== 30 ACCESSOIRES
# -- Z1 le damier
box("N3_Station_Aspirateur", 15.92, 16.22, 3.84, 4.06, 0, 0.11, M["noir"], "30_ACCESSOIRES", bev=0.015)
box("N3_Station_LED", 16.00, 16.14, 3.835, 3.84, 0.07, 0.08, M["led_cy"], "30_ACCESSOIRES")
cyl("N3_Gobelet_Retourne", 17.92, LANE, 0, 0.12, 0.06, M["rose"], "30_ACCESSOIRES", r2=0.045)
cyl("N3_Seau_Corps", 18.30, LANE, 0, 0.30, 0.13, M["jaune"], "30_ACCESSOIRES", r2=0.155)
cyl("N3_Seau_Rebord", 18.30, LANE, 0.285, 0.30, 0.16, M["jaune"], "30_ACCESSOIRES")
sphere("N3_Serpilliere_Meche", (18.30, LANE, 0.27), (0.13, 0.13, 0.03), M["meche"], "30_ACCESSOIRES")
tube("N3_Serpilliere_Manche", [(18.33, 3.90, 0.26), (18.22, 3.94, 0.80), (18.10, 3.98, 1.30)], 0.012,
     M["bleu_p"], "30_ACCESSOIRES")
# anse rabattue vers l'avant (hors du couloir, pour ne pas faire plafond au-dessus du seau)
tube("N3_Seau_Anse", [(18.15, LANE, 0.29), (18.18, 3.52, 0.22), (18.42, 3.52, 0.22), (18.45, LANE, 0.29)],
     0.006, M["gris"], "30_ACCESSOIRES")
import random
random.seed(3)
crumbs = [(random.uniform(16.3, 18.1), random.uniform(3.45, 3.98), 0, 0.012) for _ in range(28)]
boxes("N3_Miettes", [(x, x + random.uniform(0.008, 0.016), y, y + random.uniform(0.008, 0.016), 0,
                      random.uniform(0.006, 0.014)) for (x, y, _, _) in crumbs], M["miette"], "30_ACCESSOIRES")
cyl("N3_Bouchon_Bleu", 17.55, 3.45, 0, 0.012, 0.018, M["bleu"], "30_ACCESSOIRES")
cyl("N3_Anneau_Jouet", 18.70, 2.95, 0, 0.03, 0.05, M["jaune"], "30_ACCESSOIRES")

# -- Z2 la table
cyl("N3_Assiette", 19.30, 3.62, 0.755, 0.77, 0.10, M["blanc"], "30_ACCESSOIRES", r2=0.08)
cyl("N3_Bol_Cereales", 19.62, 3.68, 0.755, 0.815, 0.045, M["rouge"], "30_ACCESSOIRES", r2=0.07)
box("N3_Boite_Cereales", 19.40, 19.58, 3.92, 4.00, 0.755, 1.06, M["jaune"], "30_ACCESSOIRES", bev=0.006)
box("N3_Boite_Cereales_Bande", 19.40, 19.58, 3.915, 3.92, 0.85, 0.95, M["rose"], "30_ACCESSOIRES")
cyl("N3_Verre_Lait", 19.76, 3.93, 0.755, 0.88, 0.03, M["blanc"], "30_ACCESSOIRES")
cyl("N3_Saliere", 19.15, 3.96, 0.755, 0.83, 0.018, M["blanc"], "30_ACCESSOIRES")
cyl("N3_Poivriere", 19.20, 3.96, 0.755, 0.83, 0.018, M["noir"], "30_ACCESSOIRES")
box("N3_Fourchette_Tombee", 20.02, 20.16, 3.40, 3.415, 0, 0.004, M["chrome"], "30_ACCESSOIRES")

# -- Z3 le plan de travail : bocal, boîte à pois, marmite
cyl("N3_Bocal_Verre", 20.57, LANE, 0.90, 1.10, 0.07, M["verre"], "30_ACCESSOIRES")
cyl("N3_Bocal_Couvercle", 20.57, LANE, 1.10, 1.12, 0.072, M["rouge"], "30_ACCESSOIRES")
for k in range(14):
    a = k * 2.4
    sphere("N3_Bocal_Bonbon_%d" % k, (20.57 + 0.035 * math.cos(a), LANE + 0.035 * math.sin(a),
                                      0.93 + 0.012 * k), (0.022, 0.022, 0.016), M["bonbon"][k % 5],
           "30_ACCESSOIRES", seg=12)
cyl("N3_Boite_Pois", 20.89, LANE, 0.90, 1.06, 0.09, M["rouge"], "30_ACCESSOIRES")
cyl("N3_Boite_Pois_Couvercle", 20.89, LANE, 1.06, 1.08, 0.093, M["laiton"], "30_ACCESSOIRES")
for k in range(10):
    a = k * 0.62 - 1.6
    sphere("N3_Boite_Pois_Point_%d" % k, (20.89 + 0.091 * math.cos(a), LANE + 0.091 * math.sin(a),
                                          0.93 + 0.04 * (k % 3)), (0.012, 0.004, 0.012), M["blanc"],
           "30_ACCESSOIRES", seg=10).rotation_euler = (0, 0, a + math.pi / 2)
cyl("N3_Marmite", 21.23, LANE, 0.90, 1.03, 0.13, M["bleu"], "30_ACCESSOIRES")
cyl("N3_Marmite_Couvercle", 21.23, LANE, 1.03, 1.05, 0.135, M["chrome"], "30_ACCESSOIRES", r2=0.11)
sphere("N3_Marmite_Bouton", (21.23, LANE, 1.065), (0.02, 0.02, 0.015), M["noir"], "30_ACCESSOIRES")
for s in (-1, 1):
    box("N3_Marmite_Anse_%d" % (s > 0), 21.23 + s * 0.13 - 0.02, 21.23 + s * 0.13 + 0.02, LANE - 0.03,
        LANE + 0.03, 0.99, 1.01, M["noir"], "30_ACCESSOIRES")

# -- Z4 l'évier : éponge, bol qui trempe, torchon, louche
box("N3_Eponge", 21.70, 21.80, 3.62, 3.70, 0.70, 0.735, M["jaune"], "30_ACCESSOIRES", bev=0.006)
box("N3_Eponge_Grattoir", 21.70, 21.80, 3.62, 3.70, 0.735, 0.745, M["vert"], "30_ACCESSOIRES")
cyl("N3_Bol_Trempe", 22.05, 3.85, 0.70, 0.76, 0.05, M["rose"], "30_ACCESSOIRES", r2=0.07)
tube("N3_Louche", [(22.62, 4.02, 1.56), (22.62, 4.02, 1.40), (22.62, 4.00, 1.30)], 0.006,
     M["chrome"], "30_ACCESSOIRES")
sphere("N3_Louche_Cuilleron", (22.62, 3.99, 1.27), (0.035, 0.035, 0.025), M["chrome"], "30_ACCESSOIRES")
# torchon G2 : accroché à la barre, il pend dans le plan du couloir
box("N3_Torchon_G2", 22.90, 23.04, 3.97, 4.00, 1.22, 1.56, M["torchon"], "30_ACCESSOIRES")
for k, x in enumerate((22.66, 22.98)):
    tube("N3_Crochet_%d" % k, [(x, 4.02, 1.57), (x, 4.02, 1.53), (x, 3.995, 1.52)], 0.003,
         M["chrome"], "30_ACCESSOIRES")
# étagère : pots d'épices
for k, (x, m) in enumerate([(22.62, "rouge"), (22.78, "jaune"), (22.94, "vert"), (23.12, "rose"), (23.36, "bleu")]):
    cyl("N3_Pot_Epices_%d" % k, x, 3.97, 1.83, 1.93, 0.035, M["verre"], "30_ACCESSOIRES")
    cyl("N3_Pot_Epices_Bouchon_%d" % k, x, 3.97, 1.93, 1.95, 0.036, M[m], "30_ACCESSOIRES")
# rebord de fenêtre : plante
cyl("N3_Pot_Plante", 22.27, 4.02, 1.15, 1.25, 0.045, M["terre"], "30_ACCESSOIRES", r2=0.055)
for k in range(5):
    sphere("N3_Plante_Feuille_%d" % k, (22.27 + 0.04 * math.cos(k * 1.3), 4.02 + 0.02 * math.sin(k * 1.3),
                                         1.30 + 0.02 * k), (0.05, 0.025, 0.02), M["vert"], "30_ACCESSOIRES",
           seg=12).rotation_euler = (0.3, 0.2 * k, k * 1.3)

# -- Z5 grille-pain (lanceur) et micro-ondes
box("N3_GrillePain_Corps", 22.62, 22.90, 3.58, 3.82, 0.90, 1.11, M["rouge"], "30_ACCESSOIRES", bev=0.035)
boxes("N3_GrillePain_Fentes", [(22.66, 22.86, y - 0.012, y + 0.012, 1.10, 1.115) for y in (3.65, 3.75)],
      M["noir"], "30_ACCESSOIRES")
box("N3_GrillePain_Levier", 22.90, 22.925, 3.68, 3.72, 1.00, 1.02, M["chrome"], "30_ACCESSOIRES", bev=0.004)
box("N3_GrillePain_Base", 22.61, 22.91, 3.57, 3.83, 0.90, 0.915, M["chrome"], "30_ACCESSOIRES", bev=0.004)
box("N3_MicroOndes_Corps", 22.98, 23.40, 3.84, 4.06, 0.90, 1.16, M["inox"], "30_ACCESSOIRES", bev=0.012)
box("N3_MicroOndes_Hublot", 23.01, 23.28, 3.835, 3.84, 0.93, 1.13, M["noir"], "30_ACCESSOIRES")
box("N3_MicroOndes_Panneau", 23.30, 23.38, 3.835, 3.84, 0.93, 1.13, M["noir"], "30_ACCESSOIRES")
cu = bpy.data.curves.new("N3_MicroOndes_Horloge", "FONT")
cu.body = "05:12"
cu.size = 0.025
cu.align_x = "CENTER"
cu.materials.append(M["led_cy"])
hor = bpy.data.objects.new("N3_MicroOndes_Horloge", cu)
C["30_ACCESSOIRES"].objects.link(hor)
hor.location = (23.34, 3.833, F + 1.10)
hor.rotation_euler = (math.pi / 2, 0, 0)

# -- Z6 la gamelle et le chat endormi
cyl("N3_Gamelle", 23.81, LANE, 0, 0.07, 0.09, M["bleu"], "30_ACCESSOIRES", r2=0.11)
for k in range(16):
    a = k * 2.3
    rr = 0.06 * ((k % 4) / 4 + 0.2)
    sphere("N3_Croquette_%d" % k, (23.81 + rr * math.cos(a), LANE + rr * math.sin(a), 0.068 + 0.004 * (k % 3)),
           (0.012, 0.012, 0.008), M["croq"], "30_ACCESSOIRES", seg=8)
cyl("N3_Gamelle_Eau", 23.55, 3.93, 0, 0.05, 0.07, M["rose"], "30_ACCESSOIRES", r2=0.08)
sphere("N3_Chat_Corps", (24.22, LANE, 0.11), (0.21, 0.19, 0.115), M["chat"], "30_ACCESSOIRES")
sphere("N3_Chat_Tete", (24.06, 3.55, 0.12), (0.085, 0.08, 0.075), M["chat"], "30_ACCESSOIRES")
sphere("N3_Chat_Museau", (24.03, 3.49, 0.10), (0.035, 0.025, 0.025), M["chat_b"], "30_ACCESSOIRES")
for s in (-1, 1):
    cyl("N3_Chat_Oreille_%d" % (s > 0), 24.06 + s * 0.045, 3.57, 0.165, 0.235, 0.035, M["chat"], "30_ACCESSOIRES",
        r2=0.002, seg=12).rotation_euler = (0.2, s * 0.35, 0)
    box("N3_Chat_Oeil_Ferme_%d" % (s > 0), 24.06 + s * 0.03 - 0.014, 24.06 + s * 0.03 + 0.014, 3.475, 3.48,
        0.13, 0.135, M["noir"], "30_ACCESSOIRES")
tube("N3_Chat_Queue", [(24.40, 3.80, 0.04), (24.42, 3.55, 0.03), (24.25, 3.44, 0.03), (24.05, 3.45, 0.03)],
     0.022, M["chat"], "30_ACCESSOIRES")
for k in range(3):   # rayures : ellipsoides aplatis poses sur le dos
    sphere("N3_Chat_Rayure_%d" % k, (24.16 + 0.08 * k, LANE, 0.195 - 0.012 * abs(k - 1)), (0.02, 0.15, 0.03),
           M["chat_r"], "30_ACCESSOIRES", seg=16)
# paillasson rayé devant la chatière
for k, m in enumerate(["rouge", "jaune", "bleu_p", "rose", "vert"]):
    box("N3_Paillasson_Bande_%d" % k, 24.25 + 0.146 * k, 24.25 + 0.146 * (k + 1), 3.20, 4.04, 0, 0.012,
        M[m], "30_ACCESSOIRES")

# ================================================================== 40 GAMEPLAY
P = [  # (nom, x0, x1, h, rôle)
    ("P01_Sol_Depart", 17.20, 18.14, 0.00, "sol, depart, fuite devant l'aspirateur"),
    ("P02_Gobelet", 17.865, 17.975, 0.12, "1er saut"),
    ("P03_Seau", 18.16, 18.44, 0.30, "marche"),
    ("P04_Chaise_Assise", 18.55, 18.97, 0.46, "route haute"),
    ("P05_Rehausseur", 18.64, 18.90, 0.58, "route haute"),
    ("P06_Table", 18.94, 19.89, 0.755, "route haute, course sur la nappe"),
    ("P07_Sol_SousTable", 18.14, 20.25, 0.00, "route basse (passage de l'aspirateur)"),
    ("P08_Tiroir_Bas", 19.865, 20.25, 0.21, "route basse, ouvert"),
    ("P09_Tiroir_Milieu", 20.01, 20.25, 0.45, "apparait apres le levier-cuillere"),
    ("P10_Tiroir_Haut", 20.105, 20.25, 0.68, "route basse"),
    ("P11_PlanTravail_A", 20.21, 21.45, 0.90, "chemin principal"),
    ("P12_Bocal", 20.50, 20.64, 1.12, "obstacle-marche"),
    ("P13_Boite_Pois", 20.80, 20.98, 1.08, "obstacle-marche"),
    ("P14_Marmite", 21.10, 21.36, 1.05, "elan vers le grappin G1"),
    ("P15_Evier_Fond", 21.50, 22.20, 0.70, "piege : on remonte de +0,20 (cle K1)"),
    ("P16_PlanTravail_B", 22.25, 23.44, 0.90, "chemin principal"),
    ("P17_GrillePain", 22.62, 22.90, 1.11, "LANCEUR vers le paillasson"),
    ("P18_Sol_Chat", 23.44, 25.00, 0.00, "route sure"),
    ("P19_Gamelle", 23.70, 23.92, 0.08, "marche (cle K3)"),
    ("P20_Chat", 24.00, 24.42, 0.24, "DANGER : le toucher reveille le chat"),
    ("P21_Placard_Haut_Dessus", UX0, UX1, 2.25, "secret K2 (lacher de G1 en remontant)"),
    ("P22_Paillasson", 24.25, 24.98, 0.012, "arrivee"),
]
for (n, x0, x1, h, role) in P:
    gp(n, x0, x1, h, role, palier(h))
for (n, x0, x1, h0, h1, role) in [
        ("B01_Plafond_SousChaise", 18.55, 18.97, 0.43, 0.43, "plafond 0,43"),
        ("B02_Barreau_Chaise_G", 18.555, 18.585, 0.10, 0.13, "obstacle 0,13"),
        ("B03_Barreau_Chaise_D", 18.935, 18.965, 0.10, 0.13, "obstacle 0,13"),
        ("B04_Plafond_SousTable", 18.98, 19.85, 0.64, 0.64, "plafond 0,64"),
        ("B05_Dessous_PlacardHaut", UX0, UX1, 1.50, 1.50, "plafond 1,50 au-dessus du plan A"),
        ("B06_Joue_Meubles", 20.25, 20.27, 0.0, 0.90, "mur : on monte par les tiroirs")]:
    ob = box("N3_GP_" + n, x0, x1, LANE - LW / 2, LANE + LW / 2, h0 - 0.005, h1 + 0.005, M["gp_b"], "40_GAMEPLAY")
    ob["role"] = role
marker("N3_GP_G1_Poignee_Placard", 21.59, 1.50, M["gp_g"], role="grappin G1", portee_m=0.62)
marker("N3_GP_G2_Torchon", 22.97, 1.26, M["gp_g"], role="grappin G2 (torchon, route experte)", portee_m=0.62)
C["40_GAMEPLAY"].hide_render = True

# ================================================================== 50 MECANISMES
# levier : la cuillère géante pend à la poignée du tiroir du milieu
tube("N3_MECA_Levier_Cuillere_Manche", [(20.235, LANE, 0.40), (20.225, LANE, 0.34), (20.215, LANE, 0.28)],
     0.010, M["chrome"], "50_MECANISMES")
sphere("N3_MECA_Levier_Cuillere_Cuilleron", (20.205, LANE, 0.24), (0.016, 0.045, 0.065), M["chrome"],
       "50_MECANISMES")
box("N3_MECA_Levier_Anneau", 20.23, 20.25, LANE - 0.02, LANE + 0.02, 0.39, 0.42, M["laiton"], "50_MECANISMES")
lv = marker("N3_MECA_Levier_Cuillere", 20.215, 0.25, M["gp_m"], "50_MECANISMES", r=0.025,
            role="levier : B2 sur la cuillere -> le tiroir du milieu s'ouvre (P09)")
# lanceur
la = bpy.data.objects.new("N3_MECA_Lanceur_GrillePain", None)
la.empty_display_type = "SINGLE_ARROW"
la.empty_display_size = 0.5
la.location = (22.76, LANE, F + 1.12)
la.rotation_euler = (0, math.radians(50), 0)      # vers la droite et le haut
la["role"] = "lanceur : on atterrit sur le grille-pain -> projection vers le paillasson (X 24,6)"
la["impulsion_m"] = (1.9, 0.0, 1.0)
C["50_MECANISMES"].objects.link(la)
# clés secrètes et repères
marker("N3_MECA_K1_Evier", 21.92, 0.73, M["gp_k"], "50_MECANISMES", role="cle secrete K1 (au fond de l'evier)")
marker("N3_MECA_K2_Placard", 20.25, 2.30, M["gp_k"], "50_MECANISMES", role="cle secrete K2 (dessus du placard)")
marker("N3_MECA_K3_Gamelle", 23.81, 0.11, M["gp_k"], "50_MECANISMES", role="cle secrete K3 (gamelle du chat)")
marker("N3_MECA_Depart", 17.35, 0.08, M["gp_m"], "50_MECANISMES", r=0.04, role="depart du niveau 3")
marker("N3_MECA_Arrivee_Chatiere", 24.98, 0.17, M["gp_m"], "50_MECANISMES", r=0.04, role="arrivee : chatiere")
asp = bpy.data.objects.new("N3_MECA_Aspirateur_Trajet", None)
asp.empty_display_type = "ARROWS"
asp.location = (16.30, LANE, F + 0.05)
asp["role"] = "aspirateur-robot : sort de sa station et patrouille le sol de X 16,3 a 20,2 (aller-retour)"
C["50_MECANISMES"].objects.link(asp)

# ================================================================== 80 LUMIERES
def light(name, kind, loc_h, energy, color, rot=(0, 0, 0), size=None, size_y=None):
    ld = bpy.data.lights.new(name, kind)
    ld.energy = energy
    ld.color = color
    if kind == "AREA" and size:
        ld.shape = "RECTANGLE"
        ld.size = size
        ld.size_y = size_y or size
    if kind == "POINT" and size:
        ld.shadow_soft_size = size
    ob = bpy.data.objects.new(name, ld)
    ob.location = (loc_h[0], loc_h[1], F + loc_h[2])
    ob.rotation_euler = rot
    C["80_LUMIERES"].objects.link(ob)
    return ob
light("N3_LUM_Ambiance_Indigo", "AREA", (21.3, 2.3, 2.5), 120, (0.45, 0.38, 1.0), size=6.0, size_y=2.5)
light("N3_LUM_SousPlacard_LED", "AREA", (20.8, 3.92, 1.48), 25, (1.0, 0.65, 0.35), size=1.6, size_y=0.08)
light("N3_LUM_Lune_Fenetre", "AREA", (22.07, 4.40, 1.70), 45, (0.55, 0.65, 1.0),
      rot=(math.radians(-70), 0, 0), size=0.7, size_y=0.9)
light("N3_LUM_Aube_Chatiere", "AREA", (25.35, LANE, 0.6), 60, (1.0, 0.5, 0.3),
      rot=(0, math.radians(90), 0), size=0.8, size_y=1.6)    # vers -X : dans la cuisine
light("N3_LUM_Aube_Sol", "POINT", (24.80, LANE, 0.15), 2.5, (1.0, 0.55, 0.3), size=0.05)
light("N3_LUM_MicroOndes_Cyan", "POINT", (23.30, 3.75, 1.05), 0.8, (0.2, 0.85, 1.0), size=0.02)
light("N3_LUM_Station_Cyan", "POINT", (16.07, 3.78, 0.09), 0.4, (0.2, 0.85, 1.0), size=0.02)
light("N3_LUM_Remplissage_Chat", "AREA", (24.0, 2.6, 1.6), 35, (1.0, 0.6, 0.4),
      rot=(math.radians(55), 0, 0), size=1.2)
light("N3_LUM_Lampe_Table", "POINT", (19.40, 3.60, 1.30), 18, (1.0, 0.6, 0.3), size=0.1)

# ================================================================== 90 CAMERAS
def cam(name, x, h, pitch_deg=14, lens=30, cy=1.45, ortho=None, clip=1.0, rot=None):
    cd = bpy.data.cameras.new(name)
    cd.lens = lens
    cd.clip_start = clip
    cd.clip_end = 60
    if ortho:
        cd.type = "ORTHO"
        cd.ortho_scale = ortho
    ob = bpy.data.objects.new(name, cd)
    ob.location = (x, cy, F + h)
    ob.rotation_euler = rot or (math.radians(90 - pitch_deg), 0, 0)
    C["90_CAMERAS"].objects.link(ob)
    return ob
cam("N3_CAM_Jeu_1_Damier_Seau", 17.95, 0.62, clip=1.95)   # coupe le battant de la porte du N2
cam("N3_CAM_Jeu_2_Table_Tiroirs", 19.65, 0.95)
cam("N3_CAM_Jeu_3_Plan_Evier", 21.35, 1.45)
cam("N3_CAM_Jeu_4_GrillePain_Chat", 23.10, 1.20)
cam("N3_CAM_Jeu_5_Chatiere", 24.25, 0.55, pitch_deg=8)
cam("N3_CAM_Coupe_Ortho", 20.35, 1.20, cy=2.60, ortho=9.6, clip=0.01, pitch_deg=0)
cam("N3_CAM_Vue_Ensemble", 19.2, 2.35, cy=0.75, lens=18, clip=0.1,
    rot=(math.radians(62), 0, math.radians(-28)))

n = sum(len(c.objects) for c in [root] + list(root.children_recursive))
print("N3_CUISINE construit :", n, "objets")
