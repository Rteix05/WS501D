"""Genere roblox/GingerConfig.luau depuis transitions.py (source unique)."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from transitions import ANIM_INFO, TRANSITIONS, VFX, VFX_EVENTS, CLAW_WINDOWS, POWDER_FADE
sys.path.insert(0, os.path.dirname(__file__))
DUR = {'Idle': 4.0, 'Walk': 1.2, 'Trot': 0.8, 'Run': 0.55, 'Sprint': 0.4, 'SuddenStop': 0.5, 'Jump': 0.65,
       'Landing': 0.5, 'Sneak': 2.0, 'ScratchAttack': 0.65, 'DoubleClawCombo': 1.1, 'PounceAttack': 1.0,
       'BiteAttack': 0.7, 'Grab': 1.2, 'GrabHold': 2.0, 'GrabRelease': 0.6, 'HitReact': 0.45, 'Stagger': 0.8,
       'Fall': 0.8, 'GetUp': 0.9, 'LookAround': 3.0, 'Groom': 3.0, 'Spawn': 5.2}
def lua(v):
    if isinstance(v, bool): return 'true' if v else 'false'
    if v is None: return 'nil'
    if isinstance(v, (int, float)): return repr(round(v, 4))
    if isinstance(v, str): return '"%s"' % v.replace('"', "'")
    if isinstance(v, (list, tuple)): return '{' + ', '.join(lua(x) for x in v) + '}'
    if isinstance(v, dict): return '{' + ', '.join('%s = %s' % (k, lua(x)) for k, x in v.items()) + '}'
o = ['--!strict', '-- GENERE par src/gen_luau.py depuis src/transitions.py : ne pas editer a la main.', 'local Config = {}', '',
     '-- Colle ici les AssetId de chaque animation apres import + publication dans Roblox Studio.',
     'Config.AnimationIds = {']
o += ['\t%s = "rbxassetid://0",' % n for n in ANIM_INFO] + ['}', '', 'Config.Anims = {']
for n, (loop, pr, cat, intr, exitp) in ANIM_INFO.items():
    o.append('\t%s = {Looped = %s, Priority = Enum.AnimationPriority.%s, Category = %s, Length = %s, InterruptibleAfter = %s, ExitTo = %s},'
             % (n, lua(loop), pr, lua(cat), lua(DUR[n]), lua(intr), lua(exitp)))
o += ['}', '', '-- fondus (s) : Transitions[de][vers] ; "*" = depuis n\'importe quel etat', 'Config.Transitions = {']
by = {}
for (a, b), d in TRANSITIONS.items(): by.setdefault(a, {})[b] = d
for a, m in by.items():
    o.append('\t["%s"] = {%s},' % (a, ', '.join('%s = %s' % (b, lua(d)) for b, d in m.items())))
o += ['}', 'Config.DefaultFade = 0.2', '', 'Config.VFX = {']
for k, s in VFX.items():
    o.append('\t%s = %s,' % (k, lua({kk: vv for kk, vv in s.items() if kk not in ('when', 'note')})))
o += ['}', '', 'Config.VFXEvents = {']
for a, evs in VFX_EVENTS.items():
    o.append('\t%s = {%s},' % (a, ', '.join('{Time = %s, Effect = %s, At = %s}' % (lua(t), lua(e), lua(at)) for t, e, at in evs)))
o += ['}', '', 'Config.ClawWindows = {']
for a, ws in CLAW_WINDOWS.items():
    o.append('\t%s = {%s},' % (a, ', '.join('{From = %s, To = %s, Leg = %s}' % (lua(x), lua(y), lua(l)) for x, y, l in ws)))
o += ['}', '', '-- apparition : pot de whey (WheyPot.glb) pose derriere Ginger, poudre sur Ginger',
      'Config.Spawn = {',
      '	PotAnimationId = "rbxassetid://0", -- animation PotSpawn du pot, a publier comme les autres',
      '	PotOffset = Vector3.new(0, 0, 4.1), -- studs, dans le repere de Ginger (+Z = derriere lui)',
      '	Length = 5.2,',
      '	GroundPowderTime = 8, -- s : la poudre tombee au sol (PowderFlakes) reste, puis disparait',
      '	PowderFade = {%s, %s}, -- la poudre disparait en fondu quand il se secoue' % POWDER_FADE,
      '	PotFadeOut = 0.5, -- le pot disparait ensuite',
      '}', '', 'return Config', '']
open(os.path.join(os.path.dirname(os.path.dirname(__file__)), 'roblox', 'GingerConfig.luau'), 'w', encoding='utf-8').write('\n'.join(o))
print('LUAU OK')
