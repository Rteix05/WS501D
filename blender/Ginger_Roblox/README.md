# GINGER — chat tigré roux pour Roblox Studio

| Fichier | Contenu |
|---|---|
| `Ginger.glb` | **Livrable** : modèle + rig + 23 animations (22 + `Spawn`), un seul GLB |
| `WheyPot.glb` | **Livrable** : pot de whey de l'apparition + son rig + animation `PotSpawn` |
| `ginger.blend` | Fichier Blender séparé (Blender 5.1) : maillages, rig, 22 actions |
| `roblox/GingerConfig.luau` | Généré : priorités, transitions, effets (ne pas éditer, voir `src/transitions.py`) |
| `roblox/GingerAnimator.luau` | Machine à états : locomotion + actions par-dessus, fondus, interruptions |
| `roblox/GingerVFX.luau` | Effets en particules natives (ParticleEmitter / Trail) attachés aux os |
| `roblox/GingerSpawn.luau` | Apparition : pose le pot, lance `Spawn` + `PotSpawn`, effets du pot, poudre, disparition du pot |
| `renders/ginger_spawn.mp4` (+ `.gif`, `spawn_sheet.png`) | Aperçu de l'apparition avec les effets |
| `renders/comparison_6views.png` | Planche Gemini ↔ modèle 3D, 6 vues |
| `renders/anims_A/B/C.png` | 6 images clés de chaque animation |
| `renders/ginger_preview.mp4` (+ `.gif`) | Les 22 animations enchaînées avec transitions et effets |
| `src/` | Scripts de reconstruction (`build_ginger.py`, `ginger_geo.py`, `ginger_lib.py`, `transitions.py`…) |

Reconstruire : `blender -b --factory-startup --python src/build_ginger.py -- <dossier>`

## Technique
- **Échelle** : 1 unité Blender = 1 stud. Épaule ≈ 1,55 stud, longueur museau→croupe ≈ 2,6 studs (hors queue), sol à Y = 0, centré en X = Z = 0, regarde **−Z** dans le GLB.
- **29 maillages séparés** aux noms demandés + **25 contours** `<Nom>_Outline` (coque inversée, faces retournées, matériau `Ginger_Outline` noir simple face, skinnés sur les mêmes os). ≈ 38 700 triangles au total (contours compris), le plus gros maillage < 3 000.
- **Contours sans jointures** : la partie de la coque enfouie dans une pièce voisine (épaule dans le corps, coude, queue, ventre…) est supprimée. Seule la vraie silhouette est dessinée, sans trait de jonction entre les morceaux.
- Pas de contour sur `PupilL/R` et `WhiskersL/R` : ils sont déjà noirs, un contour serait invisible et épaissirait les petits détails.
- **Couleurs** : couleurs de sommet uniquement, une couleur unie par face, les 8 HEX de la palette + #FFFFFF (dents) et #4A1C17 (gueule), stockées **en sRGB brut** dans `COLOR_0` (vérifié par `src/validate_glb.py`). Aucune texture.
- **Rig** (28 os) : `Root → COG → Pelvis / Spine_01 → Spine_02 → Neck → Head → Jaw, Eye_L/R, Ear_L/R` ; `Pelvis → UpperLeg_B* → LowerLeg_B* → Paw_B*` et `Tail_01→04` ; `Spine_02 → UpperLeg_F* → LowerLeg_F* → Paw_F*`. Chaque maillage a son origine sur son articulation.
- **Racine** : `Root` n'est jamais animé (déplacement XZ = 0 dans les 22 animations). Le corps bouge via `COG` (rebond, bascule, chute sur le flanc) : le jeu déplace le personnage.

