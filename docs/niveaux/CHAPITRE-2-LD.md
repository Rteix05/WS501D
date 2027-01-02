# Chapitre 2 — La rue et les égouts (level design, 29/12/2026, à valider)

> **État (29/12, soir)** : égouts **refaits en version 2** (5 salles, X 99,5 → 180) et construits dans `niveau_route_v1.blend` (`blender/niveaux/build_egouts.py`, quai à Z −7,50 sous la rue), exportés et jouables dans Unity (scène `Proto25D_Chapitre2.unity`, menu « 10. Chapitre 2 »). Détail technique : `docs/PROTO25D-CAMERA-GAMEFEEL.md`, section « Chapitre 2 ». **Le camion poubelle et le boss (Rat King) de Rafael sont intégrés (29/12, nuit)** : planche `chapitre2/boss-rat-et-camion.png`. Reste : blocs d'esquive et vrais déchets dans la rue, retouches des lumières (Adam : réglages dans `ToyAmbiance.ParDefaut`), réglages après test manette en main. Rendus : `chapitre2/rendu-coupe-rue-egouts.png`, `chapitre2/unity-rue.png`, `chapitre2/unity-egouts-v2-planche.png`, et l'éclairage façon maison avec les textures (29/12, nuit) : `chapitre2/unity-egouts-v2-eclairage.png`.
>
> Version 2 (29/12) : histoire de Rafael (déchetterie, camion poubelle, phase OUT! à défilement, carton de jouets qui tombe dans les égouts).

