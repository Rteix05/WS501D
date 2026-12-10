"""Rend la sequence d'apercu (toutes les animations + transitions melangees) et exporte
les positions ecran des pattes/tete pour dessiner les effets visuels par-dessus.
blender -b ginger.blend --python preview_sequence.py -- <dossier_frames>"""
import bpy, sys, os, json, math
from mathutils import Vector, Quaternion
from bpy_extras.object_utils import world_to_camera_view
sys.path.insert(0, os.path.dirname(__file__))
import ginger_lib as G
from render_views import setup_render, look
from transitions import SEQUENCE

OUT = sys.argv[sys.argv.index('--') + 1]; os.makedirs(OUT, exist_ok=True)
FPS = 30
sc = bpy.context.scene
cam = setup_render((960, 600))
try: sc.eevee.taa_render_samples = 8
except Exception: pass
if 'Ground' not in bpy.data.objects:
    bpy.ops.mesh.primitive_plane_add(size=30); g = bpy.context.object; g.name = 'Ground'
    m = bpy.data.materials.new('G'); b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    b.inputs['Base Color'].default_value = (0.62, 0.70, 0.55, 1); g.data.materials.append(m)
cam.data.ortho_scale = 6.4
look(cam, (-9, 6.5, 4.0), (0, -0.2, 0.9))
rig = bpy.data.objects['GingerRig']
rig.animation_data.action = None
FN = {n: (f, d, loop) for n, f, d, loop in G.ANIMS}

def sample(name, t):
    f, d, loop = FN[name]
    t = (t % d) if loop else min(t, d)
    return f(t)

def blend_apply(PA, PB, w):
    qa, qb = G.pose_to_quats(rig, PA), G.pose_to_quats(rig, PB)
    for pb in rig.pose.bones:
        a, b = qa[pb.name], qb[pb.name]
        if a.dot(b) < 0: b = -b
        pb.rotation_quaternion = a.slerp(b, w)
        sa, sb = Vector(PA.scale.get(pb.name, (1, 1, 1))), Vector(PB.scale.get(pb.name, (1, 1, 1)))
        pb.scale = sa.lerp(sb, w)
        pb.location = (0, 0, 0)
    ca, cb = G.cog_local(rig, PA), G.cog_local(rig, PB)
    rig.pose.bones['COG'].location = ca.lerp(cb, w)

# timeline : (debut, nom, duree jouee, transition)
timeline, t0 = [], 0.0
for name, play, trans in SEQUENCE:
    timeline.append((t0, name, play, trans)); t0 += play
total = t0
frames = []
n = int(total * FPS)
for fi in range(n):
    T = fi / FPS
    k = max(i for i, e in enumerate(timeline) if e[0] <= T + 1e-9)
    start, name, play, trans = timeline[k]
    tl = T - start
    PB = sample(name, tl)
    w, label = 1.0, name
    if k > 0 and trans > 0 and tl < trans:
        ps, pn, pp, _ = timeline[k - 1]
        PA = sample(pn, T - ps)
        w = G.smooth01(tl / trans)
        label = '%s -> %s  (fondu %.2f s)' % (pn, name, trans)
        blend_apply(PA, PB, w)
    else:
        blend_apply(PB, PB, 1.0)
    bpy.context.view_layer.update()
    rec = dict(f=fi, T=T, anim=name, t=tl, label=label)
    def scr(pt):
        v = world_to_camera_view(sc, cam, rig.matrix_world @ pt)
        return [v.x, 1 - v.y, (rig.matrix_world @ pt).z]
    pbs = rig.pose.bones
    for leg in ('FL', 'FR', 'BL', 'BR'):
        rec['toe_' + leg] = scr(pbs['Paw_' + leg].tail)
        rec['paw_' + leg] = scr(pbs['Paw_' + leg].head.lerp(pbs['Paw_' + leg].tail, 0.6))
    rec['head'] = scr(pbs['Head'].head.lerp(pbs['Head'].tail, 0.9))
    rec['muzzle'] = scr(pbs['Jaw'].tail)
    rec['chest'] = scr(pbs['Spine_02'].tail)
    rec['rump'] = scr(pbs['Pelvis'].tail)
    frames.append(rec)
    sc.render.filepath = os.path.join(OUT, 'f_%04d.png' % fi)
    bpy.ops.render.render(write_still=True)
px_per_stud = sc.render.resolution_x / cam.data.ortho_scale
json.dump(dict(fps=FPS, px_per_stud=px_per_stud, res=[sc.render.resolution_x, sc.render.resolution_y],
               frames=frames), open(os.path.join(OUT, 'frames.json'), 'w'))
print('PREVIEW OK', n)
