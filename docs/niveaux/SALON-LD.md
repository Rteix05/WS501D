# Le salon : level design et modélisation (v1, 26/11/2026)

> **Mise à jour du 26/11/2026 (rework)** : le salon vient désormais **après la cuisine** (X 43,5 → 59,5), agrandi à 16 m avec un plafond cathédrale, une cheminée, une étagère haute et une poutre (boucle forcée). Les positions ci-dessous sont celles de la v1. Voir `REWORK-MAISON.md`.


> Statut : **à valider par l'équipe**. Collection `SAL_SALON` de la session Blender partagée.
> Script rejouable : `blender/niveaux/build_salon.py`. Il ne reconstruit que `SAL_SALON` et ne touche à aucun objet N1/N2/N3. **Attention** : en session multijoueur, chaque purge + reconstruction a créé des copies orphelines chez l'hôte (voir « Session partagée » plus bas).
> Rendus : `docs/niveaux/salon/`. La coupe annotée `01-plan-coupe-LD.png` est générée par `blender/niveaux/annoter_coupe_salon.py`.
> Le salon ne fait pas partie des 4 niveaux solo décidés (bac à jouets, couloir, cuisine, jardin) : **sa place dans l'enchaînement est à décider** (voir les points à valider).

## 1. Place dans la maison et dimensions
- Rez-de-chaussée, **sous la chambre et le couloir** : X 2,0 → 12,1 (10,1 m), Y −1,30 → 2,45 (3,75 m), sol à −2,60.
- **Plafond à 2,35 m** : il passe sous le plancher du couloir du N2 (dalle de −0,25 à 0).
- **Mur du fond aligné sur celui du couloir** (Y = 2,45), et **couloir de jeu à Y = 2,15, la même valeur que le N2**. Les caméras de jeu sont à Y = −0,10, comme celles du N2.
- On entre à gauche par la **porte du vestibule**. On sort à droite par un **passage vers le hall de l'escalier** (lumière chaude), qui mène à la cuisine.
- Cohérence avec la maison : même **parquet** (`N2_Parquet_*`), même **lambris bleu et moulures lavande** que le hall du N2 (lambris à 0,95, cimaise, plinthes), et un plafond de la même teinte.
- **Identité propre** : murs **vert sauge** au-dessus du lambris, canapé en **velours moutarde**, rideaux **velours prune**, coussins corail et prune, tapis à motifs corail, prune et crème, bois chêne et noyer.

## 2. Contrainte 2,5D et choix de composition
Le jeu se joue sur **un seul plan** parallèle au mur du fond : tout objet qui le traverse est solide. D'où quelques choix :
- Le plan passe par les **coussins de dossier du canapé** : le **dossier devient le chemin** (0,86 m). L'assise est au premier plan, en décor.
- Les enfants ont **poussé la table basse contre le mur** pour jouer sur le tapis. C'est une histoire visible, et la table entre ainsi dans le parcours.
- La **TV est murale** (décor derrière le plan). Le meuble TV est **suspendu** à 0,10 du sol : on glisse dessous.
- La bibliothèque est **en escalier** (5 gradins de 0,38). C'est un vrai modèle de meuble, et le seul moyen crédible de grimper une bibliothèque en vue de côté.
- Le premier plan (tapis de jeu, jouets, fauteuil, plante, lampadaire) ne dépasse pas 8 cm de haut dans le champ des caméras, ou se trouve derrière elles.

