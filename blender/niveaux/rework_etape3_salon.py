# -*- coding: utf-8 -*-
"""Rework, etape 3 : architecture et nouveaux elements du salon (deplace en X 43,5 -> 59,5).
Rejouable pour les objets crees (etiquette rw_salon). Les recalages en place (rideaux, horloge, guirlande,
suspension) ne sont faits qu'une fois (drapeau de scene rework_salon_recale)."""
import bpy, math, random
from mathutils import Vector, Matrix

TAG = "rw_salon"
for o in [o for o in bpy.data.objects if o.get("rw") == TAG]:
    bpy.data.objects.remove(o, do_unlink=True)
CTX = {"C": {k: bpy.data.collections[v] for k, v in [("ARCHI", "SAL_10_ARCHI"), ("MOB", "SAL_20_MOBILIER"),
                                                       ("ACC", "SAL_30_ACCESSOIRES"), ("AV", "SAL_35_DECOR_AVANT"),
                                                       ("LUM", "SAL_80_LUMIERES")]},
       "COL": "ARCHI", "TAG": TAG}
exec(open(r"C:\Users\eis95\Desktop\WSA501D\blender\niveaux\helpers_maison.py", encoding="utf-8").read())

X0, X1, YW, YF = 43.62, 59.5, 2.45, -2.60
HM, HF, XF = 2.80, 4.50, 51.5          # hauteur aux murs, au faitage, X du faitage
def toit(x):
    return HM + (HF - HM) * (1 - abs(x - XF) / (XF - 43.5))

# ================================================================== ARCHITECTURE
COL = CTX["COL"] = "ARCHI"
bm = bmesh.new()
rnd = random.Random(8)
y = YF - 0.12
while y < YW + 0.12:
    x = X0 - 0.12 - rnd.uniform(0, 0.8)
    while x < X1 + 0.10:
        L = rnd.uniform(0.6, 1.4)
        xa, xb = max(x, X0 - 0.12), min(x + L, X1 + 0.10)
        if xb - xa > 0.02:
            vs = [bm.verts.new((xa + 0.0015, y + 0.0015, F)), bm.verts.new((xb - 0.0015, y + 0.0015, F)),
                  bm.verts.new((xb - 0.0015, y + 0.1185, F)), bm.verts.new((xa + 0.0015, y + 0.1185, F))]
            bm.faces.new(vs).material_index = rnd.randrange(3)
        x += L
    y += 0.12
mk("SAL_Sol_Parquet", bm, M["parquet"])
box("SAL_Sol_SousCouche", X0 - 0.12, X1 + 0.10, YF - 0.12, YW + 0.12, -0.03, -0.001, M["sous_couche"])

def pignon(name, y0, y1, trous):
    """Mur de pignon (fond / facade) : rectangle jusqu'a 2,80 + triangle jusqu'au faitage, avec ouvertures."""
    lst, xs = [], sorted({X0 - 0.12, X1 + 0.12} | {t[0] for t in trous} | {t[1] for t in trous})
    for a, b2 in zip(xs, xs[1:]):
        hs = [(0.0, HM)]
        for (t0, t1, h0, h1) in trous:
            if t0 <= a and b2 <= t1:
                hs = [(0.0, h0), (h1, HM)]
        for (h0, h1) in hs:
            if h1 - h0 > 0.001:
                lst.append((a, b2, y0, y1, h0, h1))
    ob = boxes(name, lst, M["mur"])
    bm = bmesh.new()
    pts = [(X0 - 0.12, HM), (XF, HF + 0.08), (X1 + 0.12, HM)]
    vs = []
    for yy in (y0, y1):
        vs.append([bm.verts.new((x, yy, F + h)) for (x, h) in pts])
    bm.faces.new(vs[0]); bm.faces.new(list(reversed(vs[1])))
    for k in range(3):
        a, b2 = k, (k + 1) % 3
        bm.faces.new((vs[0][a], vs[0][b2], vs[1][b2], vs[1][a]))
    mk(name + "_Triangle", bm, M["mur"])
    return ob
