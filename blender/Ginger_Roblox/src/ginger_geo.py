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
         nose=hexc('E98F91'), black=hexc('000000'),
         tooth=hexc('FFFFFF'), mouth=hexc('4A1C17'))     # ajouts : dents blanches, interieur de la gueule

SIDES = {'L': -1, 'R': 1}

# ------------------------------------------------------------------ points du squelette
HEAD_C = Vector((0, 0.98, 1.42))
TAIL_PTS = [Vector(p) for p in [(0, -0.92, 1.08), (0, -1.32, 1.20), (0, -1.60, 1.50),
                                (0, -1.70, 1.88), (0, -1.60, 2.16)]]

def leg_points(side, end):
    s = SIDES[side]
    if end == 'F':
        return dict(top=Vector((0.46 * s, 0.46, 1.05)), mid=Vector((0.50 * s, 0.38, 0.58)),
                    low=Vector((0.50 * s, 0.50, 0.15)), toe=Vector((0.50 * s, 0.78, 0.06)))
    return dict(top=Vector((0.36 * s, -0.62, 0.95)), mid=Vector((0.42 * s, -0.38, 0.55)),
                low=Vector((0.42 * s, -0.80, 0.22)), toe=Vector((0.42 * s, -0.52, 0.06)))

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
    return 1.228 - 1.4 * x * x

def tag_meta(bm, meta):
    """copie (t, angle) de chaque face dans des calques : ils survivent aux decoupes."""
    lt = bm.faces.layers.float.new('lt'); la = bm.faces.layers.float.new('la')
    bm.faces.ensure_lookup_table()
    for f, (t, a) in zip(bm.faces, meta):
        f[lt] = t; f[la] = a

def read_meta(ob):
    me = ob.data
    lt, la = me.attributes['lt'], me.attributes['la']
    meta = [(lt.data[i].value, la.data[i].value) for i in range(len(me.polygons))]
    me.attributes.remove(me.attributes['lt']); me.attributes.remove(me.attributes['la'])
    return meta

def cut(bm, co, no, pred):
    """decoupe le maillage le long d'un plan (seulement les faces ou pred(centre)) : bords de couleur nets."""
    faces = [f for f in bm.faces if pred(f.calc_center_median())]
    if not faces: return
    edges = list({e for f in faces for e in f.edges}); verts = list({v for f in faces for v in f.verts})
    bmesh.ops.bisect_plane(bm, geom=faces + edges + verts, plane_co=Vector(co), plane_no=Vector(no).normalized(), dist=1e-5)

def cut_curve(bm, fz, x0, x1, n, pred):
    xs = [x0 + (x1 - x0) * i / n for i in range(n + 1)]
    for xa, xb in zip(xs, xs[1:]):
        za, zb = fz(xa), fz(xb)
        cut(bm, (xa, 0, za), (-(zb - za), 0, xb - xa),
            lambda c, xa=xa, xb=xb: xa - 0.012 <= c.x <= xb + 0.012 and pred(c))

# sourcils : arc fin et effile, coin interieur bas ; |x| de 0,06 a 0,33 (repere tete, plan x/z)
BROW_X0, BROW_X1 = 0.06, 0.33

def brow_u(ax):
    return (ax - BROW_X0) / (BROW_X1 - BROW_X0)

def brow_zc(ax):
    u = max(0.0, min(1.0, brow_u(ax)))
    return 0.072 + 0.135 * u + 0.018 * math.sin(math.pi * u)        # monte vers l'exterieur + leger arc

def brow_w(ax):
    u = max(0.0, min(1.0, brow_u(ax)))
    return 0.004 + 0.022 * math.sin(math.pi * min(1.0, u * 1.15)) ** 0.8   # effile aux deux bouts

FOLD = (0.006, 0.016)          # trait fonce sous le sourcil (pli au-dessus de l'oeil)
FURROWS = [((0.022, 0.07), (0.040, 0.15)), ((0.000, 0.10), (0.000, 0.17))]   # plis du froncement
FURROW_W = 0.0075

