# -*- coding: utf-8 -*-
"""
OUT! — bande-annonce d'avancement (~30 s, 24 i/s).
Construit la scène à partir d'une COPIE de la session partagée (N1 chambre + N2 couloir)
et des 4 modèles GLB de blender/ (DuckBot, Cosmo, BananaAgent, RobotVacuum).

Usage :
  blender -b <copie_session.blend> -P build_trailer.py -- <sortie.blend>
Ne jamais lancer ce script dans la session multijoueur partagée.
"""
import bpy, math, os, sys, random
from mathutils import Vector, Euler, Matrix, Quaternion
from bpy_extras import anim_utils

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BL = os.path.join(REPO, "blender")
random.seed(7)
sc = bpy.context.scene
sc.render.fps = 24
END = 721
sc.frame_start, sc.frame_end = 1, END

def smooth(u):
    u = max(0.0, min(1.0, u)); return u * u * (3 - 2 * u)
def lerp(a, b, u): return a + (b - a) * u
def lerpv(a, b, u): return tuple(lerp(x, y, u) for x, y in zip(a, b))

# ---------------------------------------------------------------- nettoyage de la copie
for name in ['40_GAMEPLAY_PLATEFORMES', '50_GAMEPLAY_MECANISMES', '60_LD_ANNOTATIONS',
             '70_ECHELLE_CLIC', 'N2_40_GAMEPLAY']:
    col = bpy.data.collections.get(name)
    if col: col.hide_render = True; col.hide_viewport = True

def objs_prefix(prefix):
    return [o for o in bpy.data.objects if o.name.startswith(prefix)]

# tiroir haut de la commode refermé (sinon le carton tomberait dessus)
for o in objs_prefix('COMMODE_TiroirHaut'):
    if o.parent is None or not o.parent.name.startswith('COMMODE_TiroirHaut'):
        o.location.y += 0.30

root_col = bpy.data.collections.new("TRAILER")
sc.collection.children.link(root_col)
def new_col(name):
    c = bpy.data.collections.new(name); root_col.children.link(c); return c
fx_col = new_col("TRAILER_FX")

def link(o, col):
    for c in list(o.users_collection): c.objects.unlink(o)
    col.objects.link(o)

# ---------------------------------------------------------------- cuisson rapide des courbes
INTERP_LINEAR = bpy.types.Keyframe.bl_rna.properties['interpolation'].enum_items['LINEAR'].value
def bake(idblock, data_path, frames, values, id_type='OBJECT'):
    """values : liste de tuples (un par frame) ou de floats."""
    ad = idblock.animation_data or idblock.animation_data_create()
    if ad.action is None:
        act = bpy.data.actions.new("TR_" + idblock.name)
        ad.action = act
        slot = act.slots.new(id_type=id_type, name=idblock.name)
        ad.action_slot = slot
    act, slot = ad.action, ad.action_slot
    cb = anim_utils.action_ensure_channelbag_for_slot(act, slot)
    n = len(frames)
    dim = len(values[0]) if isinstance(values[0], (tuple, list, Vector, Euler)) else 1
    for i in range(dim):
        fc = cb.fcurves.find(data_path, index=i) or cb.fcurves.new(data_path, index=i)
        fc.keyframe_points.clear()
        fc.keyframe_points.add(n)
        co = []
        for f, v in zip(frames, values):
            co += [f, v[i] if dim > 1 else v]
        fc.keyframe_points.foreach_set('co', co)
        fc.keyframe_points.foreach_set('interpolation', [INTERP_LINEAR] * n)
        fc.update()

FR = list(range(1, END + 1))

# ---------------------------------------------------------------- import des personnages
FRONT_FIX = {'Duck': -90, 'Banana': -90, 'Vac': -90, 'Cosmo': 90}   # pour regarder vers +X
class Char: pass

def import_char(key, fname, height):
    col = new_col("TRAILER_" + key)
    lc = bpy.context.view_layer.layer_collection.children['TRAILER'].children[col.name]
    bpy.context.view_layer.active_layer_collection = lc
    before, before_a = set(bpy.data.objects), set(bpy.data.actions)
    bpy.ops.import_scene.gltf(filepath=os.path.join(BL, fname))
    new = [o for o in bpy.data.objects if o not in before]
    acts = [a for a in bpy.data.actions if a not in before_a]
    root = [o for o in new if o.parent is None][0]
    zmin, zmax = 1e9, -1e9
    bpy.context.view_layer.update()
    for o in new:
        if o.type == 'MESH':
            for c in o.bound_box:
                z = (o.matrix_world @ Vector(c)).z; zmin = min(zmin, z); zmax = max(zmax, z)
    s = height / (zmax - zmin)
    ch = Char(); ch.key = key; ch.acts = {}
    for a in acts:
        base = a.name.split('.')[0]; a.name = key + "_" + base; ch.acts[base] = a
    ch.anim = []
    rest = {o: {'location': tuple(o.location), 'rotation_quaternion': tuple(o.rotation_quaternion),
                'rotation_euler': tuple(o.rotation_euler), 'scale': tuple(o.scale)} for o in new}
    for o in new:
        ad = o.animation_data
        if not ad: continue
        slot_id = None
        if ad.action_slot: slot_id = ad.action_slot.identifier
        else:
            for t in ad.nla_tracks:
                for st in t.strips:
                    if st.action_slot: slot_id = st.action_slot.identifier
        while ad.nla_tracks: ad.nla_tracks.remove(ad.nla_tracks[0])
        ad.action = None
        if slot_id: ch.anim.append((o, slot_id))
    # chaque animation reçoit tous les canaux de la pièce (valeur de repos si absents),
    # sinon le NLA remet les canaux non animés à 0 (pièces au centre du modèle)
    for o, slot_id in ch.anim:
        chans = set()
        for a in acts:
            sl = next((x for x in a.slots if x.identifier == slot_id), None)
            cb = anim_utils.action_get_channelbag_for_slot(a, sl) if sl else None
            if cb: chans |= {(fc.data_path, fc.array_index) for fc in cb.fcurves}
        for a in acts:
            sl = next((x for x in a.slots if x.identifier == slot_id), None)
            if not sl: continue
            cb = anim_utils.action_ensure_channelbag_for_slot(a, sl)
            for dp, i in chans:
                if cb.fcurves.find(dp, index=i) or dp not in rest[o]: continue
                fc = cb.fcurves.new(dp, index=i)
                fc.keyframe_points.insert(a.frame_range[0], rest[o][dp][i])
    ctrl = bpy.data.objects.new("CTRL_" + key, None)
    ctrl.empty_display_size = 0.1
    col.objects.link(ctrl)
    root.parent = ctrl
    root.location = (0, 0, -zmin * s)
    root.rotation_mode = 'XYZ'
    root.rotation_euler = (0, 0, math.radians(FRONT_FIX[key]))
    root.scale = (s, s, s)
    ch.ctrl, ch.root, ch.objs, ch.scale = ctrl, root, new, s
    print("import", key, "scale", round(s, 4), "actions", sorted(ch.acts))
    return ch

