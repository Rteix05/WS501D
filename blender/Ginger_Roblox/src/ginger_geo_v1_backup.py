"""GINGER - geometrie, squelette, skinning, contour, materiaux.
Repere Blender : Z haut, le chat regarde +Y (=> -Z en glTF / Roblox), gauche du chat = -X.
1 unite Blender = 1 stud Roblox. Sol a Z = 0. Epaule ~1,5 stud, longueur ~2,8 studs (hors queue).
"""
import bpy, bmesh, math
from mathutils import Vector, Matrix, Euler, Quaternion
from mathutils.bvhtree import BVHTree

FPS = 60

def hexc(h):
    h = h.lstrip('#')
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)) + (1.0,)

# valeurs sRGB brutes (stockees telles quelles dans COLOR_0, sans conversion lineaire)
C = dict(fur=hexc('D98232'), belly=hexc('F2C18A'), muzzle=hexc('F5D6AE'),
         stripe=hexc('A95324'), eye=hexc('76A85A'), ear=hexc('D98B86'),
         nose=hexc('E98F91'), black=hexc('000000'))

SIDES = {'L': -1, 'R': 1}

# ------------------------------------------------------------------ points du squelette
HEAD_C = Vector((0, 1.02, 1.40))
TAIL_PTS = [Vector(p) for p in [(0, -0.92, 1.08), (0, -1.32, 1.20), (0, -1.60, 1.50),
                                (0, -1.70, 1.88), (0, -1.60, 2.16)]]

def leg_points(side, end):
    s = SIDES[side]
    if end == 'F':
        return dict(top=Vector((0.55 * s, 0.44, 1.12)), mid=Vector((0.66 * s, 0.40, 0.62)),
                    low=Vector((0.63 * s, 0.50, 0.14)), toe=Vector((0.63 * s, 0.76, 0.05)))
    return dict(top=Vector((0.38 * s, -0.60, 0.92)), mid=Vector((0.52 * s, -0.36, 0.52)),
                low=Vector((0.52 * s, -0.80, 0.21)), toe=Vector((0.52 * s, -0.54, 0.05)))

BONES = {   # nom: (tete, queue, parent)
    'Root': ((0, 0, 0), (0, 0.5, 0), None),
    'COG': ((0, -0.12, 1.00), (0, -0.12, 1.25), 'Root'),
    'Pelvis': ((0, -0.12, 1.00), (0, -0.80, 0.95), 'COG'),
    'Spine_01': ((0, -0.12, 1.00), (0, 0.30, 1.05), 'COG'),
    'Spine_02': ((0, 0.30, 1.05), (0, 0.72, 1.12), 'Spine_01'),
    'Neck': ((0, 0.60, 1.18), (0, 0.80, 1.30), 'Spine_02'),
    'Head': ((0, 0.80, 1.30), (0, 0.80, 1.72), 'Neck'),
    'Jaw': ((0, 1.12, 1.26), (0, 1.50, 1.20), 'Head'),
}

# ------------------------------------------------------------------ outils
def smooth01(x):
    x = max(0.0, min(1.0, x))
    return x * x * (3 - 2 * x)

def interp(keys, t):
    if t <= keys[0][0]:
        return keys[0][1]
    for (t0, v0), (t1, v1) in zip(keys, keys[1:]):
        if t <= t1:
            return v0 + (v1 - v0) * smooth01((t - t0) / (t1 - t0))
    return keys[-1][1]

def frac(x):
    return x - math.floor(x)

def frame_from_axis(a, twist=0.0):
    a = a.normalized()
    ref = Vector((0, 0, 1)) if abs(a.z) < 0.9 else Vector((0, 1, 0))
    u = a.cross(ref).normalized()
    w = u.cross(a).normalized()
    if twist:
        q = Quaternion(a, twist); u, w = q @ u, q @ w
    return u, w

