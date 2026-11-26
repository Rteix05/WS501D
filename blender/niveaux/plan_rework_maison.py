# -*- coding: utf-8 -*-
"""Plan schematique du rework de la maison (vue de dessus de l'etage et du rez-de-chaussee + coupe).
Sortie : docs/niveaux/rework/01-plan-rework.png
"""
import os
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, "..", "..", "docs", "niveaux", "rework"))
os.makedirs(OUT, exist_ok=True)
W, H = 2400, 1500
im = Image.new("RGB", (W, H), (16, 14, 32))
d = ImageDraw.Draw(im, "RGBA")

def font(sz, bold=True):
    return ImageFont.truetype("C:/Windows/Fonts/" + ("segoeuib.ttf" if bold else "segoeui.ttf"), sz)

S = 36.0                      # px par metre
OX = 90                       # X = -1 m -> 90 px (on dessine X de -1 a 63)
def px(x):
    return OX + (x + 1.0) * S

def strip(y0, title):
    d.text((30, y0 - 46), title, font=font(30), fill=(235, 235, 255))

def room(x0, x1, y_top, y_bot, Y0, Y1, label, col, dashed=False, sub=None):
    """Y0..Y1 en metres (Y monde, vers le haut = fond) projete sur la bande [y_top, y_bot] (px)."""
    span = 6.5                # bande couvrant Y -3.5 .. 3.0 (fond de la maison en haut)
    def py(Y):
        return y_top + (3.0 - Y) / span * (y_bot - y_top)
    box = [px(x0), py(Y1), px(x1), py(Y0)]
    if dashed:
        x, y, x2, y2 = box
        for (a, b) in [((x, y), (x2, y)), ((x2, y), (x2, y2)), ((x2, y2), (x, y2)), ((x, y2), (x, y))]:
            L = ((b[0] - a[0]) ** 2 + (b[1] - a[1]) ** 2) ** 0.5
            n = max(1, int(L / 14))
            for i in range(0, n, 2):
                t0, t1 = i / n, min(1, (i + 1) / n)
                d.line([(a[0] + (b[0] - a[0]) * t0, a[1] + (b[1] - a[1]) * t0),
                        (a[0] + (b[0] - a[0]) * t1, a[1] + (b[1] - a[1]) * t1)], fill=col, width=3)
        d.text(((x + x2) / 2, y + 16), label, font=font(17, False), fill=col, anchor="mm")
    else:
        d.rectangle(box, fill=col + (70,), outline=col, width=4)
        d.text(((box[0] + box[2]) / 2, (box[1] + box[3]) / 2 - (12 if sub else 0)), label, font=font(24),
               fill=(255, 255, 255), anchor="mm")
        if sub:
            d.text(((box[0] + box[2]) / 2, (box[1] + box[3]) / 2 + 18), sub, font=font(17, False),
                   fill=(225, 225, 240), anchor="mm")
    return py

# axe des X
for x in range(0, 63, 5):
    d.line([(px(x), 108), (px(x), 1080)], fill=(60, 55, 95), width=1)
    d.text((px(x), 96), "%d m" % x, font=font(16, False), fill=(150, 150, 190), anchor="mm")

C_N1, C_N2, C_CL, C_N3, C_SAL, C_OLD, C_N4 = (120, 140, 255), (170, 120, 255), (60, 220, 200), (255, 190, 60), \
    (255, 110, 110), (160, 160, 160), (110, 220, 110)
