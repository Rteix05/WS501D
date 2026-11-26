# -*- coding: utf-8 -*-
"""Annote la coupe orthographique du N3 (rendu par N3_CAM_Coupe_Ortho, 1920x1080, ortho 9,6 m).
Entrée : docs/niveaux/n3-cuisine/_coupe_gameplay_brut.png
Sortie : docs/niveaux/n3-cuisine/01-plan-coupe-LD.png
"""
import os
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
DIR = os.path.normpath(os.path.join(HERE, "..", "..", "docs", "niveaux", "n3-cuisine"))
im = Image.open(os.path.join(DIR, "_coupe_gameplay_brut.png")).convert("RGB")
W, H = im.size
PPM = W / 9.6                      # pixels par mètre
CX, CH = 20.35, 1.20               # centre de la caméra (X, hauteur au-dessus du sol)

def P(x, h):
    return (W / 2 + (x - CX) * PPM, H / 2 - (h - CH) * PPM)

def font(sz, bold=True):
    return ImageFont.truetype("C:/Windows/Fonts/" + ("segoeuib.ttf" if bold else "segoeui.ttf"), sz)

d = ImageDraw.Draw(im, "RGBA")
JAUNE, CYAN, MAGENTA, VERT, ROUGE, BLANC = (255, 205, 40), (60, 220, 255), (255, 70, 220), (90, 255, 120), (255, 60, 60), (255, 255, 255)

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

def arc(p0, p1, hmax, n=24):
    (x0, h0), (x1, h1) = p0, p1
    return [(x0 + (x1 - x0) * t, h0 + (h1 - h0) * t + 4 * (hmax - max(h0, h1)) * t * (1 - t)) for t in
            [i / n for i in range(n + 1)]]

def pastille(x, h, txt, col, sz=26):
    cx, cy = P(x, h)
    f = font(sz)
    tw = d.textlength(txt, font=f)
    d.rounded_rectangle([cx - tw / 2 - 8, cy - sz / 2 - 6, cx + tw / 2 + 8, cy + sz / 2 + 8], 10,
                        fill=(15, 15, 30, 220), outline=col, width=3)
    d.text((cx, cy + 1), txt, font=f, fill=col, anchor="mm")

c = 0.09   # hauteur du centre de Clic au-dessus des surfaces (tracé lisible)
# 1. chemin principal (jaune)
ligne([(17.35, c), (17.92, 0.12 + c), (18.30, 0.30 + c), (18.62, 0.46 + c), (18.77, 0.58 + c), (19.4, 0.755 + c),
       (20.40, 0.90 + c), (20.57, 1.12 + c), (20.89, 1.08 + c), (21.23, 1.05 + c)], JAUNE)
ligne(arc((21.23, 1.05 + c), (22.45, 0.90 + c), 1.32), JAUNE)                     # balancement G1
ligne([(22.45, 0.90 + c), (22.76, 1.11 + c)], JAUNE)
ligne(arc((22.76, 1.11 + c), (24.60, 0.012 + c), 2.05), JAUNE, dash=14)          # lanceur
ligne([(24.60, c), (24.98, 0.17)], JAUNE)
d.line([P(21.23, 1.05 + c), P(21.59, 1.50)], fill=JAUNE, width=2)
# 2. route basse (cyan) : sous la chaise et la table, puis les tiroirs
ligne([(18.0, c), (18.76, c), (19.4, c), (19.93, c), (19.98, 0.21 + c), (20.10, 0.45 + c), (20.19, 0.68 + c),
       (20.33, 0.90 + c)], CYAN)
# 3. route sûre de fin (cyan) : la gamelle et le chat
ligne([(23.40, 0.90 + c), (23.60, c), (23.81, 0.08 + c)], CYAN)
ligne(arc((23.81, 0.08 + c), (24.55, c), 0.42), CYAN)
# 4. route experte (magenta) : G1 -> torchon G2 -> plongée vers la chatière
ligne(arc((21.59, 1.42), (22.97, 1.18), 1.55), MAGENTA, w=4)
ligne(arc((22.97, 1.18), (24.75, c), 1.60), MAGENTA, w=4, dash=12)
# 5. aspirateur (rouge pointillé)
ligne([(16.3, 0.05), (20.2, 0.05)], ROUGE, w=4, dash=16)
pastille(16.75, 0.32, "ASPIRATEUR ↔", ROUGE, 20)

