# CLAUDE.md — Projet SAÉ WS501D (MMI Troyes, 2026)

Projet de groupe d'étudiants MMI : un **jeu d'arcade sous Unity** (web + borne MMI), avec un **site du jeu** (réglages à distance, scores, stats), un **site d'avancement façon Kickstarter** et une **vidéo attract mode de 20 s**. Réponds en **français**.

## ⚠️ Mise en place obligatoire (depuis le 10/12/2026)
Avant tout travail sur Unity ou Blender, vérifie que la personne a fait la mise en place du travail en équipe : `git config --get merge.unityyamlmerge.driver` ne doit pas être vide, et `git lfs env` doit fonctionner. Sinon, guide-la pas à pas avec le **§ 0 de `docs/TRAVAIL-EN-EQUIPE.md`** (sauver son travail, `git pull`, script `outils/config-git-unity.ps1`, ouvrir `unity/anatidae-toolkit` dans Unity Hub, puis la partie propre à Rafael, Adam ou Rahman). Chacun a sa scène du proto : **Jeu = Rafael, Niveau = Rahman, Lumières = Adam (Adam fusionne aussi les PR dans `main`)**. Ne modifie pas la scène d'un autre sans que la personne l'ait demandé.

## 📌 Pour Rahman : à faire et à savoir (13/12/2026)
Rafael a modifié ta map et ta scène Niveau à sa demande, sur la branche `feat/saut-long-salon` (commit `2f5d82d`). Claude, si c'est Rahman qui travaille, commence par lui résumer cette section.

**À faire (une fois)**
1. `git pull` la branche `feat/saut-long-salon`. Elle contient déjà tes branches `feat/aspirateur` et `fix/cosmo-sans-silhouette`.
2. Ouvre `blender/derniereversionpourraf.blend` dans **ta Blender 5.2**. Va dans **Scripting**, ouvre `blender/niveaux/corrections_ld_13-12.py`, clique sur **Exécuter**, puis **sauve** le fichier.
   - Le script applique au décor les retours de test du 11/12 : cimaise du couloir du bas raccourcie (X 19,00), tablettes T1–T6 du frigo supprimées, crochet doré au-dessus de la poêle, pile de briques 1 avancée de +0,10, tabouret de l'étage remonté (assise 0,49, pieds 0,46, dalle GP comprise).
   - Il est rejouable : une correction déjà faite est sautée.
   - Ton fichier est en 5.2 et Rafael n'a que la 5.1 : il ne l'a pas enregistré lui-même, pour ne pas perdre de données.
3. Commite ton `.blend` et pousse.

**Ce qui a changé chez toi**
- **`blender/niveaux/rework_layout.py`** (collisions du rez-de-chaussée) et `Map/Rework_Gameplay.json` :
  - cimaise à X 19,00 ;
  - tablettes du frigo retirées ;
  - grappin `G3 crochet au-dessus de la poêle` (X 36,40, h 2,55) ;
  - la cuisinière devient une plateforme normale, et le danger ne couvre plus que les deux rangées de plaques (36,36–36,52 et 36,76–36,92) ;
  - couloir du bas : blocs **pleins** pour le banc, la console d'entrée, le carton couché (ce n'est plus un tunnel) et le carton C sous l'escalier, plus deux comblements : 19,60–20,10 sous le tabouret d'entrée et 22,45–22,60 entre la console et les cartons. Raison : on passait à travers ces meubles, et une fois pleins ils laissaient des fentes dont on ne ressortait pas ;
  - le chemin « 2. Bas » s'arrête maintenant à X 17,9.
- **Scène `Proto25D_Couloir_Niveau.unity`** : c'est ta version, avec en plus :
  - les corrections ci-dessus, posées à la main ;
  - les reprises de Rafael du 10/12 : 6 grappins chambre/couloir, collision de l'accoudoir de chaise retirée, pente d'escalier épaissie, 3 cartons de repli devant la barrière bébé ;
  - le mur `ARCHI_MurGauche` de la chambre retiré.
  - Il y a maintenant 19 points de grappin. Ton aspirateur et ton jardin sont gardés.
