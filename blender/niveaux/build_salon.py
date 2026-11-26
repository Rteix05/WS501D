# -*- coding: utf-8 -*-
"""Le salon (rez-de-chaussée) : level design + modélisation détaillée (v1, 26/11/2026).

A executer dans la session Blender partagee :
    exec(open(r"<depot>/blender/niveaux/build_salon.py", encoding="utf-8").read())

Rejouable : supprime puis reconstruit uniquement la collection SAL_SALON.
Aucun objet N1_/N2_/N3_ n'est modifie.

Conventions : 1 unite = 1 m, Clic = 0,15 m. Sol du salon : Z = F (-2,60).
Couloir de jeu 2,5D : Y = LANE (2,15, comme le couloir du N2), +/- 0,11.
Mur du fond : face interieure a Y = YW (2,45). Plafond a 2,35 m (sous le plancher du couloir).
Les hauteurs h sont relatives au sol du salon.
"""
import bpy, bmesh, math, random
from mathutils import Vector, Matrix, Euler

F = -2.60
LANE = 2.15
LW = 0.22
YW = 2.45
CEIL = 2.35
X0, X1 = 2.00, 12.10          # murs gauche / droit (faces interieures)
YF = -1.30                    # mur de facade (face interieure) : piece de 3,75 m de profondeur
ROOT = "SAL_SALON"
SUBS = ["SAL_10_ARCHI", "SAL_20_MOBILIER", "SAL_30_ACCESSOIRES", "SAL_35_DECOR_AVANT", "SAL_40_GAMEPLAY",
        "SAL_50_MECANISMES", "SAL_80_LUMIERES", "SAL_90_CAMERAS"]

# ------------------------------------------------------------------ nettoyage
def purge():
    root = bpy.data.collections.get(ROOT)
    if not root:
        return
    cols = [root] + list(root.children_recursive)
    for c in cols:
        for o in list(c.objects):
            data = o.data
            bpy.data.objects.remove(o, do_unlink=True)
            if data is None or data.users:
                continue
            for store in (bpy.data.meshes, bpy.data.curves, bpy.data.lights, bpy.data.cameras):
                if data.name in store and store[data.name] == data:
                    store.remove(data)
                    break
    for c in reversed(cols):
        bpy.data.collections.remove(c)

purge()
root = bpy.data.collections.new(ROOT)
bpy.context.scene.collection.children.link(root)
C = {}
for s in SUBS:
    c = bpy.data.collections.new(s)
    root.children.link(c)
    C[s[4:]] = c
COL = "20_MOBILIER"           # collection courante (changee par section)

# ------------------------------------------------------------------ materiaux
def _bsdf(m):
    return next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")

def mat(name, color, rough=0.5, metal=0.0, emit=None, strength=0.0, coat=0.0, sheen=0.0, alpha=1.0,
        transm=0.0, subsurf=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    for n in [n for n in nt.nodes if n.type not in ("BSDF_PRINCIPLED", "OUTPUT_MATERIAL")]:
        nt.nodes.remove(n)
    b = _bsdf(m)
    vals = {"Base Color": (*color, 1), "Roughness": rough, "Metallic": metal, "Coat Weight": coat,
            "Sheen Weight": sheen, "Alpha": alpha, "Transmission Weight": transm, "Subsurface Weight": subsurf}
    if emit:
        vals["Emission Color"] = (*emit, 1)
        vals["Emission Strength"] = strength
    else:
        vals["Emission Strength"] = 0.0
    for k, v in vals.items():
        if k in b.inputs:
            b.inputs[k].default_value = v
    if "Sheen Tint" in b.inputs and sheen:
        b.inputs["Sheen Tint"].default_value = (1, 1, 1, 1)
    m.diffuse_color = (*color, 1)
    if alpha < 1 and hasattr(m, "surface_render_method"):
        m.surface_render_method = "BLENDED"
    return m

def _link(m, out, inp):
    m.node_tree.links.new(out, inp)

def mat_pattern(name, kind, c1, c2, scale=10.0, rough=0.6, sheen=0.0, bump=0.0, c3=None, coat=0.0):
    """Materiau procedural : 'brick' (tapis), 'bands' (tricot/rayures), 'checker', 'noise' (variation)."""
    m = mat(name, c1, rough, sheen=sheen, coat=coat)
    nt = m.node_tree
    b = _bsdf(m)
    tc = nt.nodes.new("ShaderNodeTexCoord")
    if kind == "brick":
        t = nt.nodes.new("ShaderNodeTexBrick")
        t.inputs["Color1"].default_value = (*c1, 1)
        t.inputs["Color2"].default_value = (*(c3 or c1), 1)
        t.inputs["Mortar"].default_value = (*c2, 1)
        t.inputs["Scale"].default_value = scale
        t.inputs["Mortar Size"].default_value = 0.03
        col_out, fac_out = t.outputs["Color"], t.outputs["Fac"]
    elif kind == "checker":
        t = nt.nodes.new("ShaderNodeTexChecker")
        t.inputs["Color1"].default_value = (*c1, 1)
        t.inputs["Color2"].default_value = (*c2, 1)
        t.inputs["Scale"].default_value = scale
        col_out, fac_out = t.outputs["Color"], t.outputs["Fac"]
    else:
        if kind == "bands":
            t = nt.nodes.new("ShaderNodeTexWave")
            t.wave_type = "BANDS"
            t.inputs["Scale"].default_value = scale
            t.inputs["Distortion"].default_value = 0.0
        else:
            t = nt.nodes.new("ShaderNodeTexNoise")
            t.inputs["Scale"].default_value = scale
        r = nt.nodes.new("ShaderNodeValToRGB")
        r.color_ramp.elements[0].color = (*c1, 1)
        r.color_ramp.elements[1].color = (*c2, 1)
        if kind == "bands":
            r.color_ramp.elements[0].position = 0.45
            r.color_ramp.elements[1].position = 0.55
        _link(m, t.outputs["Fac"], r.inputs["Fac"])
        col_out, fac_out = r.outputs["Color"], t.outputs["Fac"]
    _link(m, tc.outputs["Object"], t.inputs["Vector"])
    _link(m, col_out, b.inputs["Base Color"])
    if bump:
        bp = nt.nodes.new("ShaderNodeBump")
        bp.inputs["Strength"].default_value = bump
        _link(m, fac_out, bp.inputs["Height"])
        _link(m, bp.outputs["Normal"], b.inputs["Normal"])
    return m

def mat_gradient(name, stops, strength=3.0, axis="Z"):
    """Emission en degrade (ciel de l'aube, photos)."""
    m = mat(name, (0, 0, 0), 1.0)
    nt = m.node_tree
    b = _bsdf(m)
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sp = nt.nodes.new("ShaderNodeSeparateXYZ")
    r = nt.nodes.new("ShaderNodeValToRGB")
    els = r.color_ramp.elements
    els[0].position, els[0].color = stops[0][0], (*stops[0][1], 1)
    els[1].position, els[1].color = stops[-1][0], (*stops[-1][1], 1)
    for pos, col in stops[1:-1]:
        e = els.new(pos)
        e.color = (*col, 1)
    _link(m, tc.outputs["Generated"], sp.inputs["Vector"])
    _link(m, sp.outputs[axis], r.inputs["Fac"])
    _link(m, r.outputs["Color"], b.inputs["Emission Color"])
    _link(m, r.outputs["Color"], b.inputs["Base Color"])
    b.inputs["Emission Strength"].default_value = strength
    return m

def reuse(name, fallback):
    return bpy.data.materials.get(name) or fallback

M = {}
M["parquet"] = [reuse("N2_Parquet_%d" % i, mat("SAL_Parquet_%d" % i, c, 0.35, coat=0.4)) for i, c in
                enumerate([(0.42, 0.20, 0.07), (0.36, 0.16, 0.05), (0.48, 0.24, 0.09)])]
M["lambris"] = reuse("N2_Lambris_Bleu", mat("SAL_Lambris_Bleu", (0.08, 0.12, 0.35), 0.4, coat=0.3))
M["moulure"] = reuse("N2_Moulure_Lavande", mat("SAL_Moulure_Lavande", (0.55, 0.45, 0.85), 0.35))
M["plafond"] = reuse("M_Plafond", mat("SAL_Plafond", (0.75, 0.72, 0.70), 0.9))
M["porte"] = reuse("M_Porte_Blanc", mat("SAL_Porte_Blanc", (0.85, 0.84, 0.80), 0.3, coat=0.4))
M["laiton"] = reuse("M_Laiton", mat("SAL_Laiton", (1.0, 0.62, 0.20), 0.2, metal=1.0))
M.update(
    mur=mat("SAL_Mur_Sauge", (0.20, 0.42, 0.30), 0.85),
    sous_couche=mat("SAL_Sous_Couche_Sombre", (0.03, 0.015, 0.01), 0.9),
    velours=mat("SAL_Velours_Moutarde", (0.72, 0.36, 0.03), 0.7, sheen=0.8),
    velours_f=mat("SAL_Velours_Moutarde_Passepoil", (0.45, 0.20, 0.02), 0.6, sheen=0.5),
    corail=mat("SAL_Velours_Corail", (0.95, 0.22, 0.15), 0.65, sheen=0.8),
    prune=mat("SAL_Velours_Prune", (0.28, 0.04, 0.24), 0.6, sheen=0.9),
    creme=mat_pattern("SAL_Laine_Creme_Tricot", "bands", (0.80, 0.72, 0.58), (0.65, 0.57, 0.44), 60.0, 0.9,
                      bump=0.25),
    plaid=mat_pattern("SAL_Plaid_Rayures", "bands", (0.85, 0.80, 0.68), (0.85, 0.25, 0.20), 9.0, 0.9, bump=0.05),
    pouf=mat_pattern("SAL_Tricot_Pouf_Rose", "bands", (0.95, 0.35, 0.40), (0.70, 0.18, 0.25), 70.0, 0.85,
                     bump=0.6),
    poire=mat_pattern("SAL_Velours_Cotele_Bleu", "bands", (0.08, 0.25, 0.75), (0.04, 0.14, 0.50), 120.0, 0.7,
                      bump=0.3, sheen=0.5),
    noyer=mat_pattern("SAL_Bois_Noyer", "noise", (0.17, 0.07, 0.025), (0.26, 0.11, 0.04), 18.0, 0.32, coat=0.6),
    chene=mat_pattern("SAL_Bois_Chene", "noise", (0.52, 0.28, 0.11), (0.62, 0.36, 0.15), 14.0, 0.45, coat=0.3),
    laque=mat("SAL_Laque_Blanche", (0.82, 0.80, 0.76), 0.18, coat=0.9),
    peint_c=mat("SAL_Bois_Peint_Corail", (0.85, 0.28, 0.20), 0.4, coat=0.4),
    peint_m=mat("SAL_Bois_Peint_Menthe", (0.30, 0.75, 0.55), 0.4, coat=0.4),
    cuir=mat("SAL_Cuir_Cognac", (0.45, 0.14, 0.03), 0.38, coat=0.5),
    metal_n=mat("SAL_Metal_Noir_Mat", (0.02, 0.02, 0.022), 0.45, metal=0.8),
    chrome=mat("SAL_Chrome", (0.9, 0.9, 0.92), 0.08, metal=1.0),
    verre=mat("SAL_Verre", (0.85, 0.95, 1.0), 0.03, alpha=0.22, coat=1.0),
    jus=mat("SAL_Jus_Orange", (1.0, 0.40, 0.02), 0.1, alpha=0.85, coat=1.0),
    ecran=mat("SAL_Ecran_Veille", (0.004, 0.005, 0.008), 0.06, coat=1.0, emit=(0.02, 0.03, 0.08), strength=0.4),
    plast_n=mat("SAL_Plastique_Noir", (0.015, 0.015, 0.018), 0.3, coat=0.4),
    plast_b=mat("SAL_Plastique_Blanc", (0.85, 0.85, 0.85), 0.3, coat=0.4),
    ceram_b=mat("SAL_Ceramique_Blanche", (0.88, 0.86, 0.82), 0.12, coat=1.0),
    ceram_bl=mat("SAL_Ceramique_Bleue", (0.05, 0.20, 0.60), 0.12, coat=1.0),
    ceram_j=mat("SAL_Ceramique_Jaune", (1.0, 0.65, 0.08), 0.15, coat=1.0),
    terre=mat("SAL_Terre_Cuite", (0.62, 0.20, 0.07), 0.7),
    terreau=mat("SAL_Terreau", (0.06, 0.035, 0.02), 1.0),
    feuille=mat("SAL_Feuille_Vert_Fonce", (0.02, 0.22, 0.05), 0.35, coat=0.5, subsurf=0.1),
    feuille2=mat("SAL_Feuille_Vert_Tendre", (0.12, 0.45, 0.06), 0.35, coat=0.5, subsurf=0.1),
    succulente=mat("SAL_Succulente_Bleutee", (0.25, 0.45, 0.38), 0.3, coat=0.4),
    tige=mat("SAL_Tige", (0.10, 0.25, 0.04), 0.5),
    papier=mat("SAL_Papier", (0.85, 0.84, 0.80), 0.8),
    pages=mat("SAL_Pages_Livre", (0.82, 0.76, 0.62), 0.9),
    poussiere=mat("SAL_Moutons_Poussiere", (0.35, 0.33, 0.32), 1.0),
    peluche=mat("SAL_Peluche_Brune", (0.35, 0.16, 0.06), 0.95, sheen=1.0),
    peluche_c=mat("SAL_Peluche_Creme", (0.80, 0.65, 0.45), 0.95, sheen=1.0),
    osier=mat_pattern("SAL_Osier", "checker", (0.55, 0.36, 0.14), (0.40, 0.24, 0.08), 90.0, 0.8, bump=0.4),
    tissu_rideau=mat("SAL_Voilage_Blanc", (0.95, 0.93, 0.88), 0.9, alpha=0.55, sheen=0.3),
    tapis=mat_pattern("SAL_Tapis_Motif", "brick", (0.85, 0.30, 0.25), (0.88, 0.80, 0.66), 7.0, 0.95,
                      bump=0.15, c3=(0.40, 0.12, 0.45)),
    tapis_b=mat("SAL_Tapis_Bordure_Prune", (0.25, 0.05, 0.22), 0.95, sheen=0.5),
    frange=mat("SAL_Tapis_Franges", (0.88, 0.82, 0.70), 0.95),
    led_r=mat("SAL_LED_Rouge", (1, 0.05, 0.02), 0.5, emit=(1, 0.03, 0.01), strength=25),
    led_b=mat("SAL_LED_Bleue", (0.1, 0.4, 1), 0.5, emit=(0.1, 0.45, 1.0), strength=25),
    led_v=mat("SAL_LED_Verte", (0.1, 1, 0.2), 0.5, emit=(0.1, 1.0, 0.2), strength=15),
    guirlande=mat("SAL_Guirlande_Ampoule", (1, 0.8, 0.5), 0.3, emit=(1.0, 0.65, 0.30), strength=40),
    ampoule=mat("SAL_Ampoule_Chaude", (1, 0.85, 0.6), 0.3, emit=(1.0, 0.70, 0.40), strength=30),
    abat=mat("SAL_AbatJour_Lin", (0.95, 0.85, 0.65), 0.9, emit=(1.0, 0.65, 0.35), strength=1.5),
    ecran_tel=mat("SAL_Ecran_Telephone", (0.1, 0.3, 0.6), 0.1, emit=(0.30, 0.55, 1.0), strength=6),
    ciel=mat_gradient("SAL_Ciel_Aube", [(0.0, (1.0, 0.45, 0.18)), (0.35, (0.95, 0.30, 0.35)),
                                         (0.7, (0.35, 0.18, 0.55)), (1.0, (0.06, 0.06, 0.25))], 4.0),
    haie=mat("SAL_Haie_Silhouette", (0.01, 0.03, 0.02), 0.9),
    gp_p=reuse("N2_GP_Plateforme", mat("SAL_GP_Plateforme", (0.1, 0.9, 0.4), 0.5, emit=(0.1, 0.9, 0.4), strength=1)),
    gp_g=reuse("N2_GP_Grappin", mat("SAL_GP_Grappin", (1, 0.75, 0.1), 0.3, emit=(1, 0.75, 0.1), strength=3)),
    gp_b=reuse("N2_GP_Bloquant", mat("SAL_GP_Bloquant", (1, 0.05, 0.05), 0.5, emit=(1, 0.05, 0.05), strength=1)),
    gp_i=mat("SAL_GP_Instable", (1.0, 0.5, 0.0), 0.5, emit=(1.0, 0.5, 0.0), strength=2),
    gp_m=mat("SAL_GP_Mecanisme", (0.9, 0.1, 1.0), 0.4, emit=(0.9, 0.1, 1.0), strength=3),
    gp_k=mat("SAL_GP_Cle_Secrete", (1.0, 0.8, 0.2), 0.2, metal=1.0, emit=(1, 0.7, 0.1), strength=2),
    clic=mat("SAL_Echelle_Clic", (0.9, 0.05, 0.05), 0.4, emit=(0.9, 0.05, 0.05), strength=0.5),
)
# couvertures (livres, magazines, jouets)
PAL = [(0.85, 0.10, 0.12), (0.05, 0.30, 0.70), (0.95, 0.62, 0.05), (0.08, 0.50, 0.30), (0.45, 0.10, 0.55),
       (0.95, 0.40, 0.55), (0.10, 0.65, 0.75), (0.90, 0.85, 0.75), (0.20, 0.12, 0.08), (0.95, 0.35, 0.05)]
M["couv"] = [mat("SAL_Couverture_%d" % i, c, 0.35, coat=0.5) for i, c in enumerate(PAL)]
M["photo"] = [mat_gradient("SAL_Photo_%d" % i, s, 0.6) for i, s in enumerate([
    [(0, (0.10, 0.35, 0.10)), (0.45, (0.30, 0.55, 0.20)), (0.5, (0.55, 0.75, 0.95)), (1, (0.25, 0.45, 0.85))],
    [(0, (0.85, 0.55, 0.25)), (0.5, (0.95, 0.40, 0.35)), (1, (0.35, 0.20, 0.55))],
    [(0, (0.05, 0.25, 0.45)), (0.4, (0.10, 0.45, 0.70)), (0.42, (0.90, 0.80, 0.55)), (1, (0.55, 0.80, 0.95))],
    [(0, (0.95, 0.85, 0.70)), (0.6, (0.95, 0.60, 0.45)), (1, (0.95, 0.85, 0.70))]])]

# ------------------------------------------------------------------ primitives
def link(ob, col=None):
    C[col or COL].objects.link(ob)
    return ob

def mk(name, bm, m, col=None, smooth=False):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for mm in (m if isinstance(m, (list, tuple)) else [m]):
        me.materials.append(mm)
    if smooth:
        for p in me.polygons:
            p.use_smooth = True
    return link(bpy.data.objects.new(name, me), col)

def bev(ob, w=0.006, seg=2):
    md = ob.modifiers.new("Bevel", "BEVEL")
    md.width, md.segments, md.limit_method = w, seg, "ANGLE"
    return ob

def subsurf(ob, lv=1, rlv=2):
    md = ob.modifiers.new("Subdiv", "SUBSURF")
    md.levels, md.render_levels = lv, rlv
    return ob

def solidify(ob, t=0.006):
    md = ob.modifiers.new("Epaisseur", "SOLIDIFY")
    md.thickness = t
    return ob

def bm_box(bm, x0, x1, y0, y1, h0, h1, mi=0):
    r = bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=(x1 - x0, y1 - y0, h1 - h0), verts=r["verts"])
    bmesh.ops.translate(bm, vec=((x0 + x1) / 2, (y0 + y1) / 2, F + (h0 + h1) / 2), verts=r["verts"])
    for f in {f for v in r["verts"] for f in v.link_faces}:
        f.material_index = mi
    return r["verts"]

