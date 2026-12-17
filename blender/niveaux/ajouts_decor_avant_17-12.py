# -*- coding: utf-8 -*-
"""Décor de la moitié avant du couloir du bas et de la cuisine (17/12/2026, Adam, à la place de Rahman).

Le côté caméra de ces deux pièces était vide (sol nu) : on le voit dans les plans larges (arrivée dans la pièce,
cinématiques). Ce script construit les objets dans un fichier À PART (pas dans derniereversionpourraf.blend),
aux coordonnées du monde de la map (X le long de la maison, Y profondeur : couloir de jeu Y = 2,15, Z = hauteur,
sol du rez-de-chaussée Z = -2,60), puis exporte un FBX avec les mêmes réglages que export_unity_proto25d.py.

    blender -b --factory-startup -P ajouts_decor_avant_17-12.py -- <dossier_sortie_fbx> [<fichier.blend>]

Tout reste entre le mur avant et Y = 1,3 : la caméra de jeu est à Y ≈ 1,58 et regarde vers +Y, donc ces objets
ne passent jamais devant le jouet. Pas de collision : on ne marche pas dessus.
"""
import bpy, math, os, sys

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = argv[0] if argv else os.path.dirname(os.path.abspath(__file__))
BLEND = argv[1] if len(argv) > 1 else None
Z0 = -2.60

for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
col = bpy.data.collections.new("AJ_DECOR_AVANT"); bpy.context.scene.collection.children.link(col)

MATS = {}
def mat(nom, rgb, rough=0.6, metal=0.0, emis=0.0):
    if nom in MATS: return MATS[nom]
    m = bpy.data.materials.new("AJ_" + nom); m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*rgb, 1.0)
    b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    if emis > 0:
        b.inputs["Emission Color"].default_value = (*rgb, 1.0); b.inputs["Emission Strength"].default_value = emis
    MATS[nom] = m; return m

def fin(o, m, bev=0.0, segs=2):
    col.objects.link(o)
    o.data.materials.append(m)
    if bev > 0:
        md = o.modifiers.new("Bevel", "BEVEL"); md.width = bev; md.segments = segs; md.limit_method = "ANGLE"
    for p in o.data.polygons: p.use_smooth = bev > 0
    return o

def box(nom, c, s, m, bev=0.006, rz=0.0, rx=0.0, ry=0.0):
    me = bpy.data.meshes.new(nom)
    import bmesh
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bmesh.ops.scale(bm, vec=s, verts=bm.verts); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nom, me); o.location = c; o.rotation_euler = (rx, ry, rz)
    return fin(o, m, bev)

def cyl(nom, c, r, h, m, bev=0.003, rx=0.0, ry=0.0, rz=0.0, n=24, r2=None):
    import bmesh
    me = bpy.data.meshes.new(nom); bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=n, radius1=r, radius2=r if r2 is None else r2, depth=h)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nom, me); o.location = c; o.rotation_euler = (rx, ry, rz)
    return fin(o, m, bev)

def sph(nom, c, r, m, s=(1, 1, 1), n=16):
    import bmesh
    me = bpy.data.meshes.new(nom); bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=n, v_segments=max(8, n // 2), radius=r); bmesh.ops.scale(bm, vec=s, verts=bm.verts)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nom, me); o.location = c
    o = fin(o, m); [setattr(p, "use_smooth", True) for p in o.data.polygons]; return o

def tore(nom, c, R, r, m, rx=0.0, s=(1, 1, 1)):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=32, minor_segments=10, location=c, rotation=(rx, 0, 0))
    o = bpy.context.active_object; o.name = nom; o.scale = s
    for cl in list(o.users_collection): cl.objects.unlink(o)
    col.objects.link(o); o.data.materials.append(m)
    for p in o.data.polygons: p.use_smooth = True
    return o

