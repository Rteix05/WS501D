"""Pot de whey generique (sans marque) pour l'apparition de GINGER : maillages, contours, rig, animation PotSpawn.
Style identique a Ginger : couleurs unies par face (sRGB brut dans COLOR_0), contour en coque inversee.
Le pot est centre en (0, 0, 0) dans son propre GLB ; dans la scene d'apercu il est pose derriere Ginger (POT_OFFSET)."""
import bpy, bmesh, math
from mathutils import Vector, Matrix, Euler, Quaternion
from ginger_geo import hexc, C, FPS, smooth01, interp

S = 1.3                                 # echelle du pot : plus grand que Ginger (il doit tenir dedans)
POT_OFFSET = Vector((0, -4.1, 0))       # position du pot par rapport a la racine de Ginger (derriere lui)
POT_REL = Matrix.Translation(POT_OFFSET)   # repere du pot dans le repere de Ginger (unites de Ginger) ; tourne si la map l'impose
# chute du pot (map) : None = le pot reste pose (Roblox). Sinon dict :
#   t0 = debut de la bascule, edge = bord du meuble (y, repere du pot, unites du rig), ground = sol (z),
#   land_y = ou il touche le sol, roll = distance roulee (vers +Y du pot), yaw = rotation pendant la chute (deg)
FALL = None
FLAKE_GROUND = 0.0                      # hauteur du sol ou retombent les flocons, dans le repere du pot
POT_LEN = 5.2                           # meme duree que l'animation Spawn de Ginger
T_POP = 1.6                             # le couvercle saute, Ginger jaillit
LID_LAND = Vector((2.75, 0.55, 0.0))    # ou retombe le couvercle (unites de dessin, hors de la paroi)

PC = dict(body=hexc('1C1C1E'), red=hexc('C8102E'), gold=hexc('D9A441'), white=hexc('FFFFFF'),
          powder=hexc('F3EEE4'), rim=hexc('2E2E31'), black=hexc('000000'))

R_OUT, R_NECK, R_IN = 1.12, 1.00, 0.94
Z_RIM, Z_NECK, Z_POWDER = 2.28, 2.10, 2.02
LID_Z0, LID_H, LID_R = 2.10, 0.42, 1.06

# bandes : (z0, z1, couleur) sur la paroi exterieure
BANDS = [(0.34, 0.84, 'red'), (0.88, 0.94, 'gold'), (0.12, 0.16, 'gold')]


def revolve(profile, n=56, close_top=True):
    """profile : liste (r, z) du centre du fond vers le haut ; le dernier point (0, z) ferme le dessus."""
    bm = bmesh.new()
    rings = []
    for r, z in profile:
        if r < 1e-6:
            rings.append([bm.verts.new((0, 0, z))])
        else:
            rings.append([bm.verts.new((r * math.sin(2 * math.pi * i / n), r * math.cos(2 * math.pi * i / n), z))
                          for i in range(n)])
    for a, b in zip(rings, rings[1:]):
        if len(a) == 1:
            for i in range(n): bm.faces.new((a[0], b[(i + 1) % n], b[i]))
        elif len(b) == 1:
            for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[0]))
        else:
            for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def body_profile():
    zs = sorted({0.0, 0.03, 0.12, 0.16, 0.34, 0.84, 0.88, 0.94, 1.2, 1.5, 1.8, 1.95})
    prof = [(0, 0)]
    for z in zs:
        if z == 0.0: r = 0.98
        elif z == 0.03: r = 1.07
        else: r = R_OUT - 0.02 * max(0, (0.25 - z) / 0.25) - 0.04 * smooth01((z - 1.75) / 0.25)
        prof.append((r, z))
    prof += [(1.04, 2.02), (R_NECK, Z_NECK), (R_NECK, Z_RIM - 0.03), (R_NECK - 0.02, Z_RIM), (R_IN + 0.02, Z_RIM),
             (R_IN, Z_RIM - 0.03), (R_IN, Z_POWDER), (0.6, Z_POWDER + 0.03), (0, Z_POWDER + 0.04)]
    return prof


