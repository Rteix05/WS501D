# -*- coding: utf-8 -*-
"""Jardin au coucher du soleil, a la suite du salon (X 59,62 -> 75,5), d'apres l'image de reference de l'equipe.
Collection JD_JARDIN. Rejouable (etiquette jardin) : ne touche qu'a ses objets, et range hors de l'export
le faux decor exterieur SAL_Jardin_* qui bouchait la porte-fenetre.
Couloir de jeu Y = 2,15, sol F = -2,60, Clic = 0,15 m. Gameplay : dictionnaire JARDIN de rework_layout.py."""
import bpy, bmesh, math, random, os
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
TAG = "jardin"
for o in [o for o in bpy.data.objects if o.get("rw") in (TAG, "rw_gp_JD")]:
    bpy.data.objects.remove(o, do_unlink=True)

def collection(name, parent):
    c = bpy.data.collections.get(name) or bpy.data.collections.new(name)
    if c.name not in parent.children:
        parent.children.link(c)
    return c

ROOT = collection("JD_JARDIN", bpy.context.scene.collection)
NOMS = dict(ARCHI="10_ARCHI", MOB="20_MOBILIER", ACC="30_ACCESSOIRES", AV="35_DECOR_AVANT", GP="40_GAMEPLAY",
            MECA="50_MECANISMES", LUM="80_LUMIERES", CAM="90_CAMERAS")
CTX = {"C": {k: collection("JD_" + v, ROOT) for k, v in NOMS.items()}, "COL": "ARCHI", "TAG": TAG}
exec(open(os.path.join(HERE, "helpers_maison.py"), encoding="utf-8").read())

X0, X1 = 59.62, 75.5
rnd = random.Random(59)

def use(col):
    global COL
    COL = CTX["COL"] = col

# ------------------------------------------------------------------ materiaux
herbe = [mat("JD_Herbe_%d" % i, c, 0.45, coat=0.3) for i, c in
         enumerate([(0.05, 0.17, 0.02), (0.11, 0.27, 0.03), (0.22, 0.33, 0.04)])]
terre = mat_pattern("JD_Terre", "noise", (0.05, 0.035, 0.012), (0.09, 0.075, 0.02), 6.0, 0.95)
dalle = mat_pattern("JD_Pierre_Dalle", "noise", (0.17, 0.12, 0.09), (0.30, 0.22, 0.16), 9.0, 0.28, coat=0.5)
bitume = mat_pattern("JD_Bitume_Mouille", "noise", (0.025, 0.018, 0.02), (0.07, 0.045, 0.04), 20.0, 0.12, coat=1.0)
crepi = mat_pattern("JD_Crepi_Maison", "noise", (0.36, 0.23, 0.18), (0.47, 0.31, 0.23), 25.0, 0.9, bump=0.15)
crepi_f = mat_pattern("JD_Crepi_Facade_Prune", "noise", (0.13, 0.09, 0.10), (0.20, 0.14, 0.14), 25.0, 0.9, bump=0.15)
pierre = mat("JD_Pierre_Encadrement", (0.55, 0.42, 0.30), 0.75)
bois = mat_pattern("JD_Bois_Palissade", "noise", (0.14, 0.055, 0.02), (0.27, 0.11, 0.04), 12.0, 0.7)
treillis_m = mat("JD_Bois_Treillis", (0.11, 0.055, 0.03), 0.7)
volet = mat("JD_Volet_Gris_Bleu", (0.10, 0.14, 0.20), 0.5)
porte_m = mat("JD_Porte_Vert_Gris", (0.20, 0.30, 0.27), 0.45, coat=0.3)
zinc = mat("JD_Zinc", (0.22, 0.24, 0.28), 0.35, metal=0.9)
tuile = mat("JD_Tuile", (0.10, 0.025, 0.03), 0.6)
silh = mat("JD_Maison_Voisine", (0.055, 0.018, 0.045), 0.9)
silh2 = mat("JD_Toit_Voisin", (0.025, 0.008, 0.028), 0.8)
bac_v = mat("JD_Bac_Vert", (0.015, 0.13, 0.055), 0.35, coat=0.5)
bac_n = mat("JD_Bac_Anthracite", (0.018, 0.02, 0.028), 0.35, coat=0.5)
bac_b = mat("JD_Benne_Bleue", (0.035, 0.075, 0.17), 0.4, metal=0.3, coat=0.4)
carton = mat_pattern("JD_Carton", "noise", (0.42, 0.23, 0.08), (0.52, 0.30, 0.12), 14.0, 0.85)
encre = mat("JD_Encre", (0.04, 0.015, 0.01), 0.8)
blanc = mat("JD_Blanc", (0.80, 0.78, 0.74), 0.4)
rouge = mat("JD_Rouge", (0.60, 0.025, 0.02), 0.3, coat=0.6)
bleu_velo = mat("JD_Bleu_Velo", (0.02, 0.12, 0.65), 0.2, metal=0.5, coat=1.0)
pneu = mat("JD_Pneu", (0.012, 0.012, 0.014), 0.6)
tuyau = mat("JD_Tuyau_Vert", (0.015, 0.22, 0.12), 0.3, coat=0.6)
orange = mat("JD_Orange", (0.90, 0.25, 0.01), 0.3, coat=0.6)
eau = mat("JD_Eau", (0.75, 0.88, 1.0), 0.05, alpha=0.7, emit=(0.55, 0.70, 1.0), strength=1.2)
flaque = mat("JD_Flaque", (0.10, 0.045, 0.035), 0.02, metal=0.7, coat=1.0)
fleurs = [mat("JD_Fleur_%d" % i, c, 0.5, emit=c, strength=0.12) for i, c in enumerate(
    [(0.85, 0.05, 0.22), (0.95, 0.35, 0.45), (0.92, 0.85, 0.70), (0.95, 0.55, 0.02), (0.40, 0.08, 0.55)])]