# ---------------------------------------------------------------- matériaux
bois = mat("Bois_Clair", (0.62, 0.40, 0.22), 0.55); bois_f = mat("Bois_Fonce", (0.30, 0.16, 0.08), 0.5)
blanc = mat("Blanc", (0.92, 0.90, 0.86), 0.4); rouge = mat("Rouge", (0.80, 0.12, 0.12), 0.45)
nappe = mat("Nappe_Vichy", (0.86, 0.30, 0.30), 0.7); verre = mat("Verre", (0.70, 0.85, 0.95), 0.05)
orange = mat("Orange", (0.98, 0.50, 0.08), 0.5); pomme = mat("Pomme", (0.55, 0.80, 0.15), 0.4)
jaune = mat("Jaune", (1.0, 0.78, 0.10), 0.4); vert = mat("Vert", (0.12, 0.55, 0.25), 0.45); bleu = mat("Bleu", (0.12, 0.35, 0.80), 0.45)
sarcelle = mat("Sarcelle", (0.05, 0.50, 0.52), 0.45); rose = mat("Rose", (0.95, 0.40, 0.60), 0.5)
osier = mat("Osier", (0.72, 0.52, 0.28), 0.8); coussin = mat("Coussin_Violet", (0.45, 0.25, 0.60), 0.8)
croq = mat("Croquettes", (0.45, 0.25, 0.10), 0.8); eau = mat("Eau", (0.35, 0.65, 0.95), 0.05)
papier = mat("Papier_Kraft", (0.70, 0.52, 0.32), 0.9); pain = mat("Pain", (0.85, 0.60, 0.25), 0.8)
feuille = mat("Feuille", (0.20, 0.55, 0.20), 0.5); terre = mat("Terre_Cuite", (0.72, 0.32, 0.18), 0.8)
gris = mat("Gris", (0.45, 0.45, 0.48), 0.4); noir = mat("Noir", (0.05, 0.05, 0.06), 0.5); chrome = mat("Chrome", (0.8, 0.8, 0.82), 0.2, 1.0)
tapis_c = mat("Tapis_Terracotta", (0.70, 0.30, 0.20), 0.95); tapis_b = mat("Tapis_Bordure", (0.95, 0.80, 0.45), 0.95)
paillasson = mat("Paillasson", (0.45, 0.32, 0.18), 1.0); laine = mat("Laine_Rouge", (0.85, 0.15, 0.25), 0.9)
jean = mat("Jean", (0.20, 0.30, 0.55), 0.8); tshirt = mat("Tshirt_Jaune", (0.95, 0.75, 0.20), 0.8)

# ================================================================ CUISINE (X 29,2 – 43,3 ; Y -2,3 – 1,3)
# coin repas : tapis, table nappée, 3 chaises (une tirée), chaise haute
box("AJ_CUI_Tapis", (36.5, 0.15, Z0 + 0.006), (2.6, 1.7, 0.012), tapis_c, 0.004)
box("AJ_CUI_Tapis_Bordure", (36.5, 0.15, Z0 + 0.004), (2.75, 1.85, 0.008), tapis_b, 0.003)
tx, ty, th = 36.5, 0.15, 0.74
box("AJ_CUI_Table_Plateau", (tx, ty, Z0 + th), (1.30, 0.80, 0.04), bois, 0.01)
for i, (dx, dy) in enumerate(((-0.58, -0.33), (0.58, -0.33), (-0.58, 0.33), (0.58, 0.33))):
    cyl(f"AJ_CUI_Table_Pied_{i}", (tx + dx, ty + dy, Z0 + th / 2 - 0.01), 0.025, th - 0.02, bois, r2=0.018)
box("AJ_CUI_Table_Nappe", (tx, ty, Z0 + th + 0.024), (1.10, 0.95, 0.006), nappe, 0.002)
for i, dx in enumerate((-0.30, 0.30)):
    cyl(f"AJ_CUI_Assiette_{i}", (tx + dx, ty - 0.20, Z0 + th + 0.032), 0.11, 0.012, blanc, n=32)
    cyl(f"AJ_CUI_Verre_{i}", (tx + dx + 0.16, ty - 0.10, Z0 + th + 0.08), 0.03, 0.10, verre, n=20, r2=0.034)