class Loft:
    """Volume lisse et ferme le long de p0->p1, avec parametres (t, angle) par face :
    les rayures suivent les anneaux / colonnes du maillage, donc bords nets."""
    def __init__(self, p0, p1, prof, nu=28, nv=20, power=2.4, twist=0.0, post=None, phase=0.0):
        p0, p1 = Vector(p0), Vector(p1)
        a = p1 - p0
        u, w = frame_from_axis(a, twist)
        self.u, self.w, self.axis = u, w, a
        bm = bmesh.new(); rows = []; ts = []
        for j in range(1, nv):
            v = -1 + 2 * j / nv
            v = math.copysign(abs(v) ** 0.85, v)
            t = (v + 1) / 2; ts.append(t)
            rad = (1 - abs(v) ** power) ** (1 / power)
            rx, rz, dz = prof(t)
            c = p0 + a * t + w * dz
            ring = []
            for i in range(nu):
                ang = 2 * math.pi * (i + phase) / nu
                co = c + u * (math.cos(ang) * rx * rad) + w * (math.sin(ang) * rz * rad)
                if post: co = post(co, t, ang)
                ring.append(bm.verts.new(co))
            rows.append(ring)
        cap0 = bm.verts.new(p0 + w * prof(0.0)[2]); cap1 = bm.verts.new(p1 + w * prof(1.0)[2])
        meta = []
        for j, (r0, r1) in enumerate(zip(rows, rows[1:])):
            for i in range(nu):
                bm.faces.new((r0[i], r0[(i + 1) % nu], r1[(i + 1) % nu], r1[i]))
                meta.append(((ts[j] + ts[j + 1]) / 2, 2 * math.pi * (i + 0.5 + phase) / nu))
        for i in range(nu):
            bm.faces.new((cap0, rows[0][(i + 1) % nu], rows[0][i])); meta.append((0.0, 2 * math.pi * (i + 0.5) / nu))
        for i in range(nu):
            bm.faces.new((cap1, rows[-1][i], rows[-1][(i + 1) % nu])); meta.append((1.0, 2 * math.pi * (i + 0.5) / nu))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        self.bm, self.meta = bm, meta

def to_obj(bm, name, coll):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    ob = bpy.data.objects.new(name, me); coll.objects.link(ob)
    return ob

def paint(ob, fn, meta=None):
    """Une couleur unie par face. fn(centre, normale, t, angle_deg)."""
    me = ob.data
    attr = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER')
    for p in me.polygons:
        t, ang = meta[p.index] if meta else (0.0, 0.0)
        col = fn(p.center.copy(), p.normal.copy(), t, math.degrees(ang) % 360)
        for li in p.loop_indices:
            attr.data[li].color = col
    me.color_attributes.active_color = attr
    me.attributes.active_color = attr

def flat(col):
    return lambda c, n, t, a: col

def bvh_of(ob):
    bm = bmesh.new(); bm.from_mesh(ob.data)
    t = BVHTree.FromBMesh(bm); bm.free(); return t

def angdist(a, b):
    return abs((a - b + 180) % 360 - 180)