coeur = mat("JD_Coeur_Fleur", (0.12, 0.05, 0.01), 0.8)
vitre_chaude = mat("JD_Vitre_Chaude", (1.0, 0.6, 0.25), 0.2, emit=(1.0, 0.48, 0.12), strength=2.2)
ampoule = mat("JD_Ampoule", (1.0, 0.8, 0.5), 0.3, emit=(1.0, 0.60, 0.20), strength=25)
soleil = mat("JD_Soleil", (1.0, 0.7, 0.2), 0.5, emit=(1.0, 0.55, 0.10), strength=9)
nuage = mat("JD_Nuage", (0.35, 0.03, 0.05), 1.0, emit=(0.55, 0.05, 0.07), strength=0.9)
ciel = mat_gradient("JD_Ciel_Crepuscule", [(0.0, (1.0, 0.55, 0.08)), (0.30, (1.0, 0.22, 0.02)),
                                           (0.55, (0.55, 0.045, 0.06)), (0.78, (0.16, 0.025, 0.12)),
                                           (1.0, (0.03, 0.015, 0.09))], 1.5)
plume = [M["feuille"], M["feuille2"], M["tige"]]

# ------------------------------------------------------------------ outils locaux
def feuillage(name, centres, n, rayon, longueur, mats, fl=0, fl_r=0.018):
    """Touffes de feuilles (un objet) + fleurs (un objet par couleur). centres : (x, y, h)."""
    bm = bmesh.new()
    bouquets = []
    for (x, y, h) in centres:
        for i in range(n):
            d = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 0.4), rnd.uniform(-0.6, 1))).normalized()
            base = Vector((x, y, F + h)) + d * rayon * rnd.uniform(0.1, 0.8)
            bm_leaf(bm, base, d, longueur * rnd.uniform(0.7, 1.3), longueur * 0.55, droop=0.3, cup=0.25, n=4,
                    mi=rnd.randrange(len(mats)))
        for i in range(fl):
            bouquets.append((x + rnd.uniform(-rayon, rayon), y - rnd.uniform(0.3, 1.0) * rayon,
                             h + rnd.uniform(-0.4, 1.0) * rayon))
    mk(name, bm, mats, smooth=True)
    for k, (x, y, h) in enumerate(bouquets):
        coul = fleurs[rnd.randrange(len(fleurs))]
        bm = bmesh.new()
        for p in range(5):
            a = p * 2 * math.pi / 5
            bm_leaf(bm, (x, y, F + h), (math.cos(a), -0.25, math.sin(a)), fl_r * 1.5, fl_r * 1.2, droop=0.0,
                    cup=0.2, n=3, side=Vector((-math.sin(a), 0, math.cos(a))))
        mk("%s_Fleur_%03d" % (name, k), bm, coul, smooth=True)

def pot(name, x, y, r, haut, h=0.0, plante=True, fl=6):
    lathe(name, [(0, 0), (r * 0.72, 0), (r * 0.95, haut * 0.82), (r * 1.08, haut * 0.84), (r * 1.08, haut),
                 (r * 0.92, haut), (r * 0.86, haut * 0.9), (0, haut * 0.9)], x, y, h, M["terre"], seg=28)
    if plante:
        feuillage(name + "_Plante", [(x, y, h + haut + r * 0.45)], 26, r, r * 0.9, plume[:2], fl=fl, fl_r=r * 0.17)

def disque(name, x, y, h, r, m, ep=0.01, seg=32):
    """Disque vertical face a la camera."""
    ob = lathe(name, [(0, 0), (r, 0), (r, ep), (0, ep)], 0, 0, 0, m, seg=seg)
    ob.data.transform(Matrix.Translation((0, 0, -F)))
    ob.location, ob.rotation_euler = (x, y, F + h), (math.radians(90), 0, 0)
    return ob

