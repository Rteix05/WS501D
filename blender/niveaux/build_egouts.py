# -*- coding: utf-8 -*-
"""Chapitre 2 d'OUT! : les EGOUTS sous la rue de Mathis — version 2 « environnement complet » (29/12/2026).
Plan : docs/niveaux/CHAPITRE-2-LD.md. Le territoire du boss (un rat geant motard, dessine par Rafael) s'annonce de piece en piece.

  Z1 LE COLLECTEUR          X  99,5 -> 117,5  grand tunnel voute en beton, canal central, gros tuyau de drainage
                                              (route haute sur le tuyau, route basse sur les radeaux), alcove cachee
  Z2 LA STATION DE POMPAGE  X 117,5 -> 134    pompes, armoires electriques, passerelles sur 2 niveaux, poutres a grappin,
                                              jets coupes par la vanne de la passerelle
  Z3 LA DECHARGE            X 134   -> 150    conteneurs qui debordent, pneus, palettes, eau croupie, plafond effondre
                                              (dessus ou ramper dessous), passage etroit, barricade des rats
  Z4 LA GRANDE CITERNE      X 150   -> 164    salle ronde tres haute, turbine geante, puits de lumiere ; la vanne
                                              d'entree lance la CRUE : on grimpe corniches, plateformes suspendues, grappin
  Z5 LE REPAIRE             X 164   -> 180    planque du rat motard : estrade sur un tas d'ordures, futs de feu,
                                              pont-tuyau a deux grappins, cage des jouets, echelle de sortie vers l'aube

  31/12/2026 : 3 ZONES (Rafael). Les salles Z3, Z4 et Z5 gardent leurs X ci-dessus dans le code et sont DECALEES a la
  construction (debut_decalage / fin_decalage) ; X reels dans le jeu :
  ZONE 1 RAZOR     Z1 99,5-117,5 · Z2 117,5-134 · ZR L'ATELIER DE RAZOR 134-144 (arene du sous-boss)
  ZONE 2 BRUISER   Z3 144-160 (+10) · Z4 160-174 (+10) · ZB LE RING DE BRUISER 174-186 (arene du sous-boss)
  ZONE 3 RAT KING  ZT LE TERRITOIRE 186-216 (soldats, gardes RAZOR et BRUISER affaiblies) · Z5 LE REPAIRE 216-232 (+52,
                   moto retiree : Rafael refait l'apparition du Rat King)
  PNJ : EG_MECA_Pnj_Rat_* (zones 1-2, poses sur les grands sols) et EG_MECA_Pnj_Soldat_* (territoire) ;
        EG_MECA_SousBoss_* (arenes), EG_MECA_Garde_* (versions affaiblies du territoire, force 0,6).

Couloir de jeu Y = 2,15 (la camera est cote Y petit). Hauteurs h relatives au quai B = -4,90 sous la rue (F = -2,60) :
tout reste sous la chaussee. Echelle du jouet : 0,15 m ; saut 0,36 m, double saut ~0,65 m, grappin 1,15 m, trous <= 0,45 m.
Calque gameplay (lu par Unity, Proto25DChapitre2Builder ; SEULS ces objets ont une collision) :
  EG_GP_P..  plateformes (boite = collision exacte)      EG_GP_G..  points de grappin
  EG_GP_Eau_.. danger                                     EG_GP_Cle_.. cles (3 par piece, Z1 a Z4)
  EG_GP_Radeau_.. radeaux qui flottent                    EG_MECA_.. echelles, vannes, jets, crue, passages, arene, boss, cage, sortie
Le decor est regroupe en gros maillages par piece et par famille (EG_Lot_*) : peu d'objets, export FBX leger.
Rejouable (etiquette "egouts") : ne touche qu'a ses objets.
Lancer : blender -b niveau_route_v1.blend -P build_egouts.py   (ou Scripting > Executer, puis sauver)."""
import bpy, bmesh, math, random, os
from mathutils import Vector, Euler, Matrix

try:
    HERE = os.path.dirname(os.path.abspath(__file__))
except NameError:
    HERE = os.path.dirname(bpy.data.texts[bpy.context.space_data.text.name].filepath) if bpy.data.texts else os.getcwd()
TAG = "egouts"
for o in [o for o in bpy.data.objects if o.get("rw") == TAG]:
    bpy.data.objects.remove(o, do_unlink=True)
for d in (bpy.data.meshes, bpy.data.curves, bpy.data.lights, bpy.data.cameras):
    for b in [b for b in d if b.users == 0]:
        d.remove(b)

def collection(name, parent):
    c = bpy.data.collections.get(name) or bpy.data.collections.new(name)
    if c.name not in parent.children:
        parent.children.link(c)
    return c

ROOT = collection("EG_EGOUTS", bpy.context.scene.collection)
NOMS = dict(ARCHI="10_ARCHI", MOB="20_MOBILIER", ACC="30_ACCESSOIRES", GP="40_GAMEPLAY", MECA="50_MECANISMES", LUM="80_LUMIERES", CAM="90_CAMERAS")
CTX = {"C": {k: collection("EG_" + v, ROOT) for k, v in NOMS.items()}, "COL": "ARCHI", "TAG": TAG}
exec(open(os.path.join(HERE, "helpers_maison.py"), encoding="utf-8").read())
rnd = random.Random(2912)

B = -4.90
Y_FRONT = 1.62
X0, X1 = 99.5, 232.0

def Z(h):
    return F + B + h

def use(col):
    CTX["COL"] = col

def hx(h):
    h = h.lstrip("#")
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(((x + 0.055) / 1.055) ** 2.4 if x > 0.04045 else x / 12.92 for x in c)

def noise_mat(name, c1, c2, scale=6.0, rough=0.8, metal=0.0, bump=0.3, coat=0.0):
    m = mat_pattern(name, "noise", hx(c1), hx(c2), scale=scale, rough=rough, bump=bump, coat=coat)
    b = _bsdf(m)
    b.inputs["Metallic"].default_value = metal
    return m

def volume_mat(name, color, density):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    v = nt.nodes.new("ShaderNodeVolumePrincipled")
    v.inputs["Color"].default_value = (*hx(color), 1)
    v.inputs["Density"].default_value = density
    nt.links.new(v.outputs[0], out.inputs["Volume"])
    return m

# ================================================================== materiaux
M = {
    # beton et maconnerie
    "beton":     noise_mat("EG_Beton_Vieux", "#8b979e", "#5d6a72", 5.0, 0.92, bump=0.45),
    "beton_m":   noise_mat("EG_Beton_Mouille", "#56636e", "#36414b", 7.0, 0.35, bump=0.35, coat=0.5),
    "panneau":   mat_pattern("EG_Beton_Panneaux", "brick", hx("#8e9aa3"), hx("#434d55"), scale=0.45, rough=0.85, bump=0.35, c3=hx("#7a8791")),
    "pierre":    mat_pattern("EG_Pierre_Bleue", "brick", hx("#6f93ad"), hx("#2c3e52"), scale=0.9, rough=0.85, bump=0.35, c3=hx("#4b6a84")),
    "pierre2":   mat_pattern("EG_Pierre_Quai", "brick", hx("#86a6bb"), hx("#34485c"), scale=1.2, rough=0.8, bump=0.3, c3=hx("#56778f")),
    "brique":    mat_pattern("EG_Brique_Sale", "brick", hx("#7c5f55"), hx("#2c2321"), scale=2.2, rough=0.9, bump=0.4, c3=hx("#5f4943")),
    "carrelage": mat_pattern("EG_Carrelage_Sale", "checker", hx("#b8c4bb"), hx("#8d9a91"), scale=16.0, rough=0.4, coat=0.3),
    "terre":     mat("EG_Terre", hx("#2a1f2e"), rough=1.0),
    "trottoir":  mat_pattern("EG_Trottoir", "checker", hx("#8b8aa0"), hx("#6f6e86"), scale=3.0),
    "tache":     mat("EG_Tache_Humidite", hx("#1b2227"), 0.6, coat=0.4),
    "fissure":   mat("EG_Fissure", hx("#0d1114"), 1.0),
    "mousse":    noise_mat("EG_Mousse", "#4f7d2c", "#2b4a1a", 25.0, 1.0, bump=0.6),
    "algue":     noise_mat("EG_Algues", "#3d6b4f", "#1f3a2c", 12.0, 0.3, coat=0.8),
    # metal
    "rouille":   noise_mat("EG_Metal_Rouille", "#8a4220", "#c26a2c", 9.0, 0.75, metal=0.55, bump=0.5),
    "acier":     noise_mat("EG_Acier_Sale", "#7d868e", "#535b62", 6.0, 0.45, metal=0.85, bump=0.15),
    "jaune":     noise_mat("EG_Metal_Peint_Jaune", "#e6b52a", "#a67b17", 7.0, 0.5, metal=0.3, bump=0.2),
    "vert":      noise_mat("EG_Metal_Peint_Vert", "#4d8a6b", "#2e5a45", 6.0, 0.55, metal=0.3, bump=0.2),
    "rayure":    mat_pattern("EG_Rayures_Danger", "bands", hx("#f2c230"), hx("#1a1a1a"), scale=9.0, rough=0.5),
    "rouge":     mat("EG_Rouge_Garde_Corps", hx("#d8392f"), 0.35, coat=0.4),
    "grille":    mat("EG_Grille", hx("#2b3238"), 0.5, metal=0.7),
    "chrome":    mat("EG_Chrome", hx("#d7dbe0"), 0.1, metal=1.0),
    "cuivre":    mat("EG_Cuivre_Cable", hx("#d47a3a"), 0.3, metal=1.0),
    "tuyau":     mat("EG_Tuyau_Blanc", hx("#d6dde2"), 0.35, metal=0.15, coat=0.3),
    "tuyau_g":   mat("EG_Tuyau_Gris", hx("#8c98a3"), 0.45, metal=0.5),
    # caoutchouc, plastique, bois, tissu
    "pneu":      mat("EG_Caoutchouc", hx("#17171a"), 0.85),
    "cable":     mat("EG_Gaine_Cable", hx("#202326"), 0.6),
    "sac":       mat("EG_Sac_Poubelle", hx("#1d2228"), 0.25, coat=0.6),
    "sac_v":     mat("EG_Sac_Poubelle_Vert", hx("#2f4a2a"), 0.3, coat=0.5),
    "plast":     [mat(f"EG_Plastique_{i}", hx(c), 0.35, coat=0.3) for i, c in enumerate(["#d63c3c", "#3c8fd6", "#e3c23a", "#4fbf6a", "#e8e4dc", "#f08a3a"])],
    "palette":   noise_mat("EG_Bois_Palette", "#a68456", "#7a5c37", 14.0, 0.8, bump=0.3),
    "bois_p":    noise_mat("EG_Bois_Pourri", "#4a3726", "#2e2218", 10.0, 0.9, bump=0.4),
    "carton":    mat("EG_Carton", hx("#b98a55"), 0.8),
    "chiffon":   noise_mat("EG_Chiffons_Nid", "#8c6f5a", "#5a4636", 18.0, 1.0, bump=0.5),
    "tissu_r":   mat("EG_Tissu_Rouge", hx("#8a2430"), 0.9),
    "cuir":      mat("EG_Cuir_Noir", hx("#1c181b"), 0.35, coat=0.4),
    "miette":    mat("EG_Restes_Nourriture", hx("#c98a3a"), 0.7),
    "trognon":   mat("EG_Trognon", hx("#7a8b2e"), 0.6),
    "papier":    mat("EG_Papier_Sale", hx("#cfc6ae"), 0.9),
    # eau et lumiere
    "eau":       mat("EG_Eau", hx("#0f2a55"), 0.05, emit=hx("#1b4f9a"), strength=0.35, coat=1.0),
    "eau_v":     mat("EG_Eau_Croupie", hx("#0f2b26"), 0.05, emit=hx("#174a3a"), strength=0.3, coat=1.0),
    "eau_c":     mat("EG_Eau_Vague", hx("#7fc8ff"), 0.1, emit=hx("#7fd4ff"), strength=1.5),
    "cascade":   mat("EG_Cascade", hx("#3f8fe0"), 0.05, emit=hx("#2f7fe0"), strength=0.9, alpha=0.6),
    "huile":     mat("EG_Flaque_Huile", hx("#07080a"), 0.02, coat=1.0),
    "neon":      mat("EG_Neon_Cyan", hx("#bff7ff"), 0.2, emit=hx("#5fe6ff"), strength=8.0),
    "ampoule":   mat("EG_Ampoule_Chaude", hx("#ffd59a"), 0.3, emit=hx("#ffa64d"), strength=14.0),
    "led_v":     mat("EG_LED_Verte", hx("#5cff7a"), 0.3, emit=hx("#3dff6a"), strength=10.0),
    "led_r":     mat("EG_LED_Rouge", hx("#ff4a3a"), 0.3, emit=hx("#ff2a1a"), strength=10.0),
    "cadran":    mat("EG_Cadran", hx("#f1ead6"), 0.3, emit=hx("#f5e7c0"), strength=0.6),
    "feu":       mat("EG_Feu", hx("#ffb347"), 0.5, emit=hx("#ff6a1a"), strength=16.0),
    "porte":     mat("EG_Porte_Chaude", hx("#ffb45a"), 0.5, emit=hx("#ff9b3d"), strength=6.0),
    "rayon":     mat("EG_Rayon_Lumiere", hx("#cfe8ff"), 0.5, emit=hx("#bfe0ff"), strength=0.5, alpha=0.04),
    "neon_m":    mat("EG_Neon_Magenta", hx("#ff7ad0"), 0.2, emit=hx("#ff3fb4"), strength=9.0),
    "neon_o":    mat("EG_Neon_Orange", hx("#ffb36b"), 0.2, emit=hx("#ff7a1f"), strength=9.0),
    "or":        mat("EG_Capsule_Or", hx("#e9b84a"), 0.3, metal=0.8),
    "brume":     volume_mat("EG_Brume_Rendu", "#9fb8d8", 0.035),
}
M["graff"] = [mat(f"EG_Graffiti_{i}", hx(c), 0.6, emit=hx(c), strength=0.25) for i, c in enumerate(["#e8418f", "#36d1dc", "#ff8a2a", "#9be23a", "#f4f1e8"])]
GPM = {"plat": mat("RW_GP_Plateforme", (0.1, 0.9, 0.4)), "danger": mat("RW_GP_Danger", (1.0, 0.1, 0.05), emit=(1.0, 0.1, 0.05), strength=1.0),
       "grappin": mat("RW_GP_Grappin", (1, 0.75, 0.1)), "cle": mat("RW_GP_Cle", (0.35, 1.0, 0.45)), "meca": mat("RW_GP_Mecanisme", (0.9, 0.1, 1.0)),
       "radeau": mat("RW_GP_Instable", (1.0, 0.5, 0.0))}

# ================================================================== lots : gros maillages fusionnes
def uvs(bm):
    """UV en projection cubique, en metres (29/12/2026) : Unity y pose les textures repetees (Textures_Chapitre2),
    a la meme echelle sur toutes les pieces. Face verticale : u = le long du mur, v = la hauteur (briques droites)."""
    bm.normal_update()
    lay = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for lp in f.loops:
            p = lp.vert.co
            lp[lay].uv = (p.y, p.z) if ax == 0 else (p.x, p.z) if ax == 1 else (p.x, p.y)

PRIMS, PLATS = [], []

