# Refonte du village de base (décidée le 14/12/2026)

Retour à l'[[Accueil]] · [[Feuille de route]]

## Pourquoi
Avis du joueur après test : « les PNJ sont inutiles, la récolte de ressources est ennuyante, ça donne pas envie de rester ».
- Les PNJ ne font que vendre ou déposer des objets le matin : ce sont des distributeurs, pas des personnages.
- Récolter = taper 5 fois un arbre, attendre, recommencer. Ni surprise ni choix.
- Pas d'objectif clair, rien qui donne envie de faire « encore un petit truc ».

Les autres mondes ([[Monde des esprits]], Kagetsuki) sont **mis de côté** : on se concentre sur le monde de base.

## Direction choisie : les deux mélangés
- **Le jour, un village vivant** : les PNJ ont un caractère, des demandes et de l'amitié ; ils travaillent pour toi.
- **La nuit et en forêt, ta bande** : tu recrutes des villageois comme coéquipiers, ils te suivent et se battent contre les yokai.

## Fait le 14/12/2026 : l'arrivée dans la tempête + les quêtes (pas encore testé dans Unity)
- **Nouvelle partie → cinématique** (après la création du perso, ~25 s, bouton « Passer ▶ » ou Échap/Espace) :
  écran noir, on arrive à pied sous la pluie avec des éclairs, la caméra montre les maisons effondrées,
  les décombres, le torii brisé, puis le perso dit qu'il va tout reconstruire.
- **Village en ruine** au début : 2 maisons effondrées, 4 tas de décombres, le torii du sanctuaire cassé.
  Kurama se cache tant que le torii n'est pas réparé. Il pleut jusqu'à ce qu'on ait réparé la première maison.
- Une maison réparée devient une vraie maison : un villageois peut venir y habiter.
- **Suivi de quête** en haut à droite (✔ quand un objectif est atteint). Récompense + annonce de la quête suivante.
- Les quêtes :
  1. Un abri contre la tempête : 6 bois, 2 pierres, réparer la vieille maison → 15 pièces + 4 graines de radis, fin de la pluie.
  2. Dégager le village : déblayer les 4 décombres (chacun donne 2 bois + 1 pierre) → 20 pièces.
  3. Le premier potager : 3 parcelles + récolter un radis → 15 pièces + 2 graines de lune.
  4. Le sanctuaire brisé : réparer le torii (10 bois, 5 pierres) + offrir un radis à Kurama → 30 pièces.
  5. Rallumer les lanternes : 2 lanternes → 25 pièces.
  6. La nuit des yokai : chasser 3 yokai → 40 pièces + 1 âme de yokai.
  7. Un village qui revit : réparer la maison près du chemin (12 bois, 6 pierres) + 2 villageois → 60 pièces.
- Code : `Assets/Village/Scripts/Story/` (`StoryManager` = cinématique + quêtes + suivi, `StoryWorld` = ruines, décombres, pluie).
- Vieille sauvegarde : pas de cinématique, les quêtes commencent au début, les ruines sous un bâtiment déjà construit disparaissent.
- Coop : l'histoire ne se joue que chez l'hôte pour l'instant.

## Fait le 14/12/2026 (suite) : les actes II et III, la grotte, le Transporteur
- **Le village ressemble à un village** : des chemins de terre et une place pavée sont dessinés au sol (carrefour au centre). Les arbres et rochers qui gênaient sont retirés.
- **Nouvelles constructions** (menu Construire à onglets Ferme / Maisons / Village / Déco, avec un outil Démolir qui rend la moitié du prix) :
  - 6 maisons ; une échoppe de ramen (8 pièces = soin complet) ; une auberge (dormir la nuit, 5 pièces) ; puits (arrose les parcelles voisines chaque matin) ; étal (pièces chaque matin selon les habitants).
  - Chemins, dalles, bancs, charrettes, linge, épouvantail, bannière, tonneau, lanternes de papier, 4 statues.
  - Une note de **beauté du village**.
  - Certaines constructions se débloquent avec l'histoire.
- **Nouveaux objets** : minerai de fer, lingot de fer, cristal d'esprit.
- **Les sites en ruine** (à réparer à la bonne quête) : vieille maison, maison près du chemin, puits de la place, étal du marché, maison effondrée (nord-ouest), maison au toit percé (nord-est), la forge, et le Transporteur.
- **Les quêtes 8 à 20** :
  - **Acte II, le cœur du village**
    8. La place du village : réparer le puits et lire le tableau.
    9. Tracer les chemins : 10 chemins ou dalles, 3 massifs de fleurs.
    10. Le marché : réparer l'étal, avoir 3 villageois.
    11. De nouveaux voisins : réparer 2 maisons, avoir 5 villageois.
    12. Un village fleuri : beauté de 50 et une statue.
    13. La forge de Genzo : réparer la forge, parler à Genzo le forgeron.
  - **Acte III, le secret du gardien**
    14. La tombe du gardien, la nuit : on y trouve le journal qui parle du Transporteur.
    15. Le temple de la forêt (sud-ouest) : dégager l'escalier effondré avec 8 bois.
    16. Sous le temple : descendre dans la grotte, miner 6 minerais, ouvrir le sceau avec l'énigme des 3 braseros (ordre : est, nord, ouest).
    17. Le cœur de la grotte : vaincre les 3 gardiens samouraïs, ouvrir le coffre (les plans), récolter 3 cristaux.
    18. La forge rallumée : 5 lingots, puis une hache ou une pioche de fer (outils plus rapides ; la pioche donne parfois du minerai).
    19. Le Transporteur : reconstruire l'arche devant le vieux temple (20 pierres, 5 lingots, 3 cristaux).
    20. Réveiller le Transporteur : lui offrir 5 âmes de yokai, puis le réveiller la nuit. Le passage vers le monde des esprits est « bientôt ».
- **La flèche de quête** montre où aller, même pour entrer dans la grotte ou en sortir.
- Code : `Story/StoryQuests.cs` (la liste des quêtes), `Story/CaveDungeon.cs` (la grotte), `Building/VillageBuildings.cs` (ce que font les constructions).
- **À faire plus tard** : brancher le Transporteur réveillé sur le vrai portail (`RealmManager.Enabled`) ; la grotte n'est pas jouable en coop.
## Fait le 14/12/2026 (soir) : intérieurs, meubles, dormir
- **On entre dans les bâtiments** (maisons, échoppe de ramen, auberge) : bouton Action devant la porte. On ressort en franchissant la porte vers le bas.
  - Chaque bâtiment a sa propre pièce, construite loin de la carte (`Interiors/InteriorManager.cs`).
  - Le temps continue de passer dedans, avec une lumière douce et chaude.