# ------------------------------------------------------------------ pieces
def build_meshes(coll):
    O = {}
    # ---------- Body : torse massif, grosse bosse d'epaules, croupe ronde
    def body_prof(t):
        rx = interp([(0, 0.44), (0.2, 0.52), (0.5, 0.50), (0.78, 0.62), (1, 0.52)], t)
        rz = interp([(0, 0.31), (0.2, 0.36), (0.5, 0.40), (0.78, 0.51), (1, 0.45)], t)
        dz = interp([(0, -0.09), (0.2, -0.06), (0.5, -0.01), (0.78, 0.04), (1, 0.01)], t)
        return rx, rz, dz
    L = Loft((0, -1.02, 0.90), (0, 0.80, 1.04), body_prof, nu=32, nv=34, power=2.2)
    O['Body'] = ob = to_obj(L.bm, 'Body', coll)
    # rayures transversales (anneaux) sur le dos et les flancs ; longueur variable
    STR = [(0.10, 0.045, 15), (0.22, 0.05, -5), (0.35, 0.05, -10), (0.47, 0.045, 5),
           (0.58, 0.05, -25), (0.69, 0.055, -35), (0.80, 0.045, 0)]
    def body_col(c, n, t, a):
        el = math.degrees(math.asin(max(-1, min(1, math.sin(math.radians(a))))))  # elevation (90 = dos)
        for tc, hw, lim in STR:
            if abs(t - tc) < hw and el > lim:
                return C['stripe']
        if el > 78 and t < 0.86 and abs(frac(t * 9) - 0.5) < 0.22:   # ligne du dos en chevrons
            return C['stripe']
        return C['fur']
    paint(ob, body_col, L.meta)

    # ---------- Belly : creme, poitrail + dessous du ventre
    def belly_prof(t):
        rx = interp([(0, 0.30), (0.6, 0.40), (0.85, 0.52), (1, 0.46)], t)
        rz = interp([(0, 0.26), (0.6, 0.30), (0.85, 0.46), (1, 0.42)], t)
        dz = interp([(0, -0.10), (0.6, -0.11), (0.9, -0.05), (1, -0.03)], t)
        return rx, rz, dz
    L = Loft((0, -0.55, 0.86), (0, 0.92, 1.00), belly_prof, nu=24, nv=18)
    O['Belly'] = ob = to_obj(L.bm, 'Belly', coll); paint(ob, flat(C['belly']), L.meta)

    # ---------- Head : large, joues en touffes
    def head_prof(t):
        rx = interp([(0, 0.46), (0.35, 0.63), (0.65, 0.66), (1, 0.42)], t)
        rz = interp([(0, 0.42), (0.4, 0.49), (0.75, 0.44), (1, 0.31)], t)
        dz = interp([(0, 0.02), (0.5, 0.02), (1, -0.05)], t)
        return rx, rz, dz
    def head_post(co, t, ang):
        side = math.cos(ang)
        if abs(side) > 0.55 and math.sin(ang) < 0.15:
            k = (abs(side) - 0.55) / 0.45 * smooth01((t - 0.3) / 0.25) * (1 - smooth01((t - 0.8) / 0.2))
            spike = 0.5 + 0.5 * math.cos(ang * 9)          # touffes en dents de scie
            co = co + Vector((math.copysign(0.09 * k * (0.5 + 0.5 * spike), side), 0, -0.04 * k))
        return co
    L = Loft(HEAD_C + Vector((0, -0.46, 0)), HEAD_C + Vector((0, 0.46, 0)), head_prof,
             nu=36, nv=24, power=2.2, post=head_post, phase=-0.5)
    O['Head'] = ob = to_obj(L.bm, 'Head', coll)
    def head_col(c, n, t, a):
        # front : "M" du tabby = 5 bandes front->arriere (colonnes autour de 90 deg)
        if 0.40 < t < 0.92:
            for ca, w, t0 in ((90, 3, 0.46), (70, 3, 0.55), (110, 3, 0.55), (50, 3, 0.66), (130, 3, 0.66)):
                if angdist(a, ca) < w and t > t0:
                    return C['stripe']
        # arriere du crane : bandes transversales
        if t < 0.30 and 40 < a < 140 and frac(t * 8) < 0.4:
            return C['stripe']
        # joues : 3 traits horizontaux de chaque cote
        if 0.45 < t < 0.85:
            for ca in (0, 340, 180, 200):
                if angdist(a, ca) < 3:
                    return C['stripe']
        return C['fur']
    paint(ob, head_col, L.meta)
    hb = bvh_of(ob)

    # ---------- Muzzle : joues creme + menton
    mz0, mz1 = Vector((0, 1.24, 1.25)), Vector((0, 1.56, 1.27))
    def muz_prof(t):
        return interp([(0, 0.20), (0.5, 0.25), (1, 0.16)], t), interp([(0, 0.13), (0.5, 0.14), (1, 0.10)], t), 0.0
    def muz_post(co, t, ang):
        if math.sin(ang) > -0.2:
            co = co + Vector((0, 0, 0.03 * abs(math.cos(ang)) ** 2))
        return co
    L = Loft(mz0, mz1, muz_prof, nu=24, nv=14, post=muz_post)
    O['Muzzle'] = ob = to_obj(L.bm, 'Muzzle', coll); paint(ob, flat(C['muzzle']), L.meta)
    mb = bvh_of(ob)

    # ---------- Nose : petit triangle rose arrondi
    loc, nor, *_ = mb.ray_cast(Vector((0, 3, 1.37)), Vector((0, -1, 0)))
    if loc is None: loc = Vector((0, 1.55, 1.37))
    L = Loft(loc - Vector((0, 0.03, -0.012)), loc + Vector((0, 0.05, 0.0)),
             lambda t: (interp([(0, 0.08), (1, 0.04)], t), interp([(0, 0.05), (1, 0.03)], t), 0.0),
             nu=16, nv=10, post=lambda co, t, ang: co + Vector((0, 0, 0.018 * max(0, math.sin(ang)))))
    O['Nose'] = ob = to_obj(L.bm, 'Nose', coll); paint(ob, flat(C['nose']), L.meta)

    # ---------- Eyes + Pupils : grands yeux verts, froncés (coin interieur plus bas)
    eye_centers = {}
    for side, s in SIDES.items():
        loc, nor, *_ = hb.ray_cast(Vector((0.25 * s, 3, 1.51)), Vector((0, -1, 0)))
        n = (nor + Vector((0, 0.7, 0))).normalized()
        c = loc + n * 0.004
        L = Loft(c - n * 0.045, c + n * 0.035, lambda t: (0.15, 0.105, 0.0), nu=20, nv=8, power=2.0,
                 twist=math.radians(-20 * s))
        O['Eye' + side] = ob = to_obj(L.bm, 'Eye' + side, coll); paint(ob, flat(C['eye']), L.meta)
        eye_centers[side] = (c, n)
        pc = c + n * 0.026 + Vector((-0.012 * s, 0, 0.004))
        L = Loft(pc - n * 0.022, pc + n * 0.024, lambda t: (0.062, 0.066, 0.0), nu=14, nv=6, power=2.0)
        O['Pupil' + side] = ob = to_obj(L.bm, 'Pupil' + side, coll); paint(ob, flat(C['black']), L.meta)

    # ---------- Ears : grands triangles, interieur rose
    ear_info = {}
    for side, s in SIDES.items():
        guess = Vector((0.34 * s, 0.94, 2.6))
        loc, nor, *_ = hb.ray_cast(guess, Vector((0, 0, -1)))
        base = loc - Vector((0, 0, 0.06))
        tip = base + Vector((0.15 * s, 0.04, 0.44))
        bm = bmesh.new(); rings = []
        for k, (h, sc) in enumerate([(0.0, 1.0), (0.45, 0.62), (0.8, 0.25)]):
            ring = []
            for i in range(12):
                ang = 2 * math.pi * i / 12
                x = math.cos(ang) * 0.22 * sc; y = math.sin(ang) * 0.10 * sc
                if y > 0 and k > 0: y *= 0.3          # creux interieur
                ring.append(bm.verts.new(base.lerp(tip, h) + Vector((x, y, 0))))
            rings.append(ring)
        vt = bm.verts.new(tip); vb = bm.verts.new(base - Vector((0, 0, 0.02)))
        for r0, r1 in zip(rings, rings[1:]):
            for i in range(12):
                bm.faces.new((r0[i], r0[(i + 1) % 12], r1[(i + 1) % 12], r1[i]))
        for i in range(12):
            bm.faces.new((rings[-1][i], rings[-1][(i + 1) % 12], vt))
            bm.faces.new((rings[0][(i + 1) % 12], rings[0][i], vb))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=1, use_grid_fill=True, smooth=0.5)
        O['Ear' + side] = ob = to_obj(bm, 'Ear' + side, coll)
        mid = base.lerp(tip, 0.35)
        def ear_col(c, n, t, a, base=base, tip=tip, mid=mid, s=s):
            inner = n.y > 0.5 and c.y > mid.y - 0.005 and c.z < tip.z - 0.06 and abs(c.x - mid.x) < 0.15
            return C['ear'] if inner else C['fur']
        paint(ob, ear_col)
        ear_info[side] = (base, tip)

    # ---------- Whiskers : 3 fines moustaches par cote
    for side, s in SIDES.items():
        bm = bmesh.new()
        for dz, ang in ((0.05, 12), (0.0, 0), (-0.05, -14)):
            root = Vector((0.26 * s, 1.44, 1.29 + dz))
            pts = [root + Vector((0.50 * (i / 6) * s, -0.10 * (i / 6) ** 2,
                                  math.sin(math.radians(ang)) * 0.45 * (i / 6) - 0.06 * (i / 6) ** 2)) for i in range(7)]
            prev = None
            for i, p in enumerate(pts):
                r = 0.011 * (1 - 0.7 * i / 6)
                d = (pts[min(i + 1, 6)] - pts[max(i - 1, 0)]).normalized()
                u_, w_ = frame_from_axis(d)
                ring = [bm.verts.new(p + (u_ * math.cos(q) + w_ * math.sin(q)) * r) for q in (0, 1.5708, 3.1416, 4.7124)]
                if prev:
                    for j in range(4):
                        bm.faces.new((prev[j], prev[(j + 1) % 4], ring[(j + 1) % 4], ring[j]))
                else:
                    bm.faces.new(ring[::-1])
                prev = ring
            bm.faces.new(prev)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        O['Whiskers' + side] = ob = to_obj(bm, 'Whiskers' + side, coll); paint(ob, flat(C['black']))

    # ---------- Legs : bras et cuisses tres epais (planche "musclee")
    for side, s in SIDES.items():
        for end in 'FB':
            P = leg_points(side, end); tag = end + side
            outward = Vector((s, 0, 0))
            def band_col(centres, hw, P0):
                def f(c, n, t, a):
                    if n.dot(outward) > -0.4:
                        for tc in centres:
                            if abs(t - tc) < hw:
                                return C['stripe']
                    return C['fur']
                return f
            ext = (P['top'] - P['mid']).normalized()
            if end == 'F':
                up = lambda t: (interp([(0, 0.27), (0.35, 0.28), (1, 0.17)], t), interp([(0, 0.30), (0.35, 0.31), (1, 0.18)], t), 0.0)
                lo = lambda t: (interp([(0, 0.20), (0.4, 0.19), (1, 0.15)], t), interp([(0, 0.20), (1, 0.15)], t), 0.0)
                up_bands, lo_bands = (0.38, 0.58), (0.35, 0.55)
            else:
                up = lambda t: (interp([(0, 0.27), (0.4, 0.27), (1, 0.16)], t), interp([(0, 0.40), (0.4, 0.36), (1, 0.19)], t), 0.0)
                lo = lambda t: (interp([(0, 0.17), (1, 0.13)], t), interp([(0, 0.17), (1, 0.13)], t), 0.0)
                up_bands, lo_bands = (0.42, 0.62, 0.80), (0.30, 0.55)
            a0, a1 = P['top'] + ext * 0.10, P['mid'] - ext * 0.08
            L = Loft(a0, a1, up, nu=22, nv=14)
            O['UpperLeg' + tag] = ob = to_obj(L.bm, 'UpperLeg' + tag, coll)
            paint(ob, band_col(up_bands, 0.055, a0), L.meta)
            dl = (P['low'] - P['mid']).normalized()
            b0, b1 = P['mid'] - dl * 0.10, P['low'] + dl * 0.02
            L = Loft(b0, b1, lo, nu=18, nv=12)
            O['LowerLeg' + tag] = ob = to_obj(L.bm, 'LowerLeg' + tag, coll)
            paint(ob, band_col(lo_bands, 0.06, b0), L.meta)
            # Paw : semelle plate + 3 sillons = 4 doigts
            if end == 'F':
                q0 = Vector((P['low'].x, P['low'].y - 0.12, 0.10)); q1 = Vector((P['low'].x, P['toe'].y + 0.03, 0.09))
                pp = lambda t: (interp([(0, 0.15), (0.6, 0.18), (1, 0.16)], t), interp([(0, 0.11), (1, 0.09)], t), 0.0)
            else:
                q0 = Vector((P['low'].x, P['low'].y - 0.05, 0.21)); q1 = Vector((P['low'].x, P['toe'].y + 0.04, 0.08))
                pp = lambda t: (interp([(0, 0.12), (0.55, 0.14), (1, 0.16)], t), interp([(0, 0.11), (0.6, 0.10), (1, 0.09)], t), 0.0)
            cx = P['low'].x
            def paw_post(co, t, ang, cx=cx):
                if co.z < 0.0: co = Vector((co.x, co.y, 0.0))
                if t > 0.55 and math.sin(ang) > -0.3:
                    lx = co.x - cx
                    g = sum(math.exp(-((lx - k * 0.075) / 0.018) ** 2) for k in (-1, 0, 1))
                    co = co + Vector((0, -0.03 * g * smooth01((t - 0.55) / 0.3), -0.025 * g))
                return co
            L = Loft(q0, q1, pp, nu=28, nv=12, power=2.6, post=paw_post)
            O['Paw' + tag] = ob = to_obj(L.bm, 'Paw' + tag, coll); paint(ob, flat(C['belly']), L.meta)

    # ---------- Tail : 4 segments qui se recouvrent aux articulations
    radii = [0.14, 0.125, 0.11, 0.10, 0.085]
    for i in range(4):
        p0, p1 = TAIL_PTS[i], TAIL_PTS[i + 1]
        d = (p1 - p0).normalized()
        a0, a1 = p0 - d * 0.08, p1 + d * (0.08 if i < 3 else 0.03)
        r0, r1 = radii[i], radii[i + 1]
        L = Loft(a0, a1, lambda t, r0=r0, r1=r1: (r0 + (r1 - r0) * t, r0 + (r1 - r0) * t, 0.0), nu=16, nv=10,
                 power=2.0 if i == 3 else 2.6)
        name = 'Tail_%02d' % (i + 1)
        O[name] = ob = to_obj(L.bm, name, coll)
        def tcol(c, n, t, a, i=i):
            return C['stripe'] if 0.12 < t < 0.88 and abs(frac(t * 1.5 + i * 0.5) - 0.5) < 0.17 else C['fur']
        paint(ob, tcol, L.meta)
    return O, eye_centers, ear_info


