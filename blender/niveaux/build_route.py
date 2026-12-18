# -*- coding: utf-8 -*-
"""Niveau ROUTE de OUT! : la rue juste apres le jardin, avant l'aube (X 75,5 -> 99,5), ou le jouet poursuit le camion de demenagement,
qui roule devant lui et lui jette ses cartons et ses affaires par l'arriere. Collection RT_ROUTE, meme organisation que JD_JARDIN / SAL_SALON (10_ARCHI, 20_MOBILIER,
30_ACCESSOIRES, 35_DECOR_AVANT, 40_GAMEPLAY, 50_MECANISMES, 80_LUMIERES, 90_CAMERAS).
Couloir de jeu Y = 2,15, sol F = -2,60, Clic = 0,15 m. Rejouable (etiquette "route") : ne touche qu'a ses objets.
A lancer dans la session partagee (derniereversionpourraf.blend) :  Scripting > ouvrir ce fichier > Executer.
Le camion et les objets sont importes depuis blender/Camion_Demenagement.glb et blender/Objet_*.glb
(construits par blender/camion/build_camion_demenagement.py). Ecrit aussi docs/niveaux/route/route_info.json."""
import bpy, bmesh, math, random, os, json
from mathutils import Vector, Matrix, Euler

try:
    HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:                                   # lance depuis l'editeur de texte de Blender
    HERE = os.path.dirname(bpy.data.texts[bpy.context.space_data.text.name].filepath) if bpy.data.texts else os.getcwd()
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
TAG = "route"
for o in [o for o in bpy.data.objects if o.get("rw") == TAG]:
    bpy.data.objects.remove(o, do_unlink=True)

def collection(name, parent):
    c = bpy.data.collections.get(name) or bpy.data.collections.new(name)
    if c.name not in parent.children:
        parent.children.link(c)
    return c

ROOT = collection("RT_ROUTE", bpy.context.scene.collection)
NOMS = dict(ARCHI="10_ARCHI", MOB="20_MOBILIER", ACC="30_ACCESSOIRES", AV="35_DECOR_AVANT", GP="40_GAMEPLAY",
            MECA="50_MECANISMES", LUM="80_LUMIERES", CAM="90_CAMERAS")
CTX = {"C": {k: collection("RT_" + v, ROOT) for k, v in NOMS.items()}, "COL": "ARCHI", "TAG": TAG}
exec(open(os.path.join(HERE, "helpers_maison.py"), encoding="utf-8").read())

X0, X1 = 75.5, 99.5                      # debut (fin du jardin) et fin de la route
PX0, VJ = 77.0, 0.52                      # depart du joueur et vitesse moyenne (m/s) : 23,5 m en ~45 s
TRUCK_D = 4.6                             # le camion roule DEVANT le jouet : son arriere est a 4,6 m devant le joueur
TRUCK_SCALE = 1.0                         # 1 = camion de 4,2 m ; mettre 0,5 pour un camion « a taille de jouet »
rnd = random.Random(75)

def use(col):
    global COL
    COL = CTX["COL"] = col

def hx(h):
    h = h.lstrip("#")
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(((x + 0.055) / 1.055) ** 2.4 if x > 0.04045 else x / 12.92 for x in c)

