# -*- coding: utf-8 -*-
"""OUT! — les 3 mises a terre des boss du chapitre 2 (02/01/2027, demande de Rafael).

  cine_ko_razor    CINE_KO_Razor    (6 s)  son atelier, X 134 a 144
  cine_ko_bruiser  CINE_KO_Bruiser  (7 s)  son ring, X 174 a 186
  cine_ko_ratking  CINE_KO_RatKing  (7 s)  le repaire ; la derniere image = la premiere de la 10

Meme recit partout (la regle du combat en jeu) : il frappe et rate -> glissade dans son dos -> saut sur la tete (ralenti) ->
chute, poussiere, rebond -> boss sonne, jouets debout. Un fichier .blend par boss :
  blender -b -P blender/cinematiques/build_cine_ko.py -- ko=razor        (ou bruiser, ratking)
Les outils viennent de build_cinematiques_lore.py (non modifie). Les decors de RAZOR et BRUISER sont lus (append) dans
niveau_route_v1.blend, jamais enregistre. Celui du Rat King est le repaire des scenes 6 et 10, pour que le raccord soit exact.
RAZOR et BRUISER n'ont pas de clip de K.O. : la pose au sol est ecrite ici (clip « AuSol »), les .glb ne changent pas."""
import os, sys
ICI = os.path.dirname(os.path.abspath(__file__)); _src = os.path.join(ICI, "build_cinematiques_lore.py")
KO = next(a[3:] for a in sys.argv if a.startswith("ko="))
SORTIE = next((os.path.abspath(a[7:]) for a in sys.argv if a.startswith("sortie=")), os.path.join(ICI, f"cine_ko_{KO}.blend"))
code = open(_src, encoding="utf-8").read()
fin = code.find("# ============================================================== construction et sauvegarde"); assert fin > 0
sys.argv.append("scenes=ko")                       # ni la rue ni la cuisine
g = globals(); g["__file__"] = _src; exec(compile(code[:fin], _src, "exec"), g)

C = {  # st : debut du coup, sp : duree du clip de frappe, hit : impact au sol, t1 : glissade, t2 : saut sur la tete, fall : bascule, t3 : chute
    "razor":   dict(nom="CINE_KO_Razor", N=144, glb="RAZOR.glb", h=0.42, charge="DirtyDash", coup="WrenchSlam", st=15, sp=32, hit=30, t1=52, t2=76, fall=90, t3=104, arme="Wrench", o=(138.9, 2.15, -7.5), x=(130, 148), lots=("ZR", "Z3", "Z2"), poids=1.0),
    "bruiser": dict(nom="CINE_KO_Bruiser", N=168, glb="Bruiser.glb", h=0.46, charge="SuddenBoost", coup="HeavyPipeSmash", st=16, sp=40, hit=31, t1=56, t2=80, fall=108, t3=124, arme="Pipe", o=(180.6, 2.15, -7.5), x=(170, 190), lots=("ZB", "ZT", "Z4"), poids=2.2),
    "ratking": dict(nom="CINE_KO_RatKing", N=168, glb="RatKing.glb", h=0.40, charge="SuddenBoost", coup="BatSmash", st=16, sp=32, hit=29, t1=52, t2=76, fall=88, t3=112, arme="Bat", poids=1.5)}[KO]
N, HIT, T1, T2, FALL, T3, H = C["N"], C["hit"], C["t1"], C["t2"], C["fall"], C["t3"], C["h"]; FR = frames(N); ROI = KO == "ratking"
O = V(0.35, 0.95, 0) if ROI else V(0, 0, 0)        # place du boss ; le roi est a terre exactement la ou la 10 commence
GR, DR = -math.pi / 2, math.pi / 2                  # regarder a gauche (-X), a droite (+X)

def temps(f):
    """le temps de l'action : ralenti autour du saut sur la tete"""
    a, b, k = T2 - 2, T2 + 11, 0.22
    return f if f < a else a + (f - a) * k if f < b else a + (b - a) * k + (f - b)
S2 = temps(T2); arc = lambda u, h: h * 4 * u * (1 - u)

sc, root = new_scene(C["nom"], N, "ko_" + KO, (HIT, T2 + 4, N - 4)); sc.world = sewer_world("CINE_KO_Monde")
act = sub(root, "KO_Acteurs")