- **Scripts** :
  - `ToyHud` survit aux rechargements de scène (`DontDestroyOnLoad`) et se cache sur les écrans titre, choix du jouet et fin ;
  - le compte à rebours s'arrête en démo et pendant les cinématiques. Il est exposé dans `ToyHud.Remaining`, qui sert au score ;
  - `ToyHazard` : ta version (station, réveil, pauses) est gardée, avec l'événement `OnHit` ajouté par Rafael.

**À ne pas faire**
- **Ne relance pas « 2. Construire la scène »** sans prévenir Rafael : ça écrase les retouches faites à la main dans la scène Niveau (aspirateur placé, blocs, comblements). Les corrections de la chambre et de l'étage reviennent seules (`LevelFixes` dans `Proto25DBuilder`), celles du rez-de-chaussée aussi (`rework_layout.py`), mais il faudra revérifier l'aspirateur.
- Si tu déplaces un meuble du couloir du bas ou de la cuisine :
  1. mets à jour `rework_layout.py` ;
  2. régénère le JSON avec `python blender/niveaux/export_rework_json.py unity/anatidae-toolkit/Assets/Proto25D/Map` ;
  3. teste en jeu qu'on ne reste pas coincé entre deux blocs pleins.
- Après un réexport de la map, le crochet doré de la poêle n'apparaît qu'une fois la scène reconstruite. D'ici là, le grappin G3 est marqué par une petite sphère dorée.

**Nouveautés du jeu à connaître** (détail dans `docs/PROTO25D-CAMERA-GAMEFEEL.md`)
- **Écrans** (menu refait le 17/12 au style de la manette, navigable à la souris) : **lobby façon Fortnite dans le salon** (écran titre et choix du jouet réunis : socles, Ginger en fond, QR sur la place libre, mode de jeu dont le TUTORIEL en solo + JOUER), pause, fin avec score, nom en 3 lettres, top 10 de la borne. Le bouton blanc ou 60 s sans rien toucher ramènent au menu.
- **Tutoriel** dans la chambre (refait le 17/12 d'après les écrans de Mathys) : accueil, 7 étapes validées par le geste (dont GRIMPER), écran de fin sur le tapis du couloir (C'EST PARTI ! continue sur place, ou REFAIRE).
- **Unity pixelisé ?** Dans la vue Game, décocher « Low Resolution Aspect Ratios » et choisir 1920 × 1080.
- **Manettes téléphone** : `npm start` dans `serveur-manettes/`, puis scanner le QR code de l'écran titre. Depuis le 17/12, la page reprend les écrans de Mathis (Figma « Manette Téléphone - Mathis ») et suit le jeu : choix du jouet, attente, manette, panique, touché, pause, classement.
- **Persos jouables** : Cosmo, DuckBot, Banane. Clic est « en travaux ».
- **Boss Ginger** : il sort du pot de whey près du frigo.
- **Arènes de boss (24/12)** : on ne sort pas de la cuisine sans avoir vaincu Ginger, ni du salon sans Aspiro (`ToyBossArene`). Cinématique de K.O. et musique propre à chaque boss. Depuis le 25/12 : on blesse Ginger en lui sautant sur la tête ou en lui glissant dessus par derrière, il regagne 1 PV toutes les 45 s, et plus de cœurs = game over (la partie recommence). Aspiro suit les mêmes règles (saut sur son bouton jaune, glissade dans le dos, soin toutes les 45 s). **Podium de victoire** à la sortie de la maison (jouets qui dansent, boss vaincus sur les marches restantes). L'écran de fin montre le bilan des clés ramassées / oubliées (+ 250 points par clé). **Emotes (29/12)** : chaque perso a les siennes (E / pavé 0 / accroupi, encore = suivante ; sur le podium, gauche / droite ou B3), liste remplie par le menu « 9b. Emotes des persos ».
- **Cinématiques** de passage entre les pièces.
- **Chapitre 2 (29/12, à valider)** : rue de Mathis en mode poursuite (caméra qui défile, sortir du cadre = OUT!, camion poubelle qui lâche des déchets), puis chute dans les égouts (version 2 : collecteur, station de pompage, décharge, grande citerne à crue, puis repaire du rat motard ; éclairage façon maison par salle dans `ToyAmbiance`, textures générées par `blender/niveaux/textures_egouts.py`). Scène `Proto25D_Chapitre2.unity` (menu « 10. Chapitre 2 »), égouts construits dans `blender/niveau_route_v1.blend` par `blender/niveaux/build_egouts.py`. Camion poubelle animé (jets de déchets en cloche) et boss **Rat King** (apparition sur sa moto-trône, barre de vie, mêmes règles que Ginger) : modèles de Rafael, intégrés le 29/12. Plan : `docs/niveaux/CHAPITRE-2-LD.md`.

