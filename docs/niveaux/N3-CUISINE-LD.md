# Niveau 3 — La cuisine : blockout (v1, 26/11/2026)

> **Mise à jour du 26/11/2026 (rework)** : la cuisine a été déplacée (X 29,0 → 43,5, couloir de jeu Y = 2,15) et agrandie ; elle se termine par une boucle forcée et une baie vers le salon. Les positions ci-dessous sont celles de la v1. Voir `REWORK-MAISON.md`.


> Statut : **à valider par l'équipe**. Construit dans la session Blender partagée, collection `N3_CUISINE`.
> Script rejouable : `blender/niveaux/build_n3_cuisine.py`. Il ne reconstruit que `N3_CUISINE` et ne touche à aucun objet N1/N2.
> Rendus : `docs/niveaux/n3-cuisine/`. La coupe annotée `01-plan-coupe-LD.png` est générée par `blender/niveaux/annoter_coupe_n3.py`.
> Références : planches `docs/moodboard/v5/12-niveau3-cuisine.jpg` (ambiance) et `42-map-solo3.jpg` (parcours).

## Place dans la maison
- On entre par la porte de la cuisine, au pied de l'escalier du couloir (X ≈ 16,8, sol à −2,60 m).
- **L'aperçu de cuisine du N2 n'est pas modifié** (frigo, damier, murs). Il devient le coin gauche de la cuisine, et le frigo marque le départ, comme l'étape 1 de la planche 42. La cuisine du N3 le prolonge vers la droite, jusqu'au mur du jardin (X = 25,0).
- Couloir de jeu 2,5D à `Y = 3,70`, devant le mur du fond jaune (Y = 4,07). Clic mesure toujours 0,15 m.
- Les caméras de jeu sont à `Y = 1,45` et regardent vers +Y. Leur `clip_start` vaut 1,0 m : il passe à 1,95 m pour la caméra 1, afin de couper le battant de la porte du N2.

## Parcours (de gauche à droite)
| # | Zone | X (m) | Hauteurs | Action |
|---|---|---|---|---|
| 1 | **Le damier** | 15,9–18,5 | 0 / 0,12 / 0,30 | départ devant le frigo. L'**aspirateur-robot** sort de sa station (près du frigo) et patrouille le sol jusqu'aux meubles. On monte vite : gobelet retourné → seau de serpillière |
| 2 | **Le coin repas** | 18,5–19,9 | 0,46 / 0,58 / 0,755 | **route haute** : assise de la chaise → réhausseur → course sur la nappe vichy. **Route basse** : sous la chaise (2 **barreaux** de 0,13 à sauter) et sous la table, là où passe l'aspirateur |
| 3 | **Les tiroirs + le plan** | 19,9–21,45 | 0,21 / 0,45 / 0,68 / 0,90 | entre la table et le plan, il y a un vide de 0,36 m : on le saute depuis la table (+0,15). Si on tombe, les **tiroirs** de la joue du meuble font un escalier. Celui du milieu est fermé : on **attrape la cuillère géante** qui pend à sa poignée (B2), et il s'ouvre (**levier**). Sur le plan, on saute le bocal de bonbons (1,12), la boîte à pois (1,08) et la marmite (1,05) |
| 4 | **L'évier** | 21,45–22,25 | fond à 0,70 | vide de 0,80 m : **grappin G1** sur la poignée du placard haut (1,50). Si on tombe dans l'évier, on remonte de +0,20 (éponge, bol qui trempe, **clé K1**) |
| 5 | **Le grille-pain** | 22,25–23,44 | 0,90 / 1,11 | le **grille-pain est un lanceur** : il projette Clic par-dessus le chat, jusqu'au paillasson. Le micro-ondes affiche **05:12** (l'aube approche) |
| 6 | **Le chat + la chatière** | 23,44–25,0 | 0 / 0,08 / 0,24 | **route sûre** : on descend du plan, on passe par la gamelle (**clé K3**), puis on saute le **chat endormi** (0,24, double saut). Le toucher le réveille. Fin dans la **chatière** (0,22 × 0,22, à 6 cm du sol), éclairée par l'aube |

**Route experte :** G1 → **torchon G2** (accroché à la barre à ustensiles, à 1,26) → plongée directe sur le paillasson.
**Secret K2 :** sur le dessus du placard haut (2,25). On l'atteint en lâchant G1 en remontant.

