# -*- coding: utf-8 -*-
"""Rework, etape 2 : architecture et nouveaux meubles de la cuisine (deplacee en X 29,0 -> 43,5).
Rejouable : supprime d'abord les objets etiquetes rw = "rw_cuisine". Ne touche pas aux meubles deplaces."""
import bpy, math, random
from mathutils import Vector, Matrix

TAG = "rw_cuisine"
for o in [o for o in bpy.data.objects if o.get("rw") == TAG]:
    bpy.data.objects.remove(o, do_unlink=True)
CTX = {"C": {k: bpy.data.collections[v] for k, v in [("ARCHI", "N3_10_ARCHI"), ("MOB", "N3_20_MOBILIER"),
                                                       ("ACC", "N3_30_ACCESSOIRES"), ("LUM", "N3_80_LUMIERES")]},
       "COL": "ARCHI", "TAG": TAG}
exec(open(r"C:\Users\eis95\Desktop\WSA501D\blender\niveaux\helpers_maison.py", encoding="utf-8").read())

def N(name):
    return bpy.data.materials[name]

X0, X1, YW, YF, H = 29.0, 43.5, 2.52, -2.30, 3.0
K = dict(teal=N("N3_Meuble_Sarcelle"), teal_f=N("N3_Meuble_Sarcelle_Fonce"), plan=N("N3_PlanTravail_Bois_Miel"),
         laiton=N("N3_Laiton"), chrome=N("N3_Chrome"), faience=N("N3_Faience_Blanche"), blanc=N("N3_Blanc_Laque"),
         rouge=N("N3_Rouge_Bonbon"), noir=N("N3_Noir_Brillant"), inox=N("N3_Inox_Brosse"), verre=N("N3_Verre"),
         bois=N("N3_Bois_Table"), jaune=N("N3_Plastique_Jaune"), rose=N("N3_Plastique_Rose"),
         bleu=N("N3_Gamelle_Bleue"), vert=N("N3_Plante_Verte"), terre=N("N3_Terre_Cuite"),
         mur=bpy.data.materials.get("N2_Cuisine_Mur_Jaune") or N("N3_Mur_Jaune"),
         plafond=bpy.data.materials.get("N2_Plafond") or N("N3_Plafond"),
         frigo=bpy.data.materials.get("N2_Cuisine_Frigo_Creme") or N("N3_Blanc_Laque"),
         dam=[bpy.data.materials.get("N2_Cuisine_Carrelage_Damier_Fonce") or N("N3_Carrelage_Fonce"),
              bpy.data.materials.get("N2_Cuisine_Carrelage_Damier_Clair") or N("N3_Carrelage_Clair")],
         ciel=mat_gradient("N3_Ciel_Aube_Rework", [(0.0, (1.0, 0.50, 0.22)), (0.4, (0.95, 0.35, 0.40)),
                                                   (0.75, (0.35, 0.18, 0.55)), (1.0, (0.06, 0.06, 0.25))], 4.0),
         chaud=mat("N3_Plaque_Chaude", (0.9, 0.1, 0.02), 0.4, emit=(1.0, 0.12, 0.02), strength=6.0),
         led=bpy.data.materials.get("N3_LED_Chaude"))

# ================================================================== ARCHITECTURE
COL = CTX["COL"] = "ARCHI"
bm = bmesh.new()
T = 0.25
j = 0
y = YF
while y < YW - 1e-6:
    i = 0
    x = X0
    while x < X1 - 1e-6:
        x2, y2 = min(x + T, X1), min(y + T, YW)
        vs = [bm.verts.new((x, y, F)), bm.verts.new((x2, y, F)), bm.verts.new((x2, y2, F)), bm.verts.new((x, y2, F))]
        bm.faces.new(vs).material_index = (i + j) % 2
        x += T
        i += 1
    y += T
    j += 1
