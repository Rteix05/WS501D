# Cinématiques du chapitre 2 — storyboard (02/01/2027)

Les 9 vidéos Blender : les 5 du lore (scènes n° 4, 5, 6, 6 bis et 10 de `docs/LORE-PROPOSITION.md`), le saut dans les égouts (5b) et les 3 mises à terre des boss.

- **Fichier Blender** : `blender/cinematiques/lore_cinematiques.blend`, reconstruit par `blender/cinematiques/build_cinematiques_lore.py`. Le fichier est entièrement généré : ne pas le retoucher à la main, modifier le script.
- **Réglages** : 24 i/s, 1920 × 1080, Eevee, rendu « Standard » (couleurs bonbon).
- **Décors** : ce sont **ceux du jeu**. La rue vient de `build_route.py` (Mathis), le repaire de `build_egouts.py`, la cuisine de `derniereversionrafael.blend` (lue, jamais modifiée). La rue est gardée en cache dans `blender/cinematiques/decors/rue.blend`, refait tout seul quand `build_route.py` change.
- **Organisation** : une scène Blender par cinématique.
- **Aperçus** dans ce dossier :
  - 3 images-clés par cinématique, en 1280 × 720 : `cineXX_a/b/c.png` ;
  - un animatic en 640 × 360 : `cineXX_animatic.mp4`.
- **Sons** : noms de `ToyAudio` / `ToyAudioRat`. Un nom marqué *(nouveau)* n'existe pas encore : à ajouter dans `Proto25D/Resources/Audio/` (voir `docs/SONS.md`).
- **Textes à l'écran** : ils ne sont **pas dans les vidéos**. Unity les affiche par-dessus, avec le style du jeu, pour pouvoir les corriger sans refaire le rendu. Textes et minutage en secondes : `docs/cinematiques/textes.json` (validés par Rafael le 02/01/2027, tenu à la main, avec le nom du personnage dans `qui`). **Ce fichier fait foi** : les colonnes « Texte » des sections 4, 5, 6, 6 bis et 10 ci-dessous sont les anciens textes courts. Pour un repérage avec texte provisoire, ajouter `textes` à la commande de construction.

| Scène Blender | Durée | Images | Où dans le jeu |
|---|---|---|---|
| `CINE_04_Camion` | 10 s | 1–240 | fin du chapitre 1 (jardin) |
| `CINE_05_Grappins` | 8 s | 1–192 | fin de la rue, avant les égouts |
| `CINE_06_RatKing` | 10 s | 1–240 | entrée des égouts / chargement du chapitre 2 |
| `CINE_06B_Flashback` | 10 s | 1–240 | juste après la 6 : le souvenir du Rat King |
| `CINE_10_Epilogue` | 10 s | 1–240 | après le K.O. du Rat King, avant le podium |
| `CINE_05B1_Saut` + `CINE_05B2_Chute` | 3,5 + 4 s | 1–84 + 1–96 | juste après la 5 : les jouets sautent dans la bouche d'égout (`cine05b_saut.blend`) |
| `CINE_KO_Razor` | 6 s | 1–144 | RAZOR vaincu, dans son atelier (`cine_ko_razor.blend`) |
| `CINE_KO_Bruiser` | 7 s | 1–168 | BRUISER vaincu, sur son ring (`cine_ko_bruiser.blend`) |
| `CINE_KO_RatKing` | 7 s | 1–168 | Rat King vaincu, juste avant la 10 (`cine_ko_ratking.blend`) |

**Ciel (02/01/2027)** : les scènes 4, 5 et 5b ont le ciel de nuit du jeu (couleurs de `RT_Ciel`, étoiles, lune froide). Le jour se lève dans la 10.

## Dialogues façon Pokémon (à faire côté Unity)

- Données : `docs/cinematiques/textes.json` : `cinematique` (nom de la vidéo), `qui`, `texte`, `debut_s`, `fin_s`. Pour la 05b, les temps sont comptés sur la vidéo entière.
- Demande de Rafael : boîte de dialogue avec le nom du personnage, lettres qui défilent, un bouton pour accélérer, un bouton pour passer la cinématique.