def prism_xz(name, pts, y0, y1, m, b=0.0):
    bm = bmesh.new()
    a = [bm.verts.new((x, y0, F + z)) for x, z in pts]; c = [bm.verts.new((x, y1, F + z)) for x, z in pts]
    bm.faces.new(a[::-1]); bm.faces.new(c)
    for i in range(len(pts)):
        bm.faces.new((a[i], a[(i + 1) % len(pts)], c[(i + 1) % len(pts)], c[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    ob = mk(name, bm, m)
    if b: bev(ob, b, 2)
    return ob

def prism_yz(name, pts, x0, x1, m, b=0.0):
    bm = bmesh.new()
    a = [bm.verts.new((x0, y, F + z)) for y, z in pts]; c = [bm.verts.new((x1, y, F + z)) for y, z in pts]
    bm.faces.new(a[::-1]); bm.faces.new(c)
    for i in range(len(pts)):
        bm.faces.new((a[i], a[(i + 1) % len(pts)], c[(i + 1) % len(pts)], c[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    ob = mk(name, bm, m)
    if b: bev(ob, b, 2)
    return ob

def roue(name, x, y, z, r, w, m, seg=20):
    """Cylindre d'axe Y centre en (x, y, z) (z absolu, sol = F)."""
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg, radius1=r, radius2=r, depth=w)
    bmesh.ops.rotate(bm, cent=(0, 0, 0), matrix=Matrix.Rotation(math.pi / 2, 3, "X"), verts=bm.verts)
    bmesh.ops.translate(bm, vec=(x, y, F + z), verts=bm.verts)
    return mk(name, bm, m, smooth=True)

def tilt(objs, pivot, rot):
    """Fait pivoter un groupe d'objets autour d'un point (x, y, h)."""
    e = bpy.data.objects.new("pivot", None)
    CTX["C"][COL].objects.link(e); e["rw"] = TAG
    e.location = (pivot[0], pivot[1], F + pivot[2])
    bpy.context.view_layer.update()
    for o in objs:
        o.parent = e; o.matrix_parent_inverse = e.matrix_world.inverted()
    e.rotation_euler = rot
    return e

# ------------------------------------------------------------------ outils de construction (un seul maillage par famille de pieces)
def abox(bm, c, s, rot=(0, 0, 0), mi=0):
    """Boite centree en c = (x, y, h) (h au-dessus du sol F), taille s, rotation Euler."""
    vs = bmesh.ops.create_cube(bm, size=1.0)["verts"]
    bmesh.ops.scale(bm, vec=s, verts=vs)
    if any(rot):
        bmesh.ops.rotate(bm, cent=(0, 0, 0), matrix=Euler(rot).to_matrix(), verts=vs)
    bmesh.ops.translate(bm, vec=(c[0], c[1], F + c[2]), verts=vs)
    for f in {f for v in vs for f in v.link_faces}:
        f.material_index = mi
    return vs

def text_mesh(name, body, size, m, loc, rot=(math.pi / 2, 0, 0), extrude=0.01, align="CENTER"):
    cu = bpy.data.curves.new(name + "_c", "FONT")
    cu.body, cu.size, cu.extrude, cu.align_x, cu.align_y = body, size, extrude, align, "CENTER"
    t = bpy.data.objects.new(name + "_t", cu)
    bpy.context.scene.collection.objects.link(t)
    bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(t.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.context.scene.collection.objects.unlink(t); bpy.data.objects.remove(t); bpy.data.curves.remove(cu)
    me.materials.append(m)
    ob = link(bpy.data.objects.new(name, me))
    ob.location, ob.rotation_euler = (loc[0], loc[1], F + loc[2]), rot
    return ob

def roue(name, x, y, z, r, w, m, seg=20):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg, radius1=r, radius2=r, depth=w)
    bmesh.ops.rotate(bm, cent=(0, 0, 0), matrix=Matrix.Rotation(math.pi / 2, 3, "X"), verts=bm.verts)
    bmesh.ops.translate(bm, vec=(x, y, F + z), verts=bm.verts)
    return mk(name, bm, m, smooth=True)

def tilt(objs, pivot, rot):
    e = bpy.data.objects.new("pivot", None)
    CTX["C"][COL].objects.link(e); e["rw"] = TAG
    e.location = (pivot[0], pivot[1], F + pivot[2])
    bpy.context.view_layer.update()
    for o in objs:
        o.parent = e; o.matrix_parent_inverse = e.matrix_world.inverted()
    e.rotation_euler = rot
    return e

# ------------------------------------------------------------------ materiaux (palette de la charte, ambiance avant l'aube)
bitume = mat_pattern("RT_Bitume_Humide", "noise", (0.030, 0.027, 0.040), (0.085, 0.070, 0.095), 14.0, 0.34, bump=0.2, coat=0.55)
rustine = mat("RT_Bitume_Rustine", (0.012, 0.011, 0.016), 0.55)
fissure = mat("RT_Fissure", (0.004, 0.004, 0.006), 0.9)
dalle = mat_pattern("RT_Dalle_Trottoir", "brick", (0.27, 0.21, 0.25), (0.07, 0.055, 0.08), 9.0, 0.5, c3=(0.20, 0.15, 0.20), coat=0.3)
podotactile = mat("RT_Podotactile", hx("#E9B22A"), 0.5)
bordure = mat_pattern("RT_Bordure_Pierre", "noise", (0.40, 0.33, 0.37), (0.55, 0.46, 0.50), 12.0, 0.6, bump=0.2)
caniveau = mat("RT_Caniveau", (0.012, 0.010, 0.016), 0.35, coat=0.8)
herbe = mat_pattern("RT_Herbe_Nuit", "noise", (0.03, 0.10, 0.035), (0.07, 0.19, 0.05), 40.0, 0.9, bump=0.4)
haie = mat_pattern("RT_Haie_Taillee", "noise", (0.015, 0.12, 0.06), (0.05, 0.23, 0.07), 30.0, 0.75, bump=0.5)
feuillage_m = mat_pattern("RT_Feuillage_Arbre", "noise", (0.02, 0.09, 0.05), (0.07, 0.18, 0.05), 18.0, 0.7, bump=0.4)
ecorce = mat_pattern("RT_Ecorce", "noise", (0.06, 0.035, 0.03), (0.14, 0.09, 0.07), 14.0, 0.9, bump=0.6)
muret = mat_pattern("RT_Muret", "noise", (0.20, 0.13, 0.15), (0.34, 0.22, 0.22), 18.0, 0.85, bump=0.3)
peinture_blanche = mat("RT_Peinture_Route", hx("#F2EFE6"), 0.5, emit=hx("#F2EFE6"), strength=0.05)
CREPIS = [mat_pattern("RT_Crepi_%d" % i, "noise", a, b, 22.0, 0.9, bump=0.25) for i, (a, b) in enumerate([
    ((0.20, 0.09, 0.15), (0.30, 0.14, 0.21)), ((0.48, 0.20, 0.18), (0.60, 0.28, 0.22)),
    ((0.11, 0.26, 0.22), (0.17, 0.36, 0.30)), ((0.52, 0.34, 0.14), (0.64, 0.44, 0.20))])]
CREPIS[1] = mat_pattern("RT_Brique_Rouge", "brick", (0.30, 0.09, 0.06), (0.10, 0.07, 0.07), 14.0, 0.8, c3=(0.22, 0.06, 0.05), bump=0.35)
tuiles = [mat_pattern("RT_Tuile_%d" % i, "noise", a, b, 30.0, 0.5, bump=0.25, coat=0.3) for i, (a, b) in enumerate([
    ((0.10, 0.035, 0.07), (0.17, 0.06, 0.09)), ((0.075, 0.03, 0.08), (0.13, 0.05, 0.11))])]
zinc = mat("RT_Zinc_Gouttiere", (0.20, 0.22, 0.27), 0.35, metal=0.9)
pierre = mat_pattern("RT_Pierre_Encadrement", "noise", (0.50, 0.38, 0.28), (0.62, 0.48, 0.36), 20.0, 0.7, bump=0.2)
VOLETS = [mat("RT_Volet_%d" % i, c, 0.45, coat=0.4) for i, c in enumerate([hx("#1FA7A8"), hx("#C8302F"), hx("#22345E"), hx("#F2702B")])]
PORTES = [mat("RT_Porte_%d" % i, c, 0.35, coat=0.6) for i, c in enumerate([hx("#F2702B"), hx("#1FA7A8"), hx("#E9B22A"), hx("#C8302F")])]
vitre_on = mat_gradient("RT_Vitre_Allumee", [(0.0, (1.0, 0.66, 0.28)), (0.55, (0.95, 0.45, 0.14)), (1.0, (0.50, 0.18, 0.06))], 1.5)
vitre_off = mat("RT_Vitre_Eteinte", (0.03, 0.05, 0.13), 0.08, coat=1.0)
RIDEAUX = [mat("RT_Rideau_%d" % i, c, 0.8, emit=c, strength=0.15) for i, c in enumerate([hx("#F2702B"), hx("#E9B22A"), hx("#F2578A"), hx("#1FA7A8")])]
silh = mat("RT_Silhouette", (0.012, 0.006, 0.02), 0.9)
silh_l = mat("RT_Maison_Lointaine", (0.045, 0.018, 0.06), 0.9)
encre = mat("RT_Encre_Marine", hx("#22202A"), 0.45, metal=0.4, coat=0.4)
lampe = mat("RT_Lampadaire_Lanterne", (1.0, 0.75, 0.35), 0.3, emit=(1.0, 0.62, 0.20), strength=12.0)
BACS = [mat("RT_Bac_Vert", (0.015, 0.14, 0.06), 0.35, coat=0.6), mat("RT_Bac_Noir", (0.02, 0.022, 0.03), 0.35, coat=0.6),
        mat("RT_Bac_Jaune", hx("#E9B22A"), 0.35, coat=0.6), mat("RT_Bac_Bleu", (0.03, 0.08, 0.20), 0.35, coat=0.6)]
rose = mat("RT_Voiture_Rose", hx("#F2578A"), 0.18, coat=1.0)
rose_toit = mat("RT_Voiture_Rose_Toit", hx("#F2578A"), 0.35)
chrome = mat("RT_Chrome", hx("#8D93A0"), 0.2, metal=1.0)
pneu = mat("RT_Pneu", hx("#15141A"), 0.75)
verre_v = mat("RT_Vitre_Voiture", (0.2, 0.3, 0.4), 0.05, alpha=0.5)
verre_abri = mat("RT_Verre_Abribus", (0.55, 0.75, 0.9), 0.04, alpha=0.18, coat=1.0)
phare = mat("RT_Phare", hx("#FFE45C"), 0.2, emit=hx("#FFE45C"), strength=5)
feu = mat("RT_Feu_Rouge", hx("#FF2A1F"), 0.2, emit=hx("#FF2A1F"), strength=3)
cone_o = mat("RT_Plot_Orange", hx("#F2702B"), 0.3, coat=0.6)
cone_b = mat("RT_Plot_Blanc", hx("#F2EFE6"), 0.3)
fonte = mat("RT_Fonte_Grille", (0.025, 0.025, 0.03), 0.4, metal=0.8)
trou = mat("RT_Trou_Noir", (0, 0, 0), 1.0)
etoile = mat("RT_Etoile", (1, 0.95, 0.9), 0.5, emit=(1, 0.95, 0.9), strength=6)
venus = mat("RT_Venus", (1, 0.9, 0.8), 0.5, emit=(1, 0.85, 0.7), strength=30)
feuille = [mat("RT_Feuille_%d" % i, c, 0.7) for i, c in enumerate([(0.40, 0.12, 0.02), (0.55, 0.26, 0.04), (0.22, 0.10, 0.03)])]
papier = mat("RT_Papier", (0.55, 0.52, 0.45), 0.8)
flaque = mat("RT_Flaque", (0.02, 0.02, 0.04), 0.02, metal=0.6, coat=1.0)
bois_poteau = mat_pattern("RT_Bois_Poteau", "noise", (0.05, 0.03, 0.02), (0.12, 0.07, 0.04), 8.0, 0.85, bump=0.5)
panneau_bleu = mat("RT_Panneau_Rue", hx("#22345E"), 0.35, coat=0.5)
blanc_p = mat("RT_Texte_Blanc", hx("#F2EFE6"), 0.4)
affiche = mat("RT_Affiche_Lumineuse", hx("#FFB45A"), 0.3, emit=hx("#FF9A3A"), strength=2.5)
rouge_t = mat("RT_Texte_Rouge", hx("#C8302F"), 0.4)
fleurs = [mat("RT_Fleur_%d" % i, c, 0.5, emit=c, strength=0.15) for i, c in enumerate(
    [(0.85, 0.05, 0.22), (0.95, 0.35, 0.45), (0.92, 0.85, 0.70), (0.95, 0.55, 0.02), (0.40, 0.08, 0.55)])]
terre_pot = mat("RT_Terre_Cuite", (0.35, 0.12, 0.05), 0.7)
bois_banc = mat_pattern("RT_Bois_Banc", "noise", (0.20, 0.09, 0.03), (0.34, 0.16, 0.06), 10.0, 0.55, coat=0.3)
ciel = mat_gradient("RT_Ciel_Avant_Aube", [(0.0, (1.0, 0.50, 0.14)), (0.07, (0.95, 0.20, 0.22)), (0.17, (0.55, 0.07, 0.32)),
                                          (0.32, (0.16, 0.04, 0.30)), (1.0, (0.02, 0.015, 0.10))], 1.4)
nuage = mat("RT_Nuage_Aube", (0.30, 0.04, 0.12), 1.0, emit=(0.55, 0.10, 0.18), strength=0.9)
brume = None
plume = [M["feuille"], M["feuille2"], M["tige"]]
treillis_m = mat("RT_Bois_Treillis", (0.11, 0.055, 0.03), 0.7)

def feuillage(name, centres, n, rayon, longueur, mats, fl=0, fl_r=0.018, vers=(0, -1, 0.3)):
    """Touffes de feuilles (un objet) + fleurs (un objet par couleur). centres : (x, y, h). Repris du jardin de l'equipe."""
    bm = bmesh.new()
    bouquets = []
    for (x, y, h) in centres:
        for i in range(n):
            d = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 0.4), rnd.uniform(-0.6, 1))).normalized()
            base = Vector((x, y, F + h)) + d * rayon * rnd.uniform(0.1, 0.8)
            bm_leaf(bm, base, d, longueur * rnd.uniform(0.7, 1.3), longueur * 0.55, droop=0.3, cup=0.25, n=4, mi=rnd.randrange(len(mats)))
        for i in range(fl):
            bouquets.append((x + rnd.uniform(-rayon, rayon), y - rnd.uniform(0.3, 1.0) * rayon, h + rnd.uniform(-0.4, 1.0) * rayon))
    ob = mk(name, bm, mats, smooth=True)
    par_coul = {}
    for (x, y, h) in bouquets:
        par_coul.setdefault(rnd.randrange(len(fleurs)), bmesh.new())
    bms = {k: bmesh.new() for k in range(len(fleurs))}
    for (x, y, h) in bouquets:
        k = rnd.randrange(len(fleurs))
        for pp in range(5):
            a = pp * 2 * math.pi / 5
            bm_leaf(bms[k], (x, y, F + h), (math.cos(a), -0.25, math.sin(a)), fl_r * 1.5, fl_r * 1.2, droop=0.0, cup=0.2, n=3,
                    side=Vector((-math.sin(a), 0, math.cos(a))))
    for k, b_ in bms.items():
        if b_.faces:
            mk("%s_Fleurs_%d" % (name, k), b_, fleurs[k], smooth=True)
        else:
            b_.free()
    for b_ in par_coul.values():
        b_.free()
    return ob

def pot(name, x, y, r, haut, h=0.0, fl=6):
    lathe(name, [(0, 0), (r * 0.72, 0), (r * 0.95, haut * 0.82), (r * 1.08, haut * 0.84), (r * 1.08, haut),
                 (r * 0.92, haut), (r * 0.86, haut * 0.9), (0, haut * 0.9)], x, y, h, M["terre"], seg=28)
    feuillage(name + "_Plante", [(x, y, h + haut + r * 0.45)], 26, r, r * 0.9, plume[:2], fl=fl, fl_r=r * 0.17)

def touffe(name, centres, n, longueur, mats, fl=0, fl_r=0.02, ouv=1.0):
    """Plante en fontaine : des feuilles longues partent du pied, montent puis retombent en arc. Jamais une boule."""
    bm = bmesh.new()
    bf = [bmesh.new() for _ in fleurs]
    for (x, y, h) in centres:
        for i in range(n):
            az = rnd.uniform(0, 6.283); el = rnd.uniform(0.35, 1.25)
            d = Vector((math.cos(az) * math.cos(el) * ouv, math.sin(az) * math.cos(el) * ouv * 0.8 - 0.15, math.sin(el))).normalized()
            L = longueur * rnd.uniform(0.6, 1.4)
            bm_leaf(bm, Vector((x, y, F + h)), d, L, L * 0.30, droop=0.55, cup=0.3, n=5, mi=rnd.randrange(len(mats)))
        for i in range(fl):
            az = rnd.uniform(0, 6.283); el = rnd.uniform(0.6, 1.2); tg = Vector((x + math.cos(az) * longueur * 0.6, y + math.sin(az) * longueur * 0.5 - 0.05, F + h + longueur * math.sin(el) * 0.9))
            k = rnd.randrange(len(fleurs))
            for pp in range(5):
                a = pp * 2 * math.pi / 5
                bm_leaf(bf[k], tg, (math.cos(a), -0.25, math.sin(a)), fl_r * 1.5, fl_r * 1.2, droop=0.0, cup=0.2, n=3, side=Vector((-math.sin(a), 0, math.cos(a))))
            tube(name + "_Tige_%d_%d" % (k, i), [(x, y, h), (tg.x, tg.y, tg.z - F)], 0.004, M["tige"], order=2)
    mk(name, bm, mats, smooth=True)
    for k, b_ in enumerate(bf):
        if b_.faces: mk("%s_Fleurs_%d" % (name, k), b_, fleurs[k], smooth=True)
        else: b_.free()

def caillou(name, x, y, h, rx, ry, rz, seed, m):
    """Caillou anguleux : icosphere pauvre, sommets decales, ombrage a facettes, pose a plat."""
    rr = random.Random(seed)
    bm = bmesh.new()
    vs = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=1.0)["verts"]
    for v in vs:
        v.co = Vector((v.co.x * rx * rr.uniform(0.7, 1.2), v.co.y * ry * rr.uniform(0.7, 1.2), max(v.co.z, -0.25) * rz * rr.uniform(0.75, 1.15)))
    bmesh.ops.translate(bm, vec=(x, y, F + h + rz * 0.2), verts=vs)
    mk(name, bm, m, smooth=False)



def herbes(name, pts, hmin=0.07, hmax=0.20):
    """Brins d'herbe (feuilles etroites) aux points (x, y, h) : joints du trottoir, pied des murs, fissures."""
    bm = bmesh.new()
    for (x, y, h) in pts:
        for i in range(5):
            d = Vector((rnd.uniform(-0.35, 0.35), rnd.uniform(-0.2, 0.2), 1.0)).normalized()
            bm_leaf(bm, (x + rnd.uniform(-0.03, 0.03), y + rnd.uniform(-0.03, 0.03), F + h), d, rnd.uniform(hmin, hmax), 0.018, droop=0.5, cup=0.1, n=3,
                    mi=rnd.randrange(2))
    return mk(name, bm, plume[:2], smooth=True)

def lierre(name, x, y, h0, h1, dx=0.0, fl=1, dens=1.0):
    """Plante grimpante : tige sinueuse + touffes de feuilles tout du long (+ fleurs)."""
    n = int((h1 - h0) / 0.10 * dens)
    ctr, pts = [], []
    for k in range(n + 1):
        t = k / max(1, n)
        px_ = x + dx * t + 0.07 * math.sin(t * 9 + x)
        h = h0 + (h1 - h0) * t
        ctr.append((px_, y, h)); pts.append((px_, y, h))
    tube(name + "_Tige", pts, 0.006, M["tige"])
    return feuillage(name, ctr, 7, 0.07, 0.10, plume[:2], fl=fl, fl_r=0.02)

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
    boxes(name + "_Cadre", [(a, b2, y - 0.012, y + 0.012, h0 - 0.02, h0 + 0.02), (a, b2, y - 0.012, y + 0.012, h1 - 0.02, h1 + 0.02),
                            (a - 0.02, a + 0.02, y - 0.012, y + 0.012, h0, h1), (b2 - 0.02, b2 + 0.02, y - 0.012, y + 0.012, h0, h1)], treillis_m)

# ================================================================== ARCHITECTURE : la rue
use("ARCHI")
Y_R0, Y_R1 = -0.15, 4.45                     # chaussee (couloir de jeu Y = 2,15 au milieu)
XA, XB = X0 - 0.5, X1 + 17
box("RT_Chaussee", XA, XB, Y_R0, Y_R1, -0.06, 0.0, bitume)
box("RT_Caniveau_Arriere", XA, XB, Y_R1 - 0.24, Y_R1, -0.05, 0.002, caniveau)
box("RT_Caniveau_Avant", XA, XB, Y_R0, Y_R0 + 0.24, -0.05, 0.002, caniveau)
box("RT_Bordure_Arriere", XA, XB, Y_R1, Y_R1 + 0.16, -0.06, 0.14, bordure, b=0.012)
box("RT_Trottoir_Arriere", XA, XB, Y_R1 + 0.16, 6.7, -0.06, 0.14, dalle)
box("RT_Bordure_Avant", XA, XB, Y_R0 - 0.16, Y_R0, -0.06, 0.14, bordure, b=0.012)
box("RT_Trottoir_Avant", XA, XB, -2.6, Y_R0 - 0.16, -0.06, 0.14, dalle)
box("RT_Herbe_Avant", XA, XB, -16.0, -2.6, -0.06, 0.04, herbe)
box("RT_Muret", XA, XB, 6.7, 6.95, -0.06, 0.78, muret, b=0.01)
box("RT_Muret_Chapeau", XA, XB, 6.64, 7.01, 0.78, 0.86, bordure, b=0.015)
for i in range(0, 26):                                                       # piliers du muret
    x = X0 + 0.3 + i * 1.0
    if i % 4 == 2:
        box("RT_Muret_Pilier_%d" % i, x - 0.18, x + 0.18, 6.60, 7.05, -0.06, 1.05, muret, b=0.012)
        box("RT_Muret_Pilier_Tete_%d" % i, x - 0.23, x + 0.23, 6.55, 7.10, 1.05, 1.12, bordure, b=0.012)
# dalles de trottoir une par une, paves de caniveau, gravier : le sol est de la geometrie, pas une texture
pave_m = mat_pattern("RT_Pave_Granit", "noise", (0.10, 0.10, 0.12), (0.26, 0.25, 0.28), 40.0, 0.7, bump=0.5)
gravier_m = mat_pattern("RT_Gravier", "noise", (0.05, 0.045, 0.06), (0.16, 0.14, 0.16), 60.0, 0.9, bump=0.6)
joint_m = mat("RT_Joint_Dalle", (0.012, 0.01, 0.014), 0.9)
_rs = random.Random(3)
for nm, (ya, yb_) in (("Arriere", (Y_R1 + 0.17, 6.68)), ("Avant", (-2.58, Y_R0 - 0.17))):
    box("RT_Joints_%s" % nm, XA, XB, ya, yb_, 0.136, 0.141, joint_m)
    bm = bmesh.new()
    x = XA
    while x < XB:
        y = ya
        while y < yb_ - 0.02:
            lx, ly = min(0.6, XB - x) - 0.014, min(0.6 if _rs.random() < 0.8 else 0.3, yb_ - y) - 0.014
            if lx > 0.1 and ly > 0.1:
                abox(bm, (x + lx / 2 + 0.007, y + ly / 2 + 0.007, 0.1425 + _rs.uniform(0, 0.004)), (lx, ly, 0.012),
                     rot=(_rs.uniform(-0.004, 0.004), _rs.uniform(-0.004, 0.004), 0), mi=_rs.randrange(3))
            y += 0.6 if ly > 0.4 else 0.3
        x += 0.6
    ob = mk("RT_Dalles_%s" % nm, bm, [dalle, bordure, pierre]); bev(ob, 0.004, 1)
bm = bmesh.new()                                                                       # paves de granit des deux caniveaux
for (ya, nrow) in ((Y_R1 - 0.24, 2), (Y_R0, 2)):
    for row in range(nrow):
        x = XA + (0.06 if row % 2 else 0.0)
        while x < XB:
            abox(bm, (x + 0.055, ya + 0.06 + row * 0.12, 0.002 + _rs.uniform(0, 0.012)), (0.105, 0.105, 0.016 + _rs.uniform(0, 0.01)),
                 rot=(_rs.uniform(-0.05, 0.05), _rs.uniform(-0.05, 0.05), _rs.uniform(-0.06, 0.06)))
            x += 0.115
ob = mk("RT_Paves_Caniveaux", bm, pave_m); bev(ob, 0.006, 1)
bm = bmesh.new()
for k in range(2600):
    x, y = _rs.uniform(XA, XB), _rs.uniform(Y_R0 + 0.3, Y_R1 - 0.3)
    r_ = _rs.uniform(0.006, 0.016)
    abox(bm, (x, y, 0.003), (r_ * 1.6, r_ * 1.3, r_), rot=(0, 0, _rs.uniform(0, 3.14)))
mk("RT_Gravier_Chaussee", bm, gravier_m)

# usure de la chaussee : rustines, fissures, bandes podotactiles
for i, (x, y, w, h) in enumerate([(79.5, 1.2, 1.4, 0.7), (84.0, 3.2, 0.9, 0.5), (91.0, 0.9, 1.6, 0.6), (95.5, 3.6, 1.1, 0.8), (97.6, 1.4, 0.8, 0.6)]):
    box("RT_Rustine_%d" % i, x - w / 2, x + w / 2, y - h / 2, y + h / 2, 0.0, 0.004, rustine, b=0.001)
for i in range(7):
    x, y = rnd.uniform(X0 + 1, X1 - 1), rnd.uniform(0.2, 4.0)
    bm = bmesh.new()
    px_, py_ = 0.0, 0.0
    for k in range(7):
        ang = rnd.uniform(-0.8, 0.8)
        l = rnd.uniform(0.12, 0.3)
        abox(bm, (x + px_ + l / 2 * math.cos(ang), y + py_ + l / 2 * math.sin(ang), 0.003), (l, 0.012, 0.004), rot=(0, 0, ang))
        px_ += l * math.cos(ang); py_ += l * math.sin(ang)
    mk("RT_Fissure_%d" % i, bm, fissure)
box("RT_Podotactile_G", 85.6, 86.1, Y_R1 + 0.16, 6.7 - 1.0, 0.14, 0.152, podotactile)
box("RT_Podotactile_D", 89.3, 89.8, Y_R1 + 0.16, 6.7 - 1.0, 0.14, 0.152, podotactile)
# haies taillees derriere le muret : blocs biseautes de hauteurs variees, fleurs
bm = bmesh.new()
for k in range(120):                                                                        # noyau : petits volumes irreguliers noyes dans le feuillage
    abox(bm, (X0 - 0.3 + k * 0.2 + rnd.uniform(-0.05, 0.05), 7.22 + rnd.uniform(-0.08, 0.08), 0.98 + rnd.uniform(-0.04, 0.1)), (0.26, rnd.uniform(0.2, 0.32), rnd.uniform(0.16, 0.3)),
         rot=(rnd.uniform(-0.2, 0.2), rnd.uniform(-0.2, 0.2), rnd.uniform(0, 3)))
mk("RT_Haie_Noyau", bm, haie)                  # noyau sombre cache sous le feuillage : plus aucun bloc carre visible
touffe("RT_Haie_Feuilles", [(X0 - 0.3 + k * 0.10, 7.25 + rnd.uniform(-0.16, 0.16), 0.95 + rnd.uniform(-0.02, 0.38)) for k in range(250)], 18, 0.46, plume[:2], fl=0, ouv=1.3)
touffe("RT_Haie_Fleurs", [(X0 - 0.2 + k * 0.55, 7.05, 1.0 + rnd.uniform(0.0, 0.3)) for k in range(46)], 3, 0.35, plume[:2], fl=3, fl_r=0.026, ouv=1.2)
herbes("RT_Herbes_Muret", [(X0 + k * 0.33 + rnd.uniform(-0.1, 0.1), 6.6, 0.14) for k in range(72)])
herbes("RT_Herbes_Bordure", [(X0 + k * 0.9 + rnd.uniform(-0.3, 0.3), Y_R1 + 0.17, 0.14) for k in range(26)], 0.06, 0.14)
herbes("RT_Herbes_Fissures", [(rnd.uniform(X0, X1), rnd.uniform(0.1, 4.2), 0.0) for k in range(24)], 0.04, 0.10)
# marquage : passage pietons (x 86,2 -> 89,0), lignes de rive, fleches
for i in range(6):
    box("RT_Zebra_%d" % i, 86.2 + i * 0.5, 86.2 + i * 0.5 + 0.3, Y_R0 + 0.3, Y_R1 - 0.3, 0.0, 0.006, peinture_blanche)
box("RT_Ligne_Rive_Arriere", X0, XB, Y_R1 - 0.42, Y_R1 - 0.36, 0.0, 0.005, peinture_blanche)
box("RT_Ligne_Rive_Avant", X0, XB, Y_R0 + 0.36, Y_R0 + 0.42, 0.0, 0.005, peinture_blanche)
for i in range(12):
    box("RT_Axe_%d" % i, X0 + 1 + i * 2.0, X0 + 1.9 + i * 2.0 - 0.0, 2.12, 2.18, 0.0, 0.005, peinture_blanche) if False else None
# bouches d'egout : une fermee (x 84,5), une OUVERTE au bout (x 98,3) = l'arrivee
cyl("RT_Plaque_Egout_Fermee", 84.5, 2.15, 0.0, 0.012, 0.34, fonte, seg=32, b=0.004)
for k in range(5):
    box("RT_Plaque_Egout_Rainure_%d" % k, 84.5 - 0.22, 84.5 + 0.22, 2.15 - 0.2 + k * 0.1, 2.15 - 0.17 + k * 0.1, 0.012, 0.018, encre)
cyl("RT_Egout_Ouvert_Marge", 98.3, 2.15, 0.0, 0.01, 0.40, bordure, seg=32, b=0)
cyl("RT_Egout_Ouvert_Trou", 98.3, 2.15, 0.01, 0.012, 0.31, trou, seg=32, b=0)
cyl("RT_Plaque_Egout_Decalee", 98.95, 2.62, 0.0, 0.025, 0.34, fonte, seg=32, b=0.004)
for i, x in enumerate((80.2, 92.6)):                                         # grilles d'avaloir
    box("RT_Avaloir_%d" % i, x - 0.3, x + 0.3, Y_R1 - 0.2, Y_R1 - 0.02, 0.0, 0.01, fonte)
    for k in range(6):
        box("RT_Avaloir_Barre_%d_%d" % (i, k), x - 0.28 + k * 0.1, x - 0.25 + k * 0.1, Y_R1 - 0.19, Y_R1 - 0.03, 0.01, 0.016, encre)

# ------------------------------------------------------------------ maisons : tuiles, gouttieres, auvents, rideaux, chats, jardinieres
def chat(bm, x, h, mi=0):
    """Silhouette de chat assis sur un appui de fenetre (profil, plan XZ)."""
    pts = [(0, 0), (0.0, 0.13), (0.02, 0.21), (0.035, 0.30), (0.06, 0.255), (0.085, 0.31), (0.10, 0.25), (0.125, 0.20), (0.15, 0.16), (0.17, 0.07), (0.19, 0.0)]
    a = [bm.verts.new((x + px_, 7.905, F + h + pz)) for px_, pz in pts]
    c = [bm.verts.new((x + px_, 7.915, F + h + pz)) for px_, pz in pts]
    n = len(pts)
    for f in [bm.faces.new(a[::-1]), bm.faces.new(c)] + [bm.faces.new((a[i], a[(i + 1) % n], c[(i + 1) % n], c[i])) for i in range(n)]:
        f.material_index = mi
    abox(bm, (x - 0.07, 7.91, h + 0.04), (0.14, 0.01, 0.025), rot=(0, 0.5, 0), mi=mi)      # queue

def maison(i, x0, w, ci):
    r = random.Random(100 + i)
    pal = CREPIS[ci]
    box("RT_Maison_%d_Corps" % i, x0, x0 + w, 8.0, 11.6, -0.06, 3.1, pal)
    box("RT_Maison_%d_Soubassement" % i, x0, x0 + w, 7.97, 8.04, -0.06, 0.40, pierre, b=0.006)
    box("RT_Maison_%d_Corniche" % i, x0 - 0.05, x0 + w + 0.05, 7.93, 8.04, 3.0, 3.1, pierre, b=0.01)
    box("RT_Maison_%d_Chaine_G" % i, x0, x0 + 0.22, 7.96, 8.0, 0.0, 3.0, pierre, b=0.004)
    box("RT_Maison_%d_Chaine_D" % i, x0 + w - 0.22, x0 + w, 7.96, 8.0, 0.0, 3.0, pierre, b=0.004)
    prism_yz("RT_Maison_%d_Toit" % i, [(7.55, 3.0), (9.8, 4.95), (12.05, 3.0)], x0 - 0.3, x0 + w + 0.3, tuiles[i % 2], b=0.015)
    bm = bmesh.new()                                                                # rangs de tuiles (reliefs)
    ang = math.atan2(1.95, 2.25)
    for k in range(15):
        t = k / 14
        y, h = 7.55 + 2.25 * t, 3.0 + 1.95 * t
        abox(bm, (x0 + w / 2, y - 0.012, h + 0.015), (w + 0.62, 0.06, 0.03), rot=(ang, 0, 0), mi=k % 2)
    abox(bm, (x0 + w / 2, 9.8, 4.97), (w + 0.66, 0.16, 0.09))                          # faitage
    mk("RT_Maison_%d_Tuiles" % i, bm, tuiles)
    box("RT_Maison_%d_Gouttiere" % i, x0 - 0.3, x0 + w + 0.3, 7.46, 7.56, 2.93, 3.02, zinc, b=0.01)
    box("RT_Maison_%d_Descente" % i, x0 + w + 0.12, x0 + w + 0.18, 7.62, 7.70, -0.06, 3.0, zinc, b=0.003)
    box("RT_Maison_%d_Cheminee" % i, x0 + w * 0.72, x0 + w * 0.72 + 0.5, 9.3, 9.8, 3.6, 5.5, CREPIS[(ci + 1) % 4], b=0.01)
    box("RT_Maison_%d_Cheminee_Tete" % i, x0 + w * 0.72 - 0.05, x0 + w * 0.72 + 0.55, 9.25, 9.85, 5.5, 5.62, pierre, b=0.006)
    for k in range(2):
        cyl("RT_Maison_%d_Mitron_%d" % (i, k), x0 + w * 0.72 + 0.13 + k * 0.24, 9.55, 5.62, 5.95, 0.07, tuiles[0], seg=10, b=0)
    if i % 2 == 0:                                                                  # lucarne
        xl = x0 + w * 0.3
        box("RT_Maison_%d_Lucarne" % i, xl, xl + 1.0, 8.5, 9.1, 3.55, 4.4, pal, b=0.008)
        prism_xz("RT_Maison_%d_Lucarne_Toit" % i, [(xl - 0.12, 4.38), (xl + 1.12, 4.38), (xl + 0.5, 4.95)], 8.45, 9.15, tuiles[0], b=0.01)
        box("RT_Maison_%d_Lucarne_Vitre" % i, xl + 0.15, xl + 0.85, 8.47, 8.5, 3.7, 4.25, vitre_on if r.random() < 0.5 else vitre_off)
    else:                                                                           # antenne TV
        tube("RT_Maison_%d_Antenne" % i, [(x0 + w * 0.3, 10.0, 4.9), (x0 + w * 0.3, 10.0, 6.4)], 0.012, encre)
        for k in range(4):
            box("RT_Maison_%d_Antenne_Brin_%d" % (i, k), x0 + w * 0.3 - 0.35 + 0.0, x0 + w * 0.3 + 0.35, 9.99, 10.01, 5.5 + k * 0.25, 5.52 + k * 0.25, encre)
    xd = x0 + w * 0.5 - 0.5
    box("RT_Maison_%d_Porte" % i, xd, xd + 1.0, 7.92, 8.02, 0.0, 2.15, PORTES[(ci + i) % 4], b=0.01)
    box("RT_Maison_%d_Porte_Cadre" % i, xd - 0.12, xd + 1.12, 7.95, 8.0, 0.0, 2.3, pierre, b=0.01)
    for k in range(2):
        box("RT_Maison_%d_Porte_Panneau_%d" % (i, k), xd + 0.15, xd + 0.85, 7.90, 7.93, 0.15 + k * 0.4, 0.45 + k * 0.4, PORTES[(ci + i) % 4], b=0.01)
    box("RT_Maison_%d_Porte_Vitre" % i, xd + 0.2, xd + 0.8, 7.90, 7.93, 1.3, 1.95, vitre_on if r.random() < 0.7 else vitre_off)
    box("RT_Maison_%d_Porte_Poignee" % i, xd + 0.78, xd + 0.9, 7.86, 7.92, 1.0, 1.06, OR if "OR" in globals() else chrome, b=0.004)
    box("RT_Maison_%d_Marche" % i, xd - 0.25, xd + 1.25, 7.40, 7.97, -0.06, 0.12, pierre, b=0.01)
    box("RT_Maison_%d_Paillasson" % i, xd + 0.05, xd + 0.95, 7.55, 7.88, 0.12, 0.135, VOLETS[3])
    box("RT_Maison_%d_Auvent" % i, xd - 0.35, xd + 1.35, 7.35, 8.0, 2.35, 2.41, VOLETS[(ci + 2) % 4], b=0.015)
    for s in (0, 1):
        box("RT_Maison_%d_Auvent_Appui_%d" % (i, s), xd - 0.30 + s * 1.6, xd - 0.26 + s * 1.6, 7.40, 7.44, 1.9, 2.35, encre)
    box("RT_Maison_%d_Applique" % i, xd + 1.28, xd + 1.40, 7.88, 7.97, 1.7, 1.86, lampe)
    box("RT_Maison_%d_Plaque_Maison" % i, xd - 0.5, xd - 0.2, 7.94, 7.96, 1.5, 1.7, blanc_p, b=0.004)
    prism_xz("RT_Maison_%d_Plaque_Icone" % i, [(xd - 0.43, 1.54), (xd - 0.27, 1.54), (xd - 0.27, 1.62), (xd - 0.35, 1.68), (xd - 0.43, 1.62)], 7.93, 7.94, encre)
    pot("RT_Maison_%d_Pot_G" % i, xd - 0.45, 7.62, 0.15, 0.30, h=0.12, fl=7)
    pot("RT_Maison_%d_Pot_D" % i, xd + 1.45, 7.62, 0.13, 0.26, h=0.12, fl=6)
    lierre("RT_Maison_%d_Lierre" % i, x0 + 0.25, 7.94, 0.4, 2.7 + (i % 2) * 0.3, dx=0.2, fl=1)
    for j, xw in enumerate((x0 + 0.65, x0 + w - 1.75)):
        for etage, (h0, h1) in enumerate(((0.95, 1.95), (2.05, 2.92))):
            if etage == 0 and j == 1 and i == 3:
                continue
            on = r.random() < 0.5
            box("RT_Maison_%d_F%d%d_Cadre" % (i, j, etage), xw - 0.09, xw + 1.19, 7.95, 8.0, h0 - 0.09, h1 + 0.09, pierre, b=0.008)
            box("RT_Maison_%d_F%d%d_Vitre" % (i, j, etage), xw, xw + 1.1, 7.93, 7.96, h0, h1, vitre_on if on else vitre_off)
            box("RT_Maison_%d_F%d%d_Croix_V" % (i, j, etage), xw + 0.53, xw + 0.57, 7.90, 7.95, h0, h1, pierre)
            box("RT_Maison_%d_F%d%d_Croix_H" % (i, j, etage), xw, xw + 1.1, 7.90, 7.95, (h0 + h1) / 2 - 0.02, (h0 + h1) / 2 + 0.02, pierre)
            for s, xv in ((0, xw - 0.42), (1, xw + 1.18)):
                box("RT_Maison_%d_F%d%d_Volet_%d" % (i, j, etage, s), xv, xv + 0.34, 7.94, 7.98, h0 - 0.05, h1 + 0.05, VOLETS[(ci + j) % 4], b=0.006)
                for k in range(6):
                    box("RT_Maison_%d_F%d%d_Lame_%d_%d" % (i, j, etage, s, k), xv + 0.02, xv + 0.32, 7.925, 7.945, h0 + k * (h1 - h0 + 0.1) / 6, h0 + 0.012 + k * (h1 - h0 + 0.1) / 6, VOLETS[(ci + j) % 4])
            box("RT_Maison_%d_F%d%d_Appui" % (i, j, etage), xw - 0.14, xw + 1.24, 7.80, 8.0, h0 - 0.12, h0 - 0.04, pierre, b=0.006)
            if on:                                                                  # rideaux, lampe, chat : on voit la vie dedans
                curtain("RT_Maison_%d_F%d%d_Rideau_G" % (i, j, etage), xw + 0.0, xw + 0.30, 7.905, h1 - 0.02, h0 + 0.02, 2.5, 0.012, RIDEAUX[(ci + j + etage) % 4], flare=0.5, seed=i * 7 + j)
                curtain("RT_Maison_%d_F%d%d_Rideau_D" % (i, j, etage), xw + 0.80, xw + 1.10, 7.905, h1 - 0.02, h0 + 0.02, 2.5, 0.012, RIDEAUX[(ci + j + etage) % 4], flare=0.5, seed=i * 7 + j + 3)
                box("RT_Maison_%d_F%d%d_Tringle" % (i, j, etage), xw - 0.04, xw + 1.14, 7.89, 7.91, h1 - 0.04, h1 - 0.015, chrome if "chrome" in globals() else encre, b=0.003)
                bm = bmesh.new()
                if r.random() < 0.6:
                    chat(bm, xw + 0.45, h0)
                else:
                    abox(bm, (xw + 0.55, 7.91, h0 + 0.17), (0.20, 0.01, 0.025), rot=(0, 0, 0))     # pied de lampe + abat-jour en trapeze
                    abox(bm, (xw + 0.55, 7.91, h0 + 0.07), (0.03, 0.01, 0.14))
                    abox(bm, (xw + 0.55, 7.91, h0 + 0.28), (0.22, 0.01, 0.12))
                mk("RT_Maison_%d_F%d%d_Silhouette" % (i, j, etage), bm, silh)
            if etage == 0 and r.random() < 0.8:                                      # jardiniere fleurie
                box("RT_Maison_%d_F%d%d_Jardiniere" % (i, j, etage), xw - 0.05, xw + 1.15, 7.60, 7.84, h0 - 0.32, h0 - 0.12, terre_pot, b=0.01)
                feuillage("RT_Maison_%d_F%d%d_Plantes" % (i, j, etage), [(xw + 0.1 + k * 0.2, 7.72, h0 - 0.06) for k in range(6)], 9, 0.10, 0.10, plume[:2], fl=3, fl_r=0.024)


BRIQ = [  # une palette de briques par maison, dans les couleurs de la charte
    [hx("#8A2E22"), hx("#A23B2A"), hx("#6E2219")], [hx("#B8803F"), hx("#C99650"), hx("#9C6A30")], [hx("#7A3B2E"), hx("#8F4A38"), hx("#5E2C22")],
    [hx("#94453A"), hx("#AA5848"), hx("#7C372E")], [hx("#B06A4A"), hx("#C27C5A"), hx("#8F5238")]]
BRIQ_M = [[mat_pattern("RT_Brique_%d_%d" % (i, k), "noise", tuple(c * 0.7 for c in col_), col_, 36.0, 0.8, bump=0.7) for k, col_ in enumerate(pal_)] for i, pal_ in enumerate(BRIQ)]
mortier = mat_pattern("RT_Mortier", "noise", (0.17, 0.15, 0.15), (0.26, 0.24, 0.23), 30.0, 0.95, bump=0.3)
BANDEAU = mat("RT_Bandeau_Pierre", hx("#CDBFA2"), 0.6)


livres_c = [mat("RT_Livre_%d" % i, c, 0.6) for i, c in enumerate([hx("#C8302F"), hx("#1FA7A8"), hx("#E9B22A"), hx("#22345E"), hx("#F2702B")])]
cadre_i = mat("RT_Cadre_Tableau", hx("#5A3A1E"), 0.5)
abat_j = mat("RT_Abat_Jour", (1.0, 0.8, 0.45), 0.5, emit=(1.0, 0.7, 0.3), strength=9.0)
def interieur(i, j, etage, xw, h0, h1):
    """Derriere une vitre allumee : tableau, etagere avec livres, suspension, plante : la maison est habitee."""
    rr = random.Random(i * 100 + j * 10 + etage)
    y0 = 7.968
    box("RT_Int_%d_%d%d_Cadre" % (i, j, etage), xw + 0.10, xw + 0.42, y0, y0 + 0.012, h0 + 0.42, h0 + 0.74, cadre_i, b=0.004)
    box("RT_Int_%d_%d%d_Toile" % (i, j, etage), xw + 0.13, xw + 0.39, y0 - 0.002, y0 + 0.002, h0 + 0.45, h0 + 0.71, VOLETS[rr.randrange(4)])
    box("RT_Int_%d_%d%d_Etagere" % (i, j, etage), xw + 0.68, xw + 1.02, y0 - 0.004, y0 + 0.03, h0 + 0.52, h0 + 0.54, bois_banc)
    x = xw + 0.70
    bmx = bmesh.new()
    k = 0
    while x < xw + 0.98:
        wd = rr.uniform(0.02, 0.04)
        abox(bmx, (x + wd / 2, y0 + 0.012, h0 + 0.54 + rr.uniform(0.07, 0.11)), (wd, 0.02, rr.uniform(0.14, 0.22)), mi=rr.randrange(5)); x += wd + 0.002
    mk("RT_Int_%d_%d%d_Livres" % (i, j, etage), bmx, livres_c)
    tube("RT_Int_%d_%d%d_Cordon" % (i, j, etage), [(xw + 0.55, y0 + 0.004, h1), (xw + 0.55, y0 + 0.004, h1 - 0.14)], 0.003, encre, order=2)
    cyl("RT_Int_%d_%d%d_Abat_Jour" % (i, j, etage), xw + 0.55, y0 + 0.004, h1 - 0.26, h1 - 0.14, 0.085, abat_j, r2=0.03, seg=10, b=0)
    pot("RT_Int_%d_%d%d_Pot" % (i, j, etage), xw + 0.88, y0 + 0.04, 0.03, 0.05, h=h0 + 0.0, fl=0) if False else None

def maison_pro(i, x0, w, ci):
    rr = random.Random(900 + i)
    xd = x0 + w * 0.5 - 0.5
    corps = bpy.data.objects["RT_Maison_%d_Corps" % i]
    corps.data.materials[0] = mortier
    ouv = [(xd - 0.16, xd + 1.16, 0.0, 2.36)]                                              # porte
    wins = []
    for j, xw in enumerate((x0 + 0.65, x0 + w - 1.75)):
        for etage, (h0, h1) in enumerate(((0.95, 1.95), (2.05, 2.92))):
            if etage == 0 and j == 1 and i == 3:
                continue
            ouv.append((xw - 0.46, xw + 1.56, h0 - 0.16, h1 + 0.36)); wins.append((xw, h0, h1))
    ouv += [(x0 + 0.5, x0 + 0.95, 0.40, 0.80), (x0 + w - 1.02, x0 + w - 0.53, 0.16, 0.36), (xd - 0.55, xd - 0.15, 1.46, 1.74), (xd + 1.24, xd + 1.44, 1.66, 1.90)]
    bms = [bmesh.new()]
    H, L_, E = 0.075, 0.225, 0.034
    row, h = 0, 0.42
    while h + H < 2.99:
        xs = x0 + 0.24 - (0.11 if row % 2 else 0.0)
        while xs < x0 + w - 0.24:
            xa, xb = max(xs, x0 + 0.23), min(xs + L_ - 0.01, x0 + w - 0.23)
            if xb - xa > 0.06 and not any(xa < ox1 and xb > ox0 and h < oh1 and h + H > oh0 for (ox0, ox1, oh0, oh1) in ouv):
                abox(bms[0], (xa + (xb - xa) / 2, 7.985 - rr.uniform(0, 0.004), h + H / 2), (xb - xa, E, H - 0.012), rot=(0, 0, 0), mi=rr.randrange(3))
            xs += L_
        h += H; row += 1
    ob = mk("RT_Maison_%d_Briques" % i, bms[0], BRIQ_M[i % len(BRIQ_M)], smooth=False); bev(ob, 0.003, 1)
    for k in (1.0, 2.0, 2.96):                                                              # bandeaux de pierre
        box("RT_Maison_%d_Bandeau_%d" % (i, int(k * 10)), x0 + 0.02, x0 + w - 0.02, 7.955, 8.0, k - 0.035, k + 0.035, BANDEAU, b=0.004) if k in (2.96,) else None
    # --- tuiles : une par une, en quinconce, avec le recouvrement
    ang = math.atan2(1.95, 2.25)
    bt = bmesh.new()
    nrow = 20
    for rw in range(nrow):
        t = (rw + 0.5) / nrow
        yy, hh = 7.55 + 2.25 * t, 3.0 + 1.95 * t
        k = 0
        xx = x0 - 0.28 + (0.095 if rw % 2 else 0.0)
        while xx < x0 + w + 0.28:
            abox(bt, (xx, yy - 0.01 * math.sin(ang), hh + 0.042 + 0.012 * math.cos(ang)), (0.178, 0.178, 0.022), rot=(ang + 0.07 + rr.uniform(-0.015, 0.015), rr.uniform(-0.02, 0.02), 0), mi=rr.randrange(2))
            abox(bt, (xx, yy - 0.075 * math.sin(ang), hh + 0.036 - 0.075 * math.cos(ang) * 0.0), (0.182, 0.02, 0.03), rot=(ang, 0, 0), mi=0) if False else None
            xx += 0.19
    ob = mk("RT_Maison_%d_Tuiles_Unites" % i, bt, tuiles); bev(ob, 0.003, 1)
    bm = bmesh.new()                                                                       # rives de toit, chevrons, faitiere
    for xe in (x0 - 0.32, x0 + w + 0.28):
        abox(bm, (xe + 0.02, 9.8 - 0.0, 3.98 + 0.02), (0.05, 3.02, 0.22), rot=(ang, 0, 0))
    for k in range(int(w / 0.45)):
        abox(bm, (x0 - 0.1 + k * 0.45, 7.50, 2.96), (0.07, 0.22, 0.07), rot=(0.25, 0, 0))   # queues de chevrons sous la gouttiere
    for k in range(int((w + 0.6) / 0.2)):
        abox(bm, (x0 - 0.28 + k * 0.2, 9.8, 5.0), (0.17, 0.2, 0.08), rot=(0, 0, 0), mi=1)   # tuiles faitieres
    mk("RT_Maison_%d_Rives_Faitage" % i, bm, [pierre, tuiles[0]])
    for k in range(int(w / 0.5) + 1):                                                       # crochets de gouttiere
        box("RT_Maison_%d_Crochet_%d" % (i, k), x0 - 0.2 + k * 0.5, x0 - 0.17 + k * 0.5, 7.40, 7.55, 2.90, 2.94, zinc)
    # --- fenetres : petits bois, linteaux en briques debout, clef de voute, consoles, loquets, vitres a carreaux
    bw = bmesh.new(); bl = bmesh.new(); bc = bmesh.new(); bg = bmesh.new()
    for (xw, h0, h1) in wins:
        for kx in (0.275, 0.825):
            abox(bw, (xw + kx, 7.9425, (h0 + h1) / 2), (0.014, 0.012, h1 - h0))
        for kz in (1 / 3, 2 / 3):
            abox(bw, (xw + 0.55, 7.9425, h0 + (h1 - h0) * kz), (1.1, 0.012, 0.014))
        abox(bw, (xw + 0.55, 7.935, (h0 + h1) / 2 - 0.30 * (h1 - h0)), (1.1, 0.02, 0.03))   # traverse de battement
        for k in range(18):                                                                 # linteau : briques debout
            abox(bl, (xw - 0.115 + k * 0.0775, 7.975, h1 + 0.205), (0.068, 0.034, 0.22), mi=rr.randrange(3))
        abox(bc, (xw + 0.55, 7.965, h1 + 0.215), (0.12, 0.05, 0.26), mi=0)                  # clef
        for sx in (xw - 0.06, xw + 1.16):
            abox(bc, (sx, 7.88, h0 - 0.18), (0.06, 0.16, 0.1), rot=(0.0, 0, 0), mi=0)       # consoles sous l'appui
        abox(bg, (xw + 0.55, 7.915, (h0 + h1) / 2 + 0.01), (0.07, 0.04, 0.014))             # loquet
        abox(bg, (xw + 0.55, 7.92, h0 + 0.03), (0.2, 0.03, 0.03))                           # poignee de levage
    for j2 in range(2):
        for et2 in range(2):
            ov = bpy.data.objects.get("RT_Maison_%d_F%d%d_Vitre" % (i, j2, et2))
            if ov is not None and ov.data.materials and ov.data.materials[0] == vitre_on:
                xw2 = (x0 + 0.65, x0 + w - 1.75)[j2]; hh2 = ((0.95, 1.95), (2.05, 2.92))[et2]
                interieur(i, j2, et2, xw2, hh2[0], hh2[1])
    mk("RT_Maison_%d_Petits_Bois" % i, bw, pierre); mk("RT_Maison_%d_Linteaux" % i, bl, BRIQ_M[i % len(BRIQ_M)]); mk("RT_Maison_%d_Consoles" % i, bc, [BANDEAU]); mk("RT_Maison_%d_Loquets" % i, bg, chrome)
    # --- imposte en demi-cercle au-dessus de la porte, chambranle, plinthe, marches, grille d'aeration
    fan = [(xd + 0.5 + 0.38 * math.cos(math.pi * k / 12), 2.17 + 0.17 * math.sin(math.pi * k / 12)) for k in range(13)]
    prism_xz("RT_Maison_%d_Imposte" % i, fan, 7.925, 7.945, vitre_on)
    for k in range(1, 6):
        a = math.pi * k / 6
        box("RT_Maison_%d_Imposte_Rayon_%d" % (i, k), xd + 0.5 + 0.17 * math.cos(a) - 0.005, xd + 0.5 + 0.17 * math.cos(a) + 0.005, 7.915, 7.95, 2.17, 2.17 + 0.17 * math.sin(a) * 1.0 + 0.001, pierre)
    box("RT_Maison_%d_Chambranle_G" % i, xd - 0.03, xd + 0.03, 7.90, 7.93, 0.0, 2.15, pierre, b=0.003)
    box("RT_Maison_%d_Chambranle_D" % i, xd + 0.97, xd + 1.03, 7.90, 7.93, 0.0, 2.15, pierre, b=0.003)
    for k in range(3):
        box("RT_Maison_%d_Marche_%d" % (i, k), xd - 0.35 + k * 0.08, xd + 1.35 - k * 0.08, 7.40 + k * 0.12 - 0.04, 7.62 + k * 0.12, -0.06, 0.04 + k * 0.03, pierre, b=0.006) if False else None
    cyl("RT_Maison_%d_Numero_Tige" % i, xd + 0.5, 7.9, 1.86, 1.87, 0.001, laiton, b=0) if False else None
    for k in range(3):                                                                      # corbeaux de la cheminee
        c0 = x0 + w * 0.72
        box("RT_Maison_%d_Cheminee_Corbeau_%d" % (i, k), c0 - 0.03 - 0.025 * k, c0 + 0.53 + 0.025 * k, 9.27 - 0.025 * k, 9.83 + 0.025 * k, 5.28 + 0.06 * k, 5.34 + 0.06 * k, BANDEAU)

for i, (x0, w, ci) in enumerate([(X0 - 2.0, 6.2, 0), (X0 + 4.4, 6.0, 1), (X0 + 10.6, 6.4, 2), (X0 + 17.2, 6.2, 3), (X0 + 23.6, 6.0, 0), (X0 + 29.9, 6.2, 1), (X0 + 36.3, 6.4, 3)]):
    maison(i, x0, w, ci)
    maison_pro(i, x0, w, ci)
# toits lointains (silhouettes), nuages, etoiles, Venus
for i in range(15):
    x = X0 - 6 + i * 3.9 + rnd.uniform(-0.6, 0.6)
    w = rnd.uniform(3.2, 4.4); hh = rnd.uniform(3.4, 5.2)
    box("RT_Lointain_%d_Corps" % i, x, x + w, 17.0, 19.5, -0.06, hh, silh_l)
    prism_yz("RT_Lointain_%d_Toit" % i, [(16.6, hh), (18.25, hh + 1.9), (19.9, hh)], x - 0.2, x + w + 0.2, silh_l)
    box("RT_Lointain_%d_Cheminee" % i, x + w * 0.7, x + w * 0.7 + 0.35, 17.8, 18.2, hh + 0.8, hh + 2.6, silh_l)
    for j in range(2):
        if rnd.random() < 0.55:
            box("RT_Lointain_%d_Fen_%d" % (i, j), x + 0.6 + j * 1.5, x + 1.1 + j * 1.5, 16.95, 17.0, 1.6, 2.2, vitre_on)
bn = bmesh.new()
for k in range(9):
    cx, cz = X0 - 6 + k * 3.8 + rnd.uniform(-0.5, 0.5), rnd.uniform(7.0, 13.0)
    for j in range(6):
        vs = bmesh.ops.create_uvsphere(bn, u_segments=20, v_segments=12, radius=1.0)["verts"]
        bmesh.ops.scale(bn, vec=(rnd.uniform(0.9, 1.6), 0.12, rnd.uniform(0.25, 0.5)), verts=vs)
        bmesh.ops.translate(bn, vec=(cx + (j - 2.5) * 0.7, 24.5 - 0.01 * j, F + cz + rnd.uniform(-0.12, 0.12)), verts=vs)
mk("RT_Nuages", bn, nuage, smooth=True)
box("RT_Ciel", X0 - 70, X1 + 70, 26.0, 26.05, -1.0, 34.0, ciel)
bme = bmesh.new()
for k in range(160):
    sx_, sz_ = rnd.uniform(X0 - 40, X1 + 40), F + rnd.uniform(9.5, 30)
    rr_ = rnd.uniform(0.07, 0.17); ang_ = rnd.uniform(0, 1.57)
    for ln_, w_, a2 in ((rr_, rr_ * 0.16, ang_), (rr_ * 0.62, rr_ * 0.12, ang_ + 0.785)):                   # etoile scintillante : deux losanges croises
        c_, s_ = math.cos(a2), math.sin(a2)
        pts_ = [(ln_ * c_, ln_ * s_), (-w_ * s_, w_ * c_), (-ln_ * c_, -ln_ * s_), (w_ * s_, -w_ * c_)]
        bme.faces.new([bme.verts.new((sx_ + px_, 25.8, sz_ + pz_)) for px_, pz_ in pts_])
        pts2_ = [(-ln_ * s_, ln_ * c_), (-w_ * c_, -w_ * s_), (ln_ * s_, -ln_ * c_), (w_ * c_, w_ * s_)]
        bme.faces.new([bme.verts.new((sx_ + px_, 25.8, sz_ + pz_)) for px_, pz_ in pts2_])
mk("RT_Etoiles", bme, etoile)
bv = bmesh.new()                                                                           # Venus : petite etoile a quatre branches
abox(bv, (X1 - 6, 25.7, 7.8), (0.30, 0.04, 0.30), rot=(0, 0.785, 0)); abox(bv, (X1 - 6, 25.7, 7.8), (0.9, 0.04, 0.06)); abox(bv, (X1 - 6, 25.7, 7.8), (0.06, 0.04, 0.9))
mk("RT_Venus", bv, venus)

# ================================================================== MOBILIER : lampadaires, abribus, panneaux, poteaux, arbres, bacs, voiture
use("MOB")
def lampadaire(n, x, y=5.35):
    cyl("RT_Lampadaire_%d_Pied" % n, x, y, 0.14, 0.55, 0.10, encre, r2=0.065, seg=8, b=0.004)
    cyl("RT_Lampadaire_%d_Mat" % n, x, y, 0.55, 4.25, 0.05, encre, r2=0.035, seg=8)
    box("RT_Lampadaire_%d_Bras" % n, x - 0.03, x + 0.03, y - 0.80, y + 0.03, 4.2, 4.27, encre, b=0.01)
    box("RT_Lampadaire_%d_Coiffe" % n, x - 0.2, x + 0.2, y - 1.0, y - 0.6, 4.12, 4.22, encre, b=0.02)
    box("RT_Lampadaire_%d_Lanterne" % n, x - 0.15, x + 0.15, y - 0.95, y - 0.65, 4.0, 4.12, lampe, b=0.01)
    box("RT_Lampadaire_%d_Collier" % n, x - 0.07, x + 0.07, y - 0.07, y + 0.07, 1.7, 1.78, encre, b=0.01)
LAMPES = (79.0, 87.4, 96.4)
for n, x in enumerate(LAMPES):
    lampadaire(n, x)

def bac(n, x, y, mi):
    c = BACS[mi]
    parts = [box("RT_Bac_%d_Cuve" % n, x - 0.28, x + 0.28, y - 0.34, y + 0.34, 0.12, 1.0, c, b=0.04),
             box("RT_Bac_%d_Couvercle" % n, x - 0.31, x + 0.31, y - 0.37, y + 0.40, 1.0, 1.07, c, b=0.025),
             box("RT_Bac_%d_Poignee" % n, x - 0.24, x + 0.24, y - 0.40, y - 0.36, 0.94, 0.99, c, b=0.012),
             box("RT_Bac_%d_Plaque" % n, x - 0.14, x + 0.14, y - 0.345, y - 0.34, 0.55, 0.80, blanc_p)]
    for s in (-1, 1):
        parts.append(roue("RT_Bac_%d_Roue_%d" % (n, s), x + s * 0.27, y + 0.30, 0.10, 0.10, 0.06, pneu, seg=14))
    return parts
bac(0, 80.3, 5.15, 0); bac(1, 80.95, 5.15, 1); bac(2, 82.3, 5.2, 2); bac(4, 89.8, 5.15, 3); bac(5, 90.45, 5.2, 0)
tb = bac(6, 94.3, 3.0, 1)
tilt(tb, (94.3, 3.0, 0.12), (0, math.radians(82), 0))

def voiture(x0, y0, y1):
    prism_xz("RT_Voiture_Carrosserie", [(x0, 0.20), (x0 + 3.5, 0.20), (x0 + 3.6, 0.58), (x0 + 3.2, 0.78), (x0 + 3.05, 0.80), (x0 + 2.35, 1.30), (x0 + 1.05, 1.30), (x0 + 0.45, 0.85), (x0 + 0.05, 0.72)], y0, y1, rose, b=0.1)
    prism_xz("RT_Voiture_Vitres", [(x0 + 1.12, 0.86), (x0 + 2.30, 0.86), (x0 + 2.12, 1.24), (x0 + 1.22, 1.24)], y0 - 0.01, y1 + 0.01, verre_v)
    bm = bmesh.new()
    for s, yy in ((0, y0 - 0.015), (1, y1 + 0.015)):
        abox(bm, (x0 + 1.72, yy, 0.78), (0.012, 0.012, 0.50) if False else (0.012, 0.014, 0.46))               # montant de porte
        abox(bm, (x0 + 2.55, yy, 0.62), (0.012, 0.014, 0.7), rot=(0, -0.3, 0))
        abox(bm, (x0 + 1.55, yy, 0.78), (0.16, 0.025, 0.03))                                                  # poignees
        abox(bm, (x0 + 2.45, yy, 0.78), (0.16, 0.025, 0.03))
        abox(bm, (x0 + 2.58, yy + (-0.1 if s == 0 else 0.1), 0.92), (0.12, 0.10, 0.07))                       # retros
    abox(bm, (x0 - 0.03, (y0 + y1) / 2, 0.30), (0.10, y1 - y0 + 0.06, 0.16))                                    # pare-chocs
    abox(bm, (x0 + 3.57, (y0 + y1) / 2, 0.30), (0.10, y1 - y0 + 0.06, 0.16))
    abox(bm, (x0 - 0.045, (y0 + y1) / 2, 0.40), (0.02, 0.4, 0.12))                                              # plaque
    mk("RT_Voiture_Details", bm, chrome)
    for nm, xw in (("Av", x0 + 2.75), ("Ar", x0 + 0.78)):
        for s, yy in ((0, y0), (1, y1)):
            roue("RT_Voiture_Roue_%s_%d" % (nm, s), xw, yy, 0.30, 0.30, 0.22, pneu)
            sgn = -1 if s == 0 else 1
            bm = bmesh.new()
            for j in range(5):
                a = j * 2 * math.pi / 5
                abox(bm, (xw + 0.085 * math.cos(a), yy + sgn * 0.118, 0.30 + 0.085 * math.sin(a)), (0.15, 0.012, 0.035), rot=(0, -a, 0))
            abox(bm, (xw, yy + sgn * 0.12, 0.30), (0.07, 0.014, 0.07), rot=(0, 0.785, 0))
            mk("RT_Voiture_Enjoliveur_%s_%d" % (nm, s), bm, chrome)
    for s in (0, 1):
        box("RT_Voiture_Phare_%d" % s, x0 + 3.56, x0 + 3.62, (y0 + y1) / 2 + (s - 0.5) * 1.0 - 0.14, (y0 + y1) / 2 + (s - 0.5) * 1.0 + 0.14, 0.50, 0.62, phare, b=0.01)
        box("RT_Voiture_Feu_%d" % s, x0 - 0.04, x0 + 0.02, (y0 + y1) / 2 + (s - 0.5) * 1.1 - 0.14, (y0 + y1) / 2 + (s - 0.5) * 1.1 + 0.14, 0.56, 0.66, feu, b=0.01)

def loft(name, st, m, n=24):
    """Carrosserie par sections : st = [(x, yc, demi-largeur, bas, haut, puissance)] ; chaque section est un carre arrondi."""
    bm = bmesh.new(); rings = []
    for (x, yc, hw, zb, zt, pw) in st:
        zc, hh = (zb + zt) / 2, (zt - zb) / 2
        ring = []
        for k in range(n):
            a = 2 * math.pi * k / n; c_, s_ = math.cos(a), math.sin(a)
            ring.append(bm.verts.new((x, yc + hw * math.copysign(abs(c_) ** (2 / pw), c_), F + zc + hh * math.copysign(abs(s_) ** (2 / pw), s_))))
        rings.append(ring)
    for r_ in range(len(rings) - 1):
        for k in range(n):
            bm.faces.new((rings[r_][k], rings[r_][(k + 1) % n], rings[r_ + 1][(k + 1) % n], rings[r_ + 1][k]))
    bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return mk(name, bm, m, smooth=True)

def disque_x(name, x, y, z, r, w, m, seg=20):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg, radius1=r, radius2=r, depth=w)
    bmesh.ops.rotate(bm, cent=(0, 0, 0), matrix=Matrix.Rotation(math.pi / 2, 3, "Y"), verts=bm.verts)
    bmesh.ops.translate(bm, vec=(x, y, F + z), verts=bm.verts)
    return mk(name, bm, m, smooth=True)