WFX0, WFX1 = 47.85, 49.25                               # fenetre du fond (au-dessus du canape)
pignon("SAL_Mur_Fond", YW, YW + 0.12, [(WFX0, WFX1, 1.10, 2.05)])
pignon("SAL_Mur_Facade", YF - 0.12, YF, [(49.0, 51.4, 0.40, 2.45), (51.6, 54.0, 0.40, 2.45)])
DP0, DP1 = 1.20, 2.40                                   # porte-fenetre (mur droit)
boxes("SAL_Mur_Droit", [(X1, X1 + 0.12, YF - 0.12, DP0, 0, HM), (X1, X1 + 0.12, DP1, YW + 0.12, 0, HM),
                        (X1, X1 + 0.12, DP0, DP1, 2.30, HM)], M["mur"])
# toit cathedrale : deux pans + chevrons + faitage
bm = bmesh.new()
for (xa, ha, xb, hb) in [(43.38, HM - 0.01, XF, HF), (XF, HF, X1 + 0.14, HM - 0.01)]:
    for (dz, rev) in ((0.0, False), (0.08, True)):
        vs = [bm.verts.new((xa, YF - 0.14, F + ha + dz)), bm.verts.new((xb, YF - 0.14, F + hb + dz)),
              bm.verts.new((xb, YW + 0.14, F + hb + dz)), bm.verts.new((xa, YW + 0.14, F + ha + dz))]
        bm.faces.new(list(reversed(vs)) if not rev else vs)
mk("SAL_Plafond_Cathedrale", bm, M["plafond"])
def chevrons():
    """Chevrons inclines (pente de 12 degres) sous chaque pan du toit."""
    bm = bmesh.new()
    pente = math.atan2(HF - HM, XF - 43.5)
    L = math.hypot(XF - 43.5, HF - HM) - 0.10
    for yy in (-2.2, -1.2, -0.2, 0.8, 1.8):
        for (sgn, xm) in ((-1, (43.5 + XF) / 2), (1, (XF + 59.5) / 2)):
            r = bmesh.ops.create_cube(bm, size=1.0)
            bmesh.ops.scale(bm, vec=(L, 0.08, 0.12), verts=r["verts"])
            bmesh.ops.rotate(bm, cent=Vector((0, 0, 0)), matrix=Matrix.Rotation(sgn * pente, 3, "Y"), verts=r["verts"])
            bmesh.ops.translate(bm, vec=(xm, yy, F + toit(xm) - 0.09), verts=r["verts"])
    return mk("SAL_Chevrons", bm, M["noyer"])
chevrons()
box("SAL_Faitage", XF - 0.08, XF + 0.08, YF, YW, HF - 0.20, HF - 0.02, M["noyer"], b=0.01)
# lambris bleu + cimaise + plinthe sur le mur du fond (sauf devant la cheminee)
lst, mo = [], []
for (a, b2) in [(X0, 52.30), (54.45, X1)]:
    lst.append((a, b2, YW - 0.008, YW, 0, 0.95))
    n = max(1, int((b2 - a) / 0.11))
    for k in range(1, n):
        xx = a + (b2 - a) * k / n
        lst.append((xx - 0.004, xx + 0.004, YW - 0.012, YW - 0.008, 0.12, 0.93))
    mo += [(a, b2, YW - 0.035, YW, 0.95, 0.98), (a, b2, YW - 0.03, YW, 0, 0.11)]
boxes("SAL_Lambris_Fond", lst, M["lambris"])
boxes("SAL_Lambris_Fond_Moulures", mo, M["moulure"], b=0.004)
boxes("SAL_Plinthes", [(X0, X1, YF, YF + 0.03, 0, 0.11), (X1 - 0.03, X1, YF, DP0, 0, 0.11)], M["moulure"], b=0.004)
# baie vitree de facade
for k, (a, b2) in enumerate([(49.0, 51.4), (51.6, 54.0)]):
    boxes("SAL_Baie_Facade_%d_Cadre" % k, [(a, b2, YF - 0.08, YF - 0.02, 2.40, 2.45), (a, b2, YF - 0.08, YF - 0.02, 0.40, 0.45),
                                            (a, a + 0.05, YF - 0.08, YF - 0.02, 0.40, 2.45),
                                            (b2 - 0.05, b2, YF - 0.08, YF - 0.02, 0.40, 2.45),
                                            ((a + b2) / 2 - 0.025, (a + b2) / 2 + 0.025, YF - 0.07, YF - 0.03, 0.40, 2.45)],
          M["porte"], b=0.004)
    box("SAL_Baie_Facade_%d_Vitre" % k, a + 0.04, b2 - 0.04, YF - 0.055, YF - 0.05, 0.45, 2.40, M["verre"])
