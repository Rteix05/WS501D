# -*- coding: utf-8 -*-
"""Rendus de controle du niveau ROUTE -> docs/niveaux/route/*.png. A lancer apres build_route.py, dans la meme session.
Les reglages de scene (camera, resolution, echantillons) sont remis a la fin ; les autres pieces sont masquees au rendu."""
import bpy, os, time, math
REPO_R = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
OUT = globals().get("OUT_ROUTE") or os.path.join(REPO_R, "docs", "niveaux", "route")
os.makedirs(OUT, exist_ok=True)
s = bpy.context.scene; r, ee = s.render, s.eevee
RENDUS = globals().get("RENDUS_ROUTE") or [
    ("RT_CAM_Jeu_1_Depart", "01-depart.png", 1, False), ("RT_CAM_Jeu_2_Sac", "02-sac-en-vol.png", 1, True),
    ("RT_CAM_Jeu_3_Canettes", "03-canettes.png", 1, True), ("RT_CAM_Jeu_4_Carton_Pneu", "04-carton-pneu.png", 1, False),
    ("RT_CAM_Jeu_5_Egout", "05-cascade-egout.png", 1, False), ("RT_CAM_Vue_Ensemble", "06-vue-ensemble-LD.png", 1, True),
    ("RT_CAM_Echelle_Clic", "07-echelle-clic.png", 1, False), ("RT_CAM_Dechets_Plan", "08-dechets-plan.png", 1, False)]
TEMPS = {"01-depart.png": 0, "02-sac-en-vol.png": 6, "03-canettes.png": 12, "04-carton-pneu.png": 29, "05-cascade-egout.png": 42,
         "06-vue-ensemble-LD.png": 22, "07-echelle-clic.png": 22, "08-dechets-plan.png": 22}
PX0, VJ = 77.0, 0.52
FRAMES = {"01-depart.png": 1, "02-sac-en-vol.png": 14, "03-canettes.png": 16, "04-carton-pneu.png": 5, "05-cascade-egout.png": 20,
          "06-vue-ensemble-LD.png": 18, "07-echelle-clic.png": 1, "08-dechets-plan.png": 1}
prev = (s.camera, r.resolution_x, r.resolution_y, r.resolution_percentage, r.filepath, ee.taa_render_samples, s.frame_current)
cachees = [c for c in bpy.data.collections if c.name in ("N1_CHAMBRE", "N2_COULOIR", "N3_CUISINE", "SAL_SALON", "CI_COULOIR_INF", "Collection")]
cachees_avant = [(c, c.hide_render) for c in cachees]
t = time.time()
try:
    for c in cachees: c.hide_render = True
    r.resolution_x, r.resolution_y, r.resolution_percentage, ee.taa_render_samples = 1600, 900, globals().get('PCT_ROUTE', 100), globals().get('SAMPLES_ROUTE', 48)
    r.image_settings.file_format = "PNG"
    try: ee.shadow_pool_size = "4096"
    except Exception: pass
    for attr, val in (("shadow_ray_count", 3), ("shadow_step_count", 10)):               # moins de grain d'ombre sur les surfaces rasantes (toit de la voiture)
        try: setattr(ee, attr, val)
        except Exception: pass
    for l_ in bpy.data.lights:
        for attr, val in (("shadow_filter_radius", 1.5), ("shadow_softness_factor", 0.6)):
            try: setattr(l_, attr, val)
            except Exception: pass
    for (cam, fichier, pct0, gp) in RENDUS:
        for c in bpy.data.collections:
            if c.name == "RT_40_GAMEPLAY": c.hide_render = not gp
        for o in bpy.data.objects:
            if o.name.startswith("GP_"): o.hide_render = not gp
        t_ = TEMPS.get(fichier, 22)
        cr, ty = bpy.data.objects.get("RT_Camion_Demenagement"), bpy.data.objects.get("RT_Cosmo")
        if cr: cr.location.x = PX0 + VJ * t_ + 4.6
        if ty: ty.location.x = PX0 + VJ * t_
        s.frame_set(FRAMES.get(fichier, 1))
        s.camera = bpy.data.objects[cam]
        r.filepath = os.path.join(OUT, fichier)
        bpy.ops.render.render(write_still=True)
        print("rendu", fichier, round(time.time() - t, 1), "s")
finally:
    for c, h in cachees_avant: c.hide_render = h
    s.camera, r.resolution_x, r.resolution_y, r.resolution_percentage, r.filepath, ee.taa_render_samples = prev[:6]
    s.frame_set(prev[6])
