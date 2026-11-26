# Niveau 2 — Le couloir : blockout (v1, 20/11/2026)

> Statut : **à valider par l'équipe**. Construit dans la session Blender partagée, collection `N2_COULOIR`.
> Rendus de contrôle : `docs/niveaux/n2-couloir/`. Référence : maquette Figma « 02 Le couloir ».

## Place dans la maison
- Le couloir est **derrière la chambre** : on sort par la porte de la chambre (X ≈ 7,3), puis on va vers la droite.
- Il se termine par un **escalier qui descend au rez-de-chaussée** (−2,60 m) et par la **porte de la cuisine**, d'où vient une lumière chaude.
- Couloir de jeu 2,5D à `Y = 2,15`. Mur du fond à `Y = 2,45`. Clic mesure toujours 0,15 m.
- Les caméras de jeu sont placées dans la chambre (`Y = −0,10`). Leur `clip_start` de 1,05 m coupe le mur de la chambre.

## Parcours (de gauche à droite)
| # | Étape | X (m) | Hauteurs | Action |
|---|---|---|---|---|
| 1 | **Le seuil** | 6,3–7,95 | sol 0 | départ devant la porte de la chambre ; porte-manteaux, mouton de poussière ; l'obscurité vient de la gauche |
| 1b | **Parkour sur le tapis** | 6,40–7,98 | 0,14 / 0,10 / 0,24 | le tapis rayé passe sous le parcours. On enchaîne : **saut** sur le bout roulé (0,14) → **saut** par-dessus le mouton de poussière → **glissade** sous l'atlas (tunnel de 0,10, cubes en bois aux extrémités) **ou** escalade des 3 livres en escalier (0,14 → 0,19 → 0,24) → 2 **petits sauts** en rythme sur les plis (0,07 puis 0,10 sur un tube en carton) → **saut** par-dessus la balle de tennis qui roule → multiprise. Caméra `N2_CAM_Jeu_0_Parkour_Tapis` |
| 2 | **La plinthe** | 7,95–8,75 | multiprise 0,11 | prises, veilleuse cyan, multiprise et fiches à sauter, mouton de poussière qui patrouille |
| 3 | **Sous la commode** | 9,00–10,20 | dessous 0,11 | **glissade** obligatoire (moutons, clé secrète). Route haute : pile de livres 0,14 → tabouret 0,345 → **grappin G1** (applique, 1,25) → dessus de la commode 0,80 |
| 4 | **Le range-chaussures** | 10,40–11,15 | 0,20 / 0,40 / 0,60 | meuble en **gradins** : 3 sauts de 0,20 m, baskets rangées contre le mur |
| 5 | **Les câbles** | 11,15–12,30 | G2 à (11,62 ; 1,32) | station de charge murale ; le **chargeur doré (G2)** pend **avant** la **barrière bébé** (0,76) : on s'y accroche depuis le haut du range-chaussures, on passe le creux de l'arc, et on lâche en remontant pour franchir la barrière. Repli : une **boîte de rangement** (0,40, X 11,78–11,98) permet de passer la barrière au double saut |
| 6 | **L'escalier** | 12,30–15,30 | 0 → −2,60 | 12 marches (0,20 × 0,25), pente à 39°, **4 boosts** (chevrons jaunes), LEDs cyan aux nez de marche |
| 7 | **Porte de la cuisine** | 15,30–17,50 | −2,60 | palier, paillasson, porte ouverte sur la cuisine (carrelage en damier, frigo) |

**Secret :** sous l'escalier, au rez-de-chaussée, il y a des cartons, un balai et l'**aspirateur-robot** (la menace du niveau 3), éclairés par une ampoule nue. On y accède en revenant vers la gauche depuis le palier.

## Ambiance (même mood que la chambre)
- Lumière d'ambiance indigo, bande LED violette au plafond, LEDs cyan dans l'escalier, veilleuse cyan.
- Lumières chaudes et tamisées : 3 appliques, lampe sur la commode, porte de la cuisine.
- **Plafonniers éteints** : le thème « les lumières s'éteignent derrière toi ».

