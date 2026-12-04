"""GINGER - poses et animations (la geometrie est dans ginger_geo.py)."""
import bpy, math
from mathutils import Vector, Matrix, Euler, Quaternion
from ginger_geo import *

# ================================================================ POSES & ANIMATIONS
def two_pi(x): return math.sin(2 * math.pi * x)
def tc(x): return math.cos(2 * math.pi * x)
def bump(t, c, w): return math.exp(-((t - c) / w) ** 2)
def lerp(a, b, u): return a + (b - a) * u

class Pose(dict):
    """bone -> [x,y,z] degres (axes armature, repere de repos) ; 'cog' -> decalage ; scales."""
    def __init__(self):
        super().__init__(); self.cog = [0.0, 0.0, 0.0]; self.scale = {}
    def r(self, b, x=0.0, y=0.0, z=0.0):
        v = self.setdefault(b, [0.0, 0.0, 0.0]); v[0] += x; v[1] += y; v[2] += z
        return self

LEGS = ['FL', 'FR', 'BL', 'BR']

_HC = [(0.0, 0, 0, 0), (0.05, 2, -6, 5), (0.10, 2, -9, 14), (0.15, 5, -15, 20), (0.20, 11, -24, 20), (0.25, 17, -36, 20),
       (0.30, 20, -42, 23), (0.35, 23, -45, 26), (0.40, 26, -51, 29), (0.45, 32, -54, 32), (0.60, 40, -62, 38)]
HIND_CROUCH_U = [(d, u) for d, u, l, p in _HC]
HIND_CROUCH_L = [(d, l) for d, u, l, p in _HC]
HIND_CROUCH_P = [(d, p) for d, u, l, p in _HC]

def crouch(P, leg, a):
    if leg[0] == 'F':
        P.r('UpperLeg_' + leg, x=-a); P.r('LowerLeg_' + leg, x=2 * a); P.r('Paw_' + leg, x=-a)
    else:
        # patte arriere : angles mesures pour que la patte reste posee au meme endroit (talon qui descend),
        # pour une descente de hanche egale a celle des pattes avant (d = 0,95 (1 - cos a))
        if a <= 0:
            P.r('UpperLeg_' + leg, x=a); P.r('LowerLeg_' + leg, x=-1.8 * a); P.r('Paw_' + leg, x=0.8 * a); return
        d = 0.95 * (1 - math.cos(math.radians(min(a, 80))))
        u = interp(HIND_CROUCH_U, d); l = interp(HIND_CROUCH_L, d); p = interp(HIND_CROUCH_P, d)
        P.r('UpperLeg_' + leg, x=u); P.r('LowerLeg_' + leg, x=l); P.r('Paw_' + leg, x=p)

def crouch_all(P, d):
    a = math.degrees(math.acos(max(-1, min(1, 1 - d / 0.95))))
    for l in LEGS: crouch(P, l, a)

def gait_leg(P, leg, p, duty, A, lift):
    """Cycle d'une patte, sur place (le script de jeu deplace le perso)."""
    p %= 1.0
    if p < duty:
        u = p / duty; ang = A * (1 - 2 * u); lf = 0.0
    else:
        u = (p - duty) / (1 - duty); ang = -A + 2 * A * smooth01(u); lf = math.sin(math.pi * u)
    if leg[0] == 'F':
        P.r('UpperLeg_' + leg, x=ang + 12 * lf)
        P.r('LowerLeg_' + leg, x=-lift * 1.0 * lf)
        P.r('Paw_' + leg, x=-lift * 0.7 * lf)
    else:
        P.r('UpperLeg_' + leg, x=ang + 8 * lf)
        P.r('LowerLeg_' + leg, x=-lift * 0.9 * lf)
        P.r('Paw_' + leg, x=-lift * 0.25 * lf)        # orteils qui pendent : la patte ne remonte pas dans la cuisse

def tail_sway(P, t, amp, freq, base_pitch=0.0, lag=0.12, pitch_amp=0.0):
    for i in range(4):
        k = (i + 1) / 4
        P.r('Tail_%02d' % (i + 1), x=(base_pitch if i == 0 else base_pitch * 0.25) + pitch_amp * two_pi(freq * t - i * lag),
            z=amp * (0.5 + k) * two_pi(freq * t - i * lag))

def tail_extend(P, amount=1.0):
    P.r('Tail_01', x=55 * amount); P.r('Tail_02', x=22 * amount); P.r('Tail_03', x=26 * amount); P.r('Tail_04', x=30 * amount)

def blink(P, t, c):
    s = 1 - 0.9 * bump(t, c, 0.06)
    for e in ('Eye_L', 'Eye_R'):
        P.scale[e] = (1.0, 1.0, s)   # axe local Z de l'os ~ hauteur de l'oeil

def ears(P, l=0.0, r=0.0, back=0.0, fwd=0.0):
    P.r('Ear_L', x=fwd - back, z=l); P.r('Ear_R', x=fwd - back, z=-r)