mk("N3_Sol_Damier", bm, K["dam"])
WX0, WX1, WH0, WH1 = 34.15, 35.15, 1.12, 2.05          # fenetre au-dessus de l'evier
PD0, PD1 = 41.65, 42.55                                # porte de service (chatiere)
boxes("N3_Mur_Fond", [(X0 - 0.12, WX0, YW, YW + 0.12, 0, H), (WX1, PD0, YW, YW + 0.12, 0, H),
                      (PD1, X1 + 0.12, YW, YW + 0.12, 0, H), (WX0, WX1, YW, YW + 0.12, 0, WH0),
                      (WX0, WX1, YW, YW + 0.12, WH1, H), (PD0, PD1, YW, YW + 0.12, 2.05, H)], K["mur"])
boxes("N3_Mur_Gauche", [(X0 - 0.12, X0, YF, 1.35, 0, H), (X0 - 0.12, X0, 2.40, YW, 0, H),
                        (X0 - 0.12, X0, 1.35, 2.40, 2.10, H)], K["mur"])
boxes("N3_Mur_Droit_Baie", [(X1, X1 + 0.12, YF, 0.30, 0, H), (X1, X1 + 0.12, 0.30, YW, 2.30, H)], K["mur"])
boxes("N3_Mur_Facade", [(X0 - 0.12, 36.0, YF - 0.12, YF, 0, H), (38.0, X1 + 0.12, YF - 0.12, YF, 0, H),
                        (36.0, 38.0, YF - 0.12, YF, 0, 0.95), (36.0, 38.0, YF - 0.12, YF, 2.15, H)], K["mur"])
box("N3_Plafond", X0 - 0.12, X1 + 0.12, YF - 0.12, YW + 0.12, H, H + 0.06, K["plafond"])
boxes("N3_Plinthes", [(X0, 32.25, YW - 0.02, YW, 0, 0.08), (41.60, PD0, YW - 0.02, YW, 0, 0.08),
                      (PD1, 42.60, YW - 0.02, YW, 0, 0.08), (X0, X0 + 0.02, YF, 1.35, 0, 0.08)], K["blanc"])
box("N3_Credence_Faience", 32.25, 41.60, YW - 0.01, YW, 0.90, 1.52, K["faience"])
# fenetre (aube) au-dessus de l'evier
boxes("N3_Fenetre_Cadre", [(WX0, WX1, YW + 0.02, YW + 0.10, WH0 - 0.02, WH0 + 0.02),
                           (WX0, WX1, YW + 0.02, YW + 0.10, WH1 - 0.03, WH1),
                           (WX0, WX0 + 0.04, YW + 0.02, YW + 0.10, WH0, WH1),
                           (WX1 - 0.04, WX1, YW + 0.02, YW + 0.10, WH0, WH1),
                           ((WX0 + WX1) / 2 - 0.015, (WX0 + WX1) / 2 + 0.015, YW + 0.04, YW + 0.08, WH0, WH1),
                           (WX0 - 0.03, WX1 + 0.03, YW - 0.08, YW + 0.02, WH0 - 0.03, WH0)], K["blanc"], b=0.004)
box("N3_Fenetre_Vitre", WX0 + 0.03, WX1 - 0.03, YW + 0.07, YW + 0.075, WH0, WH1, K["verre"])
box("N3_Dehors_Ciel", 33.4, 43.4, 3.40, 3.42, 0.5, 2.95, K["ciel"])
for k, (x, r) in enumerate([(33.9, 0.4), (34.7, 0.3), (35.6, 0.45), (41.6, 0.4), (42.4, 0.35)]):
    sphere("N3_Dehors_Haie_%d" % k, x, 3.25, 0.55, (r, 0.12, r * 0.9), N("SAL_Haie_Silhouette"), seg=16)