duck = import_char('Duck', 'DuckBot.glb', 0.16)
cosmo = import_char('Cosmo', 'Cosmo.glb', 0.16)
banana = import_char('Banana', 'BananaAgent.glb', 0.17)
vac = import_char('Vac', 'RobotVacuum.glb', 0.29)
for o in vac.objs:
    if o.type != 'MESH': continue
    for m in o.data.materials:
        if not m or not m.node_tree or m.get('tr_lift'): continue
        b = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
        if b is None or b.inputs['Base Color'].links: continue
        c = b.inputs['Base Color'].default_value
        if c[0] > 0.5 and c[1] < 0.45 and c[2] < 0.45:          # yeux et voyants rouges : lumineux
            b.inputs['Emission Color'].default_value = (c[0], c[1], c[2], 1)
            b.inputs['Emission Strength'].default_value = 2.5
            m['tr_lift'] = 1; continue
        if max(c[:3]) < 0.08 and 'utline' not in m.name:
            b.inputs['Base Color'].default_value = (c[0] * 3 + 0.10, c[1] * 3 + 0.11, c[2] * 3 + 0.15, 1)
            b.inputs['Roughness'].default_value = 0.28
            m['tr_lift'] = 1
# contours en coque inversée : matériau noir dédié, faces arrière éliminées
vac_outline = bpy.data.materials.new("VAC_Contour"); vac_outline.use_nodes = True
_b = next(n for n in vac_outline.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
_b.inputs['Base Color'].default_value = (0.01, 0.01, 0.015, 1); _b.inputs['Roughness'].default_value = 1.0
vac_outline.use_backface_culling = True
for o in vac.objs:
    if o.type == 'MESH' and o.name.split('.')[0].endswith('_Outline'):
        for i in range(len(o.data.materials)): o.data.materials[i] = vac_outline
for an in ('Run', 'Walk', 'Attack4_SpinCharge'):
    act = vac.acts[an]
    for sl in act.slots:
        if sl.identifier != 'OBBody': continue
        cb = anim_utils.action_get_channelbag_for_slot(act, sl)
        fc = cb.fcurves.find('location', index=1)
        if fc:
            for kp in fc.keyframe_points:
                kp.co[1] = 0.0; kp.handle_left[1] = 0.0; kp.handle_right[1] = 0.0
            fc.update(); print("racine supprimee :", an)
CH = {'Duck': duck, 'Cosmo': cosmo, 'Banana': banana}

# ---------------------------------------------------------------- NLA
def build_nla(ch, sched, ov=2):
    """sched : liste (action, f0, f1, mode, vitesse). mode : loop | fit | hold_end."""
    # fusion des boucles identiques consécutives
    m = []
    for e in sched:
        if m and m[-1][0] == e[0] and e[3] == 'loop' and m[-1][3] == 'loop' and abs(m[-1][2] - e[1]) < 0.01:
            m[-1] = (e[0], m[-1][1], e[2], 'loop', e[4]); continue
        m.append(e)
    sched = [e for e in m if e[2] - e[1] >= 1]
    for o, slot_id in ch.anim:
        ad = o.animation_data
        tracks = [ad.nla_tracks.new(), ad.nla_tracks.new()]
        prev = None
        for i, (an, f0, f1, mode, spd) in enumerate(sched):
            act = ch.acts[an]
            slot = next((s for s in act.slots if s.identifier == slot_id), None)
            rest = False
            if slot is None:
                # pièce absente de cette animation : on la garde dans sa pose de repos
                # (1re image d'une animation qui la contient), sinon la bande NLA voisine déborde
                for fb in ['Idle'] + sorted(ch.acts):
                    sl2 = next((s for s in ch.acts[fb].slots if s.identifier == slot_id), None)
                    if sl2: act, slot, rest = ch.acts[fb], sl2, True; break
                if slot is None: prev = None; continue
            st0 = f0 - (ov if i > 0 else 0)
            tr = tracks[i % 2]
            try:
                st = tr.strips.new(f"{an}_{i}", int(math.floor(st0)), act)
            except RuntimeError:
                tr = ad.nla_tracks.new(); st = tr.strips.new(f"{an}_{i}", int(math.floor(st0)), act)
            try: st.action_slot = slot
            except Exception: st.action_slot_handle = slot.handle
            a0, a1 = act.frame_range
            span = f1 - int(math.floor(st0))
            if rest:
                st.action_frame_start = a0; st.action_frame_end = a0 + 0.5
                st.scale = span / 0.5
            elif mode == 'hold_end':
                st.action_frame_start = a1 - 0.5; st.action_frame_end = a1
                st.scale = span / 0.5
            elif mode == 'fit':
                st.scale = span / (a1 - a0)
            else:  # loop
                st.scale = 1.0 / spd
                st.repeat = span / ((a1 - a0) / spd)
            st.extrapolation = 'HOLD' if i == 0 else 'NOTHING'
            st.blend_type = 'REPLACE'
            if i > 0 and prev is not None:
                if tr == tracks[1]: st.blend_in = ov
                else:
                    try: prev.blend_out = ov
                    except Exception: pass
            prev = st

# ---------------------------------------------------------------- tracés
LANE = {'Duck': 0.40, 'Cosmo': 0.33, 'Banana': 0.44}
DELAY = {'Duck': 0, 'Cosmo': 6, 'Banana': 12}
RIMX = {'Duck': 0.48, 'Cosmo': 0.36, 'Banana': 0.24}
POP = {'Duck': 14, 'Cosmo': 24, 'Banana': 34}
FINALX = {'Duck': 5.45, 'Cosmo': 5.32, 'Banana': 5.19}
F0 = 150
PIVOT = (4.25, 1.25)       # anneau doré du mobile (G1)
HAND = 0.13

def swing_hand(u):
    th0, r0 = math.atan2(4.12 - PIVOT[0], PIVOT[1] - (0.29 + HAND)), math.hypot(4.12 - PIVOT[0], PIVOT[1] - (0.29 + HAND))
    th1, r1 = math.radians(62), 0.45
    th = lerp(th0, th1, smooth(u)); r = lerp(r0, r1, u ** 0.6)
    return (PIVOT[0] + r * math.sin(th), PIVOT[1] - r * math.cos(th))

ROUTE = [
    ('run', 12, (0.62, 0.30)),
    ('djump', 16, (0.98, 0.22), 0.16),
    ('run', 2, (1.05, 0.22)),
    ('jump', 8, (1.24, 0.0), 0.06),
    ('run', 2, (1.32, 0.0)),
    ('slide', 17, (1.86, 0.0)),
    ('run', 13, (2.38, 0.0)),
    ('jump', 10, (2.74, 0.0), 0.12),
    ('run', 3, (2.86, 0.0)),
    ('jump', 7, (3.06, 0.09), 0.06),
    ('run', 4, (3.20, 0.09)),
    ('jump', 5, (3.34, 0.0), 0.03),
    ('run', 14, (3.92, 0.0)),          # Banane : glissade sous le balai
    ('jump', 6, (4.02, 0.14), 0.06),
    ('jump', 6, (4.12, 0.29), 0.06),
    ('swing', 18, None),
    ('jump', 8, (4.85, 0.76), 0.08),
    ('run', 3, (4.95, 0.76)),
    ('jump', 9, (5.17, 0.76), 0.17),
    ('final', 0, None),
]

def build_route(c):
    segs, t, p = [], 0, (RIMX[c], 0.30)
    for s in ROUTE:
        kind, n = s[0], s[1]
        if kind == 'swing':
            hx, hz = swing_hand(1.0); end = (hx, hz - HAND)
        elif kind == 'final':
            end = (FINALX[c], 0.76); n = max(4, round(abs(FINALX[c] - p[0]) / 0.04))
        else:
            end = s[2]
        segs.append(dict(kind=kind, t0=t, t1=t + n, p0=p, p1=end, h=s[3] if len(s) > 3 else 0))
        t += n; p = end
    return segs

ROUTES = {c: build_route(c) for c in CH}
RLEN = ROUTES['Duck'][-1]['t1']
def seg_start(i): return ROUTES['Duck'][i]['t0']
def seg_end(i): return ROUTES['Duck'][i]['t1']
print("route length", RLEN, "segments", [(s['kind'], s['t0'], s['t1']) for s in ROUTES['Duck']])

def route_pos(c, r):
    segs = ROUTES[c]
    if r <= 0: s = segs[0]; return (s['p0'][0], 0.22, s['p0'][1])
    for i, s in enumerate(segs):
        if r <= s['t1'] or i == len(segs) - 1:
            u = min(1.0, (r - s['t0']) / max(1, s['t1'] - s['t0']))
            k = s['kind']
            x = lerp(s['p0'][0], s['p1'][0], u); z = lerp(s['p0'][1], s['p1'][1], u)
            if k == 'jump': z += s['h'] * 4 * u * (1 - u)
            if k == 'djump':
                if c == 'Banana': z += 0.13 * 4 * u * (1 - u)
                else: z += s['h'] * 4 * u * (1 - u) + 0.12 * max(0.0, 1 - ((u - 0.62) / 0.28) ** 2)
            if k == 'swing':
                hx, hz = swing_hand(u); x, z = hx, hz - HAND
            y = lerp(0.22, LANE[c], smooth(u)) if i == 0 else LANE[c]
            return (x, y, z)

# --- moments clés
S3 = F0 + 12                                    # 162
SLIDE_B0 = F0 + 12 + seg_start(5)               # Banane commence la glissade
S4 = F0 + 12 + seg_end(5) + 3
S5 = F0 + seg_start(15) - 1
SWING = {c: F0 + DELAY[c] + seg_start(15) for c in CH}
ROUTE_END = {c: F0 + DELAY[c] + ROUTES[c][-1]['t1'] for c in CH}
S6 = ROUTE_END['Banana'] + 4
IMP = S6 + 96
S6B = IMP
S7 = IMP + 45
S8 = S7 + 100
assert S8 + 143 <= END + 1, (S8, END)
print("shots", dict(S3=S3, S4=S4, S5=S5, S6=S6, IMP=IMP, S7=S7, S8=S8))

# carton DONS : position finale (posé sur l'aspirateur écrasé)
VAC_STOP = (5.85, -0.22)
VAC_H = 0.29
SQUASH = 0.52
CARTON_C0 = None  # rempli plus bas
CARTON_DIM = (0.47, 0.44, 0.31)
CARTON_TOPZ = VAC_H * SQUASH + CARTON_DIM[2]
JUMP7 = {'Duck': S7 + 4, 'Cosmo': S7 + 8, 'Banana': S7 + 12}
TOPX = {'Duck': 5.99, 'Cosmo': 5.85, 'Banana': 5.71}
TOPY = {'Duck': -0.20, 'Cosmo': -0.24, 'Banana': -0.21}
S8X0 = {'Banana': 8.45, 'Cosmo': 8.62, 'Duck': 8.80}
S8Y = {'Banana': 1.60, 'Cosmo': 1.53, 'Duck': 1.66}
S8DX = 2.85

def char_pos(c, f):
    d = DELAY[c]
    rim = (RIMX[c], 0.22, 0.30)
    inside = (RIMX[c], 0.45, 0.03)
    if f < S6:
        if f < POP[c]: return inside
        if f < POP[c] + 12:
            u = (f - POP[c]) / 12
            p = lerpv(inside, rim, u); return (p[0], p[1], p[2] + 0.22 * 4 * u * (1 - u))
        if f < F0 + d: return rim
        return route_pos(c, f - F0 - d)
    if f < S8:
        desk = (FINALX[c], LANE[c], 0.76)
        pulled = (FINALX[c], LANE[c] - 0.22, 0.76)
        top = (TOPX[c], TOPY[c], CARTON_TOPZ)
        if f < S6 + 40: return desk
        if f < S6 + 68:
            u = smooth((f - S6 - 40) / 28)
            p = lerpv(desk, pulled, u)
            return (p[0] + 0.006 * math.sin(f * 2.1), p[1], p[2])
        j = JUMP7[c]
        if f < j: return pulled
        if f < j + 12:
            u = (f - j) / 12; p = lerpv(pulled, top, u); return (p[0], p[1], p[2] + 0.16 * 4 * u * (1 - u))
        if c == 'Banana' and f >= j + 18:
            ph = ((f - j - 18) % 12) / 12
            return (top[0], top[1], top[2] + 0.07 * math.sin(math.pi * ph))
        return top
    u = (f - S8) / 143
    return (S8X0[c] + S8DX * u, S8Y[c], 0.012)

def char_yaw(c, f):
    d = DELAY[c]
    if f < S6:
        st = F0 + d
        if f < st: return -90
        return lerp(-90, 0, smooth((f - st) / 4))
    if f < S8:
        y = lerp(0, -90, smooth((f - S6) / 6))
        j = JUMP7[c]
        if c == 'Banana' and f >= j + 18:
            y += 360 * ((f - j - 18) // 24) + 360 * smooth(((f - j - 18) % 24) / 12)
        return y
    return 0

# ---------------------------------------------------------------- aspirateur
VAC_KEYS = [  # frame, x, y, yaw
    (1, 0.84, -1.10, 100), (112, 0.84, -1.10, 100), (122, 0.81, -0.88, 102), (139, 0.74, -0.58, 108),
    (161, 0.56, -0.30, 80), (S3 + 22, 0.56, -0.04, 50), (S3 + 34, 0.78, 0.18, 20),
    (S3 + 41, 1.02, 0.30, 5), (S3 + 44, 1.05, 0.30, 0), (S4 - 1, 1.07, 0.30, 0),
    (S4, 1.95, 0.12, 15), (S4 + 12, 2.25, 0.30, 5), (S4 + 30, 2.70, 0.40, 0), (S5 - 1, 3.25, 0.40, 0),
    (S5, 3.40, 0.40, 0), (S5 + 22, 3.72, 0.40, 0), (S6 - 1, 3.72, 0.40, 0),
    (S6, 4.65, -0.55, 0), (S6 + 22, VAC_STOP[0], VAC_STOP[1], 20), (S6 + 30, VAC_STOP[0], VAC_STOP[1], 134),
    (S6 + 62, VAC_STOP[0], VAC_STOP[1], 134), (S6 + 76, VAC_STOP[0], VAC_STOP[1], 80),
    (S8 - 1, VAC_STOP[0], VAC_STOP[1], 80),
    (S8, S8X0['Banana'] - 0.52, 1.62, 0), (END, S8X0['Banana'] - 0.52 + S8DX, 1.62, 0),
]
def vac_xyyaw(f):
    for a, b in zip(VAC_KEYS, VAC_KEYS[1:]):
        if a[0] <= f <= b[0]:
            if b[0] - a[0] <= 1: return a[1:] if f < b[0] else b[1:]
            u = (f - a[0]) / (b[0] - a[0])
            if a[0] == S6: u = 1 - (1 - u) ** 2            # freinage
            return tuple(lerp(p, q, u) for p, q in zip(a[1:], b[1:]))
    return VAC_KEYS[-1][1:]

def vac_spin(f):  # toupie de l'attaque 4
    if S5 + 4 <= f <= S5 + 50: return 720 * smooth((f - S5 - 4) / 46)
    return 0

def vac_scale(f):
    if IMP <= f < S8:
        t = f - IMP
        if t < 3: k = lerp(1, SQUASH * 0.85, t / 3)
        else: k = SQUASH + (SQUASH * 0.85 - SQUASH) * math.exp(-(t - 3) / 3) * math.cos((t - 3) * 0.9)
        w = 1 + (1 - k) * 0.5
        return (w, w, k)
    return (1, 1, 1)

# ---------------------------------------------------------------- cuisson des contrôleurs
for c, ch in CH.items():
    locs = [char_pos(c, f) for f in FR]
    yaws = [math.radians(char_yaw(c, f)) for f in FR]
    bake(ch.ctrl, 'location', FR, locs)
    bake(ch.ctrl, 'rotation_euler', FR, [(0, 0, y) for y in yaws])

vl, vr = [], []
for f in FR:
    x, y, yaw = vac_xyyaw(f)
    sh = 0
    if S3 + 18 <= f <= S3 + 41: sh = 0.004 * math.sin(f * 3.3)   # chocs contre les briques
    vl.append((x + sh, y, 0.0)); vr.append((0, 0, math.radians(yaw + vac_spin(f))))
bake(vac.ctrl, 'location', FR, vl)
bake(vac.ctrl, 'rotation_euler', FR, vr)
bake(vac.ctrl, 'scale', FR, [vac_scale(f) for f in FR])

# ---------------------------------------------------------------- animations (NLA)
def route_sched(c):
    d = F0 + DELAY[c]; out = []
    for i, s in enumerate(ROUTES[c]):
        a, b, k = s['t0'] + d, s['t1'] + d, s['kind']
        if k in ('run', 'final'):
            if c == 'Banana' and i == 12: out.append(('Slide', a, b, 'fit', 1))
            else: out.append(('MaxSpeedSprint', a, b, 'loop', 1.0))
        elif k == 'slide': out.append(('Slide', a, b, 'fit', 1))
        elif k == 'jump': out.append(('Jump', a, b, 'fit', 1))
        elif k == 'djump': out.append(('Jump' if c == 'Banana' else 'DoubleJump', a, b, 'fit', 1))
        elif k == 'swing':
            out.append(('Falling' if c == 'Banana' else 'Grapple', a, b, 'fit' if c != 'Banana' else 'loop', 1))
    return out

EMOTE = {'Duck': ('SixSeven', 1.0), 'Cosmo': ('Gangnam', 1.0), 'Banana': ('Jump', 1.2)}
for c, ch in CH.items():
    d = F0 + DELAY[c]; p = POP[c]; j = JUMP7[c]
    sch = [('Idle', 1, p, 'loop', 1), ('Jump', p, p + 12, 'fit', 1), ('Landing', p + 12, p + 22, 'fit', 1),
           ('Idle', p + 22, 128, 'loop', 1), ('PanickedLookBack', 128, d, 'fit', 1)]
    sch += route_sched(c)
    sch += [('Idle', ROUTE_END[c], S6 + 22, 'loop', 1), ('PanickedLookBack', S6 + 22, S6 + 40, 'fit', 1),
            ('LosingBalance', S6 + 40, S6 + 70, 'loop', 1), ('Idle', S6 + 70, IMP, 'loop', 1),
            ('PanickedLookBack', IMP, j, 'loop', 1), ('Jump', j, j + 12, 'fit', 1), ('Landing', j + 12, j + 18, 'fit', 1)]
    em, spd = EMOTE[c]
    if c == 'Banana': sch.append(('Jump', j + 18, S8, 'loop', 14.4 / 12))
    else: sch.append((em, j + 18, S8, 'loop', spd))
    sch.append(('MaxSpeedSprint', S8, END + 1, 'loop', 0.6))
    build_nla(ch, sch)

vsch = [('Idle', 1, 112, 'loop', 1), ('Walk', 112, 122, 'loop', 1.4), ('Run', 122, S3 + 41, 'loop', 1),
        ('Attack3_DustBlast', S3 + 41, S4, 'fit', 1), ('Run', S4, S4 + 30, 'loop', 1),
        ('Attack2_BrushSweep', S4 + 30, S5, 'fit', 1), ('Attack4_SpinCharge', S5, S6, 'fit', 1),
        ('Run', S6, S6 + 22, 'loop', 1), ('Idle', S6 + 22, S6 + 30, 'loop', 1),
        ('Attack1_Suction', S6 + 30, IMP, 'fit', 1), ('HitReaction', IMP, IMP + 19, 'fit', 1),
        ('Defeated', IMP + 19, IMP + 91, 'fit', 1), ('Defeated', IMP + 91, S8, 'hold_end', 1),
        ('Run', S8, END + 1, 'loop', 0.6)]
build_nla(vac, vsch)

# ---------------------------------------------------------------- matériaux FX
def fx_mat(name, color, emit=0.0, alpha_from_obj=True, emit_color=None):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Base Color'].default_value = (*color, 1)
    bsdf.inputs['Roughness'].default_value = 0.6
    if emit:
        bsdf.inputs['Emission Color'].default_value = (*(emit_color or color), 1)
        bsdf.inputs['Emission Strength'].default_value = emit
    if alpha_from_obj:
        oi = nt.nodes.new('ShaderNodeObjectInfo')
        nt.links.new(oi.outputs['Alpha'], bsdf.inputs['Alpha'])
        try: m.surface_render_method = 'BLENDED'
        except Exception: pass
    return m

M_DUST = fx_mat("FX_Poussiere", (0.93, 0.88, 0.97), emit=0.8, alpha_from_obj=False)
M_RING = fx_mat("FX_Aspiration", (0.55, 0.95, 1.0), emit=3.0)
M_STAR = fx_mat("FX_Etoile", (1.0, 0.78, 0.12), emit=4.0, alpha_from_obj=False)
M_ROPE = fx_mat("FX_Corde", (1.0, 0.82, 0.25), emit=2.0, alpha_from_obj=False)

def mk_ico(name, mat):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3, radius=1.0)
    o = bpy.context.active_object; o.name = name
    bpy.ops.object.shade_smooth()
    o.data.materials.append(mat); link(o, fx_col); return o

HIDDEN = (0, 0, 0)

def bake_fx(o, fn):
    """fn(f) -> (loc, scale, alpha, rot) ou None (caché)."""
    L, S, A, R = [], [], [], []
    for f in FR:
        r = fn(f)
        if r is None: L.append((0, 0, -5)); S.append(HIDDEN); A.append(0.0); R.append((0, 0, 0))
        else:
            L.append(r[0]); S.append(r[1]); A.append(r[2]); R.append(r[3] if len(r) > 3 else (0, 0, 0))
    bake(o, 'location', FR, L); bake(o, 'scale', FR, S); bake(o, 'rotation_euler', FR, R)
    bake(o, 'color', FR, [(1, 1, 1, a) for a in A])

# --- souffle de poussière (attaque 3) : part de l'aspirateur, explose sur le tunnel de dominos
BLAST0, BLAST1 = SLIDE_B0 + 2, SLIDE_B0 + 8
src, dst = Vector((1.24, 0.30, 0.16)), Vector((1.40, 0.38, 0.22))
for i in range(7):
    o = mk_ico(f"FX_Souffle_{i}", M_DUST)
    off = Vector((random.uniform(-.03, .03), random.uniform(-.03, .03), random.uniform(-.02, .03)))
    burst = Vector((random.uniform(-.06, .02), random.uniform(-.12, .05), random.uniform(.02, .14)))
    def fn(f, off=off, burst=burst, i=i):
        if f < BLAST0 or f > BLAST1 + 16: return None
        if f <= BLAST1:
            u = (f - BLAST0) / (BLAST1 - BLAST0)
            return (tuple(src.lerp(dst, u) + off * (0.5 + u)), (0.035 + 0.025 * u,) * 3, 1.0)
        u = (f - BLAST1) / 16
        k = (0.05 + 0.05 * smooth(u * 2)) * (1 - smooth((u - 0.55) / 0.45))
        return (tuple(dst + off + burst * smooth(u)), (k,) * 3, 1.0)
    bake_fx(o, fn)

# --- anneaux d'aspiration (attaque 1)
SUC0, SUC1 = S6 + 38, IMP - 2
CHARS_PT = Vector((5.32, 0.22, 0.84))
def suction_target(f):
    cart = Vector((6.03, 0.50, 1.22))
    return CHARS_PT.lerp(cart, smooth((f - (S6 + 62)) / 14))
def nozzle(f):
    x, y, yaw = vac_xyyaw(f)
    a = math.radians(yaw)
    return Vector((x + 0.19 * math.cos(a), y + 0.19 * math.sin(a), 0.13))
for i in range(5):
    bpy.ops.mesh.primitive_torus_add(major_radius=1.0, minor_radius=0.08, major_segments=32, minor_segments=8)
    o = bpy.context.active_object; o.name = f"FX_Aspiration_{i}"
    o.data.materials.append(M_RING); link(o, fx_col)
    def fn(f, i=i):
        if f < SUC0 or f > SUC1: return None
        u = ((f - SUC0) / 14 + i / 5) % 1.0
        a, b = suction_target(f), nozzle(f)
        p = a.lerp(b, u)
        d = (b - a).normalized()
        rot = d.to_track_quat('Z', 'Y').to_euler()
        k = 0.13 * (1 - 0.7 * u)
        fade = min(1, (f - SUC0) / 6, (SUC1 - f) / 6)
        return (tuple(p), (k, k, k), 0.8 * math.sin(math.pi * u) * fade, tuple(rot))
    bake_fx(o, fn)

# --- nuage d'impact
for i in range(16):
    o = mk_ico(f"FX_Impact_{i}", M_DUST)
    a = i / 16 * 2 * math.pi + random.uniform(-.2, .2)
    v = Vector((math.cos(a), math.sin(a) * 0.8, random.uniform(0.1, 0.5)))
    def fn(f, v=v):
        if f < IMP or f > IMP + 22: return None
        u = (f - IMP) / 22
        p = Vector((VAC_STOP[0], VAC_STOP[1], 0.04)) + v * 0.38 * (1 - (1 - u) ** 3)
        k = (0.025 + 0.03 * smooth(u * 2.5)) * (1 - smooth((u - 0.45) / 0.55))
        return (tuple(p), (k,) * 3, 1.0)
    bake_fx(o, fn)

# --- étoiles KO
import bmesh
def star_mesh(name):
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    pts = []
    for k in range(10):
        r = 1.0 if k % 2 == 0 else 0.45; a = k / 10 * 2 * math.pi + math.pi / 2
        pts.append(bm.verts.new((r * math.cos(a), r * math.sin(a), -0.2)))
    face = bm.faces.new(pts)
    ext = bmesh.ops.extrude_face_region(bm, geom=[face])
    for v in [e for e in ext['geom'] if isinstance(e, bmesh.types.BMVert)]: v.co.z += 0.4
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me); bm.free(); return me
for i in range(3):
    o = bpy.data.objects.new(f"FX_EtoileKO_{i}", star_mesh(f"Star{i}")); fx_col.objects.link(o)
    o.data.materials.append(M_STAR)
    def fn(f, i=i):
        if f < IMP + 10 or f >= S8: return None
        t = (f - IMP - 10) / 24 * 2 * math.pi + i * 2 * math.pi / 3
        grow = min(1, (f - IMP - 10) / 6)
        p = (VAC_STOP[0] + 0.30 * math.cos(t), VAC_STOP[1] + 0.20 * math.sin(t) - 0.05, 0.20 + 0.03 * math.sin(2 * t))
        return (p, (0.022 * grow,) * 3, 1.0, (math.pi / 2, 0, t * 2))
    bake_fx(o, fn)

