# Usage : blender -b blender/derniereversionpourraf.blend --python blender/niveaux/lancer_route.py [-- rendre]
# Construit la route, sauve une copie (blender/niveau_route_v1.blend) puis (option) rend les apercus.
import bpy, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
exec(open(os.path.join(HERE, "build_route.py"), encoding="utf-8").read())
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(REPO, "blender", "niveau_route_v1.blend"), copy=True)
if "test" in sys.argv:
    OUT_ROUTE, PCT_ROUTE, SAMPLES_ROUTE = os.path.join(REPO, "docs", "niveaux", "route", "_tests"), 60, 24
    if os.environ.get("ROUTE_FULL"): OUT_ROUTE, PCT_ROUTE, SAMPLES_ROUTE = os.environ["ROUTE_FULL"], 100, 64      # rendu pleine qualite (1600x900)
    VUES = {"sac": ("RT_CAM_Jeu_2_Sac", "02-sac-en-vol.png"), "canettes": ("RT_CAM_Jeu_3_Canettes", "03-canettes.png"),
            "carton": ("RT_CAM_Jeu_4_Carton_Pneu", "04-carton-pneu.png"), "ensemble": ("RT_CAM_Vue_Ensemble", "06-vue-ensemble-LD.png"),
            "echelle": ("RT_CAM_Echelle_Clic", "07-echelle-clic.png"), "arbre": ("RT_CAM_Detail_Arbre", "11-detail-arbre.png"), "bacs": ("RT_CAM_Detail_Bacs", "12-detail-bacs.png"), "largea": ("RT_CAM_Rue_Large_A", "13-rue-large-a.png"), "largeb": ("RT_CAM_Rue_Large_B", "14-rue-large-b.png"), "depart": ("RT_CAM_Jeu_1_Depart", "01-depart.png"), "egout": ("RT_CAM_Jeu_5_Egout", "05-cascade-egout.png"), "facade": ("RT_CAM_Detail_Facade", "09-detail-facade.png"), "voiture": ("RT_CAM_Detail_Voiture", "10-detail-voiture.png")}
    RENDUS_ROUTE = [(VUES[k][0], VUES[k][1], 1, k == "ensemble") for k in VUES if k in sys.argv]
    exec(open(os.path.join(HERE, "rendre_route.py"), encoding="utf-8").read())
elif "rendre" in sys.argv:
    exec(open(os.path.join(HERE, "rendre_route.py"), encoding="utf-8").read())
