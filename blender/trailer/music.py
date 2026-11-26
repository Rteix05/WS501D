# -*- coding: utf-8 -*-
"""Musique + bruitages synthétisés (numpy) pour la bande-annonce OUT!.
Usage : python music.py <sortie.wav>   (calé sur les plans de build_trailer.py, 24 i/s)"""
import sys, wave
import numpy as np

SR = 44100
DUR = 721 / 24
N = int(SR * DUR) + SR
L = np.zeros(N); R = np.zeros(N)
rng = np.random.default_rng(3)
fr = lambda f: (f - 1) / 24.0                       # image -> secondes
S2, S3, S4, S5, S6, IMP, S7, S8 = 85, 162, 222, 274, 333, 429, 474, 574

def t_(d): return np.arange(int(SR * d)) / SR
def add(sig, at, gain=1.0, pan=0.0):
    i = int(at * SR); sig = sig[: max(0, N - i)]
    L[i:i + len(sig)] += sig * gain * (1 - max(0, pan))
    R[i:i + len(sig)] += sig * gain * (1 + min(0, pan))
def lp(x, k):                                         # passe-bas (moyenne glissante)
    if k <= 1: return x
    return np.convolve(x, np.ones(k) / k, mode='same')
def hp(x, k): return x - lp(x, k)
def note(n): return 440.0 * 2 ** ((n - 69) / 12)    # MIDI -> Hz
NM = {'C': 0, 'D': 2, 'E': 4, 'F': 5, 'G': 7, 'A': 9, 'B': 11}
def m(s):  # 'C5', 'F#4', 'Bb3'
    n = NM[s[0]]; i = 1
    if s[1] == '#': n += 1; i = 2
    elif s[1] == 'b': n -= 1; i = 2
    return 12 * (int(s[i:]) + 1) + n

# ------------------------------------------------------------------ instruments
def bell(f, d=1.2):
    t = t_(d); e = np.exp(-t * 3.2)
    return (np.sin(2 * np.pi * f * t) + 0.35 * np.sin(2 * np.pi * f * 2.76 * t) * np.exp(-t * 6)
            + 0.15 * np.sin(2 * np.pi * f * 5.4 * t) * np.exp(-t * 10)) * e
def pluck(f, d=0.25, bright=6):
    t = t_(d); s = sum(np.sin(2 * np.pi * f * k * t) / k for k in range(1, bright))
    return s * np.exp(-t * 9) * np.minimum(1, t * 400)
def bass(f, d=0.2):
    t = t_(d); s = np.tanh(2.5 * np.sin(2 * np.pi * f * t))
    return lp(s, 6) * np.exp(-t * 6) * np.minimum(1, t * 300)
def kick():
    t = t_(0.35); fq = 45 + 90 * np.exp(-t * 28)
    return np.sin(2 * np.pi * np.cumsum(fq) / SR) * np.exp(-t * 9)
def snare():
    t = t_(0.2); return (hp(rng.standard_normal(len(t)), 8) * 0.7 + 0.4 * np.sin(2 * np.pi * 190 * t)) * np.exp(-t * 18)
def hat():
    t = t_(0.05); return hp(rng.standard_normal(len(t)), 3) * np.exp(-t * 80)
def crash(d=1.5):
    t = t_(d); return hp(rng.standard_normal(len(t)), 4) * np.exp(-t * 2.5)
def pop():
    t = t_(0.09); fq = 320 + 900 * t / 0.09
    return np.sin(2 * np.pi * np.cumsum(fq) / SR) * np.exp(-t * 25)
def zip_():
    t = t_(0.16); fq = 900 + 2200 * t / 0.16
    return np.sin(2 * np.pi * np.cumsum(fq) / SR) * np.sin(np.pi * t / 0.16) * 0.6
def whoosh(d=0.45):
    t = t_(d); return lp(rng.standard_normal(len(t)), 12) * np.sin(np.pi * t / d) ** 2
def boom():
    t = t_(1.8); fq = 28 + 70 * np.exp(-t * 6)
    return (np.sin(2 * np.pi * np.cumsum(fq) / SR) * 1.2 + lp(rng.standard_normal(len(t)), 30) * 2.5) * np.exp(-t * 2.2)
