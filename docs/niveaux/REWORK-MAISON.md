# Rework de la maison : analyse, nouveau plan et application (26/11/2026)

> Statut : **appliqué dans la session Blender partagée, à valider par l'équipe** (voir la section 7). Plan schématique : `docs/niveaux/rework/01-plan-rework.png` (script `blender/niveaux/plan_rework_maison.py`).

## 1. Analyse de la structure actuelle
| Pièce | Collection | Emprise (X) | Taille | Plafond | Couloir de jeu | Parcours principal |
|---|---|---|---|---|---|---|
| Chambre (N1) | `N1_CHAMBRE` | 0 → 7,8 | 7,8 × 4,3 m | 2,6 | Y 0,38 | ≈ 8 m, hauteur max 1,22 |
| Couloir étage + escalier (N2) | `N2_COULOIR` | 6,3 → 17,5 | 11,2 × 1,6 m | 2,6 | Y 2,15 | ≈ 11 m, puis l'escalier (12,3 → 15,3, −2,60) |
| Palier du rez-de-chaussée (N2) | `N2_COULOIR` | 12,3 → 17,5 | 5,2 × 1,7 m | 2,35 | Y 2,15 | porte de la cuisine dans le mur du fond |
| Cuisine (N3) | `N3_CUISINE.003` | 15,7 → 25 | 9,3 × 3,7 m | 2,6 | Y 3,70 | ≈ 7,7 m, hauteur max 2,25 |
| Salon | `SAL_SALON` | 2 → 12,1 | 10,1 × 3,75 m | 2,35 | Y 2,15 | ≈ 10 m, hauteur max 1,90 |

**Physique du prototype (v6)** : course 0,60 m/s, sprint 1,00 m/s, glissade 0,90 m/s, gravité 5,6. Règles de level design : marche ≤ 0,22 m (0,25 m au maximum, plus avec le double saut), trou ≤ 0,45 m en courant, corde du grappin ≤ 0,62 m. Le pilote automatique traverse chambre + couloir en **44,5 s**.

**Problèmes constatés**
- **Parcours trop courts** : chaque pièce se traverse en 13 à 18 s en courant. Le parcours principal fait environ 1,0 à 1,2 fois la longueur de la pièce, car il y a peu de montées et de traversées hautes.
- **Ordre incohérent avec la demande** : la cuisine est derrière le palier (porte dans le mur du fond), et le salon est à gauche, sous la chambre, donc avant l'escalier dans l'espace.
- **Connexions** :
  - la porte de la cuisine du N2 ouvre sur un « aperçu de cuisine » qui chevauche la cuisine du N3 ;
  - le passage du salon vers le hall bute sur le mur `N2_MurGauche_RDC` ;
  - le palier se termine par un mur plein (`N2_MurDroit`, X 17,5).
