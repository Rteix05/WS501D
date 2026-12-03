# -*- coding: utf-8 -*-
"""Textures du côté du frigo (cuisine) : dessins d'enfant aux feutres, cartes postales du monde, post-it.
Usage : python textures_frigo.py  -> docs/niveaux/rework/textures/frigo_*.png
Tout est dessiné ici (aucune image externe). Easter eggs : Clic poursuivi par l'aspirateur (« OUT! »),
carte postale de Troyes (MMI) avec un timbre canard (borne Anatidae), post-it du carton des dons."""
import math, os, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, "..", "..", "docs", "niveaux", "rework", "textures"))
os.makedirs(OUT, exist_ok=True)
F = "C:/Windows/Fonts/"
def font(name, sz):
    for n in (name, "comic.ttf", "arial.ttf"):
        try: return ImageFont.truetype(F + n, sz)
        except OSError: pass
    return ImageFont.load_default()

def papier(w, h, teinte=(250, 248, 240), grain=6, seed=0):
    rnd = random.Random(seed)
    im = Image.new("RGB", (w, h), teinte)
    px = im.load()
    for y in range(0, h, 2):
        for x in range(0, w, 2):
            d = rnd.randint(-grain, grain)
            c = tuple(max(0, min(255, v + d)) for v in teinte)
            px[x, y] = c
    return im

# ---------------------------------------------------------------- feutre « d'enfant »
class Feutre:
    def __init__(self, im, seed):
        self.d = ImageDraw.Draw(im, "RGBA"); self.r = random.Random(seed)
    def j(self, p, a=3):
        return (p[0] + self.r.uniform(-a, a), p[1] + self.r.uniform(-a, a))
    def trait(self, pts, col, w=9, a=2.5, passes=2):
        for _ in range(passes):
            q = [self.j(p, a) for p in pts]
            self.d.line(q, fill=col + (215,), width=w, joint="curve")
    def cercle(self, c, r, col, w=9, n=36):
        pts = [(c[0] + r * math.cos(t * 2 * math.pi / n), c[1] + r * math.sin(t * 2 * math.pi / n)) for t in range(n + 2)]
        self.trait(pts, col, w)
    def gribouille(self, poly, col, pas=13, w=10, ang=0.6):
        # remplissage en hachures irrégulières, coupé au polygone (à la main, comme un enfant)
        xs = [p[0] for p in poly]; ys = [p[1] for p in poly]
        mask = Image.new("L", (int(max(xs)) + 40, int(max(ys)) + 40), 0)
        ImageDraw.Draw(mask).polygon(poly, fill=255)
        hatch = Image.new("RGBA", mask.size, (0, 0, 0, 0)); hd = ImageDraw.Draw(hatch)
        L = max(mask.size) * 5
        for k in range(-L, L, pas):
            a = (k, 0); b = (k + L * math.cos(ang), L * math.sin(ang))
            hd.line([self.j(a, 4), self.j(b, 4)], fill=col + (190,), width=w)
        hatch.putalpha(Image.composite(hatch.getchannel("A"), Image.new("L", mask.size, 0), mask))
        base = self.d._image
        base.alpha_composite(hatch.crop((0, 0) + base.size)) if base.mode == "RGBA" else base.paste(hatch.crop((0, 0) + base.size), (0, 0), hatch.crop((0, 0) + base.size))
    def soleil(self, c, r, col=(255, 200, 0)):
        self.gribouille([(c[0] + r * math.cos(t / 10 * 6.283), c[1] + r * math.sin(t / 10 * 6.283)) for t in range(10)], col, 9, 8)
        self.cercle(c, r, (255, 170, 0), 8)
        for k in range(11):
            t = k / 11 * 6.283
            self.trait([(c[0] + (r + 12) * math.cos(t), c[1] + (r + 12) * math.sin(t)), (c[0] + (r + 45) * math.cos(t), c[1] + (r + 45) * math.sin(t))], (255, 175, 0), 8)
    def nuage(self, c, s, col=(70, 150, 235)):
        for dx, dy, r in ((-0.6, 0.1, 0.45), (0, -0.2, 0.6), (0.65, 0.05, 0.45), (0.1, 0.25, 0.5)):
            self.gribouille([(c[0] + dx * s + r * s * math.cos(t / 12 * 6.283), c[1] + dy * s + r * s * math.sin(t / 12 * 6.283)) for t in range(12)], col, 10, 9, 0.2)
    def herbe(self, w, y, col=(40, 170, 90)):
        for x in range(10, w, 14):
            h = self.r.uniform(18, 45)
            self.trait([(x, y), (x + self.r.uniform(-8, 8), y - h)], col, 6, 1.5, 1)
    def bonhomme(self, x, y, s, col, cheveux=None):
        self.cercle((x, y), 28 * s, (40, 30, 30), 7)
        self.trait([(x - 10 * s, y - 4 * s), (x - 9 * s, y - 2 * s)], (40, 30, 30), 6, 0.5, 1)
        self.trait([(x + 9 * s, y - 4 * s), (x + 10 * s, y - 2 * s)], (40, 30, 30), 6, 0.5, 1)
        self.trait([(x - 12 * s, y + 9 * s), (x, y + 15 * s), (x + 12 * s, y + 9 * s)], (200, 40, 40), 5, 0.8, 1)
        corps = [(x - 26 * s, y + 120 * s), (x, y + 30 * s), (x + 26 * s, y + 120 * s)]
        self.gribouille(corps, col, 10, 9)
        self.trait(corps + [corps[0]], col, 7)
        self.trait([(x - 10 * s, y + 120 * s), (x - 14 * s, y + 175 * s)], (40, 30, 30), 7)
        self.trait([(x + 10 * s, y + 120 * s), (x + 14 * s, y + 175 * s)], (40, 30, 30), 7)
        self.trait([(x - 18 * s, y + 60 * s), (x - 55 * s, y + 85 * s)], (40, 30, 30), 7)
        self.trait([(x + 18 * s, y + 60 * s), (x + 55 * s, y + 85 * s)], (40, 30, 30), 7)
        if cheveux:
            for k in range(-3, 4):
                self.trait([(x + k * 8 * s, y - 26 * s), (x + k * 11 * s, y - 45 * s)], cheveux, 6, 1.5, 1)