def lid_profile():
    z0, h, r = LID_Z0, LID_H, LID_R
    return [(0, z0 + 0.04), (R_NECK - 0.01, z0 + 0.04), (R_NECK - 0.01, z0), (r - 0.03, z0), (r, z0 + 0.03),
            (r, z0 + 0.10), (r - 0.012, z0 + 0.12), (r, z0 + 0.14), (r, z0 + 0.21), (r - 0.012, z0 + 0.23),
            (r, z0 + 0.25), (r, z0 + h - 0.06), (r - 0.05, z0 + h - 0.01), (r - 0.12, z0 + h), (0, z0 + h)]


def paint_bm(bm, fn):
    cl = bm.loops.layers.float_color.get('Col') or bm.loops.layers.float_color.new('Col')
    for f in bm.faces:
        c = fn(f.calc_center_median(), f.normal)
        for lp in f.loops: lp[cl] = c


def body_col(c, n):
    r = math.hypot(c.x, c.y)
    if c.z > Z_POWDER - 0.01 and r < R_IN - 0.005:
        return PC['powder']
    if c.z > Z_RIM - 0.05 or (r < R_NECK - 0.01 and c.z > Z_NECK):
        return PC['rim']
    for z0, z1, k in BANDS:
        if z0 <= c.z <= z1 and r > 1.0:
            return PC[k]
    return PC['body']


def lid_col(c, n):
    z = c.z - LID_Z0
    if 0.10 < z < 0.25 and math.hypot(c.x, c.y) > LID_R - 0.02:
        return PC['rim']                     # stries du couvercle
    return PC['body']


def text_mesh(txt, size, z_base, col, r, lift=0.012, bold=0.012):
    """texte plat (police Blender libre) courbe sur le cylindre de rayon r, centre sur l'avant (+Y)."""
    cu = bpy.data.curves.new('T_' + txt, 'FONT'); cu.body = txt; cu.size = size
    cu.align_x = 'CENTER'; cu.extrude = 0.0; cu.offset = bold; cu.fill_mode = 'BOTH'
    ob = bpy.data.objects.new('T_' + txt, cu); bpy.context.scene.collection.objects.link(ob)
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
    bpy.data.objects.remove(ob); bpy.data.curves.remove(cu)
    bm = bmesh.new(); bm.from_mesh(me); bpy.data.meshes.remove(me)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if e.calc_length() > 0.04], cuts=2, use_grid_fill=True)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    for v in bm.verts:
        x, y, z = v.co
        a = x / r; rr = r + lift
        v.co = Vector((-rr * math.sin(a), rr * math.cos(a), z_base + y))   # vu de face (+Y), x du texte vers -X
    bm.normal_update()
    flip = [f for f in bm.faces if f.normal.dot(Vector((f.calc_center_median().x, f.calc_center_median().y, 0))) < 0]
    bmesh.ops.reverse_faces(bm, faces=flip)                              # lettres plates tournees vers l'exterieur
    paint_bm(bm, lambda c, n: col)
    return bm


def join_bm(dst, src):
    me = bpy.data.meshes.new('tmp'); src.to_mesh(me); src.free()
    dst.from_mesh(me); bpy.data.meshes.remove(me)


def outline(ob, w, mat_out, coll):
    me = ob.data.copy(); me.name = ob.name + '_Outline'
    bm = bmesh.new(); bm.from_mesh(me); bm.normal_update()
    for v in bm.verts: v.co += v.normal * w
    bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bm.to_mesh(me); bm.free()
    for a in list(me.color_attributes): me.color_attributes.remove(a)
    at = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER')
    for d in at.data: d.color = PC['black']
    me.color_attributes.active_color = at
    me.materials.clear(); me.materials.append(mat_out)
    o2 = bpy.data.objects.new(ob.name + '_Outline', me); coll.objects.link(o2)
    o2.parent = ob.parent; o2.location = ob.location
    for vg in ob.vertex_groups: o2.vertex_groups.new(name=vg.name).add(list(range(len(me.vertices))), 1.0, 'REPLACE')
    o2.modifiers.new('Armature', 'ARMATURE').object = ob.modifiers['Armature'].object
    return o2


