import bpy, sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
from render_views import setup_render, look
OUT = sys.argv[sys.argv.index('--') + 1]; os.makedirs(OUT, exist_ok=True)
only = sys.argv[sys.argv.index('--') + 2].split(',') if len(sys.argv) > sys.argv.index('--') + 2 else None
sc = bpy.context.scene
cam = setup_render((300, 250))
try: sc.eevee.taa_render_samples = 8
except Exception: pass
# sol
if 'Ground' not in bpy.data.objects:
    bpy.ops.mesh.primitive_plane_add(size=12); g = bpy.context.object; g.name = 'Ground'
    m = bpy.data.materials.new('G'); bsdf = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Base Color'].default_value = (0.75, 0.78, 0.72, 1); g.data.materials.append(m)
cam.data.ortho_scale = 5.2
look(cam, (-9, 6.5, 4.0), (0, -0.1, 0.9))
rig = bpy.data.objects['GingerRig']
for act in bpy.data.actions:
    if only and act.name not in only: continue
    if act.name.startswith('Preview'): continue
    rig.animation_data.action = act
    if act.slots: rig.animation_data.action_slot = act.slots[0]
    f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
    for k in range(6):
        f = round(f0 + (f1 - f0) * k / 5) if not act.use_cyclic else round(f0 + (f1 - f0) * k / 6)
        sc.frame_set(f)
        sc.render.filepath = os.path.join(OUT, f'{act.name}_{k}.png')
        bpy.ops.render.render(write_still=True)
print('SHEET OK')