## Import dans Roblox Studio
1. **3D Importer** → `Ginger.glb` (rig "Rigged", garder la hiérarchie). Vérifier que `DoubleSided` est désactivé sur les `_Outline`.
2. **Animation Editor** → sélectionner le modèle → *Import → From FBX/glTF Animation* → choisir chaque animation → *Publish to Roblox* → coller l'`AssetId` dans `GingerConfig.AnimationIds`.
3. Mettre les 3 modules dans `ReplicatedStorage`, puis :
```lua
local anim = GingerAnimator.new(model)
local vfx = GingerVFX.new(model)
anim.OnVFX.Event:Connect(function(e, at) vfx:Handle(e, at) end)
RunService.Heartbeat:Connect(function()
	anim:SetSpeed(horizontalSpeed)          -- choisit Idle/Walk/Trot/Run/Sprint (ou Sneak)
	vfx:Update(anim.Locomotion)
end)
anim:Play("ScratchAttack")                  -- refusé si l'action en cours n'est pas interruptible
```
Si Roblox affiche les couleurs trop claires, c'est qu'il interprète `COLOR_0` comme linéaire (norme glTF) : il faudra alors réexporter en linéaire (ligne `FLOAT_COLOR` de `ginger_geo.py`).

## Transitions et règles
| Couche | Animations | Priorité Roblox |
|---|---|---|
| Repos | Idle, LookAround, Groom | Idle |
| Locomotion | Walk, Trot, Run, Sprint, Sneak | Movement |
| Air | SuddenStop, Jump, Landing | Action |
| Combat | Scratch, DoubleClaw, Pounce, Bite, Grab, GrabHold, GrabRelease | Action2 |
| Réaction | HitReact, Stagger | Action3 |
| Chute | Fall, GetUp | Action4 |

- **Fondus** (s) : Idle→Walk 0,25 · Walk→Trot 0,20 · Trot→Run 0,20 · Run→Sprint 0,15 · Walk/Trot→SuddenStop 0,10 · Run/Sprint→SuddenStop 0,08 · SuddenStop→Idle 0,20 · Idle→Jump 0,10 · Run→Jump 0,08 · Jump→Landing 0,05 · Landing→Idle 0,20 / →Run 0,12 · Idle/Walk→Sneak 0,30 · Sneak→Pounce 0,10 · Scratch→DoubleClaw 0,08 · Run→Pounce 0,10 · Pounce→Landing 0,05 · Pounce→Grab 0,10 · Grab→GrabHold 0,15 · GrabHold→GrabRelease 0,10 · Bite 0,12–0,15 · tout→HitReact 0,05 · HitReact→Stagger 0,10 · Stagger→Fall 0,10 · Fall→GetUp 0,05 · →Idle 0,20–0,25 · Idle↔LookAround 0,25 · Idle↔Groom 0,40. Liste complète dans `src/transitions.py`.
- **Superposition** : les actions jouent au-dessus de la locomotion, qui continue dessous et reprend par fondu à la fin. Le rig de locomotion n'est jamais arrêté.
- **Interruptions** : une catégorie plus haute interrompt toujours la plus basse (réaction > combat > air > locomotion). Sinon, une action n'est interruptible qu'après sa fenêtre (Scratch 0,40 s, DoubleClaw 0,80 s, Bite 0,45 s, GrabRelease 0,35 s, GetUp 0,70 s). Jump, Pounce, Grab et HitReact ne le sont pas. Les enchaînements de la table (Scratch→DoubleClaw…) passent toujours.
- **Poses de sortie** : Jump et Fall figent leur dernière pose jusqu'à Landing / GetUp, déclenchés par le jeu (contact au sol). Grab→GrabHold est automatique, GrabHold boucle jusqu'à `ReleaseGrab()`. Les autres reviennent à Idle ou à la locomotion en cours.
- **Tête et queue pendant les fondus** : les os de la tête et de la queue sont mélangés comme les autres (slerp), donc la queue garde son élan. Les cycles gardent la tête stable : le cou compense le rebond.
- **Vitesse** : la cadence des cycles est ajustée à la vitesse réelle (`AdjustSpeed`, entre 0,6 et 1,5) pour éviter que les pattes glissent.