cyl("AJ_CUI_Coupe_Fruits", (tx, ty + 0.15, Z0 + th + 0.06), 0.07, 0.06, bleu, n=28, r2=0.13)
for i, (dx, dy, m) in enumerate(((-0.05, 0.12, orange), (0.05, 0.18, orange), (0.0, 0.08, pomme), (0.07, 0.10, pomme), (-0.06, 0.20, orange))):
    sph(f"AJ_CUI_Fruit_{i}", (tx + dx, ty + dy, Z0 + th + 0.11), 0.042, m)
cyl("AJ_CUI_Vase", (tx - 0.45, ty + 0.25, Z0 + th + 0.10), 0.04, 0.17, sarcelle, n=20, r2=0.03)
for i in range(3):
    cyl(f"AJ_CUI_Fleur_Tige_{i}", (tx - 0.45 + (i - 1) * 0.03, ty + 0.25, Z0 + th + 0.26), 0.004, 0.16, feuille, ry=(i - 1) * 0.25)
    sph(f"AJ_CUI_Fleur_{i}", (tx - 0.45 + (i - 1) * 0.06, ty + 0.25, Z0 + th + 0.35), 0.035, (rose, jaune, rouge)[i])

def chaise(nom, x, y, rz, m=bois):
    import mathutils
    R = mathutils.Matrix.Rotation(rz, 3, "Z")
    def P(dx, dy, z): v = R @ mathutils.Vector((dx, dy, 0)); return (x + v.x, y + v.y, Z0 + z)
    box(f"{nom}_Assise", P(0, 0, 0.45), (0.42, 0.42, 0.04), m, 0.008, rz=rz)
    for i, (dx, dy) in enumerate(((-0.18, -0.18), (0.18, -0.18), (-0.18, 0.18), (0.18, 0.18))):
        cyl(f"{nom}_Pied_{i}", P(dx, dy, 0.215), 0.018, 0.43, m)
    for i, dx in enumerate((-0.18, 0.18)):
        cyl(f"{nom}_Montant_{i}", P(dx, 0.19, 0.70), 0.016, 0.50, m)
    for i, z in enumerate((0.62, 0.78, 0.92)):
        box(f"{nom}_Barreau_{i}", P(0, 0.19, z), (0.38, 0.025, 0.05 if i == 2 else 0.03), m, 0.005, rz=rz)
chaise("AJ_CUI_Chaise_A", tx - 0.35, ty + 0.62, 0.0)
chaise("AJ_CUI_Chaise_B", tx + 0.35, ty + 0.66, 0.08)
chaise("AJ_CUI_Chaise_C", tx + 1.05, ty - 0.25, math.radians(-115))      # tirée, de travers
chaise("AJ_CUI_Chaise_D", tx - 0.95, ty + 0.05, math.radians(90), bois_f)
# chaise haute (à côté de la table)
hx, hy = 38.25, 0.55
for i, (dx, dy) in enumerate(((-0.17, -0.17), (0.17, -0.17), (-0.17, 0.17), (0.17, 0.17))):
    cyl(f"AJ_CUI_ChaiseHaute_Pied_{i}", (hx + dx * 0.75, hy + dy * 0.75, Z0 + 0.38), 0.016, 0.80, blanc, rx=-dy * 0.5, ry=dx * 0.5)
