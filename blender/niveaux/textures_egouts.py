"""Textures stylisees des egouts (29/12/2026) : briques, pierre, beton, panneaux, carrelage, bois, metal, rouille.
Chaque texture se repete sans couture (bruit periodique) : un « albedo » clair (multiplie par la couleur du materiau dans Unity,
donc la teinte juicy de la maison est gardee) et une normal map tiree du relief.
Lancer : blender -b --python blender/niveaux/textures_egouts.py   (ecrit dans unity/.../Proto25D/Map/Textures_Chapitre2/)."""
import os
import numpy as np
import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, "..", "..", "unity", "anatidae-toolkit", "Assets", "Proto25D", "Map", "Textures_Chapitre2"))
os.makedirs(OUT, exist_ok=True)
N = 512
rng = np.random.default_rng(2912)


def noise(cells, seed=None):
    """Bruit de valeur periodique (se repete sur le bord), lisse."""
    r = np.random.default_rng(seed if seed is not None else rng.integers(1 << 30))
    g = r.random((cells, cells))
    t = np.arange(N) * cells / N
    i0 = np.floor(t).astype(int) % cells
    i1 = (i0 + 1) % cells
    f = t - np.floor(t)
    f = f * f * (3 - 2 * f)
    a = g[np.ix_(i0, i0)] * (1 - f)[None, :] + g[np.ix_(i0, i1)] * f[None, :]
    b = g[np.ix_(i1, i0)] * (1 - f)[None, :] + g[np.ix_(i1, i1)] * f[None, :]
    return a * (1 - f)[:, None] + b * f[:, None]


def fbm(base, octaves=4, seed=0):
    s, amp, tot = np.zeros((N, N)), 1.0, 0.0
    for o in range(octaves):
        s += noise(base * (2 ** o), seed + o) * amp
        tot += amp
        amp *= 0.5
    return s / tot


def coords():
    y, x = np.mgrid[0:N, 0:N] / N      # y = ligne (v), x = colonne (u)
    return x, y


def appareil(rows, cols, mortier, decal=0.5, jitter=0.0, seed=1):
    """Maconnerie : renvoie (joint 0..1, id de bloc 0..1, distance au bord)."""
    x, y = coords()
    r = np.floor(y * rows)
    xx = x * cols + (r % 2) * decal
    c = np.floor(xx)
    fu, fv = xx - c, y * rows - r
    d = np.minimum(np.minimum(fu, 1 - fu) / cols * 1.0, np.minimum(fv, 1 - fv) / rows)   # distance au joint (en tuile)
    joint = 1 - np.clip(d / mortier, 0, 1)
    ids = np.random.default_rng(seed).random((rows, cols + 1))
    bid = ids[r.astype(int) % rows, c.astype(int) % cols]
    return joint, bid, d


