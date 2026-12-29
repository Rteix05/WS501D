# Proto 2,5D : caméra « diorama », rythme et animations (26/11/2026)

Projet Unity : `unity/anatidae-toolkit` dans le dépôt (depuis le 10/12/2026), scène `Assets/Proto25D/Proto25D_Couloir.unity`, découpée en 3 scènes additives (Jeu, `_Niveau`, `_Lumieres` : voir `docs/TRAVAIL-EN-EQUIPE.md`). Il contient N1 (la chambre) et N2 (le couloir), avec Cosmo.

- **Le projet est passé en URP** (17.0.4), avec Cinemachine 3.1.3 et Splines 2.7.2.
- **Sauvegarde d'avant migration** : `Desktop/anatidae-toolkit_sauvegarde_avant_URP_2026-11-26.zip`.
- **Le proto 2D OUT! (`Assets/OUT/OUT.unity`) s'affiche toujours normalement** : c'est vérifié.

## Reconstruire

Les menus sont dans **Anatidae > Proto 2,5D** :

| Menu | Rôle |
|---|---|
| 0. Passer en URP | Crée `Assets/Settings/URP/OUT_URP.asset` et l'assigne. Convertit les matériaux Standard en URP Lit. |
| 2. Construire la scène | Reconstruit tout, y compris les menus 6 et 7. |
| 6. Caméra Cinemachine (diorama) | Remonte la caméra, les rails, le Volume et les gestionnaires. |
| 7. Animator de Cosmo (Blend Trees) | Passe les clips en Generic, crée `Cosmo.controller` et équipe les Cosmo. |
| 5. Test pilote automatique | Parcourt les niveaux et écrit les captures et le log dans `Proto25D_Autopilot/`. Depuis le 27/11/2026, au rez-de-chaussée (x ≥ 15,3), le bot suit **étape par étape les routes principales** de `blender/niveaux/rework_layout.py` (couloir inférieur, cuisine, salon : sauts, grappins, lanceur, leviers). Chaque étape ratée est notée « ÉCHEC » avec une capture `NN_echecKK`, puis le bot est replacé au point visé pour tester la suite. Le résumé des échecs est en fin de log. |
| 8. Lumières confortables | (27/11/2026, v2) Adoucit l'éclairage qui faisait mal aux yeux : intensités fixes par type de lumière (lampes 0,6, fenêtres 0,5, ambiance 0,3, remplissage 0,2, LED 0,25), ambiant (0,20 ; 0,19 ; 0,27), couleurs désaturées de 30 %, ombres seulement sur les spots principaux, émissifs plafonnés à 1, tonemapping Neutral, bloom 0,12 (seuil 1,5), **profondeur de champ gaussienne légère** (arrière-plan lointain seulement, plus de Bokeh). Appelé aussi par le menu 2. Réglages en tête de `Editor/Proto25DLighting.cs`. Le renderer URP est en **Forward+**. En jeu, `ToyOcclusionFader` efface aussi le premier plan proche de l'objectif (`nearCameraDistance`), et `ToyCameraManager` a les champs `flouLeger`, `flouDebut` et `flouFin`. |
| 10. Ambiance par pièce | (10/12/2026, Adam, v2) Pose `Lumieres_Ambiance` (`Scripts/Lumieres/ToyAmbiance.cs`) et `Lumieres_Soleil` dans la scène **Lumières**. **Éclairage de diorama** : une seule lumière principale avec ombres douces, qui vient du côté ouvert (caméra), en biais et d'en haut. Sa couleur, sa force et son angle changent avec la pièce : lune froide dans la chambre, aube dorée dans la cuisine, rose dans le salon. Par pièce aussi : ambiant en dégradé plus sombre (pour que le relief se voie), brouillard léger teinté, Volume d'étalonnage (exposition +0,35, contraste, saturation, tons froids / chauds, halo des lampes). Fondu de 1,5 s d'une pièce à l'autre. Les petites lumières n'ont plus de bord net : angle intérieur des spots à 10 %, portée minimale de 2,2 m pour les LED et veilleuses, intensités plus basses. Les anciennes directionnelles (« lune » et « ambiance ») sont désactivées. Aperçu dans l'éditeur sans Play (la pièce suit la vue Scene). Rien n'est enregistré dans la scène de Jeu : les réglages globaux sont remis avant chaque sauvegarde. En jeu, les murs du décor projettent leur ombre des deux côtés. |
| 11. Occlusion ambiante (SSAO) | (10/12/2026, Adam) Ajoute l'occlusion ambiante au renderer `OUT_URP_Renderer` : coins, dessous des meubles et contacts au sol plus sombres (effet maquette). Intensité 1,4, rayon 0,22 m, à demi-résolution pour la borne. Appelé aussi par le menu 10. **À tester en WebGL sur la borne** (coût GPU). |
| (10, suite) Détails d'ambiance | (10/12/2026, Adam) `ToyAmbianceDetails` sur `Lumieres_Ambiance`, avec le shader `Proto25D/RaiLumiere` (additif, fondu près de la caméra et dans le brouillard). Il ajoute **des rais de lumière** devant les lumières de fenêtre et de porte (3 plans croisés, bords doux, 8 rais), **des poussières** qui flottent dans chaque rai, **une sonde de réflexion par pièce** (boîte du décor, calculée au lancement : les sols brillants reflètent la pièce) et le **feu qui vacille** (en Play). Une courbe de teinte calme les bleus et violets (`bleusCalmes`), car les murs peints saturaient. `LUM_Veilleuse_Etoile` est éteinte (liste `Retirees` de `Proto25DLighting`). Les réglages de chaque pièce se voient **en direct** dans l'Inspector, en Play comme dans l'éditeur. |

Les shaders de Cosmo (`Proto25D/CouleurVertex`, `Contour`, `Lumineux`) ont été réécrits en HLSL URP. Ils ont maintenant des passes d'ombre et de profondeur.

## Hiérarchie de la scène

```
OUT_CAMERA
├─ Main Camera        Camera (FOV piloté) + CinemachineBrain + post-traitement URP activé
├─ CM_Jeu             CinemachineCamera, priorité 10, FOV 40°
│  │                  ├ CinemachineSplineDolly      rail de la pièce, auto-dolly « point le plus proche »
│  │                  ├ CinemachineRotationComposer cadrage, amortis, zone morte, anticipation
│  │                  ├ CinemachineGroupFraming     recul min/max en multi
│  │                  └ ToyHeightOffset             hauteur = dernier sol touché
│  └─ CM_Emote        CinemachineCamera enfant, priorité 0 → 20 pendant une emote, FOV 30°
├─ Cible_Groupe       CinemachineTargetGroup (jouets + ancres de grappin)
├─ Rail_N1_Chambre    SplineContainer + ToyCameraRail (30 nœuds)
├─ Rail_N2_Couloir    SplineContainer + ToyCameraRail (43 nœuds)
└─ Volume_Diorama     Volume global : profondeur de champ Bokeh, bloom, vignette
OUT_Systemes          ToyCameraManager + ToyOcclusionFader + ToyPartyManager
```

## Réglages de l'Inspector (valeurs posées par le builder)

