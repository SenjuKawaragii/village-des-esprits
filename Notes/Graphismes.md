# Graphismes

Retour à l'[[Accueil]]

## Pack Ninja Adventure
- Auteurs : Pixel-boy et AAA. Licence CC0 : gratuit et libre, mais on les citera dans les crédits.
- Source : le dépôt GitHub officiel `pixel-boy/NinjaAdventure`, qui contient une partie du pack (5,6 Mo).
- Le pack complet (82 Mo) est sur itch.io : `pixel-boy.itch.io/ninja-adventure-asset-pack`.
- Rangé dans `Assets/Village/Art/NinjaAdventure`.

## Ce qui vient du pack
- Persos : ninja bleu et samouraï bleu (styles du joueur), samouraï vert (yokai possédé), sanglier (yokai).
- Décor : sol d'herbe, arbres, grands arbres, rochers, souches, buissons, ruines du vieux village, ancien temple.
- Maison construite : avant, la chaumière du pack ; depuis le 15/12/2026, dessinée par le jeu (voir plus bas).
- Interface : cœurs de vie, sabre.
- Musiques : « Village perdu » le jour, « Rêve » la nuit.

Les découpes du décor sont faites par le menu **Village → Créer la scène Village**, dans `NinjaAdventure/Decoupes`.

## Créatures dessinées par Claude
- **Dragon de flammes** (14/12/2026) : 96×96 pixels, soit 6 cases de large (6 fois la taille du joueur).
  Ailes de chauve-souris, crinière de flammes, ventre doré, fissures de lave, queue en pointe avec une crête qui brûle.
  2 images (ailes hautes / ailes basses) pour un battement d'ailes : `Art/Creatures/DragonFlamme_1.png` et `_2.png`.
  Aperçu : ![[Images/DragonFlamme_apercu.png]]
- Les images de `Art/Creatures` s'importent toutes seules en pixel art net (16 px = 1 case, pied en bas au centre).
- Le script qui dessine le dragon est gardé dans `Outils/PixelArt/DragonFlamme.ps1`.
  Pour le refaire : `powershell -File Outils\PixelArt\DragonFlamme.ps1 -Out dragon.png -Frame 0` (ou `-Frame 1`).

## Pack complet (ajouté le 14/12/2026)
- Téléchargé depuis itch.io (90 Mo, licence CC0 vérifiée dans le zip). Le zip reste dans Téléchargements.
- On n'a copié que ce qui sert (28 fichiers, 108 Ko) dans `Assets/Village/Resources/NinjaPack` :
  - **Villageois** : 18 persos (Villager 1 à 6, Woman, OldMan 1 à 3, Boy, Monk 1 et 2, Master, Princess, Hunter, Samurai).
    Chaque nouveau villageois en prend un au hasard, différent des autres si possible.
  - **Décor** : lanterne (lampadaire à lanterne), clôture (palissade en bois), parcelle (terre du champ, avec des sillons
    ajoutés par le jeu et plus foncée quand elle est arrosée), grand torii rouge du sanctuaire de Kurama (3 cases de large,
    on passe sous l'arche).
  - **Icônes** : bois, pierre, graines de radis, graines de lune, radis.
- Ces images s'importent toutes seules en pixel art net (`Editor/NinjaPackImport.cs`).
- Si un fichier manque, le jeu reprend son dessin fait en code : rien ne casse.
- Les anciens villageois d'une sauvegarde gardent leur look ; seuls les nouveaux arrivants ont les persos du pack.

## Ajouté le 15/12/2026
- **Du pack (CC0)** : grands arbres des quatre saisons (`Decor/GrandArbre0` à `3`), animaux (dossier `Animaux`), police des titres (`Police/Titre.ttf`).
- **Dessiné par le jeu** :
  - les maisons (`Core/HouseArt.cs`) : pour changer une couleur de toit ou de rideau, modifier la liste `Specs` ;
  - les chemins, la place et le décor (`Decor/VillageArt.cs`) ;
  - les cadres, boutons et icônes (`UI/UIArt.cs`) ; les couleurs générales sont dans `UI/UIFactory.cs`.

## Encore dessiné par le jeu
Pas d'équivalent dans le pack : **Kurama le renard** (le pack n'a pas de renard ; ses six formes sont dans `Spirits/KuramaArt.cs`), la **carte** (`Plus/MapUI.cs`), la **fleur de lune**,
l'**âme de yokai** et les **cultures** en train de pousser.
Idées pour plus tard : un tanuki du pack (`Monster/Racoon`) comme 2e esprit, et la statue de tanuki pour son sanctuaire.

## Dans le pack, pour les prochaines étapes
- Boss : dragons, samouraïs géants, tengu, grenouille géante… (`Actor/Boss`).
- Monstres yokai : kappa, lanternes, champignons, esprits, chauves-souris… (`Actor/Monster`).
- Effets : coups, éclairs, fumée, particules (`FX`). Sons : 147 bruitages (`Audio`).
