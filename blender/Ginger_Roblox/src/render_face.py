import bpy, sys, os
sys.path.insert(0, os.path.dirname(__file__))
from render_views import setup_render, look
OUT = sys.argv[sys.argv.index('--') + 1]
cam = setup_render((600, 500)); bpy.data.objects['GingerRig'].data.pose_position = 'REST'
for name, pos in (('face_front', (0, 12, 1.5)), ('face_34', (-6, 9, 2.2))):
    cam.data.ortho_scale = 1.9; look(cam, pos, (0, 1.2, 1.5))
    bpy.context.scene.render.filepath = os.path.join(OUT, name + '.png'); bpy.ops.render.render(write_still=True)