# ============================================================== le boss
boss = setup_char(act, "Boss_" + KO, C["glb"], height=H, juice=(1.5, 1.18))
P = {}
for o in boss.objs: P.setdefault(o.name.split(".")[0], o)
def famille(o): return [o] + [x for c in o.children for x in famille(c)]
ARME, QUEUE = famille(P[C["arme"]]), famille(P["Tail"])
CORPS = [o for o in boss.objs if o.type == 'MESH' and "utline" not in o.name and o not in ARME and o not in QUEUE]

def clip_au_sol(duree):
    """Pose du boss sonne sur le dos, ecrite a la main : bras en croix, jambes ecartees, tete qui ballotte, queue molle."""
    q0 = {o: o.rotation_quaternion.copy() for o in boss.objs}; haut = boss.fix
    def monde(o): return monde(o.parent) @ q0[o] if o in q0 else Quaternion()
    R = lambda ax, d: Quaternion({'x': (1, 0, 0), 'y': (0, 1, 0), 'z': (0, 0, 1)}[ax], math.radians(d))
    def delta(nom, t):
        k = smooth(t / 5); r = math.exp(-t / 6) * math.sin(t * 0.95); resp = math.sin(t * 0.17)
        D = {"UpperArmL": R('y', -62 * k + 34 * r), "UpperArmR": R('y', 62 * k - 34 * r), "LowerArmL": R('y', -16 * k + 22 * r), "LowerArmR": R('y', 16 * k - 22 * r),
             "UpperLegL": R('y', -20 * k) @ R('x', -14 * k - 40 * abs(r)), "UpperLegR": R('y', 24 * k) @ R('x', -8 * k - 46 * abs(r)), "LowerLegL": R('x', 16 * k + 30 * abs(r)), "LowerLegR": R('x', 10 * k + 34 * abs(r)),
             "Head": R('z', (16 + 7 * resp) * k) @ R('x', 10 * k - 22 * r), "Torso": R('x', 1.5 * resp), "Jaw": R('x', 9 * k + 5 * resp), "Tail": R('x', -84) @ R('z', 12 * resp)}
        return D.get(nom)
    a = bpy.data.actions.new(boss.key + "_AuSol"); boss.acts["AuSol"] = a; im = list(range(0, duree + 1))
    for o, sid in boss.anim:
        sl = a.slots.new(id_type='OBJECT', name=sid[2:]); cb = anim_utils.action_ensure_channelbag_for_slot(a, sl); nom = o.name.split(".")[0]; qp = monde(o.parent) if o.parent in q0 else Quaternion()
        # memes canaux que les autres clips, sinon le NLA remettrait leurs positions a zero
        ref = next((anim_utils.action_get_channelbag_for_slot(x, y) for n_, x in boss.acts.items() if n_ != "AuSol" for y in x.slots if y.identifier == sid), None)
        canaux = {fc.data_path for fc in ref.fcurves} | {"rotation_quaternion"} if ref else {"rotation_quaternion"}
        vals = []
        for t in im:
            d = delta(nom, t); q = q0[o] if d is None else qp.inverted() @ d @ qp @ q0[o]
            if nom.startswith("TailSegment") : q = Quaternion().slerp(q0[o], 0.35)
            if vals and q.dot(vals[-1]) < 0: q = -q
            vals.append(q)
        for dp, L in (("rotation_quaternion", vals), ("location", [o.location.copy()] * len(im)), ("scale", [o.scale.copy()] * len(im))):
            if dp not in canaux: continue
            for i in range(len(L[0])):
                fc = cb.fcurves.new(dp, index=i); fc.keyframe_points.add(len(im)); fc.keyframe_points.foreach_set('co', [x for t, v in zip(im, L) for x in (t, v[i])]); fc.update()

st, sp = C["st"], C["sp"]
debut = [(C["charge"], 1, st, 'loop', 1.0), (C["coup"], st, st - 2 + sp, 'fit', 1, 2), ('LosingBalance', T1, T2 - 2, 'loop', 1.25, 3), ('LosingBalance', T2 - 2, T2 + 11, 'loop', 0.28, 2)]
if st - 2 + sp < T1 - 1: debut.insert(2, ('Idle', st - 2 + sp, T1, 'loop', 1, 4))
if ROI: build_nla(boss, debut + [('KO', T2 + 11, T2 + 11 + 46, 'fit', 1, 3), ('KO', T2 + 57, N + 1, 'hold_end', 1, 3)])
else:
    clip_au_sol(N + 1 - T3)
    build_nla(boss, debut + [('LosingBalance', T2 + 11, FALL, 'loop', 0.9, 2), ('Falling', FALL, T3, 'loop', 0.9, 4), ('AuSol', T3, N + 1, 'fit', 1, 2)])