def signe(im, txt, pos, col=(60, 60, 200), sz=44, ang=-6):
    t = Image.new("RGBA", (600, 120), (0, 0, 0, 0))
    ImageDraw.Draw(t).text((10, 10), txt, font=font("comic.ttf", sz), fill=col + (230,))
    t = t.rotate(ang, expand=True, resample=Image.BICUBIC)
    im.alpha_composite(t, pos)

# ---------------------------------------------------------------- 1. la voiture rouge (comme la photo de référence)
def dessin_voiture():
    W, H = 1300, 920
    im = papier(W, H, seed=1).convert("RGBA"); f = Feutre(im, 11)
    f.nuage((260, 170), 110); f.nuage((620, 120), 70); f.soleil((1040, 170), 70)
    f.herbe(W, 840)
    f.gribouille([(60, 860), (W - 60, 820), (W - 60, 880), (60, 900)], (60, 190, 110), 12, 10, 0.1)
    corps = [(230, 640), (300, 520), (480, 500), (560, 380), (840, 380), (930, 500), (1080, 520), (1100, 660), (230, 680)]
    f.gribouille(corps, (225, 35, 45), 12, 12)
    f.trait(corps + [corps[0]], (180, 20, 30), 9)
    vitre = [(600, 495), (640, 410), (760, 410), (800, 495)]
    f.gribouille(vitre, (110, 190, 255), 10, 9); f.trait(vitre + [vitre[0]], (40, 90, 200), 7)
    for cx in (390, 930):
        f.gribouille([(cx + 70 * math.cos(t / 12 * 6.283), 690 + 70 * math.sin(t / 12 * 6.283)) for t in range(12)], (40, 40, 60), 9, 11)
        f.cercle((cx, 690), 72, (20, 20, 30), 9); f.cercle((cx, 690), 26, (255, 210, 40), 8)
    f.trait([(1100, 560), (1180, 520)], (255, 190, 0), 7); f.trait([(1100, 580), (1190, 590)], (255, 190, 0), 7)
    f.trait([(200, 640), (140, 600), (110, 640), (150, 660)], (150, 150, 150), 6)
    signe(im, "Léo  5 ans", (980, 760), (230, 60, 120), 46, 4)
    return im