## Instants des impacts, pour caler les sons (en secondes)

| Vidéo | Impacts |
|---|---|
| cine04 | freinage 2,71 · carton dans la benne 4,63 · éclats des yeux 6,21 et 6,96 |
| cine05 | chute du carton 2,29 · accroche des grappins 5,04 · tractions 5,13 / 5,63 / 6,13 · plaque qui claque 7,63 |
| cine05b | sauts 2,17 / 2,38 / 2,58 (un par jouet) · atterrissages 5,71 / 5,92 / 6,13 |
| cine06 | yeux de Hulo 3,46 · sursaut du roi 4,54 · coup de batte 6,33 |
| cine06b | hululements 3,46 et 4,21 · arrivée de Ginger 8,71 |
| cine_ko_razor | coup raté 1,21 · glissade 2,12 · saut sur la tête 3,12 · chute 4,29 · clé au sol 4,92 |
| cine_ko_bruiser | coup raté 1,25 · glissade 2,29 · saut sur la tête 3,29 · chute 5,12 |
| cine_ko_ratking | coup raté 1,17 · glissade 2,12 · saut sur la tête 3,12 · couronne au sol 4,12 · chute 4,62 · Hulo sur l'estrade 6,58 |
| cine10 | hululements 0,96 et 4,13 · flash 7,71 |

## Mises à terre des boss (`build_cine_ko.py`)

Même récit que la règle du combat : il frappe et rate (Cosmo esquive) → DuckBot lui glisse dans le dos → Banane lui saute sur la tête, au ralenti → chute, poussière, rebond → boss sonné, jouets debout. Planches : `docs/cinematiques/planches/`.