## 3. Parcours (de gauche à droite)
| Zone | X (m) | Hauteurs | Contenu et action |
|---|---|---|---|
| **Z1 Entrée et jouets** | 2,0–3,6 | 0 / 0,08 / 0,16 / 0,13 | départ à la porte du vestibule ; cubes en bois (1er saut, tour de 2), pile de magazines |
| **Z2 Coin jeux** | 3,6–5,85 | 0,35 / 0,44 / 0,42 | coffre à jouets peint (couvercle entrouvert, bras de peluche) → table basse en noyer (magazines, télécommande, verre de jus = obstacle de 0,10, bol de clémentines, dessin et crayons) → pouf tricoté. **Dessous de la table** : tablette à 0,12 avec les jeux de société |
| **Z3 Canapé et fenêtre** | 5,85–8,25 | 0,64 / 0,86 / 1,10 | accoudoir roulé → **coussins de dossier instables** (ils s'enfoncent) → accoudoir. Au-dessus : **rebord de fenêtre** profond (succulentes, dessin encadré). **Sous le canapé** (0,18 de haut) : moutons de poussière, chaussette, pièce, **téléphone perdu qui éclaire**, **clé K1** |
| **Z4 Bout de canapé** | 8,25–8,78 | 0,56 / G1 à 1,62 | guéridon en chêne (mug = obstacle, téléphone en charge, lampe de chevet). Au-dessus, la **suspension en laiton = grappin G1**. Au-dessus du dôme : **clé K2** |
| **Z5 Meuble TV** | 8,78–10,25 | 0,50 / 1,52 | meuble suspendu : console portable, manette, boîtiers de jeux sur le dessus ; niche avec console et box (LED) ; **tiroir entrouvert** plein de câbles et d'une manette. TV murale en veille, câbles, multiprise. **Dessous : glissade** (0,10), **clé K3**. **Étagère haute** à 1,52 : livres, vase, enceinte, pothos qui retombe |
| **Z6 Bibliothèque en escalier** | 10,25–11,55 | 0,38 → 1,90 | 5 gradins (0,38 / 0,76 / 1,14 / 1,52 / 1,90). Sur chacun, une **marche de +0,19** (pile de livres ou boîte), calée à droite contre le gradin suivant. Cases pleines de livres, boîtes en osier, vases, cadre photo. **Sommet** : globe terrestre et guirlande lumineuse |
| **Z7 Sortie** | 11,55–12,1 | 0,36 | **pouf poire** en velours côtelé pour amortir la descente du sommet, puis le passage vers le hall |

## 4. Chemins
| Chemin | Couleur | Trajet | Profil |
|---|---|---|---|
| **1. Principal** | jaune | cubes → coffre → table → pouf → dossier du canapé → guéridon → meuble TV → bibliothèque → pouf poire → hall | lisible : chaque objet apprend un geste (saut, obstacle, plateforme instable, montée) |
| **2. Haut (raccourci)** | orange | coussins → **rebord de fenêtre** → **G1** (suspension) → **étagère au-dessus de la TV** → gradin 4 | plus rapide : saute le guéridon, le meuble TV et 3 gradins |
| **3. Bas (exploration)** | cyan | sous la table basse ; entre le pouf et le canapé → **sous le canapé** → sous le guéridon → **glissade sous le meuble TV** → panier en osier → gradin 1 | sombre et lent, 2 clés |
| **Secrets** | vert | K1 sous le canapé · K2 au-dessus du dôme (lâcher G1 en remontant) · K3 sous le meuble TV | — |

## 5. Vérification des hauteurs (saut max 0,25 m, double saut du prototype)
| Transition | Écart | OK ? |
|---|---|---|
| sol → cube 0,08 → tour 0,16 ; magazines 0,13 → coffre 0,35 | +0,08 / +0,08 / +0,22 | ✔ |
| coffre 0,35 → table 0,44 → (verre 0,54) → pouf 0,42 | +0,09 / +0,10 | ✔ |
| pouf 0,42 → accoudoir 0,64 → coussins 0,86 | +0,22 / +0,22 | ✔ |
| coussins 0,86 → rebord 1,10 | +0,24 | ⚠ serré (double saut conseillé) |
| sous le rebord (1,06) au-dessus des coussins (0,86) | 0,20 de passage | ✔ on court dessous |
| rebord (1,10 + Clic) → G1 (8,15 ; 1,62) | 0,48 m | ✔ < 0,62 |
| accoudoir 0,64 → guéridon 0,56 → meuble TV 0,50 | descente | ✔ |
| meuble TV 0,50 → gradin 1 0,38 → marche 0,57 → gradin 2 0,76 → … → sommet 1,90 | +0,19 à chaque fois | ✔ |
| étagère haute 1,52 → gradin 4 1,52 (vide de 0,33) | 0 | ✔ |
| sous le canapé : plafond 0,18 pour un Clic de 0,15 | on passe debout, sans sauter | ✔ |
| sous le meuble TV : plafond 0,10 | glissade | ✔ obligatoire |
| sol → panier 0,20 → gradin 1 0,38 | +0,20 / +0,18 | ✔ |
| sommet 1,90 → pouf poire 0,36 | chute amortie | ✔ |
| plafond 2,35 au-dessus du sommet | 0,45 | ✔ |

## 6. Lumière : l'aube, lampes encore allumées
- **Rayons de l'aube** par les deux fenêtres de façade : spots lointains et étroits (rayons presque parallèles). Ils dessinent la fenêtre et son meneau sur le mur du fond et le meuble TV, et le mobilier y projette ses ombres.
- **Contre-jour rose** par la fenêtre du fond (ciel en dégradé orange → rose → indigo, silhouettes de haie et d'arbre).
- Lampes restées allumées : **suspension en laiton** (elle éclaire le guéridon et le point de grappin), lampe de chevet, lampadaire, guirlande au-dessus de la bibliothèque, lumière chaude du **vestibule** (départ) et du **hall** (sortie : repère).
- Petites sources de vie : veille rouge de la TV, LED de la console et de la box, **téléphone perdu sous le canapé**.
- Une ambiance lavande douce garde le reste lisible. **Le dessous des meubles reste sombre**, pour le contraste.

## 7. Organisation Blender (`SAL_SALON`)
- `SAL_10_ARCHI` : parquet en coupe de pierre (un seul objet, 3 teintes), sous-couche, murs, lambris et moulures, corniche, plafond, fenêtres (fond et façade) avec voilages, porte du vestibule, passage vers le hall, ciel de l'aube ;
- `SAL_20_MOBILIER` : coffre, table basse, pouf, canapé (socle, dossier, accoudoirs roulés, 6 coussins gonflés avec passepoils, pieds fuselés), coussins déco, plaid drapé, rideaux à plis et anneaux, guéridon, lampe de chevet, suspension, meuble TV (niche, tiroir, abattant), console, box, TV, étagère haute, bibliothèque en escalier et son contenu, pouf poire ;
- `SAL_30_ACCESSOIRES` : objets du parcours et objets de vie (cubes, magazines, verres, télécommande, crayons, jeux, mug, câbles, multiprise, pothos, succulentes, moutons de poussière, objets perdus, panier, marches de la bibliothèque, globe, guirlande) ;
- `SAL_35_DECOR_AVANT` : tapis de jeu (bordure et franges) et ses jouets, fauteuil club en cuir cognac, monstera, cadres photos, horloge (05:20), plafonnier, lampadaire trépied ;
- `SAL_40_GAMEPLAY` (**non rendu**) : dalles `SAL_GP_Pxx` (propriétés `hauteur_m`, `role`, `palier`), coussins instables en orange, plafonds et murs `SAL_GP_Bxx` en rouge, G1, silhouettes de Clic à l'échelle ;
- `SAL_50_MECANISMES` : clés K1–K3, départ, arrivée, repères des coussins instables (masqués au rendu) ;
- `SAL_80_LUMIERES`, `SAL_90_CAMERAS` : 6 caméras de jeu (dont 1 rasante sous le canapé), une coupe orthographique, une vue d'ensemble et une vue de dessus.

Environ 405 objets. Les petites pièces sont fusionnées (livres par case, feuilles par plante, lames de parquet, franges) pour limiter la synchronisation. Matériaux préfixés `SAL_`, sauf ceux réutilisés du N2 (parquet, lambris, moulures) et de la chambre (plafond, porte, laiton).

## 8. Session partagée : précaution
Pendant la construction, la session multijoueur a été rechargée depuis l'hôte. Les purges et reconstructions successives y avaient laissé **3 copies orphelines du salon et 2 du N3** (`*.001`…`.003`), rattachées à aucune scène. Elles ont été supprimées. **À l'avenir, on construit une fois puis on retouche les objets en place**, sans relancer le script complet dans la session partagée.

## 9. Points à valider
1. **Place du salon dans le solo** : nouveau niveau entre le couloir et la cuisine (on descend l'escalier, on traverse le salon, puis le hall jusqu'à la cuisine) ? Ou bien il remplace un niveau, ou il sert de section de la boucle multi ?
2. **Ouvrir le mur du hall** (`N2_MurGauche_RDC`, X 12,18–12,30, objet du N2) en face du passage du salon (Y 1,40–2,38). Il est encore plein derrière le passage : à faire par l'équipe du N2.
3. Les **coussins instables** : un nouveau comportement (ils s'enfoncent de quelques cm et rebondissent), à coder dans le prototype.
4. Le saut coussins → rebord (+0,24) est serré : baisser le rebord à 1,07 si le prototype le confirme.
5. La caméra rasante sous le canapé (comme pour le dessous du lit du N1), ou un fondu de l'assise au premier plan dans Unity.