# ---------------------------------------------------------------- 2. la maison et la famille
def dessin_famille():
    W, H = 1300, 920
    im = papier(W, H, seed=2).convert("RGBA"); f = Feutre(im, 22)
    f.soleil((980, 150), 75); f.nuage((660, 150), 70); f.nuage((1180, 330), 55)
    f.herbe(W, 860, (50, 180, 110)); f.herbe(W, 840, (90, 200, 90))
    mur = [(90, 470), (330, 470), (330, 780), (90, 780)]
    f.gribouille(mur, (255, 185, 40), 12, 11); f.trait(mur + [mur[0]], (200, 120, 0), 8)
    toit = [(60, 480), (210, 320), (360, 480)]
    f.gribouille(toit, (40, 170, 160), 12, 11); f.trait(toit + [toit[0]], (20, 120, 110), 8)
    fen = [(150, 540), (260, 540), (260, 640), (150, 640)]
    f.gribouille(fen, (90, 170, 255), 10, 8); f.trait(fen + [fen[0]], (40, 80, 200), 6)
    f.trait([(205, 540), (205, 640)], (40, 80, 200), 6); f.trait([(150, 590), (260, 590)], (40, 80, 200), 6)
    for i, (x, s, c, h) in enumerate([(520, 1.15, (220, 40, 60), (120, 70, 40)), (680, 0.85, (130, 60, 200), (240, 200, 40)),
                                       (820, 0.8, (40, 140, 220), None), (1000, 1.2, (150, 70, 200), (60, 40, 30))]):
        f.bonhomme(x, 470 + (1.2 - s) * 120, s, c, h)
    # Clic, petit, au bout de la main (le jouet de la famille)
    f.gribouille([(1095, 720), (1135, 720), (1135, 790), (1095, 790)], (255, 210, 40), 7, 7)
    f.cercle((1115, 700), 20, (40, 160, 160), 7); f.trait([(1135, 745), (1165, 735), (1170, 760)], (230, 170, 0), 6)
    signe(im, "MA FAMILLE", (420, 60), (60, 60, 200), 58, -4)
    return im