def bpos(f):
    if f < HIT - 4: return O + V(lerp(1.35, 0.0, ease_out((f - 1) / (HIT - 5))), 0, 0)
    p = O.copy()
    if T1 <= f < T2: p.x -= 0.10 * smooth((f - T1) / 8) - 0.10 * smooth((f - T1 - 10) / 12)
    return p
def tangage(f):
    """< 0 : bascule en arriere"""
    if f < T1: return 0.0
    w = 0.20 * C["poids"] ** 0.3 * math.exp(-max(0, f - T1) / 60) * math.sin((temps(f) - T1) * (0.34 if KO != "bruiser" else 0.24))
    if ROI: return w * (1 - smooth((f - T2 - 8) / 8))
    if f < FALL: return -w
    u = ease_in((f - FALL) / (T3 - FALL)); r = lerp(-w * (1 - u), -math.pi / 2, u)
    t = f - T3
    return r + (0.16 * math.exp(-t / 5) * abs(math.sin(t * 0.42)) if t > 0 else 0)
def lacet(f):
    if not ROI or f < T2: return GR
    return lerp(GR, -3 * math.pi, smooth((temps(f) - S2) / 14))      # il tourne sur lui-meme, puis tombe face a l'estrade (comme dans la 10)
def ecrase(f):
    t = temps(f) - S2; k = 0.0
    if t >= 0: k = 0.20 * math.exp(-t / 5) * math.cos(t * 0.9)
    if not ROI and f >= T3: t = f - T3; k = 0.0
    return (1 + k * 0.5, 1 + k * 0.5, 1 - k)
Z = [0.0] * (N + 1); TETE = [O.copy()] * (N + 1)
def poser(): 
    bake(boss.ctrl, 'location', FR, [tuple(bpos(f) + V(0, 0, Z[f])) for f in FR]); bake(boss.ctrl, 'rotation_euler', FR, [(tangage(f), 0, lacet(f)) for f in FR]); bake(boss.ctrl, 'scale', FR, [ecrase(f) for f in FR])
poser()
if ROI:
    sc.frame_set(1); tete = P["Head"]; bb = [tete.matrix_world @ Vector(c) for c in tete.bound_box]
    cour = couronne(act, "COURONNE_Tete"); w = Matrix.Translation(((min(v.x for v in bb) + max(v.x for v in bb)) / 2, (min(v.y for v in bb) + max(v.y for v in bb)) / 2, max(v.z for v in bb) - 0.028))
    cour.parent = tete; cour.matrix_parent_inverse = tete.matrix_world.inverted(); cour.matrix_basis = w

# contact exact avec le sol pendant la chute, et position de la tete a chaque image
sol = lambda f: 0.0 if f <= T3 else arc(min(1, (f - T3) / 9), 0.055 / C["poids"] ** 0.5) + (arc((f - T3 - 9) / 6, 0.016) if 0 < f - T3 - 9 < 6 else 0)
CHUTE_COUR = None
import numpy as np
SOMMETS = {}
for o in CORPS:
    v = np.empty(len(o.data.vertices) * 3); o.data.vertices.foreach_get('co', v); SOMMETS[o] = v.reshape(-1, 3)
def bas():
    """point le plus bas du corps, sur les vrais sommets (les boites englobantes tournees le faisaient flotter)"""
    return min(float((v @ np.array(o.matrix_world)[2, :3]).min()) + o.matrix_world[2][3] for o, v in SOMMETS.items())
for f in FR:
    if f < HIT - 2: continue
    sc.frame_set(f); TETE[f] = P["Head"].matrix_world.translation.copy(); h = [P["Head"].matrix_world @ Vector(c) for c in P["Head"].bound_box]; TETE[f] = sum(h, Vector()) / 8
    if f == T2: HAUT = max(v.z for v in h)
    if ROI and f == T2: CHUTE_COUR = cour.matrix_world.copy()
    if f == HIT + 1: M_ARME = {o: o.matrix_world.copy() for o in ARME}
    if not ROI and f >= FALL: Z[f] = sol(f) - bas()
poser()
print("KO", KO, "haut de tete", round(HAUT, 3), "tete au sol", [round(v, 2) for v in TETE[N]], "Z", [round(Z[f], 2) for f in range(FALL, N, 8)])

