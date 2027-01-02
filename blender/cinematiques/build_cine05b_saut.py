# -*- coding: utf-8 -*-
"""OUT! — cinematique 5 bis : les jouets sautent dans la bouche d'egout (02/01/2027, demande de Rafael).

  CINE_05B1_Saut   (84 images) la rue : les 3 jouets deboulent au bord du trou, puis sautent un par un
  CINE_05B2_Chute  (96 images) le puits vu d'en bas, puis l'atterrissage sur le quai du collecteur (salle Z1 du jeu)

Les deux scenes se montent bout a bout (7,5 s) : voir render_final.py. Script a part : il reprend les outils et les decors
de build_cinematiques_lore.py sans le modifier, et n'ouvre ni niveau_route_v1.blend ni Ma_session.blend.
  blender -b -P blender/cinematiques/build_cine05b_saut.py -- blender/cinematiques/cine05b_saut.blend"""
import os, sys
ICI = os.path.dirname(os.path.abspath(__file__)); _src = os.path.join(ICI, "build_cinematiques_lore.py")
SORTIE = os.path.abspath(sys.argv[sys.argv.index("--") + 1]) if "--" in sys.argv else os.path.join(ICI, "cine05b_saut.blend")
code = open(_src, encoding="utf-8").read()
fin = code.find("# ============================================================== construction et sauvegarde")
assert fin > 0 and '"EG_Lot_Z5_"' in code, "build_cinematiques_lore.py a change : reperes introuvables"
code = code[:fin].replace('"EG_Lot_Z5_"', '("EG_Lot_Z5_", "EG_Lot_Z1_")')      # garde aussi le collecteur
sys.argv.append("scenes=05")                                                      # la rue, sans la cuisine
g = globals(); g["__file__"] = _src; exec(compile(code, _src, "exec"), g)

JOUETS = (("Cosmo", "Cosmo.glb", 0.16, 0), ("Duck", "DuckBot.glb", 0.16, 180), ("Banane", "BananaAgent.glb", 0.17, 180))
def jouets(col, k): return [setup_char(col, n + k, f, height=h, yaw=y) for n, f, h, y in JOUETS]
def poussiere(): return M_("poussiere", (1.0, 0.92, 0.95), emit=0.6, coat=0)