# ------------------------------------------------------------------ squelette
def build_armature(coll, eye_centers, ear_info):
    arm = bpy.data.armatures.new('GingerRig')
    ob = bpy.data.objects.new('GingerRig', arm); coll.objects.link(ob)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm.edit_bones
    def B(name, h, t, parent=None, connect=False):
        b = eb.new(name); b.head = Vector(h); b.tail = Vector(t)
        if parent: b.parent = eb[parent]; b.use_connect = connect
        return b
    for name, (h, t, par) in BONES.items():
        B(name, h, t, par)
    for side in 'LR':
        c, n = eye_centers[side]
        B('Eye_' + side, c, c + n * 0.12, 'Head')
        base, tip = ear_info[side]
        B('Ear_' + side, base, tip, 'Head')
    for i in range(4):
        B('Tail_%02d' % (i + 1), TAIL_PTS[i], TAIL_PTS[i + 1], 'Pelvis' if i == 0 else 'Tail_%02d' % i, i > 0)
    for side in 'LR':
        for end in 'FB':
            P = leg_points(side, end); tag = end + side
            B('UpperLeg_' + tag, P['top'], P['mid'], 'Spine_02' if end == 'F' else 'Pelvis')
            B('LowerLeg_' + tag, P['mid'], P['low'], 'UpperLeg_' + tag, True)
            B('Paw_' + tag, P['low'], P['toe'], 'LowerLeg_' + tag, True)
    bpy.ops.object.mode_set(mode='OBJECT')
    for pb in ob.pose.bones: pb.rotation_mode = 'QUATERNION'
    return ob