# ============================================================== l'arme qui lui echappe (cle a molette)
IMPACTS = {"coup": HIT, "glissade": T1, "saut": T2, "chute": T3}
acier = mat("CINE_KO_Etincelle", (1.0, 0.80, 0.30), emit=8.0, coat=0)
if KO == "razor":
    piv = bpy.data.objects.new("CLE_Volante", None); act.objects.link(piv); c0 = M_ARME[ARME[0]].translation.copy()
    for o in ARME:
        if o.type != 'MESH': continue
        d = bpy.data.objects.new("CLE_" + o.name, o.data); act.objects.link(d); d.parent = piv; d.matrix_basis = Matrix.Translation(-c0) @ M_ARME[o]
        bake(o, 'hide_render', FR, [1.0 if f > HIT + 1 else 0.0 for f in FR]); bake(d, 'hide_render', FR, [0.0 if f > HIT + 1 else 1.0 for f in FR])
    RET = T3 + 15; fin_cle = V(0.30, 0.34, 0.045)      # elle retombe a cote de lui, apres la chute
    def cle(f):
        if f < HIT + 30: u = clamp01((f - HIT - 1) / 29); return c0.lerp(V(0.9, 0.5, 2.3), u) + V(0, 0, arc(u, 0.5)), (f - HIT) * 0.62
        u = clamp01((f - RET + 14) / 14); z = lerp(1.9, fin_cle.z, ease_in(u)); t = f - RET
        return V(fin_cle.x + (0.07 * smooth(t / 8) if t > 0 else 0), fin_cle.y, z + (arc(t / 8, 0.07) if 0 < t < 8 else 0)), 0.3 + 0.6 * (RET - f) if f < RET else 0.3 * math.exp(-t / 3)
    bake(piv, 'location', FR, [tuple(cle(f)[0]) for f in FR]); bake(piv, 'rotation_euler', FR, [(0, cle(f)[1], 0) for f in FR])
    burst(act, FR, "FX_Cle", RET, fin_cle, acier, n=10, speed=1.0, size=0.010, life=12); IMPACTS["cle au sol"] = RET
if ROI:
    bake(cour, 'scale', FR, [(1, 1, 1) if f < T2 else (0, 0, 0) for f in FR]); roule = couronne(act, "COURONNE_Roule"); p0 = CHUTE_COUR.translation.copy(); s1 = S2 + 15; s2 = s1 + 34
    Q = [V(0.02, 0.42, 0), V(-0.24, 0.36, 0), V(-0.20, 0.62, 0)]; r = 0.063
    def rc(f):
        s = temps(f)
        if s < S2: return (0, 0, -50), (0, 0, 0)
        if s < s1: u = (s - S2) / (s1 - S2); p = p0.lerp(Q[0] + V(0, 0, r), u); p.z = lerp(p0.z, r, u * u) + arc(u, 0.22); return p, (u * math.pi / 2, 0, lerp(0, math.pi, u) + u * 6.283)
        u = ease_out((s - s1) / (s2 - s1)); p = Q[0].lerp(Q[1], u).lerp(Q[1].lerp(Q[2], u), u); d = (Q[1] - Q[0]).lerp(Q[2] - Q[1], u)
        t = clamp01((s - s2) / 14); inc = lerp(math.pi / 2, 0.0, smooth(t)) + 0.25 * math.sin(t * 22) * (1 - t) * t; rebond = abs(math.sin((s - s1) * 0.45)) * 0.05 * math.exp(-(s - s1) / 7)
        return V(p.x, p.y, max(0.008, r * math.sin(inc)) + rebond), (inc, 0, math.atan2(d.y, d.x) + t * 5)
    L = [rc(f) for f in FR]; bake(roule, 'location', FR, [tuple(a) for a, _ in L]); bake(roule, 'rotation_euler', FR, [tuple(b) for _, b in L]); IMPACTS["couronne au sol"] = next(f for f in FR if temps(f) >= s1)
    box, owl, eyes, lueur = carton_hulo(act, "CKO"); bake(box.ctrl, 'location', FR, [(-1.05, 0.95, 0)] * N); bake(box.ctrl, 'rotation_euler', FR, [(0, 0, math.radians(-25) + (0.06 * math.exp(-(f - T3) / 4) * math.sin((f - T3) * 2) if f > T3 else 0)) for f in FR])
    build_nla(owl, [('PANIC', 1, T3 + 8, 'loop', 1), ('IDLE', T3 + 8, N + 1, 'loop', 1, 6)]); ev = lambda f: blink(f, 2.5, peaks=((T2, 8, 20), (T3, 9, 20)), period=40)
    for m in eyes: bake_emission(m, FR, [ev(f) for f in FR])
    SH, AH = N - 30, N - 9                            # Hulo sort du carton et saute sur l'estrade : c'est la que la 10 le retrouve
    bake(lueur.data, 'energy', FR, [0.15 * ev(f) if f < SH else 0.0 for f in FR], id_type='LIGHT')
    h2 = setup_char(act, "HuloSaut", "MechaOwl.glb", height=0.20, yaw=180, recenter=True); dep, arr = V(-1.05, 0.95, 0.20), V(0, 1.95, H_EST)
    def hs(f):
        u = clamp01((f - SH) / (AH - SH)); p = dep.lerp(arr, u); p.z += arc(u, 0.42); return p
    def hk(f): k = 0.22 * math.exp(-(f - AH) / 2.0) * math.cos((f - AH) * 1.3) if f >= AH else 0; return (1 + k / 2, 1 + k / 2, 1 - k)
    bake(h2.ctrl, 'location', FR, [tuple(hs(f)) for f in FR]); bake(h2.ctrl, 'scale', FR, [hk(f) for f in FR]); build_nla(h2, [('IDLE', 1, N + 1, 'loop', 1)])
    for m in owl_glow(h2, "HKO2"): bake_emission(m, FR, [2.5] * N)
    for o in owl.objs: bake(o, 'hide_render', FR, [0.0 if f < SH else 1.0 for f in FR])
    for o in h2.objs: bake(o, 'hide_render', FR, [1.0 if f < SH else 0.0 for f in FR])
    IMPACTS["Hulo sur l'estrade"] = AH