# ---------------------------------------------------------------- groupes d'objets animés (débris, carton…)
def make_pivot(objs, name, at=None):
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in objs if o.type in ('MESH', 'CURVE') for c in o.bound_box]
    mn = Vector([min(p[i] for p in pts) for i in range(3)]); mx = Vector([max(p[i] for p in pts) for i in range(3)])
    piv = bpy.data.objects.new(name, None); fx_col.objects.link(piv)
    piv.location = at if at is not None else (mn + mx) / 2
    bpy.context.view_layer.update()
    s = set(objs)
    for o in objs:
        if o.parent in s: continue
        mw = o.matrix_world.copy(); o.parent = piv; o.matrix_world = mw
    return piv, mn, mx

G = 9.81 / 24 ** 2
def first_contact(objs, f0, f1, r=0.21):
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in objs if o.type == 'MESH' for c in o.bound_box]
    mn = Vector([min(p[i] for p in pts) for i in range(2)]); mx = Vector([max(p[i] for p in pts) for i in range(2)])
    for f in range(f0, f1):
        x, y, _ = vac_xyyaw(f)
        dx = max(mn.x - x, 0, x - mx.x); dy = max(mn.y - y, 0, y - mx.y)
        if math.hypot(dx, dy) < r: return f - 1
    return f1

