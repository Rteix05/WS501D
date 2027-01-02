#!/bin/bash
# Rendu final des cinematiques du chapitre 2 (1080p, 24 i/s, sans son ni texte). Reprend la ou il s'est arrete.
#   bash blender/cinematiques/rendre_tout.sh <dossier de sortie> [cine04 cine05 ...]      (sans nom : les 9)
# Pas de build Unity pendant le rendu. Si un .blend a change, vider son dossier d'images avant de relancer.
B="${BLENDER:-/c/Program Files/Blender Foundation/Blender 5.1/blender.exe}"
FF="${FFMPEG:-$(command -v ffmpeg || ls /c/Users/*/AppData/Local/Microsoft/WinGet/Packages/Gyan.FFmpeg*/ffmpeg*/bin/ffmpeg.exe | head -1)}"
C="$(cd "$(dirname "$0")" && pwd)"; O="$1"; shift; mkdir -p "$O"
[ $# = 0 ] && set -- cine04 cine05 cine05b cine06 cine06b cine10 cine_ko_razor cine_ko_bruiser cine_ko_ratking
for n in "$@"; do
  L=lore_cinematiques
  case $n in
    cine04) s=CINE_04_Camion; N=240;; cine05) s=CINE_05_Grappins; N=192;; cine06) s=CINE_06_RatKing; N=240;;
    cine06b) s=CINE_06B_Flashback; N=240;; cine10) s=CINE_10_Epilogue; N=240;;
    cine05b) L=cine05b_saut; s="CINE_05B1_Saut CINE_05B2_Chute"; N=180;;
    cine_ko_razor) L=$n; s=CINE_KO_Razor; N=144;; cine_ko_bruiser) L=$n; s=CINE_KO_Bruiser; N=168;; cine_ko_ratking) L=$n; s=CINE_KO_RatKing; N=168;;
    *) echo "inconnu : $n"; continue;;
  esac
  : > "$O/$n.txt"; t=0
  for x in $s; do
    "$B" -b "$(cygpath -m "$C/$L.blend")" -S $x -P "$(cygpath -m "$C/render_final.py")" -- "$(cygpath -m "$O/$x")" >> "$O/$n.log" 2>&1
    for f in "$O/$x"/f_????.jpg; do echo "file '$(cygpath -m "$f")'"; echo "duration 0.0416667"; t=$((t+1)); done >> "$O/$n.txt"
  done
  t=$(grep -c ^file "$O/$n.txt"); [ "$t" = $N ] || { echo "INCOMPLET $n : $t/$N images"; continue; }
  "$FF" -y -loglevel error -r 24 -f concat -safe 0 -i "$(cygpath -m "$O/$n.txt")" -vf "scale=out_color_matrix=bt709:out_range=tv,format=yuv420p" -r 24 -frames:v $N -c:v libx264 -preset slow -crf 19 -maxrate 7M -bufsize 10M -color_range tv -colorspace bt709 -color_primaries bt709 -color_trc bt709 -an -movflags +faststart "$(cygpath -m "$O/$n.mp4")" \
    && echo "OK $n $t images $(du -k "$O/$n.mp4" | cut -f1) Ko"
done