def voiture2(x0, y0, y1):
    yc = (y0 + y1) / 2
    S = lambda dx, hw, zb, zt, pw: (x0 + dx, yc, hw, zb, zt, pw)
    loft("RT_Voiture_Caisse", [S(0.0, 0.46, 0.26, 0.60, 3), S(0.06, 0.54, 0.24, 0.66, 3.4), S(0.35, 0.61, 0.23, 0.72, 4), S(0.9, 0.63, 0.22, 0.76, 4.5),
                               S(1.8, 0.63, 0.22, 0.77, 4.5), S(2.7, 0.63, 0.22, 0.77, 4.5), S(3.2, 0.61, 0.23, 0.76, 4), S(3.5, 0.55, 0.24, 0.70, 3.4), S(3.6, 0.46, 0.26, 0.62, 3)], rose)
    loft("RT_Voiture_Habitacle", [S(1.00, 0.49, 0.72, 0.80, 3.2), S(1.12, 0.53, 0.72, 0.97, 3.4), S(1.5, 0.545, 0.72, 1.20, 3.6), S(2.0, 0.545, 0.72, 1.225, 3.6),
                                  S(2.4, 0.54, 0.72, 1.18, 3.6), S(2.72, 0.52, 0.72, 1.00, 3.4), S(2.98, 0.49, 0.72, 0.84, 3.2)], verre_v)
    loft("RT_Voiture_Toit", [S(1.30, 0.50, 1.205, 1.245, 4), S(1.55, 0.575, 1.232, 1.292, 4), S(2.2, 0.575, 1.236, 1.296, 4), S(2.55, 0.52, 1.16, 1.23, 4)], rose_toit)
    for sg in (-1, 1):                                                                       # montants A, B, C, lignes de portes, poignees, retros
        for nm, xa, xb, za, zb2 in (("A", 1.0, 1.36, 0.78, 1.24), ("B", 1.82, 1.84, 0.78, 1.26), ("C", 2.96, 2.52, 0.80, 1.20)):
            hwa = 0.50 + (0.05 if xa > 1.0 else 0.0) if nm == "A" else 0.545
            tube("RT_Voiture_Montant_%s_%d" % (nm, sg), [(x0 + xa, yc + sg * hwa, za), (x0 + xb, yc + sg * (hwa + 0.02), zb2)], 0.022, rose)
        for xs_ in (1.32, 1.84, 2.52):
            tube("RT_Voiture_Joint_Porte_%d_%d" % (int(xs_ * 10), sg), [(x0 + xs_, yc + sg * 0.634, 0.30), (x0 + xs_ + 0.02, yc + sg * 0.636, 0.74)], 0.004, encre)
        tube("RT_Voiture_Joint_Bas_%d" % sg, [(x0 + 1.32, yc + sg * 0.634, 0.30), (x0 + 2.52, yc + sg * 0.634, 0.30)], 0.004, encre)
        tube("RT_Voiture_Jonc_%d" % sg, [(x0 + 0.25, yc + sg * 0.63, 0.50), (x0 + 3.35, yc + sg * 0.63, 0.50)], 0.012, chrome)
        for xs_ in (1.52, 2.16):
            box("RT_Voiture_Poignee_%d_%d" % (int(xs_ * 10), sg), x0 + xs_, x0 + xs_ + 0.15, yc + sg * 0.632, yc + sg * 0.66, 0.66, 0.69, chrome, b=0.006)
        box("RT_Voiture_Retro_Bras_%d" % sg, x0 + 1.12, x0 + 1.22, yc + sg * 0.5, yc + sg * 0.70, 0.86, 0.90, rose, b=0.01)
        box("RT_Voiture_Retro_%d" % sg, x0 + 1.08, x0 + 1.22, yc + sg * 0.68, yc + sg * 0.74, 0.84, 1.00, rose, b=0.02)
        box("RT_Voiture_Retro_Glace_%d" % sg, x0 + 1.09, x0 + 1.20, yc + sg * (0.735 if sg > 0 else 0.745) - 0.003 if False else yc + sg * 0.7399, yc + sg * 0.7405, 0.85, 0.99, chrome)
        for xs_, nm in ((0.78, "Ar"), (2.75, "Av")):                                         # passages de roue sombres (alignes sur les roues)
            roue("RT_Voiture_Arche_%s_%d" % (nm, sg), x0 + xs_, yc + sg * 0.60, 0.31, 0.32, 0.05, encre, seg=24)
    for nm, xw in (("Av", 2.75), ("Ar", 0.78)):                                              # roues : pneu, jante a branches, ecrous, disque de frein
        for s_, yy in ((0, y0), (1, y1)):
            roue("RT_Voiture_Roue_%s_%d" % (nm, s_), x0 + xw, yy, 0.30, 0.30, 0.22, pneu)
            sgn = -1 if s_ == 0 else 1
            roue("RT_Voiture_Jante_%s_%d" % (nm, s_), x0 + xw, yy + sgn * 0.105, 0.30, 0.20, 0.02, chrome, seg=24)
            bm = bmesh.new()
            for j in range(5):
                a = j * 2 * math.pi / 5
                abox(bm, (x0 + xw + 0.085 * math.cos(a), yy + sgn * 0.118, 0.30 + 0.085 * math.sin(a)), (0.15, 0.012, 0.035), rot=(0, -a, 0))
                abox(bm, (x0 + xw + 0.15 * math.cos(a + 0.6), yy + sgn * 0.12, 0.30 + 0.15 * math.sin(a + 0.6)), (0.022, 0.012, 0.022))
            abox(bm, (x0 + xw, yy + sgn * 0.125, 0.30), (0.07, 0.014, 0.07), rot=(0, 0.785, 0))
            mk("RT_Voiture_Enjoliveur_%s_%d" % (nm, s_), bm, chrome)
    for sg in (-1, 1):                                                                       # phares ronds, chromes, clignotants, feux
        disque_x("RT_Voiture_Phare_Bague_%d" % sg, x0 + 3.57, yc + sg * 0.38, 0.52, 0.115, 0.05, chrome, 20)
        disque_x("RT_Voiture_Phare_Optique_%d" % sg, x0 + 3.60, yc + sg * 0.38, 0.52, 0.095, 0.04, phare, 20)
        box("RT_Voiture_Clignotant_%d" % sg, x0 + 3.54, x0 + 3.60, yc + sg * 0.50 - 0.05, yc + sg * 0.50 + 0.05, 0.40, 0.46, cone_o, b=0.006)
        box("RT_Voiture_Feu_%d" % sg, x0 - 0.04, x0 + 0.02, yc + sg * 0.42 - 0.11, yc + sg * 0.42 + 0.11, 0.54, 0.66, feu, b=0.01)
        box("RT_Voiture_Feu_Recul_%d" % sg, x0 - 0.035, x0 + 0.015, yc + sg * 0.42 - 0.11, yc + sg * 0.42 - 0.02 if sg < 0 else yc + sg * 0.42 + 0.11, 0.48, 0.52, blanc_p)
    box("RT_Voiture_Pare_Chocs_Av", x0 + 3.52, x0 + 3.66, yc - 0.60, yc + 0.60, 0.22, 0.36, chrome, b=0.03)
    box("RT_Voiture_Pare_Chocs_Ar", x0 - 0.06, x0 + 0.08, yc - 0.60, yc + 0.60, 0.22, 0.36, chrome, b=0.03)
    box("RT_Voiture_Calandre", x0 + 3.58, x0 + 3.62, yc - 0.20, yc + 0.20, 0.40, 0.56, encre, b=0.01)
    for k in range(4):
        box("RT_Voiture_Calandre_Barre_%d" % k, x0 + 3.615, x0 + 3.635, yc - 0.19, yc + 0.19, 0.42 + k * 0.04, 0.44 + k * 0.04, chrome, b=0.003)
    box("RT_Voiture_Plaque_Av", x0 + 3.66, x0 + 3.675, yc - 0.2, yc + 0.2, 0.26, 0.34, blanc_p)
    box("RT_Voiture_Plaque_Ar", x0 - 0.075, x0 - 0.06, yc - 0.2, yc + 0.2, 0.46, 0.54, blanc_p)
    for k in range(4):
        box("RT_Voiture_Plaque_Signe_%d" % k, x0 - 0.082, x0 - 0.075, yc - 0.15 + k * 0.08, yc - 0.10 + k * 0.08, 0.48, 0.52, encre)
    tube("RT_Voiture_Capot_Ligne", [(x0 + 3.05, yc - 0.55, 0.755), (x0 + 3.30, yc - 0.30, 0.745), (x0 + 3.30, yc + 0.30, 0.745), (x0 + 3.05, yc + 0.55, 0.755)], 0.004, encre)
    tube("RT_Voiture_Coffre_Ligne", [(x0 + 0.40, yc - 0.55, 0.74), (x0 + 0.34, yc, 0.745), (x0 + 0.40, yc + 0.55, 0.74)], 0.004, encre)
    tube("RT_Voiture_Echappement", [(x0 + 0.1, yc + 0.35, 0.22), (x0 - 0.12, yc + 0.35, 0.20)], 0.03, chrome)
    tube("RT_Voiture_Antenne", [(x0 + 0.5, yc + 0.5, 0.78), (x0 + 0.42, yc + 0.5, 1.45)], 0.004, encre)
    for sg in (-1, 1):
        tube("RT_Voiture_Essuie_%d" % sg, [(x0 + 1.04, yc + sg * 0.05, 0.84), (x0 + 1.16, yc + sg * 0.45, 0.96)], 0.005, encre)
    siege = mat("RT_Voiture_Siege", (0.35, 0.10, 0.07), 0.6)
    for sg in (-1, 1):                                                                       # interieur visible par les vitres : sieges, volant, tableau de bord
        box("RT_Voiture_Siege_Av_%d" % sg, x0 + 1.62, x0 + 1.92, yc + sg * 0.42 - 0.17, yc + sg * 0.42 + 0.17, 0.46, 0.60, siege, b=0.03)
        box("RT_Voiture_Dossier_Av_%d" % sg, x0 + 1.86, x0 + 1.96, yc + sg * 0.42 - 0.16, yc + sg * 0.42 + 0.16, 0.56, 1.08, siege, b=0.03)
        box("RT_Voiture_Appuitete_%d" % sg, x0 + 1.86, x0 + 1.95, yc + sg * 0.42 - 0.07, yc + sg * 0.42 + 0.07, 1.02, 1.18, siege, b=0.03)
    box("RT_Voiture_Banquette", x0 + 2.05, x0 + 2.35, yc - 0.48, yc + 0.48, 0.46, 0.60, siege, b=0.03)
    box("RT_Voiture_Dossier_Ar", x0 + 2.30, x0 + 2.40, yc - 0.48, yc + 0.48, 0.56, 1.0, siege, b=0.03)
    box("RT_Voiture_Tableau_Bord", x0 + 1.22, x0 + 1.42, yc - 0.5, yc + 0.5, 0.74, 0.90, encre, b=0.02)
    for k in range(14):
        a = k * 2 * math.pi / 14
        box("RT_Voiture_Volant_%d" % k, x0 + 1.40, x0 + 1.43, yc - 0.42 + 0.1 * math.cos(a) - 0.008, yc - 0.42 + 0.1 * math.cos(a) + 0.008, 0.98 + 0.1 * math.sin(a) - 0.008, 0.98 + 0.1 * math.sin(a) + 0.008, encre)
    box("RT_Voiture_Plancher", x0 + 1.0, x0 + 2.98, yc - 0.55, yc + 0.55, 0.30, 0.46, encre)
    sphere("RT_Voiture_Sapin", x0 + 1.18, yc, 1.05, (0.015, 0.015, 0.05), VOLETS[0], seg=6)
