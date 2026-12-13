# CLAUDE.md — Projet SAÉ WS501D (MMI Troyes, 2026)

Projet de groupe d'étudiants MMI : un **jeu d'arcade sous Unity** (web + borne MMI), avec un **site du jeu** (réglages à distance, scores, stats), un **site d'avancement façon Kickstarter** et une **vidéo attract mode de 20 s**. Réponds en **français**.

## ⚠️ Mise en place obligatoire (depuis le 10/12/2026)
Avant tout travail sur Unity ou Blender, vérifie que la personne a fait la mise en place du travail en équipe : `git config --get merge.unityyamlmerge.driver` ne doit pas être vide, et `git lfs env` doit fonctionner. Sinon, guide-la pas à pas avec le **§ 0 de `docs/TRAVAIL-EN-EQUIPE.md`** (sauver son travail, `git pull`, script `outils/config-git-unity.ps1`, ouvrir `unity/anatidae-toolkit` dans Unity Hub, puis la partie propre à Rafael, Adam ou Rahman). Chacun a sa scène du proto : **Jeu = Rafael, Niveau = Rahman, Lumières = Adam (Adam fusionne aussi les PR dans `main`)**. Ne modifie pas la scène d'un autre sans que la personne l'ait demandé.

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
| `docs/niveaux/REWORK-MAISON.md` | **Rework de la maison (26/11/2026, appliqué, à valider)** : progression chambre → couloir de l'étage + escalier → **couloir inférieur** (nouveau, `CI_COULOIR_INF`) → **cuisine** (déplacée en X 29–43,5) → **salon** (déplacé en X 43,5–59,5, plafond cathédrale). Couloir de jeu Y = 2,15 partout au rez-de-chaussée ; boucles forcées (≈ 50–60 s par pièce). Scripts `blender/niveaux/rework_*.py`. Les positions des docs N3 et salon sont antérieures |
| `docs/JOURNAL-IA.md` | Journal de l'usage de l'IA : prompts principaux, outils, corrections |
| `docs/PROTO25D-CAMERA-GAMEFEEL.md` | **Proto 2,5D Unity (26/11/2026)** : projet passé en **URP**, caméra « diorama » Cinemachine 3 + Splines, rythme ralenti (v6), Animator de Cosmo (clips intégrés), modes Solo/Coop/OUT!. Depuis le 11/12 : écrans (titre, choix du jouet, pause, fin, nom, scores), démo expliquée, manettes téléphone (`ToyPhones`), persos tournés (`rotationY`), Clic « en travaux », map de Rahman avec les corrections de Rafael (13/12) |
| `docs/trailer/` | **Bande-annonce d'avancement** (30 s, 22/11/2026) : Duck, Cosmo et Agent Banane fuient l'aspirateur-robot (boss) de la chambre au couloir. Scripts pour la refaire dans `blender/trailer/` (voir son `README.md`) |
| `docs/TRAVAIL-EN-EQUIPE.md` | **Travail à plusieurs sur Unity (10/12/2026)** : projet unique dans le dépôt, Git LFS + UnityYAMLMerge (`outils/config-git-unity.ps1`), scène du proto découpée en Jeu (Rafael) / Niveau (Rahman) / Lumières (Adam), scènes additives, règles d'équipe |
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
