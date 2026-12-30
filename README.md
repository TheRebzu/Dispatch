# Dispatch

Binder RP pour les factions police sur SA-MP. Windows x64.

- 304 phrases classées par situation : contrôle, poursuite, interpellation, braquage, radio
- unité, quartier, plaque et lieu du 911 repris du chat
- raccourcis clavier, avec deux phrases possibles sur la même touche
- réponse au dernier appel radio ou 911
- bloc-notes et rapport d'intervention
- correcteur d'orthographe dans le chat, hors ligne

## Installation

1. Télécharger `Dispatch-Windows-x64.zip` dans les [Releases](../../releases/latest).
2. Extraire le ZIP dans un dossier, hors de `Program Files`.
3. Lancer `Dispatch.exe`. L'icône apparaît près de l'horloge.

L'exécutable n'est pas signé : Windows peut afficher un avertissement au premier lancement.

**Mise à jour** : quitter Dispatch, puis extraire le nouveau ZIP par-dessus l'ancien.
**Désinstallation** : quitter Dispatch et GTA, puis lancer `Desinstaller.cmd`.

## Touches

| Touche | Action |
| --- | --- |
| `Alt + L` | Ouvrir ou fermer le menu en jeu |
| Flèches, `Entrée` | Choisir une phrase, la mettre dans le chat |
| `Ctrl + Espace` | Corriger la ligne en cours, chat ouvert |
| `Ctrl + Maj + L` | Ouvrir l'éditeur |

Toutes les fonctions sont expliquées dans le [guide d'utilisation](docs/GUIDE.md).

## Ajouter des phrases

- **À la main** : éditeur, **Modifier les phrases**.
- **Avec une IA** : clic droit sur l'icône, **Mes phrases avec l'IA**. Dispatch prépare une demande à copier, puis importe
  la réponse. Relire la demande avant de la coller : elle peut contenir des messages du chat.

## MoonLoader (facultatif)

Ajoute le menu en plein écran, la détection du quartier et du véhicule visé, et les `/me` automatiques d'armes.
Installer MoonLoader, puis **Réglages** > **État et MoonLoader** > **Installer le script**.

## Compatibilité

- Client 0.3.DL-R1 : chat et dialogues détectés, par lecture seule de la mémoire du jeu.
- Autres clients : MoonLoader et SAMPFUNCS sont nécessaires pour détecter les dialogues. Sans eux, ne pas utiliser les
  raccourcis pendant la saisie du mot de passe.
- Dispatch lit `chatlog.txt`, simule des touches et utilise le presse-papiers. Vérifier que le serveur l'autorise.
- Les formats de chat varient selon les serveurs : voir [comment les adapter](CONTRIBUTING.md#adapter-à-un-autre-serveur).

## Données

Profil, réglages, phrases et rapports sont dans `%APPDATA%\Dispatch`, en clair. Dispatch ne se connecte pas à Internet.

## Compilation

Python 3 doit être dans le PATH.

~~~powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Test
~~~

Le ZIP est créé dans `out`. Voir [CONTRIBUTING.md](CONTRIBUTING.md).

## Licence

[MIT](LICENSE). Le ZIP inclut Grammalecte (GPL 3) et Python (PSF) : [LICENCES.txt](assets/Correcteur/LICENCES.txt).
Projet sans lien avec Rockstar Games ni SA-MP.