# ============================================================== 1. la rue
def saut():
    N = 84; FR = frames(N)
    sc, root = new_scene("CINE_05B1_Saut", N, "05b1", (20, 44, 66))
    MH = V(0.0, -1.2, 0.0)
    dec = sub(root, "05b_Decor"); build_street(dec, (98.3, 3.35, -2.6), manhole=(MH.x, MH.y))
    light(dec, "AUBE_Douce", 'AREA', (1.0, 0.62, 0.55), 40, (1.8, 1.2, 2.4), target=(0.2, -1.3, 0), size=2.0)
    light(dec, "JOUETS_Cle", 'AREA', (1.0, 0.80, 0.70), 9, (0.9, -2.3, 1.1), target=(-0.5, -1.2, 0.1), size=1.0, cutoff=4).data.specular_factor = 0.1
    ciel_rue(sc, root, "05b", (-0.80, 0.45, -0.32), 3.0)      # meme ciel que la 05
    # feuilles posees sur le trou : retirees (copie du sol), et un fond en degrade pour donner de la profondeur
    sol = next(o for o in dec.objects if o.name.startswith("JEU_RUE_Sol_Mobilier")); sol.data = sol.data.copy()
    bm = bmesh.new(); bm.from_mesh(sol.data); c = MH - sol.location
    bmesh.ops.delete(bm, geom=[q for q in bm.faces if all((v.co.x - c.x) ** 2 + (v.co.y - c.y) ** 2 < 0.27 and v.co.z > c.z - 0.3 for v in q.verts)], context='FACES')
    bm.to_mesh(sol.data); bm.free()
    fm = mat("CINE_FondTrou", (0.02, 0.01, 0.04), rough=1.0, coat=0); nt = fm.node_tree
    tc = nt.nodes.new('ShaderNodeTexCoord'); ln = nt.nodes.new('ShaderNodeVectorMath'); ln.operation = 'LENGTH'; ra = nt.nodes.new('ShaderNodeValToRGB')
    nt.links.new(tc.outputs['Object'], ln.inputs[0]); nt.links.new(ln.outputs['Value'], ra.inputs['Fac']); nt.links.new(ra.outputs['Color'], principled(fm).inputs['Base Color'])
    e = ra.color_ramp.elements; e[0].position, e[0].color = 0.24, (0.004, 0.003, 0.012, 1); e[1].position, e[1].color = 0.50, (0.16, 0.10, 0.17, 1)
    cyl(dec, "EGOUT_FondDegrade", MH_R, 0.004, (MH.x, MH.y, 0.016), fm, seg=48)
    act = sub(root, "05b_Acteurs")
    # la plaque, restee de travers a cote du trou
    cm = M_("plaque", (0.22, 0.78, 0.80), rough=0.22, metal=0.8)
    cover = cyl(act, "EGOUT_Plaque", MH_R - 0.03, 0.05, (0.86, -0.62, 0.05), cm, seg=40); cover.rotation_euler = (0.10, -0.06, 0.7)
    for i in range(5): cube(act, "EGOUT_Rainure", (2 * math.sqrt((MH_R - 0.06) ** 2 - (-0.36 + i * 0.18) ** 2), 0.05, 0.02), (0, -0.36 + i * 0.18, 0.03), cm).parent = cover
    for i, ch in enumerate(jouets(act, "05b1")):
        ry = MH.y + (0.02, 0.24, -0.21)[i]; bord = MH.x - math.sqrt((MH_R + 0.09) ** 2 - (ry - MH.y) ** 2)
        x0 = -1.45 - 0.14 * i; fa = 26 + 3 * i; jf = 53 + 5 * i; D = 12
        but = MH + V(0.10 - 0.08 * i, (ry - MH.y) * 0.45, 0)
        def pos(f, x0=x0, fa=fa, jf=jf, ry=ry, bord=bord, but=but):
            if f < fa: return V(lerp(x0, bord, (f - 1) / (fa - 1)), ry, 0)
            if f < jf: return V(bord, ry, 0)
            u = (f - jf) / D
            if u > 1.3: return V(0, 0, -50)
            p = V(bord, ry, 0).lerp(but, min(u, 1.0)); p.z = 0.34 * 4 * u * (1 - u) if u < 1 else -3.6 * (u - 1)
            return p
        bake(ch.ctrl, 'location', FR, [tuple(pos(f)) for f in FR])
        bake(ch.ctrl, 'rotation_euler', FR, [(0.25 * smooth((f - jf) / D), 0, math.pi / 2) for f in FR])
        build_nla(ch, [('MaxSpeedSprint', 1, fa, 'loop', 1.1), ('LosingBalance', fa, jf - 2, 'loop', 1.3), ('Jump', jf - 2, jf + 9, 'fit', 1), ('Falling', jf + 9, N + 1, 'loop', 1)])
        burst(act, FR, f"FX_Frein{i}", fa - 2, (bord + 0.04, ry, 0.02), poussiere(), n=7, speed=0.55, size=0.022, life=12)
        burst(act, FR, f"FX_Elan{i}", jf, (bord, ry, 0.02), poussiere(), n=6, speed=0.5, size=0.02, life=11)
    cam = make_cam(sc, root, "CAM_05B1")
    def shot(f):
        if f < 50:      # A. de l'autre cote du trou, au ras du sol : ils foncent vers nous et freinent au bord
            u = smooth((f - 1) / 44)
            return V(lerp(0.40, 0.22, u), lerp(-1.50, -1.42, u), lerp(0.15, 0.19, u)) + hand(f, 0.004, 1.4), V(lerp(-1.1, -0.60, u), -1.19, lerp(0.12, 0.10, u)), lerp(48, 36, u), -3
        u = smooth((f - 50) / 34)   # B. d'en haut : ils sautent un par un dans le noir
        return V(lerp(-0.95, -0.55, u), lerp(-1.95, -1.70, u), lerp(0.72, 1.0, u)), MH + V(lerp(-0.28, 0.0, u), 0, lerp(0.10, 0.0, u)), lerp(27, 30, u), lerp(4, 0, u)
    LENS = bake_cam(cam, N, shot, shakes=((30, 0.008, 5), (36, 0.006, 5)))
    caption(root, cam, N, LENS, "ON SAUTE !", 54, 82, size=0.075)