- **Couloirs de jeu différents** (Y 0,38 / 2,15 / 3,70 / 2,15) : le rail de caméra change à chaque pièce.
- **Plafonds bas au rez-de-chaussée** (2,35 sous le couloir de l'étage) : la verticalité est limitée.

## 2. Nouveau plan global
**Progression : 1. Chambre → 2. Escalier (on garde le couloir de l'étage qui y mène) → 3. Couloir inférieur (nouveau) → 4. Cuisine → 5. Salon → (jardin, plus tard).**

Principe : **tout le rez-de-chaussée avance vers la droite** à partir du pied de l'escalier. Tous les niveaux se lisent de gauche à droite, et **le couloir de jeu est à Y = 2,15 de l'escalier jusqu'au salon** (même valeur que le N2) : un seul rail de caméra, des transitions sans rupture.

| # | Pièce | Emprise proposée (X) | Taille | Plafond | Connexion d'entrée → de sortie |
|---|---|---|---|---|---|
| 1 | Chambre | 0 → 7,8 (option : −4 → 7,8) | 7,8 (11,8) × 4,3 m | 2,6 | — → porte vers le couloir de l'étage |
| 2 | Couloir étage + escalier | 6,3 → 15,3 | inchangé | 2,6 | porte de la chambre → pied de l'escalier |
| 3 | **Couloir inférieur** | **12,3 → 29,0** | **16,7 × 2,65 m** | 2,35 sous l'étage, puis **3,6** (hall d'entrée en double hauteur après X 17,6) | pied de l'escalier (et dessous, en secret) → **porte de la cuisine** |
| 4 | **Cuisine** (déplacée) | **29,0 → 43,5** | **14,5 × 4,8 m** | **3,0** | porte de la cuisine → **grande baie ouverte** vers le salon |
| 5 | **Salon** (déplacé) | **43,5 → 59,5** | **16,0 × 5,1 m** | **2,8 → 4,5** (plafond en pente, poutres apparentes, comme la référence) | baie depuis la cuisine → **porte-fenêtre** vers le jardin |

Le rez-de-chaussée n'a rien au-dessus après X 17,6. On peut donc y monter les plafonds **sans toucher à l'escalier ni aux niveaux du sol** : on gagne de la verticalité sans risque pour l'étage.

## 3. Les pièces, une par une

### 3. Couloir inférieur (nouveau, ≈ 40 m de parcours)
Un vrai hall de maison familiale : il va du pied de l'escalier jusqu'à l'entrée, qui est en double hauteur.
- **Sous l'escalier** (déjà dans le N2 : cartons, balai, station de l'aspirateur) : zone secrète au départ.
- **Banc à chaussures, rangée de bottes, parapluies** : premières marches et petits sauts.
- **Porte-manteaux mural** : les crochets en laiton sont des **points de grappin**, et un manteau qui pend sert de mur souple.
- **Console de l'entrée** (bol à clés, courrier, lampe) puis **grand miroir** : une plateforme intermédiaire.
- **Radiateur en fonte** sous la fenêtre : les ailettes forment des marches, et le dessus est une plateforme.
- **Le carton des DONS** près de la porte d'entrée : **c'est la menace de l'histoire**. Des cartons empilés forment une tour à escalader jusqu'à une **étagère haute et une suspension** (verticalité de la double hauteur).
- **Tapis de couloir** au sol, **aspirateur-robot** qui sort de sa station (le boss annoncé).
- Fin : **porte vitrée de la cuisine**, lumière chaude.

### 4. Cuisine (déplacée et agrandie, ≈ 45 m)
On **garde tous les modules existants** : damier et aspirateur, chaise et table, tiroirs à levier-cuillère, évier et poignée G1, grille-pain lanceur, chat et gamelle. On les déplace avec plus d'espace entre eux, et on ajoute :
- **le frigo ouvert** au départ : ses clayettes forment une montée verticale vers **le dessus des placards hauts**, à 2,25 m. On obtient une **traversée haute** sous le plafond de 3,0 m (le chemin rapide) ;
- **la plaque de cuisson et la hotte** : casseroles pendues à une barre (grappin en chaîne) et vapeur qui pousse vers le haut ;
- **le cellier ou les étagères à conserves** : une zone d'exploration secondaire avec une clé ;
- la **chatière** reste dans le décor (secret ou future sortie vers le jardin). On sort de la cuisine par **la baie vers le salon**.

