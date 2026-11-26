# Exporte la position à l'écran (0..1) de la tête de chaque perso, image par image.
import bpy, sys, json
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Vector
out = sys.argv[sys.argv.index("--") + 1]
sc = bpy.context.scene; data = {"shots": dict(sc["trailer_shots"]), "frames": {}}
for f in range(sc.frame_start, sc.frame_end + 1):
    sc.frame_set(f)
    d = {}
    for k in ['Duck', 'Cosmo', 'Banana', 'Vac']:
        o = bpy.data.objects['CTRL_' + k]
        p = world_to_camera_view(sc, sc.camera, o.matrix_world.translation + Vector((0, 0, 0.21 if k != 'Vac' else 0.32)))
        d[k] = [round(p.x, 4), round(1 - p.y, 4), round(p.z, 3)]
    data["frames"][f] = d
json.dump(data, open(out, "w"))
print("OK", out)