def brow_zone(rel):
    """'brow' (creme), 'fold' / 'furrow' (fonce) ou None."""
    ax = abs(rel.x)
    if BROW_X0 - 0.005 < ax < BROW_X1 + 0.005:
        zc, w = brow_zc(ax), brow_w(ax)
        dz = rel.z - zc
        if abs(dz) < w:
            return 'brow'
        if 0.08 < brow_u(ax) < 0.97 and -(w + FOLD[1]) < dz < -(w + FOLD[0]):
            return 'fold'
    for (x0, z0), (x1, z1) in FURROWS:
        for sg in ((-1, 1) if x0 or x1 else (1,)):
            p0 = Vector((sg * x0, z0)); p1 = Vector((sg * x1, z1)); d = p1 - p0; ln = d.length; d /= ln
            q = Vector((rel.x, rel.z)) - p0
            if 0 < q.dot(d) < ln and abs(q.x * -d.y + q.y * d.x) < FURROW_W:
                return 'furrow'
    return None

def cream_lim(rel):
    return -0.075 + 0.12 * min(1.0, abs(rel.x) / 0.35) - 0.5 * max(0.0, 0.20 - rel.y)

def head_cuts(bm):
    H = HEAD_C
    for s in (-1, 1):
        front = lambda c: c.y - H.y > 0.05 and c.z - H.z > 0.0
        sx = 0.343 * s
        side = lambda c, s=s: (c.x - H.x) * s > -0.02
        cut(bm, H + Vector((0, 0, -0.075)), (-sx, 0, 1), lambda c, side=side: side(c) and abs(c.x) < 0.38 and c.y - H.y > 0.17)
        cut(bm, H + Vector((0, 0, 0.045)), (0, 0, 1), lambda c, side=side: side(c) and abs(c.x) > 0.32 and c.y - H.y > 0.17)
        cut(bm, H + Vector((0, 0, -0.175)), (-sx, -0.5, 1), lambda c, side=side: side(c) and abs(c.x) < 0.38 and c.y - H.y < 0.23)
        cut(bm, H + Vector((0, 0, -0.055)), (0, -0.5, 1), lambda c, side=side: side(c) and abs(c.x) > 0.32 and c.y - H.y < 0.23)
        cut(bm, H + Vector((0.09 * s, 0, 0)), (1, 0, 0), lambda c: c.y - H.y > 0.1 and c.z - H.z > -0.25)
    cut(bm, H + Vector((0, -0.28, 0)), (0, 1, 0), lambda c: c.z - H.z < 0.1)
    cut(bm, H + Vector((0, 0, -0.12)), (0, 0, 1), lambda c: abs(c.x) < 0.14 and c.y - H.y > 0.1)

def mouth_h(x):
    return 0.034 * (1 - (min(abs(x), 0.17) / 0.17) ** 2) + 0.008