### 5. Salon (déplacé et agrandi, ≈ 50 m)
On **garde le mobilier modélisé** (canapé, table basse, pouf, meuble TV, suspension-grappin, bibliothèque en escalier, pouf poire, tapis, fauteuil, plantes) et on le **redistribue avec plus de recul**. On ajoute ce que permet le plafond en pente :
- **une cheminée** (comme la référence) : son manteau sert de plateforme, avec des cadres photos au-dessus ;
- **une bibliothèque haute** (3,2 m) avec une échelle de bibliothèque ;
- **des poutres apparentes** : un **chemin en hauteur** au-dessus de toute la pièce, rejoint par la bibliothèque ;
- **une grande baie vitrée** (lumière de l'aube) avec une banquette ;
- la sortie par la **porte-fenêtre**, vers le jardin.

### 1. Chambre (option)
Elle peut s'allonger vers la gauche (7,8 → 11,8 m) en ajoutant une zone avant le bac à jouets : une armoire et une penderie à escalader, ou un lit superposé. **C'est la zone de Ramo** : je ne la touche qu'avec son accord (voir les questions).

## 4. Ce qui ne change pas
DA, matériaux, style de modélisation, échelle de Clic (0,15 m) et mécaniques existantes (saut, double saut, glissade, grappin, lanceur, levier, coussins instables). Les règles de saut ci-dessus restent valables partout. On allonge les distances entre les meubles sans dépasser 0,45 m de vide en course.

## 5. Ce qu'il faut modifier dans le N2 (objets de Ramo)
- `N2_MurDroit`, partie du rez-de-chaussée (X 17,5) : **à ouvrir** pour prolonger le palier dans le nouveau couloir.
- `N2_PorteCuisine_*` et l'**aperçu de cuisine** derrière le palier : à transformer en **porte de cellier ou de buanderie** (on garde le damier et le frigo, qui deviennent la buanderie).
- `N2_MurGauche_RDC` : il n'a plus besoin d'être ouvert, puisque le salon part ailleurs.
- L'espace sous la chambre, libéré par le salon, reste disponible (bureau, chambre des parents, plus tard).

## 5 bis. Blockout 2D vérifié (avant de toucher la scène)
Les trois pièces du rez-de-chaussée sont décrites en données dans `blender/niveaux/rework_layout.py`. Le script vérifie chaque déplacement des chemins avec la physique du proto v6 (marche ≤ 0,25, double saut ≤ 0,45, trou ≤ 0,55 en courant, corde ≤ 0,62, hauteur libre) et produit les coupes `docs/niveaux/rework/02-04-blockout-*.png`.

| Pièce | Parcours principal | Durée | Autres chemins | Vérification |
|---|---|---|---|---|
| Couloir inférieur | **29,5 m** (aller-retour forcé en hauteur : cartons → étagère à chapeaux vers la gauche → G1 → cimaise vers la droite → G2 → armoire → poignée de la porte) | **≈ 52 s** | bas : 16 m (sous l'escalier, tunnel du carton) | OK |
| Cuisine | **17,9 m** (table → plan → G1 → grille-pain → dessus des placards → hotte → casseroles G2-G3 → chat) | **≈ 34 s** | tiroirs à levier | OK (1 double saut voulu : le chat) |
| Salon | **19,7 m** (jouets → table → dossier → guéridon → meuble TV → foyer → bibliothèque → G2 → entrait → porte-fenêtre) | **≈ 36 s** | haut 8 m, bas 7 m, entrait 10 m | OK |

Aujourd'hui, une pièce se traverse en 13 à 17 s. Le couloir inférieur est **forcé** en aller-retour : la porte de la cuisine ne s'ouvre que par sa poignée, et on n'atteint la poignée que par la route haute. La cuisine et le salon gagnent ×2. **Pour aller plus loin** (≈ 50 s chacun), on peut leur appliquer la même boucle forcée : une porte ou une barrière qu'on ne déverrouille que depuis la route haute.

Erreurs trouvées et corrigées par le vérificateur :
- salon : on ne pouvait pas sauter des coussins vers le rebord quand on était dessous (0,20 m de hauteur libre). On saute désormais depuis la partie gauche du dossier ;
- salon : le panier à bûches bloquait la sortie de la glissade. Il passe en décor.

## 6. Méthode d'application (après validation)
1. Ranger les collections (`N3_CUISINE.003` → `N3_CUISINE`).
2. **Déplacer** la cuisine et le salon par translation de leurs collections. On ne reconstruit pas.
3. **Blockout** du couloir inférieur et des agrandissements (dalles de gameplay et volumes), avec une coupe annotée par pièce, **à valider**.
4. Agrandir sur place : écarter les modules, rallonger les murs, monter les plafonds.
5. Modéliser les ajouts (hall, frigo et hotte, cheminée et poutres) dans le style existant.
6. Vérifier : sauts ≤ règles, plafonds au-dessus des sauts, pas d'objet flottant ni d'intersection, un rendu par caméra.
7. Le tout **en retouches directes** dans la session partagée (pas de purge et reconstruction : doublons chez l'hôte).

## 7. Ce qui a été appliqué (26/11/2026)
Les décisions de l'équipe : le couloir de l'étage reste dans la progression ; je modifie moi-même les connexions du N2, en prévenant Ramo ; la chambre sera agrandie plus tard, avec lui ; la cuisine et le salon ont une **boucle forcée**, comme le couloir inférieur.

**Durées du parcours principal** (vérifiées sur les données, course de 0,60 m/s) :

| Pièce | Avant | Après |
|---|---|---|
| Couloir inférieur | — | 29,5 m, ≈ 52 s |
| Cuisine | ≈ 8 m, 13 s | 27,8 m, ≈ 51 s |
| Salon | ≈ 10 m, 17 s | 36,2 m, ≈ 63 s |

Les trois boucles suivent le même principe : on monte vers la droite, on revient vers la gauche sur une étagère, un grappin fait monter d'un étage, puis on traverse tout en haut jusqu'à une sortie fermée qu'on n'ouvre que depuis le haut.
- **Couloir** : poignée de la porte de la cuisine, atteinte depuis l'armoire à chaussures.
- **Cuisine** : loquet de la barrière bébé, atteint depuis le dessus du frigo.
- **Salon** : poignée de la porte-fenêtre, atteinte depuis son étagère.

**Scripts (dans `blender/niveaux/`, à lancer dans l'ordre, chacun rejouable sans doublon grâce à l'étiquette `rw`)**
| Script | Rôle |
|---|---|
| `rework_layout.py` | les données du blockout et le vérificateur (sauts, trous, grappin, hauteur libre) ; il produit les coupes `02`–`04` |
| `rework_etape1_deplacer.py` | range les collections, **déplace** la cuisine (+12,0 / +12,8 / +18,05 en X, −1,55 en Y) et le salon (+41,5 / +44,45 en X) ; supprime seulement murs, sols, plafonds, dalles, caméras et repères. Une seule fois (drapeau `rework_etape1`) |
| `rework_etape2_cuisine.py` | murs de la cuisine (14,5 × 4,8 m, plafond 3 m), cuisinière, plan C, étagères ouvertes, poêle-grappin, frigo rétro, barrière bébé, porte de service et chatière |
| `rework_cuisine_ilot.py` | îlot et tabourets à l'avant (décor) |
| `rework_etape3_salon.py` | murs du salon (16 × 5 m, plafond cathédrale 2,80 → 4,50, chevrons), cheminée, étagère haute à plantes, poutre sur corbeaux, suspension en rotin, porte-fenêtre, étagère et banquette ; recale sur place la suspension (pendue à la poutre), les rideaux, l'horloge et la guirlande |
| `rework_etape4_couloir.py` | **nouveau couloir inférieur** (collection `CI_COULOIR_INF`) + ouverture du bas de `N2_MurDroit` + fermeture de la buanderie |
| `rework_gameplay.py` | dalles de gameplay des 3 pièces, générées depuis les mêmes données que les coupes vérifiées |
| `rework_cameras.py`, `rework_rendu.py` | caméras de jeu (Y = −0,10), coupes et vues d'ensemble ; rendus avec le pool d'ombres à 1024 Mo |

**Rendus** (`docs/niveaux/rework/`) : `10`–`12` coupes avec le gameplay, `20`–`22` vues d'ensemble, `30`–`32` vues de jeu.

**Changements faits dans le N2 (pour Ramo)**
- `N2_MurDroit` : la partie sous Z = +1,0 est supprimée (on passe du palier au couloir inférieur). Le haut, côté cage d'escalier, est conservé.
- L'ancien aperçu de cuisine derrière le palier **devient la buanderie** : un mur la ferme à X 18,0, et un lave-linge est ajouté. Les objets `N2_PorteCuisine_*` et `N2_Cuisine_*` ne sont pas modifiés. On pourrait les renommer « buanderie » plus tard.
- Rien d'autre du N2 ni du N1 n'est touché.

**Corrections trouvées en appliquant**
- Le porte-parapluies (cylindre plein) bloquait la route basse du couloir. Il est remplacé par un **tabouret** (même marche à 0,50, on passe dessous), et la route basse glisse sous le radiateur.
- Des petits objets (couvercle, anse) auraient été déformés par l'étirement du plan de travail : seuls les grands meubles sont étirés.
- Les chevrons en tronçons « en escalier » sont remplacés par de vrais chevrons inclinés. La hotte de la cheminée et les ciels extérieurs dépassaient du toit ou du sol : corrigé.

**Corrections trouvées par le pilote automatique Unity (27/11/2026)**
- Salon : les deux **jambages de la cheminée** étaient des blocs pleins dans le couloir de jeu, alors que les routes principale et basse traversent l'âtre en marchant. On était bloqué. Ils deviennent du **décor en arrière-plan** : on passe devant la cheminée. Les **braises** sont réduites au fond du foyer (X 53,2–53,6, 0,40 m), à franchir d'un double saut.
- Couloir inférieur : le **point de reprise** était sous l'escalier (X 12,5, zone secrète) ; on y réapparaissait coincé. Il est au pied de l'escalier (X 15,5).
- Salon : la route principale passe par un « verre » (0,54) sur la table basse qui n'existe pas dans les données de gameplay. Sans conséquence (table 0,44 → pouf 0,42), à ajouter ou à retirer de la route.

**Retouches du 03/12/2026** (fichier `derniereversionpourraf.blend`)
- Cuisine : le **chat est supprimé** (décor et danger). La gamelle et la clé K3 restent.
- Les objets des étagères (murale, ouverte basse, ouverte haute) sont **ramenés au bord avant, sur le couloir de jeu**. Ce sont maintenant des obstacles à sauter (bocaux, pots, plantes, assiettes, livres), ajoutés dans `rework_layout.py` et `Rework_Gameplay.json`. Les livres de l'étagère basse demandent un double saut. L'étagère murale aux épices devient une plateforme.
- La fenêtre au-dessus de l'évier est supprimée et le mur rebouché. Le pot de plante est posé sur le plan de travail.
- Couloir de l'étage : le range-chaussures est avancé de 13 cm (en Y) pour être centré sur le couloir de jeu. Les 7 affiches sont rangées dans `N2_COULOIR` (avant, elles étaient hors des collections des pièces, donc absentes de Unity), avec leurs images ré-embarquées.
- Couloir inférieur : miroir et cartons refaits (même encombrement, donc même tour de cartons en jeu). Le mot « DONS » est maintenant un maillage (les textes ne partent pas à l'export).
- La collection libre « Collection » contient encore les baskets Sketchfab (sans maillage), deux repères GP du couloir (`N2_GP_Rampe_Glissade`, `N2_GP_Barriere_0.76`) et un import vide : ils ne partent pas dans Unity.

**Reste à faire**
- Agrandir la chambre, avec Ramo.
- Coder les nouvelles mécaniques dans le prototype Unity : poignées et loquets-leviers qui ouvrent une porte, coussins instables.
- ~~Remettre l'aspirateur-robot (patrouille du couloir inférieur)~~ : fait le 11/12/2026 (voir « Aspirateur-robot » plus bas). Façade du couloir : décorée le 17/12 (côté caméra, voir `blender/niveaux/ajouts_decor_avant_17-12.py`).
- L'espace sous la chambre (ancien salon) est libre.

#### Flanc du frigo et cartons (03/12/2026, suite)
- **Cartons du couloir inférieur** : le marquage FRAGILE et l'icône du verre passent du carton du bas (4a) au carton du haut de la pile (4b). On ne pose rien sur un carton fragile.
- **Flanc du frigo côté cuisine** (x = 42,60), collection `N3_31_FRIGO_AIMANTS`. On ne reste plus coincé si on tombe dans le coin du chat.
  - **Crans d'escalade** étagés : plus on monte, moins ils dépassent, car les plateformes Unity sont pleines.
    - étagère aimantée : h 0,22, x 42,34–42,60 ;
    - boîte à mouchoirs : h 0,46, x 42,44–42,60 ;
    - minuteur « 08:00 » : h 0,70, x 42,54–42,60.
  - ~~Deux crochets aimantés comme grappins (G3, G4)~~ : inutilisables en jeu, car le grappin vise mal un crochet collé au mur. Ils sont **remplacés par un mur d'escalade en zigzag** (voir plus bas).
  - **Décor** : 3 dessins d'enfant tenus par des aimants (la voiture rouge de « Léo 5 ans », « Ma famille » avec Clic à la main), 6 cartes postales (Paris, Tokyo, New York, Lisbonne, Le Caire, Troyes) et un post-it.
  - **Easter eggs** :
    - le dessin « OUT! » : Clic poursuivi par l'aspirateur-robot, « cours Clic !! » ;
    - la carte de Troyes « MMI • Aube », avec un timbre canard « ANATIDAE » ;
    - le post-it « DONS : samedi 8h → le carton du couloir ».
  - Les textures sont générées par `blender/niveaux/textures_frigo.py` dans `docs/niveaux/rework/textures/`.
- Le chemin « coin du chat » de `rework_layout.py` sort désormais par le frigo. Le vérificateur passe. Le JSON a été réexporté (94 plateformes, 89 blocs) ; il en est de même pour les FBX de N3 et CI.

#### Lumières dans Unity et mouton du couloir (03/12/2026, suite)
- **Lumières** : `Proto25DLighting.Tune` fixait l'intensité d'après le nom seul (0,6 pour toutes les lampes, 0,25 pour toutes les LED). Baisser une lumière dans Blender ne changeait donc rien dans Unity.
  - L'intensité suit maintenant l'énergie exportée dans `Map/*_info.json` : plafond de la catégorie × √(énergie / référence), entre 15 et 100 % du plafond.
  - Les lampes sont classées par leur nom avant le critère de portée.
- **N2** : le mouton de poussière `N2_Mouton_Plinthe` était à moitié dans la pile de livres. Il est avancé de 19 cm vers la caméra, devant la pile.

#### Mur d'escalade du coin du chat (03/12/2026, suite)
- Les grappins du frigo, le minuteur et la boîte à mouchoirs sont supprimés. À leur place, des **tablettes en zigzag** entre le flanc du frigo et la joue du meuble bas, avec des sauts simples de 22 à 24 cm :
  - sol → T1, tablette menthe du frigo (h 0,22, x 42,34–42,60) ;
  - T1 → T2, tablette en bois sur la joue du meuble bas, avec un torchon vichy (h 0,46, x 41,60–41,95) ;
  - T2 → T3, tablette corail (h 0,68, x 42,12–42,60) ;
  - T3 → plan de travail (h 0,90) ;
  - plan de travail → T4, tablette jaune (h 1,14, x 42,10–42,60) ;
  - T4 → T5, tablette bleue (h 1,36, x 42,30–42,60) ;
  - T5 → T6, tablette rose (h 1,58, x 42,46–42,60) ;
  - T6 → dessus du frigo (h 1,80).
- Au-dessus de T4, chaque tablette dépasse moins que celle du dessous : on saute toujours depuis la partie libre.
- **Hauteur libre** : sous T4, il reste 0,435 m au-dessus de T3. Le saut fait 0,41 m, tête comprise : on ne se cogne pas.
- **Décor** : des lettres aimantées « OUT! » entre les tablettes. Les dessins et les cartes postales sont conservés.

## Retours de test du 11/12/2026 (Rafael) : à faire par Rahman
Notés pendant les tests du proto Unity (vue 3/4, saut flottant sans double saut). Coordonnées Blender : X le long du couloir, Z = hauteur absolue (sol du rez-de-chaussée à Z −2,60).

1. **Couloir inférieur : couper le bout gauche de la cimaise** (`CI_Cimaise_Haute` X 18,60–27,40, Z −0,40, et ses consoles `CI_Cimaise_Haute_Consoles` X 18,80–27,22).
   - Le bout gauche, juste sous et à droite de la lampe-grappin G1 (`CI_G1_Lampe`, X 18,50), gêne la montée : on se cogne dessous en se balançant depuis l'étagère à chapeaux.
   - À couper sur ≈ 0,3–0,4 m, donc faire démarrer la cimaise vers X 18,95–19,00 (la console de gauche suit). À vérifier en jeu : on doit pouvoir monter de G1 sur la cimaise sans se cogner.
2. **Cuisine : supprimer complètement les tablettes du mur du frigo** (`N3_Mur_Tablette_T1` à `T6`, avec leurs supports et `T2_Bois`, X 41,60–42,60, Z −2,41 à −1,02).
3. **Cuisine : ajouter un point d'ancrage au-dessus de la poêle** (`N3_Poele_G2`, X 36,44–36,68, Z −0,89 à −0,65) pour faciliter la montée sur l'étagère la plus haute (`N3_Etagere_Ouverte_Haute`, X 36,80–42,60, dessus Z −0,40).
   - Zone proposée : à gauche du début de l'étagère haute, au-dessus de la poêle, vers X ≈ 36,3–36,5 et Z ≈ −0,10 à 0,00 (≈ 0,3–0,4 m au-dessus de l'étagère haute).
   - Un objet de cuisine à accrocher (crochet de plafond, suspension, louche pendue…), nommé avec `Grappin` pour l'export.
   - Le proto Unity cadre automatiquement les points de grappin à portée.

4. **Chambre : coller les deux piles de briques** pour supprimer l'écart de 10 cm entre elles.
   - Pile 1 : `BRIQUE_B1_Rouge` (X 0,66–0,80, dessus 0,12) et sa dalle `GP_P03_Brique_B1`.
   - Pile 2 : `BRIQUE_B2a_Jaune` + `BRIQUE_B2b_Bleue` (X 0,90–1,06, dessus 0,22) et `GP_P04_Brique_B2`.
   - Le plus simple : avancer la pile 1 de +0,10 en X (X 0,76–0,90), tenons et dalle GP compris, pour qu'elle touche la pile 2.
5. **Couloir de l'étage : le tabouret est trop bas pour monter sur la commode** (saut flottant 0,36 m, plus de double saut).
   - `N2_Tabouret_*` : X 8,76–9,00, assise à 0,34. `N2_Commode_Caisson` juste après : X 9,00–10,20, dessus à 0,76. La marche est de **0,42 m**, plus haute que le saut.
   - Au choix : **agrandir le tabouret** (assise vers 0,45–0,50, ce qui donne une marche de 0,26–0,31 m ; un peu plus large aussi, pour prendre l'élan dessus), et/ou **réduire la commode** (dessus vers 0,62–0,65). Mettre à jour les dalles GP correspondantes (`N2_GP_P04_Tabouret`…).

6. **Cuisine : les plaques chaudes ne s'esquivent que par le grille-pain.**
   - La zone de danger (`Danger_N3_plaques encore chaudes` et `Col_N3_danger_cuisinière (plaques chaudes)_Zone`, scène Niveau, `Gameplay_N3`) couvre **tout le dessus de la cuisinière** : X 36,24–37,04, soit **0,80 m**, au ras du plan de travail.
   - Un saut en courant ne franchit qu'environ 0,50 m depuis la suppression du double saut, donc on se brûle forcément si on rate le grille-pain lanceur (X 35,42–35,70).
   - Proposition, la plus lisible : **mettre le danger seulement sur les plaques** (`N3_Cuisiniere_Plaque_0` à `_3`, deux colonnes X 36,36–36,52 et 36,76–36,92). On peut alors sautiller entre elles (bords de 12 cm, milieu de 24 cm) : c'est risqué mais faisable, et ça se lit tout de suite.
   - Autres solutions : un dessous-de-plat, une planche ou une cuillère en bois posé au milieu, qui fait une marche sûre ; ou une zone de danger réduite à 0,40 m maximum.

**Fait le 13/12/2026 (Rafael)**, dans la scène Niveau Unity et à la source. Collisions du rez-de-chaussée : `rework_layout.py` et `Rework_Gameplay.json`. Décor et dalles GP : script `blender/niveaux/corrections_ld_13-12.py`, à lancer une fois dans `derniereversionpourraf.blend` ; il est rejouable sans risque.
1. Cimaise : démarre à X 19,00 (consoles à 19,20), collisions comprises.
2. Tablettes T1 à T6 du mur du frigo supprimées, décor et collisions.
3. Point de grappin `Grappin_N3_Ajout_Crochet au-dessus de la poêle` à X 36,40, Z −0,05 (19 points en tout).
4. Pile de briques 1 avancée de +0,10 (X 0,76–0,90), collée à la pile 2.
5. Tabouret : assise à 0,49 et plus large (X 8,68–9,00). Testé : on monte sur la commode d'un saut sans élan.
6. Danger limité aux deux colonnes de plaques (X 36,36–36,52 et 36,76–36,92). Testé : le milieu et les bords ne brûlent pas.
Aussi : couloir du bas, deux comblements pour ne pas rester coincé entre les blocs pleins (banc → radiateur, sous le tabouret d'entrée, X 19,60–20,10 ; console → cartons, X 22,45–22,60).

Côté jeu (Rafael), sans toucher à la map : la caméra se retourne désormais sur les portions « retour » de la cuisine et du salon (zones de parcours `ToyCourseZone` dans la scène Jeu, comme dans le couloir inférieur). Si une étagère « retour » change de hauteur ou de longueur, prévenir Rafael pour recaler sa zone.
#### Aspirateur-robot du couloir inférieur (11/12/2026)
- **Modèle** : `blender/RobotVacuumv2.glb` → `Assets/Proto25D/Personnage/Aspirateur/RobotVacuum.fbx` (31 cm de large, pose statique) et matériaux `Vac_*.mat`. Le balai du modèle est caché (il traîne au sol au repos).
- **Station** : le robot attend dans sa station (x 26,5) et sort quand un joueur approche (6 m). Mécanisme `ToyHazard.patrolParked` / `wakeDistance`.
- **Patrouille** : bornée entre le carton DONS (x 25,20) et l'armoire à chaussures (x 27,76), soit x 25,42 → 27,56. Il s'arrête 0,6 s à chaque bout et tourne en douceur.
- **Attaques** (`Scripts/Mechanisms/ToyBossAttacks.cs`), une au hasard toutes les 1,5 à 4 s, sans répéter la précédente : aspiration (poussière tirée vers lui), balayage de brosse (un balai se lève et frappe le sol trois fois), souffle de poussière (anneau de particules), charge tournoyante (il fonce en tournant, traînée de poussière). Pendant l'attaque il s'arrête (sauf la charge) et une zone de dégâts s'active sur le moment fort.
- **Animations du modèle non utilisées** : converties en FBX par Blender, elles déforment le robot (le bord se dresse en anse, yeux et sourcils rentrent dans le corps). Le GLB v2 lui-même est cohérent (première image d'Idle = pose de repos) : il faudrait lire ses courbes directement (`RobotVacuum_anim.json` n'est pas versionné) ou obtenir un modèle avec squelette.
