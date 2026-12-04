# Le jardin au couchant (v1, 04/12/2026)

> Statut : **à valider par l'équipe**. Collection `JD_JARDIN` (X 59,62 → 75,5, couloir de jeu Y = 2,15), à la suite du salon.
> Fichier : `blender/derniereversionpourraf.blend`. Script rejouable : `blender/niveaux/build_jardin.py`.
> Gameplay : dictionnaire `JARDIN` de `blender/niveaux/rework_layout.py`. Rendus : `docs/niveaux/jardin/`.

## Parcours (≈ 19,5 m, ≈ 35 s, vérifié : aucun saut impossible, 7 doubles sauts)
Porte-fenêtre → pots → arrosoir → vélo (tremplin) → arroseur (danger) → cagette → composteur → poubelles → carton DONS
→ benne → nichoir → tablette haute → corniche (retour vers la gauche) → grappin de la gouttière → rebord → fenêtre (fin).

## Reste à faire
- Brancher la pièce dans Unity : ajouter `JD_Jardin` à `export_unity_proto25d.py`, `JARDIN` à `PIECES`, et la gérer dans `Proto25DReworkBuilder`.
- Le faux décor `SAL_Jardin_*` bouchait la porte-fenêtre : il est rangé et masqué dans `SAL_DECOR_PROVISOIRE_JARDIN`.