box("AJ_CUI_ChaiseHaute_Assise", (hx, hy, Z0 + 0.76), (0.30, 0.30, 0.04), blanc, 0.01)
box("AJ_CUI_ChaiseHaute_Dossier", (hx, hy + 0.15, Z0 + 0.95), (0.30, 0.03, 0.36), blanc, 0.012)
box("AJ_CUI_ChaiseHaute_Coussin", (hx, hy + 0.02, Z0 + 0.79), (0.26, 0.24, 0.03), jaune, 0.012)
box("AJ_CUI_ChaiseHaute_Tablette", (hx, hy - 0.20, Z0 + 0.88), (0.36, 0.16, 0.02), sarcelle, 0.008)
cyl("AJ_CUI_ChaiseHaute_Gobelet", (hx + 0.08, hy - 0.22, Z0 + 0.92), 0.022, 0.06, rose, n=16)
# coin du chat (Ginger) : panier, gamelles, souris en tissu, pelote
cyl("AJ_CUI_Panier_Chat", (30.35, 0.45, Z0 + 0.06), 0.30, 0.12, osier, n=32, r2=0.33)
cyl("AJ_CUI_Panier_Coussin", (30.35, 0.45, Z0 + 0.10), 0.27, 0.07, coussin, 0.02, n=32)
tore("AJ_CUI_Panier_Bord", (30.35, 0.45, Z0 + 0.12), 0.31, 0.035, osier)
cyl("AJ_CUI_Gamelle_Eau", (31.15, -0.55, Z0 + 0.025), 0.075, 0.05, bleu, n=24, r2=0.06)
cyl("AJ_CUI_Gamelle_Eau_Eau", (31.15, -0.55, Z0 + 0.046), 0.062, 0.006, eau, n=24)
cyl("AJ_CUI_Gamelle_Croquettes", (31.40, -0.50, Z0 + 0.025), 0.075, 0.05, rouge, n=24, r2=0.06)
for i in range(9):
    sph(f"AJ_CUI_Croquette_{i}", (31.40 + math.cos(i * 0.7) * 0.035 * (i % 3), -0.50 + math.sin(i * 0.7) * 0.035 * (i % 3), Z0 + 0.052), 0.012, croq, n=8)
sph("AJ_CUI_Pelote", (30.85, 0.15, Z0 + 0.045), 0.045, laine)
sph("AJ_CUI_Souris_Jouet", (31.70, -0.10, Z0 + 0.02), 0.03, gris, s=(1.6, 1, 0.8))
# poubelles de tri (contre le mur avant), seau et balai-serpillière, sacs de courses, grande plante
for i, m in enumerate((jaune, vert, bleu)):
    x = 41.55 + i * 0.42
    box(f"AJ_CUI_Tri_{i}", (x, -1.95, Z0 + 0.30), (0.36, 0.40, 0.60), m, 0.02)
    box(f"AJ_CUI_Tri_Couvercle_{i}", (x, -1.95, Z0 + 0.615), (0.38, 0.42, 0.04), m, 0.012)
    box(f"AJ_CUI_Tri_Poignee_{i}", (x, -1.73, Z0 + 0.56), (0.14, 0.03, 0.03), noir, 0.006)
cyl("AJ_CUI_Seau", (29.95, -1.75, Z0 + 0.13), 0.14, 0.26, jaune, n=28, r2=0.16)
tore("AJ_CUI_Seau_Anse", (29.95, -1.75, Z0 + 0.27), 0.14, 0.006, gris, rx=math.radians(90))
cyl("AJ_CUI_Balai_Manche", (30.05, -1.88, Z0 + 0.62), 0.013, 1.20, bleu, rx=math.radians(-12), ry=math.radians(6))
cyl("AJ_CUI_Balai_Frange", (29.98, -1.76, Z0 + 0.05), 0.07, 0.10, blanc, n=16, r2=0.11)
for i, (x, y, rz) in enumerate(((33.30, -1.55, 0.2), (33.72, -1.62, -0.3))):
    box(f"AJ_CUI_Sac_Courses_{i}", (x, y, Z0 + 0.17), (0.30, 0.18, 0.34), papier, 0.006, rz=rz)
cyl("AJ_CUI_Baguette", (33.27, -1.55, Z0 + 0.42), 0.028, 0.50, pain, rx=math.radians(18), n=16)
cyl("AJ_CUI_Poireau", (33.75, -1.60, Z0 + 0.40), 0.02, 0.36, feuille, rx=math.radians(-15), n=12)
sph("AJ_CUI_Pomme_Tombee", (33.95, -1.25, Z0 + 0.04), 0.04, rouge)
cyl("AJ_CUI_Pot_Plante", (43.05, -1.95, Z0 + 0.18), 0.18, 0.36, terre, n=28, r2=0.22)
for i in range(7):
    a = i * 0.9
    sph(f"AJ_CUI_Plante_Feuille_{i}", (43.05 + math.cos(a) * 0.14, -1.95 + math.sin(a) * 0.14, Z0 + 0.62 + (i % 3) * 0.16), 0.12, feuille, s=(1.3, 0.5, 0.35))
