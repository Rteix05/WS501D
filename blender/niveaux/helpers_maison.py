# -*- coding: utf-8 -*-
"""Outils communs (materiaux + primitives) repris de build_salon.py, pour le rework de la maison.
Usage : CTX = {"C": {cle: collection}, "COL": cle par defaut, "TAG": etiquette} puis exec de ce fichier.
Chaque objet cree recoit ob["rw"] = TAG (pour pouvoir rejouer une etape sans doublon)."""
import bpy, bmesh, math, random
from mathutils import Vector, Matrix, Euler
F = -2.60
LANE = 2.15
C = CTX["C"]
COL = CTX["COL"]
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
    C[col or CTX["COL"]].objects.link(ob)
    ob["rw"] = CTX["TAG"]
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

