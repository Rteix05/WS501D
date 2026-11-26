# Direction artistique V5 — « Panique Mécanique »

> Journal de l'usage de l'IA (prompts, outils, corrections) : `docs/JOURNAL-IA.md`.

## Décisions du 12/11/2026 (soir)
- **Le jeu s'appelle OUT!.** « Panique Mécanique » est le nom de la direction artistique, pas celui du jeu.
- **Le jeu sera en 2,5D** : décors et personnages en 3D (à faire plus tard), interface en 2D. Les planches et les écrans servent de référence pour la 3D.
- 9 écrans dans `docs/ecrans/` : `01-titre`, `02-selection`, `03-niveau1` à `06-niveau4`, `07-panne`, `08-score`, `09-kit`.
- Décors vectorisés des 4 niveaux et du titre : `docs/ecrans/vecteurs/fond-*.svg`.

## Écrans et conversion SVG / CSS (12/11/2026)
- **Règle :** on garde le niveau de détail des planches de concept art. Les personnages et les décors ne sont **pas** redessinés à la main en SVG simplifié : on **vectorise les planches validées**.
- `docs/ecrans/vectoriser.py` (outil `vtracer`, à installer avec `pip install vtracer pillow`) : découpe une vue dans `sources/`, détoure le fond, vectorise. Résultat dans `vecteurs/`.
  - Clic : course, sprint, saut, glissade, regard en arrière, panne, face, trois-quarts.
  - Kwak, Badaboum, Cosmo : vue de trois-quarts.
  - Décors : écran titre, niveau 1.
- `docs/ecrans/build.py` : compose les écrans (`01-titre`, `02-selection`, `03-jeu`, `04-panne`, `05-score`, `06-kit`) et la galerie `index.html`. L'interface (titres, boutons, jauges) est dessinée en SVG et animée en CSS.
- Galerie publiée : https://claude.ai/artifact/DfjxVrYrDU6NQHfXeRK2CJ. Dans Figma : page « DA — Écrans ».
- **Limites :** les vecteurs sont des tracés automatiques, pas découpés en pièces animables. Le décor du titre contient une basket avec une virgule de marque (cachée sous le menu).
- **Reste à faire :** les autres poses des 3 jouets, puis la modélisation 3D.

## Maquettes Figma (12/11/2026)
Fichier : https://www.figma.com/design/3rvjvBiZXKNO3VvmX1LoER/SpeedRunners — 4 nouvelles pages :
- **DA — Moodboard** : key art, direction artistique, histoire, ambiances, matériaux, panique.
- **DA — Personnages** : la gamme des 4 jouets, la fiche complète de Clic (turnaround, expressions, têtes, mécanique, animation), puis Kwak, Badaboum et Cosmo.
- **DA — Maps solo** : les 4 niveaux en ligne droite. Chaque niveau a son plan de parcours (avec Clic à capuche), sa vue en jeu, une note « ambiance et menace » et une bande de parcours faite avec le composant « Étape de parcours ».
- **DA — Charte graphique** : couleurs, typographie, règles de rendu, composants d'interface (boutons, jauge de manivelle, onomatopées, étiquettes joueurs), titre de travail.
- Les couleurs et les textes sont enregistrés comme **styles Figma** dans le dossier « DA ».
- Polices : Bungee (titres), Archivo (texte), Permanent Marker (tags), Space Mono (étiquettes).
- Le mode multi n'est pas maquetté : il sera traité plus tard.
- Les images générées brutes restent sur la page « Brouillon ».

## Maps et persos multi (12/11/2026)
- **Décidé : deux modes.**
  - **Solo** : l'histoire de Clic, en **4 niveaux en ligne droite** (une pièce chacun, départ à gauche, arrivée à droite).
  - **Multi** : **la boucle V6 est conservée**, habillée en maison.
