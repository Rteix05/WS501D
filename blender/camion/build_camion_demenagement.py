# -*- coding: utf-8 -*-
"""Camion de DEMENAGEMENT + objets de la maison du niveau ROUTE de OUT!  ->  blender/Camion_Demenagement.glb et blender/Objet_*.glb
Meme fonctionnement que Cosmo.glb / RobotVacuumv2.glb : un .glb par objet, animations en pistes NLA
(une piste = un clip). Lancer :  blender -b --python blender/camion/build_camion_demenagement.py
Repere du camion : l'avant est +X (il avance vers la droite, comme le niveau), le cote visible par la camera est -Y,
le sol est a Z = 0, centre du camion a Y = 0, longueur 4,2 m. Dans la scene il est pose au couloir de jeu Y = 2,15.
DA : couleurs de la charte (jaune soleil, sarcelle, rouge bonbon, orange, chrome, encre marine), rendu brillant."""
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(REPO, "blender")
bpy.ops.wm.read_factory_settings(use_empty=True)

col = bpy.data.collections.new("CAMION")
bpy.context.scene.collection.children.link(col)
CTX = {"C": {"ARCHI": col}, "COL": "ARCHI", "TAG": "camion"}
exec(open(os.path.join(REPO, "blender", "niveaux", "helpers_maison.py"), encoding="utf-8").read())
F = 0.0   # ici le sol est a Z = 0 (les helpers de l'equipe ajoutent F aux hauteurs)

def hx(h):
    h = h.lstrip("#")
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(((x + 0.055) / 1.055) ** 2.4 if x > 0.04045 else x / 12.92 for x in c)

# ------------------------------------------------------------------ materiaux (palette de la charte)
JAUNE = mat("CP_Jaune_Soleil", hx("#E9B22A"), 0.30, coat=0.9)
JAUNE_F = mat("CP_Jaune_Fonce", hx("#B8801A"), 0.35, coat=0.6)
SARCELLE = mat("CP_Sarcelle", hx("#1FA7A8"), 0.28, coat=0.9)
ROUGE = mat("CP_Rouge_Bonbon", hx("#C8302F"), 0.25, coat=1.0)
ORANGE = mat("CP_Orange_Vif", hx("#F2702B"), 0.28, coat=0.8)
CHROME = mat("CP_Chrome", hx("#8D93A0"), 0.18, metal=1.0)
OR = mat("CP_Or", hx("#D9A53A"), 0.22, metal=1.0)
ENCRE = mat("CP_Encre_Marine", hx("#22202A"), 0.5, coat=0.3)
PNEU = mat("CP_Pneu", hx("#15141A"), 0.75)
BLANC = mat("CP_Blanc", hx("#F2EFE6"), 0.35, coat=0.5)
VERRE = mat("CP_Vitre", hx("#9FD6DC"), 0.05, alpha=0.40, emit=hx("#FFB45A"), strength=0.25)
HABIT = mat("CP_Habitacle", hx("#10343A"), 0.6)
PHARE = mat("CP_Phare", hx("#FFE45C"), 0.2, emit=hx("#FFE45C"), strength=6.0)
FEU_AR = mat("CP_Feu_Arriere", hx("#FF2A1F"), 0.2, emit=hx("#FF2A1F"), strength=4.0)
GYRO = mat("CP_Gyrophare", hx("#F2702B"), 0.2, emit=hx("#F2702B"), strength=5.0)
PEAU = mat("CP_Peau", hx("#E8A36B"), 0.6)
SAC = mat("CP_Sac_Noir", hx("#2A2535"), 0.22, coat=1.0)
SAC_J = mat("CP_Sac_Jaune_Tri", hx("#E9B22A"), 0.22, coat=1.0)
CARTON = mat_pattern("CP_Carton", "noise", (0.33, 0.17, 0.05), (0.43, 0.24, 0.08), 14.0, 0.85)
CARTON_FONCE = mat_pattern("CP_Carton_Fonce", "noise", (0.30, 0.17, 0.06), (0.38, 0.22, 0.09), 14.0, 0.85)
RUBAN = mat("CP_Ruban_Adhesif", hx("#D8C79A"), 0.3, coat=0.6)
INTERIEUR = mat("CP_Interieur_Caisse", hx("#7C7466"), 0.8)
KRAFT = mat("CP_Kraft", hx("#B98A52"), 0.75)
KRAFT_F = mat("CP_Kraft_Fonce", hx("#9A6B38"), 0.8)
GRIS_CAISSE = mat("CP_Gris_Caisse", hx("#B8BCC4"), 0.4, metal=0.3)
ROUGE_F = mat("CP_Rouge_Fonce", hx("#8F2022"), 0.35, coat=0.6)
VERRE_V = mat("CP_Bouteille_Verte", hx("#2FA860"), 0.06, alpha=0.75, emit=hx("#2FA860"), strength=0.4)

# ------------------------------------------------------------------ outils
def objs_new():
    return [o for o in col.objects]