cyl("AJ_CUI_Plante_Tige", (43.05, -1.95, Z0 + 0.55), 0.02, 0.45, bois_f)

# ================================================================ COULOIR DU BAS (X 17,7 – 28,7 ; Y -0,15 – 1,3)
# paillasson devant la porte d'entrée (X 24,15–24,83), chaussures, bottes de pluie
box("AJ_CI_Paillasson", (24.45, 0.18, Z0 + 0.008), (0.80, 0.45, 0.016), paillasson, 0.004)
box("AJ_CI_Paillasson_Bord", (24.45, 0.18, Z0 + 0.005), (0.86, 0.51, 0.010), noir, 0.003)
def chaussure(nom, x, y, rz, m, sole=blanc, L=0.26):
    box(f"{nom}_Semelle", (x, y, Z0 + 0.012), (L, 0.10, 0.024), sole, 0.008, rz=rz)
    box(f"{nom}_Dessus", (x - math.cos(rz) * 0.02, y - math.sin(rz) * 0.02, Z0 + 0.055), (L * 0.85, 0.09, 0.07), m, 0.025, rz=rz)
chaussure("AJ_CI_Basket_G", 23.55, 0.30, 0.35, rouge); chaussure("AJ_CI_Basket_D", 23.70, 0.48, 1.2, rouge)
chaussure("AJ_CI_Chaussure_G", 25.70, 0.55, -0.2, bois_f, noir, 0.29); chaussure("AJ_CI_Chaussure_D", 25.62, 0.72, -0.05, bois_f, noir, 0.29)
chaussure("AJ_CI_Petite_G", 23.05, 0.75, 2.4, sarcelle, blanc, 0.18); chaussure("AJ_CI_Petite_D", 22.90, 0.95, 2.9, sarcelle, blanc, 0.18)
for i, x in enumerate((26.05, 26.20)):
    box(f"AJ_CI_Botte_{i}_Pied", (x, 0.12, Z0 + 0.03), (0.12, 0.24, 0.06), jaune, 0.02)
    cyl(f"AJ_CI_Botte_{i}_Tige", (x, 0.07, Z0 + 0.17), 0.055, 0.28, jaune, n=20)
# portemanteau sur pied avec écharpe et bonnet
px, py = 26.75, 0.05
cyl("AJ_CI_Portemanteau_Pied", (px, py, Z0 + 0.03), 0.22, 0.04, bois_f, n=28, r2=0.18)
cyl("AJ_CI_Portemanteau_Mat", (px, py, Z0 + 0.90), 0.025, 1.75, bois_f)
for i in range(4):
    a = i * math.pi / 2
    cyl(f"AJ_CI_Portemanteau_Crochet_{i}", (px + math.cos(a) * 0.09, py + math.sin(a) * 0.09, Z0 + 1.72), 0.012, 0.20, bois_f, rx=-math.sin(a) * 0.9, ry=math.cos(a) * 0.9)
box("AJ_CI_Echarpe", (px + 0.10, py, Z0 + 1.35), (0.06, 0.16, 0.70), laine, 0.02)
sph("AJ_CI_Bonnet", (px - 0.11, py, Z0 + 1.70), 0.09, sarcelle, s=(1, 1, 0.9))
sph("AJ_CI_Bonnet_Pompon", (px - 0.11, py, Z0 + 1.80), 0.04, blanc)
box("AJ_CI_Parapluie_Ferme", (px, py - 0.12, Z0 + 1.25), (0.05, 0.05, 0.80), bleu, 0.02, rx=0.12)
# trottinette d'enfant contre le mur avant, cartable, skate, panier à linge, ballon, grande plante
box("AJ_CI_Trottinette_Plateau", (21.75, 0.08, Z0 + 0.06), (0.55, 0.12, 0.025), sarcelle, 0.008)
cyl("AJ_CI_Trottinette_Colonne", (21.50, 0.03, Z0 + 0.38), 0.018, 0.66, chrome, rx=math.radians(-6), ry=math.radians(-8))
cyl("AJ_CI_Trottinette_Guidon", (21.47, 0.0, Z0 + 0.71), 0.014, 0.36, noir, rx=math.radians(90))
for i, x in enumerate((21.47, 22.00)):
    cyl(f"AJ_CI_Trottinette_Roue_{i}", (x, 0.08, Z0 + 0.05), 0.05, 0.03, noir, rx=math.radians(90), n=20)