def debris(objs, name, f_hit, vel, spin, floor=0.0, ceil=None):
    if f_hit is None: f_hit = first_contact(objs, S3, S5)
    print("impact", name, f_hit)
    piv, mn, mx = make_pivot(objs, name)
    p0 = Vector(piv.location); half = (mx.z - mn.z) / 2
    p, v, r, w = p0.copy(), Vector(vel) / 24, Vector((0, 0, 0)), Vector(spin) / 24
    L, R = [], []
    for f in FR:
        if f > f_hit:
            v.z -= G; p += v; r += w
            if ceil is not None and p.z + half > ceil: p.z = ceil - half; v.z = -abs(v.z) * 0.3
            if p.z - half < floor:
                p.z = floor + half; v.z = abs(v.z) * 0.35; v.x *= 0.6; v.y *= 0.6; w *= 0.5
                if abs(v.z) < 0.004: v.z = 0
        L.append(tuple(p)); R.append(tuple(r))
    bake(piv, 'location', FR, L); bake(piv, 'rotation_euler', FR, R)

# briques : l'aspirateur les pulvérise
debris(objs_prefix('BRIQUE_Deco'), "PIV_BriqueDeco", None, (0.9, -1.4, 1.6), (3, 5, 2))
debris(objs_prefix('BRIQUE_B1'), "PIV_B1", None, (0.6, -1.6, 2.2), (6, -2, 4))
debris(objs_prefix('BRIQUE_B2a') + objs_prefix('BRIQUE_B2b'), "PIV_B2", None, (0.8, -1.5, 2.0), (2, 3, -5))
debris(objs_prefix('BRIQUE_B3'), "PIV_B3", None, (1.0, -1.0, 1.9), (-5, -3, 2))
# sous le lit : la voiture RC et la boîte à chaussures sont éjectées
def vac_front_hits(x_obj, f_from):
    for f in range(f_from, END):
        if vac_xyyaw(f)[0] + 0.20 >= x_obj: return f
    return f_from
