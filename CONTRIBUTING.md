# Contribuer

Les corrections de phrases, les nouvelles scènes et l'adaptation à d'autres serveurs sont bienvenues.
Pour un changement important, ouvre d'abord une issue.

## Compiler et tester

~~~powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Test
~~~

- Le compilateur est celui de .NET Framework 4.x : le code C# doit rester compatible C# 5, sans dépendance NuGet.
- Chaque build crée un dossier horodaté sous `out`. Les tests n'envoient aucune touche au jeu.
- Il faut Python 3 dans le PATH, ou `-PythonExe <chemin de python.exe>` : les modules utiles sont copiés dans le ZIP
  pour le correcteur.
- Les tests rangent leurs données dans leur dossier de compilation. Un `Dispatch.exe` lancé à la main utilise
  `%APPDATA%\Dispatch`, comme la version installée.
- Sans `-Test`, le script compile seulement. `-Version 1.2.3` renseigne la version de l'exécutable.

Script MoonLoader, avec LuaJIT, depuis la racine du dépôt :

~~~
luajit tests/Dispatch.lua
~~~

Correcteur seul, déjà compris dans `-Test` :

~~~
python -I tests/correcteur_test.py assets/Correcteur
~~~

Désinstalleur seul, dans un dossier jetable, aussi compris dans `-Test` :

~~~powershell
powershell -ExecutionPolicy Bypass -File .\tests\desinstaller_test.ps1 "$env:TEMP\dispatch-test"
~~~

Un nouveau fichier livré dans le ZIP doit aussi être nommé dans `assets/Desinstaller.cmd`.

`assets/Correcteur/grammalecte` vient de Grammalecte 2.3.0, sous GPL 3. Ne le modifie pas ici.

## Organisation

| Dossier | Contenu |
| --- | --- |
| `src/` | Application Windows Forms : menus, raccourcis, lecture du chat, suggestions |
| `assets/` | Fichiers livrés dans le ZIP : phrases, profils, guide, script MoonLoader, correcteur |
| `tests/` | Vérifications C#, Lua, Python et désinstalleur |
| `.github/` | Compilation et publication automatiques |

## Écrire pour les joueurs

Tutoie, fais court, dis ce que fait la touche. Un seul mot par chose : Mon profil, Réglages, Équipement, Suggestions,
raccourci, Supervision, caméra piéton. Une phrase de jeu s'écrit comme on la dirait à voix haute.

## Ajouter des phrases

Ajoute-les à la fin de `assets/Phrases.txt`, sans décaler les autres lignes : `touche|catégorie|code et mots-clés|phrase`.
Le code est une lettre minuscule suivie de deux chiffres, comme `q25`. Il doit être unique et ne plus changer, car
les favoris et les scènes de `src/Scenes.cs` s'y réfèrent. Ajoute-le à une étape de ce fichier pour l'afficher dans une scène.
Chez un joueur déjà installé, une ligne qu'il n'a pas modifiée suit la nouvelle version et les nouveaux codes s'ajoutent à la fin.
Ses propres lignes ne changent pas.
Le nombre total de phrases est vérifié dans `tests/Checks.cs` et cité dans `README.md`.

## Adapter à un autre serveur

Les formats de chat reconnus (radio, balise, appels 911, unité) sont dans `src/RadioReply.cs`, `src/DispatchFacts.cs`
et `src/Suggestions.cs`. Ajoute un exemple de ligne dans `tests/Checks.cs` avec ton changement.

## Données personnelles

N'utilise que des noms, plaques et messages inventés dans le code, les tests, les captures et les issues.
Ne joins jamais ton dossier `%APPDATA%\Dispatch` ni un `chatlog.txt`.

Signale une faille par l'onglet Security du dépôt plutôt que dans une issue publique.

## Publier une version

À la création du dépôt, active Settings > Security > Private vulnerability reporting.

Réservé aux mainteneurs, depuis `main` une fois la compilation verte :

~~~
git tag v1.0.0
git push origin v1.0.0
~~~

GitHub compile, teste, puis publie `Dispatch-Windows-x64.zip` et `SHA256SUMS.txt` dans les Releases.
Le numéro doit avoir la forme `v1.2.3`.