# ----------------------------------------------------------------- A. deplacements
def a_idle(t):
    P = Pose(); D = 4.0
    P.cog[2] = 0.012 * two_pi(t / 2)
    P.r('Spine_02', x=1.2 * two_pi(t / 2))
    P.r('Neck', x=2 * two_pi(t / 4 + 0.1)); P.r('Head', z=10 * two_pi(t / D), x=3 * two_pi(t / 2))
    ears(P, l=22 * bump(t, 1.3, 0.12), r=22 * bump(t, 2.9, 0.12))
    blink(P, t, 2.05)
    tail_sway(P, t, 9, 0.5)
    return P

def locomotion(t, D, phases, duty, Af, Ah, liftF, liftH, bob, spine, tail_amp, ext=0.0, head=0.0,
               flight=None):
    P = Pose(); p = t / D
    for leg, ph in phases.items():
        gait_leg(P, leg, p - ph, duty, Af if leg[0] == 'F' else Ah, liftF if leg[0] == 'F' else liftH)
    P.cog[2] = -bob * 0.5 + bob * 0.5 * tc(2 * p)
    if flight is not None:
        P.cog[2] = -bob + 2.2 * bob * max(bump(p % 1, flight, 0.09), bump(p % 1, flight - 1, 0.09),
                                          bump(p % 1, flight + 1, 0.09))
    if spine:   # flexion / extension de la colonne (galop)
        P.r('Spine_01', x=spine * two_pi(p)); P.r('Pelvis', x=spine * two_pi(p))
        P.r('Spine_02', x=-spine * 0.4 * two_pi(p))
    else:
        P.r('Spine_01', z=3 * two_pi(p)); P.r('Pelvis', z=-3 * two_pi(p))
    P.r('Neck', x=-head - (spine * 0.6 * two_pi(p) if spine else 0))   # tete stable
    P.r('Head', x=head * 0.6)
    tail_extend(P, ext)
    tail_sway(P, t, tail_amp, 1 / D)
    return P

def a_walk(t):
    return locomotion(t, 1.2, {'BL': 0.0, 'FL': 0.25, 'BR': 0.5, 'FR': 0.75}, 0.62, 22, 20, 45, 40,
                      0.018, 0, 7, ext=0.15)

def a_trot(t):
    P = locomotion(t, 0.8, {'BL': 0.0, 'FR': 0.0, 'BR': 0.5, 'FL': 0.5}, 0.5, 28, 26, 60, 55,
                   0.04, 0, 12, ext=0.3, head=4)
    return P

def a_run(t):
    return locomotion(t, 0.55, {'BL': 0.0, 'BR': 0.08, 'FR': 0.45, 'FL': 0.55}, 0.38, 42, 40, 75, 70,
                      0.07, 9, 6, ext=0.85, head=10, flight=0.96)

def a_sprint(t):
    return locomotion(t, 0.4, {'BL': 0.0, 'BR': 0.06, 'FR': 0.40, 'FL': 0.48}, 0.32, 52, 50, 85, 62,
                      0.09, 15, 3, ext=1.0, head=14, flight=0.90)

def a_suddenstop(t):
    P = Pose(); D = 0.5
    k = interp([(0, 0), (0.12, 1), (0.30, 0.6), (0.5, 0)], t)
    P.cog[2] = -0.10 * k
    P.r('COG', x=-9 * k)
    for l in ('FL', 'FR'): P.r('UpperLeg_' + l, x=26 * k); P.r('Paw_' + l, x=-10 * k)
    for l in ('BL', 'BR'): crouch(P, l, 30 * k)
    P.r('Neck', x=10 * k); P.r('Head', x=6 * k)
    sw = interp([(0, 0), (0.15, 1), (0.32, -0.3), (0.5, 0)], t)
    P.r('Tail_01', x=-30 * sw); P.r('Tail_02', x=-15 * sw); P.r('Tail_03', x=-10 * sw)
    ears(P, fwd=8 * k)
    return P

def jump_air(P, k):
    """pose en l'air (fin de Jump / debut de Landing)."""
    for l in ('FL', 'FR'):
        P.r('UpperLeg_' + l, x=55 * k); P.r('LowerLeg_' + l, x=-10 * k); P.r('Paw_' + l, x=-20 * k)
    for l in ('BL', 'BR'):
        P.r('UpperLeg_' + l, x=-45 * k); P.r('LowerLeg_' + l, x=20 * k); P.r('Paw_' + l, x=-35 * k)
    P.r('Spine_01', x=6 * k); P.r('Pelvis', x=6 * k)
    tail_extend(P, 0.7 * k)

