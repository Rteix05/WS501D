# Sons et musiques d'OUT! (22/12/2026)

> **Sons de la première map (niveau 1 : la maison, de la chambre au jardin).** Tout ce qui est décrit ici a été fait pour cette map : musiques, bruitages, sons des objets, voix et game over. Une autre map (par exemple la route du camion de déménagement) aura besoin de ses propres sons d'objets et d'ambiance.

Script : `unity/anatidae-toolkit/Assets/Proto25D/Scripts/Audio/ToyAudio.cs`.

**Depuis le 30/12/2026 (Adam), tous les sons et musiques du jeu sont créés pour OUT!**, posés dans `Resources/Audio/` (76 fichiers). Les bruitages sont synthétisés de zéro par des scripts Python, les musiques sont composées (électro), sauf la voix du décompte (ElevenLabs) et les sons de Ginger, qui sont de vrais enregistrements de chat en colère (Freesound ; deux auteurs à citer, en CC BY). Détail et méthode : [`SONS-CREDITS.md`](SONS-CREDITS.md).

Les sons synthétisés par le code restent en secours : si un fichier est retiré, le jeu reprend le son synthétisé du même nom.

| Musique | Morceau |
|---|---|
| `musique_lobby` | **composée pour OUT!** : électro 128 bpm, thème du jeu, montée et drop (boucle de 60 s) |
| `musique_poursuite` | **composée pour OUT!** : électro 140 bpm, part sur « RUN! » à pleine énergie, riff de poursuite, montée, drop sur le thème du jeu (boucle de 55 s) |
| `musique_boss_ginger` | **composée pour OUT!** : 150 bpm, ré phrygien (mi bémol menaçant), basse qui martèle (boucle de 51 s) |
| `musique_boss_aspiro` | **composée pour OUT!** : 136 bpm, robotique, arpèges et basse en doubles croches « aspirées » (boucle de 56 s) |
| `musique_nappe` | **composée pour OUT!** : intro calée sur les plans de la cinématique, drop sur le saut de Ginger (13,65 s) ; démarre avec l'image, pas pendant le chargement |
| `musique_panique` | horloge accélérée + battement de cœur (sans notes, pour ne pas sonner faux sur la poursuite) |

## Sons des objets de la map (`ToyAudioObjets.cs`, 30/12)

Quand un jouet s'approche d'un objet, sa boucle monte : plus fort quand on est tout près, et du bon côté (gauche ou droite). Les objets sont retrouvés par leur nom dans la map, donc la scène n'est pas modifiée. Le volume baisse un peu pendant les cinématiques et les combats de boss.

