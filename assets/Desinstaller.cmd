@echo off
setlocal EnableExtensions DisableDelayedExpansion
chcp 65001 >nul
title Désinstaller Dispatch
rem Only what Dispatch shipped or created is named here. Folders that may hold anything else are removed when empty.
set "here=%~dp0"
set "here=%here:~0,-1%"
set "data=%APPDATA%\Dispatch"
rem A folder used as current directory cannot be removed.
cd /d "%SystemRoot%"

if not exist "%here%\Dispatch.exe" goto wrong
if not exist "%here%\Modeles\Phrases.txt" goto wrong

echo.
echo   Désinstaller Dispatch
echo.
echo   Dossier : "%here%"
echo.
echo   Le programme sera supprimé, avec le script MoonLoader s’il a été installé depuis Dispatch.
echo   Tu as une autre copie de Dispatch ? Réponds N et supprime seulement ce dossier : le script et les données servent aux deux.
if not exist "%data%\" echo   Aucune donnée trouvée pour ce compte Windows. Si tu joues avec un autre compte, lance ce fichier depuis celui-là.
echo.
choice /c ON /n /m "  Continuer ? O pour oui, N pour non : "
if not "%errorlevel%"=="1" goto cancelled

rem Windows refuses to open a running program for writing. Nothing is written.
:running
attrib -r "%here%\Dispatch.exe"
2>nul (>>"%here%\Dispatch.exe" call;) && goto closed
echo.
echo   Dispatch est encore ouvert. Clic droit sur son icône près de l’horloge, Quitter.
echo   S’il est déjà fermé : réponds N, puis clic droit sur ce fichier, Exécuter en tant qu’administrateur.
choice /c ON /n /m "  C’est fait ? O pour réessayer, N pour arrêter : "
if not "%errorlevel%"=="1" goto cancelled
goto running

:closed
set "wipe=N"
if not exist "%data%\Installation.ini" goto script
echo.
echo   Tes données : profil, raccourcis, phrases, mémoire, rapports et sauvegardes.
echo   "%data%"
echo   Garde-les si tu comptes réinstaller Dispatch. Effacées, elles sont perdues.
echo.
choice /c ON /n /m "  Les effacer aussi ? O pour effacer, N pour garder : "
if "%errorlevel%"=="1" set "wipe=O"

:script
echo.
set "left="
if exist "%data%\MoonLoader.txt" goto game
echo   Si tu as mis le script de Dispatch dans GTA, supprime moonloader\Dispatch.lua dans le dossier du jeu.
echo.
goto program

:game
for /f "usebackq delims=" %%g in ("%data%\MoonLoader.txt") do (
  if exist "%%g\moonloader\Dispatch.lua" del /f /q "%%g\moonloader\Dispatch.lua"
  if exist "%%g\moonloader\Dispatch\" rd /s /q "%%g\moonloader\Dispatch"
  if exist "%%g\moonloader\Dispatch.lua" set "left=1"
  if exist "%%g\moonloader\Dispatch\" set "left=1"
  if not exist "%%g\" echo   Dossier du jeu introuvable. S’il existe encore ailleurs, supprime son fichier moonloader\Dispatch.lua : "%%g"
)
if defined left goto failed
del /f /q "%data%\MoonLoader.txt"

:program
for %%d in (grammalecte python __pycache__) do if exist "%here%\Correcteur\%%d\" rd /s /q "%here%\Correcteur\%%d"
for %%f in (correcteur.py Mots-base.txt LICENCES.txt Python.txt Journal.txt) do if exist "%here%\Correcteur\%%f" del /f /q "%here%\Correcteur\%%f"
for %%f in (Global Patrouille GEORGE) do if exist "%here%\Modeles\Profils\%%f.dispatch" del /f /q "%here%\Modeles\Profils\%%f.dispatch"
if exist "%here%\MoonLoader\Dispatch.lua" del /f /q "%here%\MoonLoader\Dispatch.lua"
for %%f in (Guide.txt LICENSE.txt "Donnees deplacees.txt") do if exist "%here%\%%~f" del /f /q "%here%\%%~f"
if exist "%here%\Correcteur\python\" goto failed
if exist "%here%\Correcteur\grammalecte\" goto failed

if "%wipe%"=="N" goto last
rem Installation.ini goes last: it marks this folder as ours, so a second run can still finish.
for /f "delims=" %%f in ('dir /b /ad "%data%" 2^>nul') do rd /s /q "%data%\%%f"
for /f "delims=" %%f in ('dir /b /a-d "%data%" 2^>nul') do if /i not "%%f"=="Installation.ini" del /f /q /a "%data%\%%f"
set "left="
for /f "delims=" %%f in ('dir /b /a "%data%"') do if /i not "%%f"=="Installation.ini" set "left=1"
if defined left goto failed
del /f /q "%data%\Installation.ini"
rd "%data%"
if exist "%data%\" goto failed

rem These two go last: they are what lets this file run again after a failure.
:last
del /f /q "%here%\Dispatch.exe"
if exist "%here%\Dispatch.exe" goto failed
del /f /q "%here%\Modeles\Phrases.txt"
for %%d in (Correcteur Modeles\Profils Modeles MoonLoader) do if exist "%here%\%%d\" rd "%here%\%%d" 2>nul

echo   Dispatch est supprimé.
if "%wipe%"=="O" echo   Tes données sont effacées.
if "%wipe%"=="N" if exist "%data%\" echo   Tes données sont gardées : "%data%"
set "other="
for /f "delims=" %%f in ('dir /b /a "%here%"') do if /i not "%%f"=="%~nx0" set "other=1"
if not defined other goto end
echo.
echo   Ce dossier contient encore des fichiers que Dispatch n’a pas fournis, peut-être d’anciennes données :
for /f "delims=" %%f in ('dir /b /a "%here%"') do if /i not "%%f"=="%~nx0" echo     "%%f"
echo   Regarde-les, puis supprime le dossier toi-même : "%here%"

:end
echo.
pause
rem cmd reads this file line by line, so it removes itself in its very last one. Leaving the script also restores the first folder.
(goto) 2>nul & cd /d "%SystemRoot%" & del /f /q "%here%\%~nx0" & rd "%here%" 2>nul

:wrong
echo.
echo   Dispatch n’est pas dans ce dossier. Rien n’a été supprimé.
echo   Extrais le ZIP, puis lance ce fichier depuis le dossier de Dispatch.
echo.
pause
exit /b 1

:cancelled
echo.
echo   Rien n’a été supprimé.
echo.
pause
exit /b 1

:failed
echo   Certains fichiers n’ont pas pu être supprimés. Ferme Dispatch et GTA, puis relance ce fichier.
echo   Si ça recommence : clic droit sur ce fichier, Exécuter en tant qu’administrateur.
echo.
pause
exit /b 1
