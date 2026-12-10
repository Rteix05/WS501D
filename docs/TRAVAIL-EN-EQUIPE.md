# Travailler à plusieurs sur Unity sans conflit

Mis en place le 10/12/2026. À lire par tout le groupe (et leurs Claude).

## 1. Une seule copie du projet : celle du dépôt

Le projet Unity est **`unity/anatidae-toolkit/`** dans le dépôt WSA501D. On l'ouvre directement depuis là, avec Unity **6000.0.40f1** :
Unity Hub > *Add* > *Add project from disk* > `WSA501D/unity/anatidae-toolkit`.

L'ancienne copie `Desktop/anatidae-toolkit` n'est plus utilisée. Elle a été renommée en `anatidae-toolkit_ANCIENNE_COPIE` et gardée pour ses sauvegardes de map. On ne copie plus rien à la main entre deux dossiers.

## 2. Réglage Git, une fois par poste

Depuis la racine du dépôt :

```
powershell -ExecutionPolicy Bypass -File outils/config-git-unity.ps1     (Windows)
sh outils/config-git-unity.sh                                            (Mac)
```

- **Git LFS** : les `.blend`, `.fbx`, `.glb` et `.gltf` sont stockés à part (voir `.gitattributes`). Sans LFS, ces fichiers arrivent comme de petits fichiers texte « pointeurs » et Blender ou Unity ne peuvent pas les ouvrir.
- **UnityYAMLMerge** : l'outil de fusion de Unity est branché sur les scènes, prefabs et assets. Quand deux personnes ont modifié des objets *différents* d'une même scène, Git fusionne souvent tout seul.

## 3. La scène du proto est découpée en 3

| Scène | Contenu | Responsable |
|---|---|---|
| `Proto25D_Couloir.unity` | **Jeu** : Cosmo, caméra Cinemachine, systèmes (`OUT_Systemes`), chargeur | **Adam** (gameplay, game feel, caméra) |
| `Proto25D_Couloir_Niveau.unity` | **Niveau** : décor des pièces (`Map_*`), collisions, boosts, mécanismes (`Gameplay_Maison_RDC`), passage de porte, points de grappin | **Rahman** (maison Blender, level design) |
| `Proto25D_Couloir_Lumieres.unity` | **Lumières** des pièces + ambiance globale (couleur ambiante, Volume de la scène Jeu) | **Rafael** (éclairage, ambiance), qui fusionne aussi les branches dans `main` |

Le responsable est le seul à modifier sa scène. Si quelqu'un d'autre a besoin d'y changer quelque chose, il le demande au responsable, ou bien il le prévient et attend son accord avant de la prendre. Les scripts (`.cs`) suivent la même logique : `Scripts/` et `Scripts/Camera/` pour Adam, `Scripts/Mechanisms/` et les exports Blender (`Map/`) pour Rahman, `Editor/Proto25DLighting.cs` pour Rafael.

- En ouvrant `Proto25D_Couloir`, Unity ouvre aussi les deux autres (menu *Anatidae > Proto 2,5D > Ouvrir les 3 scènes*). Le bouton Play marche comme avant.
- Le **build WebGL** (menu 4) fusionne les 3 scènes dans une copie temporaire (`Assets/Proto25D/_Build/`, ignorée par Git). Le jeu livré est donc le même qu'avant.
- **Unity n'enregistre pas les liens d'une scène à l'autre.** Un objet du Jeu ne peut pas pointer vers un objet du Niveau dans l'Inspector : le lien disparaît à l'enregistrement. Pour ça, il faut chercher l'objet au lancement (`FindObjectsByType`, `GameObject.Find`) ou ranger les deux objets dans la même scène. Exemple : les points de grappin sont dans le Niveau (`Points_Grappin`, composant `ToyGrappleList`), qui les donne aux joueurs.
- *Anatidae > Proto 2,5D > 2. Construire la scène* reconstruit tout puis redécoupe automatiquement (menu 9).
- Pour un nouvel objet racine, c'est son **préfixe** qui décide de sa scène au découpage : `Map_`, `Col_`, `MECA_`, `Boost_`, `Gameplay_`, `Passage_` vont au Niveau, `Lumieres` aux Lumières, le reste au Jeu (`Proto25DSceneSplit.cs`).
- L'ambiance globale (couleur ambiante, Volume) reste dans la scène de Jeu, car Unity prend l'éclairage global de la scène active.

## 4. Règles d'équipe

1. **Une branche par fonctionnalité**, courte (1 à 3 jours) : `feat/grappin`, `feat/ui-score`…
   Avant de commencer et avant de pousser : `git pull origin main`.
2. **Une scène = son responsable** (tableau ci-dessus). Pour toucher à la scène d'un autre ou à `ProjectSettings/`, on prévient d'abord sur Discord.
3. **Pour essayer des choses**, on fait sa propre scène bac à sable (`Sandbox_Prenom.unity`), sans la mettre dans `main`.
4. **Le code** : un script par fonctionnalité, dans son dossier. On évite de grossir les gros scripts partagés (`Proto25DPlayer.cs`) : on ajoute plutôt un composant à côté. Les valeurs à régler vont dans un ScriptableObject (`Tuning_CURRENT.asset`).
5. **Avant de fusionner dans `main`** : ça compile, la console n'a pas d'erreur et on a fait un tour complet en Play. Une fonctionnalité pas finie se met derrière un booléen désactivé.
6. **Conflit sur une scène malgré tout** : on ne fusionne pas le YAML à la main. On garde une version (`git checkout --theirs <fichier>` ou `--ours`) et on refait l'autre modification dans Unity.
7. **Fichiers à ne jamais commiter** : `Library/`, `Temp/`, `Logs/`, `UserSettings/`, les `.blend1`, les captures et tests du proto (déjà dans `.gitignore`).