def a_jump(t):
    P = Pose()
    c = interp([(0, 0), (0.22, 1), (0.30, 0.9), (0.38, 0)], t)          # accroupi
    air = interp([(0.28, 0), (0.45, 1)], t)
    P.cog[2] = -0.26 * c + 0.38 * air
    crouch_all(P, 0.26 * c)
    P.r('COG', x=8 * interp([(0, 0), (0.25, -0.5), (0.36, 1.2), (0.65, 0.3)], t))
    arch = interp([(0.25, 0), (0.38, 1), (0.65, 0.4)], t)
    P.r('Spine_01', x=-8 * arch); P.r('Pelvis', x=-8 * arch)
    jump_air(P, air)
    P.r('Neck', x=-6 * c + 6 * air)
    ears(P, back=10 * c)
    tail_sway(P, t, 6, 1.5)
    return P

def a_landing(t):
    P = Pose()
    air = interp([(0, 1), (0.10, 0.55), (0.22, 0)], t)
    comp = interp([(0.04, 0), (0.18, 1), (0.34, 0.25), (0.5, 0)], t)
    P.cog[2] = 0.38 * air * 0.5 - 0.22 * comp
    P.r('COG', x=8 * 0.3 * air - 7 * comp * interp([(0.1, 1), (0.3, 0)], t))
    jump_air(P, air)
    for l in ('FL', 'FR'): crouch(P, l, 38 * comp * interp([(0.0, 1), (0.2, 1)], t))
    for l in ('BL', 'BR'): crouch(P, l, 30 * interp([(0.12, 0), (0.24, 1), (0.36, 0.25), (0.5, 0)], t))
    P.r('Neck', x=8 * comp)
    P.r('Tail_01', x=-20 * comp); P.r('Tail_02', x=10 * comp)
    return P

def a_sneak(t):
    D = 2.0; P = Pose(); p = t / D
    for leg, ph in {'BL': 0.0, 'FL': 0.25, 'BR': 0.5, 'FR': 0.75}.items():
        gait_leg(P, leg, p - ph, 0.75, 12 if leg[0] == 'F' else 10, 35 if leg[0] == 'F' else 16)
    P.cog[2] = -0.30 + 0.01 * tc(2 * p)
    crouch_all(P, 0.30)
    P.r('Spine_01', z=2 * two_pi(p)); P.r('Pelvis', z=-2 * two_pi(p))
    P.r('Neck', x=-18); P.r('Head', x=16)
    ears(P, fwd=14, l=4 * two_pi(p), r=4 * two_pi(p + 0.3))
    P.r('Tail_01', x=58); P.r('Tail_02', x=20); P.r('Tail_03', x=12)
    for i in range(1, 5):
        P.r('Tail_%02d' % i, z=3 * i * two_pi(p - 0.1 * i))
    return P

# ----------------------------------------------------------------- B. combat
def swipe(P, leg, u, amp=1.0):
    """u: 0 -> 1 progression du coup de griffe (anticipation, frappe, retour)."""
    s = -1 if leg[1] == 'L' else 1
    raise_ = interp([(0, 0), (0.25, 1), (0.55, 0.85), (1, 0)], u)
    cross = interp([(0, 0), (0.25, -0.6), (0.45, 1), (0.6, 1), (1, 0)], u)
    P.r('UpperLeg_' + leg, x=78 * raise_ * amp, z=-s * 38 * cross * amp * raise_)
    P.r('LowerLeg_' + leg, x=-60 * interp([(0, 0), (0.25, 1), (0.42, 0.1), (0.7, 0.3), (1, 0)], u) * amp)
    P.r('Paw_' + leg, x=-30 * interp([(0, 0), (0.25, 1), (0.42, -0.3), (1, 0)], u) * amp)
    claws = interp([(0.2, 0), (0.35, 1), (0.6, 1), (0.8, 0)], u)
    P.scale['Paw_' + leg] = (1 + 0.18 * claws, 1 + 0.12 * claws, 1.0)   # griffes sorties : patte ecartee
    P.r('Spine_02', z=-s * 14 * cross * raise_); P.r('Spine_01', z=-s * 6 * cross * raise_)
    P.r('COG', y=s * 6 * raise_)
    P.cog[0] += -s * 0.05 * raise_
    P.r('Head', z=-s * 10 * cross * raise_)
    for i in range(1, 5):
        P.r('Tail_%02d' % i, z=s * 9 * i * interp([(0.3, 0), (0.5, 1), (0.8, -0.4), (1, 0)], u))

def a_scratch(t):
    P = Pose(); swipe(P, 'FR', t / 0.65); ears(P, back=20 * interp([(0, 0), (0.2, 1), (0.6, 0)], t))
    P.r('Neck', x=-6 * interp([(0, 0), (0.25, 1), (0.65, 0)], t))
    return P

def a_doubleclaw(t):
    P = Pose()
    if t < 0.62: swipe(P, 'FL', min(1, t / 0.55))
    if t > 0.40: swipe(P, 'FR', min(1, (t - 0.42) / 0.62))
    P.cog[2] = -0.06 * interp([(0, 0), (0.15, 1), (0.9, 1), (1.1, 0)], t)
    ears(P, back=22 * interp([(0, 0), (0.15, 1), (0.9, 1), (1.1, 0)], t))
    return P

