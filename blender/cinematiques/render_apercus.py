# -*- coding: utf-8 -*-
"""
Aperçus des cinématiques du lore : 3 images-clés (1280×720) et un animatic (640×360) par cinématique.

  "C:/Program Files/Blender Foundation/Blender 5.1/blender.exe" -b blender/cinematiques/lore_cinematiques.blend -P blender/cinematiques/render_apercus.py -- [stills] [animatics] [CINE_04_Camion ...] [test=<dossier>]

Sans argument : images-clés + animatics de toutes les cinématiques, dans docs/cinematiques/.
test=<dossier> : rendu rapide (480×270, 4 échantillons) de 8 images par cinématique, pour régler les plans.
"""
import bpy, os, sys, shutil, glob, subprocess, time

REPO = os.path.abspath(os.path.join(os.path.dirname(bpy.data.filepath), "..", ".."))
OUT = os.path.join(REPO, "docs", "cinematiques")
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
only = [a for a in args if a.startswith("CINE_")]
test = next((a.split("=", 1)[1] for a in args if a.startswith("test=")), None)
do_stills = "stills" in args or not [a for a in args if a in ("stills", "animatics")]
do_anim = "animatics" in args or not [a for a in args if a in ("stills", "animatics")]

def find_ffmpeg():
    p = shutil.which("ffmpeg")
    if p: return p
    hits = glob.glob(os.path.expandvars(r"%LOCALAPPDATA%\Microsoft\WinGet\Packages\*FFmpeg*\*\bin\ffmpeg.exe"))
    return hits[0] if hits else None

def setup(sc, w, h, samples):
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = w, h, 100
    sc.render.image_settings.file_format = 'PNG'
    try: sc.eevee.taa_render_samples = samples
    except Exception: pass

os.makedirs(OUT, exist_ok=True)
# En headless, seule la scène active est réévaluée à chaque image : une scène = un lancement de Blender (-S).
if "--child" not in args:
    names = [s.name for s in sorted(bpy.data.scenes, key=lambda s: s.name) if s.name.startswith("CINE_") and (not only or s.name in only)]
    rest = [a for a in args if not a.startswith("CINE_")]
    for n in names:
        subprocess.run([bpy.app.binary_path, "-b", bpy.data.filepath, "-S", n, "-P", os.path.abspath(__file__),
                        "--", "--child", n] + rest, check=True)
    sys.exit(0)
for sc in [bpy.context.scene]:
    if not sc.name.startswith("CINE_"): continue
    code = sc["cine_code"]
    t0 = time.time()
    if test:
        os.makedirs(test, exist_ok=True)
        setup(sc, 480, 270, 4)
        n = sc.frame_end
        for f in [int(1 + i * (n - 1) / 7) for i in range(8)] + list(sc["cine_stills"]):
            sc.frame_set(f)
            sc.render.filepath = os.path.join(test, f"t{code}_{f:03d}.png")
            bpy.ops.render.render(write_still=True, scene=sc.name)
        print("TEST", sc.name, round(time.time() - t0, 1), "s")
        continue
    if do_stills:
        setup(sc, 1280, 720, 32)
        for letter, f in zip("abc", sc["cine_stills"]):
            sc.frame_set(f)
            sc.render.filepath = os.path.join(OUT, f"cine{code}_{letter}.png")
            bpy.ops.render.render(write_still=True, scene=sc.name)
        print("STILLS", sc.name, round(time.time() - t0, 1), "s")
    if do_anim:
        setup(sc, 640, 360, 6)
        tmp = os.path.join(OUT, "_frames_" + code)
        shutil.rmtree(tmp, ignore_errors=True); os.makedirs(tmp)
        sc.render.filepath = os.path.join(tmp, "f_")
        bpy.ops.render.render(animation=True, scene=sc.name)
        ff = find_ffmpeg()
        mp4 = os.path.join(OUT, f"cine{code}_animatic.mp4")
        if ff:
            subprocess.run([ff, "-y", "-loglevel", "error", "-framerate", "24", "-i", os.path.join(tmp, "f_%04d.png"),
                            "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "24", mp4], check=True)
            shutil.rmtree(tmp, ignore_errors=True)
            print("ANIMATIC", mp4, round(time.time() - t0, 1), "s")
        else:
            print("ffmpeg introuvable : images gardées dans", tmp)
    setup(sc, 1920, 1080, 32)