# grappins, levier, lanceur, clés
for (x, h, t, lx, lh) in [(21.59, 1.50, "G1 poignée", 21.59, 1.67), (22.97, 1.26, "G2 torchon", 23.38, 1.64)]:
    X, Y = P(x, h)
    d.ellipse([X - 13, Y - 13, X + 13, Y + 13], outline=(255, 190, 30), width=5)
    pastille(lx, lh, t, (255, 190, 30), 20)
pastille(19.50, 0.36, "LEVIER cuillère →", MAGENTA, 20)
pastille(22.62, 1.33, "LANCEUR grille-pain", JAUNE, 20)
pastille(24.21, 0.52, "CHAT (danger)", ROUGE, 20)
pastille(24.82, 0.78, "CHATIÈRE", (255, 170, 110), 22)
for (x, h, t) in [(21.92, 0.73, "K1"), (20.25, 2.30, "K2"), (23.81, 0.11, "K3")]:
    X, Y = P(x, h)
    d.regular_polygon((X, Y, 14), 4, rotation=45, fill=VERT, outline=(0, 0, 0))
    d.text((X + 18, Y - 18), t, font=font(22), fill=VERT)

# hauteurs des plateformes
for (x, h) in [(17.92, 0.12), (18.30, 0.30), (18.76, 0.46), (18.77, 0.58), (19.6, 0.755), (19.95, 0.21),
               (20.11, 0.45), (20.18, 0.68), (20.75, 0.90), (20.57, 1.12), (20.89, 1.08), (21.23, 1.05),
               (21.85, 0.70), (23.15, 0.90), (23.81, 0.08), (24.21, 0.24)]:
    X, Y = P(x, h)
    d.text((X, Y + 14), ("%.2f" % h).replace(".", ","), font=font(17, False), fill=BLANC, anchor="mt",
           stroke_width=3, stroke_fill=(0, 0, 0))

# bandeau des zones
zones = [(15.9, 18.50, "Z1 Le damier"), (18.50, 19.89, "Z2 Coin repas"), (19.89, 21.45, "Z3 Tiroirs + plan"),
         (21.45, 22.25, "Z4 Évier"), (22.25, 23.44, "Z5 Grille-pain"), (23.44, 25.0, "Z6 Chat + chatière")]
y0 = P(0, 2.66)[1] - 58
for k, (a, b, t) in enumerate(zones):
    xa, xb = P(a, 0)[0], P(b, 0)[0]
    d.rectangle([xa + 2, y0, xb - 2, y0 + 44], fill=(40, 30, 80, 230) if k % 2 else (70, 40, 110, 230))
    d.text(((xa + xb) / 2, y0 + 22), t, font=font(22 if xb - xa > 200 else 18), fill=BLANC, anchor="mm")
d.text((30, 26), "NIVEAU 3 — LA CUISINE · coupe de level design (blockout v1, 26/11/2026)", font=font(34), fill=BLANC)
d.text((30, 72), "Couloir de jeu Y = 3,70 · sol à −2,60 m · hauteurs en m au-dessus du carrelage · Clic = 0,15 m",
       font=font(22, False), fill=(200, 200, 230))

# légende
ly = P(0, 0)[1] + 40
items = [(JAUNE, "1. Principal : seau → chaise → table → plan → grappin G1 → grille-pain"),
         (CYAN, "2. Route basse : sous la table → tiroirs (levier-cuillère) · fin sûre : gamelle → chat"),
         (MAGENTA, "3. Expert : G1 → torchon G2 → plongée sur le paillasson"),
         (ROUGE, "Aspirateur-robot : patrouille du sol (Z1-Z2)"),
         (VERT, "Clés secrètes K1 évier · K2 dessus du placard · K3 gamelle")]
for k, (col, t) in enumerate(items):
    x = 30 + (k % 2) * 960
    y = ly + (k // 2) * 40
    d.line([(x, y + 14), (x + 46, y + 14)], fill=col, width=7)
    d.text((x + 60, y), t, font=font(22, False), fill=BLANC)

im.save(os.path.join(DIR, "01-plan-coupe-LD.png"))
print("ok", os.path.join(DIR, "01-plan-coupe-LD.png"))
