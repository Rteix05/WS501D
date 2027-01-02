# OUT! — Lore du jeu (01/01/2027, **validé par Rafael**)

> Point de départ : l'histoire de Rafael (chapitre 1 dans la maison, clés pour réparer le hibou, camion poubelle, égouts, Rat King qui garde le hibou en otage). Tout ce qui existe déjà est gardé : persos, boss, niveaux, camion, podium.
> Le thème central reste **LA PANIQUE**.
> Repère dans les tableaux : ✅ = faisable avec ce qui existe déjà · 🟡 = petit développement (quelques heures) · 🔴 = vrai développement, à valider avant.
> Les scènes d'explication passent par de **courtes vidéos Blender** (10 à 20 s). En jeu, on garde des moments de quelques secondes, sans dialogue (sous-titres d'une ligne au plus).

---

## 0. Ce que le jeu fait déjà (point de départ vérifié dans le projet)

| Système | Où | Utilisable pour l'histoire |
|---|---|---|
| Saut, double saut, glissade, grappin (B2), boost (B3), grimpe | `Proto25DPlayer`, `ToyClimbZone` | fuites désespérées, grappin « à la dernière seconde » |
| Chrono « avant l'aube » + messages de panique toutes les 15 s (vignette, aberration) | `ToyHud.Remaining`, `ToyPanique` | la pression du temps est déjà là : il suffit de lui donner un sens |
| Cœurs, fil de remontage qui ramène, game over | `ToyPartyManager` | être rattrapé = panique |
| Clés à ramasser par pièce (+250 chacune) | `ToyKey` | **le cœur du nouveau lore** (voir § 1) |
| Ginger (saut sur la tête, glissade dans le dos, répit « À BOUT DE SOUFFLE », soin toutes les 45 s) | `ToyBoss` | pauses qui font contraste |
| Aspiro (bouton jaune, mêmes règles) | `ToyAspirateurBoss` | menace mécanique, inarrêtable |
| Arènes verrouillées (barrière rayée), K.O. en cinématique, musique par boss, silence pendant le K.O. | `ToyBossArene` | « on est pris au piège » |
| Cinématique d'accroche (yeux rouges, « COURS ! ») et transitions entre pièces | `ToyCinematiqueIntro`, `ToyRoomTransition` | déjà le bon ton d'horreur-comédie |
| Coussins instables, lampes qui se balancent, portes à levier, lanceurs, guêpe en patrouille | `ToyUnstable`, `ToySwingLamp`, `ToyLever`, `ToyLauncher`, `ToyHazard` | dangers soudains |
| Rue en mode OUT! (la caméra défile, sortir du cadre = éliminé), camion qui jette des déchets | `ToyChapitre2`, `ToyCamionPoubelle` | la poursuite |
| Égouts : eau toxique, radeaux, crue qui monte, jets de vapeur coupés par une vanne, lumières qui grésillent | `ToyCrue`, `ToyRadeau`, `ToyLumiereVivante` | panique d'un territoire inconnu |
| RAZOR, BRUISER, gardes affaiblis, 16 rats à un coup (« ! » puis poursuite), Rat King à moto, carton + hibou | `ToyRatBoss`, `ToyRatSoldat`, `ToyCartonJouets` | le gang |
| Clips de panique des modèles de Rafael : `PanickedLookBack`, `LosingBalance` (rats) ; `CRYING_IN_BOX`, `PANIC`, `EXIT_BOX` (hibou) | `Boss/*` | la panique se joue aussi dans les corps |
| Emotes, podium de victoire, bilan des clés | `ToyScreensPodium`, `ToyEcransDefaite` | fin émotionnelle |

---

## 1. Synopsis amélioré

