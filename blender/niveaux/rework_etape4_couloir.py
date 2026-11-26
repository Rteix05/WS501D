# -*- coding: utf-8 -*-
"""Rework, etape 4 : le COULOIR INFERIEUR (nouveau, X 17,5 -> 29,0) + connexions avec le N2.
Collection CI_COULOIR_INF. Rejouable (etiquette rw_couloir). La modification du N2 (ouverture du bas de
N2_MurDroit) n'est faite qu'une fois (drapeau de scene rework_n2_ouvert)."""
import bpy, math, random
from mathutils import Vector, Matrix

scn = bpy.context.scene
ROOT = "CI_COULOIR_INF"
SUBS = ["CI_10_ARCHI", "CI_20_MOBILIER", "CI_30_ACCESSOIRES", "CI_40_GAMEPLAY", "CI_50_MECANISMES", "CI_80_LUMIERES",
        "CI_90_CAMERAS"]
root = bpy.data.collections.get(ROOT)
if root is None:
    root = bpy.data.collections.new(ROOT)
    scn.collection.children.link(root)
for s in SUBS:
    if s not in bpy.data.collections:
        root.children.link(bpy.data.collections.new(s))

TAG = "rw_couloir"
for o in [o for o in bpy.data.objects if o.get("rw") == TAG]:
    bpy.data.objects.remove(o, do_unlink=True)
CTX = {"C": {"ARCHI": bpy.data.collections["CI_10_ARCHI"], "MOB": bpy.data.collections["CI_20_MOBILIER"],
             "ACC": bpy.data.collections["CI_30_ACCESSOIRES"], "LUM": bpy.data.collections["CI_80_LUMIERES"]},
       "COL": "ARCHI", "TAG": TAG}
exec(open(r"C:\Users\eis95\Desktop\WSA501D\blender\niveaux\helpers_maison.py", encoding="utf-8").read())

X0, X1, YW, YF, H = 17.50, 28.88, 2.45, -0.20, 3.60
carton = mat_pattern("CI_Carton", "noise", (0.55, 0.36, 0.18), (0.48, 0.30, 0.14), 30.0, 0.85, bump=0.05)
scotch = mat("CI_Scotch_Brun", (0.62, 0.42, 0.18), 0.25, coat=0.6)
fonte = mat("CI_Fonte_Radiateur", (0.80, 0.78, 0.74), 0.35, coat=0.3)
encre = mat("CI_Encre_Marqueur", (0.02, 0.02, 0.03), 0.6)
manteau_m = [mat("CI_Manteau_Jaune", (0.95, 0.65, 0.05), 0.7, sheen=0.4), mat("CI_Manteau_Rouge", (0.75, 0.06, 0.06), 0.7,
                                                                              sheen=0.4),
             mat("CI_Parka_Sarcelle", (0.05, 0.40, 0.45), 0.7, sheen=0.4)]

# ================================================================== ARCHITECTURE
COL = CTX["COL"] = "ARCHI"
bm = bmesh.new()
rnd = random.Random(12)
y = YF
while y < YW - 1e-6:
    x = X0 - rnd.uniform(0, 0.8)
    while x < X1:
        L = rnd.uniform(0.6, 1.4)
        xa, xb = max(x, X0), min(x + L, X1)
        y2 = min(y + 0.12, YW)
        if xb - xa > 0.02:
            vs = [bm.verts.new((xa + 0.0015, y + 0.0015, F)), bm.verts.new((xb - 0.0015, y + 0.0015, F)),
                  bm.verts.new((xb - 0.0015, y2 - 0.0015, F)), bm.verts.new((xa + 0.0015, y2 - 0.0015, F))]
            bm.faces.new(vs).material_index = rnd.randrange(3)
        x += L
    y += 0.12
mk("CI_Sol_Parquet", bm, M["parquet"])
box("CI_Sol_SousCouche", X0, X1, YF, YW, -0.03, -0.001, M["sous_couche"])
FW0, FW1, FH0, FH1 = 20.00, 21.00, 0.85, 1.60            # fenetre au-dessus du radiateur
boxes("CI_Mur_Fond", [(17.60, FW0, YW, YW + 0.12, 0, H), (FW1, X1, YW, YW + 0.12, 0, H),
                      (FW0, FW1, YW, YW + 0.12, 0, FH0), (FW0, FW1, YW, YW + 0.12, FH1, H)], M["mur"])