# ============================================================== les jouets
cos = setup_char(act, "CosmoKO", "Cosmo.glb", height=0.16); duck = setup_char(act, "DuckKO", "DuckBot.glb", height=0.16, yaw=180); ban = setup_char(act, "BananeKO", "BananaAgent.glb", height=0.17, yaw=180)
FINS = (V(-0.50, 0.15, 0), V(-0.66, 0.10, 0), V(-0.82, 0.05, 0)) if ROI else tuple(V(0.08 - 0.86 * l + 0.52 * d, -0.52 * l - 0.86 * d, 0) for l, d in ((0.33, 0.10 * C["poids"] + 0.06), (0.17, 0.12 * C["poids"] + 0.06), (0.49, 0.10)))      # en ligne, face a la camera du dernier plan
SAUTE = T3 + 1                                      # le sol tremble : tout le monde decolle
secousse = lambda f: arc((f - SAUTE) / 9, 0.035 * C["poids"]) if 0 < f - SAUTE < 9 else 0
COUPE_E = T3 + (14 if KO == "razor" else 18)
def final(i, f): return O + FINS[i] + V(0, 0, secousse(f))
VERS = (1.0, 1.1, 1.2) if not ROI else (0.70, 0.55, 0.85)
e0 = HIT - 9                                       # Cosmo esquive d'un bond
ce = lambda f: clamp01((f - e0) / 16)
bake(cos.ctrl, 'location', FR, [tuple(O + V(lerp(-0.40, -0.86, ce(f)), -0.02, arc(ce(f), 0.20)) if f < COUPE_E else final(0, f)) for f in FR])
bake(cos.ctrl, 'rotation_euler', FR, [(0, 0, DR if f < COUPE_E else VERS[0]) for f in FR])
build_nla(cos, [('PanickedLookBack', 1, e0 - 1, 'loop', 1.2), ('Jump', e0 - 1, e0 + 9, 'fit', 1, 1), ('Landing', e0 + 9, e0 + 22, 'fit', 1, 2), ('Idle', e0 + 22, N + 1, 'loop', 1.1)])
g0 = T1 - 13                                       # DuckBot glisse dans son dos, entre ses jambes
dx = lambda f: lerp(1.45, 0.06, (f - g0) / 13) if f < T1 else lerp(0.06, -0.62, ease_out((f - T1) / 18))
bake(duck.ctrl, 'location', FR, [tuple(O + V(dx(f) if f > g0 else 1.45 + (g0 - f) * 0.05, 0, 0) if f < COUPE_E else final(1, f)) for f in FR])
bake(duck.ctrl, 'rotation_euler', FR, [(0, 0, (GR if f < T1 + 18 else lerp(GR, -DR - math.pi, smooth((f - T1 - 18) / 8))) if f < COUPE_E else VERS[1]) for f in FR])
build_nla(duck, [('MaxSpeedSprint', 1, g0, 'loop', 1), ('Slide', g0, T1 + 20, 'fit', 1), ('Idle', T1 + 20, N + 1, 'loop', 1, 5)])
depart, tete_ = O + V(0.62, 0.02, 1.05), V(O.x + (TETE[T2].x - O.x) * 0.6, O.y, HAUT - 0.035)      # Banane tombe de la passerelle
def bp(f):
    s = temps(f); u = (s - S2 + 17) / 17
    if f >= COUPE_E: return final(2, f)
    if u < 0: return depart
    if u < 1: p = depart.lerp(tete_, u); p.z = lerp(depart.z, tete_.z, u * u) + arc(u, 0.12); return p
    t = s - S2
    if t < 2.5: return tete_ - V(0, 0, 0.05 * math.sin(t / 2.5 * math.pi))
    v = clamp01((t - 2.5) / 20); p = tete_.lerp(O + V(-0.50, -0.20, 0), v); p.z = lerp(tete_.z, 0, v) + arc(v, 0.42); return p
