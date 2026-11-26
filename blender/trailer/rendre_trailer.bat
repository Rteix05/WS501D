@echo off
rem Rendu de la bande-annonce OUT!, hors de Claude Code (les images deja faites sont sautees).
rem Double-cliquer, laisser la fenetre ouverte jusqu'au message FINI (~45 min).
set BLENDER="C:\Program Files\Blender Foundation\Blender 5.1\blender.exe"
set S=C:\Users\eis95\AppData\Local\Temp\claude\ac10961ce6f98565\4b4aee77-13b3-47b2-80fd-4d36c5d321a5\scratchpad
set R=%~dp0render_full.py
echo === Partie 1/2 : la chambre (images 1 a 573) ===
%BLENDER% -b "%S%\trailer.blend" -P "%R%" -- 1 573 "%S%\frames" leger | findstr /C:"Saved"
echo === Partie 2/2 : le couloir (images 574 a 721) ===
%BLENDER% -b "%S%\trailer.blend" -P "%R%" -- 574 721 "%S%\frames" | findstr /C:"Saved"
echo.
echo FINI : reviens dans Claude Code et dis "assemble".
pause
