# -*- coding: utf-8 -*-
"""Habillage de la bande-annonce OUT! (titres, étiquettes, logo) sur les images rendues.
Usage : python compose.py <images_rendues> <screen.json> <polices> <sortie> [image ...]
Charte : celle de l'écran titre (docs/ecrans/01-titre.svg) — Bungee + Archivo,
rouge #FF3B3B, encre #14101F, crème #FFF8EC, jaune #FFC81F."""
import sys, os, json, math
from PIL import Image, ImageDraw, ImageFont, ImageFilter

SRC, SCREEN, FONTS, OUT = sys.argv[1:5]
ONLY = [int(x) for x in sys.argv[5:]]
W, H = 1920, 1080
INK, RED, CREAM, YEL, TEAL, LILAC = (20, 16, 31), (255, 59, 59), (255, 248, 236), (255, 200, 31), (25, 181, 165), (155, 120, 255)
scr = json.load(open(SCREEN)); SH = scr["shots"]; POS = scr["frames"]
S3, S4, S5, S6, IMP, S7, S8 = (SH[k] for k in ("S3", "S4", "S5", "S6", "IMP", "S7", "S8"))
END = 721

_fc = {}
def bungee(sz):
    k = ('b', sz)
    if k not in _fc: _fc[k] = ImageFont.truetype(os.path.join(FONTS, "Bungee-Regular.ttf"), sz)
    return _fc[k]
def archivo(sz, wght=650):
    k = ('a', sz, wght)
    if k not in _fc:
        f = ImageFont.truetype(os.path.join(FONTS, "Archivo.ttf"), sz)
        try:
            ax = [str(x.get('name', b'')).lower() for x in f.get_variation_axes()]
            f.set_variation_by_axes([wght if 'weight' in n else 100 for n in ax])
        except Exception:
            try: f.set_variation_by_name('SemiBold')
            except Exception: pass
        _fc[k] = f
    return _fc[k]

def ease_back(u):  # dépassement puis retour (effet « pop »)
    u = max(0.0, min(1.0, u)); c = 1.9
    return 1 + (c + 1) * (u - 1) ** 3 + c * (u - 1) ** 2
def env(f, a, b, fin=6, fout=6):
    if f < a or f > b: return 0.0
    return max(0.0, min(1.0, (f - a) / fin, (b - f) / fout))

def text_img(txt, font, fill, stroke=0, stroke_fill=INK, shadow=0):
    bb = font.getbbox(txt, stroke_width=stroke)
    w, h = bb[2] - bb[0] + 2 * stroke + shadow + 8, bb[3] - bb[1] + 2 * stroke + shadow + 8
    im = Image.new("RGBA", (w, h))
    d = ImageDraw.Draw(im)
    o = (-bb[0] + stroke + 4, -bb[1] + stroke + 4)
    if shadow:
        d.text((o[0] + shadow, o[1] + shadow), txt, font=font, fill=INK, stroke_width=stroke, stroke_fill=INK)
    d.text(o, txt, font=font, fill=fill, stroke_width=stroke, stroke_fill=stroke_fill)
    return im

def badge(txt, sz, bg, fg, pad=(34, 16), outline=7, radius=22):
    t = text_img(txt, bungee(sz), fg, stroke=0)
    w, h = t.width + 2 * pad[0], t.height + 2 * pad[1]
    im = Image.new("RGBA", (w + 16, h + 16))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((10, 12, w + 10, h + 12), radius, fill=INK)                      # ombre portée
    d.rounded_rectangle((2, 2, w, h), radius, fill=bg, outline=INK, width=outline)
    im.alpha_composite(t, (2 + pad[0], 2 + pad[1] - 2))
    return im

def place(base, im, cx, cy, scale=1.0, rot=0.0, alpha=1.0):
    if scale <= 0.01 or alpha <= 0.01: return
    if scale != 1.0:
        im = im.resize((max(1, int(im.width * scale)), max(1, int(im.height * scale))), Image.LANCZOS)
    if rot: im = im.rotate(rot, resample=Image.BICUBIC, expand=True)
    if alpha < 1.0:
        im = im.copy(); a = im.getchannel('A').point(lambda v: int(v * alpha)); im.putalpha(a)
    base.alpha_composite(im, (int(cx - im.width / 2), int(cy - im.height / 2)))

def starburst(r_out, r_in, n, fill):
    s = int(r_out * 2 + 30); im = Image.new("RGBA", (s, s)); d = ImageDraw.Draw(im)
    def pts(ro, ri, off=(0, 0)):
        return [(s / 2 + off[0] + (ro if k % 2 == 0 else ri) * math.cos(k * math.pi / n),
                 s / 2 + off[1] + (ro if k % 2 == 0 else ri) * math.sin(k * math.pi / n)) for k in range(2 * n)]
    d.polygon(pts(r_out, r_in, (10, 12)), fill=INK)
    d.polygon(pts(r_out, r_in), fill=fill, outline=INK, width=8)
    return im