Point de départ : le niveau route de Mathis (PR #27, `blender/niveau_route_v1.blend`, collection `RT_ROUTE`) : décor de rue complet, camion de déménagement animé (`Camion_Demenagement.glb`), 18 objets lancés. Le parcours d'origine est une ligne droite plate de 24 m (X 75,5 → 99,5) avec 11 objets à esquiver en 45 s : il n'utilise ni la hauteur, ni le grappin, ni la grimpe.

Repères du jouet (Tuning_CURRENT) : saut 0,36 m, double saut ≈ 0,65 m, course 0,55 m/s, grappin 1,15 m. Couloir de jeu Y = 2,15, chaussée Z = −2,60.

Coupe du parcours : `docs/niveaux/chapitre2/coupe-chapitre2.svg` (et `.png`).

## Histoire (vision de Rafael, 29/12)
> **Lore validé le 01/01/2027 : voir `docs/LORE-PROPOSITION.md`.** Le carton qui tombe dans les égouts est **celui de Hulo**, le hibou-veilleuse enfermé dans un carton « à jeter ». Le Rat King le garde dans son repaire, car il le croit « mouchard ». Le texte ci-dessous est l'ancienne version.
Les jouets apprennent que les cartons ne partent **pas aux dons mais à la déchetterie**. Ils poursuivent le **camion poubelle** qui emporte les cartons. Pendant toute la rue, il lâche des déchets sur la route, que les jouets doivent esquiver. Au bout d'un moment, un **carton plein de jouets déjà jetés** tombe du camion et glisse dans une bouche d'égout : les jouets plongent derrière lui.
Proposition pour la suite : dans les égouts, le carton est emporté par le courant jusqu'au repaire du **roi des égouts**, qui le garde. Une fois le boss vaincu, les jouets du carton sont libérés et rejoignent le podium.

## Enchaînement dans le jeu
- **Partie normale** : chambre → … → jardin → écran « CHAPITRE 2 » → rue → égouts → boss → podium. Le podium du jardin passe à la fin du chapitre 2.
- **Lobby** : nouveau mode « CHAPITRE 2 » (solo ou coop) qui commence directement dans la rue.
- **Scène Unity à part** : `Proto25D_Chapitre2.unity`, chargée en additif après le jardin. Les scènes Jeu, Niveau et Lumières ne changent pas.

## 1. La rue : poursuite du camion poubelle, en mode OUT! (X 75,5 → 99,5, 60 s)
- **Caméra qui avance toute seule** à vitesse fixe (0,48 m/s depuis le 30/12, le jouet court à 0,6 m/s : peu de marge, il ne faut pas traîner). Les 24 m de la rue de Mathis durent ainsi environ 50 s. **Clés de la rue** : 3, posées devant le départ (X 80,6, 87,2 et 94,0). En départ direct au chapitre 2, les clés de la maison, toutes derrière le départ, sont retirées du jeu et du bilan.
- **Règle OUT!** : un jouet qui sort du cadre (à gauche, en retard, ou tombé) est OUT!. En solo, c'est le game over. En coop, il reste OUT! jusqu'à la fin de la rue et revient dans les égouts ; game over si les deux sont OUT!. On réutilise la détection hors cadre du mode OUT! existant (`ToyPartyManager`).
- **Temps défini** : un chrono « TIENS BON » de 60 s en haut de l'écran. À zéro, le carton de jouets tombe : c'est la transition vers les égouts.
- **Le camion poubelle** roule devant, en haut à droite du cadre. Il lâche ses déchets par la trémie arrière, avec une ombre au sol qui avertit 0,8 s avant l'impact (idée de Mathis gardée).
- **Les déchets** : sacs poubelle qui éclatent (flaque glissante), canettes et bouteilles qui roulent (à sauter), cartons écrasés qui bloquent la voie (double saut), couvercle de poubelle en frisbee (glissade), plus les 18 objets de Mathis (valise, lampe, casseroles, livres…), qui partent à la déchetterie eux aussi.
- **Le décor sert à esquiver** : on garde un peu de hauteur pour avoir des échappatoires (bacs, banc, toit de l'abribus, capot de la voiture, glissade sous la voiture, lampadaires à grappin). Pas de clés dans la rue : on ne peut pas revenir en arrière.

| Moment | X | Ce qui tombe | Échappatoire |
|---|---|---|---|
| 0–8 s | 75,5–79 | Quelques sacs, pour apprendre | Muret du jardin |
| 8–18 s | 79–83 | Canettes qui roulent, valise | Bacs roulants en escalier |
| 18–28 s | 83–87 | Casseroles, couvercle en frisbee | Banc et toit de l'abribus, lampadaire à grappin |
| 28–38 s | 87–91 | Lampe, coussin, sacs qui éclatent | Capot de la voiture, glissade dessous |
| 38–46 s | 91–94 | Respiration, plots de chantier | Poteau et câble à grappin |
| 46–56 s | 94–97,5 | Rafale : cartons, plante qui roule, chaussure | Bac de l'arbre |
| 56–60 s | 97,5–99,5 | Le camion freine : **le carton de jouets tombe**, rebondit et glisse dans la bouche d'égout ouverte | Les jouets sautent dedans (cinématique courte) |

**Le camion poubelle** : modélisé et animé par **Rafael** (roulage, jet de déchets). En attendant, le camion de Mathis tient sa place dans Unity ; le script du camion ne dépend que de deux repères (trémie arrière, sol) pour qu'on puisse échanger les modèles.

## 2. Les égouts : 4 salles à clés + le repaire (X 99,5 → 180, quai à Z −7,50)
**Version 2 du 29/12 (soir)** : égouts entièrement refaits d'après le brief de Rafael (« développer l'environnement, pas juste le décorer »). Script `blender/niveaux/build_egouts.py`, rejouable. On reprend le gameplay du chapitre 1 : caméra qui suit, cœurs, fil de remontage en coop, 3 clés par salle (12 en tout, + 250 points chacune), points de reprise entre les salles.

**Principes**
- Les plateformes viennent de l'architecture : quais, gros tuyaux, passerelles, pompes, armoires, conteneurs, piles de pneus, dalles effondrées. Pas de bloc flottant au hasard.
- Chaque salle a une **route principale** et une **route optionnelle** (plus haute ou plus risquée) qui mène aux clés, plus une cachette.
- Le rouge veut dire « ça s'utilise » : échelles, garde-corps, vannes, anneaux de grappin.
- **Territoire du rat motard** : câbles rongés, griffures, nids de chiffons et restes de repas, graffitis sans texte (emblème de roue ailée), barricades de ferraille. Ces signes se multiplient jusqu'au repaire.
- Lumières : lampes de chantier orange (certaines clignotent, nom en `_Clignote`) contre néons cyan et eau bleu-vert ; puits de lumière par les grilles de la rue.
- Matériaux : béton vieux ou mouillé, panneaux de béton, pierre bleue, briques sales, carrelage, rouille, métal peint jaune et vert, acier, caoutchouc, plastique, bois de palette, mousse et algues, eau croupie, huile.

| Salle | X | Architecture | Parcours et mécanismes | Clés |
|---|---|---|---|---|
| **Z1 Le collecteur** | 99,5–117,5 | Grand tunnel voûté en béton, nervures, canal central, bouche de drainage géante avec cascade | Route haute sur le **gros tuyau** (échelle rouge) ; route basse sur les **radeaux** (valise, tapis) et une dalle tombée ; plateforme de maintenance ; traversée du canal par **grappin** sous une poutre, fût et palette flottants ; corniches et **alcôve cachée** derrière une grille cassée ; passage bas sous un tuyau | bout du tuyau, au-dessus du canal, alcôve |
| **Z2 La station de pompage** | 117,5–134 | Salle industrielle : pompes vertes, armoires électriques, poutres en I, tuyaux, bande de danger | **Passerelle A** suspendue avec la **vanne** qui coupe les **2 jets de vapeur** du sol ; fosse noyée à fûts flottants ou **grappin** ; **passerelle B** et armoire ; pompe couchée, plateforme des vannes ; escalier métallique et conduit d'aération | entre les jets, sur l'armoire, plateforme des vannes |
| **Z3 La décharge** | 134–150 | Vieux tunnel de briques et carrelage, voûte effondrée (puits de lumière, racines) | Conteneur qui déborde, pile de pneus, palettes ; **eau croupie** à pneus et fûts flottants, câble pendant à **grappin** ; tas d'ordures ; **dalle effondrée** (dessus, ou ramper dessous) ; passage étroit et son toit (guet des rats) ; **barricade des rats** à franchir | sur les pneus, sous la dalle, guet des rats |
| **Z4 La grande citerne** | 150–164 | Salle ronde haute de 4,4 m, galeries de pierre, **turbine géante** griffée, puits de lumière, tuyaux qui traversent | La **vanne d'entrée lance la crue** (l'eau monte de 3,1 m en 30 s) : corniche, plateformes suspendues, galerie, **grappin** sous la coupole, corniche haute, échelle, galerie haute | à prendre avant la crue, sous la coupole, galerie haute |
| **Z5 Le repaire** (refait le 30/12) | 164–180 | Planque du **Rat King** : **trône-moto** (chopper framboise à la taille du rat, V-twin chromé, guidon ape-hanger, haut dossier clouté et couronne) sur une estrade de fûts, pneus et capsules dorées, bannières, fûts de feu, néons, pont roulant, flaques d'huile | **Rempart** de 6 blocs pleins pour descendre (conteneurs, caisses, pneus). **Arène** (169 → 177,35) : 3 m de sol dégagé au centre pour les charges ; de chaque côté, pneus (0,34) → caisses (0,66) → **passerelle suspendue** (0,98) sous laquelle le rat passe, pour lui retomber sur la tête ; **2 crochets du pont roulant** (1,75) pour traverser au-dessus de lui. Carton-cage des jouets (X 178,3) et échelle vers l'aube après l'arène | — |