def build_pot(mat, mat_out):
    coll = bpy.data.collections.new('WHEY_POT'); bpy.context.scene.collection.children.link(coll)
    # --- rig
    arm = bpy.data.armatures.new('WheyPotRig'); rig = bpy.data.objects.new('WheyPotRig', arm)
    coll.objects.link(rig); bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    def B(name, h, t, parent=None):
        eb = arm.edit_bones.new(name); eb.head = h; eb.tail = t
        if parent: eb.parent = arm.edit_bones[parent]
    B('PotRoot', (0, 0, 0), (0, 0.4, 0)); B('PotBody', (0, 0, 0), (0, 0, 1.0), 'PotRoot')
    B('PotLid', (0, 0, LID_Z0 * S), (0, 0, (LID_Z0 + 0.4) * S), 'PotBody')
    bpy.ops.object.mode_set(mode='OBJECT')
    for pb in rig.pose.bones: pb.rotation_mode = 'QUATERNION'
    # --- corps (+ textes) et couvercle
    bm = revolve(body_profile()); paint_bm(bm, body_col)
    for txt, size, zb, col in (('PROTEIN', 0.25, 1.00, PC['white']), ('WHEY', 0.46, 1.24, PC['white']),
                               ('100%', 0.20, 1.72, PC['gold'])):
        join_bm(bm, text_mesh(txt, size, zb, col, R_OUT - 0.005))
    bmesh.ops.scale(bm, vec=(S, S, S), verts=bm.verts)
    me = bpy.data.meshes.new('PotBody'); bm.to_mesh(me); bm.free()
    body = bpy.data.objects.new('PotBody', me); coll.objects.link(body)
    bm = revolve(lid_profile()); paint_bm(bm, lid_col); bmesh.ops.scale(bm, vec=(S, S, S), verts=bm.verts)
    me = bpy.data.meshes.new('PotLid'); bm.to_mesh(me); bm.free()
    lid = bpy.data.objects.new('PotLid', me); coll.objects.link(lid)
    objs = {'PotBody': (body, 'PotBody', Vector((0, 0, 0))), 'PotLid': (lid, 'PotLid', Vector((0, 0, LID_Z0 * S)))}
    outs = {}
    for name, (ob, bone, piv) in objs.items():
        for p in ob.data.polygons: p.use_smooth = True
        ob.data.materials.append(mat)
        at = ob.data.color_attributes['Col']; ob.data.color_attributes.active_color = at; ob.data.attributes.active_color = at
        ob.data.color_attributes.render_color_index = ob.data.color_attributes.active_color_index
        for uv in list(ob.data.uv_layers): ob.data.uv_layers.remove(uv)      # UV du texte : inutiles
        ob.data.transform(Matrix.Translation(-piv)); ob.location = piv
        ob.parent = rig
        ob.vertex_groups.new(name=bone).add(list(range(len(ob.data.vertices))), 1.0, 'REPLACE')
        ob.modifiers.new('Armature', 'ARMATURE').object = rig
    # contour : corps sans les textes (plats, colles a la paroi) -> on part de la coque du profil seul
    tmp = revolve(body_profile()); bmesh.ops.scale(tmp, vec=(S, S, S), verts=tmp.verts); me = bpy.data.meshes.new('PotBodyHull'); tmp.to_mesh(me); tmp.free()
    hull_src = bpy.data.objects.new('PotBodyHull', me); coll.objects.link(hull_src)
    hull_src.parent = rig; hull_src.vertex_groups.new(name='PotBody').add(list(range(len(me.vertices))), 1.0, 'REPLACE')
    hull_src.modifiers.new('Armature', 'ARMATURE').object = rig
    o = outline(hull_src, 0.035, mat_out, coll); o.name = 'PotBody_Outline'; o.data.name = 'PotBody_Outline'
    bpy.data.objects.remove(hull_src); outs['PotBody_Outline'] = o
    outs['PotLid_Outline'] = outline(lid, 0.03, mat_out, coll)
    return rig, {k: v[0] for k, v in objs.items()}, outs, coll


