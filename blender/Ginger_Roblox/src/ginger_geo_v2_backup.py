"""GINGER - geometrie, squelette, skinning, contour, materiaux.
Repere Blender : Z haut, le chat regarde +Y (=> -Z en glTF / Roblox), gauche du chat = -X.
1 unite Blender = 1 stud Roblox. Sol a Z = 0. Epaule ~1,5 stud, longueur ~2,8 studs (hors queue).
"""
import bpy, bmesh, math, mathutils
import mathutils.kdtree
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
HEAD_C = Vector((0, 0.98, 1.44))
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
def mouth_z(x):
    """ligne de la gueule entrouverte (coins plus bas = rictus)."""
    return 1.236 - 1.1 * x * x

def lid_post(c, s, lift=0.0):
    """paupiere superieure inclinee vers le centre (air fache) : coupe le haut de l'oeil."""
    def f(co, t, ang):
        lat = (co.x - c.x) * s                   # >0 vers l'exterieur
        zmax = 0.012 + lift + 0.42 * lat
        if co.z - c.z > zmax:
            co = Vector((co.x, co.y, c.z + zmax))
        return co
    return f

def build_meshes(coll):
    O = {}
    # ---------- Body : epaules et poitrail volumineux, taille marquee, croupe ronde
    def body_prof(t):
        rx = interp([(0, 0.44), (0.18, 0.54), (0.36, 0.50), (0.52, 0.46), (0.74, 0.65), (0.88, 0.62), (1, 0.50)], t)
        rz = interp([(0, 0.31), (0.18, 0.38), (0.36, 0.38), (0.52, 0.38), (0.74, 0.58), (0.88, 0.55), (1, 0.45)], t)
        dz = interp([(0, -0.09), (0.18, -0.06), (0.52, 0.0), (0.74, 0.08), (0.9, 0.06), (1, 0.03)], t)
        return rx, rz, dz
    L = Loft((0, -1.02, 0.90), (0, 0.80, 1.04), body_prof, nu=32, nv=34, power=2.2)
    O['Body'] = ob = to_obj(L.bm, 'Body', coll)
    STR = [(0.14, 0.04, 0), (0.28, 0.045, -10), (0.42, 0.045, -5), (0.56, 0.05, -20), (0.68, 0.05, -35), (0.80, 0.04, -10)]
    def body_col(c, n, t, a):
        el = math.degrees(math.asin(max(-1, min(1, math.sin(math.radians(a))))))
        for tc, hw, lim in STR:
            if abs(t - tc) < hw and el > lim:
                return C['stripe']
        return C['fur']
    paint(ob, body_col, L.meta)

    # ---------- Belly
    def belly_prof(t):
        rx = interp([(0, 0.30), (0.6, 0.38), (0.85, 0.54), (1, 0.46)], t)
        rz = interp([(0, 0.26), (0.6, 0.29), (0.85, 0.48), (1, 0.42)], t)
        dz = interp([(0, -0.10), (0.6, -0.11), (0.9, -0.05), (1, -0.03)], t)
        return rx, rz, dz
    L = Loft((0, -0.55, 0.86), (0, 0.92, 1.00), belly_prof, nu=24, nv=18)
    O['Belly'] = ob = to_obj(L.bm, 'Belly', coll); paint(ob, flat(C['belly']), L.meta)

    # ---------- Head : crane structure (front large et plat, pommettes, machoire affinee)
    def head_prof(t):
        rx = interp([(0, 0.48), (0.35, 0.66), (0.62, 0.66), (1, 0.42)], t)
        rz = interp([(0, 0.48), (0.4, 0.51), (0.75, 0.46), (1, 0.33)], t)
        dz = interp([(0, -0.07), (0.4, 0.01), (1, -0.04)], t)
        return rx, rz, dz
    def head_post(co, t, ang):
        cs, sn = math.cos(ang), math.sin(ang)
        rel = co - HEAD_C
        dx = dz_ = 0.0
        if sn > 0:      # front large : section superellipse en haut
            box = (abs(cs) ** (2 / 2.9)) - abs(cs)
            dx += math.copysign(box * 0.55, cs) * smooth01(sn / 0.6) * 0.9
            dz_ += -0.03 * sn ** 3                  # dessus du crane un peu plat
        cheek = math.exp(-((sn + 0.25) / 0.22) ** 2) * smooth01((t - 0.35) / 0.2) * (1 - smooth01((t - 0.85) / 0.15))
        dx += math.copysign(0.05 * cheek * abs(cs), cs)          # pommettes
        if sn < -0.45:                                            # machoire plus fine
            k = (-sn - 0.45) / 0.55
            dx -= math.copysign(0.10 * k * abs(cs), cs)
        if abs(cs) > 0.75 and -0.55 < sn < 0.05:                  # petites touffes de joues
            k = (abs(cs) - 0.75) / 0.25 * smooth01((t - 0.35) / 0.2) * (1 - smooth01((t - 0.8) / 0.15))
            dx += math.copysign(0.035 * k * (0.5 + 0.5 * math.cos(ang * 10)), cs)
        return co + Vector((dx, 0, dz_))
    L = Loft(HEAD_C + Vector((0, -0.50, 0)), HEAD_C + Vector((0, 0.50, 0)), head_prof,
             nu=36, nv=24, power=2.2, post=head_post, phase=-0.5)
    head_meta = L.meta
    O['Head'] = ob = to_obj(L.bm, 'Head', coll)
    hb = bvh_of(ob)

    # positions des yeux (avant de peindre : les sourcils en dependent)
    eye_centers = {}
    for side, s in SIDES.items():
        loc, nor, *_ = hb.ray_cast(Vector((0.26 * s, 3, 1.54)), Vector((0, -1, 0)))
        n = (nor + Vector((0, 0.8, 0))).normalized()
        eye_centers[side] = (loc + n * 0.004, n)

    def head_col(c, n, t, a):
        # sourcils fonces, coin interieur bas -> air menacant
        for side, s in SIDES.items():
            ec = eye_centers[side][0]
            p1 = Vector((ec.x - s * 0.11, ec.z + 0.045)); p2 = Vector((ec.x + s * 0.13, ec.z + 0.15))
            q = Vector((c.x, c.z)); seg = p2 - p1
            u = max(0.0, min(1.0, (q - p1).dot(seg) / seg.length_squared))
            if n.y > 0.2 and c.y > ec.y - 0.2 and (q - (p1 + seg * u)).length < 0.03:
                return C['stripe']
        # front : 3 bandes centrales + 2 laterales (le "M" du tabby)
        if 0.45 < t < 0.93:
            for ca, t0 in ((90, 0.50), (70, 0.58), (110, 0.58), (50, 0.70), (130, 0.70)):
                if angdist(a, ca) < 3 and t > t0:
                    return C['stripe']
        if t < 0.28 and 50 < a < 130 and frac(t * 7 + 0.1) < 0.4:
            return C['stripe']
        # joues : 2 traits de chaque cote
        if 0.50 < t < 0.84:
            for ca in (0, 340, 180, 200):
                if angdist(a, ca) < 3:
                    return C['stripe']
        return C['fur']
    paint(ob, head_col, head_meta)

    # ---------- Muzzle : deux coussinets de moustaches, menton, gueule entrouverte + 2 canines
    mz0, mz1 = Vector((0, 1.22, 1.25)), Vector((0, 1.54, 1.27))
    def muz_prof(t):
        return interp([(0, 0.22), (0.5, 0.26), (1, 0.15)], t), interp([(0, 0.14), (0.5, 0.15), (1, 0.10)], t), 0.0
    def muz_post(co, t, ang):
        sn = math.sin(ang)
        x = co.x
        if sn > -0.1:   # coussinets + sillon central
            pad = math.exp(-((abs(x) - 0.085) / 0.06) ** 2)
            co = co + Vector((0, 0.03 * pad * smooth01((t - 0.4) / 0.4), 0.02 * pad * sn))
            co = co - Vector((0, 0.018 * math.exp(-(x / 0.025) ** 2) * smooth01((t - 0.5) / 0.4), 0))
        else:           # menton plus etroit
            co = Vector((co.x * (1 - 0.3 * min(1, -sn)), co.y - 0.02 * (-sn), co.z))
        return co
    L = Loft(mz0, mz1, muz_prof, nu=28, nv=16, post=muz_post)
    mbm = L.bm; mmeta = list(L.meta)
    mbvh = BVHTree.FromBMesh(mbm)
    tooth = mbm.verts.layers.float.new('tooth')
    for s in (-1, 1):
        x = 0.072 * s; zm = mouth_z(x)
        loc, nor, *_ = mbvh.ray_cast(Vector((x, 3, zm)), Vector((0, -1, 0)))
        base = loc + Vector((0, -0.012, 0.010)); tip = loc + Vector((-0.004 * s, 0.006, -0.050))
        ring = []
        for i in range(8):
            a = 2 * math.pi * i / 8
            ring.append(mbm.verts.new(base + Vector((math.cos(a) * 0.019, math.sin(a) * 0.014, 0))))
        vt = mbm.verts.new(tip); vb = mbm.verts.new(base + Vector((0, 0, 0.012)))
        for v in ring + [vt, vb]: v[tooth] = 1.0
        for i in range(8):
            mbm.faces.new((ring[i], ring[(i + 1) % 8], vt)); mmeta.append((2.0, 0.0))
            mbm.faces.new((ring[(i + 1) % 8], ring[i], vb)); mmeta.append((2.0, 0.0))
    bmesh.ops.recalc_face_normals(mbm, faces=mbm.faces)
    O['Muzzle'] = ob = to_obj(mbm, 'Muzzle', coll)
    def muz_col(c, n, t, a):
        if t == 2.0:
            return C['muzzle']                                   # canines
        if n.y > 0.15 and abs(c.x) < 0.15 and abs(c.z - mouth_z(c.x)) < 0.016 + 0.01 * (1 - abs(c.x) / 0.15):
            return C['black']                                    # gueule entrouverte
        return C['muzzle']
    paint(ob, muz_col, mmeta)
    mb = bvh_of(ob)

    # ---------- Nose : triangle pointe en bas
    loc, nor, *_ = mb.ray_cast(Vector((0, 3, 1.345)), Vector((0, -1, 0)))
    if loc is None: loc = Vector((0, 1.55, 1.345))
    def nose_post(co, t, ang):
        dzv = co.z - loc.z
        return Vector((loc.x + (co.x - loc.x) * (0.55 + 6.0 * max(-0.07, dzv)), co.y, co.z))
    L = Loft(loc - Vector((0, 0.035, -0.005)), loc + Vector((0, 0.035, 0.0)),
             lambda t: (interp([(0, 0.07), (1, 0.05)], t), interp([(0, 0.04), (1, 0.032)], t), 0.0),
             nu=16, nv=8, post=nose_post)
    O['Nose'] = ob = to_obj(L.bm, 'Nose', coll); paint(ob, flat(C['nose']), L.meta)

    # ---------- Eyes + Pupils : amande, paupiere superieure inclinee vers le centre
    for side, s in SIDES.items():
        c, n = eye_centers[side]
        L = Loft(c - n * 0.045, c + n * 0.034, lambda t: (0.15, 0.085, 0.0), nu=22, nv=8, power=2.0,
                 twist=math.radians(-10 * s), post=lid_post(c, s))
        O['Eye' + side] = ob = to_obj(L.bm, 'Eye' + side, coll); paint(ob, flat(C['eye']), L.meta)
        pc = c + n * 0.024 + Vector((-0.018 * s, 0, -0.012))
        L = Loft(pc - n * 0.022, pc + n * 0.023, lambda t: (0.042, 0.055, 0.0), nu=14, nv=6, power=2.0,
                 post=lid_post(c, s, lift=-0.004))
        O['Pupil' + side] = ob = to_obj(L.bm, 'Pupil' + side, coll); paint(ob, flat(C['black']), L.meta)

    # ---------- Ears : grandes, ecartees, inclinees vers l'exterieur
    ear_info = {}
    for side, s in SIDES.items():
        loc, nor, *_ = hb.ray_cast(Vector((0.38 * s, 0.86, 2.8)), Vector((0, 0, -1)))
        base = loc - Vector((0, 0, 0.07))
        tip = base + Vector((0.14 * s, 0.03, 0.43))
        bm = bmesh.new(); rings = []
        for k, (h, sc) in enumerate([(0.0, 1.0), (0.45, 0.62), (0.8, 0.25)]):
            ring = []
            for i in range(12):
                ang = 2 * math.pi * i / 12
                x = math.cos(ang) * 0.22 * sc; y = math.sin(ang) * 0.10 * sc
                if y > 0 and k > 0: y *= 0.3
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
        def ear_col(c, n, t, a, tip=tip, mid=mid):
            inner = n.y > 0.5 and c.y > mid.y - 0.005 and c.z < tip.z - 0.06 and abs(c.x - mid.x) < 0.15
            return C['ear'] if inner else C['fur']
        paint(ob, ear_col)
        ear_info[side] = (base, tip)

    # ---------- Whiskers : partent des coussinets
    for side, s in SIDES.items():
        bm = bmesh.new()
        for dz, ang in ((0.035, 12), (0.0, 0), (-0.035, -14)):
            loc, nor, *_ = mb.ray_cast(Vector((0.13 * s, 3, 1.285 + dz)), Vector((0, -1, 0)))
            root = (loc if loc else Vector((0.13 * s, 1.5, 1.285 + dz))) + Vector((0, -0.03, 0))
            pts = [root + Vector((0.52 * (i / 6) * s, -0.14 * (i / 6) ** 1.5,
                                  math.sin(math.radians(ang)) * 0.45 * (i / 6) - 0.06 * (i / 6) ** 2)) for i in range(7)]
            prev = None
            for i, p in enumerate(pts):
                r = 0.010 * (1 - 0.7 * i / 6)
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

    # ---------- Legs : bras puissants qui naissent dans l'epaule, transitions effilees
    for side, s in SIDES.items():
        for end in 'FB':
            P = leg_points(side, end); tag = end + side
            outward = Vector((s, 0, 0))
            def band_col(centres, hw):
                def f(c, n, t, a):
                    if n.dot(outward) > -0.4:
                        for tc in centres:
                            if abs(t - tc) < hw:
                                return C['stripe']
                    return C['fur']
                return f
            ext = (P['top'] - P['mid']).normalized()
            if end == 'F':
                up = lambda t: (interp([(0, 0.20), (0.3, 0.31), (0.55, 0.29), (1, 0.17)], t),
                                interp([(0, 0.24), (0.3, 0.34), (0.55, 0.31), (1, 0.19)], t), 0.0)
                lo = lambda t: (interp([(0, 0.17), (0.25, 0.20), (0.7, 0.165), (1, 0.15)], t),
                                interp([(0, 0.18), (0.25, 0.21), (1, 0.16)], t), 0.0)
                a0, a1 = P['top'] + ext * 0.24, P['mid'] - ext * 0.10
                up_b, lo_b = (0.50, 0.70), (0.38, 0.62)
            else:
                up = lambda t: (interp([(0, 0.22), (0.3, 0.29), (0.6, 0.25), (1, 0.15)], t),
                                interp([(0, 0.30), (0.3, 0.42), (0.6, 0.34), (1, 0.18)], t), 0.0)
                lo = lambda t: (interp([(0, 0.14), (0.3, 0.155), (1, 0.13)], t),
                                interp([(0, 0.15), (0.3, 0.16), (1, 0.13)], t), 0.0)
                a0, a1 = P['top'] + ext * 0.22, P['mid'] - ext * 0.10
                up_b, lo_b = (0.52, 0.72), (0.45,)
            L = Loft(a0, a1, up, nu=22, nv=16, power=2.0)
            O['UpperLeg' + tag] = ob = to_obj(L.bm, 'UpperLeg' + tag, coll)
            paint(ob, band_col(up_b, 0.05), L.meta)
            dl = (P['low'] - P['mid']).normalized()
            b0, b1 = P['mid'] - dl * 0.14, P['low'] + dl * 0.07
            L = Loft(b0, b1, lo, nu=18, nv=12, power=2.0)
            O['LowerLeg' + tag] = ob = to_obj(L.bm, 'LowerLeg' + tag, coll)
            paint(ob, band_col(lo_b, 0.055), L.meta)
            if end == 'F':
                q0 = Vector((P['low'].x, P['low'].y - 0.12, 0.10)); q1 = Vector((P['low'].x, P['toe'].y + 0.03, 0.09))
                pp = lambda t: (interp([(0, 0.15), (0.6, 0.18), (1, 0.165)], t), interp([(0, 0.115), (1, 0.09)], t), 0.0)
            else:
                q0 = Vector((P['low'].x, P['low'].y - 0.05, 0.22)); q1 = Vector((P['low'].x, P['toe'].y + 0.04, 0.08))
                pp = lambda t: (interp([(0, 0.12), (0.55, 0.14), (1, 0.16)], t), interp([(0, 0.12), (0.6, 0.10), (1, 0.09)], t), 0.0)
            cx = P['low'].x
            def paw_post(co, t, ang, cx=cx):
                if co.z < 0.0: co = Vector((co.x, co.y, 0.0))
                if t > 0.55 and math.sin(ang) > -0.3:
                    lx = co.x - cx
                    g = sum(math.exp(-((lx - k * 0.075) / 0.016) ** 2) for k in (-1, 0, 1))
                    co = co + Vector((0, -0.03 * g * smooth01((t - 0.55) / 0.3), -0.028 * g))
                return co
            L = Loft(q0, q1, pp, nu=28, nv=12, power=2.6, post=paw_post)
            O['Paw' + tag] = ob = to_obj(L.bm, 'Paw' + tag, coll); paint(ob, flat(C['belly']), L.meta)

    # ---------- Tail : segments a rayons continus, recouvrement large
    radii = [0.14, 0.125, 0.112, 0.10, 0.085]
    for i in range(4):
        p0, p1 = TAIL_PTS[i], TAIL_PTS[i + 1]
        d = (p1 - p0).normalized()
        a0, a1 = p0 - d * (0.14 if i == 0 else 0.10), p1 + d * (0.10 if i < 3 else 0.03)
        r0, r1 = radii[i], radii[i + 1]
        L = Loft(a0, a1, lambda t, r0=r0, r1=r1: (r0 + (r1 - r0) * t, r0 + (r1 - r0) * t, 0.0), nu=16, nv=12,
                 power=2.0 if i == 3 else 3.0)
        name = 'Tail_%02d' % (i + 1)
        O[name] = ob = to_obj(L.bm, name, coll)
        seglen = (a1 - a0).length
        def tcol(c, n, t, a, i=i, a0=a0, d=d, seglen=seglen):
            s_ = (c - TAIL_PTS[0]).dot(d) if i == 0 else None
            return C['stripe'] if 0.2 < t < 0.8 and abs(t - 0.5) < 0.16 else C['fur']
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
            tl = ob.data.attributes.get('tooth')
            for v in ob.data.vertices:
                wj = smooth01((mouth_z(v.co.x) + 0.004 - v.co.z) / 0.02)
                if tl and tl.data[v.index].value > 0.5: wj = 0.0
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
    """Coque inversee. Les morceaux de coque dont la surface source est enfoncee dans une piece
    voisine (epaule dans le corps, coude, queue, ventre...) sont supprimes : pas de trait de
    jonction, seule la vraie silhouette reste dessinee."""
    FLESH = [n for n in objs if n not in NO_OUTLINE and not n.startswith(('Eye', 'Pupil', 'Nose'))]
    def world_bvh(ob):
        me = ob.data
        verts = [v.co + ob.location for v in me.vertices]
        return BVHTree.FromPolygons(verts, [tuple(p.vertices) for p in me.polygons])
    trees = {n: world_bvh(objs[n]) for n in FLESH}
    def inside(tree, p):
        loc, nor, idx, dist = tree.find_nearest(p)
        return loc is not None and (p - loc).dot(nor) < -0.012
    outs = {}
    for name, ob in objs.items():
        if name in NO_OUTLINE: continue
        w = OUTLINE_W.get(name, OUTLINE_W['default'])
        me = ob.data.copy(); me.name = name + '_Outline'
        thin = me.attributes.get('tooth')
        bm = bmesh.new(); bm.from_mesh(me); bm.normal_update()
        tl = bm.verts.layers.float.get('tooth')
        hidden = set()
        if name in FLESH:
            others = [trees[n] for n in FLESH if n != name]
            for v in bm.verts:
                p = v.co + ob.location
                if any(inside(t, p) for t in others):
                    hidden.add(v.index)
        for v in bm.verts:
            v.co += v.normal * w * (0.35 if tl and v[tl] > 0.5 else 1.0)
        bm.verts.ensure_lookup_table()
        dead = [f for f in bm.faces if all(v.index in hidden for v in f.verts)]
        bmesh.ops.delete(bm, geom=dead, context='FACES')
        loose = [v for v in bm.verts if not v.link_faces]
        if loose: bmesh.ops.delete(bm, geom=loose, context='VERTS')
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
        keep_idx = None
        bm.to_mesh(me); bm.free()
        for a in list(me.color_attributes): me.color_attributes.remove(a)
        if me.attributes.get('tooth'): me.attributes.remove(me.attributes['tooth'])
        attr = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER')
        for d in attr.data: d.color = C['black']
        me.materials.clear(); me.materials.append(mat_out)
        o2 = bpy.data.objects.new(name + '_Outline', me); coll.objects.link(o2)
        o2.parent = ob.parent; o2.location = ob.location
        # poids : copies par plus proche sommet source (la coque a perdu des sommets)
        src = ob.data; kd = mathutils.kdtree.KDTree(len(src.vertices))
        for v in src.vertices: kd.insert(v.co, v.index)
        kd.balance()
        for vg in ob.vertex_groups: o2.vertex_groups.new(name=vg.name)
        for v in me.vertices:
            co, si, _ = kd.find(v.co)
            for g in src.vertices[si].groups:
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