voiture2(89.4, 3.15, 4.4)
box("RT_Voiture_Soubassement", 89.4 + 0.10, 89.4 + 3.50, 3.15 + 0.14, 4.4 - 0.14, 0.05, 0.36, encre, b=0.02)      # plancher plein : on ne voit plus la roue de l'autre cote a travers


# abribus avec affiche lumineuse (clin d'oeil a l'ecran « Sors avant l'aube »)
XS0, XS1, YS0, YS1 = 92.9, 95.7, 4.75, 6.15
for k, (x, y) in enumerate([(XS0, YS0), (XS1, YS0), (XS0, YS1), (XS1, YS1)]):
    box("RT_Abribus_Poteau_%d" % k, x - 0.04, x + 0.04, y - 0.04, y + 0.04, 0.14, 2.45, encre, b=0.01)
box("RT_Abribus_Toit", XS0 - 0.15, XS1 + 0.15, YS0 - 0.2, YS1 + 0.15, 2.45, 2.55, SARCELLE_R if "SARCELLE_R" in globals() else VOLETS[0], b=0.03)
box("RT_Abribus_Verre_Fond", XS0, XS1, YS1 - 0.03, YS1, 0.5, 2.40, verre_abri)
box("RT_Abribus_Verre_Cote", XS1 - 0.03, XS1, YS0, YS1, 0.5, 2.40, verre_abri)
box("RT_Abribus_Banc", XS0 + 0.2, XS1 - 1.05, YS1 - 0.55, YS1 - 0.15, 0.50, 0.55, bois_banc, b=0.01)
for k in (XS0 + 0.3, XS1 - 1.2):
    box("RT_Abribus_Banc_Pied_%d" % int(k * 10), k, k + 0.05, YS1 - 0.50, YS1 - 0.20, 0.14, 0.50, encre)
