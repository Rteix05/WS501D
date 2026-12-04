"""Dessine les effets visuels (spec de transitions.py) sur les images de l'apercu, + titre.
python vfx_overlay.py <dossier_frames> <dossier_sortie>"""
import sys, os, json, math, random
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, os.path.dirname(__file__))
from transitions import VFX, VFX_EVENTS, CLAW_WINDOWS

src, dst = sys.argv[1], sys.argv[2]; os.makedirs(dst, exist_ok=True)
D = json.load(open(os.path.join(src, 'frames.json')))
FPS, PPS = D['fps'], D['px_per_stud']; W, H = D['res']
F = D['frames']
random.seed(7)
try:
    font = ImageFont.truetype('arialbd.ttf', 26); small = ImageFont.truetype('arial.ttf', 18)
except Exception:
    font = small = ImageFont.load_default()

def hx(h, a=255):
    h = h.lstrip('#'); return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (a,)

def P(rec, key):
    v = rec[key]; return (v[0] * W, v[1] * H)

parts = []     # particules actives : dict(kind, x, y, vx, vy, size, life, age, color, ...)

def spawn(kind, x, y, n=None, up_bias=True):
    s = VFX[kind]
    for _ in range(n or s.get('count', 1)):
        sp = random.uniform(*s['speed']) * PPS if 'speed' in s else 0
        ang = math.radians(random.uniform(-s.get('spread', 180) / 2, s.get('spread', 180) / 2))
        base = -math.pi / 2 if up_bias else 0
        a = base + ang if s.get('spread', 180) < 180 else random.uniform(math.pi * 1.05, math.pi * 1.95)
        parts.append(dict(kind=kind, x=x + random.uniform(-6, 6), y=y, vx=math.cos(a) * sp * 0.9,
                          vy=math.sin(a) * sp * 0.35, size=random.uniform(*s['size']) * PPS,
                          life=random.uniform(*s['lifetime']), age=0.0, ang=random.uniform(0, 6.28)))

def star(d, cx, cy, r, col):
    pts = []
    for i in range(10):
        rr = r if i % 2 == 0 else r * 0.45
        a = -math.pi / 2 + i * math.pi / 5
        pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
    d.polygon(pts, fill=col, outline=(0, 0, 0, 255))
    d.line(pts + [pts[0]], fill=(0, 0, 0, 255), width=2)

