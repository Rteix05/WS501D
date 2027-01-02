# Journal IA — direction artistique

Ce journal trace l'usage de l'IA sur la DA du projet, pour la transparence de la SAÉ.
Il note, étape par étape, la demande de l'équipe, ce que l'IA a produit, les prompts clés, les problèmes rencontrés et la décision de l'équipe.

Toutes les entrées datent du **12/11/2026**.

## Outils utilisés
- **Claude Code** (modèle Claude Opus 5.5) : réflexion de DA, textes, document HTML `docs/moodboard/panique-mecanique.html`, mise à jour de `docs/MOODBOARD.md` et `CLAUDE.md`.
- **Figma AI `generate_image`** : toutes les illustrations.
  - Modèle par défaut : `gpt-image-2.5-flare`.
  - Modèle de secours : `gemini-3.1-flash-image` (rendu plus plat).
- **Où trouver les images :**
  - `docs/moodboard/v3/` : piste « Tin City », archivée ;
  - `docs/moodboard/v5/` : planches en cours ;
  - fichier Figma du projet : frames 275:x, 279:x, 283:x, 285:x, 289:x, 292:x.
- **Document publié :** https://claude.ai/artifact/FNAXs25Z4rSNkWT6tQM36u (privé).

---

## Entrée 1 — V2 : moodboard en croquis SVG

**Demande de l'équipe**
- Reprendre le moodboard depuis le début, avec une DA Jet Set Radio centrée sur la panique et un héros jouet mécanique à manivelle, en s'inspirant de la piste B.
- Citation : « Je veux une DA qui soit fun, déjantée, mais aussi stressante. »

**Ce que l'IA a produit**
- Une page HTML avec des persos dessinés en SVG : 3 pistes d'univers, palettes, matières, 3 pistes de héros, le héros « KRANK », ses expressions et une démo interactive de « jauge de panique ».
- Pas de génération d'image.

**Prompts principaux**
- Aucun : tout était dessiné en code (SVG/CSS).

**Problèmes et corrections**
- Aucune référence visuelle n'était jointe au message de l'équipe. La planche s'est basée sur la piste B et les maquettes B4.

**Décision de l'équipe**
- **Rejeté** : « les personnages font trop cartoon enfantin, les dessins sont trop simplistes ».

---

## Entrée 2 — V3 : Sunset Overdrive et SpeedRunners

**Demande de l'équipe**
- Un vrai document de DA de jeu commercial. Sunset Overdrive pour la richesse graphique, SpeedRunners pour les corps et l'animation. Un jouet mécanique adulte, pas une mascotte.
- Citation : « présente de vraies planches de concept art […] plutôt que d'essayer de dessiner tout le jeu avec quelques formes CSS/SVG. »

**Ce que l'IA a produit** (17 planches, `docs/moodboard/v3/`)
- Personnage :
  - turnaround de KRANK, expressions, détails mécaniques ;
  - poses, 3 études d'animation (course, saut/boost, glissade/chute) ;
  - matériaux.
- Monde et ambiance :
  - key art ;
  - planche d'éléments urbains ;
  - 3 maps (Toits néon, Fonderie, Chantier) en vue d'ambiance et en vue de jeu ;
  - planche de panique en 4 états.

**Prompts principaux**
```text
Professional AAA video game character design turnaround sheet, stylized punk cartoon style with hand-painted textures and crisp cel-shading, exaggerated but controlled proportions, mature and edgy, not childish. [...]
Character "KRANK": an adult-proportioned wind-up mechanical toy who is a street runner. Lanky athletic build about 6.5 heads tall [...] Body built from riveted lithographed tin plates painted cherry red [...] paint chipped and scratched showing bare steel, dents, rust spots [...] A large brass wind-up crank sticks out of the upper back, L-shaped, wrapped in black grip tape with a BMX handlebar grip and colorful tassels [...] hinged mechanical lower jaw full of chunky steel teeth like a chattering-teeth toy [...]
Layout left to right: FRONT, SIDE PROFILE, BACK, THREE-QUARTER, SILHOUETTE.
```
```text
Professional 2D game animation study sheet, RUN CYCLE breakdown [...] thin arc guide lines drawn in red showing the paths of the head, hand, foot and crank tip [...]
Top strip "NORMAL RUN - 8 frames": CONTACT, DOWN (squash, jaw clacks shut), PASSING, UP [...] crank rotating a quarter turn each frame [...]
Bottom strip "MAX SPEED PANIC SPRINT - 6 frames": [...] legs over-extended and almost bending the wrong way [...]
```
```text
In-game screenshot mockup of a 2D side-scrolling racing platformer, strict side view [...]
Level "NEON ROOFTOPS": the running path is a continuous chain of rooftops with gentle wavy slopes, a low hurdle, a low duct to slide under, a small gap and a wide chasm with a hanging neon sign as a grapple point [...]
```

**Problèmes et corrections**
- **Dérive du perso :** sur la key art et la planche de panique, KRANK a une clé papillon au lieu de la manivelle BMX, d'autres baskets et pas de hublot. C'est signalé dans le document, et le turnaround reste la référence.
- Sunset Overdrive et SpeedRunners sont cités comme des références de principes. Aucune image de ces jeux n'est reproduite.

**Décision de l'équipe**
- **Accepté comme base**, puis remplacé par l'histoire de Clic (entrée 3). Les maps « Tin City » sont archivées.

---

## Entrée 3 — V4 : l'histoire de Clic

**Demande de l'équipe**
- Intégrer le storytelling : un jouet à manivelle oublié dans une chambre fuit le carton des dons à travers la maison avant l'aube, avec 1 niveau par pièce.
- En cours de route : « pas de look simple et rond, tu peux garder le type de corps qu'il y avait avant ».

**Ce que l'IA a produit** (8 planches, dossier v4 supprimé depuis)
- Key art dans la chambre, storyboard BD en 6 cases.
- 4 niveaux en vue de jeu : bac à jouets, couloir, cuisine, jardin.
- Panique dans le couloir.
- Concept smartphone : jauge et radar.

**Prompts principaux**
```text
Comic book page, six panels, bold flat colors with halftone dot shading, hard black shadows, thick ink outlines [...]
Panel 1: night, a teenager's bedroom, two parents filling a cardboard box marked "DONS", caption "Ce soir, on trie tout." Panel 2: inside a dusty toy bin, Clic lying motionless [...] Panel 3: extreme close-up of the brass crank starting to turn by itself, big "KRRRK" [...] Panel 6: dawn light at the window [...] "...clic."
```

**Problèmes et corrections**
- Un premier turnaround « Clic rond » a été généré, puis abandonné. Les 4 générations suivantes ont été annulées en cours de route : si l'une a abouti, son image peut être restée dans Figma.
- **Vraie marque :** « Whiskas » est apparu sur la gamelle de la cuisine. Corrigé en V5 (« MIAOU »).
- **Titre inventé « TIN HEARTS »** sur la planche smartphone. C'est le nom d'un vrai jeu : planche supprimée.

**Décision de l'équipe**
- **Histoire acceptée**, avec le corps de KRANK pour Clic.

---

## Entrée 4 — Correction : le smartphone est une manette

**Demande de l'équipe**
- « Le téléphone sert à utiliser le grappin, à sauter et à glisser. Éventuellement, on pourrait rajouter un bouton manivelle. »

**Ce que l'IA a produit**
- Une planche de manette en paysage : joystick, SAUT, GRAPPIN, GLISSE, et MANIVELLE en option. Elle est calquée sur `serveur-manettes/public/index.html`, sans modifier le code.

**Prompts principaux**
```text
Video game UI concept art board: a smartphone used as a GAMEPAD controller [...] one smartphone in LANDSCAPE orientation [...] Left half: a virtual joystick [...] label "BOUGER". Right half: four big chunky touch buttons [...] "SAUT" [...] "GRAPPIN" [...] "GLISSE" [...] and "MANIVELLE" (brass round button shaped like an L-shaped wind-up crank [...] marked "option") [...]
```

**Problèmes et corrections**
- La première idée (jauge et radar sur le téléphone) ne correspondait pas à l'usage voulu. Elle a été remplacée.

**Décision de l'équipe**
- **Accepté.** Reste à décider : est-ce que MANIVELLE remplace BOOST ?

---

## Entrée 5 — V5 : DA juicy et clé papillon

**Demande de l'équipe**
- Prendre la clé papillon, et sortir d'un rendu jugé trop apocalyptique.
- Citation : « ta DA penche un peu trop vers l'univers apocalyptique type Fallout, pense à bien garder cette DA juicy qu'on retrouve dans Sunset Overdrive ou encore Saints Row. »

**Ce que l'IA a produit** (16 planches, `docs/moodboard/v5/` 00 à 21)
- Personnage :
  - key art, turnaround, expressions, mécanique ;
  - poses, 3 études d'animation (dont la panne sèche) ;
  - matériaux.
- Le reste : storyboard, 4 niveaux, panique, manette avec un bouton en clé papillon.

**Prompts principaux**
```text
Professional AAA video game character design turnaround sheet. Style: vibrant, juicy stylized cartoon like a colorful over-the-top open-world action game: candy-bright saturated colors, glossy clean cel-shading with crisp highlights and colored shadows, playful pop-art energy, fun and punchy. NOT gritty, NOT post-apocalyptic, no rust, no grime [...]
Character "CLIC": a lanky wind-up tin toy with adult proportions (about 6.5 heads tall) [...] Glossy candy-red lithographed tin head shaped like a box with a hinged chattering-teeth jaw full of big bright white teeth, small glowing yellow round eyes, bent antenna with a red ball tip. Glossy red tin chest with a round glass porthole showing a shiny coiled spring [...] cropped sunny-yellow bomber jacket [...] bright teal knitted scarf [...] oversized white/teal/orange high-top sneakers. A LARGE SHINY GOLD BUTTERFLY WIND-UP KEY with two rounded wings sticks out of the middle of his back [...]
```
```text
In-game screenshot mockup of a 2D side-scrolling platformer, strict side view, 16:9, toy scale. Style: vibrant, juicy [...] No real brand names anywhere.
Level 3 "LA CUISINE" [...] a cat food bowl labeled "MIAOU" [...] A round black robot vacuum cleaner with a glowing red eye and cartoon angry eyebrows chases the runner [...] a kid's drawing of a red robot titled "Mon héros". Microwave clock showing 05:12 [...]
```

**Problèmes et corrections**
- Une génération a échoué (manette) et a été relancée avec un prompt plus court.
- Sur la key art, les parents sourient : c'est moins menaçant que prévu. C'est signalé à l'équipe.

**Décision de l'équipe**
- **Accepté.** C'est la DA de référence.

---

## Entrée 6 — Maps solo et multi, 3 nouveaux persos

**Demande de l'équipe**
- « Commence à travailler les maps, et fais 3 autres persos qui diffèrent mais qui restent des jouets mécaniques. Les maps doivent être des lignes droites pour le mode solo, la loop on la gardera pour le mode multi. »

**Ce que l'IA a produit**
- 3 persos : Kwak (canard), Pirouette (danseuse de boîte à musique), Badaboum (singe à cymbales).
- 4 plans de niveaux solo en ligne droite.
- 1 plan de la boucle multi (la carte V6 habillée en maison).

**Prompts principaux**
```text
AAA game character turnaround sheet, vibrant juicy glossy cartoon style, candy-bright colors, clean cel-shading, not gritty [...]
Character "KWAK": a vintage wind-up tin toy duck as a cocky street racer. Glossy electric-blue tin body with printed feathers, big orange tin beak, small round orange sunglasses, white puffer vest with blue stripes, gold chain, backwards blue cap, big flat orange webbed feet on tiny roller wheels [...] a big shiny gold wind-up key on his side.
```
```text
AAA game character turnaround sheet [...] Character "PIROUETTE": an adult music-box dancer toy turned punk roller-derby racer, slim and tall. Glossy porcelain-white toy face [...] glossy magenta bob hairdo, visible gold pivot joints [...] On her back, a round gold music-box mechanism with a big shiny gold butterfly wind-up key.
```
```text
Level design overview for a 2D side-scrolling platformer: one long horizontal side-view panorama of an entire LINEAR level from START on the left to FINISH on the right, with numbered section labels 1 to 6 above the path and a thin dotted line showing the running route [...]
Level 1 "LE BAC À JOUETS": 1 START inside a big plastic toy bin among plush toys; 2 jumps across giant LEGO-like bricks; 3 slide under a low bridge of dominoes; 4 first grapple: a hook on a hanging toy plane mobile over a gap; 5 boost strip on an orange toy race-car track; 6 FINISH at the half-open bedroom door [...]
```
```text
Level design map for a 4-player racing platformer, a cutaway side view of a whole family house like a dollhouse, showing one continuous LOOP race track [...] 1 TOP SHELVES [...] 2 UNDER THE BED [...] 3 THE STAIRCASE: four zigzag ramps [...] 4 THE KITCHEN: a risky high path [...] or a longer low path [...] 5 THE GAP [...] hanging ladle as a grapple beam. 6 THE TUBE [...] a vacuum-cleaner hose tube that carries the racers back up to the start.
```

**Problèmes et corrections**
- **Échecs en parallèle :** 4 générations lancées en même temps ont toutes échoué. Depuis, on les envoie une par une.
- **Bascule sur gemini :** le modèle par défaut est resté en panne pour Pirouette, Badaboum et les maps. Elles ont été faites avec `gemini-3.1-flash-image`, au rendu plus plat.
- **Coureur humain sur les plans :** sur les 4 plans solo, le coureur dessiné est un enfant humain, et la boucle multi montre des voitures. C'est signalé dans le document, et ces plans sont à régénérer.