PE0, PE1 = 23.90, 24.90                                  # porte d'entree (facade)
boxes("CI_Mur_Facade", [(X0, PE0, YF - 0.12, YF, 0, H), (PE1, X1, YF - 0.12, YF, 0, H),
                        (PE0, PE1, YF - 0.12, YF, 2.15, H)], M["mur"])
box("CI_Mur_Raccord_Palier", 17.50, 17.62, YF, 0.77, 0, H, M["mur"])
box("CI_Plafond", X0, X1, YF - 0.12, YW + 0.12, H, H + 0.06, M["plafond"])
box("CI_Buanderie_Mur_Fermeture", 18.00, 18.12, 2.57, 4.15, -0.0, 2.60, bpy.data.materials.get("N2_Cuisine_Mur_Jaune")
    or M["mur"])
# lambris bleu + cimaise + plinthe (comme le palier du N2)
for (nom, yface, sgn, segs) in [("Fond", YW, 1, [(17.62, FW0), (FW1, X1)]), ("Facade", YF, -1, [(17.62, PE0), (PE1, X1)])]:
    lst, mo = [], []
    for (a, b2) in segs:
        y0_, y1_ = sorted((yface, yface - sgn * 0.008))
        lst.append((a, b2, y0_, y1_, 0, 0.95))
        n = max(1, int((b2 - a) / 0.11))
        for k in range(1, n):
            xx = a + (b2 - a) * k / n
            ya, yb = sorted((yface - sgn * 0.008, yface - sgn * 0.012))
            lst.append((xx - 0.004, xx + 0.004, ya, yb, 0.12, 0.93))
        ya, yb = sorted((yface, yface - sgn * 0.035))
        mo.append((a, b2, ya, yb, 0.95, 0.98))
        ya, yb = sorted((yface, yface - sgn * 0.03))
        mo.append((a, b2, ya, yb, 0.0, 0.11))
    boxes("CI_Lambris_" + nom, lst, M["lambris"])
    boxes("CI_Lambris_%s_Moulures" % nom, mo, M["moulure"], b=0.004)
boxes("CI_Fenetre_Cadre", [(FW0, FW1, YW + 0.02, YW + 0.10, FH0 - 0.02, FH0 + 0.02), (FW0, FW1, YW + 0.02, YW + 0.10, FH1 - 0.03, FH1),
                           (FW0, FW0 + 0.04, YW + 0.02, YW + 0.10, FH0, FH1), (FW1 - 0.04, FW1, YW + 0.02, YW + 0.10, FH0, FH1),
                           ((FW0 + FW1) / 2 - 0.015, (FW0 + FW1) / 2 + 0.015, YW + 0.04, YW + 0.08, FH0, FH1)], M["porte"],
      b=0.004)
box("CI_Fenetre_Vitre", FW0 + 0.03, FW1 - 0.03, YW + 0.07, YW + 0.075, FH0, FH1, M["verre"])
box("CI_Dehors_Ciel", 19.3, 21.7, 3.30, 3.32, 0.4, 2.6, M["ciel"])
# porte d'entree (facade) et porte vitree de la cuisine (fermee : poignee-levier cote couloir)
boxes("CI_Porte_Entree", [(PE0 + 0.02, PE1 - 0.02, YF - 0.07, YF - 0.03, 0.0, 2.12)], M["corail"], b=0.01)
box("CI_Porte_Entree_Vitre", PE0 + 0.25, PE1 - 0.25, YF - 0.025, YF - 0.02, 1.35, 1.90, N3V := bpy.data.materials.get(
    "N3_Vitre_Aube") or M["verre"])
sphere("CI_Porte_Entree_Poignee", PE1 - 0.10, YF - 0.0, 1.0, (0.025, 0.025, 0.025), M["laiton"])
box("CI_Paillasson_Entree", PE0, PE1, YF, YF + 0.55, 0.0, 0.012, M["osier"])
PK0, PK1 = 1.35, 2.40
boxes("CI_Porte_Cuisine_Cadre", [(28.90, 28.95, PK0, PK1, 0.0, 0.10), (28.90, 28.95, PK0, PK1, 2.00, 2.08),
                                 (28.90, 28.95, PK0, PK0 + 0.10, 0, 2.08), (28.90, 28.95, PK1 - 0.10, PK1, 0, 2.08),
                                 (28.90, 28.95, PK0, PK1, 0.95, 1.00)], M["porte"], b=0.006)