Images : `chapitre2/egouts-v2-vue-ensemble.png`, `chapitre2/egouts-v2-salles.png` (rendus Blender), `chapitre2/unity-egouts-v2-*.png` (en jeu).

## 2 bis. Les 3 zones des égouts (31/12/2026, à valider)
Demande de Rafael : 3 zones, chacune avec son boss. Les salles existantes servent de traversée, les arènes sont insérées entre elles (Z3, Z4 et Z5 sont **décalées** à la construction : leur code garde les anciens X).

| Zone | X | Contenu | Ennemis |
|---|---|---|---|
| **1 · RAZOR** | 99,5 → 144 | collecteur, station de pompage, puis **L'atelier de Razor** (arène, 134 → 144) : lames de scie au mur, touret à meuler, établis pleins | Razor + rats de base (un coup sur la tête) |
| **2 · BRUISER** | 144 → 186 | décharge (144 → 160) et grande citerne (160 → 174), puis **le ring de Bruiser** (arène, 174 → 186) : descente depuis la galerie, ring de pneus et de cordes, gradins de rats spectateurs, projecteurs | Bruiser + rats de base |
| **3 · RAT KING** | 186 → 232 | **le territoire** (186 → 216, la plus longue) : barricades, garde de Razor, échafaudages, garde de Bruiser sur une passerelle au-dessus d'un canal toxique, montée jusqu'à la galerie ; puis **le repaire** (216 → 232) | Rat King (10 PV, petit délai entre deux coups) + Razor et Bruiser affaiblis + soldats (un coup sur la tête) |