# porte de service vitree, avec chatiere (le chat sort par la)
CY0, CY1 = 41.99, 42.21
boxes("N3_Porte_Service_Battant", [(PD0, PD1, YW + 0.03, YW + 0.07, 0, 0.06), (PD0, CY0, YW + 0.03, YW + 0.07, 0.06, 0.28),
                                   (CY1, PD1, YW + 0.03, YW + 0.07, 0.06, 0.28),
                                   (PD0, PD1, YW + 0.03, YW + 0.07, 0.28, 1.15),
                                   (PD0, PD0 + 0.12, YW + 0.03, YW + 0.07, 1.15, 1.85),
                                   (PD1 - 0.12, PD1, YW + 0.03, YW + 0.07, 1.15, 1.85),
                                   (PD0, PD1, YW + 0.03, YW + 0.07, 1.85, 2.03)], K["blanc"], b=0.004)
box("N3_Porte_Service_Vitre", PD0 + 0.12, PD1 - 0.12, YW + 0.045, YW + 0.05, 1.15, 1.85, N("N3_Vitre_Aube"))
boxes("N3_Chatiere_Cadre", [(CY0 - 0.025, CY1 + 0.025, YW + 0.02, YW + 0.03, 0.035, 0.06),
                            (CY0 - 0.025, CY1 + 0.025, YW + 0.02, YW + 0.03, 0.28, 0.305),
                            (CY0 - 0.025, CY0, YW + 0.02, YW + 0.03, 0.06, 0.28),
                            (CY1, CY1 + 0.025, YW + 0.02, YW + 0.03, 0.06, 0.28)], N("N3_Gris_Plastique"), b=0.003)
box("N3_Chatiere_Rabat", CY0 + 0.005, CY1 - 0.005, YW + 0.05, YW + 0.055, 0.065, 0.275, N("N3_Chatiere_Rabat_Fume"))
box("N3_Chatiere_Lueur", CY0, CY1, YW + 0.09, YW + 0.10, 0.06, 0.28, N("N3_Aube_Dehors"))
sphere("N3_Porte_Service_Poignee", PD1 - 0.08, YW + 0.01, 1.00, (0.02, 0.02, 0.02), K["laiton"])
boxes("N3_Porte_Service_Chambranle", [(PD0 - 0.05, PD0, YW - 0.02, YW, 0, 2.10), (PD1, PD1 + 0.05, YW - 0.02, YW, 0, 2.10),
                                      (PD0 - 0.05, PD1 + 0.05, YW - 0.02, YW, 2.05, 2.10)], K["blanc"], b=0.003)
boxes("N3_Baie_Chambranle", [(X1 - 0.02, X1, 0.25, 0.30, 0, 2.35), (X1 - 0.02, X1, 0.25, YW, 2.30, 2.35)],
      K["blanc"], b=0.003)

# ================================================================== MOBILIER NEUF
COL = CTX["COL"] = "MOB"
# cuisiniere (plaques encore chaudes)
R0, R1 = 36.24, 37.04
box("N3_Cuisiniere_Corps", R0, R1, 1.92, YW, 0.0, 0.86, K["rouge"], b=0.02)
box("N3_Cuisiniere_Dessus", R0, R1, 1.90, YW, 0.86, 0.90, K["noir"], b=0.006)
box("N3_Cuisiniere_Dosseret", R0, R1, YW - 0.06, YW, 0.90, 1.05, K["rouge"], b=0.01)
box("N3_Cuisiniere_Four_Porte", R0 + 0.05, R1 - 0.05, 1.905, 1.92, 0.10, 0.62, K["noir"], b=0.006)
box("N3_Cuisiniere_Four_Vitre", R0 + 0.12, R1 - 0.12, 1.90, 1.905, 0.20, 0.52, K["verre"])
box("N3_Cuisiniere_Four_Poignee", R0 + 0.10, R1 - 0.10, 1.87, 1.89, 0.66, 0.68, K["chrome"], b=0.006)
for k, x in enumerate((36.36, 36.52, 36.76, 36.92)):
    c = cyl("N3_Cuisiniere_Bouton_%d" % k, 0, 0, -0.015, 0.015, 0.022, K["chrome"], seg=16)
    c.location, c.rotation_euler = (x, 1.90, F + 0.78), (math.radians(90), 0, 0)
    c.data.transform(Matrix.Translation((0, 0, -F)))