def box(name, x0, x1, y0, y1, h0, h1, m, col=None, b=0.0, seg=2):
    bm = bmesh.new()
    bm_box(bm, x0, x1, y0, y1, h0, h1)
    ob = mk(name, bm, m, col)
    if b:
        bev(ob, b, seg)
    return ob

def boxes(name, lst, m, col=None, b=0.0):
    """lst : (x0,x1,y0,y1,h0,h1[,indice_materiau])"""
    bm = bmesh.new()
    for t in lst:
        bm_box(bm, *t[:6], mi=(t[6] if len(t) > 6 else 0))
    ob = mk(name, bm, m, col)
    if b:
        bev(ob, b)
    return ob

def bm_lathe(bm, prof, x, y, h, seg=40, mi=0, rotz=0.0):
    """Revolution d'un profil [(r, dh)] autour de Z ; r=0 aux extremites ferme le volume."""
    rings = []
    for (r, dh) in prof:
        if r <= 1e-6:
            rings.append([bm.verts.new((x, y, F + h + dh))])
        else:
            rings.append([bm.verts.new((x + r * math.cos(2 * math.pi * k / seg + rotz),
                                        y + r * math.sin(2 * math.pi * k / seg + rotz), F + h + dh))
                          for k in range(seg)])
    for a, b2 in zip(rings, rings[1:]):
        for k in range(seg):
            if len(a) == 1 and len(b2) > 1:
                f = bm.faces.new((a[0], b2[k], b2[(k + 1) % seg]))
            elif len(b2) == 1 and len(a) > 1:
                f = bm.faces.new((a[k], a[(k + 1) % seg], b2[0]))
            elif len(a) > 1:
                f = bm.faces.new((a[k], a[(k + 1) % seg], b2[(k + 1) % seg], b2[k]))
            else:
                continue
            f.material_index = mi
    return rings

def lathe(name, prof, x, y, h, m, col=None, seg=40, sub=0):
    bm = bmesh.new()
    bm_lathe(bm, prof, x, y, h, seg)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    ob = mk(name, bm, m, col, smooth=True)
    if sub:
        subsurf(ob, 1, sub)
    return ob

def cyl(name, x, y, h0, h1, r, m, col=None, r2=None, seg=32, b=0.003):
    prof = [(0, 0), (r, 0), (r2 if r2 is not None else r, h1 - h0), (0, h1 - h0)]
    ob = lathe(name, prof, x, y, h0, m, col, seg)
    if b:
        bev(ob, min(b, r / 3), 2)
    return ob

def sphere(name, x, y, h, rad, m, col=None, seg=24, rot=(0, 0, 0)):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=max(6, seg // 2), radius=1.0)
    bmesh.ops.scale(bm, vec=rad, verts=bm.verts)
    ob = mk(name, bm, m, col, smooth=True)
    ob.location = (x, y, F + h)
    ob.rotation_euler = rot
    return ob

def tube(name, pts, r, m, col=None, cyclic=False, order=3, res=3):
    """Tube passant par des points (x, y, h)."""
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = r
    cu.bevel_resolution = res
    cu.use_fill_caps = True
    add_spline(cu, pts, cyclic, order)
    cu.materials.append(m)
    return link(bpy.data.objects.new(name, cu), col)

def add_spline(cu, pts, cyclic=False, order=3):
    sp = cu.splines.new("NURBS")
    sp.points.add(len(pts) - 1)
    for p, (x, y, h) in zip(sp.points, pts):
        p.co = (x, y, F + h, 1)
    sp.use_cyclic_u = cyclic
    sp.use_endpoint_u = not cyclic
    sp.order_u = min(order, len(pts))
    return sp

def cushion(name, cx, cy, ch, sx, sy, sz, m, col=None, puff=0.35, sag=0.0, bulge=0.06, rot=(0, 0, 0),
            seed=0, noise=0.004, piping=None, cuts=6):
    """Coussin : boite subdivisee, gonflee au centre, pincee sur les bords, avec passepoil."""
    rnd = random.Random(seed)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=2.0)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=cuts, use_grid_fill=True)
    for v in bm.verts:
        u, w_, z = v.co
        t = 1.0 - puff * (u * u + w_ * w_) / 2.0
        zz = z * t
        if z > 0:
            zz -= 2 * sag * (1 - u * u) * (1 - w_ * w_)
        k = 1.0 + bulge * (1 - z * z)
        v.co = Vector((u * k * sx / 2 + rnd.uniform(-noise, noise), w_ * k * sy / 2 + rnd.uniform(-noise, noise),
                       zz * sz / 2 + rnd.uniform(-noise, noise) * 0.5))
    ob = mk(name, bm, m, col, smooth=True)
    subsurf(ob, 1, 2)
    ob.location = (cx, cy, F + ch)
    ob.rotation_euler = rot
    if piping is not None:
        a, bb, rc = sx / 2 * (1 + bulge) * 0.97, sy / 2 * (1 + bulge) * 0.97, min(sx, sy) * 0.18
        pts = []
        for (px, py, a0) in [(a - rc, bb - rc, 0), (-a + rc, bb - rc, 90), (-a + rc, -bb + rc, 180),
                             (a - rc, -bb + rc, 270)]:
            for s in range(4):
                ang = math.radians(a0 + s * 30)
                pts.append((px + rc * math.cos(ang), py + rc * math.sin(ang), 0.0))
        cu = bpy.data.curves.new(name + "_Passepoil", "CURVE")
        cu.dimensions = "3D"
        cu.bevel_depth = 0.006
        cu.bevel_resolution = 2
        sp = cu.splines.new("NURBS")
        sp.points.add(len(pts) - 1)
        for p, (x, y, z) in zip(sp.points, pts):
            p.co = (x, y, z, 1)
        sp.use_cyclic_u = True
        sp.order_u = 3
        cu.materials.append(piping)
        po = link(bpy.data.objects.new(name + "_Passepoil", cu), col)
        po.parent = ob
    return ob

def cloth_grid(name, path, y0, y1, m, col=None, nu=None, nv=10, amp=0.01, waves=5.0, seed=0, thick=0.008):
    """Tissu drape : 'path' = points (x, h) dans le plan XZ, etire de y0 a y1, avec plis."""
    rnd = random.Random(seed)
    pts = []
    for (a, b2) in zip(path, path[1:]):
        n = 6
        for i in range(n):
            t = i / n
            pts.append((a[0] + (b2[0] - a[0]) * t, a[1] + (b2[1] - a[1]) * t))
    pts.append(path[-1])
    bm = bmesh.new()
    grid = []
    for j in range(nv + 1):
        y = y0 + (y1 - y0) * j / nv
        row = []
        for i, (x, h) in enumerate(pts):
            s = i / (len(pts) - 1)
            wob = amp * math.sin(waves * math.pi * j / nv + 3 * s) * (0.4 + s) + rnd.uniform(-amp, amp) * 0.3
            row.append(bm.verts.new((x + wob * 0.6, y + wob * 0.4, F + h + wob)))
        grid.append(row)
    for j in range(nv):
        for i in range(len(pts) - 1):
            bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))
    ob = mk(name, bm, m, col, smooth=True)
    solidify(ob, thick)
    subsurf(ob, 1, 2)
    return ob