# porte-fenetre vers le jardin
boxes("SAL_Porte_Fenetre_Cadre", [(X1 - 0.04, X1 + 0.02, DP0, DP1, 0.0, 0.08), (X1 - 0.04, X1 + 0.02, DP0, DP1, 2.22, 2.30),
                                  (X1 - 0.04, X1 + 0.02, DP0, DP0 + 0.07, 0, 2.30),
                                  (X1 - 0.04, X1 + 0.02, DP1 - 0.07, DP1, 0, 2.30),
                                  (X1 - 0.04, X1 + 0.02, 1.765, 1.835, 0, 2.30)], M["porte"], b=0.004)
box("SAL_Porte_Fenetre_Vitre", X1 - 0.015, X1 - 0.01, DP0 + 0.07, DP1 - 0.07, 0.08, 2.22, M["verre"])
box("SAL_Porte_Fenetre_Poignee_Levier", X1 - 0.10, X1 - 0.04, LANE - 0.015, LANE + 0.015, 1.03, 1.07, M["laiton"],
    b=0.008)
box("SAL_Porte_Fenetre_Poignee_Plaque", X1 - 0.045, X1 - 0.04, LANE - 0.03, LANE + 0.03, 0.98, 1.12, M["laiton"])
box("SAL_Jardin_Ciel_Aube", 61.0, 61.02, -3.0, 4.0, -0.3, 4.0, M["ciel"])
for k, (yy, r) in enumerate([(-1.5, 0.5), (0.0, 0.4), (1.4, 0.55), (2.8, 0.45)]):
    sphere("SAL_Jardin_Haie_%d" % k, 60.7, yy, 0.45, (0.15, r, r * 0.8), M["haie"], seg=16)
sphere("SAL_Jardin_Arbre", 60.85, 1.9, 2.0, (0.12, 0.7, 0.9), M["haie"], seg=16)
box("SAL_Dehors_Ciel_Facade", 47.0, 56.0, -3.6, -3.58, -0.2, 3.2, M["ciel"])

# ================================================================== MOBILIER NEUF
COL = CTX["COL"] = "MOB"
brique = mat_pattern("SAL_Brique_Atre", "brick", (0.62, 0.20, 0.10), (0.75, 0.68, 0.60), 9.0, 0.8, bump=0.2,
                     c3=(0.50, 0.15, 0.08))
pierre = mat("SAL_Pierre_Claire", (0.80, 0.76, 0.68), 0.6, coat=0.1)
suie = mat("SAL_Suie", (0.03, 0.02, 0.02), 0.9)
braise = mat("SAL_Braises", (1.0, 0.3, 0.02), 0.6, emit=(1.0, 0.28, 0.03), strength=12)
buche = mat("SAL_Buche_Ecorce", (0.22, 0.12, 0.06), 0.9)
rotin = mat_pattern("SAL_Rotin", "checker", (0.70, 0.45, 0.18), (0.55, 0.33, 0.12), 60.0, 0.7, bump=0.4)
# cheminee
box("SAL_Cheminee_Atre", 52.30, 54.45, 1.95, YW, 0.0, 0.08, brique, b=0.006)
for k, (a, b2) in enumerate([(52.40, 52.70), (54.05, 54.35)]):
    box("SAL_Cheminee_Jambage_%d" % k, a, b2, 2.08, YW, 0.08, 1.05, pierre, b=0.015)
