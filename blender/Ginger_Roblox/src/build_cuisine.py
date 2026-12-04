"""Apparition de Ginger adaptee a la cuisine de la map OUT! (derniereversionrafael.blend).
Ginger et le pot (de ginger.blend) sont poses dans la cuisine, la sortie du pot est cherchee pour ne rien traverser
(pot, plan de travail, boite a pain, bocaux, etageres, mur, frigo, gamelles), puis Spawn et PotSpawn sont recalcules.
Resultat : un petit .blend (collections GINGER_CUISINE et WHEY_POT_CUISINE) a ajouter dans la map.

blender -b --factory-startup --python build_cuisine.py -- <map.blend> <ginger.blend> <sortie.blend> [fit]
"""
import bpy, sys, os, math, json, random
from mathutils import Vector, Matrix, Euler
from mathutils.bvhtree import BVHTree
sys.path.insert(0, os.path.dirname(__file__))
import ginger_lib as G, whey_pot as WP

argv = sys.argv[sys.argv.index('--') + 1:]
MAP, GB, OUT = argv[:3]
FIT = 'fit' in argv[3:]
PARAMS = os.path.join(os.path.dirname(__file__), 'cuisine_exit.json')

# placement dans la cuisine (metres, repere de la map)
SC = 0.12                                   # meme echelle pour Ginger et le pot (il doit tenir dedans) : ~23 cm de haut
G_LOC, G_YAW = Vector((39.60, 1.99, -1.70)), 90.0      # sur le plan de travail, a gauche du pot, tourne vers -X
P_LOC, P_YAW = Vector((40.62, 2.06, -1.70)), 180.0     # sur le plan de travail, avance pour ne pas etre sous l'etagere

bpy.ops.wm.open_mainfile(filepath=MAP)
sc = bpy.context.scene
with bpy.data.libraries.load(GB, link=False) as (src, dst):
    dst.collections = ['GINGER', 'WHEY_POT']
gcoll, pcoll = dst.collections
for c in (gcoll, pcoll):
    sc.collection.children.link(c)
gcoll.name, pcoll.name = 'GINGER_CUISINE', 'WHEY_POT_CUISINE'
rig = next(o for o in gcoll.objects if o.type == 'ARMATURE')
prig = next(o for o in pcoll.objects if o.type == 'ARMATURE')
rig.location, rig.rotation_euler, rig.scale = G_LOC, (0, 0, math.radians(G_YAW)), (SC, SC, SC)
prig.location, prig.rotation_euler, prig.scale = P_LOC, (0, 0, math.radians(P_YAW)), (SC, SC, SC)
bpy.context.view_layer.update()
REL = rig.matrix_world.inverted() @ prig.matrix_world
ground = (prig.matrix_world.inverted() @ rig.matrix_world.translation).z
G.configure_pot(REL, ground)
print('POT REL', [round(v, 2) for v in REL.to_translation()], 'sol des flocons', round(ground, 2))

# --- quand Ginger est sorti, le pot tombe du plan de travail et roule vers l'avant de la piece (hors du parcours)
PI = prig.matrix_world.inverted()
edge = (PI @ Vector((P_LOC.x, 1.89, P_LOC.z))).y           # bord avant du plan de travail
front = (PI @ Vector((P_LOC.x, 1.95, P_LOC.z))).y          # facade des placards
WP.FALL = dict(t0=G.OUT + 0.45, edge=edge, ground=ground, land_y=front + WP.R_OUT * WP.S + 1.3, roll=6.5, yaw=90)
WP.LID_LAND = Vector((0.0, 4.6, (PI @ Vector((P_LOC.x, 1.6, -2.6))).z / WP.S))   # le couvercle part droit devant et tombe par terre
print('CHUTE', {k: round(v, 2) for k, v in WP.FALL.items()})

# --- pot : animation recalculee (meme mouvement, le couvercle retombe sur le plan de travail)
pact = WP.bake_pot(prig); pact.name = 'PotSpawn_Cuisine'

