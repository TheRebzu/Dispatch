# Guide d'utilisation

Toutes les fonctions de Dispatch. L'aide-mémoire des touches est dans [Guide.txt](../assets/Guide.txt), livré avec le
programme (clic droit sur l'icône, **Guide**).

- [Premier lancement](#premier-lancement)
- [Menu en jeu](#menu-en-jeu)
- [Fiches](#fiches)
- [Scènes](#scènes)
- [Radio et 911](#radio-et-911)
- [Suggestions, favoris, récentes](#suggestions-favoris-récentes)
- [Raccourcis](#raccourcis)
- [Profil et vacation](#profil-et-vacation)
- [Notes et rapport](#notes-et-rapport)
- [Éditeur](#éditeur)
- [Ajouter ses phrases](#ajouter-ses-phrases)
- [Correcteur](#correcteur)
- [Équipement et caméra piéton](#équipement-et-caméra-piéton)
- [MoonLoader](#moonloader)
- [Réglages](#réglages)
- [Données, mise à jour, désinstallation](#données-mise-à-jour-désinstallation)
- [Dépannage](#dépannage)
- [Debug](#debug)

## Premier lancement

1. Extraire le ZIP hors de `Program Files` et lancer `Dispatch.exe`. L'icône apparaît près de l'horloge.
2. Double-cliquer sur l'icône, puis **Mon profil** (`F9`) : nom, grade, matricule, poste et indicatif. Le nom doit être celui
   du personnage : il sert à reconnaître ses propres messages dans le chat.
3. En jeu, chat fermé : `Alt + L`, choisir une phrase, `Entrée`.

Au départ, Dispatch ouvre le chat avec `F6` et colle la phrase sans l'envoyer. Pour qu'il l'envoie aussi, voir
[les modes d'envoi](#modes-denvoi).

Sans MoonLoader, le menu est une fenêtre Windows : jouer en mode fenêtré.

Clic droit sur l'icône : **Ouvrir Dispatch**, **Mes phrases avec l'IA**, **Réglages**, **Guide**, **Debug**, **Quitter**.

## Menu en jeu

`Alt + L` ouvre et ferme le menu.

| Touche | Action |
| --- | --- |
| Gauche, droite | Rubrique précédente, suivante |
| Haut, bas | Phrase précédente, suivante |
| `1` à `6` | Sélectionner une ligne, ou ouvrir sa fiche s'il manque une info |
| `Pg préc.`, `Pg suiv.` | Étape précédente, suivante |
| `Entrée` | Utiliser la phrase |
| `Échap` | Fermer |
| `I` | Ouvrir la fiche de la phrase |
| `C` | Radio. De nouveau `C` : page suivante |
| `X` | Suggestions. De nouveau `X` : raccourcis |
| `M` | Équipement. De nouveau `M` : retour |
| `7` `8` `9` | Braquage, négociation, renfort |
| `N` | Notes |
| `R` | Rapport |
| `J` | Nouvelle scène |
| `P` | Mon profil |
| `H` | Conseils de jeu, 6 pages |
| `K` | Réglages |
| `0` | Reprendre un envoi en pause |

Rubriques, dans l'ordre : Raccourcis, Favoris, Suggestions, les scènes, Récentes, Mes phrases, Radio.

Le menu se rouvre au même endroit, même après un redémarrage de Dispatch. Si un appel est arrivé entre-temps, il affiche
« Nouvel appel » et `C` y répond.

`J` efface les détails de l'intervention (plaque, lieu, notes) et garde l'indicatif. À faire entre deux interventions.

## Fiches

Une fiche s'ouvre quand il manque une info dans la phrase : plaque, lieu, direction.

| Touche | Action |
| --- | --- |
| Haut, bas | Changer de champ |
| Gauche, droite | Choisir une valeur proposée |
| Lettres, chiffres, `Ctrl + V` | Écrire, coller |
| `Suppr` | Vider le champ |
| `Ctrl + U` | Majuscules, minuscules |
| `Entrée` | Valider la fiche |
| `Échap` | Annuler |

Après validation, `Entrée` utilise la phrase.

Dispatch remplit ce qu'il connaît : le profil, le quartier (avec MoonLoader), les notes et les résultats récents affichés dans
le chat, comme une recherche de plaque. La mention « Rempli depuis le chat » signale une valeur à relire. Les valeurs saisies
sont gardées 10 minutes ou jusqu'à `J`.

## Scènes

Chaque scène est découpée en étapes, dans l'ordre d'une intervention.

| Scène | Étapes |
| --- | --- |
| Contrôle routier | Sommations, annonce radio, contact et papiers, restitution et fin |
| Contrôle piéton | Prise de contact, appui et départ |
| Poursuite | Refus et départ, suivi radio, perte ou abandon, immobilisation |
| Interpellation | Mise en sécurité, palpation et effets, lecture des droits, réponse et avocat, transport et remise |
| Accident | Balisage, victimes et secours, témoins et dépannage |
| Anti-gangs | Briefing, observation, contact terrain, groupe et appui, entretien et bilan |
| Enquête | Plainte, témoignage, audition, scellés |
| Renfort | Demander, en route, sur place et relève, urgence, périmètre et fin |
| Patrouille | Prise de service, liaison radio, pause et relève, fin de service, entre collègues, vie du quartier |
| Appel 911 | Premier contact, suivi de l'appel |
| Équipement | Caméra piéton, insigne, patrouilleuse, vidéo et identification |
| Relations | Public et presse, hiérarchie, autres services |
| Braquage | Appel et arrivée, civils et témoins, bilan |
| Négociation | Contact, otages et soins, demandes, reprise et sortie |

`Alt` + pavé numérique ouvre une scène sans rien envoyer, avec tous les profils de raccourcis. `Verr. num.` doit être actif.

| Pavé | Scène | Pavé | Scène |
| --- | --- | --- | --- |
| `1` | Contrôle routier | `6` | Anti-gangs |
| `2` | Contrôle piéton | `7` | Enquête |
| `3` | Poursuite | `8` | Renfort |
| `4` | Interpellation | `9` | Patrouille |
| `5` | Accident | `0` | Radio |

## Radio et 911

`C` dans le menu, ou `Alt` + `0` du pavé.

- **Réponses** : au dernier message radio (moins de 3 minutes) et au dernier appel 911 (moins de 10 minutes). Les réponses
  proposées dépendent du message : renfort, tirs, poursuite, panne, demande de position. Nom de l'appelant et lieu sont déjà
  remplis.
- **Annonces** : poursuite, signalement, contrôle, renfort.
- **Recherches** : `/rechercherplaque`, `/bddrecherche`, `/rechercheradresse`. La commande est écrite dans le chat, jamais
  envoyée.
- **Service** : prise de service, départ en patrouille avec l'équipage, standby au poste et fin de service, avec le grade et le nom.

## Suggestions, favoris, récentes

- **Suggestions** : la suite probable, d'après la dernière phrase envoyée, le chat récent et les phrases les plus utilisées.
- **Favoris** : `Ctrl + D` sur une phrase dans l'éditeur, même touche pour l'enlever.
- **Récentes** : les 18 derniers messages différents, tels qu'ils ont été envoyés. Relire le lieu et la plaque avant de les
  réutiliser.

## Raccourcis

Au départ, `Alt + 1` à `Alt + 9` (rangée du haut) lancent neuf phrases de contrôle, d'intervention et de secours. Pour les
changer : **Modifier les raccourcis** dans l'éditeur.

- **+ Simple** (`Ctrl + N`) : une phrase sur une touche.
- **+ Double** : deux phrases sur la même touche, A puis B. Exemple : poser les menottes, puis les retirer.
- **Modèles** : textes prêts pour sortir et ranger chaque équipement.
- **Saisir les touches** : appuyer sur la combinaison voulue.
- **Action du raccourci** : un mode d'envoi propre à cette touche.
- **Scène et étape** : affiche aussi le raccourci dans une scène du menu.
- **Dupliquer** (`Ctrl + D`), **Retirer**, **Annuler retrait**, recherche (`Ctrl + F`).
- **Charger**, **Exporter** : lire ou créer un fichier `.dispatch`, à garder ou à partager.

Rien n'est appliqué avant **Enregistrer**. Une touche seule est possible, sauf `T`, `F6`, `Entrée`, `Échap` et le `/` du pavé.

### Profils fournis

Charger un profil remplace la liste des raccourcis. Exporter la sienne avant, si besoin.

| `Alt` + | Global | Patrouille | GEORGE |
| --- | --- | --- | --- |
| `1` | Position | Arrêt d'un véhicule | Unités ADAM disponibles ? |
| `2` | Disponible | Couper le moteur | Demander un équipier |
| `3` | Renfort | Rester à bord | À l'écoute |
| `4` | Arrêt d'un véhicule | Papiers | Contact, demande d'appui |
| `5` | Papiers | Attente, vérification | Se présenter |
| `6` | Fin du contrôle | Fin du contrôle | Proposer de parler ailleurs |
| `7` | Mains en l'air | Mains en l'air | Écouter |
| `8` | Menottes, poser et retirer | Faire reculer | Fin de contact |
| `9` | Lecture des droits | Secours en route | Retour au bureau |

Global envoie directement les messages et ouvre le chat avec `T`. Les deux autres collent sans envoyer, avec `F6`.

### Modes d'envoi

Réglés par **Action par défaut**, ou touche par touche.

| Mode | Effet |
| --- | --- |
| Ouvrir puis coller | Ouvre le chat et colle. `Entrée` reste à faire. Mode de départ |
| Coller dans le chat ouvert | Colle dans la ligne déjà ouverte. La touche doit contenir `Ctrl` ou `Alt` |
| Copier uniquement | Met la phrase dans le presse-papiers |
| Ouvrir, coller et envoyer | Envoie le message |

**Ouvrir le chat** doit correspondre à la touche utilisée en jeu, `T` ou `F6`.

### Plusieurs commandes à la suite

Dans la fenêtre des raccourcis, écrire une ligne par message ou commande, avec `Entrée` entre les lignes, et mettre
**Action du raccourci** sur **Envoyer** :

~~~text
/me note la plaque sur son carnet.
/v clock
Vous pouvez y aller, bonne route.
/r [unité], contrôle terminé, disponible sur [zone].
~~~

- Un appui envoie tout, dans l'ordre. Chaque ligne part telle quelle : `/r` et `/me` sont à remettre sur chaque ligne.
- Les commandes du serveur sont acceptées, 128 caractères au maximum.
- S'il y a un champ à remplir, la fiche s'ouvre avant le premier envoi.
- Si une commande ouvre une fenêtre du serveur, la suite se met en pause : la fermer, puis `Alt + L` et `0`.
  Hors client 0.3.DL-R1, cette fenêtre n'est détectée qu'avec MoonLoader et SAMPFUNCS. Sinon, mettre cette commande en dernier.
- Sur la touche double, A et B peuvent chacun contenir plusieurs lignes.

`Maj + Entrée` fait la même chose dans l'éditeur. Dans `Phrases.txt`, écrire `\n` entre deux messages.

### Messages longs

Une ligne de plus de 128 caractères est découpée, et le `/r` ou le `/me` du début est répété.

- En mode envoi, les messages partent l'un après l'autre. **Intervalle des messages** règle l'attente, 1 seconde au minimum :
  l'augmenter si le serveur bloque le spam.
- `Échap` met la suite en pause. `Alt + L` puis `0` la reprend, pendant 10 minutes.
- Dans les modes de collage, choisir le passage à coller.

## Profil et vacation

`P` en jeu, `F9` dans l'éditeur. Tous les champs sont facultatifs.

| Champs | Durée |
| --- | --- |
| Nom, grade, matricule, poste | Conservés |
| Indicatif, collègue, numéro de toit (UPS) | Effacés par **Fin de vacation** |

Indicatifs acceptés : `1A12`, `1G07`, `LINCOLN 09`. Lincoln : seul. Adam : à deux. George : anti-gangs. Quand le serveur
annonce un changement d'unité dans le chat, l'indicatif suit, à condition que le nom soit rempli.

**Fin de vacation**, dans l'éditeur, enregistre un rapport s'il y a des notes, puis repart de zéro.

## Notes et rapport

- `N` ouvre les notes : personne, plaque, véhicule, lieu, heure, motif, saisies, remarques. Elles ne sont jamais envoyées. La
  plaque et le véhicule remplissent les phrases pendant 2 heures.
- `R` crée le rapport, le copie et l'enregistre dans `Rapports`. Il reprend le profil, les notes, l'heure de lecture des droits
  et le déroulé : messages radio et actions du personnage, depuis 30 minutes avant les premières notes, ou
  sur les 30 dernières minutes sans notes. Ce qui manque est marqué « À compléter ».
- `J` et **Fin de vacation** enregistrent un rapport avant d'effacer les notes.

Les rapports : **Réglages** > **Mes données** > **Mes rapports**.

## Éditeur

`Ctrl + Maj + L` en jeu, ou double-clic sur l'icône. Il sert à chercher parmi toutes les phrases et à modifier un texte avant
de l'utiliser.

| Touche | Action |
| --- | --- |
| Haut, bas | Choisir une phrase |
| `Tab` | Passer au texte |
| `Entrée` | Utiliser la phrase |
| `Maj + Entrée` | Nouvelle ligne dans le texte |
| `F2` | Aller au prochain champ à remplir |
| `Ctrl + F` | Chercher, par mot, catégorie ou code |
| `Ctrl + D` | Ajouter ou enlever des favoris |
| `Ctrl + J` | Annoncer sa position |
| `Ctrl + P` | Changer d'indicatif |
| `Ctrl + R`, `Ctrl + G`, `Ctrl + H` | Pages Radio, Anti-gangs, Droits |
| `Ctrl` + gauche, droite | Changer d'étape dans une scène |
| `F3`, `F5`, `F9` | Réglages, actualiser, mon profil |
| `Échap` | Fermer |

Ouvert hors du jeu, l'éditeur copie la phrase. Ouvert depuis le jeu, il suit le mode d'envoi. La page et le brouillon sont
conservés à la fermeture.

## Ajouter ses phrases

### Avec une IA

1. Clic droit sur l'icône, **Mes phrases avec l'IA**.
2. Écrire ce qu'il faut, ou laisser vide pour partir de ses habitudes.
3. **Copier la demande** et la coller dans l'IA de son choix. Elle peut contenir des messages du chat : la relire avant.
   Décocher **Joindre mes habitudes** pour les retirer.
4. Copier toute la réponse, puis **Lire la réponse**.
5. Vérifier la liste, puis **Ajouter à Dispatch**.

Les phrases arrivent dans la rubrique **Mes phrases**, et certaines sur une touche. Les phrases existantes ne changent pas.

### À la main

Éditeur, **Modifier les phrases**. Une ligne par phrase, à la fin du fichier :

~~~text
touche | catégorie | code et mots-clés | phrase
-|Route|z01 retour|/r [unité] reprend la patrouille sur [secteur].
~~~

- Touche : laisser `-`. Les touches se règlent dans la fenêtre des raccourcis.
- Code : une lettre et deux chiffres, unique. Il conserve les favoris quand le fichier change.
- Catégorie : `Mes phrases · Radio` range la phrase dans **Mes phrases**.
- Champs : `[unité]` `[zone]` `[lieu]` `[plaque]` `[véhicule]` `[direction]` `[nombre]` `[motif]` `[nom]` `[grade]`
  `[matricule]` `[collègue]`. Un autre mot entre crochets devient un champ à remplir. `[NOM]` écrit le nom en majuscules.
- Plusieurs messages : `\n` entre chacun, par exemple `/me note la plaque.\n/v clock`.
- Interdits dans la phrase : `~`, `|`, `{`, `}`.

Enregistrer le fichier suffit : il est relu à la prochaine ouverture du menu.

## Correcteur

Chat ouvert, `Ctrl + Espace` corrige la ligne en cours sans l'envoyer. Un second appui remet le texte d'origine. Il fonctionne
hors ligne.

Il ne touche pas aux commandes comme `/pm`, aux mots en majuscules ni aux noms vus dans le chat. Après `/r`, `/m`, `/me` et
`/do`, seul le texte est corrigé.

**Réglages** > **Mots à ne pas corriger** ouvre une liste, un mot par ligne :

~~~text
Ganton
vehicul=véhicule
~~~

La première ligne protège un mot, la seconde impose un remplacement.

## Équipement et caméra piéton

`M` ouvre l'équipement : caméra piéton, insigne, patrouilleuse, vidéo. En mode envoi, Dispatch retient si la caméra a été
annoncée allumée ou éteinte et place le curseur sur l'action suivante. Il ne filme rien.

## MoonLoader

Facultatif. Il ajoute :

- le menu affiché dans le jeu, y compris en plein écran
- le quartier, rempli dans les phrases
- le véhicule visé : le viser une seconde, puis `Alt + L`. La couleur est approximative
- les annonces d'armes

Installation :

1. Installer MoonLoader dans le dossier de GTA, si le serveur l'autorise.
2. **Réglages** > **État et MoonLoader** > **Installer le script**, puis choisir `gta_sa.exe`.
3. Relancer GTA.

**Annonces d'armes** (désactivées au départ, dans les réglages) : un `/me` est envoyé quand une arme reste en main le temps
réglé, 2 à 30 secondes, puis quand on revient à mains nues. Tant qu'elles sont actives, les raccourcis doubles d'armes sont en
pause.

## Réglages

`K` en jeu, `F3` dans l'éditeur, ou clic droit sur l'icône. Chaque choix est enregistré aussitôt.

| Général | Effet |
| --- | --- |
| Suggestions | Lit le chat pour proposer la suite, remplir les fiches et répondre aux appels |
| Reprendre où j'en étais | Rouvre le menu et l'éditeur au même endroit |
| Menu compact | Une étape à la fois, sans phrases en double |
| Correcteur | Active `Ctrl + Espace` |
| Annonces d'armes | Voir [MoonLoader](#moonloader) |

**Mémoire** montre les phrases les plus utilisées. **Retenir ce que j'utilise** alimente les suggestions, Récentes et la demande
à l'IA. **Effacer la mémoire** la vide, mais les sauvegardes déjà faites la contiennent encore.

**Mes données** permet de sauvegarder, de reprendre un ancien dossier ou une sauvegarde, d'ouvrir les rapports et de remettre
les phrases fournies dans leur version d'origine. Les phrases ajoutées restent.

## Données, mise à jour, désinstallation

Tout est dans `%APPDATA%\Dispatch`, en clair. Ne pas partager ce dossier : pour donner Dispatch à quelqu'un, envoyer le ZIP.

- **Mise à jour** : quitter Dispatch, extraire le nouveau ZIP par-dessus l'ancien. Une sauvegarde est faite au premier
  lancement. Les phrases fournies et jamais modifiées suivent la nouvelle version, les autres restent.
- **Ancienne version avec un dossier `Donnees`** : extraire par-dessus, ou **Réglages** > **Mes données** >
  **Choisir le dossier**.
- **Restaurer une sauvegarde** : même bouton, dossier `Sauvegardes`. Les rapports ne sont pas inclus dans les sauvegardes.
- **Désinstallation** : quitter Dispatch et GTA, lancer `Desinstaller.cmd`. Il demande s'il faut aussi effacer les données.

## Dépannage

| Problème | À vérifier |
| --- | --- |
| `Alt + L` ne fait rien | Mod de mode fenêtré : la version 1.0.0 ne reconnaît pas le jeu si le mod change le titre de la fenêtre, prendre une version plus récente. Sinon, Dispatch est lancé, SA-MP est au premier plan, le chat et les dialogues sont fermés |
| Le menu ne s'affiche pas en plein écran | Passer en mode fenêtré, ou installer MoonLoader |
| Le chat ne s'ouvre pas, ou une lettre s'écrit | **Ouvrir le chat** doit être la bonne touche, `T` ou `F6` |
| « Raccourci indisponible » | Un autre programme utilise cette touche |
| « Envoi interrompu » | Relâcher les touches après le raccourci. Au besoin, augmenter **Entre les étapes**. La cause est dans [Debug](#debug) |
| Le pavé numérique ne répond pas | Activer `Verr. num.` |
| « Quartier inconnu » | MoonLoader et le script sont nécessaires |
| Aucune réponse radio ou 911 | L'appel est trop ancien, ou le serveur écrit autrement : voir [l'adaptation](../CONTRIBUTING.md#adapter-à-un-autre-serveur) |
| Le correcteur ne répond pas | **Réglages** > **État et MoonLoader** affiche son état |
| Une touche s'active pendant la connexion | Hors client 0.3.DL-R1, les dialogues ne sont détectés qu'avec MoonLoader et SAMPFUNCS |
| « Phrases.txt » invalide | Corriger la ligne indiquée : **Réglages** > **Mes données** > **Modifier les phrases** |

## Debug

Clic droit sur l'icône > **Debug**. La fenêtre reste au-dessus des autres et se met à jour chaque seconde.

- **État** : version, GTA, client SA-MP, script MoonLoader et ses signaux, raccourcis actifs, réglages, chat, correcteur.
- **Événements** : les 200 derniers depuis le lancement, dont les raccourcis ignorés, les messages affichés et la cause de
  chaque envoi interrompu.

GTA et son script se mettent en pause en arrière-plan. Dispatch garde donc le dernier relevé fait avec le jeu au premier plan :
ouvrir **Debug** avant de reproduire le problème, puis revenir sur la fenêtre.

**Copier le rapport** copie le tout pour le joindre à une issue. Les phrases, le nom du personnage et le chat n'y sont
pas. Le relire quand même : un chemin de dossier peut contenir un nom.