- **Niveaux solo** (planches `v5/40` à `43` pour les plans, `v5/10` à `13` pour les vues en jeu) :
  1. **Bac à jouets** (tutoriel) : peluches → briques (saut) → pont de dominos (glissade) → mobile d'avions (grappin) → piste de voitures (boost) → porte de la chambre.
  2. **Couloir** : seuil (les lumières s'éteignent derrière) → plinthe et prises → sous la commode (glissade) → range-chaussures (sauts) → câbles de chargeurs (grappin) → escalier en pente avec boosts → porte de la cuisine.
  3. **Cuisine** : carrelage et aspirateur-robot → barreaux de chaise → plan de travail avec tiroir-porte à levier (cuillère) → poignées et torchon (grappin) → grille-pain (lanceur) → gamelle et chat → chatière.
  4. **Jardin** : chatière → herbe et pots → tuyau et arroseur → vélo couché (tremplin + boost) → poubelles et carton DONS → gouttière (grappin) et treillis → fenêtre (fin).
- **Boucle multi** (`v5/44`), avec la correspondance des sections V6 :
  - toits → dessus des étagères et du bureau (la lampe sert de point de grappin) ;
  - galeries → sous le lit ;
  - cascade → l'escalier ;
  - bas → la cuisine (chemin haut sur le plan de travail, chemin bas au sol) ;
  - canyon → le vide entre la table et le plan de travail (louche suspendue) ;
  - fin → damier devant le frigo, puis le tuyau d'aspirateur remonte au départ.
- **Les 4 jouets du multi**, refaits le 12/11/2026 comme **une seule gamme de jouets** : même corps articulé de 6,5 têtes, tôle rivetée, tiges chromées, rotules dorées, hublot à ressort, clé papillon dans le dos. Chacun a sa couleur de joueur :
  - J1 **Clic** : robot de tôle rouge. **Tête n° 6 choisie le 12/11/2026 : capuche sarcelle** (sweat sous le bomber, yeux lumineux dans l'ombre, mâchoire qui dépasse, antenne à travers la capuche, plus d'écharpe). Référence : `v5/01b-turnaround-capuche.jpg` et `v5/02b-expressions-capuche.jpg`. Les poses, animations, key art, storyboard et vues en jeu ont encore l'ancienne tête ;
  - J2 **Kwak** (`v5/30`) : canard de tôle bleu, bec articulé, pattes palmées sur roulettes, clin d'œil à la borne Anatidae ;
  - J3 **Badaboum** (`v5/32`) : singe à cymbales vert, cymbales sur charnières, fez ;
  - J4 **Cosmo** (`v5/33`), **refait le 13/11/2026** : petit extraterrestre-jouet en combinaison d'astronaute. Tête ronde lilas à deux grands yeux, oreilles pointues orange, antenne à étoile, combinaison blanche et mandarine, **vraies jambes** avec genoux et bottes, clé papillon sur le jetpack. Environ 4 têtes de haut. Inspiré d'une référence fournie par l'équipe (un alien de Toy Story déguisé en Buzz l'Éclair), sans la copier. L'ancienne version (astronaute à casque-bocal) est dans `docs/ecrans/sources/cosmo-v1.png`.
  - Ligne des 4 jouets : `v5/34`. Cosmo y a encore son ancien design. Les proportions y sont trapues, et les baskets de Clic portent une virgule façon logo de marque : les fiches individuelles font référence.
- **Manivelle sur la manette** (proposition du prof, `v5/22`), non codée :
  - une bande-manivelle sur le bord droit du téléphone, qu'on recharge en glissant le pouce de haut en bas ;
  - jauge **vide** = très très lent ; **OK** = normal ; **surcharge** = la clé se dérègle et le perso devient difficile à contrôler ;
  - le même pouce charge et fait les actions : c'est un dilemme voulu ;
  - à définir : le geste sur la borne, et si elle remplace le BOOST.
- **À reprendre :**
  - le plan de la boucle multi montre des voitures (erreur du générateur). Les 4 plans solo ont été refaits avec Clic à capuche.

## V5 (12/11/2026) : DA juicy et clé papillon
- **Rendu juicy, comme Sunset Overdrive et Saints Row** :
  - couleurs bonbon saturées, cel-shading brillant et propre, ombres colorées ;
  - effets pop : étoiles, bouffées, étincelles.
- **Pas de rendu apocalyptique** : la V3/V4 était trop « Fallout » (rouille, crasse, tons bruns). L'usure se limite à des éraflures, des stickers et une petite bosse.
- **Clic** porte maintenant une **grande clé papillon dorée** dans le dos (l'équipe l'a choisie à la place de la manivelle coudée BMX). Il garde le corps grand et maigre (6,5 têtes) et la tête-boîte rouge avec la mâchoire de dentier claqueur.
- **Tenue** : bomber jaune soleil avec patches, écharpe sarcelle à franges, cargo noir avec chaîne rose, baskets blanc / sarcelle / orange.
- **Palette** : rouge bonbon, jaune soleil, sarcelle, orange vif, rose vif, or, chrome, encre marine.
- **Toutes les planches sont dans `docs/moodboard/v5/`** :
  - personnage : `00` key art, `01` turnaround, `02` expressions (dont le ressort qui faiblit et la fin), `03` détails (clé papillon) ;
  - animation : `04` poses, `06` course, `07` saut et boost, `08` glissade, chute et panne sèche ;
  - `05` matériaux ;
  - `09` storyboard BD ;
  - les pièces : `10` bac à jouets, `11` couloir, `12` cuisine, `13` jardin ;
  - `16` panique ;
  - `21` manette.