for k, (x, y, chaud) in enumerate([(36.44, 2.06, True), (36.84, 2.06, True), (36.44, 2.36, False), (36.84, 2.36, False)]):
    cyl("N3_Cuisiniere_Plaque_%d" % k, x, y, 0.90, 0.912, 0.085, K["chaud"] if chaud else K["noir"], seg=32)
# plan de travail C + caissons
C0, C1 = 37.04, 41.60
box("N3_Meubles_Bas_C_Caissons", C0, C1 - 0.04, 1.95, YW, 0.10, 0.86, K["teal"])
box("N3_Meubles_Bas_C_Socle", C0, C1 - 0.02, 2.01, YW, 0.0, 0.10, K["teal_f"])
box("N3_Meubles_Bas_C_Joue", C1 - 0.04, C1, 1.93, YW, 0.0, 0.86, K["teal"], b=0.004)
box("N3_PlanTravail_C", C0, C1 + 0.02, 1.89, YW, 0.86, 0.90, K["plan"], b=0.006)
fr, bt = [], []
for (a, b2) in [(C0, 37.65), (37.65, 38.25), (38.25, 38.85), (38.85, 39.45), (39.45, 40.05), (40.05, 40.65),
                (40.65, 41.20), (41.20, C1 - 0.04)]:
    a2, b3 = a + 0.01, b2 - 0.01
    fr += [(a2, b3, 1.93, 1.95, 0.12, 0.15), (a2, b3, 1.93, 1.95, 0.81, 0.84), (a2, a2 + 0.03, 1.93, 1.95, 0.12, 0.84),
           (b3 - 0.03, b3, 1.93, 1.95, 0.12, 0.84)]
    bt.append((b3 - 0.06, 1.92, 0.76))
boxes("N3_Meubles_Bas_C_Portes", fr, K["teal"], b=0.004)
for k, (x, y, h) in enumerate(bt):
    sphere("N3_Meubles_Bas_C_Bouton_%d" % k, x, y, h, (0.016, 0.016, 0.016), K["laiton"])
# etageres ouvertes (basse 1,55 / haute 2,20) + consoles
for (nom, a, b2, h) in [("Basse", 36.60, 41.10, 1.55), ("Haute", 36.80, 42.60, 2.20)]:
    box("N3_Etagere_Ouverte_" + nom, a, b2, 2.20, YW, h - 0.03, h, K["plan"], b=0.004)
    boxes("N3_Etagere_Ouverte_%s_Consoles" % nom, [(x, x + 0.02, 2.36, YW, h - 0.16, h - 0.03)
                                                  for x in (a + 0.12, (a + b2) / 2, b2 - 0.14)], K["laiton"])
# barre a ustensiles sous l'etagere haute + poele G2
box("N3_Barre_Ustensiles_G2", 36.25, 37.15, 2.44, 2.46, 2.04, 2.06, K["chrome"], b=0.004)
pa = lathe("N3_Poele_G2", [(0, 0), (0.10, 0), (0.12, 0.035), (0.115, 0.035), (0.095, 0.006), (0, 0.006)], 0, 0, 0,
           K["noir"], seg=40)
pa.data.transform(Matrix.Translation((0, 0, -F)))
pa.location, pa.rotation_euler = (36.45, 2.30, F + 1.83), (math.radians(80), 0, 0)
tube("N3_Poele_G2_Manche", [(36.45, 2.30, 1.96), (36.45, 2.36, 2.02), (36.45, 2.44, 2.05)], 0.009, K["noir"])
for k, (x, L) in enumerate([(36.75, 0.22), (36.95, 0.28)]):
    tube("N3_Ustensile_%d" % k, [(x, 2.44, 2.05), (x, 2.42, 2.05 - L)], 0.006, K["chrome"], order=2)
    sphere("N3_Ustensile_%d_Tete" % k, x, 2.42, 2.05 - L - 0.02, (0.03, 0.01, 0.035), K["chrome"], seg=12)
