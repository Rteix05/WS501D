# -*- coding: utf-8 -*-
"""Rework : cameras de controle et de jeu des pieces du rez-de-chaussee (rejouable, etiquette rw_cams_<piece>).
Cameras de jeu a Y = -0,10 (2,25 m devant le couloir de jeu Y = 2,15, comme le N2), clip_start 1,0."""
import bpy, math
from mathutils import Vector

F = -2.60
PIECES = {
    "CI": ("CI_90_CAMERAS", 12.3, 29.0, 2.6, [("Jeu_1_Pied_Escalier_Banc", 17.8, 0.9), ("Jeu_2_Console_Cartons", 21.6, 1.3),
                                              ("Jeu_3_Cimaise_Hall", 23.5, 2.1), ("Jeu_4_Armoire_Porte", 27.6, 1.5)]),
    "N3": ("N3_90_CAMERAS", 29.0, 43.5, 3.0, [("Jeu_1_Entree_Table", 30.8, 0.9), ("Jeu_2_Plan_Evier", 33.4, 1.4),
                                              ("Jeu_3_Cuisiniere_Etageres", 37.6, 1.8), ("Jeu_4_Frigo_Barriere", 41.9, 1.6)]),
    "SAL": ("SAL_90_CAMERAS", 43.5, 59.5, 4.5, [("Jeu_1_Jouets_Table", 45.4, 0.9), ("Jeu_2_Canape", 48.6, 1.3),
                                                ("Jeu_3_TV_Cheminee", 52.2, 1.4), ("Jeu_4_Bibliotheque", 55.3, 1.8),
                                                ("Jeu_5_Entrait", 52.0, 2.9), ("Jeu_6_Porte_Fenetre", 58.2, 1.4)]),
}

def cam(col, name, loc, rot=None, target=None, lens=30, clip=1.0, ortho=None, tag=""):
    cd = bpy.data.cameras.new(name)
    cd.lens, cd.clip_start, cd.clip_end = lens, clip, 80
    if ortho:
        cd.type, cd.ortho_scale = "ORTHO", ortho
    ob = bpy.data.objects.new(name, cd)
    bpy.data.collections[col].objects.link(ob)
    ob["rw"] = tag
    ob.location = loc
    if target:
        ob.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    else:
        ob.rotation_euler = rot
    return ob

def faire(cle):
    col, x0, x1, hmax, jeux = PIECES[cle]
    tag = "rw_cams_" + cle
    for o in [o for o in bpy.data.objects if o.get("rw") == tag]:
        bpy.data.objects.remove(o, do_unlink=True)
    for (n, x, h) in jeux:
        cam(col, "%s_CAM_%s" % (cle, n), (x, -0.10, F + h), rot=(math.radians(76), 0, 0), tag=tag)
    w = x1 - x0 + 0.6
    cam(col, "%s_CAM_Coupe_Ortho" % cle, ((x0 + x1) / 2, 1.88, F + hmax / 2 + 0.25), rot=(math.radians(90), 0, 0),
        clip=0.01, ortho=max(w, (hmax + 0.8) * 16 / 9), tag=tag)
    if cle == "CI":       # couloir etroit : depuis l'angle avant droit, vers l'escalier
        cam(col, "CI_CAM_Vue_Ensemble", (28.55, 0.0, F + 3.1), target=(20.5, 2.3, F + 0.5), lens=14, clip=0.05, tag=tag)
    else:
        cam(col, "%s_CAM_Vue_Ensemble" % cle, (x0 + 0.6, -1.9, F + min(hmax, 3.0) - 0.4),
            target=(x0 + (x1 - x0) * 0.62, 2.2, F + 0.5), lens=14, clip=0.05, tag=tag)

for cle in globals().get("CAM_PIECES", ["N3"]):
    if bpy.data.collections.get(PIECES[cle][0]):
        faire(cle)
print("cameras ok")
