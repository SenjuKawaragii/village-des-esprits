# Feuille de route

Retour à l'[[Accueil]]

- [x] 1. Perso qui se déplace, caméra pixel-perfect, scène Village
- [x] 2. Vrais graphismes Ninja Adventure (version GitHub du pack) + animation de marche — voir [[Graphismes]]
- [x] 3. Création du perso + plein écran F11 (dans le jeu compilé)
- [x] 4. Récolte (arbres, rochers) et inventaire (10 cases)
- [x] 5. Construction : parcelle, clôture, lanterne, maison
- [x] 6. Ferme (radis, fleur de lune) et cycle jour/nuit
- [x] 7. Esprit-renard compagnon (Kurama) — voir [[Esprits et villageois]]
- [x] 8. Villageois qui s'installent dans les maisons, avec un métier — voir [[Esprits et villageois]]
- [x] 9. Combat au sabre et yokai — voir [[Combat et yokai]]
- [~] 10. Coop en ligne (jusqu'à 4, par adresse IP) — codée, à tester dans Unity — voir [[Coop en ligne]]
- [~] Bonus : Monde des esprits (grotte, expéditions, créatures à capturer) — codé, à tester dans Unity — voir [[Monde des esprits]]
- [x] 11. Sauvegarde complète, écran titre, menu pause, options, sons et musique

## Sauvegarde
Fichier `village_sauvegarde.json` dans le dossier de données de Unity (`Application.persistentDataPath`).
Elle contient : perso, position, inventaire, pièces, jour et heure, bâtiments, cultures, ressources récoltées, villageois, et si Kurama est apprivoisé.
Elle se fait automatiquement chaque matin et en quittant le jeu, ou à la main dans le menu pause.

## Sons et musique
Tout est généré par le jeu, sans fichier audio. La musique est jouée façon koto sur une gamme japonaise, plus calme la nuit. Le volume se règle dans Options.
Plus tard, on pourra mettre de vrais sons, par exemple ceux du pack Ninja Adventure.

## Limites actuelles
- Le dépôt GitHub ne contient qu'une partie du pack : la lanterne, la clôture, la parcelle, les cultures, le renard et les icônes sont encore dessinés en code. Le pack complet (82 Mo) est sur itch.io.
- Pas d'arrosoir : on arrose avec le bouton d'action.
- Les villageois ne dorment pas encore *dans* la maison (ils disparaissent à la porte).
