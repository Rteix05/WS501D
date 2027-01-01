# Sons et musiques d'OUT! : origine (30/12/2026)

> **Sons de la première map (niveau 1 : la maison, de la chambre au jardin).**

**Les fichiers de `unity/anatidae-toolkit/Assets/Proto25D/Resources/Audio/` sont créés pour OUT!**, à la demande d'Adam. Il y a deux exceptions : la voix du décompte (ElevenLabs) et **les sons de Ginger**. Le 30/12, Adam a préféré les vrais enregistrements de chat en colère à la version synthétisée.

| Fichiers | Origine |
|---|---|
| `musique_lobby`, `musique_nappe`, `musique_poursuite`, `musique_boss_ginger`, `musique_boss_aspiro` | **Composées pour le jeu** (électro façon « run game » / Beat Motion, thème d'OUT! en ré mineur). Tout est synthétisé note par note (kick, clap, charleys, basse, supersaw, plucks, montées), sans échantillon. Script `edm.py`. |
| Tous les autres bruitages (aspirateur, impacts, pas, whooshes, grappin, horloges, cœur, réveil, alarme, clés, fanfares, ambiances des pièces…) | **Synthétisés** (`sfx.py`) : moteurs électriques (harmoniques et turbine), corps qui résonnent (métal, bois, plastique, cloches), souffles balayés, grillons, crépitements de feu, cuivres synthétiques. Fanfares et « wah-wah » composés pour le jeu. |
| `obj_*` (sons des objets de la map), `gameover` | **Synthétisés** (`objets.py`, 30/12) : gouttes, feu, pendule, frigo, lave-linge, marmite, plaque, radiateur, arroseur, téléphone qui vibre ; coup sourd et cuivres graves du game over. |
| `voix_3`, `voix_2`, `voix_1`, `voix_run`, `voix_gameover` | Voix générée avec **ElevenLabs** (voix « Caelan - V3 Cinematic Titan », modèle eleven_v3), baissée de 2 demi-tons et ralentie. |

## Méthode (calage sur les anciens sons)
Du 29/12 au 30/12, le jeu utilisait des enregistrements libres (Freesound, Kenney) et des musiques de Kevin MacLeod. Pour garder le même ressenti en jeu, chaque bruitage synthétisé a été **calé sur l'ancien son du même nom** :
- même durée ;
- même courbe de volume (attaque, chute, rythme) ;
- même équilibre grave/aigu (égaliseur fixe en tiers d'octave).

Le son lui-même est fabriqué de zéro. Le score de timbre (corrélation des spectres en tiers d'octave, 1 = identique) va de 0,78 à 1,00, avec une médiane de 0,97. Les boucles (ambiances, moteur d'Aspiro) sont fondues pour tourner sans couture.

Les anciens fichiers ne sont plus dans le jeu. Les musiques des boss ne reprennent pas les morceaux de Kevin MacLeod : ce sont de nouvelles compositions dans la même énergie.

Les scripts (`edm.py`, `chat.py`, `sfx.py`) sont gardés hors du dépôt. On peut les y ajouter si l'équipe veut régénérer ou retoucher les sons.

## Sons de Ginger : vrais enregistrements (Freesound)

Ils ont été coupés, normalisés et passés en mono, ce que CC0 et CC BY permettent. Une version synthétisée (`chat.py`) a été essayée puis écartée le 30/12.

| Fichier | Source | Auteur | Licence |
|---|---|---|---|
| `chat_miaou` | [Cat Screams](https://freesound.org/people/StormMiguel/sounds/191938/) | StormMiguel | CC0 |
| `chat_mrrp` | [Cat Howl/Growl (2)](https://freesound.org/s/546030/) | RICHERlandTV | CC BY 4.0 |
| `chat_ronron` | [Cat Howl/Growl (2)](https://freesound.org/s/546030/) (grondement sourd en boucle) | RICHERlandTV | CC BY 4.0 |
| `chat_aie` | [cat screech.wav](https://freesound.org/people/red3zzz/sounds/131262/) | red3zzz | CC0 |
| `chat_ko` | [Cat scream](https://freesound.org/s/766726/) | Sadiquecat | CC0 |
| `chat_feule` | [HIS_hissing_cat_snake.wav](https://freesound.org/s/447636/) | CrownieYT | CC0 |
| `chat_grogne` | [angry cat.wav](https://freesound.org/people/urmumsacow/sounds/49784/) | urmumsacow | CC0 |
| `chat_griffe` | [11_Cat, scratch.wav](https://freesound.org/people/16GPanskaZlochova_Eliska/sounds/496273/) | 16GPanskaZlochova_Eliska | CC0 |
| `miaou` | [Cat, Screaming, A.wav](https://freesound.org/people/InspectorJ/sounds/415209/) | InspectorJ | CC BY 4.0 |

### À citer dans les crédits du jeu ou du site (CC BY)
- « Cat Howl/Growl (2) » par RICHERlandTV (https://freesound.org/s/546030/), CC BY 4.0
- « Cat, Screaming, A.wav » par InspectorJ (https://freesound.org/people/InspectorJ/sounds/415209/), CC BY 4.0