MESH_BONE = {'Head': 'Head', 'EarL': 'Ear_L', 'EarR': 'Ear_R', 'EyeL': 'Eye_L', 'EyeR': 'Eye_R',
             'PupilL': 'Eye_L', 'PupilR': 'Eye_R', 'Nose': 'Head', 'WhiskersL': 'Head', 'WhiskersR': 'Head'}
for _s in 'LR':
    for _e in 'FB':
        for _p in ('UpperLeg', 'LowerLeg', 'Paw'):
            MESH_BONE[_p + _e + _s] = _p + '_' + _e + _s
for _i in range(1, 5):
    MESH_BONE['Tail_%02d' % _i] = 'Tail_%02d' % _i

def body_weights(co):
    wp = smooth01((-0.15 - co.y) / 0.45)
    w2 = smooth01((co.y - 0.22) / 0.40)
    return {'Pelvis': wp, 'Spine_01': max(0.0, 1 - wp - w2), 'Spine_02': w2}

def skin(objs, rig):
    for name, ob in objs.items():
        ob.parent = rig
        mod = ob.modifiers.new('Armature', 'ARMATURE'); mod.object = rig
        if name in ('Body', 'Belly'):
            groups = {}
            for v in ob.data.vertices:
                for b, w in body_weights(v.co).items():
                    if w > 0.001:
                        if b not in groups: groups[b] = ob.vertex_groups.new(name=b)
                        groups[b].add([v.index], w, 'REPLACE')
        elif name == 'Muzzle':
            gh = ob.vertex_groups.new(name='Head'); gj = ob.vertex_groups.new(name='Jaw')
            for v in ob.data.vertices:
                wj = smooth01((1.27 - v.co.z) / 0.05)
                if wj < 1: gh.add([v.index], 1 - wj, 'REPLACE')
                if wj > 0: gj.add([v.index], wj, 'REPLACE')
        else:
            g = ob.vertex_groups.new(name=MESH_BONE[name])
            g.add([v.index for v in ob.data.vertices], 1.0, 'REPLACE')

