# OUT! – Changements Jardin, Blender et mécanismes (Rahman, 11/12/2026)

Branche : `feat/jardin-niveau` (PR vers `main`, fusionnée par Adam).
À lire **avant de tirer `main`** une fois la PR fusionnée. Détail du niveau : `docs/niveaux/JARDIN-LD.md`.

---

## 1. Ce qui a changé (côté Rahman)

### Le jardin est branché dans le proto (scène Niveau)
- Nouvelle pièce `JD_Jardin` (X 59,6 → 75,5, couloir de jeu Y = 2,15) à la suite du salon : `JD_Jardin.fbx` + `JD_Jardin_info.json` (LFS) et ses matériaux `JD_*`.
- Gameplay dans `blender/niveaux/rework_layout.py` (dictionnaire `JARDIN`), exporté par `export_rework_json.py` vers `Rework_Gameplay.json`, lu par `Proto25DReworkBuilder` (menu 2).
- Parcours : porte-fenêtre → pots → arrosoir → vélo → arroseur → cagette → composteur → poubelles → carton → filet → benne → nichoir → tablette → corniche → grappins G1/G2 → rebord de la fenêtre. Test du bot dans la vraie scène : 35 étapes sur 36 (la 36ᵉ est le départ éloigné du bot), montée vers la fenêtre 10/10.

### Mécanismes (`Scripts/Mechanisms/`, à moi)
- `ToyHazard.cs` : **jet périodique** de l'arroseur (1,4 s toutes les 3,4 s, arc de gouttes réaliste), **avertissement 0,8 s avant** (la tête tremble, ça goutte), dégât seulement si une goutte touche le joueur (1 PV max par jet).
- `ToyProps.cs` (nouveau) : pile de journaux, **filet trampoline**, crochet de grappin fixé au mur.
- Mécanismes ajoutés au builder : filets (deux, dont un qui évite le soft-lock du creux et de l'allée), vélo solide (sauter dessus), point de reprise `Reprise_JD`, crochet visible pour G2.
- **Pas de zone d'arrivée** pour l'instant (voir § 3).

### Blender (`derniereversionpourraf.blend` et exports `Map/`)
- **Vitres** (`SAL_Verre`, `N3_Placard_Verre`, `N3_Verre`, `N3_Four_Verre_Fume`, `M_Vitre`, `JD_Lanterne_Vitre_Ambre`) : mode « Blended » (transparence 13 à 28 % conservée).
- **Ciels du dehors** (`SAL_Ciel_Aube`, `N3_Ciel_Aube_Rework`, `JD_Ciel_Crepuscule`) : dégradé **cuit en texture** (UV + image intégrée au `.blend`), il s'exporte donc en FBX.
- **Bûches du feu** (`SAL_Feu_Buche_Carbonisee`) : brun foncé comme valeur d'export (l'aspect animé dans Blender est inchangé).
- Les 6 FBX (`N1_Chambre`, `N2_Couloir`, `CI_CouloirInf`, `N3_Cuisine`, `SAL_Salon`, `JD_Jardin`) sont ré-exportés depuis `derniereversionpourraf.blend` (même nombre de lumières par pièce qu'avant).
- Commode « noire à pois blancs » : introuvable dans Blender (celle de la chambre est en sarcelle uni). Hypothèse : ce sont les poussières de lumière de `ToyAmbianceDetails`, à vérifier en jeu.

---

## 2. Ce qui est COMMUN (touche tout le monde)

| Fichier | Changement | Effet pour vous |
|---|---|---|
| `Assets/Proto25D/Map/*.fbx` et `*_info.json` (6 pièces) | Ré-exportés | Réimport de 10 à 30 min la première fois |
| `Assets/Proto25D/Proto25D_Couloir_Niveau.unity` | Reconstruite avec le jardin | Scène du Niveau uniquement |
| `Editor/Proto25DBuilder.cs`, `Editor/Proto25DReworkBuilder.cs` | Gèrent `JD_Jardin` | Le menu 2 reconstruit aussi le jardin |
| `blender/derniereversionpourraf.blend` (LFS, ~52 Mo) | Vitres, ciels, bûches | Faire `git lfs pull` |

**Les scènes Jeu et Lumières n'ont pas été modifiées.**
`Proto25DCameraRigBuilder.cs` n'est volontairement pas touché (scène de Rafael).

---

## 3. Ce que vous devez changer

### Rafael (Jeu / caméra)
1. **Rail de caméra jusqu'au bout du jardin.** Le rail « Maison » s'arrête à la fin du salon (x = 59,5). Dans `Proto25DCameraRigBuilder.cs`, prendre la fin de rail dans `JD_Jardin_info.json` (`bounds_x[1]`, x = 75,5) quand il existe, sinon dans `SAL_Salon_info.json`. À vérifier en Play : au fond du jardin (x ≈ 69), l'écran m'a montré du ciel seulement, sans doute le rail trop court.
2. **Zone d'arrivée et cinématique de fin** : elles ne sont pas faites. Le mur du fond est à x = 75,58, la fenêtre allumée à x ≈ 67,95. À décider ensemble où le niveau se termine, puis créer la zone (un script par fonctionnalité).
3. **Pilote automatique** (menu 5) : vérifier qu'il traverse le salon puis le jardin. Mon bot d'essai a joué le jardin seul.

### Adam (Lumières)
1. **Ambiance « jardin »** : `ToyAmbiance` n'a que chambre, couloir, couloir du bas, cuisine et salon. Ajouter le jardin (X 59,6 → 75,5, coucher de soleil, 10 lumières dans `JD_Jardin_info.json`, fenêtre allumée et lanterne ambre).
2. **Vitres et ciels** : ils arrivent maintenant corrects depuis Blender (vitres en Blended, ciels en texture). Vérifier si les corrections faites en jeu par `ToyAmbianceDetails` sont encore utiles, ou si elles s'ajoutent (risque de double effet).
3. **Bûches du feu** : elles sont maintenant brunes ; régler le rendu du feu si besoin.
4. **Commode noire à pois blancs** : voir l'hypothèse des poussières (§ 1).

### Tout le monde
- Après avoir tiré `main` : ouvrir les 3 scènes, lancer **le menu 10** (ambiance), puis Play. Si l'éclairage d'Adam n'apparaît pas, fermer et rouvrir les 3 scènes : Unity peut garder en mémoire une ancienne version de la scène Lumières.
- **Menu 2 (« Construire la scène »)** : il réécrit les 3 scènes. Après l'avoir lancé, ne garder que la scène Niveau (`git checkout -- <scène>` pour Jeu et Lumières), sinon l'objet `Lumieres_Ambiance` d'Adam disparaît.
- Ne pas commiter les matériaux, `.controller`, `OUT_URP.asset` et `ProjectSettings` que Unity réimporte tout seul, ni les `.mat.meta` dont seules les fins de ligne changent.

---

## 4. Reste à faire (Rahman)
- [ ] Mécanique « grimper les fleurs » et double parcours poubelles / fleurs.
- [x] Vérifier à l'œil le crochet du grappin G2 en jeu (17/12, Adam : il accroche depuis la corniche et mène à la tablette haute).
- [x] Échec aléatoire du vélo (roue avant) : fait le 17/12 par Adam (`ToyLauncher.failChance` = 0,3, la roue s'écrase et tremble, petit saut mou).
- [ ] Saut long du salon et braises (avec Rafael).
