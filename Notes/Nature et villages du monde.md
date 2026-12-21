# Nature et villages du monde

Ajouté le 20 décembre 2026. **Rien n'a été testé dans Unity** : à vérifier en jeu.

## Moins d'arbres et de rochers
- Autour du village de départ, les arbres et rochers sont posés dans la scène. Au lancement, `Decor/Nature.cs` en retire une partie : il reste 45 % des arbres, 45 % des rochers et 40 % des buissons.
  - Le choix dépend de la position : c'est toujours le même, à chaque partie et chez les amis en coop. Les grands arbres restent tous.
- Dans les biomes (`Decor/Biomes.cs`), il pousse environ moitié moins d'arbres et de rochers par carré (18 essais au lieu de 34).

## Prairies fleuries et curiosités
- Un carré de biome sur trois environ a une **prairie fleurie** (parfois un grand champ). Il y a des champignons dans la forêt aux champignons et des roseaux dans le marais. Des papillons volent au-dessus, le jour.
- Environ un carré sur quinze a une **curiosité**. Chacune donne quelque chose une fois par jour :
  - **Campement abandonné** : à fouiller (objets et pièces).
  - **Petit sanctuaire** : prier rend tous les cœurs, et protège une minute.
  - **Banc avec vue** : +1 cœur, et une phrase sur le paysage.
  - **Cercle de fées** : seulement la nuit, un cadeau (graines de lune, fleur de lune, cristal, élixir).
  - **Vieux puits** : jeter 5 pièces. On gagne parfois 40 pièces ou des cœurs.
  - **Statue oubliée** : la nettoyer donne de l'expérience.
  - **Charrette renversée** : du bois et des planches.

## Animaux sauvages
- 14 espèces dessinées en code (`Decor/WildlifeArt.cs`) : lapin, biche, tanuki, écureuil, canard, grue, grenouille, crabe, lièvre des neiges, lézard, macaque, hérisson, sanglier, chèvre des montagnes.
  - **L'ordre ne change pas** : la sauvegarde garde leurs numéros.
- `Decor/Wildlife.cs` : jusqu'à 7 animaux autour du joueur, selon le paysage, et 3 la nuit (tanuki, grenouille, hérisson, sanglier).
  - Les canards et les grenouilles restent près de l'eau.
  - Les animaux craintifs s'enfuient parfois quand on arrive, puis se calment.
  - On peut les caresser.
- **Carnet des animaux** (Journal → Carnet) : chaque nouvelle espèce rapporte +10 d'expérience. Le carnet complet rapporte 300 pièces.
- Les animaux ne passent pas en coop : chacun voit les siens.

## Les villages de la grande route
- `Decor/Hamlets.cs` : sept villages sur la route qui fait le tour du monde : Yukimura, Kinokawa, Numazato, Hinoki, Sunagawa, Hibana, Aozora.
  - **Toujours ajouter les nouveaux à la fin** : un bit chacun dans la sauvegarde.
- Le style dépend du paysage : chalets dans la neige, tentes et pierre dans le sable, bambous dans la jungle, bois ailleurs.
- Chaque village a :
  - une place avec un puits (+1 cœur), des lanternes et des fleurs ;
  - huit maisons (on peut frapper aux portes) ;
  - un champ, un épouvantail, des poules et un chat ;
  - quatre habitants qui se promènent le jour.
- Les lieux à utiliser :
  - **Chef** : une demande par jour (apporter des matériaux), contre des pièces et de la renommée dans le biome.
  - **Échoppe** : des produits du pays.
  - **Étal** : à manger.
  - **Auberge** : 20 pièces pour tous les cœurs et deux minutes de protection.
  - **Panneau** : les villages découverts, avec une flèche pour y aller.
- Découvrir un village rapporte 40 pièces et 25 d'expérience, et son nom apparaît sur la carte. Tous les villages trouvés rapportent 500 pièces.
- `BiomeMap.Cleared` garde chaque village sec et dégagé : ni eau, ni arbres, ni rochers.

## Sauvegarde
- `PlusState` : `curioDay`, `curioDone`, `animalsSeen`, `hamletsFound`, `hamletDay`, `hamletDone`. Les listes sont contrôlées dans `Fix()`.

## À vérifier en jeu
- Le placement des maisons par rapport à la route (elle ondule un peu).
- Les animaux qui pourraient se coincer.
- Les performances près des prairies.
- Que la quête du début trouve toujours assez d'arbres.

## Les quartiers abandonnés du village de départ (21/12/2026)
- Le village est abandonné : autour des ruines du centre, les rues d'avant la tempête (`Decor/VillageQuarters.cs`), avec des ruelles de terre où l'herbe repousse.
  - **La rue des artisans** (ouest) : 6 maisons vides et abîmées, un puits sec, un moulin cassé, un potager en friche, des décombres, des lanternes éteintes ou renversées.
  - **L'ancien marché** (sud, passé la grande porte) : 4 étals renversés, une échoppe fermée, des bannières déchirées.
  - **Les anciennes rizières** (nord-est) : des champs en friche, deux fermes vides, un moulin, un chat errant.
- Personne n'y vit : pas de lumière, pas de fumée, pas d'habitants. On peut regarder chaque maison : un petit souvenir de ceux qui y vivaient.
- Les arbres et rochers à ces endroits sont retirés. Tout s'efface là où le joueur construit (et revient s'il démolit). Rien n'est sauvegardé.
- **Pas vérifié** dans Unity : les positions exactes (chevauchements avec la scène), l'aspect des maisons abîmées.
