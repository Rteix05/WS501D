# -*- coding: utf-8 -*-
"""Annote la coupe orthographique du salon (SAL_CAM_Coupe_Ortho : 1920x1080, ortho 10,4 m, centre X 7,05 / h 1,17).
Entrée : docs/niveaux/salon/_coupe_gameplay_brut.png  ->  Sortie : docs/niveaux/salon/01-plan-coupe-LD.png
"""
import os
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
DIR = os.path.normpath(os.path.join(HERE, "..", "..", "docs", "niveaux", "salon"))
im = Image.open(os.path.join(DIR, "_coupe_gameplay_brut.png")).convert("RGB")
W, H = im.size
PPM = W / 10.4
CX, CH = 7.05, 1.17

def P(x, h):
    return (W / 2 + (x - CX) * PPM, H / 2 - (h - CH) * PPM)

def font(sz, bold=True):
    return ImageFont.truetype("C:/Windows/Fonts/" + ("segoeuib.ttf" if bold else "segoeui.ttf"), sz)

d = ImageDraw.Draw(im, "RGBA")
# masque : on ne garde que la piece (entre le sol et le plafond)
d.rectangle([0, 0, W, P(0, 2.37)[1]], fill=(14, 12, 28, 255))
d.rectangle([0, P(0, -0.015)[1], W, H], fill=(14, 12, 28, 255))
JAUNE, ORANGE, CYAN, VERT, ROUGE, BLANC = (255, 205, 40), (255, 130, 30), (60, 220, 255), (90, 255, 120), \
    (255, 70, 70), (255, 255, 255)

def ligne(pts, col, w=5, dash=None):
    pts = [P(*p) for p in pts]
    for a, b in zip(pts, pts[1:]):
        if not dash:
            d.line([a, b], fill=col, width=w)
            continue
        L = ((b[0] - a[0]) ** 2 + (b[1] - a[1]) ** 2) ** 0.5
        n = max(1, int(L / dash))
        for i in range(0, n, 2):
            t0, t1 = i / n, min(1, (i + 1) / n)
            d.line([(a[0] + (b[0] - a[0]) * t0, a[1] + (b[1] - a[1]) * t0),
                    (a[0] + (b[0] - a[0]) * t1, a[1] + (b[1] - a[1]) * t1)], fill=col, width=w)
    x, y = pts[-1]
    d.ellipse([x - 7, y - 7, x + 7, y + 7], fill=col)

def arc(p0, p1, hmax, n=20):
    (x0, h0), (x1, h1) = p0, p1
    return [(x0 + (x1 - x0) * t, h0 + (h1 - h0) * t + 4 * (hmax - max(h0, h1)) * t * (1 - t))
            for t in [i / n for i in range(n + 1)]]

def pastille(x, h, txt, col, sz=20):
    cx, cy = P(x, h)
    f = font(sz)
    tw = d.textlength(txt, font=f)
    d.rounded_rectangle([cx - tw / 2 - 8, cy - sz / 2 - 6, cx + tw / 2 + 8, cy + sz / 2 + 8], 10,
                        fill=(15, 15, 30, 225), outline=col, width=3)
    d.text((cx, cy + 1), txt, font=f, fill=col, anchor="mm")

c = 0.08
# 1. principal (jaune)
ligne([(2.25, c), (2.66, 0.08 + c), (2.86, 0.16 + c), (3.38, 0.13 + c), (3.92, 0.35 + c), (4.70, 0.44 + c),
       (5.10, 0.54 + c), (5.51, 0.42 + c), (5.99, 0.64 + c), (6.40, 0.86 + c), (7.05, 0.86 + c), (7.70, 0.86 + c),
       (8.11, 0.64 + c), (8.48, 0.56 + c), (8.95, 0.53 + c), (9.40, 0.50 + c), (9.88, 0.556 + c), (10.30, 0.38 + c),
       (10.44, 0.57 + c), (10.58, 0.76 + c), (10.70, 0.95 + c), (10.84, 1.14 + c), (10.96, 1.33 + c),
       (11.10, 1.52 + c), (11.22, 1.71 + c), (11.40, 1.90 + c)], JAUNE)
ligne(arc((11.40, 1.90 + c), (11.84, 0.36 + c), 2.05), JAUNE)
ligne([(11.84, 0.36 + c), (12.05, c)], JAUNE)
# 2. chemin haut (orange) : coussins -> rebord -> G1 -> etagere -> gradin 4
ligne([(7.05, 0.86 + c), (7.15, 1.10 + c), (7.75, 1.10 + c)], ORANGE, w=4)
ligne(arc((7.75, 1.10 + c), (8.85, 1.52 + c), 1.80), ORANGE, w=4)
ligne([(8.85, 1.52 + c), (10.65, 1.52 + c)], ORANGE, w=4)
ligne(arc((10.65, 1.52 + c), (11.08, 1.52 + c), 1.68), ORANGE, w=4)
d.line([P(7.75, 1.18), P(8.15, 1.62)], fill=ORANGE, width=2)
# 3. route basse (cyan) : sous la table -> entre pouf et canape -> sous le canape -> glissade sous le meuble TV
ligne([(4.40, 0.12 + c), (5.15, 0.12 + c), (5.30, c)], CYAN, w=4)
ligne([(5.78, 0.42), (5.80, c), (7.05, c), (8.48, c), (8.80, 0.04), (10.0, 0.04), (10.10, 0.20 + c),
       (10.30, 0.38 + c)], CYAN, w=4)