# ------------------------------------------------------------------ animation PotSpawn (armature : pot en 0)
def pot_pose(t):
    """(matrice du corps, position + rotation du couvercle) en espace armature."""
    T = T_POP
    # tremblement de plus en plus fort, petits sauts, puis recul quand Ginger jaillit, amorti
    A = 2.0 + 7.0 * smooth01(t / T)
    if t < T:
        ax = A * math.sin(2 * math.pi * 5.5 * t); ay = A * math.sin(2 * math.pi * 5.5 * t + 1.4)
        hop = 0.06 * smooth01(t / T) * max(0.0, math.sin(2 * math.pi * 3.0 * t)) ** 4
        bz = hop
    else:
        u = t - T
        damp = math.exp(-4.0 * u)
        ax = -7.0 * damp * math.cos(2 * math.pi * 3.0 * u); ay = 3.0 * damp * math.sin(2 * math.pi * 3.0 * u)
        bz = -0.07 * damp * max(0.0, math.cos(2 * math.pi * 2.5 * u))
    bz += R_OUT * math.sin(math.radians(math.hypot(ax, ay)))      # penche sur un bord sans s'enfoncer dans le sol
    Mb = Matrix.Translation((0, 0, bz * S)) @ Euler((math.radians(ax), math.radians(ay), 0), 'XYZ').to_matrix().to_4x4()
    if FALL and t >= FALL['t0']:
        Mb = fall_matrix(t)
    # couvercle : cliquette, puis saute tout droit, bascule seulement une fois au-dessus du bord,
    # part sur le cote (+X, loin du chemin de Ginger) et retombe a l'envers hors de la paroi
    if t < T:
        k = smooth01(t / T)
        lp = Vector((0, 0, LID_Z0 + 0.035 * k * max(0.0, math.sin(2 * math.pi * 8 * t)))); lr = Euler((0, math.radians(4 * k * math.sin(2 * math.pi * 7 * t)), 0))
        return Mb, lp * S, lr, True
    D = 0.85
    s = min(1.0, (t - T) / D)
    land = LID_LAND + Vector((0, 0, LID_H))                      # a l'envers : le pivot est en haut (LID_LAND.z = sol)
    side = smooth01((s - 0.04) / 0.55)                           # file vite sur le cote (Ginger sort juste apres)
    up = 1 - (1 - min(1.0, s / 0.40)) ** 2                       # montee rapide
    fall = smooth01((s - 0.40) / 0.60) ** 1.6                    # puis chute
    z = LID_Z0 + 1.2 * up - (LID_Z0 + 1.2 - land.z) * fall
    lp = Vector((land.x * side, land.y * side, z))
    ry = math.radians(540 * smooth01((s - 0.22) / 0.70))         # bascule apres avoir quitte le bord
    rz = math.radians(40 * s)
    if t > T + D:
        u = t - T - D
        wob = 6 * math.sin(2 * math.pi * 3 * u) * math.exp(-4 * u)
        lp = land + Vector((0, 0, 0.14 * abs(math.sin(2 * math.pi * 2.2 * u)) * math.exp(-5 * u) + LID_R * math.sin(math.radians(abs(wob)))))
        ry = math.radians(540 + wob); rz = math.radians(40)
    return Mb, lp * S, Euler((0, ry, rz), 'XYZ'), False


G_POT = 9.8 / 0.12                     # gravite en unites du rig (pot a l'echelle 0,12 dans la map)

def fall_matrix(t):
    """Le pot bascule par-dessus le bord du meuble, tombe en tournant, touche le sol couche et roule vers +Y."""
    F = FALL; R = R_OUT * S; C0 = Vector((0, 0, 1.40 * S))       # centre de masse (repere du pot debout)
    E = Vector((0, F['edge'], 0))
    T_TIP = 0.32; TH0 = math.radians(66)
    tau = t - F['t0']
    def tip(a):
        return Matrix.Translation(E) @ Matrix.Rotation(-a, 4, 'X') @ Matrix.Translation(-E)
    if tau < T_TIP:                                               # bascule autour du bord (accelere)
        return tip(TH0 * (tau / T_TIP) ** 2)
    M0 = tip(TH0); c0 = M0 @ C0
    # chute libre du centre jusqu'au contact (couche : centre a R du sol)
    land = Vector((0, F['land_y'], F['ground'] + R))
    vz0 = 2.2; dz = land.z - c0.z
    tf = (vz0 + math.sqrt(vz0 * vz0 - 2 * G_POT * dz)) / G_POT
    yaw = math.radians(F.get('yaw', 90))
    if tau < T_TIP + tf:
        u = (tau - T_TIP) / tf
        c = Vector((0, c0.y + (land.y - c0.y) * (1 - (1 - u) ** 3.0), c0.z + vz0 * (tau - T_TIP) - 0.5 * G_POT * (tau - T_TIP) ** 2))
        a = TH0 + (math.pi / 2 - TH0) * smooth01(u)
        R3 = Matrix.Rotation(yaw * smooth01(u), 4, 'Z') @ Matrix.Rotation(-a, 4, 'X')
        return Matrix.Translation(c) @ R3 @ Matrix.Translation(-C0)
    # au sol : petit rebond puis roule vers +Y en ralentissant (sans glisser : angle = distance / rayon)
    tr = tau - T_TIP - tf
    DUR = F.get('roll_t', 1.6)
    k = min(1.0, tr / DUR); d = F['roll'] * (1 - (1 - k) ** 2)
    hop = 0.35 * abs(math.sin(math.pi * min(1.0, tr / 0.22))) * math.exp(-6 * tr) if tr < 0.22 else 0.0
    c = land + Vector((0, d, hop))
    R3 = Matrix.Rotation(-d / R, 4, 'X') @ Matrix.Rotation(yaw, 4, 'Z') @ Matrix.Rotation(-math.pi / 2, 4, 'X')
    return Matrix.Translation(c) @ R3 @ Matrix.Translation(-C0)