box("CI_Porte_Cuisine_Vitres", 28.915, 28.925, PK0 + 0.10, PK1 - 0.10, 0.10, 2.00, M["verre"])
box("CI_Porte_Cuisine_Poignee_Levier", 28.80, 28.89, LANE - 0.015, LANE + 0.015, 1.03, 1.07, M["laiton"], b=0.008)
box("CI_Porte_Cuisine_Poignee_Plaque", 28.885, 28.90, LANE - 0.03, LANE + 0.03, 0.98, 1.12, M["laiton"])
boxes("CI_Porte_Cuisine_Chambranle", [(28.85, 28.88, PK0 - 0.07, PK0, 0, 2.15), (28.85, 28.88, PK1, PK1 + 0.05, 0, 2.15),
                                      (28.85, 28.88, PK0 - 0.07, PK1 + 0.05, 2.08, 2.15)], M["porte"], b=0.003)

# ================================================================== MOBILIER
COL = CTX["COL"] = "MOB"
# banc a chaussures (assise 0,44, tablette 0,20)
box("CI_Banc_Assise", 18.20, 19.60, 2.08, YW, 0.40, 0.44, M["chene"], b=0.008)
boxes("CI_Banc_Montants", [(18.20, 18.24, 2.08, YW, 0, 0.40), (19.56, 19.60, 2.08, YW, 0, 0.40)], M["chene"], b=0.004)
box("CI_Banc_Tablette", 18.24, 19.56, 2.10, YW - 0.01, 0.18, 0.20, M["chene"])
cushion("CI_Banc_Galette", 18.90, 2.27, 0.455, 1.20, 0.30, 0.03, M["corail"], puff=0.15, seed=81)
# tabouret d'entree (marche 0,50, on passe dessous)
lathe("CI_Tabouret_Assise", [(0, 0.47), (0.15, 0.47), (0.155, 0.485), (0.15, 0.50), (0, 0.50)], 19.87, LANE, 0.0,
      M["peint_m"], seg=40)
for k, a in enumerate((60, 120, 270)):
    r = math.radians(a)
    tube("CI_Tabouret_Pied_%d" % k, [(19.87 + 0.09 * math.cos(r), LANE + 0.09 * math.sin(r), 0.47),
                                     (19.87 + 0.15 * math.cos(r), LANE + 0.17 * math.sin(r), 0.0)], 0.012, M["chene"], order=2)
# radiateur en fonte (glissade dessous : 0,10)
lst = [(20.10, 20.90, 2.20, 2.40, 0.58, 0.62)]
x = 20.12
while x < 20.88:
    lst.append((x, x + 0.045, 2.22, 2.38, 0.10, 0.58))
    x += 0.065
boxes("CI_Radiateur_Fonte", lst, fonte, b=0.008)
boxes("CI_Radiateur_Pieds", [(20.14, 20.18, 2.24, 2.36, 0, 0.10), (20.82, 20.86, 2.24, 2.36, 0, 0.10)], fonte)
tube("CI_Radiateur_Tuyau", [(20.88, 2.40, 0.15), (20.98, 2.42, 0.15), (21.00, 2.43, 0.0)], 0.012, fonte)
# console d'entree (pieds hors du couloir de jeu)
box("CI_Console_Plateau", 21.05, 22.45, 2.05, YW, 0.77, 0.80, M["noyer"], b=0.006)
box("CI_Console_Tablette", 21.10, 22.40, 2.07, YW - 0.01, 0.22, 0.25, M["noyer"])
for k, (x, y) in enumerate([(21.09, 2.03), (22.41, 2.03), (21.09, 2.41), (22.41, 2.41)]):
    cyl("CI_Console_Pied_%d" % k, x, y, 0.0, 0.77, 0.012, M["laiton"], seg=12)
lathe("CI_Miroir", [(0, 0), (0.30, 0), (0.33, 0.015), (0.30, 0.03), (0, 0.03)], 0, 0, 0, M["laiton"],
      seg=48).data.transform(Matrix.Translation((0, 0, -F)))