# mecanismes
X, Y = P(8.15, 1.62)
d.ellipse([X - 13, Y - 13, X + 13, Y + 13], outline=(255, 190, 30), width=5)
pastille(8.15, 1.82, "G1 suspension", (255, 190, 30))
pastille(7.05, 1.30, "COUSSINS INSTABLES", (255, 150, 40), 18)
pastille(9.40, 0.24, "GLISSADE (0,10)", CYAN, 18)
pastille(7.05, 0.32, "sous le canapé (0,18)", CYAN, 18)
pastille(11.20, 2.18, "SOMMET", JAUNE, 18)
pastille(11.95, 0.78, "HALL →", (255, 170, 110), 20)
for (x, h, t) in [(7.18, 0.04, "K1"), (8.15, 1.95, "K2"), (9.45, 0.04, "K3")]:
    X, Y = P(x, h)
    d.regular_polygon((X, Y, 13), 4, rotation=45, fill=VERT, outline=(0, 0, 0))
    d.text((X + 16, Y - 30), t, font=font(20), fill=VERT)
for (x, h) in [(2.66, 0.08), (2.86, 0.16), (3.38, 0.13), (3.92, 0.35), (4.75, 0.44), (5.51, 0.42), (5.99, 0.64),
               (6.55, 0.86), (6.90, 1.10), (8.48, 0.56), (9.20, 0.50), (9.70, 1.52), (10.31, 0.38), (10.57, 0.76),
               (10.83, 1.14), (11.09, 1.52), (11.36, 1.90), (11.84, 0.36)]:
    X, Y = P(x, h)
    d.text((X, Y + 12), ("%.2f" % h).replace(".", ","), font=font(16, False), fill=BLANC, anchor="mt",
           stroke_width=3, stroke_fill=(0, 0, 0))

zones = [(2.0, 3.6, "Z1 Entrée et jouets"), (3.6, 5.85, "Z2 Coin jeux"), (5.85, 8.25, "Z3 Canapé et fenêtre"),
         (8.25, 8.78, "Z4"), (8.78, 10.25, "Z5 Meuble TV"), (10.25, 11.55, "Z6 Bibliothèque"),
         (11.55, 12.1, "Z7")]
y0 = P(0, 2.35)[1] - 56
for k, (a, b, t) in enumerate(zones):
    xa, xb = P(a, 0)[0], P(b, 0)[0]
    d.rectangle([xa + 2, y0, xb - 2, y0 + 42], fill=(40, 30, 80, 230) if k % 2 else (70, 40, 110, 230))
    d.text(((xa + xb) / 2, y0 + 21), t, font=font(20 if xb - xa > 160 else 16), fill=BLANC, anchor="mm")
d.text((30, 22), "LE SALON — coupe de level design (v1, 26/11/2026)", font=font(34), fill=BLANC)
d.text((30, 68), "Couloir de jeu Y = 2,15 (comme le N2) · sol à −2,60 m · plafond à 2,35 · hauteurs en m · "
       "silhouettes rouges = Clic (0,15 m)", font=font(21, False), fill=(200, 200, 230))
ly = P(0, 0)[1] + 34
items = [(JAUNE, "1. Principal : cubes → coffre → table basse → pouf → dossier du canapé → guéridon → meuble TV → "
                 "bibliothèque en escalier → pouf poire → hall"),
         (ORANGE, "2. Haut (raccourci) : coussins → rebord de fenêtre → grappin G1 (suspension) → étagère au-dessus "
                  "de la TV → gradin 4"),
         (CYAN, "3. Bas : sous la table basse · entre pouf et canapé → sous le canapé (K1) → glissade sous le meuble TV "
                "(K3) → panier → gradin 1"),
         (VERT, "Clés secrètes : K1 sous le canapé · K2 au-dessus du dôme (lâcher G1 en remontant) · "
                "K3 sous le meuble TV")]
for k, (col, t) in enumerate(items):
    y = ly + k * 34
    d.line([(30, y + 13), (76, y + 13)], fill=col, width=7)
    d.text((90, y), t, font=font(20, False), fill=BLANC)
im.save(os.path.join(DIR, "01-plan-coupe-LD.png"))
print("ok")