box("AJ_CI_Cartable", (20.55, 0.45, Z0 + 0.17), (0.32, 0.16, 0.34), rouge, 0.04, rz=0.3)
box("AJ_CI_Cartable_Poche", (20.50, 0.36, Z0 + 0.11), (0.24, 0.06, 0.16), jaune, 0.03, rz=0.3)
box("AJ_CI_Cartable_Rabat", (20.56, 0.47, Z0 + 0.32), (0.32, 0.17, 0.06), rouge, 0.025, rz=0.3)
box("AJ_CI_Skate_Plateau", (19.20, 0.85, Z0 + 0.075), (0.78, 0.21, 0.018), rose, 0.008, rz=-0.25)
for i, (dx, dy) in enumerate(((-0.26, -0.07), (-0.26, 0.07), (0.26, -0.07), (0.26, 0.07))):
    c, s = math.cos(-0.25), math.sin(-0.25)
    cyl(f"AJ_CI_Skate_Roue_{i}", (19.20 + dx * c - dy * s, 0.85 + dx * s + dy * c, Z0 + 0.028), 0.028, 0.035, jaune, rx=math.radians(90), rz=-0.25, n=16)
cyl("AJ_CI_Panier_Linge", (27.75, 0.55, Z0 + 0.20), 0.24, 0.40, osier, n=28, r2=0.27)
sph("AJ_CI_Linge_Jean", (27.70, 0.50, Z0 + 0.40), 0.16, jean, s=(1.2, 1, 0.5))
sph("AJ_CI_Linge_Tshirt", (27.85, 0.62, Z0 + 0.44), 0.13, tshirt, s=(1.3, 1, 0.45))
box("AJ_CI_Linge_Chaussette", (27.55, 0.80, Z0 + 0.03), (0.16, 0.05, 0.03), rouge, 0.012, rz=0.6)
sph("AJ_CI_Ballon", (22.95, 1.05, Z0 + 0.11), 0.11, rouge)
tore("AJ_CI_Ballon_Bande", (22.95, 1.05, Z0 + 0.11), 0.108, 0.012, blanc, rx=math.radians(70))
cyl("AJ_CI_Pot_Ficus", (18.25, 0.05, Z0 + 0.17), 0.17, 0.34, terre, n=28, r2=0.21)
cyl("AJ_CI_Ficus_Tronc", (18.25, 0.05, Z0 + 0.75), 0.025, 0.85, bois_f)
for i in range(11):
    a = i * 1.7
    sph(f"AJ_CI_Ficus_Feuillage_{i}", (18.25 + math.cos(a) * 0.17, 0.05 + math.sin(a) * 0.15, Z0 + 1.05 + (i % 4) * 0.13), 0.15, feuille, s=(1.1, 0.8, 0.7))

# ---------------------------------------------------------------- export (mêmes réglages que la map)
for o in col.objects:
    for md in o.modifiers:
        pass
bpy.ops.object.select_all(action="DESELECT")
for o in col.objects: o.select_set(True)
bpy.context.view_layer.objects.active = col.objects[0]
os.makedirs(OUT, exist_ok=True)
fbx = os.path.join(OUT, "AJ_Decor_Avant.fbx")
bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={"MESH", "EMPTY"},
                         use_mesh_modifiers=True, mesh_smooth_type="FACE", add_leaf_bones=False,
                         bake_anim=False, path_mode="COPY", embed_textures=True, use_custom_props=True)
if BLEND: bpy.ops.wm.save_as_mainfile(filepath=BLEND)
print(f"EXPORT {len(col.objects)} objets -> {fbx} ({os.path.getsize(fbx) // 1024} Ko)")
