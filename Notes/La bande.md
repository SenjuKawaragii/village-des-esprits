# La bande

Retour à l'[[Accueil]] · [[100 idées des biomes]] (idées 21 à 30, sauf la 24)

Deux coéquipiers au plus marchent et se battent avec toi. Code : `Plus/Band.cs` (règles et fenêtres), `Plus/BandMate.cs` (le coéquipier dans le monde), `Plus/BandRival.cs` (le rival), `Plus/BandArt.cs` (dessins).

## Ouvrir la bande
Touche **L**, bouton **Bande** en bas du journal, ou parler à la **cabane de bande**.

## Recruter ou créer (21)
- **Recruter un habitant** : il faut 3 cœurs d'amitié. Tant qu'il voyage avec toi (ou qu'il est en mission), il n'est plus au village. Il y revient quand il se repose.
- **Créer un coéquipier** : le même écran que pour ton perso (style, modèle, coiffure, couleurs, prénom). Ton perso ne change pas.
- Puis on choisit son **talent**, pour toujours.
- Sans cabane : 2 places. Avec la cabane : 4, puis 6, puis 8.

## Les talents (22)
| Talent | Au combat | Attaque combinée |
|---|---|---|
| Archer | tire de loin, recule si on l'approche | Pluie de flèches |
| Garde | frappe fort ; tu prends moins de dégâts | Onde du gardien (repousse, te protège) |
| Soigneur | te soigne, et soigne la bande | Lumière d'aube (gros soin + dégâts) |
| Ninja | rapide, bondit, lance des shurikens | Mille ombres (frappe 5 ennemis) |

- Les ennemis collés à un coéquipier l'abîment. À zéro, il est **à terre** 15 secondes puis se relève. Le matin, tout le monde est reposé.
- Chaque ennemi vaincu près de toi leur donne de l'expérience (niveau 10 au plus).

## L'attaque combinée (23)
Les coups (les tiens et les leurs) remplissent une jauge. Pleine, un message le dit : ton **prochain troisième coup de sabre** lance l'attaque de chaque coéquipier. À deux : « Attaque à trois ».

## La quête de chacun (25)
1. Vaincre 20 ennemis ensemble.
2. Lui apporter ce qu'il demande (arc, bouclier, remèdes ou bombes de fumée).
3. L'emmener dans le biome de son passé (toujours le même pour un prénom). Une petite histoire, +2 niveaux, et son **talent s'éveille** (deux flèches, meilleure garde, soins doublés, combo plus fort).

## L'équipement (26)
Arme, armure, porte-bonheur : 3 niveaux chacun, payés en matériaux dans la fenêtre du coéquipier. Arme = dégâts ; armure = vie et moins de dégâts ; porte-bonheur = jauge plus rapide et plus d'expérience.

## Les discussions (27)
Toutes les une à deux minutes de marche, sans ennemi autour : deux coéquipiers échangent quelques mots (selon leurs talents, ou le lieu). Seul, il te parle.

## La cabane de bande (28)
Construction **Cabane de bande** (catégorie Village, une seule). Ceux qui y restent s'entraînent chaque nuit. On l'agrandit deux fois depuis la fenêtre (un fanion de plus à chaque fois) : plus de places et de missions.

## Les missions (29)
Avec la cabane : on envoie un coéquipier qui ne marche pas avec toi dans un des huit biomes, pour 1 à 3 jours. À son retour, le matin : objets du biome, pièces et expérience (ou un échec, s'il n'était pas assez fort).

## Le rival : Kaguro (30)
Un ronin à l'écharpe rouge, inventé pour le jeu. Deux jours après ta première recrue, il apparaît parfois quand tu explores loin du village, en journée. Il marque le sol de cercles rouges : s'écarter, puis frapper. Vaincu, il revient plus fort quelques jours plus tard (plus de vie, des attaques en ligne, puis en anneau). Si tu t'éloignes, si tu tombes ou si ça dure plus de 2 minutes, il s'en va et revient deux jours après.

## Limites
- En coop, la bande et le rival restent chez celui qui a ouvert la partie, et les amis ne les voient pas.
- Les coéquipiers traversent les murs pour te suivre.

## Pas encore testé dans Unity
Écrit sans Unity : ni compilé ni joué. À vérifier : l'écran de création pour un coéquipier, le suivi et les combats, la jauge, les missions au réveil, Kaguro, et le chargement des anciennes parties.