debris(objs_prefix('SOUSLIT_VoitureRC'), "PIV_VoitureRC", None, (2.2, 0.5, 0.8), (8, 2, 6), ceil=0.28)
debris(objs_prefix('SOUSLIT_BoiteChaussures'), "PIV_Boite", None, (1.6, 0.4, 0.6), (2, 1, 5), ceil=0.28)

# tour de dominos : tremble sous le souffle
piv, _, _ = make_pivot(objs_prefix('DOMINO_Tour') + objs_prefix('DOMINO_Palier') + objs_prefix('DOMINO_Linteau'),
                       "PIV_Dominos", at=Vector((1.57, 0.38, 0.0)))
bake(piv, 'rotation_euler', FR, [(0, (0.035 * math.exp(-(f - BLAST1) / 8) * math.sin((f - BLAST1) * 1.3)) if f >= BLAST1 else 0, 0) for f in FR])

# cartable : bousculé par la toupie
piv, _, _ = make_pivot(objs_prefix('CARTABLE_'), "PIV_Cartable", at=Vector((4.10, 0.40, 0.0)))
BUMP = S5 + 22
bake(piv, 'rotation_euler', FR, [(0, (0.12 * math.exp(-(f - BUMP) / 7) * math.sin((f - BUMP) * 1.1)) if f >= BUMP else 0,
                                   (0.05 * math.exp(-(f - BUMP) / 7)) if f >= BUMP else 0) for f in FR])

