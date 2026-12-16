using System.Collections.Generic;
using UnityEngine;
using Village.Building;
using Village.Combat;
using Village.Life;
using Village.Plus;

namespace Village.Villagers
{
    public enum Trait { Timide, Grognon, Reveur, Bavard, Brave, Gourmand }

    /// <summary>Ce qui vient de se passer au village : les villageois en parlent.</summary>
    public static class VillageNews
    {
        static int builtDay = -9, killNight = -9, kills;
        static BuildingId built;

        /// <summary>Une nuit va du soir au matin : avant midi, c'est encore celle de la veille.</summary>
        static int NightOf => LifeManager.Hour < 12f ? LifeManager.Day - 1 : LifeManager.Day;

        public static void Reset() { builtDay = -9; killNight = -9; kills = 0; }

        public static void Kill()
        {
            if (killNight != NightOf) { killNight = NightOf; kills = 0; }
            kills++;
        }

        public static void Built(BuildingId id) { built = id; builtDay = LifeManager.Day; }

        /// <summary>Créatures apaisées la nuit dernière.</summary>
        public static int LastNight => killNight == LifeManager.Day - 1 ? kills : 0;
        /// <summary>La dernière construction, si elle date d'aujourd'hui ou d'hier (null sinon).</summary>
        public static string NewBuilding => LifeManager.Day - builtDay <= 1 && LifeManager.Day >= builtDay ? BuildingDatabase.Get(built).name.ToLower() : null;
    }

    /// <summary>
    /// Le caractère d'un villageois : ce qu'il dit, où il aime s'asseoir et comment il te salue.
    /// Il vient de son prénom : le même villageois garde toujours le même caractère.
    /// </summary>
    public static class Personality
    {
        public static Trait Of(Villager v) => (Trait)(P.Hash(v.villagerName + "caractère") % 6);

        static readonly string[] Names = { "timide", "grognon", "rêveur", "bavard", "brave", "gourmand" };
        public static string Name(Villager v) => "caractère " + Names[(int)Of(v)];

        // Dans l'ordre : timide, grognon, rêveur, bavard, brave, gourmand

        static readonly string[][] General =
        {
            new[]
            {
                "Oh ! Tu m'as fait peur… Non, non, reste. Ça me fait plaisir.", "Je… j'ai failli venir te voir, hier. Et puis je n'ai pas osé.",
                "Il y a un petit coin, derrière ma maison, où personne ne va. Je te le montrerai, un jour.", "Quand il y a trop de monde sur la place, je compte les lanternes. Ça me calme.",
                "J'avais préparé une phrase à te dire, et je l'ai oubliée…",
            },
            new[]
            {
                "Quoi encore ? … Ah, c'est toi. Bon. Assieds-toi.", "De mon temps, les chemins étaient droits. Enfin… celui-là est pas mal.",
                "Kurama a dormi sur mon linge propre. ENCORE.", "Je ne suis pas de mauvaise humeur. C'est ma tête normale.",
                "On me dit de sourire. Je souris à l'intérieur, voilà.",
            },
            new[]
            {
                "Si on pouvait marcher sur les nuages, tu crois qu'il faudrait enlever ses chaussures ?", "Cette nuit, j'ai rêvé que le village flottait au-dessus de la mer.",
                "Chut… Écoute. Le vent raconte la même histoire depuis ce matin.", "J'ai donné un nom à chaque étoile. Il m'en reste beaucoup.",
                "Pardon, tu parlais ? J'étais très loin d'ici.",
            },
            new[]
            {
                "Ah, te voilà ! J'ai mille choses à te raconter. Alors, d'abord… Par où je commence ?", "Tu ne devineras jamais ce que j'ai entendu au puits ! … Bon, moi non plus, j'ai mal entendu.",
                "Je ne suis pas du genre à parler des autres, mais…", "Et là, je lui ai dit, et il m'a répondu, et moi j'ai dit… Tu m'écoutes ?",
                "Il paraît que je parle trop. C'est ma voisine qui le dit. Et son cousin. Et tout le monde.",
            },
            new[]
            {
                "Je m'entraîne avec un bâton tous les matins. Un jour, je monterai la garde avec toi !", "Peur, moi ? Jamais. … Sauf des araignées. Ne le dis à personne.",
                "Regarde cette cicatrice ! … C'était une casserole, mais quand même.", "Si tu pars à l'aventure, pense à moi. Mon sac est prêt depuis trois ans.",
                "Un village, ça se défend ensemble. Tu peux compter sur moi.",
            },
            new[]
            {
                "Tu sens ça ? Quelqu'un cuisine. Je reconnais la soupe de radis à cent pas.", "J'ai mangé, mais je pourrais manger.",
                "Ma recette secrète ? Un peu plus de tout.", "Je réfléchis mieux le ventre plein. Là, par exemple, je ne réfléchis pas du tout.",
                "Un sushi, c'est un poisson qui a réussi sa vie.",
            },
        };