# frigo retro (on ne monte dessus que par l'etagere haute)
FR0, FR1 = 42.60, 43.30
box("N3_Frigo_Retro", FR0, FR1, 1.86, YW, 0.0, 1.80, K["frigo"], b=0.07, seg=4)
box("N3_Frigo_Retro_Joint", FR0 + 0.02, FR1 - 0.02, 1.855, 1.86, 1.18, 1.20, K["chrome"])
box("N3_Frigo_Retro_Poignee", FR0 + 0.06, FR0 + 0.09, 1.82, 1.85, 0.85, 1.12, K["chrome"], b=0.01)
box("N3_Frigo_Retro_Poignee_Haut", FR0 + 0.06, FR0 + 0.09, 1.82, 1.85, 1.30, 1.45, K["chrome"], b=0.01)
box("N3_Frigo_Dessin_Mon_Heros", 42.80, 43.08, 1.855, 1.86, 0.55, 0.90, N("SAL_Photo_3"))
for k, (x, h, m) in enumerate([(42.76, 0.98, "rouge"), (43.12, 0.95, "jaune"), (42.95, 1.40, "bleu"),
                               (43.15, 1.55, "vert"), (42.72, 1.62, "rose"), (43.02, 0.45, "jaune")]):
    c = cyl("N3_Frigo_Magnet_%d" % k, 0, 0, 0, 0.012, 0.025, K[m], seg=16, b=0.003)
    c.location, c.rotation_euler = (x, 1.86, F + h), (math.radians(90), 0, 0)
    c.data.transform(Matrix.Translation((0, 0, -F)))
# barriere bebe dans la baie (loquet en haut)
GB0, GB1 = 0.32, 2.45
lst = [(43.42, 43.48, GB0, GB1, 0.0, 0.03), (43.42, 43.48, GB0, GB1, 0.77, 0.80),
       (43.42, 43.48, GB0, GB0 + 0.04, 0.0, 0.80), (43.42, 43.48, GB1 - 0.04, GB1, 0.0, 0.80)]
y = GB0 + 0.07
while y < GB1 - 0.06:
    lst.append((43.435, 43.465, y, y + 0.018, 0.03, 0.77))
    y += 0.065
boxes("N3_Barriere_Bebe", lst, K["blanc"], b=0.003)
box("N3_Barriere_Loquet", 43.40, 43.50, LANE - 0.05, LANE + 0.05, 0.80, 0.86, K["bleu"], b=0.01)
box("N3_Barriere_Loquet_Levier", 43.43, 43.47, LANE - 0.015, LANE + 0.015, 0.86, 1.02, K["rouge"], b=0.008)

# ================================================================== ACCESSOIRES
COL = CTX["COL"] = "ACC"
box("N3_Boite_A_Pain", 40.85, 41.20, 2.05, 2.42, 0.90, 1.12, K["bois"], b=0.04, seg=3)
box("N3_Boite_A_Pain_Volet", 40.86, 41.19, 2.035, 2.05, 0.95, 1.08, K["jaune"], b=0.01)
for k, (h0, h1, m) in enumerate([(0.90, 1.11, "jaune"), (1.12, 1.32, "rose")]):
    cyl("N3_Bocal_Empile_%d" % k, 41.38, LANE, h0, h1, 0.095, K["verre"])
    cyl("N3_Bocal_Empile_%d_Contenu" % k, 41.38, LANE, h0 + 0.01, h0 + 0.14, 0.085, K[m], b=0)
    cyl("N3_Bocal_Empile_%d_Couvercle" % k, 41.38, LANE, h1, h1 + 0.02, 0.098, K["rouge"] if k else K["bleu"])
