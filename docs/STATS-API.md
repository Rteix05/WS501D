# API de stats d'OUT!

Le jeu envoie ses événements au site, le site les agrège et les affiche (bloc « Ils ont couru » de la page d'accueil).

## Mise en place (une fois)
1. Choisir une clé (32 caractères au hasard) et la mettre dans la variable `STATS_API_KEY` :
   - en local : dans `.env.local` (le fichier n'est pas versionné) ;
   - sur Vercel : projet `out-site` → Settings → Environment Variables (Production), puis redéployer.
2. La table `game_events` est créée par la migration `20261229100000_game_events`, appliquée au déploiement (`vercel.json`).
3. Sans `STATS_API_KEY`, `POST /api/events` répond 503 : l'API reste fermée.

La clé est dans le build WebGL, donc lisible par un joueur curieux. Elle écarte le spam banal. Ne jamais mettre autre chose derrière.

## POST /api/events
En-têtes : `content-type: application/json` et `x-api-key: <clé>`. Corps de 2 Ko maximum, 60 envois par minute et par adresse.

Partie terminée (à envoyer une fois, à la fin de la partie, victoire, défaite ou abandon) :
```json
{ "type": "partie_terminee", "session": "k3x9-2026-aq81", "toy": "cosmo", "mode": "Coop",
  "players": 3, "outcome": "victoire", "pseudo": "Rahman", "score": 4200, "durationS": 312 }
```
Pièce terminée (à chaque passage de pièce, avec le même `session`) :
```json
{ "type": "piece_terminee", "session": "k3x9-2026-aq81", "toy": "cosmo", "mode": "Coop",
  "players": 3, "room": "Cuisine", "outcome": "victoire", "durationS": 95 }
```
- `toy` : `clic`, `kwak` (ou `duckbot`), `cosmo`, `banana` (ou `banane`).
- `mode` : `Solo`, `Coop`, `OUT!`. `players` : 1 à 4.
- `room` : `Chambre`, `Couloir`, `Couloir d'en bas`, `Cuisine`, `Salon`, `Jardin`.
- `outcome` : `victoire`, `defaite`, `abandon`. Obligatoire pour `partie_terminee`. Pour `piece_terminee`, `defaite`/`abandon` veut dire « on s'est arrêté dans cette pièce ».
- `session` : 8 à 64 caractères (lettres, chiffres, `-`, `_`), tiré au hasard au début de la partie.
- `pseudo` (24 caractères max) et `score` : seulement pour `partie_terminee`, pour le classement.
- `grapples` (0 à 100000) et `phones` (0 à 8) : facultatifs, pour `partie_terminee`. Coups de grappin pendant la partie, et téléphones-manettes connectés.

Combat de boss (une seule fois par boss et par partie, quand le combat se termine : le jeu compte lui-même les tentatives) :
```json
{ "type": "boss_termine", "session": "k3x9-2026-aq81", "toy": "cosmo", "mode": "Solo",
  "players": 1, "room": "Ginger", "outcome": "victoire", "attempts": 3, "durationS": 120 }
```
- `room` : `Ginger` ou `Aspiro`. `attempts` obligatoire (1 à 99). `outcome` : `victoire` (boss battu), `defaite` ou `abandon`.
- Même règle de doublon : un seul `boss_termine` par session et par boss.

Réponses : `201` enregistré, `200` déjà reçu (doublon sur session + type + pièce, sans danger de renvoyer), `401` clé invalide, `422` données invalides (le message dit lesquelles), `429` trop d'envois, `503` API non configurée.

## GET /api/stats
Public, sans clé, mis en cache 30 s. Renvoie : totaux et parties par jour (14 jours), joueurs par partie, modes, jouets, durée moyenne, taux de victoire, top 10, par pièce : terminée, temps moyen, arrêts, et `bosses` (combats, victoires, tentatives moyennes) et `tools` (grappins par partie, téléphones par partie).

## Côté Unity (à brancher avec Rafael)
```csharp
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public static class OutStats
{
    const string Url = "https://out-site.vercel.app/api/events";
    const string Key = "LA_CLE";                       // la même que STATS_API_KEY
    public static readonly string Session = System.Guid.NewGuid().ToString("N").Substring(0, 16);

    public static void Send(MonoBehaviour host, string json) => host.StartCoroutine(Post(json));

    static IEnumerator Post(string json)
    {
        using var req = new UnityWebRequest(Url, "POST");
        req.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.SetRequestHeader("x-api-key", Key);
        yield return req.SendWebRequest();            // une erreur est ignorée : le jeu ne doit jamais planter pour ça
    }
}
// Fin de partie : OutStats.Send(this, $"{{\"type\":\"partie_terminee\",\"session\":\"{OutStats.Session}\",\"toy\":\"cosmo\",\"mode\":\"Coop\",\"players\":3,\"outcome\":\"victoire\",\"pseudo\":\"Rahman\",\"score\":4200,\"durationS\":312}}");
```
Prévoir une nouvelle `Session` à chaque nouvelle partie (sinon les parties suivantes sont vues comme des doublons).
