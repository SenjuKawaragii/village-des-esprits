# Coop en ligne

Retour à l'[[Accueil]] · [[Feuille de route]]

## L'écran titre
- **Solo** → Continuer / Nouvelle partie.
- **Multijoueur** → Héberger ma partie / Héberger une nouvelle partie / Rejoindre un ami.
- Une partie solo peut être ouverte aux amis à tout moment : Échap → « Inviter des amis ».

## Si le multijoueur est grisé
Le jeu compile et marche en solo même sans le paquet réseau. L'outil `NetcodeSetup` (dossier Editor)
installe le paquet tout seul à l'ouverture de Unity, puis active le multijoueur (symbole `VILLAGE_NETCODE`).
En cas de souci : menu **Village → Réinstaller le paquet multijoueur**.

## Comment jouer à plusieurs (jusqu'à 4)
1. **L'hôte** choisit Multijoueur → Héberger, ou dans une partie solo : **Échap → « Inviter des amis (coop) »**.
   Un **code** s'affiche (ex : `K7P2QX`), grâce à Unity Relay.
2. **Les amis** cliquent sur **« Rejoindre un ami »** et tapent ce code. Ça marche de partout : wifi, 4G, PC ou téléphone.
3. Si le jeu en ligne ne marche pas (pas d'Internet, projet pas relié à Unity Cloud), la partie s'ouvre
   **sur le wifi seulement** et affiche une adresse (ex : `192.168.1.20`) à taper à la place du code.
   - Pour tester seul sur un PC : laisser le champ vide (= `127.0.0.1`).

## Unity Relay (jouer en ligne avec un code)
- Paquet : **Multiplayer Services** (`com.unity.services.multiplayer`), dans `Packages/manifest.json`.
  Quand il est installé, `NetcodeSetup` ajoute le symbole `VILLAGE_RELAY`.
- **À faire une fois** : relier le projet à Unity Cloud → *Edit → Project Settings → Services*,
  se connecter, choisir ou créer un projet. Sans ça, le jeu retombe sur le mode wifi.
- Chaque joueur est connecté anonymement (pas de compte à créer).
- Gratuit jusqu'à un certain volume, largement assez pour jouer entre amis.
- Connexion chiffrée (DTLS). Le code ne marche que tant que la partie de l'hôte est ouverte.

## Ce qui est partagé
- Le monde de l'hôte : bâtiments, parcelles et cultures, arbres et rochers coupés, villageois.
- L'heure et les jours (c'est l'hôte qui fait avancer le temps).
- Les yokai : seul l'hôte les fait apparaître et réfléchir ; ils poursuivent le joueur le plus proche.
  Un yokai vaincu donne son butin à celui qui a porté le dernier coup.

## Ce que chacun garde pour soi
- Son sac, ses pièces, ses cœurs, son Kurama.
- Seul l'hôte sauvegarde le village. L'invité ne touche pas à sa propre sauvegarde.

## Repères à l'écran
- Une petite flèche de couleur au-dessus de chaque ami.
- La liste des joueurs en haut à droite, avec les mêmes couleurs.
- En coop, le menu pause n'arrête plus le temps (les autres jouent encore).
- S'évanouir en coop ne fait pas lever le jour : on se réveille juste au sanctuaire.

## Technique
- Paquet Unity : **Netcode for GameObjects 3.3.0** (il installe aussi Entities et Transport).
- Pas d'objets réseau : seulement des messages simples (`Scripts/Network`).
  - `NetSession` : héberger, rejoindre, envoyer des messages.
  - `NetSync` : ce que les joueurs se disent (positions, monde, yokai).
  - `RemotePlayer` : l'avatar d'un ami.
- Port utilisé en mode wifi : 7777 (UDP).

## À améliorer
- Sur mobile, si l'hôte quitte l'appli (appel, écran éteint), les invités sont déconnectés.
- Garder l'inventaire de l'invité entre deux sessions.
- Partager la boutique et les pièces ? (à décider)
- Tester sur mobile.