books_row("N3_Etagere_Basse_Livres_Cuisine", 38.00, 38.55, 2.32, 2.50, 1.55, 0.26, seed=31, gap=0.2)
books_row("N3_Etagere_Haute_Livres_Cuisine", 40.20, 40.70, 2.32, 2.50, 2.20, 0.24, seed=32, gap=0.2)
for k, (x, h, m) in enumerate([(37.10, 1.55, "jaune"), (37.40, 1.55, "rose"), (39.10, 1.55, "bleu"),
                               (39.40, 1.55, "vert"), (37.60, 2.20, "rouge"), (38.40, 2.20, "jaune"),
                               (41.60, 2.20, "bleu"), (42.10, 2.20, "rose")]):
    cyl("N3_Etagere_Pot_%d" % k, x, 2.40, h, h + 0.16, 0.055, K["verre"])
    cyl("N3_Etagere_Pot_%d_Couvercle" % k, x, 2.40, h + 0.16, h + 0.18, 0.057, K[m])
for k, x in enumerate((39.9, 41.0)):
    lathe("N3_Etagere_Plante_Pot_%d" % k, [(0, 0), (0.05, 0), (0.065, 0.11), (0.07, 0.12), (0, 0.105)], x, 2.40,
          1.55 if k == 0 else 2.20, K["terre"], seg=28)
    bm = bmesh.new()
    rnd = random.Random(40 + k)
    for i in range(10):
        a = rnd.uniform(0, 6.28)
        bm_leaf(bm, (x, 2.40, F + (1.55 if k == 0 else 2.20) + 0.12), (math.cos(a) * 0.6, -0.3 - 0.2 * rnd.random(),
                                                                      0.3 - 0.6 * rnd.random()),
                0.10, 0.05, droop=0.5, cup=0.2)
    mk("N3_Etagere_Plante_%d" % k, bm, K["vert"], smooth=True)
for k, x in enumerate((37.90, 38.08)):
    c = cyl("N3_Assiette_Debout_%d" % k, 0, 0, -0.008, 0.008, 0.11, N("N3_Blanc_Laque"), seg=32, b=0.004)
    c.location, c.rotation_euler = (x, 2.45, F + 2.31), (math.radians(80), 0, 0)
    c.data.transform(Matrix.Translation((0, 0, -F)))

# ================================================================== LUMIERES
COL = CTX["COL"] = "LUM"
def light(name, kind, x, y, h, energy, color, rot=(0, 0, 0), size=None, size_y=None, soft=None):
    ld = bpy.data.lights.new(name, kind)
    ld.energy, ld.color = energy, color
    if kind == "AREA":
        ld.shape, ld.size, ld.size_y = "RECTANGLE", size or 1.0, size_y or size or 1.0
    if soft is not None:
        ld.shadow_soft_size = soft
    ob = link(bpy.data.objects.new(name, ld))
    ob.location, ob.rotation_euler = (x, y, F + h), rot
    return ob
light("N3_LUM_Fenetre_Aube", "AREA", (WX0 + WX1) / 2, 3.0, 1.6, 60, (1.0, 0.50, 0.40), rot=(math.radians(-90), 0, 0),
      size=0.9, size_y=0.9)
light("N3_LUM_Porte_Service_Aube", "AREA", (PD0 + PD1) / 2, 2.95, 1.2, 70, (1.0, 0.50, 0.30),
      rot=(math.radians(-90), 0, 0), size=0.8, size_y=2.0)
light("N3_LUM_Plaques_Chaudes", "POINT", 36.64, 2.06, 0.98, 6, (1.0, 0.2, 0.05), soft=0.1)
light("N3_LUM_Etageres_LED", "AREA", 39.4, 2.40, 2.14, 30, (1.0, 0.65, 0.35), size=4.0, size_y=0.08)
light("N3_LUM_Ambiance_Cuisine", "AREA", 36.25, 0.1, H - 0.05, 220, (0.45, 0.38, 1.0), size=13.0, size_y=4.0)
for o in bpy.data.collections["N3_80_LUMIERES"].objects:
    if o.name == "N3_LUM_Ambiance_Indigo":
        o.data.energy = 60
print("cuisine construite :", sum(1 for o in bpy.data.objects if o.get("rw") == TAG), "objets")