# mobile d'avions : se balance quand on s'y accroche
mob = [o for o in bpy.data.objects if o.name.startswith('MOBILE_') and not o.name.startswith('MOBILE_Crochet')]
piv, _, _ = make_pivot(mob, "PIV_Mobile", at=Vector((4.25, 0.38, 2.58)))
def mobile_ang(f):
    a = 0.0
    for c in CH:
        t = f - SWING[c]
        if t > 0: a += 0.03 * math.exp(-t / 30) * math.sin(t * 0.25)
    return a
bake(piv, 'rotation_euler', FR, [(0, mobile_ang(f), 0) for f in FR])
def ring_pos(f):
    a = mobile_ang(f); d = Vector((PIVOT[0] - 4.25, 0, PIVOT[1] - 2.58))
    d = Matrix.Rotation(a, 3, 'Y') @ d
    return Vector((4.25, 0.38, 2.58)) + d

# carton DONS : aspiré, il bascule et tombe sur l'aspirateur
cart = objs_prefix('CARTON_DONS')
piv, mn, mx = make_pivot(cart, "PIV_Carton")
c0 = Vector(piv.location)
CARTON_DIM = tuple(mx - mn)
c_end = Vector((VAC_STOP[0], VAC_STOP[1], VAC_H * SQUASH + CARTON_DIM[2] / 2))
SL0, SL1, FALL1 = S6 + 66, S6 + 84, IMP
edge = Vector((c0.x, 0.24 + CARTON_DIM[1] / 2 - 0.06, c0.z))
L, R = [], []
for f in FR:
    if f < SL0: p, r = c0.copy(), (0, 0, 0)
    elif f < SL1:
        u = (f - SL0) / (SL1 - SL0)
        p = c0.lerp(edge, u * u); r = (0.03 * math.sin(f * 1.7), 0, 0.04 * math.sin(f * 1.1))
    elif f < FALL1:
        u = (f - SL1) / (FALL1 - SL1)
        p = edge.lerp(c_end, u); p.z = lerp(edge.z, c_end.z, u * u) + 0.10 * math.sin(math.pi * u)
        r = (lerp(0, -math.pi + 0.07, u), 0, lerp(0, 0.35, u))
    else:
        t = f - FALL1
        p = c_end.copy(); p.z += 0.03 * math.exp(-t / 3) * abs(math.sin(t * 0.8))
        r = (-math.pi + 0.07, 0, 0.35)
    L.append(tuple(p)); R.append(r)