def br(f):
    v = clamp01((temps(f) - S2 - 2.5) / 20); return (v * math.tau if f < COUPE_E else 0, 0, GR if f < COUPE_E else VERS[2])
bake(ban.ctrl, 'location', FR, [tuple(bp(f)) for f in FR]); bake(ban.ctrl, 'rotation_euler', FR, [br(f) for f in FR])
fb = next(f for f in FR if temps(f) >= S2 + 22.5)
build_nla(ban, [('Idle', 1, T2 - 17, 'loop', 1), ('Falling', T2 - 17, T2 - 1, 'loop', 1.1), ('Landing', T2 - 1, T2 + 11, 'loop', 0.3, 2), ('Jump', T2 + 11, fb, 'fit', 1), ('Landing', fb, fb + 10, 'fit', 1), ('Idle', fb + 10, N + 1, 'loop', 1, 4)])

# ============================================================== effets
pous = M_("poussiere_ko", *{"razor": ((0.62, 0.50, 0.44),), "bruiser": ((0.70, 0.42, 0.38),), "ratking": ((0.58, 0.48, 0.60),)}[KO], rough=1.0, emit=0.16, coat=0); k = C["poids"] ** 0.5
bout = min((M_ARME[o] @ Vector(c) for o in ARME if o.type == 'MESH' for c in o.bound_box), key=lambda v: v.x).copy(); bout.z = 0.02
burst(act, FR, "FX_Coup", HIT, bout, acier, n=18, speed=1.7, size=0.013, life=13); burst(act, FR, "FX_CoupP", HIT, bout, pous, n=14, speed=0.9 * k, size=0.022, life=16)
burst(act, FR, "FX_Glisse", T1 - 1, O + V(0.05, 0, 0.03), pous, n=14, speed=0.9, size=0.018, life=14)
onde = mat("CINE_KO_Onde", (1.0, 0.80, 0.30), emit=1.1, coat=0, alpha_obj=True)
def fx_onde(nom, f0, c, r1, duree, rot=(0, 0, 0)):
    o = torus(act, nom, 1.0, 0.022, onde)
    def fn(f):
        t = temps(f) - temps(f0)
        return None if f < f0 or t > duree else (c, lerp(0.03, r1, ease_out(t / duree)), (1 - t / duree) ** 1.3, rot)
    bake_fx(o, FR, fn)
TP = V(tete_.x, tete_.y, HAUT); fx_onde("FX_OndeTete", T2, TP, 0.20, 9); fx_onde("FX_OndeTete2", T2 + 4, TP, 0.14, 8)
def etoile(nom, r):
    me = bpy.data.meshes.new(nom); bm = bmesh.new(); v = [bm.verts.new((r * (1 if i % 2 == 0 else 0.45) * math.sin(i * math.pi / 5), 0, r * (1 if i % 2 == 0 else 0.45) * math.cos(i * math.pi / 5))) for i in range(10)]
    a, b = bm.verts.new((0, -r * 0.3, 0)), bm.verts.new((0, r * 0.3, 0))
    for i in range(10): bm.faces.new((v[i], v[(i + 1) % 10], a)); bm.faces.new((v[(i + 1) % 10], v[i], b))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); return _obj(act, nom, me, (0, 0, -50), (0, 0, 0), M_("etoile_ko", (1.0, 0.80, 0.15), rough=0.2, emit=1.3, emit_color=(1.0, 0.65, 0.08)))
