# -*- coding: utf-8 -*-
"""Apercu du camion de demenagement et de ses objets (.glb importes) -> docs/niveaux/route/00-*.png
Lancer : blender -b --python blender/camion/render_apercu_assets.py"""
import bpy, os, math
from mathutils import Vector
HERE = os.path.dirname(os.path.abspath(__file__)); REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(REPO, "docs", "niveaux", "route"); os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.render.engine = "BLENDER_EEVEE"; sc.render.resolution_x, sc.render.resolution_y = 1600, 900
sc.eevee.taa_render_samples = 48
w = bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.10, 0.04, 0.16, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.8
def imp(n):
    before = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=os.path.join(REPO, "blender", n))
    return [o for o in bpy.data.objects if o not in before]
cam_objs = imp("Camion_Demenagement.glb")
anims = sorted({t.name for o in cam_objs if o.animation_data for t in o.animation_data.nla_tracks})
print("CLIPS", anims, "objets", len(cam_objs))
x = 4.6
for n in ["Objet_Carton", "Objet_Carton_Ferme", "Objet_Lampe", "Objet_Plante", "Objet_Coussin", "Objet_Cadre", "Objet_Valise", "Objet_Peluche", "Objet_Livres", "Objet_Casserole", "Objet_Vase", "Objet_Chaussure", "Objet_Cintre", "Objet_Parapluie", "Objet_Tapis", "Objet_Fauteuil", "Objet_Miroir", "Objet_Tabouret"]:
    for o in imp(n + ".glb"):
        if o.parent is None: o.location.x += x
    x += 0.80
# sol
bpy.ops.mesh.primitive_plane_add(size=30, location=(4, 0, -0.001))
g = bpy.context.object; m = bpy.data.materials.new("sol"); m.use_nodes = True; m.node_tree.nodes["Principled BSDF"].inputs[0].default_value = (0.03, 0.02, 0.05, 1); g.data.materials.append(m)
def light(n, kind, loc, e, col, size=3, tgt=(3, 0, 1.2)):
    l = bpy.data.lights.new(n, kind); l.energy = e; l.color = col
    if kind == "AREA": l.size = size
    o = bpy.data.objects.new(n, l); sc.collection.objects.link(o); o.location = loc
    d = Vector(tgt) - Vector(loc); o.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
light("chaud", "AREA", (9, -5, 4), 900, (1.0, 0.55, 0.25), 4)
light("froid", "AREA", (-4, -6, 5), 500, (0.5, 0.5, 1.0), 5)
light("contre", "AREA", (3, 6, 4), 500, (1.0, 0.4, 0.3), 5)
def shot(name, loc, tgt, lens=40):
    c = bpy.data.cameras.new(name); c.lens = lens
    o = bpy.data.objects.new(name, c); sc.collection.objects.link(o); o.location = loc
    o.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    sc.camera = o; sc.render.filepath = os.path.join(OUT, name + ".png"); bpy.ops.render.render(write_still=True)
sc.frame_set(18)   # la trappe arriere de lancer est levee
shot("00-camion-profil", (2.3, -9.5, 1.4), (2.3, 0, 1.25), 38)
shot("00-camion-trois-quarts", (7.0, -6.0, 2.6), (2.2, 0, 1.2), 38)
shot("00-camion-chargement", (-3.4, -1.7, 1.55), (1.2, 0.1, 1.35), 38)
shot("00-camion-arriere", (-4.6, -5.0, 2.2), (1.0, 0, 1.2), 36)
sc.frame_set(1)
for k_, cx_ in enumerate((6.2, 10.2, 14.2, 18.0)):
    shot("00-objets-%d" % (k_ + 1), (cx_, -3.6, 0.42), (cx_, 0, 0.16), 36)