box("RT_Abribus_Affiche_Caisson", XS1 - 1.0, XS1 - 0.04, YS1 - 0.14, YS1 - 0.03, 0.75, 2.2, encre, b=0.01)
box("RT_Abribus_Affiche", XS1 - 0.96, XS1 - 0.08, YS1 - 0.155, YS1 - 0.14, 0.80, 2.15, affiche)
ax_, az_ = XS1 - 0.52, 1.30
yA = YS1 - 0.162
fan = [(ax_ + 0.34 * math.cos(math.pi * k / 14), az_ + 0.34 * math.sin(math.pi * k / 14)) for k in range(15)]
prism_xz("RT_Abribus_Soleil", [(ax_ - 0.34, az_)] + fan[::-1][::-1] + [(ax_ + 0.34, az_)], yA - 0.004, yA, VOLETS[3])
for k in range(9):                                                              # rayons
    a_ = math.pi * (k + 0.5) / 9
    rb = bpy.data.objects
    bm = bmesh.new(); abox(bm, (ax_ + 0.5 * math.cos(a_), yA - 0.002, az_ + 0.5 * math.sin(a_)), (0.14, 0.004, 0.025), rot=(0, -a_, 0))
    mk("RT_Abribus_Rayon_%d" % k, bm, VOLETS[3])
bm = bmesh.new()                                                                # cle papillon rouge (le symbole du jeu)
abox(bm, (ax_, yA - 0.002, 0.98), (0.04, 0.004, 0.36))
abox(bm, (ax_ + 0.03, yA - 0.002, 0.82), (0.06, 0.004, 0.025)); abox(bm, (ax_ + 0.03, yA - 0.002, 0.77), (0.04, 0.004, 0.025))
for sg_ in (-1, 1):
    abox(bm, (ax_ + sg_ * 0.10, yA - 0.002, 1.20), (0.15, 0.004, 0.10), rot=(0, sg_ * 0.5, 0))
    abox(bm, (ax_ + sg_ * 0.13, yA - 0.002, 1.12), (0.12, 0.004, 0.08), rot=(0, -sg_ * 0.4, 0))
mk("RT_Abribus_Cle", bm, rouge_t)
box("RT_Abribus_Panneau", XS0 + 0.05, XS0 + 0.55, YS0 + 0.02, YS0 + 0.06, 2.0, 2.4, panneau_bleu, b=0.008)
prism_xz("RT_Abribus_Bus_Pictogramme", [(XS0 + 0.12, 2.08), (XS0 + 0.48, 2.08), (XS0 + 0.48, 2.28), (XS0 + 0.44, 2.33), (XS0 + 0.16, 2.33), (XS0 + 0.12, 2.28)], YS0 + 0.0, YS0 + 0.02, blanc_p, b=0.004)
for k in range(3):
    prism_xz("RT_Abribus_Bus_Vitre_%d" % k, [(XS0 + 0.15 + k * 0.1, 2.20), (XS0 + 0.23 + k * 0.1, 2.20), (XS0 + 0.23 + k * 0.1, 2.28), (XS0 + 0.15 + k * 0.1, 2.28)], YS0 - 0.003, YS0 + 0.0, panneau_bleu)
for k, xx in enumerate((XS0 + 0.2, XS0 + 0.4)):
    roue("RT_Abribus_Bus_Roue_%d" % k, xx, YS0 - 0.005, 2.08, 0.035, 0.012, encre, seg=10)
# panneau de nom de rue
cyl("RT_Panneau_Rue_Mat", 88.4, 6.45, 0.14, 3.0, 0.035, encre, seg=8)
box("RT_Panneau_Rue", 87.65, 89.15, 6.40, 6.45, 2.75, 3.1, panneau_bleu, b=0.012)
for sg_, xx in ((1, 88.05), (-1, 88.75)):                                      # deux fleches de direction (plus de nom de rue)
    prism_xz("RT_Panneau_Rue_Fleche_%d" % sg_, [(xx - sg_ * 0.2, 2.90), (xx + sg_ * 0.02, 2.90), (xx + sg_ * 0.02, 2.84), (xx + sg_ * 0.2, 2.93), (xx + sg_ * 0.02, 3.02), (xx + sg_ * 0.02, 2.96), (xx - sg_ * 0.2, 2.96)], 6.385, 6.40, blanc_p)
# poteaux electriques et cables
def poteau(n, x, y=6.3, h=7.0):
    cyl("RT_Poteau_%d" % n, x, y, 0.14, h, 0.10, bois_poteau, r2=0.075, seg=10, b=0)
    box("RT_Poteau_%d_Traverse" % n, x - 0.9, x + 0.9, y - 0.05, y + 0.05, h - 0.5, h - 0.4, bois_poteau, b=0.01)
    for k in (-0.8, 0.0, 0.8):
        cyl("RT_Poteau_%d_Isolant_%d" % (n, int(k * 10)), x + k, y, h - 0.4, h - 0.27, 0.035, encre, r2=0.02, seg=8, b=0)
    box("RT_Poteau_%d_Boitier" % n, x + 0.1, x + 0.4, y - 0.22, y - 0.10, 3.5, 4.2, zinc, b=0.01)
POTS = (83.6, 99.0)
for n, x in enumerate(POTS):
    poteau(n, x)
for k in (-0.8, 0.0, 0.8):
    pts = [(74.0, 6.3, 6.35), (79.0, 6.3, 6.15), (83.6 + k, 6.3, 6.62), (91.0, 6.3, 6.15), (99.0 + k, 6.3, 6.62), (103.0, 6.3, 6.4)]
    pts[2] = (83.6 + k, 6.3, 6.62); pts[4] = (99.0 + k, 6.3, 6.62)
    tube("RT_Cable_%d" % int(k * 10), pts, 0.011, encre, order=4)

# arbres d'alignement (feuillage facette comme le reste de la DA)
def arbre(n, x, y=6.0):
    cyl("RT_Arbre_%d_Tronc" % n, x, y, 0.14, 3.0, 0.20, ecorce, r2=0.11, seg=9, b=0)
    cyl("RT_Arbre_%d_Grille" % n, x, y, 0.14, 0.17, 0.42, encre, seg=8, b=0)
    for k, (dx, dz) in enumerate([(-0.5, 2.3), (0.55, 2.5)]):
        box("RT_Arbre_%d_Branche_%d" % (n, k), x + min(0, dx), x + max(0, dx) + 0.06, y - 0.05, y + 0.05, dz - 0.35, dz - 0.25, ecorce, b=0.01)
    rs = random.Random(n)
    bl = bmesh.new()
    top = Vector((x, y, 2.9))
    nl = 0
    def gerbe(pt, dirv, nb, ls):
        """Gerbe de feuilles libres au bout d'un rameau : elles partent dans tous les sens, retombent un peu, jamais en boule."""
        for i in range(nb):
            dd = (dirv + Vector((rs.uniform(-0.9, 0.9), rs.uniform(-0.9, 0.9), rs.uniform(-0.5, 0.8)))).normalized()
            bm_leaf(bl, pt + Vector((0, 0, F)) + dd * rs.uniform(0.0, 0.18), dd, ls * rs.uniform(0.7, 1.4), ls * 0.55, droop=0.35, cup=0.25, n=4, mi=rs.randrange(2))
    nlimb = 6
    for k in range(nlimb):                                                                       # charpente : grosses branches qui partent en eventail, fourchent deux fois
        a0 = 2 * math.pi * k / nlimb + rs.uniform(-0.3, 0.3)
        dirl = Vector((math.cos(a0) * 0.75, math.sin(a0) * 0.5, 0.65 + rs.uniform(-0.1, 0.25))).normalized()
        p1 = top + dirl * rs.uniform(0.7, 1.0)
        tube("RT_Arbre_%d_Maitresse_%d" % (n, k), [(top.x, top.y, top.z - 0.15), (top.x + (p1.x - top.x) * 0.5, top.y + (p1.y - top.y) * 0.5, top.z + (p1.z - top.z) * 0.5 - 0.05), tuple(p1)], 0.05, ecorce)
        for j in range(3):                                                                       # 2e fourche
            d2 = (dirl + Vector((rs.uniform(-0.8, 0.8), rs.uniform(-0.8, 0.8), rs.uniform(-0.2, 0.6)))).normalized()
            p2 = p1 + d2 * rs.uniform(0.5, 0.85)
            tube("RT_Arbre_%d_Fourche_%d_%d" % (n, k, j), [tuple(p1), tuple(p1 + (p2 - p1) * 0.5 + Vector((0, 0, 0.04))), tuple(p2)], 0.026, ecorce)
            for m_ in range(3):                                                                  # rameaux terminaux + gerbes
                d3 = (d2 + Vector((rs.uniform(-0.9, 0.9), rs.uniform(-0.9, 0.9), rs.uniform(-0.3, 0.6)))).normalized()
                p3 = p2 + d3 * rs.uniform(0.25, 0.5)
                tube("RT_Arbre_%d_Rameau_%d_%d_%d" % (n, k, j, m_), [tuple(p2), tuple(p3)], 0.012, ecorce, order=2)
                gerbe(p3, d3, 34, 0.26)
                gerbe(p2 + (p3 - p2) * 0.5, d3, 14, 0.22)
            gerbe(p2, d2, 10, 0.22)
    mk("RT_Arbre_%d_Feuilles" % n, bl, plume[:2], smooth=True)
    cl = [(x, y, 3.2)]
    for k in range(7):                                                                          # empattement des racines
        a = k * 2 * math.pi / 7 + n
        tube("RT_Arbre_%d_Racine_%d" % (n, k), [(x + 0.08 * math.cos(a), y + 0.08 * math.sin(a), 0.5), (x + 0.30 * math.cos(a), y + 0.30 * math.sin(a), 0.16)], 0.035, ecorce, order=2)
arbre(0, 76.6); arbre(1, 98.4)

laiton = mat("RT_Laiton", hx("#D9A53A"), 0.25, metal=1.0)

def lampadaire_orne(n, x, y=5.35):
    for k in range(12):                                                                       # cannelures du pied
        a = k * math.pi / 6
        tube("RT_Lampadaire_%d_Cannelure_%d" % (n, k), [(x + 0.092 * math.cos(a), y + 0.092 * math.sin(a), 0.2), (x + 0.065 * math.cos(a), y + 0.065 * math.sin(a), 0.58)], 0.007, encre, order=2)
    for z_, r_ in ((0.14, 0.115), (0.58, 0.085), (1.05, 0.062), (2.4, 0.052), (3.9, 0.046)):  # bagues moulurees
        cyl("RT_Lampadaire_%d_Bague_%d" % (n, int(z_ * 100)), x, y, z_, z_ + 0.05, r_, encre, r2=r_ * 0.9, seg=14, b=0)
    for k in range(4):                                                                        # platine et boulons
        a = k * math.pi / 2 + 0.78
        cyl("RT_Lampadaire_%d_Boulon_%d" % (n, k), x + 0.12 * math.cos(a), y + 0.12 * math.sin(a), 0.14, 0.17, 0.014, chrome, seg=6, b=0)
    box("RT_Lampadaire_%d_Trappe" % n, x - 0.03, x + 0.03, y - 0.075, y - 0.05, 0.35, 0.55, chrome, b=0.004)
    cyl("RT_Lampadaire_%d_Chapeau" % n, x, y - 0.8, 4.22, 4.42, 0.24, encre, r2=0.03, seg=6, b=0)
    sphere("RT_Lampadaire_%d_Fleuron" % n, x, y - 0.8, 4.46, (0.035, 0.035, 0.05), laiton, seg=10)
    for sx in (-1, 1):
        for sy in (-1, 1):
            tube("RT_Lampadaire_%d_Meneau_%d_%d" % (n, sx, sy), [(x + sx * 0.15, y - 0.8 + sy * 0.15, 4.0), (x + sx * 0.15, y - 0.8 + sy * 0.15, 4.13)], 0.01, encre, order=2)
    tube("RT_Lampadaire_%d_Console" % n, [(x, y, 3.65), (x, y - 0.2, 3.9), (x, y - 0.55, 4.05), (x, y - 0.8, 4.1)], 0.016, encre)
    tube("RT_Lampadaire_%d_Volute" % n, [(x, y - 0.02, 3.95), (x, y - 0.22, 3.72), (x, y - 0.4, 3.78), (x, y - 0.38, 3.92), (x, y - 0.28, 3.9)], 0.011, encre)
    tube("RT_Lampadaire_%d_Barre_Echelle" % n, [(x - 0.2, y, 3.55), (x + 0.2, y, 3.55)], 0.012, encre, order=2)
    box("RT_Lampadaire_%d_Reflecteur" % n, x - 0.14, x + 0.14, y - 0.94, y - 0.66, 3.97, 4.0, chrome, b=0.005)
for n_, x_ in enumerate(LAMPES):
    lampadaire_orne(n_, x_)

# boite aux lettres, borne d'incendie, poubelle publique
box("RT_Boite_Lettres_Pied", 97.4, 97.5, 5.5, 5.6, 0.14, 1.2, encre)
box("RT_Boite_Lettres", 97.2, 97.7, 5.38, 5.72, 1.2, 1.5, VOLETS[3], b=0.04)
box("RT_Boite_Lettres_Fente", 97.3, 97.6, 5.375, 5.38, 1.38, 1.40, encre)
cyl("RT_Borne_Incendie", 85.4, 5.35, 0.14, 0.75, 0.11, VOLETS[1], r2=0.09, seg=8)
box("RT_Borne_Incendie_Tete", 85.28, 85.52, 5.23, 5.47, 0.75, 0.86, VOLETS[1], b=0.02)
box("RT_Borne_Incendie_Bouche", 85.33, 85.47, 5.17, 5.23, 0.45, 0.58, chrome, b=0.01)

# ------------------------------------------------------------------ plantes grimpantes, treillis fleuri, pots sur le trottoir, tricycle, brume
for i, x in enumerate((X0 + 2.2, X0 + 8.4, X0 + 14.0, X0 + 20.6)):
    lierre("RT_Lierre_Muret_%d" % i, x, 6.58, 0.14, 1.12, dx=0.1, fl=1)
treillis("RT_Treillis_Maison_1", X0 + 6.9, X0 + 8.1, 0.5, 2.9, 7.93)
lierre("RT_Treillis_Maison_1_Fleurs", X0 + 7.5, 7.91, 0.5, 2.9, dx=0.1, fl=3, dens=1.6)
for k, (x, y) in enumerate([(85.9, 6.35), (86.35, 6.45), (86.8, 6.35), (98.8, 6.2)]):
    pot("RT_Pot_Trottoir_%d" % k, x, y, 0.16 + 0.03 * (k % 2), 0.32, h=0.14, fl=5)
def tricycle(x, y, rz=0.0):
    bm = bmesh.new(); bs = bmesh.new()
    abox(bm, (x + 0.0, y, 0.30), (0.30, 0.05, 0.03), rot=(0, -0.25, 0))                       # cadre
    abox(bm, (x - 0.17, y, 0.37), (0.12, 0.05, 0.03))
    abox(bm, (x + 0.13, y, 0.36), (0.03, 0.04, 0.22), rot=(0, 0.2, 0))                         # fourche
    abox(bm, (x + 0.16, y, 0.47), (0.04, 0.26, 0.03))                                           # guidon
    abox(bs, (x - 0.19, y, 0.44), (0.14, 0.09, 0.04))                                           # selle
    mk("RT_Tricycle_Cadre", bm, VOLETS[1]); mk("RT_Tricycle_Selle", bs, encre)
    roue("RT_Tricycle_Roue_Av", x + 0.15, y, 0.18, 0.15, 0.03, pneu, seg=18)
    for s_ in (-1, 1):
        roue("RT_Tricycle_Roue_Ar_%d" % s_, x - 0.20, y + s_ * 0.12, 0.10, 0.10, 0.03, pneu, seg=16)
tricycle(91.6, 5.55)
box("RT_Brume_Volume", X0 - 8, X1 + 8, -9.0, 20.0, -0.05, 9.0, trou)
_bv = bpy.data.objects["RT_Brume_Volume"]
_mv = bpy.data.materials.new("RT_Brume_Matiere"); _mv.use_nodes = True
_nt = _mv.node_tree
for n_ in list(_nt.nodes):
    if n_.type != "OUTPUT_MATERIAL": _nt.nodes.remove(n_)
_vs = _nt.nodes.new("ShaderNodeVolumeScatter"); _vs.inputs["Density"].default_value = 0.012
_vs.inputs["Color"].default_value = (0.75, 0.62, 0.95, 1); _vs.inputs["Anisotropy"].default_value = 0.35
_out = next(n_ for n_ in _nt.nodes if n_.type == "OUTPUT_MATERIAL")
_nt.links.new(_vs.outputs["Volume"], _out.inputs["Volume"])
_bv.data.materials.clear(); _bv.data.materials.append(_mv); _bv.display_type = "WIRE"; _bv.visible_shadow = False

