"""Pot de whey generique (sans marque) pour l'apparition de GINGER : maillages, contours, rig, animation PotSpawn.
Style identique a Ginger : couleurs unies par face (sRGB brut dans COLOR_0), contour en coque inversee.
Le pot est centre en (0, 0, 0) dans son propre GLB ; dans la scene d'apercu il est pose derriere Ginger (POT_OFFSET)."""
import bpy, bmesh, math
from mathutils import Vector, Matrix, Euler, Quaternion
from ginger_geo import hexc, C, FPS, smooth01, interp

S = 1.3                                 # echelle du pot : plus grand que Ginger (il doit tenir dedans)
POT_OFFSET = Vector((0, -3.3, 0))       # position du pot par rapport a la racine de Ginger (derriere lui)
POT_LEN = 3.6                           # meme duree que l'animation Spawn de Ginger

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
    # tremblement de plus en plus fort, petits sauts, puis recul quand Ginger jaillit, amorti
    A = 2.0 + 7.0 * smooth01(t / 1.0)
    if t < 1.0:
        ax = A * math.sin(2 * math.pi * 5.5 * t); ay = A * math.sin(2 * math.pi * 5.5 * t + 1.4)
        hop = 0.06 * smooth01(t) * max(0.0, math.sin(2 * math.pi * 3.0 * t)) ** 4
        bz = hop
    else:
        u = t - 1.0
        damp = math.exp(-4.0 * u)
        ax = -7.0 * damp * math.cos(2 * math.pi * 3.0 * u); ay = 3.0 * damp * math.sin(2 * math.pi * 3.0 * u)
        bz = -0.07 * damp * max(0.0, math.cos(2 * math.pi * 2.5 * u))
    Mb = Matrix.Translation((0, 0, bz * S)) @ Euler((math.radians(ax), math.radians(ay), 0), 'XYZ').to_matrix().to_4x4()
    # couvercle : cliquette, saute a 1,0 s, tourne et retombe a l'envers a cote du pot, petit rebond
    if t < 1.0:
        k = smooth01(t / 1.0)
        lp = Vector((0, 0, LID_Z0 + 0.035 * k * max(0.0, math.sin(2 * math.pi * 8 * t)))); lr = Euler((0, math.radians(4 * k * math.sin(2 * math.pi * 7 * t)), 0))
        return Mb, lp * S, lr, True
    s = min(1.0, (t - 1.0) / 0.85)
    land = Vector((1.85, 0.55, LID_H))
    lp = Vector((0, 0, LID_Z0)).lerp(land, s) + Vector((0, 0, 3.2 * s * (1 - s) * 1.6))
    rx = math.radians(540 * smooth01(s)); rz = math.radians(70 * s)
    if t > 1.85:
        u = t - 1.85
        lp = land + Vector((0, 0, 0.14 * abs(math.sin(2 * math.pi * 2.2 * u)) * math.exp(-5 * u)))
        rx = math.radians(540 + 6 * math.sin(2 * math.pi * 3 * u) * math.exp(-4 * u)); rz = math.radians(70)
    return Mb, lp * S, Euler((rx, 0, rz), 'XYZ'), False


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