# ---------------------------------------------------------------- 3. easter egg : « OUT! » (Clic poursuivi par l'aspirateur-robot)
def dessin_out():
    W, H = 920, 1300
    im = papier(W, H, (252, 250, 236), seed=3).convert("RGBA"); f = Feutre(im, 33)
    t = Image.new("RGBA", (900, 330), (0, 0, 0, 0)); d = ImageDraw.Draw(t)
    d.text((40, 20), "OUT!", font=font("comicbd.ttf", 230), fill=(235, 40, 60, 235), stroke_width=10, stroke_fill=(30, 30, 60, 235))
    im.alpha_composite(t.rotate(5, expand=False, resample=Image.BICUBIC), (30, 40))
    # aspirateur-robot (disque, œil rouge, dents) en bas à gauche
    disque = [(250 + 200 * math.cos(t / 20 * 6.283), 1020 + 80 * math.sin(t / 20 * 6.283)) for t in range(20)]
    f.gribouille(disque, (60, 60, 70), 11, 12, 0.3); f.trait(disque + [disque[0]], (20, 20, 25), 9)
    f.cercle((300, 985), 22, (230, 20, 30), 9); f.gribouille([(285, 975), (315, 975), (315, 995), (285, 995)], (255, 40, 40), 6, 8)
    for k in range(6):
        x = 120 + k * 45; f.trait([(x, 1060), (x + 20, 1090), (x + 40, 1060)], (250, 250, 250), 7, 1.5, 1)
    for k in range(4):
        f.trait([(40, 960 + k * 30), (-10 + k * 5, 950 + k * 32)], (120, 120, 140), 5, 2, 1)
    # Clic qui court (corps jaune, capuche sarcelle, clé dorée dans le dos)
    cx, cy = 640, 820
    f.gribouille([(cx - 60, cy), (cx + 60, cy), (cx + 50, cy + 160), (cx - 50, cy + 160)], (255, 205, 30), 11, 11)
    f.trait([(cx - 60, cy), (cx + 60, cy), (cx + 50, cy + 160), (cx - 50, cy + 160), (cx - 60, cy)], (200, 140, 0), 8)
    f.gribouille([(cx - 75 + 75 * math.cos(t / 14 * 6.283) + 75, cy - 70 + 70 * math.sin(t / 14 * 6.283)) for t in range(14)], (30, 160, 165), 11, 11)
    f.cercle((cx, cy - 70), 72, (10, 110, 120), 8)
    f.gribouille([(cx - 35, cy - 95), (cx + 40, cy - 95), (cx + 40, cy - 40), (cx - 35, cy - 40)], (240, 70, 60), 9, 9)
    f.trait([(cx - 15, cy - 75), (cx - 12, cy - 70)], (20, 20, 20), 9, 0.5, 1); f.trait([(cx + 18, cy - 75), (cx + 21, cy - 70)], (20, 20, 20), 9, 0.5, 1)
    f.trait([(cx - 10, cy - 55), (cx + 5, cy - 48), (cx + 20, cy - 55)], (20, 20, 20), 6, 0.5, 1)
    f.trait([(cx - 60, cy + 60), (cx - 110, cy + 40), (cx - 150, cy + 70)], (230, 170, 0), 9)
    f.cercle((cx - 165, cy + 50), 26, (230, 170, 0), 8); f.cercle((cx - 165, cy + 100), 26, (230, 170, 0), 8)
    f.trait([(cx - 30, cy + 160), (cx - 80, cy + 260)], (30, 30, 40), 10); f.trait([(cx + 30, cy + 160), (cx + 100, cy + 240)], (30, 30, 40), 10)
    f.trait([(cx + 55, cy + 40), (cx + 130, cy - 10)], (255, 205, 30), 10); f.trait([(cx - 55, cy + 40), (cx - 110, cy + 120)], (255, 205, 30), 10)
    for k in range(4):
        f.trait([(cx - 260 + k * 25, cy - 20 + k * 60), (cx - 180 + k * 25, cy - 20 + k * 60)], (150, 150, 170), 5, 2, 1)
    f.trait([(470, 1180), (860, 1180)], (40, 170, 90), 9)
    signe(im, "cours Clic !!", (420, 1190), (40, 60, 200), 54, 3)
    return im

# ---------------------------------------------------------------- cartes postales (vue « image »)
def carte(titre, sous, fond, dessin, seed, timbre=None):
    W, H = 900, 630
    im = Image.new("RGBA", (W, H), (255, 255, 255, 255)); d = ImageDraw.Draw(im)
    for y in range(H):                       # ciel en dégradé
        t = y / H; c = tuple(int(fond[0][k] * (1 - t) + fond[1][k] * t) for k in range(3))
        d.line([(0, y), (W, y)], fill=c)
    dessin(d, W, H)
    d.rectangle([0, 0, W - 1, H - 1], outline=(255, 255, 255), width=22)
    d.text((48, 36), "Greetings from", font=font("segoepr.ttf", 46), fill=(255, 255, 255), stroke_width=3, stroke_fill=(40, 40, 70))
    d.text((44, 92), titre, font=font("impact.ttf", 128), fill=fond[2], stroke_width=6, stroke_fill=(255, 255, 255))
    if sous: d.text((52, 238), sous, font=font("segoeuib.ttf", 34), fill=(255, 255, 255), stroke_width=3, stroke_fill=(40, 40, 70))
    if timbre: timbre(im)
    return im