**C'est le soir du grand tri.** Les parents vident la chambre des enfants. Pendant la nuit, **Hulo**, le hibou-veilleuse mécanique (le MechaOwl de Rafael), disparaît de son étagère. Sur le tapis, il ne reste que les **morceaux de sa clé de remontage**, et une traînée d'autres clés qui file vers la porte. Hulo veillait sur les jouets : ses yeux s'allument et il hulule quand un danger approche. Il était cassé depuis des semaines, et un parent l'a enfermé dans un **carton « À JETER »** (le carton animé de Rafael, d'où il pleure : `CRYING_IN_BOX`). Puis il l'a porté à travers la maison jusqu'à la porte. Le carton est mal fermé. **Les clés qui en tombent en chemin sont le fil d'Ariane du chapitre 1.**

Cosmo, DuckBot et Agent Banane suivent la traînée à travers une maison qui, la nuit, appartient à **Ginger** et à **Aspiro**. Au jardin, ils découvrent la vérité : le carton de Hulo a été chargé dans le **camion poubelle**, qui passe **à l'aube**. Voilà le sens du chrono depuis le début. Ils le poursuivent dans la rue. Au bout de la rue, le carton de Hulo tombe du camion. Des **crochets de rats** sortent d'une bouche d'égout et le happent. Les jouets plongent derrière lui.

Sous la ville vit le gang du **Rat King**, chassé de la maison il y a longtemps. Le Rat King a reconnu Hulo : **c'est le hululement de ce hibou qui réveillait Ginger chaque fois que les rats sortaient la nuit.** Pour lui, Hulo est « le mouchard » qui a coûté leur maison aux rats. Il le garde en trophée et en appât : il veut que les jouets descendent, et qu'ils ressentent à leur tour ce que c'est d'être chassé.

Pour la première fois, les jouets **ne fuient plus**. Ils vont vers le danger. Ils battent RAZOR, puis BRUISER, puis le Rat King, et libèrent Hulo. Dans l'épilogue, Hulo hulule au-dessus du Rat King vaincu, et ce n'est pas une alarme. Le Rat King comprend alors que ce cri **prévenait aussi les rats**. Le vrai chasseur, c'était Ginger, qui avait appris à suivre le hululement.

> Pourquoi ce choix :
> - Hulo a une vraie raison d'être important pour les jouets (c'est leur gardien) et pour le Rat King (c'est, à ses yeux, la cause de son exil). Il n'a pas de pouvoir magique : c'est juste un hibou-veilleuse.
> - Les clés, qui n'étaient qu'un bonus, deviennent **l'histoire elle-même**.
> - Le chrono « avant l'aube » devient « avant que le camion passe ».

---

## 2. Chapitre 1 — La maison (détail)

**Ton :** une maison familière devenue hostile. Panique de proie, avec des pauses courtes et fragiles.

| Pièce | Objectif du joueur | Objectif narratif | Menace | Moment clé (court) | Faisable |
|---|---|---|---|---|---|
| **Chambre** (tuto) | apprendre les gestes | Hulo a disparu | aucune (calme trompeur) | étagère vide, veilleuse éteinte, morceaux de clé sur le tapis ; la première clé brille vers la porte | ✅ décor + 🟡 étagère vide et sous-titre |
| **Couloir** | suivre les clés | la traînée mène en bas | la nuit, les ombres | ombre de Ginger qui passe derrière la porte entrouverte, lumière qui grésille (« silence… ») | ✅ `ToyLumiereVivante` ; 🟡 ombre animée |
| **Couloir d'en bas** | descendre, passer les cartons | le carton de Hulo est passé par là | cartons instables | un coin du carton accroché à la rampe, avec une plume métallique de Hulo | ✅ décor |
| **Cuisine** | battre Ginger pour sortir | Ginger chasse tout ce qui bouge la nuit | **Ginger** | Ginger sort du pot de whey ; dans la cuisine, des **traces de griffes sur un trou de souris muré** (premier indice du passé des rats) | ✅ boss ; 🟡 trou muré (décor Rahman) |
| **Salon** | battre Aspiro | Aspiro nettoie tout, même les cachettes | **Aspiro** | sous le canapé, Aspiro aspire de vieilles **miettes de fromage et un minuscule drapeau de rat** (indice n° 2) | ✅ boss ; 🟡 props |
| **Jardin** | sortir par le portillon | révélation | guêpe, arroseur | par-dessus la haie, **le carton de Hulo est jeté dans le camion** ; ses yeux clignotent entre les rabats (vidéo Blender de 8 s ou plan en jeu) | 🟡 plan caméra en jeu, ou 🎬 vidéo |

**Climax du chapitre 1 :** le moment du jardin. Le chrono « avant l'aube » prend enfin son sens : l'aube, c'est le camion. Il faut une ligne de sous-titre (« LE CAMION ! HULO EST DEDANS ! ») et un gros plan sur le carton qui disparaît dans la benne.

**Pause et contraste :** chaque pièce commence calme (musique basse, aucune menace visible 5 à 10 s) avant que la menace apparaisse. C'est déjà le cas pour les boss endormis : il suffit de le garder partout.

---

## 3. Transition — La rue (le tournant)

**Ton :** urgence pure. C'est le seul moment où la caméra n'attend personne (mode OUT! existant).

1. **Écran de fin du chapitre 1** (existant) : on y ajoute une ligne, « HULO EST DANS LE CAMION ». 🟡
2. **Rue, 60 s** (existant) : le camion roule et jette des déchets.
   - Proposition 🟡 : un **rat guetteur** assis sur le toit du camion lance certains déchets (modèle `RatSoldat` + clip `PipeAttack`). Le joueur voit les rats **avant** les égouts : ils ne sortent pas de nulle part.
3. **Chute** (existant : un carton tombe du camion dans la bouche d'égout). C'est **le carton de Hulo**, le même modèle que celui du repaire. Nouvelle lecture 🟡 / 🎬 :
   - des **grappins de rats** (le GLB `GenericBikerRat_GrappleHook` de Rafael existe déjà) sortent de la bouche et tirent le carton de Hulo ;
   - on entend Hulo hululer de panique (clip `PANIC`) ;
   - les jouets plongent sans réfléchir.

Pour le joueur, c'est la même mécanique que maintenant. Mais la chute devient un **enlèvement**, et plus un hasard.

---

## 4. Chapitre 2 — Les égouts (détail)

**Ton :** territoire inconnu, les jouets ne contrôlent plus rien. Chaque salle révèle un morceau de la vie des rats.

| Salle (X) | Objectif joueur | Ce qu'on découvre (décor) | Menace | Panique | Faisable |
|---|---|---|---|---|---|
| **Collecteur** 99,5–117,5 | suivre le courant | des objets **de la maison** (bouchon, bout de papier peint de la chambre, chaussette) : les rats les ont emportés | rats de base | lumières qui grésillent, hululement lointain de Hulo | ✅ rats ; 🟡 props + son |
| **Station de pompage** 117,5–134 | couper la vapeur (vanne) | machines volées et bricolées : les rats savent se débrouiller | jets de vapeur | fenêtre de passage serrée | ✅ |
| **Atelier de RAZOR** 134–144 | battre RAZOR | établi couvert de **pièces de jouets démontés** et un plan de Hulo « à démonter » : l'enjeu devient concret | **RAZOR** | arène fermée, il fonce (`DirtyDash`) | ✅ boss ; 🟡 props |
| **Décharge** 144–160 | traverser | **une maison reconstruite en déchets** : la maison perdue des rats, avec un dessin de Ginger et d'Aspiro en monstres | rats de base | passages bas, déchets qui tombent | 🟡 décor (Rahman / Adam) |
| **Grande citerne** 160–174 | fuir la crue | graffitis : « ILS NOUS ONT CHASSÉS » avec une flèche vers le haut (la maison) | **la crue** (existante) | l'eau monte, radeaux : la vraie poursuite du chapitre 2 | ✅ crue ; 🟡 graffitis |
| **Ring de BRUISER** 174–186 | battre BRUISER | le gang se défoule ici, les spectateurs rats crient | **BRUISER** | foule (son), arène, coups lourds | ✅ boss ; 🟡 son de foule |
| **Territoire du Rat King** 186–216 | traverser sous la garde | affiches **« LE MOUCHARD »** avec le portrait de Hulo ; échafaudages ; canal toxique | soldats, RAZOR et BRUISER affaiblis | enchaînement sans pause ; les gardes reviennent | ✅ ; 🟡 affiches |
| **Repaire** 216–232 | battre le Rat King | trône, **la veilleuse de Hulo rallumée comme lampe du repaire** : il est déjà « au service » du roi | **Rat King** (10 PV) | arrivée à moto, arène fermée | ✅ |

**Présence de Hulo sans l'avoir à l'écran** 🟡 : à chaque salle, un **hululement** qui se rapproche, et parfois une lueur jaune au loin (ses yeux). Le joueur sait qu'il avance vers lui. C'est aussi un repère sonore de direction, utile en plateforme.

---

## 5. Hulo — passé et importance

- **Qui il est :** le hibou-veilleuse de la chambre, le plus vieux jouet, celui qui « veille ». Quand Ginger rôde, ses yeux s'allument et il hulule. Tous les jouets se cachent alors. C'est **leur alarme, leur gardien**.
- **Pourquoi il est cassé :** sa clé de remontage est usée. Chaque nuit, il perdait un peu de force et ses hululements faiblissaient. Les parents l'ont jugé fichu pendant le grand tri.
- **Pourquoi les clés :** ce sont les morceaux de sa clé et des clés de rechange, tombées du carton mal fermé pendant qu'on le portait vers la porte. Les ramasser, c'est **pouvoir le remonter** une fois qu'on l'aura retrouvé.
- **Ce qu'il sait :** rien de secret. Sa valeur est émotionnelle pour les jouets et symbolique pour le Rat King. On évite toute surenchère.
- **Fin :** plus on a de clés, plus Hulo est réparé. Par exemple, toutes les clés = ses yeux brillent fort et il fait un hululement complet sur le podium. 🟡 (le bilan des clés existe déjà, il suffit de changer la réaction)

## 6. Le Rat King — motivations et lien avec Hulo

- **Avant :** le gang vivait dans les murs de la maison. La nuit, les rats sortaient chercher des miettes.
- **L'exil :** chaque sortie finissait de la même façon : **Hulo hululait, Ginger arrivait.** Puis Aspiro a été acheté et a nettoyé leurs dernières cachettes. Les rats ont fui par les canalisations.
- **Ce qu'il croit :** que les jouets, et surtout Hulo, se sont rangés du côté des maîtres de la maison. Pour lui, Hulo est **le mouchard**.
- **Ce qu'il veut :** pas tuer Hulo, mais **le garder**, qu'il veille désormais pour *son* royaume (d'où la veilleuse rallumée au repaire). Et faire descendre les jouets, pour qu'ils soient à leur tour des étrangers traqués.
- **Sa personnalité :** showman, motard, rancunier mais fier. Sa moto et son trône viennent de déchets de la maison, il reconstruit ce qu'il a perdu. Son arrivée à moto (faite par Rafael) dit tout : il veut qu'on le regarde.
- **La révélation (épilogue) :** Hulo hulule au-dessus de lui, et le Rat King se souvient que ce cri arrivait toujours **avant** Ginger, jamais après. Hulo prévenait tout le monde, rats compris. C'est une réconciliation amère, qui laisse la porte ouverte pour un chapitre 3 (les rats pourraient remonter…).

## 7. Relations entre personnages

| Perso | Rôle narratif | Personnalité en jeu |
|---|---|---|
| **Cosmo, DuckBot, Agent Banane** | les jouets jouables, qui apprennent à ne plus fuir | panique visible (emotes, K.O. qui pleure), courage à la fin |
| **Clic** (« en travaux ») | garder le pitch d'origine pour plus tard : le jouet à manivelle qui a le plus peur du carton | — |
| **Hulo** | gardien, ami, enjeu | présent par le son et la lumière ; `CRYING_IN_BOX` puis `EXIT_BOX` |
| **Ginger** | la prédatrice de la maison, la vraie cause de l'exil des rats | joue avec sa proie (répits, soin toutes les 45 s) |
| **Aspiro** | la menace mécanique, qui efface les cachettes | inarrêtable, aspire tout |
| **Rat King** | l'exilé rancunier, un miroir des jouets (eux aussi fuient une maison) | showman, moto, trône |
| **RAZOR** | le mécano du gang, qui veut démonter Hulo pour ses pièces | nerveux, rapide (`DirtyDash`, `WrenchSlam`) |
| **BRUISER** | le cogneur, qui garde le passage, fier de son ring | lourd, lent, frappe fort (`HeavyPipeSmash`) |
| **Rats de base / soldats** | le nombre : « on est chassés » | « ! » puis poursuite ; un saut sur la tête et ils sont K.O. |

---

## 8. Scènes importantes (courtes)

| # | Scène | Format | Durée | Faisable |
|---|---|---|---|---|
| 1 | Étagère vide de Hulo, morceaux de clé | en jeu (caméra de transition) + 1 sous-titre | 3 s | 🟡 |
| 2 | Ombre de Ginger derrière une porte (se cacher) | en jeu, lumière qui grésille | 2 s | ✅ / 🟡 |
| 3 | Aspiro surgit sous le canapé (yeux rouges) | existe dans l'accroche, à reprendre au salon | 2 s | ✅ |
| 4 | Le carton de Hulo jeté dans le camion, ses yeux entre les rabats | **vidéo Blender** à la fin du chapitre 1 | 8–12 s | 🎬 |
| 5 | Grappins de rats qui tirent le carton dans la bouche d'égout | **vidéo Blender** ou en jeu avec les modèles existants | 6–8 s | 🎬 / 🟡 |
| 6 | Le Rat King reconnaît Hulo (« LE MOUCHARD… ») | **vidéo Blender** à l'entrée des égouts (ou écran de chargement du chapitre 2) | 10 s | 🎬 |
| **6 bis** | **Flashback : pourquoi les rats appellent Hulo « le mouchard ».** La nuit, dans la cuisine, les rats viennent chercher des miettes. Hulo les voit, ses yeux s'allument, il hulule. Ginger se réveille et chasse les rats de la maison. Vu par le Rat King : « IL PRÉVENAIT GINGER ! » (l'épilogue, n° 10, montrera qu'il prévenait aussi les rats) | **vidéo Blender**, enchaînée juste après la 6 | 10 s | 🎬 |
| 7 | RAZOR et son plan « démonter le hibou » | décor de l'arène + sa cinématique d'entrée (existante) | 0 s de plus | ✅ |
| 8 | Arrivée du Rat King à moto | existante (Rafael) | ≈ 8 s | ✅ |
| 9 | Hulo sort du carton et court vers ses amis | existant (`EXIT_BOX`) + ajout du clip `PANIC` → `IDLE` | 4 s | ✅ |
| 10 | Épilogue : hululement, le Rat King comprend, podium | **vidéo Blender** puis podium existant | 15 s | 🎬 |

---

## 9. Raconter par le décor (sans dialogue)

- Chambre : étagère vide avec la forme de Hulo dans la poussière, veilleuse débranchée.
- Maison : **trous de souris murés**, pièges à rats rouillés derrière le frigo, « miettes de fromage » aspirées par Aspiro.
- Égouts : objets de la maison réutilisés (bouchons de la cuisine, papier peint de la chambre, chaussette devenue hamac).
- Décharge : **maquette de la maison en déchets**, avec des dessins de Ginger et d'Aspiro barrés.
- Territoire : **affiches « LE MOUCHARD »** (portrait de Hulo), drapeaux du gang.
- Repaire : la veilleuse de Hulo suspendue au-dessus du trône.

Tout cela se fait en props Blender dans les collections existantes (`EG_EGOUTS`, `N3_CUISINE`, `SAL_SALON`), à la main ou par script. ✅ côté moteur (c'est du décor), 🟡 côté modélisation.

---

## 10. Pistes de gameplay pour la panique

| Piste | Type | Existant / à faire |
|---|---|---|
| Le chrono devient « AVANT LE CAMION » au chapitre 1, et des messages `ToyPanique` propres au chapitre 2 (« HULO APPELLE ! », « ILS ARRIVENT ! ») au lieu de « LE CARTON T'ATTEND » | temps | 🟡 (tableau de textes) |
| **Silence avant la menace** : couper la musique 1,5 s avant l'entrée d'une arène | audio | 🟡 (`ToyBossArene.MusiqueBoss = ""` existe déjà pour le K.O.) |
| Hululement de Hulo qui se rapproche, comme une boussole sonore | audio + direction | 🟡 |
| Pas lourds / moteur de moto au loin dans le territoire, avant le repaire | audio | 🟡 (`rat_moto` existe) |
| Rats qui fuient en regardant derrière eux (`PanickedLookBack`) quand un boss se réveille | perso | 🟡 |
| Crue de la citerne comme poursuite (l'eau monte derrière) | environnement | ✅ |
| Choix risque ou sécurité : clé placée au-dessus du canal toxique (déjà le cas en ZT), chemin court mais gardé ou chemin long | choix | ✅ (niveau existant) |
| Rat guetteur sur le camion | poursuite | 🟡 |
| Rat King phase 2 à mi-vie : il siffle et **2 soldats** arrivent en renfort | boss | 🟡 (`ToyRatSoldat` existe, il faut juste en faire apparaître) |
| Hulo qui crie (`PANIC`) quand le Rat King attaque près du carton | émotion | 🟡 |
| Jouets qui tremblent à l'arrêt près d'un boss endormi | perso | 🔴 (nouveaux clips pour les jouets jouables) |

Aucune nouvelle mécanique lourde n'est nécessaire : tout repose sur ce qui existe déjà. Le seul 🔴 (animations de tremblement) est optionnel.

---

## 11. Rythme et montée de tension

```
intensité
  ▲                                   RUE                                  REPAIRE
  │                                  █████                                 ██████
  │                 CUISINE  SALON   █████             RING   TERRITOIRE   ██████
  │                  ████    ████    █████    RAZOR    ████   ████████     ██████
  │        COULOIR   ████    ████    █████    ████     ████   ████████     ██████
  │ CHAMBRE  ███     ████    ████ JARDIN    ███████ CITERNE ████████████ ▄ ██████ ▄ épilogue
  │  ▁▁▁    ▃▃▃▃▃  ▂ ████  ▂ ████ ▅▅▅ █████ ▂ ████ ▂ ██████ ████████████ ▁ ██████ ▁▁▁
  └───────────────────────────────────────────────────────────────────────────────────▶
     calme   peur    boss  répit boss  révélation poursuite  exploration → boss → pic final → calme
```

- Chaque **boss vaincu** donne un vrai répit : le K.O. en ralenti et « LA VOIE EST LIBRE ! » existent déjà.
- La **rue** est le pic du milieu du jeu, et la **citerne** rejoue une poursuite dans le chapitre 2.
- Le **territoire** enchaîne les menaces sans pause, juste avant le boss final : c'est là qu'on se sent « chez l'ennemi ».

---

## 12. Fin du chapitre 2

1. Le Rat King tombe K.O. (cinématique existante, « LIBÈRE LES JOUETS ! »).
2. Le joueur touche le carton : Hulo sort (`EXIT_BOX`), court vers les jouets et fait un hululement complet si toutes les clés ont été ramassées (🟡).
3. **Vidéo Blender (15 s)** : Hulo hulule au-dessus du Rat King. Celui-ci lève la tête et comprend. Un rat regarde par une grille vers la maison au loin.
4. **Podium** (existant) : les jouets dansent avec Hulo, les boss vaincus sur les marches.
5. Texte final : « HULO EST SAUVÉ. » Puis, discret : « …mais les rats n'ont pas dit leur dernier mot. »

**Message du jeu :** les jouets ont passé la nuit à fuir. À la fin, ils ont choisi d'aller vers le danger pour un ami.

---

## Reste à organiser en équipe (le lore lui-même est validé)

1. Le nom du hibou : « Hulo », validé avec le lore (à changer seulement si l'équipe préfère un autre nom).
2. Le chrono « avant l'aube » devient-il « avant le camion » au chapitre 1 ?
3. Quelles vidéos Blender (n° 4, 5, 6, 6 bis et 10 ci-dessus) : qui les fait, et à quelle durée ?
4. Les props d'histoire (trous de souris, affiches, maquette de la maison) : Rahman (niveau) et Adam (lumières).
5. Le changement de `docs/niveaux/CHAPITRE-2-LD.md` : le carton de « jouets déjà jetés » devient le carton de Hulo (le modèle est déjà intégré).
