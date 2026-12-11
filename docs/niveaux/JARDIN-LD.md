# Le jardin au couchant (v1, 04/12/2026)

> Statut : **à valider par l'équipe**. Collection `JD_JARDIN` (X 59,62 → 75,5, couloir de jeu Y = 2,15), à la suite du salon.
> Fichier : `blender/derniereversionpourraf.blend`. Script rejouable : `blender/niveaux/build_jardin.py`.
> Gameplay : dictionnaire `JARDIN` de `blender/niveaux/rework_layout.py`. Rendus : `docs/niveaux/jardin/`.

## Parcours (≈ 21 m, ≈ 40 s, vérifié par le bot : aucun saut impossible)
Porte-fenêtre → pots → arrosoir → **vélo couché (solide)** → tremplin (roue avant) → **arroseur (jet périodique)** → cagette → composteur → poubelles
→ carton DONS → **filet** → **benne** (+ pile de journaux) → nichoir → tablette haute → corniche (retour vers la gauche) → grappins G1/G2 → rebord de la fenêtre.
Une 2ᵉ route mène à l'allée du fond (clé K2) et revient par un second filet.

## Mécaniques ajoutées (11/12/2026)
- **Entrée** : la poignée de la porte-fenêtre du salon (levier x = 59,40, h 1,05) s'attrape en sautant depuis l'étagère (départ à x ≥ 58,85, simple ou double saut). Testé : poignée attrapée, porte ouverte, passage dans le jardin.
- **Point de reprise** `Reprise_JD` en x 59,80. À 0 PV Cosmo revient là avec ses PV (testé).
- **Vélo solide** (pas de Rigidbody, décor conservé) : pneu arrière (x 62,95–63,20, h 0,14) puis cadre (x 63,20–64,05, h 0,27) : il faut sauter dessus. La roue avant (x 64,05–64,40, h 0,24) est le lanceur : atterrissage vers x = 66,3.
- **Arroseur** (`JD_Arroseur_Tete`, x ≈ 65,25, derrière la voie) : jet de 1,4 s toutes les 3,4 s, en arc balistique sur la voie. Il ne blesse que si une goutte touche le joueur (1 PV max par jet, recharge 2 s). **Avertissement 0,8 s avant le jet** : la tête tremble et ça goutte (gouttes sans collision).
- **Pile de journaux** sur la benne (x 71,30–71,64, h 1,38) : marche pour atteindre l'étagère du nichoir (départ de saut tolérant).
- **Filet trampoline** entre le carton et la benne (x 70,84–71,26, fond du creux) : si on tombe, il renvoie sur la pile de journaux, ce qui évite le soft-lock. Un second filet (x 73,00–73,45, h 0,12) sert au retour de l'allée : on le saute à l'aller, on s'y tient au retour et il renvoie sur la benne (testé 3/3).
- **Grappins** : G1 crochet de la gouttière (66,72 ; 2,45), G2 entre la tablette et la corniche (69,30 ; 2,42, accroché au mur de la maison par un bras métallique et un anneau doré, `ToyProps.GrappleHook`). Clés : K1 (66,4) et K2 (74,9).

## Tests
Parcours complet rejoué par le bot dans la scène Niveau (35 étapes sur 36, la 36ᵉ étant le départ éloigné du bot). Montée vers la fenêtre (grappin de la gouttière puis rebord) : 10/10.

## Reste à faire
- Mécanique « grimper les fleurs » (variante de la fenêtre) et double parcours poubelles / fleurs.
- Relancer **Anatidae > Proto 2,5D > 2. Construire la scène** pour que tout soit dans les scènes (les ajouts ci-dessus sont dans `rework_layout.py`, les scripts `Scripts/Mechanisms/` et le builder).
- Le faux décor `SAL_Jardin_*` est rangé et masqué dans `SAL_DECOR_PROVISOIRE_JARDIN`.