def normal_from(h, force):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * force
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * force
    n = np.stack([-dx, dy, np.ones_like(h)], -1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return n * 0.5 + 0.5


def save(name, rgb, h, force):
    for suffix, img, lin in ((name, np.clip(rgb, 0, 1), False), (name + "_N", normal_from(h, force), True)):
        im = bpy.data.images.new(suffix, N, N, alpha=False)
        if lin:
            im.colorspace_settings.name = "Non-Color"
        px = np.concatenate([img[::-1], np.ones((N, N, 1))], -1)   # Blender : ligne 0 en bas
        im.pixels.foreach_set(px.astype(np.float32).ravel())
        im.filepath_raw = os.path.join(OUT, suffix + ".png")
        im.file_format = "PNG"
        im.save()
        bpy.data.images.remove(im)
    print("texture", name)


def gris(v):
    return np.repeat(v[..., None], 3, -1)


# ---- briques (1 tuile = 8 rangs x 4 briques)
j, bid, _ = appareil(8, 4, 0.012, seed=3)
g = fbm(16, 4, 10)
alb = 0.86 + (bid - 0.5) * 0.18 + (g - 0.5) * 0.12
alb = alb * (1 - j * 0.62)
h = (1 - j) * 0.8 + g * 0.2
save("EG_Tex_Briques", gris(alb), h, 6.0)

# ---- pierre de taille (4 rangs x 2 blocs, coins arrondis, un peu d'eclats)
j, bid, d = appareil(4, 2, 0.018, decal=0.5, seed=5)
g = fbm(8, 5, 20)
eclat = np.clip((fbm(24, 3, 30) - 0.62) * 6, 0, 1)
alb = 0.88 + (bid - 0.5) * 0.16 + (g - 0.5) * 0.16 - eclat * 0.12
alb = alb * (1 - j * 0.55)
h = (1 - j) * 0.7 + g * 0.3 - eclat * 0.2
save("EG_Tex_Pierre", gris(alb), h, 5.0)

# ---- beton (taches, coulures verticales, une reprise de coffrage)
x, y = coords()
g = fbm(6, 5, 40)
coul = noise(24, 41)[0][None, :].repeat(N, 0) * (0.6 + 0.4 * y)        # coulures : varient en x, plus fortes en bas
trou = np.clip((fbm(40, 2, 42) - 0.74) * 8, 0, 1)
reprise = np.exp(-((y - 0.5) * N / 2.5) ** 2)
alb = 0.9 + (g - 0.5) * 0.16 - coul * 0.06 - trou * 0.1 - reprise * 0.08   # taches discretes (trop fortes au sol, 29/12)
h = g * 0.4 - trou * 0.3 - reprise * 0.25
save("EG_Tex_Beton", gris(alb), h, 3.0)

# ---- panneaux de beton (2 x 2, joints creux et boulons)
j, bid, _ = appareil(2, 2, 0.008, decal=0.0, seed=7)
g = fbm(6, 4, 50)
bx, by = (x * 2 % 1), (y * 2 % 1)
boulons = sum(np.exp(-(((bx - cx) ** 2 + (by - cy) ** 2) * N * N / 26)) for cx in (0.08, 0.92) for cy in (0.08, 0.92))
alb = (0.9 + (bid - 0.5) * 0.12 + (g - 0.5) * 0.14) * (1 - j * 0.6) - boulons * 0.2
h = (1 - j) * 0.6 + g * 0.2 + boulons * 0.5
save("EG_Tex_Panneaux", gris(alb), h, 4.0)

# ---- carrelage (8 x 8 carreaux, joints sales, quelques carreaux plus sombres ou fendus)
j, bid, _ = appareil(8, 8, 0.006, decal=0.0, seed=9)
g = fbm(12, 3, 60)
sale = np.clip((fbm(4, 4, 61) - 0.45) * 2.5, 0, 1)
alb = (0.95 - (bid > 0.86) * 0.18 + (g - 0.5) * 0.05 - sale * 0.12) * (1 - j * 0.5)
h = (1 - j) * 0.5
save("EG_Tex_Carrelage", gris(alb), h, 5.0)

# ---- bois de palette (planches horizontales, veines etirees)
j, bid, _ = appareil(5, 1, 0.01, decal=0.0, seed=11)
veine = np.sin((y * 5 % 1) * 40 + fbm(4, 3, 70) * 14) * 0.5 + 0.5
noeud = np.clip((fbm(10, 2, 71) - 0.72) * 6, 0, 1)
alb = (0.84 + (bid - 0.5) * 0.2 + (veine - 0.5) * 0.14 - noeud * 0.2) * (1 - j * 0.65)
h = (1 - j) * 0.6 + veine * 0.15
save("EG_Tex_Bois", gris(alb), h, 4.0)

# ---- metal peint (fines rayures, taches, eclats de peinture)
g = fbm(10, 4, 80)
ray = np.clip((noise(180, 81) - 0.8) * 5, 0, 1) * (noise(6, 82) > 0.55)
eclat = np.clip((fbm(18, 3, 83) - 0.7) * 7, 0, 1)
alb = 0.93 + (g - 0.5) * 0.1 - ray * 0.12 - eclat * 0.22
h = g * 0.2 - eclat * 0.4
save("EG_Tex_Metal", gris(alb), h, 2.5)

# ---- rouille (plaques orange et brunes : teinte legere, le materiau donne la couleur)
g = fbm(5, 5, 90)
pl = np.clip((fbm(12, 4, 91) - 0.45) * 3, 0, 1)
rgb = np.stack([0.92 + pl * 0.08, 0.86 - pl * 0.1, 0.8 - pl * 0.18], -1) * (0.85 + g[..., None] * 0.2)
h = g * 0.4 + pl * 0.3
save("EG_Tex_Rouille", rgb, h, 3.0)
print("OK ->", OUT)