def bake_pot(rig):
    rig.animation_data_create()
    act = bpy.data.actions.new('PotSpawn'); act.use_fake_user = True; act.use_frame_range = True
    rig.animation_data.action = act
    n = int(round(POT_LEN * FPS))
    pbB, pbL = rig.pose.bones['PotBody'], rig.pose.bones['PotLid']
    restL = pbL.bone.matrix_local.to_3x3().to_4x4()
    prev = {}
    for f in range(n + 1):
        Mb, lp, lr, attached = pot_pose(f / FPS)
        pbB.matrix = Mb @ pbB.bone.matrix_local
        bpy.context.view_layer.update()
        if attached:
            Ml = Mb @ Matrix.Translation(lp) @ lr.to_matrix().to_4x4() @ restL
        else:
            Ml = Matrix.Translation(lp) @ lr.to_matrix().to_4x4() @ restL
        pbL.matrix = Ml
        bpy.context.view_layer.update()
        for pb in (pbB, pbL, rig.pose.bones['PotRoot']):
            q = pb.rotation_quaternion.copy()
            if pb.name in prev and prev[pb.name].dot(q) < 0:
                q.negate(); pb.rotation_quaternion = q
            prev[pb.name] = q
            pb.keyframe_insert('rotation_quaternion', frame=f, group=pb.name)
            pb.keyframe_insert('location', frame=f, group=pb.name)
    act.frame_range = (0, n)
    return act


# ----------------------------------------------------------------- poudre qui vole et reste au sol
PUFFS = (2.90, 3.20, 3.50, 3.80)      # Ginger se secoue : a chaque coup, des flocons partent (cf. ginger_lib.SP_SHAKE)
FLAKES_PER_PUFF = 4
GRAV = 16.0                            # studs/s2 (un peu plus lent que la vraie gravite : plus lisible)

def add_flakes(prig, grig, mat, coll):
    """Flocons de poudre : caches dans le corps de Ginger, ils partent quand il se secoue, volent en tournant,
    retombent a plat au sol et y restent. Os Flake_xx (enfants de PotRoot), cles ajoutees a l'action PotSpawn.
    Pas d'echelle animee (Roblox ne la lit pas) : avant de partir, chaque flocon suit l'interieur du corps."""
    flakes, inside, n = flake_paths(prig, grig, bpy.data.actions['Spawn'])
    make_flake_rig(prig, flakes, mat, coll)
    key_flakes(prig, flakes, inside, n)
    return bpy.data.objects['PowderFlakes']