def curtain(name, x0, x1, y, h_top, h_bot, folds, amp, m, col=None, flare=0.4, seed=0):
    """Rideau : plis sinusoidaux en Y, plus evases en bas."""
    rnd = random.Random(seed)
    nx, nz = int(folds * 8), 14
    bm = bmesh.new()
    g = []
    for j in range(nz + 1):
        t = j / nz                       # 0 = haut
        row = []
        for i in range(nx + 1):
            s = i / nx
            a = amp * (1 + flare * t) * math.sin(2 * math.pi * folds * s)
            x = x0 + (x1 - x0) * s + (s - 0.5) * flare * 0.12 * t * (x1 - x0)
            row.append(bm.verts.new((x, y + a + rnd.uniform(-0.002, 0.002), F + h_top - (h_top - h_bot) * t)))
        g.append(row)
    for j in range(nz):
        for i in range(nx):
            bm.faces.new((g[j][i], g[j][i + 1], g[j + 1][i + 1], g[j + 1][i]))
    ob = mk(name, bm, m, col, smooth=True)
    solidify(ob, 0.006)
    subsurf(ob, 1, 1)
    return ob

def bm_leaf(bm, base, direction, length, width, droop=0.3, cup=0.2, n=7, mi=0, side=None):
    """Feuille : bande elliptique, courbee vers le bas (droop) et creusee (cup)."""
    d = Vector(direction).normalized()
    sd = (side or d.cross(Vector((0, 0, 1)))).normalized()
    if sd.length < 1e-3:
        sd = Vector((1, 0, 0))
    up = sd.cross(d).normalized()
    left, mid, right = [], [], []
    for i in range(n + 1):
        s = i / n
        p = Vector(base) + d * (length * s) + Vector((0, 0, -droop * length * s * s))
        w = width * math.sin(math.pi * min(1.0, s * 1.05)) ** 0.7 / 2
        left.append(bm.verts.new(p - sd * w + up * (cup * w)))
        mid.append(bm.verts.new(p))
        right.append(bm.verts.new(p + sd * w + up * (cup * w)))
    for i in range(n):
        for (a, b2) in ((left, mid), (mid, right)):
            f = bm.faces.new((a[i], a[i + 1], b2[i + 1], b2[i]))
            f.material_index = mi

def books_row(name, x0, x1, y0, y1, h0, hmax, seed, col=None, gap=0.6, lean=True, hmin=0.55):
    """Rangee de livres debout (tailles et couleurs variees), un seul objet."""
    rnd = random.Random(seed)
    bm = bmesh.new()
    x = x0 + 0.004
    while x < x1 - 0.02:
        t = rnd.uniform(0.018, 0.045)
        if x + t > x1 - 0.004:
            break
        h = hmax * rnd.uniform(hmin, 1.0)
        dpt = (y1 - y0) * rnd.uniform(0.75, 1.0)
        vs = bm_box(bm, x, x + t, y1 - dpt, y1, h0, h0 + h, mi=rnd.randrange(len(PAL)))
        bm_box(bm, x + 0.002, x + t - 0.002, y1 - dpt - 0.0008, y1 - dpt + 0.001, h0 + h * 0.75, h0 + h * 0.8,
               mi=len(PAL))   # bande doree sur le dos
        x += t + (rnd.uniform(0.0, 0.01) if rnd.random() < gap else 0.0)
        if lean and rnd.random() < 0.08 and x < x1 - 0.12:
            # un livre penche contre le voisin
            t2 = rnd.uniform(0.02, 0.035)
            h2 = hmax * rnd.uniform(0.6, 0.9)
            vs = bm_box(bm, x, x + t2, y1 - dpt, y1, h0, h0 + h2, mi=rnd.randrange(len(PAL)))
            ang = math.radians(rnd.uniform(14, 22))
            bmesh.ops.rotate(bm, cent=Vector((x, 0, F + h0)), matrix=Matrix.Rotation(-ang, 3, "Y"), verts=vs)
            x += t2 + h2 * math.sin(ang) + 0.005
    ob = mk(name, bm, M["couv"] + [M["laiton"]], col)
    bev(ob, 0.0015, 1)
    return ob

def book_stack(bm, x0, y0, h0, n, rnd, wmin=0.12, wmax=0.20, dmin=0.16, dmax=0.24, tmin=0.02, tmax=0.04,
               x_al=None, y_c=None):
    """Pile de livres a plat ; renvoie la hauteur du sommet."""
    h = h0
    for i in range(n):
        w, dp, t = rnd.uniform(wmin, wmax), rnd.uniform(dmin, dmax), rnd.uniform(tmin, tmax)
        xs = (x_al if x_al is not None else x0) + rnd.uniform(-0.006, 0.006)
        yc = (y_c if y_c is not None else y0) + rnd.uniform(-0.01, 0.01)
        vs = bm_box(bm, xs, xs + w, yc - dp / 2, yc + dp / 2, h, h + t, mi=rnd.randrange(len(PAL)))
        bm_box(bm, xs + 0.003, xs + w - 0.001, yc - dp / 2 + 0.003, yc + dp / 2 - 0.003, h + 0.003, h + t - 0.003,
               mi=len(PAL) + 1)     # tranche de pages (visible sur les cotes)
        bmesh.ops.rotate(bm, cent=Vector((xs + w / 2, yc, 0)), matrix=Matrix.Rotation(math.radians(
            rnd.uniform(-5, 5)), 3, "Z"), verts=vs)
        h += t
    return h

# ======================================================================== ARCHITECTURE
COL = "10_ARCHI"
# Parquet : lames de 0,12 m en coupe de pierre, petit joint sombre
bm = bmesh.new()
rnd = random.Random(7)
y = YF - 0.12
while y < YW + 0.12:
    x = X0 - 0.12 - rnd.uniform(0, 0.8)
    while x < X1 + 0.08:
        L = rnd.uniform(0.6, 1.4)
        xa, xb = max(x, X0 - 0.12), min(x + L, X1 + 0.08)
        if xb - xa > 0.02:
            vs = [bm.verts.new((xa + 0.0015, y + 0.0015, F)), bm.verts.new((xb - 0.0015, y + 0.0015, F)),
                  bm.verts.new((xb - 0.0015, y + 0.1185, F)), bm.verts.new((xa + 0.0015, y + 0.1185, F))]
            bm.faces.new(vs).material_index = rnd.randrange(3)
        x += L
    y += 0.12
mk("SAL_Sol_Parquet", bm, M["parquet"])
box("SAL_Sol_SousCouche", X0 - 0.12, X1 + 0.08, YF - 0.12, YW + 0.12, -0.03, -0.001, M["sous_couche"])

# Murs : fond (fenetre au-dessus du canape), gauche (porte du vestibule), droit (passage vers le hall), facade
WX0, WX1, WH0, WH1 = 6.35, 7.75, 1.10, 2.05
boxes("SAL_Mur_Fond", [(X0 - 0.12, WX0, YW, YW + 0.12, 0, CEIL), (WX1, X1 + 0.08, YW, YW + 0.12, 0, CEIL),
                       (WX0, WX1, YW, YW + 0.12, 0, WH0), (WX0, WX1, YW, YW + 0.12, WH1, CEIL)], M["mur"])
DG0, DG1 = 1.35, 2.30                     # porte du vestibule (mur gauche)
boxes("SAL_Mur_Gauche", [(X0 - 0.12, X0, YF, DG0, 0, CEIL), (X0 - 0.12, X0, DG1, YW + 0.12, 0, CEIL),
                         (X0 - 0.12, X0, DG0, DG1, 2.05, CEIL)], M["mur"])
DD0, DD1 = 1.40, 2.38                     # passage vers le hall de l'escalier (mur droit)
boxes("SAL_Mur_Droit", [(X1, X1 + 0.08, YF, DD0, 0, CEIL), (X1, X1 + 0.08, DD1, YW + 0.12, 0, CEIL),
                        (X1, X1 + 0.08, DD0, DD1, 2.05, CEIL)], M["mur"])
FW = [(4.20, 5.60), (8.30, 9.70)]         # fenetres de facade (lumiere de l'aube)
lst = [(X0 - 0.12, FW[0][0], YF - 0.12, YF, 0, CEIL), (FW[0][1], FW[1][0], YF - 0.12, YF, 0, CEIL),
       (FW[1][1], X1 + 0.08, YF - 0.12, YF, 0, CEIL)]
for (a, b2) in FW:
    lst += [(a, b2, YF - 0.12, YF, 0, 0.85), (a, b2, YF - 0.12, YF, 2.10, CEIL)]
boxes("SAL_Mur_Facade", lst, M["mur"])
box("SAL_Plafond", X0 - 0.12, X1 + 0.08, YF - 0.12, YW + 0.12, CEIL - 0.02, CEIL, M["plafond"])   # sous le plancher du N2

# Lambris bleu (comme le hall du N2) + cimaise + plinthes + corniche, sur le mur du fond et les cotes
def lambris_x(name, xa, xb, yface, sign, gaps=()):
    lst, x = [], xa
    segs = [(xa, xb)]
    for (g0, g1) in gaps:
        segs = [s for seg in segs for s in ((seg[0], min(seg[1], g0)), (max(seg[0], g1), seg[1])) if s[1] - s[0] > 0.01]
    for (a, b2) in segs:
        y0, y1 = sorted((yface, yface - sign * 0.008))
        lst.append((a, b2, y0, y1, 0.0, 0.95))
        n = max(1, int((b2 - a) / 0.11))
        for k in range(1, n):
            xx = a + (b2 - a) * k / n
            ya, yb = sorted((yface - sign * 0.008, yface - sign * 0.012))
            lst.append((xx - 0.004, xx + 0.004, ya, yb, 0.12, 0.93))
    boxes(name, lst, M["lambris"])
    mo = []
    for (a, b2) in segs:
        ya, yb = sorted((yface, yface - sign * 0.035))
        mo += [(a, b2, ya, yb, 0.95, 0.98)]
        ya, yb = sorted((yface, yface - sign * 0.03))
        mo += [(a, b2, ya, yb, 0.0, 0.11)]
    boxes(name + "_Moulures", mo, M["moulure"], b=0.004)

lambris_x("SAL_Lambris_Fond", X0, X1, YW, +1)
lambris_x("SAL_Lambris_Facade", X0, X1, YF, -1)
# cotes (lambris le long de Y)
for (name, xf, sign, gap) in [("SAL_Lambris_Gauche", X0, -1, (DG0, DG1)), ("SAL_Lambris_Droit", X1, +1, (DD0, DD1))]:
    lst, mo = [], []
    for (a, b2) in [(YF, gap[0]), (gap[1], YW)]:
        x0_, x1_ = sorted((xf, xf - sign * 0.008))
        lst.append((x0_, x1_, a, b2, 0.0, 0.95))
        xa_, xb_ = sorted((xf, xf - sign * 0.035))
        mo += [(xa_, xb_, a, b2, 0.95, 0.98)]
        xa_, xb_ = sorted((xf, xf - sign * 0.03))
        mo += [(xa_, xb_, a, b2, 0.0, 0.11)]
    boxes(name, lst, M["lambris"])
    boxes(name + "_Moulures", mo, M["moulure"], b=0.004)
boxes("SAL_Corniche", [(X0, X1, YW - 0.05, YW, CEIL - 0.06, CEIL), (X0, X1, YF, YF + 0.05, CEIL - 0.06, CEIL),
                       (X0, X0 + 0.05, YF, YW, CEIL - 0.06, CEIL), (X1 - 0.05, X1, YF, YW, CEIL - 0.06, CEIL)],
      M["moulure"], b=0.01)

# Fenetre du fond (au-dessus du canape) : cadre, meneau, imposte, rebord profond (plateforme)
boxes("SAL_Fenetre_Fond_Cadre", [
    (WX0, WX1, YW + 0.02, YW + 0.08, WH1 - 0.05, WH1), (WX0, WX0 + 0.05, YW + 0.02, YW + 0.08, WH0, WH1),
    (WX1 - 0.05, WX1, YW + 0.02, YW + 0.08, WH0, WH1), ((WX0 + WX1) / 2 - 0.025, (WX0 + WX1) / 2 + 0.025,
                                                         YW + 0.03, YW + 0.07, WH0, WH1),
    (WX0, WX1, YW + 0.03, YW + 0.07, 1.72, 1.75)], M["porte"], b=0.004)
box("SAL_Fenetre_Fond_Vitre", WX0 + 0.04, WX1 - 0.04, YW + 0.05, YW + 0.055, WH0, WH1 - 0.04, M["verre"])
box("SAL_Fenetre_Fond_Rebord", 6.30, 7.80, 2.19, YW + 0.03, 1.06, 1.10, M["ceram_b"], b=0.006)
box("SAL_Fenetre_Fond_Allege_Moulure", 6.30, 7.80, 2.40, YW, 1.03, 1.06, M["moulure"], b=0.003)
box("SAL_Dehors_Ciel_Aube", 5.6, 8.5, 3.40, 3.42, 0.4, 2.8, M["ciel"])
for k, (x, r) in enumerate([(5.9, 0.35), (6.5, 0.28), (7.2, 0.40), (7.95, 0.30)]):
    sphere("SAL_Dehors_Haie_%d" % k, x, 3.25, 0.55, (r, 0.12, r * 0.9), M["haie"], seg=16)