- **Les pièces** : tatamis, murs avec poutres et fenêtres shoji, paillasson.
  - Maison : un futon déjà installé.
  - Échoppe : comptoir à ramen (8 pièces pour tous les cœurs), cuisinier, marmite.
  - Auberge : 3 lits à 5 pièces, une aubergiste.
- **Meubles** (menu Construire → onglet Meubles, seulement à l'intérieur) : 26 meubles du pack (dossier `Resources/NinjaPack/Meubles`, découpés par `DecoupeConstructions.ps1 -Jeu meubles`).
  - Lits : on dort.
  - Marmite : on cuisine une soupe de radis (3 cœurs) ou un ragoût de l'esprit (tous les cœurs).
  - Bibliothèques : on lit des livres (histoire du village, astuces).
  - Autel des ancêtres : une prière par jour = un cadeau.
  - Lampe andon : de la lumière.
  - Chaque meuble ajoute du **confort**.
- **Dormir** dans un lit, à partir de 17 h : fondu au noir, les yokai partent, le matin arrive, tous les cœurs reviennent.
  - Confort 10 : graines au réveil.
  - Confort 20 : + 15 pièces.
  - Confort 35 : + une graine de fleur de lune de Kurama.
- Démolir une maison meublée est refusé tant qu'il reste des meubles dedans.
## Fait le 15/12/2026 : Rimuru, la vie du village, Kurama qui grandit
- **Quêtes du début plus rapides** : « Le premier potager » (donnée par Rimuru) demande de construire, planter et arroser 3 parcelles, le jour même. Plus besoin d'attendre la récolte. Rimuru donne 3 radis pour Kurama.
- **Rimuru, le premier habitant** (l'ancien « Aoi », image `Resources/NinjaPack/Villageois/Rimuru.png`, faite par `Outils/PixelArt/Villageois_Rimuru.ps1`).
  - Il arrive à la fin de la première quête et vit dans la vieille maison. Il ne prend pas de place aux autres villageois ; il compte comme habitant dans les quêtes.
  - Amitié de 0 à 10 cœurs : on lui parle une fois par jour et on lui offre un cadeau par jour. Il adore les sushis, les koïs et le ragoût.
  - Ce que l'amitié débloque :
    - 2 cœurs : il se balade avec toi (« Viens, on se balade ! »), il te suit partout, même dans les maisons et la grotte ;
    - 4 cœurs : il combat les yokai ;
    - 5 cœurs : il reste dehors la nuit avec toi ;
    - 6 cœurs : un cadeau chaque matin ;
    - 8 cœurs : il t'aide à récolter ;
    - 10 cœurs : meilleurs amis, avec un gros cadeau.
  - La nuit, il dort chez lui : on le voit dans sa pièce.
  - Code : `Life/RimuruNpc.cs`.
- **Villageois vivants** (`Villagers/Villager.cs`) : chacun a une journée.
  - Matin : au travail, on le voit faire. La marchande tient l'étal, le jardinier arrose vraiment les parcelles, le bûcheron et le tailleur travaillent près des arbres et des rochers.
  - Après-midi : il se promène près de chez lui.
  - Soir : il va sur la place.
  - Nuit : il est chez lui, à côté du lit.
  - Amitié 0–10 : discuter, offrir (chacun a son plat préféré).
  - Demandes du jour (bulle « ! ») : pièces et amitié.
  - À 5 cœurs : meilleurs prix et plus de bois ou de pierre. À 8 cœurs : petits cadeaux.
  - Nouveautés aux échoppes : la marchande achète poissons et sushis ; le bûcheron vend des planches, le tailleur des briques.
- **Kurama grandit : de 1 à 9 queues** (`Spirits/KitsuPowers.cs`).
  - Il gagne de l'« esprit » quand on le caresse (1 fois par jour), qu'on le nourrit, qu'on bat des yokai près de lui et qu'on termine des quêtes. Parler à Kurama ouvre son menu.
  - Les pouvoirs, par nombre de queues :
    - 2 : sa lueur fait fuir les yokai ;
    - 3 : récolte bénie ;
    - 4 : tu marches plus vite ;
    - 5 : il lance des kitsunebi sur les yokai ;
    - 6 : il arrose les parcelles chaque matin ;
    - 7 : il annule un coup par jour ;
    - 8 : un cœur de plus ;
    - 9 : il te ramène d'un bond au sanctuaire, avec une aura dorée.
  - **L'apparence est séparée** (`KitsuTailsVisual`) : pour les nouvelles images de Kurama, mettre `KitsuPowers.ShowTailSprites = false` ou supprimer ce composant. Les pouvoirs restent.
- **Saisons, fêtes, météo** (`Life/LifeManager.cs`).
  - Les saisons durent 7 jours : printemps (pétales), été, automne (feuilles rousses, +1 à chaque récolte), hiver (neige, sol bleuté).
  - La saison et la météo s'affichent sous l'horloge.
  - Météo du jour :
    - pluie : elle arrose toutes les cultures ;
    - orage : éclairs et plus de yokai la nuit ;
    - neige.
  - Une fête le 4e jour de chaque saison, sur la place décorée de lanternes :
    - Hanami : pique-nique sous le cerisier ;
    - Tanabata : un vœu au choix ; la nuit, des lanternes s'envolent ;
    - Tsukimi : la marchande paie double ;
    - Nouvel an : on sonne la cloche.
- **Onsen** (Construire → Village, après « La place du village ») : un bain par jour rend tous les cœurs et adoucit les coups jusqu'au lendemain matin.
- **Établi** (dès le début) : on fabrique des planches, des briques, du papier et une canne à pêche (2 planches + 1 papier).
- **Pêche** :
  - Il y a un étang naturel à l'est du village, et on peut construire des étangs.
  - Avec la canne, on attend que le bouchon plonge, puis on ferre vite.
  - On attrape des poissons, ou des koïs dorés, plus fréquents sous la pluie et la nuit.
  - Recette de sushi à la marmite : poisson + radis.
  - **Aquarium** (meuble) : il coûte un koï.
- **Coffre de rangement** : tous les coffres partagent le même contenu. Une fenêtre en deux colonnes, sac et coffre, et un bouton « Tout ranger ». Quand le sac est plein, ce qu'on reçoit va dans le coffre.
- Sauvegarde : tout cela est dans `SaveData.life` (LifeState).
- **Non testé dans Unity** : le code compile. À vérifier en jeu :
  - la place de l'étang naturel (13,-7) ;
  - les tailles de la vapeur de l'onsen et des queues de Kurama ;
  - les couleurs des saisons.
## Grande mise à jour : idées 29 à 56 (15 décembre 2026)
Le code est dans `Assets/Village/Scripts/Plus/`. Les idées mises de côté sont dans [[Idées en suspens]].

- **Combat** : arc, bâton, éventail et ofuda de feu, avec un coup spécial chacun. Expérience et compétences (Journal → Compétences).
- **Défense** : tour de garde, piège ofuda, clochette, brasero. **Nuit rouge** la dernière nuit de chaque saison (jour 7) : les yokai attaquent en nombre, on défend ensemble.
- **Exploration** : forêt profonde à l'ouest du village, avec trois obstacles (rocher, rivière, brume) et trois donjons (mine, temple englouti, tour des yokai). Coffres cachés et carte au trésor en quatre indices.
- **Rimuru** : une histoire en chapitres, des niveaux, un duel final au sommet enneigé.
- **Villageois** : scènes d'amitié, mariages, enfants, ami invité dans une maison vide, tableau des demandes, rumeurs, lettres.
- **Fêtes** : quatre mini-jeux, feux d'artifice, boules de neige et bonhommes en hiver, calendrier et anniversaires.
- **Confort** : journal, carte, musée, mode photo, sac plus grand (vendu par la marchande), outils d'esprit chez Genzo, bouton Action intelligent sur mobile, musiques et bruits selon la saison et l'heure, « ✔ sauvegardé » chaque matin.
- **Coop** : rôles, défi d'équipe, cadeaux et petits mots. Les zones (forêt, donjons, sommet) se jouent en solo pour l'instant.

### Ce qui a été vérifié
- Parcours automatique dans Unity, sur une copie du projet : constructions, scènes, armes, donjons, trésor, fêtes, sauvegarde puis rechargement.
- Corrigé grâce à ce parcours : la pluie de la tempête tombait sous terre, les poissons rouges étaient marron, une bulle de dialogue restait derrière les scènes.
- **Pas vérifié** : la coop à deux, l'écran tactile, la manette, le son, et l'équilibrage (difficulté, prix).
## Grand embellissement et lieux à visiter (15 décembre 2026)
- **On entre partout, même quand c'est vide** : 11 lieux abandonnés (4 maisons du village, 3 du hameau de l'est, la ferme et la grange du sud, l'ancien temple, le temple de la montagne).
  - Chaque lieu a un mot à lire et un vieux coffre à fouiller une seule fois.
  - On entre avec Action, ou en marchant tout droit vers la porte. Devant une ruine à réparer, on choisit entre réparer et visiter.
  - On ne peut pas meubler un lieu abandonné.
  - Le **musée** se visite : la conservatrice et les vitrines sont à l'intérieur.
- **Village** : maisons japonaises redessinées, chemins arrondis, place pavée avec une fleur de cerisier, ombres au sol, fumée des cheminées.
- **Décor vivant**, qui s'enrichit à chaque ruine réparée : lanternes de pierre, parterres, guirlandes de lampions, banc à ombrelle, porte du village.
  - Il s'efface là où on construit. Il n'est pas dans la sauvegarde.
  - Les grands arbres changent avec les saisons.
  - Deux chats, un chien et des poules à caresser ; papillons le jour, lucioles la nuit.
- **Interfaces** : cadres de bois et d'or, icônes pour les menus, horloge avec soleil ou lune, écran titre animé.
- Code : `Interiors/RuinRooms.cs`, `Interiors/InteriorDecor.cs`, `Decor/`, `Core/HouseArt.cs`, `UI/UIArt.cs`, `UI/TitleScreen.cs`.
- **Vérifié** dans Unity, sur une copie : entrer et sortir de chaque lieu, coffre, sauvegarde puis rechargement, images des menus, du jour, de la nuit et des saisons.
- **Pas vérifié** : la coop, l'écran tactile, la manette, et la fluidité sur téléphone.

## Nouvelle carte, et Kitsu devient Kurama (15 décembre 2026)
- **Carte (M)** : dessinée comme une vieille carte illustrée, selon l'état du village et la saison.
  - Zoom ×1 à ×3, déplacement en glissant, bouton « Où suis-je ? ».
  - On voit les habitants, Rimuru, Kurama et les amis avec leur vraie image. Quatre boutons cachent ou montrent les icônes.
  - Un clic pose un **repère** ; une flèche rose y mène dans le village. Le repère n'est pas dans la sauvegarde.
- **Kurama** est le nouveau nom de Kitsu, partout dans le jeu. Dans le code et la sauvegarde, les anciens noms restent (`KitsuPowers`, `kitsuXp`) pour que les parties en cours marchent toujours.
  - Quatre apparences au choix en lui parlant : Braise, Gardien blanc, Minuit, Grand Ancien. Le petit renard d'origine reste dans la liste.
  - Ses queues (1 à 9) font partie du dessin.
- Code : `Plus/MapUI.cs`, `Spirits/KuramaArt.cs`, `LifeState.kuramaLook` (0 = renard d'origine, 1 à 4 = les nouvelles apparences).
- **Vérifié** dans Unity, sur une copie : zoom, repère, les quatre apparences, sauvegarde puis rechargement.
- **Pas vérifié** : la molette et le glisser avec une vraie souris, l'écran tactile, la coop (l'apparence n'est pas envoyée aux amis).

## Construction améliorée et transformations de Kurama (15 décembre 2026)
- **Construire** : le fantôme suit la souris, avec une grille. En gardant le clic, on trace chemins, haies, clôtures et ruisseaux, qui se raccordent tout seuls.
  - Outils : Déplacer (gratuit ; une maison garde ses meubles et son habitant), Copier, Démolir (rend la moitié), Annuler (rend tout).
  - Retourner et changer de couleur. Les matériaux du coffre comptent aussi.
  - Les maisons de l'histoire ne se déplacent pas. En coop, on ne peut ni déplacer, ni démolir, ni annuler.
- **31 nouvelles constructions**, deux nouveaux onglets : Nature et Loisirs.
  - À utiliser : balançoire, tambour, feu de camp, fontaine, arbre à vœux, canon à confettis, moulin (2 planches par matin), bornes du renard (voyage rapide).
- **9 défis de bâtisseur** avec récompenses (bouton Défis).
- **Kurama** commence en Braise et débloque cinq formes par des événements : voir [[Esprits et villageois]]. Deux nouvelles formes : Sakura et Givre.
- Code : `Building/BuildMode.cs`, `Building/BuildArt.cs` (dessins), `Building/FunBuildings.cs` (objets à utiliser, défis), `Spirits/KitsuPowers.cs` (formes). `kuramaLook` : 0 = Braise, -1 = petit renard d'origine, 1 à 6 = les formes.
- **Vérifié** dans Unity, sur une copie : pose, tracé, annulation, déplacement d'une maison habitée et meublée, copie, formes, défis, sauvegarde puis rechargement.
- **Pas vérifié** : une vraie souris, la manette, l'écran tactile, la coop, une ancienne sauvegarde, et les cœurs rendus par le feu de camp et la balançoire.

## Plan proposé (par petites étapes)
### Phase 1 : des PNJ qui comptent + moins de corvée
- Chaque villageois a un nom, un caractère, des cœurs d'amitié et une **demande** du moment (« apporte-moi 3 radis » → récompense + amitié).
- Tu lui donnes un **travail** (bûcheron, mineur, jardinier) : on le **voit** aller couper, miner ou arroser. Ce qu'il récolte va dans le coffre du village.
- La récolte à la main devient plus rapide et plus vivante (moins de coups, bonus surprise).
- Un **tableau des projets du village** : des objectifs clairs (restaurer le sanctuaire, ouvrir la forge, construire le dojo…) qui débloquent des choses.
- Désactiver la touche G et le bouton Grotte (le code reste, au cas où).

### Phase 2 : la bande
- Un villageois avec assez d'amitié peut te **suivre** (2 au maximum au début) : il combat les yokai avec toi et gagne des niveaux.
- Chaque coéquipier a un talent (archer, garde, soigneur, ninja…).

### Phase 3 : l'aventure de nuit
- La forêt devient le terrain d'exploration : coffres, rencontres, yokai plus forts plus loin. Les bonnes ressources viennent de là.

## Le village agrandi (17 décembre 2026)
- La carte passe de 80 × 80 à **120 × 120 cases**. L'ancien village ne bouge pas, les sauvegardes restent bonnes (`Core/BigMap.cs`).
- **Huit lieux à découvrir** (`Decor/Lands.cs`) : grand lac (pêche), bambouseraie, verger des cerisiers, cercle des gardiens, source chaude cachée (elle soigne), grand champ de fleurs, camp des voyageurs, clairière des torii. Un cadeau et 40 pièces à la première visite.
- **Des habitants dans ces lieux** (17/12/2026, pas encore testé en jeu) : 14 bâtiments, 10 habitants (Daichi, Shizu, Takeo, Haruko, Seiran, Kinu, Hanae, Bunta, Ran, Itsuki) avec leurs boutiques et leurs quêtes. Frapper à la porte = parler à l'habitant ; on n'entre pas dans ces maisons.
- **Trois voyageurs** changent de lieu chaque jour : Momo (messagère), Fumio (conteur), Ryota (forgeron). Et un passant par lieu, de 6 h à 21 h.
- **Panneaux** au camp et à la porte sud du village : trois missions du jour (un colis, une chasse ou un tour, une demande d'objets ; les trois = 1 cristal), et la liste des lieux avec une flèche qui guide.
- **Une trouvaille par lieu et par jour.** Code : `Decor/LandLife.cs`, bâtiments dans `Core/BigMap.cs`, quêtes dans `Realms/SideQuests.cs` (monde « terres »).
- La fenêtre de la carte (M) est plus grande. Un lieu pas encore vu s'affiche « ? ? ? ».
- **Joystick flottant** (`UI/FloatingStick.cs`) : il vient sous le doigt, dans tout le coin en bas à gauche.

## Le grand monde : huit biomes (17 décembre 2026)
Pas encore testé en jeu : seulement relu et compilé.
- La carte passe à **300 × 300 cases**. Le village et ses terres (120 × 120) ne bougent pas, tout le neuf est autour.
- **Huit biomes**, comme une horloge : la côte (est), la forêt d'érables (nord-est), les terres de neige (nord), la forêt aux champignons (nord-ouest), les marais (ouest), la jungle (sud-ouest), le désert (sud), les terres de cendres (sud-est). Un chemin part des terres du village vers chacun.
- **Un grand lieu par biome** : Port des mouettes, Sanctuaire des érables, Refuge des neiges, Hameau des champignons, Cabanes du marais, Temple de la jungle, Oasis, Camp des cendres. 16 lieux à découvrir en tout.
- **Une borne du renard** apparaît dans chaque grand lieu découvert : on y revient d'un coup avec Kurama.
- **8 habitants** (Minato, Kaede, Yukio, Kinoko, Numa, Rei, Sunao, Enji), avec boutique et deux quêtes chacun. « La grande carte » de Rei : voir les 16 lieux.
- **8 coffres anciens**, un par biome, loin du chemin : trois gardiens à battre, puis 150 pièces, une rune et 2 cristaux. Les huit = 5 diamants. Ils s'affichent sur la carte quand le lieu du biome est découvert.
- **Ressources du pays** : corail et perles (côte), glace et fer céleste (neige), or (désert), charbon et pierres de feu (cendres), fer (marais), cristal (érables, champignons). Le précieux repousse en 15 minutes. On pêche dans la mer, les rivières et la vase ; la lave bloque le passage, elle ne brûle pas.
- La nuit, chaque biome a ses yokai habituels.
- **Téléphone** : la carte est découpée en carrés de 20 cases, construits quand on approche et endormis quand on s'éloigne.
- Code : `Decor/BiomeMap.cs` (le plan), `Decor/BiomeArt.cs` (dessins), `Decor/Biomes.cs` (sol, plantes, coffres, bornes).

## Les événements du monde (17 décembre 2026)
Pas encore testé en jeu. Toutes les 2 ou 3 minutes environ, quand on est dehors, il se passe quelque chose pas loin. Un seul à la fois, marqué sur la carte, avec la flèche du repère (`Plus/WorldEvents.cs`).
- Pluie d'étoiles et lucioles (la nuit), bulles d'esprit (le jour), champignons pressés, course des fanions, pierres qui chantent, convoi attaqué, oni géant (dès le jour 4), caravane lointaine, feu follet vers un trésor.
- Tous les 10 événements réussis : 2 diamants. En coop, les combats d'événement n'arrivent que chez l'hôte.

## Les mini-donjons des biomes (19 décembre 2026)
Idées 1 et 2 de [[100 idées des biomes]]. Pas encore testé en jeu : relu, et vérifié sans Unity (vérification partielle).
- **Une entrée par biome**, plus loin que le grand lieu. Elle est marquée sur la carte (M) dès que le grand lieu du biome est découvert. Le journal (J → Quêtes) montre ceux qui sont réussis.
- **Trois salles** : une énigme, puis les gardiens (trois yokai aux couleurs du biome), puis le grand yokai du biome et son coffre. Solo seulement, comme la forêt profonde. Le temps du village s'arrête.

| Biome | Donjon | Énigme | Grand yokai | Trophée |
|---|---|---|---|---|
| Côte | L'épave engloutie | pousser 3 tonneaux sur les dalles | Kanigami, le crabe-roi | pince |
| Érables | Le sanctuaire rouge | allumer 5 lanternes rouges en cercle | Kōyō, le cerf d'érable | bois de cerf |
| Neiges | La grotte de glace | mélodie du grand cristal (5 notes) | Hyōga, le loup des glaces | croc |
| Champignons | Le terrier des spores | réveiller 4 champignons cachés en moins de 40 s | Kinokobō, le moine-champignon | chapeau |
| Marais | La hutte noyée | chanson de la grenouille de pierre (4 notes) | Ōgama, le crapaud géant | perle |
| Jungle | Le temple des lianes | couper les lianes, trouver 3 leviers, les tirer dans l'ordre soleil → lune → étoile | Shōjō, le singe rouge | masque |
| Désert | La pyramide des sables | pousser 3 blocs de grès | Sunagami, le scarabée des sables | carapace |
| Cendres | La forge éteinte | allumer 5 braseros en cercle | Hinezumi, le rat de feu | queue de feu |

- **Première victoire** : 250 pièces, le trophée, 4 ressources du biome, 1 diamant. Les huit = 5 diamants de plus.
- **Ensuite** : le boss revient un peu plus solide (vie ×1,25), et le coffre donne 80 pièces, 2 ressources et 1 cristal, une fois par jour.
- Les trophées sont des objets du sac (pour l'instant). Les exposer dans les maisons, c'est l'idée 76.
- Les grands yokai sont dessinés par le jeu (`Realms/BiomeBossArt.cs`) et se battent comme ceux des autres mondes : attaques annoncées en rouge au sol, colère à mi-vie, petites créatures appelées en renfort.
- Code : `Plus/ZonesBiome.cs` (les donjons), `Plus/BiomeDungeonArt.cs` (sol, objets, trophées), `Realms/BiomeBossArt.cs` (les boss), entrées dans `Decor/BiomeMap.cs` (`Dungeons`). Les énigmes de `Plus/Zones.cs` ont été rendues réutilisables, sans changer la forêt profonde.
- Sauvegarde : `biomeDungeons` (un bit par donjon réussi) et `biomeDungeonDay` (contrôlé dans `Fix()`). Les anciennes parties marchent.
- **À vérifier en jeu** : la taille et le dessin des 8 boss, la difficulté (vie et dégâts), la place des entrées (pas dans l'eau ni la lave), le texte de la carte du journal, et la forêt profonde (ses énigmes ont été déplacées dans des fonctions communes).

## La vie des biomes (19 décembre 2026)
Idées 3 à 10 de [[100 idées des biomes]]. Pas encore testé en jeu : relu, et vérifié sans Unity (vérification partielle).
- **Froid et chaleur (3)** : froid dans les neiges et dans le désert la nuit ; chaleur dans le désert le jour et dans les cendres. Une jauge monte en 80 s environ (deux fois plus vite pendant une tempête). À moitié : un message avec les remèdes et un petit signe au-dessus de la tête (flocon ou soleil). Pleine : un quart de cœur perdu toutes les 6 s, sans jamais descendre sous un demi-cœur.
  - À l'abri : près du grand lieu du biome, du campement, ou d'un brasero ou feu de camp construit.
  - Soupe ou ragoût : plus froid pendant 4 min. Sushi, onigiri ou dango : plus chaud pendant 4 min (on peut les manger même avec tous ses cœurs, quand ça aide). Près de l'eau, on a moins chaud. Une fourrure dans le sac : le froid monte deux fois moins vite.
- **Tempêtes (4)** : blizzard (neiges), tempête de sable (désert), pluie de cendres (cendres). De temps en temps, une à deux minutes. Un voile de couleur couvre l'écran, et contre le vent (vers l'est) on avance moins vite, sauf sous la pluie de cendres.
- **La barque (5)** : au ponton de la côte (baie à l'est du grand lieu). On monte, on navigue seulement sur la mer, et on descend en poussant contre la terre. Elle reste là où on la laisse. Trois îles au large (l'île aux mouettes, l'île aux tortues, le rocher aux perles), chacune avec un coffre qui se remplit chaque jour (60 pièces, perles, coraux, parfois un diamant).
- **La glace (6)** : sur les lacs gelés des neiges, on glisse (on met du temps à partir et à s'arrêter).
- **Les lianes (7)** : au bord des rivières de la jungle, deux arbres à liane se font face. « S'élancer avec la liane » fait sauter de l'autre côté.
- **Les sables mouvants (8)** : de petites taches dans le désert, loin du chemin et de l'oasis. On s'enfonce (on ralentit), et au bout de 2,5 s on tombe dans une salle cachée : un coffre par tache et par jour (50 pièces, minerai d'or, un objet en plus, parfois un diamant), parfois gardé par deux sangliers dorés. L'escalier ramène sur le sable dur. En coop, on se dégage seulement.
- **Les champignons rebondissants (9)** : dans la forêt aux champignons, ils font sauter loin devant soi, par-dessus tout. Parfois, un cercle de champignons géants, fermé : on y entre et on en sort en rebondissant, et un panier de cueilleur attend au milieu (une fois par jour).
- **Armures du climat** (ajoutées ensuite) : armure de fourrure (contre le froid) et armure de soie (contre la chaleur), 5 pièces chacune, à fabriquer. Chaque pièce : −20 % ; les cinq : plus de froid ou de chaleur du tout. Voir [[Combat et yokai]].
- **Le campement (10)** : « Campement » à l'établi (onglet armes et outils : 4 planches, 6 papiers, 4 bois). On le pose dehors devant soi (on le garde, on peut le déplacer). On y dort comme dans un lit (confort 12), son feu réchauffe, et la pierre-renard peut y emmener.
- Code : `Decor/BiomeLife.cs` (dangers, tempêtes, glace, sables, lianes, champignons, îles), `Decor/Boat.cs`, `Plus/Camp.cs`, `Plus/ZonesSand.cs` (salle cachée), `Decor/BiomeLifeArt.cs` (dessins). Nouveau sol `Mouvant` et îles dans `Decor/BiomeMap.cs`. Nouvelles particules (blizzard, sable, cendre) dans `Life/LifeManager.cs` et `Life/LifeArt.cs`. Le moteur du joueur a `slide` (glace) et `steer` (barque).
- Sauvegarde : `biomeFinds` et `biomeFindsDay` (trouvailles du jour, contrôlé dans `Fix()`), `boatX`/`boatY`, `campSet`/`campX`/`campY`. Les anciennes parties marchent (barque au ponton, pas de campement).
- **À vérifier en jeu** : la quantité de sables mouvants (réglage du bruit), la place des îles et du ponton, la conduite de la barque au bord de l'eau, le dessin du saut (liane, champignon), l'équilibre du froid et du chaud, la couleur du voile de tempête, et que le joueur n'est jamais bloqué dans le cercle de champignons.

## Brouillard, renommée, nuits, souvenirs et Nouvelle partie + (19 décembre 2026)
Idées 11 et 65 à 70 de [[100 idées des biomes]] (la 12, les tours de guet, est abandonnée). Pas encore testé en jeu : relu, et vérifié sans Unity (vérification partielle).
- **Le brouillard de la carte (11)** : sur la carte (M), tout ce qu'on n'a pas encore vu est recouvert de poussière couleur parchemin. On découvre tout autour de soi en marchant (14 tuiles). Les terres du village sont connues dès le début. Une ancienne partie découvre aussi les lieux déjà trouvés. Les lieux abandonnés et les bornes du renard ne sont marqués qu'une fois découverts. La carte affiche le pourcentage découvert.
- **La réputation dans chaque biome (67)** : rangs Inconnu, Voyageur (15), Ami (40), Héros (80), Légende (150). On en gagne en finissant les quêtes de l'habitant du biome (+25), en battant des yokai dans le biome (+1), avec les coffres anciens (+20), le donjon du biome (+30), les trésors des îles, paniers et salles des sables (+3), et les lettres (+2). À chaque nouveau rang, l'habitant envoie une lettre avec un cadeau.
- **Les lettres des habitants lointains (68)** : tous les deux jours, un habitant d'un biome qu'on a rencontré écrit (3 lettres chacun, avec un petit cadeau de son biome). Elles arrivent dans la boîte aux lettres du village, avant le courrier des villageois (même en coop).
- **Les titres (69)** : 19 titres (Explorateur, Cartographe, Ami des huit terres, Légende vivante, Gardien de la nuit, Mémoire du village, Héros du village, Renard de retour…). Un message quand on en gagne un. Journal → Renommée : cliquer sur un titre pour le porter, en lettres dorées au-dessus de la tête.
- **Les quêtes de la nuit (65)** : de 20 h à 5 h, Hotaru, un petit esprit-lanterne, flotte près de la place. Une quête par nuit, finie avant l'aube sinon elle s'éteint : 6 lucioles à attraper dans le village, 5 yokai à vaincre, 4 lanternes des ancêtres à rallumer, ou un enfant esprit perdu dans un lieu découvert (marqué sur la carte). Récompense : 50 à 95 pièces, un cristal.
- **Les souvenirs du village (66)** : la pierre des souvenirs, à côté du sanctuaire de Kurama. Cinq souvenirs couleur sépia, débloqués en avançant : la fondation (Chiyo, Tetsu, Hana), la première fête, le petit renard (Kurama enfant), la grande tempête, la promesse du vieux gardien. On parle aux gens d'autrefois et on fait quelques gestes ; la première fois : 80 pièces et un cristal. Solo.
- **La Nouvelle partie + (70)** : à la pierre des souvenirs, une fois la grande histoire finie (solo). Tout recommence, mais on garde les pièces, le sac, les armures, les améliorations et runes, la pioche, le grand sac, les titres et les souvenirs. Les yokai de la nuit ont +50 % de vie et +1 dégât par Nouvelle partie + (+2 au plus). La partie actuelle est remplacée.
- Code : `Plus/Fog.cs`, `Plus/Fame.cs` (réputation, lettres, titres), `Plus/NightQuests.cs`, `Plus/Memories.cs` et `Plus/ZonesMemory.cs`, `Plus/NewGamePlus.cs`, `Plus/JournalFame.cs` (onglet Renommée du journal). Branché dans la carte, la boîte aux lettres, les quêtes des voyageurs, le menu titre (relance de la Nouvelle partie +) et l'apparition des yokai.
- Sauvegarde : `fog`, `fogReady`, `biomeRep`, `farMail`, `farMailDay`, `titlesWon`, `titleOn`, `nightQuest`, `nightKey`, `nightProgress`, `nightQuestsDone`, `nightX`, `nightY`, `memoriesSeen`, `ngPlus` (les tableaux et la liste sont contrôlés dans `Fix()`). Les anciennes parties marchent. La Nouvelle partie + passe par un petit fichier à part (PlayerPrefs) le temps de relancer la scène.
- **À vérifier en jeu** : la vitesse d'ouverture de la carte avec la poussière, le titre au-dessus de la tête (texte 3D : taille, netteté, qu'il s'affiche bien), la place de Hotaru et de la pierre des souvenirs (pas dans un bâtiment), les décors des souvenirs, que la Nouvelle partie + garde bien le sac (la cinématique de départ ne doit pas le vider), et le onzième onglet du journal.

## Trois emplacements de partie (19 décembre 2026)
Pas encore testé en jeu : relu, et vérifié sans Unity (vérification partielle).
- Menu titre → Solo : trois boutons « Partie 1 », « Partie 2 », « Partie 3 », avec un petit résumé (jour, pièces…), ou « nouvelle partie » si l'emplacement est vide. Cliquer charge la partie, ou en commence une nouvelle dans cet emplacement.
- « Effacer » à côté de chaque partie : il faut cliquer deux fois en moins de 3 s.
- Rien n'est relié : chaque partie a sa sauvegarde et son apparence. La Nouvelle partie + reste dans son emplacement. En coop, l'hôte qui commence une nouvelle partie prend le premier emplacement libre.
- Fichiers : `village_sauvegarde.json` (partie 1, l'ancien nom : les anciennes parties s'y retrouvent), `village_sauvegarde_2.json`, `village_sauvegarde_3.json`. Code : `Save/SaveSystem.cs`, `UI/GameMenus.cs`, `Character/CharacterAppearance.cs`.
- **À vérifier en jeu** : la place des boutons (surtout « Effacer »), et qu'aucune chose d'une partie ne passe dans une autre en changeant d'emplacement.

## Exploration, bouteilles, cascades, stèles et temples (19 décembre 2026)
Idées 14 à 18 de [[100 idées des biomes]] (13, 19 et 20 abandonnées). Pas encore testé en jeu : relu, et vérifié sans Unity (vérification partielle).
- **Exploration de chaque biome (14)** : d'après le brouillard de la carte, chaque biome a son pourcentage (seule la terre compte ; 100 % = 95 % des cases, pour les coins impossibles à voir). À 25 % : 50 pièces ; 50 % : 100 pièces et le cadeau du grand lieu du biome ; 75 % : 200 pièces et 2 cristaux ; 100 % : 400 pièces et un diamant. Plus de la renommée et de l'expérience. Le pourcentage est dans le journal (Renommée), à côté de la réputation.
- **Messages en bouteille (15)** : chaque jour, une bouteille s'échoue au bord de l'eau, sur la plage de la côte (un message quand on arrive dans le biome). Le message dit où creuser : la direction et la distance depuis le grand lieu d'un biome, et la carte montre une zone. Sur place, de la terre retournée : 120 à 200 pièces, des objets précieux, parfois un diamant ou un objet ancien pour le musée. Pas de nouvelle bouteille tant que le trésor n'est pas déterré. Seize cachettes, deux par biome.
- **Cascades (16)** : huit cascades (érables, neiges, champignons, jungle, deux chacun). Seules quatre cachent un passage : derrière l'eau, on devine un creux plus sombre. « Regarder derrière la cascade » : sur les autres, rien que de la roche. Le passage mène à une grotte bleue avec une stèle, des cristaux et, la première fois, un coffre (150 pièces, 3 cristaux, 1 diamant).
- **Stèles de l'ancien monde (17)** : douze stèles, huit dehors (une par biome) et quatre dans les grottes des cascades. Lues dans l'ordre, elles racontent le Pays des Mille Lanternes, ses huit gardiens, le serpent qui dévore les mondes, la chute, la lanterne confiée à un renard, et les neuf portes. Journal → Renommée : on y relit celles qu'on a trouvées.
- **Temples à énigmes (18)** : quatre temples (neiges, jungle, désert, cendres), chacun avec une salle de blocs à pousser sur des dalles, de plus en plus difficile (7, 8, 14 et 13 poussées au moins ; toutes vérifiées avec un petit solveur). Quand les dalles sont couvertes, le sceau s'ouvre sur le coffre (une seule fois : pièces, cristaux, lingots d'or, diamant pour les deux derniers). Coincé ? Le levier de l'entrée, ou pousser quatre fois un bloc qui ne bouge pas, remet tout en place.
- **Six titres de plus** : Arpenteur, Arpenteur des huit terres, Chasseur de trésors, Œil de lynx, Lecteur de pierres, Maître des blocs.
- La carte (M) marque les temples, les cascades et les stèles une fois découverts, et la zone du trésor de la bouteille.
- Code : `Plus/Explore.cs`, `Plus/Bottles.cs`, `Plus/Landmarks.cs` (stèles, cascades, entrées des temples), `Plus/ZonesFalls.cs`, `Plus/ZonesPuzzle.cs`, `Plus/LandmarkArt.cs` (dessins). Les places sont dans `Decor/BiomeMap.cs` (`Falls`, `FallSecret`, `Steles`, `Temples`, `Hideouts`) : rien ne pousse autour, et pas d'eau. Deux nouvelles zones à la fin de `ZoneKind` (Cascade, Enigme).
- Sauvegarde : `explored` (contrôlé dans `Fix()`), `stelesRead`, `fallsFound`, `templesDone`, `bottleDay`, `hideout`, `bottlesRead`, `hideoutsDug`. Les anciennes parties marchent (une partie déjà bien explorée reçoit d'un coup les récompenses d'exploration dues).
- **À vérifier en jeu** : la place des cascades, stèles, temples et cachettes (calculée hors du jeu d'après le terrain : rien dans l'eau, mais à confirmer), le dessin et l'eau qui coule des cascades, que le creux sombre se voie sans être trop évident, que l'on passe bien entre les murs des temples (couloirs d'une case) et que les blocs se poussent dans le bon sens, la bouteille au bord de l'eau, et l'équilibre des récompenses.

## Le monde ouvert immense (19 décembre 2026)
Pas encore testé en jeu : relu, et vérifié sans Unity (vérification partielle). Aucune des 100 idées ne le couvrait ; il prépare surtout les idées 51, 81, 86 et 91.
- **Cinq fois plus grand** : 680 × 680 cases au lieu de 300 × 300 (`BigMap.Half` = 340). L'ancienne carte reste exactement pareille au milieu : villages, donjons, coffres, cascades, stèles, temples… et les anciennes parties marchent.
- **Un climat logique** tout autour : plus froid au nord, plus chaud au sud, plus humide à l'ouest, plus sec à l'est, les volcans au sud-est, une grande baie de mer à l'est. Les biomes se mélangent par bandes, sans frontière droite.
- **Neuf nouveaux paysages** : taïga (entre prairie et neiges), savane (entre désert et forêt), mangrove (marais et jungle chauds au bord de l'eau), montagnes (crêtes avec des sommets infranchissables), glacier (tout au nord), prairie, forêt de bambous, forêt de cerisiers, canyon rouge. Quelques touches aussi dans l'ancienne carte (taïga au bord des neiges, cerisiers chez les érables, savane au bord du désert). Le nom du paysage s'affiche en entrant, avec sa météo. Pour le jeu (froid, renommée, exploration), chaque paysage compte dans un des huit biomes.
- **Nouveaux sols** : prairie, savane, aiguilles de pin, pétales, terre ocre, éboulis, roche (on ne passe pas), haut-fond (on marche dans l'eau peu profonde, plus lentement) et pont.
- **Rivières et montagnes** : de grandes rivières traversent les nouvelles terres, avec des gués (haut-fond) ; gelées dans le grand froid. Les crêtes ont des cols. Les barques peuvent remonter les rivières.
- **Routes** : chaque grand lieu a des routes vers le bord du monde, plus une grande route en anneau ; un pont en bois là où elles passent l'eau.
- **Arbres et décor dessinés** : pin, acacia, palétuvier, cerisier, arbre de prairie, herbes sèches, cailloux (`Decor/WildArt.cs`).
- **Fluidité** : seuls les morceaux de carte proches du joueur sont regardés ; les morceaux loin sont cachés, puis effacés (et refaits si on revient).
- **Carte (M)** : image de 1360 pixels (2 par case), zoom de 1 à 8, les nouveaux paysages y sont dessinés. Le brouillard couvre tout le monde (les anciennes parties gardent ce qu'elles avaient découvert).
- Aperçu calculé hors du jeu : `Images/monde-680.png` (nord en haut).
- Code : `Decor/BiomeMap.cs` (climat, `Paysage`, `Classify`, routes, rivières), `Decor/Biomes.cs` (chargement par morceaux, décor), `Decor/BiomeArt.cs`, `Decor/WildArt.cs`, `Plus/Fog.cs` (136 × 136, `Upgrade`), `Plus/MapUI.cs`. Nouvelles valeurs à la fin de `Ground` ; `Paysage` est nouveau.
- **À vérifier en jeu** : la fluidité sur téléphone (surtout en marchant vite), le temps d'ouverture de la carte, qu'on puisse aller partout (rien de bloqué par l'eau ou la roche), les couleurs et les dessins des nouveaux paysages, les ponts, et que les morceaux effacés reviennent bien.

## Nouvelle fenêtre de construction et boutons de l'écran (20 décembre 2026)
- **Boutons** : sous la vie, Perso, Journal et Carte. À droite de la vie, Menu, Inventaire et Construction.
  - Le bouton Fabriquer a disparu : l'établi est maintenant un onglet de la construction (la touche O marche toujours).
- **Fenêtre Construction**, au milieu de l'écran :
  - À gauche, les onglets avec une image : Récents (les 12 dernières constructions posées), Village, Maisons, Nature, Déco, Loisirs, Ferme. À l'intérieur : Récents et Meubles. En bas, Fabriquer ouvre l'établi, qui a un onglet « Construire (B) » pour revenir.
  - Au milieu, 12 cases par page (molette ou flèches pour tourner) : image, nom, matériaux (vert si on les a), point vert si c'est possible maintenant, et une étiquette « ♥ Souhait » (un habitant le veut), « Nouveau ! » (débloqué et jamais regardé) ou le nombre déjà posé.
  - Bouton « Seulement les possibles » pour ne voir que ce qu'on peut poser tout de suite. Ce qui est fermé passe à la fin.
  - À droite, la fiche : grande image, description, taille, beauté ou confort, couleurs, si un habitant peut y vivre, chaque matériau (ce qu'on a / ce qu'il faut), et la raison si c'est impossible (rang du village, histoire, unique, ce qui manque). Gros bouton Construire.
  - En haut : rang et beauté du village, Déplacer, Copier, Démolir, Annuler, Défis.
- Souris : survoler montre la fiche, cliquer prend la construction. Au doigt : un appui pour voir, un deuxième pour prendre.
- Sauvegarde : `buildRecent`, `buildSeen`, `buildSeenInit` (contrôlés dans `Fix()` ; les anciennes parties marquent tout ce qui est déjà ouvert comme vu).
- Code : `UI/HUD.cs` (boutons), `Building/BuildMode.cs` (catalogue), `Life/WorkbenchUI.cs` (onglet Construire).
- **Pas vérifié** dans Unity : la mise en page, le tactile et la manette.

## La nouvelle forge de Genzo
- Dessinée en code (`Building/ForgeArt.cs`), animée en 4 images : toit de tuiles bleu ardoise aux coins relevés, cheminée de briques qui rougeoie et fume, four ouvert où le feu danse, étincelles, porte avec un noren indigo (marteau blanc), fenêtre, lanterne, râtelier d'épées, enclume avec une lame encore rouge, bac d'eau qui fume, lingots.
- Branchée dans `BuildArt.Building` et `BuildingFactory` (FrameLoop, fumée, lumière la nuit). L'ancienne image du pack n'est plus utilisée.
- Le dessin (52 × 68 px) dépasse un peu les 2 × 2 cases de la forge : l'emplacement ne change pas.
- **Pas vérifié** dans Unity : la taille à l'écran, la place de la fumée et de la lumière.

## La fenêtre de la forge (craft)
- Une seule grande fenêtre (`Plus/ForgeUI.cs`), chez Genzo et depuis l'onglet Forge de l'établi.
- En haut : le niveau de forgeron, et ce qu'on a (minerai, charbon, lingots, or, cristaux, pierre de feu, pièces).
- À gauche, les onglets : Genzo (lingot au bois, outils de fer et d'esprit, seulement chez lui), Four, Épées, Matières (pastilles Bois → Lave, avec x/10), Arsenal, Armures (Spéciales, Climat, Éléments), Améliorer, Runes, et un bouton vers l'établi.
- Au milieu : des cartes par pages de 10 (molette, flèches ; L1/R1 à la manette pour changer d'onglet). Quand une forge réussit, la carte saute et des étincelles jaillissent.
- À droite : la forge animée qui s'emballe quand on forge, un conseil de Genzo, et ce qu'on porte (arme en main, cœurs, défense, dégâts).
- Les runes ouvrent toujours la petite fenêtre de choix par-dessus ; on revient ensuite à la forge.
- Code : les listes viennent de `Blades.Entries`, `Tiers.TierEntries` / `FurnaceEntries`, `Arsenal.WeaponEntries` / `ArmorEntries`, `Upgrades.WeaponEntries` / `RuneEntries`. La forge ancienne du volcan n'a pas changé.
- **Pas vérifié** dans Unity : la mise en page, la taille des textes dans les cartes, la manette et le tactile.

## Le sac en pages (21/12/2026)
- Au départ : une page de 4 rangées de 10 (la première rangée = la barre 1 à 0).
- Chaque sac acheté chez la marchande ajoute une page de 40 cases (4 sacs, 5 pages, 200 cases au plus). Les anciennes parties gardent leurs sacs, avec plus de place.
- Fenêtre du sac (I) : des onglets Sac, Sac 2… ; on peut déplacer une pile d'une page à l'autre.
- Forge, onglets Matières et Armures : les flèches du bas passent à la matière suivante quand il n'y a plus de page.
- **Pas vérifié** dans Unity.