# ------------------------------------------------------------------ DETAILS DE VIE : on est mardi, jour du ramassage
use("MOB")
sac_n = mat("RT_Sac_Collecte_Noir", (0.02, 0.018, 0.03), 0.18, coat=1.0)
sac_j = mat("RT_Sac_Collecte_Jaune", hx("#E9B22A"), 0.2, coat=1.0)
poil = mat_pattern("RT_Chat_Poil", "noise", (0.05, 0.04, 0.04), (0.16, 0.12, 0.09), 60.0, 0.8, bump=0.3)
oeil_c = mat("RT_Chat_Oeil", (1, 0.85, 0.2), 0.2, emit=(1, 0.8, 0.1), strength=8)
pig_m = mat("RT_Pigeon", (0.16, 0.17, 0.22), 0.6)
pig_c = mat("RT_Pigeon_Cou", (0.10, 0.30, 0.28), 0.35, coat=0.5)
bec_m = mat("RT_Bec", hx("#F2702B"), 0.5)
nain_r = mat("RT_Nain_Bonnet", hx("#C8302F"), 0.4, coat=0.5)
nain_b = mat("RT_Nain_Barbe", hx("#F2EFE6"), 0.7)
nain_v = mat("RT_Nain_Veste", hx("#1FA7A8"), 0.45)
peau_m = mat("RT_Peau", hx("#E8A36B"), 0.6)
trace_m = mat("RT_Traces_Pneus", (0.003, 0.003, 0.005), 0.9, alpha=0.55)
huile_m = mat("RT_Huile", (0.01, 0.008, 0.02), 0.04, metal=0.4, coat=1.0)
chewing_m = mat("RT_Chewing", (0.40, 0.30, 0.33), 0.6)
megot_m = mat("RT_Megot", hx("#F2EFE6"), 0.7)
megot_b = mat("RT_Megot_Bout", hx("#F2702B"), 0.6)
fumee_m = mat("RT_Fumee", (0.40, 0.28, 0.50), 1.0, alpha=0.28)
panneau_s = mat("RT_Panneau_Solaire", (0.01, 0.03, 0.10), 0.12, coat=1.0)
cadre_s = mat("RT_Cadre_Solaire", (0.30, 0.31, 0.35), 0.35, metal=0.8)
rouge_cad = mat("RT_Cadenas_Rouge", hx("#C8302F"), 0.3, coat=0.7)
flyers = [mat("RT_Tract_%d" % i, c, 0.6, emit=c, strength=0.12) for i, c in enumerate([hx("#E9B22A"), hx("#1FA7A8"), hx("#F2578A"), hx("#F2702B")])]
rocher = mat_pattern("RT_Rocher", "noise", (0.06, 0.06, 0.07), (0.16, 0.15, 0.17), 20.0, 0.9, bump=0.5)

def blob(name, x, y, h, s, m, sub=2, jit=0.07, seed=0):
    r_ = random.Random(seed)
    bm = bmesh.new()
    vs = bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.0)["verts"]
    bmesh.ops.scale(bm, vec=s, verts=vs)
    for v in vs:
        v.co *= 1 + r_.uniform(-jit, jit)
    bmesh.ops.translate(bm, vec=(x, y, F + h), verts=vs)
    return mk(name, bm, m, smooth=True)

def sac_collecte(n, x, y, mt, k=1.0, h0=0.14):
    blob("RT_SacCol_%d" % n, x, y, h0 + 0.20 * k, (0.24 * k, 0.20 * k, 0.21 * k), mt, sub=3, jit=0.025, seed=n)
    bm = bmesh.new()
    abox(bm, (x, y, h0 + 0.43 * k), (0.07 * k, 0.07 * k, 0.07 * k), rot=(0.3, 0.2, 0.6))
    abox(bm, (x - 0.06 * k, y, h0 + 0.46 * k), (0.12 * k, 0.012, 0.05 * k), rot=(0, 0.6, 0))
    abox(bm, (x + 0.06 * k, y, h0 + 0.47 * k), (0.12 * k, 0.012, 0.05 * k), rot=(0, -0.7, 0))
    mk("RT_SacCol_Noeud_%d" % n, bm, mt)

def banc(x0, x1, y, h0=0.14):
    for k in range(5):
        box("RT_Banc_Assise_%d_%d" % (int(x0), k), x0, x1, y - 0.22 + k * 0.09, y - 0.15 + k * 0.09, h0 + 0.42, h0 + 0.45, bois_banc, b=0.006)
    for k in range(3):
        box("RT_Banc_Dos_%d_%d" % (int(x0), k), x0, x1, y + 0.23, y + 0.25, h0 + 0.55 + k * 0.12, h0 + 0.63 + k * 0.12, bois_banc, b=0.006)
    for xx in (x0 + 0.1, x1 - 0.12):
        box("RT_Banc_Pied_%d_%d" % (int(x0), int(xx * 10)), xx, xx + 0.04, y - 0.22, y + 0.25, h0, h0 + 0.42, encre, b=0.008)
        box("RT_Banc_Accoudoir_%d_%d" % (int(x0), int(xx * 10)), xx, xx + 0.04, y - 0.22, y + 0.02, h0 + 0.62, h0 + 0.66, encre, b=0.008)
        box("RT_Banc_Montant_%d_%d" % (int(x0), int(xx * 10)), xx, xx + 0.04, y + 0.21, y + 0.25, h0 + 0.42, h0 + 0.92, encre, b=0.008)

def velo(x, y, h0=0.14):
    def cercle(cx, cz, r, n=18):
        return [(cx + r * math.cos(2 * math.pi * i / n), y, cz + r * math.sin(2 * math.pi * i / n)) for i in range(n)]
    objs = []
    for nm, cx in (("Ar", x - 0.52), ("Av", x + 0.52)):
        objs.append(tube("RT_Velo_Pneu_%s" % nm, cercle(cx, h0 + 0.34, 0.34), 0.016, pneu, cyclic=True, order=2))
        objs.append(tube("RT_Velo_Jante_%s" % nm, cercle(cx, h0 + 0.34, 0.30), 0.006, chrome, cyclic=True, order=2))
        for k in range(6):
            a = k * math.pi / 3
            objs.append(tube("RT_Velo_Rayon_%s_%d" % (nm, k), [(cx - 0.30 * math.cos(a), y, h0 + 0.34 - 0.30 * math.sin(a)), (cx + 0.30 * math.cos(a), y, h0 + 0.34 + 0.30 * math.sin(a))], 0.0025, chrome, order=2))
        objs.append(tube("RT_Velo_Moyeu_%s" % nm, [(cx, y - 0.025, h0 + 0.34), (cx, y + 0.025, h0 + 0.34)], 0.014, chrome, order=2))
    A, B, BB, S, H = (x - 0.52, h0 + 0.34), (x + 0.52, h0 + 0.34), (x, h0 + 0.30), (x - 0.12, h0 + 0.78), (x + 0.40, h0 + 0.72)
    cadre = [VOLETS[1]]
    objs += [tube("RT_Velo_Cadre_1", [(A[0], y, A[1]), (BB[0], y, BB[1]), (S[0], y, S[1]), (A[0], y, A[1])], 0.014, VOLETS[1], order=2),
             tube("RT_Velo_Cadre_2", [(S[0], y, S[1]), (H[0], y, H[1]), (BB[0], y, BB[1])], 0.016, VOLETS[1], order=2),
             tube("RT_Velo_Fourche", [(H[0] + 0.04, y, H[1] + 0.06), (B[0], y, B[1])], 0.014, chrome, order=2),
             tube("RT_Velo_Guidon", [(H[0] + 0.04, y - 0.22, H[1] + 0.10), (H[0] + 0.04, y, H[1] + 0.10), (H[0] + 0.04, y + 0.22, H[1] + 0.10)], 0.012, encre, order=2),
             tube("RT_Velo_Tige_Selle", [(S[0], y, S[1]), (S[0] - 0.01, y, S[1] + 0.10)], 0.012, chrome, order=2)]
    bm = bmesh.new()
    abox(bm, (S[0] - 0.03, y, S[1] + 0.11), (0.20, 0.07, 0.04))
    abox(bm, (BB[0], y, BB[1] - 0.03), (0.16, 0.08, 0.015))
    mk("RT_Velo_Selle_Pedalier", bm, encre)
    objs.append(tube("RT_Velo_Antivol", [(A[0] + 0.02, y + 0.02, A[1] + 0.34), (S[0] - 0.3, y + 0.3, h0 + 0.5), (x - 0.7, y + 0.35, h0 + 0.2)], 0.012, rouge_cad, order=3))
    return objs

def chat3d(x, y, z):
    sphere("RT_Chat3D_Corps", x, y, z + 0.11, (0.09, 0.12, 0.11), poil, seg=14)
    sphere("RT_Chat3D_Tete", x, y - 0.075, z + 0.235, (0.065, 0.06, 0.055), poil, seg=14)
    for s_ in (-1, 1):
        cyl("RT_Chat3D_Oreille_%d" % s_, x + s_ * 0.042, y - 0.07, z + 0.27, z + 0.325, 0.026, poil, r2=0.0, seg=3, b=0)
        sphere("RT_Chat3D_Oeil_%d" % s_, x + s_ * 0.027, y - 0.125, z + 0.245, (0.014, 0.008, 0.016), oeil_c, seg=8)
        box("RT_Chat3D_Patte_%d" % s_, x + s_ * 0.045 - 0.018, x + s_ * 0.045 + 0.018, y - 0.11, y - 0.07, z, z + 0.14, poil, b=0.008)
    tube("RT_Chat3D_Queue", [(x + 0.08, y + 0.08, z + 0.03), (x + 0.20, y + 0.04, z + 0.02), (x + 0.28, y - 0.06, z + 0.07), (x + 0.30, y - 0.12, z + 0.16)], 0.018, poil)

def pigeon(n, x, y, z, d=1):
    sphere("RT_Pigeon_%d_Corps" % n, x, y, z + 0.05, (0.075, 0.045, 0.045), pig_m, seg=10)
    sphere("RT_Pigeon_%d_Cou" % n, x + d * 0.055, y, z + 0.085, (0.035, 0.035, 0.04), pig_c, seg=8)
    sphere("RT_Pigeon_%d_Tete" % n, x + d * 0.085, y, z + 0.115, (0.026, 0.024, 0.026), pig_m, seg=8)
    box("RT_Pigeon_%d_Bec" % n, x + d * 0.105 - 0.01 if d > 0 else x - 0.125, x + d * 0.105 + 0.02 if d > 0 else x - 0.095, y - 0.006, y + 0.006, z + 0.108, z + 0.118, bec_m)
    box("RT_Pigeon_%d_Queue" % n, min(x - d * 0.07, x - d * 0.14), max(x - d * 0.07, x - d * 0.14), y - 0.025, y + 0.025, z + 0.035, z + 0.05, pig_m, b=0.004)
    for s_ in (-1, 1):
        sphere("RT_Pigeon_%d_Aile_%d" % (n, s_), x - d * 0.01, y + s_ * 0.04, z + 0.055, (0.06, 0.01, 0.032), pig_c if s_ > 0 else pig_m, seg=8)
        cyl("RT_Pigeon_%d_Patte_%d" % (n, s_), x, y + s_ * 0.02, z, z + 0.03, 0.004, bec_m, seg=5, b=0)

def nain(n, x, y, h0):
    cyl("RT_Nain_%d_Corps" % n, x, y, h0, h0 + 0.13, 0.055, nain_v, r2=0.04, seg=10, b=0)
    sphere("RT_Nain_%d_Tete" % n, x, y - 0.01, h0 + 0.16, (0.037, 0.037, 0.04), peau_m, seg=10)
    cyl("RT_Nain_%d_Barbe" % n, x, y - 0.03, h0 + 0.075, h0 + 0.17, 0.034, nain_b, r2=0.01, seg=8, b=0)
    cyl("RT_Nain_%d_Bonnet" % n, x, y - 0.008, h0 + 0.185, h0 + 0.33, 0.042, nain_r, r2=0.0, seg=8, b=0)
    sphere("RT_Nain_%d_Nez" % n, x, y - 0.045, h0 + 0.165, (0.012, 0.012, 0.012), peau_m, seg=6)
    for s_ in (-1, 1):
        sphere("RT_Nain_%d_Bras_%d" % (n, s_), x + s_ * 0.06, y - 0.02, h0 + 0.09, (0.018, 0.018, 0.04), nain_v, seg=6)
    box("RT_Nain_%d_Pelle" % n, x + 0.072, x + 0.078, y - 0.04, y - 0.036, h0 + 0.0, h0 + 0.20, bois_banc)

def flat(name, pts, h, m, dx=0.0, dy=0.0):
    bm = bmesh.new()
    vs = [bm.verts.new((x + dx, y + dy, F + h)) for x, y in pts]
    bm.faces.new(vs)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return mk(name, bm, m)

# --- sacs de collecte devant les maisons, banc, velo, chat, nains
kraft_a = mat("RT_Carton_Trottoir_A", hx("#B98A52"), 0.75)
kraft_b = mat("RT_Carton_Trottoir_B", hx("#9A6B38"), 0.8)
ruban_t = mat("RT_Carton_Ruban", hx("#D8C79A"), 0.3, coat=0.6)
def cartons_trottoir(n, x, y, mt, k):
    """Cartons de demenagement empiles sur le trottoir (a la place des sacs-poubelle)."""
    rr = random.Random(n * 7 + 3)
    z = 0.0
    for lv in range(1 + (n % 3 != 0)):
        w, d, h = 0.52 * k * rr.uniform(0.9, 1.1), 0.40 * k * rr.uniform(0.9, 1.1), 0.34 * k * rr.uniform(0.9, 1.05)
        m_ = kraft_a if (n + lv) % 2 else kraft_b
        box("RT_Carton_Trottoir_%d_%d" % (n, lv), x - w / 2, x + w / 2, y - d / 2, y + d / 2, 0.14 + z - 0.14, z + h, m_, b=0.01)
        box("RT_Carton_Trottoir_Ruban_%d_%d" % (n, lv), x - 0.03, x + 0.03, y - d / 2 - 0.002, y + d / 2 + 0.002, z + h - 0.004, z + h + 0.003, ruban_t)
        z += h
for n, (x, y, mt, k) in enumerate([(77.9, 5.25, sac_n, 1.0), (78.45, 5.35, sac_j, 0.85), (77.75, 5.75, sac_n, 0.8),
                                   (84.2, 5.2, sac_n, 1.05), (84.8, 5.3, sac_n, 0.8),
                                   (87.0, 5.55, sac_j, 0.9), (97.9, 5.1, sac_n, 1.0), (98.45, 5.2, sac_j, 0.85), (98.0, 5.6, sac_n, 0.75)]):
    cartons_trottoir(n, x, y, mt, k)
bm = bmesh.new()                                                               # cartons a plat contre les bacs
abox(bm, (80.9, 5.62, 0.16), (0.55, 0.40, 0.025), rot=(0, 0, 0.3)); abox(bm, (82.9, 5.55, 0.16), (0.5, 0.36, 0.02), rot=(0, 0, -0.2))
abox(bm, (90.0, 5.62, 0.16), (0.5, 0.38, 0.02), rot=(0, 0, 0.5))
mk("RT_Cartons_Plats", bm, CREPIS[3])
banc(76.4, 77.9, 5.6)
tilt(velo(83.3, 6.15), (83.3, 6.15, 0.14), (0.14, 0, 0))
chat3d(82.2, 6.83, 0.86)
nain(0, 81.7, 7.55, 0.12); nain(1, 96.9, 7.55, 0.12)
pot("RT_Pot_Muret_Chat", 86.9, 6.83, 0.12, 0.24, h=0.86, fl=6)
for n, (x, y, z, d) in enumerate([(81.3, 9.62, 5.08, 1), (81.9, 9.62, 5.08, -1), (90.5, 9.62, 5.08, 1), (101.0, 9.62, 5.08, -1), (84.1, 6.3, 6.62, 1), (83.1, 6.3, 6.62, -1),
                                  (79.0, 4.3, 4.22, 1), (97.0, 4.3, 4.22, -1), (87.5, 4.3, 4.22, 1)]):
    pigeon(n, x, y, z, d)

# --- details des portes et facades
for i, (x0, w) in enumerate([(X0 - 2.0, 6.2), (X0 + 4.4, 6.0), (X0 + 10.6, 6.4), (X0 + 17.2, 6.2), (X0 + 23.6, 6.0), (X0 + 29.9, 6.2), (X0 + 36.3, 6.4)]):
    xd = x0 + w * 0.5 - 0.5
    sphere("RT_Porte_%d_Heurtoir" % i, xd + 0.5, 7.885, 1.58, (0.035, 0.02, 0.035), laiton, seg=10)
    roue("RT_Porte_%d_Heurtoir_Anneau" % i, xd + 0.5, 7.875, 1.50, 0.03, 0.006, laiton, seg=14)
    box("RT_Porte_%d_Fente_Lettres" % i, xd + 0.28, xd + 0.72, 7.895, 7.925, 0.92, 0.97, laiton, b=0.004)
    box("RT_Porte_%d_Sonnette" % i, xd + 1.40, xd + 1.50, 7.95, 8.0, 1.0, 1.14, chrome, b=0.006)
    sphere("RT_Porte_%d_Sonnette_Bouton" % i, xd + 1.45, 7.945, 1.07, (0.014, 0.01, 0.014), lampe, seg=8)
    sphere("RT_Porte_%d_Judas" % i, xd + 0.5, 7.9, 1.75, (0.012, 0.008, 0.012), laiton, seg=8)
    box("RT_Maison_%d_Compteur" % i, x0 + 0.5, x0 + 0.95, 7.94, 8.0, 0.42, 0.78, zinc, b=0.008)
    box("RT_Maison_%d_Compteur_Cadran" % i, x0 + 0.58, x0 + 0.87, 7.935, 7.945, 0.55, 0.70, encre)
    box("RT_Maison_%d_Compteur_Chiffres" % i, x0 + 0.62, x0 + 0.83, 7.93, 7.936, 0.60, 0.65, blanc_p)
    box("RT_Maison_%d_Aeration" % i, x0 + w - 1.0, x0 + w - 0.55, 7.95, 8.0, 0.18, 0.34, encre, b=0.004)
    for k in range(4):
        box("RT_Maison_%d_Aeration_Lame_%d" % (i, k), x0 + w - 0.98, x0 + w - 0.57, 7.94, 7.96, 0.20 + k * 0.035, 0.215 + k * 0.035, zinc)
    for k in range(3):                                                                    # colliers de la descente
        box("RT_Maison_%d_Collier_%d" % (i, k), x0 + w + 0.10, x0 + w + 0.20, 7.60, 7.72, 0.5 + k * 1.0, 0.55 + k * 1.0, zinc, b=0.003)
    if i in (1, 3):                                                                       # parabole
        xs_ = x0 + w - 0.45
        tube("RT_Maison_%d_Parabole_Bras" % i, [(xs_, 7.99, 2.55), (xs_, 7.62, 2.72)], 0.012, zinc)
        roue("RT_Maison_%d_Parabole" % i, xs_, 7.60, 2.72, 0.22, 0.03, blanc_p, seg=20)
        tube("RT_Maison_%d_Parabole_Tete" % i, [(xs_, 7.60, 2.72), (xs_ + 0.06, 7.36, 2.80)], 0.008, encre)
    cyl("RT_Maison_%d_Fumee_Base" % i, x0 + w * 0.72 + 0.25, 9.55, 5.62, 5.64, 0.001, fumee_m, b=0) if False else None
    if i in (1, 3):                                                                       # fumee de cheminee
        for k in range(5):
            blob("RT_Maison_%d_Fumee_%d" % (i, k), x0 + w * 0.72 + 0.25 + 0.12 * k * k * 0.5, 9.55, 6.1 + 0.42 * k, (0.12 + 0.04 * k, 0.12 + 0.04 * k, 0.11 + 0.03 * k), fumee_m, sub=1, jit=0.1, seed=i * 9 + k)
ang_t = math.atan2(1.95, 2.25)
def sur_toit(name, cx, ym, sx, sy, m, lift=0.05):
    t = (ym - 7.55) / 2.25
    return [cx, ym - lift * math.sin(ang_t), 3.0 + 1.95 * t + lift * math.cos(ang_t)]