def texte(name, s, x, y, h, taille, m):
    cu = bpy.data.curves.new(name + "_cu", "FONT")
    cu.body, cu.size, cu.align_x, cu.align_y, cu.extrude = s, taille, "CENTER", "CENTER", 0.002
    tmp = bpy.data.objects.new(name + "_tmp", cu)
    bpy.context.scene.collection.objects.link(tmp)
    me = bpy.data.meshes.new_from_object(tmp.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(tmp)
    me.materials.clear()
    me.materials.append(m)
    ob = link(bpy.data.objects.new(name, me))       # maillage : les textes ne partent pas a l'export
    ob.location, ob.rotation_euler = (x, y, F + h), (math.radians(90), 0, 0)
    return ob

def prisme(name, pts, y0, y1, m):
    """Polygone (x, h) extrude en Y."""
    bm = bmesh.new()
    a = [bm.verts.new((x, y0, F + h)) for x, h in pts]
    b2 = [bm.verts.new((x, y1, F + h)) for x, h in pts]
    bm.faces.new(a)
    bm.faces.new(list(reversed(b2)))
    for k in range(len(pts)):
        j = (k + 1) % len(pts)
        bm.faces.new((a[k], b2[k], b2[j], a[j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return mk(name, bm, m)

# ================================================================== SOL
use("ARCHI")
box("JD_Sol_Terre", X0, X1, -3.0, 5.6, -0.12, -0.004, terre)
box("JD_Sol_Allee_Mouillee", 72.7, X1, -3.0, 3.0, -0.006, 0.0, bitume)
bm = bmesh.new()
for i in range(15000):
    x, y = rnd.uniform(X0, 72.7), rnd.uniform(-1.6, 3.35)
    haut = rnd.uniform(0.018, 0.05) * (0.5 if 1.98 < y < 2.32 else 1.0)    # rase sur le couloir de jeu
    a, w = rnd.uniform(0, 6.28), rnd.uniform(0.004, 0.008)
    dx, dy = math.cos(a) * w, math.sin(a) * w
    v = [bm.verts.new((x - dx, y - dy, F - 0.004)), bm.verts.new((x + dx, y + dy, F - 0.004)),
         bm.verts.new((x + rnd.uniform(-0.02, 0.02), y + rnd.uniform(-0.02, 0.02), F + haut))]
    bm.faces.new(v).material_index = rnd.randrange(3)
mk("JD_Herbe", bm, herbe)
# pas japonais : de la porte vers la benne, en biais vers la camera
for k in range(22):
    t = k / 21
    x = 65.8 + 6.9 * t + rnd.uniform(-0.12, 0.12)
    y = -0.9 + 2.4 * t + rnd.uniform(-0.35, 0.35)
    pts = [(x + rnd.uniform(0.7, 1.15) * 0.24 * math.cos(i * math.pi / 4),
            y + rnd.uniform(0.7, 1.15) * 0.17 * math.sin(i * math.pi / 4)) for i in range(8)]
    bm = bmesh.new()
    bas = [bm.verts.new((px, py, F - 0.004)) for px, py in pts]
    r = bmesh.ops.extrude_face_region(bm, geom=[bm.faces.new(bas)])
    bmesh.ops.translate(bm, vec=(0, 0, 0.022), verts=[v for v in r["geom"] if isinstance(v, bmesh.types.BMVert)])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bev(mk("JD_Dalle_%02d" % k, bm, dalle), 0.008)
for k, (x, y, rx, ry) in enumerate([(73.4, 0.7, 0.55, 0.30), (74.6, 1.8, 0.45, 0.25), (72.9, -0.8, 0.7, 0.35),
                                    (70.9, 0.9, 0.30, 0.14)]):
    sphere("JD_Flaque_%d" % k, x, y, 0.012 if x > 72.7 else 0.02, (rx, ry, 0.004), flaque)

# ================================================================== AILE DE LA MAISON (gauche)
box("JD_Maison_Aile", X0, 62.55, 2.50, 2.85, 0.0, 3.05, crepi)
prisme("JD_Maison_Aile_Toit", [(X0, 3.05), (62.75, 3.05), (62.75, 3.12), (X0, 3.75)], 2.32, 2.95, tuile)
tube("JD_Maison_Aile_Gouttiere", [(X0, 2.30, 3.05), (62.55, 2.30, 3.02), (62.68, 2.38, 2.90), (62.60, 2.46, 2.70),
                                  (62.60, 2.46, 0.0)], 0.032, zinc)
# porte de service entrouverte sur la lumiere, avec chatiere
boxes("JD_Porte_Cadre", [(59.66, 59.74, 2.44, 2.52, 0, 2.05), (60.52, 60.60, 2.44, 2.52, 0, 2.05),
                         (59.66, 60.60, 2.44, 2.52, 2.05, 2.15)], pierre, b=0.008)
box("JD_Porte_Battant", 59.74, 60.52, 2.47, 2.50, 0.0, 2.05, porte_m, b=0.006)
box("JD_Porte_Vitre", 59.86, 60.40, 2.462, 2.47, 1.05, 1.88, vitre_chaude)
boxes("JD_Porte_Petits_Bois", [(60.115, 60.145, 2.455, 2.462, 1.05, 1.88), (59.86, 60.40, 2.455, 2.462, 1.45, 1.48)],
      porte_m)
box("JD_Chatiere_Cadre", 59.95, 60.31, 2.455, 2.47, 0.05, 0.40, blanc, b=0.01)
box("JD_Chatiere_Trou", 59.99, 60.27, 2.45, 2.456, 0.09, 0.36, vitre_chaude)
box("JD_Porte_Seuil", 59.64, 60.62, 2.30, 2.50, 0.0, 0.045, pierre, b=0.01)
# fenetre a jardiniere
box("JD_Fenetre_Aile_Vitre", 61.55, 62.20, 2.488, 2.50, 1.12, 2.05, vitre_chaude)
boxes("JD_Fenetre_Aile_Cadre", [(61.47, 61.55, 2.44, 2.52, 1.08, 2.12), (62.20, 62.28, 2.44, 2.52, 1.08, 2.12),
                                (61.47, 62.28, 2.44, 2.52, 2.05, 2.14), (61.86, 61.89, 2.46, 2.49, 1.12, 2.05),
                                (61.55, 62.20, 2.46, 2.49, 1.55, 1.58)], pierre, b=0.006)
box("JD_Fenetre_Aile_Rebord", 61.40, 62.35, 2.30, 2.52, 1.02, 1.10, pierre, b=0.012)
box("JD_Jardiniere_Aile", 61.52, 62.22, 2.34, 2.46, 1.10, 1.22, M["terre"], b=0.01)
feuillage("JD_Jardiniere_Aile_Fleurs", [(61.65 + 0.12 * i, 2.40, 1.25) for i in range(5)], 14, 0.07, 0.07,
          plume[:2], fl=3, fl_r=0.016)
# lanterne et suspension fleurie
tube("JD_Lanterne_Bras", [(61.05, 2.50, 1.92), (61.05, 2.38, 2.02), (61.05, 2.28, 1.95)], 0.012, M["metal_n"])
cyl("JD_Lanterne_Verre", 61.05, 2.28, 1.68, 1.90, 0.055, ampoule, r2=0.075, seg=6)
cyl("JD_Lanterne_Chapeau", 61.05, 2.28, 1.90, 1.97, 0.10, M["metal_n"], r2=0.012, seg=6)
cyl("JD_Lanterne_Culot", 61.05, 2.28, 1.65, 1.68, 0.045, M["metal_n"], seg=6)
pot("JD_Suspension_Pot", 60.82, 2.38, 0.11, 0.16, h=1.55, fl=8)
feuillage("JD_Suspension_Retombee", [(60.78, 2.40, 1.50 - 0.13 * i) for i in range(4)], 10, 0.07, 0.07, plume[:2])

# ================================================================== PALISSADE, FACADE HAUTE, FENETRE DE FIN
def palissade(name, a, b2, y):
    lst, x = [], a
    while x < b2 - 0.09:
        lst.append((x, x + 0.11, y, y + 0.03, 0, rnd.uniform(0.98, 1.06)))
        x += 0.125
    lst += [(a, b2, y + 0.03, y + 0.06, 0.28, 0.34), (a, b2, y + 0.03, y + 0.06, 0.78, 0.84)]
    boxes(name, lst, bois, b=0.006)
palissade("JD_Palissade_Gauche", 62.55, 65.5, 3.35)
palissade("JD_Palissade_Droite", 69.5, X1, 3.35)
FA, FB = 65.45, 69.45
box("JD_Facade_Haute", FA, FB, 2.62, 2.95, 0.0, 4.4, crepi_f)
box("JD_Facade_Soubassement", FA, FB, 2.59, 2.62, 0.0, 0.30, pierre, b=0.008)

def treillis(name, a, b2, h0, h1, y):
    cu_pas = 0.22
    diag = []
    k = a - (h1 - h0)
    while k < b2:
        for sens in (1, -1):
            xa = k if sens == 1 else k + (h1 - h0)
            xb = k + (h1 - h0) if sens == 1 else k
            ta = max(0.0, min(1.0, (a - xa) / (xb - xa))), max(0.0, min(1.0, (b2 - xa) / (xb - xa)))
            t0, t1 = min(ta), max(ta)
            if t1 - t0 > 0.05:
                diag.append([(xa + (xb - xa) * t, y, h0 + (h1 - h0) * t) for t in (t0, t1)])
        k += cu_pas
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions, cu.bevel_depth, cu.bevel_resolution, cu.use_fill_caps = "3D", 0.009, 0, True
    for d in diag:
        add_spline(cu, d, order=2)
    cu.materials.append(treillis_m)
    link(bpy.data.objects.new(name, cu))
    boxes(name + "_Cadre", [(a, b2, y - 0.012, y + 0.012, h0 - 0.02, h0 + 0.02),
                            (a, b2, y - 0.012, y + 0.012, h1 - 0.02, h1 + 0.02),
                            (a - 0.02, a + 0.02, y - 0.012, y + 0.012, h0, h1),
                            (b2 - 0.02, b2 + 0.02, y - 0.012, y + 0.012, h0, h1)], treillis_m)

treillis("JD_Treillis_Bas", 65.75, 66.55, 0.35, 2.95, 2.58)
treillis("JD_Treillis_Fenetre", 67.15, 68.85, 1.30, 2.60, 2.58)
feuillage("JD_Rosier_Treillis", [(66.15 + 0.28 * math.sin(i * 1.7), 2.55, 0.35 + 0.16 * i) for i in range(17)], 34,
          0.17, 0.09, plume[:2], fl=2, fl_r=0.026)
feuillage("JD_Rosier_Fenetre", [(67.2 + 0.2 * i, 2.54, 2.48 + 0.09 * math.sin(i * 2.1)) for i in range(9)] +
          [(68.75 + 0.06 * math.sin(i), 2.54, 2.40 - 0.2 * i) for i in range(6)], 34, 0.15, 0.09, plume[:2], fl=2,
          fl_r=0.026)
# gouttiere (G1) : descente en zinc avec colliers
tube("JD_Gouttiere", [(66.70, 2.55, 4.4), (66.70, 2.46, 4.0), (66.70, 2.46, 0.22), (66.74, 2.40, 0.08),
                      (66.90, 2.32, 0.05)], 0.045, zinc, order=2)
for k, h in enumerate((0.45, 1.15, 1.85, 2.45, 3.35)):
    cyl("JD_Gouttiere_Collier_%d" % k, 66.70, 2.46, h, h + 0.05, 0.056, M["metal_n"])
    box("JD_Gouttiere_Patte_%d" % k, 66.68, 66.72, 2.49, 2.62, h + 0.01, h + 0.04, M["metal_n"])
tube("JD_Gouttiere_Crochet", [(66.70, 2.42, 2.45), (66.72, 2.22, 2.47), (66.72, 2.15, 2.42)], 0.012, M["laiton"])
# fenetre de la chambre : l'arrivee
WA, WB, WH0, WH1 = 67.25, 68.65, 2.75, 3.75
box("JD_Fenetre_Fin_Piece", WA, WB, 2.612, 2.62, WH0, WH1, vitre_chaude)
boxes("JD_Fenetre_Fin_Cadre", [(WA - 0.07, WA, 2.50, 2.63, WH0, WH1 + 0.08), (WB, WB + 0.07, 2.50, 2.63, WH0, WH1 + 0.08),
                               (WA, WB, 2.50, 2.63, WH1, WH1 + 0.08), (67.93, 67.97, 2.56, 2.60, WH0, WH1),
                               (WA, WB, 2.57, 2.60, 3.45, 3.48)], pierre, b=0.006)
box("JD_Fenetre_Fin_Rebord", WA - 0.35, WB + 0.12, 2.02, 2.62, WH0 - 0.05, WH0, pierre, b=0.012)
for k, a in enumerate((WA - 0.40, WB + 0.10)):
    box("JD_Volet_%d" % k, a, a + 0.30, 2.55, 2.60, WH0 + 0.02, WH1, volet, b=0.008)
    boxes("JD_Volet_%d_Lames" % k, [(a + 0.03, a + 0.27, 2.535, 2.55, WH0 + 0.1 + 0.09 * i, WH0 + 0.14 + 0.09 * i)
                                    for i in range(9)], volet)
# silhouettes dans la chambre et rideaux
boxes("JD_Chambre_Silhouettes", [(67.35, 67.60, 2.603, 2.61, 2.75, 2.98), (68.20, 68.60, 2.603, 2.61, 2.75, 2.92),
                                 (68.25, 68.45, 2.603, 2.61, 3.18, 3.42)], silh)
curtain("JD_Rideau_G", WA + 0.02, WA + 0.24, 2.58, WH1, WH0 + 0.02, 2.5, 0.015, M["velours"], seed=2)
curtain("JD_Rideau_D", WB - 0.24, WB - 0.02, 2.58, WH1, WH0 + 0.02, 2.5, 0.015, M["velours"], seed=3)
# corniche et tablettes de la boucle haute
box("JD_Corniche", 66.78, 69.10, 2.02, 2.62, 2.06, 2.10, pierre, b=0.008)
for k, x in enumerate((67.0, 67.9, 68.95)):
    box("JD_Corniche_Console_%d" % k, x, x + 0.07, 2.36, 2.62, 1.90, 2.06, pierre, b=0.015)
for name, a, b2, h in [("JD_Tablette_Haute", 69.55, 70.15, 1.85), ("JD_Tablette_Nichoir", 70.55, 71.15, 1.55)]:
    box(name, a, b2, 2.02, 2.36, h - 0.035, h, bois, b=0.006)
    cx = (a + b2) / 2
    box(name + "_Poteau", cx - 0.025, cx + 0.025, 2.37, 2.42, 0.0, h - 0.035, bois, b=0.006)
box("JD_Nichoir", 71.02, 71.18, 2.38, 2.50, 1.55, 1.75, M["peint_m"], b=0.008)
prisme("JD_Nichoir_Toit", [(70.99, 1.74), (71.10, 1.85), (71.21, 1.74)], 2.36, 2.52, tuile)
disque("JD_Nichoir_Trou", 71.10, 2.375, 1.66, 0.026, encre)

# ================================================================== POTS, ARROSOIR, TUYAU, VELO, ARROSEUR
use("MOB")
pot("JD_Pot_Marche_1", 60.85, 2.17, 0.11, 0.18, plante=False)
box("JD_Pot_Marche_1_Soucoupe", 60.73, 60.97, 2.05, 2.29, 0.165, 0.18, M["terre"], b=0.006)
pot("JD_Pot_Marche_2", 61.25, 2.18, 0.14, 0.36, plante=False)
box("JD_Pot_Marche_2_Planche", 61.08, 61.42, 2.04, 2.30, 0.34, 0.36, bois, b=0.004)
for k, (x, y, r, h) in enumerate([(60.80, 2.42, 0.10, 0.18), (61.62, 2.38, 0.17, 0.34), (62.05, 2.40, 0.13, 0.26),
                                  (62.40, 2.36, 0.15, 0.30), (64.75, 2.95, 0.18, 0.34)]):
    pot("JD_Pot_Fleuri_%d" % k, x, y, r, h, fl=14)
# arrosoir en zinc
lathe("JD_Arrosoir_Corps", [(0, 0), (0.13, 0), (0.135, 0.02), (0.125, 0.27), (0.132, 0.29), (0.11, 0.30), (0, 0.30)],
      61.90, 2.16, 0.0, zinc, seg=36)
tube("JD_Arrosoir_Bec", [(62.00, 2.16, 0.07), (62.15, 2.16, 0.20), (62.30, 2.16, 0.33)], 0.022, zinc, order=2)
cyl("JD_Arrosoir_Pomme", 62.31, 2.16, 0.31, 0.36, 0.022, zinc, r2=0.05)
tube("JD_Arrosoir_Anse", [(61.80, 2.16, 0.27), (61.76, 2.16, 0.45), (61.90, 2.16, 0.47), (62.00, 2.16, 0.30)], 0.013,
     zinc)
tube("JD_Arrosoir_Poignee", [(61.80, 2.16, 0.27), (61.70, 2.16, 0.20), (61.70, 2.16, 0.08), (61.79, 2.16, 0.05)],
     0.012, zinc)
# tuyau d'arrosage serpentant jusqu'a l'arroseur
tube("JD_Tuyau", [(59.8, 1.3, 0.02), (60.6, 1.0, 0.022), (61.5, 1.45, 0.022), (62.5, 1.15, 0.022), (63.0, 0.55, 0.022),
                  (62.2, 0.15, 0.022), (62.6, -0.35, 0.022), (63.8, -0.2, 0.025)], 0.02, tuyau)
tube("JD_Tuyau_Raccord", [(63.75, -0.205, 0.025), (63.95, -0.17, 0.025)], 0.028, orange, order=2)
tube("JD_Tuyau_Arroseur", [(59.7, 3.0, 0.02), (61.9, 2.9, 0.02), (63.6, 2.85, 0.02), (64.6, 2.45, 0.02),
                           (65.20, 2.28, 0.02)], 0.016, tuyau)
# velo couche : la roue avant relevee fait tremplin
def roue(name, cx, cy, ch, r, rx, ry):
    R = Matrix.Rotation(ry, 3, "Y") @ Matrix.Rotation(rx, 3, "X")
    c = Vector((cx, cy, ch))
    def cercle(rr, n=28):
        return [tuple(c + R @ Vector((rr * math.cos(2 * math.pi * i / n), rr * math.sin(2 * math.pi * i / n), 0)))
                for i in range(n)]
    tube(name + "_Pneu", cercle(r), 0.027, pneu, cyclic=True)
    tube(name + "_Jante", cercle(r - 0.035), 0.008, M["chrome"], cyclic=True)
    for i, p in enumerate(cercle(r - 0.035, 12)):
        tube("%s_Rayon_%02d" % (name, i), [tuple(c), p], 0.0025, M["chrome"], order=2, res=1)
    sphere(name + "_Moyeu", cx, cy, ch, (0.028, 0.028, 0.022), M["chrome"], seg=12)
    return tuple(c)

av = roue("JD_Velo_Roue_Avant", 64.20, 2.15, 0.13, 0.25, 0.0, math.radians(-22))
ar = roue("JD_Velo_Roue_Arriere", 63.20, 2.22, 0.07, 0.25, math.radians(6), math.radians(8))
pedalier, selle, direction = (63.62, 2.12, 0.07), (63.45, 2.00, 0.22), (63.95, 2.00, 0.25)
for i, (a, b2) in enumerate([(ar, pedalier), (pedalier, selle), (selle, ar), (pedalier, direction),
                             (selle, direction), (direction, av)]):
    tube("JD_Velo_Cadre_%d" % i, [a, b2], 0.02, bleu_velo, order=2)
tube("JD_Velo_Potence", [direction, (64.00, 1.93, 0.36)], 0.013, M["chrome"], order=2)
tube("JD_Velo_Guidon", [(63.86, 1.82, 0.38), (63.96, 1.88, 0.37), (64.00, 1.93, 0.36), (64.06, 2.08, 0.37),
                        (64.00, 2.20, 0.40)], 0.012, M["chrome"])
tube("JD_Velo_Poignee_G", [(63.86, 1.82, 0.38), (63.92, 1.85, 0.376)], 0.02, rouge, order=2)
tube("JD_Velo_Poignee_D", [(64.00, 2.20, 0.40), (64.04, 2.14, 0.385)], 0.02, rouge, order=2)
sphere("JD_Velo_Selle", 63.43, 1.99, 0.245, (0.09, 0.045, 0.025), M["plast_n"], seg=16)
disque("JD_Velo_Plateau", 63.62, 2.10, 0.075, 0.055, M["metal_n"])
tube("JD_Velo_Manivelle", [(63.62, 2.09, 0.075), (63.70, 2.07, 0.03)], 0.01, M["chrome"], order=2)
box("JD_Velo_Pedale", 63.67, 63.75, 2.02, 2.09, 0.015, 0.04, rouge, b=0.005)
# arroseur
cyl("JD_Arroseur_Pied", 65.25, 2.28, 0.0, 0.03, 0.09, M["metal_n"])
cyl("JD_Arroseur_Tige", 65.25, 2.28, 0.03, 0.14, 0.018, M["laiton"])
sphere("JD_Arroseur_Tete", 65.25, 2.28, 0.15, (0.045, 0.045, 0.028), tuyau, seg=16)
bm = bmesh.new()
for j in range(13):
    a = math.radians(-72 + 12 * j)
    portee = 0.85 + 0.12 * (j % 2)
    for i in range(2, 30):
        t = i / 29
        p = Vector((65.25 + math.sin(a) * portee * t, 2.34 + 0.10 * t * math.cos(j * 2.0),
                    F + 0.16 + 2.2 * math.cos(a) * t - 1.9 * t * t))
        r = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=rnd.uniform(0.004, 0.009))
        bmesh.ops.translate(bm, vec=p + Vector((rnd.uniform(-0.01, 0.01), 0, rnd.uniform(-0.01, 0.01))),
                            verts=r["verts"])
mk("JD_Arroseur_Gouttes", bm, eau, smooth=True)

# ================================================================== CAGETTES, POUBELLES, DONS, BENNE
for name, a, b2, h1 in [("JD_Cagette", 67.65, 68.05, 0.36), ("JD_Composteur", 68.15, 68.60, 0.70)]:
    lst = [(a, b2, 2.01, 2.04, 0.02 + i * (h1 - 0.04) / 4, 0.02 + (i + 0.75) * (h1 - 0.04) / 4) for i in range(4)]
    lst += [(a + 0.02, b2 - 0.02, 2.04, 2.34, 0.0, h1 - 0.03), (a, b2, 2.00, 2.36, h1 - 0.03, h1)]
    boxes(name, lst, bois, b=0.006)

def poubelle(name, a, b2, h1, m):
    bm = bmesh.new()
    pts = []
    for (h, rentre) in ((0.07, 0.04), (h1 - 0.08, 0.0)):
        pts.append([bm.verts.new((x, y, F + h)) for x, y in
                    ((a + rentre, 1.97 + rentre), (b2 - rentre, 1.97 + rentre), (b2 - rentre, 2.46), (a + rentre, 2.46))])
    bm.faces.new(list(reversed(pts[0])))
    bm.faces.new(pts[1])
    for k in range(4):
        j = (k + 1) % 4
        bm.faces.new((pts[0][k], pts[0][j], pts[1][j], pts[1][k]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bev(mk(name + "_Cuve", bm, m), 0.025, 3)
    box(name + "_Couvercle", a - 0.03, b2 + 0.03, 1.93, 2.49, h1 - 0.08, h1, m, b=0.025, seg=3)
    box(name + "_Poignee", a + 0.06, b2 - 0.06, 1.91, 1.94, h1 - 0.13, h1 - 0.095, m, b=0.012)
    for k, x in enumerate((a + 0.09, b2 - 0.09)):
        disque("%s_Roue_%d" % (name, k), x, 2.02, 0.075, 0.075, pneu, ep=0.05)

poubelle("JD_Poubelle_Verte", 68.75, 69.25, 1.02, bac_v)
poubelle("JD_Poubelle_Noire", 69.35, 69.85, 1.06, bac_n)
texte("JD_Poubelle_Verte_Logo", "♻", 69.0, 1.962, 0.62, 0.22, blanc)
# carton des DONS
box("JD_Carton_DONS", 70.00, 70.80, 1.95, 2.45, 0.0, 0.80, carton, b=0.012)
box("JD_Carton_DONS_Ruban", 70.34, 70.46, 1.945, 1.951, 0.66, 0.80, M["velours_f"])
texte("JD_Carton_DONS_Texte", "DONS", 70.40, 1.944, 0.50, 0.21, encre)
tube("JD_Carton_DONS_Coeur", [(70.40, 1.94, 0.20), (70.30, 1.94, 0.29), (70.31, 1.94, 0.36), (70.37, 1.94, 0.36),
                              (70.40, 1.94, 0.31), (70.43, 1.94, 0.36), (70.49, 1.94, 0.36), (70.50, 1.94, 0.29),
                              (70.40, 1.94, 0.20)], 0.007, encre, order=2)
for k, (a, b2) in enumerate([((69.99, 1.80), (70.00, 0.80)), ((70.80, 0.80), (70.81, 1.80))]):
    prisme("JD_Carton_DONS_Rabat_%d" % k, [(70.00, 0.80), (69.86, 0.70), (69.87, 0.685), (70.01, 0.785)] if k == 0 else
           [(70.80, 0.80), (70.79, 0.785), (70.93, 0.685), (70.94, 0.70)], 1.95, 2.45, carton)
# contenu : peluche, vetements et lampe, au fond (le dessus du carton reste praticable)
for n, x, y, h, rr, m in [("Ventre", 70.16, 2.38, 0.88, (0.09, 0.07, 0.10), M["peluche"]),
                          ("Tete", 70.16, 2.36, 1.01, (0.07, 0.065, 0.065), M["peluche"]),
                          ("Museau", 70.16, 2.30, 0.995, (0.03, 0.02, 0.022), M["peluche_c"]),
                          ("Oreille_G", 70.105, 2.36, 1.07, (0.028, 0.02, 0.028), M["peluche"]),
                          ("Oreille_D", 70.215, 2.36, 1.07, (0.028, 0.02, 0.028), M["peluche"])]:
    sphere("JD_Ours_" + n, x, y, h, rr, m, seg=16)
for k, m in enumerate((M["prune"], M["corail"], M["poire"])):
    cushion("JD_DONS_Vetement_%d" % k, 70.38 + 0.13 * k, 2.38, 0.83, 0.20, 0.14, 0.08, m, seed=40 + k, noise=0.012,
            puff=0.5)
cyl("JD_DONS_Lampe_Pied", 70.74, 2.40, 0.80, 1.00, 0.012, M["laiton"])
cyl("JD_DONS_Lampe_Abatjour", 70.74, 2.40, 0.96, 1.09, 0.09, M["peluche_c"], r2=0.05)
# benne roulante bleue
box("JD_Benne_Cuve", 71.30, 72.50, 1.96, 2.55, 0.14, 1.14, bac_b, b=0.03, seg=3)
box("JD_Benne_Couvercle", 71.26, 72.54, 1.92, 2.58, 1.14, 1.22, bac_n, b=0.025, seg=3)
boxes("JD_Benne_Nervures", [(x, x + 0.03, 1.94, 1.96, 0.18, 1.10) for x in (71.34, 71.88, 72.43)], bac_b, b=0.006)
for k, x in enumerate((71.45, 72.35)):
    disque("JD_Benne_Roue_%d" % k, x, 2.02, 0.09, 0.09, pneu, ep=0.06)
box("JD_Benne_Balise", 71.45, 71.57, 1.935, 1.94, 0.35, 0.90, blanc)
for k in range(4):
    prisme("JD_Benne_Balise_Bande_%d" % k, [(71.45, 0.37 + 0.13 * k), (71.57, 0.44 + 0.13 * k),
                                            (71.57, 0.50 + 0.13 * k), (71.45, 0.43 + 0.13 * k)], 1.930, 1.936, rouge)
box("JD_Benne_Affiche", 71.70, 71.82, 1.953, 1.958, 0.78, 0.95, blanc)
texte("JD_Benne_Affiche_Chat", "=^.^=", 71.76, 1.949, 0.86, 0.035, encre)
texte("JD_Benne_Texte", "DÉPART\nMARDI", 72.14, 1.952, 0.62, 0.11, blanc)

# ================================================================== VEGETATION, VOISINAGE, CIEL
use("ACC")
feuillage("JD_Massif_Aile", [(x, 2.46, 0.10) for x in (60.7, 61.45, 61.8, 62.2)], 30, 0.13, 0.09, plume[:2], fl=7,
          fl_r=0.022)
feuillage("JD_Massif_Palissade", [(x / 10, 3.22, 0.14) for x in range(627, 655, 4)], 40, 0.18, 0.11, plume[:2], fl=4,
          fl_r=0.026)
feuillage("JD_Haie_Palissade", [(x / 10, 3.22, 0.16) for x in range(697, 755, 5)], 40, 0.20, 0.11,
          [M["feuille"]], fl=1)
feuillage("JD_Lierre_Aile", [(59.7 + 0.1 * math.sin(i), 2.50, 2.9 - 0.14 * i) for i in range(5)] +
          [(60.0 + 0.22 * i, 2.40, 3.06) for i in range(5)], 22, 0.12, 0.08, [M["feuille"]])
for k, (x, h) in enumerate([(69.75, 1.42), (69.98, 1.62), (70.25, 1.50), (70.45, 1.30), (62.9, 1.15)]):
    y = 3.18 + 0.03 * (k % 3)
    tube("JD_Tournesol_%d_Tige" % k, [(x, y, 0), (x + 0.03, y, h * 0.5), (x, y, h)], 0.012, M["tige"])
    bm = bmesh.new()
    for i in range(14):
        a = i * 2 * math.pi / 14
        bm_leaf(bm, (x, y - 0.02, F + h), (math.cos(a), -0.1, math.sin(a)), 0.11, 0.04, droop=0.0, cup=0.2, n=4,
                side=Vector((-math.sin(a), 0, math.cos(a))))
    mk("JD_Tournesol_%d_Petales" % k, bm, fleurs[3], smooth=True)
    disque("JD_Tournesol_%d_Coeur" % k, x, y - 0.02, h, 0.045, coeur)
    feuillage("JD_Tournesol_%d_Feuilles" % k, [(x, y, h * 0.55)], 6, 0.05, 0.12, [M["feuille2"]])
# maisons voisines en silhouette, avec quelques fenetres allumees
for k, (a, b2, h, y) in enumerate([(62.4, 64.6, 1.45, 4.9), (69.3, 71.2, 1.60, 4.7), (71.5, 72.9, 1.25, 5.1),
                                   (73.3, 75.4, 1.40, 4.8)]):
    box("JD_Voisin_%d" % k, a, b2, y, y + 0.1, 0.0, h, silh)
    prisme("JD_Voisin_%d_Toit" % k, [(a - 0.12, h), ((a + b2) / 2, h + 0.65), (b2 + 0.12, h)], y - 0.04, y + 0.1, silh2)
    box("JD_Voisin_%d_Cheminee" % k, a + 0.35, a + 0.55, y - 0.02, y + 0.05, h + 0.15, h + 0.75, silh)
    boxes("JD_Voisin_%d_Fenetres" % k, [(a + 0.25 + 0.55 * i, a + 0.42 + 0.55 * i, y - 0.006, y, h - 0.42, h - 0.18)
                                        for i in range(int((b2 - a) / 0.6))], vitre_chaude)
    tube("JD_Voisin_%d_Antenne" % k, [(b2 - 0.4, y, h + 0.4), (b2 - 0.4, y, h + 0.95)], 0.008, silh2, order=2)
    tube("JD_Voisin_%d_Antenne_T" % k, [(b2 - 0.52, y, h + 0.9), (b2 - 0.28, y, h + 0.9)], 0.006, silh2, order=2)
tube("JD_Lampadaire", [(72.7, 4.3, 0.0), (72.7, 4.3, 2.75), (72.55, 4.3, 2.92), (72.38, 4.3, 2.84)], 0.025, silh2)
sphere("JD_Lampadaire_Globe", 72.37, 4.3, 2.77, (0.07, 0.07, 0.06), ampoule, seg=12)
box("JD_Ciel", X0, X1 + 1.5, 5.60, 5.62, -0.3, 6.0, ciel)
disque("JD_Soleil", 72.95, 5.55, 1.95, 0.34, soleil, seg=48)
for k, (x, h, rx, rz) in enumerate([(63.5, 3.6, 1.3, 0.09), (70.4, 3.15, 1.5, 0.11), (72.8, 2.55, 1.1, 0.07),
                                    (71.6, 4.1, 1.7, 0.15), (74.2, 3.5, 1.2, 0.08), (64.6, 2.5, 0.9, 0.06)]):
    for i in range(4):
        sphere("JD_Nuage_%d_%d" % (k, i), x + (i - 1.5) * rx * 0.45, 5.58 - 0.002 * i, h + rnd.uniform(-0.07, 0.07),
               (rx * rnd.uniform(0.3, 0.55), 0.012, rz * rnd.uniform(0.6, 1.2)), nuage, seg=16)
for k, (x, h) in enumerate([(70.9, 2.55), (71.35, 2.75), (71.7, 2.40), (72.1, 2.62)]):
    tube("JD_Oiseau_%d" % k, [(x - 0.09, 5.4, h + 0.03), (x - 0.04, 5.4, h + 0.05), (x, 5.4, h),
                              (x + 0.04, 5.4, h + 0.05), (x + 0.09, 5.4, h + 0.03)], 0.011, silh2)
# feuilles mortes autour de la benne
bm = bmesh.new()
for i in range(260):
    x, y = rnd.uniform(70.2, 74.0), rnd.uniform(0.9, 2.0)
    a = rnd.uniform(0, 6.28)
    bm_leaf(bm, (x, y, F + 0.012 + rnd.uniform(0, 0.012)), (math.cos(a), math.sin(a), 0.05), 0.055, 0.035,
            droop=0.05, cup=0.15, n=3, mi=rnd.randrange(2))
mk("JD_Feuilles_Mortes", bm, [orange, M["velours_f"]], smooth=True)

# premier plan (bas, ne cache pas le couloir de jeu)
use("AV")
feuillage("JD_Avant_Touffes", [(x, rnd.uniform(0.35, 0.9), 0.02) for x in (59.9, 61.2, 62.0, 65.4, 67.3, 69.0)], 30,
          0.11, 0.09, plume[:2], fl=2, fl_r=0.018)
pot("JD_Avant_Pot", 60.4, 0.65, 0.13, 0.22, fl=10)

# ================================================================== LUMIERES (locales : pas de soleil global)
use("LUM")
def light(name, kind, x, y, h, energy, color, size=None, size_y=None, soft=None, target=None):
    ld = bpy.data.lights.new(name, kind)
    ld.energy, ld.color = energy, color
    if kind == "AREA":
        ld.shape, ld.size, ld.size_y = "RECTANGLE", size, size_y or size
    if soft is not None:
        ld.shadow_soft_size = soft
    ob = link(bpy.data.objects.new(name, ld))
    ob.location = (x, y, F + h)
    if target:
        ob.rotation_euler = (Vector((target[0], target[1], F + target[2])) - ob.location).to_track_quat("-Z", "Y").to_euler()
    return ob

light("JD_LUM_Couchant", "AREA", 75.3, -0.6, 2.4, 520, (1.0, 0.42, 0.10), size=1.8, target=(68.0, 2.3, 0.4))
light("JD_LUM_Couchant_Contre", "AREA", 69.0, 4.2, 3.2, 260, (1.0, 0.36, 0.12), size=9.0, size_y=0.8,
      target=(68.0, 1.8, 0.0))
light("JD_LUM_Ciel_Violet", "AREA", 67.5, -1.2, 4.6, 240, (0.48, 0.42, 1.0), size=15.0, size_y=2.5,
      target=(67.5, 2.2, 0.0))
light("JD_LUM_Lanterne", "POINT", 61.05, 2.16, 1.78, 40, (1.0, 0.55, 0.18), soft=0.06)
light("JD_LUM_Porte", "AREA", 60.12, 2.30, 0.9, 28, (1.0, 0.55, 0.20), size=0.5, size_y=1.1, target=(60.12, 0.5, 0.2))
light("JD_LUM_Fenetre_Aile", "AREA", 61.9, 2.28, 1.6, 14, (1.0, 0.55, 0.20), size=0.6, target=(61.9, 0.5, 0.9))
light("JD_LUM_Fenetre_Fin", "AREA", 67.95, 2.35, 3.25, 18, (1.0, 0.58, 0.22), size=1.2, size_y=0.8,
      target=(67.95, 0.8, 2.4))
light("JD_LUM_Chaude_Face", "AREA", 62.0, -1.4, 2.6, 150, (1.0, 0.60, 0.32), size=5.0, size_y=1.2,
      target=(64.5, 2.3, 0.2))
light("JD_LUM_Chaude_Face_D", "AREA", 72.5, -1.5, 2.4, 130, (1.0, 0.52, 0.24), size=4.0, size_y=1.2,
      target=(69.0, 2.3, 0.4))
light("JD_LUM_Arroseur", "POINT", 65.25, 2.05, 0.45, 12, (0.55, 0.75, 1.0), soft=0.1)

# ================================================================== CAMERAS
use("CAM")
def cam(name, x, h, lens=30, y=-0.10, clip=1.0):
    cd = bpy.data.cameras.new(name)
    cd.lens, cd.clip_start, cd.clip_end = lens, clip, 80
    ob = link(bpy.data.objects.new(name, cd))
    ob.location, ob.rotation_euler = (x, y, F + h), (math.radians(90), 0, 0)
    return ob

for n, x, h in [("Jeu_1_Porte_Pots", 61.2, 1.1), ("Jeu_2_Velo_Arroseur", 64.2, 1.0),
                ("Jeu_3_Gouttiere_Fenetre", 67.6, 2.0), ("Jeu_4_Poubelles_DONS", 70.4, 1.3)]:
    cam("JD_CAM_" + n, x, h)
cam("JD_CAM_Vue_Ensemble", 67.4, 1.75, lens=35, y=-6.6)

# ================================================================== PORTE-FENETRE DU SALON : degager le passage
vieux = bpy.data.collections.get("SAL_DECOR_PROVISOIRE_JARDIN") or bpy.data.collections.new("SAL_DECOR_PROVISOIRE_JARDIN")
if vieux.name not in bpy.context.scene.collection.children:
    bpy.context.scene.collection.children.link(vieux)          # hors de SAL_SALON : ne part plus a l'export
for o in [o for o in bpy.data.objects if o.name.startswith("SAL_Jardin_")]:
    for c in list(o.users_collection):
        c.objects.unlink(o)
    vieux.objects.link(o)
vieux.hide_viewport = vieux.hide_render = True

# ================================================================== GAMEPLAY (memes donnees que le verificateur)
DATA = {}
exec(open(os.path.join(HERE, "rework_layout.py"), encoding="utf-8").read().split("if __name__ ==")[0], DATA)
rapport = DATA["verifier"](DATA["JARDIN"])
src = open(os.path.join(HERE, "rework_gameplay.py"), encoding="utf-8").read()
tete, boucle = src.split("for (cle, piece, cgp, cmeca) in CIBLES:")
G = {}
debut = tete.index("DATA = {}")
fin = tete.index("def mat(")
exec(tete[:debut] + tete[fin:], G)                             # sans les chemins en dur du poste d'origine
G["CIBLES"] = [("JD", DATA["JARDIN"], "JD_40_GAMEPLAY", "JD_50_MECANISMES")]
exec("for (cle, piece, cgp, cmeca) in CIBLES:" + boucle, G)
for o in list(CTX["C"]["GP"].objects) + list(CTX["C"]["MECA"].objects):
    o.hide_render = True
print("jardin construit :", len(ROOT.all_objects), "objets")
print("\n".join(rapport[0]))