- **RAZOR** : sa clé à molette lui échappe et retombe à côté de lui.
- **BRUISER** : il vacille plus longtemps, le sol tremble, les jouets décollent.
- **Rat King** : sa couronne (ajoutée, le modèle n'en a pas) roule ; Hulo saute du carton sur l'estrade. La dernière image est celle de l'ouverture de la 10. Il porte la couronne dans la 6, et elle est au sol dans la 10.
- RAZOR et BRUISER n'ont pas de clip de K.O. : la pose au sol est écrite dans le script, les `.glb` ne sont pas modifiés.

---

## 4 — Le camion (`CINE_04_Camion`, 10 s)

Petit matin, dans la vraie rue du jeu (vers X 84). Aube orangée et rose, fenêtres encore allumées. Le camion est mis à l'échelle de la rue (2,6 m de haut).

| Plan | Images (durée) | Caméra | Ce qu'on voit / animations | Sons | Texte |
|---|---|---|---|---|---|
| A | 1–74 (3,1 s) | Large, au ras de la chaussée, devant le passage piéton, focale 20 → 24 mm. Panoramique qui suit le camion. Petite secousse au freinage (image 66). | Le camion poubelle arrive et freine devant les maisons. Clip `Rolling` en boucle qui ralentit, puis roues arrêtées. Le nez plonge au freinage. | `musique_nappe` (calme), moteur *(nouveau : `camion_moteur`)*, freins *(nouveau : `camion_frein`)* | — |
| B | 75–123 (2 s) | Trois-quarts arrière, 26 mm. Le cadre suit le carton. Secousse à l'impact (image 112). | Le carton « JOUETS » passe par-dessus la haie en tournoyant et tombe dans la benne. Hulo joue `PANIC` pendant le vol. Nuage de poussière à l'arrivée. | `whoosh` (vol), `hulo_panique`, `boum` (image 112) | — |
| C | 124–185 (2,6 s) | Gros plan dans la benne, 50 → 58 mm, caméra à l'épaule. | Hulo pleure dans le carton (`CRYING_IN_BOX`). Ses yeux clignotent, avec deux éclats (images 150 et 168). | `hulo_panique` (faible), `musique_panique` qui monte | **LE CAMION ! HULO EST DEDANS !** (130–184) |
| D | 186–240 (2,3 s) | Derrière les jouets, au ras du couvercle du bac jaune, 25 → 29 mm. | Cosmo, DuckBot et Banane surgissent de la haie et sautent sur le bac jaune (`Jump` → `Landing` → `PanickedLookBack`). Le camion repart (`Rolling`) et s'éloigne. | `saut` ×3, moteur qui s'éloigne, `alerte` | — |

---

## 5 — Les grappins (`CINE_05_Grappins`, 8 s)

Bout de la rue, même aube, à l'endroit exact de la bouche d'égout du niveau (X 98,3). Elle est un peu élargie pour que le carton y passe.

| Plan | Images (durée) | Caméra | Ce qu'on voit / animations | Sons | Texte |
|---|---|---|---|---|---|
| A | 1–59 (2,5 s) | Au ras de la route, 20 → 24 mm. Le cadre glisse du camion vers le carton qui arrive. Secousse à la chute (image 56). | Le camion passe et ouvre sa porte arrière (`ThrowGarbage`) : les déchets et **le carton de Hulo** s'envolent. Le carton fait un tour complet et rebondit près de la plaque. | `musique_poursuite` (fin), `whoosh`, `boum` (image 56), `hulo_panique` | — |
| B | 60–103 (1,8 s) | Plan moyen côté trottoir, 26 → 30 mm. | La plaque tremble, saute et glisse sur le côté. Des paires d'yeux roses brillent dans le noir du trou (images 86–97), puis 3 rats surgissent (`Jump`). | `tremble`, `tac` (plaque), `rat_couine` | — |
| C | 104–159 (2,3 s) | Plan serré, 24 mm, à l'épaule, cadre penché. Secousses à l'accroche (image 122) et à chaque traction (124, 136, 148). | Les rats lancent leurs grappins (`Grapple`) : 3 crochets `GenericBikerRat_GrappleHook` et des cordes roses. Ils tirent en 3 à-coups (`LosingBalance`). Hulo panique (`PANIC`), les yeux à fond. | `grappin_tir` ×3, `grappin_accroche` (122), `hulo_panique` en boucle, `rat_couine` | **HULO !** (126–158) |
| D | 160–192 (1,3 s) | Plongée à la verticale sur la bouche d'égout, 28 mm. Grosse secousse au claquement (image 184). | Le carton bascule et disparaît dans le trou, les rats replongent (`Falling`). La plaque revient et claque, avec des étincelles. | `whoosh` (chute), `boum` + `ko_impact` (184), puis silence | — |

---

## 6 — Le Rat King reconnaît Hulo (`CINE_06_RatKing`, 10 s)

**Le vrai repaire du jeu** (salle Z5 « LE REPAIRE ») : la géométrie vient de `blender/niveaux/build_egouts.py`, exécuté par le script de la cinématique dans un fichier vide. Si le repaire du jeu change, relancer la construction suffit. On y retrouve l'estrade de fûts, les piles de pneus, les fûts de feu, les bannières du gang, le pont roulant et les passerelles.

Ajouts propres à la cinématique :
- devant l'estrade : un canal d'eau verte entre deux quais, puis un mur de briques pour les contrechamps ;
- des bouches d'égout grillagées d'où l'eau tombe, et un gros tuyau rouillé au plafond ;
- des néons turquoise et magenta (l'un grésille) ;
- la veilleuse en forme de hibou, suspendue au-dessus de l'estrade ;
- deux affiches « LE MOUCHARD / RECHERCHÉ » avec le portrait de Hulo.

| Plan | Images (durée) | Caméra | Ce qu'on voit / animations | Sons | Texte |
|---|---|---|---|---|---|
| A | 1–63 (2,6 s) | Travelling sur le quai : la caméra suit le carton, puis monte jusqu'au Rat King pour le présenter, 24 → 33 mm. | Deux rats poussent le carton le long du quai, jusqu'au pied de l'estrade (`NormalRun`, puis `Idle`). Le plan finit sur le Rat King, debout sur l'estrade entre ses affiches (`Idle`). | `musique_boss_rat` (intro basse), grésillement du néon *(nouveau : `neon_gresille`)*, raclement du carton *(nouveau)* | — |
| B | 64–111 (2 s) | Gros plan sur le hibou vu de l'estrade, le canal derrière lui, 32 mm, légère plongée, à l'épaule. | Hulo (`CRYING_IN_BOX`) lève les yeux : ils s'allument d'un coup (image 84). | `hulo_panique` (pleurs), silence de la musique | — |
| C | 112–169 (2,4 s) | Contre-plongée sur le roi, 28 → 34 mm. Secousse au sursaut (112), grosse secousse au coup de batte (153). | Il sursaute en reconnaissant Hulo (`Hit`), puis frappe l'estrade (`BatSmash`) : étincelles. Les rats sursautent (`LosingBalance`, puis `PanickedLookBack`). | `rat_batte` + `boum` (153), `tremble` | — |
| D | 170–240 (2,9 s) | Derrière le roi, qui occupe la gauche du cadre ; plongée sur le carton, 31 → 33 mm. | Le carton au pied de l'estrade, devant le canal, Hulo terrifié, les rats qui reculent. Le roi reprend son `Idle`. | `rat_rire` (grave, lent), reprise de `musique_boss_rat` | **LE MOUCHARD...** (178–236) |

---

## 6 bis — Flashback : pourquoi « le mouchard » (`CINE_06B_Flashback`, 10 s)

Souvenir du Rat King, dans la vraie cuisine du jeu, la nuit. Flash blanc à l'entrée et à la sortie. La scène explique la rancune des rats : pour eux, Hulo **dénonçait** les rats à Ginger. L'épilogue (10) retourne cette idée : il prévenait tout le monde.

| Plan | Images (durée) | Caméra | Ce qu'on voit / animations | Sons | Texte |
|---|---|---|---|---|---|
| A | 1–67 (2,8 s) | Au ras du damier, 24 → 30 mm. | Trois rats traversent la cuisine (`NormalRun`) jusqu'à un morceau de fromage et ses miettes. Hulo est posé sur le plan de travail, yeux éteints. | `musique_nappe` (feutrée), `rat_couine` (doux) | **AUTREFOIS, DANS LA MAISON...** (10–62) |
| B | 68–117 (2,1 s) | Plan serré sur Hulo, 34 mm, lente poussée. | Il tourne la tête vers les rats, ses yeux s'allument (image 76), il hulule deux fois (84 et 102) : ondes dorées. | `hulo_hulule` ×2 | — |
| C | 118–145 (1,2 s) | Contre-plongée sur Ginger, 32 mm, cadre penché. | Ginger dresse la tête (`LookAround`), puis se tapit (`Sneak`). | silence, puis `alerte` | — |
| D | 146–199 (2,3 s) | Face à la course, au ras du sol, 29 mm, caméra à l'épaule. | Les rats fuient vers leur trou (`NormalRun`), Ginger derrière eux (`Sprint`). | `musique_poursuite`, `rat_couine` ×3 | **IL PRÉVENAIT GINGER !** (150–198) |
| E | 200–240 (1,7 s) | Plan moyen sur le trou de souris, 28 mm. Secousse à l'arrivée de Ginger (210). | Le dernier rat plonge dans le trou, Ginger bondit (`PounceAttack`) et griffe le meuble (`ScratchAttack`). Flash blanc. | `boum` (210), `transition` | — |

---

## 10 — Épilogue (`CINE_10_Epilogue`, 10 s)

Même repaire, néons adoucis et lumière rose d'aube venue d'en haut. Puis un tunnel à grille qui donne sur la rue, et enfin le podium dans la vraie rue, à la sortie des égouts.

| Plan | Images (durée) | Caméra | Ce qu'on voit / animations | Sons | Texte |
|---|---|---|---|---|---|
| A | 1–71 (3 s) | Au ras du sol derrière le roi K.O., 27 → 32 mm. Petite secousse au hululement (image 24). | Le Rat King est à terre (dernière image de `KO`). Hulo, debout sur l'estrade (`IDLE`), hulule en s'étirant (image 24) : yeux à fond et ondes dorées. Le carton est ouvert à côté (fin de `EXIT_BOX`). | `hulo_hulule` (24), `musique_nappe` | — |
| B | 72–139 (2,8 s) | Profil du roi, 28 mm. Le cadre monte avec lui. | Il se relève (fondu `KO` → `Idle` de 24 images, 80–104) et lève la tête vers Hulo, qui hulule une deuxième fois (image 100). Il comprend. | `hulo_hulule` (100), `rat_couine` (doux) | **IL PRÉVENAIT AUSSI LES RATS...** (106–138) |
| C | 140–189 (2,1 s) | Derrière un rat, en légère contre-plongée vers la grille, 26 → 30 mm. Lent travelling avant. | Un rat debout sur une caisse (`Idle` ralenti) regarde par la grille les maisons de la rue, dans l'aube. | ambiance de rue lointaine *(nouveau : `rue_aube`)*, `hulo_hulule` très lointain | — |
| D | 190–240 (2,1 s) | Flash blanc (186–200), puis podium resserré autour des jouets : léger recul et montée, 32 mm. Fondu au blanc final (228–240). | Hulo sur la 1ʳᵉ marche, qui sautille (`IDLE`). Cosmo danse sur la 2ᵉ (`Gangnam`), DuckBot sur la 3ᵉ (`SixSeven`), Banane saute et tourne au pied (`Jump`). Pluie de confettis. Le jeu enchaîne sur le **podium existant**. | `transition` (flash), `hulo_joie`, `victoire` | **HULO EST SAUVÉ !** (202–238) |

> Le texte final discret du lore, « …mais les rats n'ont pas dit leur dernier mot. », reste affiché par le jeu sur le podium, pas dans la vidéo.

---

## Reste à faire

1. **Valider en équipe** les cadrages et les durées à partir des animatics. Les textes sont à relire, surtout « IL PRÉVENAIT AUSSI LES RATS... ».
2. **Rendu final** en 1920 × 1080, 24 i/s, sans son ni texte : `bash blender/cinematiques/rendre_tout.sh <dossier> [cine04 ...]`. Le script reprend où il s'est arrêté. Compter environ 1 h pour les 9 vidéos (3,2 s par image dans la rue, 1,1 s dans les égouts). Ne pas lancer deux rendus à la fois ni un build Unity pendant ce temps.
3. **Sons à créer** : camion (moteur, freins), néon qui grésille, raclement du carton, ambiance de rue à l'aube. Tout le reste existe déjà.
4. **Intégration Unity** : brancher la 05b et les 3 K.O., et faire la boîte de dialogue (voir plus haut).
5. **Améliorations possibles** :
   - les rats sont petits à l'écran dans les plans larges de la 5 ;
   - Rafael refait l'apparition du Rat King sur sa moto : le roi est donc debout sur l'estrade nue, à revoir quand la moto sera prête ;
   - le camion garde sa benne verte d'origine, seulement éclaircie ;
   - dans le flashback, Hulo est posé dans la cuisine, alors que le lore le place sur l'étagère de la chambre : on comprend ainsi qu'il voit les rats. À valider ;
   - le trou de souris du flashback est un ajout, il n'existe pas dans la cuisine du jeu (le lore prévoit un trou muré, à poser par Rahman) ;
   - Hulo a un seul clip de hululement (`IDLE` étiré par le script) ;
   - aucun personnage humain : le carton est jeté « hors champ », par-dessus la haie.