sphere("SAL_Dehors_Arbre", 7.45, 3.30, 1.75, (0.45, 0.10, 0.40), M["haie"], seg=16)

# Fenetres de facade (hors champ des cameras de jeu) : cadres, vitres, voilages
for k, (a, b2) in enumerate(FW):
    boxes("SAL_Fenetre_Facade_%d_Cadre" % k, [
        (a, b2, YF - 0.08, YF - 0.02, 2.05, 2.10), (a, b2, YF - 0.08, YF - 0.02, 0.85, 0.90),
        (a, a + 0.05, YF - 0.08, YF - 0.02, 0.85, 2.10), (b2 - 0.05, b2, YF - 0.08, YF - 0.02, 0.85, 2.10),
        ((a + b2) / 2 - 0.025, (a + b2) / 2 + 0.025, YF - 0.07, YF - 0.03, 0.85, 2.10)], M["porte"], b=0.004)
    box("SAL_Fenetre_Facade_%d_Vitre" % k, a + 0.04, b2 - 0.04, YF - 0.055, YF - 0.05, 0.9, 2.05, M["verre"])
    box("SAL_Fenetre_Facade_%d_Rebord" % k, a - 0.04, b2 + 0.04, YF - 0.02, YF + 0.20, 0.82, 0.85, M["ceram_b"],
        b=0.004)
    curtain("SAL_Voilage_Facade_%d_G" % k, a - 0.10, a + 0.30, YF + 0.10, 2.20, 0.03, 3, 0.03, M["tissu_rideau"],
            seed=k)
    curtain("SAL_Voilage_Facade_%d_D" % k, b2 - 0.30, b2 + 0.10, YF + 0.10, 2.20, 0.03, 3, 0.03, M["tissu_rideau"],
            seed=k + 5)
    tube("SAL_Tringle_Facade_%d" % k, [(a - 0.20, YF + 0.10, 2.22), ((a + b2) / 2, YF + 0.10, 2.22),
                                       (b2 + 0.20, YF + 0.10, 2.22)], 0.012, M["laiton"])

# Porte du vestibule (mur gauche), ouverte vers le vestibule ; passage vers le hall (mur droit)
def chambranle(name, axis, c, a, b2, sign):
    if axis == "x":      # porte dans un mur le long de Y (mur gauche/droit) ; c = X de la face
        xa, xb = sorted((c, c + sign * 0.02))
        lst = [(xa, xb, a - 0.07, a, 0, 2.12), (xa, xb, b2, b2 + 0.07, 0, 2.12), (xa, xb, a - 0.07, b2 + 0.07, 2.05, 2.12)]
    boxes(name, lst, M["porte"], b=0.004)
chambranle("SAL_Porte_Vestibule_Chambranle", "x", X0, DG0, DG1, +1)
chambranle("SAL_Passage_Hall_Chambranle", "x", X1, DD0, DD1, -1)
pv = box("SAL_Porte_Vestibule_Battant", -0.02, 0.02, 0.0, DG1 - DG0 - 0.01, 0.01, 2.03, M["porte"], b=0.004)
pv.location = (X0 - 0.06, DG1, 0.0)        # charniere cote fond, ouverte a ~110 degres dans le vestibule
pv.rotation_euler = (0, 0, math.radians(110))
sphere("SAL_Porte_Vestibule_Poignee", X0 - 0.06 - 0.82 * 0.94, DG1 - 0.82 * 0.34 - 0.03, 1.00, (0.022, 0.022, 0.022),
       M["laiton"])
box("SAL_Vestibule_Sol", X0 - 1.6, X0 - 0.12, 0.9, 2.6, -0.02, 0.0, M["parquet"][1])
box("SAL_Vestibule_Mur", X0 - 1.6, X0 - 1.5, 0.9, 2.6, 0, CEIL, M["mur"])

# ======================================================================== MOBILIER
COL = "20_MOBILIER"
# ---------------------------------------------------------------- Z2 coffre a jouets (peint corail)
CH0, CH1 = 3.62, 4.22
boxes("SAL_Coffre_Caisse", [(CH0, CH1, 1.96, 2.40, 0.02, 0.31)], M["peint_c"], b=0.012)
boxes("SAL_Coffre_Socle", [(CH0 - 0.01, CH1 + 0.01, 1.95, 2.41, 0.0, 0.035)], M["peint_m"], b=0.006)
boxes("SAL_Coffre_Panneaux", [(CH0 + 0.04 + k * 0.18, CH0 + 0.18 + k * 0.18, 1.952, 1.96, 0.07, 0.26)
                               for k in range(3)], M["peint_m"], b=0.004)
lid = box("SAL_Coffre_Couvercle", CH0 - 0.012, CH1 + 0.012, -0.47, 0.0, -0.018, 0.018, M["peint_c"], b=0.008)
lid.data.transform(Matrix.Translation((0, 0, -F)))
lid.location = (0, 2.41, F + 0.328)
lid.rotation_euler = (math.radians(-4), 0, 0)              # entrouvert : un bras de peluche depasse
boxes("SAL_Coffre_Coins_Laiton", [(x, x + 0.03, 1.95, 1.965, 0.02, 0.06) for x in (CH0, CH1 - 0.03)] +
      [(x, x + 0.03, 1.95, 1.965, 0.27, 0.31) for x in (CH0, CH1 - 0.03)], M["laiton"])
for s, x in (("G", CH0 - 0.012), ("D", CH1 + 0.012)):
    tube("SAL_Coffre_Poignee_Corde_" + s, [(x, 2.10, 0.22), (x + (-0.03 if s == "G" else 0.03), 2.18, 0.17),
                                             (x, 2.26, 0.22)], 0.009, M["osier"])
tube("SAL_Coffre_Bras_Peluche", [(3.95, 1.97, 0.30), (3.96, 1.93, 0.27), (3.97, 1.91, 0.22)], 0.022,
     M["peluche_c"])

# ---------------------------------------------------------------- Z2 table basse en noyer (poussee contre le mur)
TB0, TB1, TY0, TY1 = 4.30, 5.22, 1.92, 2.40
box("SAL_TableBasse_Plateau", TB0, TB1, TY0, TY1, 0.405, 0.44, M["noyer"], b=0.008, seg=3)
box("SAL_TableBasse_Tablette", TB0 + 0.03, TB1 - 0.03, TY0 + 0.03, TY1 - 0.03, 0.10, 0.12, M["noyer"], b=0.004)
for k, (x, y) in enumerate([(TB0 + 0.05, TY0 + 0.05), (TB1 - 0.05, TY0 + 0.05), (TB0 + 0.05, TY1 - 0.05),
                            (TB1 - 0.05, TY1 - 0.05)]):
    cyl("SAL_TableBasse_Pied_%d" % k, x, y, 0.0, 0.405, 0.016, M["noyer"], r2=0.024, seg=16)
cyl("SAL_TableBasse_Trace_Verre", 5.02, 2.30, 0.4401, 0.4405, 0.035, M["sous_couche"], seg=24, b=0)

# ---------------------------------------------------------------- Z2 pouf tricote
lathe("SAL_Pouf_Tricot", [(0, 0), (0.19, 0.0), (0.21, 0.03), (0.225, 0.14), (0.225, 0.28), (0.21, 0.38),
                          (0.17, 0.415), (0.08, 0.425), (0, 0.428)], 5.51, LANE, 0.0, M["pouf"], seg=48, sub=2)

# ---------------------------------------------------------------- Z3 canape en velours moutarde
SA0, SA1, SY0, SY1 = 5.90, 8.20, 1.52, 2.42
box("SAL_Canape_Socle", 6.06, 8.04, 1.56, 2.30, 0.18, 0.40, M["velours"], b=0.03, seg=3)
box("SAL_Canape_Dossier_Structure", SA0 + 0.02, SA1 - 0.02, 2.20, SY1, 0.18, 0.80, M["velours"], b=0.05, seg=4)
for s, (a, b2) in (("G", (SA0, SA0 + 0.18)), ("D", (SA1 - 0.18, SA1))):
    box("SAL_Canape_Accoudoir_" + s, a, b2, SY0, SY1, 0.18, 0.55, M["velours"], b=0.03, seg=3)
    rl = cyl("SAL_Canape_Accoudoir_%s_Rouleau" % s, 0, 0, -0.45, 0.45, 0.09, M["velours"], seg=40, b=0.02)
    rl.location = ((a + b2) / 2, (SY0 + SY1) / 2, F + 0.55)
    rl.rotation_euler = (math.radians(90), 0, 0)
    rl.data.transform(Matrix.Translation((0, 0, -F)))
    tube("SAL_Canape_Accoudoir_%s_Couture" % s, [((a + b2) / 2 - 0.09 * math.cos(t), SY0 - 0.003,
                                                   0.55 + 0.09 * math.sin(t)) for t in
                                                  [math.radians(d) for d in range(-90, 271, 30)]], 0.005,
         M["velours_f"])
CW = (8.02 - 6.08) / 3
for i in range(3):
    xa = 6.08 + CW * i
    dx = 0.025 if i == 2 else 0.0                      # coussin d'assise un peu tire vers l'avant
    cushion("SAL_Canape_Coussin_Assise_%d" % i, xa + CW / 2, (1.53 + 2.22) / 2 - dx, 0.485, CW - 0.008, 0.69,
            0.16, M["velours"], puff=0.22, sag=0.05 + 0.03 * (i == 1), rot=(0, 0, math.radians(2 if i == 2 else 0)),
            seed=10 + i, piping=M["velours_f"])
    cushion("SAL_Canape_Coussin_Dossier_%d" % i, xa + CW / 2, 2.12, 0.69, CW - 0.01, 0.24, 0.38, M["velours"],
            puff=0.30, sag=0.0, rot=(math.radians(-12), 0, math.radians(-1.5 + 1.5 * i)), seed=20 + i,
            piping=M["velours_f"])
for k, (x, y) in enumerate([(5.97, 1.58), (7.05, 1.58), (8.13, 1.58), (5.97, 2.36), (7.05, 2.36), (8.13, 2.36)]):
    cyl("SAL_Canape_Pied_%d" % k, x, y, 0.0, 0.18, 0.016, M["noyer"], r2=0.024, seg=16)
# coussins deco (sur l'assise, hors couloir de jeu) et un tombe sur le tapis
cushion("SAL_Coussin_Deco_Corail", 6.34, 1.86, 0.76, 0.40, 0.40, 0.12, M["corail"], puff=0.42, bulge=0.03,
        rot=(math.radians(-104), 0, math.radians(8)), seed=31, piping=M["prune"])
cushion("SAL_Coussin_Deco_Prune", 7.74, 1.88, 0.76, 0.40, 0.40, 0.12, M["prune"], puff=0.42, bulge=0.03,
        rot=(math.radians(-106), 0, math.radians(-7)), seed=32, piping=M["corail"])
cushion("SAL_Coussin_Deco_Tombe", 6.30, 0.70, 0.065, 0.42, 0.42, 0.13, M["creme"], puff=0.6,
        rot=(0, math.radians(4), math.radians(28)), seed=33)
# plaid raye drape sur l'accoudoir gauche
cloth_grid("SAL_Plaid_Accoudoir", [(6.32, 0.575), (6.18, 0.585), (6.08, 0.62), (6.03, 0.655), (5.99, 0.665),
                                   (5.94, 0.65), (5.895, 0.60), (5.885, 0.50), (5.88, 0.36), (5.885, 0.27)],
           1.62, 2.01, M["plaid"], amp=0.012, waves=5, seed=4)

# ---------------------------------------------------------------- Z3 rebord + rideaux de la fenetre du fond
tube("SAL_Tringle_Fond", [(5.95, 2.37, 2.15), (7.05, 2.37, 2.15), (8.15, 2.37, 2.15)], 0.013, M["laiton"])
for s, x in (("G", 5.93), ("D", 8.17)):
    sphere("SAL_Tringle_Fond_Embout_" + s, x, 2.37, 2.15, (0.028, 0.028, 0.028), M["laiton"])
    box("SAL_Tringle_Fond_Support_" + s, x + (0.08 if s == "G" else -0.09), x + (0.09 if s == "G" else -0.08),
        2.37, YW, 2.13, 2.16, M["laiton"])
curtain("SAL_Rideau_Fond_G", 6.00, 6.40, 2.37, 2.13, 0.92, 4, 0.035, M["prune"], flare=0.35, seed=1)
curtain("SAL_Rideau_Fond_D", 7.70, 8.10, 2.37, 2.13, 0.92, 4, 0.035, M["prune"], flare=0.35, seed=2)
for k in range(14):
    x = 6.0 + 0.4 * (k % 7) / 6 + (1.7 if k >= 7 else 0)
    tube("SAL_Rideau_Anneau_%d" % k, [(x - 0.012, 2.37, 2.15), (x, 2.37, 2.137), (x + 0.012, 2.37, 2.15),
                                       (x, 2.37, 2.163)], 0.003, M["laiton"], cyclic=True)