box("SAL_Cheminee_Linteau", 52.70, 54.05, 2.08, YW, 0.85, 1.05, pierre, b=0.01)
box("SAL_Cheminee_Foyer_Fond", 52.70, 54.05, YW - 0.07, YW, 0.08, 0.85, suie)
box("SAL_Cheminee_Manteau", 52.30, 54.45, 2.10, YW, 1.05, 1.15, M["chene"], b=0.012, seg=3)
box("SAL_Cheminee_Hotte", 52.55, 54.20, 2.33, YW, 1.15, 3.95, pierre, b=0.01)   # sous la pente du toit
for k, (x, yy) in enumerate([(53.10, 2.32), (53.55, 2.34), (53.30, 2.33)]):
    c = cyl("SAL_Buche_%d" % k, 0, 0, -0.22, 0.22, 0.045, buche, seg=16)
    c.location = (x, yy, F + 0.13 + 0.07 * (k == 2))
    c.rotation_euler = (0, math.radians(90), math.radians(12 * (k - 1)))
    c.data.transform(Matrix.Translation((0, 0, -F)))
rnd = random.Random(4)
for k in range(14):
    sphere("SAL_Braise_%d" % k, rnd.uniform(52.85, 53.90), rnd.uniform(2.12, 2.34), 0.09, (0.025, 0.02, 0.012), braise,
           seg=8)
for k, x in enumerate((52.85, 53.90)):
    tube("SAL_Chenet_%d" % k, [(x, 2.18, 0.08), (x, 2.18, 0.20), (x, 2.38, 0.12)], 0.012, M["metal_n"])
lathe("SAL_Cheminee_Miroir", [(0, 0), (0.26, 0), (0.28, 0.02), (0.26, 0.04), (0, 0.04)], 0, 0, 0, M["laiton"],
      seg=48).data.transform(Matrix.Translation((0, 0, -F)))
mi = bpy.data.objects["SAL_Cheminee_Miroir"]
mi.location, mi.rotation_euler = (53.375, 2.33, F + 1.75), (math.radians(90), 0, 0)
for k, (x, hh, m) in enumerate([(52.55, 0.22, M["ceram_b"]), (52.70, 0.16, M["ceram_b"]), (54.20, 0.20, M["ceram_bl"])]):
    cyl("SAL_Manteau_Bougie_%d" % k, x, 2.38, 1.15, 1.15 + hh, 0.025, m)
    sphere("SAL_Manteau_Flamme_%d" % k, x, 2.38, 1.17 + hh, (0.008, 0.008, 0.016), M["ampoule"], seg=8)
box("SAL_Manteau_Cadre", 53.80, 54.02, 2.39, 2.41, 1.15, 1.42, M["noyer"], b=0.004)
box("SAL_Manteau_Cadre_Photo", 53.82, 54.00, 2.388, 2.39, 1.18, 1.39, M["photo"][0])
lathe("SAL_Panier_Buches", [(0, 0), (0.18, 0), (0.21, 0.30), (0.20, 0.30), (0.17, 0.02), (0, 0.02)], 51.95, 1.50, 0.0,
      M["osier"], seg=40)
for k in range(3):
    c = cyl("SAL_Panier_Buche_%d" % k, 0, 0, -0.18, 0.18, 0.04, buche, seg=14)
    c.location, c.rotation_euler = (51.95, 1.44 + 0.06 * k, F + 0.30), (0, math.radians(90), math.radians(10 * k))
    c.data.transform(Matrix.Translation((0, 0, -F)))
# etagere haute a plantes (passe devant la hotte de la cheminee)
boxes("SAL_Etagere_Haute_Plantes", [(47.60, 52.55, 2.20, YW, 2.07, 2.10), (52.55, 54.20, 2.20, 2.33, 2.07, 2.10),
                                    (54.20, 55.55, 2.20, YW, 2.07, 2.10)], M["chene"], b=0.004)
boxes("SAL_Etagere_Haute_Plantes_Consoles", [(x, x + 0.02, 2.33, YW, 1.94, 2.07) for x in (47.75, 49.6, 51.4, 54.6, 55.4)],
      M["laiton"])
