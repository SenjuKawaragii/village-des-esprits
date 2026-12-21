using System;
using System.Collections.Generic;
using UnityEngine;
using Village.Decor;
using Village.Life;
using Village.Realms;
using Village.UI;

namespace Village.Plus
{
    /// <summary>
    /// Le guide (journal, onglet « Guide ») : chaque façon de jouer expliquée en deux ou trois lignes.
    /// Une fiche s'ouvre quand on découvre ce dont elle parle ; un petit message le dit (« Nouveau dans le guide »).
    /// Les fiches déjà vues sont gardées dans PlusState.guideKnown (un bit chacune) : toujours ajouter les nouvelles à la fin.
    /// </summary>
    public class Guide : MonoBehaviour
    {
        public struct Page
        {
            public string title, text;
            public Func<Sprite> icon;
            public Func<bool> open;
            public Color tint;
        }

        static PlusState S => P.S;
        static int Quest => Story.StoryManager.State != null ? Story.StoryManager.State.quest : 0;
        static int Kills { get { int n = 0; if (S.kills != null) foreach (var k in S.kills) n += k; return n; } }
        static int Sum(int[] a) { int n = 0; if (a != null) foreach (var k in a) n += k; return n; }

        static readonly Color Gold = new Color(1f, 0.8f, 0.4f), Pink = new Color(0.95f, 0.5f, 0.62f), Blue = new Color(0.5f, 0.82f, 1f),
            Green = new Color(0.55f, 0.85f, 0.5f), Violet = new Color(0.72f, 0.55f, 1f), Red = new Color(1f, 0.45f, 0.4f);

        static Page G(Color tint, Func<Sprite> icon, string title, string text, Func<bool> open) => new Page { tint = tint, icon = icon, title = title, text = text, open = open };