- **Les planches v3 ne servent plus qu'à l'archive Tin City.** Le dossier v4 est supprimé.

## V4 (12/11/2026) : l'histoire de Clic
- **Pitch :** un jouet à manivelle, oublié au fond d'une chambre, se réveille un soir de grand tri. Il doit traverser la maison avant que son ressort ne s'arrête, et avant de finir dans le carton des dons.
- **Clic** (nom de travail) **reprend le corps de KRANK**, mais avec une clé papillon (voir V5) : corps grand et maigre, tête de dentier claqueur, manivelle coudée. Sur les planches v3, il s'appelle encore « KRANK ».
  - Une version « simple et ronde » a été écartée par l'utilisateur.
  - Sa tenue street s'explique : l'ado l'a customisé.
- **Monde :** la maison à hauteur de jouet, 1 niveau = 1 pièce. Planches `docs/moodboard/v5/` :
  - le bac à jouets (`10`) ;
  - le couloir (`11`) ;
  - la cuisine, avec l'aspirateur-robot (`12`) ;
  - le jardin à l'aube (`13`).
  - Autres planches : key art (`00`), storyboard BD (`01`), panique dans le couloir (`16`), manette smartphone (`21`, bouton MANIVELLE en forme de clé papillon).
- **Menace :** les lumières qui s'éteignent, les parents, l'aube, l'aspirateur. Les frayeurs s'affichent en cases BD (héritage B4).
- **Fin :** il se glisse sous le lit, ou il s'éteint à la fenêtre.
- **Smartphone = manette** (comme `serveur-manettes/`) : joystick, SAUT, GRAPPIN, GLISSE, et MANIVELLE en option. Ce n'est pas une jauge : `v4/21` montre seulement l'habillage dans la DA.
- **À arbitrer, rien n'est changé dans le prototype :**
  - un bouton MANIVELLE en option sur la manette téléphone : remplace-t-il BOOST/OBJET ? (sur la borne : B3) ;
  - le nom du jeu (« OUT! » colle moins).
- La piste « Tin City » (ville, broyeur) de la V3 est archivée en bas du document.

---

# (V3, conservée pour le personnage, l'animation et les matériaux)

> **Statut (12/11/2026) : DA en phase de conception, à valider par l'équipe.**
> - **Aucun changement de gameplay, de contrôles, de physique ou d'architecture.**
> - On ne remplace pas encore les persos dans le jeu.

- **Document visuel complet :** `docs/moodboard/panique-mecanique.html`, publié sur https://claude.ai/artifact/FNAXs25Z4rSNkWT6tQM36u (privé, à partager depuis « Partager »).
- **Planches :** `docs/moodboard/v3/*.jpg`. Ce sont des illustrations générées par IA (Figma AI, frames 275:2 à 275:18 du fichier Figma), à partir de briefs originaux. **Elles servent de référence de direction, pas d'assets.**
- La V2 (croquis SVG, piste B « Jet Set Radio ») est remplacée. Elle reste dans l'historique git.

## Les deux références
- **Sunset Overdrive : identité graphique.**
  - Un cartoon poussé mais pas enfantin.
  - Costumes en couches qui racontent le perso.
  - Duo orange / sarcelle et ombres colorées.
  - Décors denses (marques inventées, affiches, tags), mais des surfaces de jeu lisibles.
