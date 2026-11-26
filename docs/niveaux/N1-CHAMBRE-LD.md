# Niveau 1 — La chambre : plan de level design (v1, 20/11/2026)

> Statut : **blockout à valider par l'équipe**. Pas encore de décoration détaillée : ce document fixe la circulation, les hauteurs et le rôle de chaque objet.
> Scène Blender : `blender/N1_chambre_LD_v1.blend` (copie du fichier partagé `WS501.blend`). Rendus de contrôle : `docs/niveaux/n1-chambre/`.

## 0. Hypothèses (à confirmer dans Unity)
- **2,5D** : on joue sur un **couloir de jeu** parallèle au mur du fond (axe X, à `Y = 0,38 m`, épaisseur ±0,11 m). Tout ce qui est plus près de la caméra est du décor.
- **Échelle réelle**, 1 unité Blender = 1 m. Chambre de 7,8 × 4,2 × 2,6 m, nuit, lumière du couloir par la porte.
- **Clic mesure 0,15 m.** Valeurs de design (à caler sur le prototype) :

| Mouvement | Valeur de design | Règle |
|---|---|---|
| Hauteur de Clic | 0,15 m | un plafond < 0,15 m oblige à glisser |
| Saut vertical | 0,25 m max | les marches du chemin principal font ≤ 0,22 m |
| Saut en longueur (en course) | ~0,50 m | trous du tutoriel ≤ 0,30 m |
| Glissade | passage de 0,10 m | — |
| Grappin | portée 1,0 m | points dorés uniquement |
| Pente courable | ≤ 45° | — |

## 1. Vue globale : 8 zones de gauche à droite
Voir `01-plan-coupe-LD.png` (coupe orthographique annotée).

| Zone | X (m) | Contenu | Ce qu'on apprend |
|---|---|---|---|
| Z1 Le bac | 0,0–0,64 | bac à jouets bleu, peluches (départ) | courir, 1er saut |
| Z2 Briques | 0,64–1,19 | briques géantes 0,10 / 0,20 / 0,10 | sauter, petit trou |
| Z3 Château | 1,19–1,88 | château de dominos, tunnel de 0,10 m | **glissade** (obligatoire) |
| Z4 Le lit | 1,88–3,95 | lit à barreaux, dessus et dessous, étagère murale | choisir un chemin |
| Z5 Le gouffre | 3,95–4,55 | mobile d'avions au plafond, cartable, chaise | **grappin** (route sûre par la chaise) |
| Z6 Bureau | 4,55–5,80 | bureau rouge, lampe, pot à crayons, livres | enchaîner les sauts |
| Z7 Commode | 5,80–6,62 | tiroir ouvert, carton DONS posé dessus | monter au sommet du niveau |
| Z8 Piste | 6,62–7,80 | piste de voitures orange, porte entrouverte | **boost**, sortie |

L'ordre du tutoriel du MOODBOARD est respecté : peluches → briques → dominos → mobile d'avions → piste → porte.

## 2. Circulation du joueur
- **Lecture gauche → droite.** La porte éclairée (lumière chaude du couloir) est visible dès la zone 6 : c'est le repère de sortie.
- Le niveau **monte progressivement** : il démarre au sol (Z1–Z4), passe au bureau (0,76) puis à la commode (1,10), et se termine par une **descente rapide** sur la piste. Le boost récompense l'ascension.
- Les lumières guident le regard : la lampe torche sous le lit, la lampe de bureau, la porte, et l'or des points de grappin.

## 3. Hiérarchie des plateformes (paliers)
Les couleurs sont celles des dalles de la collection `40_GAMEPLAY_PLATEFORMES`.

| Palier | Hauteur | Plateformes |
|---|---|---|
| **SOL** (sarcelle) | < 0,15 m | tunnel P08, dessous du lit P10, boîte à chaussures P11, briques P03/P05, poche du cartable P18, arrivée P28 |
| **INTERMÉDIAIRE** (jaune) | 0,15–0,50 | peluches P01, rebord du bac P02, brique P04, palier du château P06, cartable P19, assise de la chaise P20 |
| **HAUT** (orange) | 0,50–0,90 | sommet du château P07, pied de lit P12, couette P13, oreillers P14, accoudoir P21, bureau P22/P23/P24 |
| **SUPÉRIEUR** (magenta) | > 0,90 | tête de lit P15, étagère P16, façade du tiroir P25, dessus de la commode P26, carton DONS P27 |