        /// <summary>Les fiches, dans l'ordre (ne jamais en retirer ni en déplacer : la sauvegarde garde leur numéro).</summary>
        public static readonly Page[] Pages =
        {
            G(Gold, () => MapArt.Icon("quete"), "Le prochain but",
                "En haut à droite : la quête de l'histoire, ce qu'il faut faire, et à combien de pas c'est. La flèche dorée y mène.\nDessous, « En ce moment » : fête, événement, demande… Quand l'histoire n'a pas d'endroit où aller, la flèche devient bleue et mène là.",
                () => true),
            G(Green, () => UIArt.Icon("perso"), "Bouger et agir",
                "ZQSD (ou WASD, ou les flèches) pour marcher. E ou clic gauche pour agir : parler, ramasser, couper, frapper. Maj pour esquiver.\nSur téléphone : le joystick en bas à gauche et le bouton Action.",
                () => true),
            G(Blue, () => MapArt.Icon("lieu"), "La carte, le sac, le journal",
                "M : la carte (clique pour poser un repère). I : le sac (la première rangée, c'est ta barre, touches 1 à 0). J : le journal (quêtes, compétences, recettes, et ce guide). Échap : le menu et la sauvegarde.",
                () => true),
            G(Gold, () => ItemDatabase.Icon(ItemId.Planche), "Construire et fabriquer",
                "B : construire. Choisis dans le catalogue, puis clique où poser (R pour tourner, U pour annuler). L'onglet Fabriquer (ou O) transforme le bois et la pierre en planches, outils et objets.",
                () => Quest >= 1),
            G(Red, () => Combat.NightArt.Frames(Combat.YokaiKind.Lanterne)[0], "La nuit et les yokai",
                "Quand il fait noir, les yokai sortent. Frappe avec E ou clic gauche : le troisième coup est le plus fort. Esquive au dernier moment (Maj) : le coup suivant compte double. Les lanternes et les tours de garde protègent le village.",
                () => LifeManager.Day >= 2 || Kills > 0),
            G(Violet, () => JournalArt.SkillIcon(Skill.Esprit), "Les niveaux et les compétences",
                "Combattre, récolter et finir des quêtes donne de l'expérience. À chaque niveau, un point à dépenser dans le journal (J → Compétences) : talents toujours actifs, ou techniques à lancer avec X, V et T.",
                () => Skills.Level >= 2),
            G(Pink, () => UIArt.Icon("perso"), "Kurama, le renard",
                "Ton ami renard te suit partout. Caresse-le et nourris-le (E près de lui) : il gagne des queues et de nouveaux pouvoirs. Jauge pleine : Espace pour l'attaque ultime. À 5 queues, Y pour monter sur son dos.",
                () => Spirits.SpiritCompanion.Instance != null && Spirits.SpiritCompanion.Instance.Befriended),
            G(Pink, () => LifeArt.Bubble(true), "Les voisins",
                "H pour accueillir un voyageur. Parle aux habitants chaque jour, offre-leur des cadeaux (le triple le jour de leur anniversaire, voir le calendrier). Ceux qui ont un « ! » ont une quête pour toi.",
                () => Quest >= 3),
            G(Gold, () => ItemDatabase.Icon(ItemId.LingotOr), "Le village grandit",
                "À la Maison du conseil, on fait monter le village de rang : hameau, village, bourg, ville, capitale. Les habitants plantent des piquets « Ici, je voudrais un… » : construire dessus rapporte bien plus.",
                () => S.townRank > 0 || S.ordersDone > 0 || Quest >= 10),
            G(Blue, () => CreatureDatabase.Portrait("Boulotte"), "Les autres mondes",
                "Yoru le passeur (ou la touche G) t'emmène ailleurs : montagne, Néo-Kaze, mer d'en bas, mine, volcan, tour, arène. Chaque monde a ses gens, ses quêtes, ses matériaux.",
                () => RealmManager.CanTravel),
            G(Green, () => CreatureDatabase.Portrait("Champidou"), "Les créatures",
                "Dans le monde sauvage, affaiblis une créature puis lance un talisman pour la capturer. Elles se battent avec toi (Tab pour changer, K pour l'équipe). C : le carnet des créatures.",
                () => CreatureCollection.CapturedSpecies > 0),
            G(Gold, () => ItemDatabase.Icon(ItemId.Lingot), "Les métiers",
                "Pêcheur, forgeron, mineur, guerrier, fermier, bûcheron, cuisinier, dresseur : chacun monte en le faisant. Choisis ton métier principal (J → Métiers) ; chaque jour, une commande par métier.",
                () => Sum(S.jobXp) > 0),
            G(Violet, () => UIArt.Icon("perso"), "La bande",
                "L : ta bande. Recrute un habitant (3 cœurs d'amitié) ou crée un coéquipier. Deux marchent avec toi et se battent. Remplis la jauge : ton prochain troisième coup lance une attaque combinée.",
                () => Band.Members.Count > 0 || Quest >= 20),
            G(Green, () => MapArt.Icon("direction"), "Le vaste monde",
                "Au-delà du village : huit biomes, des villages à découvrir (une demande du chef par jour), des curiosités, des animaux sauvages (le carnet, dans le journal), des coffres anciens et des donjons.",
                () => S.hamletsFound != 0 || S.landsSeen != 0),
            G(Gold, () => MemoryArt.Stone(), "La renommée",
                "Aider les gens d'un biome (quêtes, yokai vaincus, demandes, invasions) fait monter ta renommée là-bas : inconnu, voyageur, ami, héros, légende. À chaque rang, une lettre avec un cadeau arrive dans la boîte aux lettres. J → Renommée.",
                () => Sum(S.biomeRep) > 0),
            G(Red, () => CityArt.Banner(0), "Les grandes cités et la guerre",
                "Quatre grandes cités fortifiées, loin dans les biomes. Leur seigneur a une demande chaque jour. À l'est, Tetsugane prépare la guerre : quand ses soldats attaquent un village, cours le défendre avant la fin du temps.",
                () => S.citiesFound != 0 || War.Stage >= 1),
            G(Blue, () => UIArt.Icon("lune"), "Les grands événements",
                "De temps en temps, quelque chose arrive : éclipse et yokai chatoyants, tanuki voleur, étoile tombée, bouteille au trésor, animal doré, marché secret la nuit. Tout est gardé dans l'album des merveilles (journal → Carnet).",
                () => S.shinyCount + S.thievesCaught + S.starsMined + S.marketVisits + S.trailsDone + S.invasionsWon > 0 || S.goldenSeen.Count > 0 || LifeManager.Day >= 3),
            G(Pink, () => UIArt.Icon("soleil"), "Les fêtes des biomes",
                "Un jour sur deux, de 8 h à 23 h, un biome fait la fête (annoncée le matin, sur la carte). Chaque fête a son jeu. Gagne-les toutes les huit pour un beau cadeau.",
                () => LifeManager.Day >= 2),
        };

        // ------------------------------------------------------------------ Les fiches découvertes

        public static bool Known(int i) => S != null && S.guideKnown >= 0 && (S.guideKnown & (1 << i)) != 0;

        public static int KnownCount
        {
            get { int n = 0; for (int i = 0; i < Pages.Length; i++) if (Known(i)) n++; return n; }
        }

        float next;

        void Update()
        {
            if (Time.time < next || !P.Started || S == null || Story.StoryManager.State == null || !Story.StoryManager.State.introDone) return;
            next = Time.time + 2f;
            if (VillageGame.UIBlocking) return;
            bool first = S.guideKnown < 0; // ancienne partie, ou nouvelle : ce qui est déjà ouvert l'est sans message
            if (first) S.guideKnown = 0;
            for (int i = 0; i < Pages.Length; i++)
            {
                if ((S.guideKnown & (1 << i)) != 0) continue;
                bool open;
                try { open = Pages[i].open(); } catch { open = false; }
                if (!open) continue;
                S.guideKnown |= 1 << i;
                if (!first)
                {
                    P.Toast($"Nouveau dans le guide : « {Pages[i].title} » (journal, J)", 5f);
                    return; // un seul message à la fois
                }
            }
        }
    }
}