class Lot:
    """Accumule des primitives (boites, cylindres orientes, tores, spheres) dans un seul maillage multi-materiaux."""
    def __init__(s, name, col="ACC", bevel=0.0):
        s.name, s.col, s.bm, s.mats, s.bevel = name, col, bmesh.new(), [], bevel

    def _mi(s, m):
        if m not in s.mats:
            s.mats.append(m)
        return s.mats.index(m)

    def _fin(s, verts, m, smooth=False):
        if verts:                                    # audit des collisions (fin du script) : boite englobante de la primitive
            xs = [v.co.x for v in verts]; ys = [v.co.y for v in verts]; zs = [v.co.z - F - B for v in verts]
            PRIMS.append((s.name, min(xs), max(xs), min(ys), max(ys), min(zs), max(zs)))
        mi = s._mi(m)
        for f in {f for v in verts for f in v.link_faces}:
            f.material_index = mi
            f.smooth = smooth and len(f.verts) <= 4

    def box(s, m, x0, x1, y0, y1, h0, h1, rot=None, pivot=None):
        v = bmesh.ops.create_cube(s.bm, size=1.0)["verts"]
        bmesh.ops.scale(s.bm, vec=(max(x1 - x0, 1e-4), max(y1 - y0, 1e-4), max(h1 - h0, 1e-4)), verts=v)
        c = Vector(((x0 + x1) / 2, (y0 + y1) / 2, Z((h0 + h1) / 2)))
        bmesh.ops.translate(s.bm, vec=c, verts=v)
        if rot:
            p = Vector(pivot) if pivot else c
            if pivot:
                p = Vector((pivot[0], pivot[1], Z(pivot[2])))
            bmesh.ops.rotate(s.bm, verts=v, cent=p, matrix=Euler(rot).to_matrix())
        s._fin(v, m)

    def cyl(s, m, p0, p1, r, seg=14, r2=None):
        a = Vector((p0[0], p0[1], Z(p0[2])))
        b = Vector((p1[0], p1[1], Z(p1[2])))
        d = b - a
        if d.length < 1e-5:
            return
        v = bmesh.ops.create_cone(s.bm, cap_ends=True, cap_tris=False, segments=seg, radius1=r,
                                  radius2=(r if r2 is None else r2), depth=d.length)["verts"]
        q = Vector((0, 0, 1)).rotation_difference(d.normalized())
        bmesh.ops.rotate(s.bm, verts=v, cent=(0, 0, 0), matrix=q.to_matrix())
        bmesh.ops.translate(s.bm, vec=(a + b) / 2, verts=v)
        s._fin(v, m, smooth=True)

    def sphere(s, m, x, y, h, rad, seg=10, rot=None):
        v = bmesh.ops.create_uvsphere(s.bm, u_segments=seg, v_segments=max(5, seg // 2), radius=1.0)["verts"]
        bmesh.ops.scale(s.bm, vec=rad if isinstance(rad, tuple) else (rad, rad, rad), verts=v)
        if rot:
            bmesh.ops.rotate(s.bm, verts=v, cent=(0, 0, 0), matrix=Euler(rot).to_matrix())
        bmesh.ops.translate(s.bm, vec=(x, y, Z(h)), verts=v)
        s._fin(v, m, smooth=True)

    def torus(s, m, x, y, h, R, r, axe="Y", seg=20, seg2=8):
        rows = []
        for i in range(seg):
            a = 2 * math.pi * i / seg
            row = []
            for j in range(seg2):
                t = 2 * math.pi * j / seg2
                p = Vector(((R + r * math.cos(t)) * math.cos(a), (R + r * math.cos(t)) * math.sin(a), r * math.sin(t)))
                if axe == "Y":
                    p = Vector((p.x, p.z, p.y))
                elif axe == "X":
                    p = Vector((p.z, p.y, p.x))
                row.append(s.bm.verts.new((x + p.x, y + p.y, Z(h) + p.z)))
            rows.append(row)
        vs = []
        for i in range(seg):
            for j in range(seg2):
                a, b_, c, d = rows[i][j], rows[(i + 1) % seg][j], rows[(i + 1) % seg][(j + 1) % seg2], rows[i][(j + 1) % seg2]
                s.bm.faces.new((a, b_, c, d))
                vs.append(a)
        s._fin(vs, m, smooth=True)

    def surface(s, m, x0, x1, prof):
        """Coque extrudee le long de X : prof = [(y, h), ...] (voutes, berges)."""
        va = [s.bm.verts.new((x0, y, Z(h))) for y, h in prof]
        vb = [s.bm.verts.new((x1, y, Z(h))) for y, h in prof]
        for i in range(len(prof) - 1):
            s.bm.faces.new((va[i], vb[i], vb[i + 1], va[i + 1]))
        s._fin(va + vb, m, smooth=True)

    def done(s):
        if not s.bm.verts:
            s.bm.free()
            return None
        CTX["COL"] = s.col
        uvs(s.bm)
        ob = mk(s.name, s.bm, s.mats, s.col)
        if s.bevel:
            bev(ob, s.bevel, 1)
        return ob

def rayon(p0, p1, r, r2):
    """Cone de lumiere (rendus Blender seulement : cache dans Unity, qui a ses propres lumieres)."""
    N["Rayon"] = N.get("Rayon", 0) + 1
    L = Lot(f"EG_Rayon_{N['Rayon']}", "LUM")
    L.cyl(M["rayon"], p0, p1, r, seg=18, r2=r2)
    L.done()

LOTS = {}
def lot(zone, fam, col="ACC", bevel=0.0):
    k = f"{zone}_{fam}"
    if k not in LOTS:
        LOTS[k] = Lot(f"EG_Lot_{zone}_{fam}", col, bevel)
    return LOTS[k]

# ================================================================== calque gameplay
N = {"P": 0, "G": 0, "Eau": 0, "Cle": 0, "Radeau": 0}

def gp_hide(ob):
    ob.hide_render = True
    ob.display_type = "WIRE"
    return ob

def gp_box(name, x0, x1, h0, h1, m):
    use("GP")
    return gp_hide(box(name, x0, x1, LANE - 0.15, LANE + 0.15, B + h0, B + h1, m))

def plat(x0, x1, top, desc, bottom=None):
    N["P"] += 1
    PLATS.append((x0, x1, top - 0.12 if bottom is None else bottom, top, desc))
    gp_box(f"EG_GP_P{N['P']:02d}_{desc}", x0, x1, top - 0.12 if bottom is None else bottom, top, GPM["plat"])

def grappin(x, h, desc):
    N["G"] += 1
    use("GP")
    gp_hide(sphere(f"EG_GP_G{N['G']}_{desc}", x, LANE, B + h, (0.03, 0.03, 0.03), GPM["grappin"]))

def eau(x0, x1, top, desc, zone, croupie=False, depth=0.4, y1=None):
    N["Eau"] += 1
    gp_box(f"EG_GP_Eau_{N['Eau']:02d}_{desc}", x0, x1, top - depth, top - 0.03, GPM["danger"])
    L = lot(zone, "Eau", "MECA")
    m = M["eau_v" if croupie else "eau"]
    L.box(m, x0, x1, Y_FRONT - 0.25, y1 or 3.6, top - depth, top)
    L.box(M["beton_m"], x0, x1, Y_FRONT - 0.25, y1 or 3.6, top - depth - 0.25, top - depth)
    for i in range(int((x1 - x0) / 0.3)):            # vaguelettes claires
        xx = x0 + 0.12 + i * 0.3 + rnd.uniform(-0.08, 0.08)
        yy = rnd.uniform(Y_FRONT, (y1 or 3.6) - 0.2)
        L.box(M["eau_c"], xx, xx + rnd.uniform(0.06, 0.18), yy, yy + 0.012, top + 0.001, top + 0.004)

def cle(x, h, desc):
    N["Cle"] += 1
    use("GP")
    gp_hide(sphere(f"EG_GP_Cle_{N['Cle']}_{desc}", x, LANE, B + h, (0.04, 0.04, 0.04), GPM["cle"]))

def meca(name, x, h, w=0.2, hh=0.2, **props):
    use("MECA")
    ob = gp_hide(box(name, x - w / 2, x + w / 2, LANE - 0.1, LANE + 0.1, B + h, B + h + hh, GPM["meca"]))
    for k, v in props.items():
        ob[k] = v
    return ob

def dup_tree(src, name):
    def cp(o, parent):
        n = o.copy()
        n["rw"] = TAG
        C["MECA"].objects.link(n)
        n.parent = parent
        for ch in o.children:
            cp(ch, n)
        return n
    root = cp(src, None)
    root.name = name
    return root

def radeau(x0, x1, top, desc, zone, objet=None, genre="palette"):
    """Radeau : GP + visuel. Le visuel s'appelle EG_Radeau_<n>_<desc> (ToyRadeau le fait flotter avec le collider)."""
    N["Radeau"] += 1
    gp_box(f"EG_GP_Radeau_{N['Radeau']}_{desc}", x0, x1, top - 0.08, top, GPM["radeau"])
    nom = f"EG_Radeau_{N['Radeau']}_{desc}"
    src = bpy.data.objects.get(objet) if objet else None
    if src:
        cp = dup_tree(src, nom)
        cp.location = ((x0 + x1) / 2, LANE, Z(top - 0.07))
        cp.rotation_euler = (0, 0, rnd.uniform(-0.25, 0.25))
        return
    L = Lot(nom, "MECA")
    xm = (x0 + x1) / 2
    if genre == "palette":
        palette(L, x0, x1, LANE - 0.2, LANE + 0.2, top - 0.05)
    elif genre == "fut":
        L.cyl(M["vert"], (x0, LANE, top - 0.08), (x1, LANE, top - 0.08), 0.1, seg=16)
        for xx in (x0 + 0.06, x1 - 0.06):
            L.cyl(M["rouille"], (xx - 0.01, LANE, top - 0.08), (xx + 0.01, LANE, top - 0.08), 0.104, seg=16)
    elif genre == "pneu":
        L.torus(M["pneu"], xm, LANE, top - 0.03, (x1 - x0) / 2 - 0.05, 0.05, axe="Z", seg=18)
        L.cyl(M["acier"], (xm, LANE, top - 0.06), (xm, LANE, top - 0.035), (x1 - x0) / 2 - 0.09, seg=14)
    L.done()

# ================================================================== decalage de salles (31/12/2026)
# Les salles Z3, Z4 et Z5 gardent leur code d'origine (X absolus) ; on les pousse vers la droite pour inserer les arenes de
# RAZOR et BRUISER et le territoire du RAT KING. Les objets crees dans la section sont deplaces a la fin de la section,
# les lots de la zone (crees a la toute fin) par ZONE_DX, et les listes de l'audit (PLATS, PRIMS) sont corrigees.
ZONE_DX = {}
def debut_decalage():
    return (set(o.name for o in bpy.data.objects), len(PLATS), len(PRIMS))

def fin_decalage(etat, dx, zones):
    avant, n_p, n_r = etat
    for o in bpy.data.objects:
        if o.name in avant or o.parent is not None:
            continue
        o.location.x += dx
        for k in ("entree", "sortie"):
            if k in o.keys():
                o[k] = float(o[k]) + dx
    for i in range(n_p, len(PLATS)):
        q = PLATS[i]; PLATS[i] = (q[0] + dx, q[1] + dx) + tuple(q[2:])
    for i in range(n_r, len(PRIMS)):
        q = PRIMS[i]; PRIMS[i] = (q[0], q[1] + dx, q[2] + dx) + tuple(q[3:])
    for zz in zones:
        ZONE_DX[zz] = dx

# ================================================================== briques de decor
def palette(L, x0, x1, y0, y1, h, casse=False, rot=None):
    m = M["palette"]
    for k in range(3):
        yy = y0 + (y1 - y0) * k / 2
        L.box(m, x0, x1, yy - 0.02, yy + 0.02, h - 0.035, h - 0.012)
    n = max(3, int((x1 - x0) / 0.06))
    for i in range(n):
        if casse and rnd.random() < 0.3:
            continue
        xx = x0 + (x1 - x0) * (i + 0.5) / n
        L.box(m, xx - 0.022, xx + 0.022, y0 - 0.01, y1 + 0.01, h - 0.012, h, rot=(0, 0, rnd.uniform(-0.04, 0.04)))

def tuyau(L, pts, r, m=None, brides=True, colliers=None, seg=14):
    """Reseau de tuyaux : troncons droits, coudes (spheres), brides tous les ~0,7 m, colliers fixes au mur (y du mur)."""
    m = m or M["tuyau"]
    for a, b in zip(pts, pts[1:]):
        L.cyl(m, a, b, r, seg=seg)
        if brides:
            d = Vector(b) - Vector(a)
            n = max(1, int(d.length / 0.7))
            for k in range(n + 1):
                p = Vector(a) + d * (k / n)
                u = d.normalized() * 0.012
                L.cyl(M["acier"], tuple(p - u), tuple(p + u), r * 1.28, seg=seg)
        if colliers is not None:
            d = Vector(b) - Vector(a)
            for k in range(1, max(2, int(d.length / 0.9))):
                p = Vector(a) + d * (k / max(2, int(d.length / 0.9)))
                L.box(M["acier"], p.x - 0.015, p.x + 0.015, min(p.y, colliers), max(p.y, colliers), p.z - r * 0.4, p.z + r * 0.4)
    for p in pts[1:-1]:
        L.sphere(m, p[0], p[1], p[2], r * 1.05, seg=12)

def fut(L, x, y, h, r=0.09, haut=0.26, m=None, couche=False, feu=False):
    m = m or rnd.choice([M["rouille"], M["vert"], M["jaune"], M["plast"][1]])
    if couche:
        a, b = (x - haut / 2, y, h + r), (x + haut / 2, y, h + r)
        L.cyl(m, a, b, r, seg=16)
        for t in (0.2, 0.8):
            xx = a[0] + (b[0] - a[0]) * t
            L.cyl(M["rouille"], (xx - 0.008, y, h + r), (xx + 0.008, y, h + r), r * 1.04, seg=16)
        return
    L.cyl(m, (x, y, h), (x, y, h + haut), r, seg=16)
    for t in (0.25, 0.75):
        L.cyl(M["rouille"], (x, y, h + haut * t - 0.008), (x, y, h + haut * t + 0.008), r * 1.04, seg=16)
    L.cyl(M["acier"], (x, y, h + haut), (x, y, h + haut + 0.008), r * 0.98, seg=16)
    if feu:
        for i in range(5):
            L.sphere(M["feu"], x + rnd.uniform(-0.04, 0.04), y + rnd.uniform(-0.04, 0.04), h + haut + 0.03 + i * 0.025, (0.05 - i * 0.008,) * 3, seg=8)

def pneu(L, x, y, h, R=0.1, couche=True):
    if couche:
        L.torus(M["pneu"], x, y, h + 0.035, R - 0.035, 0.035, axe="Z", seg=18)
    else:
        L.torus(M["pneu"], x, y, h + R, R - 0.035, 0.035, axe="Y", seg=18)

def sac(L, x, y, h, s=1.0):
    m = M["sac"] if rnd.random() < 0.7 else M["sac_v"]
    L.sphere(m, x, y, h + 0.045 * s, (0.07 * s, 0.06 * s, 0.05 * s), seg=10, rot=(0, 0, rnd.uniform(0, 3)))
    L.sphere(m, x + 0.01 * s, y, h + 0.1 * s, (0.018 * s, 0.018 * s, 0.025 * s), seg=6)

def tas_ordures(L, x0, x1, y0, y1, h, haut=0.25, n=18):
    for i in range(n):
        x = rnd.uniform(x0, x1); y = rnd.uniform(y0, y1)
        k = (1 - abs((x - (x0 + x1) / 2) / ((x1 - x0) / 2 + 1e-3))) * haut
        r = rnd.random()
        if r < 0.45:
            sac(L, x, y, h + k * rnd.uniform(0.3, 0.9), rnd.uniform(0.8, 1.4))
        elif r < 0.6:
            L.cyl(rnd.choice(M["plast"]), (x, y, h + k * 0.5), (x + rnd.uniform(-0.04, 0.04), y + 0.02, h + k * 0.5 + 0.07), 0.018, seg=8)
        elif r < 0.75:
            L.box(M["carton"], x - 0.05, x + 0.05, y - 0.04, y + 0.04, h + k * 0.5, h + k * 0.5 + 0.07, rot=(rnd.uniform(-.4, .4), rnd.uniform(-.4, .4), rnd.uniform(0, 3)))
        elif r < 0.88:
            L.box(M["papier"], x - 0.03, x + 0.03, y - 0.03, y + 0.03, h + k * 0.6, h + k * 0.6 + 0.004, rot=(rnd.uniform(-.5, .5), 0, rnd.uniform(0, 3)))
        else:
            L.cyl(M["acier"], (x, y, h + k * 0.4), (x, y, h + k * 0.4 + 0.06), 0.017, seg=8)

def nid_rats(L, x, y, h, R=0.16):
    """Nid fait d'ordures et de chiffons, avec restes de nourriture."""
    for i in range(16):
        a = 2 * math.pi * i / 16 + rnd.uniform(-.1, .1)
        rr = R * rnd.uniform(0.75, 1.0)
        L.box(rnd.choice([M["chiffon"], M["papier"], M["carton"], M["tissu_r"]]), x + rr * math.cos(a) - 0.035, x + rr * math.cos(a) + 0.035,
              y + rr * math.sin(a) * 0.7 - 0.02, y + rr * math.sin(a) * 0.7 + 0.02, h, h + rnd.uniform(0.03, 0.07),
              rot=(rnd.uniform(-.4, .4), rnd.uniform(-.4, .4), a))
    L.sphere(M["chiffon"], x, y, h + 0.015, (R * 0.8, R * 0.55, 0.03), seg=12)
    for i in range(4):
        L.sphere(M["miette"], x + rnd.uniform(-R, R) * 0.6, y + rnd.uniform(-R, R) * 0.4, h + 0.04, (0.015, 0.01, 0.008), seg=6)
    L.cyl(M["trognon"], (x + R * 0.9, y, h), (x + R * 0.9, y, h + 0.03), 0.012, seg=8)

def griffes(L, x, y, h, s=1.0, sens=1):
    """Trois griffures paralleles sur une paroi (face vers la camera, y = paroi)."""
    for k in range(3):
        L.box(M["fissure"], x + k * 0.025 * s - 0.004, x + k * 0.025 * s + 0.004, y - 0.004, y, h, h + 0.16 * s,
              rot=(0, sens * 0.35, 0))

def graffiti(L, x, y, h, w=0.5, seed=0):
    """Tag abstrait sans texte : formes, fleches et anneaux de couleurs (marque du gang)."""
    r = random.Random(seed)
    c = r.sample(M["graff"], 3)
    for i in range(7):
        xx = x + r.uniform(-w / 2, w / 2); hh = h + r.uniform(-0.12, 0.12)
        L.box(c[i % 3], xx - r.uniform(0.03, 0.1), xx + r.uniform(0.03, 0.1), y - 0.003, y, hh - 0.012, hh + 0.012, rot=(0, r.uniform(-1, 1), 0))
    L.torus(c[0], x + w * 0.3, y - 0.004, h + 0.08, 0.06, 0.008, axe="Y", seg=16, seg2=4)
    # embleme : deux ailes autour d'une roue (motard)
    L.torus(c[1], x - w * 0.25, y - 0.004, h, 0.045, 0.01, axe="Y", seg=14, seg2=4)
    for s_ in (-1, 1):
        L.box(c[2], x - w * 0.25 + s_ * 0.06 - 0.05, x - w * 0.25 + s_ * 0.06 + 0.05, y - 0.003, y, h - 0.01, h + 0.012, rot=(0, s_ * 0.3, 0))

def fissures(L, x0, x1, y, h0, h1, n=6):
    for i in range(n):
        x = rnd.uniform(x0, x1); h = rnd.uniform(h0, h1)
        for k in range(rnd.randint(2, 4)):
            a = rnd.uniform(-1.2, 1.2); l = rnd.uniform(0.05, 0.14)
            L.box(M["fissure"], x - l / 2, x + l / 2, y - 0.003, y, h - 0.003, h + 0.003, rot=(0, a, 0))
            x += math.cos(a) * l * 0.9; h -= math.sin(a) * l * 0.9

def taches(L, x0, x1, y, h_haut, n=8, long=(0.2, 0.7)):
    for i in range(n):
        x = rnd.uniform(x0, x1); w = rnd.uniform(0.04, 0.16); l = rnd.uniform(*long)
        L.box(M["tache"], x - w / 2, x + w / 2, y - 0.002, y, h_haut - l, h_haut)
        L.box(M["tache"], x - w / 4, x + w / 4, y - 0.0025, y, h_haut - l * 1.3, h_haut - l)

def mousse(L, x0, x1, y0, y1, h, n=10):
    for i in range(n):
        L.sphere(M["mousse" if rnd.random() < 0.7 else "algue"], rnd.uniform(x0, x1), rnd.uniform(y0, y1), h,
                 (rnd.uniform(0.04, 0.12), rnd.uniform(0.03, 0.07), rnd.uniform(0.008, 0.02)), seg=8)

def armatures(L, x, y, h, n=4):
    for i in range(n):
        a = Vector((x + rnd.uniform(-0.08, 0.08), y + rnd.uniform(-0.05, 0.05), h))
        b = a + Vector((rnd.uniform(-0.1, 0.1), rnd.uniform(-0.06, 0.06), rnd.uniform(0.05, 0.16)))
        c = b + Vector((rnd.uniform(-0.06, 0.06), rnd.uniform(-0.03, 0.03), rnd.uniform(-0.03, 0.05)))
        L.cyl(M["rouille"], tuple(a), tuple(b), 0.005, seg=6)
        L.cyl(M["rouille"], tuple(b), tuple(c), 0.005, seg=6)

def cable_ronge(L, x0, x1, y, h, mou=0.12):
    pts = [(x0 + (x1 - x0) * t, y, h - mou * math.sin(math.pi * t)) for t in [k / 8 for k in range(9)]]
    for a, b in zip(pts, pts[1:]):
        L.cyl(M["cable"], a, b, 0.008, seg=6)
    # bout ronge : brins de cuivre
    for k in range(5):
        p = pts[-1]
        L.cyl(M["cuivre"], p, (p[0] + rnd.uniform(-0.03, 0.03), p[1] + rnd.uniform(-0.02, 0.02), p[2] - rnd.uniform(0.02, 0.05)), 0.0015, seg=4)

def lampe(x, y, h, desc, chaude=True, clignote=False, energie=30.0, zone="Z1"):
    """Lampe de chantier grillagee fixee au mur (y = mur)."""
    L = lot(zone, "Lampes")
    L.box(M["jaune" if chaude else "acier"], x - 0.04, x + 0.04, y - 0.02, y, h - 0.05, h + 0.05)
    L.cyl(M["ampoule" if chaude else "neon"], (x, y - 0.02, h), (x, y - 0.075, h), 0.028, seg=10)
    for k in range(4):
        a = k * math.pi / 2
        L.box(M["grille"], x + 0.034 * math.cos(a) - 0.003, x + 0.034 * math.cos(a) + 0.003, y - 0.085, y - 0.02,
              h + 0.034 * math.sin(a) - 0.003, h + 0.034 * math.sin(a) + 0.003)
    use("LUM")
    nom = f"EG_LUM_Lampe_{desc}" + ("_Clignote" if clignote else "")
    ld = bpy.data.lights.new(nom, "POINT")
    ld.color = hx("#ffa24a") if chaude else hx("#9fe6ff")
    ld.energy = energie; ld.shadow_soft_size = 0.05
    link(bpy.data.objects.new(nom, ld)).location = (x, y - 0.12, Z(h))

def neon(x, y, h, desc, zone, long=0.45, m="neon", couleur="#6fe8ff", energie=60.0):
    L = lot(zone, "Lampes")
    L.cyl(M[m], (x - long / 2, y - 0.04, h), (x + long / 2, y - 0.04, h), 0.016, seg=8)
    L.box(M["acier"], x - long / 2 - 0.03, x + long / 2 + 0.03, y - 0.03, y, h - 0.025, h + 0.025)
    use("LUM")
    ld = bpy.data.lights.new(f"EG_LUM_Neon_{desc}", "AREA")
    ld.color = hx(couleur); ld.energy = energie; ld.shape = "RECTANGLE"; ld.size = long; ld.size_y = 0.05
    lo = link(bpy.data.objects.new(f"EG_LUM_Neon_{desc}", ld))
    lo.location = (x, y - 0.1, Z(h)); lo.rotation_euler = (math.radians(90), 0, 0)

def garde_corps(L, x0, x1, top, y=Y_FRONT + 0.04):
    n = max(2, int((x1 - x0) / 0.25) + 1)
    for i in range(n):
        x = x0 + (x1 - x0) * i / (n - 1)
        L.box(M["rouge"], x - 0.008, x + 0.008, y - 0.008, y + 0.008, top, top + 0.13)
    L.box(M["rouge"], x0, x1, y - 0.011, y + 0.011, top + 0.12, top + 0.142)
    L.box(M["rouge"], x0, x1, y - 0.006, y + 0.006, top + 0.06, top + 0.072)

def echelle(L, x, h0, h1, desc, y=2.55, grimpe=True):
    for s_ in (-0.07, 0.07):
        L.box(M["rouge"], x + s_ - 0.009, x + s_ + 0.009, y - 0.01, y + 0.01, h0, h1 + 0.12)
    h = h0 + 0.06
    while h < h1 + 0.06:
        L.box(M["rouge"], x - 0.07, x + 0.07, y - 0.007, y + 0.007, h, h + 0.012)
        h += 0.07
    if grimpe:
        meca(f"EG_MECA_Echelle_{desc}", x, h0, w=0.2, hh=h1 - h0 + 0.1, kind="echelle")

def vanne(L, x, h, desc, role, y=2.45):
    L.torus(M["rouge"], x, y, h, 0.12, 0.016, axe="Y", seg=22)
    for a in range(3):
        t = a * 2 * math.pi / 3
        L.cyl(M["rouge"], (x, y, h), (x + 0.11 * math.cos(t), y, h + 0.11 * math.sin(t)), 0.008, seg=6)
    L.cyl(M["acier"], (x, y - 0.02, h), (x, y + 0.03, h), 0.032, seg=12)
    tuyau(L, [(x, y + 0.03, h), (x, y + 0.25, h), (x, y + 0.25, h + 0.9)], 0.045, M["tuyau_g"])
    meca(f"EG_MECA_Vanne_{desc}", x, h - 0.15, w=0.3, hh=0.3, kind="vanne", role=role)

def cascade(L, x, y_mur, h_top, h_bot, larg=0.16):
    L.cyl(M["rouille"], (x, y_mur, h_top), (x, y_mur - 0.22, h_top), 0.07, seg=14)
    L.torus(M["acier"], x, y_mur - 0.22, h_top, 0.07, 0.012, axe="Y", seg=14, seg2=6)
    for i in range(6):
        t0, t1 = i / 6, (i + 1) / 6
        z0 = h_top - (h_top - h_bot) * t0; z1 = h_top - (h_top - h_bot) * t1
        y0 = y_mur - 0.24 - 0.2 * math.sin(t0 * math.pi / 2); y1 = y_mur - 0.24 - 0.2 * math.sin(t1 * math.pi / 2)
        L.box(M["cascade"], x - larg / 2, x + larg / 2, min(y0, y1) - 0.01, max(y0, y1) + 0.01, z1, z0)
    L.torus(M["eau_c"], x, y_mur - 0.45, h_bot + 0.005, 0.13, 0.012, axe="Z", seg=16, seg2=5)

def porte_chaude(x, h, y, desc, zone):
    L = lot(zone, "Archi", "ARCHI")
    L.box(M["porte"], x - 0.22, x + 0.22, y - 0.005, y + 0.01, h, h + 0.5)
    for i in range(11):
        t = i * math.pi / 10
        L.box(M["pierre2"], x - 0.27 * math.cos(t) - 0.04, x - 0.27 * math.cos(t) + 0.04, y - 0.05, y, h + 0.5 + 0.24 * math.sin(t) - 0.04, h + 0.5 + 0.24 * math.sin(t) + 0.04)
    for s_ in (-1, 1):
        L.box(M["pierre2"], x + s_ * 0.27 - 0.04, x + s_ * 0.27 + 0.04, y - 0.05, y, h, h + 0.5)
    use("LUM")
    ld = bpy.data.lights.new(f"EG_LUM_Porte_{desc}", "POINT")
    ld.color = hx("#ff9b3d"); ld.energy = 20.0; ld.shadow_soft_size = 0.2
    link(bpy.data.objects.new(f"EG_LUM_Porte_{desc}", ld)).location = (x, y - 0.3, Z(h + 0.35))

def armoire(L, x, y, h, w=0.22, haut=0.4, m=None):
    m = m or M["vert"]
    L.box(m, x - w / 2, x + w / 2, y - 0.12, y, h, h + haut)
    L.box(M["acier"], x - w / 2 + 0.015, x - 0.005, y - 0.125, y - 0.12, h + 0.02, h + haut - 0.02)
    L.box(M["acier"], x + 0.005, x + w / 2 - 0.015, y - 0.125, y - 0.12, h + 0.02, h + haut - 0.02)
    for k in range(3):
        L.sphere(M["led_v"] if rnd.random() < 0.6 else M["led_r"], x - w / 2 + 0.04 + k * 0.025, y - 0.13, h + haut - 0.05, 0.007, seg=6)
    L.box(M["rayure"], x - w / 2, x + w / 2, y - 0.124, y - 0.121, h + haut - 0.02, h + haut)
    L.cyl(M["acier"], (x, y - 0.06, h + haut), (x, y - 0.06, h + haut + 0.6), 0.018, seg=8)   # gaine vers le plafond

def manometre(L, x, y, h):
    L.cyl(M["acier"], (x, y, h), (x, y - 0.03, h), 0.04, seg=14)
    L.cyl(M["cadran"], (x, y - 0.03, h), (x, y - 0.033, h), 0.033, seg=14)
    L.box(M["led_r"], x - 0.002, x + 0.002, y - 0.036, y - 0.034, h, h + 0.026, rot=(0, rnd.uniform(-1.2, 1.2), 0), pivot=(x, y - 0.035, h))

def poutre_i(L, x0, x1, y, h, m=None):
    m = m or M["rouille"]
    L.box(m, x0, x1, y - 0.06, y + 0.06, h - 0.008, h)
    L.box(m, x0, x1, y - 0.06, y + 0.06, h - 0.12, h - 0.112)
    L.box(m, x0, x1, y - 0.008, y + 0.008, h - 0.112, h - 0.008)
    for k in range(int((x1 - x0) / 0.12)):
        L.sphere(M["acier"], x0 + 0.06 + k * 0.12, y - 0.062, h - 0.004, 0.005, seg=6)

def poutre_y(L, x, y0, y1, h, m=None):
    """Poutre en I perpendiculaire au couloir (traverse la salle en profondeur) : bon point d'accroche visuel."""
    m = m or M["rouille"]
    L.box(m, x - 0.06, x + 0.06, y0, y1, h - 0.008, h)
    L.box(m, x - 0.06, x + 0.06, y0, y1, h - 0.12, h - 0.112)
    L.box(m, x - 0.008, x + 0.008, y0, y1, h - 0.112, h - 0.008)

def crochet_grappin(L, x, h, desc, sur="poutre"):
    """Point de grappin visible : anneau rouge sous une poutre / un tuyau / une chaine (calque GP en plus)."""
    grappin(x, h, desc)
    L.torus(M["rouge"], x, LANE, h, 0.045, 0.009, axe="Y", seg=16, seg2=6)
    L.cyl(M["acier"], (x, LANE, h + 0.045), (x, LANE, h + 0.14), 0.006, seg=6)
    if sur == "chaine":
        for k in range(10):
            L.torus(M["acier"], x, LANE, h + 0.17 + k * 0.05, 0.016, 0.004, axe="Y" if k % 2 else "X", seg=8, seg2=4)

def passerelle(L, x0, x1, top, garde=True, suspendue=False, haut_plafond=None):
    """Passerelle metallique en caillebotis (sur le couloir de jeu) : cadre, barreaux, supports."""
    L.box(M["jaune"], x0, x1, Y_FRONT, Y_FRONT + 0.04, top - 0.06, top)
    L.box(M["jaune"], x0, x1, 2.6, 2.64, top - 0.06, top)
    n = int((x1 - x0) / 0.04)
    for i in range(n):
        xx = x0 + 0.02 + i * 0.04
        L.box(M["grille"], xx - 0.006, xx + 0.006, Y_FRONT + 0.04, 2.6, top - 0.03, top - 0.005)
    L.box(M["grille"], x0, x1, Y_FRONT + 0.04, 2.6, top - 0.045, top - 0.04)
    if garde:
        garde_corps(L, x0 + 0.02, x1 - 0.02, top)
    k = max(2, int((x1 - x0) / 0.9) + 1)
    for i in range(k):
        xx = x0 + 0.05 + (x1 - x0 - 0.1) * i / (k - 1)
        if suspendue and haut_plafond:
            for yy in (Y_FRONT + 0.05, 2.58):
                L.cyl(M["acier"], (xx, yy, top), (xx, yy, haut_plafond), 0.006, seg=6)
        else:
            L.box(M["jaune"], xx - 0.015, xx + 0.015, 2.55, 2.62, top - 0.06, top - 0.06 + 0.01)
            L.cyl(M["jaune"], (xx, 2.6, top - 0.06), (xx, 2.9, top - 0.3), 0.012, seg=8)   # jambe de force vers le mur

def escalier(L, x0, x1, h0, h1, marches):
    for i in range(marches):
        t0 = i / marches
        xx = x0 + (x1 - x0) * t0; hh = h0 + (h1 - h0) * (i + 1) / marches
        L.box(M["grille"], xx, xx + (x1 - x0) / marches, Y_FRONT + 0.05, 2.55, hh - 0.015, hh)
        L.box(M["rayure"], xx, xx + (x1 - x0) / marches, Y_FRONT + 0.04, Y_FRONT + 0.05, hh - 0.015, hh)
    for yy in (Y_FRONT + 0.04, 2.56):
        a = Vector((x0, yy, h0)); b = Vector((x1, yy, h1))
        L.cyl(M["jaune"], tuple(a), tuple(b), 0.012, seg=8)

def caisse(L, x, y, h, s=0.12, cassee=False):
    m = M["palette"]
    for k in range(4):
        hh = h + k * s / 4
        if cassee and k == 2:
            continue
        L.box(m, x - s / 2, x + s / 2, y - s / 2, y - s / 2 + 0.008, hh + 0.004, hh + s / 4 - 0.004)
        L.box(m, x - s / 2, x + s / 2, y + s / 2 - 0.008, y + s / 2, hh + 0.004, hh + s / 4 - 0.004)
        for xx in (x - s / 2, x + s / 2 - 0.008):                               # 02/01/2027 : les deux bouts aussi (on voyait a travers)
            L.box(m, xx, xx + 0.008, y - s / 2, y + s / 2, hh + 0.004, hh + s / 4 - 0.004)
    for sx in (-1, 1):
        for sy in (-1, 1):
            L.box(m, x + sx * s / 2 - 0.012 * sx - 0.006, x + sx * s / 2 - 0.012 * sx + 0.006, y + sy * s / 2 - 0.006, y + sy * s / 2 + 0.006, h, h + s)
    L.box(m, x - s / 2, x + s / 2, y - s / 2, y + s / 2, h, h + 0.01)
    for k in range(4):                                                           # 02/01/2027 : couvercle (on marche dessus, la collision est pleine)
        L.box(m, x - s / 2, x + s / 2, y - s / 2 + k * s / 4 + 0.003, y - s / 2 + (k + 1) * s / 4 - 0.003, h + s - 0.012, h + s)

def debris(L, x0, x1, y0, y1, h, n=10, m=None):
    for i in range(n):
        s_ = rnd.uniform(0.03, 0.12)
        x = rnd.uniform(x0, x1); y = rnd.uniform(y0, y1)
        L.box(m or M["beton"], x - s_ / 2, x + s_ / 2, y - s_ / 2, y + s_ / 2, h, h + s_ * 0.7, rot=(rnd.uniform(-.5, .5), rnd.uniform(-.5, .5), rnd.uniform(0, 3)))

def flottants(L, x0, x1, top, n=8):
    for i in range(n):
        x = rnd.uniform(x0, x1); y = rnd.uniform(Y_FRONT + 0.1, 3.4)
        if rnd.random() < 0.6:
            L.cyl(rnd.choice(M["plast"]), (x, y, top + 0.005), (x + 0.07, y + rnd.uniform(-.03, .03), top + 0.012), 0.016, seg=8)
        else:
            L.cyl(rnd.choice([M["plast"][0], M["acier"], M["plast"][2]]), (x, y, top), (x + 0.045, y, top + 0.01), 0.014, seg=8)

def terre_dessus(x0, x1, h_plafond, zone):
    """Terre entre la voute et la chaussee, et trottoir qui prolonge la rue de Mathis (vue en coupe)."""
    L = lot(zone, "Terre", "ARCHI")
    L.box(M["terre"], x0, x1, Y_FRONT - 0.42, 5.2, h_plafond, -B - 0.06)
    L.box(M["trottoir"], x0, x1, Y_FRONT - 0.42, 5.2, -B - 0.06, -B)

# ================================================================== Z1 LE COLLECTEUR (99,5 -> 117,5)
z = "Z1"
A = lot(z, "Archi", "ARCHI", bevel=0.006)
D = lot(z, "Decor")
# --- grand tunnel voute : coque arrondie (profil en Y,h), nervures tous les 1,5 m, canal central et berge du fond
voute = [(4.55, 0.0), (4.55, 0.9), (4.45, 1.35), (4.2, 1.72), (3.8, 2.02), (3.3, 2.2), (2.7, 2.27), (2.1, 2.22), (1.6, 2.08), (1.3, 1.95)]
A.surface(M["panneau"], 99.0, 117.5, voute)
for i in range(13):
    x = 99.6 + i * 1.5
    prof = [(y - 0.05, h - 0.05) for y, h in voute[1:]]
    for (ya, ha), (yb, hb) in zip(prof, prof[1:]):
        A.cyl(M["beton"], (x, ya, ha), (x, yb, hb), 0.07, seg=8)
    A.box(M["beton"], x - 0.12, x + 0.12, 4.3, 4.55, -0.4, 0.95)                # pilier de la berge du fond
taches(A, 99.0, 117.5, 4.54, 1.0, n=26, long=(0.3, 0.9))
fissures(A, 99.0, 117.5, 4.54, 0.2, 0.9, n=12)
# berge du fond (quai de service) et canal central (de Y 2,55 a 3,9 tout du long)
A.box(M["beton_m"], 99.0, 117.5, 3.9, 4.55, -0.45, 0.0)
A.box(M["rayure"], 99.0, 117.5, 3.88, 3.92, -0.03, 0.0)
A.box(M["beton_m"], 99.0, 117.5, Y_FRONT - 0.42, 2.55, -1.2, -0.45)            # fond du canal cote couloir (sous les quais)
eau(99.0, 117.5, -0.18, "canal_fond", z, y1=3.9)                                # canal central (decor ; danger couvert par les GP)
mousse(D, 99.0, 117.5, 3.85, 3.95, -0.02, n=26)
mousse(D, 99.0, 117.5, 2.5, 2.6, -0.02, n=18)
# puits de la bouche d'egout (chute depuis la rue)
A.torus(M["pierre2"], 100.2, LANE, 1.95, 0.42, 0.05, axe="Z", seg=24)
for ya, yb in ((LANE - 0.5, LANE - 0.42), (LANE + 0.42, LANE + 0.5)):
    A.box(M["pierre2"], 99.75, 100.65, ya, yb, 1.95, -B - 0.02)
A.box(M["pierre2"], 99.75, 100.65, LANE + 0.42, LANE + 0.5, 1.95, -B - 0.02)
for i in range(int((-B - 2.1) / 0.18)):
    A.box(M["rouge"], 100.0, 100.4, LANE + 0.38, LANE + 0.42, 2.1 + i * 0.18, 2.12 + i * 0.18)
use("LUM")
ld = bpy.data.lights.new("EG_LUM_Puits_Rue", "SPOT"); ld.color = hx("#ffc98a"); ld.energy = 60.0; ld.spot_size = math.radians(35)
link(bpy.data.objects.new("EG_LUM_Puits_Rue", ld)).location = (100.2, LANE, F + 0.0)
rayon((100.2, LANE, 1.95), (100.2, LANE, 0.0), 0.32, 0.55)
terre_dessus(99.0, 99.75, 2.3, z); terre_dessus(100.65, 117.5, 2.3, z)

# --- quai d'arrivee
def quai(L, x0, x1, top=0.0, casse_d=False, casse_f=False):
    """Quai de service en beton sur le couloir de jeu (bordure claire, rayure, socle dans le canal)."""
    L.box(M["beton"], x0, x1, Y_FRONT, 2.55, top - 0.14, top)
    L.box(M["beton_m"], x0, x1, Y_FRONT - 0.02, 2.55, -1.2, top - 0.14)
    L.box(M["pierre2"], x0 - 0.005, x1 + 0.005, Y_FRONT - 0.03, Y_FRONT + 0.05, top - 0.03, top + 0.006)
    for xx in (x0, x1):
        if (xx == x0 and casse_d) or (xx == x1 and casse_f):
            armatures(D, xx, 2.1, top - 0.08, n=5)
            debris(D, xx - 0.15, xx + 0.15, Y_FRONT, 2.5, top - 0.25, n=4)

plat(99.5, 101.9, 0.0, "quai_d_arrivee")
quai(A, 99.0, 101.9, casse_f=True)
lampe(101.2, 3.9, 0.55, "Z1_arrivee", chaude=True, energie=35, zone=z)
tas_ordures(D, 100.7, 101.5, 1.75, 2.45, 0.0, haut=0.08, n=6)                    # quelques sacs tombes de la rue

# --- gros tuyau de drainage : ROUTE HAUTE (echelle a 101,15 ; dessus du tuyau h 1,12 de 101,1 a 106,4)
T = lot(z, "Tuyaux")
tuyau(T, [(101.05, LANE, 0.95), (106.45, LANE, 0.95)], 0.17, M["tuyau_g"], seg=20)
tuyau(T, [(106.45, LANE, 0.95), (106.75, LANE, 0.95), (106.75, 3.0, 0.95), (106.75, 4.5, 1.25)], 0.17, M["tuyau_g"], seg=20)
tuyau(T, [(101.05, LANE, 0.95), (100.85, LANE, 0.95), (100.85, 4.5, 0.95)], 0.17, M["tuyau_g"], seg=20)
plat(100.66, 101.07, 1.13, "coude_tuyau_1", bottom=0.77)                         # 30/12 : les coudes qui sortent du mur sont pleins
plat(106.45, 106.95, 1.13, "coude_tuyau_2", bottom=0.77)
for x in (102.2, 103.8, 105.4):                                                 # etriers suspendus a la voute
    T.cyl(M["acier"], (x, LANE - 0.17, 0.95), (x, LANE - 0.17, 2.2), 0.01, seg=6)
    T.cyl(M["acier"], (x, LANE + 0.17, 0.95), (x, LANE + 0.17, 2.2), 0.01, seg=6)
    T.torus(M["acier"], x, LANE, 0.95, 0.18, 0.012, axe="X", seg=18, seg2=6)
plat(101.1, 106.4, 1.12, "dessus_gros_tuyau", bottom=0.8)
echelle(A, 100.98, 0.0, 1.12, "Z1_tuyau", y=LANE + 0.2)
cle(106.2, 1.26, "Z1_bout_du_tuyau")
cable_ronge(D, 102.0, 103.4, 4.5, 1.5, mou=0.2)                                  # premier signe des rats : cable ronge
griffes(D, 104.6, 4.53, 0.45, 0.8)

# --- ROUTE BASSE : quai effondre, radeaux (objets tombes du camion)
eau(101.9, 104.9, -0.12, "quai_effondre", z)
radeau(102.25, 102.85, -0.05, "valise", z, "RT_Objet_Valise.002")
radeau(103.2, 103.85, -0.07, "tapis", z, "RT_Objet_Tapis")
plat(104.2, 104.6, 0.05, "dalle_tombee", bottom=-0.3)
A.box(M["beton"], 104.2, 104.6, Y_FRONT + 0.05, 2.5, -0.3, 0.05, rot=(0.12, 0.05, 0))
armatures(D, 104.4, 2.2, 0.0, n=3)
for x in (102.0, 103.0, 104.0):                                                  # morceaux de quai tombes dans l'eau
    D.box(M["beton"], x, x + 0.3, 1.7, 2.4, -0.35, -0.1, rot=(rnd.uniform(-.3, .3), rnd.uniform(-.3, .3), rnd.uniform(-.2, .2)))
flottants(D, 101.9, 104.9, -0.12, n=7)

# --- quai 2 et plateforme de maintenance
plat(104.9, 107.9, 0.0, "quai_2")
quai(A, 104.9, 107.9, casse_d=True)
plat(105.4, 105.7, 0.3, "caisse_outils", bottom=0.0)
caisse(D, 105.55, LANE, 0.0, s=0.3)
D.box(M["plast"][0], 105.3, 105.5, 2.35, 2.5, 0.0, 0.07)                        # caisse a outils
D.box(M["acier"], 105.6, 105.82, 2.38, 2.42, 0.0, 0.012, rot=(0, 0, 0.6))     # cle a molette
plat(106.0, 107.6, 0.55, "plateforme_maintenance", bottom=0.47)
passerelle(D, 106.0, 107.6, 0.55)
armoire(D, 107.2, 2.95, 0.55, w=0.24, haut=0.34)
manometre(D, 106.4, 2.6, 0.78)
lampe(106.8, 4.5, 0.85, "Z1_maintenance", chaude=True, energie=40, zone=z)

# --- traversee du canal : grappin sous une poutre, palette, futs, bout de tuyau
eau(107.9, 110.85, -0.12, "traversee_canal", z)
P = lot(z, "Poutres")
poutre_y(P, 108.5, 1.5, 4.55, 1.42)
crochet_grappin(P, 108.5, 1.25, "poutre_canal")
radeau(108.2, 108.6, -0.05, "fut", z, genre="fut")
radeau(108.95, 109.6, -0.06, "palette", z, genre="palette")
cle(109.3, 0.6, "Z1_au_dessus_du_canal")
plat(109.95, 110.5, 0.12, "bout_de_tuyau", bottom=-0.4)
tuyau(T, [(110.5, LANE, -0.05), (109.95, LANE, -0.05), (109.95, 4.5, -0.05)], 0.17, M["rouille"], seg=18)
flottants(D, 107.9, 110.85, -0.12, n=8)

# --- grand quai : bouche de drainage, corniches, ALCOVE CACHEE derriere une grille cassee
plat(110.85, 117.5, 0.0, "grand_quai")
quai(A, 110.85, 117.5, casse_d=True)
A.cyl(M["beton"], (112.0, 4.56, 0.85), (112.0, 4.2, 0.85), 0.55, seg=24)           # bouche de drainage geante
A.cyl(M["fissure"], (112.0, 4.25, 0.85), (112.0, 4.19, 0.85), 0.46, seg=24)
for k in range(7):
    A.box(M["grille"], 111.62 + k * 0.12, 111.64 + k * 0.12, 4.17, 4.19, 0.4, 1.3 - abs(k - 3) * 0.08)
cascade(D, 112.0, 4.25, 0.5, -0.18, larg=0.5)
taches(D, 111.5, 112.5, 4.17, 0.4, n=5, long=(0.2, 0.4))
mousse(D, 111.3, 112.7, 3.9, 4.15, 0.0, n=12)
plat(112.6, 113.3, 0.4, "corniche_1", bottom=0.0)
A.box(M["beton"], 112.6, 113.3, Y_FRONT + 0.1, 2.6, 0.0, 0.4)
plat(113.6, 115.2, 0.75, "corniche_2", bottom=0.6)
plat(113.6, 113.75, 0.6, "corniche_2_mur", bottom=0.0)                           # 02/01/2027 : on traversait le mur vertical
A.box(M["beton"], 113.6, 115.2, Y_FRONT + 0.1, 2.7, 0.6, 0.75)
A.box(M["beton"], 113.6, 113.75, Y_FRONT + 0.1, 2.7, 0.0, 0.6)
plat(114.35, 115.2, 1.13, "plafond_alcove", bottom=0.98)
A.box(M["beton"], 114.35, 115.2, Y_FRONT + 0.1, 2.75, 0.98, 1.13)
for k in range(6):                                                               # grille cassee devant l'alcove
    D.box(M["grille"], 114.4 + k * 0.05, 114.41 + k * 0.05, Y_FRONT + 0.12, Y_FRONT + 0.14, 0.75, 0.98 - (0.12 if k in (2, 3) else 0),
          rot=((0.3 if k == 3 else 0), 0, 0))
cle(114.95, 0.85, "Z1_alcove_cachee")
nid_rats(D, 114.8, 2.5, 0.75, R=0.12)
griffes(D, 113.9, 2.69, 0.78, 0.7)
lampe(114.9, 2.74, 0.93, "Z1_alcove_Clignote", chaude=True, clignote=True, energie=10, zone=z)
# passage sous un tuyau qui traverse la salle
plat(115.6, 116.4, 0.9, "tuyau_traversant", bottom=0.3)
tuyau(T, [(116.0, 1.3, 0.6), (116.0, 4.55, 0.6)], 0.3, M["rouille"], seg=24)
lampe(116.9, 4.5, 0.6, "Z1_sortie", chaude=True, energie=35, zone=z)
tas_ordures(D, 116.5, 117.3, 2.6, 3.8, 0.0, haut=0.1, n=8)
for i, x in enumerate((103.0, 109.0, 113.5)):
    neon(x, 4.54, 1.15, f"Z1_{i}", z)
porte_chaude(117.25, 0.0, 2.95, "Z1_vers_Z2", z)
plat(117.45, 117.55, 2.3, "cloison_Z1_Z2", bottom=0.55)                            # 02/01/2027 : solide aussi
A.box(M["beton"], 117.45, 117.55, Y_FRONT - 0.3, 4.55, 0.55, 2.3)                # cloison entre les salles (au-dessus de la porte)
meca("EG_MECA_Passage_Z1_Z2", 117.5, 0.0, w=0.1, hh=0.6, kind="passage", vers="LA STATION DE POMPAGE")

# ================================================================== Z2 LA STATION DE POMPAGE (117,5 -> 134)
z = "Z2"
A = lot(z, "Archi", "ARCHI", bevel=0.006)
D = lot(z, "Decor"); T = lot(z, "Tuyaux"); P = lot(z, "Poutres"); MA = lot(z, "Machines")
# salle rectangulaire : mur de panneaux avec bande peinte, plafond a poutres, sol en beton peint
A.box(M["panneau"], 117.5, 134.0, 3.6, 3.8, -0.2, 2.1)
A.box(M["vert"], 117.5, 134.0, 3.58, 3.6, -0.2, 0.45)
A.box(M["rayure"], 117.5, 134.0, 3.575, 3.6, 0.45, 0.5)
A.box(M["beton"], 117.5, 134.0, Y_FRONT - 0.3, 3.8, 2.1, 2.3)
for i in range(12):
    poutre_y(P, 118.0 + i * 1.4, Y_FRONT - 0.3, 3.6, 2.1)
poutre_i(P, 117.5, 134.0, 3.45, 1.85)
taches(A, 117.5, 134.0, 3.575, 2.05, n=22)
fissures(A, 117.5, 134.0, 3.575, 0.6, 1.9, n=10)
terre_dessus(117.5, 134.0, 2.3, z)
for i, x in enumerate((119.5, 123.5, 127.5, 131.5)):
    neon(x, 3.57, 1.6, f"Z2_{i}", z, long=0.6)
# sol (aux deux bouts ; au milieu, la fosse de la pompe noyee)
plat(117.5, 124.6, 0.0, "sol_entree")
A.box(M["beton_m"], 117.5, 124.6, Y_FRONT - 0.3, 3.6, -1.2, 0.0)
A.box(M["rayure"], 117.5, 124.6, Y_FRONT - 0.3, Y_FRONT - 0.26, -0.03, 0.0)
plat(127.6, 134.0, 0.0, "sol_sortie")
A.box(M["beton_m"], 127.6, 134.0, Y_FRONT - 0.3, 3.6, -1.2, 0.0)
A.box(M["rayure"], 127.6, 134.0, Y_FRONT - 0.3, Y_FRONT - 0.26, -0.03, 0.0)

def pompe(L, x, h, r=0.32, haut=0.62, y=LANE):
    L.cyl(M["vert"], (x, y, h), (x, y, h + haut), r, seg=24)
    for t in (0.1, 0.5, 0.9):
        L.cyl(M["acier"], (x, y, h + haut * t - 0.015), (x, y, h + haut * t + 0.015), r * 1.06, seg=24)
    L.cyl(M["acier"], (x, y, h + haut), (x, y, h + haut + 0.02), r * 0.9, seg=24)
    L.box(M["vert"], x - 0.12, x + 0.12, y + 0.15, y + 0.45, h + haut, h + haut + 0.2)      # moteur sur le dessus (au fond)
    for k in range(6):
        L.box(M["acier"], x - 0.13, x + 0.13, y + 0.17 + k * 0.045, y + 0.18 + k * 0.045, h + haut, h + haut + 0.21)
    L.box(M["rayure"], x - r, x + r, y - r - 0.002, y - r + 0.01, h + haut - 0.04, h + haut - 0.02)
    manometre(L, x + r * 0.7, y - r * 0.75, h + haut * 0.7)

# pompe 1 (marche), passerelle A, jets au sol, vanne sur la passerelle
plat(119.1, 119.4, 0.3, "caisses", bottom=0.0)
caisse(D, 119.25, LANE, 0.0, s=0.3); caisse(D, 119.1, 2.6, 0.0, s=0.22, cassee=True)
plat(119.8, 120.4, 0.62, "pompe_1", bottom=0.0)
pompe(MA, 120.1, 0.0)
tuyau(T, [(120.1, 2.45, 0.3), (120.1, 3.5, 0.3), (120.1, 3.5, 2.0)], 0.07, M["vert"], colliers=3.6)
plat(120.6, 124.6, 0.72, "passerelle_A", bottom=0.66)
passerelle(D, 120.6, 124.6, 0.72, suspendue=True, haut_plafond=1.98)
vanne(D, 120.85, 0.95, "Z2", "jets", y=2.55)
for i, x in enumerate((121.8, 123.0)):                                          # tuyaux casses au sol : jets de vapeur
    meca(f"EG_MECA_Jet_{i + 1}", x, 0.0, w=0.14, hh=0.6, kind="jet", periode=2.4, decalage=1.2 * i)
    T.cyl(M["rouille"], (x, LANE + 0.1, -0.05), (x, LANE + 0.1, 0.08), 0.05, seg=12)
    T.cyl(M["rouille"], (x, LANE + 0.1, 0.08), (x + 0.04, LANE + 0.06, 0.14), 0.05, seg=12)
    armatures(D, x, LANE + 0.1, 0.12, n=2)
    tuyau(T, [(x, LANE + 0.1, -0.05), (x, 3.5, -0.05), (x, 3.5, 0.5)], 0.05, M["tuyau_g"])
cle(122.4, 0.12, "Z2_entre_les_jets")
for k in range(3):
    armoire(MA, 121.2 + k * 0.35, 3.58, 0.0, w=0.26, haut=0.48, m=[M["vert"], M["acier"], M["vert"]][k])
cable_ronge(D, 121.0, 122.2, 3.45, 1.3, mou=0.18)
griffes(D, 122.6, 3.575, 0.55)
lampe(122.4, 3.57, 0.95, "Z2_jets_Clignote", chaude=True, clignote=True, energie=30, zone=z)
# fosse de la pompe noyee : futs flottants (route basse), poutre a grappin (route haute)
eau(124.6, 127.6, -0.15, "fosse_noyee", z, y1=3.6)
A.box(M["beton_m"], 124.6, 127.6, Y_FRONT - 0.3, 3.6, -1.2, -0.55)
radeau(125.0, 125.45, -0.05, "fut_1", z, genre="fut")
radeau(125.85, 126.3, -0.05, "fut_2", z, genre="fut")
radeau(126.75, 127.25, -0.05, "pneu", z, genre="pneu")
MA.cyl(M["rouille"], (126.0, 3.1, -0.6), (126.0, 3.1, -0.05), 0.35, seg=20)         # vieille pompe noyee (decor)
flottants(D, 124.6, 127.6, -0.15, n=8)
crochet_grappin(P, 125.4, 1.45, "poutre_fosse")
poutre_i(P, 124.4, 126.6, LANE, 1.66)
plat(126.4, 129.2, 1.15, "passerelle_B", bottom=1.09)
passerelle(D, 126.4, 129.2, 1.15, suspendue=True, haut_plafond=1.98)
plat(128.3, 128.7, 1.55, "armoire_passerelle", bottom=1.15)
armoire(MA, 128.5, LANE + 0.2, 1.15, w=0.4, haut=0.4, m=M["acier"])
caisse(D, 128.5, LANE - 0.08, 1.15, s=0.4)       # 02/01/2027 : une caisse devant l'armoire, sur le couloir (sa collision)
cle(128.5, 1.72, "Z2_sur_l_armoire")
armoire(MA, 127.0, 2.6, 1.15, w=0.24, haut=0.36)
lampe(127.8, 3.57, 1.45, "Z2_passerelle", chaude=True, energie=35, zone=z)
# pompe 2 couchee, reseau vertical de tuyaux et vanne-plateforme
plat(128.4, 129.6, 0.6, "pompe_2", bottom=0.0)
MA.cyl(M["vert"], (128.4, LANE, 0.3), (129.6, LANE, 0.3), 0.3, seg=24)
for x in (128.5, 129.0, 129.5):
    MA.cyl(M["acier"], (x - 0.015, LANE, 0.3), (x + 0.015, LANE, 0.3), 0.32, seg=24)
MA.box(M["acier"], 128.4, 129.6, LANE - 0.25, LANE + 0.25, 0.0, 0.06)
plat(130.4, 130.9, 0.95, "plateforme_vannes", bottom=0.85)
MA.box(M["grille"], 130.4, 130.9, Y_FRONT + 0.05, 2.6, 0.85, 0.95)
tuyau(T, [(130.5, 3.5, 0.0), (130.5, 3.5, 2.0)], 0.06, M["tuyau"], colliers=3.6)
tuyau(T, [(130.8, 3.5, 0.0), (130.8, 3.5, 2.0)], 0.06, M["tuyau"], colliers=3.6)
tuyau(T, [(129.6, LANE, 0.3), (130.15, LANE, 0.3), (130.15, 3.3, 0.3), (130.5, 3.3, 0.3)], 0.08, M["vert"])
plat(129.6, 130.25, 0.39, "tuyau_pompe_2", bottom=0.0)                           # 30/12 : on traversait ce tuyau
MA.box(M["acier"], 129.85, 130.0, LANE - 0.06, LANE + 0.06, 0.0, 0.22)            # son pied
tuyau(T, [(130.5, 3.5, 1.4), (131.6, 3.5, 1.4), (131.6, 3.5, 2.0)], 0.06, M["tuyau"])
for h in (0.5, 1.15, 1.7):
    D.torus(M["rouge"], 130.65, 3.35, h, 0.07, 0.01, axe="Y", seg=16, seg2=5)
manometre(D, 130.3, 3.4, 1.2); manometre(D, 131.0, 3.4, 0.7)
cle(130.65, 1.12, "Z2_plateforme_vannes")
# escalier metallique et conduit d'aeration etroit vers la decharge
plat(131.2, 131.6, 0.15, "marche_1", bottom=0.0); plat(131.6, 132.0, 0.3, "marche_2", bottom=0.0); plat(132.0, 132.4, 0.45, "marche_3", bottom=0.0)
escalier(D, 131.2, 132.4, 0.0, 0.45, 3)
plat(132.4, 134.0, 0.45, "palier_conduit", bottom=0.0)
A.box(M["beton"], 132.4, 134.0, Y_FRONT, 2.6, 0.0, 0.45)
plat(133.0, 134.0, 1.0, "conduit_plafond", bottom=0.74)
D.box(M["acier"], 133.0, 134.0, Y_FRONT + 0.15, 2.5, 0.74, 1.0)      # 02/01/2027 : aussi epais que sa collision
D.box(M["acier"], 133.0, 134.0, 2.46, 2.5, 0.45, 0.78)
for k in range(6):
    D.box(M["grille"], 133.02 + k * 0.17, 133.04 + k * 0.17, 2.44, 2.46, 0.45, 0.74)
nid_rats(D, 133.6, 2.3, 0.45, R=0.1)
porte_chaude(133.7, 0.45, 3.58, "Z2_vers_Z3", z)
meca("EG_MECA_Passage_Z2_Z3", 134.0, 0.45, w=0.1, hh=0.6, kind="passage", vers="L'ATELIER DE RAZOR")

# --- briques pleines (visuel = collision)
def conteneur_plein(L, x0, x1, top, m, desc):
    """Bloc de conteneur rouille : caisse a nervures, rebord, quelques ordures dessus. Plein du sol au dessus."""
    plat(x0, x1, top, desc, bottom=0.0)
    L.box(m, x0 + 0.01, x1 - 0.01, LANE - 0.32, LANE + 0.32, 0.0, top - 0.03)
    L.box(M["acier"], x0, x1, LANE - 0.34, LANE + 0.34, top - 0.03, top)
    for i in range(int((x1 - x0) / 0.09)):
        xx = x0 + 0.06 + i * 0.09
        L.box(m, xx - 0.012, xx + 0.012, LANE - 0.335, LANE - 0.32, 0.02, top - 0.05)
    L.box(M["rayure"], x0 + 0.02, x1 - 0.02, LANE - 0.336, LANE - 0.334, top - 0.1, top - 0.06)

def caisse_pleine(L, x0, x1, h0, h1, desc=None):
    """Grosse caisse en bois cloutee (planches, cadre, croisillon). Avec desc : plateforme pleine."""
    if desc:
        plat(x0, x1, h1, desc, bottom=h0)
    L.box(M["palette"], x0 + 0.015, x1 - 0.015, LANE - 0.27, LANE + 0.27, h0, h1 - 0.005)
    for hh in (h0, h1 - 0.035):
        L.box(M["bois_p"], x0, x1, LANE - 0.285, LANE + 0.285, hh, hh + 0.035)
    for xx in (x0, x1 - 0.035):
        L.box(M["bois_p"], xx, xx + 0.035, LANE - 0.285, LANE + 0.285, h0, h1)
    a = math.atan2(h1 - h0, x1 - x0)
    L.box(M["bois_p"], x0, x1, LANE - 0.29, LANE - 0.28, (h0 + h1) / 2 - 0.016, (h0 + h1) / 2 + 0.016, rot=(0, -a, 0))

def pile_pneus(L, x0, x1, top, desc):
    plat(x0, x1, top, desc, bottom=0.0)
    R = (x1 - x0) / 2; xm = (x0 + x1) / 2
    n = max(2, round(top / 0.068))                                  # pneus jointifs (0,07 de haut chacun)
    for k in range(n):
        pneu(L, xm + rnd.uniform(-0.015, 0.015), LANE + rnd.uniform(-0.02, 0.02), k * top / n, R=R)
        L.cyl(M["pneu"], (xm, LANE, k * top / n), (xm, LANE, (k + 1) * top / n), R - 0.07, seg=16)   # coeur plein

def passerelle_suspendue(L, x0, x1, top, desc):
    """Caillebotis suspendu au pont roulant par 4 chaines ; le rat passe dessous (0,92 de haut)."""
    plat(x0, x1, top, desc, bottom=top - 0.06)
    L.box(M["jaune"], x0, x1, LANE - 0.3, LANE - 0.27, top - 0.06, top)
    L.box(M["jaune"], x0, x1, LANE + 0.27, LANE + 0.3, top - 0.06, top)
    for xx in (x0, x1 - 0.03):
        L.box(M["jaune"], xx, xx + 0.03, LANE - 0.3, LANE + 0.3, top - 0.06, top)
    for i in range(int((x1 - x0) / 0.04)):
        xx = x0 + 0.03 + i * 0.04
        L.box(M["grille"], xx - 0.006, xx + 0.006, LANE - 0.27, LANE + 0.27, top - 0.03, top - 0.005)
    L.box(M["rayure"], x0, x1, LANE - 0.305, LANE - 0.3, top - 0.05, top - 0.01)
    for xx in (x0 + 0.06, x1 - 0.06):
        for yy in (LANE - 0.26, LANE + 0.26):
            for k in range(int((2.55 - top) / 0.05)):
                L.torus(M["acier"], xx, yy, top + 0.03 + k * 0.05, 0.014, 0.0035, axe="Y" if k % 2 else "X", seg=8, seg2=4)


# ================================================================== ZR L'ATELIER DE RAZOR (134 -> 144) : arene du 1er sous-boss
# Ajoute le 31/12/2026 (3 zones de Rafael : RAZOR, BRUISER, RAT KING). Prolonge la station de pompage : atelier ou le gang
# aiguise ses lames. Gabarit d'arene commun aux sous-boss (comme le repaire) : sol degage de 3,2 m au centre pour les charges ;
# de chaque cote pneus (0,34) -> etabli ou caisses (0,62 / 0,66) -> passerelle suspendue (0,95 / 0,98) d'ou l'on retombe sur la
# tete du sous-boss ; deux crochets de grappin au-dessus du centre pour passer d'une passerelle a l'autre.
z = "ZR"
A = lot(z, "Archi", "ARCHI", bevel=0.006)
D = lot(z, "Decor"); P = lot(z, "Poutres"); MA = lot(z, "Machines"); O = lot(z, "Ordures")
A.box(M["panneau"], 134.0, 144.0, 3.6, 3.8, -0.2, 2.5)
A.box(M["rouge"], 134.0, 144.0, 3.58, 3.6, -0.2, 0.45)
A.box(M["rayure"], 134.0, 144.0, 3.575, 3.6, 0.45, 0.5)
A.box(M["beton"], 134.0, 144.0, Y_FRONT - 0.3, 3.8, 2.5, 2.7)
for i in range(7):
    poutre_y(P, 134.6 + i * 1.45, Y_FRONT - 0.3, 3.6, 2.5)
poutre_i(P, 134.0, 144.0, 3.45, 2.25)
taches(A, 134.0, 144.0, 3.575, 2.45, n=14)
fissures(A, 134.0, 144.0, 3.575, 0.6, 2.3, n=6)
terre_dessus(134.0, 144.0, 2.7, z)
plat(134.0, 144.0, 0.0, "sol_atelier_razor")
A.box(M["beton_m"], 134.0, 144.0, Y_FRONT - 0.3, 3.6, -1.2, 0.0)
A.box(M["rayure"], 134.0, 144.0, Y_FRONT - 0.3, Y_FRONT - 0.26, -0.03, 0.0)

def lame(L, x, y, h, R, dents=14, axe="Y"):
    """Lame de scie circulaire (decor) : disque chrome, moyeu rouge, dents."""
    if axe == "Y":
        L.cyl(M["chrome"], (x, y, h), (x, y - 0.012, h), R, seg=28)
        L.cyl(M["rouge"], (x, y - 0.013, h), (x, y - 0.02, h), R * 0.22, seg=12)
        for k in range(dents):
            a = k * 2 * math.pi / dents
            cx, ch = x + R * math.cos(a), h + R * math.sin(a)
            L.box(M["acier"], cx - 0.012, cx + 0.012, y - 0.011, y - 0.001, ch - 0.012, ch + 0.012, rot=(0, -a, 0))
    else:                                                            # couchee (sur un etabli)
        L.cyl(M["chrome"], (x, y, h), (x, y, h + 0.01), R, seg=28)
        L.cyl(M["rouge"], (x, y, h + 0.01), (x, y, h + 0.016), R * 0.22, seg=12)

def etabli_plein(L, x0, x1, top, desc):
    """Etabli plein (visuel = collision) : caisson a tiroirs, plateau de bois, etau, lame couchee."""
    plat(x0, x1, top, desc, bottom=0.0)
    L.box(M["vert"], x0 + 0.01, x1 - 0.01, LANE - 0.28, LANE + 0.28, 0.0, top - 0.05)
    for k in range(3):
        hh = 0.06 + k * (top - 0.12) / 3
        L.box(M["acier"], x0 + 0.05, x1 - 0.05, LANE - 0.285, LANE - 0.28, hh + 0.02, hh + (top - 0.12) / 3 - 0.02)
        L.box(M["chrome"], (x0 + x1) / 2 - 0.05, (x0 + x1) / 2 + 0.05, LANE - 0.3, LANE - 0.285, hh + 0.07, hh + 0.09)
    L.box(M["bois_p"], x0, x1, LANE - 0.31, LANE + 0.31, top - 0.05, top)
    L.box(M["acier"], x1 - 0.18, x1 - 0.06, LANE + 0.12, LANE + 0.26, top, top + 0.07)      # etau (au fond, hors couloir)
    lame(L, x0 + 0.2, LANE + 0.18, top + 0.001, 0.09, axe="Z")

# --- entree (134 -> 134,8) puis l'arene ; a gauche : pneus, etabli, passerelle
pile_pneus(O, 134.8, 135.25, 0.34, "razor_pneus_g")
etabli_plein(MA, 135.25, 135.95, 0.62, "razor_etabli_g")
passerelle_suspendue(D, 136.3, 137.3, 0.95, "razor_passerelle_g")
# a droite (symetrique)
passerelle_suspendue(D, 140.5, 141.5, 0.95, "razor_passerelle_d")
etabli_plein(MA, 141.85, 142.55, 0.62, "razor_etabli_d")
pile_pneus(O, 142.55, 143.0, 0.34, "razor_pneus_d")
# rail au-dessus du centre : deux crochets (1,6) pour traverser au-dessus de Razor
P.box(M["jaune"], 136.1, 141.7, LANE - 0.09, LANE + 0.09, 2.25, 2.35)
P.box(M["rayure"], 136.1, 141.7, LANE - 0.095, LANE - 0.09, 2.25, 2.35)
for x in (138.3, 139.5):
    P.box(M["acier"], x - 0.08, x + 0.08, LANE - 0.11, LANE + 0.11, 2.15, 2.25)
    crochet_grappin(P, x, 1.6, f"razor_rail_{'g' if x < 139 else 'd'}", sur="chaine")
# l'atelier contre le mur du fond : touret a meuler et ses etincelles, ratelier de lames, toles, lames geantes au mur
for x, h, R in ((135.4, 1.45, 0.34), (138.9, 1.55, 0.42), (142.4, 1.45, 0.34)):
    lame(D, x, 3.57, h, R, dents=20)
for i in range(6):
    lame(D, 136.6 + i * 0.75, 3.55, 0.9 + 0.12 * (i % 2), 0.12, dents=10)
D.box(M["acier"], 136.4, 141.2, 3.5, 3.56, 0.72, 0.76)                         # ratelier
MA.box(M["vert"], 139.6, 140.2, 3.0, 3.45, 0.0, 0.55)                          # touret a meuler
MA.cyl(M["pierre2"], (139.9, 2.95, 0.75), (139.9, 3.05, 0.75), 0.16, seg=24)
MA.cyl(M["acier"], (139.9, 3.05, 0.75), (139.9, 3.45, 0.75), 0.03, seg=10)
for k in range(10):                                                            # gerbe d'etincelles (emissif)
    a = rnd.uniform(-0.6, 0.4); L_ = rnd.uniform(0.06, 0.3)
    D.box(M["feu"], 139.75 - L_ * math.cos(a) - 0.004, 139.75 - L_ * math.cos(a) + 0.004, 2.93, 2.94,
          0.68 + L_ * math.sin(a) - 0.004, 0.68 + L_ * math.sin(a) + 0.004)
for x in (134.5, 143.3):                                                       # piles de toles
    for k in range(8):
        D.box(M["rouille"], x - 0.25 + rnd.uniform(-.03, .03), x + 0.25, 3.1, 3.5, k * 0.025, k * 0.025 + 0.02, rot=(0, 0, rnd.uniform(-.1, .1)))
for k in range(3):
    graffiti(D, 135.2 + k * 3.2, 3.574, rnd.uniform(1.4, 2.0), w=0.7, seed=40 + k)
    griffes(D, 136.4 + k * 3.0, 3.574, rnd.uniform(0.3, 0.9), 1.4, sens=rnd.choice((-1, 1)))
cable_ronge(D, 134.0, 137.0, 3.5, 2.0)
nid_rats(D, 143.0, 3.3, 0.0, R=0.18)
lampe(135.0, 3.58, 1.9, "ZR_entree", chaude=True, clignote=True, energie=35, zone=z)
lampe(143.0, 3.58, 1.9, "ZR_sortie", chaude=True, energie=35, zone=z)
neon(138.9, 3.57, 2.1, "ZR_lames", z, long=1.2, m="neon_o", couleur="#ff7a1f", energie=90)
use("LUM")
ld = bpy.data.lights.new("EG_LUM_Arene_Razor", "SPOT"); ld.color = hx("#ffd0a0"); ld.energy = 90.0; ld.spot_size = math.radians(70)
lo = link(bpy.data.objects.new("EG_LUM_Arene_Razor", ld)); lo.location = (138.9, LANE - 0.2, Z(2.4))
meca("EG_MECA_Arene_Razor", 138.9, 0.0, w=8.6, hh=2.0, kind="arene", entree=134.7, sortie=143.2, boss="RAZOR")
meca("EG_MECA_SousBoss_Razor", 139.6, 0.0, w=0.3, hh=0.3, kind="sous_boss", nom="RAZOR", force=1.0)
meca("EG_MECA_Passage_ZR_Z3", 144.0, 0.0, w=0.1, hh=0.6, kind="passage", vers="LA DÉCHARGE")

_etat_z34 = debut_decalage()          # Z3 et Z4 gardent leur code, decales de +10 m (fin_decalage apres Z4)

# ================================================================== Z3 LA DECHARGE (134 -> 150)
z = "Z3"
A = lot(z, "Archi", "ARCHI", bevel=0.006)
D = lot(z, "Decor"); O = lot(z, "Ordures"); T = lot(z, "Tuyaux"); P = lot(z, "Poutres")
# vieux tunnel de briques (plus bas, plus sale), bande de carrelage au mur, voute qui s'est effondree au-dessus de 143-145
v3 = [(3.9, 0.0), (3.9, 1.0), (3.75, 1.4), (3.4, 1.7), (2.9, 1.86), (2.3, 1.88), (1.8, 1.78), (1.4, 1.62)]
for x0, x1 in ((134.0, 142.9), (145.7, 150.0)):
    A.surface(M["brique"], x0, x1, v3)
A.box(M["carrelage"], 134.0, 150.0, 3.86, 3.88, 0.05, 0.45)
A.box(M["brique"], 134.0, 150.0, 3.88, 4.1, -0.3, 1.0)
taches(A, 134.0, 150.0, 3.855, 0.95, n=30, long=(0.2, 0.8))
fissures(A, 134.0, 150.0, 3.855, 0.1, 0.9, n=14)
terre_dessus(134.0, 150.0, 2.0, z)
# trou dans la voute (effondrement) : terre, racines, gravats et rayon de lumiere d'une grille de rue
A.box(M["terre"], 142.9, 145.7, Y_FRONT - 0.3, 3.9, 1.9, 2.0)
for i in range(10):
    x = rnd.uniform(143.0, 145.6)
    D.cyl(M["bois_p"], (x, rnd.uniform(2.2, 3.6), 1.95), (x + rnd.uniform(-.1, .1), rnd.uniform(2.2, 3.6), 1.95 - rnd.uniform(0.15, 0.45)), 0.006, seg=5)
debris(D, 142.9, 145.7, 2.6, 3.8, 0.0, n=16, m=M["brique"])
rayon((144.3, 2.6, 1.95), (144.6, 2.4, 0.0), 0.25, 0.5)
use("LUM")
ld = bpy.data.lights.new("EG_LUM_Effondrement", "SPOT"); ld.color = hx("#b8d6ff"); ld.energy = 45.0; ld.spot_size = math.radians(40)
link(bpy.data.objects.new("EG_LUM_Effondrement", ld)).location = (144.3, 2.6, Z(1.9))
# entree : sol
plat(134.0, 136.2, 0.0, "entree_decharge")
A.box(M["beton_m"], 134.0, 140.0, Y_FRONT - 0.3, 3.9, -1.2, 0.0)
A.box(M["beton_m"], 134.0, 134.05, Y_FRONT - 0.3, 3.9, 0.0, 0.45)
lampe(134.8, 3.85, 0.7, "Z3_entree", chaude=True, energie=40, zone=z)

def conteneur(L, x0, x1, h, ouvert=True):
    L.box(M["vert"], x0, x1, Y_FRONT + 0.05, 2.55, h, h + 0.4)
    for k in range(int((x1 - x0) / 0.1)):
        xx = x0 + 0.05 + k * 0.1
        L.box(M["vert"], xx - 0.01, xx + 0.01, Y_FRONT + 0.035, Y_FRONT + 0.05, h + 0.03, h + 0.38)
    L.box(M["rouille"], x0 + 0.03, x1 - 0.03, Y_FRONT + 0.03, Y_FRONT + 0.05, h + 0.3, h + 0.33)
    if ouvert:
        L.box(M["vert"], x0, x1, 2.55, 2.58, h + 0.4, h + 0.8, rot=(0.45, 0, 0), pivot=((x0 + x1) / 2, 2.55, h + 0.4))
    for xx in (x0 + 0.06, x1 - 0.06):
        L.cyl(M["pneu"], (xx, Y_FRONT + 0.1, h), (xx, Y_FRONT + 0.1, h - 0.05), 0.03, seg=10)

# conteneur qui deborde, pile de pneus, palettes
plat(136.2, 137.1, 0.42, "conteneur", bottom=0.0)
conteneur(O, 136.2, 137.1, 0.0)
tas_ordures(O, 136.15, 137.15, 1.75, 2.5, 0.4, haut=0.12, n=14)
tas_ordures(O, 135.6, 137.6, 2.6, 3.8, 0.0, haut=0.35, n=22)
plat(137.4, 137.8, 0.62, "pile_de_pneus", bottom=0.0)
for k in range(5):
    pneu(O, 137.6 + rnd.uniform(-.015, .015), LANE + rnd.uniform(-.02, .02), k * 0.12, R=0.2)
cle(137.6, 0.88, "Z3_sur_les_pneus")
plat(138.0, 139.0, 0.62, "palette_haute", bottom=0.0)    # 30/12 : pleine (on passait dans les futs)
palette(O, 138.0, 139.0, LANE - 0.25, LANE + 0.25, 0.62)
fut(O, 138.15, LANE, 0.0, r=0.1, haut=0.5, m=M["rouille"]); fut(O, 138.85, LANE, 0.0, r=0.1, haut=0.5, m=M["jaune"])
plat(139.35, 140.0, 0.58, "palette_cassee", bottom=0.0)   # 30/12 : pleine (caisses dessous)
palette(O, 139.35, 140.0, LANE - 0.25, LANE + 0.25, 0.58, casse=True)
caisse(O, 139.5, LANE, 0.0, s=0.24, cassee=True); caisse(O, 139.85, LANE, 0.0, s=0.24); caisse(O, 139.68, LANE, 0.24, s=0.24, cassee=True)
nid_rats(D, 138.6, 3.4, 0.0, R=0.18)
graffiti(D, 136.5, 3.855, 0.7, w=0.6, seed=1)
griffes(D, 139.2, 3.855, 0.25, 1.1)
# eau croupie : pneus et futs flottants, cable pendant (grappin)
eau(140.0, 142.6, -0.2, "eau_croupie", z, croupie=True, y1=3.9)
A.box(M["beton_m"], 140.0, 142.6, Y_FRONT - 0.3, 3.9, -1.2, -0.6)
radeau(140.35, 140.8, -0.08, "fut_flottant", z, genre="fut")
radeau(141.3, 141.85, -0.08, "pneu_flottant", z, genre="pneu")
radeau(142.1, 142.45, -0.08, "palette_flottante", z, genre="palette")
crochet_grappin(P, 140.9, 1.15, "cable_pendant", sur="chaine")
flottants(D, 140.0, 142.6, -0.2, n=14)
tas_ordures(O, 140.0, 142.6, 3.2, 3.85, -0.2, haut=0.4, n=18)
# tas d'ordures, dalle de plafond effondree (route haute dessus, route basse en rampant dessous)
plat(142.6, 143.4, 0.32, "tas_d_ordures", bottom=0.0)
A.box(M["beton_m"], 142.6, 150.0, Y_FRONT - 0.3, 3.9, -1.2, 0.0)
tas_ordures(O, 142.55, 143.45, 1.7, 2.6, 0.0, haut=0.32, n=20)
plat(143.4, 145.6, 0.0, "sol_sous_la_dalle")
plat(143.6, 145.4, 0.5, "dalle_effondree", bottom=0.24)
A.box(M["beton"], 143.55, 145.45, Y_FRONT + 0.02, 2.9, 0.24, 0.5, rot=(0, 0.03, 0.02))
A.box(M["brique"], 143.6, 145.4, 2.9, 3.6, 0.24, 0.5, rot=(0.25, 0, 0), pivot=(144.5, 2.9, 0.5))
armatures(D, 143.6, 2.1, 0.45, n=5); armatures(D, 145.4, 2.3, 0.45, n=4)
debris(D, 143.3, 143.7, Y_FRONT, 2.6, 0.0, n=6, m=M["beton"])
cle(144.5, 0.1, "Z3_sous_la_dalle")
mousse(D, 143.7, 145.3, Y_FRONT + 0.05, 2.8, 0.5, n=10)
# passage de drainage etroit (petit tunnel de briques) ; son toit est la route haute, avec le guet des rats
plat(145.6, 147.8, 0.0, "passage_etroit")
plat(145.6, 147.8, 0.9, "toit_du_passage", bottom=0.42)
A.box(M["brique"], 145.6, 147.8, Y_FRONT + 0.02, 2.6, 0.42, 0.9)
A.box(M["brique"], 145.6, 147.8, 2.6, 2.75, 0.0, 0.9)
for k in range(5):                                                               # gouttes qui tombent du toit
    D.sphere(M["eau_c"], 145.9 + k * 0.45, LANE + 0.2, 0.3 + rnd.uniform(0, 0.08), (0.006, 0.006, 0.012), seg=6)
tuyau(T, [(145.6, 2.45, 0.32), (147.8, 2.45, 0.32)], 0.03, M["rouille"], brides=False)
cle(146.0, 1.08, "Z3_guet_des_rats")
nid_rats(D, 146.6, LANE + 0.15, 0.9, R=0.16)
D.box(M["tissu_r"], 147.1, 147.5, 2.55, 2.57, 0.9, 1.25)                         # chiffon-drapeau du gang
graffiti(D, 146.8, 2.55, 1.1, w=0.3, seed=2)
lampe(147.0, 3.85, 0.8, "Z3_passage_Clignote", chaude=True, clignote=True, energie=25, zone=z)
# barricade des rats (ferraille, futs, palettes) : on passe par-dessus
plat(147.8, 150.0, 0.0, "avant_barricade")
plat(148.3, 148.6, 0.35, "fut_barricade", bottom=0.0)
fut(O, 148.45, LANE, 0.0, r=0.14, haut=0.35, m=M["rouille"])
plat(148.7, 149.3, 0.7, "barricade", bottom=0.0)
for k in range(5):
    O.box(M["rouille"], 148.7 + k * 0.12, 148.8 + k * 0.12, LANE - 0.3, LANE + 0.3, 0.0, 0.7 + rnd.uniform(-0.05, 0.06), rot=(0, rnd.uniform(-.12, .12), 0))
palette(O, 148.65, 149.35, LANE - 0.3, LANE + 0.3, 0.72, casse=True)
for k in range(4):
    O.cyl(M["acier"], (148.7, LANE - 0.3 + k * 0.2, 0.75), (149.3, LANE - 0.3 + k * 0.2 + 0.05, 0.95), 0.008, seg=6)   # pointes de ferraille
for i in range(3):
    pneu(O, 149.7, 2.9 + i * 0.25, 0.0, R=0.16)
graffiti(D, 149.0, 3.855, 0.6, w=0.7, seed=3)
griffes(D, 147.9, 3.855, 0.3, 1.3); griffes(D, 149.6, 3.855, 0.5, 1.2, sens=-1)
neon(141.5, 3.85, 1.25, "Z3_0", z, couleur="#7fffb0", m="neon")
neon(137.0, 3.85, 1.25, "Z3_1", z)
porte_chaude(149.6, 0.0, 3.86, "Z3_vers_Z4", z)
meca("EG_MECA_Passage_Z3_Z4", 150.0, 0.0, w=0.1, hh=0.6, kind="passage", vers="LA GRANDE CITERNE")

# ================================================================== Z4 LA GRANDE CITERNE (150 -> 164) : la crue
z = "Z4"
A = lot(z, "Archi", "ARCHI", bevel=0.008)
D = lot(z, "Decor"); T = lot(z, "Tuyaux"); P = lot(z, "Poutres"); MA = lot(z, "Machines")
# salle ronde : mur du fond en arc de cercle (plan XY), galeries annulaires, coupole nervuree
cx, cy, R0 = 157.0, 2.6, 6.6
seg = 28
for i in range(seg):
    a0 = math.pi * i / seg; a1 = math.pi * (i + 1) / seg
    x0_ = cx - R0 * math.cos(a0); x1_ = cx - R0 * math.cos(a1)
    y0_ = cy + 0.35 * R0 * math.sin(a0); y1_ = cy + 0.35 * R0 * math.sin(a1)
    if max(x0_, x1_) < 150.0 or min(x0_, x1_) > 164.0:
        continue
    xm, ym = (x0_ + x1_) / 2, (y0_ + y1_) / 2
    ang = math.atan2(y1_ - y0_, x1_ - x0_)
    w = math.hypot(x1_ - x0_, y1_ - y0_)
    A.box(M["pierre"], xm - w / 2 - 0.02, xm + w / 2 + 0.02, ym + 0.95, ym + 1.2, -0.9, 4.4, rot=(0, 0, ang), pivot=(xm, ym + 0.95, 1.7))
    if i % 2 == 0:
        A.box(M["pierre2"], xm - 0.1, xm + 0.1, ym + 0.82, ym + 0.95, -0.9, 4.2, rot=(0, 0, ang), pivot=(xm, ym + 0.95, 1.7))
for h in (1.2, 2.4, 3.5):                                                         # anneaux de pierre (galeries)
    A.box(M["pierre2"], 150.0, 164.0, 4.3, 4.5, h - 0.06, h + 0.04)
A.box(M["pierre"], 150.0, 164.0, Y_FRONT - 0.3, 5.0, 4.4, 4.6)
for i in range(8):                                                                # nervures de la coupole
    x = 150.6 + i * 1.8
    A.box(M["pierre2"], x - 0.08, x + 0.08, Y_FRONT - 0.3, 4.5, 4.22, 4.4)
terre_dessus(150.0, 164.0, 4.6, z)
taches(A, 150.0, 164.0, 4.29, 4.3, n=34, long=(0.5, 2.0))
fissures(A, 150.0, 164.0, 4.29, 0.3, 3.8, n=16)
# bassin profond
A.box(M["beton_m"], 150.0, 164.0, Y_FRONT - 0.3, 4.5, -1.3, -0.9)
eau(151.8, 162.0, -0.3, "bassin_profond", z, y1=4.4, depth=0.55)
# repere central : turbine geante rouillee dans le mur du fond + puits de lumiere par la grille du plafond
MA.torus(M["rouille"], 157.0, 4.05, 1.9, 1.45, 0.11, axe="Y", seg=40, seg2=10)
MA.torus(M["acier"], 157.0, 4.0, 1.9, 1.2, 0.04, axe="Y", seg=36, seg2=6)
for k in range(10):
    a = 2 * math.pi * k / 10 + 0.15
    p0 = (157.0 + 0.22 * math.cos(a), 4.0, 1.9 + 0.22 * math.sin(a)); p1 = (157.0 + 1.38 * math.cos(a + 0.25), 4.05, 1.9 + 1.38 * math.sin(a + 0.25))
    MA.cyl(M["rouille"], p0, p1, 0.05, seg=8)
MA.cyl(M["acier"], (157.0, 4.25, 1.9), (157.0, 3.85, 1.9), 0.26, seg=20)
MA.cyl(M["jaune"], (157.0, 3.85, 1.9), (157.0, 3.8, 1.9), 0.18, seg=20)
for k in range(4):                                                                # griffes geantes sur la turbine
    griffes(D, 156.2 + k * 0.05, 3.79, 1.1 + k * 0.05, 2.4)
D.cyl(M["grille"], (157.0, 2.6, 4.4), (157.0, 2.6, 4.45), 0.5, seg=20)
rayon((157.0, 2.6, 4.4), (157.3, 3.0, -0.3), 0.45, 1.1)
use("LUM")
ld = bpy.data.lights.new("EG_LUM_Puits_De_Lumiere", "SPOT"); ld.color = hx("#cfe4ff"); ld.energy = 220.0; ld.spot_size = math.radians(38); ld.shadow_soft_size = 0.4
lo = link(bpy.data.objects.new("EG_LUM_Puits_De_Lumiere", ld)); lo.location = (157.0, 2.6, Z(4.35))
# grands tuyaux qui traversent la salle (en diagonale, en hauteur)
tuyau(T, [(150.0, 3.8, 3.2), (155.5, 3.6, 2.6), (164.0, 3.9, 3.6)], 0.22, M["tuyau_g"], seg=20)
tuyau(T, [(151.0, 4.3, 0.2), (151.0, 3.4, 0.2), (151.0, 3.4, 4.4)], 0.14, M["rouille"], seg=18)
tuyau(T, [(163.0, 4.3, 1.0), (163.0, 3.6, 1.0), (163.0, 3.6, 4.4)], 0.14, M["vert"], seg=18)
cascade(D, 151.0, 3.4, 2.2, -0.3, larg=0.22)
cascade(D, 163.0, 3.6, 2.8, -0.3, larg=0.22)
# entree et vanne de crue (on la touche en passant : l'eau monte, il faut grimper)
plat(150.0, 151.8, 0.0, "entree_citerne")
A.box(M["beton"], 150.0, 151.8, Y_FRONT - 0.3, 4.2, -0.9, 0.0)
A.box(M["rayure"], 151.7, 151.8, Y_FRONT - 0.3, 4.2, -0.9, 0.0)
vanne(D, 151.45, 0.18, "Z4", "crue", y=2.4)
lampe(150.5, 4.2, 0.7, "Z4_entree", chaude=True, energie=40, zone=z)
graffiti(D, 150.8, 4.28, 1.0, w=0.8, seed=4)
# montee : corniches, plateformes suspendues, galerie, grappin, echelle
plat(152.1, 153.1, 0.45, "corniche_basse", bottom=-0.9)
A.box(M["beton"], 152.1, 153.1, Y_FRONT + 0.05, 2.7, -0.9, 0.45)
A.box(M["pierre2"], 152.08, 153.12, Y_FRONT + 0.02, Y_FRONT + 0.06, 0.4, 0.46)
plat(153.45, 154.35, 0.85, "plateforme_suspendue_1", bottom=0.79)
passerelle(D, 153.45, 154.35, 0.85, garde=False, suspendue=True, haut_plafond=4.4)
plat(155.2, 155.8, 0.15, "bout_de_tuyau_bas", bottom=-0.5)
tuyau(T, [(155.8, LANE, -0.05), (155.2, LANE, -0.05), (155.2, 4.3, -0.05)], 0.2, M["rouille"], seg=18)
cle(155.5, 0.3, "Z4_avant_la_crue")                                                 # a prendre tout de suite (l'eau monte)
plat(154.7, 157.2, 1.25, "galerie_1", bottom=1.19)
passerelle(D, 154.7, 157.2, 1.25)
for x in (155.0, 156.0, 157.0):
    D.cyl(M["jaune"], (x, 2.6, 1.19), (x, 4.3, 0.6), 0.015, seg=6)
armoire(MA, 156.6, 2.62, 1.25, w=0.2, haut=0.3)
P2 = lot(z, "Poutres")
poutre_y(P2, 157.9, Y_FRONT - 0.3, 4.3, 2.25)
crochet_grappin(P2, 157.9, 1.95, "poutre_haute")
plat(158.6, 159.5, 1.75, "plateforme_suspendue_2", bottom=1.69)
passerelle(D, 158.6, 159.5, 1.75, garde=False, suspendue=True, haut_plafond=4.4)
cle(159.05, 2.25, "Z4_sous_la_coupole")
plat(159.9, 161.0, 2.15, "corniche_haute", bottom=1.9)
A.box(M["beton"], 159.9, 161.0, Y_FRONT + 0.05, 2.9, 1.9, 2.15)
for x in (160.1, 160.8):
    A.box(M["beton"], x - 0.05, x + 0.05, 2.6, 2.9, 1.5, 1.9, rot=(-0.6, 0, 0), pivot=(x, 2.9, 1.9))
echelle(D, 161.12, 2.15, 2.85, "Z4_sortie_haute", y=2.6)
plat(161.2, 164.0, 2.85, "galerie_haute", bottom=2.6)
passerelle(D, 161.2, 164.0, 2.85)
A.box(M["beton"], 161.2, 164.0, 2.6, 4.3, 2.6, 2.85)
nid_rats(D, 163.0, 3.2, 2.85, R=0.2)
caisse(D, 162.6, LANE + 0.25, 2.85, s=0.22)
cle(163.3, 3.05, "Z4_galerie_haute")
graffiti(D, 162.4, 4.28, 3.15, w=0.9, seed=5)
fut(D, 163.6, 3.4, 2.85, feu=True)
lampe(161.8, 4.28, 3.25, "Z4_galerie", chaude=True, energie=45, zone=z)
for i, (x, h) in enumerate(((153.0, 2.0), (160.5, 3.0), (155.0, 3.8))):
    neon(x, 4.28, h, f"Z4_{i}", z, long=0.6)
# la crue : le bassin monte de -0,3 a 2,8 en 30 s (MECA : bas = bas de la boite, haut = haut de la boite)
meca("EG_MECA_Crue_Z4", 156.9, -0.3, w=10.2, hh=3.1, kind="crue", hauteur_max=2.8, duree=30.0)
porte_chaude(163.7, 2.85, 4.28, "Z4_vers_Z5", z)
meca("EG_MECA_Passage_Z4_Z5", 164.0, 2.85, w=0.1, hh=0.6, kind="passage", vers="LE RING DE BRUISER")

fin_decalage(_etat_z34, 10.0, ("Z3", "Z4"))

# ================================================================== ZB LE RING DE BRUISER (174 -> 186) : arene du 2e sous-boss
# Ajoute le 31/12/2026. Vieille salle de pierre ou le gang organise ses combats : ring de pneus et de cordes, gradins de
# caisses ou se tiennent les rats spectateurs (silhouettes), projecteurs. On y descend de la galerie haute de la citerne.
z = "ZB"
A = lot(z, "Archi", "ARCHI", bevel=0.008)
D = lot(z, "Decor"); P = lot(z, "Poutres"); O = lot(z, "Ordures")
A.box(M["pierre"], 174.0, 186.0, 3.9, 4.1, -0.3, 3.4)
A.box(M["brique"], 174.0, 186.0, 3.88, 3.9, -0.3, 1.0)
for i in range(7):
    x = 174.6 + i * 1.8
    A.box(M["pierre2"], x - 0.15, x + 0.15, 3.65, 3.9, -0.3, 3.3)               # contreforts
A.box(M["pierre"], 174.0, 186.0, Y_FRONT - 0.3, 4.1, 3.4, 3.6)
taches(A, 174.0, 186.0, 3.875, 3.3, n=16)
fissures(A, 174.0, 186.0, 3.875, 0.8, 3.0, n=8)
mousse(A, 174.0, 186.0, Y_FRONT, 3.6, 0.0, n=12)
terre_dessus(174.0, 186.0, 3.6, z)
plat(174.0, 186.0, 0.0, "sol_ring_bruiser")
A.box(M["beton_m"], 174.0, 186.0, Y_FRONT - 0.3, 3.9, -1.2, 0.0)
# --- descente depuis la galerie haute (2,85) : conteneurs et caisses pleins
conteneur_plein(O, 174.0, 174.9, 2.1, M["rouille"], "bruiser_descente_conteneur_1")
conteneur_plein(O, 174.9, 175.7, 1.4, M["vert"], "bruiser_descente_conteneur_2")
caisse_pleine(O, 175.7, 176.4, 0.0, 0.7, "bruiser_descente_caisse")
sac(O, 174.3, LANE + 0.22, 2.1, s=1.2); fut(O, 175.2, LANE + 0.2, 1.4, r=0.07, haut=0.2, m=M["jaune"])
# --- le ring : tapis, poteaux de pneus aux coins, cordes au fond (le couloir reste libre)
D.box(M["tissu_r"], 176.5, 185.0, Y_FRONT - 0.05, 3.2, 0.0, 0.012)
pile_pneus(O, 176.6, 177.05, 0.34, "bruiser_poteau_g")
caisse_pleine(O, 177.05, 177.75, 0.0, 0.66, "bruiser_caisses_g")
passerelle_suspendue(D, 178.1, 179.1, 0.98, "bruiser_passerelle_g")
passerelle_suspendue(D, 182.3, 183.3, 0.98, "bruiser_passerelle_d")
caisse_pleine(O, 183.65, 184.35, 0.0, 0.66, "bruiser_caisses_d")
pile_pneus(O, 184.35, 184.8, 0.34, "bruiser_poteau_d")
for x in (176.8, 184.6):                                                     # poteaux du fond et cordes
    for k in range(6):
        pneu(O, x, 3.15, k * 0.068, R=0.12)
for hh, m in ((0.3, M["rouge"]), (0.5, M["cable"]), (0.7, M["rouge"])):
    D.cyl(m, (176.8, 3.1, hh), (184.6, 3.1, hh), 0.012, seg=8)
# pont au-dessus du ring : deux crochets (1,75)
P.box(M["jaune"], 177.8, 183.6, LANE - 0.09, LANE + 0.09, 2.5, 2.62)
P.box(M["rayure"], 177.8, 183.6, LANE - 0.095, LANE - 0.09, 2.5, 2.62)
for x in (177.8, 183.6):
    P.box(M["jaune"], x - 0.06, x + 0.06, LANE - 0.09, 3.9, 2.5, 2.62)
for x in (180.1, 181.3):
    P.box(M["acier"], x - 0.09, x + 0.09, LANE - 0.12, LANE + 0.12, 2.38, 2.5)
    crochet_grappin(P, x, 1.75, f"bruiser_pont_{'g' if x < 180.7 else 'd'}", sur="chaine")
# gradins de caisses au fond et rats spectateurs (silhouettes sombres, yeux rouges)
for k, (x0_, x1_) in enumerate(((176.6, 179.2), (182.2, 184.8))):
    for r in range(3):
        D.box(M["palette"], x0_, x1_, 3.3 + r * 0.18, 3.48 + r * 0.18, 0.0, 0.25 + r * 0.25)
        for j in range(5):
            xx = x0_ + 0.25 + j * (x1_ - x0_ - 0.5) / 4 + rnd.uniform(-.05, .05); yy = 3.38 + r * 0.18; hh = 0.25 + r * 0.25
            D.box(M["cuir"], xx - 0.05, xx + 0.05, yy - 0.04, yy + 0.04, hh, hh + 0.14)
            D.sphere(M["cuir"], xx, yy, hh + 0.19, (0.055, 0.05, 0.05), seg=8)
            D.sphere(M["led_r"], xx - 0.02, yy - 0.05, hh + 0.2, (0.008, 0.004, 0.008), seg=5)
            D.sphere(M["led_r"], xx + 0.02, yy - 0.05, hh + 0.2, (0.008, 0.004, 0.008), seg=5)
for x in (178.0, 180.7, 183.4):                                              # bannieres du gang
    D.box(M["tissu_r"], x - 0.35, x + 0.35, 3.86, 3.87, 1.6, 2.9)
    D.box(M["or"], x - 0.2, x + 0.2, 3.85, 3.86, 2.1, 2.5)
for k in range(3):
    graffiti(D, 175.0 + k * 4.0, 3.874, rnd.uniform(1.2, 2.4), w=0.9, seed=60 + k)
    griffes(D, 176.2 + k * 3.6, 3.874, rnd.uniform(0.3, 1.0), 1.6, sens=rnd.choice((-1, 1)))
for x, y in ((176.0, 3.5), (185.4, 3.5)):
    fut(D, x, y, 0.0, feu=True, m=M["rouille"])
use("LUM")
for i, x in enumerate((179.0, 182.4)):
    ld = bpy.data.lights.new(f"EG_LUM_Projecteur_Ring_{i}", "SPOT"); ld.color = hx("#fff1d6"); ld.energy = 110.0; ld.spot_size = math.radians(55)
    lo = link(bpy.data.objects.new(f"EG_LUM_Projecteur_Ring_{i}", ld)); lo.location = (x, LANE - 0.4, Z(3.3))
for i, (x, y) in enumerate(((176.0, 3.5), (185.4, 3.5))):
    ld = bpy.data.lights.new(f"EG_LUM_Ring_Feu_{i}_Clignote", "POINT"); ld.color = hx("#ff7a2a"); ld.energy = 40.0; ld.shadow_soft_size = 0.1
    link(bpy.data.objects.new(f"EG_LUM_Ring_Feu_{i}_Clignote", ld)).location = (x, y, Z(0.5))
lampe(174.5, 3.88, 2.9, "ZB_entree", chaude=True, energie=35, zone=z)
meca("EG_MECA_Arene_Bruiser", 180.7, 0.0, w=8.6, hh=2.0, kind="arene", entree=176.5, sortie=185.0, boss="BRUISER")
meca("EG_MECA_SousBoss_Bruiser", 180.7, 0.0, w=0.3, hh=0.3, kind="sous_boss", nom="BRUISER", force=1.0)
meca("EG_MECA_Passage_ZB_ZT", 186.0, 0.0, w=0.1, hh=0.6, kind="passage", vers="LE TERRITOIRE DU RAT KING")

# ================================================================== ZT LE TERRITOIRE DU RAT KING (186 -> 216) : la zone la plus longue
# Ajoute le 31/12/2026. La forteresse du gang avant le repaire, gardee par des soldats (un coup sur la tete suffit) et par
# des versions affaiblies de RAZOR et BRUISER. Deroule :
#   186 -> 193   les BARRICADES : trois murs de ferraille de plus en plus hauts, soldats entre chaque
#   193 -> 199   la garde de RAZOR (affaibli) : sol degage, crochet au-dessus, cle sous le crochet
#   199 -> 203,3 les ECHAFAUDAGES : 4 paliers de 0,35 (double saut), cle au 3e, crochet en raccourci
#   203,6 -> 210,6 la garde de BRUISER (affaibli) sur une passerelle d'acier au-dessus d'un canal toxique (chute = degat)
#   210,6 -> 216 la MONTEE finale (conteneurs et caisses pleins) jusqu'a la galerie (2,85), qui domine le rempart du repaire
z = "ZT"
A = lot(z, "Archi", "ARCHI", bevel=0.008)
D = lot(z, "Decor"); P = lot(z, "Poutres"); O = lot(z, "Ordures"); T = lot(z, "Tuyaux")
A.box(M["panneau"], 186.0, 216.0, 4.0, 4.2, -0.3, 4.0)
A.box(M["brique"], 186.0, 216.0, 3.98, 4.0, -0.3, 0.6)
A.box(M["rayure"], 186.0, 216.0, 3.975, 4.0, 0.6, 0.65)
for i in range(16):
    x = 186.5 + i * 1.95
    A.box(M["beton"], x - 0.13, x + 0.13, 3.78, 4.0, -0.3, 3.9)
A.box(M["beton"], 186.0, 216.0, Y_FRONT - 0.3, 4.2, 4.0, 4.2)
taches(A, 186.0, 216.0, 3.975, 3.9, n=30)
fissures(A, 186.0, 216.0, 3.975, 0.8, 3.6, n=14)
terre_dessus(186.0, 216.0, 4.2, z)
plat(186.0, 203.3, 0.0, "sol_territoire")
A.box(M["beton_m"], 186.0, 203.3, Y_FRONT - 0.3, 4.0, -1.2, 0.0)
plat(211.0, 216.0, 0.0, "sol_montee")
A.box(M["beton_m"], 211.0, 216.0, Y_FRONT - 0.3, 4.0, -1.2, 0.0)
eau(203.3, 211.0, -0.05, "canal_toxique", z, croupie=True, depth=0.5, y1=4.0)
A.box(M["beton_m"], 203.3, 211.0, Y_FRONT - 0.3, 4.0, -1.2, -0.55)

def barricade(L, x0, x1, top, desc):
    """Mur de ferraille plein : toles rivetees, pneu, panneau barre ; fils barbeles au-dessus (decor, hors collision)."""
    plat(x0, x1, top, desc, bottom=0.0)
    L.box(M["rouille"], x0 + 0.01, x1 - 0.01, LANE - 0.3, LANE + 0.3, 0.0, top - 0.02)
    for k in range(int(top / 0.12) + 1):
        L.box(M["acier"], x0, x1, LANE - 0.31, LANE - 0.3, k * 0.12, k * 0.12 + 0.02)
    L.box(M["jaune"], x0 - 0.005, x1 + 0.005, LANE - 0.315, LANE - 0.31, top * 0.45, top * 0.6, rot=(0, 0.35, 0))
    L.box(M["acier"], x0, x1, LANE - 0.32, LANE + 0.32, top - 0.02, top)
    for k in range(int((x1 - x0) / 0.05)):
        xx = x0 + 0.025 + k * 0.05
        L.box(M["acier"], xx - 0.004, xx + 0.004, LANE + 0.25, LANE + 0.258, top + 0.01, top + 0.05, rot=(0.6, 0, 0))

# --- 186 -> 193 : les barricades
caisse_pleine(O, 187.2, 187.6, 0.0, 0.3, "terr_caisse_1")
barricade(O, 187.6, 188.0, 0.34, "terr_barricade_1")
caisse_pleine(O, 189.0, 189.4, 0.0, 0.3, "terr_caisse_2")
barricade(O, 189.4, 190.0, 0.62, "terr_barricade_2")
fut(O, 191.05, LANE, 0.0, r=0.14, haut=0.4, m=M["vert"]); plat(190.9, 191.2, 0.4, "terr_fut", bottom=0.0)
barricade(O, 191.4, 191.9, 0.95, "terr_barricade_3")
# --- 193 -> 199 : la garde de Razor (affaibli)
pile_pneus(O, 193.0, 193.45, 0.34, "terr_razor_pneus")
caisse_pleine(O, 198.4, 198.95, 0.0, 0.66, "terr_razor_caisse")
P.box(M["jaune"], 194.5, 197.5, LANE - 0.08, LANE + 0.08, 2.4, 2.5)
for x in (194.5, 197.5):
    P.box(M["jaune"], x - 0.05, x + 0.05, LANE - 0.08, 4.0, 2.4, 2.5)
crochet_grappin(P, 196.0, 1.6, "terr_garde_razor", sur="chaine")
cle(196.0, 1.15, "ZT_sous_le_crochet")
# --- 199 -> 203,3 : les echafaudages (paliers de planches sur tubes ; on passe dessous)
def palier(L, x0, x1, top, desc):
    plat(x0, x1, top, desc, bottom=top - 0.06)
    L.box(M["bois_p"], x0, x1, LANE - 0.3, LANE + 0.3, top - 0.05, top)
    for xx in (x0 + 0.04, x1 - 0.04):
        for yy in (LANE - 0.27, LANE + 0.27):
            L.cyl(M["acier"], (xx, yy, 0.0), (xx, yy, top + 0.3), 0.014, seg=8)
    L.cyl(M["acier"], (x0, LANE + 0.27, top + 0.28), (x1, LANE + 0.27, top + 0.28), 0.012, seg=8)
    L.box(M["rayure"], x0, x1, LANE - 0.305, LANE - 0.3, top - 0.05, top - 0.02)
for k, (x0_, x1_) in enumerate(((199.2, 200.0), (200.3, 201.1), (201.4, 202.2), (202.5, 203.3))):
    palier(P, x0_, x1_, 0.35 * (k + 1), f"terr_echafaudage_{k + 1}")
cle(201.8, 1.5, "ZT_echafaudage")
crochet_grappin(P, 200.9, 1.55, "terr_echafaudage_raccourci", sur="chaine")
P.box(M["acier"], 199.2, 203.3, LANE - 0.05, LANE + 0.05, 2.2, 2.26)
# --- 203,6 -> 210,6 : la passerelle de la garde de Bruiser (affaibli), au-dessus du canal
plat(203.3, 210.9, 1.4, "terr_passerelle_bruiser", bottom=1.32)
P.box(M["jaune"], 203.3, 210.9, LANE - 0.3, LANE + 0.3, 1.32, 1.36)
for i in range(int(7.6 / 0.045)):
    xx = 203.33 + i * 0.045
    P.box(M["grille"], xx - 0.007, xx + 0.007, LANE - 0.28, LANE + 0.28, 1.36, 1.395)
P.box(M["rayure"], 203.3, 210.9, LANE - 0.305, LANE - 0.3, 1.33, 1.39)
for x in (204.0, 206.5, 209.0):                                              # piliers dans le canal (au fond)
    P.box(M["acier"], x - 0.06, x + 0.06, LANE + 0.25, LANE + 0.35, -0.6, 1.32)
garde_corps(P, 203.3, 210.9, 1.4, y=LANE + 0.32)
caisse_pleine(O, 203.7, 204.2, 1.4, 1.72, "terr_bruiser_caisse_g")
caisse_pleine(O, 209.9, 210.4, 1.4, 1.72, "terr_bruiser_caisse_d")
crochet_grappin(P, 207.1, 2.45, "terr_garde_bruiser", sur="chaine")
cle(207.1, 2.05, "ZT_au_dessus_de_la_passerelle")
flottants(O, 203.5, 210.8, -0.05, n=10)
tuyau(T, [(203.3, 3.7, 0.9), (211.0, 3.7, 0.9)], 0.12, m=M["tuyau_g"])
for x in (204.5, 207.5, 210.0):                                              # fuites qui alimentent le canal
    cascade(T, x, 3.62, 0.85, -0.05, larg=0.08)
# --- 210,6 -> 216 : la montee finale jusqu'a la galerie (2,85)
conteneur_plein(O, 210.9, 211.8, 1.75, M["jaune"], "terr_montee_conteneur_1")
caisse_pleine(O, 212.1, 212.9, 0.0, 1.05, "terr_montee_caisses_bas"); caisse_pleine(O, 212.15, 212.85, 1.05, 2.1, "terr_montee_caisses")
conteneur_plein(O, 213.2, 214.0, 2.45, M["rouille"], "terr_montee_conteneur_2")
passerelle(P, 214.3, 216.0, 2.85)
plat(214.3, 216.0, 2.85, "terr_galerie", bottom=2.73)
palette(O, 210.95, 211.75, LANE - 0.3, LANE + 0.3, 1.79); palette(O, 213.25, 213.95, LANE - 0.3, LANE + 0.3, 2.49)
# --- decor du territoire : drapeaux du gang, braseros, nids, restes, cables ronges, barbeles au mur
for x in (188.5, 195.0, 201.0, 208.0, 214.5):
    D.box(M["tissu_r"], x - 0.3, x + 0.3, 3.96, 3.97, 1.9, 3.3)
    D.cyl(M["or"], (x, 3.955, 2.6), (x, 3.95, 2.6), 0.16, seg=16)
FEUX_T = ((187.0, 3.6), (192.5, 3.6), (198.0, 3.6), (212.5, 3.6))
for x, y in FEUX_T:
    fut(D, x, y, 0.0, feu=True, m=M["rouille"])
for i in range(5):
    nid_rats(D, rnd.uniform(187.0, 202.0), rnd.uniform(3.4, 3.9), 0.0, R=0.2)
for k in range(8):
    graffiti(D, 187.0 + k * 3.6, 3.974, rnd.uniform(1.0, 3.0), w=0.9, seed=80 + k)
    griffes(D, 188.0 + k * 3.5, 3.974, rnd.uniform(0.3, 1.2), 1.6, sens=rnd.choice((-1, 1)))
cable_ronge(D, 186.0, 192.0, 3.9, 3.2); cable_ronge(D, 199.0, 206.0, 3.9, 3.4)
debris(D, 186.5, 202.5, 3.2, 3.9, 0.0, n=24)
tas_ordures(O, 193.6, 198.2, 3.2, 3.9, 0.0, haut=0.35, n=22)
use("LUM")
for i, (x, y) in enumerate(FEUX_T):
    ld = bpy.data.lights.new(f"EG_LUM_Territoire_Feu_{i}_Clignote", "POINT"); ld.color = hx("#ff7a2a"); ld.energy = 45.0; ld.shadow_soft_size = 0.1
    link(bpy.data.objects.new(f"EG_LUM_Territoire_Feu_{i}_Clignote", ld)).location = (x, y, Z(0.5))
for i, x in enumerate((196.0, 207.1)):
    ld = bpy.data.lights.new(f"EG_LUM_Garde_{i}", "SPOT"); ld.color = hx("#ff8fb0"); ld.energy = 80.0; ld.spot_size = math.radians(60)
    lo = link(bpy.data.objects.new(f"EG_LUM_Garde_{i}", ld)); lo.location = (x, LANE - 0.3, Z(3.7))
lampe(190.0, 3.97, 2.6, "ZT_barricades", chaude=True, clignote=True, energie=35, zone=z)
lampe(201.0, 3.97, 2.8, "ZT_echafaudages", chaude=True, energie=35, zone=z)
neon(207.1, 3.95, 3.0, "ZT_canal", z, long=1.4, couleur="#7dffb0", energie=70)
lampe(215.0, 3.97, 3.4, "ZT_galerie", chaude=True, energie=35, zone=z)
# gameplay : soldats (un coup sur la tete), gardes affaiblies (arene courte), passage vers le repaire
SOLDATS = ((186.9, 0.0), (188.7, 0.0), (190.5, 0.0), (192.4, 0.0), (200.6, 0.7), (202.9, 1.4), (211.4, 1.75), (213.6, 2.45))      # poses a la fin, avec les rats (place libre)
meca("EG_MECA_Garde_Razor", 196.0, 0.0, w=5.4, hh=2.0, kind="garde", nom="RAZOR", force=0.6, entree=193.5, sortie=198.4)
meca("EG_MECA_Garde_Bruiser", 207.1, 1.4, w=6.0, hh=1.6, kind="garde", nom="BRUISER", force=0.6, entree=204.2, sortie=209.9)
meca("EG_MECA_Passage_ZT_Z5", 216.0, 2.85, w=0.1, hh=0.6, kind="passage", vers="LE REPAIRE")

_etat_z5 = debut_decalage()           # le repaire garde son code, decale de +52 m (fin_decalage apres Z5)

# ================================================================== Z5 LE REPAIRE DU RAT MOTARD (164 -> 180)
# Refait le 30/12/2026 (retours de Rafael : moto mal faite, decor qu'on traverse, level design a revoir).
# Regle : tout ce qui est pose sur le couloir de jeu est PLEIN (plateforme a la taille exacte du visuel) ; le reste est
# range contre le mur du fond (Y >= 2,9), hors de portee. Deroule :
#   164 -> 169   le REMPART : descente en 6 blocs pleins (conteneurs, caisses, pneus), aucune fente ou passer dessous
#   169 -> 177,35 l'ARENE (fermee pendant le combat) : sol degage de 3 m au centre pour les charges du rat ;
#                de chaque cote, pneus (0,34) -> caisses (0,66) -> passerelle suspendue (0,98) d'ou l'on retombe
#                sur la tete du rat (il passe dessous) ; au centre, deux crochets du pont roulant (1,75) pour
#                traverser au-dessus de lui d'une passerelle a l'autre ; au fond, le TRONE-MOTO sur son estrade
#   177,35 -> 180 la sortie : carton-cage des jouets, echelle vers l'aube
z = "Z5"
A = lot(z, "Archi", "ARCHI", bevel=0.008)
D = lot(z, "Decor"); O = lot(z, "Ordures"); T = lot(z, "Tuyaux"); P = lot(z, "Poutres"); MO = lot(z, "Moto")
M["moto"] = mat("EG_Moto_Peinture", hx("#b0207a"), 0.18, coat=1.0)               # bonbon framboise vernie (DA juicy)
M["moto2"] = mat("EG_Moto_Violet", hx("#5b2a8c"), 0.25, coat=0.8)
M["cuir_v"] = mat("EG_Cuir_Violet", hx("#3a1f4a"), 0.4, coat=0.3)
M["os"] = mat("EG_Os", hx("#efe6cf"), 0.5)

# --- grande salle industrielle : mur de panneaux noircis, contreforts, pont roulant, plafond a 4,5
A.box(M["panneau"], 164.0, 180.0, 4.2, 4.4, -0.3, 4.5)
for i in range(9):
    x = 164.4 + i * 1.95
    A.box(M["beton"], x - 0.14, x + 0.14, 3.95, 4.2, -0.3, 4.3)
A.box(M["beton"], 164.0, 180.0, Y_FRONT - 0.3, 4.4, 4.5, 4.7)
terre_dessus(164.0, 180.0, 4.7, z)
poutre_i(P, 164.0, 180.0, 1.75, 4.2); poutre_i(P, 164.0, 180.0, 3.6, 4.2)
for i in range(6):
    poutre_y(P, 165.0 + i * 2.8, 1.6, 4.2, 4.35)
taches(A, 164.0, 180.0, 3.94, 4.4, n=30, long=(0.5, 2.5))
fissures(A, 164.0, 180.0, 4.19, 0.3, 4.0, n=16)
A.box(M["beton_m"], 164.0, 180.0, Y_FRONT - 0.3, 4.2, -1.2, 0.0)
A.box(M["rayure"], 169.15, 177.4, Y_FRONT + 0.02, Y_FRONT + 0.08, 0.0, 0.004)    # bande de danger au bord de l'arene
for i in range(8):                                                                # flaques d'huile
    x = rnd.uniform(169.5, 179.0); y = rnd.uniform(2.5, 3.6)
    D.cyl(M["huile"], (x, y, 0.0), (x, y, 0.003), rnd.uniform(0.1, 0.3), seg=16)
plat(164.0, 180.0, 0.0, "sol_repaire", bottom=-0.3)

# --- 164 -> 169 : le rempart (descente pleine, chutes de 0,3 a 0,45)
conteneur_plein(O, 164.0, 165.0, 2.4, M["vert"], "rempart_conteneur_1")
conteneur_plein(O, 165.0, 165.9, 1.95, M["rouille"], "rempart_conteneur_2")
caisse_pleine(O, 165.9, 166.8, 0.0, 0.75, "rempart_caisses_bas"); caisse_pleine(O, 165.95, 166.75, 0.75, 1.5, "rempart_caisses")
conteneur_plein(O, 166.8, 167.7, 1.05, M["jaune"], "rempart_conteneur_3")
caisse_pleine(O, 167.7, 168.45, 0.0, 0.62, "rempart_caisse")
pile_pneus(O, 168.5, 168.95, 0.3, "rempart_pneus")
palette(O, 164.05, 164.95, LANE - 0.3, LANE + 0.3, 2.44); palette(O, 166.85, 167.65, LANE - 0.3, LANE + 0.3, 1.09)
for x, h in ((164.3, 2.4), (165.5, 1.95), (167.2, 1.05)):
    sac(O, x, LANE + 0.22, h, s=1.3); sac(O, x + 0.2, LANE + 0.25, h, s=1.0)
fut(O, 165.75, LANE + 0.22, 1.95, r=0.07, haut=0.2, m=M["jaune"])
cable_ronge(D, 164.0, 166.0, 3.9, 2.9)
for k in range(12):                                                               # pneus empiles contre le mur
    pneu(O, 166.6 + rnd.uniform(-.03, .03), 3.1, k * 0.068, R=0.2)

# --- 169 -> 177,35 : l'arene
pile_pneus(O, 169.6, 170.1, 0.34, "arene_pneus_g")
caisse_pleine(O, 170.1, 170.75, 0.0, 0.66, "arene_caisses_g")
passerelle_suspendue(D, 171.15, 172.25, 0.98, "arene_passerelle_g")
passerelle_suspendue(D, 175.35, 176.45, 0.98, "arene_passerelle_d")
caisse_pleine(O, 176.45, 176.95, 0.0, 0.66, "arene_caisses_d")
plat(176.95, 177.3, 0.34, "arene_futs_d", bottom=0.0)
fut(O, 177.12, LANE - 0.08, 0.0, r=0.17, haut=0.34, m=M["rouille"]); fut(O, 177.12, LANE + 0.2, 0.0, r=0.12, haut=0.34, m=M["jaune"])
sac(O, 170.4, LANE + 0.1, 0.66, s=1.2); fut(O, 176.7, LANE + 0.15, 0.66, r=0.06, haut=0.16, m=M["plast"][1])
# pont roulant au-dessus du centre : poutre, chariot, deux chaines a crochet (grappins a 1,75)
P.box(M["jaune"], 170.9, 176.7, LANE - 0.09, LANE + 0.09, 2.5, 2.62)
P.box(M["rayure"], 170.9, 176.7, LANE - 0.095, LANE - 0.09, 2.5, 2.62)
for x in (170.9, 176.7):
    P.box(M["jaune"], x - 0.06, x + 0.06, LANE - 0.09, 4.2, 2.5, 2.62)               # poutres jusqu'au mur
for x in (172.95, 174.65):
    P.box(M["acier"], x - 0.09, x + 0.09, LANE - 0.12, LANE + 0.12, 2.38, 2.5)      # chariot
    crochet_grappin(P, x, 1.75, f"pont_roulant_{'g' if x < 174 else 'd'}", sur="chaine")
    for k in range(4):
        P.torus(M["acier"], x, LANE, 2.25 + k * 0.035, 0.016, 0.004, axe="X" if k % 2 else "Y", seg=8, seg2=4)

# --- le trone-moto (fond de l'arene, Y 3,35) : estrade de futs et de pneus, moto a la taille du rat (0,45 m)
xs, my, hs = 173.83, 3.35, 1.25          # selle (ToyRatBoss : xTrone 173,83, troneHaut 1,25, troneDerriere 1,2)
hb = 1.02                                # dessus de l'estrade = sol de la moto
# estrade : 4 futs debout sous une tole, pneus autour, rampe d'ordures, capsules dorees (son tresor)
for x in (173.45, 173.85, 174.25):
    for y in (3.15, 3.55):
        fut(O, x, y, 0.0, r=0.14, haut=hb - 0.03, m=rnd.choice([M["rouille"], M["moto2"], M["rouille"]]))
O.box(M["rouille"], 173.2, 174.55, 2.95, 3.75, hb - 0.03, hb)
O.box(M["rayure"], 173.2, 174.55, 2.94, 2.95, hb - 0.06, hb)
for k in range(14):
    pneu(O, 172.9 + rnd.uniform(-.03, .03), 3.35 + rnd.uniform(-.05, .05), k * 0.068, R=0.22)
for k in range(9):
    pneu(O, 174.85 + rnd.uniform(-.03, .03), 3.3 + rnd.uniform(-.05, .05), k * 0.068, R=0.22)
tas_ordures(O, 172.2, 175.6, 3.0, 3.9, 0.0, haut=0.45, n=50)
for i in range(40):
    x = rnd.uniform(172.6, 175.1); y = rnd.uniform(2.75, 3.1)
    D.cyl(M["or"], (x, y, 0.0), (x, y, 0.012), 0.02, seg=10)
for i in range(18):                                                                # capsules sur l'estrade
    x = rnd.uniform(173.25, 174.5); y = rnd.choice((rnd.uniform(2.97, 3.2), rnd.uniform(3.5, 3.72)))
    D.cyl(M["or"], (x, y, hb), (x, y, hb + 0.01), 0.02, seg=10)

def arc(L, m, cx, cy, ch, R, w, ep, a0, a1, seg=10):
    """Bande courbe (garde-boue) dans le plan XZ : centre (cx, ch), rayon R, largeur w (en Y), angles a0 -> a1."""
    for i in range(seg):
        a = a0 + (a1 - a0) * (i + 0.5) / seg
        l = R * abs(a1 - a0) / seg * 1.08
        x = cx + R * math.cos(a); h = ch + R * math.sin(a)
        L.box(m, x - l / 2, x + l / 2, cy - w / 2, cy + w / 2, h - ep / 2, h + ep / 2, rot=(0, -(math.pi / 2 + a), 0))

def roue(L, x, y, h, rw, larg, nb=14):
    L.torus(M["pneu"], x, y, h, rw - larg, larg, axe="Y", seg=28, seg2=10)               # pneu
    for k in range(14):                                                                # crampons
        a = k * 2 * math.pi / 14
        L.box(M["pneu"], x + rw * math.cos(a) - 0.008, x + rw * math.cos(a) + 0.008, y - larg * 0.9, y + larg * 0.9,
              h + rw * math.sin(a) - 0.006, h + rw * math.sin(a) + 0.006, rot=(0, -a, 0))
    L.torus(M["chrome"], x, y, h, rw - 2 * larg - 0.004, 0.006, axe="Y", seg=24, seg2=6)   # jante
    L.cyl(M["chrome"], (x, y - 0.028, h), (x, y + 0.028, h), 0.022, seg=14)               # moyeu
    for k in range(nb):                                                                # rayons croises
        a = k * 2 * math.pi / nb
        r_ = rw - 2 * larg - 0.006
        for s_ in (-1, 1):
            L.cyl(M["chrome"], (x, y + s_ * 0.02, h), (x + r_ * math.cos(a + s_ * 0.15), y + s_ * 0.004, h + r_ * math.sin(a + s_ * 0.15)), 0.0025, seg=4)

# roues : arriere grosse (chopper), avant fine, empattement long
xr, xf, rw = xs - 0.2, xs + 0.47, 0.13
roue(MO, xr, my, hb + rw, rw, 0.042)
roue(MO, xf, my, hb + 0.115, 0.115, 0.026, nb=18)
# cadre (tubes peints) : colonne de direction -> selle -> axe arriere ; berceau sous le moteur
tete = (xs + 0.27, my, hb + 0.36)
for a_, b_ in ((tete, (xs + 0.02, my, hb + 0.2)), ((xs + 0.02, my, hb + 0.2), (xr, my, hb + rw)), (tete, (xs + 0.12, my, hb + 0.06)),
               ((xs + 0.12, my, hb + 0.06), (xs - 0.06, my, hb + 0.06)), ((xs - 0.06, my, hb + 0.06), (xr, my, hb + rw))):
    for dy in (-0.03, 0.03):
        MO.cyl(M["moto"], (a_[0], my + dy, a_[2]), (b_[0], my + dy, b_[2]), 0.009, seg=8)
MO.cyl(M["moto"], (tete[0] - 0.01, my, tete[2] - 0.03), (tete[0] + 0.01, my, tete[2] + 0.05), 0.02, seg=12)    # colonne
# fourche longue (chopper) chromee, plus gros fourreaux
for dy in (-0.034, 0.034):
    MO.cyl(M["chrome"], (xf, my + dy, hb + 0.115), (tete[0] + 0.01, my + dy, tete[2] + 0.04), 0.008, seg=8)
    MO.cyl(M["chrome"], (xf - 0.005, my + dy, hb + 0.13), (xf - 0.05, my + dy, hb + 0.25), 0.012, seg=10)
MO.box(M["chrome"], tete[0] - 0.02, tete[0] + 0.03, my - 0.045, my + 0.045, tete[2] + 0.03, tete[2] + 0.05)         # te de fourche
# guidon « ape hanger » et poignees
for s_ in (-1, 1):
    pts = [(tete[0] + 0.01, my + s_ * 0.03, tete[2] + 0.05), (tete[0] + 0.02, my + s_ * 0.06, tete[2] + 0.2),
           (tete[0] - 0.02, my + s_ * 0.13, tete[2] + 0.22), (tete[0] - 0.08, my + s_ * 0.15, tete[2] + 0.2)]
    for a_, b_ in zip(pts, pts[1:]):
        MO.cyl(M["chrome"], a_, b_, 0.006, seg=8)
        MO.sphere(M["chrome"], b_[0], b_[1], b_[2], 0.0065, seg=8)
    MO.cyl(M["cuir"], pts[-1], (pts[-1][0] - 0.05, pts[-1][1] + s_ * 0.005, pts[-1][2] - 0.01), 0.011, seg=10)
    MO.sphere(M["chrome"], tete[0] + 0.03, my + s_ * 0.075, tete[2] + 0.02, (0.012, 0.004, 0.008), seg=8)      # retros
# reservoir en goutte, bande doree, tete de mort
MO.sphere(M["moto"], xs + 0.15, my, hb + 0.31, (0.11, 0.05, 0.042), seg=20, rot=(0, 0.22, 0))
MO.sphere(M["or"], xs + 0.15, my, hb + 0.312, (0.1, 0.052, 0.008), seg=16, rot=(0, 0.22, 0))
for s_ in (-1, 1):
    MO.sphere(M["os"], xs + 0.16, my + s_ * 0.045, hb + 0.3, (0.017, 0.01, 0.016), seg=10)
    for e in (-1, 1):
        MO.sphere(M["cuir"], xs + 0.165 + e * 0.006, my + s_ * 0.053, hb + 0.303, 0.0045, seg=6)
MO.cyl(M["chrome"], (xs + 0.13, my, hb + 0.355), (xs + 0.13, my, hb + 0.362), 0.012, seg=10)                       # bouchon
# moteur V-twin chrome (carter, 2 cylindres a ailettes, filtre a air), au creux du cadre
cx_, ch_ = xs + 0.05, hb + 0.1
MO.sphere(M["chrome"], cx_, my, ch_, (0.06, 0.04, 0.045), seg=16)
for ang in (-0.42, 0.42):
    d = Vector((math.sin(ang), 0, math.cos(ang)))
    a_ = Vector((cx_, my, ch_)) + d * 0.03; b_ = Vector((cx_, my, ch_)) + d * 0.14
    MO.cyl(M["acier"], tuple(a_), tuple(b_), 0.024, seg=12)
    for k in range(5):
        p_ = a_ + (b_ - a_) * (0.15 + k * 0.18)
        MO.cyl(M["chrome"], tuple(p_ - d * 0.004), tuple(p_ + d * 0.004), 0.033, seg=12)
    MO.cyl(M["chrome"], tuple(b_), tuple(b_ + d * 0.018), 0.028, seg=12)
MO.cyl(M["chrome"], (cx_, my + 0.04, ch_ + 0.07), (cx_, my + 0.07, ch_ + 0.07), 0.035, seg=16)                    # filtre a air
MO.cyl(M["moto2"], (cx_, my + 0.07, ch_ + 0.07), (cx_, my + 0.075, ch_ + 0.07), 0.03, seg=16)
MO.box(M["acier"], xs - 0.1, cx_, my - 0.025, my + 0.025, hb + 0.055, hb + 0.12)                                    # boite de vitesses
# deux pots d'echappement chromes (en « shotgun » le long de la roue arriere, embouts evases)
for k, dh in enumerate((0.0, -0.04)):
    pts = [(cx_ + 0.06 - k * 0.1, my - 0.05, ch_ + 0.08), (cx_ + 0.0 - k * 0.1, my - 0.07, hb + 0.08 + dh),
           (xr - 0.02, my - 0.08, hb + 0.1 + dh), (xr - 0.2, my - 0.08, hb + 0.14 + dh)]
    for a_, b_ in zip(pts, pts[1:]):
        MO.cyl(M["chrome"], a_, b_, 0.011, seg=10)
        MO.sphere(M["chrome"], b_[0], b_[1], b_[2], 0.0115, seg=8)
    MO.cyl(M["chrome"], pts[-1], (pts[-1][0] - 0.05, pts[-1][1], pts[-1][2] + 0.01), 0.011, seg=12, r2=0.02)
    MO.cyl(M["cuir"], (pts[-1][0] - 0.049, pts[-1][1], pts[-1][2] + 0.01), (pts[-1][0] - 0.051, pts[-1][1], pts[-1][2] + 0.01), 0.016, seg=12)
# garde-boue arriere (sous la selle) et avant, feu arriere, phare chrome
arc(MO, M["moto"], xr, my, hb + rw, rw + 0.02, 0.1, 0.01, math.radians(25), math.radians(175), seg=12)
arc(MO, M["moto"], xf, my, hb + 0.115, 0.135, 0.06, 0.008, math.radians(20), math.radians(120), seg=8)
MO.box(M["led_r"], xr - 0.17, xr - 0.15, my - 0.03, my + 0.03, hb + rw + 0.05, hb + rw + 0.07)
MO.cyl(M["chrome"], (tete[0] + 0.04, my, tete[2] - 0.02), (tete[0] + 0.1, my, tete[2] - 0.02), 0.04, seg=18)
MO.cyl(M["ampoule"], (tete[0] + 0.1, my, tete[2] - 0.02), (tete[0] + 0.104, my, tete[2] - 0.02), 0.034, seg=18)
for s_ in (-1, 1):                                                                 # clignotants
    MO.cyl(M["chrome"], (tete[0] + 0.03, my, tete[2] - 0.05), (tete[0] + 0.04, my + s_ * 0.07, tete[2] - 0.05), 0.004, seg=6)
    MO.sphere(M["plast"][5], tete[0] + 0.045, my + s_ * 0.075, tete[2] - 0.05, 0.011, seg=8)
# selle basse en cuir violet capitonne + TRONE : haut dossier clouté, cadre dore, piques et couronne
MO.box(M["cuir_v"], xs - 0.15, xs + 0.06, my - 0.065, my + 0.065, hs - 0.045, hs - 0.005)
MO.box(M["cuir_v"], xs - 0.13, xs + 0.04, my - 0.06, my + 0.06, hs - 0.006, hs + 0.004)
for i in range(3):
    MO.sphere(M["or"], xs - 0.11 + i * 0.06, my, hs + 0.005, 0.006, seg=6)
xd = xs - 0.19                                                                     # dossier (sissy bar transforme en trone)
for s_ in (-1, 1):
    MO.cyl(M["or"], (xs - 0.13, my + s_ * 0.075, hs - 0.04), (xd, my + s_ * 0.085, hs + 0.36), 0.009, seg=8)
MO.box(M["cuir_v"], xd - 0.02, xd + 0.015, my - 0.08, my + 0.08, hs + 0.02, hs + 0.34, rot=(0, -0.2, 0), pivot=(xd, my, hs + 0.02))
MO.box(M["or"], xd - 0.028, xd + 0.022, my - 0.09, my + 0.09, hs + 0.33, hs + 0.36, rot=(0, -0.2, 0), pivot=(xd, my, hs + 0.02))
for i in range(4):
    for j in range(3):
        MO.sphere(M["or"], xd + 0.02 + (hs + 0.07 + i * 0.075 - hs) * 0.2 - 0.004, my - 0.05 + j * 0.05, hs + 0.07 + i * 0.075, 0.006, seg=6)
for j in range(5):                                                                  # couronne (le roi des egouts)
    yy = my - 0.08 + j * 0.04
    MO.cyl(M["or"], (xd - 0.06, yy, hs + 0.37), (xd - 0.065, yy, hs + 0.43 + (0.02 if j == 2 else 0)), 0.01, seg=6, r2=0.001)
MO.box(M["or"], xd - 0.085, xd - 0.04, my - 0.095, my + 0.095, hs + 0.355, hs + 0.38)
for j in (0, 2, 4):
    MO.sphere(M["plast"][0] if j != 2 else M["plast"][1], xd - 0.062, my - 0.08 + j * 0.04, hs + 0.367, 0.008, seg=8)
# bequille et flammes peintes sur le garde-boue (bandes jaunes et orange)
MO.cyl(M["chrome"], (xs - 0.05, my - 0.04, hb + 0.07), (xs - 0.12, my - 0.1, hb + 0.003), 0.005, seg=6)
for k, c_ in enumerate((M["plast"][2], M["plast"][5])):
    arc(MO, c_, xr, my, hb + rw, rw + 0.026, 0.06 - k * 0.02, 0.003, math.radians(70 + k * 10), math.radians(150 - k * 10), seg=6)
# fleche de neon et enseigne au-dessus du trone, bannieres du gang (embleme : roue ailee)
D.cyl(M["neon_o"], (172.4, 3.9, 2.45), (175.3, 3.9, 2.45), 0.014, seg=8)
for k in range(3):
    D.cyl(M["neon_o"], (173.83 + 0.15 * (k - 1), 3.9, 2.3), (173.83, 3.9, 2.15 - 0.05 * abs(k - 1)), 0.012, seg=6)
for i, x in enumerate((170.6, 177.0)):
    D.box(M["tissu_r"], x - 0.35, x + 0.35, 3.92, 3.94, 1.6, 2.9)
    D.torus(M["or"], x, 3.915, 2.35, 0.14, 0.025, axe="Y", seg=18, seg2=6)
    for s_ in (-1, 1):
        D.box(M["or"], x + s_ * 0.17 - 0.12, x + s_ * 0.17 + 0.12, 3.91, 3.915, 2.33, 2.4, rot=(0, s_ * 0.3, 0))
    D.box(M["acier"], x - 0.4, x + 0.4, 3.9, 3.95, 2.9, 2.94)
for x0_, x1_ in ((168.0, 170.0), (178.0, 179.8)):
    D.cyl(M["neon_m"], (x0_, 3.9, 1.4), (x1_, 3.9, 1.4), 0.014, seg=8)
for k in range(6):
    graffiti(D, 165.5 + k * 2.6, 3.94, rnd.uniform(0.5, 1.2), w=0.9, seed=10 + k)
    griffes(D, 166.3 + k * 2.6, 3.94, rnd.uniform(0.2, 0.8), 1.8, sens=rnd.choice((-1, 1)))
FEUX = ((169.0, 3.3), (171.4, 3.5), (176.3, 3.5), (178.6, 3.3))
for x, y in FEUX:
    fut(D, x, y, 0.0, feu=True, m=M["rouille"])
# pieces de motos, outils, restes de festin (contre le mur)
for i in range(6):
    D.torus(M["pneu"], rnd.uniform(169.5, 179.0), rnd.uniform(3.2, 3.85), 0.03, 0.14, 0.035, axe="Z", seg=18, seg2=6)
for i in range(4):
    x = rnd.uniform(169.0, 179.0)
    D.cyl(M["chrome"], (x, 3.6, 0.02), (x + 0.3, 3.65, 0.05), 0.02, seg=8)
for i in range(3):
    nid_rats(D, rnd.uniform(169.0, 179.0), rnd.uniform(3.4, 3.85), 0.0, R=0.22)
for i in range(12):
    D.sphere(M["os"], rnd.uniform(170.0, 178.0), rnd.uniform(2.9, 3.7), 0.015, (0.04, 0.008, 0.008), seg=6, rot=(0, 0, rnd.uniform(0, 3)))

# --- 177,35 -> 180 : sortie (carton-cage des jouets, echelle vers l'aube)
xc = 178.3
# 02/01/2027 : l'ancien carton a barreaux est retire (il cachait Hulo et le carton de Rafael, poses au meme endroit par Unity)
use("MOB")
box("EG_Carton_Jouets_Cage", xc - 0.3, xc + 0.3, LANE + 0.2, LANE + 0.7, B + 0.4, B + 0.42, M["grille"])
for i in range(6):
    box(f"EG_Carton_Jouets_Barreau_{i}", xc - 0.28 + i * 0.11, xc - 0.26 + i * 0.11, LANE + 0.2, LANE + 0.22, B, B + 0.42, M["grille"])
meca("EG_MECA_Arene_Boss", 173.3, 0.0, w=8.2, hh=2.0, kind="arene", entree=169.2, sortie=177.35)
meca("EG_MECA_Boss_Depart", 174.0, 0.0, w=0.3, hh=0.3, kind="boss")
meca("EG_MECA_Carton_Jouets", xc, 0.0, w=0.5, hh=0.4, kind="carton_jouets")
meca("EG_MECA_Sortie_Chapitre", 179.4, 0.0, w=0.2, hh=0.6, kind="sortie")
echelle(D, 179.4, 0.0, 4.5, "Z5_sortie", y=2.45, grimpe=False)
D.cyl(M["grille"], (179.4, LANE, 4.5), (179.4, LANE, 4.7), 0.3, seg=18)
rayon((179.4, LANE, 4.5), (179.4, LANE, 0.0), 0.28, 0.5)
use("LUM")
ld = bpy.data.lights.new("EG_LUM_Aube_Sortie", "SPOT"); ld.color = hx("#ffd6a0"); ld.energy = 80.0; ld.spot_size = math.radians(30)
link(bpy.data.objects.new("EG_LUM_Aube_Sortie", ld)).location = (179.4, LANE, Z(4.6))
for i, (x, y) in enumerate(FEUX):
    ld = bpy.data.lights.new(f"EG_LUM_Fut_Feu_{i}_Clignote", "POINT"); ld.color = hx("#ff7a2a"); ld.energy = 45.0; ld.shadow_soft_size = 0.1
    link(bpy.data.objects.new(f"EG_LUM_Fut_Feu_{i}_Clignote", ld)).location = (x, y, Z(0.5))
ld = bpy.data.lights.new("EG_LUM_Trone", "SPOT"); ld.color = hx("#ff5ab8"); ld.energy = 120.0; ld.spot_size = math.radians(50)
lo = link(bpy.data.objects.new("EG_LUM_Trone", ld)); lo.location = (173.9, 2.4, Z(3.0)); lo.rotation_euler = (math.radians(-40), 0, 0)
lampe(166.0, 3.94, 2.2, "Z5_entree", chaude=True, energie=40, zone=z)
lampe(178.8, 3.94, 1.6, "Z5_sortie", chaude=True, energie=40, zone=z)
# 31/12/2026 : Rafael refait lui-meme l'apparition du Rat King sur sa moto : la moto-trone du decor est retiree (estrade gardee)
_moto = LOTS.pop("Z5_Moto", None)
if _moto:
    _moto.bm.free()
PRIMS[:] = [q for q in PRIMS if "Moto" not in q[0]]
fin_decalage(_etat_z5, 52.0, ("Z5",))

# ================================================================== ambiance, brume, cameras
use("LUM")
for i, x in enumerate(range(102, 233, 8)):
    ld = bpy.data.lights.new(f"EG_LUM_Ambiance_{i}", "AREA"); ld.color = hx("#7fa0ff" if x < 160 else "#7fb8c8"); ld.energy = 260.0; ld.size = 7.0
    lo = link(bpy.data.objects.new(f"EG_LUM_Ambiance_{i}", ld)); lo.location = (x, LANE - 3.0, Z(2.2)); lo.rotation_euler = (math.radians(70), 0, 0)
use("ACC")
for i, (x0_, x1_, h1) in enumerate(((99.0, 117.5, 2.3), (117.5, 134.0, 2.1), (134.0, 144.0, 2.5), (144.0, 160.0, 1.9), (160.0, 174.0, 4.4),
                                   (174.0, 186.0, 3.4), (186.0, 216.0, 4.0), (216.0, 232.0, 4.5))):
    gp_hide(box(f"EG_Brume_Rendu_{i}", x0_, x1_, Y_FRONT - 0.2, 4.5, B - 0.2, B + h1, M["brume"]))   # brume des rendus (cachee dans Unity)
    bpy.data.objects[f"EG_Brume_Rendu_{i}"].hide_render = False
for L in LOTS.values():
    L.done()
for zz, dx in ZONE_DX.items():                                   # lots des salles decalees (Z3, Z4 : +10 ; Z5 : +52)
    for o in bpy.data.objects:
        if o.name.startswith(f"EG_Lot_{zz}_") and o.get("rw") == TAG:
            o.location.x += dx
# PNJ de base (un coup sur la tete) des zones RAZOR et BRUISER : poses sur les grands sols de chaque salle (ronde laissee a Unity)
SALLES_PNJ = (("Z1", 102.5, 117.5), ("Z2", 117.5, 134.0), ("Z3", 144.0, 160.0), ("Z4", 160.0, 174.0))
# 02/01/2027 (Rafael : rats mal places, un etait dans une caisse) : un rat se pose la ou l'on a la place de lui sauter dessus
# et ou la camera (derriere le jouet, cote Y petit) le voit : rien de solide ni de decor autour, au-dessus ou devant lui.
def _sol_pnj(x, t):
    return any(p[0] <= x <= p[1] and abs(p[3] - t) < 0.03 for p in PLATS)
def _libre_pnj(x, t):
    if not all(_sol_pnj(x + d, t) for d in (-0.3, 0.0, 0.3)): return False
    if any(p[0] < x + 0.3 and p[1] > x - 0.3 and p[3] > t + 0.04 and p[2] < t + 0.9 for p in PLATS): return False
    for nm, x0_, x1_, y0_, y1_, h0_, h1_ in PRIMS:
        if x1_ - x0_ > 4.0 or x1_ - x0_ < 0.05 or any(k in nm for k in ("Eau", "Rayon", "Terre", "Brume")): continue
        if x0_ < x + 0.25 and x1_ > x - 0.25 and y0_ < LANE + 0.2 and y1_ > LANE - 0.8 and h1_ > t + 0.07 and h0_ < t + 0.8: return False
    return True
def _fenetres_pnj(x0, x1, mini=0.5):
    """places libres : (longueur, centre, hauteur du sol)"""
    out = []
    for t in sorted({round(p[3], 2) for p in PLATS if x0 <= (p[0] + p[1]) / 2 <= x1 and 0.0 <= p[3] <= 2.5}):
        deb = None; x = x0
        while x <= x1 + 0.1:
            ok = x <= x1 and _libre_pnj(x, t)
            if ok and deb is None: deb = x
            if not ok and deb is not None:
                if x - deb >= mini: out.append((round(x - deb, 2), round((deb + x - 0.1) / 2, 2), t))
                deb = None
            x = round(x + 0.1, 2)
    return sorted(out, reverse=True)
n_pnj = 0
for nom_s, sx0, sx1 in SALLES_PNJ:
    places = []
    for lg, xc, t in _fenetres_pnj(sx0, sx1):
        places += [(lg, xc, t)] if lg < 4.0 else [(lg / 2, xc - lg / 4, t), (lg / 2, xc + lg / 4, t)]
    pris = []
    for lg, xc, t in sorted(places, reverse=True):
        if len(pris) < 3 and all(abs(xc - q) > 2.2 for q in pris):
            pris.append(xc); n_pnj += 1; r = round(max(0.15, min(1.0, lg / 2)), 2)
            meca(f"EG_MECA_Pnj_Rat_{n_pnj}_{nom_s}", xc, t, w=2 * r + 0.2, hh=0.3, kind="pnj", genre="rat", ronde=r)
            print(f"[egouts][rats] {nom_s} X {xc:.2f} h {t:.2f} ronde {r}")
_ter = _fenetres_pnj(186.2, 215.5, 0.1); pris = []
for i, (x, h) in enumerate(SOLDATS):                              # soldats : la place libre la plus proche de leur poste
    c = [(abs(min(max(x, xc - lg / 2), xc + lg / 2) - x) + 1.5 * abs(t - h), min(max(x, xc - lg / 2), xc + lg / 2), t, lg, xc) for lg, xc, t in _ter]
    c = [q for q in sorted(c) if all(abs(q[1] - p) > 1.0 for p in pris) and not 193.3 < q[1] < 198.6 and not 204.0 < q[1] < 210.1]
    if not c or c[0][0] > 2.5: print(f"[egouts][rats] soldat {i + 1} : pas de place pres de X {x}"); continue
    _, xs_, t, lg, xc = c[0]; pris.append(xs_); r = round(max(0.15, min(1.0, lg / 2)), 2)
    meca(f"EG_MECA_Pnj_Soldat_{i + 1}", xs_, t, w=2 * r + 0.2, hh=0.3, kind="pnj", genre="soldat", ronde=r)
    print(f"[egouts][rats] soldat {i + 1} X {x} -> {xs_:.2f} h {h} -> {t:.2f} ronde {r}")
print(f"[egouts] {n_pnj} PNJ de base poses")
use("CAM")
VUES = (("Z1", 103.5, 0.4), ("Z1b", 112.0, 0.5), ("Z2", 121.5, 0.6), ("Z2b", 127.5, 0.8), ("ZR_Razor", 138.9, 0.5),
        ("Z3", 148.0, 0.5), ("Z3b", 155.0, 0.6), ("Z4", 166.5, 1.6), ("ZB_Bruiser", 180.7, 0.6), ("ZT_Barricades", 189.5, 0.4),
        ("ZT_Echafaudages", 201.0, 0.9), ("ZT_Canal", 207.1, 1.5), ("ZT_Montee", 213.0, 2.1), ("Z5", 225.0, 1.2))
for nm, x, h in VUES:
    cd = bpy.data.cameras.new(f"EG_CAM_{nm}"); cd.lens = 22
    co = link(bpy.data.objects.new(f"EG_CAM_{nm}", cd))
    co.location = (x - 1.6, LANE - 2.2, Z(h + 0.9))
    d = Vector((x + 0.9, LANE + 1.2, Z(h + 0.2))) - co.location
    co.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
cd = bpy.data.cameras.new("EG_CAM_Vue_Ensemble"); cd.type = "ORTHO"; cd.ortho_scale = 136.0
co = link(bpy.data.objects.new("EG_CAM_Vue_Ensemble", cd)); co.location = (165.75, LANE - 30.0, Z(3.0)); co.rotation_euler = (math.radians(90), 0, 0)
# camera du jeu (vue 3/4 de ToyCameraBlender34 : decalage Blender (-1,01 ; -0,57 ; +0,16) du jouet)
cd = bpy.data.cameras.new("EG_CAM_Vue_Joueur"); cd.sensor_fit = "VERTICAL"; cd.angle_y = math.radians(44.1)
co = link(bpy.data.objects.new("EG_CAM_Vue_Joueur", cd))
co.location = (167.9 - 1.01, LANE - 0.57, Z(1.25 + 0.07 + 0.16))
d = Vector((167.9, LANE, Z(1.32))) - co.location
co.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
# ------------------------------------------------------------------ audit : decor sur le couloir de jeu sans collision
def _couvert(x, h):
    return any(p[0] - 0.02 <= x <= p[1] + 0.02 and p[2] - 0.03 <= h <= p[3] + 0.03 for p in PLATS)
TROUS = []
for nm, x0_, x1_, y0_, y1_, h0_, h1_ in PRIMS:
    if any(k in nm for k in ("Eau", "Rayon", "Radeau", "Terre")) or nm.endswith("_Archi"):
        continue
    if y1_ < LANE - 0.35 or y0_ > LANE + 0.35 or h1_ < 0.08 or h1_ - h0_ < 0.05 or x1_ - x0_ < 0.05 or h0_ > 2.6:
        continue
    pts = [(x0_ + (x1_ - x0_) * t, min(h1_, 2.6) - 0.02) for t in (0.15, 0.5, 0.85)]
    if sum(not _couvert(x, h) and not _couvert(x, h - 0.08) for x, h in pts) >= 2:
        TROUS.append((round(x0_, 2), round(x1_, 2), round(h0_, 2), round(h1_, 2), round(y0_, 2), round(y1_, 2), nm))
TROUS.sort()
for t in TROUS:
    print("[egouts][audit] sans collision : X %.2f-%.2f  h %.2f-%.2f  Y %.2f-%.2f  %s" % t)
print(f"[egouts][audit] {len(TROUS)} elements de decor sur le couloir sans collision")
print(f"[egouts] {N['P']} plateformes, {N['G']} grappins, {N['Cle']} cles, {N['Eau']} zones d'eau, {N['Radeau']} radeaux, {len(LOTS)} lots")