def muzzle_cuts(bm):
    front = lambda c: c.y > 1.30
    for k in (-1.0, -0.75, 0.15, 0.6, 1.0):
        cut_curve(bm, lambda x, k=k: mouth_z(x) + k * mouth_h(x), -0.17, 0.17, 8, front)
    for x in (-0.17, -0.13, 0.13, 0.17):
        cut(bm, (x, 0, 0), (1, 0, 0), lambda c: front(c) and abs(c.z - mouth_z(c.x)) < 0.06)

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
        rz = interp([(0, 0.31), (0.18, 0.38), (0.36, 0.38), (0.52, 0.39), (0.74, 0.48), (0.88, 0.48), (1, 0.44)], t)
        dz = interp([(0, -0.09), (0.18, -0.06), (0.52, -0.01), (0.74, 0.01), (0.9, 0.01), (1, 0.0)], t)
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

    # ---------- Head : ronde, plus large en bas (joues), arcades sourcilieres en relief
    def brow_d(rel, s):
        """distance a l'arc du sourcil (cote s)."""
        if rel.x * s < 0: return 1.0
        ax = abs(rel.x); u = brow_u(ax)
        out = max(0.0, -u, u - 1.0) * (BROW_X1 - BROW_X0)
        return math.hypot(rel.z - brow_zc(ax), out)
    def head_prof(t):
        rx = interp([(0, 0.48), (0.35, 0.56), (0.65, 0.57), (1, 0.40)], t)
        rz = interp([(0, 0.50), (0.4, 0.49), (0.75, 0.45), (1, 0.34)], t)
        dz = interp([(0, -0.10), (0.35, -0.01), (0.5, 0.0), (1, -0.05)], t)
        return rx, rz, dz
    def head_post(co, t, ang):
        cs, sn = math.cos(ang), math.sin(ang)
        rel = co - HEAD_C
        dx = dy = dz_ = 0.0
        front = smooth01((t - 0.40) / 0.25)
        dx += math.copysign(0.05 * math.exp(-((sn + 0.35) / 0.35) ** 2) * abs(cs) * front, cs)   # joues larges
        dz_ += -0.02 * max(0.0, sn) ** 3                                                         # crane un peu plat
        if rel.y > 0.05:                                                                          # arcades
            for s in (-1, 1):
                dy += 0.018 * math.exp(-(brow_d(rel, s) / 0.07) ** 2) * smooth01((rel.y - 0.05) / 0.2)
        return co + Vector((dx, dy, dz_))
    L = Loft(HEAD_C + Vector((0, -0.44, 0)), HEAD_C + Vector((0, 0.44, 0)), head_prof,
             nu=44, nv=30, power=2.2, post=head_post, phase=-0.5)
    tag_meta(L.bm, L.meta); head_cuts(L.bm)
    O['Head'] = ob = to_obj(L.bm, 'Head', coll)
    head_meta = read_meta(ob)
    hb = bvh_of(ob)

    eye_centers = {}
    for side, s in SIDES.items():
        loc, nor, *_ = hb.ray_cast(Vector((0.22 * s, 3, HEAD_C.z + 0.035)), Vector((0, -1, 0)))
        n = (nor + Vector((0, 0.8, 0))).normalized()
        eye_centers[side] = (loc + n * 0.002, n)

    def head_col(c, n, t, a):
        rel = c - HEAD_C
        # grandes joues creme : du dessous des yeux en diagonale vers l'arriere
        if rel.y > -0.28 and rel.z < cream_lim(rel) and not (abs(rel.x) < 0.09 and rel.z > -0.12):
            return C['muzzle']
        # 3 rayures du front qui passent sur le crane
        if 0.12 < t < 0.42 and any(angdist(a, ca) < 2.5 for ca in (73.6, 90, 106.4)):   # suite : decals du front
            return C['stripe']
        if t < 0.45 and any(angdist(a, ca) < 2.5 for ca in (40.9, 139.1)):
            return C['stripe']
        return C['fur']
    paint(ob, head_col, head_meta)

    # ---------- Muzzle : petit museau creme, rictus large avec rangee de dents + 2 canines
    mz0, mz1 = Vector((0, 1.18, 1.27)), Vector((0, 1.50, 1.28))
    def muz_prof(t):
        return interp([(0, 0.22), (0.5, 0.25), (1, 0.15)], t), interp([(0, 0.15), (0.5, 0.15), (1, 0.10)], t), 0.0
    def muz_post(co, t, ang):
        sn = math.sin(ang); x = co.x
        if sn > -0.1:
            pad = math.exp(-((abs(x) - 0.08) / 0.06) ** 2)
            co = co + Vector((0, 0.025 * pad * smooth01((t - 0.4) / 0.4), 0.015 * pad * sn))
        else:
            co = Vector((co.x * (1 - 0.25 * min(1, -sn)), co.y - 0.02 * (-sn), co.z))
        return co
    L = Loft(mz0, mz1, muz_prof, nu=40, nv=22, post=muz_post)
    mbm = L.bm; mmeta = list(L.meta)
    mbvh = BVHTree.FromBMesh(mbm)
    tooth = mbm.verts.layers.float.new('tooth')
    for s in (-1, 1):
        x = 0.085 * s; zm = mouth_z(x)
        loc, nor, *_ = mbvh.ray_cast(Vector((x, 3, zm)), Vector((0, -1, 0)))
        base = loc + Vector((0, -0.012, 0.012)); tip = loc + Vector((-0.004 * s, 0.006, -0.052))
        ring = []
        for i in range(8):
            a = 2 * math.pi * i / 8
            ring.append(mbm.verts.new(base + Vector((math.cos(a) * 0.02, math.sin(a) * 0.015, 0))))
        vt = mbm.verts.new(tip); vb = mbm.verts.new(base + Vector((0, 0, 0.012)))
        for v in ring + [vt, vb]: v[tooth] = 1.0
        for i in range(8):
            mbm.faces.new((ring[i], ring[(i + 1) % 8], vt)); mmeta.append((2.0, 0.0))
            mbm.faces.new((ring[(i + 1) % 8], ring[i], vb)); mmeta.append((2.0, 0.0))
    bmesh.ops.recalc_face_normals(mbm, faces=mbm.faces)
    tag_meta(mbm, mmeta); muzzle_cuts(mbm)
    O['Muzzle'] = ob = to_obj(mbm, 'Muzzle', coll)
    mmeta = read_meta(ob)
    def muz_col(c, n, t, a):
        if t == 2.0:
            return C['tooth']                                   # canines blanches
        if n.y > 0.1 and abs(c.x) < 0.17:
            dzm = c.z - mouth_z(c.x)
            h = mouth_h(c.x)
            if -h < dzm < h:
                # levre noire / rangee de dents blanches / interieur fonce / levre noire
                if dzm > 0.6 * h or dzm < -0.75 * h:
                    return C['black']
                if dzm > 0.15 * h and abs(c.x) < 0.13:
                    return C['tooth']
                return C['mouth']
        return C['muzzle']
    paint(ob, muz_col, mmeta)
    mb = bvh_of(ob)

    # ---------- Nose : gros nez rose arrondi, pointe en bas
    loc, nor, *_ = mb.ray_cast(Vector((0, 3, 1.345)), Vector((0, -1, 0)))
    if loc is None: loc = Vector((0, 1.50, 1.345))
    def nose_post(co, t, ang):
        dzv = co.z - loc.z
        return Vector((loc.x + (co.x - loc.x) * (0.6 + 5.0 * max(-0.08, dzv)), co.y, co.z))
    L = Loft(loc - Vector((0, 0.04, -0.008)), loc + Vector((0, 0.045, 0.0)),
             lambda t: (interp([(0, 0.13), (1, 0.09)], t), interp([(0, 0.068), (1, 0.055)], t), 0.0),
             nu=18, nv=8, post=nose_post)
    O['Nose'] = ob = to_obj(L.bm, 'Nose', coll); paint(ob, flat(C['nose']), L.meta)

    # ---------- Eyes + Pupils : amande, paupiere superieure inclinee vers le centre
    for side, s in SIDES.items():
        c, n = eye_centers[side]
        L = Loft(c - n * 0.045, c + n * 0.034, lambda t: (0.14, 0.09, 0.0), nu=22, nv=8, power=2.0,
                 twist=math.radians(-8 * s), post=lid_post(c, s))
        O['Eye' + side] = ob = to_obj(L.bm, 'Eye' + side, coll); paint(ob, flat(C['eye']), L.meta)
        pc = c + n * 0.024 + Vector((-0.02 * s, 0, -0.008))
        L = Loft(pc - n * 0.022, pc + n * 0.023, lambda t: (0.045, 0.058, 0.0), nu=14, nv=6, power=2.0,
                 post=lid_post(c, s, lift=-0.004))
        O['Pupil' + side] = ob = to_obj(L.bm, 'Pupil' + side, coll); paint(ob, flat(C['black']), L.meta)

    # ---------- Ears : grandes, base large, epaisses, interieur rose
    ear_info = {}
    for side, s in SIDES.items():
        loc, nor, *_ = hb.ray_cast(Vector((0.36 * s, 0.90, 2.8)), Vector((0, 0, -1)))
        base = loc - Vector((0, 0, 0.08))
        tip = base + Vector((0.10 * s, 0.03, 0.46))
        bm = bmesh.new(); rings = []
        for k, (h, sc) in enumerate([(0.0, 1.0), (0.45, 0.60), (0.8, 0.24)]):
            ring = []
            for i in range(12):
                ang = 2 * math.pi * i / 12
                x = math.cos(ang) * 0.25 * sc; y = math.sin(ang) * 0.13 * sc
                if y > 0 and k > 0: y *= 0.35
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
            inner = n.y > 0.45 and c.y > mid.y - 0.01 and c.z < tip.z - 0.07 and abs(c.x - mid.x) < 0.17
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

    # ---------- Legs : colonnes epaisses qui sortent sous le corps ; epaule / cuisse noyees dans le corps
    for side, s in SIDES.items():
        for end in 'FB':
            P = leg_points(side, end); tag = end + side
            outward = Vector((s, 0, 0))
            def band_col(centres, hw):
                def f(c, n, t, a):
                    if n.dot(outward) > -0.15:
                        for tc in centres:
                            if abs(t - tc) < hw:
                                return C['stripe']
                    return C['fur']
                return f
            ext = (P['top'] - P['mid']).normalized()
            if end == 'F':
                up = lambda t: (interp([(0, 0.17), (0.35, 0.22), (0.7, 0.21), (1, 0.18)], t),
                                interp([(0, 0.22), (0.35, 0.27), (0.7, 0.24), (1, 0.20)], t), 0.0)
                lo = lambda t: (interp([(0, 0.18), (0.3, 0.19), (0.8, 0.165), (1, 0.16)], t),
                                interp([(0, 0.20), (0.3, 0.205), (1, 0.17)], t), 0.0)
                a0, a1 = P['top'] + ext * 0.26, P['mid'] - ext * 0.12
                up_b, lo_b = (0.58, 0.78), (0.30, 0.52)
            else:
                up = lambda t: (interp([(0, 0.18), (0.35, 0.21), (0.7, 0.17), (1, 0.13)], t),
                                interp([(0, 0.32), (0.35, 0.34), (0.7, 0.24), (1, 0.14)], t), 0.0)
                lo = lambda t: (interp([(0, 0.15), (0.3, 0.155), (1, 0.14)], t),
                                interp([(0, 0.17), (0.3, 0.17), (1, 0.15)], t), 0.0)
                a0, a1 = P['top'] + ext * 0.30, P['mid'] + ext * 0.02
                up_b, lo_b = (0.55, 0.75), (0.40,)
            L = Loft(a0, a1, up, nu=22, nv=16, power=2.6)
            O['UpperLeg' + tag] = ob = to_obj(L.bm, 'UpperLeg' + tag, coll)
            paint(ob, band_col(up_b, 0.045), L.meta)
            dl = (P['low'] - P['mid']).normalized()
            b0, b1 = P['mid'] - dl * 0.16, P['low'] + dl * 0.04
            L = Loft(b0, b1, lo, nu=20, nv=12, power=3.0)
            O['LowerLeg' + tag] = ob = to_obj(L.bm, 'LowerLeg' + tag, coll)
            paint(ob, band_col(lo_b, 0.05), L.meta)

            # ---- Paw : grosse moufle creme, manchon en diagonale, 4 doigts, coussinets dessous
            cx = P['low'].x
            if end == 'F':
                q0 = Vector((cx, P['low'].y - 0.15, 0.13)); q1 = Vector((cx, P['toe'].y + 0.06, 0.10))
                pp = lambda t: (interp([(0, 0.17), (0.5, 0.21), (0.85, 0.215), (1, 0.19)], t),
                                interp([(0, 0.15), (0.45, 0.17), (0.8, 0.13), (1, 0.10)], t), 0.0)
            else:
                # talon fin (orange) qui s'elargit en moufle creme a l'avant
                q0 = Vector((cx, P['low'].y - 0.03, P['low'].z)); q1 = Vector((cx, P['toe'].y + 0.06, 0.10))
                pp = lambda t: (interp([(0, 0.10), (0.4, 0.12), (0.75, 0.19), (0.9, 0.195), (1, 0.17)], t),
                                interp([(0, 0.10), (0.4, 0.105), (0.8, 0.12), (1, 0.10)], t), 0.0)
            TOES = (-0.165, -0.055, 0.055, 0.165)
            GROOVES = (-0.11, 0.0, 0.11)
            def paw_post(co, t, ang, cx=cx):
                sn = math.sin(ang)
                if co.z < 0.0: co = Vector((co.x, co.y, 0.0))
                lx = co.x - cx
                if t > 0.5 and sn > -0.6:
                    k = smooth01((t - 0.5) / 0.35) * (1 - smooth01((t - 0.86) / 0.12))
                    bump = sum(math.exp(-((lx - tx) / 0.05) ** 2) for tx in TOES)           # doigts ronds
                    co = co + Vector((0, 0.022 * bump * k, 0.008 * bump * k * max(0.2, sn)))
                return co
            L = Loft(q0, q1, pp, nu=36, nv=16, power=2.4, post=paw_post)
            bm = L.bm; tag_meta(bm, L.meta)
            front = lambda c, cx=cx, q0=q0, q1=q1: (q0.y + (q1.y - q0.y) * 0.55) < c.y < (q0.y + (q1.y - q0.y) * 0.93) and c.z > 0.05
            pc = q0 + (q1 - q0) * 0.45; pn = Vector((0, 1, 0.5)).normalized()
            if end == 'B':                                   # manchon : talon orange / moufle creme, bord net en biais
                cut(bm, pc, pn, lambda c: True)
            O['Paw' + tag] = ob = to_obj(bm, 'Paw' + tag, coll)
            meta = read_meta(ob)
            ln = (q1 - q0).length
            def paw_col(c, n, t, a, cx=cx, q0=q0, ln=ln, front=front, end=end, pc=pc, pn=pn):
                lx = c.x - cx; ty = (c.y - q0.y) / ln
                if end == 'B' and (c - pc).dot(pn) < 0:
                    return C['fur']
                if n.z < -0.85:                                                   # dessous : coussinets
                    if ((lx / 0.13) ** 2 + ((ty - 0.42) / 0.18) ** 2) < 1:
                        return C['belly']
                    if ty > 0.68 and any(((lx - tx) / 0.045) ** 2 + ((ty - 0.82) / 0.09) ** 2 < 1 for tx in TOES):
                        return C['belly']
                return C['muzzle']
            paint(ob, paw_col, meta)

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