def a_pounce(t):
    P = Pose()
    hunt = interp([(0, 0), (0.25, 1), (0.34, 1), (0.42, 0)], t)
    leap = interp([(0.32, 0), (0.45, 1), (0.66, 1), (0.74, 0.2), (0.82, 0)], t)
    land = interp([(0.68, 0), (0.76, 1), (0.88, 0.4), (1.0, 0)], t)
    P.cog[2] = -0.30 * hunt + 0.42 * leap * interp([(0.32, 0), (0.5, 1), (0.66, 0.6), (0.74, 0)], t) - 0.16 * land
    crouch_all(P, 0.30 * hunt)
    P.r('Pelvis', z=7 * hunt * two_pi(t * 6))          # dandinement du derriere
    P.r('Neck', x=-14 * hunt + 8 * leap - 6 * land); P.r('Head', x=12 * hunt)
    stretch = leap * interp([(0.4, 0), (0.55, 1)], t)
    P.r('COG', x=10 * interp([(0.3, 0), (0.42, 1), (0.6, 0), (0.7, -0.8), (0.8, 0)], t))
    for l in ('FL', 'FR'):
        P.r('UpperLeg_' + l, x=80 * stretch); P.r('Paw_' + l, x=10 * stretch)
        P.scale['Paw_' + l] = (1 + 0.15 * stretch, 1 + 0.1 * stretch, 1)
    for l in ('BL', 'BR'):
        P.r('UpperLeg_' + l, x=-55 * stretch); P.r('LowerLeg_' + l, x=30 * stretch); P.r('Paw_' + l, x=-30 * stretch)
    P.r('Spine_01', x=-6 * stretch); P.r('Pelvis', x=-6 * stretch)
    for l in ('FL', 'FR'): crouch(P, l, 35 * land)
    for l in ('BL', 'BR'): crouch(P, l, 22 * land)
    ears(P, fwd=16 * hunt, back=10 * leap)
    tail_extend(P, max(stretch, 0.6 * hunt))
    P.r('Tail_04', z=25 * hunt * two_pi(t * 4))
    return P

def a_bite(t):
    P = Pose()
    lunge = interp([(0, 0), (0.08, -0.3), (0.22, 1), (0.42, 1), (0.62, 0)], t)
    jaw = interp([(0.06, 0), (0.20, 1), (0.27, 0.05), (0.34, 0.4), (0.40, 0), (0.7, 0)], t)
    P.r('Spine_02', x=-6 * lunge); P.r('Neck', x=-24 * lunge); P.r('Head', x=12 * lunge)
    P.r('Head', z=5 * bump(t, 0.33, 0.04) - 5 * bump(t, 0.38, 0.04))
    P.r('Jaw', x=-26 * jaw)
    for l in ('FL', 'FR'): crouch(P, l, 10 * lunge)
    ears(P, back=25 * lunge)
    P.r('Tail_01', x=10 * lunge); P.r('Tail_03', z=12 * lunge); P.r('Tail_04', z=18 * lunge)
    return P

def hold_pose(P, k=1.0):
    P.cog[2] += -0.16 * k
    P.r('COG', x=-7 * k)
    for l, s in (('FL', -1), ('FR', 1)):
        P.r('UpperLeg_' + l, x=30 * k, z=s * 10 * k); P.r('LowerLeg_' + l, x=-12 * k); P.r('Paw_' + l, x=-12 * k)
        P.scale['Paw_' + l] = (1.08, 1.05, 1.0)
    for l in ('BL', 'BR'): crouch(P, l, 28 * k)
    P.r('Neck', x=-12 * k); P.r('Head', x=4 * k)
    ears(P, fwd=6 * k)

def a_grab(t):
    P = Pose()
    c = interp([(0, 0), (0.22, 1), (0.32, 0)], t)
    hop = interp([(0.26, 0), (0.42, 1), (0.58, 0)], t)
    hold = interp([(0.50, 0), (0.75, 1)], t)
    P.cog[2] = -0.2 * c + 0.22 * hop
    crouch_all(P, 0.2 * c)
    for l, s in (('FL', -1), ('FR', 1)):
        P.r('UpperLeg_' + l, x=70 * hop, z=-s * 18 * hop)   # pattes qui s'ecartent puis se referment
        P.scale['Paw_' + l] = (1 + 0.12 * hop, 1 + 0.08 * hop, 1)
    for l in ('BL', 'BR'): P.r('UpperLeg_' + l, x=-25 * hop)
    hold_pose(P, hold)
    P.r('Jaw', x=-15 * bump(t, 0.85, 0.08))
    tail_sway(P, t, 10, 1.5)
    return P

