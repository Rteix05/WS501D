# -*- coding: utf-8 -*-
"""Rendu d'une scene en images JPEG (reprise possible : les images deja faites sont sautees).
  blender -b <fichier.blend> -S CINE_04_Camion -P blender/cinematiques/render_final.py -- <dossier> [largeur=1920] [ech=16] [images=1,20,44] [pas=1]"""
import bpy, os, sys, time
a = sys.argv[sys.argv.index("--") + 1:]; d = os.path.abspath(a[0]); o = dict(x.split("=") for x in a[1:])
sc = bpy.context.scene; w = int(o.get("largeur", 1920)); os.makedirs(d, exist_ok=True)
sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = w, w * 9 // 16, 100
sc.eevee.taa_render_samples = int(o.get("ech", 16)); sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 95
sc.render.use_persistent_data = True
L = [int(x) for x in o["images"].split(",")] if "images" in o else range(1, sc.frame_end + 1, int(o.get("pas", 1)))
for f in L:
    p = os.path.join(d, f"f_{f:04d}.jpg")
    if os.path.exists(p): continue
    t = time.time(); sc.frame_set(f); sc.render.filepath = p + ".tmp.jpg"; bpy.ops.render.render(write_still=True)
    os.replace(p + ".tmp.jpg", p); print("IMG", sc.name, f, round(time.time() - t, 1), "s", flush=True)
print("FINI", sc.name, flush=True)
