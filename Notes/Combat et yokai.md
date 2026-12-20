# Combat et yokai

Retour à l'[[Accueil]] · [[Feuille de route]]

## Le sabre
Le bouton d'action fait tout (E, clic, ou bouton « Action » sur mobile). Dans l'ordre :
1. si un yokai est à portée, on donne un coup de sabre ;
2. sinon, on agit sur ce qui est devant (couper, planter, parler…) ;
3. sinon, si on est blessé avec un radis ou une fleur de lune en main, on le mange ;
4. sinon, on donne un coup de sabre dans le vide.

## Enchaînement et esquive (ajouté le 15/12/2026, pas encore testé en jeu)
- Trois coups en rythme : le troisième est plus large, plus fort, et interrompt même un samouraï.
- Un « ! » et du rouge au sol annoncent chaque attaque : on s'écarte ou on esquive (Maj).
- Esquive au dernier moment : le prochain coup compte double.
- Chaque coup porté recharge un peu le coup spécial (R).
- Deux yokai au plus attaquent en même temps (trois pendant une nuit rouge).
- Code : `Combat/CombatFx.cs`, `PlayerCombat.cs`, `PlayerHealth.cs`, `Yokai.cs`.

## La vie
- 5 cœurs (chaque coup enlève des quarts de cœur).
- Un radis rend 1 cœur, une fleur de lune en rend 2.
- Tous les cœurs reviennent chaque matin.
- À zéro, on s'évanouit : Kurama nous ramène au village, on se réveille le matin avec 10 % de pièces en moins.

## Les cinq créatures de la nuit (15/12/2026, pas encore testées en jeu)
Elles remplacent le sanglier, le samouraï et l'onibi dehors. Les anciens restent dans la grotte et les donjons.

| Créature | Vie | Dégâts | Quand | Attaque |
|---|---|---|---|---|
| Kasabō (parapluie) | 3 | ½ cœur | 1re nuit | saute et retombe dans le cercle rouge |
| Chōchin (lanterne) | 3 | ¾ cœur | 1re nuit | explose tout autour d'elle |
| Kappa | 4 | ½ cœur | jour 2 | trois boules d'eau, à renvoyer au sabre |
| Tengu | 4 | ¾ cœur | jour 3 | piqué tout droit |
| Oni de pierre | 10 | 1 cœur | jour 5, rare | frappe le sol ; seul un gros coup l'interrompt |

- Elles apparaissent à 9-12 cases du joueur, plus nombreuses chaque jour, et disparaissent à l'aube.
- **Le village leur est interdit** (`Combat/VillageZone.cs`, 17/12/2026, pas encore testé) : ils n'y apparaissent pas, n'y entrent pas et n'y poursuivent personne. Zone : le vieux village, et 6 cases autour de chaque maison construite plus loin. On les chasse donc dehors, même pendant la nuit rouge.
- **Les lanternes construites les repoussent.**
- Vaincues, elles donnent des **âmes de yokai** (1 à 3), vendues 15 pièces chez la marchande.

## Les cinq épées (pas encore testées en jeu)
Depuis le 16/12/2026, les épées ne sont plus cachées au village : chacune est dans le **coffre scellé** d'un grand yokai. Ce coffre ne s'ouvre pas à la première victoire. Une épée déjà gagnée peut être refaite à la forge.

| Épée | Gagnée contre |
|---|---|
| Lame de braise | Ryūzan, en fureur |
| Lame des marées | Umibōzu, en fureur |
| Croc de foudre | Titan-9, en fureur |
| Lame de lune | Yuki-onna, donjon en Difficile |
| Grande lame de l'oni | Gashadokuro, donjon en Difficile |

- **En fureur** : après une première victoire, l'autel du grand yokai propose « Le réveiller en fureur » (vie x1,7, dégâts x1,5).
- Les huit coffres scellés donnent aussi pièces, diamants, lingots d'or et une relique. Tsuchigumo, Orochi et Ōmukade en ont un, sans épée.
- Code : `Plus/SwordChests.cs`.

| Épée | Apaiser | Coût | Effet | Coup spécial (R) |
|---|---|---|---|---|
| Lame de braise | 3 Chōchin | 4 planches, 10 pierres, 4 âmes | brûle | anneau de feu |
| Lame des marées | 3 Kappa | 4 planches, 4 briques, 5 âmes | large, ralentit | grande vague |
| Croc de foudre | 3 Tengu | 2 lingots, 6 âmes | rapide, l'éclair saute sur les voisins | foudre sur 4 ennemis |
| Lame de lune | 5 Kasabō | 3 planches, 4 papiers, 3 âmes | +1 la nuit, le 3e coup soigne | croissant qui traverse |
| Grande lame de l'oni | 1 Oni | 4 lingots, 1 cristal, 8 âmes | +2, lente, toujours un gros coup | fracasse le sol |

