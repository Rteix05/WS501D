"""Source unique : transitions, priorites, interruptions et effets visuels de GINGER.
Sert a l'apercu video, au module Luau (GingerConfig.luau) et a la doc."""

# ---------------------------------------------------------------- priorites (Roblox AnimationPriority)
# Locomotion = Movement ; poses de repos = Idle ; combat/reactions = Action (Action2+ pour les reactions)
ANIM_INFO = {   # nom: (boucle, priorite Roblox, categorie, interruptible_apres (s) ou None, pose de sortie)
    'Idle':            (True,  'Idle',     'locomotion', 0.0,  'Idle'),
    'Walk':            (True,  'Movement', 'locomotion', 0.0,  'Idle'),
    'Trot':            (True,  'Movement', 'locomotion', 0.0,  'Idle'),
    'Run':             (True,  'Movement', 'locomotion', 0.0,  'Idle'),
    'Sprint':          (True,  'Movement', 'locomotion', 0.0,  'Run'),
    'Sneak':           (True,  'Movement', 'locomotion', 0.0,  'Idle'),
    'LookAround':      (True,  'Idle',     'personnalite', 0.0, 'Idle'),
    'Groom':           (True,  'Idle',     'personnalite', 0.0, 'Idle'),
    'SuddenStop':      (False, 'Action',   'locomotion', 0.30, 'Idle'),
    'Jump':            (False, 'Action',   'air',        None, 'Landing'),
    'Landing':         (False, 'Action',   'air',        0.25, 'Idle'),
    'ScratchAttack':   (False, 'Action2',  'combat',     0.40, 'Idle'),
    'DoubleClawCombo': (False, 'Action2',  'combat',     0.80, 'Idle'),
    'PounceAttack':    (False, 'Action2',  'combat',     None, 'Landing'),
    'BiteAttack':      (False, 'Action2',  'combat',     0.45, 'Idle'),
    'Grab':            (False, 'Action2',  'combat',     None, 'GrabHold'),
    'GrabHold':        (True,  'Action2',  'combat',     0.0,  'GrabRelease'),
    'GrabRelease':     (False, 'Action2',  'combat',     0.35, 'Idle'),
    'HitReact':        (False, 'Action3',  'reaction',   None, 'Idle'),
    'Stagger':         (False, 'Action3',  'reaction',   None, 'Idle'),
    'Fall':            (False, 'Action4',  'reaction',   None, 'GetUp'),
    'GetUp':           (False, 'Action4',  'reaction',   0.70, 'Idle'),
    'Spawn':           (False, 'Action4',  'apparition', None, 'Idle'),
}

# ---------------------------------------------------------------- transitions autorisees : (de, vers) -> fondu (s)
TRANSITIONS = {
    ('Idle', 'Walk'): 0.25, ('Walk', 'Trot'): 0.20, ('Trot', 'Run'): 0.20, ('Run', 'Sprint'): 0.15,
    ('Sprint', 'Run'): 0.20, ('Run', 'Trot'): 0.20, ('Trot', 'Walk'): 0.25, ('Walk', 'Idle'): 0.30,
    ('Walk', 'SuddenStop'): 0.10, ('Trot', 'SuddenStop'): 0.10, ('Run', 'SuddenStop'): 0.08,
    ('Sprint', 'SuddenStop'): 0.08, ('SuddenStop', 'Idle'): 0.20,
    ('Idle', 'Jump'): 0.10, ('Run', 'Jump'): 0.08, ('Sprint', 'Jump'): 0.08, ('Jump', 'Landing'): 0.05,
    ('Landing', 'Idle'): 0.20, ('Landing', 'Run'): 0.12,
    ('Idle', 'Sneak'): 0.30, ('Walk', 'Sneak'): 0.30, ('Sneak', 'PounceAttack'): 0.10, ('Sneak', 'Idle'): 0.30,
    ('Idle', 'ScratchAttack'): 0.10, ('Run', 'ScratchAttack'): 0.10, ('ScratchAttack', 'Idle'): 0.20,
    ('ScratchAttack', 'Run'): 0.15, ('ScratchAttack', 'DoubleClawCombo'): 0.08,
    ('DoubleClawCombo', 'Idle'): 0.20,
    ('Run', 'PounceAttack'): 0.10, ('Idle', 'PounceAttack'): 0.12, ('PounceAttack', 'Landing'): 0.05,
    ('PounceAttack', 'Grab'): 0.10, ('Grab', 'GrabHold'): 0.15, ('GrabHold', 'GrabRelease'): 0.10,
    ('GrabRelease', 'Idle'): 0.20,
    ('Idle', 'BiteAttack'): 0.15, ('Run', 'BiteAttack'): 0.12, ('BiteAttack', 'Idle'): 0.20, ('BiteAttack', 'Run'): 0.15,
    ('*', 'HitReact'): 0.05, ('HitReact', 'Stagger'): 0.10, ('HitReact', 'Idle'): 0.20, ('Stagger', 'Idle'): 0.25,
    ('Stagger', 'Fall'): 0.10, ('Fall', 'GetUp'): 0.05, ('GetUp', 'Idle'): 0.20,
    ('Idle', 'LookAround'): 0.25, ('LookAround', 'Idle'): 0.25, ('Idle', 'Groom'): 0.40, ('Groom', 'Idle'): 0.40,
    ('Spawn', 'Idle'): 0.25,
}

