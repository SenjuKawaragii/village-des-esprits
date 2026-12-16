# Esprits et villageois

Retour à l'[[Accueil]] · [[Feuille de route]]

## Kurama, l'esprit-renard
- Il attend, affamé, devant son **torii** rouge au nord-est du point de départ.
- Offre-lui un **radis** (ou une fleur de lune) pour l'apprivoiser.
- Ensuite il te suit, et il brille doucement la nuit.
- Il aide :
  - 35 % de chances de +1 ressource quand tu récoltes près de lui ;
  - un petit cadeau chaque matin (graines, bois, pierre).
- Parle-lui (E) pour le caresser, le nourrir, voir ses pouvoirs et le faire **se transformer**.
- Il commence en **Braise**. Les autres formes se débloquent :
  - Gardien blanc : fouiller l'ancien temple et le temple de la montagne ;
  - Minuit : sauver le village pendant une nuit rouge ;
  - Grand Ancien : atteindre neuf queues ;
  - Sakura : beauté du village à 60 ;
  - Givre : battre l'Ombre du Givre avec Rimuru.

### Le pouvoir de chaque forme (ajouté le 15/12/2026, pas encore testé en jeu)
- Petit renard : trouve plus souvent une ressource en plus.
- Braise : le 3e coup de sabre explose en flammes.
- Gardien blanc : un quart de cœur toutes les 12 secondes.
- Minuit : la nuit, on court plus vite et les yokai voient moins loin.
- Grand Ancien : coup spécial deux fois plus rapide.
- Sakura : une récolte de plus par parcelle.
- Givre : les yokai proches sont ralentis.

### Animations (16/12/2026, pas encore testées en jeu)
Kurama est un peu plus petit et redessiné avec de nouvelles animations. Code : `Spirits/KuramaArt.cs`, `Spirits/SpiritCompanion.cs`.

Encore un quart plus petit (16/12/2026, au soir). Un appui très court tourne le personnage sans le faire marcher : face à Kurama, il s'assoit et te regarde.

### Détente et souhaits des villageois (pas encore testé en jeu)
- De midi à 20 h 30, ils vont sur les bancs, la balançoire et autour du feu de camp.
- Parfois, l'un d'eux rêve d'une construction à 7 cases de sa porte au plus (bulle « ! », cercle quand on tient la construction). Récompense : pièces et amitié. La liste est dans le journal (J).
- Code : `Villagers/Leisure.cs`, `Villagers/Villager.cs`.

## Villageois
Dès le lendemain, quelqu'un vient **attendre devant une maison vide**. On l'accueille avec **H**, ou on lui dit non avec E. Une seule personne à la fois : un par jour jusqu'à quatre habitants, puis un tous les trois jours. Code : `Villagers/Newcomer.cs`.
Le jour, il se promène devant chez lui. Il rentre dormir vers 20 h 30 et ressort vers 6 h 30.

| Ordre d'arrivée | Métier | Ce qu'il apporte |
|---|---|---|
| 1 | Marchande | Achète tes récoltes : radis 6 pièces, fleur de lune 20, bois et pierre 1 |
| 2 | Jardinier | Vend des graines : radis 3 pièces, fleur de lune 8 |
| 3 | Bûcheron | +3 bois chaque matin |
| 4 | Tailleur de pierre | +2 pierres chaque matin |

Ensuite, les métiers recommencent dans le même ordre. Chaque habitant reçoit un prénom japonais et un look tiré des [[Personnage principal|16 designs]].

### Caractères (15/12/2026, pas encore testé en jeu)
- Six caractères, tirés du prénom (toujours le même) : timide, grognon, rêveur, bavard, brave, gourmand. Écrit dans le menu du villageois.
- Ils parlent de la pluie, de la neige, de la nuit dernière, de la dernière construction, de ton épée et des voisins.
- Le caractère change aussi la place où ils s'assoient, le salut quand on passe et certains cadeaux.
- Code : `Villagers/Personality.cs`.

## Hayate et Sora (15/12/2026, pas encore testés en jeu)
Deux personnages **originaux** (à la place de Naruto et Subaru, qui appartiennent à leurs auteurs). Ils sont sur la carte et dans le journal. Image : `objets-et-personnages.png`.
- **Hayate**, messager du vent : dès le 2e jour, de 6 h 30 à 20 h, à l'est de la place. Course du vent (6 fanions, 45 s, des pièces une fois par jour). Adore les onigiri. Histoire en 3 étapes → +5 % de vitesse.
- **Sora**, lectrice d'étoiles : dès le 3e jour, de midi à minuit, à l'ouest de la place. Lit ton étoile une fois par jour (petit cadeau + indice sur un coffre d'épée). Adore les fleurs de lune. Histoire en 3 étapes → +1 cœur.
- Code : `Villagers/Friends.cs`, dessins `Character/FriendArt.cs`.

## Surprises du jour (pas encore testé en jeu)
À partir du 2e jour, environ six matins sur dix, jusqu'à 19 h, marquées sur la carte : marchand de passage, enfant perdu, trésor enterré, lapin de lune blessé (il revient avec un cadeau), tanuki farceur. Code : `Plus/Surprises.cs`.

## Idées pour plus tard
- D'autres esprits : tanuki, grue, carpe koï…
- Des quêtes données par les villageois
- L'amitié avec chaque villageois