**Décision de l'équipe**
- **Maps : structure acceptée** (solo en ligne droite, boucle en multi).
- **Persos : rejetés tels quels.** Ils sont jugés pas assez détaillés ni articulés (voir l'entrée 7).

---

## Entrée 7 — Refonte des 3 persos, astronaute Cosmo, manivelle sur le côté du téléphone

**Demande de l'équipe**
- « Les personnages en plus doivent être autant détaillés que le J1, articulés et cohérents. Fais des jouets qui seraient cohérents avec une manivelle, comme une sorte d'astronaute style Buzz l'Éclair. »
- Proposition du prof pour la manette : une manivelle sur un côté du téléphone, chargée par un geste de haut en bas. Si la jauge n'est pas chargée, on devient très lent. Si elle est surchargée, la manivelle se dérègle et le perso devient dur à contrôler.

**Ce que l'IA a produit**
- Une gamme de jouets qui partagent la même construction : corps de 6,5 têtes en tôle rivetée, tiges chromées, rotules dorées, hublot à ressort, clé papillon dans le dos.
  - **Cosmo** : astronaute en tôle rétro, design original (blanc et orange, casque bocal, jetpack qui porte la clé). Il remplace Pirouette.
  - **Kwak** et **Badaboum** sont refaits au niveau de détail de Clic.
- Une planche « line-up » des 4 jouets, avec leurs silhouettes en course.
- Une planche de la manette avec la bande-manivelle sur le bord droit et la jauge en 3 zones (`v5/22-manette-manivelle.jpg`), plus un tableau des effets de chaque zone dans le document (section 07).
- Pirouette (`v5/31`) et l'ancienne manette (`v5/21`) sont retirées du document et du dépôt.

**Prompts principaux**
```text
Professional AAA video game character design turnaround sheet. Style: vibrant, juicy stylized cartoon [...] rich detail. NOT gritty, no rust, not a baby mascot [...]
Character "COSMO": an original retro 1950s wind-up tin toy ASTRONAUT, a heroic space-ranger action figure turned street racer. Lanky adult proportions (6.5 heads), articulated like a toy: glossy white and tangerine-orange lithographed tin spacesuit plates with rivets [...] chrome steel rod limbs with shiny gold ball joints [...] Big clear glass fishbowl helmet with a gold rim and two small antennas; inside, a tin robot face [...] glowing cyan eyes. Chest control panel [...] round porthole showing a shiny coiled spring. A compact tin jetpack [...] and a LARGE SHINY GOLD BUTTERFLY WIND-UP KEY coming out of the jetpack. [...] cropped bright cyan bomber jacket [...] star-pattern scarf, oversized white and orange space sneakers [...]
```
```text
[...] Character "KWAK": a vintage wind-up tin toy DUCK built as an articulated action figure and street racer. Lanky adult proportions (6.5 heads) [...] glossy electric-blue lithographed tin body plates [...] chrome steel rod arms and legs with shiny gold ball joints [...] big glossy orange hinged beak that clacks open and shut on gold pivots [...] Chest porthole [...] A LARGE SHINY GOLD BUTTERFLY WIND-UP KEY in the middle of his back [...]
```
```text
[...] Character "BADABOUM": a vintage wind-up tin toy cymbal MONKEY built as an articulated action figure and street drummer. Lanky adult proportions (6.5 heads) with long arms [...] glossy lime-green lithographed tin body plates [...] hinged jaw with a huge toothy grin on gold pivots [...] red fez [...] Two big shiny gold cymbals mounted on his tin hands on little hinges. A LARGE SHINY GOLD BUTTERFLY WIND-UP KEY [...]
```
```text
Game UI concept board: a smartphone in LANDSCAPE orientation used as a game controller [...] left side a round glossy red and gold joystick labeled "BOUGER". Center-right: three chunky glossy buttons "SAUT" [...] "GRAPPIN" [...] "GLISSE" [...] Along the RIGHT EDGE of the screen, a tall vertical ribbed gold strip shaped like a crank gear rack labeled "MANIVELLE", with big downward arrows showing a thumb swipe from top to bottom. Next to it a vertical wind-up gauge [...] bottom red zone "VIDE · TRÈS LENT", middle green zone "OK", top violet zone with sparks "SURCHARGE · DÉRÉGLÉ" [...]
```

**Problèmes et corrections**
- **Buzz l'Éclair :** on ne copie pas le perso (propriété de Pixar). Cosmo reprend l'archétype du jouet astronaute, avec ses propres couleurs et sa propre forme.
- **Silhouette de Cosmo :** sa clé papillon est peu visible en noir. À vérifier.
- **Line-up :** les proportions sont plus trapues que sur les fiches, et les baskets de Clic portent une virgule qui rappelle un logo de marque. Les fiches individuelles font référence.
- **Manette :** l'icône du grappin est une ancre au lieu d'un crochet.
- **Mécanique de la manivelle :** c'est une proposition de gameplay. Elle n'est pas codée, et la version borne (sans téléphone) reste à définir.

**Décision de l'équipe**
- **En attente de validation.**

---

## Entrée 8 — Exploration de la tête de Clic

**Demande de l'équipe**
- « Revois la tête de Clic. »

**Ce que l'IA a produit**
- Une planche de 8 têtes possibles sur le même cou et le même col (`v5/35-clic-tetes.jpg`), ajoutée au chapitre de Clic dans le document.
- Recommandation : la n° 2 (boîte haute inclinée, paupières et sourcils en tôle), avec l'antenne de la n° 1.

**Prompt principal**
```text
Character HEAD EXPLORATION sheet for a video game protagonist, 8 numbered head options in a 4x2 grid [...] vibrant, juicy stylized cartoon [...] CLIC, a wind-up tin toy street racer: glossy candy-red lithographed tin, gold rivets and gold hinge pivots, a hinged chattering-teeth jaw [...] Every option keeps the red tin and a mechanical jaw, but changes the head design: 1 CURRENT box head [...] 2 TALLER TILTED BOX with big expressive round eyes behind sliding tin eyelids and tin eyebrow plates [...] 3 ROUNDED DOME [...] 4 OLD TV HEAD [...] 5 BUCKET HEAD [...] 6 HOODED [...] 7 CAP & SMIRK [...] 8 TRAPEZOID JAW-FIRST head [...]
```

**Problèmes et corrections**
- Aucun pour l'instant. Quand une tête sera choisie, il faudra refaire le turnaround et les expressions de Clic avec cette tête.

**Décision de l'équipe**
- **Tête n° 6 (capuche) choisie.** Voir l'entrée 9.

---

## Entrée 9 — Clic à capuche

**Demande de l'équipe**
- « Prends la 6 pour Clic. »

**Ce que l'IA a produit**
- Un nouveau turnaround (`v5/01b-turnaround-capuche.jpg`), de nouvelles expressions (`v5/02b-expressions-capuche.jpg`) et une nouvelle ligne des 4 jouets (`v5/34-lineup.jpg`).
- Adaptations pour garder la silhouette lisible :
  - le sweat se porte sous le bomber ;
  - l'antenne passe à travers la capuche ;
  - la clé sort par un trou dans le dos ;
  - l'écharpe est retirée : les cordons de la capuche la remplacent.

**Prompt principal**
```text
[...] Character "CLIC": a lanky wind-up tin toy street racer [...] HEAD: a glossy candy-red tin box head worn inside a tight teal knitted HOODIE HOOD with a white lightning bolt on the side; in the shadow of the hood only two glowing yellow eyes are visible, and below them a big hinged chattering-teeth steel jaw with bright white teeth sticks out of the hood on gold pivots; a thin antenna with a red ball tip pokes out through a small hole in the top of the hood; long teal hoodie drawstrings [...] teal hoodie worn under a cropped sunny-yellow bomber jacket [...] sneakers without any brand logo. A LARGE SHINY GOLD BUTTERFLY WIND-UP KEY comes out of the middle of his back through a hole in the bomber and the hoodie [...]
```

**Problèmes et corrections**
- Ligne des 4 jouets : la silhouette noire de Clic a des roulettes par erreur, et une petite marque en forme de virgule reste sur une basket.
- La key art, les poses, les études d'animation, la panique, le storyboard et les vues en jeu montrent encore l'ancienne tête : ils sont à refaire.

**Décision de l'équipe**
- Tête validée. Les planches restantes sont à refaire.

---

## Entrée 10 — Maquettage Figma et plans solo refaits

**Demande de l'équipe**
- « Passe au maquettage Figma : Personnages, Maps, Moodboard, Charte graphique. Fais bien toutes les maps solo, le multijoueur plus tard. »

**Ce que l'IA a produit**
- 4 plans de parcours solo refaits avec Clic à capuche (`v5/40` à `43`), à la place des plans qui montraient un enfant humain.
- 4 pages Figma construites par script (outil `use_figma`) : « DA — Moodboard », « DA — Personnages », « DA — Maps solo », « DA — Charte graphique ».
- Dans Figma : deux composants (« Étape de parcours », « Nuance ») et 24 styles (couleurs et textes, dossier « DA »).
- Les textes, nuanciers, boutons et jauges des pages sont des calques Figma modifiables. Seules les illustrations sont des images générées.

**Prompt principal (plan d'un niveau)**
```text
Level design overview for a 2D side-scrolling platformer: one long horizontal strict side-view panorama of an entire LINEAR level from START on the left to FINISH on the right, with six numbered round markers [...] toy scale [...] No humans anywhere. The only character, drawn small at each numbered step, is CLIC, a 20 cm lanky wind-up tin toy: red tin head hidden inside a teal knitted hoodie hood [...] Level 3, a colorful retro family kitchen at night [...] 1 START on glossy checkered floor tiles, chased from the left by a round black robot vacuum [...] 6 [...] FINISH at the pet flap [...]
```

**Problèmes et corrections**
- Deux scripts Figma ont échoué au premier essai (une apostrophe mal fermée, une propriété interdite). Ils ont été corrigés et relancés après nettoyage.
- Les vues « en jeu » et les planches d'animation montrent encore l'ancienne tête de Clic.

**Décision de l'équipe**
- **En attente de relecture des pages Figma.**

---

## Entrée 11 — Écrans du jeu en SVG et CSS

**Demande de l'équipe**
- « Refais les écrans titres etc., et commence à refaire en SVG / CSS tout ce que tu as fait. »

**Ce que l'IA a produit**
- 5 écrans de 1920 × 1080 dessinés en SVG, sans image générée : titre, choix du jouet, en jeu, panne sèche, niveau terminé.
- Un kit vectoriel : Clic de face, Clic en course de profil, la clé papillon, les têtes des 4 jouets.
- Les fichiers sont dans `docs/ecrans/`. Ils sont produits par le script `build.py` (Python), écrit par l'IA.
- Une page de galerie avec des animations CSS (clé qui tourne, mâchoire qui claque, texte qui clignote).
- Les 6 SVG sont importés dans Figma, page « DA — Écrans », en calques modifiables.

**Prompts**
- Aucune génération d'image : tout est du code SVG écrit par Claude Code.

**Problèmes et corrections**
- Les dessins vectoriels sont plus simples que les planches de concept art.
- Seul Clic est dessiné en entier. Kwak, Badaboum et Cosmo n'ont que leur tête.
- Les décors des niveaux ne sont pas encore convertis, sauf un début pour le bac à jouets.

**Décision de l'équipe**
- **Rejeté** : « tu as recommencé à faire du pas détaillé ». Voir l'entrée 12.

---

## Entrée 12 — Vectorisation des planches (SVG détaillés)

**Demande de l'équipe**
- « Garde l'aspect travaillé qu'on avait juste avant. Ce n'est pas parce que tu fais du SVG que tu dois refaire des designs cartoon pas détaillés. »

**Ce que l'IA a produit**
- Changement de méthode : les personnages et les décors ne sont plus dessinés à la main en SVG. Les planches de concept art validées sont **vectorisées** avec l'outil open source `vtracer` (installé avec l'accord de l'équipe).
- 3 nouvelles planches générées (Figma AI) pour avoir des sources propres : les 6 poses de Clic à capuche sur fond blanc, le décor de l'écran titre, le décor du niveau 1.
- `docs/ecrans/vectoriser.py` : découpe, détourage et vectorisation. Résultat dans `docs/ecrans/vecteurs/` (11 personnages, 2 décors).
- `docs/ecrans/build.py` : recompose les 5 écrans et le kit avec ces vecteurs. L'interface reste dessinée en SVG.
- La page Figma « DA — Écrans » est mise à jour avec les nouveaux écrans.

**Prompt principal (poses de Clic)**
```text
AAA game character pose sheet on a plain flat pure white background, no text, no labels [...] 6 full-body poses [...] strict SIDE VIEW facing right [...] Character CLIC [...] teal knitted hoodie hood [...] LARGE SHINY GOLD BUTTERFLY WIND-UP KEY [...] Poses: 1 RUN, 2 PANIC SPRINT, 3 JUMP, 4 SLIDE, 5 LOOKING BACK IN TERROR while running, 6 OUT OF POWER
```

**Problèmes et corrections**
- Premier réglage trop lourd (2 Mo par personnage) : allégé à environ 600 Ko.
- Le fond quadrillé des fiches laissait des morceaux de grille : détourage corrigé.
- Le décor du titre contient une basket avec une virgule de marque : elle est cachée sous le menu, mais reste dans `vecteurs/fond-titre.svg`.
- Il reste de petites zones blanches entre les jambes de Kwak et de Badaboum (invisibles sur fond clair).
- Les vecteurs sont des tracés automatiques : ils ne sont pas découpés en pièces animables.

**Décision de l'équipe**
- **En attente de relecture.**

---

## Entrée 13 — Titre OUT!, 2,5D, décors des niveaux 2 à 4

**Demande de l'équipe**
- « On garde bien OUT! en titre. Génère, d'ailleurs on va faire de la 2,5D, donc décors et personnages 3D qu'on fera plus tard. Fais le Figma. »

**Ce que l'IA a produit**
- 3 décors générés (Figma AI), sans personnage : le couloir, la cuisine, le jardin. Ils sont vectorisés dans `docs/ecrans/vecteurs/`.
- 9 écrans : titre OUT!, choix du jouet, un écran de jeu par niveau (4), panne, score, kit.
- Figma : page « DA — Écrans » refaite avec les 9 écrans. Le titre OUT! est reporté sur les pages Charte graphique et Moodboard. Sur la page Maps solo, les anciennes vues en jeu sont remplacées par les nouveaux décors.

**Prompt principal (décor d'un niveau)**
```text
2.5D side-scrolling platformer level BACKGROUND, strict side view with real depth (foreground, playable plane, background), 16:9, no characters, no HUD, no text [...] Level "the kitchen" [...] a continuous running path from left to right: glossy checkered floor tiles, a wooden chair with rungs to climb, a long kitchen counter [...] a red pop-up toaster [...] a pet flap in the back door on the right glowing with dawn light [...]
```

**Problèmes et corrections**
- Le titre « OUT! » débordait de sa plaque : corrigé.
- Le décor du jardin pèse 4,5 Mo une fois vectorisé (beaucoup de feuillage).

**Décision de l'équipe**
- **Décidé :** le jeu s'appelle OUT! et sera en 2,5D. Les décors et les personnages seront refaits en 3D plus tard ; ces planches servent de référence.

---

## Entrée 14 — Nouveau Cosmo (13/11/2026)

**Demande de l'équipe**
- « Revois le chara design de Cosmo », avec une image de référence (une figurine d'alien de Toy Story déguisé en Buzz l'Éclair) et la consigne « fais-lui des jambes classiques ».

**Ce que l'IA a produit**
- Une nouvelle fiche de Cosmo (`v5/33-cosmo.jpg`, source `docs/ecrans/sources/cosmo.png`) : petit extraterrestre-jouet en combinaison d'astronaute, avec de vraies jambes.
- Sa version vectorisée (`docs/ecrans/vecteurs/cosmo-34.svg`), les écrans « Choix du jouet » et « Kit » refaits, et les pages Figma « DA — Personnages » et « DA — Écrans » mises à jour.

**Prompt principal**
```text
[...] Character "COSMO": an ORIGINAL little alien wind-up toy dressed as a space ranger (original design, not based on any existing character). Big rounded glossy lilac-purple alien head, TWO large round expressive eyes with sliding eyelids, a wide cocky smile, two small pointed tangerine-orange ear fins, one short antenna ending in a small gold star [...] white and tangerine-orange toy space suit with cyan trim [...] REGULAR FULL LEGS: two normal sturdy suit legs with knee joints and chunky white and orange space boots [...] jetpack [...] LARGE SHINY GOLD BUTTERFLY WIND-UP KEY [...] about 4 heads tall [...]
```

**Problèmes et corrections**
- La référence est un personnage de Pixar : on ne le copie pas. Cosmo a deux yeux au lieu de trois, une peau lilas, et une combinaison blanche et orange.
- Cosmo est maintenant plus trapu (4 têtes) que les trois autres jouets (6,5 têtes).
- La planche « ligne des 4 jouets » montre encore l'ancien Cosmo.

**Décision de l'équipe**
- **En attente de relecture.**

---

## Entrée 15 — Niveau 1 : plan de level design de la chambre dans Blender (20/11/2026)

**Demande de l'équipe**
- Construire la chambre d'enfant en 3D dans Blender (référence : la chambre d'Andy dans Toy Story, et deux images de chambres). Puis la penser comme un vrai niveau de plateforme, avec un plan de level design avant toute décoration.

**Ce que l'IA a produit**
- Un blockout complet de la chambre, construit en Python via MCP for Blender (Claude). Il comprend l'architecture, le mobilier, les objets de gameplay, des dalles colorées par palier, 4 chemins annotés, des figurines de Clic à l'échelle, des lumières et 7 caméras.
- Le document `docs/niveaux/N1-CHAMBRE-LD.md`, les rendus dans `docs/niveaux/n1-chambre/` et la scène `blender/N1_chambre_LD_v1.blend`.

**Prompt principal**
```text
Je veux maintenant que tu réfléchisses à la chambre comme un véritable niveau de jeu vidéo de plateforme. [...] Lecture spatiale [...] progression verticale [...] chemins et alternatives [...] Avant de détailler davantage la décoration, établis un véritable plan de level design. [...]
```

**Problèmes et corrections**
- Le jeu est en 2,5D : les objets doivent croiser le couloir de jeu. Le mur du fond et les profondeurs du mobilier ont été réglés en conséquence.
- Une chaise tournée de profil bloquait le passage avec son dossier : elle a été tournée vers la caméra.
- Depuis la caméra de jeu, le dessous du lit est caché : une caméra rasante a été ajoutée.
- La façade du tiroir masquait la plateforme : on se tient maintenant sur le haut de la façade.
- On ne recopie pas le papier peint à nuages de la chambre d'Andy : on garde la DA V5 (bleu nuit, LED violette).

**Décision de l'équipe**
- **En attente de validation** (voir la section 9 du document).

---

## Entrée 16 — Chambre (détails, mood) puis couloir dans Blender (20/11/2026)

**Demande de l'équipe**
- Ajouter du désordre dans la moitié vide de la chambre, détailler les posters et refaire la chaise de bureau (les roues surtout).
- Assombrir l'ambiance pour retrouver le mood des maquettes Figma : LEDs colorées, lumières tamisées.
- Après le crash de la session partagée, remettre les modifications, mais pas le tracé du parcours ni les annotations.
- Construire la zone suivante : le couloir.

**Ce que l'IA a produit**
- Collections `35_DECOR_ZONE_AVANT`, `22_POSTERS_DETAIL` (5 illustrations originales faites avec Pillow, textures dans `docs/niveaux/n1-chambre/textures/`) et `81_LUMIERES_LED_MOOD`, plus une chaise de 100 pièces.
- Le couloir (`N2_COULOIR`) et sa fiche `docs/niveaux/N2-COULOIR-LD.md`.

**Problèmes et corrections**
- Les posters s'affichaient en aplat : les UV manquaient. Corrigé.
- Le premier réglage du mood était trop sombre (noirs écrasés). La lumière de remplissage indigo a été remontée.
- Après le crash, 61 objets manquaient. Ils ont été réimportés depuis `blender/N1_chambre_LD_v1.blend`. Le parcours et les annotations ont ensuite été retirés à la demande de l'équipe.
- Dans le couloir, les balustres de la rampe masquaient l'escalier : il y en a moitié moins, et ils sont plus fins. Les chaussures ressemblaient à des coussins : elles ont été refaites.

**Décision de l'équipe**
- **En attente de validation.**

---

## Entrée 17 — Bande-annonce d'avancement (22/11/2026)

**Demande de l'équipe**
- Une vidéo d'environ 30 s façon bande-annonce, avec les persos et la map de `blender/`.
- Citation : « au départ ils sortent du bac à jouet, puis l'aspirateur se met à les poursuivre, tu leur fais faire différentes actions comme double saut grappin et slide […] à la fin l'aspirateur meurt (un objet de la map lui tombe dessus) et les 3 font des emotes et on a un écran de fin où les 3 personnages courent dans la maison et l'aspirateur derrière eux ».

**Ce que l'IA a produit**
- `docs/trailer/OUT_bande-annonce_avancement.mp4` : 30 s, 1920×1080, 24 i/s, avec musique et bruitages.
- Les scripts pour la refaire, dans `blender/trailer/` (voir le `README.md` du dossier) :
  - `build_trailer.py` construit la scène ;
  - `render_full.py` fait le rendu ;
  - `music.py` synthétise la bande-son ;
  - `compose.py` ajoute les titres.
- Le découpage en 8 plans :
  1. le bac ;
  2. le réveil de l'aspirateur ;
  3. les briques (double saut) et les dominos (glissade) ;
  4. sous le lit (le balai, que Banane esquive en glissant) ;
  5. le grappin sur le mobile d'avions ;
  6. l'aspiration, puis le **carton DONS** aspiré qui tombe sur l'aspirateur ;
  7. les emotes sur le carton (Gangnam, SixSeven, toupie sautée) ;
  8. l'écran de fin dans le couloir, avec le logo OUT!.

**Outils**
- Claude Code (Claude Opus 5.5) a piloté Blender 5.1 en ligne de commande, sur une **copie** de la session partagée : la session multijoueur n'a pas été modifiée.
- Animations : celles des GLB (Duck, Cosmo, Agent Banane, aspirateur), enchaînées en NLA. Les déplacements, les caméras et les effets sont calculés image par image.
- Musique : synthèse numpy, sans échantillon externe. Habillage : Pillow, avec les polices Bungee et Archivo (licence OFL) de l'écran titre.

**Problèmes et corrections**
- Les persos regardaient dans la mauvaise direction : l'import glTF met la racine en mode quaternion, et la rotation de correction était ignorée.
- L'aspirateur est noir (#050505) et devenait invisible dans la chambre de nuit. Sa coque a été éclaircie en anthracite brillant, avec une lumière de contour bleutée.
- Le tiroir ouvert de la commode est refermé **dans la copie seulement**, pour laisser tomber le carton. Les dalles de gameplay et les annotations sont masquées.
- La fumée en sphères transparentes faisait des « bulles » facettées. Elle est passée en boules opaques qui gonflent puis disparaissent.
- Le rendu prenait 15 s par image à cause de la synchronisation des ~2 000 objets. Il a été accéléré en mode animation, avec le mobilier du couloir masqué pour les plans de la chambre.
- **Retours de l'équipe sur la v1, corrigés en v2 :**
  - l'aspirateur traversait le coffre à jouets au début : il démarre maintenant à côté ;
  - il « reculait » à 11 s et à partir de 24 s : ses animations `Run`, `Walk` et `SpinCharge` contenaient une avancée de la coque qui revenait en arrière à chaque boucle. Ce déplacement est supprimé ;
  - les plans manquaient de variété : on passe de 10 à 19 plans (contre-plongées, très gros plan sur ses yeux, contrechamps, mouvement tournant, caméra à l'épaule, cadres inclinés).
- En corrigeant, on a vu que **l'aspirateur était démonté depuis le début** : le NLA remettait à 0 les canaux non animés, et ses yeux et sourcils étaient cachés dans la coque. Chaque animation reçoit désormais tous les canaux de la pièce, à leur valeur de repos.
- Les briques, la voiture RC et la boîte s'envolent maintenant au contact réel de l'aspirateur, et non plus à une image fixée à la main.

**Décision de l'équipe**
- **En attente de validation.**

---

## Entrée 18 — Niveau 3 : blockout de la cuisine dans Blender (26/11/2026)

**Demande de l'équipe**
- « On attaque la cuisine, niveau 3. On est en partagé : Ramo s'occupe des détails sur les pièces préexistantes. »

**Ce que l'IA a produit**
- La collection `N3_CUISINE` dans la session Blender partagée (environ 245 objets). Elle est construite par un script rejouable, `blender/niveaux/build_n3_cuisine.py`, qui ne supprime et ne reconstruit que cette collection.
- Le parcours suit la planche `v5/42` : damier et aspirateur → chaise et table → tiroirs à levier-cuillère → plan de travail → évier et grappin sur la poignée → grille-pain lanceur → chat et gamelle → chatière. On a 3 chemins et 3 clés secrètes.
- Les rendus de contrôle et la coupe annotée sont dans `docs/niveaux/n3-cuisine/`, le plan dans `docs/niveaux/N3-CUISINE-LD.md`.

**Outils**
- Claude Code (Claude Opus 5.5) pilote Blender 5.1 en direct (MCP Blender) dans la session multijoueur. Les annotations sont faites avec Pillow.

**Problèmes et corrections**
- Pour ne pas gêner Ramo, aucun objet N1/N2 n'est modifié. La cuisine **prolonge l'aperçu de cuisine du N2** au lieu de le remplacer.
- Le battant de la porte du N2, ouvert dans la cuisine, masquait le départ : la caméra 1 coupe tout ce qui est à moins de 1,95 m.
- Tiroirs : des façades vers la caméra étaient impossibles en 2,5D (le meuble est un bloc dans le couloir de jeu). Les tiroirs sont donc sur la **joue** du meuble, façades tournées vers le joueur, et forment un escalier.
- D'autres défauts ont été vus au rendu et corrigés : un trou noir sous l'évier (façades en cadre sans fond), du verre sombre et bruité (passé en transparence), des rayures du chat qui flottaient, le ciel qui dépassait du plafond, et les repères de gameplay visibles au rendu.

**Décision de l'équipe**
- **En attente de validation** (voir les points à valider dans `N3-CUISINE-LD.md`).

---

## Entrée 19 — Proto 2,5D : URP, caméra diorama, rythme et animations (26/11/2026)

**Demande de l'équipe**
- Prompt « développeur Unity senior, Game Feel » (résumé) :
  - ralentir le rythme ;
  - Animator en Blend Trees ;
  - saut avec anticipation et sommet flottant ;
  - glissade et grappin plus souples ;
  - animations procédurales ;
  - caméra « diorama » façon *Little Nightmares* (Cinemachine 3, Splines, profondeur de champ Bokeh) ;
  - grappin dans le TargetGroup, caméra d'emote, multijoueur ;
  - transparence du premier plan.
- Choix de l'équipe :
  - passer le projet en URP ;
  - garder la règle OUT! en versus ; en solo et en coop, des points de vie et un respawn ;
  - « les persos sont trop rapides, il faut des animations plus lentes et plus fluides » ;
  - « utiliser les animations intégrées des persos ».

**Ce que l'IA a produit** (Claude Code, piloté dans Unity par MCP)
- Le projet `anatidae-toolkit` est passé en URP :
  - 338 matériaux convertis ;
  - les 3 shaders de Cosmo réécrits en HLSL URP ;
  - une sauvegarde zip a été faite avant.
- La caméra Cinemachine 3 :
  - un rail Splines par pièce, généré automatiquement en reculant jusqu'au mur ;
  - un Composer avec un amorti en Y fort et une zone morte ;
  - un GroupFraming, une caméra d'emote, et la profondeur de champ réglée sur les jouets ;
  - le décor du premier plan s'efface en trame.
- Le rythme est passé en v6 (vitesses ×0,7, gravité ajustée) et les clips de Cosmo sont passés dans un Animator (Blend Trees).
- Du procédural (squash & stretch, buste, ressorts, IK des pieds) et les modes Solo / Coop / OUT!, avec le fil de remontage.
- La documentation : `docs/PROTO25D-CAMERA-GAMEFEEL.md`.

**Problèmes et corrections**
- Le décalage trois-quarts était compris en fraction du rail au lieu de mètres : la caméra partait derrière le mur gauche. Le rail est passé en unités de distance, et le recul est borné.
- La caméra se retrouvait dans le battant de la porte du couloir : les collisions de gameplay étaient ignorées par le rail et par le fondu. Elles sont maintenant prises en compte, et une porte ouverte compte comme un meuble.
- La trame du premier plan floutait le jouet, à cause du DoF. Le décor tramé n'écrit plus dans la profondeur, et l'ouverture est passée à f/4,5.
- `??` sur des composants Unity (faux null) : l'Animator n'était pas ajouté. Remplacé par un test explicite.
- Vérifications :
  - le pilote automatique termine les 2 niveaux en 44,5 s, contre 31 s avant ;
  - le proto 2D OUT! s'affiche toujours en URP.

**Décision de l'équipe**
- À tester à la manette et sur la borne (performances WebGL).

---

## Entrée 20 — Le salon : level design et modélisation dans Blender (26/11/2026)

**Demande de l'équipe**
- « Nous passons maintenant à la deuxième zone de la maison : le salon. » Cahier des charges détaillé : un salon familial chaleureux et habité (canapé, table basse, meuble TV, bibliothèque, tapis, plantes, rideaux, lampes) ; une modélisation soignée, sans cubes simplistes ; un level design sur 4 paliers avec plusieurs chemins, des passages sous les meubles, des raccourcis en hauteur et des zones cachées ; une lumière cinématographique mais lisible. Référence : une image de salon ensoleillé fournie par l'équipe.

**Ce que l'IA a produit**
- La collection `SAL_SALON` (environ 405 objets), construite par `blender/niveaux/build_salon.py`, au rez-de-chaussée sous la chambre et le couloir. Même couloir de jeu que le N2 (Y = 2,15), et mêmes parquet, lambris et moulures que le hall.
- 7 zones, 3 chemins, 3 clés secrètes, des coussins instables, un grappin sur la suspension en laiton, une glissade sous le meuble TV, une bibliothèque en escalier.
- Une modélisation procédurale : coussins gonflés avec passepoils, accoudoirs roulés, plaid et rideaux à plis, tapis à motifs avec franges, objets tournés (lampes, vases, verres, pots), plantes à feuilles individuelles, rangées de livres variées.
- La lumière de l'aube : rayons par les fenêtres, contre-jour rose, lampes restées allumées, téléphone perdu qui éclaire le dessous du canapé.
- Le plan `docs/niveaux/SALON-LD.md`, les rendus et la coupe annotée dans `docs/niveaux/salon/`.

**Outils**
- Claude Code (Claude Opus 5.5) pilote Blender 5.1 en direct (MCP Blender) dans la session multijoueur. Les annotations sont faites avec Pillow.

**Problèmes et corrections**
- Le jeu n'a qu'un plan : le canapé est donc parcouru par ses **coussins de dossier**, et la table basse est « poussée contre le mur par les enfants » pour entrer dans le parcours.
- La première version était trop profonde (5,9 m, vide à l'avant) : elle passe à 3,75 m, avec un coin fauteuil, une plante et un lampadaire.
- Le plafond se superposait au plancher du couloir du N2 (scintillement) : il est passé juste en dessous.
- Erreur de level design trouvée en traçant le chemin : les marches de la bibliothèque étaient à gauche des gradins, ce qui faisait un saut de +0,38. Elles sont passées à droite.
- Les ombres de l'aube manquaient : le pool d'ombres d'EEVEE (512 Mo) était saturé par les 48 lumières de la maison. Les rendus ont été faits à 1024 Mo.
- **Session multijoueur** : les purges et reconstructions successives avaient laissé des copies orphelines du salon et du N3 chez l'hôte. Elles ont été supprimées. Désormais, on construit une fois puis on retouche en place.
- Autres défauts corrigés : coussins déco en forme de ballon, caméra rasante prise dans un coussin, niche du meuble TV bouchée, lumière du vestibule dans le mauvais sens (et celle de la chatière du N3).

**Décision de l'équipe**
- **En attente de validation**, en particulier la place du salon dans l'enchaînement des niveaux (voir `SALON-LD.md`).

---

## Entrée 21 — Rework de la maison : nouveau couloir, nouvel ordre, pièces agrandies (26/11/2026)

**Demande de l'équipe**
- Ajouter un couloir en bas de l'escalier, placer la cuisine avant le salon, agrandir les pièces et allonger nettement les parcours (verticalité, plusieurs chemins), sans détruire le travail existant. Méthode imposée : analyser, proposer, faire un blockout, puis appliquer.

**Ce que l'IA a produit**
- Une analyse et un plan (`docs/niveaux/REWORK-MAISON.md`, `docs/niveaux/rework/01-plan-rework.png`).
- Un **blockout 2D en données avec un vérificateur automatique** (physique du proto v6), qui a trouvé de vraies erreurs avant toute modification de la scène.
- L'application dans la session partagée :
  - déplacement de la cuisine et du salon, sans reconstruction ;
  - nouvelles architectures ;
  - nouveau couloir inférieur ;
  - dalles de gameplay générées depuis les données ;
  - caméras et rendus de contrôle.
- Les parcours principaux passent de 13–17 s à ≈ 51–63 s par pièce, grâce à des boucles forcées en hauteur.

**Outils**
- Claude Code (Claude Opus 5.5), MCP Blender (Blender 5.1), Pillow pour les coupes.

**Problèmes et corrections**
- Les premières durées estimées (75–95 s) étaient trop optimistes. Une fois mesurées, la cuisine et le salon faisaient seulement ×2 : l'équipe a choisi la boucle forcée.
- Le vérificateur a trouvé un saut impossible sous le rebord de la fenêtre et un panier qui bloquait une glissade. En appliquant, on a aussi vu un porte-parapluies qui bloquait la route basse (remplacé par un tabouret).
- Des chevrons « en escalier », une hotte qui perçait le toit et des ciels qui dépassaient ont été corrigés après les rendus.
- Le N2 n'a été modifié qu'en deux points de connexion, documentés pour Ramo.

**Décision de l'équipe**
- **En attente de validation** (et agrandissement de la chambre à faire avec Ramo).

---

## Entrée 20 — Proto 2,5D : équilibrage, maison complète, mécanismes (26/11/2026)

**Demande de l'équipe**
- Passe d'équilibrage du game feel, un paramètre à la fois, avec trois configurations (BASELINE / CURRENT / VALIDATED).
- Puis, en cours de route : « prends la dernière version de la map », « programme les mécanismes », « pas de coupure entre chaque niveau, le joueur les passe manuellement, adapte juste le parallax ».

**Ce que l'IA a produit** (Claude Code, Unity piloté par MCP ; Blender en arrière-plan sur une copie de la session)
- `ToyTuning` (source unique des réglages), les 3 configurations en fichiers, l'historique CSV et les instantanés, ainsi qu'un banc de mesure automatique (43 mesures).
- Sections validées par l'équipe :
  - sol : course 0,55, accélération 2,6, correctif de l'élan de glissade ;
  - air : gravité 5,0, contrôle en l'air 3,2 ;
  - saut : sommet moins flottant (0,7).
- L'export Blender → Unity de la maison complète (5 pièces), avec les collisions du rez-de-chaussée construites depuis les données de level design.
- Les mécanismes : leviers et portes, tiroir, grille-pain, coussins instables, piège, dangers, aspirateur, clés, points de reprise.
- Le passage de porte sans coupure, avec un fondu de caméra entre deux rails.

**Problèmes et corrections**
- Faux diagnostics corrigés par la mesure :
  - le blocage du pilote au château venait d'un tunnel de 9,4 cm avec une marche de 8 mm, et du bug de la glissade dont l'élan était écrasé, pas de la vitesse ;
  - `slideHeight` 0,06 n'avait aucun effet, car une capsule ne descend pas sous 2 × son rayon.
- Le banc n'était pas reproductible (saut lu dans `Update`) : l'appui est maintenant injecté au pas physique.
- Lanceur : le premier vol atterrissait sur l'étagère, puis glissait 1 m après la réception. Le sommet est maintenant borné par le plafond et la vitesse ramenée au sprint à la réception.
- Portes : la vitre (1 cm) n'était pas détectée et le battant « Cadre » était exclu. Les deux sont corrigés.

**Décision de l'équipe**
- Les sections 1 à 3 de l'équilibrage sont validées. Le grappin et la suite sont à reprendre.
- La maison et les mécanismes sont à tester à la main.

---

## Comment continuer le journal
- Ajoute une entrée **à chaque nouvelle série de générations** (images, textes de DA, code produit par l'IA).
- Pour chaque entrée, garde le même plan :
  - demande de l'équipe ;
  - ce que l'IA a produit ;
  - prompts principaux ;
  - problèmes et corrections ;
  - décision de l'équipe.
- Copie les prompts tels qu'envoyés. Tu peux les abréger avec `[...]`, mais garde la description du perso et le style.
- Note le modèle utilisé s'il change, et l'emplacement des images (dossier et frames Figma).
- Note aussi les erreurs de l'IA (vraies marques, noms existants, dérives du perso) et la façon dont elles ont été corrigées.

### 03/12/2026 : décor du flanc du frigo (Claude Code + Blender MCP)
- **Demande** : des dessins d'enfant tenus par des aimants, des cartes postales du monde et un easter egg sur le flanc du frigo. Ce flanc doit aussi permettre de grimper quand on tombe dans le coin du chat.
- **Outils** : Python/Pillow pour les 10 textures, dessinées par script sans image externe (`blender/niveaux/textures_frigo.py`), et bpy via Blender MCP pour le modèle 3D.
- **Corrections** :
  - les hachures « feutre » ne remplissaient pas le bas des dessins hauts ;
  - la flèche « → » manquait dans la police ;
  - les crans d'escalade ont été ré-étagés (26 / 16 / 6 cm) pour que les sauts ne butent pas sous le cran du dessus.

### 04/12/2026 : nuages réalistes du jardin (Claude Code + Blender MCP)
- **Demande** : « change les nuages qui se trouvent dans le jardin, fait un truc réaliste ».
- **Ce que l'IA a produit** : les 24 bandes plates `JD_Nuage_*_*` ont été remplacées par 8 plans `JD_Nuage_00` à `07`, avec 5 textures (`docs/niveaux/rework/textures/JD_Nuage_Tex_A…E.png`). Ce sont des stratus de coucher de soleil, mauves en haut et rosés-orangés en dessous, plus chauds côté soleil. Les textures sont générées par script (bruit fractal + numpy, sans image externe) et empaquetées dans le .blend. Les matériaux `JD_Nuage_Mat_A…E` sont des Principled avec image et alpha, donc compatibles avec l'export FBX vers Unity.
- **Corrections** :
  - 1er essai : nuages trop sombres et en boules, avec un halo clair ;
  - la session multijoueur renommait les images en `.001` et les détachait des matériaux : elles ont été rebranchées à la main.

### 04/12/2026 : ours, miroir et feu du salon (Claude Code + Blender MCP)
- **Demande** : « refait le sal-ours aussi, sal cheminée miroir, met un vrai miroir, et même ajoute du feu au cheminée avec animation ».
- **Ce que l'IA a produit** :
  - **Ours (`SAL_Ours_*`)** : il est refait en un seul corps de peluche (métaballes converties en maillage), avec un tissu à reflets de velours et un grain de poils (`SAL_Ours_Fourrure`). S'y ajoutent un museau et l'intérieur des oreilles en velours crème, une truffe vernie, des yeux-boutons, des coussinets, une bouche et une couture brodées, et un nœud en satin rouge.
  - **Miroir de cheminée** : le disque en laiton est remplacé par une vraie glace (`SAL_Cheminee_Miroir`, métal poli) dans un cadre mouluré en laiton (`SAL_Cheminee_Miroir_Cadre`). Une sonde de réflexion plane (`SAL_Miroir_Reflet`) est ajoutée et le raytracing EEVEE est activé.
  - **Feu animé** : 8 flammes (`SAL_Feu_Flamme_*`) dans la collection `SAL_25_FEU_BLENDER_ONLY`. Elles ondulent sous un déplacement animé, avec un shader de bruit qui monte (cœur jaune, bords rouges), et leur hauteur vacille. La lumière `SAL_LUM_Feu_Cheminee` vacille aussi (modificateurs Noise) et les braises pulsent. L'animation boucle sur toute la timeline.
  - `export_unity_proto25d.py` ignore désormais les collections `*BLENDER_ONLY*` : le feu sera à refaire en particules dans Unity.
- **Corrections** : les ellipsoïdes des métaballes étaient mal dimensionnés, puis le cou avait un trou ; la session multijoueur a supprimé ou renommé des objets (`.001`) et mélangé deux versions d'un même matériau, qu'il a fallu recréer sous un nouveau nom.

### 04/12/2026 (suite) : ours refait en peluche à poils, feu plus fourni (Claude Code + Blender MCP)
- **Demande** : « change l'ours il est pas bien fait, et même le feu rajoute plus de feu et plus de détail ».
- **Ours (`SAL_Ours` + enfants `SAL_Ours_*`)** :
  - il est reconstruit en nounours articulé : torse, tête avec museau et joues intégrés, oreilles creuses, bras et jambes séparés. Les volumes sont fusionnés par un remesh en voxels, puis lissés ;
  - vraie fourrure en particules de poils (environ 13 000 poils guides, 18 enfants chacun), racine foncée et pointes miel. Le museau reste ras grâce à un groupe de densité ;
  - coussinets des pattes et semelles en feutrine avec points de couture, intérieur des oreilles en feutrine, yeux en perles vernies, truffe brodée (bump en bandes), bouche cousue ;
  - collier et nœud en ruban satin, avec ailes bombées et pans coupés en V ;
  - un modificateur Decimate (0,2), placé après les poils, allège l'export Unity (~19 k sommets au lieu de 94 k). Les poils ne partent pas dans Unity.
- **Feu** : 22 flammes au lieu de 8. Les 3 bûches simples sont remplacées par 5 bûches détaillées (`SAL_Feu_Buche_*`) : écorce irrégulière, bouts entaillés, matériau carbonisé avec fissures incandescentes qui pulsent. S'y ajoutent des étincelles qui montent (particules, `SAL_Feu_Emetteur`) et une 2ᵉ lumière vacillante au ras des braises (`SAL_LUM_Feu_Braises`). Les braises rougeoient.
- **Corrections** :
  - avec les métaballes, la surface tombait à environ 60 % du rayon (ours maigre et en morceaux) : remplacées par le remesh en voxels ;
  - poils longs de 1 m puis de 4 m (en mode « advanced », la longueur vient de la vitesse normale) ;
  - lumières du feu collées aux bûches, qui les blanchissaient ;
  - pans du nœud vus par la tranche ;
  - décimation placée d'abord avant les poils, ce qui les aplatissait.

### 04/12/2026 (suite) : jouets du tapis du salon détaillés (Claude Code + Blender MCP)
- **Demande** : « détaille ça aussi » (petite voiture, cubes et ballon autour de l'ours, capture annotée).
- **Session** : refait dans la bonne session multijoueur (`…_20261204_094115`). L'ours en peluche et les derniers réglages du feu y ont aussi été reportés, car la session précédente était déconnectée.
- **Cubes** (`SAL_Cube_ABC_0…2`, remplacent `SAL_Cube_Tapis_*`) : cubes ABC en bois peint, arêtes arrondies, cadre gravé sur chaque face, lettres et chiffres en relief (A–I, 1–8, ★), grain du bois sous un vernis.
- **Voiture** (`SAL_Voiture_Jouet` + 25 pièces) : caisse profilée et arrondie, habitacle qui se resserre vers le haut, vitres en retrait et montants, peinture rouge vernie à paillettes avec double bande blanche, pneus à sculptures, enjoliveurs, pare-chocs et rétroviseurs chromés, calandre, phares et feux arrière lumineux, châssis.
- **Ballon** (`SAL_Ballon_Plage`, remplace `SAL_Ballon`) : ballon de plage en vinyle, 6 fuseaux colorés légèrement bombés, calottes blanches, coutures soudées en relief, valve, léger écrasement au contact du tapis.
- **Corrections** : les anciens cubes avaient leur origine à la base (nouveaux cubes à moitié enterrés, remontés de 4 cm) ; racine carrée d'un nombre négatif au calcul des fuseaux du ballon.

### 04/12/2026 : grappin v2 du proto 2,5D, gameplay, style et animations (Claude Code)
- **Demande** : « il est pas bon au niveau de style, au niveau du gameplay… refaire toutes les animations et le gameplay ».
- **Gameplay** (`Proto25DPlayer.cs`) :
  - **visée continue** : meilleur point devant, dans le sens de l'input ;
  - **pas d'accroche à travers un meuble** (test de visibilité) ;
  - **crochet lancé** qui voyage jusqu'au point (`hookSpeed` 7 m/s), relâcher pendant le vol annule ;
  - **corde qui retient sans être rigide** : du mou quand on passe au-dessus de l'ancre, et la gravité agit toujours ;
  - **saut pendant le balancement = lâcher + saut** (F / Espace / pavé 1 / B1 ; ↑ sert toujours à grimper) ;
  - **G maintenu** : raccroche le point suivant (enchaînement), jamais le même avant 0,5 s ou le sol ;
  - **vitesse au lâcher plafonnée**.
- **Style** (`ToyGrappleFx.cs`, nouveau, ajouté automatiquement au joueur) :
  - réticule qui pulse sur le point visé ;
  - crochet à 3 griffes qui tourne en vol et se referme en mordant ;
  - corde « bonbon » jaune vers rose, qui ondule derrière le crochet, vibre à l'accroche, pend quand elle a du mou, s'affine tendue, et revient dans la main au lâcher ;
  - éclair en anneau à l'accroche.
- **Animations** :
  - bras le plus visible tendu vers le crochet (IK) ;
  - jambes qui traînent derrière le balancement, genoux pliés au creux ;
  - corps qui suit la corde par un ressort (léger dépassement en bout d'arc) ;
  - **vrille d'un tour** au lâcher rapide ou au saut-lâcher (double saut dans l'Animator).
- **Réglages** : nouvelle section « 4b. Grappin v2 » de `ToyTuning` (`hookSpeed`, `grappleMinRise`, `grappleBehind`, `grappleLineOfSight`, `regrabCooldown`, `jumpReleaseMul`, `releaseFlipSpeed`, `slackAirControl`).
- **À vérifier** : test en Play et pilote automatique (le test de visibilité peut refuser une ancre posée trop profondément dans un décor).

### 04/12/2026 (suite) : caméra, contrôles, animations et effets du proto 2,5D (Claude Code + Unity CLI)
- **Demande** : « règle la caméra, les animations et tout le gameplay pour qu'il soit un jeu bien développé et très amusant ». On garde le rythme posé : seulement la sensation, la réactivité, les animations, la caméra et les effets.
- **Outil** : paquet `com.unity.pipeline` (Unity CLI) installé pour compiler, lancer le Play, piloter le bot et faire des captures depuis Claude Code.
- **Ajouts** : `ToyJuice` (poussière, étincelles, traînée, hitstop) ; secousses Cinemachine Impulse et coup de FOV dans `ToyCameraManager` ; `Punch`, étirement et penché en vol dans `ToyProcedural` ; chute rapide (↓ en l'air) ; outil de captures `ToyMomentCapture`.
- **Corrections trouvées par le pilote automatique** :
  - le lâcher du grappin perdait la moitié de son élan (gravité « saut court » appliquée quand le saut n'était pas tenu) : le passage poêle → étagère du haut de la cuisine échouait toujours ;
  - le levier de la porte du couloir inférieur était trop petit pour être attrapé en tombant (zone portée de 0,08 à 0,13 m) ;
  - le test de visibilité du grappin bloquait l'applique du couloir à travers le dessus de la commode : désactivé par défaut.
- **À vérifier en jouant** : force des secousses et du FOV (`shakeGain`, `kickGain`), quantité de poussière.

### 04/12/2026 (suite) : mouvements avancés du proto 2,5D (Claude Code + Unity CLI)
- **Demande** : « développe encore plus le gameplay ».
- **Ajouts** (`Proto25DPlayer.cs`, section « 2c » de `ToyTuning`) : agrippé au mur, saut mural (rend le double saut), rattrapage de rebord, saut long depuis la glissade.
- **Combos de style (`ToyStyle`) essayés puis retirés** à la demande de l'utilisateur : pas de texte au-dessus du joueur pour des mouvements normaux.
- **Effets** : `ToyJuice` (poussière au mur, saut mural, saut long, rattrapage) et `ToyProcedural` (buste penché agrippé au mur).
- **Tests en Play via la CLI** : saut mural unique ; saut long 0,61 m contre 0,34 m. Corrections : sauts muraux répétés dans la même fraction de seconde (verrou), saut long jamais déclenché car on lâche ↓ en sautant (tolérance de 0,12 s).

### 04/12/2026 (suite) : caractère de Cosmo, action et panique (Claude Code + Unity CLI)
- **Demande** : « mets encore plus d'animation et laisse le caractère faire des trucs qui font de l'action et paniquer des fois ».
- **Nouveau** `ToyPersonality.cs` (poses par code par-dessus l'Animator) : panique près d'un danger, en longue chute, au bord du vide et après un coup (bras agités, moulinets, pédalage, tremblements, tête qui secoue, sueur) ; roulade à la réception, genoux groupés au double saut, regards inquiets au repos et en course. `ToyJuice` : gouttes de sueur.
- **Vérifié en Play** avec une caméra de test en gros plan (planches d'images) et des mesures des os : bras au-dessus de la tête en panique ; roulade complète à la réception.
- **Correction** : le clip « Falling » met Cosmo à plat ; il est redressé en chute (moitié en chute normale, presque debout en longue chute).
- **Suite** (« rajoute animation quand il regarde en arrière ») : le simple tour de tête devient une séquence (buste et tête tournés vers la caméra, bras rejeté en arrière, double regard, il déglutit et transpire, se retourne d'un coup, sursaute, puis 0,9 s de panique). Vérifiée en Play sur des planches d'images, à l'arrêt et en course.

### 04/12/2026 (suite) : grappin rouge, style et animation (Claude Code + Unity CLI)
- **Demande** : « mets la couleur du grappin en rouge et mets-le mieux en animation et style ».
- **`ToyGrappleFx.cs`** : corde rouge profond vers rouge vif, reflet qui court sur le câble, spirale en vol, griffes sur ressort qui claquent, corde qui s'épaissit à l'accroche, double onde de choc, coup de fouet au retour, viseur rouge qui se cale sur la cible. Crochet en métal rouge verni (URP Lit), avec collerette et anneau de corde. **`ToyJuice`** : étincelles d'accroche rouge orangé.
- **Vérifié en Play** : passage de grappin du couloir rejoué par le pilote automatique, gros plans au lancer, à l'accroche, au balancement et au lâcher.
- **Suite** (« fais une bonne animation quand il sprinte, mieux que celle de maintenant ») : couche de sprint dans `ToyPersonality`, calée sur la foulée du clip (buste penché, tête relevée, genoux hauts, talons qui remontent, bras qui pompent coudes à 90°, rebond) ; tassement au départ du boost ; poussière de sprint dans `ToyJuice`. Comparé en Play sur deux planches (course normale / sprint).

### 04/12/2026 (suite) : vidéo et images de la mise à jour d'avancement (Claude Code + Unity CLI + Blender)
- **Demande** : texte de mise à jour du site d'avancement, et une vidéo où l'on voit les nouvelles animations.
- **Tournage** : script « réalisateur » lancé dans Unity, qui enchaîne sprint, saut long, grappin rouge (passage du couloir joué par le pilote automatique), longue chute et roulade, bord du vide, regard en arrière, panique après un coup, puis 7 s avec la caméra du jeu. Une caméra de tournage suit Cosmo et enregistre image par image, à 30 i/s fixes (`Time.captureFramerate`).
- **Montage** : titres ajoutés avec Python (PIL), écrans d'intro et de fin, encodage en MP4 H.264 avec Blender 5.2 en arrière-plan (séquenceur, pas la session partagée).
- **Sorties** : `docs/avancement/2026-12-04_animations_cosmo.mp4` (29 s, 1280×720) et 8 images dans `docs/avancement/images/`.
- **Correction** : la première prise de la chute avait la caméra derrière un mur (silhouette seule) ; chute déplacée dans le couloir du bas.

### 10/12/2026 : références et prompt pour une image vitrine du jeu (Claude Code + Blender)
- **Demande** : une belle image du jeu (comme une photo de présentation d'application), à générer avec une autre IA. L'ancienne (Cosmo, Agent Banane et Duck devant un fond flou) ne plaisait pas.
- **Références** (3 images dans le dossier Téléchargements `OUT_image_jeu/`) :
  - un rendu propre de Cosmo, à partir de `blender/Cosmo.glb` (Blender 5.2 en arrière-plan, pas la session partagée) ;
  - le décor de la cuisine (grille-pain, chat) ;
  - le key art V5, pour l'ambiance seulement.
- **Prompt** : Cosmo en sprint, poursuivi par le chat dans la cuisine à l'aube, grappin rouge tendu, lumière « juicy », espace libre pour le logo. Le texte (titre, slogan) est à ajouter soi-même ensuite.
- **Suite** (« fais toi-même la photo ») : rendu 3D fait directement dans Blender 5.2 en arrière-plan, à partir de `blender/derniereversionpourraf.blend`, ouvert sans être enregistré. On y voit Cosmo, Agent Banane et Kwak qui courent sur le damier de la cuisine, avec le grappin rouge accroché au plan de travail, une caméra au ras du sol et des lumières d'aube orange, cyan et rose. Le titre « OUT! » et le slogan ont été ajoutés avec Python (PIL). Les images sont dans le dossier Téléchargements `OUT_image_jeu/`.

### 10/12/2026 (suite) : ambiance par pièce dans la scène Lumières (Claude Code + Unity CLI)
- **Demande** (Adam) : récupérer la dernière version du dépôt et commencer son travail. D'après `docs/TRAVAIL-EN-EQUIPE.md`, Adam s'occupe de la scène Lumières et de l'ambiance globale.
- **Mise en place** : passage sur `main` à jour, réglage Git (`outils/config-git-unity.ps1`, LFS + UnityYAMLMerge), branche `feat/lumieres-ambiance`.
- **Constat** : des captures en jeu des 6 zones montrent un éclairage terne et boueux (chambre bleu marine sombre, cuisine et salon gris-brun), et Cosmo se détache mal.
- **`ToyAmbiance.cs`** + menu **10** : ambiance par pièce (ambiant en dégradé, Volume d'étalonnage, fondu de 1,2 s) et lumières de contre-jour et de remplissage sur les jouets, posées sur `Lumieres_Ambiance` dans la scène Lumières.
- **Correction** : le premier essai était beaucoup trop fort (saturation +28, lumières du jouet à 0,6 m de portée, qui faisaient des taches sur le sol). Saturation et contraste ont été baissés de moitié, les tons divisés rapprochés du gris, et les lumières du jouet réduites à 0,28 m, 0,22 et 0,08. Comparé sur des planches avant / après.
- **Suite** (« je vois pas de changement, fais un très bon changement, magnifique, sans cercles de lumière bizarres ; ne pousse rien ») : v2.
  - **Diagnostic** : l'ambiance n'était visible qu'en Play. Les cercles venaient d'environ 60 petites lumières (spots à bord dur, ampoules de faible portée). Aucune lumière n'avait d'ombre, donc pas de relief.
  - **Changements** : aperçu dans l'éditeur (sans rien écrire dans la scène de Jeu), soleil unique avec ombres douces piloté par pièce, ambiant plus sombre, brouillard teinté, halo, spots à bord doux, petites lumières étalées, anciennes directionnelles coupées, occlusion ambiante (SSAO, menu 11).
  - **Essais** : soleil en contre-jour par les fenêtres (bloqué par les murs : pièces sombres), balayage de 6 angles, puis éclairage de diorama de face et de biais. Exposition +0,35 et ambiance chambre moins bleue après la planche v4. Planches `Proto25D_Autopilot/lumieres/planche_v3` à `v5`.
- **Suite** (« enlève LUM_Veilleuse_Etoile, développe encore l'ambiance et la lumière, fais le max pour que ce soit impeccable ») :
  - veilleuse étoile éteinte ;
  - rais de lumière aux fenêtres, avec un shader additif écrit pour l'occasion, et poussières qui flottent dedans ;
  - sondes de réflexion par pièce, feu qui vacille, bleus calmés par une courbe de teinte ;
  - corrections : chambre et couloir de l'étage éclaircis.
  - **Bugs trouvés et corrigés** : les Volumes de pièce étaient rangés dans la liste `pieces`, que Unity recrée en entrant en Play. Ils restaient alors bloqués sur d'anciennes valeurs, donc on ne voyait pas les changements. Ils sont maintenant dans une liste à part, et les profils sont resynchronisés à chaque image. Le menu 10 créait aussi un **doublon** de `ToyAmbiance` : la suppression était refusée à cause du `RequireComponent` de `ToyAmbianceDetails`. Le menu remet maintenant les valeurs par défaut sans supprimer le composant, et retire les doublons. Planches v6 à v9.
- **Suite** (« rends la chambre plus claire, les rais plus visibles ; zone blanche dans la cuisine, bug de lumière ? ») :
  - **Mur blanc** : il venait du doublon de `ToyAmbiance` (deux jeux de Volumes, donc exposition et halo appliqués deux fois). On ne le reproduit plus depuis la correction. Garde-fou ajouté : toutes les 60 images, un volume d'ambiance orphelin ou un second `ToyAmbiance` actif est détecté et nettoyé ou désactivé.
  - **Chambre** : « veilleuse chaude, nuit douce » (lumière principale chaude 2,3, ambiant plus clair, exposition +0,85). Luminosité moyenne passée d'environ 40 à 60 sur 255.
  - **Rais** : force 0,12 → 0,32, plus larges, plus de poussières.
  - Le menu 10 remet aussi les détails à leurs valeurs par défaut.
  - Les erreurs `ZBinningJob` de la console venaient seulement des scripts de capture (rendu manuel de la caméra). En Play normal pendant 12 s : 0 erreur.
- **Suite** (« le jeu bugue un peu, vérifie que la lumière ne fait pas de bug ») :
  - **Mesures** (temps d'image dans l'éditeur, effet par effet) : sans le nouvel éclairage, 5 à 6 ms par image. Avec, 8 à 12 ms, puis 7 à 11 ms après les réglages ci-dessous. Le plus coûteux : les ombres du soleil (environ 3 à 5 ms), parce que les murs avaient été forcés à projeter leur ombre des deux côtés.
  - **Allègements** :
    - ombres des murs double face coupées (inutiles avec la lumière de face) ;
    - ombres douces du soleil en qualité basse ;
    - SSAO à 4 échantillons et à demi-résolution ;
    - petites lumières ramenées à 1,6 m de portée ;
    - sondes de réflexion à 64 px ;
    - recherche des joueurs une fois par seconde, contrôle des doublons toutes les 5 s, profils de couleur recalculés seulement quand un réglage change.
  - **Qualité automatique** (jeu compilé seulement) : au-delà de 18 ms d'image en moyenne, le jeu coupe dans l'ordre les ombres du soleil, le SSAO, puis les reflets. Le SSAO est remis à la fin pour ne pas modifier l'asset du renderer.
  - **Pilote automatique** bloqué à l'étape « COULOIR 1/108 » (le bot reste vers x = 0,9, à l'étage) : même résultat avec tout le nouvel éclairage coupé, donc ce n'est pas la lumière. Le point de départ du joueur a sûrement changé avec la nouvelle map : à voir avec Rafael et Rahman. En Play normal : 0 erreur dans la console.
- **Suite** (« le feu de la cheminée a disparu, remets-le ») : les flammes de Blender (effet procédural rangé dans `BLENDER_ONLY`) n'ont jamais été exportées vers Unity. Elles sont refaites en particules par `ToyAmbianceDetails` (options `flammes`, `flammesTaille` 1,6, `flammesForce` 0,9) : des langues de flamme qui montent et passent du jaune au rouge, plus des étincelles qui s'envolent, posées automatiquement sur les bûches `SAL_Feu_Buche_*`. Rien n'est enregistré dans les scènes.
- **Suite** (« taches noires, comme du bruit sur tout l'écran ») : l'occlusion ambiante (SSAO) en qualité basse (4 échantillons, demi-résolution) faisait des taches sur les murs. Elle passe en pleine résolution, avec plus d'échantillons, un flou de qualité et la méthode « interleaved gradient » ; elle est aussi plus discrète (intensité 1,4 → 0,9, rayon 0,18 m). Coût mesuré : environ +1 ms par image dans l'éditeur. La qualité automatique la coupe toujours si la borne rame.
- **Suite** (« toujours du blanc sur le mur de la cuisine, après le saut du grille-pain ») : la vraie cause était le ciel du dehors vu par la fenêtre, pas le mur. Les plans `N3_Dehors_Ciel`, `SAL_Dehors_Ciel_Aube` et `CI_Dehors_Ciel` sont arrivés de Blender en émission blanche pure, sans leur dégradé d'aube. `ToyAmbianceDetails` leur donne un dégradé d'aube (pêche, rose, bleu-violet) avec une lumière modérée (`cielAube`, `cielLumiere` 0,75), via des MaterialPropertyBlock : les matériaux de Rahman ne sont pas modifiés. Autre correction : les volumes d'ambiance sont « DontSave » et `FindObjectsByType` ne les voit pas ; la détection des doublons passe par `Resources.FindObjectsOfTypeAll`. Le précédent diagnostic (« doublon de ToyAmbiance ») n'était donc qu'une partie de l'explication.
- **Suite** (« règle-le toi-même ») : le blanc restant venait des **vitres**. Les matériaux de verre (`SAL_Verre`, `N3_Placard_Verre`…) ont une transparence de 13 à 22 %, mais ils sont arrivés de Blender réglés en « opaque » : chaque vitre devenait un panneau blanc-bleu plein (placards vitrés de la cuisine, fenêtres du salon et du couloir du bas). En jeu, `ToyAmbianceDetails` remplace ces matériaux par une copie transparente (alpha ≤ 0,18, petit reflet), sans ombre portée. C'est fait en Play seulement, pour que rien ne soit enregistré dans la scène Niveau, et les fichiers de Rahman ne sont pas modifiés. Le ciel d'aube est resserré sur la bande visible par les fenêtres (lumière 0,62). Résultat : on voit le dehors (ciel orangé, arbre, haies) et la vaisselle derrière les vitres des placards.
- **Clé de remontage 3D (11/12/2026)** : modèle généré par Claude Design (`Cle_Remontage.glb`) à partir d'une planche multi-vues faite par l'IA d'images de l'équipe. Prompts fournis par Claude : planche 6 vues « copie exacte » de la clé du dos de Cosmo, puis demande de modèle 3D (pièces nommées Key_Root / Shaft / Wing_L / Wing_R / Stem, contour en coque inversée, animations Idle / Collect). Le projet n'a pas de paquet glTF : conversion GLB → FBX avec Blender 5.2 (source gardée dans `blender/cles/`), modèle et matériaux (`Cle_Or_Base/Clair/Fonce`, `Cle_Contour`) dans `Assets/Proto25D/Resources/Cles/`. `ToyKey` charge le modèle et l'affiche à la place de la sphère verte de blockout (rendu de la sphère masqué, déclencheur inchangé, largeur réglable `tailleVisuel` = 0,12 m). Vérifié en Play : la clé s'affiche, tourne et flotte ; en passant dessus, le compteur passe de 0/3 à 1/3 et la clé disparaît.
- **Suite clé** (« halo doré et animation de récupération ») : les clips du modèle sont importés en Legacy (`Key_Root|Idle`, `Key_Root|Collect`). Au ramassage, `ToyKey` joue `Collect` (squash, étirement, tourbillon, échelle à 0 en 0,375 s), puis désactive la clé. La taille est portée par un support (`Cle_Support`), pour que l'animation d'échelle ne casse pas la taille. Le halo est un disque additif doux (shader `Proto25D/RaiLumiere`), toujours face à la caméra, qui respire (couleur `couleurHalo`, diamètre `tailleHalo` 0,32 m) et éclate au ramassage. Vérifié en Play : animation jouée image par image, compteur à 1/3, aucune erreur.
- **Banane Agent avec sa clé (11/12/2026)** : prompt Claude Design écrit par Claude (« ajoute la clé de `Cle_Remontage.glb` dans le dos de Banane Agent », nœuds `Cle_Pivot` / `Cle_Dos`, animations `Cle_Tourne`, `Remontage`, `Ressort_Vide` en plus des 10 existantes). Modèle reçu : `BananaAgent-v2.glb` (source gardée dans `blender/`). Importé dans `Assets/Proto25D/Personnage/BananaAgent/` :
  - **Bug de Blender 5** : son export FBX range mal les animations « à slots ». Chaque objet reçoit le déplacement de `Root` (tous à z = 1,67) et perd ses rotations, et la pose de repos de `Cle_Pivot` était fausse (clé trop haute, vers la tête). Les 13 animations sont donc **reconstruites directement depuis le GLB** (positions converties en 0,4 × (−x, −z, y), rotations en (x, z, −y, w)), conversion vérifiée sur 90 des 92 nœuds. Clips dans `Animations/Banane_*.anim`. Le FBX ne sert plus que pour le modèle. *À retenir pour les autres jouets exportés depuis Blender 5.*
  - Couleurs : le corps est peint en couleurs de sommets, d'où le matériau `Banane_Corps` (shader `Proto25D/CouleurVertex`, comme Cosmo) et le contour de Cosmo. La passe « silhouette à travers le décor » y est coupée : la banane est faite de pièces superposées (costume sur le corps), qui se voyaient en jaune les unes à travers les autres. La clé garde ses matériaux d'origine.
  - Échelle 0,4 (taille de Cosmo) et tournée de 180° pour regarder vers +Z comme Cosmo.
  - `BananaAgent.overrideController` : mêmes états et paramètres que `Cosmo.controller`, avec les animations de la banane (Gangnam → Remontage, Cry → Ressort_Vide, Grapple → Falling, DoubleJump → Jump). On peut donc remplacer Cosmo par `BananaAgent.prefab` sans toucher au code. `BananaAgent_Demo.controller` : la clé tourne en boucle, pour une vitrine.
  - `CleQuiTourne.cs` : la clé tourne aussi pendant les autres animations, plus vite quand `Speed` monte (sauf pendant `Cle_Tourne`, `Remontage` et `Ressort_Vide`, qui la tournent déjà). Vérifié en Play : environ 230°/s à l'arrêt, environ 790°/s en sprint, aucune erreur.

## Jardin, mécanismes et Blender (Rahman, 11/12/2026)
- **Outils** : Claude Code (Unity pipeline pour les tests en Play, Blender MCP pour les matériaux), bot de test écrit en C# à partir du pilote automatique.
- **Demandes principales** : brancher le jardin dans le proto, tester le gameplay et corriger les bugs (vélo solide, soft-lock du creux, saut de la benne), jet périodique de l'arroseur avec avertissement, filets trampoline, levier de la porte-fenêtre, corrections Blender de la PR d'Adam (vitres, ciels, bûches).
- **Corrections apportées par l'équipe** : pas de colliders invisibles (les correctifs sont des volumes visibles), vélo gardé sans Rigidbody, fin de niveau retirée (cinématique faite par l'équipe), pas de modification du rail de caméra (scène de Rafael).
- **Pièges notés** : le menu 2 écrase les scènes des autres, et Unity garde en mémoire une ancienne scène Lumières (l'ambiance d'Adam semble absente).

## Interface du jeu d'après le Figma (Rahman, 11/12/2026)
- **Demande** : reproduire dans le jeu l'interface de la maquette Figma (vies, compte à rebours, niveau, barre de progression, joueurs).
- **Choix** : un seul script `ToyHud` en IMGUI (comme l'ancien affichage, sans canvas ni prefab), créé au lancement, pour ne pas toucher aux scènes ni au gameplay de Rafael. `ToyPartyManager` masque seulement son affichage de débogage.
- **Vérifié** : compilation, console à 0 erreur, capture en cuisine (2 cœurs sur 3, clés 0/3, jeton J1 sur « CUISINE »).




## Aspirateur-robot du couloir inférieur (Rahman, 11/12/2026)
- **Demande** : remettre l'aspirateur-robot (patrouille du couloir inférieur), avec le modèle `RobotVacuum.glb` (puis `RobotVacuumv2.glb`), le faire sortir de sa station, le borner entre les cartons et l'armoire, et lui donner des attaques aléatoires visibles.
- **Pipeline** : GLB → Blender (MCP) → FBX → Unity ; le builder (`Proto25DReworkBuilder`) l'instancie à la place du cylindre noir.
- **Corrections** : modèle couché (rotation −90°), pivot au centre (robot enfoncé de 10 cm), anse blanche (le bord « Rim » se dressait à 92° dans les clips), balai trop grand, animations du FBX inutilisables (yeux et sourcils rentrent dans le corps).
- **Choix** : attaques codées dans Unity (pose statique + mouvement du robot entier + particules + balai en primitives) plutôt que les clips du modèle. Zones de dégâts par attaque.
- **Message préparé pour Claude Design** : demander un export avec squelette, quaternions, pose de repos = première image d'Idle, pivot au sol, 9 animations séparées.

## Écrans, démo, manettes téléphone et corrections de la map (Rafael, 11 au 13/12/2026)
- **Outils** : Claude Code (Unity MCP pour les tests en Play et les captures, Blender 5.1 en ligne de commande pour tester le script de corrections).
- **Demandes** :
  - serveur de manettes téléphone, niveau démo expliqué, écrans manquants dans le style du HUD ;
  - choix du perso dans la démo ;
  - Clic « en travaux » ;
  - persos qui couraient à l'envers ;
  - reprendre la map de Rahman avec les corrections de Rafael ;
  - blocs pleins dans le couloir du bas ;
  - faire les 6 retours de level design prévus pour Rahman, puis les reporter dans Blender ;
  - tout documenter.
- **Corrections par l'utilisateur** :
  - la map fusionnée était buguée : retour à sa version, puis finalement à celle de Rahman, avec ses corrections reportées ;
  - Clic avait le même défaut d'orientation que les autres persos ;
  - faire les corrections « depuis Blender » plutôt qu'à la main dans Unity.
- **Pièges notés** :
  - un `git merge` avec `Ma_session.blend` modifié a vidé le dossier de travail (récupéré par l'autostash) ;
  - modifier un script pendant le Play recharge le domaine et remet les statiques à zéro ;
  - rendre un meuble plein peut créer une fente dont on ne ressort pas : à tester en jeu ;
  - le `.blend` de Rahman est en Blender 5.2 : ne pas l'enregistrer avec la 5.1 (on lui laisse un script à lancer) ;
  - un objet d'une collection exclue du calque de vue garde un `matrix_world` périmé dans Blender : utiliser `matrix_basis`.

## Ambiance du jardin (Adam, 11/12/2026)
- **Demande** (« commence par l'ambiance du jardin ») : point 1 de la liste d'Adam dans `docs/JARDIN-CHANGEMENTS-EQUIPE.md`. Outil : Claude Code (Unity par la ligne de commande, captures en Play).
- **`ToyAmbiance`** : 6ᵉ pièce « Jardin (soleil rasant orange, ciel violet) », repérée par `Map_JD_Jardin`. Lumière de fin de journée : soleil bas, orangé et doux, qui vient de la droite (comme `JD_LUM_Couchant`), ciel violet, sol vert-gris, brouillard rose au loin, et une teinte chaude modérée. La première version (orange 1,9, saturation +18, chaud +10) rendait tout rouge et l'herbe noire : elle a été adoucie après les captures. Une scène qui a déjà une liste de pièces reçoit le jardin toute seule, sans que ses réglages soient remis à zéro (`CompleterPieces`).
- **Lumières du jardin** : depuis le découpage des scènes, les lumières des pièces sont rangées dans la scène Lumières (objet `Lumieres`). Celles du jardin n'y étaient pas. Nouveau menu **« 12. Lumières des pièces ajoutées (scène Lumières) »** : il lit `Map/*_info.json`, crée les lumières qui manquent (mêmes règles que `BuildLights`, position convertie par les repères `REF_` du décor), puis les adoucit comme les autres (`Tune`). Il ne touche pas aux lumières existantes et peut être relancé sans risque. Le menu 10 l'appelle aussi. Les 10 lumières `JD_LUM_*` ont été ajoutées, et vérifiées : aucune lumière existante n'a changé.
- **Piège rencontré** : en changeant de branche avec Unity ouvert, Unity a recréé `JD_Jardin.fbx.meta` avec un autre identifiant (guid). Le jardin apparaissait alors sans aucun mesh, et les `.meta` des autres décors revenaient aux réglages d'import par défaut. Solution : `git checkout` des `.meta`, puis réimport. *À retenir : faire `git pull` et `git lfs pull` avec Unity fermé, ou vérifier ensuite que `git status` ne montre aucun `.meta` modifié.*
- **Vérifié en Play** : téléportation au fond du salon puis à trois endroits du jardin. L'ambiance passe bien du salon au jardin (fondu). 0 nouvelle erreur. La caméra de jeu reste bloquée à x ≈ 59 (rail de Rafael, pas encore prolongé) : les captures ont été faites avec une caméra placée comme au salon.
- **Reste à voir** : la pelouse reste très sombre (matériau de Rahman, pas l'éclairage) ; la pile de journaux devient presque blanche au soleil.

## Interface des menus (Adam, 11/12/2026)
- **Demande** : l'interface des menus (pas le HUD de la partie) : écran d'accueil avec JOUER, choix du mode, pause (reprendre, recommencer, quitter), paramètres avec la difficulté, et des bonus d'interface. Puis, après la fusion de la PR n°8 (HUD de Rahman) : appliquer aux menus le même design que le HUD. Outil : Claude Code (Unity par la ligne de commande, captures de la vue Game en 1920 × 1080).
- **Ce qui est fait** (`Scripts/Interface/`, rien d'ajouté aux scènes) :
  - `ToyMenu` : écran titre (logo OUT!, Cosmo qui tourne sur un socle doré, décor flouté derrière), modes Solo / Coop / OUT! avec les visages du HUD, décompte 3-2-1-COURS !, pause avec le résumé de la partie, confirmation avant de quitter ou de recommencer, retour au titre après 60 s sans action ;
  - `ToyGameSettings` : difficulté Facile / Normal / Difficile / Panique (vies, délai du fil de remontage, vitesse des dangers), volume, secousses de l'écran, qualité, gardés dans les PlayerPrefs ;
  - `ToyUIKit` : formes dessinées par le code, sons d'interface synthétisés.
- **Corrections demandées par l'équipe** : pas de cœurs ni de chrono dans les menus (c'est le HUD) ; crédits avec les prénoms seulement, sans détailler qui a fait quoi ; le premier design « verre » a été jugé trop simple : il reprend maintenant le style du HUD (cartes nuit violette à bord lavande, ombre portée dure, bande d'accent, textes cernés, autocollant rose, segments colorés).
- **Branchements** : le HUD se cache quand un menu est ouvert, et son compte à rebours repart au « COURS ! » (`ToyHud.Relancer`). `ToyPartyManager` : `ResetRound` et `TogglePlayer2` deviennent publics, et un drapeau `MasquerHud` est ajouté.
- **Piège** : les textes d'une page désactivée mesurent 0 de large (TextMeshPro). Les pages restent donc actives pendant leur construction. Vérifier les captures avec la vue Game en 16:9 : sinon l'image est déformée.

## Persos qui couraient à reculons et caméra du départ (Adam, 17/12/2026)
- **Demande** : DuckBot, Banane et les autres jouets courent à l'envers avec des animations bizarres (en solo comme en multi), seul Cosmo marche bien. Au début de la partie, la caméra rentre dans le mur. Outil : Claude Code (Blender 5.2 en arrière-plan pour mesurer les modèles et la map).
- **Analyse** :
  - les modèles source ne sont pas en cause : DuckBot, Clic et Banane regardent dans le sens opposé à Cosmo, et leurs courses sont justes (le pied d'appui part vers l'arrière) ;
  - le bug venait du jeu. Unity fusionne le nœud racine du FBX avec l'objet qui porte l'Animator, et chaque clip réécrit la rotation de cette racine à chaque image. Le demi-tour `rotationY = 180` de `ToySkin` était posé sur cet objet : il était donc effacé, et le jouet courait à reculons ;
  - au départ, le point visé est à 0,3 m du mur gauche de la chambre, alors que la vue 3/4 place la caméra 1 à 1,8 m derrière, de l'autre côté du mur (collision `Col_Mur_Chambre_Gauche`).
- **Corrections** :
  - `ToySkin` : le demi-tour est posé sur un objet intermédiaire (`Orientation_<perso>`, entre l'échelle et le modèle), que l'animation ne touche pas. La recherche du modèle porté remonte jusqu'à l'objet placé sous le Pivot ;
  - `ToyCameraBlender34` : nouvelle option `contournerMursDeBout` (cochée par défaut, `orbiteMax` 75°, `orbiteLissage` 0,45 s). Quand un mur de bout de pièce se trouve entre le point visé et la caméra, celle-ci tourne autour du jouet (vue plus de profil) au lieu de passer derrière, puis revient en douceur à la vue 3/4 ;
  - `ToyMenu` se retire quand les écrans de Rafael (`ToyScreens`) sont présents, pour ne pas avoir deux écrans titre l'un sur l'autre.
- **Vérifié** : compilation des scripts du jeu avec le compilateur de Unity, sans erreur. **À tester en jeu** : DuckBot et Banane en solo et à deux, et le départ dans la chambre.

## Persos et gameplay contre les murs (Adam, 17/12/2026, suite)
- **Demande** : les jouets (singe, Kwak, Banane) courent encore à l'envers ; en sautant contre un mur ils sont renvoyés en arrière, et ils restent parfois en l'air. Rendre le singe (Clic) jouable. Outils : Claude Code, CLI Unity (`unity command`, paquet `com.unity.pipeline`) pour lancer le jeu, piloter J1 et filmer les jouets de près, Blender 5.2 en arrière-plan pour revoir les animations source.
- **Ce qui a été mesuré** :
  - les animations des GLB/FBX sont correctes : rendues de côté dans Blender, Kwak et le singe courent normalement ;
  - `rotationY` de la liste des persos était faux pour Banane (180 au lieu de 0) ;
  - la physique est la même pour tous les jouets. Les soucis contre les murs touchent aussi Cosmo : en l'air contre un mur, le saut déclenchait un saut mural (recul de 0,75 m/s et 0,16 s sans contrôle), le jouet s'agrippait et glissait à 0,35 m/s (plus d'une seconde suspendu au ras d'un obstacle), et Z (saut sur AZERTY) servait aussi de « haut », ce qui lançait une course murale.
- **Corrections** :
  - `ToySkin` : le sens du modèle est mesuré au moment de le porter (dos = sac à dos de Cosmo, clé de remontage des autres) et comparé à Cosmo, au lieu de faire confiance à `rotationY` ;
  - Clic n'est plus « en travaux » (`ToySkin.EnTravaux` vide, ruban retiré de l'écran titre) ;
  - `Proto25DPlayer` : sauter en poussant vers un mur fait monter le long du mur, une fois par saut, et le rattrapage de rebord fait le reste. Le saut mural ne part qu'en lâchant la direction du mur ou en poussant à l'opposé. On ne s'agrippe au mur qu'en vraie chute, à plus de 18 cm du sol. Z / W / ↑ maintenus avec le saut ne lancent plus la course murale.
- **Vérifié en jeu** (pilotage par la CLI) : les quatre jouets courent face à leur direction, à gauche comme à droite, avec la même orientation pour J1 et J2. Sur le même parcours, le temps suspendu en l'air contre un obstacle passe de 0,49 s à 0. Compilation sans erreur, console sans erreur.

## Couverture du lit, caméra, dérive et HUD (Adam, 17/12/2026, suite)
- **Demande** : le lit « perd sa couverture » (décor tramé, à moitié effacé), la caméra se resserre par moments, le jeu « part à gauche » sans qu'on bouge, et rendre l'interface plus belle. Outils : Claude Code et la CLI Unity, pour lancer le jeu, poser le jouet sur le lit et mesurer.
- **Couverture du lit** : `ToyOcclusionFader` effaçait la couette, le matelas et la rayure, car le rayon caméra → jouet frôle la surface où le jouet marche. Ce qui est plus bas que ses pieds (sol, couette, étagère), ou juste derrière lui, n'est plus effacé. Les vrais obstacles devant la caméra le restent.
- **« Le jeu part à gauche »** : en solo, la caméra défilait toute seule 2 s après le départ (défilement automatique, pensé pour le coop et OUT!). Le jouet restait immobile (dérive mesurée nulle), c'est le cadre qui s'en allait. Le défilement est coupé en solo (`autoScrollSolo`, décoché). En coop et en OUT! il ne change pas.
- **Caméra qui se resserre** : le recul pompait quand un grappin ou un point d'intérêt entrait puis sortait du cadre. Elle recule toujours vite mais revient trois fois plus lentement, et le cadrage cible est moins large (1,15 au lieu de 1,3). Mesure sur 25 s de course dans la chambre et le couloir : aucune inversion de zoom, jouet entre 41 et 58 % de l'écran.
- **HUD (`ToyHud`)** :
  - cartes en dégradé avec reflet, ombre douce et halo de couleur ;
  - le chrono a une jauge de la nuit avec un soleil, et le mode de jeu dans la carte ;
  - barre des pièces plus fine, qui cache moins le jeu ;
  - étiquette J1 / J2 sur le portrait ; les pastilles en double du bas à gauche sont retirées.
- **Jouet dessiné hors de la map** (sous le lit, contre le mur du fond) : `ToyDepthAlign` décalait le modèle jusqu'à 25 cm en profondeur pour le « centrer » sur l'étagère visible, et se trompait de meuble, même sur des sols (palier de la cuisine, couloir du bas). Il est désactivé (`actif = false`). Le jouet est dessiné sur le couloir de jeu, là où sont ses collisions (décalage mesuré : 0 sur le parcours).

## Manette téléphone aux écrans de Mathis (Rafael, 17/12/2026)
- **Demande** : intégrer les nouvelles interfaces de manette de la page Figma « Manette Téléphone - Mathis ».
- **Outils** :
  - Claude Code ;
  - plugin Talk To Figma, avec un relais local sur le port 3055, parce que le fichier appartient à une autre équipe ;
  - Python (Pillow) pour ranger et détourer les images ;
  - Chrome sans interface pour les captures ;
  - MCP Unity pour compiler et lancer le jeu.
- **Ce qui a été fait** :
  - les 8 écrans (rejoindre, choix du jouet, attente, manette, panique, touché, pause, classement) sont refaits en HTML/CSS dans `serveur-manettes/public/index.html` ;
    - images exportées du Figma : fonds, portraits, têtes, icônes, cœurs, lune et soleil ;
    - police Bungee (licence OFL) ;
  - deux nouveaux messages, `cmd` (téléphone → jeu) et `state` (jeu → téléphone). Ils passent par `server.js`, `OutPhones` (événement `Command`, `SendJson`) et `ToyPhones` ;
  - `ToyScreens.Phone` applique les commandes aux écrans du jeu.
- **Corrections** :
  - pour extraire les fonds, les cadres ont été clonés hors de la page, puis les calques des clones retirés. Le fichier de Mathis est revenu à son état d'origine ;
  - les soleils sont nettoyés des restes de la barre du chrono (masque rond) ;
  - texte d'aide du grappin : « JOYSTICK : VISE, LÂCHE » devient « MAINTIENS : VISE, LÂCHE », puisque la manette n'a plus de joystick ;
  - la ligne du score passe sous les héros, car elle chevauchait le classement ;
  - « prêt » est remis à zéro au retour au titre. Sinon, après « quitter », le téléphone restait sur l'écran d'attente.
- **Vérifié** :
  - compilation Unity sans erreur ;
  - faux téléphone contre le jeu dans l'éditeur : choix de Clic, prêt → jeu, pause, reprendre, quitter → titre ;
  - captures des 8 écrans au format iPhone paysage.
- **À tester** : sur un vrai téléphone, et à deux.

## Lobby façon Fortnite pour le choix du jouet (Rafael, 17/12/2026)
- **Demande** : un lobby à la Fortnite pour choisir son perso en solo et en coop.
- **Fait** (`ToyScreens.Lobby` et `DrawPersos`) :
  - caméra de cinématique sur les vrais jouets, tournés vers elle, sur des socles lumineux créés pour l'écran puis détruits ;
  - étiquettes, rangées de persos cliquables, places du groupe et bouton PRÊT ;
  - à deux, les jouets sont écartés de 38 cm.
- **Réglages après captures** : le jouet était de dos (lacet −70° → +110°) ; la lumière des socles brûlait l'image (intensité 1,2 → 0,05) ; la caméra a été remontée au-dessus des peluches ; les flèches ont été déplacées au bout des rangées pour ne plus se chevaucher à deux.

## Passage chambre → couloir : deux quarts de tour (Rafael, 17/12/2026)
- **Demande** : au passage, le ou les jouets tournent sur leur droite, puis de nouveau sur leur droite.
- **Fait** :
  - `ToyLaneDoor` : au seuil, quart de tour vers la porte (0,18 s), traversée de face vers le couloir, puis quart de tour vers la droite du couloir (0,2 s) avant de repartir ;
  - nouveau champ `Proto25DPlayer.turnYaw`, qui ne touche que l'orientation, pas l'animation.
- **Testé** : relevé image par image de l'orientation (de face à droite → vers la profondeur pendant la traversée → de nouveau à droite).
- **Point d'attention** : vu du dessus, le premier quart de tour (de « face à droite » vers la porte, au fond de l'écran) est un tour vers la GAUCHE du jouet ; le second est bien vers sa droite. Le faire « à droite » obligerait à un trois-quarts de tour.

## Chambre agrandie vers l'arrière (Rafael, 17/12/2026)
- **Demande** : masquer le mur qui cache la vue au début, ou agrandir la map vers l'arrière dans Blender.
- **Diagnostic** :
  - le « mur » est le lambris gauche `ARCHI_Lambris_G` (X 0), à 11 cm de la caméra de départ ;
  - derrière lui il n'y a que du vide, car `ARCHI_MurGauche` a été retiré le 13/12.
- **Fait dans le jeu** (`ToyChambreArriere.cs`, à l'exécution) :
  - pas de modification du `.blend` de Rahman : il est en Blender 5.2 et le MCP Blender ne répondait pas ;
  - pas de modification de sa scène Niveau ;
  - la chambre est prolongée de 1,6 m (copies des pièces d'architecture), le lambris et la cimaise sont reculés, un mur est ajouté au fond ;
  - vérifié en capture au départ de la partie.

## Lobby = écran titre, façon Fortnite (Rafael, 17/12/2026)
- **Demande** (capture du lobby de Fortnite à l'appui) :
  - des socles sous les persos ;
  - les QR au-dessus des socles vides, toujours avec la map en fond ;
  - une UI améliorée ;
  - le lobby directement dans le menu, avec le choix du mode de jeu.
- **Fait** :
  - l'écran titre est devenu le lobby (`DrawLobby`, `UpdateLobby`) ;
  - socles 3D faits de cylindres (base, liseré lumineux, plateau, disque) ;
  - QR flottant au-dessus du socle vide ;
  - onglets JOUER / TUTORIEL / SCORES, panneau de mission, carte du mode (le J2 est ajouté ou retiré), bouton JOUER ;
  - phone « prêt » de tous les joueurs = départ.
- **Réglages après captures** : socles réduits (rayon 0,135 → 0,10) ; socle vide moins lumineux ; caméra rapprochée ; J2 placé à gauche du J1 pour libérer la droite ; panneau affiné.
- **Ensuite** : le TUTORIEL devient un mode de jeu (4ᵉ choix de la carte du mode, l'onglet est retiré) avec le multijoueur désactivé : J2 retiré, aucun J2 ne peut rejoindre, place libre « EN SOLO UNIQUEMENT ». Testé : JOUER lance le tuto avec le jouet choisi.
- **Pas vérifié** : le QR, car le serveur des manettes était arrêté (on voit « PAVÉ 1 OU CLIC » à la place).

## Lobby déplacé dans le salon, avec Ginger (Rafael, 17/12/2026)
- **Demande** : « vraiment un lobby comme sur Fortnite dans le salon, avec le chat en fond qui se déplace ».
- **Fait** :
  - les jouets sont posés sur le tapis du salon (X 48,5, Y 0,55) le temps de l'écran ;
  - Ginger, une copie du modèle du boss, marche entre X 47,3 et 49,6, s'arrête (toilette ou regarde autour) puis repart ;
  - retour au point de départ de la chambre au lancement.
- **Corrections après les tests** :
  - il n'y a pas de collisions hors du couloir de jeu : le jouet tombait et revenait dans la chambre. Il est maintenant tenu en kinématique ;
  - animation de chute bloquée : l'Animator est forcé au sol pendant le lobby ;
  - le rappel « hors cadre » se déclenchait (« RETOUR AU POINT DE REPRISE ») : il est coupé pendant le lobby, comme le boss et les passages ;
  - la caméra traînait dans le salon au départ : elle coupe net, avec `ToyCameraBlender34.Warped()`.

## Bêta WebGL en ligne avec mot de passe (Rafael, 17/12/2026)
- **Demande** : « on va faire un webgl pour avoir une beta en ligne », « avant de faire le webgl met un mot de passe pour accès anticipé », « on le remettra sur vercel ».
- **Outils** : Claude Code (Opus 5.5), Unity MCP (build), CLI Vercel, Chrome (tests en local puis en ligne).
- **En ligne** : https://out-beta-orpin.vercel.app (projet Vercel `out-beta`), mot de passe donné par Rafael.
- **Fait** (`Proto25DBuilder.BuildWebGL`, menu « 4. Build WebGL (proto25d) ») :
  - écran « ACCÈS ANTICIPÉ » avant le chargement : le jeu n'est téléchargé qu'après le bon mot de passe, retenu ensuite par le navigateur. Verrou côté navigateur seulement (empreinte du mot de passe dans la page) : il écarte les curieux, pas plus ;
  - build en gzip avec décompression dans le navigateur (70 Mo au lieu de 126 Mo, sous la limite d'envoi de Vercel), seulement pour ce build : les réglages du projet sont rétablis après ;
  - logo copié à côté de la page.
- **Corrections en cours de route** : le chargeur d'Unity 6000.0.40 (gzip + décompression dans le navigateur) plantait au démarrage (`cacheControl` et `cachedFetch` sur une URL vide) car il réclame un `workerUrl` que la page ne donne pas. La page lui fournit un worker vide (`Build/worker-vide.js`).
- **Repéré, pas corrigé** : en WebGL, les flèches ◀ ▶ ▲▼ des boutons du lobby s'affichent vides (symboles absents de la police).
- **Remettre en ligne** : lancer le menu de build, copier `anatidae-arcade/public/proto25d` (sans `info.json`) dans un dossier, puis `npx vercel deploy --prod` depuis ce dossier.

## Apparition de Ginger comme dans le trailer (Rafael, 17/12/2026)
- **Demande** : « dans la cuisine l'apparition de ginger bug, premièrement à son apparition il spawn sur lui-même dans le pot, alors qu'il doit faire comme dans le trailer en sortant ailleurs ; de plus après son apparition le pot est encore sur l'étagère alors que comme sur la vidéo il doit rouler par terre pour ne plus gêner ; dès qu'on arrive dans la cuisine il doit y avoir sa cinématique d'apparition ».
- **Outil** : Claude Code (Opus 5.5) + Unity MCP (tests en jeu au ralenti, captures).
- **Fait** (`ToyBoss.cs`, `IntroChat`) :
  - le pot tremble, explose ;
  - Ginger en jaillit (saut) et atterrit plus loin sur le plan de travail, face au joueur ;
  - le couvercle retombe sur le plan de travail et y reste (os détaché du pot) ;
  - le pot bascule, tombe par terre et roule jusqu'à s'arrêter hors du couloir de jeu ;
  - le déclencheur est à l'entrée de la cuisine et attend la fin de la cinématique de passage ;
  - caméra recadrée (plan de travail et sol dans le champ).
- **Corrections en cours de route** : le premier cadrage était trop serré (sol hors champ), il a été reculé. Après une vidéo de contrôle (images capturées dans Unity à 24 i/s, montées avec ffmpeg), le saut de Ginger passait sous le HUD : cadrage remonté, bond abaissé, HUD caché pendant les cinématiques de boss (`ToyHud.cs`).

## Tuto : grimper, suite dans le couloir, passage sans téléportation (Rafael, 17/12/2026)
- **Demandes** :
  - « C'EST PARTI ! » doit continuer la partie dans le couloir où le tuto s'arrête ;
  - le tuto doit apprendre à grimper ;
  - la transition chambre > couloir doit partir du toboggan, sans téléportation, jusqu'au tapis du couloir.
- **Fait** :
  - `PlayAfterTuto` ne recharge plus la scène ;
  - nouvelle étape GRIMPER (5/7) : course murale, hissage, zone de grimpe ou montée sur un meuble ;
  - `ToyRoomTransition` conduit le jouet du toboggan au tapis (X 8,3) puis rend la main ; elle le fait sauter s'il bute ;
  - le tuto attend la fin de cette cinématique avant d'afficher son écran de fin.
- **Bug trouvé** (relevé image par image) : `ToyLaneDoor` déplaçait le jouet avec la profondeur bloquée. Il restait au seuil puis était téléporté de 1,77 m. Les contraintes sont maintenant levées pendant le glissement.
- **Piège des captures Unity MCP** : l'outil de capture laisse parfois `Camera.main.targetTexture` rempli (erreurs « path1 »), et la vue Game se fige. Remettre `targetTexture = null`.

## Menu principal refait (Rafael, 17/12/2026)
- **Demande** : refaire l'UI du menu principal avec la dernière version du logo OUT!, le rendre navigable au clavier et à la souris, et le rendre cohérent avec la manette téléphone.
- **Outil** : Claude Code (Opus 5.5), Unity MCP pour les captures.
- **Fait** :
  - écran titre redessiné (`ToyScreens.DrawTitle`) avec le logo et le fond de la chambre repris de la manette de Mathis, les polices Bungee, Archivo et Space Mono, et les dégradés des boutons du téléphone ;
  - pause et choix du jouet passés au même style ;
  - souris sur tous les écrans : survol, clic, flèches et têtes du choix du jouet, bouton RETOUR, lettres du nom et VALIDER ;
  - le curseur se cache après 4 s sans bouger la souris (borne).
- **Bugs corrigés** :
  - avec un seul joueur, une flèche du clavier comptait pour J1 et J2 : le menu sautait de deux lignes (même chose pour la saisie du nom) ;
  - à la pause, Entrée reprenait toujours la partie au lieu de valider le choix ;
  - les images importées hors puissance de 2 étaient écrasées en carré (logo, portraits et têtes du tuto) : import refait sans redimensionnement.
- **À tester à la main** : souris et clavier en vrai (Unity ne laisse pas simuler ces entrées depuis l'outil).

## Tutoriel aux écrans de Mathys (Rafael, 17/12/2026)
- **Demande** : retravailler le niveau tutoriel avec les écrans de tuto de la page Figma « Interface - Mathys », puis (plus tard) les niveaux et leurs transitions. En cours de route : « pourquoi sur Unity c'est tout pixelisé ? ».
- **Outils** : Claude Code, plugin Talk To Figma (lecture des cadres T1 à T7, polices et mesures), MCP Unity (compilation, Play, captures, code dans l'éditeur pour sauter d'un écran à l'autre).
- **Ce qui a été fait** :
  - `ToyDemo` réécrit : accueil (T1), 6 étapes validées par le vrai geste (T2 à T6 + la porte), fin (T7) avec C'EST PARTI ! / REFAIRE LE TUTO ;
  - `ToyHud` : chrono en pause et « NIVEAU 1 · TUTO » pendant le tuto ; `ToyScreens` : accès pour le tuto ; `ToyPhones` : bouton de l'étape envoyé au téléphone, qui le fait briller ;
  - polices libres et portraits ajoutés dans `Resources/UI/`.
- **Corrections** :
  - rotations et zooms d'IMGUI faux avec l'échelle 1920 × 1080 (cercle pointillé géant) : calcul refait à la main ;
  - `ToyScreens` perdait parfois sa référence statique (titre affiché mais jeu « en cours », boutons du tuto sans effet) : elle est reprise à chaque image ;
  - pixelisation : option « Low Resolution Aspect Ratios » de la vue Game + affichage Windows à 125 % ; MSAA 4x ;
  - textes adaptés à la borne (joystick, B1, B2) et au téléphone, au lieu du seul texte « joystick » de la maquette.
- **Vérifié** : compilation sans erreur ; captures en 1920 × 1080 de l'accueil, des étapes 2, 4 et 5, et de la fin ; C'EST PARTI ! lance une vraie partie (chrono qui tourne).
- **Double saut remis** à la demande de Rafael (`Tuning_CURRENT.doubleJump`, ligne 26 de `Tuning/HISTORIQUE.csv`). Vérifié avec l'autopilote : le double saut part, et le tuto le reçoit. Les étapes glissade, grappin et « lire l'écran » ont aussi été validées en jeu.
- **Points d'ancrage** (demande de Rafael) : l'étape grappin explique que les points d'ancrage s'affichent tout seuls, avec un anneau rouge quand un crochet est à portée. Le texte, le repère et le bouton allumé changent selon que le crochet est loin, à portée ou attrapé. Les trois cas ont été vérifiés en capture.
- **À tester** : le tuto en entier à la manette, et sur un téléphone. Revoir les passages réglés pour un seul saut (tabouret de l'étage, palier du château), devenus plus faciles.
- **Repéré, pas corrigé** : au départ de la chambre, le lambris gauche (`ARCHI_Lambris_G`, scène Niveau de Rahman) se trouve entre la caméra et le jouet, qui est caché sur l'écran titre et au début du tuto.

## Lumières : couloir de l'étage trop lumineux (Adam, 17/12/2026)
- **Demande** : « dans des endroits il y a trop de lumière, comme le couloir ». Outils : Claude Code, CLI Unity (tour de la maison en jeu, une capture par pièce, luminosité mesurée sur chaque image avec Pillow).
- **Mesure avant** (centre de l'image, sur 255) : dans la chambre, 10 % des pixels dépassent 100 et aucun n'est brûlé. Sur la commode du couloir de l'étage, 10 % dépassent 176 et 3,6 % sont brûlés : grosse tache blanche sur le meuble où l'on joue.
- **Cause** : la lampe de la commode (`N2_LUM_Lampe_Commode`, intensité 0,6, portée 4 m) est posée juste au-dessus du plateau, et le couloir avait l'exposition la plus forte de l'intérieur (+0,5).
- **Réglages** (scène `Proto25D_Couloir_Lumieres` et valeurs par défaut de `ToyAmbiance`) :
  - lampe de la commode : 0,22, portée 2,6 m ;
  - appliques du couloir : 0,12 → 0,08 ;
  - couloir : exposition 0,5 → 0,25, soleil 1,4 → 1,2, halo 0,4 → 0,3.
- **Mesure après** : 10 % des pixels dépassent 128 sur la commode, et 1 % sont brûlés (ce sont l'abat-jour et l'ampoule, qui doivent briller). La chambre et les autres pièces sont inchangées.
- **Reste** : dans le couloir du bas, les cadres photo sont blancs uni et éblouissent (images non encore posées, voir `blender/niveaux/tableaux_salon.py` et les textures de `docs/niveaux/rework/textures/`).

## Images dans les cadres du couloir du bas (Adam, 17/12/2026)
- **Demande** : « mets les images dans les cadres du couloir du bas ». Outils : Claude Code, CLI Unity, Pillow.
- **Constat** : les 8 cadres `CI_Cadre_0..7` (scène Niveau) avaient une surface d'image sans coordonnées de texture et un matériau blanc (`SAL_Photo_*`) : des rectangles blancs qui éblouissaient.
- **Images** : les 8 tableaux peints par `blender/niveaux/tableaux_salon.py` le 04/12, jamais importés dans Unity. Ils sont réduits à 640 px (JPEG, 26 à 49 Ko) dans `Resources/Tableaux/` : photo de famille à la plage, phare sépia, lac de montagne, planche de tulipe, affiche champagne, ville de nuit, forêt dans la brume, tableau abstrait.
- **Pose** : nouveau script `Scripts/Lumieres/ToyTableaux.cs`. Au lancement, il cache la surface blanche de chaque cadre et pose à sa place un quad avec son image, recadrée au centre pour garder les proportions. La scène Niveau de Rahman n'est pas modifiée.
- **Vérifié en jeu** : les 8 images s'affichent à l'endroit, dans le bon sens et sans doublon ; console sans erreur.

## Jouets au milieu des étagères (Adam, 17/12/2026)
- **Demande** : « sur les étagères il se met sur les côtés, pas au centre, il court en l'air ».
- **Cause** : la physique garde le jouet sur le couloir de jeu (profondeur fixe), mais beaucoup d'étagères visibles sont 10 à 25 cm plus au fond. `ToyDepthAlign` devait décaler le modèle sur l'étagère, mais il cherchait le meuble par sa boîte englobante, se trompait (jusqu'à 25 cm de décalage sur des sols) et avait été coupé.
- **Nouvelle sonde** (`ToyDepthAlign.Probe`, réactivé) :
  - sous les pieds du jouet, elle teste tous les 2 cm en profondeur s'il y a une surface VISIBLE à hauteur des pieds : décor avec collision exacte (calque caméra), meuble avec sa propre collision, ou boîte englobante pour les maillages non lisibles (jardin) ;
  - les collisions de jeu invisibles ne comptent pas ;
  - si la bande porteuse est étroite (étagère), le modèle va en son milieu ;
  - si c'est un sol ou une grande table, ou s'il n'y a rien de visible, il reste sur le couloir.
- **Test** sur toute la maison : 1017 points de sol de la chambre au jardin. Les pieds du modèle sont au-dessus du vide en 395 points sans alignement, et en 90 avec. 305 points corrigés, aucun point bon qui devienne mauvais.
- **Ce qui reste** : des plateformes de jeu plus hautes que les objets visibles (dessus d'une rangée de livres ou d'assiettes debout, marches d'escalier). C'est un écart de hauteur dans la map, que le décalage en profondeur ne peut pas corriger.

## Radiateur et tous les cadres de la maison (Adam, 17/12/2026)
- **Demande** : « le chauffage blanc, il marche sur le côté », et « mets tous les cadres avec leurs photos ».
- **Radiateur** (couloir du bas) : la partie visible est 5 à 25 cm derrière le couloir de jeu. Sa collision de décor ne répond pas aux rayons (faces du dessus retournées), donc la sonde de `ToyDepthAlign` ne le voyait pas.
  - La solution de secours par boîte englobante couvre maintenant tout le décor, avec une présélection des boîtes sous le jouet et à hauteur des pieds, pour rester rapide : 0,18 ms par sondage.
  - Le jouet est recentré de 15 cm sur le dessus du radiateur.
  - Test sur 882 points de sol (chambre → salon) : pieds au-dessus du vide 341 → 34, aucun recul.
- **Cadres** : `ToyTableaux` pose 27 images.
  - Le mur de 8 cadres du salon reçoit les images prévues par `tableaux_salon.py`.
  - Photos de la cheminée et de la bibliothèque : cartes postales du frigo, Lisbonne et Le Caire.
  - Rebord de fenêtre du salon : dessin de voiture.
  - Photo de la commode de l'étage : famille à la plage.
  - Chambre : les deux dessins blancs au-dessus du bac du départ reçoivent la famille et la voiture.
  - Les 7 affiches scotchées du couloir de l'étage reçoivent des dessins d'enfant (OUT!, famille, voiture) et des cartes postales (New York, Tokyo, Troyes, Paris). Elles sont posées entières sur le papier blanc.
  - Les 9 images du frigo sont ajoutées à `Resources/Tableaux` (JPEG 640 px).
  - Vérifié en jeu : affiches et photo de l'étage, mur du salon, bibliothèque, rebord.

## Liste de Rahman faite à sa place (Adam, 17/12/2026)
- **Demande** : reprendre la liste « à faire » de Rahman, faire ce qui est faisable par nous, puis lui envoyer un message.
- **Déjà réglé, vérifié en jeu** :
  - le carton x ≈ 12,8 a sa collision (13/12) ;
  - le battant de la porte du couloir vers la cuisine se rabat contre le mur du fond ;
  - le dessous du canapé se voit à travers l'assise (fondu) ;
  - le mur `N2_MurGauche_RDC` n'est plus à ouvrir depuis que le salon a changé de place (`REWORK-MAISON.md`) ;
  - le grappin G2 du jardin accroche et mène à la tablette haute.
- **Décor de la moitié avant** du couloir du bas et de la cuisine :
  - le côté caméra était vide ; le mur du fond du couloir est déjà garni (patères, étagères, cadres, cartons) ;
  - script `blender/niveaux/ajouts_decor_avant_17-12.py` (Blender 5.2 en arrière-plan), dans un `.blend` à part pour ne pas toucher au fichier de Rahman ;
  - export `Map/Ajouts/AJ_Decor_Avant.fbx`, 178 objets, posés dans la scène Niveau (`Decor_AJ_Avant_17-12`) ;
  - cuisine : coin repas, chaise haute, coin du chat, tri, seau, courses, plante ;
  - couloir : paillasson, chaussures, bottes, portemanteau, trottinette, cartable, skate, panier à linge, ballon, ficus ;
  - tout est entre le mur avant et la caméra de jeu : rien ne passe devant le jouet.
- **Chemin B du jardin** (treillis de rosiers) :
  - 3 branches épineuses en alternance (danger) et une guêpe qui patrouille (`ToyGuepeVol` pour le vol) ;
  - montée ralentie de 0,55 à 0,42 m/s ;
  - bot : 8 s sans blessure en se décalant, blessé en montant tout droit (avant : 4 s).
- **Lanceurs** (`ToyLauncher`) :
  - le sursaut visuel faisait bondir le mur du fond de la cuisine et le ciel du jardin : le builder avait pris le plus gros objet proche, et les maillages ont leur pivot à l'origine. Le sursaut se fait maintenant autour du bas des pièces (`popGroup`), et le builder ignore les objets de plus de 1,2 m ;
  - panne aléatoire de la roue avant du vélo (30 %) : la roue s'écrase et tremble, petit saut mou. Bot : 2 pannes sur 10.

## Manettes téléphone dans la bêta en ligne, caméra coop (Rafael, 18/12/2026)
- **Demande** : « réactive les manettes, on doit les inclure au build, et on va travailler la caméra sur le mode coop ». Choix de Rafael : relais hébergé sur Render, et une caméra coop qui cadre les deux jouets.
- **Outils** : Claude Code (Opus 5.5), Unity MCP (tests en jeu), Node (test du relais).
- **Constat** : la bêta en ligne cherchait le serveur des manettes à `ws://localhost:8080`, donc sur le PC de chaque joueur. Vercel ne peut pas héberger ce relais.
- **Relais** :
  - `render.yaml` (service `out-manettes`) ;
  - `server.js` : adresse publique via `RENDER_EXTERNAL_URL`, au plus 200 parties, pas de partie « au hasard » pour un téléphone sans code en ligne, ping toutes les 25 s ;
  - `OutPhones` : wss/https quand la page en https donne `window.outManettes` (`OutPhones.jslib`, `OutPhonesServer`) ;
  - `Proto25DBuilder` : écrit cette adresse dans la page (`ManettesEnLigne`).
  - Testé en local : salle, téléphone et commandes relayés, QR vers l'adresse en ligne.
  - Reste à faire par Rafael : créer le service sur Render (compte), puis refaire le build et le redéployer.
- **Caméra coop** (`ToyCameraBlender34`) : voir `PROTO25D-CAMERA-GAMEFEEL.md` (Modes et retardataires). Vérifié en jeu avec deux jouets écartés de 1,2, 2 et 2,6 m.
- **Cinématiques après un game over** (« les transitions de caméra entre les niveaux et l'apparition de Ginger, on ne les a plus si on rejoue directement ») : quand Ginger attrapait le jouet, `ToyBoss.RestartGame` rechargeait la scène sans vider les mémoires statiques « déjà vu » (`ToyRoomTransition.seen`, `ToyBoss.introSeen`), qui survivent au rechargement. Elles sont maintenant vidées à chaque nouvelle partie (game over de Ginger, `ToyScreens.Reload`) et au lancement du mode Play. Un retour au point de reprise les garde. Vérifié en jeu : après le game over, Ginger est de nouveau caché dans le pot sur l'étagère et aucun passage n'est marqué comme vu.
- **Coop dessus / dessous du lit** (« quand des joueurs passent au-dessus ou en dessous, fais une vue de derrière en third person type GTA », « une vue un peu plus large pour que le joueur du haut voie aussi un peu le ciel pour les points d'ancrage ») : vue arrière dans `ToyCameraBlender34`, et recentrage vertical du cadrage coop. Testé par Unity MCP avec deux fausses manettes téléphone qui courent sur et sous le lit, vidéo enregistrée image par image. Corrections après les vidéos : champ élargi de 52 à 62°, ciel et ancrages gardés au-dessus du jouet du haut, marge sous le jouet du bas (il passait sous la barre de progression).
- **Logo du lobby** (« le logo OUT! est dans downloads ») : `Resources/UI/Menu/logo-out.png` remplacé par le logo « OUT! — Logo » de Mathis (réveil dans le O), exporté de Figma par Rafael (`Logo OUT!.png`, marges vides rognées, 661 × 303). Vérifié dans le lobby. Le build WebGL reprend ce même fichier pour l'écran de mot de passe de la bêta.
- **Jouets du lobby en idle** (« ils sont en mode panique ou falling, c'est pas idle ») : l'Animator jouait bien Idle, mais `ToyPersonality` croyait le jouet au bord d'un vide sur son socle (réflexe « vacille au bord ») et montait la panique à 0,6, d'où les bras qui moulinent. Dans le lobby, panique, vacillement et chute sont désactivés ; les petites animations de repos (regard autour) restent. Vérifié : panique 0 pour les deux jouets, capture du lobby.
- **Évier de la cuisine** (« on ne rentre pas à l'intérieur, impossible de récupérer la clé ») : le bloc de collision « meubles bas » (h 0,86) couvrait toute la ligne de 32,25 à 41,60, cuve comprise, donc on marchait sur un sol invisible au-dessus du fond de l'évier (0,70) et de la clé K1. Le bloc est coupé à l'évier (32,25–34,30 et 35,00–41,60) avec un bloc « sous l'évier » (0–0,67), dans `rework_layout.py`, `Rework_Gameplay.json` et la scène Niveau. Vérifié en jeu : le jouet descend au fond, ramasse K1, et ressort d'un saut (bord de 0,20 m, saut de 0,36 m).
- **Test de la PR #22 de Rahman** (branche locale `test/map-rahman-22`) : FBX réexportés depuis son `.blend` (copie, Blender 5.1). « 2. Construire la scène » effaçant les retouches à la main, la scène Niveau a été synchronisée avec les FBX sans reconstruction, seulement pour ce que touche la PR : couloir du bas (57 pièces ajoutées dont la lanterne G2 avec chaîne et rosace, 20 replacées : cadres, cimaise haute, radiateur), piste de voitures (9), pots du jardin (8, ancienne planche retirée). Rabats du carton DONS (`ToyFlaps`) branchés : ils se plient bien, mais vers l'intérieur du carton.
- **Caméra dans l'escalier** (« on voit rien en descendant ») : vue plongeante quand le jouet de tête est sur les marches (35° vers le profil, 28° de plongée en plus, recul × 1,6, visée devant et sous le jouet). Avant : caméra à hauteur du palier, plancher et barrière bébé devant le jouet. Vérifié par captures en haut, au milieu et en bas de la volée, avec retour à la vue 3/4.
- **Lanterne G2 du couloir du bas** (« pas de rigid body sur la lampe avec la clé dessus ») : la lanterne n'avait aucune collision, on la traversait au lieu de s'y poser pour prendre K2. Ajout d'un volume plein pour l'abat-jour (X 27,76–28,04, h 2,44–2,58) et d'un dessus praticable, dans `rework_layout.py`, `Rework_Gameplay.json` et la scène Niveau. Vérifié : le jouet se pose sur la lanterne et ramasse K2 ; le grappin G2 (dans l'ampoule) n'est pas gêné.
- **Lanterne G2 qui se balance** (« fais-la balancer quand on s'accroche ») : nouveau `ToySwingLamp` (pendule amorti autour de la rosace, 1,14 m). Accroché, la corde tire la lampe vers le jouet ; lâchée, elle repart sur son élan puis se calme. Le point de grappin et la lumière de la lampe suivent le balancement (la corde reste à l'ampoule). Pièces de la lanterne passées en non static (sinon regroupées au rendu, immobiles). Mis en place dans la scène Niveau et dans `Proto25DReworkBuilder` (refait à la reconstruction). Vérifié : environ 6° de penchée vers le jouet accroché, retour de l'autre côté au lâcher, calme en quelques secondes.
- **Escalier, suite** (« toujours le même problème de vue ») : la vue plongeante ne démarrait que sur les marches ; sur les cartons et la barrière bébé, on ne voyait pas l'escalier. Zone ajoutée sur le palier, zone de la volée agrandie vers le haut pour les sauts, zones passées dans le code (la scène avait gardé l'ancienne liste). Vérifié sur une vraie descente enregistrée (saut de la barrière, boosts) : plongée active du palier au bas des marches.
- **Map de Rahman à jour** : ses 2 commits de PR #22 poussés après mon premier export (bac à jouets détaillé et peluches ; plaques de la cuisinière agrandies, miroir) fusionnés, FBX réexportés, scène Niveau synchronisée (32 pièces du bac, pylônes de la piste, 12 pièces de la cuisinière, zones de danger des plaques déplacées comme dans son `rework_layout.py`).
- **Map de Rahman, 3e commit** (carton des dons fermé, cimaise haute du couloir du bas décalée, rabats à plat) : fusionné, FBX réexportés, rabats et cimaise recalés dans la scène Niveau. Le tout poussé sur la PR #22 (`feat/map-details-test`).
- **Ginger, combat de boss** (« barre de vie, moins réactif pour l'esquiver par-dessus, repos de 8 s toutes les 15 s, glissade = dégâts, un coup ramène le repos à 3 s ») : `ToyBoss` (états Repos et Vaincu, PV, demi-tour retardé, contact coupé pendant un survol) et `ToyHud` (barre de vie). Vérifié en jeu : double saut par-dessus sans perdre de PV, glissade pendant le repos = 6 → 5 PV et repos ramené de 5,9 s à 3 s.
- **Bêta en ligne, nouveau mot de passe** (18/12, donné par Rafael, non écrit ici) : empreinte changée dans `Proto25DBuilder` (prochains builds) et dans la page `anatidae-arcade/public/proto25d/index.html`, puis redéployée sur Vercel (`out-beta`). L'ancien accès mémorisé par les navigateurs ne marche plus.

## Aspirateur et stations retirés, par-dessus la #22 (Adam, 18/12/2026, branche `fix/sans-aspirateur`)
- **Demande** : « ferme la #24 et refais la suppression de l'aspirateur ».
- **Contexte** : Rafael avait intégré la map de Rahman dans la branche de la #22 le matin même. Ma #24 faisait doublon et entrait en conflit dans la scène Niveau (ToyFlaps du carton, GUID de `ToyFlaps.cs.meta`). Je l'ai fermée.
- **Changement** (scène Niveau, partie de la dernière version de `feat/map-details-test`) : suppression de `Danger_CI_Aspirateur` (zone de danger, robot `ToyBossAttacks` et son modèle), de `CI_Station_Aspirateur` (22 pièces) et de `N3_Station_Aspirateur`. Rien d'autre ne change dans la scène (73 objets retirés, aucun ajouté).
- **Git** : le pilote UnityYAMLMerge de `outils/config-git-unity.ps1` passe en `merge -h -p --force --fallback none`. Avant, git lui donnait des fichiers temporaires sans extension `.unity` : il ne savait pas les fusionner et ouvrait une fenêtre d'erreur (« Couldn't locate merge tool… »). Chacun doit relancer le script une fois.
- **Vérifié en Play** : plus d'aspirateur, on traverse sa zone (X 25,6 → 27,7) sans coup. Console sans erreur (hors serveur des scores).

## Boss du salon : l'aspirateur-robot sort de sous le canapé (Adam, 18/12/2026, branche `feat/boss-aspirateur-salon`)
- **Demande** : « mets l'aspirateur comme boss dans le salon, il sort du canapé ou quelque chose comme ça, fais un magnifique truc ».
- **Outils** : Claude Code, Unity par la ligne de commande (tests en Play, captures).
- **Nouveau script** `Scripts/Boss/ToyAspirateurBoss.cs` :
  - **cachette** : il dort sous le canapé (X 48,55), sur le couloir de jeu. Le canapé laisse 18 cm, le robot en fait 9 ;
  - **apparition (6 s)** quand un jouet passe X 46,2. Caméra au ras du sol face au canapé, deux yeux rouges qui clignotent puis s'allument dans le noir, coussins qui tremblent puis sautent. Puis explosion de poussière : il jaillit de sous le canapé vers la caméra en tournoyant, dérape, se cabre face à nous (titre « L'ASPIRATEUR-ROBOT – il dormait sous le canapé… plus maintenant ! ») et regagne le couloir ;
  - **territoire** : le sol du salon entre le pouf et l'âtre (X 47,30–52,20) ;
  - **trois attaques**, chacune annoncée (il tremble, ses yeux clignotent) :
    - **aspiration** : tire vers sa bouche les jouets au sol ou sur un meuble bas ;
    - **charge tournoyante** le long du sol ;
    - **geyser de poussière** : colonne de 1,2 m sous un jouet perché (coussins, guéridon, meuble TV), annoncée par des bouffées au même endroit ;
  - **dégâts** par `ToyPartyManager.HurtByDanger` (PV et fil, OUT! en versus). Après un coup, il recule et se calme ;
  - **dessin** : le modèle `RobotVacuum.fbx` est animé par le code (penché, tourné, secoué), sans le balai-anse. Poussière en particules (texture ronde générée), lumière rouge des yeux ;
  - **reprise** : `ToyBoss.ResetAll` le remet à zéro aussi (événement `ResetAllEvent`, une ligne ajoutée dans `ToyBoss`).
- **Scène Jeu** (`Proto25D_Couloir`) : `OUT_BOSS/Boss_Aspirateur` placé par le menu « 8b. Boss aspirateur (salon) » de `Proto25DBossBuilder`, sans refaire Ginger. Rien d'autre ne change dans la scène.
- **Corrections pendant les tests** :
  - posé d'abord à la hauteur de l'étage (Z 0 au lieu de −2,60) ;
  - lueur rouge trop forte ;
  - coussins projetés à plusieurs mètres : leurs objets ont leur origine au centre du monde, on les tourne maintenant autour de leur propre centre ;
  - geyser presque invisible : il était freiné et coupé au premier coup ;
  - dans le jeu, le sol sous le canapé se voit mal : une lueur rouge au sol trahit le robot.
- **Vérifié en Play** : cinématique complète, aspiration, geyser et charge font chacun perdre 1 PV. Aucune erreur venant du script.

## 18/12/2026 — Écrans de chargement et présentation de la map (Claude Code, Rafael)
- **Demande** : écrans de chargement façon Fortnite, et, au lancement d'une partie, une présentation façon Fall Guys qui parcourt la map de la fin au début en montrant bien Ginger et l'aspirateur (version d'Adam, fusionnée avant). Référence : `fallguys _anim.mp4`, dont les images ont été extraites pour en reprendre la structure (chargement, volet, survol avec bandeau, retour aux joueurs).
- **Fait** :
  - `ToyIntroPartie.cs` : chargement, volet, survol, décompte ;
  - branchements dans `ToyScreens`, `ToyHud` et `ToyBoss` ;
  - aperçus de Ginger et de l'aspirateur pendant le survol ;
  - 7 illustrations de chargement, rendues depuis le jeu (`Resources/UI/Chargement/`).
- **Corrections** :
  - le premier trajet traversait des murs (jardin, frigo, gros plan d'un buisson, mur de la chambre) : on passe maintenant d'une pièce à l'autre par un volet ;
  - plans du couloir et du départ recadrés ;
  - « COURS ! » s'affichait deux fois ;
  - illustrations des boss refaites, car placer le jouet avait déclenché leur apparition.
- **Vérifié en Play** : séquence complète (≈ 25 s), jouets figés puis libérés, chrono arrêté pendant le survol. Le chrono passe ensuite de 10 à 7 min, à la demande de Rafael.

## 18/12/2026 — Conseils en jeu et combat de l'aspirateur (Claude Code, Rafael)
- **Demande** : des petits conseils aux endroits où il faut faire demi-tour (couloir du bas, étagère), une explication pour battre Ginger et l'aspirateur à leur apparition, et le même combat que Ginger pour l'aspirateur.
- **Fait** :
  - `ToyConseils.cs` : 13 zones de conseil et des cartes de boss ;
  - `IBossBarre`, partagé par les deux boss ;
  - combat de l'aspirateur : recharge, glissade, K.O. ;
  - barre du HUD élargie quand le nom du boss est long ;
  - le QR du J1 dans le lobby, déplacé à gauche (il passait derrière le mode de jeu) ;
  - chrono passé à 7 min.
- **Corrections** :
  - le nom « L'ASPIRATEUR-ROBOT » chevauchait l'état dans la barre ;
  - une même glissade pouvait toucher deux fois ;
  - le rappel « IL RECHARGE ! » pouvait s'afficher après le K.O.
- **Vérifié en Play** :
  - conseil de demi-tour sur le carton des DONS ;
  - carte « COMMENT BATTRE » à la sortie de l'aspirateur ;
  - glissade pendant la recharge : 6 → 5 PV, et la recharge restante passe de 5 s à 3 s ;
  - K.O. affiché ;
  - console : 0 erreur.
- **Suite (même jour)** :
  - le boss du salon s'appelle maintenant « ASPIRO » (scène Jeu, carte de boss, survol) ;
  - rabats du carton des DONS : angle « à plat » calculé, au lieu des 70° qui les enfonçaient (jouets qui lévitaient) ;
  - nouveaux écrans « PLUS DE CŒURS ! → RETOUR AU POINT DE REPRISE » et « GAME OVER » (`ToyEcransDefaite.cs`).
  - Vérifié en Play :
    - rabats fermés au niveau des pieds du jouet ;
    - séquence de reprise complète ;
    - écran GAME OVER.
  - Incident : une retouche du fichier de scène pendant que Unity l'avait ouverte a bloqué l'éditeur sur « modified externally ». Elle servait à garder le nouveau nom sans les réglages de brouillard que l'enregistrement avait ajoutés. Débloqué avec « Reload ».
- **Suite** : chrono passé à 5 min ; coups de panique toutes les 15 s (`ToyPanique.cs`, bords rouges qui battent et message qui claque sous le chrono). Vérifié en Play à 15 s : « DÉPÊCHE-TOI ! » et « PLUS QUE 4:44 AVANT L'AUBE ». Première tentative sans effet : le nouveau fichier n'avait pas été importé par Unity (actualisation limitée aux scripts déjà connus).
- **Suite** : effets « pulse » sur les coups de panique (volume de post-process URP créé par le script : vignette rouge, aberration chromatique, déformation de l'objectif ; secousse de la caméra ; chrono qui bat et rougit). Vérifié en Play : battements à 15,15 s et 15,39 s (force 0,88 et 0,81), puis l'effet retombe.
- **Suite** : les téléphones vibrent en boum-boum à chaque coup de panique. Vérifié avec `faux-telephone.js` : messages `buzz` « panique » reçus à 15, 30 et 45 s.
- **Suite** : correctif du J2 fantôme en solo (2ᵉ manette qui ajoutait un J2 sans passer par le choix du mode). Vérifié avec deux fausses manettes :
  - connectées pendant une partie solo : 1 seul jouet, mode solo ;
  - J2 présent puis SOLO choisi au lobby : la partie démarre avec 1 jouet.
- **Suite** : modes solo (SOLO, TUTO) bloqués quand J2 est au lobby ; J2 peut quitter avec B2. Vérifié en Play : avec J2, SOLO devient COOP en une image, et un lancement en TUTO forcé démarre en COOP à 2 jouets.
- **Suite** : grimpe libre avec une touche à part (GRIMPER du téléphone = B5, C / pavé 4 au clavier).
  - Vérifié en Play avec une manette téléphone simulée : le jouet monte l'oreiller (0,61 → 0,75), puis la tête de lit (0,75 → 1,06), et se hisse en haut.
  - Corrigé pendant le test : la poussée contre le mur bloquait la montée par frottement. Ajout aussi d'un bond par-dessus les bords fins (rebord du bac).
- **19/12** : survol de la map, Ginger remplacé par un teasing (pot de whey qui tremble, carte « CE POT EST SUSPECT… »). Vérifié en Play : 9 images du plan de la cuisine, Ginger invisible, pot qui penche par à-coups.
- **19/12** : UI du grappin (viseur en surimpression, flèche hors cadre, retour téléphone).
  - Vérifié en Play :
    - chambre : le point est caché sous le chrono, la flèche « G 0,8 m » pointe vers lui ;
    - couloir : viseur « GRAPPIN » en haut du cadre, resserrement au lancer, éclair à l'accroche ;
    - fausse manette : `buzz` « vise » et « accroche » reçus, ainsi que des états avec `aim` à vrai.
  - Corrigé pendant le test : les crochets sont souvent au ras du haut de l'image, le viseur s'affiche donc jusqu'au bord.
- **19/12** : écran de connexion de la manette simplifié quand on arrive par le QR code (seulement REJOINDRE). Vérifié avec une capture de Chrome sans fenêtre en 844 × 390, avec un code dans l'adresse et sans code.
- **Suite** : saisie du code de la télé désactivée sur la manette (`SAISIE_CODE = false`) ; on ne rejoint plus que par le QR code. Vérifié avec une capture de Chrome sans fenêtre, avec et sans code dans l'adresse.
- **19/12** : salon (K3 déplacée sur la cheminée, montants de la cheminée escaladables), clés repérées pendant le survol, UI de ramassage façon Subway Surfers (slam au centre + panneau à barre segmentée). Tests en Play : escalade du montant jusqu'au manteau et ramassage de la K3 ; les 3 clés du salon ramassées à la suite (captures des 3 états du panneau). Icône de clé rendue depuis le modèle 3D (orientation corrigée après un 1er essai de profil).
- **Suite 19/12** : K1 du salon déplacée de sous le canapé (Aspiro) vers la table basse ; clés plus visibles (taille, halo, colonne de lumière) ; repères du survol agrandis et plan large du salon montrant ses 3 clés. Vérifié par captures du survol complet à vitesse normale.
- **20/12** : fil de remontage refait (cordelette dorée torsadée avec contour et perles de lumière, clé qui tourne au bout, lancer puis tirage, anneau d'arrivée), message du rappel au-dessus du jouet (TROP LENT ! / CHUTE ! / AÏE ! + cœur qui tombe), bandeau des messages restylé, corde du grappin avec contour et lueur, viseur rouge, « CLAC ! » / « TCHONG ! ».
  - Vérifié en Play par captures au ralenti : rappel après un danger, rappel « TROP LENT ! », lancer du grappin avec accroche.
  - Corrigé pendant les tests :
    - l'autocollant « VITE !! » chevauchait le message : il est caché pendant le rappel ;
    - le cœur qui tombait, puis le « -1 », passaient sur le sous-titre : trajectoire changée et « -1 » mis à droite des cœurs ;
    - le « CLAC ! » sortait de l'écran (crochet en haut du cadre) : il est gardé dans l'écran.
    - Un 1er test a été fait par erreur au lobby : la partie y était revenue après 60 s d'inactivité.
- **20/12** (suite) : playtest du jeu par Unity MCP (Claude pilote l'éditeur : lancement des parties par réflexion, téléphones simulés, captures planche contact). Bugs corrigés : retour au lobby pendant l'intro (inactivité), fondus des fonds de messages, « VITE !! » sur le message de panique, polices par défaut sur fin / record / scores / titres de pièce et de boss, matrice GUI invalide, carte QR, clés trop grosses. Faux bugs écartés : téléphones simulés non enregistrés dans `OutPhones` (bouton resté appuyé), borne absente en local. Détail : `PROTO25D-CAMERA-GAMEFEEL.md`.
- **20/12** (suite) : écran « Choisis ton mode » façon Fortnite, demandé par Rafael à partir d'une capture de Fortnite (vignettes illustrées + panneau de description), ouvert par un clic sur la carte du mode dans le lobby. Au passage, le survol de la souris ne délave plus les textes des menus.
- **20/12** (suite) : écran d'accueil avant le lobby (logo, accroche « AVANT L'AUBE. », bouton JOUER) demandé par Rafael ; corrigé après une 1re capture : voile à bord net, jouet trop sombre, transition sans fondu.
- **20/12** (suite) : cinématique d'accroche avant l'accueil, à la demande de Rafael, inspirée d'un court métrage Fortnitemares × FNAF (référence YouTube de Rafael ; seul le titre a pu être lu, pas la vidéo). Aspiro et Ginger poursuivent Cosmo dans la maison (doublures des modèles). Corrigé au fil des captures : doublure de Cosmo à 5 m (échelle réécrite par l'Animator), plans dans les meubles (poursuite déplacée à z = −1,75 après sondage), ballon au premier plan masqué, lueur et teinte rouges trop fortes.
- **20/12** (suite) : cinématique d'accroche reprise après le retour de Rafael (« attention aux passages à travers des tables / étagères, accentue l'effet panique ») : sondage des maillages du rez-de-chaussée pour borner les trajets, puis battement de cœur, caméra à l'épaule, lignes de vitesse, « !! » et sueur sur Cosmo. Vérifié sur 3 séries de captures.

## Jardin : treillis sans obstacles (Adam, 18/12/2026)
- **Demande** : les plantes collées au mur du jardin, qu'on doit grimper, blessaient le jouet et le faisaient reculer ; puis « supprime les épines, on doit juste grimper sans obstacles ».
- **Outil** : Claude Code (Unity par la ligne de commande).
- **Changement** (scène Niveau, à la demande d'Adam) : suppression des 3 branches d'épines `Grimpe_Branche_Epines_1..3` et de la guêpe `Grimpe_Guepe` (racine `Ajouts_17-12_Jardin`, ajoutées le 17/12). Le script `ToyGuepeVol.cs` n'est plus utilisé.
- **Vérifié en Play** : les 4 jouets montent le treillis d'une traite et se hissent sur le rebord en haut.

## Grappin : pose de suspension et caméra qui monte (Adam, 18/12/2026)
- **Demande** : « on dirait qu'il nage dans l'air » au grappin ; quand il prend le chemin du grappin, laisser la caméra monter un peu pour voir ce qu'il fait.
- **Outil** : Claude Code (Unity par la ligne de commande, rendus de contrôle en Play pour les 4 jouets).
- **Cause** : l'état `Grappin` jouait le clip `Grapple` en boucle (bras et jambes qui battent), accéléré par la vitesse du balancement. Le jouet faisait aussi demi-tour à chaque élan, quand on poussait en arrière.
- **Changements** :
  - `Proto25DPlayer` : clip figé sur une pose de suspension (`grappleHoldPose` = 0,875 : bras vers la corde, jambes pendantes). Le mouvement vient du balancement, de l'inclinaison le long de la corde et des jambes qui traînent (`ToyGrappleFx`). Au grappin, le jouet garde le sens de l'accroche.
  - `ToyCameraBlender34` : au grappin, la visée monte vers l'ancre (`grappinSuiviAncre` = 0,45, au plus `grappinMonteeMax` = 0,45 m), et l'ancre est gardée dans le cadre. Le lissage vertical fait la transition, à l'accroche comme au lâcher.
- **Vérifié** : sur le grappin G2 du jardin, la caméra monte de 0,3 m pendant le balancement, et la corde et l'ancre sont visibles. La pose est propre pour Cosmo, Clic, Banane et DuckBot. Compilation sans erreur.

## Grimpe sur le treillis : animation, orientation et caméra (Adam, 18/12/2026)
- **Demande** : « c'est pas encore réglé l'animation de monter en utilisant les plantes de mur ».
- **Cause** : la zone de grimpe (`ToyClimbZone`) ne déclenchait pas l'état `Grimper` : le jouet jouait le saut ou la chute en montant, de profil, et la caméra restait au sol (il sortait par le haut de l'image).
- **Changements** :
  - `Proto25DPlayer` : `IsClimbing` (accroché à une zone de grimpe). L'état `Grimper` est joué, au rythme de la montée, et se fige quand on s'arrête. Le jouet se tourne vers le mur, à mi-chemin avec l'axe de la caméra (`climbFaceCamera` = 0,5), parce que la caméra du jardin est très de biais : face au mur pile, on le voyait de profil.
  - `ToyProcedural`, `ToyPersonality` : pas d'étirement ni de pose « en l'air » pendant la grimpe.
  - `ToyCameraBlender34` : la visée suit la montée du jouet sur le treillis (`grimpeSuivi`).
- **Vérifié** : rendus en Play de Cosmo, Clic, Banane et DuckBot, vus de dos en train de grimper.
- **Banane Agent** (« il fait pas d'animation dans ça ») : il n'avait pas de clip de grimpe et jouait son saut. Nouveau clip `BananaAgent/Animations/Banane_Climb.anim` (0,8 s en boucle), calculé par code sur son squelette, ses axes pris sur ses os (le modèle est en Z vers le haut) :
  - les bras montent chacun leur tour contre le mur, l'autre main tient le treillis à hauteur d'épaule ;
  - les jambes alternent (genou remonté vers le mur, puis jambe tendue qui pousse) ;
  - buste penché vers le mur, avec un léger roulis et un petit rebond à chaque prise.
  - Branché sur l'état `Grimper` dans `Persos/BananaAgent.overrideController`, le contrôleur que lit le jeu. `Proto25DSkinsBuilder` le reprendra seul, par son nom.

## Test de la map de Rahman (PR #22) dans Unity (Adam, 18/12/2026, branche `test/map-rahman-22`)
- **Demande** : « fais la branche de test et réexporte sa map ».
- **Outils** : Claude Code, Blender 5.2 en ligne de commande, Unity par la ligne de commande.
- **Constat** : la PR #22 modifie `derniereversionrafael.blend`, alors que la map du jeu vient de `derniereversionpourraf.blend`. Le fichier de Rahman n'a pas les corrections du 13/12, le levier-cuillère de la cuisine ni les chaussures du couloir. Il contient un Ginger et un pot de whey immobiles dans la cuisine.
- **Fait sur une copie** (le `.blend` de Rahman n'est pas modifié) :
  - corrections du 13/12 (`corrections_ld_13-12.py`) ;
  - levier-cuillère et chaussures repris de la map actuelle ;
  - export des 6 pièces (`export_unity_proto25d.py`). Mêmes lumières par pièce qu'avant.
- **Scène Niveau** : les pièces y sont des copies (« Construire la scène » les détache des FBX). Les objets déjà présents prennent la nouvelle forme seuls. Sans relancer la construction, un script ajoute les 172 nouveaux objets, avec les matériaux URP comme le builder :
  - Ginger et le pot de la cuisine ne sont pas ajoutés : le jeu les fait apparaître ;
  - pas de collision sur ces détails (le builder en aurait mis sur la chaîne du grappin G2 et dans le bac de départ) ;
  - l'ancienne planche du pot du jardin est masquée, sa collision est gardée.
- **Vérifié en Play** : départ (bac à jouets), étagère à chapeaux, cimaise haute (vase, cadres et leurs images), grappin G2, cuisine, pots du jardin. Le jouet tient debout partout. Compilation sans erreur.
- **Rabats du carton DONS** (« normalement il y a des changements sur le carton ») : `ToyFlaps` posé à la main sur `Col_CI_plat_carton des DONS (ouvert)`, comme le fait `Proto25DReworkBuilder` (sorte `rabats`), sans relancer « Construire la scène ». Rabats `CI_Carton_5b_Rabat_0` et `_1`, charnières sur les bords du carton (X 24,60 et 25,20). Vérifié en Play : relevés au repos (−55°), couchés quand le jouet atterrit (+70°), redressés dès qu'il saute.

## Aspirateur-robot du couloir du bas retiré (Adam, 18/12/2026)
- **Demande** : « enlève l'aspirateur ».
- **Changement** (scène Niveau, branche `test/map-rahman-22`) : suppression de `Gameplay_Maison_RDC/Gameplay_CI/Danger_CI_Aspirateur` (X 25,4), avec sa zone de danger (`ToyHazard`) et le robot `Aspirateur_Robot` (`ToyBossAttacks`). Aucun script n'en dépend. La station de recharge (décor de la map) est gardée.
- **Vérifié en Play** : plus aucun aspirateur dans le jeu, aucun coup reçu dans le couloir du bas. Les erreurs de la console viennent d'URP et du serveur des scores, pas de ce changement.
- **À savoir** : il est encore décrit dans `rework_layout.py` et `Rework_Gameplay.json` (danger « aspirateur-robot », X 22,6–28,5). « Construire la scène » le remettrait.

## Station de recharge retirée et dernière version de la map de Rahman (Adam, 18/12/2026, branche `test/map-rahman-22`)
- **Demandes** : « enlève aussi le truc où il se charge » puis « récupère la PR de Rahman, la dernière ».
- **Station** : `CI_Station_Aspirateur` (X 26,45, 22 pièces) et `N3_Station_Aspirateur` (X 28,07) retirés de la scène Niveau. Ils restent dans le `.blend` : un réexport + « Construire la scène » les remettrait.
- **PR #22 (2 nouveaux commits)** fusionnée : plaques de la cuisinière agrandies et écartées, miroir remonté, carton des dons de la chambre fermé, cimaise haute décalée de 20 cm, `ToyFlaps` qui ferme le carton à plat sans rebond. Carte réexportée comme la fois d'avant (copie + corrections du 13/12 + levier-cuillère et chaussures).
- **Correction de la première synchro** : les objets que Rahman a **déplacés** gardaient leur ancienne place dans la scène (elle contient des copies détachées des FBX). Ils sont recalés sur sa map seulement si la scène n'avait pas été retouchée à la main : 6 dans la chambre (rabats du carton), 20 dans le couloir du bas (cimaise haute et ses pièces, miroir…), 21 dans la cuisine, 7 dans le salon. Le tabouret de l'étage garde la version de la scène (même hauteur, élargi par Rafael).
- **Scène** : zones de danger des plaques recalées (X 36,29–36,49 et 36,79–36,99), réglages de `ToyFlaps` du carton du couloir mis aux nouvelles valeurs (55°, amorti 34).
- **Vérifié en Play** : le carton se ferme quand le jouet est dessus et se rouvre quand il part ; plus de station ; on traverse sa zone (X 25,6 → 27,7) sans coup ni blocage ; une plaque fait mal, l'espace entre les deux non ; la collision de la cimaise haute suit le visuel (X 19,00–27,40). Console sans erreur.
- **22/12** : sons et musiques du jeu (`ToyAudio.cs`), à la demande de Rafael. Pas de génération audio disponible (le fournisseur fal.ai n'est pas configuré), donc tout est synthétisé par le code : 4 musiques en boucle (lobby, poursuite, couche de panique, nappe de l'intro) et une trentaine de bruitages. Ils sont branchés sur les événements du jeu et sur la cinématique d'intro. Un vrai fichier dans `Resources/Audio/` remplace le son du même nom. Ajouts tirés de la liste de sons de l'équipe (doc WR505C) : remontage, tic-tac des 10 dernières secondes, réveil à l'aube, glissade, alerte. Vérifié par export WAV (niveaux) et relevés en Play. Corrigé au fil des tests : miaulement joué 3 fois, réveil masqué par l'écran de fin, génération du lobby trop lente (1,3 s → 0,16 s grâce au cache des notes).
- **24/12** : arènes de boss et cinématiques de K.O., à la demande de Rafael (« dans la cuisine on empêche le joueur de sortir… pareil pour Aspiro au salon »).
  - Fait : murs de sortie tant que le boss n'est pas vaincu, réveil forcé du boss au contact du mur, cinématique de K.O. (Ginger s'effondre, Aspiro se retourne sur le dos), musiques de boss et voix de chat et d'aspirateur refaites (`ToyBossArene.cs`, `ToyAudioBoss.cs`).
  - Les vrais enregistrements n'ont pas pu être téléchargés (OpenGameArt refuse les accès automatiques, Freesound demande un compte) : sons synthétisés plus réalistes (formants pour le chat, turbine et souffle pour l'aspirateur), remplaçables par fichier.
  - Corrigé au fil des tests : rappel caché sous la barre de vie du boss, barrière trop fine, caméra du K.O. d'Aspiro masquée puis coincée dans le meuble TV (Aspiro est maintenant éjecté vers un endroit dégagé), barrière placée à la hauteur d'un jouet lointain, étapes sautées si une image prend du retard.

- **25/12** : combat contre Ginger et défaite, à la demande de Rafael (« on puisse attaquer Ginger en atterrissant sur lui de haut comme dans Mario ou en lui glissant dessus par derrière… se heal d'une barre toutes les 45 secondes… quand on perd nos 3 cœurs c'est game over »).
  - Fait : coups sur Ginger en lui retombant dessus (le jouet rebondit) ou en glissant dans son dos, à tout moment ; soin de 1 PV toutes les 45 s (et plus de remise à neuf quand le joueur perd ses cœurs) ; plus de cœurs = game over ; deux musiques de boss refaites dans d'autres styles que la musique de base.
  - Corrigé au fil des tests : un saut sur la tête manqué quand l'image saccade (comparaison avec l'image précédente).

- **25/12 (suite)** : combat d'Aspiro aligné sur Ginger et podium de victoire, à la demande de Rafael (« fais le 3, 6 pour l'écran de victoire fais un podium »).
  - Aspiro : saut sur son gros bouton jaune (point faible du modèle, qui clignote) ou glissade dans son dos, sonné 1,2 s avec étincelles, demi-tour retardé de 0,6 s pour qu'on puisse passer dans son dos, soin de 1 PV toutes les 45 s. Conseils et texte du mur du salon mis à jour.
  - Podium (`ToyScreensPodium.cs`) : à la sortie de la maison, podium à trois marches construit à l'arrivée ; les jouets y dansent, les boss vaincus prennent les places restantes ; confettis, projecteurs, caméra qui tourne, score en bas.
  - Corrigé au fil des tests : Aspiro se retournait instantanément (glissade dans le dos impossible), podium surexposé par les projecteurs, Aspiro posé de travers sur la marche, étiquette du gagnant sur le bandeau du titre.

- **26/12** : clé K3 du couloir du bas déplacée, à la demande de Rafael (« change l'emplacement de la clé du couloir qui est dans le carton, elle est inatteignable »). Elle était dans le bloc plein du carton DONS ; elle passe sur le carton, entre les rabats (`ToyCorrectifsNiveau.cs`, sans toucher la scène de Rahman). Vérifié en Play : on monte l'escalier de cartons depuis la console et on ramasse la clé en sautant sur le carton.

- **26/12 (suite)** : défauts du podium et bilan des clés, à la demande de Rafael (« dans le récap de la partie avec des points montre les clés récupérées / oubliées, d'ailleurs les clés doivent apporter des points »). Les clés valaient déjà 250 points ; le bilan le montre maintenant pièce par pièce sur l'écran de fin. Podium : clés oubliées et flaques proches cachées, libellé SCORE décalé. Testé en solo et à deux joueurs : saisie du nom, top 10, retour au menu ; écran de l'aube vérifié.

- **29/12** : emotes en partie et sur le podium, à la demande de Rafael (« les persos ont des emotes intégrées, fais en sorte qu'on puisse en faire durant la game et sur le podium »). Chaque perso reçoit la liste de ses emotes (Cosmo 1, DuckBot 2, Banane Agent 2, Clic 0), qu'on fait défiler en jeu (E / pavé 0 / Bas) et sur le podium (gauche / droite, B3) ; le clip de l'état Emote est remplacé à la volée par une surcharge d'Animator propre au joueur. Corrigé au fil des tests : une emote commencée avec un autre perso gardait son nom et son clip (relance au changement de perso et à l'arrivée sur le podium).

- **29/12 (suite)** : chapitre 2, rue et égouts, à la demande de Rafael (« récupère la map de Mathis, améliore-la niveau level design et fais un chapitre 2 dessus », puis son histoire : camion poubelle, phase OUT! à défilement, carton de jouets qui tombe dans les égouts, 3 niveaux d'égouts et un boss). Rafael fait le camion poubelle animé et le boss ; le reste est fait ici.
  - Blender : `blender/niveaux/build_egouts.py` construit les égouts dans `niveau_route_v1.blend` (collection `EG_EGOUTS`, X 99,5 → 157, quai à Z −7,50, sous la rue) d'après l'image de référence de Rafael : pierre bleue, néons cyan, garde-corps et échelles rouges, vannes, cascades, portes chaudes. Il y a 3 niveaux et le repaire : 25 plateformes, 8 grappins, 9 clés, 5 zones d'eau et 3 radeaux (valise, tapis, coussin de Mathis). Les rendus de contrôle sont faits en EEVEE.
  - Unity : menu « 10. Chapitre 2 » (`Proto25DChapitre2Builder.cs`) → scène additive `Proto25D_Chapitre2.unity`. Scripts `Scripts/Chapitre2/` : déroulé (`ToyChapitre2`), camion provisoire et déchets (`ToyCamionPoubelle`), crue (`ToyCrue`), radeaux (`ToyRadeau`), carton des prisonniers (`ToyCartonJouets`). La caméra 3/4 a un défilement imposé, et une sortie du cadre devient fatale dans la rue. Le HUD connaît les pièces du chapitre 2. Le lobby a une carte CHAPITRE (touche C).
  - Corrigé au fil des tests : égouts qui dépassaient au-dessus de la rue (tout descendu de 3,5 m, terre et puits ajoutés), rendu trop sombre puis trop bleu, test qui revenait au menu (inactivité mise à 0 dans le script de test, puis jouet immobile laissé derrière par la caméra : c'est la règle de la rue).

- **29/12 (soir)** : égouts refaits en version 2, à la demande de Rafael (« améliore les égouts », avec un brief détaillé : développer l'architecture et le gameplay, pas seulement décorer ; zones variées, territoire du rat motard de plus en plus marqué, arène en vraie salle à plusieurs niveaux).
  - Blender : `build_egouts.py` réécrit. Les égouts vont de X 99,5 à 180 et comptent 5 salles : collecteur voûté, station de pompage, décharge, grande citerne à crue, repaire du rat motard. Il y a 57 plateformes tirées de l'architecture (quais, tuyaux, passerelles, pompes, conteneurs, pneus, dalles), 6 grappins, 12 clés, 10 radeaux, des routes hautes et basses et une alcôve cachée. Le décor est regroupé en 39 maillages par salle et par famille, pour un FBX de 2,5 Mo. La bibliothèque compte une soixantaine de matériaux (béton vieux et mouillé, briques, carrelage, rouille, métaux peints, caoutchouc, eau croupie, mousse…). Il y a aussi des lampes de chantier dont certaines clignotent, des néons cyan, des puits de lumière, et une brume volumétrique pour les rendus.
  - Unity : le builder lit les 5 salles. Seul le calque GP a des collisions. La crue est lue dans la boîte de Blender (3,1 m en 30 s). Les rayons et la brume sont cachés. Les matériaux transparents (cascades) sont convertis. Le HUD et le bilan des clés sont à jour.
  - Corrigé au fil des tests : cône de lumière fusionné au décor qui blanchissait tout l'écran à l'arrivée (rayons séparés et cachés dans Unity), couvercle de conteneur bleu géant, jets de vapeur dessinés trop gros, 12ᵉ clé manquante.

- **29/12 (nuit)** : éclairage et textures des égouts, à la demande de Rafael (« pour l'éclairage inspire-toi de celui de la map 1 », puis « travaille les textures, détails, etc. pour que ce soit uni avec la map »).
  - Éclairage : les égouts reprennent la recette de la maison (`ToyAmbiance` d'Adam). Ils ont 6 nouvelles pièces dans `ParDefaut` : la rue, puis une teinte par salle, en alternant le froid et le chaud (collecteur bleu, néons cyan ; pompage sodium ; décharge verte et feux ; citerne bleu profond ; repaire rouge et magenta). Chaque pièce a un soleil doux de face avec ombres, un ambiant en dégradé, un brouillard et un étalonnage. Les lampes passent par `Proto25DLighting.Tune`, comme celles de la maison : elles étaient jusqu'à 5 fois trop fortes, et l'ambiance du jardin s'appliquait sous terre. Les émissifs sont plafonnés. Les feux vacillent et les lampes `_Clignote` ont des coupures (`ToyLumiereVivante`). Chaque salle a aussi une sonde de reflets.
  - Textures : `blender/niveaux/textures_egouts.py` génère 8 textures répétables, avec leur normal map : briques, pierre de taille, béton, panneaux, carrelage, bois, métal peint, rouille. Elles sont claires et multipliées par la couleur du matériau, pour que la teinte reste celle de Blender. `build_egouts.py` donne aux lots des UV en mètres (projection cubique) ; le builder associe les matériaux aux textures (table `Textures`).
  - Corrigé au fil des tests : la rue de Mathis, qui passe au-dessus des égouts jusqu'à X 116, cachait le soleil (ses ombres sont coupées pendant la phase Égouts) ; les taches du béton étaient trop fortes au sol ; la station de pompage et la décharge étaient trop sombres ; la citerne était trop claire. Planche : `docs/niveaux/chapitre2/unity-egouts-v2-eclairage.png`.

- **29/12 (nuit, suite)** : intégration du boss des égouts et du camion poubelle de Rafael (« intègre le rat avec animation d'apparition, barre de vie de boss, etc. », puis « commence la première partie du niveau avec le jet de déchets »).
  - Outils : Claude Code (Opus 5.5), Blender 5.1 en ligne de commande (GLB → FBX), Unity MCP (compilation, reconstruction, tests en Play, captures).
  - Fait : `ToyRatBoss` (apparition, attaques, K.O.), sons et musique synthétisés, arène du repaire ; camion animé et jets de déchets en cloche avec les vrais déchets du modèle.
  - Corrections : clips du rat sans effet (os racine perdu à l'import, réglé par `preserveHierarchy`), caméra de l'intro masquée par le tuyau, rat trop grand devant la caméra (échelle 0,07), sous-titre de K.O. d'Aspiro sur le rat, camion trop près de la caméra (déplacé sur la voie du fond).
- **30/12** : repaire du rat motard refait et rue du camion corrigée (« retravaille la moto… il manque pas mal de rigid body, le level design est totalement à revoir », puis « le camion n'est pas aligné sur la route, enlève tout ce qui est sur la route… améliore le jet de déchet »).
  - Outils : Claude Code (Opus 5.5), Blender 5.1 en ligne de commande (`build_egouts.py`, export FBX), Unity MCP (reconstruction, tests en Play, captures).
  - Fait : audit automatique des pièces sans collision dans `build_egouts.py` ; zone Z5 réécrite (rempart en blocs pleins, arène avec passerelles suspendues, pont roulant et 2 crochets, moto-trône à l'échelle du rat sur une estrade) ; chaussée de la rue vidée à la construction (76 objets cachés) ; camion au milieu de la route, solide, 7,8 m devant le cadre ; jets de déchets balistiques (ombre, rebonds, poussière, éclats, salves, fumée).
  - Corrections : moto trop grande et grossière, marches d'échafaudage sans sol, décor traversable, pont de tuyaux qui cachait le rat, piles de pneus en « ressorts », capsules dorées en barres ; camion coupé en haut de l'image (5,6 → 7,8 m). Blender bloqué par le manque de mémoire : export repris après un redémarrage du PC.
- **30/12 (suite)** : « l'animation du jet de déchet du camion n'est pas cohérente, il jette plusieurs déchets qui disparaissent ; rajoute des obstacles qui font qu'on doit glisser en dessous, et par moments plusieurs à la fois ».
  - Analyse du clip ThrowGarbage dans Unity : les 20 déchets de la benne y sont éjectés vers l'arrière, puis reviennent quand Rolling reprend.
  - Fait : pose de la benne figée pendant le jet, la vraie pièce lancée et rechargée ; nettoyage hors du cadre ; encombrants (radiateur, meuble bas sur pieds) à glisser dessous, en série, avec alerte au sol et transparence au passage.
  - Corrections pendant le test : encombrants empilés les uns sur les autres (le sol se mesurait sur le précédent), jouet caché par l'encombrant pendant la glissade. Puis « on m'a dit de glisser mais on ne pouvait pas glisser en dessous » (meuble) : une glissade ne démarrait pas à l'arrêt contre l'obstacle ; ajout de `ForceSlide` et vide porté à 0,11 m.

## Présentation du chapitre 2 et écrans de chargement (Rafael, 30/12/2026, branche `feat/chapitre-2-route`)
- **Demande** : « la preview de niveau sur le chap 2 est celle du chap 1, faut en faire une à part en montrant les égouts et le camion », puis « fais des écrans de chargement pour le chap 2, qu'on affiche peu importe le chapitre ».
- **Outil** : Claude Code (Opus 5.5) avec Unity MCP, tests en Play.
- **Fait** :
  - `ToyIntroPartie` : chargement, survol et astuces propres au chapitre 2 (arrêts sur le Rat King et sur le camion) ;
  - `ToyCamionPoubelle.Presenter` place le camion devant le départ pendant le survol ;
  - `ToyChapitre2` place les jouets dans la rue avant le décompte ;
  - 5 écrans de chargement pris en jeu avec la caméra MCP (`chargement_camion`, `_ratking`, `_collecteur`, `_pompage`, `_citerne`), ajoutés au tirage au hasard.
- **Corrections après les tests** :
  - le décompte se faisait dans la chambre, et la poursuite démarrait pendant le survol (GAME OVER « hors cadre ») ;
  - le Rat King était coupé par le cadre ;
  - la caméra était trop près du camion ;
  - l'étiquette « LA STATION DE POMPAGE » débordait ;
  - la vue de la décharge a été écartée, parce qu'un trou de la voûte laisse voir le ciel.

## Rue du chapitre 2 : déchets, rythme, caméra et clés (Rafael, 30/12/2026, branche `feat/chapitre-2-route`)
- **Demande** :
  - « ne rends pas invisibles les obstacles quand on passe devant » ;
  - puis « plus de déchets et un rythme de jet irrégulier, caméra plus rapide, et déplace les clés : la première est derrière le spawn ».
- **Outil** : Claude Code (Opus 5.5) avec Unity MCP.
- **Fait** :
  - les encombrants restent opaques (transparence de `ToyEncombrant` retirée) ;
  - jets plus nombreux et irréguliers (tirage aléatoire, rafales, salves de 2–4, plus de détritus) ;
  - caméra de la rue à 0,48 m/s au lieu de 0,40, et poursuite de 50 s au lieu de 60 ;
  - garde-fou : la chute commence si la caméra arrive à la bouche avant la fin du chrono ;
  - 3 clés dans la rue (`ToyChapitre2.clesRue`) ;
  - en départ direct au chapitre 2, les clés de la maison (dont celle du jardin, juste derrière le départ) sont retirées du jeu et du bilan ;
  - la rue est ajoutée au bilan des clés du podium.
- **Tests en Play** :
  - écart entre deux jets : 2,2 s, puis 1,2 s, 0,65 s et 1,2 s ;
  - clés comptées : seulement celles du chapitre 2 ;
  - ramassage de la 1re clé de la rue : 1/3.
- **Pas testé** : une course complète à la nouvelle vitesse. Le pilote automatique ne glisse pas sous les encombrants, et il sort du cadre.
- **Suite** : « on voit les déchets en l'air quand le camion jette ».
  - Cause : des déchets de la benne restaient figés en l'air, 4,5 à 5,8 m derrière le camion. Leur pose « benne pleine » était relevée sur ce qu'affichait l'Animator, parfois la fin du clip ThrowGarbage (déchets éjectés). Le clip ralentit avec la vitesse du camion.
  - Correction : la pose est lue une seule fois dans le clip Rolling à t = 0 (`SampleAnimation`), puis imposée en permanence.
  - Testé en Play : rien en l'air après plusieurs jets, et la benne reste pleine.


## Rework de l'UI : maquette (Rafael, 31/12/2026, branche `feat/chapitre-2-route`)
- **Demande** : « un rework complet de l'UI de jeu ». Périmètre : tout (HUD, moments, chargement, lobby, pause, fin et scores). Garder la DA, avec des pictos mieux dessinés et une UI plus propre, car l'actuelle fait « cheap ». Maquette d'abord, intégration Unity ensuite.
- **Outil** : Claude Code (Opus 5.5), maquette sur une toile Claude (8 planches 1920 × 1080).
- **Fait** :
  - direction « autocollants vernis façon logo OUT! » : bord encre épais, tranche dessous, reflet clair, aplats bonbon. Le verre sombre semi-transparent disparaît ;
  - 31 pictos dessinés en SVG dans un seul style (vie, clé, chrono, lune / soleil, boss, boutons B1–B3, glissade, menus, scores…) ;
  - écrans : HUD, moments (clé, VITE !!, barre de boss, hors cadre du chapitre 2), chargement, lobby, pause, fin avec nom et top 10 ;
  - portraits recadrés depuis les rendus `Tuto/portrait-*.png`, plus nets que les `Head_*.png` actuels.
- **À faire après validation** : exporter les pictos en PNG dans `Resources/UI/`, puis refaire `ToyHud`, `ToyScreens`, `ToyIntroPartie` et les écrans de fin.

### Suite : HUD inspiré de Crash Bandicoot (31/12/2026)
- **Demande** : « inspire toi de crashbandicoot pour revoir les HUD ».
- **Ce qui change dans la maquette** (Claude, artifact canvas) : on reprend les principes du HUD de Crash, pas ses éléments graphiques. Les panneaux disparaissent : chaque compteur est un gros picto penché suivi d'un gros chiffre au contour encre. Le compteur de clés est en haut à gauche, le chrono et la jauge de la nuit au centre, la tête du jouet et ses cœurs à droite.
- **Affichage à la demande** : les compteurs entrent en glissant quand ils changent (clé ramassée, coup reçu), le chiffre saute, puis ils ressortent après 3 s. En course, il ne reste que le chrono. Le nom de la pièce s'affiche 3 s à l'entrée. Le rappel des boutons est retiré du HUD.
- Nouvelle planche « 1b · Quand le HUD apparaît » (4 états) ; le panneau VITE !! des Moments passe au même style.

### Suite : gros messages en onomatopées (31/12/2026)
- **Demande** : « pour les gros message du type OUT, dépêche-toi ou game over utilise des formes d'onomatopée qui ajouteraient du stress avec tremblement d'écran etc ».
- **Fait** (Claude, planche « 2b · Gros messages ») : bulles d'explosion de BD à pointes (SVG générées), lettres penchées une à une, doublure rouge / sarcelle décalée qui simule l'image qui tremble, traits de vitesse, et vraies animations CSS (coupées si le système demande moins d'animations).
  - OUT! : pop + secousse forte 0,4 s + ralenti ;
  - VITE !! : bat chaque seconde avec « TIC » / « TAC » et bord rouge qui pulse ;
  - GAME OVER : écran grisé, le mot tombe et écrase tout, « CRAC ! » ;
  - petits cris : AÏE !, BOUM !, CRAC !, VROUM !, SPLATCH !, GRRR !, avec les réglages de secousse proposés.
- **Décision de Rafael (31/12)** : le lobby façon Fortnite (écran titre et choix du jouet réunis dans le salon) reste tel qu'il est. La planche Lobby est retirée de la maquette, et l'intégration ne touchera pas à cette partie de `ToyScreens`.
- **Décision de Rafael (31/12)** : la pause reste aussi comme aujourd'hui (planche retirée). L'écran de fin dépend du chapitre :
  - **6a · fin du chapitre 1** (après le podium) : bilan du chapitre, carte « À SUIVRE · CHAPITRE 2 · LA DÉCHETTERIE » sur la rue, CONTINUER avec compte à rebours de 5 s, ÉCRAN TITRE ;
  - **6b · fin de partie** (chapitre 2 fini) : « LES JOUETS SONT LIBRES ! », score par chapitre + total, nom en 3 lettres, top 10 ;
  - **6c · game over** : le mot GAME OVER en onomatopée qui tremble, la pièce où l'on a perdu, REJOUER LE CHAPITRE (1 ou 2) ou ÉCRAN TITRE ;
  - les 3 écrans ont la même frise des 12 pièces (chapitres 1 et 2) : faites, en cours, ratée, à venir, boss.

### 31/12/2026 — Intégration du rework de l'UI dans Unity (Claude Code, Unity MCP)
- **Prompt** : « rejouer le chapitre, c'est mieux, tu peux intégrer ça ».
- **Fait** :
  - les icônes de la maquette sont rendues en PNG (Chrome sans fenêtre) ;
  - nouveau kit `ToyHudKit` ;
  - HUD façon Crash refait ;
  - gros messages en onomatopée (`ToyGrosMessages`) ;
  - bilan de fin du chapitre 1 (`ToyFinChapitre`) ;
  - game over avec REJOUER LE CHAPITRE ;
  - podium adapté à la fin du chapitre 2.
- **Tests en Play** (captures dans `Assets/Screenshots/`, non versionnées) :
  - HUD calme / actif / clé / VITE ;
  - OUT! ;
  - game over du chapitre 1 puis relance auto ;
  - bilan du chapitre 1 et passage à la rue ;
  - game over dans la rue puis relance au début de la rue.
- **Corrections** :
  - kit renommé `ToyHudKit`, car `ToyUIKit` existait déjà (Adam) ;
  - les clés du game over sont comptées pour le seul chapitre perdu ;
  - les clés du bilan sont comptées depuis `ToyKey.Tous` (le compteur par pièce avait perdu celles de la maison) ;
  - après « rejouer le chapitre 2 », le jouet est replacé dans la rue tant que le réveil des scènes le renvoie dans la chambre.
- **Test en coop** (demande de Rafael, « pense à tester en coop avec plusieurs barres de vie ») :
  - captures `coop_hud2`, `coop_ko2`, `coop_gameover`, `coop_rejouer`, `versus_hud` ;
  - corrigé : les cœurs de J1 disparaissaient pendant que ceux de J2 restaient seuls ;
  - corrigé : la pastille d'un joueur K.O. flottait dans le vide ;
  - corrigé : le bandeau K.O. était caché par la barre du boss ;
  - corrigé : le HUD restait visible derrière le game over ;
  - corrigé : « rejouer » perdait J2.

### 31/12/2026 — Égouts en 3 zones (Claude Code, Blender en ligne de commande)
- **Prompt** : « aggrandir la map égout sur blender pour avoir 3 zones ; RAZOR, BRUISER, RAT KING (la plus longue) … tu supprimeras la moto ».
- **Fait** dans `blender/niveaux/build_egouts.py` :
  - nouvelles sections ZR (atelier de Razor), ZB (ring de Bruiser) et ZT (territoire du Rat King) ;
  - Z3 et Z4 décalées de +10, Z5 de +52 (`debut_decalage` / `fin_decalage`), moto retirée ;
  - PNJ posés tout seuls, marqueurs de sous-boss et de gardes, caméras et brume mises à jour.
- **Méthode** : construit et rendu en ligne de commande sur une copie, puis copié dans `niveau_route_v1.blend`. Sauvegarde d'avant gardée hors du dépôt.
- **Vérifié** : 103 plateformes, 15 clés. L'audit ne signale que des crochets, des poutres et quelques petits objets posés sur les blocs, comme dans le repaire d'origine.

### 01/01/2027 — Chapitre 2 : intégration des sous-boss, des rats et du jouet à sauver (Claude Code)
- **Demande** (Rafael) : « fais les 4 étapes que t'avais prévu » : réexporter la map, décaler les X en dur, intégrer les modèles avec les PV demandés, rendre les rats de base tuables d'un saut sur la tête. Plus le carton et le jouet à sauver.
- **Fait** :
  - nouvel export GLB → FBX générique (`blender/export_persos_ch2.py`) ;
  - `ToyRatBoss` passe à plusieurs instances, avec les clips en champs et l'arrivée à moto ;
  - nouveau script `ToyRatSoldat` ;
  - arènes par boss ;
  - tables de pièces, frise, survol et constructeur mis à jour ;
  - carton et hibou animés.
- **Testé en jeu (MCP)** : rat écrasé d'un saut, coup de tuyau, RAZOR (barre de 5 PV, coup, K.O.), arrivée à moto du Rat King (10 PV), K.O., ouverture du carton et sortie du hibou, frise à 15 pièces.
- **Corrections** :
  - 5 rats patrouillaient sous des passerelles trop basses pour leur sauter dessus. Le constructeur cherche maintenant une place dégagée, et les rats font demi-tour devant un plafond bas.
  - Le rat posé sur le quai d'arrivée des égouts est retiré.

### 01/01/2027 — Proposition de lore centrée sur la panique (Claude Code)
- **Demande** (Rafael) : améliorer le lore existant (maison, clés, hibou, camion, égouts, Rat King) autour du thème de la panique, en l'adaptant au gameplay actuel. Les scènes d'explication se feront en vidéos Blender.
- **Fait** : revue des systèmes existants (chrono, `ToyPanique`, boss, arènes, crue, rats, clips des modèles), puis `docs/LORE-PROPOSITION.md`. Il contient le synopsis, les 2 chapitres pièce par pièce, la transition, le passé du hibou et du Rat King, les scènes, le décor qui raconte, les pistes de panique (marquées existant / à faire) et le rythme.
- **Rien n'est modifié dans le jeu** : la proposition est à valider par l'équipe.
- **Mise à jour** : le hibou est dans un **carton** et pas dans un sac-poubelle (son GLB est animé ainsi). Lore **validé par Rafael** le 01/01/2027 ; `CHAPITRE-2-LD.md` renvoie vers lui.

### 01/01/2027 — Lore en jeu (panique, hululement, récit) et retours de test du chapitre 2 (Claude Code)
- **Demande** (Rafael) : intégrer les messages de panique, le hululement de Hulo et les textes de récit du lore validé ; commencer les cinématiques. Puis, pendant le travail, des corrections :
  - le survol du chapitre 2 divulgâche les égouts et leurs boss ;
  - il faut un second survol avec le Rat King et Hulo après la chute ;
  - les déchets recouvrent les clés ;
  - toucher un déchet ne doit pas tuer ;
  - Razor et Bruiser sont dans des objets solides ;
  - il faut vérifier les collisions de la map.
- **Fait** : `ToyPanique` (messages selon le moment), `ToyHulo` et `ToyAudioRat` (hululement synthétisé et bulle à l'écran), `ToyRecit` (encadrés de récit). Dans `ToyIntroPartie` : survol de la rue seule, second survol des égouts, textes sans divulgâchage. Frise « ??? ». `ToyCamionPoubelle` (pas de déchet sur une clé, canettes sans dégâts). Constructeur du chapitre 2 : place libre des sous-boss testée sur les triangles, collisions des radeaux.
- **Corrections en cours de route** :
  - le premier test de place libre ignorait les gros maillages fusionnés du décor, donc Razor et Bruiser restaient dans les blocs ;
  - le Rat King flottait au-dessus de son trône vide pendant l'aperçu, puis était caché derrière l'estrade : il est maintenant au sol et le plan est plus bas ;
  - le sous-titre de la carte du camion débordait.
- **Testé en jeu** : survol de la rue, second survol des égouts (Hulo, Rat King, Bruiser, Razor) et collisions des radeaux vérifiés. Captures dans `Assets/Screenshots/ch2_survol_*`.
- **Cinématiques Blender** : prompt prêt pour un sous-agent, pas encore lancées.

### 01/01/2027 — Cinématiques Blender du lore, scènes 4, 5, 6 et 10 (Claude Code, Blender 5.1 en ligne de commande)
- **Demande** (Rafael) : préparer les 4 vidéos du lore validé :
  - le carton de Hulo jeté dans le camion ;
  - les grappins des rats ;
  - le Rat King et « LE MOUCHARD... » ;
  - l'épilogue jusqu'au podium.

  Avec aperçus, storyboard et entrée de journal. Rien dans `unity/`, pas de commit.
- **Outils** : Claude Code + Blender 5.1 headless (`-b -P`), Eevee, ffmpeg pour les animatics. Aucun téléchargement, aucune génération d'image par IA : tout est fait avec les GLB de Rafael et des formes simples créées par script.
- **Fait** :
  - `blender/cinematiques/build_cinematiques_lore.py` : reconstruit `lore_cinematiques.blend` en 18 s, à partir d'un fichier vide, sans ouvrir la session partagée. Il contient 4 scènes (`CINE_04_Camion`, `CINE_05_Grappins`, `CINE_06_RatKing`, `CINE_10_Epilogue`), avec :
    - les décors : rue et maisons à l'aube, bouche d'égout, repaire (trône de déchets, néons, affiches « LE MOUCHARD », grilles, veilleuse), tunnel à grille, podium ;
    - les GLB importés et animés en NLA (camion `Rolling` / `ThrowGarbage`, carton, Hulo, Rat King, rats, grappins, Cosmo, DuckBot, Banane) ;
    - des caméras cuites image par image, avec secousses aux chocs ;
    - les sous-titres collés à la caméra et les effets : ondes du hululement, poussière, étincelles, confettis, flash et fondu au blanc.
  - `blender/cinematiques/render_apercus.py` : images-clés en 1280 × 720, animatics en 640 × 360, et un mode `test=` rapide pour régler les plans.
  - `docs/cinematiques/` : 12 images-clés, 4 animatics et `STORYBOARD.md` (plans, durées, caméras, clips, sons `ToyAudio`, textes).
- **Problèmes rencontrés** :
  - Les rigs Roblox (camion, carton, hibou) contiennent un « Icosphere » parasite à la racine : supprimé à l'import.
  - Le hibou est décalé de −2,5 unités dans son GLB. Il ne rentre dans le carton qu'avec le rapport d'échelle de Unity (carton 0,34 / hibou 0,16 = ×2,18) : repris tel quel.
  - Le hibou, DuckBot et Banane regardent vers +Y, le reste vers −Y : rotation réglée par modèle.
  - La benne du camion contient des déchets géants qui cachaient le carton : masqués dans la cinématique 4.
  - En headless, `frame_set` ne réévalue que la scène active. Les scènes 5, 6 et 10 sortaient une image figée. Corrigé : un lancement de Blender par scène (`-S`).
  - Le rendu AgX délavait tout (aspect pastel brumeux, loin de la DA juicy). Passé en « Standard », avec un ciel moins fort et des lumières baissées.
  - Blender 5 : actions à slots (`action_slot` sur chaque bande NLA), compositeur en groupe de nœuds (`compositing_node_group`) pour le bloom, nœuds de shader cherchés par type.
- **Reste à faire** : validation de l'équipe, rendu final en 1080p, sons manquants (camion, néon, rue), intégration en `VideoPlayer` dans Unity.

### 01/01/2027 — Tests en jeu du lore, des déchets et des rats (Claude Code)
- **Demande** (Rafael) : « teste tout ».
- **Méthode** : scénarios automatiques dans Unity (téléportation du jouet, captures à chaque texte, message et hululement). Ce n'est pas une partie complète jouée à la manette.
- **Résultats** : 17 textes de récit sur 18 affichés (« ENCORE UNE CLÉ ! » non déclenché), messages de panique de chaque phase, hululements calme / panique / joie, clip PANIC du hibou. Déchets : 123 points de chute calculés autour des clés, aucun à moins de 0,45 m ; 19 déchets posés en vrai, aucun sur une clé. Canettes : 5 contacts, 0 cœur perdu.
- **Corrigé** : rat-soldat qui refrappait en boucle, panique par-dessus le compteur de la rue et la barre de boss, bulle par-dessus les cœurs, panique de Hulo en retard, ancien texte « LES JOUETS SONT LIBRES ! » remplacé par « HULO EST LIBRE ! ».

### 01/01/2027 — Invulnérabilité de 3 s après un cœur perdu (Claude Code)
- **Demande** (Rafael) : « regarde pour simplifier ; perdre un coeur offre 3 s d'invulnerabilité ».
- **Fait** : une seule règle dans `Proto25DPlayer`, à la place du répit propre aux rats. Boss, déchets, zones de danger et chutes la suivent. Le jouet clignote.
- **Tests en jeu** (jouet qui n'esquive pas) : zone de danger permanente = un cœur toutes les 4 s (rappel + 3 s) ; rat-soldat = un cœur toutes les 5,9 s (1,2 s à l'origine) ; rue = 3 cœurs en 24 s ; Rat King = 1 cœur en 15 s ; chute pendant la protection = aucun cœur perdu. Ginger, Aspiro et la coop n'ont pas été testés.

### 01/01/2027 — Cinématiques 6 et 10 : le vrai repaire du jeu (Claude Code)
- **Demande** (Rafael) : « t'es sûr que le repaire des rats est bien les égouts dans la cinématique ? on dirait pas ».
- **Correction** : le repaire des scènes 6 et 10 avait été inventé par l'IA (sol brillant, murs violets, trône-canette) au lieu de reprendre celui du jeu. Le script exécute maintenant `blender/niveaux/build_egouts.py` dans un fichier vide et garde la salle Z5 : c'est le décor du jeu, sans ouvrir `niveau_route_v1.blend`. Ajout d'un canal, de bouches d'égout qui coulent et d'un mur de briques ; plans de la 6 et de la 10 recadrés. À retenir : regarder le décor existant avant d'en construire un.

### 01/01/2027 — Cinématiques : vraie rue et flashback du « mouchard » (Claude Code)
- **Demande** (Rafael) : reprendre aussi la rue de la map Blender, faire le flashback où Hulo prévient Ginger qui chasse les rats, et l'ajouter à la liste numérotée « car il faut comprendre pourquoi les rats le considèrent comme un mouchard ».
- **Fait** :
  - scènes 4, 5 et 10 (grille et podium) dans la vraie rue de Mathis : `decor_rue.py` exécute `build_route.py` dans un fichier vide, sans ouvrir `niveau_route_v1.blend` ;
  - nouvelle scène 6 bis, `CINE_06B_Flashback` (10 s), dans la vraie cuisine du jeu, avec Ginger et ses clips ;
  - ligne « 6 bis » ajoutée au tableau des scènes de `docs/LORE-PROPOSITION.md`, storyboard mis à jour.
- **Corrections en cours de route** : lampadaires réglés pour AgX qui brûlaient l'image en « Standard », camion ramené à l'échelle de la rue (3,6 → 2,6 m), plaque d'égout d'origine en double, jouets cachés par les plantes.
- **Retours avant rendu final** (Rafael) : rien devant le camion au plan 1 de la 4, Rat King trop petit au plan 1 de la 6, jouets trop petits sur le podium de la 10, vidéos sans texte (Unity les affichera dans le style du jeu).
  - Fait : caméra de la 6 qui finit sur le Rat King, marches du podium à l'échelle des jouets, minutage des textes exporté dans `docs/cinematiques/textes.json`.
  - Trouvé au passage : projecteur des phares monté à l'envers (disque blanc sur la calandre), et ombres des 3 millions de faces des maisons qui multipliaient le temps de rendu par 3 à 4.

### 01/01/2027 — Cinématiques lues par le jeu, tests des boss et build WebGL (Claude Code)
- **Demande** (Rafael) : « vasy prépare la 1 2 3 » (lecteur vidéo, tests manquants, build WebGL).
- **Fait** : lecteur `ToyCineVideo` avec les 5 aperçus Blender (4, 5, 6, 6 bis, 10), sons et textes ajoutés par le jeu, 5 sons synthétisés, passage avec B1 deux fois.
- **Corrigé grâce aux tests** : Ginger attrapait (game over) un jouet encore protégé par les 3 s ; « ENCORE UNE CLÉ ! » sortait dans la rue, avant les rats.
- **Tests en jeu** : enchaînement des vidéos 4, 5, 6 et 10 en solo et en coop jusqu'au podium ; Ginger et Aspiro avec les 3 s de protection (aucun cœur perdu pendant la protection, coups normaux ensuite).
- **Build WebGL** : un premier build réussi, chapitre 2 et vidéos compris (115 Mo, contre 70 Mo le 17/12). Un second, avec les textes du jeu sur les vidéos, a été annulé à la fermeture de Unity : à refaire.
- **Ensuite** (Rafael : « build rien, intègre les vidéos dans le gameplay ») : les 5 vidéos jouées dans l'ordre en solo avec les textes du jeu ; passage vérifié avec B1 (manette téléphone simulée). Corrigé : deux messages superposés à la fin de la rue, bouton « PASSER » trop petit.
- **Pas testé** : le jeu dans Chrome, la 6 bis en coop, le bouton B1 de la borne.

### 02/01/2027 — Retours de test des égouts : rats, collisions, HUD (Claude Code)
- **Demande** (Rafael) : rats mal placés et trop passifs, caisses et mur traversables, messages superposés sur le HUD, barre de vie toujours affichée, cinématique du saut dans les égouts.
- **Fait** : placement des rats calculé par script, approche et attaque au tuyau, collisions corrigées, pile de messages, cœurs permanents, première version de la cinématique 05b.
- **Erreur de l'IA corrigée** : caisses générées sans couvercle ni côtés ; un rat posé dans une caisse.
- **Vérifié** : audit des collisions dans Blender (il ne reste que la terre et des poutres hors de portée). Testé ensuite dans l'éditeur : quatre collisions, pile de messages, cinq rats et soldats qui approchent et frappent, K.O. en sautant dessus.
- **Ensuite** (Rafael) : présentation du niveau animée (Hulo qui pleure, les 3 boss, les rats). L'ancien carton à barreaux, oublié dans le décor, cachait Hulo : retiré.

## 02/01/2027 (suite) — Branchement des cinématiques
- **Demande** (Rafael) : pendant que l'autre agent finit les rendus, lire les textes dans le fichier, brancher les 9 vidéos et caler les sons des K.O.
- **Fait** (Claude Code) : boîte de dialogue façon Pokémon, enchaînements 5 → 5b → 6 et K.O. du Rat King → 10 → podium, secours si une vidéo manque, deux sons de métal.
- **Corrigé après test** : 6 s d'écran noir quand un fichier manquait ; « K.O. ! » du jeu affiché par-dessus la vidéo.
- **Ensuite** (Rafael) : soldats coincés déplacés, rats trop proches écartés, écran de fin du jeu entre la cinématique 10 et le podium. Corrigé après capture : fond blanc de l'écran de fin, clés du territoire oubliées dans le bilan, rat posé sur le podium.

### 02/01/2027 — Cinématiques du chapitre 2 : rendu final des 9 vidéos (Claude Code)
- **Demande** (Rafael) : finir toutes les cinématiques en 1080p, ciel du jeu dans la scène du carton, plus de dialogue, affichage façon Pokémon qu'on peut accélérer ou passer.
- **Fait** : ciel de nuit du jeu (4, 5, 5b), 05b reprise, 3 mises à terre des boss (`build_cine_ko.py`), couronne du Rat King modélisée par script (6, K.O., 10), 35 répliques dans `docs/cinematiques/textes.json`. Planches et textes validés par Rafael avant le rendu, une réplique réécrite par Rafael.
- **Erreurs de l'IA corrigées** : boss qui flottaient pendant la chute (contact calculé sur les boîtes et non sur les sommets), pose au sol qui disloquait les modèles, raccord faux entre le K.O. du roi et la 10, fichier Blender écrasé par une commande mal écrite (reconstruit).
- **Rendu** : deux files en parallèle n'allaient pas plus vite et saturaient la carte ; le rendu a ensuite été coupé par manque de mémoire vive, puis repris là où il en était.
- **Vérifié** : format, nombre d'images, images extraites de chaque vidéo. Pas vérifié : lecture dans le jeu, sons, dialogues à l'écran (côté Unity, à faire).
- **Défaut connu** : quelques brins d'herbe au-dessus de la bouche d'égout dans la 5.
- **Vidéos finales** : les 9 (1080p) sont dans le jeu, contrôlées (durée, format, images noires) et jouées en entier dans l'éditeur.