En coop, chez un invité, la brûlure, le ralentissement et l'éclair automatique ne marchent pas.
Code : `Combat/NightArt.cs` (dessins), `Combat/Blades.cs`, `Combat/Yokai.cs`, `Combat/YokaiSpawner.cs`.

## Nouveaux objets (15/12/2026, pas encore testés en jeu)
Objets à usage unique : on les prend en main, puis bouton d'action. Code : `Plus/Gadgets.cs`, dessins `Core/ItemArt.cs`.

| Objet | Où | Coût | Effet |
|---|---|---|---|
| Onigiri | marmite | 1 radis, 1 papier | 2 cœurs et demi |
| Dango | marmite | 1 radis, 1 graine de lune | 4 cœurs |
| Élixir de lune | établi | 2 fleurs de lune, 1 cristal | tous les cœurs, 3 s de protection |
| Encens apaisant (x2) | établi | 2 papiers, 1 fleur de lune | ralentit les yokai 8 s |
| Fumigène (x2) | établi | 2 papiers, 4 pierres | intouchable 3 s |
| Perle de braise (x2) | établi | 2 âmes, 1 minerai | anneau de feu |
| Perle des marées (x2) | établi | 2 âmes, 1 poisson | grande vague |
| Perle de foudre (x2) | établi | 3 âmes, 1 cristal | foudre sur 4 ennemis |

## Les techniques (16/12/2026, pas encore testées en jeu)
![[Images/techniques.png]]
Journal (J) → Compétences → Techniques. Trois emplacements : X, V, T.
- Lame : Tourbillon, Croissant, Dragon. Vie : Source, Bouclier, Renaissance.
- Vent : Pas d'ombre, Foudre, Temps. Esprit : Racines, Pluie de feu, Meute.
Code : `Plus/Techniques.cs`.

## L'arbre de compétences (pas encore testé en jeu)
Journal (J) → Compétences. Quatre branches ; il faut un rang en dessous pour monter. Les compétences déjà apprises restent.
- Combat → Lame vive ; Vie → Second souffle ; Vent → Souffle d'esprit ; Village → Ami des âmes (les quatre nouvelles, en haut).
- Code : `Plus/PlusState.cs`, `Plus/JournalUI.cs`, `Plus/JournalArt.cs`.

## Équipement par matière (16/12/2026, compilé, pas encore testé en jeu)
![[Images/equipement-matieres.png]]
Bois, pierre, fer, or, diamant. Dans chaque matière : épée, lance, hache, arc, pioche et 5 pièces d'armure. Fabrication : établi, Genzo, artisans des autres mondes, Dosan (mine) → « Équipement par matière ».

- Bois : léger. Pierre : lourd. Fer : équilibré. Or : très rapide. Diamant : le plus fort.
- Lingot : 2 minerais + 1 charbon (établi ou four de la mine).
- La pioche sert toute seule. Bois : charbon. Pierre : fer. Fer : or. Or : diamant. Diamant : casse tout plus vite.
- Code : `Plus/Tiers.cs`, dessins `Plus/TierArt.cs`.

## Sixième matière, améliorations et runes (16/12/2026, pas encore testé en jeu)
- **Lave** : après le diamant. Se forge seulement à la forge ancienne du volcan.
- **+1 à +5** : à l'établi ou chez un forgeron. +4 demande Forgeron niveau 5, +5 niveau 10. L'arme brille de plus en plus.
- **Huit runes** (feu, glace, foudre, vie, vent, force, garde, chance), sur une arme ou une armure. Elles viennent des donjons, de la tour, de l'arène, des contrats et des coffres.
- Un établi est posé dans la première maison.
- Code : `Plus/Upgrades.cs`.

## Quinze armes et quinze armures (16/12/2026, compilées, pas encore testées en jeu)
![[Images/Armes_et_armures.png]]
Journal (J) → **Équipement** : ce qu'on porte, les bonus, les coûts. Fabrication : établi, Genzo, Yuna (montagne), Kaito-9 (Néo-Kaze).

- Épées : Katana des cimes, Sabre néon, Lame du vide. Lances : bambou, naginata du vent, lance du dragon.
- Haches : guerre, glace, tonnerre. Faux : moissons, ombre. Arcs : givre, solaire. Tir : pistolet à impulsion, canon à plasma.
- Trois armes ne se fabriquent pas : Lame du vide (Ombre du passage), lance du dragon (Ryūzan), hache du tonnerre (Titan-9).

