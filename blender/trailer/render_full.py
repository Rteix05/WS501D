# Rendu d'une plage d'images : blender -b OUT_trailer.blend -P render_full.py -- <début> <fin> <dossier> [leger]
# « leger » masque le mobilier et les accessoires du couloir (invisibles dans les plans de la chambre).
import bpy, sys, os
a = sys.argv[sys.argv.index("--") + 1:]
sc = bpy.context.scene
sc.frame_start, sc.frame_end = int(a[0]), int(a[1])
if len(a) > 3 and a[3] == "leger":
    for c in ['N2_20_MOBILIER', 'N2_30_ACCESSOIRES']:
        bpy.data.collections[c].hide_render = True
sc.render.resolution_percentage = 100
sc.render.image_settings.file_format = 'PNG'
sc.render.image_settings.color_mode = 'RGB'
sc.render.use_overwrite = False
sc.render.filepath = os.path.join(a[2], "f####")
bpy.ops.render.render(animation=True)