for i in range(9):                                 # gerbe d'etoiles sur la tete, au ralenti
    o = etoile(f"FX_Star{i}", 0.030); a = i * math.tau / 9; vz = (0.03, 0.045, 0.022)[i % 3]
    def fn(f, a=a, vz=vz):
        t = temps(f) - S2
        return None if t < 0 or t > 16 or f < T2 else (TP + V(0.034 * t * math.cos(a), 0.022 * t * math.sin(a), vz * t - 0.0022 * t * t), 1 - smooth((t - 8) / 8), 1.0, (0, t * 0.3 + a, 0))
    bake_fx(o, FR, fn)
CB = O + (V(0, -0.20, 0) if ROI else V(0.24, 0, 0)) + V(0, 0, 0.02)      # milieu du corps au sol
burst(act, FR, "FX_Chute", T3, CB, pous, n=int(34 * k), speed=1.5 * k, size=0.017 * k, life=15, up=0.7, spread=1.1)
for i in range(int(40 * k)):                       # couronne de poussiere au ras du sol
    o = ico(act, f"FX_Nuage{i}", 1.0, pous); a = i * math.tau / int(40 * k); v = random.uniform(0.6, 1.3); g_ = random.uniform(0.5, 1.1)
    def fn(f, a=a, v=v, g_=g_):
        t = f - T3
        if t < 0 or t > 26: return None
        d = (0.12 + 0.55 * k * v * ease_out(t / 26)); return (CB + V(d * math.cos(a), 0.7 * d * math.sin(a), 0.02 + 0.05 * t / 26), 0.042 * g_ * k * smooth(t / 3 + 0.3) * (1 - smooth((t - 9) / 17)), 1.0)
    bake_fx(o, FR, fn)
ecrou = M_("ecrou", (0.95, 0.60, 0.20), rough=0.2, metal=0.8)
for i in range(int(10 * k)):                       # boulons qui sautent du sol
    o = cyl(act, f"FX_Boulon{i}", 0.012, 0.01, (0, 0, -50), ecrou, seg=6); x, y, vz = CB.x + random.uniform(-0.6, 0.6), CB.y + random.uniform(-0.35, 0.25), random.uniform(0.8, 1.6) * k
    bake_fx(o, FR, lambda f, x=x, y=y, vz=vz: (V(x, y, max(0.006, 0.006 + vz * max(0, f - T3) / 24 - 4.9 * (max(0, f - T3) / 24) ** 2)), 1.0, 1.0, (0.4 * max(0, min(f - T3, 8)), 0, x * 9)))
for i in range(5):                                 # etoiles du boss sonne, autour de la tete
    o = etoile(f"FX_Sonne{i}", 0.024)
    def fn(f, i=i):
        t = f - T3 - 8
        if t < 0: return None
        a = f * 0.16 + i * math.tau / 5; return (TETE[f] + V(0.13 * math.cos(a), 0.10 * math.sin(a), 0.15 + 0.012 * math.sin(a * 2)), smooth(t / 6) * (1 - smooth((f - N + 14) / 12) if ROI else 1), 1.0, (0, 0.3 * math.sin(f * 0.2 + i), a * 0.5))
    bake_fx(o, FR, fn)

# ============================================================== decor et lumieres
dec = sub(root, "KO_Decor")
if ROI: build_repaire(dec, epilogue=False)
else:
    with bpy.data.libraries.load(os.path.join(BL, "niveau_route_v1.blend")) as (src, dst): dst.collections = ["EG_EGOUTS"]
    eg = dst.collections[0]; D0 = V(*C["o"])
    for o in list(eg.all_objects):
        x = o.matrix_basis.translation
        if o.type == 'MESH' and o.name.startswith(tuple(f"EG_Lot_{z}_" for z in C["lots"])):
            n = bpy.data.objects.new("JEU_" + o.name, o.data); dec.objects.link(n); n.matrix_world = Matrix.Translation(-D0) @ o.matrix_basis
        elif o.type == 'LIGHT' and C["x"][0] <= x.x <= C["x"][1]:
            l = o.data; l.energy *= 0.10 if l.type == 'AREA' and "Ambiance" in o.name else 0.45; l.specular_factor = 0.2 if l.type == 'AREA' else 0.6; l.shadow_maximum_resolution = 0.006
            n = bpy.data.objects.new("JEU_" + o.name, l); dec.objects.link(n); n.matrix_world = Matrix.Translation(-D0) @ o.matrix_basis
    bpy.data.collections.remove(eg)
    cube(dec, "KO_QuaiAvant", (18, 1.5, 0.3), (0, -0.85 - 0.75, -0.152), EG("EG_Beton_Mouille"))      # le quai continue sous la camera