mi = bpy.data.objects["CI_Miroir"]
mi.location, mi.rotation_euler, mi.scale = (21.75, YW - 0.03, F + 1.28), (math.radians(90), 0, 0), (1.0, 1.0, 1.0)
box("CI_Miroir_Glace", 21.47, 22.03, YW - 0.035, YW - 0.03, 1.02, 1.54, M["chrome"])
# pile de cartons des DONS (tunnel couche + piles)
def carton_box(name, x0, x1, y0, y1, h0, h1, rz=0.0, ouvert=False):
    if ouvert:
        t = 0.012
        ob = boxes(name, [(x0, x1, y0, y1, h0, h0 + t), (x0, x0 + t, y0, y1, h0, h1), (x1 - t, x1, y0, y1, h0, h1),
                          (x0, x1, y0, y0 + t, h0, h1), (x0, x1, y1 - t, y1, h0, h1)], carton, b=0.003)
    else:
        ob = box(name, x0, x1, y0, y1, h0, h1, carton, b=0.006)
    box(name + "_Scotch", x0 - 0.002, x1 + 0.002, (y0 + y1) / 2 - 0.025, (y0 + y1) / 2 + 0.025, h1, h1 + 0.002, scotch)
    return ob
t = 0.012
boxes("CI_Carton_Tunnel", [(22.60, 23.60, 1.95, YW - 0.02, 0.0, t), (22.60, 23.60, 1.95, YW - 0.02, 0.40 - t, 0.40),
                           (22.60, 23.60, 1.95, 1.95 + t, 0.0, 0.40), (22.60, 23.60, YW - 0.02 - t, YW - 0.02, 0.0, 0.40)],
      carton, b=0.003)
carton_box("CI_Carton_1", 22.62, 23.10, 2.00, 2.40, 0.40, 0.62)
carton_box("CI_Carton_2", 23.10, 23.60, 1.98, 2.42, 0.40, 0.84)
carton_box("CI_Carton_3a", 23.60, 24.10, 1.96, 2.42, 0.0, 0.53)
carton_box("CI_Carton_3b", 23.62, 24.10, 1.99, 2.40, 0.53, 1.06)
carton_box("CI_Carton_4a", 24.10, 24.60, 1.95, 2.43, 0.0, 0.64)
carton_box("CI_Carton_4b", 24.11, 24.59, 1.98, 2.40, 0.64, 1.28)
carton_box("CI_Carton_5a", 24.60, 25.20, 1.94, 2.44, 0.0, 0.55)
carton_box("CI_Carton_5b_DONS", 24.60, 25.20, 1.96, 2.42, 0.55, 1.50, ouvert=True)
for k, (xa, rz) in enumerate([(24.60, 35), (25.20, -35)]):
    rabat = box("CI_Carton_5b_Rabat_%d" % k, -0.004, 0.004, 1.96, 2.42, 0.0, 0.22, carton)
    rabat.data.transform(Matrix.Translation((0, 0, -F)))
    rabat.location, rabat.rotation_euler = (xa, 0, F + 1.50), (0, math.radians(rz), 0)
cu = bpy.data.curves.new("CI_Carton_Mot_DONS", "FONT")
cu.body, cu.size, cu.align_x = "DONS", 0.20, "CENTER"
cu.materials.append(encre)
dons = link(bpy.data.objects.new("CI_Carton_Mot_DONS", cu))
dons.location, dons.rotation_euler = (24.90, 1.955, F + 0.95), (math.radians(90), 0, 0)
sphere("CI_Carton_Jouet_Ours", 24.75, 2.30, 1.47, (0.07, 0.06, 0.08), M["peluche"])
cyl("CI_Carton_Jouet_Toupie", 25.02, 2.25, 1.40, 1.52, 0.05, M["couv"][0], r2=0.01)
# etagere a chapeaux (1,72) + patere + manteaux ; cimaise haute (2,20) + cadres
box("CI_Etagere_Chapeaux", 18.40, 24.40, 2.17, YW, 1.69, 1.72, M["chene"], b=0.004)
boxes("CI_Etagere_Chapeaux_Consoles", [(x, x + 0.02, 2.33, YW, 1.56, 1.69) for x in (18.6, 20.4, 22.4, 24.2)], M["laiton"])
box("CI_Patere_Barre", 18.40, 20.00, YW - 0.03, YW, 1.50, 1.58, M["chene"], b=0.004)
for k, x in enumerate((18.55, 18.80, 19.10, 19.40, 19.75)):
    tube("CI_Patere_Crochet_%d" % k, [(x, YW - 0.02, 1.55), (x, YW - 0.08, 1.53), (x, YW - 0.09, 1.58)], 0.007, M["laiton"])