# --- etage
y0, y1 = 150, 470
strip(y0, "ÉTAGE (sol à 0 m) — inchangé en position, agrandi seulement avec l'accord de Ramo")
room(-4.0, 7.8, y0, y1, -3.45, 0.87, "1. CHAMBRE", C_N1, sub="agrandie vers la gauche : 7,8 → 11,8 m (optionnel)")
room(6.3, 12.3, y0, y1, 0.87, 2.45, "couloir étage", C_N2)
room(12.3, 15.3, y0, y1, 0.87, 2.45, "2. ESCALIER", C_N2, sub="descend de 2,60 m")
room(0.0, 7.8, y0, y1, -3.45, 0.87, "chambre actuelle", C_OLD, dashed=True)
# --- rez-de-chaussee
y0, y1 = 620, 1060
strip(y0, "REZ-DE-CHAUSSÉE (sol à −2,60 m) — tout avance vers la droite, couloir de jeu Y = 2,15 partout")
room(2.0, 12.1, y0, y1, -1.30, 2.45, "salon actuel (déplacé)", C_OLD, dashed=True)
room(15.7, 25.0, y0, y1, 0.49, 4.15, "cuisine actuelle (déplacée)", C_OLD, dashed=True)
room(12.3, 29.0, y0, y1, -0.20, 2.45, "3. COULOIR INFÉRIEUR (nouveau)", C_CL,
     sub="sous l'escalier → hall d'entrée double hauteur → porte de la cuisine · 16,7 m")
room(29.0, 43.5, y0, y1, -2.30, 2.52, "4. CUISINE", C_N3, sub="9,3 → 14,5 m · plafond 3,0 m")
room(43.5, 59.5, y0, y1, -2.60, 2.52, "5. SALON", C_SAL, sub="10,1 → 16 m · plafond en pente jusqu'à 4,5 m")
room(59.5, 62.5, y0, y1, -2.60, 2.52, "→ jardin", C_N4)
py = lambda Y: y0 + (3.0 - Y) / 6.5 * (y1 - y0)
d.line([(px(12.3), py(2.15)), (px(59.5), py(2.15))], fill=(255, 230, 90), width=3)
d.text((px(20.0), py(2.15) - 14), "couloir de jeu Y = 2,15 (continu de l'escalier au jardin)", font=font(17, False),
       fill=(255, 230, 90))
# legendes de connexions
for (x, t) in [(12.3, "pied de l'escalier"), (29.0, "porte cuisine"), (43.5, "passage cuisine → salon"),
               (59.5, "porte-fenêtre")]:
    d.ellipse([px(x) - 9, py(2.15) - 9, px(x) + 9, py(2.15) + 9], fill=(255, 230, 90))
    d.text((px(x) + 6, py(-2.9)), t, font=font(16), fill=(255, 230, 90))

# --- tableau de synthese
ty = 1110
d.text((30, ty), "Progression : 1. Chambre → 2. Escalier (avec le couloir de l'étage) → 3. Couloir inférieur → "
       "4. Cuisine → 5. Salon (→ jardin)", font=font(26), fill=(255, 255, 255))
rows = [("Pièce", "Longueur actuelle", "Proposée", "Plafond", "Parcours principal (vérifié)", "Durée (course 0,60 m/s)"),
        ("Chambre", "7,8 m", "plus tard (avec Ramo)", "2,6 m", "≈ 8 m aujourd'hui", "≈ 13 s"),
        ("Couloir inférieur", "—", "16,7 m", "2,35 → 3,6 m", "29,5 m (+ 16 m d'exploration)", "≈ 52 s"),
        ("Cuisine", "9,3 m (≈ 8 m, 13 s)", "14,5 m", "3,0 m", "27,8 m (boucle forcée)", "≈ 51 s"),
        ("Salon", "10,1 m (≈ 10 m, 17 s)", "16,0 m", "2,8 → 4,5 m", "36,2 m (boucle forcée)", "≈ 63 s")]
cx = [30, 300, 560, 800, 980, 1400]
for r, row in enumerate(rows):
    y = ty + 50 + r * 46
    if r == 0:
        d.rectangle([24, y - 6, 1700, y + 34], fill=(60, 45, 110))
    for c, t in enumerate(row):
        d.text((cx[c], y), t, font=font(21, r == 0), fill=(255, 255, 255))
d.text((1760, ty + 56), "Parcours ≈ 3 × la longueur\nde la pièce, grâce à la\nverticalité (montées,\ntraversées hautes,\n"
       "descentes) et aux\nchemins secondaires.", font=font(21, False), fill=(200, 200, 235))
d.text((30, 20), "OUT! — Rework de la maison : nouveau plan proposé (26/11/2026)", font=font(40), fill=(255, 255, 255))
im.save(os.path.join(OUT, "01-plan-rework.png"))
print("ok")