def a_grabhold(t):
    P = Pose(); hold_pose(P, 1.0); D = 2.0; p = t / D
    P.r('UpperLeg_FL', x=4 * two_pi(p), z=-3 * two_pi(2 * p))
    P.r('UpperLeg_FR', x=4 * two_pi(p + 0.5), z=3 * two_pi(2 * p + 0.3))
    P.r('Neck', x=5 * two_pi(2 * p)); P.r('Jaw', x=-14 * max(0, two_pi(2 * p)))
    P.r('Head', z=6 * two_pi(p))
    tail_sway(P, t, 16, 1 / D)
    P.r('Tail_04', x=10 * two_pi(4 * p))
    return P

def a_grabrelease(t):
    P = Pose()
    k = interp([(0, 1), (0.45, 0)], t)
    hold_pose(P, k)
    back = math.sin(math.pi * min(1, t / 0.5)) if t < 0.5 else 0.0
    P.cog[1] = -0.10 * back
    P.r('COG', x=6 * back)
    for l in ('FL', 'FR'): P.r('UpperLeg_' + l, x=-8 * back)
    tail_sway(P, t, 8, 1.6)
    return P

# ----------------------------------------------------------------- C. reactions & personnalite
def a_hitreact(t):
    P = Pose()
    k = interp([(0, 0), (0.07, 1), (0.22, 0.7), (0.45, 0)], t)
    P.cog[1] = -0.08 * k; P.cog[2] = -0.04 * k
    P.r('COG', x=8 * k); P.r('Neck', x=22 * k); P.r('Head', x=-6 * k)
    ears(P, back=55 * k)
    for i in range(1, 5): P.r('Tail_%02d' % i, x=(-18 if i == 1 else 8) * k)
    for l in ('FL', 'FR'): P.r('UpperLeg_' + l, x=-10 * k)
    blink(P, t, 0.08)
    return P

def a_stagger(t):
    P = Pose(); D = 0.8
    amp = interp([(0, 0.4), (0.15, 1), (0.8, 0)], t)
    sw = math.sin(2 * math.pi * t / 0.5) * amp
    P.cog[0] = 0.08 * sw; P.cog[2] = -0.05 * amp
    P.r('COG', y=10 * sw)
    for l in LEGS:
        s = -1 if l[1] == 'L' else 1
        P.r('UpperLeg_' + l, y=-8 * sw, x=6 * amp * two_pi(t * 2.5 + (0.25 if l[0] == 'F' else 0)))
    P.r('Head', y=-12 * sw, z=8 * math.sin(2 * math.pi * t / 0.4) * amp)
    ears(P, back=20 * amp, l=10 * sw, r=-10 * sw)
    for i in range(1, 5): P.r('Tail_%02d' % i, z=-14 * i * 0.5 * sw)
    return P

def fallen(P, k):
    P.r('COG', y=-86 * k)              # couche sur le cote droit
    P.cog[2] += -0.40 * k
    P.cog[0] += 0.05 * k
    for l in ('FL', 'FR', 'BL', 'BR'):
        P.r('UpperLeg_' + l, x=(15 if l[0] == 'F' else -15) * k)
    P.r('Neck', y=10 * k, x=8 * k); P.r('Head', y=14 * k)
    for i in range(1, 5): P.r('Tail_%02d' % i, x=12 * k)

def a_fall(t):
    P = Pose()
    k = interp([(0, 0), (0.08, -0.05), (0.50, 1), (0.60, 0.94), (0.68, 1)], t)
    fallen(P, k)
    fl = interp([(0.1, 0), (0.3, 1), (0.6, 0.5), (0.8, 0)], t)
    for i, l in enumerate(LEGS):
        P.r('UpperLeg_' + l, x=22 * fl * two_pi(t * 2.2 + i * 0.27))
        P.r('LowerLeg_' + l, x=-25 * fl)
    ears(P, back=40 * interp([(0, 0), (0.15, 1), (0.8, 0.6)], t))
    return P

def a_getup(t):
    P = Pose()
    k = interp([(0, 1), (0.28, 0.55), (0.55, 0)], t)
    fallen(P, k)
    push = interp([(0.05, 0), (0.25, 1), (0.5, 0)], t)
    for l in ('FL', 'FR'): P.r('UpperLeg_' + l, x=25 * push); P.r('LowerLeg_' + l, x=-15 * push)
    for l in ('BL', 'BR'): crouch(P, l, 30 * interp([(0.2, 0), (0.4, 1), (0.6, 0)], t))
    sh = interp([(0.55, 0), (0.62, 1), (0.9, 0)], t) * math.sin(2 * math.pi * t * 9)
    P.r('Spine_01', y=12 * sh); P.r('Spine_02', y=-10 * sh); P.r('Pelvis', y=-8 * sh)
    P.r('Head', y=-16 * sh); P.r('Neck', y=6 * sh)
    ears(P, l=15 * sh, r=-15 * sh)
    for i in range(1, 5): P.r('Tail_%02d' % i, z=10 * i * 0.4 * sh)
    return P

