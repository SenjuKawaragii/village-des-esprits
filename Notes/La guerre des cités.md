# La guerre des cités

Quatre grandes villes fortifiées dans les biomes lointains, une guerre qui monte petit à petit avec l'histoire, de grands événements et un festival par biome. Codé le 21/12/2026. **Rien n'est testé en jeu.**

## Les quatre cités
| Cité | Biome | Centre | Seigneur | Monument |
|---|---|---|---|---|
| Tetsugane, la cité de fer | cendres | (216, -180) | Gōtetsu | le donjon de fer |
| Hoshizuna, la cité des étoiles | désert | (84, -216) | Hoshino | l'observatoire |
| Midoriya, la cité de l'arbre | jungle | (-78, -216) | Kodama | le grand arbre |
| Shirotaki, la cité blanche | taïga | (-222, 222) | Shirayuki | le château de neige |

- Chaque cité fait 52 × 40 cases : remparts, tours d'angle, portes au nord et au sud, avenue pavée, rue en croix, grande place.
- Dedans : 22 maisons (dont une auberge, une échoppe, une armurerie et une caserne), 4 étals, un puits, un tableau, des lanternes, des gardes et des passants le jour.
- Le seigneur, devant le monument, donne une demande par jour et dit où en est la guerre.
- La caserne donne une médaille toutes les 3 invasions repoussées.
- La première visite donne 100 pièces et de l'expérience. Les quatre visitées donnent 2 diamants. Les cités trouvées s'affichent sur la carte.
- La cité n'est construite que quand on s'approche (moins de 75 cases) et elle est retirée quand on s'éloigne.
- Code : `Decor/Cities.cs` (plan, habitants), `Decor/CityArt.cs` (dessins).

## La guerre, petit à petit (`Plus/War.cs`)
La guerre suit l'histoire. Elle ne commence pas tout de suite.

| Étape | Quand | Ce qu'on voit |
|---|---|---|
| 0. Paix | avant Kazeno | rien |
| 1. Rumeurs | dès l'acte IX (Kazeno) | les habitants des hameaux parlent de tambours ; Tetsugane ferme ses portes et sort ses bannières rouges |
| 2. Raids | dès l'acte X (Takemura) | des invasions sur les hameaux ; Midoriya a des maisons brûlées et des réfugiés |
| 3. Sièges | dès l'acte XI (Sakurazaka) | un camp de siège devant Hoshizuna ; Shirotaki lève ses bannières bleues |
| 4. Guerre ouverte | pendant l'acte XII | les sièges de l'histoire |
| 5. La paix | après l'acte XII | portes ouvertes, guirlandes, bannières mêlées |

## Acte XII — Les tambours de fer (8 quêtes, `Story/SagaWar.cs`)
1. **Les tambours de l'est** : Sora entend les tambours, on rencontre Hoshino à Hoshizuna.
2. **Le siège de Hoshizuna** : repousser l'invasion à la porte sud.
3. **Les feux de Midoriya** : éteindre trois feux, puis défendre la cité de l'arbre.
4. **L'étendard bleu** : Shirayuki réunit les cités contre Tetsugane (lingots et onigiri).
5. **Ce que brûlent les fourneaux** : la nuit, devant Tetsugane, Kagerō rôde : les fourneaux brûlent des noms.
6. **L'assaut de Tetsugane** : avec Sora et Haru, des soldats-automates, puis le Colosse de Tetsugane en duel.
7. **Le seigneur de fer** : Gōtetsu a oublié le nom de sa fille, Tsubaki ; Kagerō le lui rend. On éteint trois fourneaux.
8. **Quatre étendards** : la fête des quatre cités. **Photo de fin d'acte**.

Trois nouvelles images de cinématique : la forteresse, l'armée de fer, les quatre cités en paix.

## Les grands événements (`Plus/GreatEvents.cs`)
Un grand événement toutes les 4 à 7 minutes environ, à tour de rôle :
- **Invasion** (idée 41) : un hameau ou une cité est attaqué. On a 4 minutes pour y aller, puis on repousse 3 vagues de soldats de fer (et un oni avec un bélier). Seulement à partir de l'étape 2 de la guerre.
- **Éclipse** (idée 42) : en journée, le ciel devient violet et des yokai **chatoyants** apparaissent (couleurs qui changent, plus de vie, belle récompense). Il en arrive aussi, très rarement, les autres nuits.
- **Voleur** (idée 44) : un tanuki masqué ; il faut le rattraper 4 fois pendant qu'il souffle.
- **Chasse au trésor** (idée 45) : une bouteille avec une carte ; 4 indices, dans les hameaux et les cités ; on creuse, et au bout un coffre (500 pièces, diamants, lingots d'or).
- **Étoile tombée** (idée 47) : elle tombe en vrai, laisse un cratère, deux onibi la gardent ; 12 coups pour la miner.
- **Marché de nuit** (idée 48) : de 22 h à 3 h, trois marchands masqués, pas de drapeau sur la carte (seulement une boussole). Le renard vend des objets rares, l'oni échange des âmes, le tengu vend une boîte mystère et un encens qui attire les chatoyants.
- **Créature dorée** (idée 49) : un animal tout en or, qui s'enfuit 3 fois avant de se laisser approcher.
- **Les chroniques** (idée 50) : après un événement réussi, parfois, une petite histoire commence et enchaîne trois événements : « Le tanuki et l'étoile », « Le soleil noir », « Les tambours lointains » (pendant la guerre), « Le marchand sans visage ».
- Tout est rangé dans **l'album des merveilles**, en haut du carnet des animaux.

## Les festivals (idée 46, `Plus/BiomeFestivals.cs`)
Un jour sur deux, de 8 h à 23 h, un festival dans un biome (à tour de rôle) : tour de tambour, lanternes, danseurs, un stand. Annoncé le matin, affiché sur la carte. Chacun a son jeu :

| Biome | Jeu |
|---|---|
| côte | allumer 5 lanternes en 40 s |
| érables | attraper 10 feuilles qui tombent |
| neiges | finir le bonhomme de neige |
| champignons | cueillir 6 champignons |
| marais | attraper 6 grenouilles en 45 s |
| jungle | taper sur le taiko en rythme (8 fois) |
| désert | allumer 5 lanternes de sable dans l'ordre, en 30 s |
| cendres | nourrir le grand feu avec 6 charbons, puis feu d'artifice |

Gagner : une fois par jour (60 pièces et des dango). La première fois dans chaque biome donne un cadeau du biome. Les huit donnent 3 diamants.

## À vérifier en jeu
- les remparts et les portes (on passe bien ? on ne reste pas coincé ?), la place des maisons et des gens ;
- que la porte de Tetsugane s'ouvre bien pour l'assaut et après ;
- la difficulté des invasions et du Colosse ;
- la lumière de l'éclipse, et qu'elle revient bien à la normale ;
- les couleurs des chatoyants (en coop, les invités ne les voient pas encore) ;
- les jeux des festivals, surtout le rythme du taiko ;
- que les cités et les festivals ne tombent pas sur une rivière ou un village.
