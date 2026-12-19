# Ville et rangs

Le village grandit par rangs, et ce sont les habitants qui disent où construire. Code : `Plus/Town.cs` (règles), `Building/TownArt.cs` (dessins).

## Les rangs
On monte de rang à la **Maison du conseil** (un seul exemplaire, débloquée avec la place). On y voit ce qui manque et on paie la montée.

| Rang | Limite (cases autour du centre) | Pour monter au suivant |
|---|---|---|
| Hameau | 36 | 3 habitants, 40 de beauté, 1 demande, 40 bois + 30 pierre, 300 pièces |
| Village | 48 | 6 habitants, 120 de beauté, 4 demandes, 20 planches + 20 briques, 800 pièces |
| Bourg | 62 | 10 habitants, 260 de beauté, 10 demandes, un Grand marché, 12 lingots + 6 cristaux, 2000 pièces |
| Ville | 78 | 15 habitants, 450 de beauté, 20 demandes, une Tour de guet, 10 lingots d'or + 12 cristaux, 5000 pièces |
| Capitale | 96 | — |

- Des **bornes** marquent la limite. On ne peut plus construire au-delà (sauf les meubles, et en coop les invités).
- Les **anciens bâtiments restent** où ils sont, même hors limite. Les nouvelles règles ne valent que pour la suite.
- **Impôts** chaque matin : rang × habitants × 3 pièces (le double avec le château).

## Les demandes des habitants
- Chaque matin, des habitants plantent un **piquet** à un endroit précis : « Ici, je voudrais un … ». Au plus 1 + rang demandes (4 max).
- Construire ce bâtiment **sur le piquet** paie bien plus (pièces, expérience, amitié +20). On peut toujours construire ailleurs, mais sans prime.
- Une demande non faite part au bout de 6 jours. Les piquets apparaissent sur la carte (M).

## Nouveaux bâtiments
- **Maison du conseil** (4×2) : les rangs. Un seul.
- **Grand marché** (4×2, rang Bourg) : 4 pièces par habitant chaque matin.
- **Muraille** (1×1, rang Ville) : rempart qui se raccorde.
- **Tour de guet** (2×2, rang Ville) : protège 11 cases autour des yokai et tire des flèches.
- **Château** (6×4, rang Capitale) : un seul, double les impôts, protège 14 cases.

## Pas encore testé dans Unity
Tout ce système a été écrit sans Unity : ni compilé ni joué. À vérifier au retour sur le PC : les bornes, les piquets, la fenêtre du conseil, les dessins, et que les vieilles parties se chargent bien (rang 0 = hameau).
