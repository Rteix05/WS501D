# Bande-annonce d'avancement OUT! (22/11/2026)

Vidéo finale : `docs/trailer/OUT_bande-annonce_avancement.mp4` (30 s, 1920×1080, 24 i/s).

## Refaire la vidéo
On ne lance **jamais** ces scripts dans la session multijoueur ouverte. On travaille sur une copie (`Fichier > Enregistrer une copie`).

```bash
B="C:/Program Files/Blender Foundation/Blender 5.1/blender.exe"
PY="C:/Program Files/Blender Foundation/Blender 5.1/5.1/python/bin/python.exe"   # Python avec numpy
# 1. construire la scène (importe les 4 GLB de blender/, anime tout, sauve un .blend)
"$B" -b copie_session.blend -P build_trailer.py -- trailer.blend
# 2. rendu (~1 h 45 sur RTX 3050) : chambre en mode léger, puis couloir
"$B" -b trailer.blend -P render_full.py -- 1 573 frames leger
"$B" -b trailer.blend -P render_full.py -- 574 721 frames
# 3. positions des persos à l'écran (pour les étiquettes de nom)
"$B" -b trailer.blend -P export_screen.py -- screen.json
# 4. musique, habillage, montage
"$PY" music.py trailer.wav
python compose.py frames screen.json <dossier_polices> final     # Bungee-Regular.ttf + Archivo.ttf
ffmpeg -framerate 24 -i final/c%04d.png -i trailer.wav -c:v libx264 -pix_fmt yuv420p -crf 18 -c:a aac -b:a 192k -shortest OUT.mp4
```

Polices (Google Fonts, licence OFL) : `ofl/bungee/Bungee-Regular.ttf` et `ofl/archivo/Archivo[wdth,wght].ttf`.

## Découpage (images à 24 i/s)
| Plan | Images | Contenu |
|---|---|---|
| 1 | 1–84 | Duck, Cosmo et Agent Banane sortent du bac à jouets |
| 2 | 85–161 | les yeux de l'aspirateur s'allument, il fonce ; gros plan panique |
| 3 | 162–221 | **double saut** sur les briques (pulvérisées), souffle de poussière, **glissade** sous les dominos |
| 4 | 222–273 | sous le lit : voiture RC et boîte éjectées, coup de balai esquivé en glissant |
| 5 | 274–332 | **grappin** sur le mobile d'avions, toupie de l'aspirateur dans le cartable |
| 6 | 333–473 | aspiration ; le **carton DONS** est aspiré et tombe sur l'aspirateur (BOUM, étoiles KO) |
| 7 | 474–573 | emotes sur le carton : Gangnam (Cosmo), SixSeven (Duck), toupie sautée (Banane) |
| 8 | 574–721 | écran de fin dans le couloir : course au ralenti, aspirateur derrière, logo OUT! |

## Réglages faits dans la copie (pas dans la session partagée)
- Masqués au rendu : `40_GAMEPLAY_PLATEFORMES`, `50_GAMEPLAY_MECANISMES`, `60_LD_ANNOTATIONS`, `70_ECHELLE_CLIC`, `N2_40_GAMEPLAY`.
- Tiroir haut de la commode refermé (+0,30 m en Y).
- Coque de l'aspirateur éclaircie (anthracite brillant) et lumière de contour ajoutée.
- Persos à 0,16–0,17 m (échelle de Clic), aspirateur à 0,29 m de haut (il passe tout juste sous le lit).