for k, (x0_, x1_, m) in enumerate([(18.45, 18.95, 0), (19.15, 19.55, 1), (19.62, 19.90, 2)]):
    curtain("CI_Manteau_%d" % k, x0_, x1_, YW - 0.08, 1.56, 0.80 if k < 2 else 0.95, 2, 0.02, manteau_m[m], flare=0.5,
            seed=k)
box("CI_Cimaise_Haute", 18.60, 27.40, 2.20, YW, 2.17, 2.20, M["chene"], b=0.004)
boxes("CI_Cimaise_Haute_Consoles", [(x, x + 0.02, 2.33, YW, 2.05, 2.17) for x in (18.8, 21.0, 23.4, 25.6, 27.2)], M["laiton"])
# armoire a chaussures haute (1,30)
box("CI_Armoire_Chaussures", 27.75, 28.65, 2.05, YW, 0.0, 1.30, M["laque"], b=0.01)
boxes("CI_Armoire_Chaussures_Abattants", [(27.78, 28.62, 2.04, 2.05, h, h + 0.40) for h in (0.06, 0.48, 0.88)], M["laque"],
      b=0.004)
boxes("CI_Armoire_Chaussures_Poignees", [(28.10, 28.30, 2.03, 2.04, h + 0.33, h + 0.35) for h in (0.06, 0.48, 0.88)],
      M["laiton"])
# lampes suspendues (G1, G2)
for (n, x, r) in (("CI_G1_Lampe", 18.50, 0.11), ("CI_G2_Lanterne", 27.90, 0.15)):
    tube(n + "_Fil", [(x, LANE, H), (x, LANE, 2.58)], 0.004, M["plast_n"], order=2)
    lathe(n, [(0.012, 0.13), (0.05, 0.11), (r, 0.0), (r - 0.005, 0.0), (0.045, 0.105), (0.01, 0.12)], x, LANE, 2.45,
          M["laiton"], seg=40, sub=1)
    sphere(n + "_Ampoule", x, LANE, 2.47, (0.035, 0.035, 0.045), M["ampoule"], seg=16)
# buanderie (ancien apercu de cuisine du N2) : lave-linge
box("CI_Buanderie_LaveLinge", 17.25, 17.85, 3.45, 4.05, 0.0, 0.85, M["plast_b"], b=0.03)
lathe("CI_Buanderie_Hublot", [(0, 0), (0.17, 0), (0.18, 0.02), (0.14, 0.03), (0, 0.025)], 0, 0, 0, M["chrome"],
      seg=40).data.transform(Matrix.Translation((0, 0, -F)))
hb = bpy.data.objects["CI_Buanderie_Hublot"]
hb.location, hb.rotation_euler = (17.55, 3.45, F + 0.42), (math.radians(90), 0, 0)

# ================================================================== ACCESSOIRES
COL = CTX["COL"] = "ACC"
cushion("CI_Sac_A_Dos", 18.025, 2.20, 0.11, 0.24, 0.20, 0.22, M["couv"][1], puff=0.35, seed=82, piping=M["couv"][2])
for k, (x, m) in enumerate([(18.40, 0), (18.70, 5), (19.05, 3), (19.35, 9)]):
    box("CI_Chaussure_%d" % k, x, x + 0.22, 2.30, 2.40, 0.20, 0.27, M["couv"][m], b=0.02)
lathe("CI_Vide_Poche", [(0, 0), (0.05, 0), (0.09, 0.03), (0.088, 0.03), (0.045, 0.006), (0, 0.006)], 21.40, 2.15, 0.80,
      M["ceram_bl"], seg=32)
lathe("CI_Lampe_Console_Pied", [(0, 0), (0.05, 0), (0.03, 0.18), (0.012, 0.22), (0, 0.22)], 22.20, 2.37, 0.80,
      M["ceram_j"], seg=32)
lathe("CI_Lampe_Console_AbatJour", [(0.09, 0.20), (0.07, 0.36), (0.068, 0.36), (0.088, 0.20)], 22.20, 2.37, 0.80, M["abat"])
box("CI_Courrier", 21.65, 21.85, 2.10, 2.24, 0.80, 0.81, M["papier"])
lathe("CI_Chapeau_Melon", [(0, 0), (0.10, 0), (0.10, 0.008), (0.065, 0.01), (0.07, 0.10), (0.05, 0.12), (0, 0.125)],
      22.00, LANE, 1.72, M["plast_n"], seg=36, sub=1)