# ------------------------------------------------------------------ éléments précalculés
STICKERS = [  # (texte, début, fin, fond, texte, x, y, rotation)
    ("DOUBLE SAUT !", S3 + 6, S3 + 30, YEL, INK, 360, 170, 6),
    ("GLISSADE !", S3 + 38, S4 - 2, TEAL, CREAM, 1540, 170, -5),
    ("ESQUIVE !", S4 + 28, S5 - 2, RED, CREAM, 380, 880, 5),
    ("GRAPPIN !", S5 + 3, S5 + 34, LILAC, CREAM, 1500, 190, -6),
]
STK = {s[0]: badge(s[0], 62, s[3], s[4]) for s in STICKERS}
CAPTIONS = [
    ("Cette nuit, les jouets prennent la fuite…", 16, 80),
    ("…mais la maison a un gardien.", 88, 136),
]
CAP = {c[0]: text_img(c[0], archivo(50), CREAM, stroke=6, shadow=4) for c in CAPTIONS}
BOSS = badge("BOSS : L'ASPIRATEUR", 52, RED, CREAM)
BOOM_BURST = starburst(250, 165, 14, YEL)
BOOM_TXT = text_img("BOUM !", bungee(130), RED, stroke=12, shadow=8)
NAMES = {'Duck': ("DUCK", YEL, INK), 'Cosmo': ("COSMO", LILAC, CREAM), 'Banana': ("AGENT BANANE", RED, CREAM)}
NAME_IM = {k: badge(v[0], 30, v[1], v[2], pad=(20, 9), outline=5, radius=16) for k, v in NAMES.items()}
LOGO = text_img("OUT!", bungee(300), RED, stroke=20, shadow=14)
TAGLINE = text_img("Traverse la maison avant l'aube.", archivo(48), CREAM, stroke=7, shadow=4)
INFO = badge("PROJET EN COURS  ·  SAÉ WS501D  ·  MMI TROYES 2026", 30, YEL, INK, pad=(28, 10), outline=5, radius=16)
INFO2 = text_img("Jeu d'arcade 2,5D  ·  1 à 4 joueurs  ·  téléphone + télévision", archivo(34, 600), CREAM, stroke=5)
WIP = text_img("VERSION DE TRAVAIL  ·  NOV. 2026", archivo(24, 700), CREAM, stroke=4)

def compose(f):
    base = Image.open(os.path.join(SRC, f"f{f:04d}.png")).convert("RGBA")
    if base.size != (W, H): base = base.resize((W, H), Image.LANCZOS)
    ov = Image.new("RGBA", (W, H))
    # légendes
    for txt, a, b in CAPTIONS:
        al = env(f, a, b, 8, 8)
        if al: place(ov, CAP[txt], W / 2, H - 110 + 12 * (1 - al), alpha=al)
    # carte BOSS
    if 104 <= f <= 138:
        u = (f - 104) / 7; al = env(f, 104, 138, 1, 6)
        place(ov, BOSS, W / 2, 150, ease_back(u), -3, al)
    # étiquettes des mécaniques
    for txt, a, b, _, _, x, y, rot in STICKERS:
        if a <= f <= b:
            sc = ease_back((f - a) / 7) if f < b - 4 else max(0, (b - f) / 4)
            place(ov, STK[txt], x, y, sc, rot + 2 * math.sin(f * 0.35))
    # impact : flash + BOUM
    if IMP <= f <= IMP + 26:
        t = f - IMP
        if t < 3:
            fl = Image.new("RGBA", (W, H), (255, 252, 240, int(230 * (1 - t / 3)))); ov.alpha_composite(fl)
        p = POS[str(f)]['Vac']; cx = min(max(p[0] * W, 420), W - 420); cy = min(max(p[1] * H - 120, 300), H - 300)
        sc = ease_back(t / 6) if t < 20 else max(0, (26 - t) / 6)
        place(ov, BOOM_BURST, cx, cy, sc * (1 + 0.04 * math.sin(t * 1.7)), 8 + t * 0.6)
        place(ov, BOOM_TXT, cx, cy, sc, 8)
    # noms pendant les emotes
    for k, delay in (('Duck', 0), ('Cosmo', 6), ('Banana', 12)):
        a = S7 + 34 + delay
        if a <= f < S8 - 4:
            p = POS[str(f)][k]
            sc = ease_back((f - a) / 7) if f < S8 - 8 else max(0, (S8 - 4 - f) / 4)
            place(ov, NAME_IM[k], p[0] * W, p[1] * H - 40, sc, 0)
    # écran de fin
    if f >= S8 + 6:
        t = f - S8 - 6
        dim = Image.new("RGBA", (W, H)); dd = ImageDraw.Draw(dim)
        for y in range(0, 560, 8):  # dégradé sombre en haut pour lire le logo
            dd.rectangle((0, y, W, y + 8), fill=(20, 16, 31, int(150 * (1 - y / 560) * min(1, t / 8))))
        ov.alpha_composite(dim)
        pulse = 1 + 0.025 * max(0, math.cos((t % 10) / 10 * 2 * math.pi)) * (t > 12)
        place(ov, LOGO, W / 2, 255, ease_back(t / 9) * pulse, -3 + 1.5 * math.sin(t * 0.08))
        if t >= 14: place(ov, TAGLINE, W / 2, 475, 1, 0, env(f, S8 + 20, END + 20, 8, 1))
        if t >= 28: place(ov, INFO, W / 2, H - 62, ease_back((t - 28) / 7), 0)
        if t >= 40: place(ov, INFO2, W / 2, H - 140, 1, 0, env(f, S8 + 46, END + 20, 8, 1))
    if f < S8 + 6:
        place(ov, WIP, W - WIP.width / 2 - 28, 30 + WIP.height / 2, 1, 0, 0.55)
    out = Image.alpha_composite(base, ov)
    # fondus au noir
    k = 1.0
    if f <= 12: k = f / 12
    if f >= END - 12: k = (END - f) / 12
    if f == S3 or f == S8: k = min(k, 0.0) + 0.6   # petit « clignement » sur les coupes fortes
    if k < 1: out = Image.blend(Image.new("RGBA", (W, H), (0, 0, 0, 255)), out, max(0, k))
    out.convert("RGB").save(os.path.join(OUT, f"c{f:04d}.png"), compress_level=1)

os.makedirs(OUT, exist_ok=True)
frames = ONLY or range(1, END + 1)
for f in frames:
    if os.path.exists(os.path.join(SRC, f"f{f:04d}.png")): compose(f)
print("OK", len(list(frames)))
