"""Rend les 6 vues de reference (pose de repos). blender -b ginger.blend --python render_views.py -- <out>"""
import bpy, sys, os, math
from mathutils import Vector
OUT = sys.argv[sys.argv.index('--') + 1]
sc = bpy.context.scene

def setup_render(res=(640, 540)):
    sc.render.engine = 'BLENDER_EEVEE'
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.resolution_percentage = 100
    sc.render.film_transparent = False
    sc.view_settings.view_transform = 'Standard'
    if not sc.world:
        sc.world = bpy.data.worlds.new('W')
    w = sc.world; w.use_nodes = True if hasattr(w, 'use_nodes') else None
    bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND')
    bg.inputs[0].default_value = (1, 1, 1, 1); bg.inputs[1].default_value = 0.85
    if 'Sun' not in bpy.data.objects:
        sun = bpy.data.objects.new('Sun', bpy.data.lights.new('Sun', 'SUN'))
        sun.data.energy = 2.2; sun.rotation_euler = (math.radians(40), math.radians(10), math.radians(30))
        sc.collection.objects.link(sun)
    if 'Cam' not in bpy.data.objects:
        cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam'))
        sc.collection.objects.link(cam)
    cam = bpy.data.objects['Cam']; cam.data.type = 'ORTHO'
    # le pot de whey et la poudre ne servent qu'a l'apparition : caches dans les rendus de reference
    for o in bpy.data.objects:
        if o.name == 'Powder' or any(c.name == 'WHEY_POT' for c in o.users_collection):
            o.hide_render = True
    sc.camera = cam
    return cam

def look(cam, pos, target, up=(0, 0, 1)):
    pos, target = Vector(pos), Vector(target)
    d = (target - pos).normalized()
    cam.location = pos
    cam.rotation_euler = d.to_track_quat('-Z', 'Y' if Vector(up).z > 0.5 else 'Y').to_euler()
    if Vector(up).z < 0.5:   # vue de dessus, tete en haut de l'image
        cam.rotation_euler = (0, 0, 0)

VIEWS = {
    'front': ((0, 12, 1.1), 4.2),
    'three_quarter': ((-8.0, 8.5, 3.2), 4.6),
    'left': ((-12, 0, 1.1), 5.0),
    'right': ((12, 0, 1.1), 5.0),
    'back': ((0, -12, 1.1), 4.2),
    'top': ((0, 0, 14), 5.0),
}

if __name__ == '__main__':
    cam = setup_render()
    rig = bpy.data.objects['GingerRig']
    rig.data.pose_position = 'REST'
    target = Vector((0, 0.1, 1.05))
    for name, (pos, scale) in VIEWS.items():
        cam.data.ortho_scale = scale
        if name == 'top':
            cam.location = (0, 0.0, 14); cam.rotation_euler = (0, 0, 0)
        else:
            look(cam, pos, target)
        sc.render.filepath = os.path.join(OUT, 'view_%s.png' % name)
        bpy.ops.render.render(write_still=True)
    print('VIEWS OK')
