"""Apercu de l'apparition : le pot tremble, le couvercle saute, Ginger jaillit, atterrit et se secoue.
blender -b ginger.blend --python preview_spawn.py -- <dossier_frames>"""
import bpy, sys, os, json
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view
sys.path.insert(0, os.path.dirname(__file__))
import ginger_lib as G, whey_pot as WP
from render_views import setup_render, look
from transitions import POWDER_FADE

OUT = sys.argv[sys.argv.index('--') + 1]; os.makedirs(OUT, exist_ok=True)
FPS = 30
sc = bpy.context.scene
cam = setup_render((960, 600))
try: sc.eevee.taa_render_samples = 8
except Exception: pass
for o in bpy.data.objects:                         # pot et poudre visibles ici
    if o.name == 'Powder' or any(c.name == 'WHEY_POT' for c in o.users_collection): o.hide_render = False
if 'Ground' not in bpy.data.objects:
    bpy.ops.mesh.primitive_plane_add(size=40); g = bpy.context.object; g.name = 'Ground'
    m = bpy.data.materials.new('G'); b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    b.inputs['Base Color'].default_value = (0.62, 0.70, 0.55, 1); g.data.materials.append(m)
cam.data.ortho_scale = 12.5
look(cam, (-12, 2.5, 5.4), (0.4, -2.3, 2.7))
rig = bpy.data.objects['GingerRig']; prig = bpy.data.objects['WheyPotRig']; powder = bpy.data.objects['Powder']
rig.animation_data.action = bpy.data.actions['Spawn']; prig.animation_data.action = bpy.data.actions['PotSpawn']
idle = bpy.data.actions['Idle']
L = G.SPAWN_LEN; HOLD = 0.6
frames = []
for fi in range(int((L + HOLD) * FPS)):
    T = fi / FPS
    if T <= L:
        rig.animation_data.action = bpy.data.actions['Spawn']; sc.frame_set(int(round(T * G.FPS)))
    else:                                          # le pot garde sa derniere pose, Ginger repasse en Idle
        prig.animation_data.action = None
        rig.animation_data.action = idle; sc.frame_set(int(round((T - L) * G.FPS)))
    powder.hide_render = T > (POWDER_FADE[0] + POWDER_FADE[1]) / 2
    bpy.context.view_layer.update()
    rec = dict(f=fi, T=T, anim='Spawn' if T <= L else 'Idle', t=T if T <= L else T - L,
               label='Spawn  (pot de whey)' if T <= L else 'Spawn -> Idle')
    def scr(pt):
        v = world_to_camera_view(sc, cam, pt)
        return [v.x, 1 - v.y, pt.z]
    W = rig.matrix_world; pbs = rig.pose.bones
    for leg in ('FL', 'FR', 'BL', 'BR'):
        rec['toe_' + leg] = scr(W @ pbs['Paw_' + leg].tail)
        rec['paw_' + leg] = scr(W @ pbs['Paw_' + leg].head.lerp(pbs['Paw_' + leg].tail, 0.6))
    rec['head'] = scr(W @ pbs['Head'].head.lerp(pbs['Head'].tail, 0.9))
    rec['muzzle'] = scr(W @ pbs['Jaw'].tail)
    rec['chest'] = scr(W @ pbs['Spine_02'].head)
    rec['rump'] = scr(W @ pbs['Pelvis'].tail)
    rec['pot_rim'] = scr(WP.POT_OFFSET + Vector((0, 0, WP.Z_RIM * WP.S)))
    rec['pot_base'] = scr(WP.POT_OFFSET + Vector((0, WP.R_OUT * WP.S * 0.8, 0.05)))
    frames.append(rec)
    sc.render.filepath = os.path.join(OUT, 'f_%04d.png' % fi)
    bpy.ops.render.render(write_still=True)
json.dump(dict(fps=FPS, px_per_stud=sc.render.resolution_x / cam.data.ortho_scale,
               res=[sc.render.resolution_x, sc.render.resolution_y], frames=frames),
          open(os.path.join(OUT, 'frames.json'), 'w'))
print('SPAWN PREVIEW OK', len(frames))