def a_lookaround(t):
    P = Pose(); D = 3.0
    yaw = interp([(0, 0), (0.6, 38), (1.2, 38), (1.9, -38), (2.5, -38), (3.0, 0)], t)
    P.r('Neck', z=yaw * 0.35); P.r('Head', z=yaw * 0.65, x=4 * two_pi(t / 1.5))
    P.r('Spine_02', z=yaw * 0.08)
    P.r('Ear_L', z=18 * two_pi(t / 3 + 0.1), x=8 * two_pi(t / 1.5))
    P.r('Ear_R', z=-18 * two_pi(t / 3 + 0.35), x=8 * two_pi(t / 1.5 + 0.4))
    blink(P, t, 1.55)
    tail_sway(P, t, 7, 1 / 3)
    P.cog[2] = 0.01 * two_pi(t / 1.5)
    return P

def sit(P, k=1.0):
    P.r('COG', x=24 * k); P.cog[2] += -0.36 * k; P.cog[1] += -0.04 * k
    for l in ('FL', 'FR'): P.r('UpperLeg_' + l, x=-24 * k); P.r('Paw_' + l, x=0)
    for l in ('BL', 'BR'):
        # cuisse repliee vers l'avant, patte posee a plat devant sous le ventre (mesure : aucune collision patte / cuisse)
        P.r('UpperLeg_' + l, x=60 * k); P.r('LowerLeg_' + l, x=-40 * k); P.r('Paw_' + l, x=10 * k)
    P.r('Neck', x=-14 * k); P.r('Head', x=-6 * k)
    # queue posee au sol derriere, qui s'enroule sur le cote
    P.r('Tail_01', x=30 * k); P.r('Tail_02', x=5 * k, z=-30 * k); P.r('Tail_03', x=40 * k, z=-40 * k); P.r('Tail_04', x=-20 * k, z=-35 * k)

def a_groom(t):
    P = Pose(); sit(P)
    up = interp([(0.3, 0), (0.8, 1), (2.3, 1), (2.8, 0)], t)
    P.r('UpperLeg_FL', x=78 * up, z=20 * up); P.r('LowerLeg_FL', x=-105 * up); P.r('Paw_FL', x=-35 * up)
    lick = up * max(0, math.sin(2 * math.pi * t * 3.0))
    P.r('Neck', x=-14 * up, z=-12 * up); P.r('Head', x=-14 * up - 8 * lick, z=-10 * up)
    P.r('Jaw', x=-12 * lick)
    P.r('UpperLeg_FL', x=4 * up * math.sin(2 * math.pi * t * 1.5))
    ears(P, l=10 * bump(t, 1.4, 0.15))
    blink(P, t, 1.0)
    P.r('Tail_04', z=10 * two_pi(t / 1.5)); P.r('Tail_03', z=5 * two_pi(t / 1.5 - 0.1))
    P.cog[2] += 0.006 * two_pi(t / 1.5)
    return P

# ----------------------------------------------------------------- E. apparition : sort du pot de whey
import whey_pot as WP
SPAWN_LEN = WP.POT_LEN
_COG0 = Vector(BONES['COG'][0])
HIDE = dict(px=80, pel=-20, nk=20, d=0.35, tail=-40, dx=0.0, dy=WP.POT_OFFSET.y + 0.37, dz=-0.05)   # replie dans le pot

def configure_pot(rel, flake_ground=0.0):
    """place le pot par rapport a Ginger (matrice dans le repere de Ginger, en unites de Ginger) :
    par defaut 4,1 derriere lui au meme niveau ; dans une map, le pot peut etre plus haut, de cote, tourne."""
    WP.POT_REL = rel.copy(); WP.POT_OFFSET = rel.to_translation(); WP.FLAKE_GROUND = flake_ground
    HIDE.update(dx=WP.POT_OFFSET.x, dy=WP.POT_OFFSET.y + 0.37, dz=WP.POT_OFFSET.z - 0.05)

def follow_pot(P, t):
    """pendant que Ginger est cache, il suit les secousses du pot (meme rotation autour du fond du pot)."""
    Mb = WP.pot_pose(t)[0]
    W = WP.POT_REL @ Mb @ WP.POT_REL.inverted()
    q = Euler([math.radians(v) for v in P.get('COG', [0, 0, 0])], 'XYZ').to_quaternion()
    q = W.to_quaternion() @ q
    P['COG'] = [math.degrees(a) for a in q.to_euler('XYZ')]
    pos = W @ (_COG0 + Vector(P.cog))
    P.cog = list(pos - _COG0)

# temps de l'apparition (s). Le pot tremble jusqu'a POP, puis Ginger jaillit.
POP = WP.T_POP
OUT = POP + 0.10                      # Ginger jaillit juste apres le couvercle
# reglages de la sortie du pot (cherches pour que rien ne traverse la paroi, cf. README)
EXIT = dict(rt=0.29, yr=-0.3, top=3.83, zp=2.6, px=80, tr=-30.0, yp=2.5, arc=0.54, xs=0.0)