bake(piv, 'location', FR, L); bake(piv, 'rotation_euler', FR, R)
print("carton dims", [round(x, 3) for x in CARTON_DIM], "top z", round(c_end.z + CARTON_DIM[2] / 2, 3), "CARTON_TOPZ", round(CARTON_TOPZ, 3))

# ---------------------------------------------------------------- cordes du grappin
for c in CH:
    me = bpy.data.meshes.new("Corde_" + c)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=8, radius1=0.0035, radius2=0.0035, depth=1.0,
                          matrix=Matrix.Translation((0, 0, 0.5)))
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("FX_Corde_" + c, me); fx_col.objects.link(o); me.materials.append(M_ROPE)
    s0 = SWING[c]
    L, R, S = [], [], []
    prev = Euler((0, 0, 0))
    for f in FR:
        if s0 - 1 <= f <= s0 + 18:
            p = Vector(char_pos(c, f)) + Vector((0.02, 0, HAND))
            tgt = ring_pos(f)
            d = tgt - p
            k = min(1.0, (f - s0 + 2) / 3)
            e = d.to_track_quat('Z', 'Y').to_euler('XYZ', prev); prev = e
            L.append(tuple(p)); R.append(tuple(e)); S.append((1, 1, d.length * k))
        else:
            L.append((0, 0, -5)); R.append(tuple(prev)); S.append(HIDDEN)
    bake(o, 'location', FR, L); bake(o, 'rotation_euler', FR, R); bake(o, 'scale', FR, S)

# ---------------------------------------------------------------- lumières
eye = bpy.data.lights.new("VAC_Yeux", 'POINT'); eye.color = (1.0, 0.15, 0.2); eye.shadow_soft_size = 0.02
eo = bpy.data.objects.new("VAC_Yeux", eye); root_col.objects.link(eo)
eo.parent = vac.ctrl; eo.location = (0.26, 0, 0.17)
bake(eye, 'energy', FR, [0.0 if f < 100 else (1.6 if f < S8 else 0.8) * (1 if f > 104 or f % 2 else 0.2) for f in FR], id_type='LIGHT')

rim = bpy.data.lights.new("VAC_Contour", 'POINT'); rim.color = (0.55, 0.8, 1.0); rim.energy = 1.2; rim.shadow_soft_size = 0.1
ro = bpy.data.objects.new("VAC_Contour", rim); root_col.objects.link(ro); ro.parent = vac.ctrl; ro.location = (-0.30, 0.10, 0.40)

# ---------------------------------------------------------------- caméra unique, plans cuits image par image
cam_d = bpy.data.cameras.new("CAM_TRAILER"); cam_d.sensor_width = 36; cam_d.clip_start = 0.01; cam_d.clip_end = 60
cam_d.dof.use_dof = True; cam_d.dof.aperture_fstop = 4.0
cam = bpy.data.objects.new("CAM_TRAILER", cam_d); root_col.objects.link(cam)
sc.camera = cam
fill = bpy.data.lights.new("TRAILER_Fill", 'AREA'); fill.size = 0.6; fill.energy = 6; fill.color = (1.0, 0.86, 0.92)
fo = bpy.data.objects.new("TRAILER_Fill", fill); root_col.objects.link(fo)
fo.parent = cam; fo.location = (0.25, 0.25, 0.05)

def P(c, f): return Vector(char_pos(c, f))
class Smooth:
    def __init__(self): self.v = None
    def __call__(self, x, k=0.15):
        self.v = x if self.v is None else self.v + (x - self.v) * k; return self.v
sm = Smooth()

def hand(f, amp=0.006, k=1.0):
    """caméra à l'épaule"""
    return Vector((amp * math.sin(f * 0.37 * k) + amp * 0.5 * math.sin(f * 1.13 * k),
                   amp * 0.6 * math.sin(f * 0.53 * k + 1.0),
                   amp * math.sin(f * 0.71 * k + 2.0) + amp * 0.4 * math.sin(f * 1.7 * k)))