# ---------------------------------------------------------------- Z4 gueridon (bout de canape) + lampe
GX, GY = 8.48, 2.22
lathe("SAL_Gueridon_Plateau", [(0, 0.53), (0.205, 0.53), (0.212, 0.537), (0.212, 0.553), (0.205, 0.56),
                               (0, 0.56)], GX, GY, 0.0, M["chene"], seg=48)
for k, (ang, rt, rb) in enumerate([(60, 0.12, 0.20), (120, 0.12, 0.20), (270, 0.10, 0.22)]):
    a = math.radians(ang)
    tube("SAL_Gueridon_Pied_%d" % k, [(GX + rt * math.cos(a), GY + rt * math.sin(a), 0.53),
                                      (GX + rb * math.cos(a), GY + rb * math.sin(a), 0.0)], 0.014, M["noyer"],
         order=2)
LX, LY = 8.58, 2.36
lathe("SAL_Lampe_Chevet_Pied", [(0, 0), (0.05, 0), (0.052, 0.01), (0.045, 0.05), (0.055, 0.11), (0.03, 0.17),
                                (0.012, 0.19), (0.008, 0.21), (0, 0.21)], LX, LY, 0.56, M["ceram_j"], seg=36, sub=1)
lathe("SAL_Lampe_Chevet_AbatJour", [(0.085, 0.18), (0.065, 0.36), (0.062, 0.36), (0.082, 0.18)], LX, LY, 0.56,
      M["abat"], seg=40)
sphere("SAL_Lampe_Chevet_Ampoule", LX, LY, 0.80, (0.025, 0.025, 0.03), M["ampoule"], seg=12)

# ---------------------------------------------------------------- Z4 suspension en laiton (point de grappin G1)
G1X, G1H = 8.15, 1.62
tube("SAL_Suspension_Fil", [(G1X, LANE, CEIL), (G1X, LANE, 1.95), (G1X, LANE, 1.74)], 0.004, M["plast_n"], order=2)
cyl("SAL_Suspension_Rosace", G1X, LANE, CEIL - 0.02, CEIL, 0.05, M["laiton"])
lathe("SAL_Suspension_Dome", [(0.015, 0.165), (0.03, 0.155), (0.07, 0.12), (0.12, 0.06), (0.15, 0.0),
                              (0.145, 0.0), (0.115, 0.055), (0.065, 0.115), (0.025, 0.15), (0.012, 0.16)],
      G1X, LANE, G1H - 0.04, M["laiton"], seg=48, sub=1)
sphere("SAL_Suspension_Ampoule", G1X, LANE, G1H + 0.02, (0.04, 0.04, 0.05), M["ampoule"], seg=16)

# ---------------------------------------------------------------- Z5 meuble TV suspendu (laque blanche + chene)
TV0, TV1, TVY0, TVY1 = 8.78, 10.05, 2.00, 2.41
boxes("SAL_MeubleTV_Caisson", [(TV0, 9.22, TVY0 + 0.01, TVY1, 0.10, 0.48), (9.66, TV1, TVY0 + 0.01, TVY1, 0.10, 0.48),
                                (9.22, 9.66, TVY0 + 0.26, TVY1, 0.10, 0.48), (9.22, 9.66, TVY0 + 0.01, TVY1, 0.10, 0.12),
                                (9.22, 9.66, TVY0 + 0.01, TVY1, 0.46, 0.48)], M["laque"], b=0.004)
box("SAL_MeubleTV_Plateau", TV0 - 0.01, TV1 + 0.01, TVY0, TVY1, 0.48, 0.50, M["chene"], b=0.004)
# niche ouverte (console + box internet), tiroir gauche entrouvert, abattant droit
box("SAL_MeubleTV_Niche_Fond", 9.24, 9.64, TVY0 + 0.25, TVY0 + 0.26, 0.14, 0.44, M["chene"])
boxes("SAL_MeubleTV_Niche_Bords", [(9.22, 9.24, TVY0, TVY0 + 0.26, 0.12, 0.46), (9.64, 9.66, TVY0, TVY0 + 0.26, 0.12,
                                                                                   0.46),
                                   (9.22, 9.66, TVY0, TVY0 + 0.26, 0.12, 0.14), (9.22, 9.66, TVY0, TVY0 + 0.26, 0.44,
                                                                                  0.46)], M["chene"])
box("SAL_MeubleTV_Tiroir_Facade", 8.80, 9.20, TVY0 - 0.21, TVY0 - 0.19, 0.12, 0.46, M["laque"], b=0.006)
boxes("SAL_MeubleTV_Tiroir_Caisson", [(8.82, 9.18, TVY0 - 0.19, TVY0 + 0.01, 0.14, 0.15),
                                     (8.82, 8.83, TVY0 - 0.19, TVY0 + 0.01, 0.14, 0.40),
                                     (9.17, 9.18, TVY0 - 0.19, TVY0 + 0.01, 0.14, 0.40)], M["chene"])
box("SAL_MeubleTV_Tiroir_Poignee", 8.92, 9.08, TVY0 - 0.215, TVY0 - 0.21, 0.42, 0.43, M["laiton"])
box("SAL_MeubleTV_Abattant", 9.68, 10.03, TVY0 - 0.002, TVY0 + 0.01, 0.12, 0.46, M["laque"], b=0.004)
box("SAL_MeubleTV_Abattant_Prise", 9.80, 9.92, TVY0 - 0.004, TVY0, 0.42, 0.43, M["laiton"])
# console et box dans la niche
box("SAL_Console_Salon", 9.27, 9.55, TVY0 + 0.03, TVY0 + 0.24, 0.14, 0.20, M["plast_b"], b=0.01)
box("SAL_Console_Salon_Fente", 9.30, 9.50, TVY0 + 0.028, TVY0 + 0.03, 0.17, 0.175, M["plast_n"])
box("SAL_Console_Salon_LED", 9.52, 9.53, TVY0 + 0.027, TVY0 + 0.03, 0.155, 0.16, M["led_b"])
box("SAL_Box_Internet", 9.30, 9.52, TVY0 + 0.05, TVY0 + 0.22, 0.25, 0.29, M["plast_n"], b=0.008)
boxes("SAL_Box_Internet_LEDs", [(9.33 + 0.02 * k, 9.335 + 0.02 * k, TVY0 + 0.048, TVY0 + 0.05, 0.27, 0.275)
                                 for k in range(4)], M["led_v"])

# TV murale (decor, derriere le couloir de jeu) + support + cables
TVX0, TVX1, TVH0, TVH1 = 8.92, 9.92, 0.82, 1.40
box("SAL_TV_Cadre", TVX0, TVX1, 2.375, 2.415, TVH0, TVH1, M["plast_n"], b=0.006)
box("SAL_TV_Ecran", TVX0 + 0.012, TVX1 - 0.012, 2.372, 2.375, TVH0 + 0.025, TVH1 - 0.012, M["ecran"])
box("SAL_TV_LED_Veille", 9.40, 9.44, 2.371, 2.373, TVH0 + 0.006, TVH0 + 0.012, M["led_r"])
box("SAL_TV_Support_Mural", 9.25, 9.59, 2.415, YW, 0.95, 1.25, M["metal_n"])
tube("SAL_TV_Cables", [(9.60, 2.43, 0.84), (9.62, 2.435, 0.70), (9.58, 2.44, 0.55), (9.60, 2.44, 0.49)], 0.007,
     M["plast_n"])

# Etagere haute au-dessus de la TV (chemin haut) + equerres
SH0, SH1 = 8.80, 10.70
box("SAL_Etagere_Haute", SH0, SH1, 2.20, YW, 1.49, 1.52, M["chene"], b=0.004)
for k, x in enumerate((8.95, 9.75, 10.55)):
    boxes("SAL_Etagere_Haute_Equerre_%d" % k, [(x, x + 0.015, 2.32, YW, 1.37, 1.49),
                                               (x, x + 0.015, 2.25, YW, 1.47, 1.49)], M["metal_n"])

# ---------------------------------------------------------------- Z6 bibliotheque en escalier (chene)
BX0, BW, BH, BY0, BY1 = 10.25, 0.26, 0.38, 2.08, 2.40
T = 0.018
lst = []
for k in range(5):
    xa, xb, top = BX0 + BW * k, BX0 + BW * (k + 1), BH * (k + 1)
    lst.append((xa, xb, BY0, BY1, top - T, top))                    # dessus
    lst.append((xa, xb, BY1 - 0.008, BY1, 0.0, top))               # dos
    lst.append((xa, xb, BY0, BY0 + 0.02, 0.0, 0.03))               # plinthe
    for j in range(1, k + 1):
        lst.append((xa, xb, BY0, BY1, BH * j - T, BH * j))          # tablettes
for k in range(6):
    xa = BX0 + BW * k
    hgt = BH * min(5, k + 1) if k < 5 else BH * 5
    hgt = max(BH * k if k else 0, BH * (k + 1) if k < 5 else 0) if k < 5 else BH * 5
    lst.append((xa - (T if k else 0), xa + (0 if k else T), BY0, BY1, 0.0, hgt))   # montants
boxes("SAL_Bibliotheque_Structure", lst, M["chene"], b=0.003)
# contenu des cases : livres, boites, vase, photo
rnd = random.Random(42)
for k in range(5):
    xa = BX0 + BW * k
    for j in range(k + 1):
        h0 = BH * j + (0.0 if j else 0.03) + (0 if j == 0 else 0.0)
        if j == 0:
            h0 = 0.03
        cell = (k, j)
        if cell in ((1, 0), (3, 2)):
            cyl("SAL_Biblio_Vase_%d%d" % cell, xa + BW / 2, 2.26, h0, h0 + 0.20, 0.045, M["ceram_bl"], r2=0.03)
        elif cell in ((2, 1), (4, 3)):
            box("SAL_Biblio_Boite_%d%d" % cell, xa + 0.03, xa + BW - 0.03, 2.12, 2.38, h0, h0 + 0.14,
                M["osier"], b=0.006)
        elif cell == (4, 1):
            box("SAL_Biblio_Cadre_Photo", xa + 0.05, xa + 0.20, 2.30, 2.32, h0, h0 + 0.20, M["noyer"], b=0.003)
            box("SAL_Biblio_Cadre_Photo_Image", xa + 0.07, xa + 0.18, 2.295, 2.30, h0 + 0.025, h0 + 0.175,
                M["photo"][1])
        else:
            books_row("SAL_Biblio_Livres_%d%d" % cell, xa + T, xa + BW - 0.002, 2.12, 2.39, h0,
                      BH - T - 0.06, seed=100 + 10 * k + j)

# ---------------------------------------------------------------- Z7 pouf poire (reception) + passage
cushion("SAL_Pouf_Poire", 11.84, 2.16, 0.175, 0.46, 0.50, 0.36, M["poire"], puff=0.55, sag=0.12, bulge=0.12,
        rot=(0, 0, math.radians(12)), seed=51, cuts=8)

# ======================================================================== ACCESSOIRES (lisibles, dans ou pres du couloir)
COL = "30_ACCESSOIRES"
# cubes en bois (premiers sauts)
cols_cube = [mat("SAL_Cube_%d" % i, c, 0.45, coat=0.3) for i, c in
             enumerate([(0.9, 0.2, 0.1), (0.1, 0.4, 0.9), (1.0, 0.7, 0.05), (0.1, 0.6, 0.3)])]
for k, (x, h, mi, rz) in enumerate([(2.62, 0.0, 0, 6), (2.82, 0.0, 1, -4), (2.825, 0.08, 2, 9),
                                    (3.05, 0.0, 3, 20)]):
    c = box("SAL_Cube_Bois_%d" % k, -0.04, 0.04, -0.04, 0.04, 0.0, 0.08, cols_cube[mi], b=0.008)
    c.data.transform(Matrix.Translation((0, 0, -F)))
    c.location = (x + 0.04, LANE + (0.0 if k < 3 else -0.25), F + h)
    c.rotation_euler = (0, 0, math.radians(rz))
# pile de magazines au sol
bm = bmesh.new()
rnd = random.Random(5)
h = 0.0
for i in range(10):
    t = rnd.uniform(0.010, 0.015)
    vs = bm_box(bm, 3.25, 3.52, 2.01, 2.29, h, h + t, mi=rnd.randrange(len(PAL)))
    bmesh.ops.rotate(bm, cent=Vector((3.385, 2.15, 0)), matrix=Matrix.Rotation(math.radians(rnd.uniform(-7, 7)), 3,
                                                                              "Z"), verts=vs)
    bmesh.ops.translate(bm, vec=(rnd.uniform(-0.015, 0.015), rnd.uniform(-0.015, 0.015), 0), verts=vs)
    h += t
mk("SAL_Magazines_Pile_Sol", bm, M["couv"])
# sur la table basse : magazines, telecommande, verres, bol de clementines, dessin et crayons
bm = bmesh.new()
h = 0.44
for i in range(4):
    vs = bm_box(bm, 4.40, 4.66, 2.03, 2.30, h, h + 0.007, mi=(3 * i + 1) % len(PAL))
    bmesh.ops.rotate(bm, cent=Vector((4.53, 2.165, 0)), matrix=Matrix.Rotation(math.radians(9 * i - 12), 3, "Z"),
                     verts=vs)
    h += 0.007