## À lire pour avoir le contexte
| Fichier | Contenu |
|---|---|
| `docs/CONSIGNES.md` | Consignes officielles de la SAÉ : livrables, plateformes, planning |
| `docs/BORNE.md` | **Cahier des charges de la borne Anatidae** : contraintes, Toolkit Unity, API, exercices |
| `GAMEPLAY.md` | *(exploration en pause)* reprise de SpeedRunners |
| `docs/MOODBOARD.md` | **DA V5 « Panique Mécanique »** : histoire de Clic (maison, carton des dons), DA juicy (Sunset Overdrive, Saints Row) + animation SpeedRunners, animation, matériaux, maps, panique (document visuel : `docs/moodboard/panique-mecanique.html`, planches dans `docs/moodboard/v5/`) |
| `docs/ecrans/` | Écrans du jeu en SVG. `vectoriser.py` vectorise les planches validées (détail conservé), `build.py` compose les écrans. Ne pas redessiner les persos à la main en SVG simplifié |
| `docs/niveaux/N1-CHAMBRE-LD.md` | **Niveau 1 (chambre) en 3D** : plan de level design (zones, paliers, chemins, échelle de Clic 0,15 m). Scène `blender/N1_chambre_LD_v1.blend`, rendus dans `docs/niveaux/n1-chambre/`. Blockout à valider |
| `docs/niveaux/N2-COULOIR-LD.md` | **Niveau 2 (couloir) en 3D** : blockout (seuil, plinthe, sous la commode, range-chaussures, câbles, escalier à boosts, porte de la cuisine). Collection `N2_COULOIR` de la session Blender partagée. À valider |
| `docs/niveaux/N3-CUISINE-LD.md` | **Niveau 3 (cuisine) en 3D** : blockout (damier et aspirateur, chaise et table, tiroirs à levier-cuillère, évier et grappin, grille-pain lanceur, chat, chatière). Collection `N3_CUISINE` de la session partagée, reconstruite par `blender/niveaux/build_n3_cuisine.py`. Prolonge l'aperçu de cuisine du N2 sans le modifier. À valider |
| `docs/niveaux/JARDIN-LD.md` | **Jardin (fin du niveau 1) en 3D** : parcours, vélo solide, arroseur à jet et avertissement, filets trampoline, crochets de grappin, levier d'entrée, tests. Collection `JD_JARDIN`, exports `JD_Jardin.fbx`. Détail de ce que doivent faire Rafael et Adam : `docs/JARDIN-CHANGEMENTS-EQUIPE.md` |
| `docs/niveaux/SALON-LD.md` | **Salon (rez-de-chaussée) en 3D** : level design + modélisation détaillée (canapé à coussins instables, table basse poussée contre le mur, meuble TV suspendu à glissade, suspension-grappin, bibliothèque en escalier, aube). Collection `SAL_SALON`, script `blender/niveaux/build_salon.py`. Il vient désormais **après la cuisine** (voir `REWORK-MAISON.md`). En session partagée, ne pas relancer les scripts de construction (doublons) : retoucher en place |
| `docs/niveaux/CHAPITRE-2-LD.md` | **Chapitre 2 (29/12/2026)** : rue (poursuite du camion poubelle en mode OUT!, 60 s) puis égouts (collecteur, salle des tuyaux, bassin d'orage, repaire du boss). Blender `niveau_route_v1.blend` (collections `RT_ROUTE` de Mathis + `EG_EGOUTS`), scène Unity `Proto25D_Chapitre2.unity` |
| `docs/niveaux/REWORK-MAISON.md` | **Rework de la maison (26/11/2026, appliqué, à valider)** : progression chambre → couloir de l'étage + escalier → **couloir inférieur** (nouveau, `CI_COULOIR_INF`) → **cuisine** (déplacée en X 29–43,5) → **salon** (déplacé en X 43,5–59,5, plafond cathédrale). Couloir de jeu Y = 2,15 partout au rez-de-chaussée ; boucles forcées (≈ 50–60 s par pièce). Scripts `blender/niveaux/rework_*.py`. Les positions des docs N3 et salon sont antérieures |
| `docs/LORE-PROPOSITION.md` | **Lore du jeu (01/01/2027, validé par Rafael)** : Hulo le hibou-veilleuse, Hulo enfermé dans un carton « à jeter », clés = traînée tombée du carton, chrono = le camion de l'aube, Rat King exilé qui croit Hulo « mouchard », scènes courtes, vidéos Blender, pistes de panique (existant / à faire) |
| `docs/JOURNAL-IA.md` | Journal de l'usage de l'IA : prompts principaux, outils, corrections |
| `docs/PROTO25D-CAMERA-GAMEFEEL.md` | **Proto 2,5D Unity (26/11/2026)** : projet passé en **URP**, caméra « diorama » Cinemachine 3 + Splines, rythme ralenti (v6), Animator de Cosmo (clips intégrés), modes Solo/Coop/OUT!. Depuis le 11/12 : écrans (titre, choix du jouet, pause, fin, nom, scores), démo expliquée, manettes téléphone (`ToyPhones`), persos tournés (`rotationY`), Clic « en travaux », map de Rahman avec les corrections de Rafael (13/12) |
| `docs/trailer/` | **Bande-annonce d'avancement** (30 s, 22/11/2026) : Duck, Cosmo et Agent Banane fuient l'aspirateur-robot (boss) de la chambre au couloir. Scripts pour la refaire dans `blender/trailer/` (voir son `README.md`) |
| `docs/TRAVAIL-EN-EQUIPE.md` | **Travail à plusieurs sur Unity (10/12/2026)** : projet unique dans le dépôt, Git LFS + UnityYAMLMerge (`outils/config-git-unity.ps1`), scène du proto découpée en Jeu (Rafael) / Niveau (Rahman) / Lumières (Adam), scènes additives, règles d'équipe |
| `docs/SONS.md` | **Sons et musiques (22/12/2026)** : tout est synthétisé par `ToyAudio.cs` ; pour mettre un vrai son, poser un fichier du même nom dans `Proto25D/Resources/Audio/` (tableau des noms et pistes de la liste de l'équipe) |
| `docs/UI.md` | *(exploration en pause)* maquettes d'interface B4 |

## État actuel
- **DA V5 (12/11/2026)** : cartoon **juicy** (couleurs bonbon, rendu brillant, pas de rouille) façon **Sunset Overdrive / Saints Row**, corps et animations façon **SpeedRunners**. L'émotion centrale est **la PANIQUE**, et le protagoniste est un **vrai jouet mécanique remontable**. Voir `docs/MOODBOARD.md`.
  - On est en phase de conception. Pistes recommandées, **à valider par l'équipe** :
    - **Histoire V4** : Clic (tête de tôle sous une capuche sarcelle, clé papillon dorée dans le dos, `docs/moodboard/v5/01b-turnaround-capuche.jpg`), un jouet à manivelle qui fuit le carton des dons à travers la maison avant l'aube ;
    - **décidé** : mode solo = 4 niveaux en ligne droite (bac à jouets, couloir, cuisine, jardin) ; mode multi = la boucle V6 habillée en maison, avec 4 jouets de la même gamme (Clic, Kwak, Badaboum, Cosmo) ;
    - à arbitrer : la bande-manivelle sur le bord du téléphone (vide = très lent, surcharge = perso déréglé). Voir `docs/MOODBOARD.md`.
  - **Journal IA** : `docs/JOURNAL-IA.md`. Ajoute une entrée à chaque série de générations (prompts, outils, corrections).
  - **Décidé le 12/11/2026 : le jeu s'appelle OUT!** (« Panique Mécanique » est le nom de la DA) **et sera en 2,5D** : décors et personnages en 3D plus tard, interface en 2D.
  - ~~Ne pas toucher au gameplay, aux contrôles, à l'UI ni à l'architecture pendant cette phase.~~ **Reprise du gameplay le 26/11/2026** sur le proto 2,5D (`unity/anatidae-toolkit/Assets/Proto25D`) : voir `docs/PROTO25D-CAMERA-GAMEFEEL.md`. Règle des retardataires : solo / coop = points de vie + rappel par le fil de remontage ; mode OUT! = élimination façon SpeedRunners.
- Les maquettes B4 (`docs/UI.md`) restent une exploration. Le style de l'UI sera revu plus tard, à partir de la DA V4.
- **Pour l'instant, on suit le cours imposé** : installer la borne Anatidae en local, prendre en main l'Anatidae Toolkit, faire un mini-jeu de cube puis un squelette de jeu. Voir `docs/BORNE.md`.
- L'équipe donnera plus tard son thème et sa DA. Mets alors ces fichiers à jour.
- **Prototype « OUT! lite » (20/10/2026)** fait pour la fin de l'exercice 2 (squelette), à la demande de l'utilisateur.
  - Il reprend `GAMEPLAY.md` et la maquette B4.
  - Il se joue de 1 à 4 joueurs, avec la borne, le clavier ou un téléphone.
  - **Depuis le 10/12/2026, le seul projet Unity est `unity/anatidae-toolkit/` dans ce dépôt** (Unity 6000.0.40f1). L'ancienne copie du Bureau est renommée `anatidae-toolkit_ANCIENNE_COPIE`. Le code d'OUT! lite est dans `Assets/OUT/`. Le serveur des manettes téléphone est dans `serveur-manettes/`.
  - Commandes (3 boutons, comme l'impose la borne) :
    - B1 : saut ;
    - B2 : grappin ;
    - B3 : boost ou objet ;
    - bas : glissade.
  - Touches clavier : J1 = ZQSD + F G H, J2 = flèches + pavé 1 2 3, Échap = bouton blanc.
  - **Circuit (carte V6, 22/10/2026)** : nouveau tracé, plus grand et plus « SpeedRunners » (maquettes « Map V6 » sur la page Map du Figma). Un tour fait environ 13 500 px.
    - Les toits : terrain qui ondule, haies, passage bas, petit trou et gouffre à grappin. On tombe dans les galeries du dessous, plus lentes, qui remontent par un lanceur.
    - La cascade : 4 rampes en zigzag dans une grande salle ouverte.
    - Le bas : chemin haut risqué (trou à sauter en bout de rampe, porte + levier suspendu) ou chemin bas plus long (creux, obstacles, boîtes « ? »).
    - Le canyon : gouffre avec une poutre suspendue. Tomber dedans renvoie de l'autre côté par un lanceur.
    - La fin : ligne droite avec saut final avant le damier, puis le tube à anneaux remonte au départ.
    - Les bots suivent leur propre guide (`Resources/OutMapBotField.bytes`), sans le chemin haut.
    - Carte décrite par `Assets/OUT/Editor/gen_map6.py.txt` (champ d'avancée en cases de 3 px). Les cartes V1 à V5 sont gardées dans `Assets/OUT/MapV1/` … `MapV5/`.
    - Fond : désert au coucher du soleil, validé et intégré le 21/10/2026 (`OutDesert.cs`, données `Resources/OutDesert.json` exportées par `Editor/export_desert.py.txt`). Il est fait de 5 couches en parallaxe, avec le même dessin que la maquette de la page Map.
    - Tracé de la V4, d'après la proposition de refonte de l'équipe :
    - Parcours : départ en haut à droite et pente prononcée, puis la rue du toit vers la gauche (dash avec petits trous qui font tomber dans la voie du dessous). Ensuite, un toboggan à 45° garni de boosts et un tremplin vers une zone de grappin.
    - Au milieu, deux options : A = raccourci risqué fermé par une porte, avec un levier suspendu qu'il faut attraper en sautant ; B = chemin long avec boîtes « ? » et losanges.
    - En bas : saut obligatoire au-dessus d'un vide juste avant le damier, puis un tube de propulsion remonte au départ.
    - La ligne de départ (dans le tube) ferme le tour. Le contre-la-montre s'arrête au damier.
    - Mécanismes (`Assets/OUT/Scripts/OutMechanisms.cs`) : lanceurs et tremplin, anneaux du tube, boosts au sol (aussi en pente), portes rayées jaune et noir ouvertes quelques secondes par un levier.
    - La carte est décrite par `Assets/OUT/Editor/gen_map4.py.txt`, convertie par `build_map.py.txt`. Les cartes V1, V3 et V4 sont gardées dans `Assets/OUT/MapV1/`, `MapV3/` et `MapV4/`.
    - L'avancée de chaque joueur est mesurée le long du circuit. La caméra suit le leader, et on est OUT si on sort de l'écran par n'importe quel bord.
  - **Skins (personnages)** : Jordan (homme en costume de canard), Jamal (rappeur tout en noir, inspiré de la tenue d'une photo de référence, sans copier le visage d'une vraie personne), Mamie Turbo, Nitro (mannequin de crash-test).
    - On change de perso avec gauche/droite dans la sélection.
    - Chaque joueur garde sa couleur grâce au foulard et à l'écharpe.

## Contraintes fixes (consignes)
- **Moteur : Unity 6000.0.40f1** (imposé, c'est la version de l'Anatidae Toolkit ; tout le groupe doit avoir la même), avec le module WebGL. Sortie WebGL en 1920×1080, sur la borne Anatidae.
- **Le jeu se joue seul ou à deux, avec 1 à 3 boutons maximum.** C'est incompatible avec l'exploration SpeedRunners (4 joueurs, 4 boutons), qu'il faudra adapter si on la reprend.
- Score enregistré sur la borne avec un nom de 3 caractères, puis envoyé au site du jeu. Le site a un back-office pour régler la difficulté.
- Retour au menu avec le bouton blanc, et au bout de 60 s d'inactivité. Dead zone sur les joysticks.

## Pas encore décidé
- L'univers précis, le design final du héros et son nom (voir les décisions à valider dans `docs/MOODBOARD.md`).
- La plateforme (tirage au sort en semaine 2).
- La stack du site (back-end, BDD, API jeu ↔ site).

## Liens
- Figma (moodboard) : https://www.figma.com/design/3rvjvBiZXKNO3VvmX1LoER/SpeedRunners
- GitHub : https://github.com/Rteix05/WS501D
- Consignes (connexion MMI requise) : https://docs.mmi-troyes.fr/books/ws501d-2026-alofme/page/seance-1-fme-1910-presentation

## Principes de travail
- **Périmètre réaliste** (environ 140 h par personne). D'abord une base jouable, puis les objets, puis le polish et le juice (50 % du temps).
- Prévoir dès le début l'**interface jeu ↔ site** : réglages lus par le jeu, scores et stats envoyés au site.
- Garder ces `.md` à jour quand une décision est prise, pour que tout le groupe (et leurs Claude) ait le même contexte.