## Effets visuels (studs, secondes)
| Effet | Quand | Couleur | Taille | Durée | Vitesse | Quantité |
|---|---|---|---|---|---|---|
| RunDust | Run/Sprint, chaque appui | #E9D8BC, transp. 0,35→1 | 0,18–0,34 | 0,30–0,45 | 0,8–1,6 | 2 (Sprint 3) |
| SpeedLines | Sprint seulement | #FFFFFF, 0,45→1 | 0,04 × 1,2 long | 0,12–0,18 | 14–18 | 22 / s |
| JumpDust | Jump, poussée 0,30 s | #E9D8BC | 0,20–0,36 | 0,35–0,45 | 2–3 | 8 |
| LandDust | Landing, contact 0,08 s | #E9D8BC | 0,25–0,45 | 0,40–0,55 | 2,2–3,2 | 10 |
| PowerDust | Pounce, décollage 0,35 s | #E9D8BC | 0,30–0,55 | 0,45–0,60 | 2,8–4 | 14 |
| PounceLandDust | Pounce, réception 0,74 s | #E9D8BC | 0,22–0,40 | 0,35–0,50 | 2–3 | 8 |
| ClawTrail | griffes (Scratch 0,18–0,38 ; DoubleClaw 0,15–0,35 / 0,58–0,78) | #FFF4E6 → #F5B97A | largeur 0,06 → 0 | 0,18 | suit la patte | 3 traînées |
| ImpactLines | fin de chaque coup | #FFFFFF | 0,05 × 0,3 | 0,12 | 4–6 | 5 |
| BiteSpark | Bite 0,27 s ; Grab 0,55 s | #FFFFFF → #FFE9C2 | 0,08–0,12 | 0,18–0,22 | 1,5–2,5 | 4 |
| HitStars | HitReact 0,05 s ; Fall 0,50 s | #FFE066 (contour noir) | 0,22–0,28 | 0,6 | orbite r 0,45, 360°/s | 3 (Fall 4) |
| FallDust | Fall, impact 0,50 s | #E9D8BC | 0,25–0,50 | 0,45–0,60 | 1,8–2,8 | 12 |

Ni aura permanente, ni sang, ni blessure.

## Écarts assumés avec la consigne
- **Musculature** : la consigne dit « pas excessivement musclé », mais la planche montre un chat très costaud (épaules et cuisses énormes). J'ai suivi la planche (règle n° 1).
- **Griffes** : la planche n'en montre pas, donc pas de maillage de griffes (pas de partie inventée). « Griffes sorties » = patte qui s'écarte (échelle de l'os `Paw`).
- **Gueule** : gueule entrouverte (bande noire en rictus) et deux canines, intégrées au maillage `Muzzle` pour ne pas ajouter de pièce. Les canines suivent la tête, le bas du museau suit l'os `Jaw` (BiteAttack). Dents blanches #FFFFFF et intérieur de la gueule #4A1C17 : deux couleurs ajoutées à la palette (demande du 04/12), sinon les dents se confondaient avec le museau.
- **Retouche du 04/12** : crâne structuré (front large, pommettes, mâchoire affinée), yeux en amande avec paupière inclinée et sourcils foncés, museau à coussinets, épaules et poitrail plus volumineux, taille marquée, membres effilés qui naissent dans le corps, rayures allégées. Ancienne version de la géométrie : `src/ginger_geo_v1_backup.py`.
- **Queue en vue de dos** : la planche la montre tombante, alors que les 3 vues de profil la montrent dressée en S. J'ai suivi les vues de profil.
- **Pounce / Grab sur place** : comme la locomotion, aucun déplacement vers l'avant n'est intégré. C'est le jeu qui fait avancer le personnage pendant le bond.

## Retouche du 04/12 (2) : tête et pattes d'après les planches détaillées
- **Tête** (planche « têtes ») : ronde, plus large en bas, grandes joues crème qui remontent en diagonale vers l'arrière, sourcils crème fins et effilés en arc (coin intérieur bas) avec un trait foncé dessous et des plis de froncement, arête du nez orange, gros nez rose, rictus avec rangée de dents cernée de noir et deux canines, trois rayures du front qui passent sur le crâne. Les contours des zones de couleur sont découpés dans le maillage (bords nets, pas d'escalier).
- **Dos** : la bosse des épaules a été supprimée.
- **Pattes** (planche « pattes ») : articulations rapprochées sous le corps, épaule et cuisse noyées dans le corps, avant-bras en colonne épaisse. Grosses pattes en moufle couleur #F5D6AE, avec 4 doigts, 3 traits noirs entre les doigts et des coussinets #F2C18A dessous.
- Sauvegardes des géométries précédentes : `src/ginger_geo_v1_backup.py`, `_v2_`, `_v3_`, `_v4_` (avant les sourcils fins).
- **Traits nets (decals)** : sourcils, pli au-dessus des yeux, plis du froncement, 3 rayures du front et traits entre les doigts sont des bandes lisses posées 3–4 mm au-dessus de la surface. Elles font partie des maillages `Head` et `Paw*` (toujours 29 maillages) et suivent le même os. Elles sont ajoutées après les contours, donc sans coque noire. Les micro-reliefs qui faisaient ressortir le contour en éclats noirs (bosse des sourcils, sillons des doigts) ont été adoucis. Code : `add_decals` dans `src/ginger_geo.py`.