def smash():
    t = t_(0.5); return (lp(rng.standard_normal(len(t)), 3) + 0.5 * np.sin(2 * np.pi * 95 * t)) * np.exp(-t * 9)

# ------------------------------------------------------------------ A. boîte à musique (le bac)
theme = ['E5', 'G5', 'C6', 'G5', 'A5', 'G5', 'E5', 'G5', 'F5', 'A5', 'D6', 'A5', 'G5']
for i, n in enumerate(theme):
    add(bell(note(m(n))), 0.25 + i * 0.27, 0.16, pan=0.3 * np.sin(i))
for f in (14, 24, 34):
    add(pop(), fr(f), 0.35)

# ------------------------------------------------------------------ B. réveil : la boîte se dérègle, moteur, montée
t = t_(fr(S3) - fr(S2))
detune = 1 - 0.45 * (t / t[-1]) ** 2
for i, n in enumerate(['C6', 'G5', 'E5', 'C5']):
    seg = (t >= i * 0.35) & (t < i * 0.35 + 1.2)
    tt = t[seg] - i * 0.35
    s = np.sin(2 * np.pi * note(m(n)) * detune[seg] * tt) * np.exp(-tt * 3)
    add(s, fr(S2) + i * 0.35, 0.12)
hum_t = t_(fr(S3) - fr(100) + 0.2)
hum = np.tanh(2 * np.sin(2 * np.pi * 55 * hum_t)) * 0.5 + lp(rng.standard_normal(len(hum_t)), 20) * 0.6
add(hum * np.minimum(1, hum_t / 1.5), fr(100), 0.18)
for k in range(5):                                       # battements de cœur
    add(kick() * 0.8, fr(S2) + 0.6 + k * 0.55, 0.5)
rt = t_(fr(S3) - fr(120))
add(hp(rng.standard_normal(len(rt)), 6) * (rt / rt[-1]) ** 3, fr(120), 0.30)  # montée
add(pluck(note(m('E7')), 0.4, 3), fr(102), 0.18)       # « bip » des yeux

