# Monde des esprits (codé le 14/12/2026, pas encore testé dans Unity)

> Ancienne version. Depuis le 16/12/2026, voir [[Autres mondes]].

Retour à l'[[Accueil]] · [[Feuille de route]]

## L'idée (demandée le 14/12/2026)
- Une touche (prévue : **G**, plus un bouton « Grotte » pour le tactile) envoie dans une **grotte** avec deux portails.
- **Portail 1** : une page pour choisir un **monde** (Grotte, Forêt, Terre de feu…) et une **difficulté**
  (Facile / Normal / Difficile) → expédition : vagues de monstres, puis un boss, puis un coffre (pièces, objets, talismans).
- **Portail 2** : un **monde sauvage** où l'on croise des créatures et où on peut les **capturer**.
- G dans la grotte → retour au village. G dans un monde → retour à la grotte (expédition abandonnée).

## Décisions prises
- **Capture** : on affaiblit la créature au sabre, puis on lance un **talisman ofuda** (choisi dans la barre d'objets,
  lancé avec le bouton d'action). Plus elle est faible, plus ça marche. Si on la met KO, elle s'enfuit.
  Talismans : achetés à la marchande de graines, gagnés en expédition.
- **Créatures capturées** : les trois à la fois.
  - **Compagnon** : une seule à la fois, te suit et se bat avec toi.
  - **Aide au village** : apporte un cadeau chaque matin (comme Kurama), selon son espèce.
  - **Carnet** : collection des espèces vues et capturées.
- **Solo d'abord** : en coop, le passage vers la grotte est bloqué. La coop viendra après.

## Comment jouer
- **G** ou bouton **Grotte (G)** : aller dans la grotte, ou revenir. **C** ou bouton **Carnet (C)** : le carnet des créatures.
- Grotte : portail orange à gauche = expéditions, portail vert à droite = monde sauvage, portail bleu en bas = village.
- Expéditions : 3 vagues de monstres, puis un boss, puis un coffre. **En attente** : les monstres du pack ont été retirés (15/12/2026), les 3 mondes affichent « Bientôt » tant que leurs monstres ne sont pas créés.
  (pièces + talismans + âmes de yokai) et un portail de retour. Réussir un monde débloque le suivant.
- Monde sauvage : 5 talismans offerts la première fois. Chance de capture = 20 % sur une créature en pleine forme,
  jusqu'à 90 % si elle est presque KO (×0,65 si rare, ×0,4 si très rare). Talisman en vente chez la jardinière : 10 pièces.
- Créature à capturer : pour l'instant une seule, **Kagetsuki** (voir plus bas). Une seule à la fois dans le monde sauvage ; après une capture, elle revient au bout d'un moment.
- Dans le carnet, le bouton de chaque créature change son rôle : au repos → ★ compagnon → au village (6 maximum).

## Code
Dossier `Assets/Village/Scripts/Realms/` : `RealmManager` (grotte, portails, expéditions, monde sauvage, talismans),
`RealmArea` (sol, murs, décor, portails, coffres), `RealmCreature` (comportement de toutes les créatures),
`CreatureDatabase` (espèces), `CreatureCollection` (carnet, compagnon, aides, sauvegarde).
Images : `Resources/Creatures/` (créatures dessinées pour le jeu) et `Resources/NinjaPack/` (`Sols/` et quelques décors). Les monstres et boss du pack ont été supprimés.

## Plan technique (ce qui a été fait)
- Tout dans la même scène : grotte et mondes construits à l'écart du village (ex. x = 1000, 2000, 3000),
  avec sol en tuiles du pack, décor, murs invisibles et limites de caméra propres.
- Le temps est en pause dans ces mondes, avec leur propre lumière. Kurama suit le joueur (il « apparaît » à côté).
- Sauvegarde : si on quitte dans un monde, on revient au village. À sauvegarder : créatures, carnet, progrès des mondes.
- S'évanouir dans un monde → retour au village.

## Images repérées dans le pack complet (zip dans Téléchargements)
- Monstres et boss du pack : retirés à la demande (on crée nos propres yokai à la place). Ils restent dans le zip si besoin.
- **Sols** : TilesetFloor (herbe, terre, neige, sable), TilesetVolcano (roche sombre, lave, rochers rouges),
  TilesetNature (arbres, rochers, fleurs), TilesetDungeon (grotte).

## Kagetsuki, le premier yokai (15/12/2026)
![[Images/Kagetsuki_apercu.png]]
- Divinité lunaire, type ténèbres / psy, **légendaire** (très rare). Design donné par le joueur (planche de sprites).
- Look : corps noir-bleu, collerette dorée, gemme bleue sur le torse et le front, longs cheveux bleus, croissant de lune doré derrière la tête, queue noire touffue, bandes blanches aux chevilles, sabre d'ombre violet avec flammes noires.
- Pixel art 32×32 (2 cases de haut, deux fois plus grand qu'un villageois), 4 directions × 4 images de marche. À l'arrêt : cheveux, queue et flammes bougent.
- Dessiné par le script `Outils/PixelArt/Kagetsuki.ps1` → `Assets/Village/Resources/Creatures/Kagetsuki.png`.
- Stats : 12 PV, coups de 4, vitesse 2,8. Il se défend quand on le frappe. Capture : 8 % en pleine forme, jusqu'à 36 % presque KO.
- Au village : 2 fleurs de lune chaque matin. Comme compagnon : il attaque yokai et monstres à côté de toi.
- Pas encore fait : attaque « Tranche-ombre », capacité « Éclipse noire », animation K.O., version shiny, grand sprite de combat 96×96.