# poutre sur corbeaux (le chemin le plus haut) + corbeaux
box("SAL_Poutre_Corbeaux", 47.80, 57.60, 2.08, YW, 2.60, 2.75, M["noyer"], b=0.015, seg=3)
for k, x in enumerate((47.95, 51.0, 54.9, 57.35)):
    box("SAL_Corbeau_%d" % k, x - 0.07, x + 0.07, 2.30, YW, 2.40, 2.60, M["noyer"], b=0.02)
# suspension en rotin (G2) pendue au toit, a gauche de la poutre
G2X, G2H = 47.70, 2.45
tube("SAL_Suspension_Rotin_Fil", [(G2X, LANE, toit(G2X) - 0.02), (G2X, LANE, G2H + 0.18)], 0.004, M["plast_n"],
     order=2)
lathe("SAL_Suspension_Rotin", [(0.02, 0.17), (0.10, 0.15), (0.16, 0.08), (0.17, 0.0), (0.12, -0.05), (0.0, -0.06)],
      G2X, LANE, G2H, rotin, seg=40, sub=1)
sphere("SAL_Suspension_Rotin_Ampoule", G2X, LANE, G2H + 0.03, (0.04, 0.04, 0.05), M["ampoule"], seg=16)
# etagere de la porte-fenetre + banquette
box("SAL_Etagere_Porte_Fenetre", 58.30, 59.00, 2.20, YW, 1.27, 1.30, M["chene"], b=0.004)
boxes("SAL_Etagere_Porte_Fenetre_Consoles", [(x, x + 0.02, 2.33, YW, 1.15, 1.27) for x in (58.4, 58.88)], M["laiton"])
box("SAL_Banquette", 57.95, 59.20, 1.95, YW, 0.0, 0.38, M["peint_m"], b=0.01)
cushion("SAL_Banquette_Coussin", 58.575, 2.20, 0.415, 1.22, 0.48, 0.07, M["prune"], puff=0.18, seed=71,
        piping=M["corail"])
for k, (x, rz) in enumerate([(58.15, -8), (59.00, 10)]):
    cushion("SAL_Banquette_Coussin_Deco_%d" % k, x, 2.36, 0.62, 0.34, 0.34, 0.10, M["corail"] if k else M["creme"],
            puff=0.42, bulge=0.03, rot=(math.radians(-100), 0, math.radians(rz)), seed=72 + k)

# ================================================================== ACCESSOIRES (etageres hautes)
COL = CTX["COL"] = "ACC"
books_row("SAL_Etagere_Haute_Plantes_Livres", 50.0, 50.6, 2.30, 2.44, 2.10, 0.22, seed=91, gap=0.2)
books_row("SAL_Etagere_Haute_Plantes_Livres_2", 54.65, 55.2, 2.30, 2.44, 2.10, 0.22, seed=92, gap=0.2)
for k, x in enumerate((48.2, 49.1, 51.0, 52.1, 55.4)):
    lathe("SAL_Etagere_Haute_Pot_%d" % k, [(0, 0), (0.05, 0), (0.06, 0.10), (0.065, 0.11), (0, 0.095)], x, 2.38, 2.10,
          M["terre"] if k % 2 else M["ceram_b"], seg=28)
    bm = bmesh.new()
    rnd = random.Random(300 + k)
    for i in range(16):
        a = rnd.uniform(0, 6.28)
        L = rnd.uniform(0.15, 0.55)
        base = Vector((x + 0.03 * math.cos(a), 2.38 + 0.02 * math.sin(a), F + 2.21))
        for s in range(5):
            p = base + Vector((0.04 * math.cos(a) * s, -0.012 * s, -L * s / 5))
            bm_leaf(bm, p, (math.cos(a), -0.6, -0.4), 0.05, 0.035, droop=0.2, cup=0.25, mi=rnd.randrange(2))
    mk("SAL_Etagere_Haute_Plante_%d" % k, bm, [M["feuille2"], M["feuille"]], smooth=True)