# ------------------------------------------------------------------ decals (traits nets)
def _stroke(bm, tree, loc, centre, width, ray_dir, col, layers, n=28, lift=0.0035):
    """Bande lisse projetee sur la surface. centre(u) -> origine du rayon (3D), width(u) -> demi-largeur."""
    cl, dl = layers
    hits = []                                   # rangees ou les 3 rayons touchent ; les autres sont ignorees
    for i in range(n + 1):
        u = i / n
        c = centre(u)
        tg = centre(min(1, u + 1e-3)) - centre(max(0, u - 1e-3))
        lat = ray_dir.cross(tg).normalized()
        row = []
        for k in (-1, 0, 1):
            hit, nor, *_ = tree.ray_cast(c + lat * width(u) * k, ray_dir)
            if hit is None: break
            row.append((hit, nor))
        if len(row) == 3: hits.append(row)
    if len(hits) < 2:
        raise RuntimeError('decal hors de la surface')
    rows = []
    for row in hits:
        out = []
        for hit, nor in row:
            v = bm.verts.new(hit + nor * lift - loc); v[dl][0] = 1.0
            out.append((v, nor))
        rows.append(out)
    for r0, r1 in zip(rows, rows[1:]):
        for k in range(2):
            vs = [r0[k][0], r0[k + 1][0], r1[k + 1][0], r1[k][0]]
            f = bm.faces.new(vs); f.smooth = True
            f.normal_update()
            if f.normal.dot(r0[k][1]) < 0:
                f.normal_flip()
            for lp in f.loops:
                lp[cl] = col

