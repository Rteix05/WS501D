# -*- coding: utf-8 -*-
"""Vectorise les planches de concept art validées (dossier sources/) en SVG détaillés (dossier vecteurs/).
Usage : python vectoriser.py   (nécessite : pip install vtracer pillow)
- personnages : découpe d'une vue, détourage du fond clair, agrandissement x2, vectorisation en couleur ;
- décors : vectorisation de l'image entière."""
import os, re
from PIL import Image, ImageDraw
import vtracer
HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, 'sources'); OUT = os.path.join(HERE, 'vecteurs'); TMP = os.path.join(HERE, 'sources', '_tmp')
os.makedirs(OUT, exist_ok=True); os.makedirs(TMP, exist_ok=True)
KEY = (255, 0, 255)

# nom : (fichier source, boîte de découpe, tolérance du détourage)
PERSOS = {
    'clic-course':   ('clic-poses.png', (0, 0, 470, 432), 26),
    'clic-sprint':   ('clic-poses.png', (505, 0, 1040, 420), 26),
    'clic-saut':     ('clic-poses.png', (1110, 0, 1460, 425), 26),
    'clic-glissade': ('clic-poses.png', (20, 445, 570, 850), 26),
    'clic-regard':   ('clic-poses.png', (590, 405, 970, 850), 26),
    'clic-panne':    ('clic-poses.png', (1140, 430, 1460, 850), 26),
    'clic-face':     ('clic-turnaround.png', (172, 8, 385, 562), 24),
    'clic-34':       ('clic-turnaround.png', (925, 8, 1190, 562), 24),
    'kwak-34':       ('kwak.png', (965, 8, 1220, 518), 22),
    'badaboum-34':   ('badaboum.png', (800, 40, 1052, 552), 22),
    'cosmo-34':      ('cosmo.png', (918, 112, 1205, 562), 20),
}
DECORS = {'fond-titre': 'fond-titre.png', 'fond-niveau1': 'fond-niveau1.png', 'fond-niveau2': 'fond-niveau2.png',
          'fond-niveau3': 'fond-niveau3.png', 'fond-niveau4': 'fond-niveau4.png'}

def detourer(im, tol):
    """Rend transparent le fond clair relié aux bords. Les teintes pâles (fond, quadrillage) sont d'abord
    ramenées au blanc pur, pour que le remplissage traverse le quadrillage sans entrer dans le personnage."""
    im = im.convert('RGB'); w, h = im.size; px = im.load()
    for y in range(h):
        for x in range(w):
            r, g, b = px[x, y]
            if min(r, g, b) > 188 and max(r, g, b) - min(r, g, b) < tol * 2: px[x, y] = (255, 255, 255)
    pts = [(x, y) for x in range(0, w, 6) for y in (0, h - 1)] + [(x, y) for y in range(0, h, 6) for x in (0, w - 1)]
    for p in pts:
        if im.getpixel(p) == (255, 255, 255): ImageDraw.floodfill(im, p, KEY, thresh=4)
    src = im.convert('RGBA'); q = src.load()
    for y in range(h):
        for x in range(w):
            if q[x, y][:3] == KEY: q[x, y] = (255, 255, 255, 0)
    return src.crop(src.getbbox())

def tracer(src_png, dst_svg, fin=True):
    vtracer.convert_image_to_svg_py(src_png, dst_svg, colormode='color', hierarchical='stacked', mode='spline',
        filter_speckle=8 if fin else 7, color_precision=6 if fin else 6, layer_difference=26 if fin else 18,
        corner_threshold=60, length_threshold=4.0, max_iterations=10, splice_threshold=45, path_precision=1)
    s = open(dst_svg, encoding='utf-8').read()
    return len(s) // 1024, s.count('<path')

if __name__ == '__main__':
    for name, (f, box, tol) in PERSOS.items():
        im = Image.open(os.path.join(SRC, f)).crop(box)
        cut = detourer(im, tol)
        cut = cut.resize((int(cut.width * 1.5), int(cut.height * 1.5)), Image.LANCZOS)
        p = os.path.join(TMP, name + '.png'); cut.save(p)
        ko, n = tracer(p, os.path.join(OUT, name + '.svg'))
        print(f'{name:16s} {cut.width}x{cut.height}  {ko} Ko  {n} tracés')
    for name, f in DECORS.items():
        im = Image.open(os.path.join(SRC, f)).convert('RGB')
        p = os.path.join(TMP, name + '.png'); im.save(p)
        ko, n = tracer(p, os.path.join(OUT, name + '.svg'), fin=False)
        print(f'{name:16s} {im.width}x{im.height}  {ko} Ko  {n} tracés')
    # planche de contrôle des détourages
    names = list(PERSOS); sheet = Image.new('RGB', (2200, 900), (60, 20, 90)); x = 10
    for n in names:
        c = Image.open(os.path.join(TMP, n + '.png')); c.thumbnail((190, 420));
        sheet.paste(c, (x % 2200, 10 + (x // 2200) * 440), c); x += 200
    sheet.save(os.path.join(TMP, '_controle.png'))
