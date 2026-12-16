# Le Village des Esprits

Jeu Unity 6 (6000.7.0f1, URP 2D, Input System) : pixel art vu de dessus, PC et Android. On reconstruit un village japonais, avec Kurama le renard, des yokai, des créatures et plusieurs mondes. Pour comprendre le jeu, lire `Notes/` (commencer par `Notes/Accueil.md`).

## Parler avec l'utilisateur
- Toujours en français, court et simple.
- Dire clairement ce qui n'a pas été testé en jeu.
- Les idées de `Notes/Idées en suspens.md` restent en attente.

## Code
- Tout est dans `Assets/Village/Scripts` (espace de noms `Village.*`). Commentaires et textes en français.
- Les dessins sont faits en code : `PixelCanvas` (`Set` ne s'enchaîne pas), `SoftCanvas`.
- Les valeurs des `enum` s'ajoutent toujours à la fin, et l'ordre des boss ne change pas : la sauvegarde garde les numéros.
- Sauvegarde (`PlusState`, JsonUtility) : les anciennes parties doivent continuer à marcher. Un nouveau tableau doit être contrôlé dans `Fix()`.
- Fenêtres : `ShopUI.Instance.Open(titre, lignes)`, `UIFactory`, `P.Toast`, `P.Say`.
- Œuvres originales seulement : pas de personnages protégés. Le pack Ninja Adventure est en CC0.

## Sans Unity (session en ligne)
- On ne peut ni lancer le jeu, ni compiler avec Unity, ni fabriquer l'APK. Relire avec soin, et le dire.
- Ne pas modifier à la main les scènes `.unity` ni les fichiers `.meta` existants. Unity crée tout seul le `.meta` d'un nouveau script.
- Faire de petits commits clairs, pour tout récupérer et vérifier au retour sur le PC.
- Mettre à jour la note concernée dans `Notes/`.