# --- obstacles de la cuisine (monde)
mine = set(gcoll.objects) | set(pcoll.objects)
LO, HI = Vector((38.9, 1.80, -1.75)), Vector((41.7, 2.56, -0.30))
verts, faces = [], []
dg = bpy.context.evaluated_depsgraph_get()
names = []; face_obj = []
for o in bpy.data.objects:
    if o.type != 'MESH' or o in mine or o.name.startswith(('N3_Ginger', 'N3_PotWhey')) or not o.visible_get():
        continue
    bb = [o.matrix_world @ Vector(c) for c in o.bound_box]
    mn = Vector([min(v[i] for v in bb) for i in range(3)]); mx = Vector([max(v[i] for v in bb) for i in range(3)])
    if mx.x < LO.x or mn.x > HI.x or mx.y < LO.y or mn.y > HI.y or mx.z < LO.z or mn.z > HI.z:
        continue
    e = o.evaluated_get(dg); me = e.to_mesh(); M = e.matrix_world; k = len(verts)
    verts += [M @ v.co for v in me.vertices]; faces += [[k + i for i in p.vertices] for p in me.polygons]
    face_obj += [o.name] * len(me.polygons)
    e.to_mesh_clear(); names.append(o.name)
BVH = BVHTree.FromPolygons(verts, faces)
print('OBSTACLES', len(names))

gm = [o for o in gcoll.objects if o.type == 'MESH' and o.name.split('.')[0] != 'Powder' and not o.name.endswith('_Outline')]
pbB = prig.pose.bones['PotBody']
RI, RO, ZR = WP.R_IN * WP.S, WP.R_OUT * WP.S, WP.Z_RIM * WP.S

def collisions(t0, t1, step=2, sub=5, detail=False):
    tot = 0.0; where = {}
    for f in range(int(round(t0 * 60)), int(round(t1 * 60)) + 1, step):
        t = f / 60
        sc.frame_set(f)                                  # pot
        G.apply_pose(rig, G.a_spawn(t)); bpy.context.view_layer.update()
        dgx = bpy.context.evaluated_depsgraph_get()
        Mi = (prig.matrix_world @ pbB.matrix @ pbB.bone.matrix_local.inverted()).inverted()
        for o in gm:
            e = o.evaluated_get(dgx); me = e.to_mesh(); M = e.matrix_world
            for i in range(0, len(me.vertices), sub):
                w = M @ me.vertices[i].co
                if w.z < G_LOC.z + 0.012:                # le plan de travail sous Ginger : contact des pattes normal
                    continue
                loc, nrm, idx, d = BVH.find_nearest(w, 0.06)
                pen = 0.0
                if loc is not None and (d < 0.004 or (w - loc).dot(nrm) < 0):
                    pen = 0.004 + (d if (w - loc).dot(nrm) < 0 else 0.0)
                pw = Mi @ w; r = math.hypot(pw.x, pw.y)     # paroi du pot (unites du pot)
                if t < WP.FALL['t0'] and pw.z < ZR + 0.03 and RI - 0.02 < r < RO + 0.05:
                    pen += 0.002 + min(r - (RI - 0.02), RO + 0.05 - r) * SC
                if pen:
                    tot += pen
                    if detail:
                        what = face_obj[idx] if (loc is not None and pen >= 0.004 and idx is not None) else 'paroi du pot'
                        where.setdefault(f, set()).add(o.name.split('.')[0] + '>' + what)
            e.to_mesh_clear()
    return (tot, where) if detail else tot

T0, T1 = G.OUT - 0.02, G.SP_LAND + 1.6          # sortie, vol, reception, secousse
if os.path.exists(PARAMS):
    G.EXIT.update(json.load(open(PARAMS)))
if FIT:
    space = dict(rt=(0.22, 0.36), yr=(-0.6, 0.4), top=(2.0, 5.0), zp=(1.0, 3.5), px=(30, 85), tr=(-40, 20),
                 yp=(1.0, 3.0), arc=(0.2, 2.5), xs=(0.0, 0.8))
    best = (collisions(T0, T1), dict(G.EXIT)); print('BASE', round(best[0], 4), flush=True)
    rnd = random.Random(5)
    for it in range(90):
        cand = dict(best[1])
        for k in rnd.sample(list(space), 3):
            lo, hi = space[k]; cand[k] = min(hi, max(lo, cand[k] + rnd.gauss(0, (hi - lo) * 0.3)))
        G.EXIT.update(cand); s = collisions(T0, T1)
        if s < best[0]:
            best = (s, dict(cand)); print('BEST', it, round(s, 4), {k: round(v, 3) for k, v in cand.items()}, flush=True)
        if best[0] == 0: break
    G.EXIT.update(best[1])
    json.dump({k: round(v, 4) for k, v in best[1].items()}, open(PARAMS, 'w'), indent=1)

