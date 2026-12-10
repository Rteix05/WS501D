#!/bin/sh
# Réglage Git pour le projet OUT! (Mac / Linux), à lancer une fois depuis la racine du dépôt :
#   sh outils/config-git-unity.sh
set -e
VERSION=6000.0.40f1

git lfs install >/dev/null
echo "Git LFS : OK"

for OUTIL in \
  "/Applications/Unity/Hub/Editor/$VERSION/Unity.app/Contents/Tools/UnityYAMLMerge" \
  "$HOME/Unity/Hub/Editor/$VERSION/Editor/Data/Tools/UnityYAMLMerge"; do
  if [ -x "$OUTIL" ]; then
    git config merge.unityyamlmerge.name "Unity SmartMerge (UnityYAMLMerge)"
    git config merge.unityyamlmerge.driver "\"$OUTIL\" merge -p %O %B %A %A"
    git config merge.unityyamlmerge.recursive binary
    echo "Fusion Unity : $OUTIL"
    exit 0
  fi
done
echo "UnityYAMLMerge introuvable : installe Unity $VERSION via Unity Hub."
exit 1
