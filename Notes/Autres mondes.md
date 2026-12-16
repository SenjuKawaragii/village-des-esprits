# Autres mondes (16/12/2026, compilés, pas encore testés en jeu)

Retour à l'[[Accueil]] · [[Combat et yokai]] · [[Esprits et villageois]] · [[Commandes]]

Remplace la version du 14/12 décrite dans [[Monde des esprits]]. Solo seulement : le passage est bloqué en coop.

## Y aller
- **Yoru le passeur** : à l'est de la place, à partir du 2e jour. Il donne son sifflet (touche **G**).
- Ou le **Transporteur**, une fois réveillé.
- On arrive au **carrefour des portails** : montagne, Néo-Kaze, mer d'en bas, mine, donjons, monde sauvage, volcan, tour sans fin, arène.
- G au carrefour = village. G dans un monde = carrefour. Le temps du village est arrêté pendant le voyage.

![[Images/Plan_des_mondes.png]]

## Les lieux
| Monde | Ce qu'on y trouve | Ressources | Grand ennemi |
|---|---|---|---|
| Montagne | refuge d'Iwao, forge de Yuna, source chaude (soigne), Sōgen près du lac | glace éternelle, fer céleste, fourrure | Ryūzan, au sommet |
| Néo-Kaze | armes (Kaito-9), nouilles (Mei), échanges (Nova), docteur Rin, Pixel, passants, voitures, drones | circuits, cellules d'énergie (chantiers de l'est) | Titan-9, chantier nord |
| Mer d'en bas (Shinkai) | Nami dans sa maison-coquillage (soigne l'équipe, échanges), Isao, Nagi, Shiho près de l'épave | perles de mer, corail rouge | Umibōzu, dans la fosse au nord |
| Mine | 5 étages de roche à creuser, Dosan le vieux mineur, un four | charbon, fer, or, diamant, cristal | Ōmukade, au 5e étage |
| Volcan | lave, geysers, Homura la forgeronne, la forge ancienne | pierre de feu | Wanyūdō, dans le cratère |
| Tour sans fin | 50 étages, une salle par étage | coffre tous les 5 étages | un gardien tous les 10 étages |
| Arène | 10 dresseurs à battre dans l'ordre | pièces, runes, diamants | Hinata, la championne |
| Monde sauvage | la forêt, le plus d'espèces à capturer | âmes de yokai | — |
| Donjons | 4 salles : 3 vagues, mélodie des stèles, gardien, grand ennemi | éclats de portail | voir dessous |

Les filons se récoltent en 3 coups, une fois par jour.

### Donjons (Facile, Normal, Difficile)
1. La crypte des racines : Tsuchigumo, l'araignée de terre
2. Le palais de glace : Yuki-onna, la dame des neiges
3. Le sanctuaire des ombres : Gashadokuro, le squelette géant

Finir un donjon ouvre le suivant. Les grands ennemis peuvent être refaits. La première fois, ils donnent leur arme ; ensuite, une pièce d'armure qu'on n'a pas, ou des pièces.

### La mer d'en bas (16/12/2026)
![[Images/mer.png]]

### La mine (16/12/2026)
![[Images/mine-etages.png]]
![[Images/mine-creatures.png]]
- Cinq étages : La galerie de Dosan, Les veines rousses, La salle dorée, Le puits de cristal, Le nid d'Ōmukade.
- Dosan donne la pioche en bois la première fois qu'on lui parle, puis quatre quêtes.
- Creuser : maintenir le bouton d'action (ou le clic) face à la roche. Le puits mène à l'étage du dessous.
- Les galeries changent chaque jour.
- Créatures : Taupignon, Lampyrion, Gemmadon.
- Code : `Realms/Mine.cs`, dessins `Realms/MineArt.cs`.

### Les événements de la mine (16/12/2026)
- Salle au trésor murée, nid de monstres, éboulement, wagonnet à conduire (trois rails). Ils changent chaque jour.
- Code : `Realms/MineEvents.cs`.

### Le volcan (16/12/2026)
![[Images/volcan.png]]
![[Images/wanyudo.png]]
- La lave brûle, sauf avec l'armure de lave complète. La terre fume avant de cracher.
- Forge ancienne, à l'est : 3 pierres de feu + 1 lingot d'or + 1 charbon = acier de lave.
- Créatures : Braselin, Cendreluve, Scorilave.
- Code : `Realms/Volcano.cs`, dessins `Realms/VolcanoArt.cs`.