- **SpeedRunners : corps et animation.**
  - Coureurs penchés vers l'avant, centre de gravité qui « tombe ».
  - Un accessoire flottant qui montre la vitesse.
  - Des poses lisibles en une image.
  - Le corps encaisse les chocs (vrille, perte d'équilibre).
  - La menace vient du bord de l'écran.
- On reprend des **principes**, sans copier ni persos ni décors.

## Univers
- **Tin City** (nom de travail) est une ville peuplée de jouets mécaniques.
- L'usine rappelle les modèles défectueux, et son **broyeur de recyclage** (jaune et noir, gyrophares) est la menace visuelle.
- Marques inventées récurrentes : KEYMART, TIN-TIN TAXI, SPRING & SONS, OIL BAR, WIND-UP LAUNDRY.

## Protagoniste : KRANK (référence : `v3/01-turnaround.jpg`)
- **Silhouette :** jouet coureur remontable, grand et maigre (6,5 têtes), nerveux et insolent.
- **Tête :** tôle rouge cabossée, mâchoire de dentier claqueur sur pivots en laiton, petits yeux jaunes lumineux avec paupières en tôle, antenne tordue.
- **Corps :**
  - torse en tôle rivetée, avec un hublot fêlé qui montre le ressort ;
  - membres en tiges d'acier avec rotules en laiton.
- **Manivelle coudée** en laiton dans le dos : poignée de guidon BMX, grip et franges, cliquet à rochet. Elle sort par un trou découpé dans le bomber.
- **Tenue :** bomber moutarde cropped avec patches, écharpe sarcelle déchirée (porte la couleur du joueur), cargo noir avec chaîne, mitaines, genouillère, high-tops blanc / sarcelle / orange.
- **Palette :** `#C8302F` `#E9B22A` `#1FA7A8` `#F2702B` `#D9A53A` `#8D93A0` `#22202A` `#FFE45C`.
- **Expressions (`v3/02`) :** concentré, panique (par défaut), regard en arrière, rire nerveux, boost, sournois, trop remonté, KO.
- **Détails mécaniques (`v3/03`) :** manivelle, hublot et ressort, articulations, baskets, accessoires.
- **Rivaux possibles** (key art `v3/00`) : lapin à capuche, singe à cymbales, soldat punk.

## Animation (`v3/04` poses, `v3/06` à `v3/08` études)
- **Inclinaison :** 20° en course, 40° au sprint, presque à l'horizontale au boost. La tête passe toujours devant les hanches.
- **Course normale (8 images) :** la manivelle tourne de +45° par image (un tour par cycle), la mâchoire claque sur les images « down », la tête et l'écharpe suivent avec une image de retard.
- **Sprint de panique (6 images) :** bras désynchronisés, genoux presque à l'envers, manivelle floue qui vibre, étincelles.
- **Saut :** anticipation (ressort comprimé) → impulsion → sommet → impact (squash, vis) → récupération (tremblement).
- **Boost :** recul, jet de vapeur, image étirée (smear), pas titubants.
- **Glissade :** hanche en métal qui étincelle, main qui traîne.
- **Élimination :** vrille → image figée → pièces qui volent → ressort qui jaillit du crâne → la manivelle se dévide.
- **Animation secondaire permanente :** manivelle, ressort, tête et antenne, écharpe, franges et chaîne, articulations. Le tableau par état est dans le document.

## Matériaux (`v3/05`)
- Tôle lithographiée, laiton, acier, plastique, caoutchouc, textile, aérosol, rouille.
- Usure en 5 niveaux : KRANK est entre 3 et 4, le décor entre 3 et 5.
- Chaque matière est testée sous trois lumières : jour, néon, alarme.

## Maps : habillage des sections V6 existantes (géométrie inchangée)
| Concept | Section V6 | Planches |
|---|---|---|
| Toits néon | Toits + galeries | `v3/10` (ambiance), `v3/11` (vue de jeu) |
| La Fonderie (usine de jouets squattée) | Cascade (4 rampes) | `v3/12`, `v3/13` |
| Le Chantier (gratte-ciel en construction) | Canyon + poutre suspendue | `v3/14`, `v3/15` |

- **Kit d'éléments urbains :** `v3/09`.
- **Règles d'habillage :**
  - Le chemin jouable est la bande la plus contrastée de l'écran.
  - Quatre plans de parallaxe, et le premier plan ne cache jamais un obstacle.
  - Les mécanismes gardent leur forme et leur code couleur.

## Panique (`v3/16`)
| État | Lumière / couleur | Effets |
|---|---|---|
| Course normale | Jour chaud, ciel cyan | Cadre droit |
| Accélération | Golden hour | Traits de vitesse, cadre penché de 3° |
| Danger | Ombres magenta et violettes, gyrophares | Cadre penché de 6°, onomatopées peintes, regard en arrière |
| Panique max | Rouge et noir, contre-jour cyan | Aberration rouge/cyan, vignette, cadre penché de 10°, flou, membres désordonnés |

## Écarts connus dans les planches générées
- La key art (`v3/00`) et la planche de panique (`v3/16`) montrent une **clé papillon** et d'autres baskets.
- **C'est le turnaround qui fait référence.**

## À valider
1. KRANK selon le turnaround.
2. Tin City et le broyeur comme menace.
3. Les trois quartiers sur les sections V6.
4. Un seul jouet en quatre coloris, ou quatre jouets différents.

## Toujours valable
- **Musique :** funk / breakbeat / punk énergique, de 140 à 175 BPM. Elle monte avec la panique.
- **Sons à ajouter :** cliquetis de manivelle, claquement de mâchoire, vapeur.
- **Juice :** traînées de vitesse, screen shake, ralenti à l'élimination, hit stop + flash, particules (vis, étincelles, vapeur), vignette rouge.
