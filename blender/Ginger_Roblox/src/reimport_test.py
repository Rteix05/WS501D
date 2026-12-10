import bpy, sys, os
sys.path.insert(0, os.path.dirname(__file__))
OUT = sys.argv[sys.argv.index('--') + 1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(OUT, 'Ginger.glb'))
from render_views import setup_render, look
cam = setup_render((640, 540)); cam.data.ortho_scale = 4.6
sc = bpy.context.scene
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
look(cam, (-8.0, 8.5, 3.2), (0, 0.1, 1.05))
for name in ('Idle', 'PounceAttack'):
    arm.animation_data.action = bpy.data.actions[name]
    if bpy.data.actions[name].slots: arm.animation_data.action_slot = bpy.data.actions[name].slots[0]
    r = bpy.data.actions[name].frame_range
    sc.frame_set(int(r[0] + (r[1] - r[0]) * (0.0 if name == 'Idle' else 0.55)))
    sc.render.filepath = os.path.join(OUT, 'renders', 'reimport_%s.png' % name)
    bpy.ops.render.render(write_still=True)
print('ACTIONS', len(bpy.data.actions), 'MESH OBJS', sum(o.type == 'MESH' for o in bpy.data.objects))