| Armure (5 pièces) | 3 pièces | 5 pièces |
|---|---|---|
| Vent, légère | l'esquive revient plus vite | 15 % de chance d'éviter un coup |
| Cimes, lourde | chaque coup fait un quart de cœur de moins | un quart de cœur toutes les 10 s |
| Néon, technologique | 12 % de coups critiques | +1 dégât, coup spécial 20 % plus rapide |

**Armures du climat** (19/12/2026, pas encore testées en jeu) : menu « Armures du climat… », à côté des armures spéciales. Chaque pièce portée fait monter le froid (fourrure) ou la chaleur (soie) 20 % moins vite ; les cinq pièces protègent complètement (voir [[Refonte du village]], la vie des biomes).
- Fourrure, contre le froid : bonnet, manteau, moufles, bottes fourrées, cape de laine (surtout de la fourrure, un peu de papier et de planches, une pierre de feu pour le manteau).
- Soie, contre la chaleur : chapeau de paille, kimono de soie fraîche, gants de soie, sandales fraîches, voile de soie (papier, glace éternelle, une perle, un corail).
- Numéros dans la sauvegarde : après l'armure de lave (familles 9 et 10), donc les anciennes parties ne changent pas.

L'armure se voit sur le personnage. Code : `Plus/Arsenal.cs`, `Plus/ArsenalArt.cs`. Les créatures et les grands ennemis : [[Autres mondes]].

## Idées pour plus tard
- D'autres yokai : kappa, tengu, kitsune sauvage, oni (boss)
- Des armes à améliorer chez une forgeronne
- Kurama qui aide pendant les combats

## Nouveautés du combat (20/12/2026, idées 31, 32, 35, 37, 38, 40)
Code : `Plus/Parry.cs`, `Plus/Elements.cs`, `Plus/KuramaUltimate.cs`, `Plus/Hunts.cs`, armures dans `Plus/Arsenal.cs`.

- **Parade (31)** : donner un coup de sabre juste avant qu'un ennemi frappe au corps à corps (un quart de seconde avant). Son coup est annulé, il est **étourdi** 2,5 s (1 s pour un chef), avec des étoiles au-dessus de la tête, et prend **deux fois plus de dégâts** pendant ce temps. Pas de nouvelle touche. Les tirs ne se parent pas. Marche aussi sur les créatures des autres mondes et sur Kaguro.
- **Éléments (32)** : l'eau éteint le feu, le feu fait fondre la glace, la glace arrête la foudre, la foudre électrise l'eau. Fort contre l'ennemi = une fois et demie les dégâts ; même élément = moitié.
  - Ton sabre : élément de l'arme en main (lame de braise = feu, lame des marées = eau, croc de foudre = foudre, armes de glace…), sinon l'armure des éléments complète, sinon une rune (feu, glace, foudre).
  - Les ennemis : onibi et lanternes = feu, kappa et parapluies = eau, tengu = foudre. Les autres prennent l'élément de leur pays (neiges = glace, cendres et désert = feu, côte et marais = eau, jungle = foudre). Les créatures des autres mondes gardent leur type.
- **Attaque ultime avec Kurama (35)** : tes coups, les parades et les ennemis vaincus remplissent une jauge (le bouton rond « Kurama »). Pleine : **Espace** (ou le bouton). Un immense renard de lumière apparaît, trois vagues frappent tout autour (9 cases). Élément : forme braise = feu, forme givre = glace, sinon celui du sabre. Plus de queues = plus fort. Tu es protégé pendant ce temps.
- **Primes (37)**, au tableau du village, en plus du contrat des autres mondes :
  - un **avis de recherche** chaque jour : un yokai d'élite (plus grand, plus solide) dans un des huit pays. On l'accepte, on y va, il apparaît, une traînée dorée y mène. Prime en pièces, une rune, des objets du pays ; tous les 5 : 2 diamants ;
  - la **prime de la semaine** : vaincre un nombre de yokai d'une même sorte (180 pièces et une rune).
- **Embuscades (38)** : la nuit, sur les chemins, loin du village : des yokai jaillissent tout autour (2 fois par nuit au plus). Tous vaincus : pièces, âmes de yokai, parfois un talisman. S'enfuir à 30 cases met fin à l'embuscade.
- **Armures complètes (40)** : les bonus à 3 et 5 pièces existaient déjà. Ajout de 4 **armures des éléments** (braise, marée, orage, givre), à l'établi → Armures des éléments. 3 pièces : les ennemis de cet élément font un quart de cœur de moins ; 5 pièces : le sabre prend l'élément, +1 dégât.

Pas encore testé dans Unity : la fenêtre de parade (peut-être trop courte ou trop longue), les éléments, la jauge et le bouton de Kurama (place sur téléphone), les primes, les embuscades, les nouvelles armures.
