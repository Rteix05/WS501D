# Réglage Git pour le projet OUT! (à lancer une fois par poste, depuis la racine du dépôt) :
#   powershell -ExecutionPolicy Bypass -File outils/config-git-unity.ps1
# 1. active Git LFS (gros fichiers .blend / .fbx / .glb)
# 2. déclare le pilote de fusion « unityyamlmerge » (UnityYAMLMerge, livré avec Unity)

$ErrorActionPreference = 'Stop'
$version = '6000.0.40f1'

git lfs install | Out-Null
Write-Host "Git LFS : OK"

$candidats = @(
    "C:\Program Files\Unity\Hub\Editor\$version\Editor\Data\Tools\UnityYAMLMerge.exe",
    "C:\Program Files\Unity $version\Editor\Data\Tools\UnityYAMLMerge.exe",
    "D:\Program Files\Unity\Hub\Editor\$version\Editor\Data\Tools\UnityYAMLMerge.exe"
)
$outil = $candidats | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $outil) {
    Write-Host "UnityYAMLMerge.exe introuvable. Installe Unity $version via Unity Hub, ou relance le script apres avoir mis le chemin dans `$candidats." -ForegroundColor Yellow
    exit 1
}
$outil = $outil -replace '\\', '/'
git config merge.unityyamlmerge.name "Unity SmartMerge (UnityYAMLMerge)"
# PowerShell 5 retire les guillemets internes passés à git : on les échappe avec \"
git config merge.unityyamlmerge.driver ('\"' + $outil + '\" merge -h -p --force --fallback none %O %B %A %A')
git config merge.unityyamlmerge.recursive binary
Write-Host "Fusion Unity : $outil"
Write-Host "Termine : scenes, prefabs et assets Unity seront fusionnes par UnityYAMLMerge."
