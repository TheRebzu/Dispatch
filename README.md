# Dispatch

Menu de phrases pour jouer un policier sur SA-MP. **Alt + L** ouvre le menu, **Entrée** met la phrase
choisie dans le chat.

Le menu se rouvre là où tu l'as laissé, même après un redémarrage. Dispatch remplit l'unité, le quartier, la plaque
et le lieu d'un appel 911 quand il les trouve dans le chat.

## Installer

1. Télécharge `Dispatch-Windows-x64.zip` dans la [dernière version](../../releases/latest).
2. Extrais tout le ZIP dans un dossier à toi, pas dans `Program Files`.
3. Lance `Dispatch.exe`. L'icône se met près de l'horloge.

Windows peut afficher un avertissement au premier lancement, parce que le programme n'est pas signé.

Pour mettre à jour : quitte Dispatch, extrais le nouveau ZIP par-dessus ou ailleurs. Tes données sont à part, dans
`%APPDATA%\Dispatch`. Les phrases fournies que tu n'as pas modifiées suivent la nouvelle version, les autres restent.

Tu avais une version qui rangeait tout dans son dossier ? Extrais par-dessus, elle est reprise au lancement. Sinon,
**Réglages**, **Mes données**, **Choisir le dossier**.

Pour désinstaller : quitte Dispatch et GTA, puis lance `Desinstaller.cmd`. Il te demande si tu veux garder tes données.

## Ajouter tes phrases

304 phrases sont fournies. Tu peux ajouter les tiennes à la main, ou les faire écrire par une IA :

1. Clic droit sur l'icône Dispatch, **Mes phrases avec l'IA**.
2. Copie la demande et colle-la dans l'IA que tu utilises.
3. Copie sa réponse, clique sur **Lire la réponse**, puis **Ajouter à Dispatch**.

La demande contient les phrases que tu utilises le plus. Si ton nom est rempli dans Mon profil, elle peut aussi contenir
tes derniers messages en jeu. Relis-la avant de la coller. Dispatch n'envoie rien lui-même.
Rien de ce que tu as déjà n'est remplacé.

## Réglages

**F3** dans l'éditeur, **K** dans le menu, ou clic droit sur l'icône.

- **Général** : profil, raccourcis, suggestions, reprise, menu compact, correcteur, annonces d'armes.
- **Mémoire** : ce que tu utilises, d'où, et sur quel type d'appel. Dispatch s'en sert pour te proposer la suite. La
  rubrique Récentes renvoie tes derniers messages. Tu peux couper ou effacer cette mémoire.
- **Mes données** : ouvrir, sauvegarder, reprendre une sauvegarde, remettre les phrases d'origine.

## Correcteur

Déjà inclus, rien à installer. Dans le chat ouvert, **Ctrl + Espace** corrige la ligne que tu tapes. Un second appui
remet ton texte. Le correcteur fonctionne sans Internet.

## MoonLoader

MoonLoader est un programme gratuit, fait par d'autres, qui ajoute des scripts à GTA San Andreas.
Dispatch marche sans. Avec, tu as en plus :

- le menu en plein écran
- ton quartier rempli tout seul
- le véhicule que tu vises proposé dans les phrases
- un `/me` automatique quand tu sors ou ranges une arme, si tu l'actives

Installe MoonLoader, puis **Réglages**, **État et MoonLoader**, **Installer le script**.

## Avant de jouer

- Vérifie que ton serveur autorise les raccourcis de texte, l'envoi automatique et MoonLoader.
- Dispatch lit la fin de `chatlog.txt`, appuie sur des touches à ta place et utilise le presse-papiers.
- Avec le client 0.3.DL-R1, il lit aussi deux valeurs dans la mémoire du jeu : chat ouvert, dialogue ouvert. Il n'y
  écrit rien.
- Avec un autre client, il faut MoonLoader et SAMPFUNCS pour repérer les dialogues. Sinon, ne touche pas aux
  raccourcis pendant que tu tapes ton mot de passe.
- Tes données sont en clair dans `%APPDATA%\Dispatch`, avec tes derniers messages. Ne donne ce dossier à personne.

Les formats de chat dépendent du serveur. S'ils ne sont pas reconnus sur le tien, voir
[comment les adapter](CONTRIBUTING.md#adapter-à-un-autre-serveur).

Toutes les touches sont dans le [guide](assets/Guide.txt).

## Compiler

Windows x64 et Python 3 dans le PATH. Le compilateur C# est déjà dans Windows.

~~~powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Test
~~~

Le ZIP est créé dans `out`. Le reste est dans [CONTRIBUTING.md](CONTRIBUTING.md).

Pour vérifier qu'un ZIP vient bien de ce dépôt :
`gh attestation verify Dispatch-Windows-x64.zip --repo <propriétaire>/<dépôt>`.

## Licences

Dispatch est sous licence [MIT](LICENSE). Le ZIP contient aussi Grammalecte (GPL 3) et Python (PSF), voir
[LICENCES.txt](assets/Correcteur/LICENCES.txt). Aucun lien avec Rockstar Games ou SA-MP.