def sp_land(): return OUT + EXIT['rt'] + 0.56
SP_LAND = sp_land()                   # touche le sol
SP_SHAKE = (POP + 1.20, POP + 2.45)   # il se secoue (pleine intensite entre les deux)
SP_PROUD = (POP + 2.55, POP + 3.45)   # pose fiere

def a_spawn(t):
    X = EXIT
    P = Pose(); H = HIDE; e = t - OUT
    rise = smooth01(e / X['rt'])                      # jaillit du pot
    u = min(1.0, max(0.0, (e - X['rt']) / 0.50))
    fly = 1 - (1 - smooth01(u)) ** X['yp']            # arc vers le point d'arrivee (avance d'abord)
    land = interp([(SP_LAND - 0.10, 0), (SP_LAND, 1), (SP_LAND + 0.16, 0.35), (SP_LAND + 0.30, 0)], t)
    shake = interp([(SP_SHAKE[0] - 0.10, 0), (SP_SHAKE[0], 1), (SP_SHAKE[1], 1), (SP_SHAKE[1] + 0.25, 0)], t)
    proud = interp([(SP_PROUD[0], 0), (SP_PROUD[0] + 0.2, 1), (SP_PROUD[1] - 0.35, 1), (SP_PROUD[1], 0)], t)
    look = interp([(SP_LAND + 0.25, 0), (SP_LAND + 0.40, 1), (SP_SHAKE[0] - 0.12, 1), (SP_SHAKE[0], 0)], t)
    # --- pose repliee -> pose de vol -> reception
    px = lerp(lerp(H['px'], X['px'], rise), -18, smooth01(u)) * (1 - smooth01((e - X['rt'] - 0.50) / 0.30))
    P.r('COG', x=px + 6 * proud)
    P.r('Pelvis', x=lerp(H['pel'], 0, rise)); P.r('Neck', x=lerp(H['nk'], -12, rise) * (1 - fly) - 6 * proud)
    P.r('Head', x=-4 * proud, z=14 * look * math.sin(2 * math.pi * 1.4 * (t - SP_LAND)))   # regarde la poudre sur lui
    d = lerp(H['d'], 0.08, rise) * (1 - fly)
    crouch_all(P, d)
    if X['rt'] < e < X['rt'] + 0.52:                  # en vol : pattes avant tendues, arriere en extension
        jump_air(P, 0.9 * math.sin(math.pi * u))
    for i in range(1, 5):
        P.r('Tail_%02d' % i, x=lerp(H['tail'], X['tr'], rise) * (1 - fly) + 18 * fly * (1 - proud) * (1 if i < 3 else 0.6))
    tail_sway(P, t, 6 * proud, 1.2)
    # --- deplacement du centre : dans le pot -> au-dessus du bord -> arc -> point d'arrivee (racine immobile)
    y = lerp(lerp(H['dy'], H['dy'] + X['yr'], rise), 0.0, fly)
    z = lerp(H['dz'], H['dz'] + X['top'], rise) * (1 - u ** X['zp']) + X['arc'] * 4 * u * (1 - u) * (1 if e > X['rt'] else 0)
    x = lerp(H['dx'], 0.0, smooth01((u - X['xs']) / max(0.05, 1 - X['xs'])) if e > X['rt'] else 0.0)   # rejoint son couloir
    P.cog = [x if e < X['rt'] + 0.50 else 0.0, y, z if e < X['rt'] + 0.50 else 0.0]
    # --- reception amortie
    if land > 0:
        P.cog[2] -= 0.26 * land; crouch_all(P, 0.26 * land); P.r('Neck', x=10 * land)
    # --- il se secoue comme un chien mouille : la vague part de la tete et finit a la queue
    if shake > 0:
        ts = t - SP_SHAKE[0] + 0.10
        ph = 2 * math.pi * (5.0 * ts + 1.0 * max(0.0, ts - 0.25))
        roll = lambda amp, lag: amp * shake * math.sin(ph - lag)
        P.r('Head', y=roll(30, 0.0)); P.r('Neck', y=roll(18, 0.5))
        P.r('Spine_02', y=roll(20, 0.9)); P.r('Spine_01', y=roll(16, 1.3)); P.r('Pelvis', y=roll(12, 1.7))
        for l in ('FL', 'FR'): P.r('UpperLeg_' + l, y=-roll(20, 0.9))
        for l in ('BL', 'BR'): P.r('UpperLeg_' + l, y=-roll(12, 1.7))
        for i in range(1, 5): P.r('Tail_%02d' % i, y=roll(22, 2.0 + 0.45 * i))
        ears(P, l=28 * shake * math.sin(ph + 0.4), r=28 * shake * math.sin(ph + 0.4))
        crouch_all(P, 0.06 * shake); P.cog[2] -= 0.06 * shake
        for eye in ('Eye_L', 'Eye_R'): P.scale[eye] = (1.0, 1.0, 1 - 0.85 * shake)   # yeux plisses
    else:
        blink(P, t, SP_PROUD[0] + 0.4)
    if t < OUT:
        follow_pot(P, t)
    return P