def paris(d, W, H):
    d.ellipse([560, 330, 900, 700], fill=(255, 140, 120))
    d.rectangle([0, 520, W, H], fill=(80, 70, 140))
    for k in range(9): d.rectangle([k * 105 - 10, 470 - (k % 3) * 25, k * 105 + 80, 540], fill=(110, 95, 170))
    x = 660
    d.polygon([(x - 120, 560), (x - 20, 230), (x + 20, 230), (x + 120, 560), (x + 80, 560), (x, 330), (x - 80, 560)], fill=(60, 45, 70))
    d.rectangle([x - 6, 120, x + 6, 240], fill=(60, 45, 70)); d.rectangle([x - 70, 400, x + 70, 418], fill=(60, 45, 70))
    d.rectangle([x - 40, 300, x + 40, 312], fill=(60, 45, 70))

def tokyo(d, W, H):
    d.ellipse([600, 120, 760, 280], fill=(240, 50, 60))
    d.polygon([(150, 560), (470, 250), (790, 560)], fill=(90, 110, 190)); d.polygon([(390, 330), (470, 250), (550, 330), (510, 345), (470, 315), (430, 345)], fill=(255, 255, 255))
    d.rectangle([0, 540, W, H], fill=(255, 170, 200))
    for k in range(24):
        x = (k * 97) % W; y = 470 + (k * 37) % 120
        d.ellipse([x, y, x + 26, y + 20], fill=(255, 190, 215))

def newyork(d, W, H):
    for k in range(14):
        w = 50 + (k * 23) % 40; h = 170 + (k * 71) % 300; x = k * 66
        d.rectangle([x, H - h, x + w, H], fill=(40 + k * 4, 40, 90))
        for yy in range(H - h + 20, H - 20, 34):
            for xx in range(x + 8, x + w - 8, 16): d.rectangle([xx, yy, xx + 6, yy + 12], fill=(255, 220, 120))
    d.polygon([(700, 210), (730, 160), (760, 210)], fill=(70, 200, 160)); d.rectangle([712, 210, 748, 420], fill=(70, 200, 160))
    d.line([(748, 230), (790, 150)], fill=(70, 200, 160), width=12); d.ellipse([782, 128, 806, 152], fill=(255, 210, 60))

def lisboa(d, W, H):
    for k in range(7):
        x = k * 140; d.rectangle([x, 300 + (k % 2) * 40, x + 130, H], fill=[(250, 200, 120), (130, 200, 230), (250, 150, 160), (255, 235, 150)][k % 4])
        for yy in range(360 + (k % 2) * 40, 520, 60): d.rectangle([x + 25, yy, x + 55, yy + 35], fill=(255, 255, 255)); d.rectangle([x + 75, yy, x + 105, yy + 35], fill=(255, 255, 255))
    d.rounded_rectangle([200, 430, 640, 590], 30, fill=(255, 200, 0)); d.rectangle([200, 520, 640, 545], fill=(220, 40, 40))
    for k in range(5): d.rectangle([230 + k * 80, 455, 280 + k * 80, 505], fill=(150, 210, 240))
    d.line([(420, 430), (470, 330)], fill=(40, 40, 40), width=6); d.line([(0, 335), (W, 320)], fill=(40, 40, 40), width=3)
    d.ellipse([260, 570, 320, 630], fill=(40, 40, 40)); d.ellipse([520, 570, 580, 630], fill=(40, 40, 40))

def egypte(d, W, H):
    d.ellipse([90, 120, 230, 260], fill=(255, 245, 200))
    d.rectangle([0, 500, W, H], fill=(240, 190, 100))
    for (x, s, c) in ((560, 260, (225, 165, 70)), (330, 180, (210, 150, 60)), (780, 140, (230, 175, 80))):
        d.polygon([(x - s, 520), (x, 520 - s * 1.05), (x + s, 520)], fill=c); d.polygon([(x, 520 - s * 1.05), (x + s, 520), (x + s * 0.35, 520)], fill=tuple(int(v * 0.82) for v in c))
    d.line([(120, 560), (150, 470)], fill=(60, 130, 60), width=8)
    for a in (-60, -20, 20, 60): d.line([(150, 470), (150 + 60 * math.sin(math.radians(a)), 470 - 40 * math.cos(math.radians(a)) + 30)], fill=(60, 160, 70), width=10)

