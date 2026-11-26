# -*- coding: utf-8 -*-
"""Images de la page Sparkly (financement participatif fictif) tirées des rendus de la bande-annonce.
Usage : python sparkly.py <images_rendues> <polices> <sortie>"""
import os, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageEnhance

SRC, FONTS, OUT = sys.argv[1:4]
W, H = 1920, 1080
INK, RED, CREAM, YEL, TEAL, LILAC = (20, 16, 31), (255, 59, 59), (255, 248, 236), (255, 200, 31), (25, 181, 165), (155, 120, 255)

def bungee(sz): return ImageFont.truetype(os.path.join(FONTS, "Bungee-Regular.ttf"), sz)
def archivo(sz, wght=650):
    f = ImageFont.truetype(os.path.join(FONTS, "Archivo.ttf"), sz)
    try:
        ax = [str(x.get('name', b'')).lower() for x in f.get_variation_axes()]
        f.set_variation_by_axes([wght if 'weight' in n else 100 for n in ax])
    except Exception: pass
    return f

def text_img(txt, font, fill, stroke=0, shadow=0):
    bb = font.getbbox(txt, stroke_width=stroke)
    im = Image.new("RGBA", (bb[2] - bb[0] + 2 * stroke + shadow + 8, bb[3] - bb[1] + 2 * stroke + shadow + 8))
    d = ImageDraw.Draw(im); o = (-bb[0] + stroke + 4, -bb[1] + stroke + 4)
    if shadow: d.text((o[0] + shadow, o[1] + shadow), txt, font=font, fill=INK, stroke_width=stroke, stroke_fill=INK)
    d.text(o, txt, font=font, fill=fill, stroke_width=stroke, stroke_fill=INK)
    return im

def badge(txt, sz, bg, fg, pad=(28, 12)):
    t = text_img(txt, bungee(sz), fg)
    w, h = t.width + 2 * pad[0], t.height + 2 * pad[1]
    im = Image.new("RGBA", (w + 16, h + 16)); d = ImageDraw.Draw(im)
    d.rounded_rectangle((10, 12, w + 10, h + 12), 18, fill=INK)
    d.rounded_rectangle((2, 2, w + 2, h + 2), 18, fill=bg, outline=INK, width=5)
    im.alpha_composite(t, (2 + pad[0], 2 + pad[1] - 2))
    return im

def shade(im, side):
    """dégradé sombre pour lire le texte : 'left', 'bottom' ou 'top'"""
    g = Image.new("RGBA", (W, H)); d = ImageDraw.Draw(g)
    for i in range(0, 900, 6):
        a = int(200 * (1 - i / 900) ** 1.6)
        if side == 'left': d.rectangle((i, 0, i + 6, H), fill=INK + (a,))
        elif side == 'bottom': d.rectangle((0, H - i - 6, W, H - i), fill=INK + (int(a * 0.9),))
        else: d.rectangle((0, i * 0.6, W, i * 0.6 + 4), fill=INK + (int(a * 0.8),))
    im.alpha_composite(g)

def base(f):
    im = Image.open(os.path.join(SRC, f"f{f:04d}.png")).convert("RGB").resize((W, H), Image.LANCZOS)
    im = ImageEnhance.Color(im).enhance(1.12); im = ImageEnhance.Contrast(im).enhance(1.05)
    return im.convert("RGBA")

def put(im, layer, x, y): im.alpha_composite(layer, (int(x), int(y)))

def lines(im, items, x, y, gap=10):
    for lay in items:
        put(im, lay, x, y); y += lay.height + gap
    return y

os.makedirs(OUT, exist_ok=True)

# 1. couverture
im = base(650); shade(im, 'top')
logo = text_img("OUT!", bungee(260), RED, stroke=18, shadow=12)
put(im, logo, (W - logo.width) / 2, 40)
tg = text_img("Trois jouets. Un aspirateur. Une seule nuit pour s'enfuir.", archivo(46), CREAM, stroke=7, shadow=4)
put(im, tg, (W - tg.width) / 2, 330)
b = badge("SOUTENEZ LE PROJET", 34, YEL, INK); put(im, b, (W - b.width) / 2, 420)
im.convert("RGB").save(os.path.join(OUT, "01_couverture.jpg"), quality=92)

# 2. les héros
im = base(150); shade(im, 'bottom')
t = text_img("LES HÉROS DU BAC À JOUETS", bungee(64), CREAM, stroke=10, shadow=8)
s = text_img("Duck, Cosmo et Agent Banane : choisis ton jouet et file avant l'aube.", archivo(40), CREAM, stroke=6)
put(im, t, (W - t.width) / 2, H - 250); put(im, s, (W - s.width) / 2, H - 140)
for txt, col, fg, x in (("DUCK", YEL, INK, 1290), ("COSMO", LILAC, CREAM, 1000), ("AGENT BANANE", RED, CREAM, 560)):
    b = badge(txt, 28, col, fg, pad=(18, 8)); put(im, b, x, 195)
im.convert("RGB").save(os.path.join(OUT, "02_les_heros.jpg"), quality=92)

# 3. le boss
im = base(110); shade(im, 'left')
b = badge("LE BOSS", 34, RED, CREAM); put(im, b, 110, 300)
y = lines(im, [text_img("L'ASPIRATEUR", bungee(96), CREAM, stroke=12, shadow=10)], 100, 400)
lines(im, [text_img("Il ne dort jamais. Il aspire tout.", archivo(42), CREAM, stroke=6),
           text_img("Et ce soir, c'est vous qu'il veut.", archivo(42), YEL, stroke=6)], 110, y + 10)
im.convert("RGB").save(os.path.join(OUT, "03_le_boss.jpg"), quality=92)

# 4. le gameplay
im = base(385); shade(im, 'bottom')
t = text_img("COURS. SAUTE. GLISSE. GRAPPINE.", bungee(70), CREAM, stroke=10, shadow=8)
s = text_img("Un jeu de course-poursuite en 2,5D dans une maison géante.", archivo(40), CREAM, stroke=6)
put(im, t, (W - t.width) / 2, H - 250); put(im, s, (W - s.width) / 2, H - 140)
for txt, col, fg, x, y in (("DOUBLE SAUT", YEL, INK, 120, 90), ("GLISSADE", TEAL, CREAM, 470, 90), ("GRAPPIN", LILAC, CREAM, 760, 90)):
    put(im, badge(txt, 30, col, fg, pad=(20, 9)), x, y)
im.convert("RGB").save(os.path.join(OUT, "04_gameplay.jpg"), quality=92)

# 5. le multijoueur
im = base(530); shade(im, 'bottom')
b = badge("1 À 4 JOUEURS", 30, YEL, INK, pad=(22, 9))
t = text_img("TON TÉLÉPHONE EST LA MANETTE", bungee(70), CREAM, stroke=10, shadow=8)
s1 = text_img("Le jeu s'affiche sur la télé, chacun joue depuis son téléphone.", archivo(38), CREAM, stroke=6)
s2 = text_img("Scanne le QR code : pas de manette à acheter, pas d'appli à installer.", archivo(38), YEL, stroke=6)
y = H - 60 - s2.height - s1.height - t.height - b.height - 24
for lay in (b, t, s1, s2):
    put(im, lay, (W - lay.width) / 2, y); y += lay.height + 8
im.convert("RGB").save(os.path.join(OUT, "05_multijoueur.jpg"), quality=92)
print("OK", OUT)