SHOT_ID = [None]
def shot(f):
    """-> (position, cible, focale, mise au point, roulis en degrés)"""
    def fresh(i):
        if SHOT_ID[0] != i: SHOT_ID[0] = i; sm.v = None
    if f < 51:                                   # 1a. le bac, travelling avant
        u = smooth((f - 1) / 50)
        pos = Vector((0.36, lerp(-0.56, -0.42, u), lerp(0.47, 0.45, u))); tgt = Vector((0.36, 0.22, 0.36))
        return pos, tgt, 30, (Vector((0.36, 0.22, 0.38)) - pos).length, lerp(0, -2, u)
    if f < 85:                                   # 1b. contre-plongée héroïque
        u = smooth((f - 51) / 34)
        pos = Vector((lerp(0.06, 0.16, u), lerp(-0.30, -0.34, u), 0.17)); tgt = Vector((0.36, 0.22, 0.42))
        return pos, tgt, 24, (Vector((0.36, 0.22, 0.38)) - pos).length, lerp(4, 1, u)
    vx, vy, vyaw = vac_xyyaw(f)
    if f < 100 or 117 <= f < 140:                # 2a. contrechamp par-dessus l'épaule
        u = smooth((f - 85) / 55)
        pos = Vector((0.44, 0.62, lerp(0.64, 0.60, u))); tgt = Vector((vx, vy, 0.12))
        return pos, tgt, lerp(34, 40, u), (tgt - pos).length, 0
    if f < 117:                                  # 2c. très gros plan : les yeux s'allument
        u = smooth((f - 100) / 17); a = math.radians(vyaw)
        d = Vector((math.cos(a), math.sin(a), 0))
        c = Vector((vx, vy, 0.0))
        pos = c + d * lerp(0.62, 0.52, u) + Vector((0.04, 0, lerp(0.34, 0.31, u)))
        tgt = c + d * 0.12 + Vector((0, 0, 0.16))
        return pos, tgt, 45, (tgt - pos).length, lerp(-5, -8, u)
    if f < S3:                                   # 2b. gros plan panique
        u = smooth((f - 140) / (S3 - 140))
        pos = Vector((0.36, lerp(-0.30, -0.34, u), 0.39)) + hand(f, 0.004, 2); tgt = Vector((0.36, 0.22, 0.38))
        return pos, tgt, 32, 0.6, 0
    if f < S3 + 27:                              # 3a. de face : ils foncent vers la caméra
        fresh('3a'); d = P('Duck', f)
        pos = Vector((1.48, -0.30, 0.26)) + hand(f); tgt = Vector((sm(d.x, 0.25) - 0.05, 0.38, 0.30))
        return pos, tgt, 22, (Vector((d.x, 0.38, 0.2)) - pos).length, -3
    if f < S4:                                   # 3b. profil, cadre incliné : glissade
        fresh('3b')
        x = sm((P('Duck', f).x + P('Banana', f).x) / 2 + 0.05, 0.2)
        pos = Vector((x, -0.85, 0.30)) + hand(f); tgt = Vector((x, 0.38, 0.18))
        return pos, tgt, 28, 1.18, -5
    if f < S4 + 29:                              # 4a. sous le lit, de profil
        fresh('4a')
        x = sm((P('Duck', f).x + P('Banana', f).x) / 2 - 0.05, 0.2)
        pos = Vector((x, -0.14, 0.085)) + hand(f, 0.004); tgt = Vector((x, 0.38, 0.12))
        return pos, tgt, 22, 0.52, 3
    if f < S5:                                   # 4b. contrechamp : ils arrivent sur nous, le balai derrière
        fresh('4b'); b = P('Banana', f)
        x = sm(b.x, 0.3)
        pos = Vector((min(x + 0.50, 3.92), 0.04, 0.07)) + hand(f, 0.004); tgt = Vector((x - 0.10, 0.42, 0.12))
        return pos, tgt, 24, (Vector((x, 0.42, 0.1)) - pos).length, -4
    if f < S5 + 27:                              # 5a. contre-plongée sous le mobile
        u = smooth((f - S5) / 27)
        pos = Vector((lerp(3.90, 3.96, u), -0.06, 0.07)); tgt = Vector((lerp(4.28, 4.42, u), 0.38, 0.95))
        return pos, tgt, 20, 1.05, lerp(-6, 2, u)
    if f < S6:                                   # 5b. large : arrivée sur le bureau
        u = smooth((f - S5 - 27) / (S6 - S5 - 27))
        pos = Vector((lerp(4.50, 4.70, u), -0.95, 0.74)); tgt = Vector((lerp(4.60, 4.95, u), 0.38, 0.80))
        return pos, tgt, 26, 1.33, 0
    if S6 + 22 <= f < S6 + 40:                   # 6e. au ras du sol : l'aspirateur se tourne
        u = smooth((f - S6 - 22) / 18)
        pos = Vector((lerp(5.30, 5.26, u), lerp(-0.36, -0.30, u), 0.06)); tgt = Vector((5.85, -0.22, 0.17))
        return pos, tgt, lerp(26, 30, u), (tgt - pos).length, 6
    if S6 + 40 <= f < S6 + 64:                   # 6c. insert : les jouets aspirés
        u = smooth((f - S6 - 40) / 24)
        pos = Vector((5.32, lerp(-0.26, -0.20, u), 0.88)) + hand(f, 0.003, 2.5); tgt = Vector((5.32, 0.25, 0.84))
        return pos, tgt, 30, 0.40, -4
    if f < IMP:                                  # 6. large au pied de la commode
        u = smooth((f - S6) / (IMP - S6))
        pos = Vector((lerp(5.52, 5.62, u), lerp(-1.32, -1.18, u), 0.45)); tgt = Vector((5.76, 0.10, 0.66))
        return pos, tgt, 18, 1.25, 0
    if f < S7:                                   # 6b. impact
        t = f - IMP; amp = 0.018 * math.exp(-t / 5)
        pos = Vector((5.58 + amp * math.sin(t * 7.1), -0.98, 0.22 + amp * math.cos(t * 5.3)))
        tgt = Vector((5.85, -0.18, 0.28 + amp * math.sin(t * 4.0)))
        return pos, tgt, 22, (Vector((5.85, -0.22, 0.2)) - pos).length, 3 * math.exp(-t / 6) * math.sin(t * 2)
    if f < S8:                                   # 7. emotes : la caméra tourne autour du carton
        u = smooth((f - S7) / (S8 - S7))
        a = math.radians(lerp(-112, -68, u)); c = Vector((5.85, -0.22, 0.0))
        pos = c + Vector((0.64 * math.cos(a), 0.64 * math.sin(a), lerp(0.70, 0.62, u))); tgt = Vector((5.85, -0.22, 0.53))
        return pos, tgt, 30, (Vector((5.85, -0.22, 0.54)) - pos).length, lerp(-3, 3, u)
    u = smooth((f - S8) / (END - S8))            # 8. écran de fin : le couloir
    x = P('Banana', f).x - 0.08
    pos = Vector((x - lerp(0.10, 0.0, u), lerp(0.96, 1.02, u), lerp(0.16, 0.13, u))); tgt = Vector((x, 1.62, 0.30))
    return pos, tgt, lerp(17, 19, u), 0.62, lerp(-3, 0, u)

CL, CR, LENS, FOC = [], [], [], []
prev = Euler((0, 0, 0))
for f in FR:
    pos, tgt, lens, foc, roll = shot(f)
    q = (tgt - pos).to_track_quat('-Z', 'Y') @ Quaternion((0, 0, 1), math.radians(roll))
    e = q.to_euler('XYZ', prev); prev = e
    CL.append(tuple(pos)); CR.append(tuple(e)); LENS.append(lens); FOC.append(foc)
bake(cam, 'location', FR, CL); bake(cam, 'rotation_euler', FR, CR)
bake(cam_d, 'lens', FR, LENS, id_type='CAMERA'); bake(cam_d, 'dof.focus_distance', FR, FOC, id_type='CAMERA')

# ---------------------------------------------------------------- rendu
sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = 1920, 1080, 100
sc.render.image_settings.file_format = 'PNG'
try: sc.eevee.taa_render_samples = 24
except Exception: pass
sc["trailer_shots"] = dict(S3=S3, S4=S4, S5=S5, S6=S6, IMP=IMP, S7=S7, S8=S8)

out = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.path.join(BL, "trailer", "OUT_trailer.blend")
bpy.ops.wm.save_as_mainfile(filepath=out, relative_remap=False)
print("SAVED", out)
