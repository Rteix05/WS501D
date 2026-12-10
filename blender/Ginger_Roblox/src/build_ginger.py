"""Construit GINGER, sauve ginger.blend, exporte Ginger.glb et rend les 6 vues.
Lancement : blender -b --factory-startup --python build_ginger.py -- <dossier_sortie>"""
import bpy, sys, os, math, importlib
from mathutils import Vector
sys.path.insert(0, os.path.dirname(__file__))
import ginger_lib as G
importlib.reload(G)

OUT = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else os.path.dirname(os.path.dirname(__file__))
os.makedirs(os.path.join(OUT, 'renders'), exist_ok=True)

# ---------- scene vide
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.render.fps = G.FPS
coll = bpy.data.collections.new('GINGER'); sc.collection.children.link(coll)

objs, eyes, ears = G.build_meshes(coll)
rig = G.build_armature(coll, eyes, ears)
mat, mat_out = G.materials()
for ob in objs.values():
    ob.data.materials.append(mat)
G.skin(objs, rig)
G.set_pivots(objs, rig)
outs = G.make_outlines(objs, coll, mat_out)
G.add_decals(objs)
powder = G.build_powder(objs, rig, coll, mat)
G.bake_actions(rig)
rig.animation_data.action = bpy.data.actions['Idle']

# ---------- bilan
tris = 0
for ob in list(objs.values()) + list(outs.values()):
    tris += sum(len(p.vertices) - 2 for p in ob.data.polygons)
print('MESHES', len(objs), 'OUTLINES', len(outs), 'TRIS', tris, 'BONES', len(rig.data.bones))

# ---------- eclairage de la scene (pour le mode Rendered ; non exporte dans le GLB)
world = bpy.data.worlds.new('Ginger_World'); sc.world = world
try: world.use_nodes = True
except Exception: pass
bg = next(n for n in world.node_tree.nodes if n.type == 'BACKGROUND')
bg.inputs[0].default_value = (1, 1, 1, 1); bg.inputs[1].default_value = 0.85
sun = bpy.data.objects.new('Sun', bpy.data.lights.new('Sun', 'SUN'))
sun.data.energy = 2.2; sun.rotation_euler = (math.radians(40), math.radians(10), math.radians(30))
sc.collection.objects.link(sun)
cam = bpy.data.objects.new('Camera', bpy.data.cameras.new('Camera'))
cam.location = (-7.5, 8.0, 3.2); sc.collection.objects.link(cam); sc.camera = cam
cam.rotation_euler = (Vector((0, 0.1, 1.05)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
sc.render.engine = 'BLENDER_EEVEE'
sc.view_settings.view_transform = 'Standard'
sc.frame_start, sc.frame_end = 0, int(4.0 * G.FPS)

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, 'ginger.blend'))

# ---------- export GLB (toutes les actions)
for ob in bpy.data.objects: ob.select_set(ob.name in objs or ob.name in outs or ob is rig or ob is powder)
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.gltf(
    filepath=os.path.join(OUT, 'Ginger.glb'), export_format='GLB', use_selection=True,
    export_yup=True, export_apply=False, export_animations=True, export_animation_mode='ACTIONS',
    export_force_sampling=True, export_frame_range=False, export_anim_slide_to_zero=True,
    export_def_bones=False, export_skins=True, export_vertex_color='ACTIVE',
    export_all_vertex_colors=False, export_optimize_animation_size=False,
    export_morph=False, export_materials='EXPORT', export_extras=False)
print('GLB OK')


# ---------- pot de whey (apparition) : collection a part, exporte dans WheyPot.glb
import whey_pot as WP
importlib.reload(WP)
prig, pobjs, pouts, pcoll = WP.build_pot(mat, mat_out)
WP.bake_pot(prig)
prig.location = WP.POT_OFFSET; bpy.context.view_layer.update()
flakes = WP.add_flakes(prig, rig, mat, pcoll); pobjs['PowderFlakes'] = flakes
# ---------- export WheyPot.glb (pot centre en 0)
prig.location = (0, 0, 0)
pact = prig.animation_data.action
trk = prig.animation_data.nla_tracks.new(); trk.name = 'PotSpawn'
trk.strips.new('PotSpawn', 0, pact); prig.animation_data.action = None
for ob in bpy.data.objects: ob.select_set(ob is prig or ob.name in pobjs or ob.name in pouts)
bpy.context.view_layer.objects.active = prig
bpy.ops.export_scene.gltf(
    filepath=os.path.join(OUT, 'WheyPot.glb'), export_format='GLB', use_selection=True,
    export_yup=True, export_apply=False, export_animations=True, export_animation_mode='NLA_TRACKS',
    export_force_sampling=True, export_frame_range=False, export_anim_slide_to_zero=True,
    export_def_bones=False, export_skins=True, export_vertex_color='ACTIVE',
    export_all_vertex_colors=False, export_optimize_animation_size=False,
    export_morph=False, export_materials='EXPORT', export_extras=False)
prig.animation_data.nla_tracks.remove(trk); prig.animation_data.action = pact
prig.location = WP.POT_OFFSET
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, 'ginger.blend'))
print('POT GLB OK')