for k, x in enumerate((58.45, 58.80)):
    lathe("SAL_Etagere_PF_Pot_%d" % k, [(0, 0), (0.045, 0), (0.055, 0.09), (0, 0.085)], x, 2.38, 1.30, M["ceram_j"], seg=24)
    bm = bmesh.new()
    for i in range(10):
        a = i * 2.5
        bm_leaf(bm, (x, 2.38, F + 1.39), (math.cos(a) * 0.5, math.sin(a) * 0.5, 0.8), 0.12, 0.03, droop=0.1, cup=0.3)
    mk("SAL_Etagere_PF_Plante_%d" % k, bm, M["succulente"], smooth=True)

# ================================================================== RECALAGES EN PLACE (une seule fois)
scn = bpy.context.scene
if not scn.get("rework_salon_recale"):
    for o in bpy.data.objects:
        n = o.name
        if n.startswith(("SAL_Rideau_Fond", "SAL_Tringle_Fond", "SAL_Rideau_Anneau")):
            o.location.z -= 0.11                       # sous l'etagere haute a plantes
        elif n.startswith("SAL_Horloge"):
            o.location.z -= 0.15
        elif n.startswith(("SAL_Guirlande", "SAL_LUM_Guirlande")):
            o.location.z += 0.30
        elif n == "SAL_Suspension_Rosace":
            o.location.z += 0.25                       # pendue sous la poutre (2,60)
    fil = bpy.data.objects.get("SAL_Suspension_Fil")
    if fil:
        bpy.data.objects.remove(fil, do_unlink=True)
    scn["rework_salon_recale"] = True
COL = CTX["COL"] = "MOB"
tube("SAL_Suspension_Fil_Poutre", [(49.65, LANE, 2.58), (49.65, LANE, 2.10), (49.65, LANE, 1.74)], 0.004, M["plast_n"],
     order=2)

# ================================================================== LUMIERES
COL = CTX["COL"] = "LUM"
def light(name, kind, x, y, h, energy, color, rot=(0, 0, 0), size=None, size_y=None, soft=None, spot=None, target=None):
    ld = bpy.data.lights.new(name, kind)
    ld.energy, ld.color = energy, color
    if kind == "AREA":
        ld.shape, ld.size, ld.size_y = "RECTANGLE", size or 1.0, size_y or size or 1.0
    if soft is not None:
        ld.shadow_soft_size = soft
    if kind == "SPOT":
        ld.spot_size, ld.spot_blend = math.radians(spot or 20), 0.1
    ob = link(bpy.data.objects.new(name, ld))
    ob.location = (x, y, F + h)
    ob.rotation_euler = (Vector((target[0], target[1], F + target[2])) - ob.location).to_track_quat("-Z", "Y").to_euler() \
        if target else rot
    return ob
light("SAL_LUM_Feu_Cheminee", "POINT", 53.38, 2.25, 0.25, 30, (1.0, 0.40, 0.10), soft=0.15)
light("SAL_LUM_Suspension_Rotin", "POINT", G2X, LANE, G2H - 0.02, 25, (1.0, 0.62, 0.32), soft=0.05)
light("SAL_LUM_Porte_Fenetre_Aube", "AREA", 60.2, 1.80, 1.3, 140, (1.0, 0.50, 0.32), rot=(0, math.radians(90), 0),
      size=1.2, size_y=2.4)
light("SAL_LUM_Ambiance_Charpente", "AREA", XF, 0.0, 3.6, 380, (0.55, 0.45, 1.0), size=15.0, size_y=4.5)
for (n, x0_, tx) in [("SAL_LUM_Aube_Baie_G", 47.2, 51.8), ("SAL_LUM_Aube_Baie_D", 50.6, 55.6)]:
    light(n, "SPOT", x0_, -16.0, 4.6, 120000, (1.0, 0.54, 0.27), spot=15, soft=0.15, target=(tx, 2.45, 0.6))
for o in list(bpy.data.collections["SAL_80_LUMIERES"].objects):
    if o.name in ("SAL_LUM_Aube_Facade_G", "SAL_LUM_Aube_Facade_D", "SAL_LUM_Ambiance_Lavande"):
        bpy.data.objects.remove(o, do_unlink=True)
print("salon construit :", sum(1 for o in bpy.data.objects if o.get("rw") == TAG), "objets")