## Correction des pattes arrière (04/12, d'après `BUG_CHAT.mp4`)
- **Forme** : cuisse plus fine qui s'arrête au genou (le bas de la jambe redevient visible) ; patte arrière = talon orange fin qui s'élargit en moufle crème à l'avant (bord du manchon net, en biais).
- **Accroupi** (`crouch`, utilisé par Sneak, Jump, Landing, Pounce, Grab, SuddenStop…) : les angles de la patte arrière viennent d'une table mesurée (`HIND_CROUCH_*` dans `src/ginger_lib.py`). La patte reste posée au même endroit, le talon descend. L'ancienne formule pliait trop et faisait rentrer la patte dans la cuisse.
- **Pas** : pendant le lever, les orteils pendent au lieu de se replier vers le haut.
- **Assis** (Groom) : cuisse repliée vers l'avant, patte posée à plat devant, queue posée au sol.
- **Sol** : à la cuisson, si une patte passe sous le sol, `COG` remonte d'autant (`paw_penetration`).
- **Contrôle** sur les 22 animations (une image sur trois) : la patte n'entre plus dans la cuisse ni dans le corps (moins de 1 % dans Run, 0 ailleurs), et ne passe plus sous le sol (≤ 2 mm).

## Apparition : le pot de whey (04/12)
- **Pot** (`WheyPot.glb`, script `src/whey_pot.py`) : pot générique, **sans marque** (pas de logo ni de nom de marque) dans l'esprit d'un pot de whey de salle de sport : pot noir, couvercle strié, bande rouge, filets dorés, « 100% WHEY PROTEIN » courbé sur la paroi. Même style que Ginger : couleurs unies (`#1C1C1E`, `#C8102E`, `#D9A441`, `#FFFFFF`, poudre `#F3EEE4`, bord `#2E2E31`), contour noir en coque inversée. Hauteur ≈ 3,3 studs avec le couvercle (plus grand que Ginger, qui doit tenir dedans). Maillages `PotBody`, `PotLid` (+ `_Outline`), os `PotRoot` → `PotBody` → `PotLid`.
- **Animations** (5,2 s, synchronisées) :
  - `PotSpawn` (pot) :
    - 0 à 1,6 s : il tremble de plus en plus et sautille.
    - 1,6 s : le couvercle saute tout droit, file vers le côté (+X, hors du chemin de Ginger), bascule une fois sorti du bord et retombe à l'envers à 0,14 stud au moins de la paroi. Vérifié à chaque image : il ne rentre jamais dans le pot, ne passe jamais sous le sol et ne touche pas Ginger.
    - Le pot recule puis se stabilise.
  - `Spawn` (Ginger) :
    - 0 à 1,7 s : replié dans le pot, il suit ses secousses et reste invisible.
    - 1,7 s : il jaillit, 0,1 s après le couvercle.
    - La trajectoire de sortie (`ginger_lib.EXIT`) a été cherchée par calcul pour que rien (queue, pattes, corps) ne traverse la paroi : il monte presque à la verticale, la queue pendante dans l'axe du pot, et avance en hauteur avant de redescendre. Vérifié à chaque image de 0 à 2,9 s.
    - 2,0 à 2,5 s : arc en l'air, puis réception à 2,54 s.
    - Il regarde la poudre sur lui.
    - 2,8 à 4,05 s : il se secoue comme un chien mouillé, de plus en plus vite. La vague part de la tête et finit à la queue ; les oreilles battent et les yeux sont plissés.
    - 4,15 à 5,05 s : pose fière, puis retour à Idle.