mk("SAL_TableBasse_Magazines", bm, M["couv"])
rc = box("SAL_Telecommande", -0.085, 0.085, -0.022, 0.022, 0.0, 0.02, M["plast_n"], b=0.008)
rc.data.transform(Matrix.Translation((0, 0, -F)))
rc.location, rc.rotation_euler = (4.86, 2.12, F + 0.44), (0, 0, math.radians(-14))
boxes("SAL_Telecommande_Boutons", [(4.80 + 0.02 * k, 4.81 + 0.02 * k, 2.115, 2.125, 0.46, 0.463) for k in range(5)],
      M["led_r"])
for k, (x, y) in enumerate([(5.10, 2.16), (5.00, 2.34)]):
    lathe("SAL_Verre_%d" % k, [(0, 0), (0.030, 0), (0.033, 0.005), (0.036, 0.10), (0.034, 0.10), (0.031, 0.008),
                               (0, 0.008)], x, y, 0.44, M["verre"], seg=32)
    cyl("SAL_Verre_%d_Jus" % k, x, y, 0.448, 0.448 + (0.06 if k == 0 else 0.02), 0.031, M["jus"], r2=0.033, b=0)
cyl("SAL_Dessous_De_Verre", 5.10, 2.16, 0.44, 0.444, 0.045, M["liege"] if "liege" in M else M["chene"], b=0)
lathe("SAL_Bol_Clementines", [(0, 0), (0.05, 0), (0.09, 0.04), (0.11, 0.07), (0.105, 0.07), (0.085, 0.04),
                              (0.045, 0.008), (0, 0.008)], 4.82, 2.33, 0.44, M["ceram_bl"], seg=40, sub=1)
cl = mat("SAL_Clementine", (1.0, 0.35, 0.02), 0.45, coat=0.3)
for k, (dx, dy, dh) in enumerate([(-0.03, -0.02, 0.04), (0.03, 0.01, 0.04), (0.0, 0.03, 0.045), (0.005, -0.005, 0.08)]):
    sphere("SAL_Clementine_%d" % k, 4.82 + dx, 2.33 + dy, 0.44 + dh, (0.03, 0.03, 0.027), cl, seg=16)
box("SAL_Dessin_Enfant", 4.95, 5.18, 1.93, 2.06, 0.4402, 0.4405, M["papier"]).rotation_euler = (0, 0, 0.0)
for k in range(5):
    cr = cyl("SAL_Crayon_%d" % k, 0, 0, 0, 0.12, 0.004, M["couv"][k], seg=6, b=0)
    cr.location = (4.97 + 0.04 * k, 1.97 + 0.01 * k, F + 0.445)
    cr.rotation_euler = (math.radians(90), 0, math.radians(70 + 25 * k))
    cr.data.transform(Matrix.Translation((0, 0, -F)))
# tablette basse : jeux de societe
bm = bmesh.new()
rnd = random.Random(9)
for i, (w, dp, t) in enumerate([(0.30, 0.10, 0.05), (0.26, 0.10, 0.06), (0.22, 0.09, 0.04)]):
    bm_box(bm, 4.42 + 0.01 * i, 4.42 + w, 2.27, 2.27 + dp, 0.12 + 0.05 * i, 0.12 + 0.05 * i + t, mi=i * 3 + 2)
mk("SAL_Jeux_Societe", bm, M["couv"])
# gueridon : mug, telephone
lathe("SAL_Mug", [(0, 0), (0.035, 0), (0.037, 0.005), (0.038, 0.09), (0.034, 0.09), (0.032, 0.01), (0, 0.01)],
      8.36, 2.12, 0.56, M["ceram_b"], seg=32)
tube("SAL_Mug_Anse", [(8.398, 2.12, 0.075 + 0.56), (8.425, 2.12, 0.06 + 0.56), (8.42, 2.12, 0.03 + 0.56),
                      (8.397, 2.12, 0.02 + 0.56)], 0.006, M["ceram_b"])
box("SAL_Telephone", 8.47, 8.54, 2.09, 2.23, 0.56, 0.568, M["plast_n"], b=0.004)
tube("SAL_Telephone_Cable", [(8.54, 2.16, 0.563), (8.60, 2.20, 0.56), (8.66, 2.32, 0.50), (8.70, 2.43, 0.30),
                             (8.72, 2.44, 0.14)], 0.003, M["plast_b"])
# meuble TV : manette, boitiers de jeux, cables dans le tiroir
box("SAL_Manette_Corps", 9.52, 9.66, 2.08, 2.16, 0.50, 0.53, M["plast_n"], b=0.012)
bm = bmesh.new()
rnd = random.Random(11)
book_stack(bm, 9.82, 2.15, 0.50, 4, rnd, 0.13, 0.135, 0.17, 0.17, 0.014, 0.014)
mk("SAL_Boitiers_Jeux", bm, M["couv"] + [M["plast_n"], M["plast_b"]])
box("SAL_Console_Portable", 8.86, 9.16, 2.08, 2.22, 0.50, 0.53, M["plast_n"], b=0.008)
boxes("SAL_Console_Portable_Joycons", [(8.86, 8.90, 2.08, 2.22, 0.502, 0.528), (9.12, 9.16, 2.08, 2.22, 0.502, 0.528)],
      [mat("SAL_Plastique_Rouge", (0.9, 0.05, 0.05), 0.3, coat=0.4)], b=0.006)
for k in range(3):
    tube("SAL_Tiroir_Cable_%d" % k, [(8.86 + 0.1 * k, 1.85, 0.16), (8.95 + 0.1 * k, 1.90, 0.20),
                                      (8.90 + 0.1 * k, 1.97, 0.17), (8.98 + 0.08 * k, 1.84, 0.33)], 0.004,
         M["plast_n"] if k != 1 else M["plast_b"])
box("SAL_Tiroir_Manette", 8.95, 9.09, 1.86, 1.94, 0.15, 0.18, M["plast_b"], b=0.01)
# multiprise et cables au pied du meuble (contre le mur, hors couloir)
box("SAL_Multiprise", 9.70, 9.98, 2.38, 2.43, 0.0, 0.035, M["plast_b"], b=0.006)
for k, x in enumerate((9.75, 9.82, 9.90)):
    tube("SAL_Multiprise_Cable_%d" % k, [(x, 2.40, 0.035), (x + 0.02, 2.43, 0.15), (x - 0.05, 2.44, 0.35),
                                          (x - 0.10, 2.44, 0.49)], 0.0035, M["plast_n"])
tube("SAL_Lampe_Cable", [(LX, LY + 0.04, 0.56), (8.62, 2.43, 0.45), (8.70, 2.44, 0.12), (9.70, 2.42, 0.01)],
     0.003, M["plast_b"])
# etagere haute : livres, vase, enceinte, pothos retombant (au fond, hors couloir)
books_row("SAL_Etagere_Haute_Livres", 9.95, 10.35, 2.30, 2.44, 1.52, 0.24, seed=7, gap=0.2)
lathe("SAL_Etagere_Haute_Vase", [(0, 0), (0.04, 0), (0.06, 0.06), (0.05, 0.16), (0.025, 0.22), (0.03, 0.25),
                                 (0.027, 0.25), (0.021, 0.22), (0, 0.22)], 9.15, 2.37, 1.52, M["ceram_b"], seg=36, sub=1)
box("SAL_Enceinte", 9.40, 9.55, 2.30, 2.43, 1.52, 1.75, M["plast_n"], b=0.01)
box("SAL_Enceinte_Membrane", 9.43, 9.52, 2.296, 2.30, 1.56, 1.69, M["metal_n"], b=0.01)
# pothos : pot + lianes qui retombent derriere le couloir
PX, PY = 10.55, 2.37
lathe("SAL_Pothos_Pot", [(0, 0), (0.05, 0), (0.06, 0.10), (0.065, 0.11), (0.058, 0.11), (0, 0.095)], PX, PY, 1.52,
      M["terre"], seg=32)
cu = bpy.data.curves.new("SAL_Pothos_Lianes", "CURVE")
cu.dimensions, cu.bevel_depth, cu.bevel_resolution = "3D", 0.003, 2
cu.materials.append(M["tige"])
bm = bmesh.new()
rnd = random.Random(3)
for v in range(4):
    x = PX - 0.04 + 0.03 * v
    pts = [(x, PY, 1.62), (x + 0.05 * (v - 1.5), 2.43, 1.55), (x + 0.08 * (v - 1.5), 2.43, 1.35 - 0.08 * v),
           (x + 0.05 * (v - 2), 2.425, 1.10 - 0.1 * v)]
    add_spline(cu, pts)
    for s in range(9):
        t = s / 8
        a, b2 = pts[min(3, int(t * 3))], pts[min(3, int(t * 3) + 1)]
        f = t * 3 - int(t * 3)
        p = Vector((a[0] + (b2[0] - a[0]) * f, a[1] + (b2[1] - a[1]) * f, F + a[2] + (b2[2] - a[2]) * f))
        sdir = rnd.choice((-1, 1))
        bm_leaf(bm, p, (0.6 * sdir, -0.4, -0.3), 0.06, 0.045, droop=0.2, cup=0.25, mi=rnd.randrange(2))
link(bpy.data.objects.new("SAL_Pothos_Lianes", cu))
mk("SAL_Pothos_Feuilles", bm, [M["feuille2"], M["feuille"]], smooth=True)
# rebord de fenetre : succulentes et dessin (au fond)
for k, x in enumerate((6.55, 7.50)):
    lathe("SAL_Rebord_Pot_%d" % k, [(0, 0), (0.04, 0), (0.045, 0.07), (0.05, 0.08), (0.044, 0.08), (0, 0.07)],
          x, 2.39, 1.10, M["terre"] if k else M["ceram_bl"], seg=28)
    bm = bmesh.new()
    for i in range(14):
        a = i * 2.4
        rr = 0.008 + 0.002 * i
        bm_leaf(bm, (x + rr * math.cos(a), 2.39 + rr * math.sin(a), F + 1.17), (math.cos(a), math.sin(a), 0.8 -
                                                                                0.04 * i), 0.035, 0.022,
                droop=0.15, cup=0.5)
    mk("SAL_Rebord_Succulente_%d" % k, bm, M["succulente"], smooth=True)
box("SAL_Rebord_Dessin_Cadre", 6.88, 7.06, 2.415, 2.43, 1.10, 1.25, M["laiton"], b=0.003)
box("SAL_Rebord_Dessin", 6.895, 7.045, 2.412, 2.415, 1.115, 1.235, M["photo"][3])
# sous le canape : moutons de poussiere, chaussette, piece, telephone perdu (lumineux), dinosaure
rnd = random.Random(13)
for k, (x, y) in enumerate([(6.35, 2.12), (6.95, 1.95), (7.65, 2.18), (9.20, 2.20), (9.85, 2.12)]):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0)
    for v in bm.verts:
        v.co *= 1 + rnd.uniform(-0.35, 0.35)
    bmesh.ops.scale(bm, vec=(0.035, 0.03, 0.018), verts=bm.verts)
    ob = mk("SAL_Mouton_Poussiere_%d" % k, bm, M["poussiere"], smooth=True)
    ob.location = (x, y, F + 0.015)
cloth_grid("SAL_Chaussette_Perdue", [(6.70, 0.006), (6.78, 0.012), (6.84, 0.006)], 2.05, 2.10, M["corail"],
           amp=0.004, seed=8, thick=0.006)
cyl("SAL_Piece_Perdue", 7.30, 2.22, 0.0, 0.003, 0.012, M["laiton"], seg=16, b=0)
box("SAL_Telephone_Perdu", 7.42, 7.49, 2.04, 2.18, 0.0, 0.008, M["plast_n"], b=0.003)
box("SAL_Telephone_Perdu_Ecran", 7.425, 7.485, 2.045, 2.175, 0.008, 0.0085, M["ecran_tel"])
dino = mat("SAL_Plastique_Vert_Dino", (0.15, 0.6, 0.1), 0.35, coat=0.5)
sphere("SAL_Dino_Corps", 6.62, 1.78, 0.04, (0.05, 0.025, 0.03), dino, seg=16)
tube("SAL_Dino_Cou_Queue", [(6.53, 1.78, 0.03), (6.58, 1.78, 0.04), (6.66, 1.78, 0.045), (6.70, 1.78, 0.08),
                            (6.72, 1.78, 0.10)], 0.012, dino)
for k, x in enumerate((6.59, 6.65)):
    cyl("SAL_Dino_Patte_%d" % k, x, 1.78, 0.0, 0.03, 0.009, dino, b=0)
# panier en osier avec jouets (marche de la route basse)
lathe("SAL_Panier_Osier", [(0, 0), (0.075, 0), (0.085, 0.02), (0.09, 0.19), (0.094, 0.20), (0.086, 0.20),
                           (0.08, 0.03), (0, 0.025)], 10.155, 2.23, 0.0, M["osier"], seg=40)
sphere("SAL_Panier_Balle", 10.14, 2.20, 0.19, (0.04, 0.04, 0.04), M["couv"][5], seg=16)
# marches de la bibliotheque : objets poses a DROITE de chaque gradin, contre le montant du gradin suivant
# (on arrive par la gauche du gradin, on monte sur la marche +0,19, puis sur le gradin suivant +0,19)
bm = bmesh.new()
rnd = random.Random(21)
STEP = []
for k in range(4):
    xa = BX0 + BW * (k + 1) - 0.012 - 0.13
    top = BH * (k + 1)
    if k in (0, 2, 3):
        hh = book_stack(bm, xa, 2.20, top, 5, rnd, 0.12, 0.13, 0.20, 0.24, 0.036, 0.040, x_al=xa, y_c=2.22)
    else:
        bm_box(bm, xa, xa + 0.13, 2.11, 2.37, top, top + 0.19, mi=len(PAL) + 2)
        hh = top + 0.19
    STEP.append((xa, xa + 0.13, hh))