### La tour sans fin (16/12/2026)
![[Images/tour.png]]
- On repart du dernier gardien battu. Tout en haut : la Lame de l'aurore, unique.
- Code : `Realms/Tower.cs`.

### L'arène (16/12/2026)
- Les dresseurs envoient leurs créatures une par une. La tienne tape deux fois plus fort ici. Toute l'équipe épuisée = perdu.
- Revanche possible une fois par jour. Code : `Realms/Arena.cs`.

### Les contrats de chasse (16/12/2026)
- Au tableau du village : un grand ennemi par jour, dans un monde déjà visité. Une traînée dorée montre le chemin.
- Code : `Plus/Contracts.cs`.

### Les neuf grands yokai
![[Images/boss-yokai.png]]
Ryūzan (montagne), Umibōzu (mer), Ōmukade, le mille-pattes géant (mine), Wanyūdō, la roue de feu (volcan), Titan-9 l'oni de fer (Néo-Kaze), et Orochi (la faille, à la fin de [[Grande histoire]]).

## Les créatures
![[Images/Creatures.png]]
| Rareté | Créatures |
|---|---|
| Communes | Boulotte, Champidou, Gobeflaque, Noctille, Cailloupin, Plumeau, Rongecâble, Boulon, Bullotin et Corallin (mer) |
| Rares | Givrelune, Cornecristal, Néochat, Méduvolt, Pinceroc, Ondulys, Perlune et Voilombre (mer) |
| Très rares | Aurorelle, Umbrave, Glaciaire, Kabutron, Lanterneau (mer), et Kagetsuki (déjà là avant) |
| Légendaires | Solyphée (phénix, montagne), Tatsunami (dragon d'eau, monde sauvage) |

- Une créature **rose** est ensorcelée : elle attaque, on ne la capture pas, elle laisse des ressources.
- Le rouge au sol annonce chaque attaque.
- Capture : l'épuiser, puis lancer un talisman. Carnet : touche C.

## L'équipe (16/12/2026)
- À gauche de l'écran : Kurama, puis jusqu'à cinq créatures. Une seule se bat avec toi.
- **K** ou toucher une case : la fiche (niveau, vie, attaque, défense, vitesse, nature, attaques, surnom). **Tab** : la suivante.
- Elles gagnent de l'expérience à chaque ennemi vaincu, et quand on capture la même espèce.
- Nature : forte contre certaines (x1,5), faible contre d'autres (x0,75).
- Elles perdent de la vie au contact des ennemis. Épuisée : elle rentre, la suivante arrive. Soin : attendre, dormir, un radis, ou Nami.
- Code : `Realms/Team.cs` (règles), `Realms/TeamUI.cs` (écran).

### Les évolutions (16/12/2026)
![[Images/evolutions.png]]
- Commune niveau 15, rare 22, très rare 30, légendaire 38. Nouvelle forme, plus de force, et une attaque spéciale selon sa nature.
- Code : `Realms/Evolution.cs`.

## Les quêtes secondaires (88)
- Nouveaux genres : livrer à quelqu'un, chasser des yokai la nuit, construire.
- Voyageurs au village (7 h à 21 h, un par jour) : Tama, Gorō, Mizuki, Kenzo, Ayame, Professeur Baku. Celui dont la quête est prête à rendre est là chaque jour. Les personnages de l'histoire passent un jour sur trois.
- Dans les mondes : Iwao, Yuna, Sōgen, Kaito-9, Nova, Pixel, docteur Rin.
- Arrivent avec l'histoire : Shiori, Akari, Botan, Mikan, Kuro, Umi, Sora (village), Yukime (montagne), Renji, Aiko, Tetsu (Néo-Kaze).
- Suivi : journal (J), onglet **Autres mondes**.

## Code
`Realms/` : `RealmManager` (voyages, lieux, donjons, boss), `RealmArea` (décor, filons, météo), `RealmArt` et `SeaArt` (dessins), `RealmCreature`, `CreatureDatabase`, `CreatureArt`, `CreatureCollection` (carnet), `SideQuests` (personnages et quêtes).