x0_, w_ = X0 + 17.2, 6.2                                                                  # panneaux solaires, maison 3
for gx in range(3):
    for gy in range(2):
        c_ = sur_toit("s", x0_ + 1.1 + gx * 1.35, 8.35 + gy * 0.72, 0, 0, 0)
        bm = bmesh.new(); abox(bm, (c_[0], c_[1], c_[2]), (1.28, 0.66, 0.035), rot=(ang_t, 0, 0)); mk("RT_Solaire_%d_%d" % (gx, gy), bm, panneau_s)
        bm = bmesh.new()
        for k in range(1, 4):
            abox(bm, (c_[0] - 0.64 + k * 0.32, c_[1] - 0.003, c_[2] + 0.02), (0.008, 0.64, 0.004), rot=(ang_t, 0, 0))
        for k in range(1, 3):
            off = (k - 1.5) * 0.22
            abox(bm, (c_[0], c_[1] + off * math.cos(ang_t) - 0.003, c_[2] + off * math.sin(ang_t) + 0.02), (1.26, 0.008, 0.004), rot=(ang_t, 0, 0))
        mk("RT_Solaire_Cellules_%d_%d" % (gx, gy), bm, cadre_s)
x1_ = X0 + 4.4                                                                            # velux sur la maison 1
c_ = sur_toit("v", x1_ + 1.3, 8.6, 0, 0, 0, 0.03)
bm = bmesh.new(); abox(bm, (c_[0], c_[1], c_[2]), (0.80, 0.80, 0.05), rot=(ang_t, 0, 0)); mk("RT_Velux_Cadre", bm, zinc)
bm = bmesh.new(); abox(bm, (c_[0], c_[1] - 0.01, c_[2] + 0.03), (0.66, 0.66, 0.02), rot=(ang_t, 0, 0)); mk("RT_Velux_Verre", bm, vitre_on)

# --- jardinieres suspendues aux lampadaires, tracts, herbes et fleurs du premier plan
for n, x in enumerate((87.4, 96.4)):
    box("RT_Suspension_Bras_%d" % n, x, x + 0.44, 5.32, 5.38, 3.45, 3.49, encre, b=0.006)
    lathe("RT_Suspension_Panier_%d" % n, [(0, 0), (0.10, 0), (0.17, 0.09), (0.18, 0.12), (0, 0.12)], x + 0.40, 5.35, 3.0, encre, seg=14)
    feuillage("RT_Suspension_Plantes_%d" % n, [(x + 0.40, 5.35, 3.14)], 28, 0.15, 0.16, plume[:2], fl=9, fl_r=0.03)
    for k in range(3):
        a = k * 2 * math.pi / 3
        tube("RT_Suspension_Chaine_%d_%d" % (n, k), [(x + 0.40, 5.35, 3.45), (x + 0.40 + 0.16 * math.cos(a), 5.35 + 0.16 * math.sin(a), 3.12)], 0.003, chrome, order=2)
for n, (x, y, z, wd, ht) in enumerate([(79.0, 5.285, 1.55, 0.2, 0.26), (87.4, 5.285, 1.2, 0.18, 0.24), (96.4, 5.285, 1.5, 0.2, 0.28),
                                       (77.8, 6.595, 0.5, 0.2, 0.3), (85.8, 6.595, 0.62, 0.18, 0.26), (93.8, 6.595, 0.45, 0.2, 0.3), (83.6, 6.22, 1.7, 0.22, 0.3)]):
    c_ = flyers[n % 4]
    box("RT_Tract_%d" % n, x - wd / 2, x + wd / 2, y - 0.004, y, z, z + ht, c_, b=0.002)
    cyl("RT_Tract_Pastille_%d" % n, x, y, z + ht * 0.55, z + ht * 0.55 + 0.001, 0.0, c_, seg=3, b=0) if False else None
    bm = bmesh.new()
    abox(bm, (x, y - 0.006, z + ht * 0.6), (wd * 0.5, 0.004, wd * 0.5), rot=(0, 0.785, 0)); abox(bm, (x, y - 0.006, z + ht * 0.2), (wd * 0.7, 0.004, 0.03))
    mk("RT_Tract_Motif_%d" % n, bm, blanc_p)
use("AV")
herbes("RT_Avant_Herbes_Hautes", [(rnd.uniform(X0 - 2, X1 + 3), rnd.uniform(-6.5, -3.0), 0.04) for k in range(420)], 0.12, 0.36)
touffe("RT_Avant_Fleurs_Sauvages", [(rnd.uniform(X0, X1), rnd.uniform(-6.0, -3.2), 0.0) for k in range(60)], 9, 0.30, plume[:2], fl=2, fl_r=0.03)
for k in range(7):
    caillou("RT_Avant_Rocher_%d" % k, rnd.uniform(X0, X1), rnd.uniform(-5.5, -3.2), 0.0, rnd.uniform(0.25, 0.5), rnd.uniform(0.2, 0.35), rnd.uniform(0.16, 0.3), k, rocher)

# --- marquage et traces sur la chaussee, taches, chewing-gums, megots
use("ARCHI")
x = X0 + 0.4
while x < X1:
    if not (85.9 < x < 89.2):
        box("RT_Axe_Tiret_%d" % int(x * 10), x, x + 1.1, 2.12, 2.18, 0.0, 0.005, peinture_blanche)
    x += 2.2
for k, (xa, ya) in enumerate([(92.6, 0.95), (79.2, 3.55)]):
    flat("RT_Fleche_Sol_%d" % k, [(0, -0.08), (1.1, -0.08), (1.1, -0.22), (1.8, 0), (1.1, 0.22), (1.1, 0.08), (0, 0.08)], 0.006, peinture_blanche, xa, ya)
for k, (xa, ya, ln) in enumerate([(79.8, 1.45, 5.5), (79.8, 1.78, 5.5), (92.0, 2.7, 4.0), (92.0, 3.02, 4.0)]):
    box("RT_Trace_Pneu_%d" % k, xa, xa + ln, ya, ya + 0.12, 0.0, 0.003, trace_m)
for k, (x, y, rx, ry) in enumerate([(81.0, 1.9, 0.30, 0.2), (90.4, 1.0, 0.24, 0.16), (95.2, 2.6, 0.34, 0.22), (87.5, 3.8, 0.2, 0.14), (78.4, 2.3, 0.26, 0.18)]):
    f = cyl("RT_Huile_%d" % k, 0, 0, 0.0, 0.003, 0.5, huile_m, seg=18, b=0)
    f.location, f.scale = (x, y, 0), (rx, ry, 1)
bm = bmesh.new(); bm2 = bmesh.new(); bm3 = bmesh.new()
for k in range(70):
    x, y = rnd.uniform(X0, X1), rnd.choice([rnd.uniform(Y_R1 + 0.2, 6.5), rnd.uniform(-2.4, Y_R0 - 0.2)])
    abox(bm, (x, y, 0.145), (0.035, 0.035, 0.006), rot=(0, 0, rnd.uniform(0, 3)))
for k in range(34):
    x, y = rnd.uniform(X0, X1), rnd.choice([rnd.uniform(Y_R1 + 0.2, 6.5), rnd.uniform(0.0, 4.4)])
    h_ = 0.148 if y > Y_R1 else 0.01
    rz = rnd.uniform(0, 3)
    abox(bm2, (x, y, h_), (0.05, 0.008, 0.008), rot=(0, 0, rz)); abox(bm3, (x + 0.03 * math.cos(rz), y + 0.03 * math.sin(rz), h_), (0.012, 0.009, 0.009), rot=(0, 0, rz))
mk("RT_Chewing_Gums", bm, chewing_m); mk("RT_Megots", bm2, megot_m); mk("RT_Megots_Bouts", bm3, megot_b)
# bosses du ralentisseur : un dos d'ane peint (decor, 5 cm : le jouet passe dessus)
box("RT_Ralentisseur", 81.2, 82.2, Y_R0, Y_R1, 0.0, 0.05, bitume, b=0.02)
for k in range(8):
    box("RT_Ralentisseur_Bande_%d" % k, 81.2 + k * 0.125, 81.2 + k * 0.125 + 0.0625, Y_R0, Y_R1, 0.0, 0.052, peinture_blanche) if k % 2 == 0 else None


# ------------------------------------------------------------------ mobilier urbain : details fins
use("MOB")
cone_lum = mat("RT_Faisceau_Lampadaire", (1.0, 0.75, 0.4), 1.0, alpha=0.035, emit=(1.0, 0.65, 0.25), strength=0.5)
horloge = mat("RT_Cadran_Clocher", (1.0, 0.9, 0.7), 0.4, emit=(1.0, 0.8, 0.5), strength=8.0)
led_ab = mat("RT_LED_Abribus", (0.8, 0.9, 1.0), 0.3, emit=(0.8, 0.9, 1.0), strength=10.0)
for n_, (xb, yb) in enumerate([(80.3, 5.15), (80.95, 5.15), (82.3, 5.2), (89.8, 5.15), (90.45, 5.2)]):                 # bacs roulants
    for k in range(5):
        box("RT_Bac_%d_Nervure_%d" % (n_, k), xb - 0.22 + k * 0.11, xb - 0.20 + k * 0.11, yb - 0.352, yb - 0.338, 0.22, 0.92, encre if False else BACS[n_ % 4], b=0.004)
    for sx in (-1, 1):
        cyl("RT_Bac_%d_Charniere_%d" % (n_, sx), xb + sx * 0.18, yb + 0.39, 0.99, 1.04, 0.022, encre, seg=8, b=0)
        roue("RT_Bac_%d_Moyeu_%d" % (n_, sx), xb + sx * 0.27, yb + 0.30, 0.10, 0.04, 0.075, chrome, seg=10)
    tube("RT_Bac_%d_Poignee_Arriere" % n_, [(xb - 0.2, yb + 0.37, 0.80), (xb - 0.2, yb + 0.47, 0.84), (xb + 0.2, yb + 0.47, 0.84), (xb + 0.2, yb + 0.37, 0.80)], 0.014, BACS[n_ % 4], order=2)
    box("RT_Bac_%d_Etiquette" % n_, xb - 0.07, xb + 0.07, yb - 0.347, yb - 0.343, 0.84, 0.92, blanc_p)
    prism_xz("RT_Bac_%d_Picto_Tri" % n_, [(xb - 0.05, 0.85), (xb + 0.05, 0.85), (xb, 0.915)], yb - 0.351, yb - 0.347, VERT_PIC if "VERT_PIC" in globals() else encre)
    box("RT_Bac_%d_Crasse" % n_, xb - 0.27, xb + 0.27, yb - 0.347, yb - 0.343, 0.12, 0.26, trace_m)
# abribus : cadres de vitrage, gouttiere, bandeau lumineux, poubelle fixee, horaires
for k in range(3):
    xx = XS0 + (XS1 - XS0) * k / 2
    box("RT_Abribus_Montant_Verre_%d" % k, xx - 0.015, xx + 0.015, YS1 - 0.045, YS1, 0.5, 2.4, chrome, b=0.003)
box("RT_Abribus_Traverse_Haute", XS0, XS1, YS1 - 0.045, YS1, 2.36, 2.40, chrome, b=0.003)
box("RT_Abribus_Traverse_Basse", XS0, XS1, YS1 - 0.045, YS1, 0.48, 0.53, chrome, b=0.003)
box("RT_Abribus_Gouttiere", XS0 - 0.15, XS1 + 0.15, YS0 - 0.24, YS0 - 0.16, 2.43, 2.48, zinc, b=0.006)
box("RT_Abribus_Led", XS0 + 0.1, XS1 - 0.1, YS1 - 0.35, YS1 - 0.3, 2.40, 2.44, led_ab, b=0.004)
cyl("RT_Abribus_Corbeille", XS0 + 0.1, YS1 - 0.2, 0.14, 0.86, 0.16, VOLETS[0], r2=0.19, seg=12, b=0.01)
box("RT_Abribus_Corbeille_Anneau", XS0 - 0.1, XS0 + 0.3, YS1 - 0.4, YS1 - 0.0, 0.84, 0.88, encre) if False else None
for k in range(4):
    box("RT_Abribus_Horaires_%d" % k, XS0 + 0.08 + 0.09 * k, XS0 + 0.15 + 0.09 * k, YS0 + 0.06, YS0 + 0.065, 1.7, 1.9, blanc_p)
# poteaux electriques : echelons, transformateur, isolateurs a cloches
for n_, xp in enumerate(POTS):
    for k in range(9):
        tube("RT_Poteau_%d_Echelon_%d" % (n_, k), [(xp - 0.09, 6.3, 1.2 + 0.4 * k), (xp - 0.17, 6.3, 1.2 + 0.4 * k)], 0.012, chrome, order=2)
    if n_ == 0:
        cyl("RT_Poteau_Transfo", xp - 0.45, 6.15, 5.2, 5.9, 0.23, zinc, seg=14, b=0.004)
        cyl("RT_Poteau_Transfo_Toit", xp - 0.45, 6.15, 5.9, 5.98, 0.25, zinc, r2=0.18, seg=14, b=0)
        for k in range(3):
            cyl("RT_Poteau_Transfo_Isol_%d" % k, xp - 0.62 + 0.17 * k, 6.15, 5.98, 6.16, 0.03, encre, r2=0.015, seg=6, b=0)
        for k in range(5):
            box("RT_Poteau_Transfo_Ailette_%d" % k, xp - 0.69, xp - 0.21, 5.92 - 0.0, 5.94, 5.28 + k * 0.13, 5.30 + k * 0.13, zinc) if False else None
    for k in (-0.8, 0.0, 0.8):
        for c_ in range(3):
            cyl("RT_Poteau_%d_Cloche_%d_%d" % (n_, int(k * 10), c_), xp + k, 6.3, 6.63 + c_ * 0.04, 6.67 + c_ * 0.04, 0.05 - 0.008 * c_, encre, seg=8, b=0) if False else None
# borne d'incendie : chainette, bouchons, ecrous
for k in range(3):
    cyl("RT_Borne_Bouchon_%d" % k, 85.4 + (k - 1) * 0.12, 5.35, 0.5 + 0.12 * (k == 1), 0.56 + 0.12 * (k == 1), 0.035, chrome, seg=8, b=0.003)
tube("RT_Borne_Chainette", [(85.28, 5.3, 0.68), (85.2, 5.28, 0.55), (85.3, 5.25, 0.5)], 0.006, chrome, order=2)
cyl("RT_Borne_Socle", 85.4, 5.35, 0.14, 0.2, 0.15, VOLETS[1], seg=10, b=0.004)
# faisceaux de lumiere sous les lampadaires et l'abribus
for n_, xl in enumerate(LAMPES):
    cyl("RT_Faisceau_%d" % n_, xl, 4.55, 0.14, 4.0, 1.7, cone_lum, r2=0.14, seg=28, b=0)
# lointain : clocher a horloge, chateau d'eau, immeubles a fenetres allumees
use("ARCHI")
cx_ = X0 + 15.0
box("RT_Clocher_Tour", cx_, cx_ + 2.0, 21.0, 23.0, -0.06, 13.0, silh_l)
prism_xz("RT_Clocher_Fleche", [(cx_ - 0.2, 13.0), (cx_ + 2.2, 13.0), (cx_ + 1.0, 19.0)], 21.2, 22.8, silh_l)
roue("RT_Clocher_Horloge", cx_ + 1.0, 20.98, 11.0, 0.65, 0.04, horloge, seg=28)
for k in range(12):
    a = k * math.pi / 6
    box("RT_Clocher_Heure_%d" % k, cx_ + 1.0 + 0.55 * math.sin(a) - 0.02, cx_ + 1.0 + 0.55 * math.sin(a) + 0.02, 20.94, 20.97, 11.0 + 0.55 * math.cos(a) - 0.02, 11.0 + 0.55 * math.cos(a) + 0.02, silh_l)
tube("RT_Clocher_Aiguille_H", [(cx_ + 1.0, 20.93, 11.0), (cx_ + 1.0, 20.93, 11.45)], 0.025, silh_l, order=2)
tube("RT_Clocher_Aiguille_M", [(cx_ + 1.0, 20.93, 11.0), (cx_ + 1.35, 20.93, 11.2)], 0.018, silh_l, order=2)
for k in range(3):
    box("RT_Clocher_Abat_Son_%d" % k, cx_ + 0.55, cx_ + 1.45, 20.97, 21.0, 14.2 + 0.0, 15.2, vitre_on) if k == 0 else None
cyl("RT_Chateau_Eau_Pied", X0 + 3.0, 20.0, -0.06, 11.0, 0.5, silh_l, seg=8, b=0)
cyl("RT_Chateau_Eau_Cuve", X0 + 3.0, 20.0, 11.0, 14.0, 2.2, silh_l, r2=2.2, seg=20, b=0)
cyl("RT_Chateau_Eau_Toit", X0 + 3.0, 20.0, 14.0, 15.6, 2.3, silh_l, r2=0.0, seg=20, b=0)
for k in range(5):
    cyl("RT_Chateau_Eau_Jambe_%d" % k, X0 + 3.0 + 1.6 * math.cos(k * 1.26), 20.0 + 1.6 * math.sin(k * 1.26), -0.06, 11.0, 0.12, silh_l, seg=6, b=0)
for k in range(3):
    bx = X0 + 19.5 + k * 3.2
    box("RT_Immeuble_%d" % k, bx, bx + 2.8, 22.0, 25.0, -0.06, 14.0 + k * 2.5, silh_l)
    for r_ in range(6 + k):
        for c_ in range(3):
            if rnd.random() < 0.45:
                box("RT_Immeuble_%d_Fen_%d_%d" % (k, r_, c_), bx + 0.35 + c_ * 0.85, bx + 0.85 + c_ * 0.85, 21.94, 21.99, 1.5 + r_ * 1.8, 2.4 + r_ * 1.8, vitre_on)


# ------------------------------------------------------------------ jardinets : variete vegetale (fougeres, graminees, lavande, rosiers) entre la haie et les facades
use("ARCHI")
for i_, (x0_, w_) in enumerate([(X0 - 2.0, 6.2), (X0 + 4.4, 6.0), (X0 + 10.6, 6.4), (X0 + 17.2, 6.2), (X0 + 23.6, 6.0), (X0 + 29.9, 6.2), (X0 + 36.3, 6.4)]):
    xs_ = [x0_ + 0.5 + k * (w_ - 1.0) / 7 for k in range(8)]
    touffe("RT_Jardinet_%d_Graminees" % i_, [(x + rnd.uniform(-0.1, 0.1), 7.18, 1.02) for x in xs_[::2]], 36, 0.95, plume[:2], ouv=0.35)
    touffe("RT_Jardinet_%d_Lavande" % i_, [(x + 0.18, 7.0, 1.08) for x in xs_[1:7:2]], 9, 0.40, plume[:2], fl=7, fl_r=0.022, ouv=0.6)
    touffe("RT_Jardinet_%d_Rosier" % i_, [(xs_[1] - 0.1, 7.1, 1.03), (xs_[6] - 0.2, 7.1, 1.03)], 40, 0.8, plume[:2], fl=18, fl_r=0.045, ouv=0.9)

# ================================================================== ACCESSOIRES : feuilles, papiers, flaques, mégots
use("ACC")
bm = bmesh.new()
for k in range(220):
    x = rnd.uniform(X0, X1)
    y = rnd.choice([rnd.uniform(Y_R0 + 0.3, Y_R1 - 0.3), rnd.uniform(Y_R1 + 0.2, 6.5)])
    abox(bm, (x, y, 0.15 if y > Y_R1 else 0.004), (0.09, 0.06, 0.006), rot=(0, 0, rnd.uniform(0, 6.28)), mi=rnd.randrange(3))
mk("RT_Feuilles_Mortes", bm, feuille)
for i, (x, y, sx, sy) in enumerate([(78.3, 1.0, 0.9, 0.35), (85.6, 3.4, 1.1, 0.4), (92.0, 1.2, 0.8, 0.3), (96.5, 3.6, 1.0, 0.35)]):
    f = cyl("RT_Flaque_%d" % i, 0, 0, 0.0, 0.004, 0.5, flaque, seg=24, b=0)
    f.location, f.scale = (x, y, 0), (sx, sy, 1)