mk("SAL_Biblio_Marches", bm, M["couv"] + [M["pages"], M["peint_m"]])
# sommet : globe terrestre (au fond) et guirlande lumineuse
lathe("SAL_Globe_Pied", [(0, 0), (0.05, 0), (0.05, 0.012), (0.01, 0.02), (0.008, 0.08), (0, 0.08)], 11.47, 2.34,
      1.90, M["laiton"], seg=24)
sphere("SAL_Globe", 11.47, 2.34, 2.06, (0.075, 0.075, 0.075), mat_pattern("SAL_Globe_Carte", "noise",
                                                                          (0.05, 0.25, 0.65), (0.15, 0.55, 0.15),
                                                                          6.0, 0.3, coat=0.8), seg=32)
pts = []
for i in range(19):
    t = i / 18
    pts.append((10.10 + 1.95 * t, 2.43, 2.22 - 0.16 * math.sin(math.pi * (t * 3 % 1))))
tube("SAL_Guirlande_Fil", pts, 0.002, M["plast_n"], order=2)
for i, p in enumerate(pts[1:-1]):
    sphere("SAL_Guirlande_Ampoule_%d" % i, p[0], p[1] - 0.01, p[2] - 0.02, (0.012, 0.012, 0.016), M["guirlande"],
           seg=10)

# ======================================================================== DECOR AVANT (vue d'ensemble, hors champ des cameras de jeu)
COL = "35_DECOR_AVANT"
# tapis de jeu en laine a motifs, bordure prune et franges
RX0, RX1, RY0, RY1 = 5.30, 8.70, -0.25, 1.40
box("SAL_Tapis_Champ", RX0 + 0.08, RX1 - 0.08, RY0 + 0.08, RY1 - 0.08, 0.0, 0.012, M["tapis"], b=0.004)
boxes("SAL_Tapis_Bordure", [(RX0, RX1, RY0, RY0 + 0.08, 0, 0.016), (RX0, RX1, RY1 - 0.08, RY1, 0, 0.016),
                            (RX0, RX0 + 0.08, RY0 + 0.08, RY1 - 0.08, 0, 0.016),
                            (RX1 - 0.08, RX1, RY0 + 0.08, RY1 - 0.08, 0, 0.016)], M["tapis_b"], b=0.005)
rnd = random.Random(2)
fr = []
for xe, sgn in ((RX0, -1), (RX1, 1)):
    y = RY0 + 0.03
    while y < RY1 - 0.03:
        L = 0.06 + rnd.uniform(-0.01, 0.01)
        xa, xb = sorted((xe, xe + sgn * L))
        fr.append((xa, xb, y, y + 0.006, 0.0, 0.004))
        y += 0.018
boxes("SAL_Tapis_Franges", fr, M["frange"])
# jouets sur le tapis : voiture, ballon, peluche, cubes
car = mat("SAL_Voiture_Jouet_Rouge", (0.9, 0.05, 0.04), 0.2, coat=1.0)
box("SAL_Voiture_Jouet_Carrosserie", 6.10, 6.26, 0.62, 0.70, 0.02, 0.06, car, b=0.012)
box("SAL_Voiture_Jouet_Habitacle", 6.14, 6.22, 0.63, 0.69, 0.06, 0.09, M["verre"], b=0.01)
for k, (x, y) in enumerate([(6.13, 0.62), (6.23, 0.62), (6.13, 0.70), (6.23, 0.70)]):
    c = cyl("SAL_Voiture_Jouet_Roue_%d" % k, 0, 0, -0.008, 0.008, 0.022, M["plast_n"], seg=16, b=0.003)
    c.location, c.rotation_euler = (x, y, F + 0.022), (math.radians(90), 0, 0)
    c.data.transform(Matrix.Translation((0, 0, -F)))
sphere("SAL_Ballon", 7.95, 0.55, 0.10, (0.10, 0.10, 0.10), mat_pattern("SAL_Ballon_Rayures", "bands", (1.0, 0.85,
                                                                                                     0.1),
                                                                       (0.1, 0.4, 1.0), 6.0, 0.3, coat=0.8),
       seg=32, rot=(0.4, 0.3, 0))
# ours en peluche assis
for (n, x, y, h, r) in [("Corps", 7.40, 0.80, 0.11, (0.08, 0.07, 0.10)), ("Tete", 7.40, 0.80, 0.25, (0.065, 0.06,
                                                                                                     0.06)),
                        ("Oreille_G", 7.35, 0.80, 0.31, (0.022, 0.012, 0.022)),
                        ("Oreille_D", 7.45, 0.80, 0.31, (0.022, 0.012, 0.022)),
                        ("Museau", 7.40, 0.745, 0.235, (0.03, 0.022, 0.024)),
                        ("Bras_G", 7.32, 0.76, 0.12, (0.025, 0.05, 0.025)),
                        ("Bras_D", 7.48, 0.76, 0.12, (0.025, 0.05, 0.025)),
                        ("Jambe_G", 7.36, 0.72, 0.035, (0.03, 0.06, 0.03)),
                        ("Jambe_D", 7.44, 0.72, 0.035, (0.03, 0.06, 0.03))]:
    sphere("SAL_Ours_" + n, x, y, h, r, M["peluche"] if n != "Museau" else M["peluche_c"], seg=20)
for s, x in (("G", 7.38), ("D", 7.42)):
    sphere("SAL_Ours_Oeil_" + s, x, 0.745, 0.265, (0.008, 0.006, 0.008), M["plast_n"], seg=10)
for k, (x, y, mi, rz) in enumerate([(6.60, 0.30, 0, 15), (6.70, 0.36, 2, -10), (6.66, 0.33, 1, 30)]):
    c = box("SAL_Cube_Tapis_%d" % k, -0.04, 0.04, -0.04, 0.04, 0, 0.08, cols_cube[mi], b=0.008)
    c.data.transform(Matrix.Translation((0, 0, -F)))
    c.location, c.rotation_euler = (x, y, F + (0.08 if k == 2 else 0.0)), (0, 0, math.radians(rz))
# fauteuil club en cuir cognac (derriere les cameras de jeu)
FX, FY = 3.05, -0.58
cushion("SAL_Fauteuil_Assise", FX, FY, 0.40, 0.62, 0.62, 0.14, M["cuir"], puff=0.25, sag=0.05, seed=61,
        piping=M["cuir"])
box("SAL_Fauteuil_Base", FX - 0.40, FX + 0.40, FY - 0.36, FY + 0.40, 0.10, 0.34, M["cuir"], b=0.05, seg=3)
box("SAL_Fauteuil_Dossier", FX - 0.40, FX + 0.40, FY - 0.40, FY - 0.24, 0.30, 0.82, M["cuir"], b=0.06, seg=4)
for s, x in (("G", FX - 0.40), ("D", FX + 0.30)):
    box("SAL_Fauteuil_Accoudoir_" + s, x, x + 0.10, FY - 0.40, FY + 0.40, 0.30, 0.62, M["cuir"], b=0.045, seg=3)
for k, (x, y) in enumerate([(FX - 0.34, FY - 0.34), (FX + 0.34, FY - 0.34), (FX - 0.34, FY + 0.34),
                            (FX + 0.34, FY + 0.34)]):
    cyl("SAL_Fauteuil_Pied_%d" % k, x, y, 0, 0.10, 0.02, M["noyer"], r2=0.026, seg=12)
# grande plante (monstera) dans un pot ceramique, coin avant gauche
MX, MY = 10.62, -0.62
lathe("SAL_Monstera_Pot", [(0, 0), (0.15, 0), (0.17, 0.02), (0.20, 0.30), (0.215, 0.33), (0.20, 0.34),
                           (0.185, 0.31), (0, 0.30)], MX, MY, 0.0, M["ceram_b"], seg=48, sub=1)
cyl("SAL_Monstera_Terreau", MX, MY, 0.30, 0.305, 0.18, M["terreau"], b=0)
cu = bpy.data.curves.new("SAL_Monstera_Tiges", "CURVE")
cu.dimensions, cu.bevel_depth, cu.bevel_resolution = "3D", 0.007, 2
cu.materials.append(M["tige"])
bm = bmesh.new()
rnd = random.Random(17)
for i in range(11):
    a = i * 2.4 + rnd.uniform(-0.2, 0.2)
    hgt = rnd.uniform(0.55, 1.15)
    rr = rnd.uniform(0.15, 0.45)
    tip = (MX + rr * math.cos(a), MY + rr * math.sin(a), 0.30 + hgt)
    add_spline(cu, [(MX, MY, 0.31), (MX + rr * 0.3 * math.cos(a), MY + rr * 0.3 * math.sin(a), 0.30 + hgt * 0.6),
                    tip])
    bm_leaf(bm, Vector((tip[0], tip[1], F + tip[2])), (math.cos(a), math.sin(a), 0.25), rnd.uniform(0.26, 0.36),
            rnd.uniform(0.24, 0.32), droop=0.55, cup=0.15, n=9, mi=i % 2)
link(bpy.data.objects.new("SAL_Monstera_Tiges", cu))
mk("SAL_Monstera_Feuilles", bm, [M["feuille"], M["feuille2"]], smooth=True)
for n in ("SAL_Monstera_Tiges", "SAL_Monstera_Feuilles"):     # feuillage resserre : il reste dans la piece
    d_ = bpy.data.objects[n].data
    d_.transform(Matrix.Translation((-MX, -MY, 0)))
    d_.transform(Matrix.Diagonal((0.8, 0.8, 1, 1)))
    d_.transform(Matrix.Translation((MX, MY, 0)))
# cadres photos (mur du fond, au-dessus du coffre et de la table basse)
for k, (x, h, w, hh, ph) in enumerate([(3.45, 1.25, 0.30, 0.40, 0), (3.85, 1.40, 0.40, 0.30, 2),
                                       (3.88, 1.12, 0.22, 0.20, 3), (4.38, 1.20, 0.34, 0.46, 1),
                                       (4.85, 1.35, 0.26, 0.26, 2), (4.85, 1.10, 0.26, 0.18, 0),
                                       (3.60, 1.78, 0.50, 0.32, 1), (4.30, 1.80, 0.28, 0.36, 3)]):
    lst = [(x, x + w, YW - 0.022, YW - 0.002, h, h + 0.025), (x, x + w, YW - 0.022, YW - 0.002, h + hh - 0.025,
                                                               h + hh),
           (x, x + 0.025, YW - 0.022, YW - 0.002, h, h + hh), (x + w - 0.025, x + w, YW - 0.022, YW - 0.002, h, h + hh)]
    boxes("SAL_Cadre_%d" % k, lst, M["noyer"] if k % 3 else M["laiton"], b=0.003)
    box("SAL_Cadre_%d_PassePartout" % k, x + 0.025, x + w - 0.025, YW - 0.006, YW - 0.004, h + 0.025, h + hh - 0.025,
        M["papier"])
    box("SAL_Cadre_%d_Image" % k, x + 0.05, x + w - 0.05, YW - 0.008, YW - 0.006, h + 0.05, h + hh - 0.05,
        M["photo"][ph])
# horloge murale au-dessus de l'etagere haute (05:20)
HX, HH = 9.42, 1.95
hc = lathe("SAL_Horloge_Cadran", [(0, 0), (0.15, 0), (0.16, 0.01), (0.16, 0.03), (0.15, 0.035), (0, 0.035)],
           0, 0, 0, M["ceram_b"], seg=48)
hc.data.transform(Matrix.Translation((0, 0, -F)))
hc.location, hc.rotation_euler = (HX, YW - 0.035, F + HH), (math.radians(-90), 0, 0)
lathe("SAL_Horloge_Lunette", [(0.158, -0.004), (0.17, 0.0), (0.17, 0.04), (0.158, 0.044)], 0, 0, 0, M["laiton"],
      seg=48).data.transform(Matrix.Translation((0, 0, -F)))
hl = bpy.data.objects["SAL_Horloge_Lunette"]
hl.location, hl.rotation_euler = (HX, YW - 0.035, F + HH), (math.radians(-90), 0, 0)
for (n, ang, L, w) in (("Heures", 5 * 30 + 10, 0.08, 0.008), ("Minutes", 20 * 6, 0.12, 0.005)):
    a = math.radians(90 - ang)
    hb = box("SAL_Horloge_Aiguille_" + n, -w / 2, w / 2, -0.002, 0.002, 0.0, L, M["plast_n"])
    hb.data.transform(Matrix.Translation((0, 0, -F)))
    hb.location = (HX, YW - 0.043, F + HH)
    hb.rotation_euler = (0, math.radians(ang), 0)
# plafonnier (eteint)
lathe("SAL_Plafonnier", [(0, 0), (0.22, 0), (0.25, -0.02), (0.20, -0.07), (0, -0.08)], 7.05, 0.45, CEIL,
      M["ceram_b"], seg=48, sub=1)
# lampadaire trepied (coin lecture, a cote du fauteuil)
LPX, LPY = 11.55, -0.88
for k, a in enumerate((90, 210, 330)):
    r = math.radians(a)
    tube("SAL_Lampadaire_Pied_%d" % k, [(LPX + 0.22 * math.cos(r), LPY + 0.22 * math.sin(r), 0.0),
                                       (LPX, LPY, 1.10)], 0.012, M["noyer"], order=2)