# nom, fonction, duree (s), boucle
ANIMS = [
    ('Idle', a_idle, 4.0, True), ('Walk', a_walk, 1.2, True), ('Trot', a_trot, 0.8, True),
    ('Run', a_run, 0.55, True), ('Sprint', a_sprint, 0.4, True), ('SuddenStop', a_suddenstop, 0.5, False),
    ('Jump', a_jump, 0.65, False), ('Landing', a_landing, 0.5, False), ('Sneak', a_sneak, 2.0, True),
    ('ScratchAttack', a_scratch, 0.65, False), ('DoubleClawCombo', a_doubleclaw, 1.1, False),
    ('PounceAttack', a_pounce, 1.0, False), ('BiteAttack', a_bite, 0.7, False), ('Grab', a_grab, 1.2, False),
    ('GrabHold', a_grabhold, 2.0, True), ('GrabRelease', a_grabrelease, 0.6, False),
    ('HitReact', a_hitreact, 0.45, False), ('Stagger', a_stagger, 0.8, False), ('Fall', a_fall, 0.8, False),
    ('GetUp', a_getup, 0.9, False), ('LookAround', a_lookaround, 3.0, True), ('Groom', a_groom, 3.0, True),
    ('Spawn', a_spawn, SPAWN_LEN, False),
]

# ----------------------------------------------------------------- application des poses
def pose_to_quats(rig, P):
    out = {}
    for pb in rig.pose.bones:
        e = P.get(pb.name)
        if pb.name == 'Root':
            out[pb.name] = Quaternion(); continue
        if not e:
            out[pb.name] = Quaternion(); continue
        R = Euler([math.radians(v) for v in e], 'XYZ').to_quaternion()
        M = pb.bone.matrix_local.to_quaternion()
        out[pb.name] = M.inverted() @ R @ M
    return out

def cog_local(rig, P):
    M = rig.data.bones['COG'].matrix_local.to_3x3()
    return M.inverted() @ Vector(P.cog)

def apply_pose(rig, P):
    q = pose_to_quats(rig, P)
    for pb in rig.pose.bones:
        pb.rotation_quaternion = q[pb.name]
        pb.location = (0, 0, 0)
        pb.scale = P.scale.get(pb.name, (1, 1, 1))
    rig.pose.bones['COG'].location = cog_local(rig, P)

def key_all(rig, f, prev):
    for pb in rig.pose.bones:
        qq = pb.rotation_quaternion.copy()
        if pb.name in prev and prev[pb.name].dot(qq) < 0:
            qq.negate(); pb.rotation_quaternion = qq
        prev[pb.name] = qq
        pb.keyframe_insert('rotation_quaternion', frame=f, group=pb.name)
        pb.keyframe_insert('scale', frame=f, group=pb.name)
        if pb.name in ('COG', 'Root'):
            pb.keyframe_insert('location', frame=f, group=pb.name)

_PAW_PTS = {}

def paw_penetration(rig):
    """profondeur (studs) de la patte la plus enfoncee sous le sol (pattes rigides : un seul os)."""
    bpy.context.view_layer.update()
    worst = 0.0
    for tag in LEGS:
        name = 'Paw' + tag; bone = 'Paw_' + tag
        if name not in _PAW_PTS:
            ob = next(o for o in bpy.data.objects if o.parent is rig and o.name.split('.')[0] == name)
            vs = ob.data.vertices; _PAW_PTS[name] = [ob.location + vs[i].co for i in range(0, len(vs), 3)]
        pb = rig.pose.bones[bone]
        M = pb.matrix @ pb.bone.matrix_local.inverted()             # repere du rig : le sol est z = 0 sous Ginger
        worst = max(worst, -min((M @ v).z for v in _PAW_PTS[name]))
    return worst

def bake_actions(rig):
    rig.animation_data_create()
    acts = []
    for name, fn, D, loop in ANIMS:
        act = bpy.data.actions.new(name)
        act.use_fake_user = True
        act.use_frame_range = True
        act.use_cyclic = loop
        rig.animation_data.action = act
        n = int(round(D * FPS))
        prev = {}
        for f in range(n + 1):
            t = f / FPS if f < n else (0.0 if loop else D)   # boucle : derniere cle = premiere
            P = fn(min(t, D))
            apply_pose(rig, P)
            pen = paw_penetration(rig)
            if pen > 0.0:                                     # aucune patte sous le sol : le corps remonte d'autant
                P.cog[2] += pen; apply_pose(rig, P)
            key_all(rig, f + 1 if False else f, prev)
        act.frame_range = (0, n)
        acts.append(act)
    return acts