# ------------------------------------------------------------------ C. poursuite (150 bpm, la mineur)
BEAT = 60 / 150
def groove(t0, t1, bass_notes, lead=None, hats=True, snares=True, gain=1.0):
    nb = int((t1 - t0) / BEAT)
    for b in range(nb):
        tb = t0 + b * BEAT
        add(kick(), tb, 0.55 * gain)
        if snares and b % 2 == 1: add(snare(), tb, 0.35 * gain)
        if hats:
            add(hat(), tb + BEAT / 2, 0.16 * gain); add(hat(), tb, 0.10 * gain)
        bn = bass_notes[(b // 2) % len(bass_notes)]
        add(bass(note(m(bn))), tb, 0.30 * gain); add(bass(note(m(bn))), tb + BEAT / 2, 0.22 * gain)
        if lead:
            for k in range(4):
                n = lead[(b * 4 + k) % len(lead)]
                if n: add(pluck(note(m(n)), 0.18), tb + k * BEAT / 4, 0.10 * gain, pan=-0.25)
chase_bass = ['A1', 'A1', 'C2', 'G1', 'F1', 'F1', 'G1', 'E1']
chase_lead = ['A4', 'C5', 'E5', 'A5', 'E5', 'C5', 'A4', 'C5', 'G4', 'B4', 'D5', 'G5', 'D5', 'B4', 'G4', 'B4',
              'F4', 'A4', 'C5', 'F5', 'C5', 'A4', 'F4', 'A4', 'E4', 'G#4', 'B4', 'E5', 'B4', 'G#4', 'E5', None]
add(crash(), fr(S3), 0.35); add(boom() * 0.5, fr(S3), 0.35)
groove(fr(S3), fr(S6), chase_bass, chase_lead)
groove(fr(S6), fr(IMP) - 0.05, ['A1', 'A1', 'Bb1', 'Bb1'], None, hats=True, snares=False, gain=0.7)  # tension
# bruitages de la poursuite
add(smash(), fr(161), 0.5, pan=-0.4); add(smash(), fr(187), 0.55, pan=-0.3); add(smash(), fr(192), 0.45, pan=-0.1)
add(whoosh(0.35), fr(S3 + 44), 0.5)                     # souffle de poussière
add(smash(), fr(S3 + 49), 0.35)                          # il éclate sur les dominos
for f in (S3 + 27, S4, S4 + 29, S5, S5 + 27, S6, S6 + 22, S6 + 40, S6 + 64):
    add(whoosh(0.3), fr(f) - 0.12, 0.35)                 # coupes
add(smash(), fr(234), 0.4, pan=0.2); add(smash(), fr(254), 0.3)   # voiture RC, boîte
add(whoosh(0.5), fr(S4 + 32), 0.45, pan=-0.2)            # coup de balai
for c in (0, 6, 12):
    add(zip_(), fr(S5 + 1 + c), 0.35, pan=0.3)           # grappins
add(whoosh(0.8) * 0.8, fr(S5 + 4), 0.25)                 # toupie
st = t_(fr(IMP) - fr(S6 + 38))                           # aspiration
suck = lp(rng.standard_normal(len(st)), 5) * (0.3 + 0.7 * st / st[-1]) + 0.3 * np.sin(2 * np.pi * (300 + 500 * st / st[-1]) * st)
add(suck * np.minimum(1, st * 4), fr(S6 + 38), 0.22)
add(whoosh(0.5), fr(S6 + 84), 0.5)                       # le carton bascule

# ------------------------------------------------------------------ D. impact
add(boom(), fr(IMP), 0.9); add(crash(2.0), fr(IMP), 0.4); add(smash(), fr(IMP), 0.6)
for k in range(6):                                       # étoiles KO
    add(bell(note(m(['C7', 'E7', 'G7'][k % 3])), 0.5), fr(IMP + 12) + k * 0.22, 0.07, pan=0.5 * np.sin(k * 2))

# ------------------------------------------------------------------ E. victoire (do majeur)
v0 = fr(S7) + 0.45
fan = [('C5', 0), ('E5', 0.15), ('G5', 0.3), ('C6', 0.45), ('G5', 0.75), ('C6', 0.9)]
for n, dt in fan:
    add(pluck(note(m(n)), 0.35, 8), v0 + dt, 0.22); add(bell(note(m(n))), v0 + dt, 0.10)
add(crash(), v0 + 0.9, 0.25)
groove(v0 + 1.2, fr(S8) - 0.05, ['C2', 'F1', 'G1', 'C2'],
       ['C5', 'E5', 'G5', 'E5', 'F5', 'A5', 'C6', 'A5', 'G5', 'B5', 'D6', 'B5', 'C6', None, 'G5', None], gain=0.8)

# ------------------------------------------------------------------ F. écran de fin
add(crash(2.2), fr(S8 + 6), 0.45); add(boom() * 0.6, fr(S8 + 6), 0.6)
end_lead = ['E5', 'G5', 'C6', 'G5', 'A5', 'G5', 'E5', 'G5', 'F5', 'A5', 'D6', 'A5', 'G5', 'E5', 'C5', None]
groove(fr(S8), DUR - 0.6, ['C2', 'C2', 'A1', 'A1', 'F1', 'F1', 'G1', 'G1'], end_lead)
add(bell(note(m('C6')), 2.5), DUR - 1.4, 0.25); add(bell(note(m('G6')), 2.5), DUR - 1.4, 0.15)

# ------------------------------------------------------------------ mixage
mix = np.stack([L, R])[:, : int(SR * DUR)]
fade = np.ones(mix.shape[1]); n_f = int(SR * 1.0); fade[-n_f:] = np.linspace(1, 0, n_f)
mix *= fade
mix = np.tanh(mix * 1.1) / np.tanh(1.1)                 # légère saturation douce
mix /= np.abs(mix).max() * 1.05
out = sys.argv[1] if len(sys.argv) > 1 else "trailer.wav"
with wave.open(out, 'wb') as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes((mix.T * 32767).astype(np.int16).tobytes())
print("WAV", out, round(DUR, 2), "s")