def lid_ginger():
    """distance mini entre le couvercle (et le pot qui tombe) et Ginger."""
    pm = [o for o in pcoll.objects if o.type == 'MESH' and o.name.split('.')[0] in ('PotBody', 'PotLid')]
    best = (9, 0, '')
    for f in range(int(G.OUT * 60), int(WP.POT_LEN * 60), 2):
        sc.frame_set(f); G.apply_pose(rig, G.a_spawn(f / 60)); bpy.context.view_layer.update()
        dgx = bpy.context.evaluated_depsgraph_get(); vs, fs = [], []
        for o in gm:
            e = o.evaluated_get(dgx); me = e.to_mesh(); M = e.matrix_world; k = len(vs)
            vs += [M @ v.co for v in me.vertices]; fs += [[k + i for i in p.vertices] for p in me.polygons]; e.to_mesh_clear()
        gb = BVHTree.FromPolygons(vs, fs)
        for o in pm:
            e = o.evaluated_get(dgx); me = e.to_mesh(); M = e.matrix_world
            for i in range(0, len(me.vertices), 3):
                r = gb.find_nearest(M @ me.vertices[i].co, 0.5)
                if r[0] is not None and r[3] < best[0]: best = (r[3], f / 60, o.name.split('.')[0])
            e.to_mesh_clear()
    print('LID/POT-GINGER distance mini %.3f m a t=%.2f (%s)' % best)

def pot_check():
    """le pot et le couvercle ne doivent rien traverser (contact avec le plan de travail ou le sol tolere)."""
    pm = [o for o in pcoll.objects if o.type == 'MESH' and o.name.split('.')[0] in ('PotBody', 'PotLid')]
    worst = {}
    for f in range(0, int(WP.POT_LEN * 60) + 1, 2):
        sc.frame_set(f); dgx = bpy.context.evaluated_depsgraph_get()
        for o in pm:
            e = o.evaluated_get(dgx); me = e.to_mesh(); M = e.matrix_world
            for i in range(0, len(me.vertices), 3):
                w = M @ me.vertices[i].co
                if w.z < -2.6 - 0.01: worst.setdefault('sous le sol', []).append(round(f / 60, 2)); continue
                loc, nrm, idx, d = BVH.find_nearest(w, 0.08)
                if loc is not None and (w - loc).dot(nrm) < 0 and d > 0.012:
                    worst.setdefault(o.name.split('.')[0] + '>' + face_obj[idx], []).append((round(f / 60, 2), round(d, 3)))
            e.to_mesh_clear()
    for k, v in worst.items(): print('POT', k, len(v), v[:6], max((x[1] for x in v if isinstance(x, tuple)), default=0))
    if not worst: print('POT aucun obstacle traverse')

pot_check()
lid_ginger()
tot, where = collisions(G.OUT - 0.1, WP.POT_LEN, step=1, sub=2, detail=True)
print('VERIF', round(tot, 4)); [print('  ', round(f / 60, 2), sorted(v)) for f, v in list(where.items())[:20]]

# --- bake : Spawn_Cuisine (Ginger), flocons dans PotSpawn_Cuisine
act = bpy.data.actions.new('Spawn_Cuisine'); act.use_fake_user = True; act.use_frame_range = True
rig.animation_data_create(); rig.animation_data.action = act
n = int(round(G.SPAWN_LEN * G.FPS)); prev = {}
for f in range(n + 1):
    P = G.a_spawn(min(f / G.FPS, G.SPAWN_LEN)); G.apply_pose(rig, P)
    pen = G.paw_penetration(rig)
    if pen > 0.0:
        P.cog[2] += pen; G.apply_pose(rig, P)
    G.key_all(rig, f, prev)
act.frame_range = (0, n)
prig.animation_data.action = pact
flakes, inside, nf = WP.flake_paths(prig, rig, act)
WP.key_flakes(prig, flakes, inside, nf)
pact.use_fake_user = True
rig.animation_data.action = act; prig.animation_data.action = pact
for o in list(gcoll.objects) + list(pcoll.objects):
    if o.name.split('.')[0] in ('Powder', 'PowderFlakes') or o in (rig, prig):
        pass
bpy.data.libraries.write(OUT, {gcoll, pcoll, act, pact}, fake_user=True, compress=True)
print('CUISINE OK', OUT)