## Organisation Blender (`N2_COULOIR`)
- `N2_10_ARCHI` : sols, murs, cage d'escalier, porte de la cuisine et aperçu de la cuisine, bande LED ;
- `N2_20_MOBILIER` : commode, tabouret, range-chaussures, escalier (marches, tapis, rampe), barrière ;
- `N2_30_ACCESSOIRES` : objets, cadres, appliques, câbles, tapis rayé, chaussures, moutons de poussière, dessous de l'escalier ;
- `N2_40_GAMEPLAY` : plateformes, pente, plafond de glissade, barrière, grappins G1/G2. **Calque masqué par défaut**, sans annotations ni tracé de parcours ;
- `N2_80_LUMIERES`, `N2_90_CAMERAS` : 5 caméras de jeu, une coupe orthographique et une vue d'ensemble.

## Prototype Unity 2,5D (20/11/2026)
- Projet `anatidae-toolkit`, dossier `Assets/Proto25D`, scène `Proto25D_Couloir`. C'est un jeu séparé du prototype OUT! : ni sa scène ni ses Build Profiles ne sont modifiés.
- Menus : **Anatidae > Proto 2,5D**. On y trouve le réglage d'import, la construction de la scène, les captures, le build WebGL (dans `anatidae-arcade/public/proto25d`) et le test par pilote automatique.
- Exports Blender : `Map/N2_Couloir.fbx` et son JSON (lumières, matériaux lumineux, repères d'axes), plus `Personnage/Cosmo@<anim>.fbx` (un FBX par animation, clips Legacy).
- Caméra figée en orientation : elle suit Cosmo, et la perspective crée la parallaxe.
- **Test du pilote automatique : le couloir est traversé en 10,6 s, sans blocage** (route haute, 2 grappins, escalier en sprint).

**Corrections de level design trouvées en jouant le prototype :**
- Les 2 plis du tapis sont décalés à X 7,70 et 7,85. Avant, le premier pli commençait 5 cm après l'arche, et Cosmo restait coincé en sortie de glissade.
- La balle de tennis est sortie du couloir de jeu : elle n'est plus qu'un décor.
- Les gradins du range-chaussures passent de 0,22 / 0,44 / 0,68 m à **0,20 / 0,40 / 0,60 m** (le dernier saut faisait 0,24 m, trop juste). Les chaussures sont rangées contre le mur.
- ~~Grappin G2 au-dessus de la barrière~~ : avec le balancement façon Spider-Man (22/11), le creux de l'arc tombait sur la barrière. **G2 est donc placé avant elle** (X 11,62, Z 1,32), et une boîte de rangement sert de repli.

**Contrôles du prototype (22/11/2026)** : jeu ralenti (course 0,85 m/s), **double saut**, grappin façon Spider-Man :
- il ne vise que vers l'avant ;
- la corde est rigide et plafonnée à 0,62 m ;
- l'assistance pousse vers l'avant ;
- ↑ grimpe le long de la corde, ↓ en donne ;
- lâcher en remontant donne une forte impulsion vers le haut ;
- si Cosmo est bloqué contre un meuble, la toile le tire par-dessus.

La caméra est en vue « par-dessus l'épaule » (miroir de la référence) : derrière Cosmo, avec anti-murs, et elle cadre le point d'accroche pendant le balancement. Scénarios de test : `Proto25DTestRunner.Run("doublejump" | "grappin_chambre" | "grappin_barriere")`. Exports : `anatidae-toolkit/Proto25D_Outils/export_level.py`.

## Points à valider
1. La position du couloir derrière la chambre (cohérence de la maison).
2. La route haute par le grappin de l'applique : est-elle souhaitée dès le niveau 2 ?
3. La barrière bébé, qui rend le grappin obligatoire pour accéder à l'escalier.
4. La rampe côté caméra : un balustre par marche, plus fins, pour garder la descente lisible. On peut aussi la rendre semi-transparente dans Unity.