        static readonly string[] Rain =
        {
            "J'aime bien la pluie. Tout le monde rentre, et le village est à moi.", "Encore de l'eau. Mes genoux me l'avaient dit hier.",
            "Chaque goutte est un petit tambour. Tu entends la chanson ?", "Quel temps ! Remarque, ça donne un sujet de conversation.",
            "La pluie ? Un peu d'eau n'a jamais arrêté un héros !", "Un temps à soupe, ça. Un temps à DEUX soupes.",
        };
        static readonly string[] Snow =
        {
            "Les pas dans la neige… On sait toujours qui est passé. C'est un peu gênant.", "Il neige. Évidemment. Juste après que j'ai balayé.",
            "La neige, c'est le ciel qui se repose sur nous.", "Attention, ça glisse devant chez moi ! Je le sais, j'y suis tombé trois fois.",
            "Bataille de boules de neige ? Je te préviens, je vise bien.", "Si on met du sirop sur la neige, ça compte comme un repas ?",
        };
        static readonly string[] Night = // {0} = créatures apaisées la nuit dernière
        {
            "Cette nuit, j'ai tout entendu sous ma couverture… Tu en as apaisé {0}. Merci.", "Quel vacarme, cette nuit ! … {0} créatures ? Bon. Alors je ne dis rien. Merci.",
            "J'ai vu des lueurs monter dans le ciel, cette nuit. {0}, comme des lucioles. C'était toi ?", "Tout le monde ne parle que de ça ! {0} créatures en une nuit ! Moi, j'ai dit que c'était vingt.",
            "{0} créatures apaisées ! J'étais derrière ma porte, un balai à la main. Au cas où.", "{0} créatures en une nuit ! Tu dois mourir de faim. Moi, j'aurais faim.",
        };
        static readonly string[] Built = // {0} = la dernière construction
        {
            "J'ai vu la nouveauté ({0})… J'en ai fait trois fois le tour quand personne ne regardait.", "La nouveauté, là ({0}). C'est de travers. … Non. C'est bien. C'est très bien.",
            "La nouveauté ({0}) : on dirait qu'elle attendait sa place depuis toujours.", "Tu as vu la nouveauté ({0}) ? Suis-je bête, c'est toi qui l'as faite ! J'en parle à tout le monde !",
            "Solide, la nouveauté ({0}) ! J'ai tapé dessus pour vérifier. Aïe.", "Jolie, la nouveauté ({0}). Ça se mange ? Dommage.",
        };
        static readonly string[] Gossip = // {0} = un autre habitant
        {
            "{0} m'a fait signe, ce matin. J'ai répondu… mais trop tard, je crois.", "{0} chante le matin. Faux. Mais ça me manquerait, si ça s'arrêtait.",
            "Je crois que {0} parle aux fleurs. Je crois aussi que les fleurs répondent.", "{0} et moi, on a discuté trois heures ! Enfin, surtout moi.",
            "J'ai défié {0} au bras de fer. On va dire que c'était un match nul.", "{0} a un bocal de prunes caché quelque part. Je le trouverai.",
        };
        static readonly string[] Evening =
        {
            "Le soir, les lanternes font de grandes ombres. Reste un peu avec moi ?", "La nuit tombe. Ferme bien ta porte, et pas de bêtises.",
            "L'heure où le ciel hésite entre deux couleurs… ma préférée.", "Déjà le soir ? Mais je n'ai même pas fini de raconter ma journée !",
            "La nuit arrive. Si tu as besoin de moi, crie fort. J'ai le sommeil lourd.", "Le soir, c'est l'heure du deuxième dîner.",
        };
        static readonly string[] Pretty =
        {
            "C'est si beau, maintenant… Je sors plus souvent, tu sais.", "Le village est devenu joli. Je l'ai dit une fois, je ne le répéterai pas.",
            "On dirait un village dessiné dans un livre. On est peut-être dedans.", "Les voyageurs ne parlent que de notre village ! C'est un peu grâce à moi, j'en parle beaucoup.",
            "Un si beau village mérite qu'on se batte pour lui.", "C'est tellement beau ici que j'en oublie de manger. … Presque.",
        };
        static readonly string[] Armed = // une épée forgée dans la main du joueur
        {
            "Elle… elle coupe, ton épée ? Tu peux la pointer ailleurs ?", "Range-moi ça, tu vas éborgner quelqu'un.",
            "Ton épée murmure. Tu ne l'entends pas ?", "Oh, la belle épée ! Elle vient d'où ? Elle s'appelle comment ? Je peux la tenir ?",
            "Quelle lame ! Laisse-moi la porter. Juste une minute. Deux.", "Avec une lame pareille, on doit couper des radis très, très fins.",
        };