tube("SAL_Lampadaire_Fut", [(LPX, LPY, 1.10), (LPX, LPY, 1.40)], 0.010, M["laiton"], order=2)
lathe("SAL_Lampadaire_AbatJour", [(0.21, 1.36), (0.16, 1.62), (0.155, 1.62), (0.205, 1.36)], LPX, LPY, 0.0,
      M["abat"], seg=48)

# ======================================================================== GAMEPLAY (non rendu)
COL = "40_GAMEPLAY"
def gp(name, x0, x1, h, role, m=None, palier=None):
    ob = box("SAL_GP_" + name, x0, x1, LANE - LW / 2, LANE + LW / 2, h - 0.005, h + 0.005, m or M["gp_p"])
    ob["hauteur_m"] = round(h, 3)
    ob["role"] = role
    ob["palier"] = palier or ("SOL" if h < 0.15 else "INTERMEDIAIRE" if h < 0.5 else "ELEVE" if h <= 1.0
                              else "SUPERIEUR")
    return ob

P = [("P01_Sol_Entree", X0, 3.62, 0.0, "sol, depart (jouets)"),
     ("P02_Cube", 2.62, 2.70, 0.08, "1er saut"),
     ("P03_Tour_Cubes", 2.82, 2.90, 0.16, "saut"),
     ("P04_Magazines", 3.25, 3.52, 0.13, "marche"),
     ("P05_Coffre_Jouets", 3.62, 4.22, 0.35, "marche (couvercle entrouvert)"),
     ("P06_Table_Basse", TB0, TB1, 0.44, "chemin principal"),
     ("P07_Table_Tablette", TB0 + 0.03, TB1 - 0.03, 0.12, "dessous de la table (exploration)"),
     ("P08_Verre_Obstacle", 5.065, 5.135, 0.54, "obstacle 0,10"),
     ("P09_Pouf", 5.30, 5.72, 0.42, "acces au canape"),
     ("P10_Sol_SousCanape", 5.72, 8.27, 0.0, "route basse : sous le canape (plafond 0,18)"),
     ("P11_Accoudoir_G", SA0, SA0 + 0.18, 0.64, "acces au dossier"),
     ("P12_Coussins_Dossier", SA0 + 0.18, SA1 - 0.18, 0.86, "COUSSINS INSTABLES (s'enfoncent)"),
     ("P13_Accoudoir_D", SA1 - 0.18, SA1, 0.64, "descente"),
     ("P14_Rebord_Fenetre", 6.30, 7.80, 1.10, "chemin haut, elan vers G1"),
     ("P15_Gueridon", 8.27, 8.69, 0.56, "chemin principal"),
     ("P16_Mug", 8.325, 8.395, 0.65, "obstacle 0,09"),
     ("P17_Sol_SousGueridon", 8.27, TV0, 0.0, "route basse"),
     ("P18_Sol_SousMeubleTV", TV0, TV1, 0.0, "GLISSADE obligatoire (plafond 0,10)"),
     ("P19_Meuble_TV", TV0 - 0.01, TV1 + 0.01, 0.50, "chemin principal"),
     ("P20_Console", 8.86, 9.16, 0.53, "petite marche"),
     ("P21_Boitiers_Jeux", 9.82, 9.95, 0.556, "petite marche"),
     ("P22_Etagere_Haute", SH0, SH1, 1.52, "chemin haut (raccourci) vers la bibliotheque"),
     ("P23_Panier", 10.06, 10.25, 0.20, "route basse : remontee"),
     ("P30_Pouf_Poire", 11.62, 12.06, 0.36, "reception molle apres le sommet"),
     ("P31_Sol_Sortie", BX0 + 5 * BW, X1, 0.0, "arrivee : passage vers le hall")]
for k in range(5):
    P.append(("P%d_Biblio_Gradin_%d" % (24 + k, k + 1), BX0 + BW * k, BX0 + BW * (k + 1), BH * (k + 1),
              "bibliotheque en escalier" + (" : SOMMET" if k == 4 else "")))
for k, (a, b2, hh) in enumerate(STEP):
    P.append(("P%d_Biblio_Marche_%d" % (40 + k, k + 1), a, b2, hh, "pile de livres / boite (+0,19)"))
for (n, a, b2, hh, role) in P:
    gp(n, a, b2, hh, role, M["gp_i"] if "INSTABLES" in role else None)
for (n, x0, x1, h0, h1, role) in [
        ("B01_Plafond_SousCanape", SA0, SA1, 0.18, 0.18, "plafond 0,18 : on passe debout, sans sauter"),
        ("B02_Plafond_SousMeubleTV", TV0, TV1, 0.10, 0.10, "plafond 0,10 : glissade"),
        ("B03_Dessous_TableBasse", TB0, TB1, 0.405, 0.405, "plafond 0,405"),
        ("B04_Dessous_Rebord", 6.30, 7.80, 1.06, 1.06, "dessous du rebord (au-dessus des coussins : 0,20)"),
        ("B05_Dessous_Etagere", SH0, SH1, 1.49, 1.49, "dessous de l'etagere haute"),
        ("B06_Plafond_Piece", X0, X1, CEIL, CEIL, "plafond du salon 2,35"),
        ("B07_Mur_Bibliotheque", BX0, BX0 + 0.02, 0.0, BH, "flanc de la bibliotheque")]:
    ob = box("SAL_GP_" + n, x0, x1, LANE - LW / 2, LANE + LW / 2, h0 - 0.005, h1 + 0.005, M["gp_b"])
    ob["role"] = role

def marker(name, x, h, m, col="40_GAMEPLAY", r=0.03, **props):
    ob = sphere(name, x, LANE, h, (r, r, r), m, col, seg=16)
    for k, v in props.items():
        ob[k] = v
    ob.hide_render = True
    return ob
marker("SAL_GP_G1_Suspension", G1X, G1H, M["gp_g"], role="grappin G1 (dome en laiton)", portee_m=0.62)
# silhouettes de Clic (0,15 m) pour verifier l'echelle sur les rendus de controle
for k, (x, h) in enumerate([(2.30, 0.0), (5.51, 0.42), (7.05, 0.86), (7.05, 0.0), (9.40, 0.50), (11.42, 1.90)]):
    cyl("SAL_GP_Echelle_Clic_%d" % k, x, LANE, h, h + 0.15, 0.035, M["clic"], seg=12, b=0)
C["40_GAMEPLAY"].hide_render = True

# ======================================================================== MECANISMES
COL = "50_MECANISMES"
marker("SAL_MECA_K1_SousCanape", 7.18, 0.04, M["gp_k"], "50_MECANISMES", role="cle secrete K1 (sous le canape)")
marker("SAL_MECA_K2_Suspension", G1X, 1.95, M["gp_k"], "50_MECANISMES",
       role="cle secrete K2 (au-dessus du dome : lacher G1 en remontant)")
marker("SAL_MECA_K3_SousMeubleTV", 9.45, 0.04, M["gp_k"], "50_MECANISMES", role="cle secrete K3 (sous le meuble TV)")
marker("SAL_MECA_Depart", 2.25, 0.08, M["gp_m"], "50_MECANISMES", r=0.04, role="depart (porte du vestibule)")
marker("SAL_MECA_Arrivee_Hall", X1 - 0.03, 0.17, M["gp_m"], "50_MECANISMES", r=0.04,
       role="arrivee : passage vers le hall de l'escalier")
for k in range(3):
    marker("SAL_MECA_Coussin_Instable_%d" % k, 6.08 + CW * (k + 0.5), 0.90, M["gp_i"], "50_MECANISMES", r=0.025,
           role="coussin instable : s'enfonce de 4 cm et rebondit")

# ======================================================================== LUMIERES (aube + lampes restees allumees)
COL = "80_LUMIERES"
def light(name, kind, x, y, h, energy, color, rot=None, size=None, size_y=None, spot=None, blend=0.3,
          target=None, soft=None):
    ld = bpy.data.lights.new(name, kind)
    ld.energy, ld.color = energy, color
    if kind == "AREA":
        ld.shape = "RECTANGLE"
        ld.size, ld.size_y = size or 1.0, size_y or size or 1.0
    if kind in ("POINT", "SPOT") and soft is not None:
        ld.shadow_soft_size = soft
    if kind == "SPOT":
        ld.spot_size, ld.spot_blend = math.radians(spot or 60), blend
    ob = link(bpy.data.objects.new(name, ld))
    ob.location = (x, y, F + h)
    if target:
        d = Vector((target[0], target[1], F + target[2])) - ob.location
        ob.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    elif rot:
        ob.rotation_euler = rot
    return ob
# rayons de l'aube par les fenetres de facade (projetent les ombres du mobilier sur le mur du fond)
light("SAL_LUM_Aube_Facade_G", "SPOT", 2.4, -14.0, 4.6, 110000, (1.0, 0.55, 0.28), spot=15, blend=0.1,
      target=(5.6, 2.45, 0.55), soft=0.15)
light("SAL_LUM_Aube_Facade_D", "SPOT", 6.6, -14.0, 4.6, 100000, (1.0, 0.52, 0.26), spot=15, blend=0.1,
      target=(9.8, 2.45, 0.6), soft=0.15)
# contre-jour rose de la fenetre du fond
light("SAL_LUM_Aube_Fenetre_Fond", "AREA", 7.05, 2.85, 1.55, 120, (1.0, 0.45, 0.40), rot=(math.radians(-90), 0, 0),
      size=1.3, size_y=0.9)
# lampes : suspension (G1), lampe de chevet, vestibule, telephone perdu, ambiance
light("SAL_LUM_Suspension", "SPOT", G1X, LANE, G1H - 0.02, 90, (1.0, 0.62, 0.32), spot=110, blend=0.6, soft=0.05,
      rot=(0, 0, 0))
light("SAL_LUM_Lampe_Chevet", "POINT", LX, LY, 0.80, 26, (1.0, 0.60, 0.30), soft=0.06)
light("SAL_LUM_Lampadaire", "POINT", 11.55, -0.88, 1.45, 70, (1.0, 0.60, 0.32), soft=0.1)
light("SAL_LUM_Vestibule", "AREA", X0 - 0.8, 1.83, 1.7, 60, (1.0, 0.62, 0.35), rot=(0, math.radians(-90), 0),
      size=0.6, size_y=0.6)
light("SAL_LUM_Telephone_Perdu", "POINT", 7.455, 2.11, 0.03, 0.4, (0.35, 0.55, 1.0), soft=0.02)
light("SAL_LUM_Guirlande", "POINT", 10.9, 2.33, 2.12, 6, (1.0, 0.65, 0.3), soft=0.4)
light("SAL_LUM_Veille_TV", "POINT", 9.42, 2.33, TVH0, 0.15, (1.0, 0.05, 0.02), soft=0.01)
light("SAL_LUM_Hall_Passage", "AREA", X1 + 0.05, (DD0 + DD1) / 2, 1.05, 70, (1.0, 0.62, 0.35),
      rot=(0, math.radians(90), 0), size=0.9, size_y=2.0)     # lumiere du hall : repere de sortie
light("SAL_LUM_Ambiance_Lavande", "AREA", 7.05, 0.6, CEIL - 0.05, 360, (0.55, 0.45, 1.0), size=9.0, size_y=3.2)

# ======================================================================== CAMERAS
COL = "90_CAMERAS"
def cam(name, x, h, pitch=14.0, lens=30, cy=-0.10, ortho=None, clip=0.5, rot=None, target=None):
    cd = bpy.data.cameras.new(name)
    cd.lens, cd.clip_start, cd.clip_end = lens, clip, 60
    if ortho:
        cd.type, cd.ortho_scale = "ORTHO", ortho
    ob = link(bpy.data.objects.new(name, cd))
    ob.location = (x, cy, F + h)
    if target:
        d = Vector((target[0], target[1], F + target[2])) - ob.location
        ob.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    else:
        ob.rotation_euler = rot or (math.radians(90 - pitch), 0, 0)
    return ob
cam("SAL_CAM_Jeu_1_Entree_CoinJeux", 3.75, 0.85)
cam("SAL_CAM_Jeu_2_Canape", 6.95, 1.20)
cam("SAL_CAM_Jeu_2b_SousCanape_Rasante", 7.28, 0.08, pitch=-1, cy=1.22, lens=22, clip=0.05)
cam("SAL_CAM_Jeu_3_Suspension_TV", 9.25, 1.30)
cam("SAL_CAM_Jeu_4_Bibliotheque", 10.95, 1.45, pitch=12, lens=24)
cam("SAL_CAM_Jeu_5_Sortie", 11.55, 0.85)
cam("SAL_CAM_Coupe_Ortho", (X0 + X1) / 2, 1.17, pitch=0, cy=1.94, ortho=10.4, clip=0.01)
cam("SAL_CAM_Vue_Ensemble", 2.30, 1.95, cy=-1.15, lens=16, clip=0.05, target=(8.4, 2.1, 0.45))
cam("SAL_CAM_Vue_Dessus_Ortho", (X0 + X1) / 2, CEIL - 0.03, cy=0.58, ortho=10.6, clip=0.01, rot=(0, 0, 0))

n = len([o for o in root.all_objects])
print("SAL_SALON construit :", n, "objets")
