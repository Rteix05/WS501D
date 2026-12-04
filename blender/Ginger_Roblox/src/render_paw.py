import bpy, sys, os
sys.path.insert(0, os.path.dirname(__file__))
from render_views import setup_render, look
OUT = sys.argv[sys.argv.index('--') + 1]
cam = setup_render((500, 420)); bpy.data.objects['GingerRig'].data.pose_position = 'REST'
for name, pos, tgt in (('paw_front', (0.5, 10, 0.35), (0.5, 0.6, 0.3)), ('paw_34', (5, 8, 2.5), (0.5, 0.6, 0.3)),
                       ('paw_side', (10, 0.6, 0.35), (0.5, 0.6, 0.3)), ('paw_under', (0.5, 0.6, -10), (0.5, 0.6, 0.0))):
    cam.data.ortho_scale = 1.3; look(cam, pos, tgt)
    if name == 'paw_under': cam.location = (0.5, 0.62, -6); cam.rotation_euler = (3.14159, 0, 3.14159)
    bpy.context.scene.render.filepath = os.path.join(OUT, name + '.png'); bpy.ops.render.render(write_still=True)