def _decal_tree(ob):
    me = ob.data
    return BVHTree.FromPolygons([v.co + ob.location for v in me.vertices], [tuple(p.vertices) for p in me.polygons])

def _open(ob):
    bm = bmesh.new(); bm.from_mesh(ob.data)
    cl = bm.loops.layers.float_color.get('Col'); dl = bm.verts.layers.deform.verify()
    return bm, (cl, dl)

def _close(bm, ob):
    bm.to_mesh(ob.data); bm.free(); ob.data.update()

def taper(wmax, a=0.18, b=0.18, wmin=0.0012):
    return lambda u: wmin + (wmax - wmin) * smooth01(min(u / a, (1 - u) / b, 1.0))

def add_decals(objs):
    """sourcils, pli au-dessus de l'oeil, plis du froncement, traits des doigts :
    bandes lisses au-dessus de la surface (pas de dents de scie, pas de coque de contour)."""
    H = HEAD_C
    ob = objs['Head']; tree = _decal_tree(ob); bm, L = _open(ob)
    back = Vector((0, -1, 0)); Y = H.y + 3
    for s in (-1, 1):
        def x_of(u, s=s): return s * (BROW_X0 + (BROW_X1 - BROW_X0) * u)
        # sourcil creme : arc effile
        _stroke(bm, tree, ob.location, lambda u, s=s: Vector((x_of(u), Y, H.z + brow_zc(abs(x_of(u))))),
                lambda u: brow_w(BROW_X0 + (BROW_X1 - BROW_X0) * u), back, C['muzzle'], L)
        # pli fonce sous le sourcil
        def fold_c(u, s=s):
            uu = 0.08 + 0.88 * u; ax = BROW_X0 + (BROW_X1 - BROW_X0) * uu
            return Vector((s * ax, Y, H.z + brow_zc(ax) - brow_w(ax) - 0.011))
        _stroke(bm, tree, ob.location, fold_c, taper(0.0055, 0.3, 0.25), back, C['stripe'], L)
        # plis du froncement
        for (fx0, fz0), (fx1, fz1) in FURROWS:
            if s < 0 and fx0 == 0 and fx1 == 0:
                continue
            p0 = Vector((s * fx0, Y, H.z + fz0)); p1 = Vector((s * fx1, Y, H.z + fz1))
            _stroke(bm, tree, ob.location, lambda u, p0=p0, p1=p1: p0.lerp(p1, u), taper(0.0065, 0.25, 0.45),
                    back, C['stripe'], L, n=12)
    # 3 rayures du front : effilees au-dessus des sourcils, elles passent sur le crane
    d = Vector((0, -0.6, -0.8)).normalized(); E = Vector((0, 0.8, -0.6)); X = Vector((1, 0, 0))
    for xf, xb, wf in ((0.0, 0.0, 0.22), (0.075, 0.158, 0.20), (-0.075, -0.158, 0.20)):
        c = lambda u, xf=xf, xb=xb, wf=wf: H + X * (xf + (xb - xf) * u) + E * (wf + (-0.34 - wf) * u) - d * 3
        _stroke(bm, tree, ob.location, c, lambda u: 0.0015 + 0.0315 * smooth01(u / 0.35), d, C['stripe'], L, n=30)
    _close(bm, ob)
    # traits noirs entre les doigts, vus de face
    for tag in ('FL', 'FR', 'BL', 'BR'):
        side, end = ('L' if tag[1] == 'L' else 'R'), tag[0]
        P = leg_points(side, end); cx = P['low'].x
        ob = objs['Paw' + tag]; tree = _decal_tree(ob); bm, L = _open(ob)
        z0, z1 = (0.03, 0.165) if end == 'F' else (0.06, 0.17)
        for gx in (-0.11, 0.0, 0.11):
            c = lambda u, gx=gx: Vector((cx + gx * (1 + 0.12 * u), P['toe'].y + 3, z0 + (z1 - z0) * u))
            _stroke(bm, tree, ob.location, c, taper(0.0105, 0.2, 0.4), back, C['black'], L, n=18, lift=0.003)
        _close(bm, ob)