prev = None
claw_hist = []
stars = []   # (t0, life, count, anchor_key)
dt = 1 / FPS
for rec in F:
    img = Image.open(os.path.join(src, 'f_%04d.png' % rec['f'])).convert('RGBA')
    lay = Image.new('RGBA', img.size, (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    an, t = rec['anim'], rec['t']
    # --- poussiere d'appui (Run / Sprint) : detection du contact au sol
    if prev and an in ('Run', 'Sprint'):
        for leg in ('FL', 'FR', 'BL', 'BR'):
            z0, z1 = prev['toe_' + leg][2], rec['toe_' + leg][2]
            if z0 > 0.11 and z1 <= 0.11:
                x, y = P(rec, 'toe_' + leg)
                spawn('RunDust', x, y, n=3 if an == 'Sprint' else 2)
    # --- evenements ponctuels
    for (te, kind, at) in VFX_EVENTS.get(an, []):
        if t - dt < te <= t + 1e-6:
            if kind == 'HitStars':
                stars.append([rec['T'], VFX[kind]['lifetime'][0], 4 if an == 'Fall' else 3]); continue
            keys = {'rear': ['toe_BL', 'toe_BR'], 'front': ['toe_FL', 'toe_FR'], 'muzzle': ['muzzle'],
                    'paws_front': ['paw_FL', 'paw_FR'], 'chest': ['chest'], 'paw_FR': ['paw_FR'], 'paw_FL': ['paw_FL'],
                    'pot_rim': ['pot_rim'], 'pot_base': ['pot_base'], 'head': ['head']}[at]
            for k in keys:
                x, y = P(rec, k)
                n = max(1, VFX[kind].get('count', 1) // len(keys))
                if kind == 'ImpactLines':
                    for i in range(5):
                        a = random.uniform(0, 6.28); r0, r1 = 0.12 * PPS, (0.12 + VFX[kind]['length']) * PPS
                        parts.append(dict(kind='line', x=x, y=y, a=a, r0=r0, r1=r1, life=0.12, age=0.0))
                else:
                    spawn(kind, x, y, n=n, up_bias=kind in ('BiteSpark', 'WheyBurst'))
    # --- griffes : trainee de 3 griffes sur la patte qui frappe
    for (a0, a1, leg) in CLAW_WINDOWS.get(an, []):
        if a0 <= t <= a1:
            claw_hist.append((rec['T'], P(rec, 'paw_' + leg)))
    claw_hist = [c for c in claw_hist if rec['T'] - c[0] <= VFX['ClawTrail']['lifetime'][0]]
    if len(claw_hist) > 1:
        for g in (-1, 0, 1):
            pts = [(x + g * 7, y + g * 7) for _, (x, y) in claw_hist]
            for i in range(len(pts) - 1):
                age = (rec['T'] - claw_hist[i][0]) / VFX['ClawTrail']['lifetime'][0]
                c0, c1 = hx('#FFF4E6'), hx('#F5B97A')
                col = tuple(int(c0[j] + (c1[j] - c0[j]) * age) for j in range(3)) + (int(235 * (1 - age)),)
                wd = max(1, int(0.06 * PPS * (1 - age)) + 2)
                d.line([pts[i], pts[i + 1]], fill=(120, 90, 60, int(160 * (1 - age))), width=wd + 3)
                d.line([pts[i], pts[i + 1]], fill=col, width=wd)
    # --- traits de vitesse (Sprint)
    if an == 'Sprint' and rec['label'] == an:
        cx, cy = P(rec, 'rump')
        for i in range(4):
            yy = cy + random.uniform(-0.7, 0.5) * PPS; xx = cx + random.uniform(0.1, 0.8) * PPS
            L = VFX['SpeedLines']['length'] * PPS * random.uniform(0.6, 1.0)
            seg = [(xx, yy - 0.12 * L), (xx + L * 0.9, yy - 0.45 * L * 0.9)]
            d.line(seg, fill=(110, 120, 130, 150), width=6)
            d.line(seg, fill=(255, 255, 255, 220), width=3)
    # --- etoiles autour de la tete
    stars = [s for s in stars if rec['T'] - s[0] < s[1]]
    hx_, hy_ = P(rec, 'head')
    for s0, life, cnt in stars:
        age = (rec['T'] - s0) / life
        for i in range(cnt):
            a = 2 * math.pi * (i / cnt + age * 1.0)
            r = VFX['HitStars']['orbit_radius'] * PPS
            star(d, hx_ + r * math.cos(a), hy_ - 0.35 * PPS + 0.35 * r * math.sin(a),
                 0.13 * PPS * (1 - 0.3 * age), hx('#FFE066', int(255 * (1 - age ** 3))))
    # --- particules
    alive = []
    for p in parts:
        p['age'] += dt
        if p['age'] > p['life']: continue
        u = p['age'] / p['life']
        if p['kind'] == 'line':
            x0 = p['x'] + math.cos(p['a']) * (p['r0'] + 20 * u); y0 = p['y'] + math.sin(p['a']) * (p['r0'] + 20 * u)
            x1 = p['x'] + math.cos(p['a']) * p['r1']; y1 = p['y'] + math.sin(p['a']) * p['r1']
            d.line([(x0, y0), (x1, y1)], fill=(255, 255, 255, int(255 * (1 - u))), width=3)
        else:
            s = VFX[p['kind']]
            p['x'] += p['vx'] * dt; p['y'] += p['vy'] * dt
            p['vx'] *= 0.92; p['vy'] *= 0.92
            r = p['size'] * (0.6 + 0.6 * u) / 2
            tr0, tr1 = s['transparency']
            a = int(255 * (1 - (tr0 + (tr1 - tr0) * u)))
            d.ellipse([p['x'] - r, p['y'] - r * 0.8, p['x'] + r, p['y'] + r * 0.8], fill=hx(s['color'], a))
        alive.append(p)
    parts = alive
    out = Image.alpha_composite(img, lay)
    dd = ImageDraw.Draw(out)
    dd.rectangle([0, 0, W, 44], fill=(20, 20, 20, 200))
    dd.text((16, 8), rec['label'], font=font, fill=(255, 255, 255, 255))
    dd.text((W - 190, 12), 'GINGER  %.2f s' % rec['T'], font=small, fill=(220, 220, 220, 255))
    out.convert('RGB').save(os.path.join(dst, 'v_%04d.png' % rec['f']))
    prev = rec
print('OVERLAY OK', len(F))
