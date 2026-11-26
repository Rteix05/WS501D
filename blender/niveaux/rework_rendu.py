# -*- coding: utf-8 -*-
"""Rework : rendus de controle. RENDUS = [(camera, fichier, pourcentage, gameplay_visible)], 1 a 2 par appel.
Les reglages de scene (camera, pool d'ombres, echantillons, resolution) sont remis a la fin."""
import bpy, os, time

OUT = r"C:\Users\eis95\Desktop\WSA501D\docs\niveaux\rework"
s = bpy.context.scene
r, ee = s.render, s.eevee
prev = (s.camera, r.resolution_percentage, r.filepath, r.image_settings.file_format, ee.taa_render_samples,
        ee.shadow_pool_size)
t = time.time()
try:
    ee.shadow_pool_size, ee.taa_render_samples, r.image_settings.file_format = "1024", 40, "PNG"
    for (cam, fichier, pct, gp) in RENDUS:
        cols = [c for c in bpy.data.collections if c.name.endswith("_40_GAMEPLAY") and c.name[:3] in ("CI_", "N3_", "SAL")]
        for c in cols:
            c.hide_render = not gp
        s.camera = bpy.data.objects[cam]
        r.resolution_percentage = pct
        r.filepath = os.path.join(OUT, fichier)
        bpy.ops.render.render(write_still=True)
        for c in cols:
            c.hide_render = True
finally:
    (s.camera, r.resolution_percentage, r.filepath, r.image_settings.file_format, ee.taa_render_samples,
     ee.shadow_pool_size) = prev
print("rendus :", round(time.time() - t, 1), "s ; camera remise :", s.camera.name)
