# -*- coding: utf-8 -*-
"""Rework : ilot central et tabourets a l'avant de la cuisine (decor, derriere les cameras de jeu). Etiquette rw_ilot."""
import bpy, math
from mathutils import Matrix

TAG = "rw_ilot"
for o in [o for o in bpy.data.objects if o.get("rw") == TAG]:
    bpy.data.objects.remove(o, do_unlink=True)
CTX = {"C": {"MOB": bpy.data.collections["N3_20_MOBILIER"], "ACC": bpy.data.collections["N3_30_ACCESSOIRES"]},
       "COL": "MOB", "TAG": TAG}
exec(open(r"C:\Users\eis95\Desktop\WSA501D\blender\niveaux\helpers_maison.py", encoding="utf-8").read())
N = bpy.data.materials.__getitem__
I0, I1, IY0, IY1 = 34.2, 37.0, -1.55, -0.75
box("N3_Ilot_Caisson", I0 + 0.05, I1 - 0.05, IY0 + 0.05, IY1 - 0.05, 0.10, 0.86, N("N3_Meuble_Sarcelle"), b=0.01)
box("N3_Ilot_Socle", I0 + 0.08, I1 - 0.08, IY0 + 0.08, IY1 - 0.08, 0.0, 0.10, N("N3_Meuble_Sarcelle_Fonce"))
box("N3_Ilot_Plateau", I0, I1, IY0 - 0.15, IY1, 0.86, 0.91, N("N3_PlanTravail_Bois_Miel"), b=0.008)
fr = []
for k in range(4):
    a = I0 + 0.08 + k * 0.68
    fr += [(a, a + 0.62, IY1 - 0.05, IY1 - 0.03, 0.14, 0.17), (a, a + 0.62, IY1 - 0.05, IY1 - 0.03, 0.79, 0.82),
           (a, a + 0.03, IY1 - 0.05, IY1 - 0.03, 0.14, 0.82), (a + 0.59, a + 0.62, IY1 - 0.05, IY1 - 0.03, 0.14, 0.82)]
boxes("N3_Ilot_Portes", fr, N("N3_Meuble_Sarcelle"), b=0.004)
for k, x in enumerate((34.8, 35.6, 36.4)):
    lathe("N3_Tabouret_Ilot_Assise_%d" % k, [(0, 0.62), (0.17, 0.62), (0.18, 0.645), (0.17, 0.67), (0, 0.67)], x, -1.95,
          0.0, N("N3_Rouge_Bonbon"), seg=36)
    cyl("N3_Tabouret_Ilot_Fut_%d" % k, x, -1.95, 0.02, 0.62, 0.025, N("N3_Chrome"), seg=16)
    cyl("N3_Tabouret_Ilot_Pied_%d" % k, x, -1.95, 0.0, 0.025, 0.20, N("N3_Chrome"), seg=32)
    cyl("N3_Tabouret_Ilot_Repose_%d" % k, x, -1.95, 0.24, 0.255, 0.15, N("N3_Chrome"), r2=0.15, seg=32, b=0)
CTX["COL"] = "ACC"
lathe("N3_Ilot_Corbeille_Fruits", [(0, 0), (0.06, 0), (0.15, 0.08), (0.145, 0.08), (0.055, 0.008), (0, 0.008)], 35.4,
      -1.15, 0.91, N("N3_Gamelle_Bleue"), seg=40)
for k, (dx, dy, m) in enumerate([(-0.05, 0.0, "N3_Rouge_Bonbon"), (0.05, 0.03, "N3_Plastique_Jaune"),
                                 (0.0, -0.05, "N3_Plante_Verte"), (0.02, 0.01, "N3_Rouge_Bonbon")]):
    sphere("N3_Ilot_Fruit_%d" % k, 35.4 + dx, -1.15 + dy, 0.95 + (0.05 if k == 3 else 0), (0.045, 0.045, 0.042), N(m),
           seg=16)
box("N3_Ilot_Livre_Recettes", 36.2, 36.45, -1.30, -1.10, 0.91, 0.94, N("SAL_Couverture_4"), b=0.004)
print("ilot :", sum(1 for o in bpy.data.objects if o.get("rw") == TAG), "objets")