### CM_Jeu, cadrage
- **Angle** : yaw 15°, pitch 12°, FOV 40°. Ces constantes sont en tête de `Proto25DCameraRigBuilder.cs`.
- **SplineDolly**
  - unités : Distance ;
  - rotation : Default (c'est le Composer qui oriente) ;
  - amorti de position : 0,35 / 0,6 / 0,35 ;
  - auto-dolly : NearestPointToTarget. `ToyCameraManager` règle le décalage arrière à chaque image ; c'est lui qui donne l'angle trois-quarts.
- **RotationComposer**
  - position à l'écran : (−0,04 ; −0,06) ;
  - **zone morte : 0,06 × 0,26**, haute exprès, pour que les sauts ne fassent pas bouger la caméra ;
  - limites dures : 0,75 × 0,8 ;
  - **amorti : X 0,35 (réactif), Y 1,8 (très amorti)** ;
  - anticipation : 0,22 s, lissage 8, Y ignoré.
- **GroupFraming**
  - mode : HorizontalAndVertical, taille 0,62 ;
  - DollyThenZoom avec dolly entre −0,45 et +0,10 m, puis FOV entre 34 et 50° ;
  - ajustement latéral : ChangeRotation.

### CM_Emote
- Follow en espace monde, à 0,5 m devant le jouet.
- Composer visant la poitrine (+0,08 m).

### Blends (`Assets/Proto25D/Camera/OUT_Blends.asset`)
- **Jeu → Emote** : EaseInOut 1,1 s.
- **Emote → Jeu** : EaseOut 0,25 s, pour un retour quasi immédiat.

### Volume (`OUT_Diorama_Volume.asset`)
- Profondeur de champ Bokeh, 50 mm, f/4,5. La mise au point est réglée en continu sur la distance caméra → jouets.
- Sur WebGL, le flou passe en mode Gaussien, moins coûteux.
- Bloom : seuil 1, intensité 0,5. Vignette : 0,28.

### Pipeline (`OUT_URP.asset`)
- HDR, MSAA 2×.
- Lumières additionnelles par pixel (8 par objet), avec ombres.
- Distance d'ombre 8 m, 2 cascades.
- Texture de profondeur activée (nécessaire au DoF).

## Scripts (`Assets/Proto25D/Scripts`)

| Script | Rôle |
|---|---|
| `Camera/ToyCameraManager.cs` | Remplit le TargetGroup : jouets, plus l'ancre du grappin (poids 0,35) et la zone d'atterrissage (0,2). Les poids changent en douceur. Il gère aussi le rail de la pièce, la hauteur de plateforme, l'anticipation en glissade, la caméra d'emote et la mise au point du DoF. |
| `Camera/ToyCameraRail.cs` | Rail d'une pièce : étendue, profil du sol du couloir de jeu, recul moyen. |
| `Camera/ToyHeightOffset.cs` | Extension Cinemachine qui décale la caméra en hauteur dans le repère du monde. |
| `Camera/ToyOcclusionFader.cs` + `Shaders/Proto25D_LitDither.shader` | Le décor placé entre la caméra et un jouet devient tramé (Bayer 4×4), d'autant plus qu'il est proche de l'objectif. Les murs ne sont jamais effacés. |
| `Camera/ToyCameraColliders.cs` | Collisions réservées à la caméra (calque 30). Dit aussi ce qui compte comme un « mur ». |
| `ToyPartyManager.cs` | Modes Solo / Coop / OUT!, points de vie, rappel par le fil de remontage, élimination. |
| `ToyProcedural.cs` | Squash & stretch, inclinaison du buste, ressorts de l'antenne et du sac, clé de remontage, IK des pieds. |
| `Proto25DPlayer.cs` | Joueur : rythme v6, J1 et J2, emote, points de vie, paramètres de l'Animator. |

**Shader Graph** : le dither est écrit en HLSL, plus fiable à générer, mais il fait la même chose. Pour le refaire dans Shader Graph, on enchaîne : `Screen Position` → `Dither` → comparé à la propriété `_Fade` → `Alpha Clip Threshold`. La surface est Transparent, sans écriture de profondeur.

## Rythme (Proto25DPlayer, réglages v6)

- **Vitesses ×0,7** :
  - course 0,85 → 0,60 m/s ;
  - sprint 1,45 → 1,00 m/s ;
  - glissade 1,25 → 0,90 m/s.
- **Gravité 8,5 → 5,6** : la portée des sauts reste à environ 90 %, donc les trous du niveau restent franchissables (vérifié par le pilote automatique). La chute est plus lourde (multiplicateur 1,6).
- **Inertie**
  - courbe d'accélération : démarrage lent, puis franc, puis on plafonne ;
  - freinage séparé : 4,5 m/s² ;
  - courte perte d'élan après une grosse réception.
- **Sommet de saut flottant** : quand le saut est maintenu et que |vy| < 0,22, la gravité est réduite de moitié.
- **Saut plus tolérant** : coyote time 0,12 s, tampon de saut 0,14 s.
- **Glissade** : décélération exponentielle, et le collider se rétracte ou se déplie à 0,7 m/s.
- **Grappin**
  - l'élan monte progressivement (0,6 s) ;
  - amorti 0,30 ;
  - vitesse max 1,7 ;
  - corde un peu plus souple.
- **Résultat** : le niveau se parcourt en 44,5 s au lieu de 31 s.

## Animations : les clips intégrés de Cosmo dans un Animator

Le contrôleur est `Assets/Proto25D/Personnage/Cosmo.controller`. Toutes les transitions sont en fondu, de 0,08 à 0,35 s.
- **Sol** : Blend Tree 1D sur `Speed` (m/s).
  - Idle à 0, NormalRun à 0,6, MaxSpeedSprint à 1,0.
  - Vitesse de lecture 0,72 × `RunRate` : la cadence suit la vitesse réelle, sans patinage.
- **Saut** : Jump, puis Falling en fondu de 0,35 s dès qu'on redescend.
- **Double saut** : DoubleJump, puis Falling.
- **Réception**
  - Landing seulement après une vraie chute (`Impact` > 0,9 m/s) ;
  - sinon, fondu direct vers le Sol.
- **Glissade** : Slide, avec une entrée en 0,14 s et une sortie en 0,28 s.
- **Grappin** : Grapple, vitesse de lecture × `SwingRate`. Quand on lâche, Falling (DoubleJump si on lâche en sautant).
  - **Grappin v2 (04/12/2026)** : par-dessus le clip, `ToyGrappleFx` tend le bras visible vers le crochet (IK) et fait traîner les jambes. Le corps suit la corde par un ressort, avec une vrille d'un tour au lâcher rapide.
  - Le visuel est aussi dans `ToyGrappleFx` : réticule, crochet à griffes, corde animée, éclair d'accroche.
  - **Grappin rouge (04/12/2026)** : crochet en métal rouge verni (matière éclairée, pointes des griffes claires), corde rouge profond côté main vers rouge vif côté crochet, avec un reflet qui court le long du câble. En vol, la corde vrille en spirale et les griffes sont grandes ouvertes. À l'accroche, les griffes claquent sur un ressort, la corde s'épaissit d'un coup et une double onde de choc part (blanc rosé puis rouge), avec des étincelles rouge orangé. Au lâcher, la corde revient en coup de fouet. Le viseur rouge tourne et se cale en zoomant quand la cible change.
  - Pour le gameplay : crochet lancé (pas d'accroche instantanée), pas d'accroche à travers le décor, corde qui peut avoir du mou, saut = lâcher + saut, et G maintenu enchaîne les points. Les réglages sont dans la section « 4b » de `ToyTuning`.
- **Élan** : SuddenBoost.
- **Jus et game feel (04/12/2026)**, au même rythme posé (aucune vitesse changée) :
  - `ToyJuice` (ajouté automatiquement au joueur) : poussière au saut, à la réception (selon le choc), aux pas, en glissade et au dérapage ; étincelles à l'accroche et quand on est touché ; traînée quand on vole vite (lâcher du grappin, boost).
  - Caméra (`ToyCameraManager`) : petites secousses Cinemachine Impulse (grosse réception, accroche, choc) et « coup de FOV » (s'ouvre au lâcher et au boost, se resserre à la grosse réception). Réglages `shakeGain` et `kickGain` dans l'Inspector.
  - Arrêt sur image très court (`ToyHitstop`) à l'accroche du grappin (45 ms) et quand on est touché (80 ms).
  - `ToyProcedural` : coups de ressort (`Punch`) à l'accroche et au dérapage, corps étiré selon la vitesse verticale en l'air, buste penché vers l'avant en vol.
  - Contrôles : **chute rapide** (↓ maintenu en l'air, `fastFallMul` 1,6 dans la section « 2b » de `ToyTuning`). Après un lâcher de grappin, la montée va jusqu'au sommet même sans tenir le saut (avant, la gravité « saut court » coupait l'élan).
  - Leviers : zone d'accroche élargie à 0,13 m (`ToyLever.minRadius`) pour attraper la poignée en tombant à côté.
  - **Mouvements avancés** (section « 2c » de `ToyTuning`) :
    - **mur** : en l'air contre un mur, en poussant vers lui, Cosmo s'agrippe et glisse lentement (`wallSlideMaxFall` 0,35 m/s ; ↓ pour lâcher). Buste penché en arrière, poussière qui gratte le mur ;
    - **saut mural** : saut près d'un mur en l'air, on repart à l'opposé (`wallJumpPush` 0,75 m/s, 0,16 s sans contrôle) et le double saut est rendu. Désactivé pour le pilote automatique (option de test `autoWallJump`) ;
    - **rattrapage de rebord** : un rebord à moins de 6 cm au-dessus des pieds est rattrapé par un petit coup de reins (`mantleHeight`) ;
    - **saut long** : sauter pendant une glissade (ou dans les 0,12 s après) part à la vitesse de glissade × 1,1 et garde l'élan jusqu'à l'atterrissage. Mesuré : 0,61 m au lieu de 0,34 m pour un saut normal.
  - **Caractère de Cosmo** (`ToyPersonality`, ajouté automatiquement ; poses par code par-dessus l'Animator, sans effet sur la physique). Un jouet qui fuit, donc qui panique souvent :
    - **danger proche** (`ToyHazard` « Danger » à moins de 0,35 m) : à l'arrêt, bras agités au-dessus de la tête, tête qui secoue, corps qui tremble, gouttes de sueur ; en courant, moulinets des bras ;
    - **longue chute** (plus de 0,3 s) : Cosmo est redressé (le clip « Falling » le mettait à plat), bras en moulinet, jambes qui pédalent dans le vide, regard vers le bas ;
    - **au bord du vide**, immobile : il vacille et fait des moulinets pour se rattraper ;
    - **après un coup** : tremble et transpire 1,6 s ;
    - **au repos** : de temps en temps il regarde autour de lui, regarde derrière lui (voir plus bas), ou sursaute ;
    - **regard en arrière** (au repos, ou toutes les 6 à 10 s de course) : buste (35°) et tête (65°) se tournent du côté de la caméra, bras rejeté en arrière, il fixe avec un double regard, déglutit et transpire, se retourne d'un coup, sursaute et repart en panique (moulinets en course, bras en l'air à l'arrêt) ;
    - **action** : roulade avant à la réception d'une grosse chute en courant, genoux groupés au double saut ;
    - **sprint (boost)** : par-dessus le clip MaxSpeedSprint, calé sur la foulée réelle (quel pied est devant) : buste penché de 14° en plus, tête relevée vers l'horizon, jambes amplifiées (genou haut devant, talon qui remonte derrière), bras qui pompent coudes pliés à 90° en opposition des jambes, petit rebond à chaque foulée. Au départ, il se tasse puis s'élance ; la poussière des pas est plus forte et projetée derrière.
  - Outil de test `ToyMomentCapture` : captures aux moments forts (accroche, lâcher, réception, double saut, glissade, boost) dans `Proto25D_Autopilot/moments/`.
- **Emote** : Gangnam. Entrée en 0,35 s, sortie en 0,12 s. Depuis le 29/12, chaque perso a ses propres emotes (voir plus bas).
- **Réactions** : LosingBalance quand le fil rappelle le jouet, Cry quand il est K.O.

## Commandes

| Action | J1 | J2 | Seul (J1) |
|---|---|---|---|
| Courir | Q / D | ← / → | les deux |
| Sauter | Z / F | ↑ / pavé 1 | + Espace |
| Grappin | G | pavé 2 | + Maj |
| Boost | H | pavé 3 | + Ctrl |
| Glisser | S | ↓ | les deux |
| Emote | E | pavé 0 | ou rester accroupi 0,4 s sans bouger ; pendant l'emote, E / pavé 0 ou un nouvel appui sur Bas = emote suivante |

Touches de debug :
- **F2** : ajoute ou retire J2 (en vert) ;
- **F3** : change de mode (Solo, Coop, OUT!) ;
- **R** : retour au point de reprise.

## Modes et retardataires

- **Solo / Coop**
  - Sortir du cadre pendant plus de 0,8 s coûte 1 PV. Le fil de remontage ramène alors le jouet derrière celui de tête.
  - À 0 PV en solo : retour au point de reprise.
  - À 0 PV en coop : K.O. pendant 3 s, puis retour par le fil.
  - **Caméra coop (18/12/2026)** : `ToyCameraBlender34` se place au milieu des deux jouets et dézoome jusqu'à `reculMaxCoop` (2,4) pour les garder tous les deux. Il n'y a pas de défilement automatique en coop (`defilementCoop`, décoché). Au-delà de `ecartMaxCoop` (2,2 m le long du parcours), elle reprend le jouet de tête : le distancé sort du cadre, perd 1 PV et revient par le fil. Vérifié en jeu : à 1,2 m et 2 m les deux restent cadrés (recul 1,76 à 2 m) ; à 2,6 m le distancé est ramené à côté de l'autre avec 1 PV de moins.
  - **Coop au-dessus / en dessous (18/12/2026)** : quand les deux jouets sont à des hauteurs différentes (écart de pieds > 0,35 m pendant 0,25 s, par exemple l'un sur le lit et l'autre dessous), la caméra se recentre d'abord en hauteur. Puis elle passe en **vue arrière** façon troisième personne (GTA) : derrière les jouets, un peu en hauteur, regard vers l'avant du parcours, champ de 62°. On garde 0,5 m de « ciel » au-dessus du jouet du haut, et jusqu'à 1 m pour les points de grappin devant, ainsi qu'une marge sous le jouet du bas pour la barre de progression du HUD. Elle revient à la vue 3/4 quand ils sont de nouveau au même niveau. Personne n'est éliminé hors cadre pendant cette vue. Réglages : section « Coop : vue arrière » de `ToyCameraBlender34`. Vérifié en vidéo sur le lit (J1 dessus, J2 dessous avec sauts de la voiture et de la boîte à chaussures).
  - **Escalier : vue plongeante (18/12/2026)** : dans la volée de l'étage vers le couloir du bas, la caméra restait à hauteur du palier et regardait à l'horizontale : le plancher de l'étage et la barrière bébé cachaient le jouet. Quand le jouet de tête est sur les marches, la caméra tourne de 35° vers le profil, plonge de 28° de plus, recule (× 1,6) et vise un peu devant et sous le jouet : on voit le jouet et toute la descente. La vue plonge dès le palier (cartons de repli et barrière bébé), sinon on ne voit pas les marches derrière la barrière, et elle reste active pendant les sauts au-dessus des marches. Retour en douceur à la vue 3/4 en bas (0,35 s). Zone en boîte penchée qui suit la pente, sans toucher le couloir du bas en dessous. Zones de l'escalier réglées dans le code (`PlongeeZone.Palier` et `PlongeeZone.Escalier`), case « plongée escalier » pour les couper ; « zones en plus » dans l'inspecteur pour d'autres endroits.
  - Si tous les jouets sont K.O., tout le monde repart du point de reprise.
- **OUT!** : la caméra suit le jouet de tête. Celui qui sort de l'écran est éliminé, et le dernier en jeu gagne la manche.

## Tuning et cas limites

1. **Le rail fixe le recul MAXIMAL.** Le GroupFraming peut rapprocher la caméra jusqu'à −0,45 m, mais il ne recule que de +0,10 m. Au-delà, il élargit la focale jusqu'à 50°. Ainsi, le recul en multi ne fait jamais traverser un mur.
2. **La hauteur suit le dernier sol touché, pas la position en l'air.**
   - Les sauts et doubles sauts ne font pas monter la caméra : seule une vraie nouvelle plateforme (bureau, commode) la fait monter.
   - Au grappin, la plateforme visée compte à moitié, pour préparer l'arrivée.
3. **L'angle trois-quarts vient d'un recul le long du rail**, borné par le début du rail. Sans cette borne, la caméra passait derrière le mur gauche au départ.
4. **Murs ≠ meubles.**
   - Les murs (`Mur`, `Lambris`, `Plinthe`, `Plafond`…) limitent le rail et ne s'effacent jamais.
   - Les meubles, les portes ouvertes et les jouets du premier plan s'effacent en trame.
   - Les collisions de gameplay (le bac, le battant de porte) comptent aussi : leur oubli avait placé la caméra dans la porte du couloir.
5. **Trame et profondeur de champ**
   - Le décor tramé est rendu après la copie de profondeur, sans écrire de profondeur.
   - Sinon, la trame « attire » la mise au point et floute le jouet visible derrière.
   - L'ouverture f/4,5 donne environ 12 cm nets à 1 m : l'effet miniature reste, sans flouter le jouet.
6. **Emote en multi** : pas de zoom, sinon les autres jouets sortiraient du cadre et seraient comptés comme retardataires. Le zoom ne se fait qu'avec un seul jouet cadré.
7. **Changement de pièce (porte)** : tous les jouets sont téléportés. La caméra fait une coupe franche (`PreviousStateIsValid = false`) plutôt qu'un travelling à travers les murs.
8. **Ordre d'exécution** : `ToyCameraManager` (−50) passe avant le Brain, et `ToyProcedural` (+100) passe après l'Animator. Ne pas changer ces valeurs.
9. **Animations**
   - Les clips sont en Generic : refaire le menu 7 après un réimport des FBX.
   - Les seuils du Blend Tree sont en m/s : si `runSpeed` change, adapter les seuils (0,6 / 1,0).

## Reste à faire

- ~~Carton x ≈ 12,8 m qui cachait Cosmo~~ : il a sa collision pleine depuis le 13/12 (`Col_CI_bloc_carton C sous l'escalier`), vérifié le 17/12.
- Le test de captures (menu 3) était prévu pour l'ancienne caméra. Utiliser le pilote automatique (menu 5).
- Il faut un 2e modèle de perso (Duck, Agent Banane) pour un vrai J2 : en attendant, c'est un Cosmo teinté.
- Cosmo n'a pas de clé de remontage : le script la fera tourner si un objet `Cle*` ou `Key*` est ajouté au modèle (Clic).
- À tester sur la borne en WebGL : performances du DoF, des ombres et des 8 lumières par objet.

## Équilibrage du game feel (à partir du 26/11/2026)

- **Source unique des paramètres** : `ToyTuning` (`Assets/Proto25D/Scripts/Tuning/ToyTuning.cs`).
  - Les 22 constantes qui étaient écrites en dur dans `Proto25DPlayer` y sont maintenant, avec les mêmes valeurs.
  - Le préréglage automatique (`OnValidate` / `ApplyPacingV6`) a été retiré.
  - `Proto25DPlayer` et `ToyCameraManager` lisent la configuration. La caméra la recopie dans Cinemachine à chaque image, ce qui permet de régler en Play.
- **Trois configurations**, dans `Assets/Proto25D/Tuning/` :
  - `Tuning_BASELINE.asset` : le comportement d'origine. Il est verrouillé (inspecteur grisé) et le fichier est en lecture seule.
  - `Tuning_CURRENT.asset` : la configuration de travail, la seule utilisée par la scène.
  - `Tuning_VALIDATED.asset` : la dernière configuration approuvée par l'équipe. Au départ, c'est une copie de BASELINE.
  - `Historique/NNN_*.asset` : un instantané après chaque essai.
  - `HISTORIQUE.csv` : paramètre, avant / après, mesures, résultat, décision.
- **Menu Anatidae > Tuning** : restaurer BASELINE ou VALIDATED dans CURRENT, valider CURRENT (avec confirmation), mesurer.
- **Banc de mesure** (`ToyTuningBench`) :
  - Il construit une arène isolée, pilote Cosmo et écrit 43 mesures dans `Proto25D_Tuning/Mesures/<étiquette>.json` : sol, sauts, contrôle aérien, chute de 0,76 m, glissade, grappin.
  - Il est reproductible au pas physique près (0,02 s), à ±0,01 m pour la projection du grappin.
  - Un réglage n'est jugé que s'il dépasse ce bruit.
- **Le pilote automatique** sert seulement de test réussi/échoué (le niveau est-il fini ?). Sa durée varie trop d'un passage à l'autre (41,9 à 116,9 s avec la même configuration), car il coince parfois sur la tour de briques.

## Map : maison complète (rework du 26/11/2026)
- **Export** : `blender/niveaux/export_unity_proto25d.py`, toujours lancé sur une **copie** de la session partagée :
  `blender -b <copie>.blend -P export_unity_proto25d.py -- <dossier>`.
  - Il produit, pour chaque pièce, `<Pièce>.fbx` (décor + calque gameplay + repères REF_O/X/Y/Z) et `<Pièce>_info.json`.
  - Les 5 pièces sont N1_Chambre, N2_Couloir, CI_CouloirInf, N3_Cuisine et SAL_Salon.
  - Les anciens fichiers du 20/11 sont gardés dans `anatidae-toolkit/Proto25D_Map_ancienne_2026-11-20/`.
- **Unity**
  - Le builder charge les 5 pièces.
  - Le calque gameplay est tout ce qui commence par `GP_` ou contient `_GP_`. Les grappins sont `MECA_G1..9` et `*_GP_G1..9`.
  - Il n'y a qu'un mur de fin, au bout du salon. La porte chambre → couloir est conservée.
- **Caméra** : un rail pour la chambre, puis **un rail continu de l'étage au bout du salon** (210 nœuds), donc aucune coupe aux portes du rez-de-chaussée. Le sol est suivi en continuité sous le plancher de l'étage.
- **Collisions des 3 pièces du rez-de-chaussée** :
  - Elles sont construites depuis les données de level design vérifiées, et non depuis le décor : `blender/niveaux/export_rework_json.py` produit `Assets/Proto25D/Map/Rework_Gameplay.json`, que lit `Proto25DReworkBuilder`.
  - Plateformes en dalles fines, blocs pleins, plafonds et obstacles.
  - Les dalles colorées du level design sont masquées en jeu.
- **Mécanismes** (`Assets/Proto25D/Scripts/Mechanisms/`) :

| Script | Rôle |
|---|---|
| `ToyLever` + `ToyOpenable` | Leviers : poignée de la porte de la cuisine, loquet de la barrière, poignée de la porte-fenêtre, cuillère du tiroir. On saute sur la poignée : la porte s'ouvre (son battant pivote sur sa charnière) ou le tiroir sort et devient une marche. |
| `ToyLauncher` | Grille-pain : il projette le jouet sur le plan de travail. Le vol passe sous l'étagère et la vitesse est ramenée au sprint à la réception. Le calcul suit la gravité réglée. |
| `ToyUnstable` | Coussins du canapé : ils s'enfoncent et tanguent, et les coussins du décor suivent. |
| `ToyHazard` (piège) | Évier savonneux : on y avance à moitié vitesse. |
| `ToyHazard` (danger) | Plaques chaudes, chat, braises, aspirateur-robot en patrouille (forme provisoire) : −1 PV, puis le fil ramène au dernier sol sûr. En versus : OUT!. |
| `ToyKey` | Clés K1 à K3 de chaque pièce, avec un compteur à l'écran. |
| `ToyCheckpoint` | Point de reprise à l'entrée de chaque pièce. |

- **Plus aucune coupure entre les pièces** :
  - `ToyLaneDoor` remplace le fondu au noir de la porte chambre → couloir. Le jouet marche jusqu'au seuil, puis traverse la porte dans la profondeur (de Y 0,38 à Y 2,15). C'est un sens unique, car « haut » sert déjà au saut. Depuis le 17/12, le jouet fait un quart de tour vers la porte au seuil, traverse de face, puis un quart de tour vers la droite du couloir avant de repartir (`Proto25DPlayer.turnYaw`).
  - Il y a une caméra Cinemachine par rail (`CM_Jeu_Chambre`, `CM_Jeu_Maison`). Le Brain les fond en 1,3 s (EaseInOut) : c'est la parallaxe qui change, sans coupure. Pendant ce fondu, les murs traversés par la caméra s'effacent en trame.
  - Le reste de la maison est sur un seul rail.
- **Vérifié en jeu** :
  - le passage de la porte de la chambre (sans téléportation) ;
  - le levier de la porte de la cuisine (porte ouverte, collision retirée) et la cuillère du tiroir (la marche apparaît) ;
  - le grille-pain (atterrissage sur le plan de travail) ;
  - les plaques chaudes (−1 PV puis retour), la clé (compteur) et les coussins (enfoncement).
- **Limite du pilote automatique** : il ne sait pas escalader la tour de cartons du couloir inférieur (route principale) et s'arrête vers x = 23,6 m. Les routes des 3 pièces ont été vérifiées dans les données du level design (règles de saut v6). Il faut les jouer à la main.

## Interface du jeu (HUD, 11/12/2026)

- **Script** : `Assets/Proto25D/Scripts/UI/ToyHud.cs`. Il se crée tout seul au lancement (aucun objet à ajouter dans les scènes) et dessine l'interface en IMGUI à l'échelle 1920×1080. Il suit la maquette Figma.
- **Éléments** : vies de chaque joueur (cœurs, ou « EN JEU / OUT ! » en mode versus), compte à rebours « avant l'aube » (`totalSeconds`, 5 min par défaut (10 min puis 7 min avant, le 18/12), rouge sous 1 min), mode (solo / coop / OUT!), numéro et nom de la pièce, clés de la pièce, barre de progression de la maison (chambre → couloir → couloir d'en bas → cuisine → salon → jardin) avec le jeton du joueur, et pastilles des joueurs, avec le visage de chaque personnage dans un anneau de sa couleur (`Resources/UI/Head_0..3.png` : J1 rouge, J2 bleu, J3 orange, J4 vert, découpés dans la maquette Figma). Design façon BD : ombres dures, cœur qui tremble quand on perd une vie, segments du chrono, étoiles de clés, autocollant « VITE !! » sous 1 min ou à 1 vie.
- **Pièce en cours** : déterminée par le X du joueur le plus avancé (bornes dans `ToyHud.RoomX`, reprises des `*_info.json`).
- **Dans `ToyPartyManager`** : l'ancien affichage de débogage ne s'affiche plus quand `ToyHud.Active` ; la bannière centrale est conservée. `ModeName` est devenu public et `IsOut(p)` a été ajouté.
- **Pas encore dans le jeu** : jauge « vide / ok / surcharge » (mécanique à définir), compteur de pièces (remplacé par les clés), les portraits sont ceux de la maquette (à remplacer par des rendus des vrais modèles), message « VITE !! ».


## Boss et cinématiques d'apparition (11/12/2026)
Modèles de l'équipe (`blender/RobotVacuum.glb`, `Ginger.glb`, `WheyPot.glb`), convertis en un FBX par animation par `unity/anatidae-toolkit/Proto25D_Outils/export_glb_clips.py` (Blender en arrière-plan), rangés dans `Assets/Proto25D/Boss/<Modèle>/`. Menu **Anatidae > Proto 2,5D > 8. Boss** : import Generic, un Animator par modèle, placement dans la **scène Jeu** sous `OUT_BOSS` (seule la scène Jeu est enregistrée).

| Boss | Où | Comportement |
|---|---|---|
| **Aspirateur-robot** | couloir du bas | **c'est celui de Rahman** (branche `feat/aspirateur`, scène Niveau : modèle RobotVacuumv2, sort de sa station, bornes, 4 attaques `ToyBossAttacks`). Notre version `ToyBoss` (cinématique d'apparition, poursuite) est retirée le 11/12/2026 à la demande de Rafael |
| **Ginger** (chat) | cuisine, X 29,2–42,55 | sort du **pot de whey** posé sur le plan de travail près du frigo (X 40,6, à la place de l'ébauche grise `N3_PotWhey` de la scène Niveau, masquée au lancement). Apparition refaite le 17/12 comme dans le trailer : le pot tremble, explose, Ginger en jaillit et retombe 0,55 m plus loin sur le plan de travail face au joueur ; le couvercle reste sur le plan de travail, puis le pot bascule, tombe par terre et roule jusqu'à s'arrêter devant les meubles, hors du couloir de jeu (`potReposY`, simple décor). Il poursuit les jouets, saute jusqu'à 0,6 m (pas jusqu'aux étagères depuis le plan de travail : on lui échappe par le haut). **Coup de griffe** = −1 PV si le jouet bouge, puis il fait sa toilette 2,5 s. **Jouet arrêté au sol = Ginger l'attrape : GAME OVER**, la partie recommence du début (scène rechargée). En versus OUT! : griffe seulement |

- **Cinématique** (`ToyBoss`) : un jouet passe le déclencheur de la pièce (Ginger : dès l'entrée dans la cuisine, `xMin` + 0,3, une fois la cinématique de passage finie) → jouets figés (`Proto25DPlayer.Frozen`), caméra qui glisse vers le boss (`ToyCameraBlender34.CineWeight`), bandes noires, nom et sous-titre. Pas de défilement ni d'élimination hors cadre pendant ce temps. Une fois par session : après une réapparition, le boss reprend directement.
- Contact = zone `ToyHazard` « Danger » : −1 PV et fil de remontage (OUT! en versus) ; le boss fait ensuite une pause de 2 s.
- Réglages dans l'Inspector de `Boss_Ginger` : pièce, déclencheur, vitesses (marche 0,22, poursuite 0,36, sprint 0,48 m/s depuis le 18/12 ; la course du jouet est à 0,60), saut, attaque, cadrage et durée de la cinématique.
- **Combat contre Ginger (18/12)**, section « Combat » de `ToyBoss` (case `combat`) :
  - **barre de vie de boss** sous le compte à rebours (`ToyHud`) : nom, 6 PV en crans, part perdue qui s'efface, état (« REPOS DANS 12 s » ou « AU REPOS · GLISSE-LUI DESSUS ! »), puis « K.O. ! » ;
  - **moins réactif** : il s'arrête net 0,55 s avant de faire demi-tour, ne saute pas sur un jouet en l'air, et regarde passer un jouet qui lui saute par-dessus (grappin, double saut). Son contact est coupé pendant le survol et 0,4 s après la réception ;
  - **repos automatique** toutes les 15 s de chasse, pendant 8 s : il fait sa toilette, inoffensif ;
  - pendant le repos, une **glissade sur lui = −1 PV** (0,6 s entre deux coups), et chaque coup ramène la fin du repos à **3 s** au plus. À 0 PV : K.O., il reste au sol.

## Persos jouables et passages entre pièces (11/12/2026)

Menu **Anatidae > Proto 2,5D > 9. Persos jouables et passages entre pièces** (enregistre seulement la scène Jeu).

- **4 persos** : Cosmo, Clic (`blender/CLIC-v2.glb`), Banane Agent (prefab et animations d'Adam, non modifiés) et DuckBot (`blender/DuckBot.glb`).
  - Clic et DuckBot sont convertis en un FBX par animation (`Proto25D_Outils/export_glb_clips.py`) dans `Personnage/Clic/` et `Personnage/DuckBot/`.
  - Chaque perso a un `AnimatorOverrideController` du contrôleur de Cosmo (`Personnage/Persos/`) : mêmes états et paramètres, avec ses animations. Si une animation manque, une autre la remplace : DoubleJump → Jump, Climb → WallClimb, Cry et Death → LosingBalance, Gangnam → SixSeven ou Idle.
  - La liste est dans `Resources/ToySkins.asset`.
- **En jeu** : **F4** change le perso du J1, **F5** celui du J2. Le choix est gardé d'une partie à l'autre. Le J2 (F2) prend par défaut un autre perso que le J1.
  - `ToySkin` remplace le modèle sous le Pivot : même hauteur (0,15 m), pieds au même endroit.
  - Les ressorts, le regard et l'IK des bras sont rebranchés sur les os du perso.
  - La physique est la même pour tous.
- **Passages entre pièces** (`ToyRoomTransition`, objet `OUT_TRANSITIONS` de la scène Jeu) :
  - quand le premier jouet passe une porte, une courte cinématique se joue (≈ 2,6 s, bandes noires, nom de la pièce) : la caméra l'attend de côté devant le passage, le regarde franchir le seuil et l'accompagne dans la pièce suivante ;
  - passages : chambre > couloir de l'étage (démarre **dès le toboggan**, la piste de voitures de X 6,45 : on voit le jouet glisser, aller à la porte puis s'enfoncer dans le couloir par `ToyLaneDoor`, la caméra passe derrière lui ; testé. **Depuis le 17/12** : la cinématique conduit le jouet elle-même (`xReprise` = 8,3, `Proto25DPlayer.CineLock`) jusqu'au tapis du couloir, où l'on reprend la main ; elle le fait sauter s'il bute sur la multiprise. **Plus de téléportation** à la porte : la profondeur bloquée du Rigidbody empêchait le glissement, le jouet restait 1,3 s au seuil puis sautait de 1,77 m), pied de l'escalier > couloir du bas (X 15,05), couloir du bas > cuisine (X 29,05), cuisine > salon (X 43,6), salon > jardin (X 59,7) ;
  - le joueur garde la main, et une petite poussée l'aide à avancer s'il ne touche à rien ;
  - personne n'est éliminé pendant ce temps ;
  - chaque passage se joue une fois par session, et jamais en mode OUT! ;
  - réglages dans l'Inspector : X de la porte, hauteurs, cadrage de début et de fin, durée.
- Le rail de caméra « Maison » (menu 3) va maintenant jusqu'au bout du jardin (`JD_Jardin_info.json`), comme demandé par Rahman.

## Écrans, démo et manettes téléphone (11/12/2026)
Tout est dessiné en IMGUI dans le style du HUD de Rahman (cartes violettes, bande d'accent, texte détouré, 1920×1080). Ces objets se créent tout seuls au lancement, donc aucune scène n'est modifiée.

| Script | Rôle |
|---|---|
| `Scripts/ToyChambreArriere.cs` | **Chambre agrandie vers l'arrière** (17/12) : au départ, le lambris gauche (`ARCHI_Lambris_G`, X 0) cachait la gauche de l'écran, avec du vide derrière (`ARCHI_MurGauche` retiré le 13/12). Au chargement, sans toucher à la scène Niveau ni au `.blend` : sol, parquet, mur du fond, lambris, moulures, LED et plafond prolongés ; lambris et cimaise de gauche reculés à X -1,6 avec un mur derrière (`EXT_Chambre_Arriere`). Collisions inchangées. Rahman pourra le refaire dans Blender, puis supprimer ce script |
| `Scripts/UI/ToyScreens.cs` | **Lobby façon Fortnite = écran titre** (17/12) : dans le SALON, devant le canapé, les vrais jouets sur des **socles 3D lumineux** à leur couleur (base sombre, liseré et disque lumineux ; J1 au centre, J2 à sa gauche ; `lobbySalon`, `lobbyEcart`), tournés vers la caméra (`Proto25DPlayer.lobbyYaw`), tenus en kinématique, pose debout forcée. Ginger (copie du modèle du boss) se promène derrière (marche, toilette, regarde autour, demi-tour ; `catYaw`). Place libre = socle vide qui pulse, avec au-dessus le **QR** « + J2 · SCANNE POUR JOUER » (sans serveur : « PAVÉ 1 OU CLIC »). Interface : logo en haut à gauche, onglets JOUER / SCORES, état des manettes en haut à droite, panneau « La nuit de Clic » (mission, pièces, aube, record), étiquette « J1 · NOM » + rangée des persos ◀ ▶ sous chaque socle, carte **MODE DE JEU** (SOLO / À DEUX / OUT! VERSUS / TUTORIEL, ◀ ▶ ou ▲▼ : ajoute ou retire le J2 ; le TUTORIEL se joue seul : J2 retiré, place libre marquée « EN SOLO UNIQUEMENT », personne ne peut rejoindre, JOUER lance le tuto avec le jouet choisi) et gros bouton **JOUER**. Un J2 rejoint par le pavé 1, un clic sur la place libre ou un 2e téléphone. Boss, passages et rappel hors cadre sont coupés pendant le lobby (`ToyScreens.InLobby`) ; au départ, retour au point de départ de la chambre, caméra coupée net. Navigation **borne, clavier et souris** sur tous les écrans (survol + clic, zones relevées au dessin par `Hot`). L'écran Persos ne sert plus qu'au tuto lancé autrement; **pause** (Start, Entrée ou P : reprendre, recommencer, écran titre) ; **fin** (« DEHORS ! » au bout du jardin, X 75, ou « L'AUBE EST LÀ… » quand le compte à rebours est fini) ; **nom de 3 caractères** façon arcade, envoyé à la borne (`Anatidae.HighscoreManager`) ; **top 10**. Bouton blanc (Échap) ou 60 s sans rien toucher : retour au menu de la borne en WebGL, à l'écran titre dans l'éditeur |
| `Scripts/UI/ToyDemo.cs` | **Niveau tutoriel** (refait le 17/12, d'après les écrans T1 à T7 de Mathys) : accueil, 6 étapes dans la chambre, écran de fin. Le temps est arrêté. Détail plus bas, § « Tutoriel » |
| `Scripts/UI/ToyPhones.cs` | **Manettes téléphone** : reprend le serveur d'OUT! lite (`serveur-manettes/`, `npm start`) et son client `OutPhones`. 1er téléphone = J1, 2e = J2 (ajouté tout seul). Les commandes passent par les entrées de la borne (`P1_Horizontal`, `P1_B1`…), donc par `Proto25DPlayer` et les écrans. QR code en bas à droite tant qu'une place est libre. Le téléphone vibre quand son jouet perd un ♥ |

- **Score** = 10 points par seconde restante avant l'aube + 250 par clé + 1 000 si on sort de la maison. Le compte à rebours (`ToyHud.Remaining`) ne tourne qu'en jeu, hors démo et hors cinématiques.
- Test sans mobile : `node serveur-manettes/faux-telephone.js TST 6` (rejoint, court à droite en sautant pendant 6 s).
- **Tutoriel (17/12/2026, Rafael)** : `ToyDemo` reprend les écrans T1 à T7 de la page Figma « Interface - Mathys ». On le lance par « DÉMO : APPRENDRE À JOUER », après le choix du jouet.
  - **T1 Accueil** : carte du jouet choisi, « NIVEAU 1 · LA CHAMBRE · TUTORIEL », le jouet se présente, COMMENCER (B1, ou SAUT sur le téléphone). Le jouet reste à l'arrêt.
  - **7 étapes** : barre de dialogue en bas (tête du jouet, texte, mini manette avec le bouton à presser), pastille « ÉTAPE n / 7 » sous le chrono, repères dessinés autour du jouet. Chaque étape est validée par le vrai geste, puis « bravo ! » :
    1. courir (0,45 m vers la droite) ;
    2. double saut (remis le 17/12 : `doubleJump` de nouveau coché dans `Tuning_CURRENT`, il avait été retiré le 11/12) ;
    3. glissade ;
    4. grappin accroché puis lâché. L'étape explique les **points d'ancrage**, qui s'affichent tout seuls (anneau rouge de `ToyGrappleFx` sur `AimTarget`), en trois temps :
       - pas encore à portée : le prochain crochet est entouré en gris (« bientôt à portée… »), ◀ ▶ allumés ;
       - à portée : flèche et « point d'ancrage ! » sur l'anneau rouge, GRAPPIN allumé ;
       - accroché : « lâche ! » ;
    5. **grimper** (ajouté le 17/12) : course murale (HAUT face à un mur, sans sauter), hissage, zone de grimpe, ou monter d'au moins 30 cm sur un meuble (tête de lit, commode) ;
    6. lire l'écran : bulles sur les vies, le chrono et les clés, puis B1 ou 7 s ;
    7. la porte : toboggan, porte, couloir. Le tuto se termine sur le tapis du couloir (X 8,3), une fois la cinématique de passage finie.
  - **T7 Fin** : « TUTO TERMINÉ ! », gestes cochés (ou « À REVOIR »), C'EST PARTI ! (la vraie partie continue **sur place, dans le couloir**, sans recharger ; le chrono démarre) ou REFAIRE LE TUTO (sans repasser par le choix du jouet).
  - Les textes changent selon la manette : joystick et B1 / B2 sur la borne, boutons du téléphone sinon. Sur le téléphone, le bouton de l'étape brille (champ `hl` de l'état).
  - HUD pendant le tuto : « --:-- · CHRONO EN PAUSE · TUTO », « NIVEAU 1 · TUTO », pas de barre de progression.
  - Polices libres dans `Resources/UI/Polices/` (Bungee, Space Mono, Archivo, Permanent Marker, voir `LICENCES.txt`) ; portraits et têtes dans `Resources/UI/Tuto/`.
  - Le nom du niveau se règle dans `niveau` (« LA CHAMBRE », comme le HUD ; Mathys a écrit « Le bac à jouets »).
- **Rendu net dans l'éditeur (17/12/2026)** : la vue Game avait « Low Resolution Aspect Ratios » coché. Avec l'affichage Windows à 125 %, le jeu était rendu en 1522 × 657 puis agrandi, donc pixelisé. À décocher (menu de la vue Game) et à mettre en 1920 × 1080, la taille de la borne. L'antialiasing URP (`OUT_URP`) passe de MSAA 2x à 4x.
- **Écrans de Mathis sur le téléphone (17/12/2026, Rafael)** : la page de la manette suit le jeu. Détail du protocole dans `serveur-manettes/README.md`.
  - `ToyPhones` envoie l'état 5 fois par seconde : écran, perso, ♥, chrono, clés et joueurs.
  - Il relaie les commandes du téléphone à `ToyScreens.Phone` : choix du jouet, prêt, pause, reprendre, quitter, manche suivante, nom de 3 lettres et son.
  - Sur le titre, PRÊT lance le solo, ou la coop si deux téléphones sont connectés.

- **Map (11 au 13/12/2026, Rafael)** : la scène Niveau est **celle de Rahman** (jardin, aspirateur, dernier export de `derniereversionpourraf.blend`). La version locale de Rafael (`derniereversionrafael.blend`) a été essayée puis abandonnée, parce qu'elle était trop buguée. Les corrections ci-dessous ont été reportées par-dessus.
  - **Reprises du commit `7cf5cda` (10/12)** :
    - 6 points de grappin ajoutés (3 dans la chambre, 3 dans le couloir) ;
    - collisions de l'accoudoir gauche de la chaise retirées ;
    - pente de l'escalier `N2_GP_P13` épaissie de 25 cm et prolongée de 40 cm ;
    - 3 cartons de repli devant la barrière bébé (`N2_LD_Carton_Repli_1..3`).
  - **11/12** :
    - mur décoratif `ARCHI_MurGauche` de la chambre retiré ;
    - blocs pleins dans `Gameplay_CI`, parce qu'on passait au travers : carton C sous l'escalier, carton couché, banc, console d'entrée.
  - **13/12**, les 6 retours de test qui étaient pour Rahman (détail dans `docs/niveaux/REWORK-MAISON.md`) :
    - cimaise du couloir du bas raccourcie (X 19,00) ;
    - tablettes du frigo supprimées ;
    - crochet G3 au-dessus de la poêle ;
    - briques de la chambre collées ;
    - tabouret de l'étage remonté à 0,49 ;
    - danger réduit aux deux rangées de plaques.
  - **Pièges trouvés en test et corrigés (13/12)** : en rendant le banc et la console pleins, on créait deux fentes dont on ne ressortait plus (sous le tabouret d'entrée, et entre la console et les cartons). Elles sont comblées. Le bas du couloir forme maintenant un escalier : banc, tabouret, radiateur, console, puis on redescend sur les cartons.
  - **Où sont les corrections** :
    - **Scène Niveau** : tout y est déjà, posé à la main (19 points de grappin).
    - **Collisions du rez-de-chaussée** : à la source dans `blender/niveaux/rework_layout.py`. `Rework_Gameplay.json` est régénéré (`python export_rework_json.py <dossier Map>`).
    - **Décor et dalles GP de la chambre et de l'étage** : script `blender/niveaux/corrections_ld_13-12.py`. **Rahman doit le lancer une fois** dans `derniereversionpourraf.blend` avec sa Blender 5.2 (Scripting > Exécuter, puis sauver). Le fichier est en 5.2 : l'enregistrer avec la 5.1 risquerait de perdre des données. Le script est rejouable sans risque.
    - **Proto25DBuilder (`LevelFixes`)** : les reprises du 10/12 y sont aussi en code, donc un « 2. Construire la scène » les refait.
  - **Avant de reconstruire** : un « 2. Construire la scène » écrase les retouches faites à la main dans la scène Niveau (aspirateur de Rahman, etc.). Le crochet doré de la poêle n'apparaîtra dans Unity qu'après réexport et reconstruction. D'ici là, le point de grappin est marqué par une petite sphère dorée.
- **Persos** : DuckBot, Banane et Clic sont exportés face à l'arrière, ils couraient et glissaient à reculons. Ils ont un nouveau champ `rotationY = 180` dans `Resources/ToySkins.asset` (`ToySkinList`, appliqué par `ToySkin` ; le menu 9 le remet). Vérifié à l'image le 13/12 pour DuckBot et Banane ; Clic était en partie caché par un mur. Clic est « EN TRAVAUX » : on ne peut pas le choisir (`ToySkin.EnTravaux`, ruban jaune sur le titre et le choix du jouet). J2 commence avec DuckBot.
- **Tests en Play du 13/12/2026** (pilote automatique en mode banc, `Proto25DAutopilot.Bench`) :
  - tabouret → commode d'un saut sans élan : OK ;
  - plaques : −1 ♥ sur une plaque, rien au milieu ni sur les bords ;
  - couloir du bas : on franchit banc, tabouret, radiateur, console et cartons ;
  - les 5 cinématiques de passage se lancent (porte de la chambre, couloir du bas, cuisine, salon, jardin), une fois la porte à levier ouverte ;
  - Ginger est en place, le pot gris caché ;
  - console : 0 erreur ;
  - manettes téléphone testées par Rafael sur un vrai téléphone.

## Chargement et présentation de la map (18/12/2026)
Script `Scripts/UI/ToyIntroPartie.cs`, qui démarre seul et reste entre les scènes. Il s'inspire des écrans de chargement de Fortnite et de la présentation des manches de Fall Guys.
- **Écran de chargement**
  - Illustration plein écran qui zoome doucement, choisie au hasard dans `Resources/UI/Chargement/` : 7 plans du jeu, dont l'aspirateur et Ginger.
  - Logo, étiquette « NIVEAU 1 · mode », titre « LA NUIT DE CLIC », mission, une astuce au hasard, têtes des joueurs avec « PRÊT », barre de progression en %.
  - Affiché au lancement, à chaque rechargement de scène (recommencer, game over de Ginger) et au « JOUER » du lobby.
- **Survol** (une vraie partie seulement, pas le tuto)
  - Il commence après un volet de bandes de couleur, part de l'arrivée (fond du jardin) et remonte jusqu'au départ.
  - Arrêts de 2 s sur les deux boss, avec une carte « BOSS » : **l'aspirateur-robot** sous le canapé, qui dort mais dont les yeux rouges s'allument (`ToyAspirateurBoss.Apercu`), et **Ginger** sur le plan de travail à côté de son pot (`ToyBoss.Apercu`).
  - Bandeau en bas à gauche : étiquette verte avec la pièce, et la mission.
  - Les pièces séparées par un mur sont reliées par un volet, et non par un mouvement de caméra.
  - B1, Espace, F, Entrée ou un clic : passer.
- **Décompte** : la caméra rejoint les jouets, puis « 3, 2, 1, COURS ! ».
- Pendant tout ça : jouets figés, HUD caché, chrono arrêté. Durée totale : environ 25 s, dont 15 s de survol.
- **Réglages** : les plans sont dans `ToyIntroPartie.Plans` (X Blender, sol, recul, hauteur, durée, pause, boss). `ToyIntroPartie.Pose(t, …)` sert à prévisualiser le trajet dans l'éditeur.

## Conseils en jeu et combat de l'aspirateur (18/12/2026)
- **`Scripts/UI/ToyConseils.cs`** : une bulle « CONSEIL » apparaît en bas de l'écran quand un jouet entre dans une zone (X Blender + hauteur au-dessus du sol). Chaque conseil ne s'affiche qu'une fois par partie. Rien en démo, au lobby ni pendant une cinématique.
  - **Escalier** : les flèches jaunes propulsent.
  - **Couloir du bas** :
    - porte de la cuisine fermée : la poignée s'attrape par le haut ;
    - **en haut du carton des DONS : DEMI-TOUR** sur l'étagère à chapeaux, vers la gauche ;
    - bout de l'étagère : grappin sur la lampe, puis la cimaise vers la droite ;
    - lanterne, puis armoire, puis poignée.
  - **Cuisine** :
    - le grille-pain lance au-dessus des plaques ;
    - **demi-tour** sur l'étagère basse ;
    - grappin sur la poêle ;
    - barrière bébé : le loquet s'ouvre depuis le dessus du frigo.
  - **Salon** :
    - les coussins bougent ;
    - **demi-tour** en haut de la bibliothèque, sur l'étagère à plantes ;
    - grappin sur la suspension en rotin ;
    - la poignée de la porte-fenêtre se prend depuis l'étagère.
  - **Boss** : à la fin de leur cinématique, une carte rouge « COMMENT BATTRE GINGER / L'ASPIRATEUR-ROBOT » s'affiche, puis un rappel la première fois qu'ils se mettent au repos ou en recharge.
  - Les zones sont dans `ToyConseils.Conseils`.
- **Aspirateur-robot, nommé « ASPIRO » : mêmes règles que Ginger.**
  - Barre de vie de 6 PV.
  - Toutes les 15 s, il se met **EN RECHARGE** pendant 8 s : il s'arrête et ses yeux faiblissent et clignotent.
  - Une glissade sur lui enlève 1 PV (un seul coup par glissade), et la recharge restante tombe à 3 s.
  - À 0 PV : K.O. (il penche, fume, yeux éteints).
  - La barre du HUD lit l'interface `IBossBarre`, commune aux deux boss. Le texte affiché : « RECHARGE DANS N s », puis « EN RECHARGE · GLISSE-LUI DESSUS ! ».

## Écrans de défaite et rabats du carton (18/12/2026)
- **`Scripts/UI/ToyEcransDefaite.cs`**
  - **Retour au point de reprise** (solo : plus de cœurs ; coop : tous K.O.), environ 3,2 s par-dessus le jeu :
    - flash rouge, puis « PLUS DE CŒURS ! » (ou « TOUS K.O. ! ») qui claque ;
    - les 3 cœurs se fendent, puis se remplissent un à un ;
    - une carte « FIL DE REMONTAGE · RETOUR AU POINT DE REPRISE » avec le nom de la pièce, pendant que le fil ramène le jouet.
    - Elle remplace l'ancien bandeau de texte.
  - **GAME OVER** (Ginger attrape un jouet arrêté) :
    - écran assombri, bandes rayées rouge et noir ;
    - « GAME OVER » qui claque et tremble ;
    - la cause, et un conseil ;
    - un résumé : pièce atteinte, clés, temps ;
    - « ON RECOMMENCE DU DÉBUT… » avec une barre, jusqu'au rechargement. Il remplace l'ancien texte de `ToyBoss`.
  - Les bulles de conseil sont cachées pendant ces écrans.
- **Carton des DONS (`ToyFlaps`)** : l'angle « fermé » de chaque rabat est maintenant calculé au démarrage, à l'angle où il est à plat (55°).
  - La scène Niveau demandait 70° : les rabats s'enfonçaient de 6 cm sous le dessus de la collision, et les jouets semblaient léviter.
  - Fermés, les rabats affleurent maintenant la collision (−1,096 contre −1,100).

## Coups de panique et chrono à 5 min (18/12/2026)
- **Chrono « avant l'aube » : 5 min** (`ToyHud.totalSeconds` = 300 ; la carte du lobby affiche 5:00).
- **`Scripts/UI/ToyPanique.cs`** : toutes les 15 s de jeu, un coup de panique d'environ 2 s.
  - Les quatre bords de l'écran battent en rouge, comme un cœur (boum-boum), avec le même rouge que le GAME OVER.
  - Un message claque sous le chrono, avec le temps restant (« PLUS QUE 4:44 AVANT L'AUBE ») :
    - « DÉPÊCHE-TOI ! », « LE TEMPS PASSE ! », « L'AUBE ARRIVE ! », « PLUS VITE ! », « TIC TAC… », « LE CARTON T'ATTEND ! » ;
    - dans la dernière minute : « VITE !! », « C'EST LA FIN ! », « COURS !! »…, en plus rouge et plus gros.
  - Rien quand le chrono est arrêté (lobby, démo, cinématiques, survol) ni pendant un écran de défaite.
  - Intervalle réglable : `ToyPanique.Intervalle`.
- **Effets « pulse » du coup de panique** (suite du 18/12), calés sur les deux battements :
  - un volume de post-process URP global, créé par le script (priorité 50, son poids suit le battement) : vignette rouge, aberration chromatique, légère déformation de l'objectif ;
  - une petite secousse de la caméra à chaque battement ;
  - le chrono du HUD qui grossit et rougit (`ToyPanique.Battement`).
  - Plus fort dans la dernière minute.
- **Vibration des manettes téléphone** pendant le coup de panique :
  - le jeu envoie un `buzz` avec le texte `panique` (ou `panique-fin` dans la dernière minute) ;
  - la page `serveur-manettes/public/index.html` le joue en boum-boum : motif `[90, 200, 130]`, ou `[140, 160, 200, 120, 140]` dans la dernière minute.
  - Le réglage « Vibrations » de la manette est respecté. Pas de vibration sur iPhone (Safari ne gère pas `navigator.vibrate`).
- **Correctif : J2 fantôme en solo** (18/12).
  - **Bug** : une 2ᵉ manette téléphone qui se connectait ajoutait un J2 directement (`ToyPhones.OnJoined` → `EnsurePlayer2`), sans passer par le choix du mode. Le lobby affichait SOLO avec deux jouets, ou une partie solo passait en coop avec un jouet de trop.
  - **Maintenant** :
    - J2 n'entre que par le lobby : la manette qui se connecte, B1 de J2 ou un clic sur la place libre passent en COOP ;
    - une manette qui se connecte pendant une partie solo n'ajoute plus personne ;
    - au lancement en SOLO, un J2 resté là est retiré ;
    - si un J2 est présent, le lobby affiche COOP.
- **Pas de mode solo à plusieurs** (18/12). Quand J2 est au lobby :
  - le sélecteur de mode ne passe plus que par COOP et OUT! VERSUS (SOLO et TUTORIEL sont sautés) ;
  - un lancement en SOLO ou en TUTO, par exemple depuis un téléphone, part en COOP ;
  - le lobby l'indique : « À 2 : PAS DE SOLO · J2 B2 = QUITTER ».
  - Pour rejouer seul, J2 quitte avec son B2 (pavé 2), ou en déconnectant son téléphone : on revient en SOLO.

## Grimpe libre avec une touche à part (18/12/2026)
- **Nouvelle touche GRIMPER** :
  - le bouton GRIMPER de la manette téléphone envoie maintenant le bit 16 (B5), en plus de « haut » (corde du grappin, portes) ;
  - au clavier : C pour J1, pavé 4 pour J2.
  - Le jeu se joue au téléphone (TV + téléphone) : la limite des 3 boutons de la borne ne s'applique plus.
- **`Proto25DPlayer.WallClimb`** : GRIMPER maintenu contre n'importe quel mur, au sol ou en l'air.
  - Le jouet se colle au mur et monte, **sans limite de hauteur**, à `wallClimbSpeed` = 0,5 m/s.
  - Avec GLISSE en même temps, il redescend. En lâchant GRIMPER, il se décroche.
  - Avec SAUT, il fait un saut mural à l'opposé.
  - En haut du mur :
    - il se hisse sur le rebord ;
    - sur un bord fin (rebord du bac, cloison), il bondit par-dessus ;
    - sous un plafond ou un plateau, il reste accroché.
  - Pas de poussée contre le mur pendant la grimpe : le frottement bloquait la montée.
  - Les anciens mouvements restent : glissade le long du mur, saut contre le mur, rattrapage de rebord, course murale, zones de grimpe du jardin.
- **Tutoriel** : l'étape GRIMPER (« TOUT UN MUR ») explique la touche et fait clignoter le bouton GRIMPER sur le téléphone. Elle est validée aussi par `IsClimbing`.

## Survol : Ginger ne sort plus, son pot est « suspect » (19/12/2026)
- Pendant le survol de début de partie, Ginger ne se montre plus.
- Le pot de whey tremble par à-coups, de plus en plus fort (`ToyBoss.Apercu`, appliqué dans `LateUpdate` après l'Animator du pot).
- La carte affiche « ??? · CE POT EST SUSPECT… » et « il vient de bouger… non ? ».
- La vraie sortie de Ginger reste réservée au moment où le joueur arrive dans la cuisine.

## UI du grappin : viseur, flèche hors cadre, retour téléphone (19/12/2026)
- **`Scripts/UI/ToyGrappinUI.cs`** (IMGUI, dessiné au-dessus du HUD) :
  - **viseur** sur la cible à portée (`AimTarget`) : gros anneau doré qui pulse, avec un halo sombre (lisible sur tous les décors), 4 crochets qui tournent et l'étiquette « GRAPPIN » (« J1 / J2 GRAPPIN » à deux, à la couleur du joueur) ;
    - nouvelle cible : le viseur se resserre d'un coup ;
    - lancer : anneau resserré sur le point ;
    - accroche : éclair blanc.
  - **flèche hors cadre** : quand la cible est hors de l'image ou cachée sous le HUD (vies, chrono, bandeau de la pièce, barre de progression), une pastille « G » au bord de l'écran pointe vers elle, avec la distance.
  - L'anneau 3D de visée de `ToyGrappleFx` est coupé quand ce viseur est affiché ; le crochet, la corde et les ondes de choc 3D restent.
- **Téléphone** :
  - le jeu envoie `aim` dans l'état ;
  - un `buzz` « vise » (tic de 25 ms, au plus toutes les 0,5 s) part à chaque nouvelle cible ;
  - un `buzz` « accroche » (60 ms) part à l'accroche ;
  - le bouton GRAPPIN de la manette s'allume (halo doré qui pulse) tant qu'une cible est verrouillée.
- **Manette : plus de « code de la télé » quand on arrive par le QR code** (19/12) :
  - le code est déjà dans l'adresse, donc l'écran n'affiche que REJOINDRE ;
  - le bouton reste nécessaire : le navigateur n'autorise le plein écran et le paysage qu'après un appui ;
  - **saisie du code désactivée pour l'instant** (`SAISIE_CODE = false` dans `index.html`) : sans code dans l'adresse, l'écran affiche seulement « Scanne le QR code affiché sur la télé pour jouer ! », et en cas d'erreur il faut rescanner le QR code.
- **Salon : 3ᵉ clé déplacée, cheminée à escalader** (19/12, `ToyCorrectifsNiveau.cs`, appliqué au lancement sans toucher la scène Niveau de Rahman) :
  - la K3 était sous le meuble TV suspendu (interstice de 10 cm, glissade obligatoire) ; elle est maintenant sur le manteau de la cheminée (x −52,62, y −1,33) ;
  - les deux montants de la cheminée deviennent des blocs pleins (collision) jusqu'au manteau : on y monte avec GRIMPER, puis on continue vers la bibliothèque ;
  - la K1 était sous le canapé, pile sur Aspiro : elle passe sur la table basse (x −46,26, y −2,04), on y monte par le pouf ;
  - **à reporter par Rahman** dans sa scène ou dans `rework_layout.py`, puis supprimer la ligne dans `ToyCorrectifsNiveau`.
- **Couloir du bas : clé K3 sortie du carton DONS** (26/12, même script) : depuis que le carton est un bloc plein (13/12), la clé « dans le carton DONS » était enfermée dedans. Elle est posée sur le carton, entre les rabats ouverts (x −24,90, y −1,00) : on y monte depuis la console d'entrée par l'escalier de cartons (marches de 22 cm). À reporter par Rahman de la même façon.
- **Clés mises en évidence** (19/12, `ToyKey`) : clé et halo agrandis (×1,45), halo qui respire plus fort, petit rebond, et une colonne de lumière dorée verticale centrée sur la clé (quad additif tourné vers la caméra), visible même quand la clé est au bord du cadre.
- **Survol** : repères agrandis (anneau, onde, étiquette dorée « CLÉ ! » avec une flèche qui rebondit) et un plan large du salon (arrêt de 1,6 s) qui montre ses 3 clés avant le plan d'Aspiro.
- **Survol de la map : les clés sont repérées** (19/12) : chaque clé à l'image a un anneau doré qui pulse et l'étiquette « CLÉ » (les clés déjà prises ne sont pas montrées). `ToyKey.Tous` liste les clés.
- **Ramassage d'une clé façon Subway Surfers** (19/12, `ToyHud.DrawRamassage` / `DrawCles`, icône `ToyIconeCle`) :
  - la clé jaillit au centre avec des rayons, « CLÉ ! 2 / 3 » et « PLUS QU'UNE À TROUVER ! », puis file vers le panneau de droite ;
  - le panneau (à la place des étoiles) : icône de la clé, « ENCORE n / PLUS QU'UNE ! / COMPLET ! » et une barre à un segment par clé ; le segment de la nouvelle clé se remplit à son arrivée, le panneau rebondit, et tout passe au vert quand la pièce est complète ;
  - l'icône est le vrai modèle `Cles/Cle_Remontage`, rendu une fois dans une texture (calque 31, caméra cachée) ; dessin de repli si le rendu échoue ;
  - l'ancien message « CLÉ ! … » en bas de l'écran est retiré.

## Fil de remontage et corde du grappin retravaillés (20/12/2026)
- **Fil de remontage** (`Scripts/ToyFilRemontage.cs`, appelé par `ToyPartyManager.Leash`, sans effet sur la physique) :
  - câble : deux brins dorés torsadés (cordelette), contour encre pour le lire sur tous les décors, lueur additive où des perles de lumière filent vers la clé (le fil s'enroule) ;
  - lancer (0,2 s, jouet figé) : le fil file de la clé jusqu'au jouet, pend et vibre, puis se tend pendant le tirage ;
  - au bout du fil, la clé de remontage 3D (`Cles/Cle_Remontage`) apparaît en « pop » et tourne de plus en plus vite ;
  - arrivée : le fil disparaît, anneau doré et étincelles autour du jouet.
- **Message du rappel**, au-dessus du jouet :
  - pastille orange « TROP LENT ! » (sorti du cadre), « CHUTE ! » (tombé) ou rouge « AÏE ! » (danger) ;
  - sous-titre : « LE FIL TE RAMÈNE » (« … À J1 » en coop) ou le nom du danger ;
  - rangée de cœurs : le cœur perdu saute et tombe, avec « -1 » à côté ;
  - coop, retour après un K.O. : « DE RETOUR ! » / « LE FIL TE REMONTE », sans cœur perdu ;
  - pas de message au retour au point de reprise : les écrans de défaite s'en chargent.
  - L'autocollant « VITE !! » du HUD est caché pendant ce message.
- **Bandeau des messages** (`ToyPartyManager.Notify` : levier, pièce, « C'EST PARTI ! »…) : pastille encre au liseré doré, police Bungee, entrée en « pop ». L'ancien « AÏE ! … » du bandeau est remplacé par le message au-dessus du jouet.
- **Corde du grappin** (`ToyGrappleFx`) :
  - contour encre derrière la corde ;
  - lueur rouge additive, qui s'allume au lancer et à l'accroche, et plus fort quand la corde est tendue ;
  - corde un peu plus épaisse (0,0095).
- **UI du grappin** (`ToyGrappinUI`) :
  - viseur et flèche hors cadre en rouge, comme la corde : le doré reste aux clés et au fil de remontage ;
  - onomatopée de BD « CLAC ! » en étoile à l'accroche, « TCHONG ! » gris quand le crochet rebondit (grappin Zoya) ;
  - gardées dans l'écran, sous le HUD, car les crochets sont souvent en haut du cadre.

## Playtest par MCP : bugs trouvés et corrigés (20/12/2026)
Test complet dans Unity (lobby, survol, solo, coop à 2 téléphones simulés, pause, Aspiro, aube, victoire, record, scores).
- **Corrigés** :
  - **retour au lobby en pleine partie** : le compteur d'inactivité de 60 s tournait pendant le survol d'intro et les cinématiques (on ne touche à rien) ; il est remis à zéro pendant ces moments (`ToyScreens`) ;
  - départ ignoré tant que les jouets ne sont pas chargés (un « go » de téléphone reçu juste après un rechargement lançait la partie, puis `Begin()` la renvoyait au lobby) ;
  - fin de partie possible pendant une cinématique de passage, et titre de pièce dessiné par-dessus les écrans de fin : `CheckEnd` et `ToyRoomTransition` attendent la fin de la transition ou le jeu ;
  - fondus cassés : le fond des messages restait seul à l'écran en disparaissant (sous-titre « PLUS QUE … AVANT L'AUBE », cartes de conseils, écrans de défaite) : `GUI.DrawTexture` avec couleur ignore `GUI.color`, le fondu est maintenant appliqué au fond ;
  - « VITE !! » du HUD par-dessus « DÉPÊCHE-TOI ! » / « COURS !! » : caché tant que le message de panique est lisible ;
  - polices par défaut (Arial) sur les écrans de fin, record et scores, les titres de pièce (« LE SALON ») et les titres de boss (« ASPIRO ») : Bungee + Archivo / mono, comme le reste ;
  - avertissement « invalid GUI matrix » (échelle 0 au début des animations « pop ») ;
  - texte de la carte QR qui débordait (3 lignes, police plus petite) ;
  - clés un peu trop grosses : `Evidence` 1,45 → 1,25.
- **Pas des bugs** : « Cannot connect to destination host » et « Borne injoignable » en local (pas de serveur de la borne sur localhost:3000).
- **À signaler** :
  - Rahman : la route de l'autopilote (`Proto25DAutopilot`) est périmée depuis les corrections du 13/12 (bloquée sur le carton DONS à X 24,3 et grappin attendu à X 18,5) ;
  - Adam : la commode de la chambre est rendue presque noire.

## Écran « Choisis ton mode » façon Fortnite (20/12/2026)
- Dans le lobby, un **clic sur la carte MODE DE JEU** ouvre un écran plein (`ToyScreens.DrawMenuMode` / `UpdateMenuMode`). La carte n'a plus de flèches ◀▶ (juste un ▼) ; à la manette, ▲▼ ouvre aussi cet écran.
  - à gauche, une grille 2 × 2 de vignettes illustrées (images des écrans de chargement : salon = SOLO, escalier = COOP, aspirateur = OUT! VERSUS, chambre = TUTORIEL) avec pastille, nom et nombre de joueurs. Le mode en cours porte « ACTUEL » ;
  - à droite, un panneau de détail : image, titre, nombre de joueurs, description longue (`ModeDescription`), infos (`ModeInfos`) et bouton VALIDER ;
  - à deux joueurs, SOLO et TUTORIEL sont grisés avec « PAS À DEUX », et le bouton affiche INDISPONIBLE.
- Commandes : souris (survol = choisir, clic sur la vignette déjà choisie ou sur VALIDER = valider), ◀▶▲▼ + B1 à la manette, B2 ou RETOUR pour fermer.
- Correction au passage : le survol de la souris éclaircissait les textes IMGUI (couleur de survol du skin par défaut). Les styles de texte gardent maintenant leur couleur au survol, dans tous les écrans.

## Écran d'accueil avant le lobby (20/12/2026)
- `ToyScreens.DrawAccueil` : par-dessus la scène 3D du lobby (le jouet choisi reste visible au centre), voile à gauche qui s'estompe vers le jouet, étincelles dorées qui montent :
  - logo OUT! qui arrive en rebondissant puis oscille ;
  - étiquette « LA NUIT DE CLIC », titre « AVANT L'AUBE. » et accroche ;
  - gros bouton JOUER qui pulse (« B1 · ENTRÉE · CLIC »), invitation clignotante, mentions en bas (SAÉ WS501D · MMI Troyes · 2026, version bêta).
- B1, Entrée, Start, un clic sur JOUER ou n'importe quelle commande du téléphone ferme l'accueil. Le lobby arrive avec un fondu de 0,3 s, et ce premier appui ne lance pas la partie.
- Quand il s'affiche : au démarrage, après le bouton blanc (dans l'éditeur ; sur la borne, il ramène au menu de la borne), et après 60 s sans rien toucher au lobby (attract). Pas après une partie : on revient directement au lobby.
- Le QR code du téléphone n'apparaît qu'avec le lobby (`ToyScreens.Accueil`).
- `Box` et `GBox` de `ToyScreens` suivent maintenant `GUI.color` : les fondus d'écran s'appliquent aussi aux fonds.

## Cinématique d'accroche avant l'accueil (20/12/2026)
- `Scripts/UI/ToyCinematiqueIntro.cs` : ~17 s, jouée avant l'écran d'accueil (au démarrage, après le bouton blanc, après 60 s sans rien toucher au lobby). Inspirée des courts métrages horreur-comédie de Fortnitemares (référence de Rafael : « Peely & Jones Meets Five Night's at Freddy's », FeraalsVFX) : poursuite de nuit, yeux rouges dans le noir, lumière qui grésille, jump scare final.
  1. salon : deux yeux rouges s'allument sous le canapé, « MINUIT. » ;
  2. cuisine : le pot de whey tremble, « …ILS SE SONT RÉVEILLÉS. » ;
  3. couloir d'en bas, vu de côté : Cosmo détale, Ginger (sprint) et Aspiro (yeux rouges, lueur) à ses trousses, « COSMO A UN PROBLÈME. » ;
  4. cuisine, de face (la caméra recule devant Cosmo), « DEUX PROBLÈMES. » ;
  5. gros plan sur Cosmo, Ginger bondit dans le champ (secousse), « COURS ! » puis flash blanc, sur lequel arrive le logo de l'accueil.
- Habillage : bandes cinéma, horloge de minuit à l'aube qui accélère (rouge à partir de 4 h), voile sombre qui grésille, teinte rouge pendant la poursuite, « B1 : PASSER ».
- B1, Entrée, Start, un clic ou un bouton du téléphone : passer.
- **Doublures** : Cosmo (le jouet du J1), Ginger et Aspiro sont des copies des modèles, sans script ni collision, créées le temps de la cinématique (sous un support qui porte l'échelle : l'Animator réécrit celle de la racine du modèle). Les vrais boss et le jouet du lobby ne bougent pas.
- La poursuite passe à z = −1,75, juste devant le couloir de jeu (encombré à z = −2,15), dégagé de X 17 à 43,5 (sondé). Les doublures sont posées sur le sol par un rayon vers le bas.
- Les petits objets posés au sol entre la caméra et la poursuite (ballon, chaussures, skate, linge…) sont masqués pendant la cinématique, puis réaffichés.
- Si un meuble est ajouté devant le couloir de jeu au rez-de-chaussée (z entre −1,6 et −0,3), revérifier les plans 3 à 5.
- **Reprise (retour de Rafael : passages à travers les tables et étagères, plus de panique)** :
  - trajets bornés sur les zones libres sondées avec les boîtes des maillages (pas seulement les collisions : les pieds de table n'en ont pas) : z = −1,75, X 15,5 → 28,7 (couloir d'en bas) et X 32,0 → 42,5 (cuisine), caméra de face à z ≈ −1,45 (libre jusqu'à X 43,3). Plans : couloir X 20,3 → 27,9, cuisine X 34,3 → 40,9, gros plan X 41,1 → 41,6. Ginger et Aspiro côte à côte, sans s'emboîter ;
  - panique : battement de cœur rouge sur les bords de l'écran (deux coups, de 80 à 190 bpm), caméra à l'épaule qui roule légèrement, lignes de vitesse, sous-titres qui tremblent, « !! » doré qui tremble au-dessus de Cosmo et gouttes de sueur, Cosmo penché en avant qui sautille, jambes qui moulinent (animation accélérée) et coups d'œil en arrière ; plans du salon et de la cuisine raccourcis (2,4 s et 2,3 s).

## Sons et musiques (22/12/2026)
Voir `docs/SONS.md`. `Scripts/Audio/ToyAudio.cs` synthétise les musiques et les bruitages, et choisit la musique selon l'écran. La couche de panique monte avec l'aube. Les sons de la cinématique d'intro sont appelés depuis `ToyCinematiqueIntro`. Un fichier posé dans `Resources/Audio/<nom>` remplace le son synthétisé du même nom.

## Arènes de boss, cinématiques de K.O. et sons des boss (24/12/2026)
Demande : « dans la cuisine on empêche le joueur de sortir, il doit obligatoirement vaincre Ginger, et quand il meurt cinématique de mort, pareil pour Aspiro au salon », plus des sons de chat et d'aspirateur plus vrais et une musique pour chaque boss.
- **`Boss/ToyBossArene.cs`** (nouveau, se crée tout seul au lancement, rien dans les scènes) :
  - un mur (collider invisible, du sol au-dessus du plafond) ferme la sortie de la cuisine (X 43,35, juste après le frigo) tant que Ginger n'est pas K.O., et celle du salon (X 59,40, avant le jardin) tant qu'Aspiro n'est pas K.O. ;
  - une barrière rayée jaune et noir apparaît quand un jouet s'en approche, avec « BATS GINGER POUR SORTIR ! » et le conseil pour le battre ;
  - un jouet qui arrive au mur sans avoir réveillé le boss (passé par les étagères ou en hauteur) le réveille (`Reveiller()` ajouté aux deux boss) : pas de blocage possible ;
  - pas de mur en démo ni en mode OUT!. Après un game over, le boss revient et le mur aussi.
- **Cinématique de K.O.** (6,4 s, quand les PV du boss tombent à 0) :
  - ralenti et flash blanc ;
  - gros plan qui tourne autour du boss, « K.O. ! » en tampon, étoiles qui tournent autour de sa tête ;
  - **Ginger** s'effondre sur le flanc (`KoBascule`) ;
  - **Aspiro** est éjecté de sous le meuble où il était (canapé, meuble TV), puis se retourne sur le dos comme une tortue. Il est filmé de côté, au ras du sol ;
  - la caméra glisse vers la sortie, la barrière saute (« LA VOIE EST LIBRE ! »), on reprend la main ;
  - le chrono est arrêté pendant la cinématique.
- **Musiques de boss** : `ToyAudio` joue `musique_boss_ginger` / `musique_boss_aspiro` dès que le boss est réveillé et qu'un jouet est dans sa pièce, sans la baisser pendant son apparition. Silence pendant le K.O. (fanfare), puis retour de la poursuite.
- **Sons des boss** (`Audio/ToyAudioBoss.cs`) : voix de Ginger (miaulements, grondement, feulement, griffes, cri de douleur, ronron au repos, cri de K.O.) et aspirateur (démarrage, aspiration, charge, geyser, bips, batterie faible, choc, panne). Ils sont branchés sur les états des boss. Détail : `docs/SONS.md`.
- **Vérifié en Play** :
  - le jouet s'arrête au mur de la cuisine (X 43,25, sur le frigo) et à celui du salon (X 59,30) ;
  - Ginger et Aspiro endormis se réveillent quand on touche le mur ;
  - K.O. de Ginger et d'Aspiro (même sous le meuble TV) ;
  - mur ouvert et jouet libre après la cinématique, chrono et commandes rendus ;
  - relevé audio : musique de boss, pot, feulement, cri, grognements, ronron, cri de douleur, impact, cri de K.O., fanfare, barrière, puis retour de la poursuite. Compilation sans erreur.


## Combat contre Ginger, game over à 0 cœur et nouvelles musiques de boss (25/12/2026)
Demande : « la musique de boss doit être totalement différente de la musique de base, qu'on puisse attaquer Ginger en atterrissant sur lui de haut comme dans Mario ou en lui glissant dessus par derrière (hors période repos), Ginger doit se heal d'une barre toutes les 45 secondes, c'est tout […] quand on perd nos 3 cœurs c'est game over ».
- **Coups sur Ginger** (`ToyBoss`, réglages `coupsHorsRepos`, `soinIntervalle`, `etourdiApresCoup`) :
  - **saut sur la tête** à tout moment : un jouet qui lui retombe dessus lui enlève 1 PV et rebondit (`Proto25DPlayer.Rebondir`, 85 % d'un saut, double saut rendu). La détection compare aussi avec l'image précédente, pour ne pas rater le coup quand l'image saccade ;
  - **glissade par derrière** à tout moment (le jouet est dans son dos et glisse vers lui). Pendant le repos, la glissade marche de tous les côtés, comme avant ;
  - touché hors repos, il est sonné 1,1 s (inoffensif), puis se retourne vers le jouet. Pendant l'attaque du jouet, sa zone de danger l'épargne (`ToyHazard.ignorer`) ;
  - son « pouf-boing » quand on lui saute dessus (`ecrase`).
- **Soin** : Ginger regagne 1 PV toutes les 45 s s'il est blessé, rien d'autre ne le soigne. La barre passe au vert avec « SE SOIGNE ! +1 » et un son (`boss_soin`).
- **Plus de cœurs = GAME OVER** (`ToyPartyManager.Hurt`) : en solo, et en coop quand tous les jouets sont K.O. Écran GAME OVER « PLUS DE CŒURS ! » (`ToyEcransDefaite`), puis la partie se recharge depuis le début (`ToyBoss.RelancerPartie`, comme quand Ginger attrape un jouet). Avant, le jouet revenait au point de reprise et les boss étaient remis à neuf : c'est pour ça que la barre de Ginger se remplissait. Le tuto garde l'ancien retour au point de reprise. Le mode OUT! ne change pas.
- **Musiques de boss refaites**, sans rien de commun avec la musique de base (150 bpm binaire, batterie, basse en scie, lead carré) :
  - Ginger : **danse macabre à 6/8**, la mineur, sans batterie : pizzicati de violoncelle (oum-pa-pa), clavecin qui mène une tarentelle, timbales, castagnettes, chœur dans la 2e moitié, cloches (12 s) ;
  - Aspiro : **électro en demi-tempo** (140 bpm), grosse caisse lourde, une seule claque par mesure, shaker, basse « wobble » (filtre résonant qui bat de plus en plus vite), sub-basse, tirs laser, bips de robot, turbine qui monte (13,7 s).
- Conseils mis à jour (rappel du mur, conseil de boss, astuce de chargement, état « AU REPOS · GLISSE OU SAUTE-LUI DESSUS ! »).
- **Vérifié en Play** : saut sur la tête (6 → 5 PV, rebond), glissade par derrière hors repos (−1 PV, Ginger sonné), soin après 45 s avec la barre verte, GAME OVER au dernier cœur puis rechargement. Console sans erreur.

## Combat contre Aspiro et podium de victoire (25/12/2026)
- **Aspiro, mêmes règles que Ginger** (`ToyAspirateurBoss.cs`) :
  - **saut sur le bouton** : retomber sur le gros bouton du dessus lui enlève 1 PV à tout moment, sauf pendant le geyser. Le jouet rebondit. Le bouton (`TopButtonGlow` du modèle) est le point faible : il clignote en jaune, fort quand Aspiro est sonné ou en recharge, éteint pendant le geyser ;
  - **glissade dans le dos** hors recharge ; en recharge, de tous les côtés (comme avant) ;
  - touché hors recharge, il est **sonné** 1,2 s (inoffensif, étincelles, il tourne sur place) puis reprend la poursuite ;
  - **demi-tour retardé** de 0,6 s quand le jouet passe dans son dos (avant, il se retournait instantanément et la glissade par derrière était impossible) ;
  - **soin** : +1 PV toutes les 45 s tant qu'il est blessé (barre verte « SE SOIGNE ! +1 », comme Ginger) ;
  - même détection robuste aux saccades que Ginger (comparaison avec l'image précédente). Réglages : `coupsHorsRepos`, `soinIntervalle`, `etourdiApresCoup`, `hauteurDessus`, `rayon`, `reactionDemiTour`.
- **Podium de victoire** (`UI/ToyScreensPodium.cs`, `ToyScreens` devient `partial`) : quand les jouets sortent de la maison (fin gagnée), un podium à trois marches (or au centre, argent à gauche, bronze à droite) se construit sur le sol, là où le premier jouet est arrivé.
  - Les jouets montent dans l'ordre d'arrivée et dansent (emote, `Proto25DPlayer.celebre`).
  - Les places libres reviennent aux boss vaincus, en petit : Ginger fait sa toilette, Aspiro est posé de travers, yeux éteints, avec l'étiquette « VAINCU ».
  - Confettis, deux projecteurs et un contre-jour, caméra qui s'approche puis tourne doucement ; titre « DEHORS ! », numéros sur les marches, noms au-dessus des têtes, score en bas.
  - Le podium reste en fond pendant la saisie du nom et le top 10 ; tout disparaît au rechargement. Défaite à l'aube : ancien écran de fin, sans podium.
- **Vérifié en Play** : saut sur le bouton (en recharge et hors recharge → sonné puis poursuite), rebond du jouet, glissade dans le dos hors recharge (−1 PV, il se retourne), soin 4 → 5 PV, podium au bout du jardin avec Cosmo, Ginger et Aspiro, passage à l'écran du nom avec le podium en fond. Compilation sans erreur.

- **26/12 : bilan des clés et retouches du podium.** Sur l'écran de fin (avec ou sans podium), un panneau à gauche liste les clés pièce par pièce : clés ramassées en or, clés oubliées grisées, points gagnés (+ 250 par clé, déjà comptés dans le score), total « x / y » et nombre de clés oubliées (`DrawRecapCles`, `ToyScreensPodium.cs`). Pendant le podium, les clés pas ramassées et les flaques du jardin proches sont cachées (la flaque `JD_Flaque_1` faisait une tache sombre devant la caméra) ; libellé « SCORE » décollé du liseré de la carte.

- **29/12 : emotes des persos, en partie et sur le podium.** Chaque perso danse avec les emotes livrées avec son modèle (squelettes différents : on ne prête pas une emote d'un perso à un autre) :
  - Cosmo : GANGNAM ; DuckBot : SIX SEVEN, RADOUAN ; Banane Agent : REMONTAGE, RESSORT VIDE (jouées une fois, relancées en boucle) ; Clic : aucune pour l'instant (il reste sur sa pose d'attente).
  - Liste dans `Resources/ToySkins.asset` (`ToySkinList.emotes`, `emoteNoms`, `emoteSlot`), remplie par le menu **« 9b. Emotes des persos »** (aussi appelé par le menu 9). Une emote = `<Perso>@<Emote>.fbx` ou `Banane_<Emote>.anim` ; pour en ajouter une, déposer le fichier et ajouter son nom à `Emotes` dans `Proto25DSkinsBuilder.cs`.
  - En jeu : l'état « Emote » du contrôleur reste le même ; `Proto25DPlayer.StartEmote` pose sur l'Animator une surcharge propre au joueur et y remplace le clip Gangnam par l'emote choisie. E / pavé 0 / accroupi 0,4 s lance la dernière emote choisie ; pendant l'emote, E / pavé 0 ou un nouvel appui sur Bas passe à la suivante. Une bulle au-dessus du jouet donne son nom (et « 1 / 2 » s'il y en a plusieurs). Changer de perso relance l'emote avec les siennes.
  - Podium : à l'arrivée, chaque jouet danse avec sa dernière emote. Gauche / droite, Bas, E / pavé 0, B2 ou B3 la changent (B1 reste « continuer ») ; le nom est affiché sous l'étiquette du joueur, et l'aide en bas le rappelle.
  - Vérifié en Play : SIX SEVEN puis RADOUAN avec DuckBot, REMONTAGE en boucle avec Banane, passage de Banane à DuckBot pendant une emote, podium avec changement d'emote (le clip joué suit). Les appuis ont été simulés par script (pas de clavier à distance).