def prism(name, pts, y0, y1, m, b=0.0, seg=3):
    """Profil (x, z) extrude entre y0 et y1."""
    bm = bmesh.new()
    a = [bm.verts.new((x, y0, z)) for x, z in pts]
    c = [bm.verts.new((x, y1, z)) for x, z in pts]
    bm.faces.new(a[::-1]); bm.faces.new(c)
    n = len(pts)
    for i in range(n):
        bm.faces.new((a[i], a[(i + 1) % n], c[(i + 1) % n], c[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    ob = mk(name, bm, m)
    if b:
        bev(ob, b, seg)
    return ob

def wheel_mesh(name, r, w, m, seg=32, b=0.01):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg, radius1=r, radius2=r, depth=w)
    bmesh.ops.rotate(bm, cent=(0, 0, 0), matrix=Matrix.Rotation(math.pi / 2, 3, "X"), verts=bm.verts)
    ob = mk(name, bm, m, smooth=True)
    if b:
        bev(ob, b, 2)
    return ob

def text_mesh(name, body, size, m, loc, rot=(math.pi / 2, 0, 0), extrude=0.008, align="CENTER"):
    cu = bpy.data.curves.new(name + "_c", "FONT")
    cu.body, cu.size, cu.extrude, cu.align_x, cu.align_y = body, size, extrude, align, "CENTER"
    t = bpy.data.objects.new(name + "_t", cu)
    col.objects.link(t)
    bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(t.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    col.objects.unlink(t); bpy.data.objects.remove(t); bpy.data.curves.remove(cu)
    me.materials.append(m)
    ob = link(bpy.data.objects.new(name, me))
    ob.location, ob.rotation_euler = loc, rot
    return ob

def clip(ob, name, keys, axis=1, linear=True):
    """Cle d'animation en piste NLA (un clip = une piste, comme dans Cosmo.glb). keys : [(image, valeur)]."""
    ob.animation_data_create()
    for fr, v in keys:
        ob.rotation_euler[axis] = v
        ob.keyframe_insert("rotation_euler", index=axis, frame=fr)
    act = ob.animation_data.action
    act.name = "%s_%s" % (name, ob.name)
    if linear:
        for fc in act.fcurves if hasattr(act, "fcurves") else []:
            for kp in fc.keyframe_points:
                kp.interpolation = "LINEAR"
    tr = ob.animation_data.nla_tracks.new()
    tr.name = name
    st = tr.strips.new(name, int(keys[0][0]), act)
    st.name = name
    ob.animation_data.action = None

def empty(name, loc, rot=(0, 0, 0)):
    e = bpy.data.objects.new(name, None)
    col.objects.link(e)
    e.location, e.rotation_euler = loc, rot
    return e

# ================================================================== CAMION
def build_camion():
    bpy.ops.object.select_all(action="DESELECT")
    # chassis et ailes
    box("Camion_Chassis", 0.05, 4.2, -0.78, 0.78, 0.42, 0.72, ENCRE, b=0.03)
    # caisse de demenagement : grande boite blanche, ouverte a l'arriere (rideau enroule), pleine de cartons et de meubles
    caisse = box("Camion_Caisse", 0.15, 2.85, -0.82, 0.82, 0.72, 2.30, BLANC, b=0.07)
    bmc = bmesh.new(); bm_box(bmc, 0.0, 2.70, -0.72, 0.72, 0.84, 2.18)
    ctc = mk("tmp_cut_caisse", bmc, BLANC)
    md = caisse.modifiers.new("CutCaisse", "BOOLEAN"); md.operation, md.object, md.solver = "DIFFERENCE", ctc, "EXACT"
    dg = bpy.context.evaluated_depsgraph_get()
    caisse.data = bpy.data.meshes.new_from_object(caisse.evaluated_get(dg)); caisse.modifiers.clear()
    bpy.data.objects.remove(ctc, do_unlink=True)
    box("Camion_Caisse_Jupe", 0.15, 2.85, -0.84, 0.84, 0.62, 0.84, JAUNE_F, b=0.04)
    box("Camion_Plancher_Caisse", -0.20, 2.72, -0.74, 0.74, 0.78, 0.86, CARTON_FONCE, b=0.01)
    box("Camion_Interieur_Fond", 2.66, 2.72, -0.72, 0.72, 0.86, 2.18, INTERIEUR)
    for s_ in (-1, 1):
        box("Camion_Interieur_Paroi_%d" % s_, 0.0, 2.70, s_ * 0.715, s_ * 0.72, 0.86, 2.18, INTERIEUR)
        box("Camion_Montant_Ar_%d" % s_, 0.10, 0.24, s_ * 0.70, s_ * 0.84, 0.72, 2.30, SARCELLE, b=0.02)
        for i, x in enumerate((0.8, 1.45, 2.1)):
            box("Camion_Nervure_%d_%d" % (i, s_), x - 0.03, x + 0.03, s_ * 0.82, s_ * 0.85, 0.90, 2.22, GRIS_CAISSE, b=0.01)
        box("Camion_Bande_Haute_%d" % s_, 0.15, 2.85, s_ * 0.82, s_ * 0.845, 1.92, 2.06, SARCELLE, b=0.004)
        box("Camion_Bande_Basse_%d" % s_, 0.15, 2.85, s_ * 0.82, s_ * 0.845, 0.90, 1.00, JAUNE, b=0.004)
    box("Camion_Linteau_Ar", 0.06, 0.26, -0.80, 0.80, 2.16, 2.34, SARCELLE, b=0.03)
    wm = wheel_mesh("Camion_Rideau_Enroule", 0.13, 1.5, BLANC, seg=24, b=0.0); wm.location = (0.16, 0.0, 2.04)
    for k in range(9):
        box("Camion_Rideau_Cote_%d" % k, 0.04, 0.30, -0.76 + 0.19 * k, -0.74 + 0.19 * k, 1.93, 2.15, GRIS_CAISSE)
    # chargement visible par l'arriere : cartons empiles et sangles, canape, lampadaire, matelas
    rr = random.Random(7)
    for col_, (x, y, nb) in enumerate([(0.55, -0.50, 3), (0.55, 0.0, 3), (0.55, 0.50, 3), (1.15, -0.45, 3), (1.15, 0.15, 3), (1.15, 0.52, 2)]):
        z = 0.86
        for lv in range(nb):
            hh = rr.uniform(0.30, 0.38); ww = rr.uniform(0.44, 0.54)
            box("Cargaison_Carton_%d_%d" % (col_, lv), x - ww / 2 + rr.uniform(-0.03, 0.03), x + ww / 2, y - 0.23, y + 0.23, z, z + hh, (KRAFT, KRAFT_F, KRAFT)[(col_ + lv) % 3], b=0.012)
            box("Cargaison_Ruban_%d_%d" % (col_, lv), x - 0.02, x + 0.02, y - 0.235, y + 0.235, z + hh - 0.005, z + hh + 0.003, RUBAN)
            z += hh
    box("Cargaison_Canape_Assise", 1.70, 2.45, -0.50, 0.30, 0.86, 1.18, ROUGE, b=0.05)
    box("Cargaison_Canape_Dossier", 2.30, 2.50, -0.50, 0.30, 1.18, 1.70, ROUGE, b=0.05)
    for s_ in (-1, 1):
        box("Cargaison_Canape_Accoudoir_%d" % s_, 1.70, 2.50, -0.10 + s_ * 0.45 - 0.07, -0.10 + s_ * 0.45 + 0.07, 0.86, 1.40, ROUGE_F, b=0.04)
    box("Cargaison_Matelas", 1.40, 2.60, 0.55, 0.66, 0.90, 2.10, BLANC, b=0.03)
    cyl("Cargaison_Lampadaire_Pied", 1.55, 0.45, 0.86, 1.95, 0.025, ENCRE, seg=8)
    cyl("Cargaison_Lampadaire_Abat_Jour", 1.55, 0.45, 1.80, 2.10, 0.17, JAUNE, r2=0.12, seg=14, b=0.0)
    for s in (-1, 1):                                                # feux arriere
        sphere("Camion_Feu_Ar_%d" % s, 0.10, s * 0.79, 0.98, (0.06, 0.04, 0.10), FEU_AR)
    box("Camion_Pare_Chocs_Ar", -0.28, -0.16, -0.78, 0.78, 0.45, 0.58, CHROME, b=0.02)
    # cabine : profil de cote (x, z)
    cab = prism("Camion_Cabine", [(2.88, 0.70), (4.18, 0.70), (4.24, 1.26), (4.04, 1.40), (3.74, 2.02), (2.88, 2.02)],
                -0.82, 0.82, SARCELLE, b=0.0)
    # habitacle creuse derriere chaque vitre laterale : on voit le chauffeur, le volant, le tableau de bord
    cuts = []
    for s_ in (-1, 1):
        bmc = bmesh.new()
        bm_box(bmc, 3.00, 3.76, min(s_ * 0.05, s_ * 0.95), max(s_ * 0.05, s_ * 0.95), 1.40, 1.92)
        ct = mk("tmp_cut_%d" % s_, bmc, SARCELLE)
        md = cab.modifiers.new("Cut%d" % s_, "BOOLEAN")
        md.operation, md.object, md.solver = "DIFFERENCE", ct, "EXACT"
        cuts.append(ct)
    bev(cab, 0.09, 3)
    dg = bpy.context.evaluated_depsgraph_get()
    me_ = bpy.data.meshes.new_from_object(cab.evaluated_get(dg))
    cab.modifiers.clear(); cab.data = me_
    for ct in cuts:
        bpy.data.objects.remove(ct, do_unlink=True)
    for s_ in (-1, 1):                                       # fond sombre, siege rouge, appuie-tete
        box("Camion_Habitacle_Fond_%d" % s_, 3.00, 3.76, s_ * 0.045, s_ * 0.06, 1.40, 1.92, HABIT)
        box("Camion_Habitacle_Plafond_%d" % s_, 3.00, 3.76, min(s_ * 0.06, s_ * 0.80), max(s_ * 0.06, s_ * 0.80), 1.90, 1.915, HABIT)
        box("Camion_Habitacle_Plancher_%d" % s_, 3.00, 3.76, min(s_ * 0.06, s_ * 0.80), max(s_ * 0.06, s_ * 0.80), 1.395, 1.41, HABIT)
    box("Camion_Siege_Dossier", 3.04, 3.14, -0.64, -0.26, 1.0, 1.72, ROUGE, b=0.03)
    box("Camion_Siege_Appuitete", 3.05, 3.16, -0.56, -0.34, 1.66, 1.84, ROUGE, b=0.03)
    box("Camion_Siege_Assise", 3.04, 3.44, -0.64, -0.26, 0.90, 1.0, ROUGE, b=0.03)
    box("Camion_Capot_Bande", 3.9, 4.25, -0.835, 0.835, 0.98, 1.10, JAUNE, b=0.01)
    prism("Camion_Pare_Brise", [(3.98, 1.46), (3.77, 1.96), (3.80, 1.99), (4.01, 1.49)], -0.68, 0.68, VERRE)
    for s in (-1, 1):
        prism("Camion_Vitre_%d" % s, [(3.00, 1.40), (3.76, 1.40), (3.56, 1.92), (3.00, 1.92)],
              s * 0.80, s * 0.835, VERRE)
        box("Camion_Porte_Ligne_%d" % s, 3.78, 3.80, s * 0.82, s * 0.84, 0.76, 1.95, ENCRE)
        box("Camion_Poignee_%d" % s, 3.40, 3.62, s * 0.83, s * 0.87, 1.28, 1.32, CHROME, b=0.008)
        box("Camion_Marche_%d" % s, 3.05, 3.65, s * 0.82, s * 0.92, 0.50, 0.58, ENCRE, b=0.01)
        box("Camion_Retro_Bras_%d" % s, 4.0, 4.04, s * 0.86, s * 1.0, 1.48, 1.52, ENCRE)
        box("Camion_Retro_%d" % s, 3.98, 4.08, s * 0.98, s * 1.06, 1.38, 1.72, ENCRE, b=0.02)
    # chauffeur (eboueur) vu par la vitre cote camera
    sphere("Chauffeur_Tete", 3.30, -0.45, 1.58, (0.16, 0.16, 0.17), PEAU)
    sphere("Chauffeur_Casquette", 3.30, -0.45, 1.70, (0.17, 0.17, 0.10), ORANGE)
    box("Chauffeur_Visiere", 3.40, 3.56, -0.57, -0.33, 1.68, 1.71, ORANGE, b=0.01)
    box("Chauffeur_Torse", 3.18, 3.46, -0.62, -0.28, 0.95, 1.42, ORANGE, b=0.05)
    sphere("Chauffeur_Oeil", 3.44, -0.60, 1.60, (0.025, 0.02, 0.035), ENCRE)
    # calandre, pare-chocs, phares, gyrophare, echappement
    box("Camion_Calandre", 4.20, 4.25, -0.52, 0.52, 0.78, 1.22, ENCRE, b=0.01)
    for i in range(5):
        box("Camion_Calandre_Barre_%d" % i, 4.24, 4.28, -0.46, 0.46, 0.84 + i * 0.08, 0.88 + i * 0.08, CHROME, b=0.006)
    box("Camion_Pare_Chocs_Av", 4.16, 4.34, -0.84, 0.84, 0.46, 0.70, CHROME, b=0.04)
    for s in (-1, 1):
        sphere("Camion_Phare_%d" % s, 4.22, s * 0.66, 1.10, (0.07, 0.14, 0.14), PHARE)
    gy = empty("Gyro_Pivot", (3.35, 0.0, 2.02))
    cyl("Camion_Gyro_Socle", 0, 0, 0.0, 0.05, 0.14, ENCRE).parent = gy
    cyl("Camion_Gyrophare", 0, 0, 0.05, 0.22, 0.12, GYRO, r2=0.09).parent = gy
    cyl("Camion_Echappement", 2.78, -0.88, 0.72, 2.45, 0.055, CHROME)
    cyl("Camion_Echappement_Bec", 2.78, -0.88, 2.45, 2.52, 0.075, ENCRE)
    # emblemes sur la benne (aucun texte) : badge rond blanc + poubelle, fleche de tri, bande de signalisation
    for sg in (-1, 1):
        yo = sg * 0.855
        y0, y1 = (yo - 0.014, yo + 0.004) if sg < 0 else (yo - 0.004, yo + 0.014)
        cx, cz = 1.55, 1.52
        for nm, r_, w_, mt, dy in (("Anneau", 0.47, 0.012, ROUGE, 0.0), ("Badge", 0.42, 0.016, BLANC, 0.006)):
            wm = wheel_mesh("Camion_Emb_%s_%d" % (nm, sg), r_, w_, mt, seg=40, b=0)
            wm.location = (cx, yo + sg * dy, cz)
        def ic(nm, pts, mt, dy=0.014):
            yy = yo + sg * dy
            return prism("Camion_Emb_%s_%d" % (nm, sg), [(cx + a * sg_x(sg), cz + b) for a, b in pts], yy - 0.004, yy + 0.004, mt)
        # la poubelle se lit de la camera : x miroir cote +Y
        def sg_x(sg_): return 1.0 if sg_ < 0 else -1.0
        ic("Maison_Corps", [(-0.17, -0.12), (0.17, -0.12), (0.17, 0.10), (-0.17, 0.10)], ENCRE)
        ic("Maison_Toit", [(-0.25, 0.10), (0.25, 0.10), (0.0, 0.31)], ROUGE, 0.017)
        ic("Maison_Porte", [(-0.045, -0.12), (0.045, -0.12), (0.045, 0.02), (-0.045, 0.02)], JAUNE, 0.02)
        ic("Maison_Fenetre_G", [(-0.14, 0.00), (-0.08, 0.00), (-0.08, 0.07), (-0.14, 0.07)], BLANC, 0.02)
        ic("Maison_Fenetre_D", [(0.08, 0.00), (0.14, 0.00), (0.14, 0.07), (0.08, 0.07)], BLANC, 0.02)
        ic("Cheminee", [(0.10, 0.20), (0.16, 0.20), (0.16, 0.30), (0.10, 0.30)], ENCRE, 0.017)
        ic("Fleche", [(-0.27, -0.27), (0.17, -0.27), (0.17, -0.32), (0.31, -0.23), (0.17, -0.14), (0.17, -0.19), (-0.27, -0.19)], ROUGE, 0.02)
        pass
    # roues : un vide par essieu pour la rotation, pneu + jante chrome + moyeu jaune
    roues = []
    for nom, x in (("Ar", 1.05), ("Ar2", 1.62), ("Av", 3.50)):
        for s, side in ((-1, "G"), (1, "D")):
            e = empty("Roue_%s_%s" % (nom, side), (x, s * 0.80, 0.46))
            p = wheel_mesh("Pneu_%s_%s" % (nom, side), 0.46, 0.30, PNEU)
            j = wheel_mesh("Jante_%s_%s" % (nom, side), 0.27, 0.32, CHROME, b=0.01)
            h = wheel_mesh("Moyeu_%s_%s" % (nom, side), 0.12, 0.35, JAUNE, b=0.01)
            for o in (p, j, h):
                o.parent = e
            for k in range(6):                                       # ecrous
                a = k * math.pi / 3
                n = wheel_mesh("Ecrou_%s_%s_%d" % (nom, side, k), 0.025, 0.37, OR, seg=8, b=0)
                n.location = (0.17 * math.cos(a), 0, 0.17 * math.sin(a))
                n.parent = e
            roues.append(e)
        for s in (-1, 1):                                            # garde-boue
            prism("Garde_Boue_%s_%d" % (nom, s), [(x - 0.56, 0.62), (x + 0.56, 0.62), (x + 0.50, 0.80), (x - 0.50, 0.80)],
                  s * 0.60, s * 0.92, ENCRE, b=0.03)
    # rampe de chargement : planche articulee au bord du plancher. Au repos elle descend vers la route ; le clip Lancer la releve d'un coup (les cartons partent vers le jouet).
    piv = empty("Rampe_Pivot", (0.0, 0.0, 0.84), (0, math.radians(-30), 0))
    for o in (box("Rampe_Plaque", -1.10, 0.0, -0.66, 0.66, -0.035, 0.0, JAUNE_F, b=0.01),
              box("Rampe_Rebord_G", -1.10, 0.0, -0.69, -0.64, 0.0, 0.07, ORANGE, b=0.01),
              box("Rampe_Rebord_D", -1.10, 0.0, 0.64, 0.69, 0.0, 0.07, ORANGE, b=0.01)):
        o.parent = piv
    for k in range(8):
        box("Rampe_Tasseau_%d" % k, -1.05 + k * 0.13, -1.01 + k * 0.13, -0.60, 0.60, 0.0, 0.012, ENCRE).parent = piv
    # animations (24 i/s) : Roulage (boucle), Lancer, Gyrophare (boucle)
    for e in roues:
        clip(e, "Roulage", [(1, 0.0), (25, 2 * math.pi)], axis=1)
    clip(piv, "Lancer", [(1, math.radians(-30)), (8, math.radians(-24)), (15, math.radians(28)), (21, math.radians(24)), (34, math.radians(-26)), (48, math.radians(-30))], axis=1, linear=False)
    clip(gy, "Gyrophare", [(1, 0.0), (25, 2 * math.pi)], axis=2)
    return roues

build_camion()

# ================================================================== DETAILS du camion : usure, equipement, vie
CRASSE = mat("CP_Crasse", (0.07, 0.05, 0.03), 0.95, alpha=0.5)
ROUILLE = mat_pattern("CP_Rouille", "noise", (0.30, 0.10, 0.04), (0.50, 0.20, 0.07), 30.0, 0.9, bump=0.4)
VERT_P = mat("CP_Sapin_Parfum", hx("#2FA860"), 0.5)
AMBRE = mat("CP_Ambre", hx("#FFA21F"), 0.2, emit=hx("#FFA21F"), strength=2.5)
CAOUT = mat("CP_Caoutchouc", (0.03, 0.03, 0.035), 0.9)
HIVIS = mat("CP_Reflechissant", hx("#EDEFE9"), 0.25, metal=0.2, emit=hx("#EDEFE9"), strength=0.25)

def cyl_ax(name, p0, p1, r, m, seg=12, r2=None):
    p0, p1 = Vector(p0), Vector(p1)
    d = p1 - p0
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg, radius1=r, radius2=(r if r2 is None else r2), depth=d.length)
    rot = Vector((0, 0, 1)).rotation_difference(d.normalized()).to_matrix().to_4x4()
    bmesh.ops.transform(bm, matrix=Matrix.Translation((p0 + p1) / 2) @ rot, verts=bm.verts)
    return mk(name, bm, m, smooth=True)

def rivets(name, pts, r=0.013, m=None):
    bm = bmesh.new()
    for (x, y, z) in pts:
        vs = bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=5, radius=r)["verts"]
        bmesh.ops.translate(bm, vec=(x, y, z), verts=vs)
    return mk(name, bm, m or CHROME, smooth=True)

def detail_camion():
    rd = random.Random(11)
    for s_ in (-1, 1):
        yb = s_ * 0.84
        # --- rivets et cordons de soudure de la benne, joints de tole
        rivets("Camion_Rivets_Jupe_%d" % s_, [(0.24 + 0.115 * k, yb + s_ * 0.004, 0.80) for k in range(23)], 0.012)
        rivets("Camion_Rivets_Bande_%d" % s_, [(0.24 + 0.115 * k, s_ * 0.846, 1.045) for k in range(23)], 0.011, OR)
        box("Camion_Joint_H_%d" % s_, 0.18, 2.82, s_ * 0.822, s_ * 0.834, 1.43, 1.452, JAUNE_F, b=0.004)
        for k, x in enumerate((0.38, 0.82, 1.27, 1.72, 2.17, 2.62)):
            box("Camion_Joint_V_%d_%d" % (s_, k), x - 0.008, x + 0.008, s_ * 0.822, s_ * 0.834, 0.96, 1.43, JAUNE_F)
        # --- crasse du bas, coulures, eclaboussures des roues
        box("Camion_Crasse_Bas_%d" % s_, 0.16, 2.82, s_ * 0.838, s_ * 0.845, 0.62, 0.76, CRASSE, b=0.006)
        box("Camion_Crasse_Cabine_%d" % s_, 2.90, 4.20, s_ * 0.822, s_ * 0.832, 0.70, 0.84, CRASSE, b=0.006)
        for k in range(16):
            x = rd.uniform(0.3, 2.7)
            ln = rd.uniform(0.12, 0.42)
            box("Camion_Coulure_%d_%d" % (s_, k), x, x + rd.uniform(0.012, 0.03), s_ * 0.846, s_ * 0.852, 0.62 - ln * 0.0 + 0.0 if False else 0.88 - ln, 0.88, CRASSE)
        for k in range(5):                                                      # petites zones de rouille
            x = rd.choice([0.32, 0.9, 1.4, 2.0, 2.7])
            box("Camion_Rouille_%d_%d" % (s_, k), x, x + rd.uniform(0.05, 0.14), s_ * 0.842, s_ * 0.856, 0.63, rd.uniform(0.68, 0.78), ROUILLE, b=0.006)
        # --- boite a outils, barre anti-encastrement, rangement
        box("Camion_Coffre_%d" % s_, 2.02, 2.70, s_ * 0.70, s_ * 0.90, 0.24, 0.58, JAUNE_F, b=0.02)
        box("Camion_Coffre_Loquet_%d" % s_, 2.34, 2.40, s_ * 0.90, s_ * 0.93, 0.46, 0.52, CHROME, b=0.006)
        for k in (0, 1):
            cyl_ax("Camion_Coffre_Charn_%d_%d" % (s_, k), (2.06 + k * 0.58, s_ * 0.915, 0.30), (2.06 + k * 0.58, s_ * 0.915, 0.52), 0.012, CHROME, 8)
        cyl_ax("Camion_Barre_Laterale_%d" % s_, (0.30, s_ * 0.90, 0.46), (2.0, s_ * 0.90, 0.46), 0.022, CHROME, 8)
        for x in (0.45, 1.2, 1.9):
            cyl_ax("Camion_Barre_Pied_%d_%d" % (s_, int(x * 100)), (x, s_ * 0.90, 0.46), (x, s_ * 0.80, 0.52), 0.016, CHROME, 6)
        # --- cabine : cadres de vitre, joint de porte, poignee encastree, retro avec miroir, bavette
        yf = s_ * 0.832
        for nm, (x0, x1, z0, z1) in (("H", (2.97, 3.80, 1.92, 1.97)), ("B", (2.97, 3.60, 1.36, 1.41)), ("G", (2.97, 3.02, 1.36, 1.97))):
            box("Camion_Vitre_Cadre_%s_%d" % (nm, s_), x0, x1, yf, yf + s_ * 0.014, z0, z1, ENCRE, b=0.004)
        box("Camion_Porte_Ligne_B_%d" % s_, 2.95, 3.80, yf, yf + s_ * 0.008, 0.80, 0.815, ENCRE)
        box("Camion_Porte_Ligne_G_%d" % s_, 2.95, 2.965, yf, yf + s_ * 0.008, 0.80, 1.95, ENCRE)
        box("Camion_Poignee_Creux_%d" % s_, 3.36, 3.66, yf, yf + s_ * 0.004, 1.25, 1.35, ENCRE, b=0.004)
        box("Camion_Retro_Miroir_%d" % s_, 4.075, 4.085, s_ * 0.985, s_ * 1.045, 1.41, 1.69, CHROME, b=0.01)
        box("Camion_Bavette_%d" % s_, 3.05, 3.75, s_ * 0.80, s_ * 0.84, 0.64, 0.70, CAOUT, b=0.01)
        # --- garde-boue arriere + feux de position
        box("Camion_Bavette_Ar_%d" % s_, 0.50, 0.54, s_ * 0.68, s_ * 0.94, 0.10, 0.56, CAOUT, b=0.006)
        box("Camion_Bavette_Ar_Bande_%d" % s_, 0.495, 0.545, s_ * 0.70, s_ * 0.92, 0.30, 0.36, ROUGE)
        sphere("Camion_Feu_Pos_%d" % s_, 0.16, s_ * 0.84, 2.0, (0.03, 0.02, 0.03), AMBRE)
        for k in range(4):
            sphere("Camion_Feu_Toit_%d_%d" % (s_, k), 3.0 + 0.17 * k, s_ * 0.66, 2.04, (0.045, 0.045, 0.03), AMBRE)
        # --- echelle du ramasseur : montants chromes + barreaux antiderapants, a l'arriere
        for k in (-1, 1):
            cyl_ax("Camion_Echelle_Montant_%d_%d" % (s_, k), (0.12 + 0.07 * k, s_ * 0.80, 0.50), (0.12 + 0.07 * k, s_ * 0.80, 1.50), 0.014, CHROME, 8)
        for k in range(7):
            box("Camion_Echelle_Barreau_%d_%d" % (s_, k), 0.04, 0.20, s_ * 0.795, s_ * 0.815, 0.58 + k * 0.14, 0.60 + k * 0.14, OR, b=0.004)
        box("Camion_Marchepied_Ar_%d" % s_, -0.20, 0.20, s_ * 0.56, s_ * 0.80, 0.42, 0.46, ENCRE, b=0.01)
        for k in range(6):
            box("Camion_Marchepied_Strie_%d_%d" % (s_, k), -0.18 + 0.065 * k, -0.14 + 0.065 * k, s_ * 0.58, s_ * 0.78, 0.46, 0.468, JAUNE)
        # --- phares : bague chrome, clignotant, antibrouillard
        cyl_ax("Camion_Phare_Bague_%d" % s_, (4.17, s_ * 0.66, 1.10), (4.205, s_ * 0.66, 1.10), 0.185, CHROME, 22)
        box("Camion_Clignotant_%d" % s_, 4.20, 4.26, s_ * 0.76, s_ * 0.84, 0.92, 1.00, AMBRE, b=0.006)
        sphere("Camion_Antibrouillard_%d" % s_, 4.30, s_ * 0.56, 0.58, (0.045, 0.06, 0.06), PHARE)
        # --- feux arriere en trois lentilles, catadioptre
        box("Camion_Feu_Ar_Boitier_%d" % s_, -0.27, -0.22, s_ * 0.50, s_ * 0.78, 0.80, 1.14, ENCRE, b=0.012)
        for k, mt in enumerate((FEU_AR, AMBRE, HIVIS)):
            box("Camion_Feu_Ar_Lentille_%d_%d" % (s_, k), -0.285, -0.27, s_ * 0.54, s_ * 0.74, 0.83 + k * 0.105, 0.92 + k * 0.105, mt, b=0.004)
        box("Camion_Catadioptre_%d" % s_, -0.285, -0.27, s_ * 0.62, s_ * 0.74, 0.60, 0.68, ROUGE, b=0.006)
    # --- arriere : peigne de la tremie, joint, plaque, bande de securite, crochet
    box("Camion_Plaque_Ar", -0.305, -0.285, -0.24, 0.24, 0.50, 0.62, BLANC, b=0.006)
    box("Camion_Plaque_Ar_Bord", -0.31, -0.30, -0.25, 0.25, 0.49, 0.50, ENCRE)
    box("Camion_Plaque_Ar_Bord2", -0.31, -0.30, -0.25, 0.25, 0.62, 0.63, ENCRE)
    box("Camion_Plaque_Ar_EU", -0.31, -0.295, -0.245, -0.19, 0.50, 0.62, SARCELLE)
    for k in range(6):
        box("Camion_Plaque_Ar_Signe_%d" % k, -0.312, -0.30, -0.15 + 0.065 * k, -0.11 + 0.065 * k, 0.525, 0.595, ENCRE, b=0.002)
    for k in range(10):
        box("Camion_Bande_Secu_%d" % k, -0.30, -0.285, -0.78 + k * 0.156, -0.78 + k * 0.156 + 0.078, 0.62, 0.70, ROUGE if k % 2 else BLANC)
    cyl_ax("Camion_Crochet_Ar", (-0.26, 0.0, 0.46), (-0.38, 0.0, 0.46), 0.03, OR, 8)
    # --- avant : calandre detaillee, plaque, crochet de remorquage, essuie-glaces, pare-soleil, klaxons
    for k in range(7):
        box("Camion_Calandre_Fente_%d" % k, 4.205, 4.215, -0.44 + 0.147 * k, -0.40 + 0.147 * k, 0.82, 1.18, CHROME, b=0.002)
    box("Camion_Plaque_Av", 4.345, 4.36, -0.22, 0.22, 0.50, 0.62, BLANC, b=0.006)
    for k in range(5):
        box("Camion_Plaque_Av_Signe_%d" % k, 4.36, 4.368, -0.14 + 0.07 * k, -0.10 + 0.07 * k, 0.525, 0.595, ENCRE, b=0.002)
    cyl_ax("Camion_Crochet_Av", (4.34, 0.32, 0.52), (4.46, 0.32, 0.52), 0.028, OR, 8)
    for y_, a_ in ((-0.34, 0.0), (0.06, 0.0)):
        tube("Camion_Essuie_%d" % int(y_ * 100), [(3.972, y_, 1.50), (3.905, y_ + 0.19, 1.74)], 0.008, ENCRE)
    box("Camion_Pare_Soleil", 3.70, 4.04, -0.70, 0.70, 2.00, 2.045, ORANGE, b=0.012)
    for sy in (-0.28, 0.28):
        cyl_ax("Camion_Klaxon_%d" % int(sy * 10), (3.00, sy, 2.12), (3.55, sy, 2.12), 0.03, CHROME, 10, r2=0.06)
    box("Camion_Toit_Rail", 2.88, 3.74, -0.83, 0.83, 2.02, 2.055, ENCRE, b=0.01)
    # --- tableau de bord, volant, thermos, sapin magique, bras du chauffeur
    box("Camion_Tableau_Bord", 3.74, 3.98, -0.70, 0.70, 1.30, 1.44, ENCRE, b=0.02)
    for k in range(14):
        a = k * 2 * math.pi / 14
        box("Camion_Volant_%d" % k, 3.60 + 0.07 * math.sin(a) * 0.5 - 0.012, 3.60 + 0.07 * math.sin(a) * 0.5 + 0.012,
            -0.12 + 0.12 * math.cos(a) - 0.012, -0.12 + 0.12 * math.cos(a) + 0.012, 1.44 + 0.12 * math.sin(a) * 0.8 - 0.012,
            1.44 + 0.12 * math.sin(a) * 0.8 + 0.012, ENCRE)
    cyl_ax("Camion_Volant_Colonne", (3.68, -0.12, 1.34), (3.60, -0.12, 1.43), 0.02, ENCRE, 8)
    cyl("Camion_Thermos", 3.86, -0.46, 1.44, 1.62, 0.04, ROUGE)
    cyl("Camion_Thermos_Bouchon", 3.86, -0.46, 1.62, 1.66, 0.032, ENCRE)
    prism("Camion_Sapin_Magique", [(3.50, 1.86), (3.56, 1.74), (3.535, 1.74), (3.585, 1.62), (3.55, 1.62), (3.62, 1.50), (3.40, 1.50), (3.47, 1.62), (3.435, 1.62), (3.485, 1.74), (3.46, 1.74)][:0] or
          [(3.50, 1.78), (3.56, 1.68), (3.535, 1.68), (3.585, 1.58), (3.415, 1.58), (3.465, 1.68), (3.44, 1.68)], -0.285, -0.27, VERT_P)
    cyl_ax("Camion_Sapin_Fil", (3.50, -0.278, 1.92), (3.50, -0.278, 1.78), 0.004, ENCRE, 4)
    cyl_ax("Chauffeur_Bras", (3.30, -0.60, 1.28), (3.56, -0.24, 1.40), 0.055, ORANGE, 10)
    sphere("Chauffeur_Gant", 3.58, -0.22, 1.42, (0.06, 0.05, 0.055), ENCRE)
    sphere("Chauffeur_Nez", 3.46, -0.52, 1.56, (0.04, 0.035, 0.035), PEAU)
    box("Chauffeur_Bouche", 3.43, 3.47, -0.585, -0.57, 1.50, 1.52, ROUGE, b=0.004)
    for z in (1.14, 1.27):
        box("Chauffeur_Bande_Refl_%d" % int(z * 100), 3.17, 3.47, -0.625, -0.275, z, z + 0.05, HIVIS, b=0.004)
    # --- triangle de signalisation sur la benne
    for sg in (-1, 1):
        yo = sg * 0.862
        yy0, yy1 = (yo - 0.004, yo + 0.004)
        x0_, z0_ = 0.80, 1.28
        prism("Camion_Triangle_Danger_%d" % sg, [(x0_ - 0.14, z0_), (x0_ + 0.14, z0_), (x0_, z0_ + 0.25)], yy0, yy1, ROUGE, b=0.004)
        prism("Camion_Triangle_Fond_%d" % sg, [(x0_ - 0.10, z0_ + 0.025), (x0_ + 0.10, z0_ + 0.025), (x0_, z0_ + 0.20)], yy0 + sg * 0.002, yy1 + sg * 0.002, JAUNE)
        box("Camion_Triangle_Barre_%d" % sg, x0_ - 0.014, x0_ + 0.014, yo + sg * 0.004, yo + sg * 0.009, z0_ + 0.085, z0_ + 0.16, ENCRE)
        sphere("Camion_Triangle_Point_%d" % sg, x0_, yo + sg * 0.008, z0_ + 0.06, (0.016, 0.006, 0.016), ENCRE)
    # --- essieux, ressorts, reservoir et cardan sous le chassis
    for nm, x in (("Ar", 1.05), ("Ar2", 1.62), ("Av", 3.50)):
        cyl_ax("Essieu_%s" % nm, (x, -0.80, 0.46), (x, 0.80, 0.46), 0.045, ENCRE, 8)
        for s_ in (-1, 1):
            box("Ressort_%s_%d" % (nm, s_), x - 0.32, x + 0.32, s_ * 0.52, s_ * 0.60, 0.50, 0.56, CHROME, b=0.01)
    cyl_ax("Cardan", (0.9, 0.0, 0.44), (3.4, 0.0, 0.44), 0.04, CHROME, 8)

def sculpture_pneus():
    for nom in ("Ar", "Ar2", "Av"):
        for side in ("G", "D"):
            pneu_o = bpy.data.objects["Pneu_%s_%s" % (nom, side)]
            bm = bmesh.new()
            for k in range(30):                                                         # pains de la bande de roulement
                a = 2 * math.pi * k / 30
                for dy in (-0.085, 0.085):
                    vs = bmesh.ops.create_cube(bm, size=1.0)["verts"]
                    bmesh.ops.scale(bm, vec=(0.05, 0.10, 0.045), verts=vs)
                    bmesh.ops.rotate(bm, cent=(0, 0, 0), matrix=Matrix.Rotation(-a + math.pi / 2, 3, "Y"), verts=vs)
                    bmesh.ops.translate(bm, vec=(0.475 * math.cos(a), dy, 0.475 * math.sin(a)), verts=vs)
            for k in range(36):                                                         # nervures du flanc
                a = 2 * math.pi * k / 36
                for sy in (-1, 1):
                    vs = bmesh.ops.create_cube(bm, size=1.0)["verts"]
                    bmesh.ops.scale(bm, vec=(0.07, 0.006, 0.014), verts=vs)
                    bmesh.ops.rotate(bm, cent=(0, 0, 0), matrix=Matrix.Rotation(-a, 3, "Y"), verts=vs)
                    bmesh.ops.translate(bm, vec=(0.385 * math.cos(a), sy * 0.151, 0.385 * math.sin(a)), verts=vs)
            o2 = mk("Pneu_Sculpture_%s_%s" % (nom, side), bm, PNEU, smooth=False)
            o2.parent = pneu_o.parent

SANGLE = mat("CP_Sangle", hx("#F2702B"), 0.55)
COUV = mat("CP_Couverture", hx("#2D5FA8"), 0.85)
COUV_C = mat("CP_Couverture_Couture", hx("#16315C"), 0.9)
TAPIS = mat("CP_Tapis", hx("#B3362F"), 0.9)
TAPIS_C = mat("CP_Tapis_Bande", hx("#E9B22A"), 0.9)
BOIS_C = mat("CP_Bois_Clair", hx("#C98C4A"), 0.5, coat=0.3)
REFLET = mat("CP_Reflechissant", hx("#F4F4F4"), 0.25, coat=0.8)

def detail_demenagement():
    """Pousse le camion de demenagement : arrimage, couvertures, rails, diable, tapis, bandes reflechissantes, marchepied, deflecteur..."""
    rr = random.Random(21)
    # --- rails d'arrimage (type E-track) sur les parois interieures, avec leurs fentes
    for s_ in (-1, 1):
        for zr in (1.20, 1.78):
            box("Rail_Arrimage_%d_%.2f" % (s_, zr), 0.05, 2.66, s_ * 0.700, s_ * 0.718, zr - 0.025, zr + 0.025, GRIS_CAISSE, b=0.004)
            for k in range(26):
                box("Rail_Fente_%d_%.2f_%d" % (s_, zr, k), 0.10 + k * 0.10, 0.14 + k * 0.10, s_ * 0.698, s_ * 0.700, zr - 0.012, zr + 0.012, ENCRE)
    # --- plafond : cornieres, lampe de caisse
    box("Caisse_Lampe", 1.20, 1.60, -0.10, 0.10, 2.15, 2.18, REFLET, b=0.012)
    for k in range(5):
        box("Caisse_Plafond_Nervure_%d" % k, 0.30 + k * 0.52, 0.34 + k * 0.52, -0.71, 0.71, 2.16, 2.18, GRIS_CAISSE)
    # --- sangles a cliquet qui ceinturent les piles de cartons (une par pile), avec leur boucle
    for i, (x, y, nb) in enumerate([(0.55, -0.50, 3), (0.55, 0.0, 3), (0.55, 0.50, 3), (1.15, -0.45, 3), (1.15, 0.15, 3)]):
        zt = 0.86 + nb * 0.34
        box("Sangle_%d" % i, x - 0.06, x + 0.06, y - 0.24, y + 0.24, zt - 0.008, zt + 0.006, SANGLE)
        box("Sangle_Face_%d" % i, x - 0.27, x - 0.265, y - 0.22, y + 0.22, 0.88, zt, SANGLE) if False else None
        box("Sangle_Boucle_%d" % i, x - 0.04, x + 0.04, y - 0.05, y + 0.05, zt + 0.003, zt + 0.03, CHROME, b=0.006)
        box("Sangle_Cliquet_%d" % i, x - 0.025, x + 0.025, y - 0.035, y + 0.035, zt + 0.03, zt + 0.045, ENCRE, b=0.004)
    # --- couvertures matelassees sur le canape : plis et coutures
    box("Couverture_Canape", 1.66, 2.52, -0.54, 0.34, 1.19, 1.235, COUV, b=0.02)
    box("Couverture_Dossier", 2.28, 2.33, -0.54, 0.34, 1.19, 1.73, COUV, b=0.02)
    for k in range(8):
        box("Couverture_Couture_%d" % k, 1.66, 2.52, -0.54 + k * 0.11, -0.53 + k * 0.11, 1.232, 1.24, COUV_C)
    for k in range(6):
        box("Couverture_Couture_D_%d" % k, 2.275, 2.285, -0.54, 0.34, 1.22 + k * 0.09, 1.23 + k * 0.09, COUV_C)
    box("Couverture_Pli", 1.60, 1.70, -0.50, 0.30, 0.92, 1.20, COUV, b=0.03)
    # --- tapis roule debout, avec sa spirale visible et ses deux liens
    cyl("Tapis_Roule", 0.32, -0.60, 0.86, 2.00, 0.12, TAPIS, seg=28, b=0.003)
    cyl("Tapis_Spirale", 0.32, -0.60, 2.0, 2.004, 0.095, TAPIS_C, seg=28, b=0.0)
    cyl("Tapis_Lien_Haut", 0.32, -0.60, 1.62, 1.66, 0.125, SANGLE, seg=28, b=0.0)
    cyl("Tapis_Lien_Bas", 0.32, -0.60, 1.10, 1.14, 0.125, SANGLE, seg=28, b=0.0)
    # --- diable (chariot de manutention) plaque contre la paroi
    for sy in (0.50, 0.66):
        cyl_ax("Diable_Montant_%.2f" % sy, (0.22, sy, 0.88), (0.34, sy, 1.78), 0.014, GRIS_CAISSE)
    cyl_ax("Diable_Poignee", (0.34, 0.50, 1.78), (0.34, 0.66, 1.78), 0.016, ENCRE)
    for z_ in (1.10, 1.45):
        cyl_ax("Diable_Barre_%.2f" % z_, (0.26 + (z_ - 0.88) * 0.13, 0.50, z_), (0.26 + (z_ - 0.88) * 0.13, 0.66, z_), 0.011, GRIS_CAISSE)
    box("Diable_Pelle", 0.10, 0.26, 0.50, 0.66, 0.88, 0.895, GRIS_CAISSE, b=0.004)
    cyl_ax("Diable_Roue_G", (0.22, 0.47, 0.96), (0.22, 0.495, 0.96), 0.07, ENCRE, seg=18)
    cyl_ax("Diable_Roue_D", (0.22, 0.665, 0.96), (0.22, 0.69, 0.96), 0.07, ENCRE, seg=18)
    # --- bandes reflechissantes rouges/blanches : pare-chocs arriere, bas de caisse, ridelle
    for k in range(14):
        box("Reflet_Pare_Chocs_%d" % k, -0.285, -0.275, -0.76 + k * 0.109, -0.67 + k * 0.109, 0.47, 0.56, ROUGE if k % 2 else REFLET)
    for s_ in (-1, 1):
        for k in range(24):
            box("Reflet_Flanc_%d_%d" % (s_, k), 0.22 + k * 0.105, 0.22 + k * 0.105 + 0.06, s_ * 0.844, s_ * 0.848, 0.68, 0.76, ROUGE if k % 2 else REFLET)
    # --- panneaux de la caisse : joints verticaux, cornieres d'angle chromees, poignees de rideau
    for s_ in (-1, 1):
        for k, x in enumerate((0.55, 1.15, 1.80, 2.45)):
            box("Panneau_Joint_%d_%d" % (s_, k), x - 0.006, x + 0.006, s_ * 0.822, s_ * 0.832, 0.88, 2.26, ENCRE)
        box("Corniere_Avant_%d" % s_, 2.78, 2.88, s_ * 0.78, s_ * 0.86, 0.72, 2.32, CHROME, b=0.01)
        box("Poignee_Rideau_%d" % s_, 0.06, 0.12, s_ * 0.55, s_ * 0.62, 0.96, 1.02, CHROME, b=0.008)
        for k in range(3):
            sphere("Feu_Gabarit_%d_%d" % (s_, k), 0.60 + k * 0.90, s_ * 0.845, 2.27, (0.045, 0.015, 0.03), AMBRE)
    # --- marchepied arriere, anneaux d'arrimage, crochets de remorquage
    box("Marchepied_Ar", -0.62, -0.28, -0.55, 0.55, 0.40, 0.44, JAUNE_F, b=0.008)
    for k in range(7):
        box("Marchepied_Strie_%d" % k, -0.60 + k * 0.045, -0.575 + k * 0.045, -0.53, 0.53, 0.44, 0.448, ENCRE)
    for s_ in (-1, 1):
        cyl_ax("Crochet_Remorquage_%d" % s_, (-0.28, s_ * 0.62, 0.52), (-0.50, s_ * 0.62, 0.52), 0.022, ENCRE)
        for k in range(4):
            tube("Anneau_Arrimage_%d_%d" % (s_, k), [(0.30 + k * 0.62, s_ * 0.84, 0.95), (0.30 + k * 0.62, s_ * 0.90, 0.95), (0.30 + k * 0.62, s_ * 0.90, 0.88), (0.30 + k * 0.62, s_ * 0.84, 0.88)], 0.007, CHROME, cyclic=True)
    # --- toit : deflecteur aerodynamique au-dessus de la cabine et lanterneau de la caisse
    prism("Deflecteur", [(2.60, 2.30), (2.90, 2.30), (3.80, 2.08), (3.80, 2.02), (2.60, 2.02)], -0.74, 0.74, SARCELLE, b=0.006)
    box("Lanterneau", 1.10, 1.70, -0.30, 0.30, 2.30, 2.36, GRIS_CAISSE, b=0.012)
    box("Lanterneau_Verre", 1.16, 1.64, -0.24, 0.24, 2.36, 2.372, VERRE, b=0.006)
    # --- retroviseurs de caisse, plaques et signaux : fanion rouge au bout du chargement

sculpture_pneus()
detail_camion()
detail_demenagement()


# ------------------------------------------------------------------ dechets : formes reconnaissables et anguleuses (facettes, comme la DA des jouets)
from mathutils import Euler
PET = mat("CP_PET_Bleute", hx("#8FD0F0"), 0.05, alpha=0.55, emit=hx("#5AB0E0"), strength=0.35)
BONE = mat("CP_Os_Blanc", hx("#F2EFE6"), 0.45, coat=0.3)
BAN_J = mat("CP_Banane_Jaune", hx("#FFD23A"), 0.30, coat=0.7)
BAN_C = mat("CP_Banane_Interieur", hx("#F6E6A8"), 0.6)
BAN_B = mat("CP_Banane_Brun", hx("#4A2E10"), 0.7)
FROMAGE = mat("CP_Fromage", hx("#F2B33A"), 0.35, coat=0.6)
GRAISSE = mat("CP_Graisse", hx("#B9792F"), 0.5)
CREME = mat("CP_Creme", hx("#E9DDBF"), 0.7)

def add_box(bm, c, s, rot=(0, 0, 0), mi=0):
    vs = bmesh.ops.create_cube(bm, size=1.0)["verts"]
    bmesh.ops.scale(bm, vec=s, verts=vs)
    if any(rot):
        bmesh.ops.rotate(bm, cent=(0, 0, 0), matrix=Euler(rot).to_matrix(), verts=vs)
    bmesh.ops.translate(bm, vec=c, verts=vs)
    for f in {f for v in vs for f in v.link_faces}:
        f.material_index = mi
    return vs

def add_poly(bm, pts, z0, z1, M=None, loc=(0, 0, 0), mi=0):
    """Polygone (x, y) extrude entre z0 et z1, tourne par la matrice M (3x3) puis place en loc."""
    M = M or Matrix.Identity(3)
    a = [bm.verts.new(M @ Vector((x, y, z0)) + Vector(loc)) for x, y in pts]
    c = [bm.verts.new(M @ Vector((x, y, z1)) + Vector(loc)) for x, y in pts]
    n = len(pts)
    fs = [bm.faces.new(a[::-1]), bm.faces.new(c)] + [bm.faces.new((a[i], a[(i + 1) % n], c[(i + 1) % n], c[i])) for i in range(n)]
    for f in fs:
        f.material_index = mi

def add_prism(bm, pts, y0, y1, loc=(0, 0, 0), rotz=0.0, mi=0):
    """Profil lateral (x, z) extrude entre y0 et y1."""
    M = Matrix.Rotation(rotz, 3, "Z")
    a = [bm.verts.new(M @ Vector((x, y0, z)) + Vector(loc)) for x, z in pts]
    c = [bm.verts.new(M @ Vector((x, y1, z)) + Vector(loc)) for x, z in pts]
    n = len(pts)
    fs = [bm.faces.new(a[::-1]), bm.faces.new(c)] + [bm.faces.new((a[i], a[(i + 1) % n], c[(i + 1) % n], c[i])) for i in range(n)]
    for f in fs:
        f.material_index = mi

def interp(tab, z):
    for (z0, r0), (z1, r1) in zip(tab, tab[1:]):
        if z0 <= z <= z1:
            return r0 + (r1 - r0) * (z - z0) / (z1 - z0 + 1e-9)
    return tab[-1][1]

def ringed(bm, zs, rad, n=12, mi_of=lambda k: 0, sq=lambda z: (1.0, 1.0), shift=lambda z: (0.0, 0.0), caps=True, base=(0, 0, 0)):
    rings = []
    for z in zs:
        sx, sy = sq(z); dx, dy = shift(z)
        rings.append([bm.verts.new((base[0] + dx + rad(z, 2 * math.pi * i / n) * math.cos(2 * math.pi * i / n) * sx,
                                    base[1] + dy + rad(z, 2 * math.pi * i / n) * math.sin(2 * math.pi * i / n) * sy, base[2] + z))
                      for i in range(n)])
    for k in range(len(zs) - 1):
        for i in range(n):
            f = bm.faces.new((rings[k][i], rings[k][(i + 1) % n], rings[k + 1][(i + 1) % n], rings[k + 1][i]))
            f.material_index = mi_of(k)
    if caps:
        bm.faces.new(rings[0][::-1]).material_index = mi_of(0)
        bm.faces.new(rings[-1]).material_index = mi_of(len(zs) - 2)

def finish(name, bm, mats, smooth=False):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return mk(name, bm, mats, smooth=smooth)

def fish(bm, loc=(0, 0, 0), rot=(0, 0, 0), mi=1, k=1.0):
    """Arete de poisson de profil (plan XZ) : colonne, cote, tete en coin, queue en fourche, oeil."""
    sub = bmesh.new()
    add_box(sub, (0, 0, 0), (0.50, 0.014, 0.016), mi=mi)
    for i in range(13):
        x = -0.20 + i * 0.030
        ln = 0.095 * (0.6 + 0.4 * math.sin(math.pi * (i + 1) / 14))
        for s in (1, -1):
            add_box(sub, (x - s * 0.008, 0, s * ln / 2 * 0.98), (0.009, 0.010, ln), rot=(0, s * 0.35, 0), mi=mi)
    for i in range(22):                                                                   # epines dorsales et ventrales
        x = -0.24 + i * 0.021
        for s in (1, -1):
            add_box(sub, (x, 0, s * (0.021 + 0.004 * (i % 3))), (0.0035, 0.0035, 0.026 + 0.01 * (i % 2)), mi=mi)
    add_prism(sub, [(0.28, -0.03), (0.40, -0.008), (0.43, -0.03), (0.38, -0.06), (0.30, -0.055)], -0.007, 0.007, mi=mi)  # machoire inferieure
    add_prism(sub, [(0.25, -0.012), (0.26, 0.012), (0.37, 0.05), (0.40, 0.0), (0.37, -0.05)], -0.012, 0.012, mi=mi)
    add_box(sub, (0.33, 0.0, 0.012), (0.012, 0.03, 0.012), mi=0 if mi == 0 else 0)
    add_prism(sub, [(-0.25, 0.0), (-0.40, 0.09), (-0.36, 0.0), (-0.40, -0.09)], -0.007, 0.007, mi=mi)
    R = Euler(rot).to_matrix()
    for v in sub.verts:
        bm.verts.new(R @ (v.co * k) + Vector(loc))
    # copie des faces : on reconstruit par bmesh.ops.duplicate serait lourd ; on passe par un maillage temporaire
    me = bpy.data.meshes.new("tmp"); sub.to_mesh(me); sub.free()
    bm.from_mesh(me)
    for v in list(bm.verts)[-len(me.vertices):]:
        v.co = R @ (v.co * k) + Vector(loc)
    bpy.data.meshes.remove(me)

def banane(bm, loc=(0, 0, 0), mi0=0, k=1.0, rz=0.0):
    """Peau de banane ouverte : trognon + 3 petales a deux segments, bout brun."""
    add_box(bm, (loc[0], loc[1], loc[2] + 0.07 * k), (0.07 * k, 0.05 * k, 0.12 * k), mi=mi0)
    add_box(bm, (loc[0], loc[1], loc[2] + 0.145 * k), (0.03 * k, 0.03 * k, 0.04 * k), mi=mi0 + 2)
    for j in range(3):
        a = rz + j * 2.1
        Mz = Matrix.Rotation(a, 3, "Z")
        M1 = Mz @ Matrix.Rotation(0.18 - 0.1 * (j % 2), 3, "Y")
        p0 = Vector(loc) + Vector((0, 0, 0.11 * k))
        add_poly(bm, [(0, -0.045 * k), (0.17 * k, -0.055 * k), (0.17 * k, 0.055 * k), (0, 0.045 * k)], 0.0, 0.013 * k, M1, p0, mi0)
        p1 = p0 + M1 @ Vector((0.17 * k, 0, 0))
        M2 = Mz @ Matrix.Rotation(1.15 + 0.15 * j, 3, "Y")
        add_poly(bm, [(0, -0.055 * k), (0.16 * k, -0.035 * k), (0.19 * k, 0), (0.16 * k, 0.035 * k), (0, 0.055 * k)], 0.0, 0.013 * k, M2, p1, mi0)
        add_poly(bm, [(0.15 * k, -0.034 * k), (0.19 * k, 0), (0.15 * k, 0.034 * k)], 0.0, 0.016 * k, M2, p1, mi0 + 2)
        rsp = random.Random(j * 7 + 3)
        for t_ in range(7):                                                              # taches brunes de la peau
            u_, v_ = rsp.uniform(0.02, 0.16) * k, rsp.uniform(-0.03, 0.03) * k
            add_box(bm, tuple(p0 + M1 @ Vector((u_, v_, 0.0145 * k))), (0.012 * k, 0.010 * k, 0.003 * k), rot=(0, 0, rsp.uniform(0, 3)), mi=mi0 + 2)

def sac(name, mt, avec):
    """Sac-poubelle noue : sac tendu par le contenu en bas, plisse en haut, goulot torsade, dechirure avec des dechets qui depassent."""
    rd = random.Random(5 if avec == "arete" else 8)
    bm = bmesh.new()
    prof = [(0, .13), (.03, .21), (.08, .29), (.15, .345), (.23, .36), (.31, .335), (.39, .30), (.46, .245), (.52, .17), (.56, .10), (.60, .055), (.66, .04)]
    zs = [0, .03, .07, .12, .17, .22, .27, .32, .37, .42, .47, .51, .55, .58, .61, .64, .68]
    ph = [rd.uniform(0, 6.28) for _ in range(4)]
    def rad(z, a):
        base = interp(prof, z)
        up = max(0.0, (z - 0.25) / 0.4)                                                      # plis plus marques vers le haut
        return base * (1 + 0.05 * math.sin(3 * a + ph[0] + z * 6) + (0.07 + 0.12 * up) * math.sin(7 * a + ph[1] - z * 9)
                       + 0.04 * up * math.sin(13 * a + ph[2]) + 0.03 * math.sin(5 * a - z * 14 + ph[3]) + rd.uniform(-0.012, 0.012))
    ringed(bm, zs, rad, n=34, sq=lambda z: (1.0 + 0.05 * math.sin(z * 9), 0.80 + 0.04 * math.cos(z * 7)),
           shift=lambda z: (0.025 * math.sin(z * 4.0), 0.0), mi_of=lambda k: 0)
    # goulot torsade + noeud + oreilles dechiquetees
    for k in range(6):
        add_box(bm, (0.012 * math.sin(k * 1.3), 0.012 * math.cos(k * 1.3), 0.64 + k * 0.014), (0.07 - 0.006 * k, 0.045, 0.016), rot=(0, 0, k * 0.55), mi=0)
    add_box(bm, (0, 0, 0.74), (0.085, 0.085, 0.07), rot=(0.25, 0.3, 0.7), mi=0)
    for sg in (1, -1):
        add_prism(bm, [(sg * 0.02, 0.73), (sg * 0.15, 0.84), (sg * 0.215, 0.80), (sg * 0.17, 0.77), (sg * 0.22, 0.745), (sg * 0.09, 0.725)], -0.012, 0.012, mi=0)
    if avec == "arete":
        fish(bm, loc=(0.20, -0.20, 0.40), rot=(0, -0.75, 0.2), mi=1)
        add_box(bm, (-0.22, -0.18, 0.36), (0.05, 0.05, 0.16), rot=(0.2, 0.5, 0), mi=2)                                                       # goulot de bouteille qui depasse
        add_box(bm, (-0.22, -0.20, 0.45), (0.06, 0.06, 0.02), rot=(0.2, 0.5, 0), mi=3)
        return finish(name, bm, [mt, BONE, PET, ROUGE], smooth=True)
    banane(bm, loc=(0.22, -0.14, 0.18), mi0=1, k=1.0, rz=2.6)
    add_box(bm, (-0.17, -0.22, 0.30), (0.10, 0.04, 0.14), rot=(0.3, -0.4, 0.5), mi=4)                                                        # carton plie qui depasse
    add_box(bm, (-0.16, -0.23, 0.38), (0.08, 0.03, 0.03), rot=(0.3, -0.4, 0.5), mi=5)
    return finish(name, bm, [mt, BAN_J, BAN_C, BAN_B, CARTON, ORANGE], smooth=True)

def canette(name):
    bm = bmesh.new()
    zs = [0, .01, .03, .06, .10, .14, .17, .19, .20]
    rad = [.040, .052, .065, .066, .066, .065, .058, .048, .045]
    ringed(bm, zs, lambda z, a: interp(list(zip(zs, rad)), z), n=10,
           mi_of=lambda k: [0, 0, 1, 1, 2, 1, 1, 0][k] if k < 8 else 0,
           sq=lambda z: (1 - 0.42 * math.exp(-((z - 0.10) / 0.045) ** 2), 1.0), shift=lambda z: (0.025 * (z / 0.2) ** 2, 0.0))
    add_box(bm, (0.025, 0, 0.206), (0.045, 0.018, 0.006), mi=0)
    add_box(bm, (0.045, 0, 0.212), (0.020, 0.014, 0.012), rot=(0, 0.5, 0), mi=0)
    return finish(name, bm, [CHROME, ROUGE, BLANC])

def bouteille(name):
    bm = bmesh.new()
    zs = [0, .02, .05, .09, .13, .17, .19, .23, .27, .30, .32, .335, .35, .38]
    rad = [.045, .056, .058, .058, .058, .058, .052, .044, .034, .024, .022, .028, .028, .028]
    ringed(bm, zs, lambda z, a: interp(list(zip(zs, rad)), z) * (1 + (0.07 * math.sin(8 * a) if z < 0.06 else 0)), n=16,
           mi_of=lambda k: 1 if k in (3, 4) else (3 if k == 2 else (2 if k >= 11 else 0)))
    return finish(name, bm, [PET, BLANC, JAUNE, ROUGE])

def carton(name):
    bm = bmesh.new()
    add_box(bm, (0, 0, 0.17), (0.60, 0.44, 0.34), mi=0)
    add_box(bm, (0, 0.125, 0.345), (0.60, 0.20, 0.012), rot=(1.15, 0, 0), mi=0)       # rabat releve
    add_box(bm, (0, -0.24, 0.30), (0.60, 0.20, 0.012), rot=(0.9, 0, 0), mi=0)         # rabat pendouillant
    add_box(bm, (0, 0.0, 0.343), (0.09, 0.44, 0.004), mi=1)                           # scotch dessus
    add_box(bm, (0.0, -0.2205, 0.20), (0.09, 0.003, 0.30), mi=1)                      # scotch face
    add_box(bm, (0.285, -0.2205, 0.04), (0.04, 0.003, 0.08), rot=(0, 0, 0), mi=3)     # coin ecrase / tache
    o = finish(name, bm, [CARTON, ORANGE, ROUGE, ENCRE])
    def fleche_haut(cx, cz):
        prism(name + "_Haut_%d" % int(cx * 100), [(cx - 0.012, cz - 0.06), (cx + 0.012, cz - 0.06), (cx + 0.012, cz + 0.01), (cx + 0.04, cz + 0.01),
                                                  (cx, cz + 0.07), (cx - 0.04, cz + 0.01), (cx - 0.012, cz + 0.01)], -0.2262, -0.2225, ENCRE)
    fleche_haut(-0.20, 0.22); fleche_haut(-0.11, 0.22)
    gx, gz = 0.17, 0.23                                                                       # pictogramme « fragile » : verre
    prism(name + "_Verre", [(gx - 0.05, gz + 0.05), (gx + 0.05, gz + 0.05), (gx + 0.012, gz - 0.015), (gx - 0.012, gz - 0.015)], -0.2262, -0.2225, ROUGE)
    prism(name + "_Pied", [(gx - 0.008, gz - 0.015), (gx + 0.008, gz - 0.015), (gx + 0.008, gz - 0.065), (gx - 0.008, gz - 0.065)], -0.2262, -0.2225, ROUGE)
    prism(name + "_Socle", [(gx - 0.04, gz - 0.065), (gx + 0.04, gz - 0.065), (gx + 0.04, gz - 0.075), (gx - 0.04, gz - 0.075)], -0.2262, -0.2225, ROUGE)
    return o

def pizza(name):
    bm = bmesh.new()
    add_box(bm, (0, 0, 0.02), (0.44, 0.44, 0.04), mi=0)
    add_box(bm, (0, 0.27, 0.254), (0.44, 0.44, 0.012), rot=(-1.8, 0, 0), mi=0)            # couvercle ouvert
    add_box(bm, (0.05, -0.04, 0.041), (0.20, 0.20, 0.002), rot=(0, 0, 0.5), mi=2)         # tache de graisse
    p = [(-0.10, -0.12), (0.10, -0.12), (0.0, 0.14)]                                      # part restante
    add_poly(bm, p, 0.04, 0.052, Matrix.Rotation(0.4, 3, "Z"), (-0.04, 0.02, 0.0), 1)
    add_poly(bm, [(-0.10, -0.12), (0.10, -0.12), (0.10, -0.15), (-0.10, -0.15)], 0.04, 0.062, Matrix.Rotation(0.4, 3, "Z"), (-0.04, 0.02, 0.0), 2)
    for i, (x, y) in enumerate([(-0.05, 0.02), (0.02, -0.05), (0.03, 0.06)]):
        add_box(bm, (x, y, 0.055), (0.035, 0.035, 0.008), rot=(0, 0, 0.7 * i), mi=3)
    o = finish(name, bm, [CREME, FROMAGE, GRAISSE, ROUGE])
    return o

MUD = mat("CP_Boue", hx("#4A3322"), 0.95)
HERBE_D = mat("CP_Herbe_Coincee", hx("#4C7A2C"), 0.7)

def pneu(name):
    bm = bmesh.new()
    cz, R = 0.42, 0.31
    prof = [(-0.00, -0.13), (-0.07, -0.13), (-0.10, -0.09), (-0.115, -0.03), (-0.115, 0.03), (-0.10, 0.09), (-0.07, 0.13), (0.0, 0.13),
            (0.07, 0.13), (0.10, 0.09), (0.115, 0.03), (0.115, -0.03), (0.10, -0.09), (0.07, -0.13)]
    prof = [(-0.115, -0.09), (-0.09, -0.13), (0.09, -0.13), (0.115, -0.09), (0.12, 0.0), (0.115, 0.09), (0.09, 0.13), (-0.09, 0.13), (-0.115, 0.09), (-0.12, 0.0)]
    seg = 32
    rows = [[bm.verts.new(((R + dr) * math.cos(2 * math.pi * s / seg), dy, cz + (R + dr) * math.sin(2 * math.pi * s / seg))) for dr, dy in prof] for s in range(seg)]
    for s in range(seg):
        for j in range(len(prof)):
            bm.faces.new((rows[s][j], rows[(s + 1) % seg][j], rows[(s + 1) % seg][(j + 1) % len(prof)], rows[s][(j + 1) % len(prof)])).material_index = 0
    for s in range(0, seg * 2, 1):                                                         # crampons de la bande de roulement
        a = 2 * math.pi * s / (seg * 2)
        rr = R + 0.12 + 0.012
        add_box(bm, (rr * math.cos(a), 0.0 if s % 2 == 0 else 0.0, cz + rr * math.sin(a)), (0.05, 0.19 if s % 2 else 0.23, 0.026),
                rot=(0, math.pi / 2 - a, 0), mi=0)
    # jante : disque chrome creux, 5 branches, moyeu or, 5 ecrous
    for j in range(5):
        a = j * 2 * math.pi / 5 + 0.3
        add_box(bm, (0.12 * math.cos(a), -0.02, cz + 0.12 * math.sin(a)), (0.17, 0.06, 0.05), rot=(0, -a, 0), mi=1)
    ring = [(0.17, 0.0), (0.205, 0.0)]
    for s in range(seg):
        a0, a1 = 2 * math.pi * s / seg, 2 * math.pi * (s + 1) / seg
        vs = [bm.verts.new((r * math.cos(a), y, cz + r * math.sin(a))) for (r, a, y) in ((0.17, a0, -0.04), (0.215, a0, -0.04), (0.215, a1, -0.04), (0.17, a1, -0.04))]
        bm.faces.new(vs).material_index = 1
    add_box(bm, (0, -0.05, cz), (0.14, 0.08, 0.14), rot=(0, 0.4, 0), mi=2)
    for j in range(5):
        a = j * 2 * math.pi / 5
        add_box(bm, (0.095 * math.cos(a), -0.1, cz + 0.095 * math.sin(a)), (0.03, 0.03, 0.03), rot=(0, 0.3, 0.3), mi=2)
    for s in range(seg):                                                                    # flanc : bande blanche
        a0, a1 = 2 * math.pi * s / seg, 2 * math.pi * (s + 1) / seg
        vs = [bm.verts.new((r * math.cos(a), -0.1235, cz + r * math.sin(a))) for (r, a) in ((0.27, a0), (0.30, a0), (0.30, a1), (0.27, a1))]
        bm.faces.new(vs).material_index = 3
    rp = random.Random(4)
    for k_ in range(34):                                                                    # boue seche collee sur la bande de roulement
        a = rp.uniform(0, 6.28); rr_ = R + 0.135
        add_box(bm, (rr_ * math.cos(a), rp.uniform(-0.1, 0.1), cz + rr_ * math.sin(a)), (rp.uniform(0.04, 0.09), rp.uniform(0.03, 0.07), 0.014), rot=(0, math.pi / 2 - a, 0), mi=4)
    for k_ in range(14):                                                                    # brins d'herbe coinces
        a = rp.uniform(0, 6.28); rr_ = R + 0.14
        add_box(bm, (rr_ * math.cos(a), rp.uniform(-0.1, 0.1), cz + rr_ * math.sin(a)), (0.003, 0.003, 0.09), rot=(rp.uniform(-0.5, 0.5), -a, rp.uniform(-0.5, 0.5)), mi=5)
    for k_ in range(40):                                                                    # nervures du flanc
        a = 2 * math.pi * k_ / 40
        add_box(bm, (0.285 * math.cos(a), -0.1245, cz + 0.285 * math.sin(a)), (0.03, 0.003, 0.012), rot=(0, -a, 0), mi=0)
    return finish(name, bm, [PNEU, CHROME, OR, BLANC, MUD, HERBE_D])

def chaussure(name):
    bm = bmesh.new()
    k = 1.35
    add_prism(bm, [(0, 0), (.30, 0), (.345, .02), (.345, .05), (0, .05)], -.065 * k, .065 * k, mi=0)
    add_prism(bm, [(.02, .05), (.28, .05), (.305, .095), (.24, .14), (.13, .18), (.11, .26), (.02, .26)], -.055 * k, .055 * k, mi=1)
    add_prism(bm, [(.20, .05), (.31, .055), (.30, .10), (.235, .135), (.20, .11)], -.058 * k, .058 * k, mi=2)
    add_box(bm, (.06, 0, .262), (.10, .13 * k, .022), mi=3)
    add_box(bm, (.155, 0, .215), (.03, .07 * k, .14), rot=(0, .5, 0), mi=2)
    for i in range(3):
        add_box(bm, (.10 + i * .035, 0, .19 - i * .02), (.012, .125 * k, .012), rot=(0, .5, 0), mi=2)
    for s in (1, -1):
        add_box(bm, (.17, s * .0655 * k, .028), (.30, .004, .012), mi=4)
    add_box(bm, (.30, .17, .006), (.22, .012, .012), rot=(0, 0, .5), mi=2)             # lacet qui traine
    for v in bm.verts:
        v.co *= 1.0
    return finish(name, bm, [BLANC, ROUGE, CREME, ENCRE, SARCELLE])

def poisson(name):
    bm = bmesh.new()
    fish(bm, loc=(0, 0, 0.05), rot=(math.pi / 2, 0, 0), mi=0, k=1.4)
    bm.verts.ensure_lookup_table()
    return finish(name, bm, [BONE])

def banane_obj(name):
    bm = bmesh.new()
    banane(bm, (0, 0, 0), 0, 1.5, 0.3)
    return finish(name, bm, [BAN_J, BAN_C, BAN_B])

# ================================================================== DECHETS V2 : plus de matieres, de details, d'usure
TACHE = mat("CP_Tache", (0.10, 0.06, 0.03), 0.9, alpha=0.55)
SAUCE = mat("CP_Sauce_Tomate", hx("#C8302F"), 0.4, coat=0.6)
OLIVE = mat("CP_Olive", hx("#1F1B22"), 0.3, coat=0.8)
BASILIC = mat("CP_Basilic", hx("#2FA860"), 0.45)
PEPPER = mat("CP_Pepperoni", hx("#B02A24"), 0.45, coat=0.5)
PEPPER_G = mat("CP_Pepperoni_Gras", hx("#7A1814"), 0.4, coat=0.6)
CROUTE = mat("CP_Croute", hx("#C98A3C"), 0.6)
JOURNAL = mat("CP_Journal", hx("#D9D2BC"), 0.85)
GRIS_J = mat("CP_Journal_Gris", hx("#7C7770"), 0.9)
FICELLE = mat("CP_Ficelle", hx("#B58E4A"), 0.8)
CAFE = mat("CP_Cafe", hx("#3A2012"), 0.2, coat=0.8)
ETIQ_BL = mat("CP_Etiquette", hx("#F7F3E8"), 0.5)
VERT_TRI = mat("CP_Vert_Tri", hx("#2FA860"), 0.3, coat=0.7)
ACIER = mat("CP_Acier_Brut", hx("#A9AEB8"), 0.28, metal=1.0)
CAOUT_D = mat("CP_Caoutchouc_Dechet", (0.03, 0.03, 0.035), 0.85)
TOILE_T = mat("CP_Toile_Sarcelle", hx("#1FA7A8"), 0.7)
TOILE_J = mat("CP_Toile_Jaune", hx("#E9B22A"), 0.7)
TOILE_R = mat("CP_Toile_Rouge", hx("#C8302F"), 0.7)

def pdisc(bm, cx, cy, z, r, mi, n=14, h=0.004, rot=0.0, sx=1.0, sy=1.0):
    pts = [(cx + r * sx * math.cos(rot + 2 * math.pi * i / n), cy + r * sy * math.sin(rot + 2 * math.pi * i / n)) for i in range(n)]
    add_poly(bm, pts, z, z + h, None, (0, 0, 0), mi)

def carton(name):
    bm = bmesh.new()
    add_box(bm, (0, 0, 0.17), (0.60, 0.44, 0.34), mi=0)
    add_box(bm, (0, 0.125, 0.345), (0.60, 0.20, 0.012), rot=(1.15, 0, 0), mi=0)             # rabat releve
    add_box(bm, (0, -0.24, 0.30), (0.60, 0.20, 0.012), rot=(0.9, 0, 0), mi=0)               # rabat pendouillant
    add_box(bm, (-0.30, 0.0, 0.345), (0.012, 0.44, 0.20), rot=(0, 0.9, 0), mi=0)             # petit rabat de cote, arrache
    add_box(bm, (0.30, 0.0, 0.335), (0.012, 0.44, 0.10), rot=(0, -0.5, 0), mi=0)
    for k in range(7):                                                                      # bord dechire en dents de scie
        add_prism(bm, [(-0.28 + k * 0.085, 0.0), (-0.25 + k * 0.085, 0.032), (-0.22 + k * 0.085, 0.0)], 0.215, 0.222,
                  loc=(0, 0, 0.0), mi=0) if False else None
    add_box(bm, (0, 0.0, 0.343), (0.09, 0.44, 0.004), mi=1)                                 # scotch dessus
    for dx, ln in ((-0.22, 0.12), (0.18, 0.10), (0.26, 0.07)):                               # morceaux de scotch decolles
        add_box(bm, (dx, -0.15, 0.346), (ln, 0.045, 0.003), rot=(0, 0, 0.3), mi=1)
    add_box(bm, (0.0, -0.2205, 0.20), (0.09, 0.003, 0.30), mi=1)                            # scotch face
    add_box(bm, (0.0, -0.2208, 0.22), (0.10, 0.002, 0.004), mi=0)
    add_box(bm, (0.285, -0.2205, 0.04), (0.06, 0.003, 0.08), mi=3)                          # coin ecrase / tache
    add_box(bm, (-0.22, -0.2205, 0.06), (0.14, 0.003, 0.05), mi=3)                          # tache d'humidite
    add_box(bm, (-0.298, -0.18, 0.31), (0.004, 0.10, 0.03), mi=3)
    for k in range(3):                                                                      # pliures sur la face
        add_box(bm, (-0.10 + k * 0.14, -0.2208, 0.12 + 0.05 * k), (0.002, 0.002, 0.26), rot=(0, 0, 0), mi=3) if False else None
    for sg in (-1, 1):                                                                      # poignees decoupees sur les cotes
        add_box(bm, (sg * 0.301, 0.0, 0.26), (0.004, 0.16, 0.035), mi=3)
    add_box(bm, (0.12, -0.2206, 0.24), (0.14, 0.003, 0.09), mi=4)                           # etiquette d'expedition
    for k in range(9):                                                                      # code-barres
        add_box(bm, (0.075 + k * 0.011, -0.2209, 0.235), (0.003 if k % 3 else 0.006, 0.002, 0.045), mi=3)
    add_box(bm, (0.12, -0.2209, 0.272), (0.12, 0.002, 0.012), mi=2)
    add_box(bm, (-0.14, -0.2206, 0.31), (0.16, 0.003, 0.012), mi=5)                          # trait de feutre
    o = finish(name, bm, [CARTON, ORANGE, ROUGE, ENCRE, ETIQ_BL, JAUNE_F])
    def fleche_haut(cx, cz):
        prism(name + "_Haut_%d" % int(cx * 100), [(cx - 0.012, cz - 0.06), (cx + 0.012, cz - 0.06), (cx + 0.012, cz + 0.01), (cx + 0.04, cz + 0.01),
                                                  (cx, cz + 0.07), (cx - 0.04, cz + 0.01), (cx - 0.012, cz + 0.01)], -0.2262, -0.2225, ENCRE)
    fleche_haut(-0.20, 0.17); fleche_haut(-0.11, 0.17)
    gx, gz = 0.17, 0.13
    prism(name + "_Verre", [(gx - 0.05, gz + 0.05), (gx + 0.05, gz + 0.05), (gx + 0.012, gz - 0.015), (gx - 0.012, gz - 0.015)], -0.2262, -0.2225, ROUGE)
    prism(name + "_Pied", [(gx - 0.008, gz - 0.015), (gx + 0.008, gz - 0.015), (gx + 0.008, gz - 0.065), (gx - 0.008, gz - 0.065)], -0.2262, -0.2225, ROUGE)
    prism(name + "_Socle", [(gx - 0.04, gz - 0.065), (gx + 0.04, gz - 0.065), (gx + 0.04, gz - 0.075), (gx - 0.04, gz - 0.075)], -0.2262, -0.2225, ROUGE)
    return o

def pizza(name):
    bm = bmesh.new()
    add_box(bm, (0, 0, 0.02), (0.44, 0.44, 0.04), mi=0)
    add_box(bm, (0, 0.27, 0.254), (0.44, 0.44, 0.012), rot=(-1.8, 0, 0), mi=0)             # couvercle ouvert
    add_box(bm, (0.06, 0.255, 0.275), (0.18, 0.003, 0.17), rot=(-1.8, 0, 0.0), mi=2) if False else None
    pdisc(bm, 0, 0, 0.040, 0.205, 7, n=20, h=0.004)                                         # fond de pizza (croute)
    pdisc(bm, 0, 0, 0.044, 0.17, 1, n=20, h=0.006)                                          # fromage
    for k in range(20):                                                                     # boudin de croute
        a = 2 * math.pi * k / 20
        add_box(bm, (0.19 * math.cos(a), 0.19 * math.sin(a), 0.050), (0.06, 0.045, 0.022), rot=(0, 0, a + math.pi / 2), mi=7)
    for i, (x, y) in enumerate([(-0.09, 0.07), (0.07, 0.09), (0.11, -0.04), (-0.02, -0.02), (-0.10, -0.08), (0.03, -0.11)]):
        pdisc(bm, x, y, 0.050, 0.032, 3, n=9, h=0.008)
        pdisc(bm, x + 0.006, y - 0.004, 0.058, 0.010, 8, n=6, h=0.002)
    for i, (x, y) in enumerate([(-0.05, 0.12), (0.14, 0.03), (-0.13, 0.0), (0.0, 0.05), (-0.04, -0.07), (0.1, -0.1)]):
        pdisc(bm, x, y, 0.050, 0.012, 4, n=7, h=0.008)
        pdisc(bm, x, y, 0.0585, 0.0045, 1, n=5, h=0.002)
    for i, (x, y, a) in enumerate([(-0.03, 0.09, 0.4), (0.09, -0.07, 1.3), (-0.12, -0.03, 2.0)]):
        add_poly(bm, [(0, -0.022), (0.05, 0), (0, 0.022), (-0.015, 0)], 0.050, 0.054, Matrix.Rotation(a, 3, "Z"), (x, y, 0), 5)
    # une part arrachee : vide en forme de triangle + une part soulevee avec fil de fromage
    add_poly(bm, [(0.0, 0.0), (0.21, -0.045), (0.21, 0.07)], 0.0395, 0.0405, None, (0, 0, 0), 0)
    p = [(0, 0), (0.20, -0.05), (0.20, 0.06)]
    add_poly(bm, p, 0.0, 0.012, Matrix.Rotation(-0.9, 3, "Y") @ Matrix.Rotation(0.4, 3, "Z"), (0.15, -0.28, 0.07), 1)
    add_poly(bm, [(0.17, -0.044), (0.20, -0.05), (0.20, 0.06), (0.17, 0.05)], 0.0, 0.02, Matrix.Rotation(-0.9, 3, "Y") @ Matrix.Rotation(0.4, 3, "Z"), (0.15, -0.28, 0.07), 7)
    for k in range(3):
        add_box(bm, (0.09 + k * 0.012, -0.16 + k * 0.03, 0.075 - k * 0.012), (0.004, 0.004, 0.06), rot=(0.2, 0.3 * k, 0), mi=1)
    add_box(bm, (0.05, -0.04, 0.043), (0.26, 0.26, 0.001), rot=(0, 0, 0.5), mi=2)         # taches de graisse sur la boite
    add_box(bm, (0.14, 0.27, 0.262), (0.22, 0.003, 0.18), rot=(-1.8, 0, 0.0), mi=2) if False else None
    for k, (cx, cz) in enumerate([(0.0, 0.34), (-0.12, 0.40)]):                                # logo : toque de chef sur le couvercle
        pass
    pdisc(bm, 0.0, 0.34, 0.0, 0.0, 0, n=3, h=0.0) if False else None
    o = finish(name, bm, [CREME, FROMAGE, GRAISSE, PEPPER, OLIVE, BASILIC, PEPPER_G, CROUTE, ROUGE])
    return o

def bouteille(name):
    bm = bmesh.new()
    zs = [0, .012, .03, .05, .075, .09, .105, .12, .135, .15, .17, .19, .21, .23, .26, .29, .31, .325, .335, .345, .36, .385]
    rad = [.040, .052, .056, .058, .058, .054, .058, .058, .054, .058, .058, .054, .044, .036, .030, .025, .022, .026, .030, .030, .028, .028]
    def r_(z, a):
        r = interp(list(zip(zs, rad)), z)
        if z < 0.05:
            r *= 1 + 0.09 * math.cos(5 * a)                                              # fond petaloide a 5 pieds
        return r
    ringed(bm, zs, r_, n=20, mi_of=lambda k: 1 if k in (6, 7, 8, 9) else (3 if k in (3, 4) else (2 if k >= 17 else 0)),
           sq=lambda z: (1 - 0.12 * math.exp(-((z - 0.12) / 0.03) ** 2), 1.0), shift=lambda z: (0.0, 0.0))
    # liquide restant (fond), etiquette ondulee, bague de bouchon, stries du bouchon
    zl = [0.0, 0.02, 0.05, 0.085]
    ringed(bm, zl, lambda z, a: interp([(0, .036), (.02, .05), (.05, .054), (.085, .052)], z), n=16, mi_of=lambda k: 4)
    for k in range(5):
        a = k * 2 * math.pi / 5
        add_box(bm, (0.0584 * math.cos(a), 0.0584 * math.sin(a), 0.128), (0.004, 0.02, 0.11), rot=(0, 0, a), mi=5) if False else None
    for i in range(7):
        x0 = -0.054 + i * 0.018
        add_box(bm, (0.058, x0 * 0 + (-0.045 + i * 0.015), 0.115 + (0.012 if i % 2 else 0.0)), (0.004, 0.016, 0.012), mi=2)   # vague
    for k in range(12):
        a = k * 2 * math.pi / 12
        add_box(bm, (0.0295 * math.cos(a), 0.0295 * math.sin(a), 0.363), (0.004, 0.006, 0.026), rot=(0, 0, a), mi=2)
    add_box(bm, (0, 0, 0.332), (0.062, 0.062, 0.004), mi=3)
    return finish(name, bm, [PET, BLANC, ROUGE, ETIQ_BL, PET_L, BLANC, BLANC])

PET_L = mat("CP_Liquide_Bleu", hx("#2A8FD6"), 0.1, alpha=0.85, emit=hx("#2A8FD6"), strength=0.5)

def canette(name):
    bm = bmesh.new()
    zs = [0, .01, .03, .06, .08, .10, .12, .14, .17, .19, .20]
    rad = [.040, .052, .065, .066, .066, .066, .066, .065, .058, .048, .045]
    ringed(bm, zs, lambda z, a: interp(list(zip(zs, rad)), z) * (1 + 0.04 * math.sin(3 * a + z * 25)), n=12,
           mi_of=lambda k: [0, 0, 1, 1, 2, 1, 1, 1, 0, 0][k] if k < 10 else 0,
           sq=lambda z: (1 - 0.46 * math.exp(-((z - 0.10) / 0.045) ** 2) - 0.25 * math.exp(-((z - 0.165) / 0.02) ** 2), 1.0 - 0.14 * math.exp(-((z - 0.05) / 0.03) ** 2)),
           shift=lambda z: (0.025 * (z / 0.2) ** 2, 0.008 * math.sin(z * 30)))
    add_box(bm, (0.025, 0, 0.206), (0.045, 0.018, 0.006), mi=0)
    add_box(bm, (0.045, 0, 0.212), (0.020, 0.014, 0.012), rot=(0, 0.5, 0), mi=0)
    add_box(bm, (0.030, 0.012, 0.2095), (0.02, 0.014, 0.002), mi=3)                        # ouverture noire
    add_box(bm, (0.06, 0.0, 0.215), (0.028, 0.02, 0.003), rot=(0, 0.4, 0.3), mi=0)          # languette arrachee
    zz = 0.08                                                                               # eclair jaune sur la bande
    for sg in (1, -1):
        add_prism(bm, [(0.0, zz + 0.045), (0.016, zz + 0.045), (0.004, zz + 0.012), (0.02, zz + 0.012), (-0.006, zz - 0.045), (-0.002, zz - 0.006),
                       (-0.018, zz - 0.006)], 0.0, 0.0, mi=0) if False else None
    for k, (px_, pz_) in enumerate([(-0.045, 0.09), (-0.02, 0.07), (-0.03, 0.115), (-0.052, 0.07)]):
        add_box(bm, (px_ * 0.2 - 0.057, px_ * 0.9 - 0.012, pz_), (0.004, 0.016, 0.010 + 0.004 * k), rot=(0, 0, 0.6), mi=1) if False else None
    for k_ in range(6):                                                                       # plis d'ecrasement
        add_box(bm, (0.0, -0.034 + 0.002 * k_, 0.07 + 0.02 * k_), (0.06, 0.004, 0.004), rot=(0, 0.3 * (k_ % 3 - 1), 0), mi=3)
    return finish(name, bm, [CHROME, ROUGE, BLANC, ENCRE])

def chaussure(name):
    bm = bmesh.new()
    k = 1.35
    add_prism(bm, [(0, 0), (.30, 0), (.345, .02), (.345, .05), (0, .05)], -.065 * k, .065 * k, mi=0)                 # semelle
    for t in range(9):                                                                                                # crampons de la semelle
        add_box(bm, (0.03 + t * 0.035, 0, -0.006), (0.022, 0.12 * k, 0.012), mi=3)
    add_prism(bm, [(.02, .05), (.28, .05), (.305, .095), (.24, .14), (.13, .18), (.11, .26), (.02, .26)], -.055 * k, .055 * k, mi=1)   # tige
    add_prism(bm, [(.20, .05), (.31, .055), (.30, .10), (.235, .135), (.20, .11)], -.058 * k, .058 * k, mi=2)       # bout renforce
    add_box(bm, (.06, 0, .262), (.10, .13 * k, .022), mi=3)                                                           # bord de cheville
    add_box(bm, (.155, 0, .215), (.03, .07 * k, .14), rot=(0, .5, 0), mi=2)                                           # languette
    add_box(bm, (.15, 0, .245), (.05, .08 * k, .03), rot=(0, .5, 0), mi=1)
    for i in range(4):                                                                                                # lacets croises + oeillets
        z_ = .19 - i * .02; x_ = .10 + i * .035
        for sg in (1, -1):
            add_box(bm, (x_, 0, z_), (.012, .115 * k, .008), rot=(sg * .5, 0.5, 0), mi=2)
            add_box(bm, (x_ - .004, sg * .062 * k, z_), (.016, .006, .016), mi=5)
    for sg in (1, -1):
        add_box(bm, (.17, sg * .0655 * k, .028), (.30, .004, .012), mi=4)                                             # bande de la semelle
        add_box(bm, (.05, sg * .0565 * k, .13), (.07, .004, .07), rot=(0, 0, 0), mi=2)                                # rond logo
    add_box(bm, (0.125, 0.0, 0.215), (0.05, 0.13, 0.01), rot=(0, 0.5, 0), mi=3) if False else None
    add_box(bm, (.30, .17, .006), (.22, .012, .012), rot=(0, 0, .5), mi=2)                                           # lacet qui traine
    add_box(bm, (.41, .24, .006), (.04, .02, .012), rot=(0, 0, .5), mi=3)                                            # ferret
    for sg, sc_ in ((1, 1.0), (-1, 0.9)):                                                                            # boucles de noeud
        add_box(bm, (.12, sg * .02, .275), (.07 * sc_, .05, .006), rot=(0, 0, sg * .6), mi=2)
    add_prism(bm, [(0.0, .15), (.03, .27), (-.02, .33), (-.05, .24), (-.04, .12)], -.04 * k, .04 * k, mi=6)         # chaussette rayee qui depasse
    add_box(bm, (-.012, 0, .29), (.004, .08 * k, .018), mi=0)
    add_box(bm, (-.014, 0, .245), (.004, .08 * k, .018), mi=0)
    # trou a l'orteil
    add_box(bm, (.325, .0, .07), (.04, .02, .035), mi=3) if False else None
    return finish(name, bm, [BLANC, ROUGE, CREME, ENCRE, SARCELLE, CHROME, JAUNE])

def parapluie(name):
    bm = bmesh.new()
    n = 8
    R, H = 0.52, 0.30
    cx = (0.0, 0.0, 0.0)
    ctr = bm.verts.new((0, 0, H + 0.02))
    ring = []
    for i in range(n):
        a = 2 * math.pi * i / n
        d = 0.0 if i != 3 else -0.10                                                       # une baleine cassee qui pend
        ring.append((bm.verts.new((R * math.cos(a), R * math.sin(a), H - 0.12 + (0.05 if i % 2 else 0.0) + d)), a))
    mids = []
    for i in range(n):
        a = 2 * math.pi * (i + 0.5) / n
        mids.append(bm.verts.new((0.30 * math.cos(a), 0.30 * math.sin(a), H - 0.01)))
    for i in range(n):
        j = (i + 1) % n
        mi_ = [0, 1, 0, 2, 0, 1, 0, 1][i]
        bm.faces.new((ctr, ring[i][0], mids[i])).material_index = mi_
        bm.faces.new((ctr, mids[i], ring[j][0])).material_index = mi_
        bm.faces.new((ring[i][0], ring[j][0], mids[i])).material_index = mi_
    for i in range(n):                                                                      # baleines metalliques, certaines depassent
        a = 2 * math.pi * i / n
        dz = -0.1 if i == 3 else 0.0
        add_box(bm, (0.27 * math.cos(a), 0.27 * math.sin(a), H - 0.06), (0.52, 0.008, 0.008), rot=(0, 0.45, a), mi=3)
        if i in (1, 5):
            add_box(bm, (0.57 * math.cos(a), 0.57 * math.sin(a), H - 0.16), (0.16, 0.008, 0.008), rot=(0, -0.5, a), mi=3)
    add_box(bm, (0, 0, H / 2 + 0.07), (0.016, 0.016, H + 0.16), mi=3)                       # mat central
    add_box(bm, (0, 0, H + 0.12), (0.01, 0.01, 0.08), mi=3)
    add_box(bm, (0, 0, 0.012), (0.04, 0.04, 0.024), mi=4)
    for t in range(6):                                                                      # poignee en J
        a = t * math.pi / 5
        add_box(bm, (0.04 * (1 - math.cos(a)) - 0.0, 0, -0.0 + 0.0 + 0.0), (0.001, 0.001, 0.001), mi=4) if False else None
    add_box(bm, (0.0, 0, 0.0), (0.03, 0.03, 0.04), mi=4)
    add_box(bm, (0.0, 0, 0.0), (0.0, 0.0, 0.0), mi=4) if False else None
    o = finish(name, bm, [TOILE_T, TOILE_J, TOILE_R, ACIER, CAOUT_D])
    return o

def gobelet(name):
    bm = bmesh.new()
    zs = [0, .01, .04, .08, .11, .13, .135]
    rad = [.034, .036, .040, .046, .050, .052, .055]
    ringed(bm, zs, lambda z, a: interp(list(zip(zs, rad)), z), n=16, mi_of=lambda k: 0, caps=True)
    ringed(bm, [.132, .14, .15, .158], lambda z, a: interp([(.132, .058), (.14, .058), (.15, .050), (.158, .040)], z), n=16, mi_of=lambda k: 1, caps=True)
    ringed(bm, [.045, .10], lambda z, a: interp([(.045, .0420), (.10, .0505)], z) + 0.0035, n=16, mi_of=lambda k: 2, caps=False)    # manchon
    for i in range(12):                                                                       # zigzag sur le manchon
        a = i * 2 * math.pi / 12 + 0.2
        add_box(bm, (0.0468 * math.cos(a), 0.0468 * math.sin(a), 0.072 + (0.012 if i % 2 else -0.012)), (0.004, 0.026, 0.016), rot=(0, 0, a), mi=3)
    add_box(bm, (0.02, 0.0, 0.1585), (0.016, 0.006, 0.002), mi=4)                             # trou de buvée
    add_box(bm, (0.01, 0.0, 0.18), (0.006, 0.006, 0.07), rot=(0, 0.25, 0.4), mi=5)            # batonnet
    pdisc(bm, 0.12, 0.05, 0.0, 0.05, 4, n=10, h=0.001, sx=1.3, sy=0.8)                       # flaque de cafe
    return finish(name, bm, [BLANC, ENCRE, ROUGE, ETIQ_BL, CAFE, BONE])

def conserve(name):
    bm = bmesh.new()
    zs = [0, .006, .02, .06, .10, .115, .12]
    rad = [.040, .046, .047, .047, .047, .048, .043]
    ringed(bm, zs, lambda z, a: interp(list(zip(zs, rad)), z), n=14, mi_of=lambda k: [0, 1, 1, 1, 0, 0][k], caps=True)
    pdisc(bm, 0, 0, 0.119, 0.04, 3, n=14, h=0.003)                                            # sauce visible
    for i in range(10):                                                                        # bord dechire en dents
        a = i * 2 * math.pi / 10
        add_prism(bm, [(0.043 * math.cos(a), 0.0), (0.043 * math.cos(a) + 0.008, 0.02), (0.043 * math.cos(a) + 0.016, 0.0)], 0.0, 0.0, mi=0) if False else None
        add_box(bm, (0.0465 * math.cos(a), 0.0465 * math.sin(a), 0.126), (0.004, 0.012, 0.012 + 0.008 * (i % 3)), rot=(0, 0, a), mi=2)
    add_box(bm, (0.0, 0.0472, 0.17), (0.092, 0.003, 0.10), rot=(1.2, 0, 0), mi=2)               # couvercle replie
    add_box(bm, (0.012, 0.0, 0.055), (0.002, 0.09, 0.05), mi=4) if False else None
    ringed(bm, [0.02, 0.10], lambda z, a: 0.0485, n=14, mi_of=lambda k: 1, caps=False)
    pdisc(bm, 0.0, -0.0485, 0.045, 0.026, 3, n=12, h=0.0, rot=0, sx=1.0, sy=0.001)               # tomate (placeholder discret)
    add_box(bm, (0.0, -0.0488, 0.062), (0.034, 0.003, 0.034), mi=3)                              # tomate
    add_box(bm, (0.0, -0.0488, 0.088), (0.014, 0.003, 0.012), mi=5)                              # feuille
    return finish(name, bm, [ACIER, ETIQ_BL, ACIER, SAUCE, ROUGE, VERT_TRI])

def journal(name):
    bm = bmesh.new()
    for k in range(9):
        add_box(bm, (0.004 * math.sin(k * 1.7), 0.006 * math.cos(k * 2.3), 0.006 + k * 0.012), (0.34 - 0.004 * (k % 3), 0.26 + 0.003 * (k % 2), 0.011),
                rot=(0, 0, 0.05 * math.sin(k * 3.1)), mi=0)
    for sg in (-1, 1):                                                                      # ficelle croisee
        add_box(bm, (sg * 0.0, 0.0, 0.058), (0.012 if sg == 1 else 0.32, 0.27 if sg == 1 else 0.012, 0.003), mi=2) if False else None
    add_box(bm, (0.04, 0.0, 0.116), (0.014, 0.28, 0.004), mi=2)
    add_box(bm, (-0.06, 0.0, 0.116), (0.36, 0.014, 0.004), mi=2)
    add_box(bm, (0.04, 0.0, 0.058), (0.014, 0.28, 0.114), mi=2) if False else None
    for dx in (0.04,):
        add_box(bm, (dx, 0.0, 0.058), (0.012, 0.012, 0.112), mi=2) if False else None
    add_box(bm, (0.04, 0.135, 0.058), (0.014, 0.003, 0.112), mi=2)
    add_box(bm, (0.04, -0.135, 0.058), (0.014, 0.003, 0.112), mi=2)
    add_box(bm, (-0.175, 0.0, 0.058), (0.003, 0.014 if False else 0.27, 0.0), mi=2) if False else None
    for sg in (-1, 1):                                                                      # noeud
        add_box(bm, (0.04, sg * 0.035, 0.125), (0.05, 0.03, 0.01), rot=(0, 0, sg * 0.7), mi=2)
    add_box(bm, (0.04, 0, 0.122), (0.02, 0.02, 0.012), mi=2)
    # page de une : bandeau de titre, photo, blocs de texte (barres grises, pas de lettres)
    zt = 0.1205
    add_box(bm, (-0.07, 0.085, zt), (0.20, 0.07, 0.002), mi=3)
    add_box(bm, (-0.15, -0.06, zt), (0.10, 0.10, 0.002), mi=1)
    for r_ in range(6):
        add_box(bm, (-0.06 + 0.0, -0.01 - r_ * 0.018, zt), (0.17 - 0.015 * (r_ % 3), 0.007, 0.002), mi=1)
    for r_ in range(5):
        add_box(bm, (0.065, 0.03 - r_ * 0.02, zt), (0.045, 0.012, 0.002), mi=1)
    add_box(bm, (0.12, -0.06, zt), (0.05, 0.11, 0.002), mi=4)
    add_box(bm, (0.15, 0.10, zt), (0.045, 0.045, 0.002), mi=4) if False else None
    add_box(bm, (-0.16, 0.12, 0.09), (0.045, 0.06, 0.001), rot=(0, 0.0, 0.4), mi=0) if False else None
    add_box(bm, (0.17, -0.12, 0.012), (0.10, 0.08, 0.002), rot=(0, 0, 0.5), mi=3) if False else None
    o = finish(name, bm, [JOURNAL, GRIS_J, FICELLE, ENCRE, ROUGE])
    return o

def cintre(name):
    # cintre en fil : triangle ouvert + crochet, plus un morceau de tissu accroche
    pts = [(0.0, 0.0, 0.0), (0.0, 0.0, 0.07), (0.02, 0.0, 0.11), (0.045, 0.0, 0.10), (0.04, 0.0, 0.075)]
    tube(name + "_Crochet", [(0.0, 0.0, 0.07 + 0.0), (0.0, 0.0, 0.10), (0.025, 0.0, 0.14), (0.055, 0.0, 0.13), (0.06, 0.0, 0.10)], 0.0055, ACIER)
    tube(name + "_Corps", [(0.0, 0.0, 0.07), (-0.19, 0.0, 0.0), (0.19, 0.0, 0.0), (0.0, 0.0, 0.07)], 0.0055, ACIER)
    bm = bmesh.new()
    add_box(bm, (0.0, 0.0, 0.07), (0.016, 0.016, 0.02), mi=0)
    add_prism(bm, [(-0.17, 0.0), (0.17, 0.0), (0.12, -0.20), (-0.15, -0.22)], -0.004, 0.004, loc=(0, 0, 0.0), mi=1) if False else None
    add_prism(bm, [(-0.15, 0.012), (-0.02, 0.06), (-0.12, -0.12), (-0.19, -0.10)], -0.006, 0.006, mi=1)
    return finish(name + "_Tissu", bm, [ACIER, TOILE_R])

# ================================================================== OBJETS DE DEMENAGEMENT : ce que le camion jette derriere lui
BOIS_L = mat("MV_Bois", hx("#8A5A2B"), 0.45, coat=0.4)
TERRACOTTA = mat("MV_Terracotta", hx("#C4673A"), 0.6)
TERRE_M = mat("MV_Terre", hx("#3A2616"), 0.95)
TISSU_T = mat("MV_Tissu_Sarcelle", hx("#1FA7A8"), 0.7)
TISSU_J = mat("MV_Tissu_Jaune", hx("#E9B22A"), 0.7)
TISSU_R = mat("MV_Tissu_Rouge", hx("#C8302F"), 0.7)
OURS = mat("MV_Peluche", hx("#B5793F"), 0.9)
OURS_C = mat("MV_Peluche_Clair", hx("#E8C99A"), 0.9)
CREME = mat("MV_Creme", hx("#F2E6C9"), 0.6)
CIEL_C = mat("MV_Ciel_Tableau", hx("#9ED8E0"), 0.5)
ABAT_M = mat("MV_Abat_Jour", hx("#F4E2B0"), 0.5, emit=hx("#FFD27A"), strength=1.2)
CUIR = mat("MV_Cuir", hx("#7A3B22"), 0.45, coat=0.5)
LIVRE_C = [mat("MV_Livre_%d" % i, hx(c), 0.5) for i, c in enumerate(["#C8302F", "#1FA7A8", "#E9B22A", "#22345E", "#F2702B", "#2FA860"])]

def ell(bm, c, r, sc=(1, 1, 1), mi=0, n=14):
    """Ellipsoide (pour la peluche, les coussins) : anneaux empiles."""
    zs = [-r * math.cos(math.pi * i / 8) for i in range(9)]
    ringed(bm, zs, lambda z, a: math.sqrt(max(r * r - z * z, 1e-6)), n=n, mi_of=lambda k: mi, sq=lambda z: (sc[0], sc[1]), base=(c[0], c[1], c[2]))
    return

def lampe(name):
    bm = bmesh.new()
    ringed(bm, [0, 0.014, 0.03], lambda z, a: 0.11, n=20, mi_of=lambda k: 0)
    ringed(bm, [0.03, 0.22], lambda z, a: 0.016, n=10, mi_of=lambda k: 0)
    ringed(bm, [0.10, 0.12, 0.14], lambda z, a: 0.034, n=12, mi_of=lambda k: 0)
    ringed(bm, [0.22, 0.25, 0.33, 0.42, 0.47], lambda z, a: 0.10 + (z - 0.22) * 0.46, n=18, mi_of=lambda k: 2)
    for k in range(3):                                                                       # tige + chaine a tirer
        add_box(bm, (0.045 + k * 0.0, 0.0, 0.40 - k * 0.04), (0.003, 0.003, 0.03), mi=0)
    ringed(bm, [0.47, 0.485], lambda z, a: 0.215 - (z - 0.47) * 3, n=18, mi_of=lambda k: 1)
    add_box(bm, (0.0, 0.0, 0.50), (0.02, 0.02, 0.04), mi=0)
    return finish(name, bm, [OR, ENCRE, ABAT_M], smooth=True)

def plante(name):
    bm = bmesh.new()
    ringed(bm, [0, 0.02, 0.13, 0.22, 0.25, 0.27], lambda z, a: interp([(0, .10), (.02, .125), (.13, .15), (.22, .185), (.25, .195), (.27, .17)], z), n=22, mi_of=lambda k: 0)
    ringed(bm, [0.255, 0.262], lambda z, a: 0.17, n=22, mi_of=lambda k: 1)
    rr = random.Random(3)
    add_box(bm, (0, 0, 0.50), (0.03, 0.03, 0.46), mi=3)
    for k in range(78):
        z = rr.uniform(0.28, 0.80); a = rr.uniform(0, 6.28); el = rr.uniform(0.2, 0.9)
        d = Vector((math.cos(a) * math.cos(el), math.sin(a) * math.cos(el), math.sin(el) * 0.6))
        base = Vector((0.015 * math.cos(a), 0.015 * math.sin(a), z))
        bm_leaf(bm, base, d, rr.uniform(0.20, 0.34), 0.13, droop=0.30, cup=0.25, n=5, mi=2 + rr.randrange(2))
    return finish(name, bm, [TERRACOTTA, TERRE_M, mat("MV_Feuille_V", hx("#2FA860"), 0.45, coat=0.5), mat("MV_Feuille_V2", hx("#7BC24A"), 0.45, coat=0.5)], smooth=True)

def coussin(name):
    bm = bmesh.new()
    sup = lambda a: 1.0 / ((abs(math.cos(a)) ** 4 + abs(math.sin(a)) ** 4) ** 0.25)
    ringed(bm, [0, 0.02, 0.05, 0.08, 0.105, 0.12, 0.125], lambda z, a: 0.22 * sup(a) * interp([(0, .78), (.02, .95), (.05, 1.0), (.08, .96), (.105, .85), (.12, .55), (.125, .0)], z), n=40, mi_of=lambda k: 0)
    for k in range(4):                                                                       # glands aux coins
        a = math.pi / 4 + k * math.pi / 2
        add_box(bm, (0.30 * math.cos(a), 0.30 * math.sin(a), 0.06), (0.035, 0.035, 0.07), rot=(0, 0, a), mi=2)
    for k in range(5):                                                                       # motif de rayures
        add_box(bm, (-0.16 + k * 0.08, 0.0, 0.1245), (0.025, 0.36, 0.004), mi=1)
    add_box(bm, (0, 0, 0.128), (0.03, 0.03, 0.012), mi=2)
    return finish(name, bm, [TISSU_T, TISSU_J, ROUGE], smooth=True)

def cadre(name):
    bm = bmesh.new()
    W, H = 0.46, 0.34
    for sx, sz, w, h in ((0, H / 2, W, 0.04), (0, -H / 2, W, 0.04), (-W / 2, 0, 0.04, H), (W / 2, 0, 0.04, H)):
        add_box(bm, (sx, 0, sz + H / 2 + 0.03), (w, 0.04, h), mi=0)
    add_box(bm, (0, 0.012, H / 2 + 0.03), (W - 0.06, 0.008, H - 0.06), mi=1)
    ringed(bm, [-0.006, 0.0, 0.006], lambda z, a: 0.065, n=18, mi_of=lambda k: 2, base=(0.09, 0.010, H / 2 + 0.11), sq=lambda z: (1, 0.1)) if False else None
    add_box(bm, (0.10, -0.002, H / 2 + 0.13), (0.09, 0.008, 0.09), rot=(0, 0.785, 0), mi=2)
    add_prism(bm, [(-0.17, 0.05), (-0.02, 0.05), (-0.02, 0.15), (-0.095, 0.21), (-0.17, 0.15)], -0.004, 0.004, loc=(0, 0.0, 0.03 + 0.04), mi=3)
    add_box(bm, (-0.095, -0.002, 0.03 + 0.04 + 0.095), (0.04, 0.008, 0.05), mi=0)
    add_box(bm, (0, 0.04, 0.12), (0.03, 0.12, 0.26), rot=(0.45, 0, 0), mi=0)                # beche d'appui au dos
    return finish(name, bm, [BOIS_L, CIEL_C, JAUNE, ROUGE])

def valise(name):
    bm = bmesh.new()
    add_box(bm, (0, 0, 0.23), (0.56, 0.20, 0.40), mi=0)
    add_box(bm, (0, 0, 0.23), (0.575, 0.205, 0.015), mi=3)                                   # joint de coque
    for sx in (-1, 1):
        for sz in (0.04, 0.42):
            add_box(bm, (sx * 0.27, 0, sz + 0.03), (0.05, 0.215, 0.05), mi=1)               # coins renforces
    for sx in (-0.17, 0.17):
        add_box(bm, (sx, -0.102, 0.23), (0.035, 0.006, 0.40), mi=2)                           # sangles
        add_box(bm, (sx, 0.102, 0.23), (0.035, 0.006, 0.40), mi=2)
    add_box(bm, (0, -0.108, 0.40), (0.07, 0.014, 0.05), mi=1)                                # serrure
    for sx in (-1, 1):
        add_box(bm, (sx * 0.11, 0, 0.45), (0.025, 0.03, 0.05), mi=3)                          # poignee
    add_box(bm, (0, 0, 0.485), (0.26, 0.03, 0.02), mi=3)
    for sx in (-1, 1):
        ringed(bm, [-0.02, 0.0, 0.02], lambda z, a: 0.035, n=12, mi_of=lambda k: 3, base=(sx * 0.24, 0.0, 0.018), sq=lambda z: (1, 1))
    for k, (cx_, cz_, mi_) in enumerate([(-0.20, 0.14, 4), (0.05, 0.30, 5), (0.22, 0.10, 4)]):  # autocollants (formes, pas de texte)
        add_box(bm, (cx_, -0.1045, cz_), (0.07, 0.004, 0.07), rot=(0, 0.3 * k, 0), mi=mi_)
    return finish(name, bm, [ROUGE, CHROME, BLANC, ENCRE, JAUNE, SARCELLE])

def peluche(name):
    bm = bmesh.new()
    ell(bm, (0, 0, 0.17), 0.14, (1, 0.85, 1.15), 0, 14)                                      # ventre
    ell(bm, (0, -0.02, 0.19), 0.09, (1, 0.5, 1.05), 1, 12)
    ell(bm, (0, -0.01, 0.40), 0.115, (1, 0.95, 0.95), 0, 14)                                 # tete
    ell(bm, (0, -0.10, 0.375), 0.05, (1, 0.8, 0.7), 1, 10)                                   # museau
    add_box(bm, (0, -0.145, 0.388), (0.035, 0.02, 0.022), mi=2)                              # truffe
    for sx in (-1, 1):
        ell(bm, (sx * 0.085, 0.0, 0.50), 0.045, (1, 0.6, 1), 0, 10)                          # oreilles
        ell(bm, (sx * 0.085, -0.015, 0.50), 0.025, (1, 0.5, 1), 1, 8)
        ell(bm, (sx * 0.05, -0.105, 0.43), 0.014, (1, 0.7, 1), 2, 8)                         # yeux
        ell(bm, (sx * 0.17, -0.03, 0.21), 0.05, (1, 1, 1.9), 0, 10)                          # bras
        ell(bm, (sx * 0.09, -0.07, 0.045), 0.065, (1, 1.4, 0.9), 0, 10)                       # pieds
        ell(bm, (sx * 0.09, -0.115, 0.045), 0.04, (1, 0.6, 0.7), 1, 8)
    add_box(bm, (0, -0.105, 0.30), (0.10, 0.03, 0.03), rot=(0, 0, 0.0), mi=3)                 # noeud papillon
    add_prism(bm, [(-0.07, 0), (0, 0.035), (0.07, 0), (0, -0.035)], -0.015, 0.015, loc=(0, -0.12, 0.30), mi=3)
    return finish(name, bm, [OURS, OURS_C, ENCRE, ROUGE], smooth=True)

def livres(name):
    bm = bmesh.new()
    rr = random.Random(9)
    z = 0.0
    for k in range(6):
        w, d, h = rr.uniform(0.30, 0.38), rr.uniform(0.22, 0.27), rr.uniform(0.035, 0.06)
        rot = rr.uniform(-0.12, 0.12)
        add_box(bm, (rr.uniform(-0.01, 0.01), 0, z + h / 2), (w, d, h), rot=(0, 0, rot), mi=k % 6)
        add_box(bm, (0, d / 2 - 0.004, z + h / 2), (w - 0.015, 0.012, h - 0.012), rot=(0, 0, rot), mi=6)    # tranche des pages
        add_box(bm, (0, -d / 2 + 0.004, z + h / 2), (w - 0.01, 0.01, h + 0.004), rot=(0, 0, rot), mi=(k + 2) % 6)
        z += h
    add_box(bm, (0.0, 0.0, 0.03), (0.02, 0.28, 0.006), mi=3) if False else None
    for sx in (-0.10, 0.10):                                                                 # ficelle autour de la pile
        add_box(bm, (sx, 0, z / 2), (0.012, 0.25, z + 0.012), mi=7)
    add_box(bm, (0.10, 0.0, z + 0.008), (0.012, 0.25, 0.012), mi=7)
    return finish(name, bm, LIVRE_C + [CREME, mat("MV_Ficelle", hx("#C9A25B"), 0.8)])

def casserole(name):
    bm = bmesh.new()
    ringed(bm, [0, 0.012, 0.14, 0.145], lambda z, a: interp([(0, .10), (.012, .13), (.14, .135), (.145, .14)], z), n=24, mi_of=lambda k: 0)
    ringed(bm, [0.14, 0.145, 0.15], lambda z, a: 0.145, n=24, mi_of=lambda k: 1)
    for sg in (-1, 1):
        ringed(bm, [-0.015, 0.015], lambda z, a: 0.020, n=8, mi_of=lambda k: 1, base=(sg * 0.14, 0, 0.12), sq=lambda z: (1, 1))
    add_box(bm, (0.26, 0, 0.115), (0.22, 0.03, 0.022), mi=1)                                 # manche
    ringed(bm, [0.15, 0.165, 0.185, 0.19], lambda z, a: interp([(.15, .14), (.165, .13), (.185, .05), (.19, .0)], z), n=24, mi_of=lambda k: 2)
    ringed(bm, [0.19, 0.205, 0.22], lambda z, a: 0.03 * (1 - (z - .19) / .04), n=10, mi_of=lambda k: 1)
    return finish(name, bm, [CHROME, ENCRE, ROUGE], smooth=True)

def vase(name):
    bm = bmesh.new()
    prof = [(0, .06), (.02, .085), (.08, .125), (.16, .11), (.22, .06), (.27, .045), (.30, .055), (.315, .07)]
    ringed(bm, [z for z, _ in prof], lambda z, a: interp(prof, z), n=22, mi_of=lambda k: 0)
    ringed(bm, [0.30, 0.312], lambda z, a: 0.05, n=22, mi_of=lambda k: 1)
    rr = random.Random(5)
    for k in range(6):                                                                       # tiges et fleurs
        a = rr.uniform(0, 6.28); lean = rr.uniform(0.10, 0.3); L = rr.uniform(0.22, 0.36)
        tip = Vector((math.cos(a) * lean * L, math.sin(a) * lean * L, 0.31 + L))
        add_box(bm, ((tip.x) / 2, (tip.y) / 2, 0.31 + L / 2), (0.007, 0.007, L), rot=(-math.sin(a) * lean, math.cos(a) * lean, 0), mi=2)
        for pp in range(6):
            b = pp * math.pi / 3
            bm_leaf(bm, tip, (math.cos(b), math.sin(b), 0.35), 0.06, 0.035, droop=0.15, cup=0.3, n=3, mi=3 + (k % 3))
    return finish(name, bm, [SARCELLE, ENCRE, M["tige"], ROUGE, JAUNE, ORANGE], smooth=True)

def carton_ferme(name):
    bm = bmesh.new()
    add_box(bm, (0, 0, 0.17), (0.52, 0.40, 0.34), mi=0)
    add_box(bm, (0, 0, 0.342), (0.09, 0.40, 0.004), mi=1)                                    # ruban dessus
    add_box(bm, (0, -0.2005, 0.20), (0.09, 0.003, 0.30), mi=1)
    for sx in (-1, 1):                                                                       # poignees decoupees
        add_box(bm, (sx * 0.261, 0, 0.24), (0.004, 0.14, 0.035), mi=2)
    add_prism(bm, [(-0.07, 0.0), (0.07, 0.0), (0.07, 0.03), (0.02, 0.06), (0.02, 0.12), (0.06, 0.15), (-0.06, 0.15), (-0.02, 0.12), (-0.02, 0.06), (-0.07, 0.03)],
              -0.2022, -0.1997, loc=(-0.12, 0, 0.09), mi=2)                                  # pictogramme verre : fragile
    add_prism(bm, [(-0.04, 0.0), (0.04, 0.0), (0.04, 0.10), (0.07, 0.10), (0.0, 0.17), (-0.07, 0.10), (-0.04, 0.10)], -0.2022, -0.1997, loc=(0.13, 0, 0.09), mi=2)   # fleche : haut
    add_box(bm, (0.0, -0.2015, 0.045), (0.46, 0.002, 0.012), mi=2)
    return finish(name, bm, [CARTON, RUBAN, ENCRE])


def tapis(name):
    bm = bmesh.new()
    prof = lambda z, a: 0.13
    ringed(bm, [0, 0.60], prof, n=28, mi_of=lambda k: 0, base=(0, 0, 0.13), sq=lambda z: (1, 1))
    # le rouleau est couche : on le tourne apres coup
    for v in bm.verts:
        v.co = Vector((v.co.z - 0.13 - 0.30, v.co.y, v.co.x + 0.13))
    bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    for sgn in (-1, 1):                                                                      # spirale visible aux deux bouts
        for k in range(5):
            r0 = 0.012 + k * 0.024
            a_ = []
            for i in range(26):
                th = 2 * math.pi * i / 26
                a_.append((r0 * math.cos(th), r0 * math.sin(th)))
            ringed(bm, [0, 0.003], lambda z, a: 0.011 + k * 0.024, n=26, mi_of=lambda k_: 1 + (k % 2), base=(sgn * 0.3005, 0, 0.13), sq=lambda z: (1, 1)) if False else None
        add_box(bm, (sgn * 0.301, 0, 0.13), (0.004, 0.22, 0.22), mi=2)
    for x_ in (-0.17, 0.17):                                                                 # liens
        add_box(bm, (x_, 0, 0.13), (0.03, 0.27, 0.27), mi=3)
    for k in range(7):                                                                       # franges
        add_box(bm, (0.302, 0, 0.13), (0.004, 0.012, 0.26), rot=(k * 0.45, 0, 0), mi=1)
    return finish(name, bm, [TAPIS, TAPIS_C, ENCRE, SANGLE], smooth=True)

def fauteuil(name):
    bm = bmesh.new()
    add_box(bm, (0, 0, 0.17), (0.62, 0.60, 0.16), mi=0)                                      # assise
    add_box(bm, (0, 0.04, 0.27), (0.50, 0.50, 0.10), mi=1)                                   # coussin d'assise
    add_box(bm, (0, 0.26, 0.45), (0.64, 0.14, 0.50), rot=(-0.18, 0, 0), mi=0)               # dossier
    add_box(bm, (0, 0.215, 0.46), (0.48, 0.07, 0.36), rot=(-0.18, 0, 0), mi=1)              # coussin de dossier
    for sx in (-1, 1):
        add_box(bm, (sx * 0.33, 0.0, 0.31), (0.11, 0.60, 0.30), mi=0)                       # accoudoirs
        add_box(bm, (sx * 0.33, -0.01, 0.47), (0.13, 0.62, 0.04), mi=2)
        for sy in (-1, 1):
            cyl_ = [(sx * 0.27, sy * 0.24)]
            add_prism(bm, [(0, 0), (0.04, 0), (0.03, 0.09), (0.01, 0.09)], -0.025, 0.025, loc=(sx * 0.27, sy * 0.24, 0.0), mi=2)  # pieds en bois
    add_box(bm, (0, -0.30, 0.12), (0.62, 0.012, 0.04), mi=2)
    for k in range(6):                                                                       # boutons capitonnes
        add_box(bm, (-0.15 + (k % 3) * 0.15, 0.185, 0.40 + (k // 3) * 0.14), (0.025, 0.02, 0.025), mi=2)
    return finish(name, bm, [TISSU_J, TISSU_R, BOIS_L])

def miroir(name):
    bm = bmesh.new()
    W, H = 0.42, 0.78
    add_box(bm, (0, 0, H / 2 + 0.06), (W, 0.035, H), mi=0)                                   # cadre
    add_box(bm, (0, -0.0185, H / 2 + 0.06), (W - 0.07, 0.004, H - 0.07), mi=1)               # glace
    for sx in (-1, 1):
        add_box(bm, (sx * 0.12, 0.17, 0.30), (0.03, 0.03, 0.62), rot=(0.34, 0, 0), mi=0)     # beche
    for sx in (-1, 1):
        add_box(bm, (sx * (W / 2 + 0.01), -0.02, H + 0.04), (0.06, 0.05, 0.06), mi=2)        # coins dores
        add_box(bm, (sx * (W / 2 + 0.01), -0.02, 0.09), (0.06, 0.05, 0.06), mi=2)
    add_prism(bm, [(-0.12, 0.0), (0.06, 0.0), (0.12, 0.55), (-0.06, 0.55)], -0.0215, -0.0195, loc=(0, 0, 0.14), mi=3)   # reflet diagonal
    return finish(name, bm, [BOIS_C, mat("MV_Glace", hx("#BFE6EA"), 0.04, metal=0.6), OR, mat("MV_Reflet", hx("#F2FBFC"), 0.1, emit=hx("#F2FBFC"), strength=0.3)])

def tabouret(name):
    bm = bmesh.new()
    ringed(bm, [0.40, 0.42, 0.46, 0.47], lambda z, a: interp([(.40, .155), (.42, .17), (.46, .17), (.47, .15)], z), n=24, mi_of=lambda k: 0)
    for k in range(4):
        a = math.pi / 4 + k * math.pi / 2
        add_box(bm, (0.12 * math.cos(a), 0.12 * math.sin(a), 0.20), (0.035, 0.035, 0.42), rot=(0.12 * math.sin(a), -0.12 * math.cos(a), 0), mi=1)
    ringed(bm, [0.17, 0.19], lambda z, a: 0.135, n=20, mi_of=lambda k: 1)
    return finish(name, bm, [TISSU_T, BOIS_L], smooth=True)

OBJETS = [("Objet_Carton", carton), ("Objet_Carton_Ferme", carton_ferme), ("Objet_Lampe", lampe), ("Objet_Plante", plante),
          ("Objet_Coussin", coussin), ("Objet_Cadre", cadre), ("Objet_Valise", valise), ("Objet_Peluche", peluche),
          ("Objet_Livres", livres), ("Objet_Casserole", casserole), ("Objet_Vase", vase), ("Objet_Chaussure", chaussure),
          ("Objet_Cintre", cintre), ("Objet_Parapluie", parapluie),
          ("Objet_Tapis", tapis), ("Objet_Fauteuil", fauteuil), ("Objet_Miroir", miroir), ("Objet_Tabouret", tabouret)]
DECHETS = OBJETS

def export(path, objects):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.ops.export_scene.gltf(filepath=path, export_format="GLB", use_selection=True, export_apply=True,
                              export_animations=True, export_animation_mode="NLA_TRACKS", export_cameras=False,
                              export_lights=False, export_yup=True)

# 1) camion
camion = list(col.objects)
export(os.path.join(OUT, "Camion_Demenagement.glb"), camion)
print("EXPORT Camion_Demenagement.glb", len(camion), "objets")
for o in camion:
    bpy.data.objects.remove(o, do_unlink=True)
# 2) dechets, un .glb chacun
for nom, fn in DECHETS:
    fn(nom)
    obs = list(col.objects)
    export(os.path.join(OUT, nom + ".glb"), obs)
    print("EXPORT", nom, len(obs), "objets")
    for o in obs:
        bpy.data.objects.remove(o, do_unlink=True)
print("FINI")