| Pièce | Objet (nom dans la map) | Son | Rayon |
|---|---|---|---|
| Couloir du bas | `CI_Buanderie_LaveLinge` | `obj_lavelinge` : tambour qui tourne, eau qui clapote | 3 m |
| Couloir du bas | `CI_Radiateur_Fonte` | `obj_radiateur` : glouglou, petits « tic » du métal | 2 m |
| Couloir | `N2_Cuisine_Frigo` | `obj_frigo` : bourdonnement | 2,2 m |
| Cuisine | `N3_Robinet` | `obj_robinet` : gouttes qui tombent dans l'évier | 2,2 m |
| Cuisine | `N3_Marmite` | `obj_marmite` : ça mijote, bulles | 2 m |
| Cuisine | `N3_Cuisiniere_Plaque` | `obj_plaque` : grésillement (c'est brûlant) | 1,6 m |
| Cuisine | `N3_Frigo` | `obj_frigo` | 2,2 m |
| Salon | `SAL_Feu` | `obj_feu` : feu de cheminée qui crépite | 3,5 m |
| Salon | `SAL_Horloge` | `obj_horloge` : pendule, tic… tac | 3 m |
| Salon | `SAL_Telephone_Perdu` | `obj_telephone` : téléphone perdu qui vibre au sol | 2,2 m |
| Jardin | `Jet_Gouttes` (arroseur) | `obj_arroseur` : **seulement pendant le jet** | 4,5 m |
| Jardin | `Avertissement_Gouttes` | `obj_arroseur_goutte` : gouttes pendant l'avertissement | 3 m |
| Jardin | `JD_Lanterne_Deco_Flamme` | `obj_lanterne` : petite flamme | 2,2 m |
| Jardin | `JD_Maison_Aile_Gouttiere_Regard` | `obj_gouttiere` : gouttes au pied de la descente | 2,5 m |

Pour ajouter un objet, il suffit d'une ligne dans `Liste` (début du nom dans la map, son, volume, rayon) et d'un fichier `obj_*.ogg` dans `Resources/Audio`.

**Game over** : un coup sourd et des cuivres graves (`gameover`), puis la voix grave « Game over » (`voix_gameover`, même voix que le décompte) quand l'écran claque. Le « wah-wah » de `defaite` ne joue plus au game over, seulement au retour au point de reprise.

## Ambiances et pas (`ToyAudioAmbiance.cs`, 29/12)
Script à part, qui passe par `ToyAudio.Sfx` / `ToyAudio.Boucle` (le code de `ToyAudio` n'est pas modifié). Sans fichier, ces sons sont muets.

| Nom | Quand |
|---|---|
| `pas_1` … `pas_4` | une foulée tous les 13 cm quand le jouet court au sol |
| `mecanisme` | cliquetis du ressort, en boucle, plus fort quand il court vite |
| `amb_chambre`, `amb_couloir`, `amb_cuisine`, `amb_salon`, `amb_jardin` | ambiance de la pièce du premier jouet (fondu de 1,5 s), baissée pendant les combats et les cinématiques |
| `boss_arrivee` | coup de tonnerre de cinéma quand la musique d'un boss démarre |
| `voix_3`, `voix_2`, `voix_1`, `voix_run` | voix très grave « Three, two, one, RUN! » sur le décompte du départ (ElevenLabs, voir les crédits). Le décompte passe à 0,9 s par chiffre (`ToyIntroPartie.PasDecompte`) |

## Remplacer un son par un vrai fichier
1. Télécharger le son (wav, ogg ou mp3).
2. Le renommer avec le **nom exact** du tableau ci-dessous.
3. Le poser dans `unity/anatidae-toolkit/Assets/Proto25D/Resources/Audio/`.

Le jeu le prend à la place du son synthétisé, sans toucher au code. Pour les musiques, choisir une version qui boucle proprement.

La liste de sons de l'équipe (document « WR505C », onglet « SFX Musique », surtout Pixabay) donne les pistes pour chaque nom.

**Licence** : avant de garder un son, vérifier que sa licence permet l'usage dans le jeu, et noter sa source dans le tableau. La licence Pixabay le permet, sans obligation de citer l'auteur.

## Musiques
La musique est choisie automatiquement selon l'écran. Elle baisse pendant la pause, les cinématiques et les passages entre pièces, et elle est plus douce en démo.

| Nom du fichier | Quand | Version synthétisée | Piste dans la liste de l'équipe |
|---|---|---|---|
| `musique_lobby` | titre, accueil, choix du jouet, scores | boîte à musique de nuit, la mineur, 96 bpm | Boîte à musique / Toy Music |
| `musique_poursuite` | partie | 150 bpm, ré mineur, basse et batterie | Hyper Piz – Quirky Chase Loop, Cartoon Chase |
| `musique_panique` | **par-dessus** la poursuite, de même durée : elle monte dans les 2 dernières minutes, à fond dans la dernière, et sur chaque pulsation de panique | tic-tac, sirène, toms | Countdown Tense – leberch |
| `musique_nappe` | cinématique d'intro | nappe grave, vent, tintements | (ambiance sombre) |

## Bruitages de jeu
| Nom | Quand | Piste dans la liste de l'équipe |
|---|---|---|
| `saut`, `double_saut` | saut, double saut, saut mural | Cartoon Jump / Boing |
| `atterrissage` | atterrissage (volume selon la vitesse) | Mechanical Impact |
| `glissade` | début de glissade | Cartoon Sliding |
| `grappin_tir`, `grappin_accroche`, `grappin_lache`, `grappin_rate` | grappin | Whoosh, Metal Hook / Clank |
| `grimpe` | début de grimpe | — |
| `boost` | boost | Spring / Stretching |
| `touche` | coup reçu | Cartoon Crash |
| `cle` | clé ramassée | — |
| `remontage` | fil de remontage (rappel d'un joueur) | Wind-Up Toy |
| `coeur`, `coeur2` | pulsations de panique (« boum-boum »), et cœur de l'intro | — |
| `tic`, `tac` | une fois par seconde, pendant les 10 dernières secondes | Fast Ticking Clock / Clock Ticking Down |
| `reveil` | l'aube est là (le temps est écoulé) | Old Spring Alarm Clock |
| `alerte` | Aspiro se lance | Cartoon Danger Alert |
| `transition` | passage d'une pièce à l'autre | Cartoon Door Slam / whoosh |
| `victoire`, `defaite` | écran de fin, K.O. ou game over | Happy Cartoon / Sad Cartoon Music |

## Sons de la cinématique d'intro
| Nom | Moment |
|---|---|
| `aspiro_reveil` | plan 1 : les yeux s'allument, le moteur démarre |
| `tremble` | plan 2 : le pot de whey tremble |
| `whoosh` | chaque changement de plan |
| `halete`, `halete2` | Cosmo halète pendant la poursuite |
| `montee` | montée de tension avant le saut de Ginger |
| `miaou`, `boum` | Ginger bondit, « COURS ! » |
| `logo` | arrivée du logo de l'accueil |

Pendant l'intro, le cœur accélère de 80 à 190 battements par minute, en même temps que la vignette rouge.

## Boss (24/12/2026)
Voix de Ginger et aspirateur Aspiro refaits pour sonner plus vrai : `ToyAudioBoss.cs`.
- **Chat** : synthèse additive (les harmoniques de la voix) passée dans trois formants qui bougent comme la bouche (« m », « ia », « ou »), avec vibrato, voix éraillée et souffle.
- **Aspirateur** : turbine (sifflement à harmoniques, raie des 7 pales), souffle d'air dans le tuyau, brosse qui frotte, crépitement des charbons du moteur.
- Ce sont toujours des sons synthétisés. Pour de **vrais enregistrements**, poser un fichier du même nom dans `Resources/Audio/` : il remplace le son sans toucher au code.

| Nom | Moment | Piste de la liste de l'équipe |
|---|---|---|
| `musique_boss_ginger` | musique quand Ginger est réveillé et qu'un jouet est dans la cuisine. Depuis le 25/12 : danse macabre à 6/8 sans batterie (pizzicati, clavecin, timbales, castagnettes, chœur) | — |
| `ecrase` | on retombe sur la tête de Ginger (pouf + boing) | — |
| `boss_soin` | Ginger regagne 1 PV (arpège qui scintille) | — |
| `musique_boss_aspiro` | musique quand Aspiro est réveillé et qu'un jouet est dans le salon. Depuis le 25/12 : électro en demi-tempo, basse « wobble », laser, turbine | — |
| `miaou` | Ginger furieux : apparition, attrape un jouet, saut de l'intro | Angry Cat |
| `chat_miaou` | Ginger se pose pour sa toilette | Cat Meow |
| `chat_mrrp` | petit « mrrrp » roulé : il bondit, il rôde | — |
| `chat_grogne` | grondement pendant la poursuite (toutes les 2,5 à 5 s) | Cat Growl |
| `chat_feule` | feulement : attaque, apparition | Cat Hiss |
| `chat_griffe` | coup de griffes | Cat Scratch |
| `chat_aie` | Ginger reçoit une glissade | — |
| `chat_ronron` | ronron en boucle pendant son repos | Cat Purring |
| `chat_ko` | Ginger s'effondre (cinématique de K.O.) | — |
| `pot_pop` | le couvercle du pot de whey saute | — |
| `aspiro_moteur` | moteur d'Aspiro en boucle (volume selon la distance), intro | Robot Vacuum Approaching |
| `aspiro_reveil` | il sort de sous le canapé : bips, la turbine monte en régime | Vacuum Cleaner Start |
| `aspiro_aspire` | aspiration à fond, en boucle | Vacuum Cleaner |
| `aspiro_bip` | annonce d'une attaque | — |
| `aspiro_charge` | il fonce, les roues crissent | — |
| `aspiro_geyser` | il recrache tout | — |
| `aspiro_choc` | il recule après un choc | — |
| `aspiro_batterie` | batterie faible (recharge) | — |
| `aspiro_coup` | Aspiro reçoit une glissade | — |
| `aspiro_panne` | K.O. : étincelles, la turbine s'étouffe, bip triste | Vacuum Cleaner Stop |
| `coup_boss` | impact d'un coup sur un boss | — |
| `ko_impact` | le coup final | — |
| `boss_vaincu` | fanfare de K.O. | — |
| `barriere` | la barrière de la sortie saute | — |

## Pas encore fait
- Pas de son pour : le remontage de la clé au téléphone (la mécanique n'existe pas encore), les pas des parents, les portes.
- *(22/12, dépassé)* Les vrais enregistrements de chat et d'aspirateur ont été posés le 29/12, puis remplacés le 30/12 par des sons synthétisés pour le jeu.
- Pas de réglage séparé du volume musique / bruitages dans le menu. Le volume général des réglages (`ToyGameSettings`) s'applique à tout.

## Pour écouter les sons synthétisés hors du jeu
Dans Unity, en Play ou non, exécuter la fonction `Fabrique(nom)` de `ToyAudio` et écrire le résultat en WAV. C'est ce qui a servi à vérifier les niveaux : chaque son a une crête ≤ 0,95, et tout se génère en 0,6 s, étalé sur plusieurs images au lancement.
