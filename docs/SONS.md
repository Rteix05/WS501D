# Sons et musiques d'OUT! (22/12/2026)

Script : `unity/anatidae-toolkit/Assets/Proto25D/Scripts/Audio/ToyAudio.cs`.

**Tous les sons sont synthétisés par le code au lancement.** Il n'y a aucun fichier et aucun droit d'auteur, et ça marche en WebGL. Ce sont des sons de remplacement : ils donnent tout de suite du son au jeu, en attendant de vrais sons.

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
| `camion_moteur` | cinématiques : le camion arrive et repart | — |
| `camion_frein` | cinématiques : freins du camion | — |
| `neon_gresille` | cinématiques : néon du repaire | — |
| `carton_racle` | cinématiques : carton poussé au sol | — |
| `rue_aube` | cinématiques : rue au petit matin | — |
| `metal_tombe`, `couronne_tombe` | cinématiques de K.O. : clé à molette de RAZOR, couronne du Rat King | — |

## Pas encore fait
- Pas de son pour : le remontage de la clé au téléphone (la mécanique n'existe pas encore), les pas des parents, les portes.
- Pas de vrais enregistrements de chat ni d'aspirateur : les sites de sons libres (OpenGameArt, Freesound) refusent les téléchargements automatiques. Les télécharger à la main (Pixabay, CC0), puis les poser sous les noms ci-dessus.
- Pas de réglage séparé du volume musique / bruitages dans le menu. Le volume général des réglages (`ToyGameSettings`) s'applique à tout.

## Pour écouter les sons synthétisés hors du jeu
Dans Unity, en Play ou non, exécuter la fonction `Fabrique(nom)` de `ToyAudio` et écrire le résultat en WAV. C'est ce qui a servi à vérifier les niveaux : chaque son a une crête ≤ 0,95, et tout se génère en 0,6 s, étalé sur plusieurs images au lancement.
