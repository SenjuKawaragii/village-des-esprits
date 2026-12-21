# Prochain but et guide

Retour à l'[[Accueil]]. Codé le 21/12/2026. **Pas encore testé en jeu.**

Le but : qu'on sache toujours quoi faire, et qu'on comprenne tout.

## Le prochain but (en haut à droite)
- **L'histoire** : le titre de la quête, ses objectifs, et en bleu « ➜ à 120 pas, au sud-est ». La flèche dorée autour du perso y mène (comme avant).
- **En ce moment**, juste dessous : les deux buts les plus pressés, dans cet ordre :
  1. l'événement en cours (invasion, éclipse, voleur, étoile…), avec le temps qui reste ;
  2. la fête du jour, si on ne l'a pas encore gagnée ;
  3. des points de compétence à dépenser ;
  4. une quête de quelqu'un qui est finie (« retourne voir… ») ;
  5. la chronique en cours, la chasse au trésor ;
  6. la demande d'un seigneur de cité ;
  7. une quête de quelqu'un en cours ;
  8. ce qu'il reste à découvrir : cités, villages, donjons des biomes, fêtes.
- Quand l'histoire n'a pas d'endroit où aller (ou qu'elle est finie), **la flèche devient bleue** et mène au premier but qui a un lieu.
- Code : `Plus/Goals.cs` (les buts), `Story/StoryManager.cs` (le cadre et la flèche).

## Le journal (J)
- Page **Quêtes** : tous les buts du moment, en haut, avant « Autour du village ».
- Onglet **Guide** (le 12e) : 18 fiches, chacune explique une façon de jouer en 2 ou 3 lignes :
  le prochain but, bouger et agir, la carte, le sac et le journal, construire et fabriquer, la nuit et les yokai, les niveaux et les compétences, Kurama, les voisins, le village qui grandit, les autres mondes, les créatures, les métiers, la bande, le vaste monde, la renommée, les grandes cités et la guerre, les grands événements, les fêtes des biomes.
- Une fiche s'ouvre quand on découvre ce dont elle parle. Un message le dit : « Nouveau dans le guide : … (journal, J) ». Les fiches encore fermées montrent « ??? ».
- Une ancienne partie ouvre d'un coup ce qu'elle connaît déjà, sans message.
- Sauvegarde : `PlusState.guideKnown` (un bit par fiche, -1 = pas encore regardé). Toujours ajouter les nouvelles fiches à la fin.
- Code : `Plus/Guide.cs`, page dans `Plus/JournalUI.cs`.

## À vérifier en jeu
- que le cadre « En ce moment » ne cache rien d'important à l'écran (PC et téléphone) ;
- que la distance se met bien à jour en marchant ;
- que les messages « Nouveau dans le guide » n'arrivent pas trop souvent ;
- que les douze onglets du journal tiennent bien au-dessus des boutons du bas.