# ============================================================== 2. le puits et le collecteur
def chute():
    N = 96; FR = frames(N); COUPE = 42
    sc, root = new_scene("CINE_05B2_Chute", N, "05b2", (22, 60, 88))
    sc.world = sewer_world("CINE_Egout_05b")
    dec = sub(root, "05b_Collecteur")
    for nm, me in REPAIRE.items():
        if not nm.startswith("EG_Lot_Z1_"): continue
        o = bpy.data.objects.new("JEU_" + nm, me); dec.objects.link(o); o.location = V(-100.2, -2.15, 7.5)     # aplomb de la bouche = origine
    eau = eau_mat("eau_egout", (1.3, 6.0, 1.0), (0.01, 0.20, 0.15), (0.12, 0.85, 0.50), 0.45)
    cube(dec, "EGOUT_Eau", (20, 1.5, 0.1), (8.5, 1.08, -0.20), eau); cube(dec, "EGOUT_EauAvant", (20, 1.7, 0.1), (8.5, -1.5, -0.25), eau)
    light(dec, "PUITS_Rue", 'SPOT', (1.0, 0.72, 0.45), 260, (0, 0, 3.6), target=(0, 0, 0), size=0.15, cutoff=8)
    light(dec, "COL_Lampe", 'POINT', (1.0, 0.70, 0.35), 16, (1.0, 1.55, 0.62), size=0.08, cutoff=6)
    light(dec, "COL_Fond", 'AREA', (0.30, 0.65, 1.0), 90, (5.5, -0.6, 1.9), target=(6.5, 1.5, 0.4), size=2.0)
    light(dec, "COL_Cle", 'AREA', (1.0, 0.90, 0.82), 42, (-0.7, -1.5, 1.2), target=(0.1, 0, 0.1), size=1.0).data.specular_factor = 0.0
    light(dec, "COL_LueurEau", 'AREA', (0.10, 1.0, 0.55), 22, (0.8, 1.1, -0.1), target=(0.8, 1.2, 2.0), size=1.5).data.specular_factor = 0.0
    # le puits de la chute : tube de briques a part (loin du collecteur), le rond d'aube en haut
    P = V(-40, 0, 0); H = 7.0; R = 0.44
    pu = sub(root, "05b_Puits")
    tube = cyl(pu, "PUITS_Briques", R + 0.16, H, (P.x, P.y, H / 2), EG("EG_Brique_Sale"), seg=40)
    bm = bmesh.new(); bm.from_mesh(tube.data)
    bmesh.ops.delete(bm, geom=[q for q in bm.faces if abs(q.normal.z) > 0.9], context='FACES'); bm.to_mesh(tube.data); bm.free()
    for i in range(8):
        t = torus(pu, "PUITS_Anneau", R + 0.12, 0.05, EG("EG_Beton_Mouille")); t.location = (P.x, P.y, 0.45 + i * 0.92)
    for i in range(28): cyl(pu, "PUITS_Barreau", 0.014, 0.30, (P.x - R + 0.03, P.y + 0.06, 0.2 + i * 0.24), M_("barreau", (0.16, 0.42, 0.46), rough=0.3, metal=0.7), rot=(math.pi / 2, 0, 0), seg=10)
    cyl(pu, "PUITS_Ciel", R + 0.16, 0.02, (P.x, P.y, H + 0.05), mat("CINE_CielRond", (1.0, 0.62, 0.48), emit=3.5, emit_color=(1.0, 0.60, 0.45), coat=0), seg=40)
    light(pu, "PUITS_Jour", 'SPOT', (1.0, 0.70, 0.50), 2200, (P.x, P.y, H - 0.1), target=(P.x, P.y, 0), size=0.3, cutoff=12)
    for i in range(5): light(pu, f"PUITS_Lampe{i}", 'POINT', ((1.0, 0.55, 0.30), (0.25, 0.90, 0.85))[i % 2], 9, (P.x + 0.3 * (-1) ** i, P.y + 0.22, 1.0 + i * 1.15), size=0.05, cutoff=4)
    suivi = light(pu, "PUITS_Suivi", 'POINT', (0.75, 0.92, 1.0), 5, (0, 0, 0), size=0.12, cutoff=3)
    act = sub(root, "05b_Acteurs2")
    traits = mat("CINE_Vitesse", (1.0, 0.85, 0.75), emit=2.5, coat=0)
    for i in range(16):      # traits de vitesse
        a = random.uniform(0, 6.283); r = random.uniform(0.34, 0.5); ph = random.uniform(0, 5)
        o = cyl(act, "FX_Trait", 0.004, random.uniform(0.4, 0.9), (0, 0, 0), traits, seg=6)
        bake_fx(o, FR, lambda f, a=a, r=r, ph=ph: (V(P.x + r * math.cos(a), P.y + r * math.sin(a), 0.6 + (ph + f * 0.16) % 6.5), 1.0, 1.0) if f < COUPE else None)
    zc = lambda f: lerp(1.5, 0.25, (f - 1) / (COUPE - 1))
    bake(suivi, 'location', FR, [(P.x + 0.22, P.y - 0.25, zc(min(f, COUPE)) + 0.05) for f in FR])
    zc_ = lambda f: lerp(1.5, 0.25, (f - 1) / (COUPE - 1))
    for i, ch in enumerate(jouets(act, "05b2")):
        ax, ay = ((-0.16, 0.10), (0.17, 0.14), (0.02, -0.17))[i]; d0, d1 = (1.15, 1.75, 2.3)[i], (0.36, 0.52, 0.70)[i]
        lx, ly = ((-0.20, -0.06), (0.10, 0.10), (0.36, -0.10))[i]; fl = 54 + 5 * i; sp = (1, -1, 1)[i]
        def pos(f):
            if f < COUPE: return V(P.x + ax + 0.03 * math.sin(f * 0.3 + i), P.y + ay, zc(f) + lerp(d0, d1, smooth((f - 1) / (COUPE - 1))))
            if f < fl: return V(lx * 0.6, ly, 0).lerp(V(lx, ly, 0), (f - COUPE) / (fl - COUPE)) + V(0, 0, 0.24 * (fl - f))
            t = f - fl; return V(lx, ly, 0.05 * 4 * (t / 6) * (1 - t / 6) if t < 6 else 0)
        def rot(f):
            if f < COUPE: return (0.5 * math.sin(f * 0.16 + i * 2), 0.4 * math.cos(f * 0.13 + i), sp * f * 0.075 + i * 2.1)
            return (0, 0, lerp(0.5, (0.9, 1.3, 1.0)[i], smooth((f - fl - 8) / 10)))
        L = [tuple(pos(f)) for f in FR]; S = [(1, 1, 1)] * N
        def sq(f):           # ecrasement elastique a l'atterrissage
            t = f - fl
            if t < 0 or t > 14: return (1, 1, 1)
            k = 0.32 * math.exp(-t / 4) * math.cos(t * 0.9); return (1 + k * 0.6, 1 + k * 0.6, 1 - k)
        bake(ch.ctrl, 'location', FR, L); bake(ch.ctrl, 'rotation_euler', FR, [rot(f) for f in FR]); bake(ch.ctrl, 'scale', FR, [sq(f) for f in FR])
        build_nla(ch, [('Falling', 1, fl, 'loop', 1.3), ('Landing', fl, fl + 12, 'fit', 1), ('PanickedLookBack' if i != 1 else 'Idle', fl + 12, N + 1, 'loop', 1)])
        burst(act, FR, f"FX_Atterri{i}", fl, (lx, ly, 0.02), poussiere(), n=10, speed=0.7, size=0.018, life=13)
    cam = make_cam(sc, root, "CAM_05B2")
    def shot(f):
        if f < COUPE:   # C. du fond du puits : ils nous tombent dessus, le rond d'aube rapetisse
            return V(P.x + 0.03, P.y - 0.04, zc(f)) + hand(f, 0.008, 2), V(P.x, P.y + 0.01, zc(f) + 3), lerp(20, 17, smooth(f / COUPE)), f * 0.35
        u = smooth((f - COUPE) / (N - COUPE))   # D. le collecteur : ils s'ecrasent sur le quai, le tunnel devant eux
        return V(lerp(-0.78, -0.66, u), lerp(-0.86, -0.72, u), lerp(0.26, 0.19, u)), V(lerp(0.06, 0.14, u), 0.0, lerp(0.24, 0.13, u)), lerp(26, 31, u), lerp(-3, 0, u)
    LENS = bake_cam(cam, N, shot, shakes=((54, 0.022, 4), (59, 0.018, 4), (64, 0.022, 4)))
    caption(root, cam, N, LENS, "ÇA SENT LE RAT...", 70, 94, size=0.06)

saut(); chute()
for sc in SCENES: sc.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=SORTIE, relative_remap=False)
print("SAVED", SORTIE, [s.name for s in SCENES], TEXTES)