        static readonly Queue<string> said = new Queue<string>();

        /// <summary>Ce qu'il te dit aujourd'hui, selon son caractère et ce qui se passe au village.</summary>
        public static string Line(Villager v)
        {
            int t = (int)Of(v);
            var now = new List<string>(); // l'actualité
            if (LifeManager.Hour < 15f && VillageNews.LastNight >= 2) { now.Add(string.Format(Night[t], VillageNews.LastNight)); }
            if (VillageNews.NewBuilding != null) now.Add(string.Format(Built[t], VillageNews.NewBuilding));
            if (LifeManager.Raining) now.Add(Rain[t]);
            if (LifeManager.Today == Weather.Neige) now.Add(Snow[t]);
            if (LifeManager.Hour >= 18f) now.Add(Evening[t]);
            if (Blades.Held(P.Player) != null) now.Add(Armed[t]);
            if (BuildMode.Instance != null && BuildingDatabase.Beauty(BuildMode.Instance.Buildings) >= 60) now.Add(Pretty[t]);
            string other = Other(v);
            if (other != null) now.Add(string.Format(Gossip[t], other));

            string line = Random.value < 0.6f ? Fresh(now) : null;
            line = line ?? Fresh(new List<string>(General[t])) ?? General[t][Random.Range(0, General[t].Length)];
            said.Enqueue(line);
            while (said.Count > 14) said.Dequeue();
            return line;
        }

        /// <summary>Une phrase qu'on n'a pas entendue récemment (null = aucune).</summary>
        static string Fresh(List<string> from)
        {
            from.RemoveAll(l => said.Contains(l));
            return from.Count > 0 ? from[Random.Range(0, from.Count)] : null;
        }

        static string Other(Villager v)
        {
            var names = new List<string>();
            if (VillageManager.Instance != null) foreach (var o in VillageManager.Instance.Residents) if (o != null && o != v) names.Add(o.villagerName);
            if (LifeManager.State.rimuruArrived) names.Add("Rimuru");
            return names.Count > 0 ? names[Random.Range(0, names.Count)] : null;
        }

        // ------------------------------------------------------------------ Ses habitudes

        /// <summary>À quel point cette place lui plaît : le timide fuit la foule, le bavard la cherche…</summary>
        public static float Likes(Villager v, BuildingId place, bool company)
        {
            switch (Of(v))
            {
                case Trait.Timide: return company ? 0.05f : 1f;
                case Trait.Grognon: return (place == BuildingId.Banc || place == BuildingId.BancOmbrelle ? 2f : 0.6f) * (company ? 0.4f : 1f);
                case Trait.Reveur: return place == BuildingId.Balancoire ? 5f : 1f;
                case Trait.Bavard: return company ? 6f : 1f;
                case Trait.Brave: return place == BuildingId.FeuDeCamp ? 2f : 1f;
                default: return place == BuildingId.FeuDeCamp ? 5f : 1f;
            }
        }

        /// <summary>Te salue-t-il quand tu passes ? Le timide et le grognon attendent de mieux te connaître.</summary>
        public static bool Greets(Villager v)
        {
            var t = Of(v);
            return v.Hearts >= (t == Trait.Timide ? 3 : t == Trait.Grognon ? 5 : t == Trait.Bavard ? 0 : 1);
        }
    }
}