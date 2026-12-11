# OUT! – Changements Lumières, ambiance et clés (Adam, 11/12/2026)

Branche : `feat/lumieres-ambiance` (PR vers `main`, fusionnée par Adam).
À lire **avant de tirer `main`** une fois la PR fusionnée.

---

## 1. Ce qui a changé (côté Adam)

### Ambiance par pièce (scène Lumières)
- Nouvel objet **`Lumieres_Ambiance`** dans `Proto25D_Couloir_Lumieres.unity`, avec deux scripts :
  - `Scripts/Lumieres/ToyAmbiance.cs` : une ambiance par pièce (chambre, couloir, couloir du bas, cuisine, salon) qui se fond quand on change de pièce. Il règle :
    - la lumière principale (`Lumieres_Soleil`) ;
    - la lumière ambiante et le brouillard ;
    - l'exposition, le contraste, les couleurs et le halo.
  - `Scripts/Lumieres/ToyAmbianceDetails.cs` :
    - rayons de lumière et poussières aux fenêtres et aux portes ;
    - reflets par pièce ;
    - feu de cheminée en particules ;
    - ciel d'aube derrière les fenêtres ;
    - vitres rendues transparentes.
  - `Scripts/Lumieres/RaiLumiere.shader` : shader des rayons, des poussières et du halo des clés.
- Tout est créé **à la volée** (en Play et en aperçu dans l'éditeur). **Rien n'est enregistré dans vos scènes.**
- Menu pour tout réappliquer : **Anatidae > Proto 2,5D > 10. Ambiance par pièce (scène Lumières)**.
- Lumières de la scène Lumières adoucies (plus de cercles de lumière au sol). La veilleuse étoile est désactivée.
- **Qualité automatique** (jeu compilé seulement) : si le jeu passe sous ~55 images/s, il coupe dans l'ordre les ombres de la lumière principale, l'occlusion ambiante, puis les reflets.

### Clé de remontage 3D
- Modèle : `Assets/Proto25D/Resources/Cles/Cle_Remontage.fbx`, avec ses matériaux `Cle_Or_*` et `Cle_Contour`. La source `.glb` est dans `blender/cles/`.
- Les 9 clés (3 par pièce) affichent la clé dorée à la place de la sphère verte, avec un **halo doré** et l'animation **`Collect`** au ramassage. Le ramassage et le compteur n'ont pas changé.

---

## 2. Ce qui est COMMUN (touche tout le monde)

| Fichier | Changement | Effet pour vous |
|---|---|---|
| `Assets/Settings/URP/OUT_URP_Renderer.asset` | **Occlusion ambiante (SSAO)** ajoutée (intensité 0,9, rayon 0,18 m, pleine résolution) | Les coins et contacts sont un peu plus sombres dans **toutes** les scènes. À couper dans le renderer si ça gêne un test. |
| `Assets/Proto25D/Scripts/Mechanisms/ToyKey.cs` (script de **Rahman**) | Affiche la clé 3D, le halo et l'animation de ramassage | Nouveaux réglages sur chaque clé : `tailleVisuel`, `halo`, `couleurHalo`, `tailleHalo`. La sphère reste la zone de détection, invisible. |
| `ProjectSettings/URPProjectSettings.asset` | Modifié automatiquement par Unity | Rien à faire. |

**Votre scène n'a pas été modifiée.** Ni la scène Jeu (Rafael) ni la scène Niveau (Rahman) ne changent. Les corrections de matériaux sont faites en jeu, sur des copies.

---

## 3. Ce que vous devez changer

### Rahman (Niveau / Blender)
1. **Vitres en « opaque »** : les matériaux de verre (`SAL_Verre`, `N3_Placard_Verre`…) ont une transparence de 13 à 22 %, mais arrivent dans Unity réglés en **Opaque** : les vitres deviennent des panneaux blancs.
   - Ce qu'il faut : les passer en **Surface Type = Transparent** (dans Unity, ou à l'export depuis Blender).
   - Le script d'Adam corrige ça en jeu en attendant.
2. **Ciels du dehors blancs** : le dégradé d'aube de `N3_Dehors_Ciel`, `SAL_Dehors_Ciel_Aube` et `CI_Dehors_Ciel` ne s'exporte pas (émission blanche pure).
   - Ce qu'il faut : **cuire le dégradé en texture** dans Blender.
   - Le script d'Adam met un dégradé en jeu en attendant.
3. **Bûches du feu** (`SAL_Feu_Buche_*`) presque blanches sous la lumière du feu : les foncer un peu (bois brun) fera ressortir les flammes.
4. **Commode noire à pois blancs** (chambre) : couleur voulue ? Sinon, la corriger.
5. **Flammes de la cheminée** : celles de Blender ne s'exportent pas (elles sont dans `BLENDER_ONLY`). Les flammes en jeu sont faites par `ToyAmbianceDetails` : inutile de les refaire.
6. Pour info : `ToyKey.cs` a été modifié (voir le tableau du § 2).

### Rafael (Jeu)
1. **Pilote automatique bloqué** dès l'étape « COULOIR 1/108 » (le bot reste vers x = 0,9, à l'étage). Ce n'est pas la lumière : le même blocage arrive avec tout l'éclairage coupé. C'est sûrement le point de départ qui a changé avec la nouvelle map.
2. Si un **texte de compteur ou un écran clignote trop blanc** : l'exposition est maintenant gérée par pièce dans `Lumieres_Ambiance`, en plus de `Volume_Diorama`. Prévenir Adam plutôt que de modifier `Volume_Diorama`.

### Tout le monde
- Après avoir tiré `main` : ouvrir les 3 scènes, puis lancer une fois **le menu 10** et Play.
- Ne pas toucher à `Lumieres_Ambiance` sans passer par Adam (c'est sa scène).

---

## 4. Où régler quoi (sélectionner `Lumieres_Ambiance`)

| Je veux… | Réglage |
|---|---|
| Une pièce plus claire ou plus sombre | `pieces` > la pièce > `exposition`, `soleilForce` |
| Des rayons de lumière plus ou moins visibles | `raisForce` |
| Un feu plus haut ou plus brillant | `flammesTaille`, `flammesForce` |
| Le ciel dehors | `cielLumiere`, `cielHorizon`, `cielMilieu`, `cielHaut` |
| Couper la qualité automatique | `qualiteAuto` |

---

## 5. Reste à faire
- [ ] **Build WebGL sur la borne** : vérifier la fluidité (non testable dans l'éditeur).
- [ ] Rahman : vitres en Transparent, ciels cuits en texture, bûches plus foncées.
- [ ] Rafael : point de départ du pilote automatique.