# ---------------------------------------------------------------- sequence de l'apercu : (anim, duree jouee, fondu d'entree)
SEQUENCE = [
    ('Idle', 4.0, 0.0), ('Walk', 2.4, 0.25), ('Trot', 1.6, 0.20), ('Run', 1.65, 0.20), ('Sprint', 1.6, 0.15),
    ('SuddenStop', 0.5, 0.08), ('Jump', 0.65, 0.10), ('Landing', 0.5, 0.05), ('Sneak', 2.0, 0.30),
    ('ScratchAttack', 0.65, 0.10), ('DoubleClawCombo', 1.1, 0.08), ('PounceAttack', 1.0, 0.10),
    ('BiteAttack', 0.7, 0.15), ('Grab', 1.2, 0.10), ('GrabHold', 2.0, 0.15), ('GrabRelease', 0.6, 0.10),
    ('HitReact', 0.45, 0.05), ('Stagger', 0.8, 0.10), ('Fall', 0.8, 0.10), ('GetUp', 0.9, 0.05),
    ('LookAround', 3.0, 0.25), ('Groom', 3.0, 0.40),
]

# ---------------------------------------------------------------- effets visuels (unites : studs, secondes)
VFX = {
    'RunDust': dict(when='Run/Sprint : a chaque appui de patte', color='#E9D8BC', color_end='#E9D8BC',
                    transparency=(0.35, 1.0), size=(0.18, 0.34), lifetime=(0.30, 0.45), speed=(0.8, 1.6),
                    count=2, spread=50, attach='patte', note='Sprint : count 3'),
    'SpeedLines': dict(when='Sprint (vitesse max) uniquement', color='#FFFFFF', color_end='#FFFFFF',
                       transparency=(0.45, 1.0), size=(0.04, 0.04), length=1.2, lifetime=(0.12, 0.18),
                       speed=(14, 18), rate=22, attach='corps, derriere', note='Beam/Trail fins, pas de trainee longue'),
    'JumpDust': dict(when='Jump : poussee (t=0,30 s)', color='#E9D8BC', color_end='#E9D8BC', transparency=(0.3, 1.0),
                     size=(0.20, 0.36), lifetime=(0.35, 0.45), speed=(2.0, 3.0), count=8, spread=180, attach='pattes arriere'),
    'LandDust': dict(when='Landing : contact (t=0,08 s)', color='#E9D8BC', color_end='#E9D8BC', transparency=(0.3, 1.0),
                     size=(0.25, 0.45), lifetime=(0.40, 0.55), speed=(2.2, 3.2), count=10, spread=180, attach='pattes avant'),
    'PowerDust': dict(when='PounceAttack : decollage (0,35 s) / Jump depuis Sprint', color='#E9D8BC', color_end='#E9D8BC',
                      transparency=(0.25, 1.0), size=(0.30, 0.55), lifetime=(0.45, 0.6), speed=(2.8, 4.0),
                      count=14, spread=180, attach='pattes arriere'),
    'PounceLandDust': dict(when='PounceAttack : reception (0,74 s)', color='#E9D8BC', color_end='#E9D8BC',
                           transparency=(0.3, 1.0), size=(0.22, 0.40), lifetime=(0.35, 0.5), speed=(2.0, 3.0),
                           count=8, spread=180, attach='pattes avant'),
    'ClawTrail': dict(when='ScratchAttack 0,18-0,38 s ; DoubleClawCombo 0,15-0,35 s et 0,58-0,78 s',
                      color='#FFF4E6', color_end='#F5B97A', transparency=(0.1, 1.0), size=(0.06, 0.0),
                      lifetime=(0.18, 0.18), count=3, attach='patte qui frappe (3 griffes paralleles)',
                      note='Trail Roblox : Lifetime 0.18, WidthScale 1->0, FaceCamera'),
    'ImpactLines': dict(when='fin de chaque coup de griffe', color='#FFFFFF', color_end='#FFFFFF',
                        transparency=(0.0, 1.0), size=(0.05, 0.05), length=0.3, lifetime=(0.12, 0.12),
                        speed=(4, 6), count=5, spread=180, attach='devant la patte'),
    'BiteSpark': dict(when='BiteAttack : morsure (0,27 s) ; Grab : saisie (0,55 s)', color='#FFFFFF', color_end='#FFE9C2',
                      transparency=(0.2, 1.0), size=(0.08, 0.12), lifetime=(0.18, 0.22), speed=(1.5, 2.5),
                      count=4, spread=120, attach='museau'),
    'HitStars': dict(when='HitReact (0,05 s) ; Fall (0,50 s)', color='#FFE066', color_end='#FFE066',
                     transparency=(0.0, 1.0), size=(0.22, 0.28), lifetime=(0.6, 0.6), speed=(0, 0),
                     count=3, orbit_radius=0.45, orbit_speed=360, attach='au-dessus de la tete',
                     note='etoiles cartoon a contour noir ; Fall : count 4'),
    'PotDust': dict(when='Spawn : le pot sautille (0,50 / 0,95 / 1,35 s)', color='#E9D8BC', color_end='#E9D8BC',
                    transparency=(0.35, 1.0), size=(0.20, 0.35), lifetime=(0.30, 0.45), speed=(1.0, 2.0),
                    count=4, spread=180, attach='pied du pot'),
    'WheyBurst': dict(when='Spawn : le couvercle saute (1,60 s)', color='#F3EEE4', color_end='#FFFFFF',
                      transparency=(0.1, 1.0), size=(0.45, 0.90), lifetime=(0.50, 0.80), speed=(3.0, 5.0),
                      count=20, spread=60, attach='bord du pot', note='nuage de poudre vers le haut, cache la sortie'),
    'PowderShake': dict(when='Spawn : il se secoue (2,90 / 3,20 / 3,50 / 3,80 s)', color='#F3EEE4', color_end='#FFFFFF',
                        transparency=(0.15, 1.0), size=(0.30, 0.60), lifetime=(0.45, 0.70), speed=(2.5, 4.5),
                        count=16, spread=180, attach='corps', note='la poudre (maillage Powder) disparait en meme temps'),
    'FallDust': dict(when='Fall : impact au sol (0,50 s)', color='#E9D8BC', color_end='#E9D8BC', transparency=(0.3, 1.0),
                     size=(0.25, 0.5), lifetime=(0.45, 0.6), speed=(1.8, 2.8), count=12, spread=180, attach='flanc'),
}
# evenements ponctuels : anim -> [(t, effet, point d'attache)]
VFX_EVENTS = {
    'Jump': [(0.30, 'JumpDust', 'rear')],
    'Landing': [(0.08, 'LandDust', 'front')],
    'PounceAttack': [(0.35, 'PowerDust', 'rear'), (0.74, 'PounceLandDust', 'front')],
    'ScratchAttack': [(0.38, 'ImpactLines', 'paw_FR')],
    'DoubleClawCombo': [(0.35, 'ImpactLines', 'paw_FL'), (0.78, 'ImpactLines', 'paw_FR')],
    'BiteAttack': [(0.27, 'BiteSpark', 'muzzle')],
    'Grab': [(0.55, 'BiteSpark', 'paws_front')],
    'HitReact': [(0.05, 'HitStars', 'head')],
    'Fall': [(0.50, 'HitStars', 'head'), (0.50, 'FallDust', 'chest')],
    'Spawn': [(0.50, 'PotDust', 'pot_base'), (0.95, 'PotDust', 'pot_base'), (1.35, 'PotDust', 'pot_base'),
              (1.60, 'WheyBurst', 'pot_rim'), (2.54, 'LandDust', 'front'),
              (2.90, 'PowderShake', 'chest'), (3.20, 'PowderShake', 'chest'), (3.50, 'PowderShake', 'chest'),
              (3.80, 'PowderShake', 'head')],
}
# poudre sur Ginger pendant Spawn : visible jusqu'a POWDER_FADE[0], disparait en fondu jusqu'a POWDER_FADE[1]
# (en meme temps, les flocons PowderFlakes du pot partent de son corps et restent au sol)
POWDER_FADE = (2.90, 3.80)
CLAW_WINDOWS = {'ScratchAttack': [(0.18, 0.38, 'FR')], 'DoubleClawCombo': [(0.15, 0.35, 'FL'), (0.58, 0.78, 'FR')]}