TEINTE = {"razor": ((1.0, 0.52, 0.22), (0.25, 0.75, 1.0)), "bruiser": ((1.0, 0.80, 0.55), (1.0, 0.45, 0.30)), "ratking": ((1.0, 0.80, 0.85), (1.0, 0.25, 0.75))}[KO]
for nom, kind, col_, en, loc, tg, si in (("KO_Cle", 'AREA', (1.0, 0.90, 0.80), 34, O + V(-0.9, -1.5, 1.5), O + V(0, 0, 0.2), 1.0), ("KO_Contre", 'AREA', TEINTE[1], 34, O + V(1.3, 0.75, 1.1), O + V(0, 0, 0.25), 0.8),
                                         ("KO_Cote", 'AREA', TEINTE[0], 22, O + V(-1.5, 0.5, 1.0), O + V(0, 0, 0.25), 0.8)):
    light(dec, nom, kind, col_, en, tuple(loc), target=tuple(tg), size=si).data.specular_factor = 0.0

# ============================================================== camera
cam = make_cam(sc, root, "CAM_KO"); B, Cc, Dd = T1 - 12, T2 - 10, T3 - 10
suivi = lambda f: sum((TETE[max(HIT, min(N, f + d))] for d in range(-4, 5)), Vector()) / 9      # tete du boss, lissee
def shot(f):
    if f < B:       # A. il charge et frappe ; Cosmo esquive
        u = smooth((f - 1) / (B - 1)); return O + V(lerp(-0.80, -0.66, u), lerp(-0.98, -0.86, u), lerp(0.15, 0.20, u)) + hand(f, 0.006, 1.5), O + V(lerp(0.18, -0.20, smooth(f / HIT)), 0, lerp(0.20, 0.19, u)), lerp(25, 29, u), -4
    if f < Cc:      # B. au ras du sol, derriere lui : DuckBot lui glisse entre les jambes
        u = smooth((f - B) / (Cc - B)); return O + V(lerp(0.78, 0.62, u), lerp(-0.58, -0.64, u), lerp(0.07, 0.12, u)) + hand(f, 0.004, 1.5), O + V(lerp(0.12, -0.02, u), 0, lerp(0.14, 0.24, u)), lerp(25, 28, u), 4
    if f < Dd:      # C. contre-plongee sur la tete : Banane lui saute dessus, au ralenti
        u = smooth((f - Cc) / (Dd - Cc)); return O + V(lerp(-0.50, -0.40, u), lerp(-0.66, -0.60, u), lerp(0.24, 0.30, u)), V(O.x + (suivi(f).x - O.x) * 0.5, O.y, suivi(f).z + lerp(0.09, 0.03, smooth((f - Cc) / 12))), lerp(29, 32, u), lerp(-7, -3, u)
    if f < COUPE_E: # D. de profil : il s'ecrase
        u = smooth((f - Dd) / (COUPE_E - Dd)); return O + (V(1.05, -0.95, 0.20) if ROI else V(0.30, -1.20, 0.17)), O + (V(0, -0.12, 0.13) if ROI else V(0.18, 0, 0.15)), lerp(27, 30, u), 2
    u = smooth((f - COUPE_E) / (N - COUPE_E))      # E. boss au sol, jouets debout
    if ROI: return V(lerp(0.62, 0.95, u), lerp(-0.05, -0.45, u), lerp(0.17, 0.22, u)), V(lerp(-0.25, 0.15, u), lerp(1.3, 1.9, u), lerp(0.16, 0.72, u)), lerp(25, 27, u), -2      # finit sur le cadre d'ouverture de la 10
    return O + V(lerp(0.70, 0.60, u), lerp(-0.92, -0.86, u), lerp(0.17, 0.13, u)) * (H / 0.42), O + V(lerp(0.12, 0.08, u), 0, lerp(0.10, 0.13, u)), lerp(29, 31, u), -2
LENS = bake_cam(cam, N, shot, shakes=((HIT, 0.022 * k, 5), (T1, 0.010, 4), (T2, 0.014, 8), (T3, 0.045 * k, 6 * k)))

for s_ in SCENES: s_.frame_set(1)
sc["cine_impacts"] = str({a: round((b - 1) / 24, 2) for a, b in IMPACTS.items()})
bpy.ops.wm.save_as_mainfile(filepath=SORTIE, relative_remap=False)
print("SAVED", SORTIE, [s.name for s in SCENES], "IMPACTS (s)", sc["cine_impacts"])