def troyes(d, W, H):
    # maisons à pans de bois du vieux Troyes
    for k in range(6):
        x = k * 155; c = [(250, 210, 120), (240, 160, 140), (170, 210, 230), (250, 235, 170), (210, 180, 230), (250, 190, 110)][k]
        top = 250 + (k % 2) * 40
        d.polygon([(x, top + 60), (x + 75, top), (x + 150, top + 60)], fill=(150, 70, 50))
        d.rectangle([x, top + 60, x + 150, H], fill=c)
        for yy in range(top + 60, H, 70): d.line([(x, yy), (x + 150, yy)], fill=(110, 60, 40), width=8)
        for xx in range(x, x + 151, 50): d.line([(xx, top + 60), (xx, H)], fill=(110, 60, 40), width=8)
        d.line([(x, top + 60), (x + 50, top + 130)], fill=(110, 60, 40), width=7); d.line([(x + 150, top + 60), (x + 100, top + 130)], fill=(110, 60, 40), width=7)

def timbre_canard(im):
    # timbre « ANATIDAE » : un petit canard (clin d'œil à la borne Anatidae)
    t = Image.new("RGBA", (200, 230), (0, 0, 0, 0)); d = ImageDraw.Draw(t)
    for k in range(0, 200, 16): d.ellipse([k - 6, -6, k + 6, 6], fill=(0, 0, 0, 0))
    d.rectangle([6, 6, 194, 224], fill=(255, 250, 235)); d.rectangle([20, 20, 180, 180], fill=(120, 200, 235))
    d.ellipse([50, 90, 150, 165], fill=(255, 215, 40)); d.ellipse([105, 55, 155, 105], fill=(255, 215, 40))
    d.polygon([(152, 78), (178, 86), (152, 94)], fill=(255, 130, 30)); d.ellipse([130, 70, 140, 80], fill=(20, 20, 20))
    d.text((24, 188), "ANATIDAE", font=font("segoeuib.ttf", 26), fill=(40, 60, 140))
    for k in range(0, 200, 18):
        for (x, y) in ((k, 0), (k, 230), (0, k), (200, k)): d.ellipse([x - 7, y - 7, x + 7, y + 7], fill=(0, 0, 0, 0))
    im.alpha_composite(t.rotate(-8, expand=True, resample=Image.BICUBIC), (680, 380))

def postit():
    W = 600
    im = Image.new("RGBA", (W, W), (255, 236, 110, 255)); d = ImageDraw.Draw(im)
    for y in range(W): d.line([(0, y), (W, y)], fill=(255, 236 - y // 40, 110 - y // 30))
    f = font("comic.ttf", 62)
    for i, l in enumerate(["DONS : samedi 8h", "-> le carton", "  du couloir", "(+ vieux jouets", "   du grenier !)"]):
        d.text((36, 60 + i * 95), l, font=f, fill=(30, 40, 140))
    d.line([(40, 150), (520, 150)], fill=(220, 40, 60), width=6)
    return im

if __name__ == "__main__":
    out = {
        "frigo_dessin_voiture": dessin_voiture(), "frigo_dessin_famille": dessin_famille(), "frigo_dessin_out": dessin_out(),
        "frigo_carte_paris": carte("PARIS", "", ((150, 120, 220), (255, 170, 150), (230, 50, 90)), paris, 1),
        "frigo_carte_tokyo": carte("TOKYO", "", ((255, 230, 200), (255, 200, 220), (220, 30, 60)), tokyo, 2),
        "frigo_carte_newyork": carte("NEW YORK", "", ((40, 30, 90), (230, 90, 120), (255, 210, 60)), newyork, 3),
        "frigo_carte_lisboa": carte("LISBOA", "", ((120, 200, 255), (255, 230, 200), (230, 60, 50)), lisboa, 4),
        "frigo_carte_egypte": carte("LE CAIRE", "", ((255, 170, 80), (255, 225, 160), (40, 90, 170)), egypte, 5),
        "frigo_carte_troyes": carte("TROYES", "MMI • Aube", ((140, 200, 255), (220, 240, 255), (40, 70, 170)), troyes, 6, timbre_canard),
        "frigo_postit": postit(),
    }
    for k, im in out.items():
        im = im.convert("RGB")
        im.save(os.path.join(OUT, k + ".png"))
        print(k, im.size)