def flake_paths(prig, grig, gact):
    import random
    rnd = random.Random(7)
    sc = bpy.context.scene
    n = int(round(POT_LEN * FPS))
    assert abs(PUFFS[0] - 2.90) < 1e-6
    old = grig.animation_data.action; grig.animation_data.action = gact
    Pinv = prig.matrix_world.inverted()
    inside = []                                          # position dans le corps de Ginger, par image (repere du pot)
    for f in range(n + 1):
        sc.frame_set(f)
        pbs = grig.pose.bones; W = grig.matrix_world
        a = W @ pbs['Spine_01'].head; b = W @ pbs['Spine_02'].head
        inside.append((Pinv @ a, Pinv @ b))
    grig.animation_data.action = old
    flakes = []
    k = 0
    for pt in PUFFS:
        for j in range(FLAKES_PER_PUFF):
            side = 1 if (k % 2 == 0) else -1
            tr = pt + rnd.uniform(-0.04, 0.06)
            u = rnd.uniform(0.15, 0.85)
            v = Vector((side * rnd.uniform(2.2, 4.2), rnd.uniform(-1.2, 1.2), rnd.uniform(2.0, 3.6)))
            ax = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), 0)).normalized()
            spin = rnd.uniform(1.5, 3.0) * 2 * math.pi * rnd.choice((-1, 1))
            r = rnd.uniform(0.07, 0.12)
            fi = min(n, int(round(tr * FPS)))
            a, b = inside[fi]
            p0 = a.lerp(b, u) + Vector((side * 0.18, 0, 0.05))
            h = 0.30 * r + FLAKE_GROUND                     # demi-epaisseur du flocon pose (sur le sol)
            # temps de vol : z(t) = p0.z + v.z t - g t2/2 = h
            A, B_, Cc = -GRAV / 2, v.z, p0.z - h
            tl = (-B_ - math.sqrt(B_ * B_ - 4 * A * Cc)) / (2 * A)
            landp = p0 + Vector((v.x * tl, v.y * tl, 0)); landp.z = h
            flakes.append(dict(name='Flake_%02d' % k, tr=tr, u=u, p0=p0, v=v, tl=tl, land=landp, ax=ax, spin=spin, r=r))
            k += 1
    return flakes, inside, n

def make_flake_rig(prig, flakes, mat, coll):
    import random
    rnd = random.Random(11)
    # --- os (repos = position au sol)
    bpy.context.view_layer.objects.active = prig
    bpy.ops.object.mode_set(mode='EDIT')
    arm = prig.data
    for fl in flakes:
        eb = arm.edit_bones.new(fl['name']); eb.head = fl['land']; eb.tail = fl['land'] + Vector((0, 0, 0.2))
        eb.parent = arm.edit_bones['PotRoot']
    bpy.ops.object.mode_set(mode='OBJECT')
    # --- maillage : chaque flocon = petit amas de boules aplaties
    bm = bmesh.new(); dl = bm.verts.layers.deform.verify(); cl = bm.loops.layers.float_color.new('Col')
    gi = {}
    for i, fl in enumerate(flakes):
        gi[fl['name']] = i
        for c in range(3):
            off = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), 0)) * fl['r'] * 0.6 if c else Vector()
            rr = fl['r'] * (1.0 if c == 0 else rnd.uniform(0.5, 0.75))
            res = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=rr)
            for vv in res['verts']:
                vv.co = Vector((vv.co.x, vv.co.y, vv.co.z * 0.30)) + off + fl['land']
                vv[dl][i] = 1.0
    for f in bm.faces:
        for lp in f.loops: lp[cl] = PC['powder']
    me = bpy.data.meshes.new('PowderFlakes'); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    ob = bpy.data.objects.new('PowderFlakes', me); coll.objects.link(ob)
    for fl in flakes: ob.vertex_groups.new(name=fl['name'])
    ob.parent = prig; ob.modifiers.new('Armature', 'ARMATURE').object = prig
    at = me.color_attributes['Col']; me.color_attributes.active_color = at; me.attributes.active_color = at
    me.color_attributes.render_color_index = me.color_attributes.active_color_index
    me.materials.append(mat)

def key_flakes(prig, flakes, inside, n):
    for fl in flakes:
        pb = prig.pose.bones[fl['name']]; pb.rotation_mode = 'QUATERNION'
        restR = pb.bone.matrix_local.to_3x3().to_4x4()
        prev = None
        for f in range(n + 1):
            t = f / FPS
            if t < fl['tr']:
                a, b = inside[f]; pos = a.lerp(b, fl['u']); rot = Matrix.Identity(4)
            else:
                tt = t - fl['tr']
                if tt < fl['tl']:
                    pos = fl['p0'] + fl['v'] * tt + Vector((0, 0, -GRAV / 2 * tt * tt))
                    rot = Matrix.Rotation(fl['spin'] * (1 - tt / fl['tl']), 4, fl['ax'])   # arrive a plat
                else:
                    pos = fl['land'].copy(); rot = Matrix.Identity(4)
            pb.matrix = Matrix.Translation(pos) @ rot @ restR
            q = pb.rotation_quaternion.copy()
            if prev is not None and prev.dot(q) < 0: q.negate(); pb.rotation_quaternion = q
            prev = q
            pb.keyframe_insert('rotation_quaternion', frame=f, group=pb.name)
            pb.keyframe_insert('location', frame=f, group=pb.name)