# ------------------------------------------------------------------ poudre de whey (apparition)
POWDER_COL = hexc('F3EEE4')
POWDER_SPOTS = [   # (origine du rayon, direction, rayon de l'amas)
    ((0.06, HEAD_C.y - 0.06, 4), (0, 0, -1), 0.15), ((-0.20, HEAD_C.y + 0.12, 4), (0, 0, -1), 0.10),
    ((0.24, 4, 1.24), (0, -1, 0), 0.08), ((-0.05, 4, HEAD_C.z + 0.24), (0, -1, 0), 0.07),
    ((0.12, 0.30, 4), (0, 0, -1), 0.16), ((-0.18, -0.30, 4), (0, 0, -1), 0.13), ((0.10, -0.78, 4), (0, 0, -1), 0.11),
    ((0.56, 0.48, 4), (0, 0, -1), 0.09), ((0.0, -1.06, 4), (0, 0, -1), 0.07),
]
POWDER_HIT = {'Head': 'Head', 'Muzzle': 'Head', 'Nose': 'Head', 'Body': None, 'Tail_01': 'Tail_01',
              'UpperLegFR': 'UpperLeg_FR', 'UpperLegFL': 'UpperLeg_FL'}

def build_powder(objs, rig, coll, mat):
    """Amas de poudre (meme maillage 'Powder', un os par amas). Visible seulement pendant Spawn :
    le jeu regle sa transparence (voir roblox/GingerSpawn.luau)."""
    import random
    random.seed(11)
    trees = {}
    for n in POWDER_HIT:
        ob = objs[n]; me = ob.data
        trees[n] = BVHTree.FromPolygons([v.co + ob.location for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
    bm = bmesh.new()
    cl = bm.loops.layers.float_color.new('Col'); dl = bm.verts.layers.deform.verify()
    bones = []
    for org, d, r in POWDER_SPOTS:
        org, d = Vector(org), Vector(d)
        best = None
        for n, tr in trees.items():
            hit, nor, *_ = tr.ray_cast(org, d)
            if hit is not None and (best is None or (hit - org).length < (best[0] - org).length):
                best = (hit, nor, n)
        if best is None:
            continue
        hit, nor, n = best
        bone = POWDER_HIT[n] or max(body_weights(hit).items(), key=lambda kv: kv[1])[0]
        if bone not in bones: bones.append(bone)
        bi = bones.index(bone)
        q = nor.to_track_quat('Z', 'Y')
        lumps = [(Vector((0, 0, 0)), r)] + [(Vector((math.cos(a) * r * 0.85, math.sin(a) * r * 0.85, 0)), r * random.uniform(0.35, 0.55))
                                            for a in (random.uniform(0, 6.28) + k * 2.1 for k in range(3))]
        for off, rr in lumps:
            res = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0)
            for v in res['verts']:
                lc = Vector((v.co.x * rr, v.co.y * rr, v.co.z * rr * 0.38 + rr * 0.12)) + off
                v.co = hit + q @ lc
                v[dl][bi] = 1.0
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.smooth = True
        for lp in f.loops: lp[cl] = POWDER_COL
    me = bpy.data.meshes.new('Powder'); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new('Powder', me); coll.objects.link(ob)
    for b in bones: ob.vertex_groups.new(name=b)
    piv = rig.data.bones['COG'].head_local.copy()
    me.transform(Matrix.Translation(-piv)); ob.location = piv
    ob.parent = rig; ob.modifiers.new('Armature', 'ARMATURE').object = rig
    at = me.color_attributes['Col']; me.color_attributes.active_color = at; me.attributes.active_color = at
    me.color_attributes.render_color_index = me.color_attributes.active_color_index
    me.materials.append(mat)
    ob.hide_render = True          # cache par defaut dans les rendus ; l'apercu d'apparition l'affiche
    return ob