## Chemins
| Chemin | Trajet | Profil |
|---|---|---|
| **1. Principal** (jaune) | seau → chaise → table → plan → G1 → grille-pain → paillasson | rapide, il apprend le lanceur |
| **2. Bas** (cyan) | sous la chaise et la table → tiroirs (levier) → plan · fin : gamelle → chat | plus lent, au contact de l'aspirateur et du chat |
| **3. Expert** (magenta) | G1 → G2 → paillasson | double grappin : on saute toute la fin |
| **Secrets** (vert) | K1 fond de l'évier · K2 dessus du placard · K3 gamelle du chat | — |

## Vérification des sauts (saut max 0,25 m, double saut du prototype)
| Transition | Écart | OK ? |
|---|---|---|
| sol → gobelet 0,12 → seau 0,30 | +0,12 / +0,18 | ✔ |
| seau → assise 0,46 → réhausseur 0,58 → table 0,755 | +0,16 / +0,12 / +0,175 | ✔ |
| table → plan 0,90 (vide de 0,32) | +0,145 | ✔ |
| sol → tiroir bas 0,21 → milieu 0,45 → haut 0,68 → plan 0,90 | +0,21 / +0,24 / +0,23 / +0,22 | ✔ mais serré, à tester (marches de 12 cm de large) |
| plan → bocal 1,12 | +0,22 | ✔ |
| marmite (1,05 + Clic) → G1 (1,50) | 0,38 m | ✔ < 0,62 |
| fond de l'évier 0,70 → plan 0,90 | +0,20 | ✔ |
| plan → grille-pain 1,11 | +0,21 | ✔ |
| gamelle 0,08 → par-dessus le chat 0,24 (0,42 de long) | double saut | ⚠ à tester |
| plafond au-dessus du plan (dessous du placard 1,50) | 0,38 au-dessus du bocal | ✔ |

## Organisation Blender (`N3_CUISINE`)
- `N3_10_ARCHI` : sol en damier (un seul objet, aligné sur les carreaux du N2), murs, fenêtre avec la lune, porte du jardin avec chatière et lueur de l'aube, plafond, plinthes, crédence ;
- `N3_20_MOBILIER` : chaise et réhausseur, table et nappe, meubles bas et évier, tiroirs en escalier, placard haut avec la poignée G1, étagère et barre à ustensiles, lave-vaisselle ;
- `N3_30_ACCESSOIRES` : station de l'aspirateur, gobelet, seau et serpillière, miettes, objets de la table, bocal, boîte à pois, marmite, éponge, louche, torchon G2, pots d'épices, plante, grille-pain, micro-ondes, gamelles, chat, paillasson ;
- `N3_40_GAMEPLAY` : dalles `N3_GP_Pxx` (propriétés `hauteur_m`, `role`, `palier`), plafonds et obstacles `N3_GP_Bxx` en rouge, grappins G1/G2, et la position ouverte du tiroir du milieu en fil de fer. **Non rendu** ;
- `N3_50_MECANISMES` : cuillère-levier, flèche du lanceur (`impulsion_m`), clés K1–K3, départ, arrivée, trajet de l'aspirateur. Les repères sont masqués au rendu ;
- `N3_80_LUMIERES` : ambiance indigo, LED sous le placard, lune à la fenêtre, **aube par la chatière** (repère de sortie), lueurs cyan du micro-ondes et de la station ;
- `N3_90_CAMERAS` : 5 caméras de jeu, une coupe orthographique et une vue d'ensemble.

Environ 245 objets : les petits éléments sont fusionnés pour limiter la synchronisation de la session partagée.

## Points à valider
1. **Placement** : la cuisine prolonge l'aperçu du N2 vers la droite. Le battant de la porte du N2, ouvert dans la cuisine, gêne la caméra de départ (contourné avec le `clip_start`). Ramo peut-il le rabattre contre le mur ?
2. **Le grille-pain-lanceur fait partie du chemin principal**, et le chat n'est que la route sûre. Faut-il l'inverser ?
3. **Le levier-cuillère** : le tiroir du milieu reste-t-il ouvert, ou se referme-t-il au bout de quelques secondes (comme les portes à levier de la carte V6) ?
4. Ajouter l'aspirateur-robot `blender/RobotVacuum.glb` sur `N3_MECA_Aspirateur_Trajet`, puis l'exporter vers le prototype Unity 2,5D.
5. La moitié avant de la pièce est vide (hors champ des caméras de jeu) : décor à prévoir pour la vue d'ensemble et l'attract mode.
