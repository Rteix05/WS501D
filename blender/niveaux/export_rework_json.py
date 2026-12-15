# -*- coding: utf-8 -*-
"""Exporte les données de gameplay du rework (rework_layout.py) en JSON pour le proto 2,5D Unity.
Usage : python export_rework_json.py <dossier_sortie>   -> Rework_Gameplay.json
Unity (Proto25DReworkBuilder) en tire les collisions exactes (plateformes, blocs pleins, plafonds, portes)
et les mécanismes (leviers, clés, grappins, lanceur, coussins instables, piège, dangers).
Coordonnées : X monde (m), h = hauteur au-dessus du sol du rez-de-chaussée (-2,60), couloir de jeu Y = 2,15."""
import json, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
DATA = {}
exec(open(os.path.join(HERE, "rework_layout.py"), encoding="utf-8").read().split("if __name__ ==")[0], DATA)

out = dict(floor=-2.60, lane_y=2.15, rooms=[])
for key, name in (("CI", "COULOIR"), ("N3", "CUISINE"), ("SAL", "SALON"), ("JD", "JARDIN")):
    r = DATA[name]
    out["rooms"].append(dict(
        key=key, title=r["titre"], x0=r["x0"], x1=r["x1"],
        platforms=[dict(name=p["nom"], x0=p["x0"], x1=p["x1"], h=p["h"], kind=p["sorte"]) for p in r["plateformes"]],
        blocks=[dict(name=b["nom"], x0=b["x0"], x1=b["x1"], h0=b["h0"], h1=b["h1"], kind=b["sorte"]) for b in r["blocs"]],
        grapples=[dict(name=n, x=x, h=h) for (n, x, h) in r["grappins"]],
        levers=[dict(name=n, x=x, h=h) for (n, x, h) in r["leviers"]],
        keys=[dict(name=n, x=x, h=h) for (n, x, h) in r["cles"]],
        dangers=[dict(name=n, x0=a, x1=b, h=h) for (n, a, b, h) in r["dangers"]],
        climbs=[dict(name=n, x0=a, x1=b, h0=c, h1=d, exit_x=ex, exit_h=eh) for (n, a, b, c, d, ex, eh) in r.get("grimpes", [])],
        ceiling=[list(c) for c in r["plafond"]],
    ))
dst = sys.argv[1] if len(sys.argv) > 1 else HERE
with open(os.path.join(dst, "Rework_Gameplay.json"), "w", encoding="utf-8") as f:
    json.dump(out, f, ensure_ascii=False, indent=1)
print("OK", sum(len(r["platforms"]) for r in out["rooms"]), "plateformes,", sum(len(r["blocks"]) for r in out["rooms"]), "blocs")