PIVOT_BONE = dict(MESH_BONE, Body='COG', Belly='Spine_01', Muzzle='Jaw')

def set_pivots(objs, rig):
    """origine de chaque maillage = son articulation anatomique."""
    for name, ob in objs.items():
        piv = rig.data.bones[PIVOT_BONE[name]].head_local.copy()
        ob.data.transform(Matrix.Translation(-piv)); ob.location = piv

# ------------------------------------------------------------------ contour (coque inversee)
OUTLINE_W = {'default': 0.032, 'EyeL': 0.014, 'EyeR': 0.014, 'Nose': 0.012, 'EarL': 0.024, 'EarR': 0.024,
             'Muzzle': 0.022, 'Tail_01': 0.028, 'Tail_02': 0.028, 'Tail_03': 0.028, 'Tail_04': 0.028}
NO_OUTLINE = {'PupilL', 'PupilR', 'WhiskersL', 'WhiskersR'}   # deja noirs : un contour serait invisible

def make_outlines(objs, coll, mat_out):
    outs = {}
    for name, ob in objs.items():
        if name in NO_OUTLINE: continue
        w = OUTLINE_W.get(name, OUTLINE_W['default'])
        me = ob.data.copy(); me.name = name + '_Outline'
        bm = bmesh.new(); bm.from_mesh(me); bm.normal_update()
        for v in bm.verts: v.co += v.normal * w
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
        bm.to_mesh(me); bm.free()
        for a in list(me.color_attributes): me.color_attributes.remove(a)
        attr = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER')
        for d in attr.data: d.color = C['black']
        me.materials.clear(); me.materials.append(mat_out)
        o2 = bpy.data.objects.new(name + '_Outline', me); coll.objects.link(o2)
        o2.parent = ob.parent; o2.location = ob.location
        for vg in ob.vertex_groups: o2.vertex_groups.new(name=vg.name)
        for v in ob.data.vertices:
            for g in v.groups:
                o2.vertex_groups[ob.vertex_groups[g.group].name].add([v.index], g.weight, 'REPLACE')
        m = o2.modifiers.new('Armature', 'ARMATURE'); m.object = ob.modifiers['Armature'].object
        outs[name + '_Outline'] = o2
    return outs

# ------------------------------------------------------------------ materiaux
def materials():
    m = bpy.data.materials.new('Ginger_Fur'); m.use_backface_culling = True
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    at = nt.nodes.new('ShaderNodeVertexColor'); at.layer_name = 'Col'
    gm = nt.nodes.new('ShaderNodeGamma'); gm.inputs[1].default_value = 2.2   # affichage Blender seulement
    nt.links.new(at.outputs['Color'], gm.inputs[0]); nt.links.new(gm.outputs[0], bsdf.inputs['Base Color'])
    bsdf.inputs['Roughness'].default_value = 0.6
    for k in ('Specular IOR Level', 'Specular'):
        if k in bsdf.inputs: bsdf.inputs[k].default_value = 0.2
    mo = bpy.data.materials.new('Ginger_Outline'); mo.use_backface_culling = True
    nt = mo.node_tree
    for n in list(nt.nodes):
        if n.type != 'OUTPUT_MATERIAL': nt.nodes.remove(n)
    out = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL')
    em = nt.nodes.new('ShaderNodeEmission'); em.inputs[0].default_value = (0, 0, 0, 1)
    nt.links.new(em.outputs[0], out.inputs['Surface'])
    return m, mo