## 4. Chemins
| Chemin | Couleur | Trajet | Profil |
|---|---|---|---|
| **1. Principal** | jaune | bac → briques → tunnel (glissade) → **sous le lit** (voiture RC, boîte à chaussures) → cartable → grappin G1 → bureau → tiroir → commode → piste → porte | lisible et sûr, il apprend chaque action une fois |
| **2. Haut (lit)** | orange | brique B2 → palier du château → sommet (**K1**) → pied de lit → couette → oreillers → grappin G1 | plus rapide, sauts plus précis ; si on tombe, on retombe sur le chemin 1 |
| **3. Expert** | magenta | oreillers → tête de lit → étagère (**K2**, retour vers la gauche) → G1 → G2 (lampe) → dessus de la commode | double grappin : on saute tout le bureau |
| **4. Sûr** | cyan | cartable → assise → accoudoir → bureau | pour qui rate le grappin : on n'est jamais bloqué |
| **Secrets** | vert | K1 sommet du château, K2 bout de l'étagère, **K3 au fond du carton DONS** (on tombe dedans, on ressort en sautant) | les clés papillon du HUD (`× 0` sur la planche `v5/10`) |

## 5. Objets de gameplay et leur fonction
| Objet | Fonction |
|---|---|
| Bac à jouets + peluches | départ, sol mou ; le rebord sert de 1er saut |
| Briques géantes | escalier et petit trou : apprendre le saut |
| Château de dominos | mur de 0,62 m percé d'un tunnel de 0,10 m : **glissade obligatoire**, et le sommet est une variante haute avec une clé |
| Lit (dessus) | chemin haut : course sur la couette, les oreillers servent de tremplin |
| Lit (dessous) | chemin principal bas : plafond à 0,30 m, éclairé par une **lampe torche tombée** (ce n'est pas une zone noire), voiture RC en aller-retour (obstacle mobile), boîte à chaussures, moutons de poussière |
| Tête de lit + étagère murale | palier supérieur, exploration en arrière (K2) |
| Mobile d'avions (G1) | **grappin** du tutoriel, au-dessus du gouffre entre le lit et le bureau ; anneau doré sous l'avion rouge |
| Cartable affaissé | escalier naturel (poche 0,14 → corps 0,29), point de départ du grappin |
| Chaise de bureau | route sûre (assise 0,46 → accoudoir 0,64 → bureau). Le dossier reste derrière le couloir pour ne pas gêner |
| Bureau | pot à crayons (obstacle), pile de livres (marche) ; la **lampe d'architecte** est le 2e point de grappin (G2, expert) |
| Tiroir de commode ouvert | **plateforme intermédiaire** : façade à 0,98 entre le bureau (0,76) et la commode (1,10) |
| Carton DONS | la menace de l'histoire, posée au sommet ; c'est aussi la cachette de K3 |
| Piste de voitures | descente avec 4 **boosts** et un petit tremplin final |
| Porte entrouverte | fin du niveau, lumière chaude qui sert de repère |

Objets volontairement **décoratifs** (pour éviter l'effet de parcours artificiel) : armoire, coffre à jouets, tapis, posters, dessins, fenêtre, bande LED.

## 6. Vérification de l'échelle et des déplacements
Toutes les marches du chemin principal font **≤ 0,22 m** (saut max 0,25) :

| Transition | Écart | OK ? |
|---|---|---|
| peluches 0,22 → rebord 0,30 | +0,08 | ✔ |
| B1 0,12 → B2 0,22 (trou de 0,10) | +0,10 | ✔ |
| tunnel : plafond 0,10 pour un Clic de 0,15 | glissade | ✔ obligatoire |
| brique B2 0,22 → château, sans palier 0,62 | +0,40 | ✘ voulu (on ne peut pas sauter par-dessus) |
| B2 0,22 → palier 0,40 → sommet 0,62 | +0,18 / +0,22 | ✔ (variante) |
| dessous du lit : plafond 0,30, saut au-dessus de la boîte (0,09) | 0,09 + 0,15 = 0,24 < 0,30 | ✔ |
| sol → poche 0,14 → cartable 0,29 | +0,14 / +0,15 | ✔ |
| cartable → G1 (4,25 ; 1,25) | 0,86 m | ✔ < 1,0 |
| oreillers 0,74 → G1 | 0,64 m | ✔ |
| cartable → assise 0,46 → accoudoir 0,64 → bureau 0,76 | +0,17 / +0,18 / +0,12 | ✔ |
| bureau 0,76 → tiroir 0,98 → commode 1,10 | +0,22 / +0,12 | ✔ (le plus dur du chemin principal) |

## 7. Caméra : problèmes trouvés et réponses
- ⚠ **Le dessous du lit est caché** depuis la caméra de jeu standard (hauteur 0,95 m) : le longeron avant et la retombée de couette masquent le chemin principal. **Réponse :** une caméra **rasante** dans Z4 bas (`CAM_Jeu_25D_2b_SousLit_Rasante`, rendu `05`), ou un fondu des décors de premier plan dans Unity.
- ⚠ Les **montants avant du lit** (Y = −0,21) passent devant le couloir. À rendre semi-transparents quand Clic est derrière, ou à amincir.
- ✔ La façade du tiroir masquait l'intérieur : la plateforme est maintenant **le haut de la façade** (0,98).
- ✔ L'armoire et le coffre sont placés hors du champ des caméras de jeu (collection `25_DECOR_PREMIER_PLAN`).
- La moitié avant de la pièce n'est jamais vue en jeu : on peut la réduire, ou la garder pour la vue d'ensemble et l'attract mode.

## 8. Organisation de la scène Blender
Collection `N1_CHAMBRE` :
- `10_ARCHI` : murs, lambris, fenêtre, porte, couloir, bande LED ;
- `20_MOBILIER_DECOR` : lit, bureau, chaise, commode, étagère, posters ;
- `25_DECOR_PREMIER_PLAN` : armoire, coffre, tapis (hors couloir) ;
- `35_DECOR_ZONE_AVANT` (ajout du 20/11) : désordre dans la moitié avant de la pièce. On y trouve des caisses de jouets empilées, un pouf, des jeux de société, un tambour, une étagère en pin (livres, globe, robot), un panier à linge qui déborde, des vêtements au sol (jean, t-shirts, chaussettes, baskets, pyjama, sweat sur le coffre), des petites voitures, des cubes, des crayons et des BD. Les gros objets sont derrière les caméras de jeu (Y < −2,1) et le désordre au milieu fait moins de 8 cm, pour ne pas masquer le parcours. Rendu : `07-zone-avant-desordre.png` ;
- `30_ACCESSOIRES_DECOR` : bac, briques, dominos, dessous du lit, cartable, mobile, piste, carton ;
- `40_GAMEPLAY_PLATEFORMES` : dalles `GP_Pxx_*` colorées par palier, avec les propriétés `role`, `palier` et `hauteur_m`, plus les plafonds bloquants en rouge ;
- `50_GAMEPLAY_MECANISMES` : `MECA_` grappins G1/G2 et leur portée, boosts, voiture RC, clés K1–K3, départ, arrivée ;
- `60_LD_ANNOTATIONS` : chemins, zones, paliers, numéros ;
- `70_ECHELLE_CLIC` : figurines de Clic à 0,15 m et règle des sauts ;
- `80_LUMIERES` et `90_CAMERAS` : 3 caméras de jeu, 1 rasante, 1 coupe orthographique, 1 vue de dessus, 1 vue d'ensemble.

## 8 bis. Corrections après le prototype Unity (20/11/2026)
Le prototype 2,5D (`anatidae-toolkit/Assets/Proto25D`, détails dans `N2-COULOIR-LD.md`) part maintenant du bac à jouets. On passe ensuite au couloir par la porte. Le test du pilote automatique traverse la chambre et le couloir en **22,6 s**. Trois défauts ont été trouvés en jouant, puis corrigés dans la scène Blender :
- **Château de dominos décalé de +0,16 m** (X 1,36–1,78). Avant, la brique verte touchait l'entrée du tunnel et on ne pouvait jamais redescendre au sol pour glisser dessous.
- **Commode, tiroir, carton DONS et piste décalés de −0,07 m**. Il restait une fente de 10 cm entre le bureau et la commode, où l'on tombait sans pouvoir ressortir.
- **Pile de livres déplacée au bout du bureau** (X ≈ 5,5–5,75). Elle sert de marche vers le tiroir (+0,12 m) ; avant, il fallait sauter +0,22 m depuis le bureau avec 15 cm de vide.
- Caméra du prototype : basse et en biais (comme la maquette « Le couloir »). Une silhouette jaune montre Cosmo quand un meuble le cache.

## 9. À valider avant la suite
1. Les valeurs de déplacement de Clic (taille, saut, grappin) : à comparer avec le prototype Unity.
2. Le chemin principal **sous le lit** (avec caméra rasante), ou le chemin principal sur le lit et le dessous en secret ?
3. La largeur de la chambre (7,8 m) : grande mais nécessaire pour 8 zones. On peut la réduire en serrant Z4 et Z5.
4. Ensuite seulement : modélisation détaillée (barreaux tournés, coutures, tissus, matériaux), puis éclairage final.