lathe("CI_Bonnet", [(0, 0), (0.07, 0), (0.075, 0.06), (0.05, 0.13), (0, 0.15)], 19.30, 2.38, 1.72, M["pouf"], seg=24, sub=1)
lathe("CI_Cimaise_Vase", [(0, 0), (0.04, 0), (0.06, 0.06), (0.03, 0.14), (0.035, 0.16), (0, 0.15)], 23.06, LANE, 2.20,
      M["ceram_bl"], seg=32, sub=1)
for k, (x, w, hh, ph) in enumerate([(19.0, 0.30, 0.40, 0), (19.6, 0.24, 0.30, 2), (20.3, 0.36, 0.44, 1), (21.6, 0.28, 0.36, 3),
                                    (24.0, 0.40, 0.48, 1), (24.8, 0.26, 0.32, 0), (25.9, 0.34, 0.42, 2), (26.6, 0.26, 0.30, 3)]):
    box("CI_Cadre_%d" % k, x, x + w, YW - 0.035, YW - 0.015, 2.20, 2.20 + hh, M["noyer"], b=0.004)
    box("CI_Cadre_%d_Image" % k, x + 0.03, x + w - 0.03, YW - 0.037, YW - 0.035, 2.23, 2.17 + hh, M["photo"][ph])
box("CI_Station_Aspirateur", 26.30, 26.60, 2.25, YW, 0.0, 0.11, M["plast_n"], b=0.015)
box("CI_Station_Aspirateur_LED", 26.40, 26.50, 2.245, 2.25, 0.07, 0.08, M["led_b"])
box("CI_Tapis_Couloir", 18.0, 27.4, 0.35, 1.45, 0.0, 0.01, M["tapis"], b=0.003)
cyl("CI_Porte_Parapluies", 25.30, 0.10, 0.0, 0.50, 0.11, M["laiton"], r2=0.12)
for k, (dx, m) in enumerate([(-0.03, 0), (0.03, 1)]):
    tube("CI_Parapluie_%d" % k, [(25.30 + dx, 0.10, 0.05), (25.30 + dx * 2, 0.14, 0.75), (25.30 + dx * 2, 0.14, 0.90)], 0.018,
         M["couv"][m])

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
light("CI_LUM_G1_Lampe", "POINT", 18.50, LANE, 2.43, 20, (1.0, 0.62, 0.32), soft=0.05)
light("CI_LUM_G2_Lanterne", "POINT", 27.90, LANE, 2.43, 35, (1.0, 0.62, 0.32), soft=0.05)
light("CI_LUM_Lampe_Console", "POINT", 22.20, 2.37, 1.08, 14, (1.0, 0.60, 0.30), soft=0.05)
light("CI_LUM_Fenetre_Aube", "AREA", 20.5, 3.0, 1.25, 50, (1.0, 0.50, 0.40), rot=(math.radians(-90), 0, 0), size=0.9,
      size_y=0.7)
light("CI_LUM_Cuisine_Derriere_Porte", "AREA", 29.25, 1.88, 1.1, 80, (1.0, 0.62, 0.35), rot=(0, math.radians(-90), 0),
      size=1.0, size_y=2.0)
light("CI_LUM_Porte_Entree_Aube", "AREA", 24.4, -0.6, 1.6, 40, (1.0, 0.50, 0.32), rot=(math.radians(90), 0, 0), size=0.6,
      size_y=0.6)
light("CI_LUM_Ambiance", "AREA", 23.2, 1.1, H - 0.05, 160, (0.50, 0.42, 1.0), size=11.0, size_y=2.4)

# ================================================================== CONNEXION AVEC LE N2 (une seule fois)
if not scn.get("rework_n2_ouvert"):
    mur = bpy.data.objects.get("N2_MurDroit")
    if mur:
        Mw = mur.matrix_world
        Mi = Mw.inverted()
        for v in mur.data.vertices:
            w = Mw @ v.co
            if w.z < 1.0:
                w.z = 1.0                       # on garde le haut (cage d'escalier), on ouvre le rez-de-chaussee
                v.co = Mi @ w
        mur.data.update()
        scn["rework_n2_ouvert"] = True
        print("N2_MurDroit : bas ouvert (rez-de-chaussee), haut conserve")
print("couloir construit :", sum(1 for o in bpy.data.objects if o.get("rw") == TAG), "objets")