bm = bmesh.new()
for i, (x, y) in enumerate([(79.8, 4.9), (88.2, 5.6), (93.0, 3.9)]):
    abox(bm, (x, y, 0.16 if y > Y_R1 else 0.01), (0.36, 0.26, 0.012), rot=(0, 0, rnd.uniform(0, 3)))
    abox(bm, (x + 0.05, y + 0.03, 0.17 if y > Y_R1 else 0.02), (0.30, 0.22, 0.012), rot=(0, 0, rnd.uniform(0, 3)))
mk("RT_Journaux", bm, papier)

# ================================================================== DECOR AVANT (premier plan, ne cache pas le couloir de jeu)
use("AV")
for k, x in enumerate((78.5, 82.4, 91.0, 96.3, 99.0)):
    box("RT_Avant_Bac_Beton_%d" % k, x - 0.5, x + 0.5, -2.2, -1.7, 0.14, 0.58, bordure, b=0.03)
    box("RT_Avant_Bac_Terre_%d" % k, x - 0.46, x + 0.46, -2.16, -1.74, 0.56, 0.60, terre_pot)
    touffe("RT_Avant_Plantes_%d" % k, [(x + (j - 1.5) * 0.28, -1.95, 0.66) for j in range(4)], 20, 0.40, plume[:2], fl=3, fl_r=0.03)
herbes("RT_Avant_Herbes", [(rnd.uniform(X0, X1), rnd.uniform(-3.4, -2.7), 0.04) for k in range(160)], 0.08, 0.22)
lampadaire(3, 85.0, -2.1)
for k in range(6):
    box("RT_Avant_Borne_%d" % k, 77.0 + k * 4.4, 77.2 + k * 4.4, -1.05, -0.85, 0.14, 0.62, bordure, b=0.02)
    box("RT_Avant_Borne_Bande_%d" % k, 77.0 + k * 4.4, 77.2 + k * 4.4, -1.06, -0.84, 0.42, 0.50, peinture_blanche)

# ================================================================== LUMIERES (locales, comme les pieces : froide + chaude, pas de soleil global)
use("LUM")
def light(name, kind, x, y, h, energy, color, size=None, size_y=None, soft=None, target=None, spot=None, blend=0.5):
    ld = bpy.data.lights.new(name, kind)
    ld.energy, ld.color = energy, color
    if kind == "AREA":
        ld.shape, ld.size, ld.size_y = "RECTANGLE", size, size_y or size
    if kind == "SPOT":
        ld.spot_size, ld.spot_blend = math.radians(spot or 90), blend
    if soft is not None:
        ld.shadow_soft_size = soft
    ob = link(bpy.data.objects.new(name, ld))
    ob.location = (x, y, F + h)
    if target:
        ob.rotation_euler = (Vector((target[0], target[1], F + target[2])) - ob.location).to_track_quat("-Z", "Y").to_euler()
    return ob

light("RT_LUM_Lune_Froide", "AREA", 86.0, -6.0, 8.0, 2300, (0.38, 0.44, 1.0), size=28.0, size_y=5.0, target=(88.0, 3.0, 0.5))
light("RT_LUM_Aube_Horizon", "AREA", 88.0, 16.0, 3.0, 4200, (1.0, 0.36, 0.14), size=34.0, size_y=2.5, target=(88.0, 2.2, 0.6))
light("RT_LUM_Aube_Contre", "AREA", 100.0, 4.0, 3.0, 1400, (1.0, 0.40, 0.15), size=6.0, size_y=4.0, target=(86.0, 2.2, 0.8))
for n, x in enumerate(LAMPES):                                  # flaques de lumiere chaude sous les lampadaires
    light("RT_LUM_Lampadaire_%d" % n, "SPOT", x, 4.4, 3.95, 1500, (1.0, 0.58, 0.20), soft=0.12, target=(x, 3.4, 0.0), spot=100, blend=0.7)
    light("RT_LUM_Lampadaire_Halo_%d" % n, "POINT", x, 4.4, 3.95, 120, (1.0, 0.60, 0.22), soft=0.15)
light("RT_LUM_Lampadaire_Avant", "SPOT", 85.0, -2.9, 3.95, 900, (1.0, 0.58, 0.20), soft=0.12, target=(85.0, -1.9, 0.0), spot=100, blend=0.7)
light("RT_LUM_Abribus", "AREA", 94.6, 5.9, 1.9, 150, (1.0, 0.6, 0.25), size=0.9, size_y=1.3, target=(94.6, 3.8, 0.4))
light("RT_LUM_Fenetres_G", "AREA", 80.0, 7.0, 1.6, 320, (1.0, 0.55, 0.22), size=6.0, size_y=1.4, target=(81.0, 3.0, 0.3))
light("RT_LUM_Fenetres_D", "AREA", 93.0, 7.0, 1.6, 320, (1.0, 0.55, 0.22), size=6.0, size_y=1.4, target=(92.0, 3.0, 0.3))
light("RT_LUM_Chaude_Face", "AREA", 82.0, -5.0, 1.6, 420, (1.0, 0.58, 0.30), size=7.0, size_y=1.5, target=(84.0, 2.2, 0.8))
light("RT_LUM_Chaude_Face_D", "AREA", 95.0, -5.0, 1.6, 420, (1.0, 0.55, 0.28), size=7.0, size_y=1.5, target=(94.0, 2.2, 0.8))

# ================================================================== GAMEPLAY : rythme des jets (reperes de level design, caches au rendu normal)
use("GP")
# (temps s, type, ce que fait le joueur, decalage de l'impact devant le joueur, largeur, hauteur de l'obstacle, couleur du repere)
EVENTS = [
    (6.0,  "valise",     "avancer ou reculer : l'ombre au sol avertit 0,8 s avant l'impact de la valise",     2.2, 0.9, 0.30, "gp_b"),
    (12.0, "casseroles", "sauter : 3 casseroles roulent vers le joueur",                                      2.6, 1.6, 0.18, "gp_i"),
    (18.0, "lampe",      "glisser : lampe de chevet qui tournoie a mi-hauteur",                               2.4, 0.5, 0.35, "gp_m"),
    (18.8, "coussin",    "enchainer apres la lampe (combo)",                                                  2.2, 0.9, 0.30, "gp_b"),
    (21.0, "livres",     "ne pas marcher dessus : la pile de livres fait deraper (controle perdu 1 s)",       2.0, 0.5, 0.05, "gp_i"),
    (24.0, "plots",      "respiration : 3 plots a sauter, bouche d'egout fermee a cote",                      2.0, 1.4, 0.40, "gp_p"),
    (28.0, "carton",     "double saut : le carton s'ecrase et bloque la voie",                                2.4, 0.9, 0.36, "gp_b"),
    (31.0, "plante",     "plante en pot qui roule : sauter au bon moment, ou la prendre comme tremplin",      2.6, 0.9, 0.24, "gp_g"),
    (33.5, "chaussure",  "basket lancee en cloche : s'arreter net, elle atterrit devant",                     2.2, 0.5, 0.20, "gp_b"),
    (36.0, "rafale",     "rafale : valise, casserole, cadre (en frisbee : glisser) a 1,5 s d'ecart",          2.3, 3.2, 0.30, "gp_i"),
    (41.0, "cascade",    "le camion vide sa caisse : cartons, valises et peluche en cascade, foncer vers l'egout ouvert", 2.6, 2.4, 0.45, "gp_b"),
]
def px(t): return PX0 + VJ * t
def gp(name, x0, x1, y0, y1, h0, h1, key):
    b = box(name, x0, x1, y0, y1, h0, h1, M[key])
    b.hide_render = True
    return b
gp("GP_Depart", PX0 - 0.4, PX0 + 0.4, 1.7, 2.6, 0.0, 0.05, "gp_p")
gp("GP_Arrivee_Egout_Ouvert", 97.9, 98.7, 1.7, 2.6, -0.02, 0.05, "gp_g")
for i, (t, typ, quoi, dx, w, h, key) in enumerate(EVENTS):
    xl = px(t) + dx
    gp("GP_Evt_%02d_%s_t%02d" % (i + 1, typ, int(t * 10) // 10), xl - w / 2, xl + w / 2, 1.85, 2.45, 0.0, h, key)
    ombre = cyl("GP_Ombre_%02d" % (i + 1), xl, 2.15, 0.0, 0.006, min(w, 0.9) / 2 + 0.05, M["gp_b"], seg=20, b=0)
    ombre.hide_render = True
    bm = bmesh.new()                                                      # trajectoire en pointilles : bras -> impact
    tx = px(t) + TRUCK_D - 0.1 * TRUCK_SCALE
    for k in range(13):
        u = k / 12
        abox(bm, (tx + (xl - tx) * u, 2.15, 1.75 * (1 - u) + (h + 0.1) * u + 0.9 * math.sin(math.pi * u)), (0.07, 0.07, 0.07), rot=(0.5, 0.5, 0.5))
    mk("GP_Trajectoire_%02d" % (i + 1), bm, M["gp_g"]).hide_render = True
poly = [(px(0) + TRUCK_D, 2.15)] + [(px(e[0]) + TRUCK_D, 2.15) for e in EVENTS] + [(X1 - 3, 2.15)]
tube("GP_Chemin_Camion", [(x, y, 0.03) for x, y in poly], 0.015, M["gp_p"]).hide_render = True

# ================================================================== MECANISMES : le camion (.glb), le jouet-repere, des dechets en vol et au sol
use("MECA")
def importer(nom, loc, rot_z=0.0, scale=1.0):
    """Importe un .glb de l'equipe, range ses objets sous un vide RT_<nom>."""
    avant = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(REPO, "blender", nom))
    neufs = [o for o in bpy.data.objects if o not in avant]
    e = bpy.data.objects.new("RT_" + os.path.splitext(nom)[0], None)
    CTX["C"]["MECA"].objects.link(e); e["rw"] = TAG
    for o in neufs:
        for c in list(o.users_collection):
            c.objects.unlink(o)
        CTX["C"]["MECA"].objects.link(o); o["rw"] = TAG
        if o.parent is None:
            o.parent = e
    e.location, e.rotation_euler, e.scale = loc, (0, 0, rot_z), (scale,) * 3
    return e, neufs

camion_t = 22.0
cam_root, _ = importer("Camion_Demenagement.glb", (px(camion_t) + TRUCK_D, LANE, F), 0.0, TRUCK_SCALE)
# phares (spots) et gyrophare fixes au camion : ils le suivent
bpy.context.view_layer.update()
def sur_camion(ob):
    ob.parent = cam_root; ob.matrix_parent_inverse = cam_root.matrix_world.inverted()
use("LUM")
for s_ in (-0.66, 0.66):
    sur_camion(light("RT_LUM_Phare_%s" % ("G" if s_ < 0 else "D"), "SPOT", px(camion_t) + TRUCK_D + 4.3 * TRUCK_SCALE, LANE + s_ * TRUCK_SCALE, 1.1 * TRUCK_SCALE,
                     260, (1.0, 0.92, 0.65), soft=0.1, target=(px(camion_t) + TRUCK_D + 9.0, LANE + s_, 0.2), spot=60, blend=0.6))
sur_camion(light("RT_LUM_Gyrophare", "POINT", px(camion_t) + TRUCK_D + 3.35 * TRUCK_SCALE, LANE, 2.4 * TRUCK_SCALE, 260, (1.0, 0.40, 0.08), soft=0.15))
sur_camion(light("RT_LUM_Feux_Arriere", "POINT", px(camion_t) + TRUCK_D - 0.3 * TRUCK_SCALE, LANE, 0.95 * TRUCK_SCALE, 60, (1.0, 0.1, 0.05), soft=0.1))
use("MECA")
toy = None
try:                                                   # un jouet a l'echelle (Clic = 0,15 m) pour juger les tailles : Cosmo de l'equipe
    toy, jo = importer("Cosmo.glb", (px(camion_t), LANE, F), 0.0, 1.0)
    bpy.context.view_layer.update()
    hs = [(o.matrix_world @ Vector(c)).z for o in jo if o.type == "MESH" for c in o.bound_box]
    h = max(hs) - min(hs)
    toy.scale = (0.15 / h,) * 3
    toy.location.z = F - min(hs) * (0.15 / h) + (toy.location.z - F) * 0 - 0.0
except Exception as ex:
    print("Cosmo non importe :", ex)
def E(i): return EVENTS[i]
def vol(nom, i_evt, u, rot=(0, 0, 0), dz=0.0):
    t, typ, quoi, dx, w, h, key = EVENTS[i_evt]
    xl = px(t) + dx
    tx = px(t) + TRUCK_D - 0.1 * TRUCK_SCALE
    x = tx + (xl - tx) * u
    z = F + 1.75 * (1 - u) + (h + 0.1) * u + 0.9 * math.sin(math.pi * u) + dz
    e, _ = importer(nom, (x, LANE, z), 0.0, 1.0)
    e.rotation_euler = rot
    return e
def sol(nom, t, dx, rot=(0, 0, 0), dy=0.0, dz=0.0, rz=0.0, sc=None):
    e, _ = importer(nom, (px(t) + dx, LANE + dy, F + dz), rz, 1.0)
    e.rotation_euler = (rot[0], rot[1], rot[2] + rz)
    if sc: e.scale = sc
    return e
vol("Objet_Valise.glb", 0, 0.55, (0.3, 0.5, 0.2))
vol("Objet_Lampe.glb", 2, 0.62, (0, 1.3, 0.9), dz=-0.2)
vol("Objet_Carton_Ferme.glb", 6, 0.45, (0.5, 0.2, 0.9), dz=-0.17)
vol("Objet_Chaussure.glb", 8, 0.50, (0.0, -0.6, 0.4))
vol("Objet_Cadre.glb", 9, 0.50, (0.25, 0.0, 0.3), dz=-0.1)
vol("Objet_Peluche.glb", 10, 0.62, (0, 0.3, 0.6), dz=-0.2)
# dechets deja tombes (obstacles au sol du decor)
sol("Objet_Coussin.glb", 6, 2.2, rz=0.4)                                              # coussin tombe a plat
for k, (dx, dy, rz) in enumerate([(2.2, 0.0, 0.3), (2.7, 0.1, 1.1), (3.1, -0.1, 2.0)]):
    sol("Objet_Casserole.glb", 12, dx, rot=(0, 0, 0), dy=dy, dz=0.0, rz=rz)
sol("Objet_Livres.glb", 21, 2.0, rz=0.5)
sol("Objet_Carton_Ferme.glb", 28, 2.4, rz=0.3)
sol("Objet_Plante.glb", 31, 2.6, rz=0.5)
sol("Objet_Chaussure.glb", 33.5, 2.2, rz=2.8)
sol("Objet_Valise.glb", 36, 2.0, rz=0.5)
sol("Objet_Casserole.glb", 36, 2.6, rz=0.8)
sol("Objet_Cadre.glb", 36, 3.0, rz=0.4)
for k, (dx, dy, dz) in enumerate([(0.0, 0.0, 0.0), (0.5, 0.05, 0.0), (1.0, -0.05, 0.0), (0.25, 0.1, 0.28), (0.75, -0.02, 0.28)]):
    sol("Objet_Valise.glb" if k % 2 else "Objet_Carton_Ferme.glb", 41, 2.2 + dx, dy=dy, dz=dz, rz=k)
sol("Objet_Peluche.glb", 41, 3.0, rz=0.3, dz=0.02)
sol("Objet_Parapluie.glb", 24, 2.2, rz=0.6)
sol("Objet_Fauteuil.glb", 28, 3.4, rz=0.7)                                              # fauteuil tombe de la caisse
sol("Objet_Tapis.glb", 31, 1.3, rz=0.3)                                                 # tapis roule
sol("Objet_Miroir.glb", 36, 3.5, rz=-0.5, rot=(-0.12, 0, 0))                           # miroir en appui
sol("Objet_Tabouret.glb", 21, 2.5, rz=0.2)                                          # quelques dechets de decor de plus, poses au sol
sol("Objet_Vase.glb", 18, 1.7, rz=1.0)
sol("Objet_Casserole.glb", 28, 0.1, rz=2.0, dy=0.35)
sol("Objet_Livres.glb", 33.5, 0.2, rz=0.3, dy=-0.4)
sol("Objet_Cintre.glb", 21, 3.2, rz=0.9)
# plots du passage de respiration
for k, x in enumerate((px(24) + 1.7, px(24) + 2.3, px(24) + 2.9)):
    bm = bmesh.new()
    abox(bm, (x, 2.15, 0.015), (0.40, 0.40, 0.03), mi=0)
    abox(bm, (x, 2.15, 0.15), (0.26, 0.26, 0.24), rot=(0, 0, 0.0), mi=0)
    abox(bm, (x, 2.15, 0.32), (0.14, 0.14, 0.14), mi=0)
    abox(bm, (x, 2.15, 0.20), (0.205, 0.205, 0.06), mi=1)
    mk("RT_Plot_%d" % k, bm, [cone_o, cone_b])
    bev(bpy.data.objects["RT_Plot_%d" % k], 0.012, 2)

# ================================================================== CAMERAS
use("CAM")
def cam(name, x, h, lens=30, y=-5.0, clip=1.0, rot=90.0):
    cd = bpy.data.cameras.new(name)
    cd.lens, cd.clip_start, cd.clip_end = lens, clip, 160
    ob = link(bpy.data.objects.new(name, cd))
    ob.location, ob.rotation_euler = (x, y, F + h), (math.radians(rot), 0, 0)
    return ob

cam("RT_CAM_Jeu_1_Depart", px(0) + 2.4, 2.2, lens=28)
cam("RT_CAM_Jeu_2_Sac", px(6) + 2.4, 2.2, lens=28)
cam("RT_CAM_Jeu_3_Canettes", px(12) + 2.4, 2.2, lens=28)
cam("RT_CAM_Jeu_4_Carton_Pneu", px(29) + 2.4, 2.2, lens=28)
cam("RT_CAM_Jeu_5_Egout", px(42) + 0.6, 2.2, lens=28)
cam("RT_CAM_Vue_Ensemble", 87.5, 3.2, lens=21, y=-17.0).data.shift_y = 0.11
cam("RT_CAM_Rue_Large_A", 91.0, 2.6, lens=30, y=-8.0)
cam("RT_CAM_Rue_Large_B", 96.0, 2.4, lens=32, y=-7.0)
cam("RT_CAM_Echelle_Clic", px(camion_t) + 2.3, 0.35, lens=22, y=-0.6)
cam("RT_CAM_Detail_Facade", 88.8, 2.0, lens=55, y=-2.2)
cam("RT_CAM_Detail_Voiture", 91.2, 0.9, lens=50, y=-1.2)
cam("RT_CAM_Detail_Arbre", 98.4, 2.6, lens=35, y=-2.0)
cam("RT_CAM_Detail_Bacs", 82.0, 0.9, lens=45, y=-5.0)
cam("RT_CAM_Dechets_Plan", px(camion_t) + 2.6, 0.5, lens=40, y=-3.0)

# ================================================================== INFOS pour Unity (comme JD_Jardin_info.json)
info = dict(piece="RT_Route", bounds_x=[X0, X1], lane_y=LANE, sol_h=F, joueur_depart_x=PX0, vitesse_moyenne=VJ,
            duree_s=45, camion=dict(glb="blender/Camion_Demenagement.glb", longueur=4.2, avant="+X", echelle=TRUCK_SCALE, lance_par="l'arriere (rampe de chargement qui se releve)",
                                    clips=["Roulage", "Lancer", "Gyrophare"], avance_sur_joueur=TRUCK_D),
            objets=["Objet_Carton", "Objet_Carton_Ferme", "Objet_Lampe", "Objet_Plante", "Objet_Coussin", "Objet_Cadre", "Objet_Valise", "Objet_Peluche",
                    "Objet_Livres", "Objet_Casserole", "Objet_Vase", "Objet_Chaussure", "Objet_Cintre", "Objet_Parapluie", "Objet_Tapis", "Objet_Fauteuil", "Objet_Miroir", "Objet_Tabouret"],
            arrivee=dict(x=98.3, quoi="bouche d'egout ouverte"),
            evenements=[dict(t=e[0], type=e[1], action=e[2], x_impact=round(px(e[0]) + e[3], 2), largeur=e[4], hauteur=e[5]) for e in EVENTS])
dossier = os.path.join(REPO, "docs", "niveaux", "route")
os.makedirs(dossier, exist_ok=True)
json.dump(info, open(os.path.join(dossier, "route_info.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
print("route construite :", len(ROOT.all_objects), "objets")
