# Serveur des manettes téléphone de OUT!

Ce serveur permet de jouer à OUT! jusqu'à 4 avec son téléphone comme manette, en scannant le QR code affiché par le jeu.

```
npm install
npm start          # port 8080 (ou PORT=xxxx npm start)
```

1. Lance le serveur sur le PC qui fait tourner le jeu.
2. La première fois, Windows demande d'autoriser Node sur le réseau : accepte pour le **réseau privé**.
3. Lance le jeu (Unity en mode Play, ou le build WebGL dans la borne locale). Il se connecte tout seul à `ws://localhost:8080` et affiche un **QR code** sur l'écran titre et dans les cases vides de la sélection.
4. Les joueurs scannent le QR code. Leur téléphone doit être sur le **même Wi-Fi** que le PC.
5. Chacun entre un pseudo de 3 lettres puis appuie sur un bouton pour rejoindre.

## En ligne, pour la bêta (18/12/2026)
La bêta WebGL est en https sur Vercel, qui ne peut pas garder de connexion WebSocket ouverte. Le même serveur tourne donc sur **Render** (offre gratuite), décrit par `render.yaml` à la racine du dépôt.
- **Mise en place (une fois)** : sur render.com, New > Blueprint, choisir le dépôt WS501D et la branche, puis valider. Le service s'appelle `out-manettes`, adresse attendue `https://out-manettes.onrender.com`. Si Render donne une autre adresse, la reporter dans `ManettesEnLigne` de `Proto25DBuilder.cs`, puis refaire le build.
- Le build WebGL écrit `window.outManettes` dans la page. Servie en **https**, la page fait passer le jeu par ce relais en `wss://`, et le QR code mène à la manette en ligne. Servie en **http** (borne locale), le jeu garde `localhost:8080`.
- En ligne, l'adresse publique vient de `RENDER_EXTERNAL_URL`. Un téléphone sans code n'est jamais versé dans la partie d'un autre, et on accepte au plus 200 parties à la fois. Un ping part toutes les 25 s pour garder les connexions.
- L'offre gratuite s'endort après 15 min sans connexion : la première partie met environ 1 min avant d'afficher le QR code. Le jeu réessaie tout seul toutes les 3 s.

## La manette (maquettes de Mathis, 17/12/2026)
La page reprend les 8 écrans de la page Figma « Manette Téléphone - Mathis ». Format paysage 844 × 390, police Bungee. Les images sont dans `public/img/`, la police dans `public/fonts/` (licence OFL).

| Écran | Quand | Ce qu'on fait |
|---|---|---|
| Rejoindre | à l'ouverture | code de la télé à 4 lettres (pré-rempli par le QR code `?r=`) |
| Choisis ton jouet | jeu sur le titre ou le choix du jouet | Clic, Kwak, Banane, Cosmo, puis PRÊT ! |
| Sors avant l'aube | prêt, en attente des autres | toucher l'écran pour partir |
| Manette | en jeu | ◀ ▶, GLISSE (bit 8), SAUT (B1), GRAPPIN (B2, à maintenir), GRIMPER (`y` = 1) ; cœurs, chrono lune → soleil, clés, pause |
| Panique | moins de 60 s ou 1 seul ♥ | même manette, bord rouge, chrono rouge |
| Touché ! | un ♥ de perdu | s'affiche 1,6 s |
| Pause | jeu en pause | reprendre, vibration et son, quitter |
| Le classement | fin, nom, scores | classement, nom de 3 lettres, manche suivante |

- Le téléphone vibre quand on rejoint et quand on prend un coup (réglable dans la pause).
- Aperçu d'un écran sans jeu : `/?demo={"s":"jeu","me":{"hp":2}}` (`"hit":1` pour l'écran Touché, `"panic":1` pour la panique).
- Si le jeu n'envoie pas de message `state` dans les 1,5 s (cas d'OUT! lite), la page passe directement à la manette. Le téléphone n'a plus de bouton BOOST (B3).

## Fonctionnement
- `server.js` sert la page `public/index.html` et le QR code (`/qr.png?r=CODE`).
- Il relaie en WebSocket (`/ws`) les commandes des téléphones vers le jeu, et les messages du jeu vers les téléphones.
- Chaque jeu connecté ouvre une **salle** avec un code de 4 lettres, si bien que plusieurs jeux peuvent partager le même serveur.

| Sens | Message |
|---|---|
| serveur → jeu | `{t:"room", code, url}`, `{t:"join", id, name}`, `{t:"in", id, x, y, b}`, `{t:"cmd", id, c, v}`, `{t:"leave", id}` |
| jeu → téléphone (via le serveur) | `{t:"slot", id, player, color, text}`, `{t:"buzz", id, ms, text}`, `{t:"state", id, …}` |

- `cmd` est une commande d'un écran du téléphone. `c` vaut :
  - `pick`, avec `v` = nom du perso dans le jeu ;
  - `ready`, `go`, `pause`, `resume`, `quit` ou `next` ;
  - `name`, avec `v` = 3 lettres ;
  - `son`, avec `v` = 0 ou 1.
- `state` est envoyé 5 fois par seconde par `ToyPhones`. La page en déduit l'écran à montrer. Champs :
  - `s` : `titre`, `persos`, `jeu`, `pause`, `fin`, `nom` ou `scores` ;
  - `me` : `{perso, hp, max, ready}` ;
  - `time`, `total`, `keys`, `keysTotal`, `panic`, `score`, `win` ;
  - `players` : `[{j, perso, ready, hp, out}]`.

- `b` est un masque de bits : 1 = B1, 2 = B2, 4 = B3, 8 = glissade. `x` et `y` vont de -1 à 1 (haut = positif), avec une zone morte de 20 %.
- `PUBLIC_URL=https://…` force l'adresse mise dans le QR code, par exemple quand le serveur tournera sur le site du jeu.

Côté Unity, le code se trouve dans `Assets/OUT/Scripts/OutPhones.cs` et `Assets/Plugin/OutPhones.jslib`.

**Proto 2,5D (11/12/2026)** : `Assets/Proto25D/Scripts/UI/ToyPhones.cs` branche le même serveur sur le proto. Le 1er téléphone pilote J1 et le 2e J2. Le QR code s'affiche sur l'écran titre et le choix du jouet. Pour tester sans mobile : `node faux-telephone.js TST 6`.

> Rappel du cahier des charges : sur la **borne MMI**, le jeu doit se jouer à 1 ou 2. Les manettes téléphone servent pour la **télé du hall**.