- **Racine** : la racine ne bouge pas. Ginger finit à sa position, et le pot est posé 4,1 studs derrière lui (au-delà de la queue : la queue va jusqu'à 2,33 studs derrière lui, le pot commence à 2,64) (`Config.Spawn.PotOffset`).
- **Poudre sur Ginger** : maillage `Powder` en plus des 29 (amas sur la tête, la joue, le dos, l'épaule, la base de la queue), skinné sur les os. Caché par défaut (`GingerVFX`), montré par `GingerSpawn` puis effacé en fondu entre 2,9 et 3,8 s pendant qu'il se secoue.
- **Poudre qui retombe au sol** (`PowderFlakes`, dans `WheyPot.glb`) :
  - 16 flocons, os `Flake_00` à `Flake_15` (enfants de `PotRoot`).
  - À chaque coup de secousse (2,9 / 3,2 / 3,5 / 3,8 s), 4 flocons partent de son corps, volent en tournant de chaque côté, retombent à plat et **restent au sol**.
  - Avant de partir, ils sont cachés dans le corps de Ginger. L'échelle n'est pas animée, car Roblox ne la lit pas.
  - `GingerSpawn` fige le pot sur sa dernière image, efface le pot et le couvercle, et laisse la poudre au sol `Config.Spawn.GroundPowderTime` (8 s) avant de l'effacer.
- **Effets** :

  | Effet | Quand | Couleur | Taille | Durée | Vitesse | Quantité |
  |---|---|---|---|---|---|---|
  | PotDust | 0,50 / 0,95 / 1,35 s | #E9D8BC | 0,20–0,35 | 0,30–0,45 | 1–2 | 4 |
  | WheyBurst | 1,60 s | #F3EEE4 | 0,45–0,90 | 0,5–0,8 | 3–5 | 20 |
  | LandDust | 2,54 s | #E9D8BC | 0,25–0,45 | 0,40–0,55 | 2,2–3,2 | 10 |
  | PowderShake | 2,90 / 3,20 / 3,50 / 3,80 s | #F3EEE4 | 0,30–0,60 | 0,45–0,70 | 2,5–4,5 | 16 |
- **Dans Roblox** :
  1. Importer `WheyPot.glb` (comme Ginger) et le mettre dans `ReplicatedStorage`.
  2. Publier l'animation `PotSpawn` et mettre son id dans `Config.Spawn.PotAnimationId`. Publier `Spawn` comme les autres.
  3. À l'apparition : `GingerSpawn.Play(model, ReplicatedStorage.WheyPot, anim, vfx)`.

## Version cuisine de la map OUT! (04/12)
- Script `src/build_cuisine.py` : il ouvre la map (`WSA501D/blender/derniereversionrafael.blend`), y ajoute Ginger et le pot de `ginger.blend`, cherche la trajectoire de sortie puis calcule les animations `Spawn_Cuisine` et `PotSpawn_Cuisine`. Le résultat est écrit dans `cuisine/ginger_cuisine.blend` (collections `GINGER_CUISINE` et `WHEY_POT_CUISINE`, à ajouter dans la map avec Append).
- **Placement** (échelle 0,12 pour les deux, Ginger ≈ 23 cm) :
  - le pot est sur le plan de travail (X 40,62 ; Y 2,06), avancé pour ne pas être sous l'étagère basse ;
  - Ginger atterrit sur l'avant du plan de travail (X 39,60 ; Y 1,99), tourné vers -X.
- **Déroulé** :
  - le pot tremble, le couvercle saute et part droit devant, puis tombe par terre devant le meuble ;
  - Ginger jaillit, atterrit et se secoue ; la poudre retombe sur le plan de travail ;
  - le pot bascule par-dessus le bord avant, tombe couché et roule vers l'avant de la pièce, hors du parcours (`whey_pot.FALL`).
- **Vérifications par calcul, à chaque image, contre les 72 objets de la cuisine autour du saut** : Ginger ne traverse ni le pot, ni l'étagère basse, ni le plan de travail, ni la boîte à pain, ni les bocaux ; le pot et le couvercle ne traversent rien. Réglages de sortie trouvés : `src/cuisine_exit.json`.
- Les clés sont calculées à 60 i/s. Dans la map (24 i/s), elles sont recalées au chargement.
- La map est enregistrée en Blender 5.2 : ne pas l'enregistrer depuis Blender 5.1.
- Correction générale : le test « pattes sous le sol » mesure maintenant dans le repère de Ginger (avant, il prenait le zéro de la map).