- **Gabarit des arènes** de sous-boss, le même que le repaire :
  - 3,2 m de sol dégagé au centre pour les charges ;
  - de chaque côté, pneus (0,34) → établi ou caisses (0,62–0,66) → passerelle suspendue (0,95–0,98), d'où l'on retombe sur la tête du boss ;
  - 2 crochets de grappin au-dessus du centre.
- **PV prévus** : Razor et Bruiser un peu moins que Ginger et Aspiro ; leurs versions du territoire encore moins (`force` 0,6 dans les marqueurs) ; Rat King 10 PV.
- **La moto-trône du décor est retirée** : Rafael refait l'apparition du Rat King sur sa moto. L'estrade et le projecteur rose sont gardés.
- **Marqueurs pour Unity** (calque `50_MECANISMES`) :
  - `EG_MECA_Arene_Razor` / `_Bruiser` (entrée et sortie de l'arène) et `EG_MECA_SousBoss_*` ;
  - `EG_MECA_Garde_Razor` / `_Bruiser` (versions affaiblies du territoire, mini-arène) ;
  - `EG_MECA_Pnj_Rat_*` : 9 rats de base, posés tout seuls sur les grands sols des zones 1 et 2, avec une ronde ;
  - `EG_MECA_Pnj_Soldat_*` : 8 soldats dans le territoire ;
  - `EG_MECA_Passage_*` : noms des nouvelles salles.
- **Clés** : 3 de plus dans le territoire (sous le crochet de la garde de Razor, sur les échafaudages, au-dessus de la passerelle). Pas de clé dans les arènes.
- **À reprendre dans Unity** : les X codés en dur (arène et atterrissage du Rat King, `ToyBossArene`, survol de la map `ToyIntroPartie`, `ToyChapitre2.xSortie`, noms et limites des pièces dans `ToyHud`), puis réexporter la map.
- Rendus : `chapitre2/egouts-3zones-*.png`.

### Intégration Unity (01/01/2027)
Le menu « 10. Chapitre 2 » lit les marqueurs `EG_MECA_SousBoss_*`, `Arene_*`, `Garde_*`, `Pnj_*` et `Carton_Jouets`. Il pose RAZOR et BRUISER (5 PV), leurs versions affaiblies (3 PV), les 17 rats à un coup, le Rat King (10 PV, arrivée à moto), ainsi que le carton et le hibou à sauver. Les X écrits en dur (pièces, survol, trottoir, arène du repaire) suivent le décalage de +52.

## 3. Le boss
**Règle de collision (30/12)** : tout ce qui est posé sur le couloir de jeu est plein, à la taille du visuel ; le reste est rangé contre le mur du fond. `build_egouts.py` vérifie cette règle à chaque construction et liste dans la console le décor du couloir qui n'a pas de collision (« [egouts][audit] »).

Rafael le dessine. Il suivra les règles des autres boss pour que le joueur s'y retrouve (coups par le dessus ou dans le dos, soin toutes les 45 s, arène fermée, cinématique de K.O., musique propre), sauf avis contraire.

## 4. Fin
Après le K.O., le carton s'ouvre et les jouets prisonniers sont libérés. Une échelle mène à une grille de la rue, au lever du soleil : **podium** (jouets qui dansent, boss vaincu sur une marche libre, jouets libérés autour), score, bilan des clés des deux chapitres.

## 5. Plan de travail
1. **Blender** (copie de travail, puis `niveau_route_v1.blend`) : sacs poubelle et canettes, carton de jouets, blocs `GP_` de la rue (échappatoires), blockout des 3 niveaux d'égouts et de l'arène (collection `EG_EGOUTS`, script rejouable `blender/niveaux/build_egouts.py`), puis habillage.
2. **Export** vers Unity (`export_unity_proto25d.py`, nouvelles entrées `RT_Route` et `EG_Egouts`).
3. **Unity** : scène `Proto25D_Chapitre2.unity`, caméra qui défile et règle OUT! de la rue, chrono de 60 s, camion poubelle et ses lâchers de déchets (programme de la table ci-dessus), chute du carton, courant et crue, enchaînement depuis le jardin, mode « CHAPITRE 2 » du lobby.
4. **Boss** : d'après le design de Rafael.
5. Podium déplacé, tests en Play, captures.

À prévenir : **Mathis** (son `.blend` est retouché : les blocs de gameplay changent, le décor est gardé) et **Adam** (lumières de la nouvelle scène).
