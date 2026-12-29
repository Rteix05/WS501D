# Stats du jeu : ce que Rafael doit brancher dans Unity

Le site (`out-site.vercel.app`) a une API qui reçoit les événements du jeu et les affiche (page d'accueil et back-office `/admin/stats`). **Le site est prêt et en ligne.** Il manque seulement l'envoi côté jeu. Rien n'arrive tant que ce n'est pas branché.

Le détail complet de l'API est dans `docs/STATS-API.md`. Ce fichier-ci résume ce qu'il faut faire dans le jeu.

## À faire, dans l'ordre

1. **Créer le script `OutStats.cs`** (code plus bas) dans `Assets/Proto25D/Scripts/`.
2. **Mettre la clé d'API** dans un fichier à part, **jamais dans le dépôt** :
   - créer `Assets/Proto25D/Resources/OutStatsKey.txt` avec la clé seule sur une ligne (Rahman te la donne en privé) ;
   - ajouter `unity/anatidae-toolkit/Assets/Proto25D/Resources/OutStatsKey*` au `.gitignore` ;
   - sans ce fichier, `OutStats` n'envoie rien et le jeu marche normalement (utile pour les autres sur leur machine).
3. **Brancher les trois événements** aux endroits indiqués plus bas.
4. **Faire une nouvelle build WebGL** et la mettre en ligne. La bêta actuelle n'envoie rien.
5. **Tester** : jouer une partie en WebGL, puis ouvrir `https://out-site.vercel.app/api/stats`. Le compteur `games.total` doit passer à 1.

La clé sera lisible dans le build WebGL : elle écarte le spam, elle ne protège pas contre quelqu'un de motivé. Ne rien mettre d'autre derrière.

## Règles à respecter

- **Un nouvel identifiant de partie à chaque nouvelle partie** (`OutStats.NouvellePartie()` au lancement d'une partie). Le site ignore un événement déjà reçu pour la même `session`, le même type et la même pièce : sans nouvel identifiant, les parties suivantes sont prises pour des doublons.
- **Un seul `partie_terminee` par partie.** Un seul `boss_termine` par boss et par partie. Un seul `piece_terminee` par pièce et par partie.
- **Une erreur d'envoi ne doit jamais gêner le jeu** : pas d'exception, pas d'attente. `OutStats` ignore les erreurs.
- Ne pas envoyer en démo ni pendant le tutoriel (`ToyDemo.Active`, tutoriel) : ça fausserait les chiffres.

## Les trois événements

Champs communs : `session`, `toy`, `mode`, `players`.
- `toy` : `cosmo`, `duckbot` (le site le range avec `kwak`), `banana` ou `banane`. `clic` aussi, mais il est « en travaux ».
- `mode` : `Solo`, `Coop` ou `OUT!`. Dans le jeu, c'est `ToyPartyManager.Mode` (`Solo`, `Coop`, `OutVersus`) : `OutVersus` s'envoie `OUT!`.
- `players` : nombre de joueurs, de 1 à 4.

### 1. `partie_terminee` : à la fin de chaque partie
Où : dans `ToyScreens.CheckEnd()` (`Scripts/UI/ToyScreens.cs`), au moment où le jeu passe à `Screen.Fin`. On y connaît `won`, `score` et `remaining`.

| Champ | Valeur |
|---|---|
| `outcome` | `victoire` si `won`, sinon `defaite` (le temps est écoulé). `abandon` si le joueur quitte la partie par le menu pause ou après 60 s d'inactivité. |
| `score` | `score` de `CheckEnd()` |
| `durationS` | `hud.totalSeconds - ToyHud.Remaining` (même calcul que `ToyEcransDefaite`) |
| `pseudo` | le nom saisi sur l'écran de fin (`savedName`, dans `Send()`), sinon rien |
| `grapples` | nombre de coups de grappin de la partie (facultatif) |
| `phones` | nombre de téléphones connectés (facultatif) |

Attention : le pseudo n'existe qu'après la saisie du nom. Comme un seul événement par partie est accepté, envoie-le **quand le nom est validé** (dans `Send()`), et au pire à la sortie de l'écran de fin sans pseudo. Ne l'envoie pas deux fois.

Pour les compteurs facultatifs :
- `grapples` : incrémenter un compteur quand un joueur lance son grappin (`Proto25DPlayer`, là où `grappling` passe à vrai). Le remettre à zéro à chaque partie.
- `phones` : compter les `Slots[i].Connected` dans `ToyPhones` au moment de l'envoi.

### 2. `piece_terminee` : à chaque passage de pièce
Où : à la fin d'une cinématique de passage (`ToyRoomTransition`). Pièces acceptées : `Chambre`, `Couloir`, `Couloir d'en bas`, `Cuisine`, `Salon`, `Jardin` (avec ces accents et cette casse).

| Champ | Valeur |
|---|---|
| `room` | la pièce qu'on vient de **terminer** |
| `outcome` | `victoire` quand on la passe. Si la partie s'arrête dans cette pièce (temps écoulé, abandon), envoyer `defaite` ou `abandon` pour cette pièce : c'est ce qui alimente « Où l'on abandonne ». |
| `durationS` | secondes passées dans la pièce |

### 3. `boss_termine` : à la fin de chaque combat de boss
Où : `ToyBoss` (`Scripts/Boss/ToyBoss.cs`), quand l'état passe à `State.Vaincu` (victoire), et quand le combat se termine sans victoire (temps écoulé ou abandon).

| Champ | Valeur |
|---|---|
| `room` | `Ginger` ou `Aspiro` |
| `outcome` | `victoire` (boss battu), `defaite` ou `abandon` |
| `attempts` | nombre de tentatives avant la fin, de 1 à 99. Compter les fois où l'équipe est « attrapée » ou retombe au repos, +1 pour la tentative en cours. Au minimum 1. |
| `durationS` | durée du combat (facultatif) |

## Le script `OutStats.cs`

```csharp
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// Envoie les statistiques de jeu au site (voir docs/STATS-API-RAFAEL.md). Sans clé, ne fait rien.
public static class OutStats
{
    const string Url = "https://out-site.vercel.app/api/events";

    static string key;
    static bool keyLue;
    public static string Session { get; private set; } = Guid16();

    static string Guid16() => System.Guid.NewGuid().ToString("N").Substring(0, 16);

    /// À appeler au lancement de chaque nouvelle partie.
    public static void NouvellePartie() => Session = Guid16();

    static string Cle()
    {
        if (!keyLue) { keyLue = true; var t = Resources.Load<TextAsset>("OutStatsKey"); key = t ? t.text.Trim() : null; }
        return key;
    }

    static string Js(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");

    /// Envoie un événement. `champs` : paires JSON déjà formées, par exemple "\"room\":\"Cuisine\"".
    public static void Envoyer(MonoBehaviour hote, string type, string toy, string mode, int joueurs, params string[] champs)
    {
        if (string.IsNullOrEmpty(Cle()) || !hote) return;
        var sb = new StringBuilder("{");
        sb.Append($"\"type\":\"{type}\",\"session\":\"{Session}\",\"toy\":\"{Js(toy)}\",\"mode\":\"{Js(mode)}\",\"players\":{Mathf.Clamp(joueurs, 1, 4)}");
        foreach (var c in champs) sb.Append(',').Append(c);
        sb.Append('}');
        hote.StartCoroutine(Poster(sb.ToString()));
    }

    static IEnumerator Poster(string json)
    {
        using var req = new UnityWebRequest(Url, "POST");
        req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.SetRequestHeader("x-api-key", Cle());
        req.timeout = 8;
        yield return req.SendWebRequest();   // une erreur est ignorée : le jeu ne doit jamais gêner pour ça
    }

    // aides pour écrire les champs
    public static string Texte(string nom, string v) => $"\"{nom}\":\"{Js(v)}\"";
    public static string Entier(string nom, int v) => $"\"{nom}\":{v}";
}
```

Exemples d'appel :

```csharp
// fin de partie, après la saisie du nom (ToyScreens.Send)
OutStats.Envoyer(this, "partie_terminee", toyId, modeTexte, nbJoueurs,
    OutStats.Texte("outcome", won ? "victoire" : "defaite"),
    OutStats.Texte("pseudo", savedName),
    OutStats.Entier("score", score),
    OutStats.Entier("durationS", Mathf.RoundToInt(hud.totalSeconds - ToyHud.Remaining)),
    OutStats.Entier("grapples", nbGrappins),
    OutStats.Entier("phones", nbTelephones));

// pièce terminée
OutStats.Envoyer(this, "piece_terminee", toyId, modeTexte, nbJoueurs,
    OutStats.Texte("room", "Cuisine"), OutStats.Texte("outcome", "victoire"),
    OutStats.Entier("durationS", secondesDansLaPiece));

// boss terminé
OutStats.Envoyer(this, "boss_termine", toyId, modeTexte, nbJoueurs,
    OutStats.Texte("room", "Ginger"), OutStats.Texte("outcome", "victoire"),
    OutStats.Entier("attempts", tentatives), OutStats.Entier("durationS", secondes));
```

Les noms des variables (`toyId`, `modeTexte`, `nbJoueurs`, `nbGrappins`, `nbTelephones`, `secondesDansLaPiece`, `tentatives`) sont à adapter à ton code : je ne les ai pas cherchés dans le jeu, seulement les endroits où brancher.

## Réponses de l'API (à regarder dans la console du navigateur pour déboguer)

| Code | Sens |
|---|---|
| 201 | enregistré |
| 200 | déjà reçu (doublon) |
| 401 | clé invalide ou absente |
| 422 | données invalides : le message dit lesquelles (pièce inconnue, `attempts` manquant, etc.) |
| 429 | trop d'envois (60 par minute et par adresse) |
| 503 | clé non configurée côté site |

Pour voir une erreur pendant le développement, remplacer la dernière ligne de `Poster` par `yield return req.SendWebRequest(); if (req.result != UnityWebRequest.Result.Success) Debug.Log("OutStats : " + req.responseCode + " " + req.downloadHandler.text);`.
