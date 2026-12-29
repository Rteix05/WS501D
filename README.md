# OUT! — jeu d'arcade de la SAÉ WS501D

SAÉ WS501D (MMI Troyes, 2026) : un jeu d'arcade sous **Unity 6000.0.40f1** pour la borne MMI (Anatidae) et le web, relié à un site de réglages et de scores.

**OUT!** est un jeu de plateforme en 2,5D, en solo ou à deux. Des jouets mécaniques remontables fuient la maison avant l'aube : chambre, couloir de l'étage, couloir du bas, cuisine, salon, puis jardin. La DA s'appelle **« Panique Mécanique »** : cartoon juicy (Sunset Overdrive, Saints Row), animations façon SpeedRunners, et une émotion centrale, la panique.

- **Bêta WebGL en ligne** : https://out-beta-orpin.vercel.app (accès par mot de passe, à demander à Rafael).
- **Projet Unity** : `unity/anatidae-toolkit/`, proto dans `Assets/Proto25D/`. Avant d'y travailler, faire la mise en place du § 0 de [`docs/TRAVAIL-EN-EQUIPE.md`](docs/TRAVAIL-EN-EQUIPE.md) (Git LFS, UnityYAMLMerge).
- **Scènes du proto** : Jeu = Rafael, Niveau = Rahman, Lumières = Adam. Adam fusionne les PR dans `main`.

## Ce qu'il y a dans le jeu

- **Écrans** : accueil avec cinématique d'accroche, lobby façon Fortnite dans le salon (choix du jouet sur des socles, modes de jeu dont le tutoriel, QR des manettes), écran de chargement avec survol de la pièce, pause, fin, nom en 3 lettres, top 10 de la borne. Le bouton blanc ou 60 s sans rien toucher ramènent au menu.
- **Persos jouables** : Cosmo, DuckBot, Banane Agent et Clic, chacun avec ses animations.
- **Commandes** : courir, sauter (double saut), grappin, boost, glissade, grimper, emote. Clavier J1 = ZQSD + F G H (E emote), J2 = flèches + pavé 1 2 3 (pavé 0 emote). Manettes téléphone : `npm start` dans `serveur-manettes/`, puis scanner le QR code.
- **Emotes** : chaque perso a les siennes (Cosmo : Gangnam ; DuckBot : Six Seven, Radouan ; Banane Agent : Remontage, Ressort vide). E / pavé 0 ou rester accroupi pour danser, encore une fois pour changer. Sur le podium, gauche / droite ou B3.
- **Boss** :
  - **Ginger**, le chat de la cuisine, sort du pot de whey ;
  - **Aspiro**, l'aspirateur-robot du salon, sort de sous le canapé ;
  - on ne quitte pas leur pièce sans les avoir vaincus ;
  - on les blesse en leur sautant dessus (sur le bouton jaune d'Aspiro) ou en leur glissant dans le dos ;
  - ils regagnent 1 PV toutes les 45 s ;
  - chacun a sa musique et sa cinématique de K.O.
- **Règles** : compte à rebours jusqu'à l'aube, 3 cœurs (plus de cœurs = game over), fil de remontage qui rappelle le retardataire en coop, 11 clés à ramasser (+ 250 points chacune).
- **Fin de partie** :
  - victoire : podium à la sortie de la maison, avec les jouets qui dansent et les boss vaincus sur les marches restantes ;
  - l'écran de fin montre le score et le bilan des clés ramassées et oubliées, pièce par pièce.
- **Sons et musiques** : synthétisés par le code (`ToyAudio.cs`, `ToyAudioBoss.cs`). Un fichier posé dans `Resources/Audio/` remplace le son du même nom (voir [`docs/SONS.md`](docs/SONS.md)).
- **Caméra** : « diorama » Cinemachine sur rails, cinématiques de passage entre les pièces, zoom pendant les emotes.

## Derniers changements (branche `test/map-rahman-22`, décembre 2026)

- **Emotes** des persos en partie et sur le podium, avec le nom affiché au-dessus du jouet (29/12).
- **Fin de partie** :
  - podium de victoire ;
  - bilan des clés pièce par pièce, avec les points gagnés ;
  - flaques et clés oubliées cachées pendant le podium (26/12).
- **Clé K3 du couloir du bas** : elle était inatteignable dans le carton DONS, elle est maintenant posée dessus (26/12).
- **Aspiro** : combat aux mêmes règles que Ginger. On l'attaque par un saut sur son bouton ou une glissade dans le dos. Touché, il est sonné ; il se retourne avec un temps de retard et se soigne (25/12).
- **Ginger** : attaque par le dessus ou par derrière, soin toutes les 45 s, game over à 0 cœur (25/12).
- **Arènes de boss** : sortie bloquée tant que le boss n'est pas vaincu, cinématiques de K.O., musiques de boss (24/12).
- **Sons et musiques** de tout le jeu, synthétisés (22/12).
- **Écrans et intro** :
  - cinématique d'accroche ;
  - accueil avec bouton JOUER ;
  - menu des modes façon Fortnite ;
  - conseils pendant le chargement ;
  - corrections de playtest.
- **Bêta WebGL en ligne**, protégée par mot de passe.
- **Map de Rahman** intégrée et testée :
  - couloir du bas détaillé, piste de voitures ;
  - carton des dons fermé, à rabats ;
  - cuisinière, miroir, évier, lanterne ;
  - bac à jouets et peluches ;
  - pots du jardin.
  - L'aspirateur et la station du couloir du bas ont été retirés.
- **Jardin** : treillis à grimper, grappin sans « nage », caméra qui suit.
- **Caméra coop**, vue arrière dessus / dessous, manettes en ligne, logo, lobby en idle.
- **Lobby façon Fortnite**, tutoriel refait, apparition de Ginger comme dans le trailer.

Le détail technique est dans [`docs/PROTO25D-CAMERA-GAMEFEEL.md`](docs/PROTO25D-CAMERA-GAMEFEEL.md), et l'usage de l'IA dans [`docs/JOURNAL-IA.md`](docs/JOURNAL-IA.md).

## Documents

- [Cahier des charges de la borne Anatidae](docs/BORNE.md)
- [Consignes de la SAÉ](docs/CONSIGNES.md)
- [Moodboard : DA « Panique Mécanique »](docs/MOODBOARD.md)
- [Travail à plusieurs sur Unity](docs/TRAVAIL-EN-EQUIPE.md)
- [Level design des niveaux](docs/niveaux/)
- [Sons et musiques](docs/SONS.md)
- [Exploration gameplay SpeedRunners (en pause)](GAMEPLAY.md)
- [Figma](https://www.figma.com/design/3rvjvBiZXKNO3VvmX1LoER/SpeedRunners)

`CLAUDE.md` donne le contexte du projet à Claude Code : clonez le dépôt et lancez `claude` à la racine.
