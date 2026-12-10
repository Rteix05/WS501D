import bpy, sys, os
sys.path.insert(0, os.path.dirname(__file__))
from render_views import setup_render, look
OUT = sys.argv[sys.argv.index('--') + 1]
cam = setup_render((1000, 700)); bpy.data.objects['GingerRig'].data.pose_position = 'REST'
for name, sc, pos, tgt in (('close_face', 0.95, (0, 10, 1.30), (0, 0.9, 1.30)),
                           ('close_paws', 1.5, (0, 10, 0.25), (0, 0.6, 0.20)),
                           ('close_low', 1.9, (0, 9, -0.3), (0, 0.6, 0.9))):
    cam.data.ortho_scale = sc; look(cam, pos, tgt)
    bpy.context.scene.render.filepath = os.path.join(OUT, name + '.png'); bpy.ops.render.render(write_still=True)
