using System.Collections.Generic;
using UnityEngine;
using Village.Building;
using Village.Life;

namespace Village.Villagers
{
    /// <summary>Une place pour se détendre : un bout de banc, la balançoire, un coin du feu.</summary>
    public class Seat
    {
        public PlacedBuilding building;
        public int index;
        public Vector2 at;     // où il s'installe
        public Vector2 front;  // d'où il s'installe (devant, là où l'on peut marcher)
        public Vector2 look;   // vers où il regarde
        public SwingRide swing;

        public string Line => building == null ? null
            : building.id == BuildingId.Balancoire ? "Plus haut, plus haut ! Tu devrais essayer, après moi !"
            : building.id == BuildingId.FeuDeCamp ? "Viens te réchauffer. Près du feu, tout a l'air plus simple."
            : "Assieds-toi un moment ! D'ici, on voit tout le village.";
    }

    /// <summary>Les places où les villageois vont se détendre l'après-midi et le soir.</summary>
    public static class Leisure
    {
        static readonly Dictionary<(PlacedBuilding, int), Villager> taken = new Dictionary<(PlacedBuilding, int), Villager>();

        static IEnumerable<Seat> SeatsOf(PlacedBuilding b)
        {
            Vector2 foot = b.transform.position; // milieu du bas
            switch (b.id)
            {
                case BuildingId.Banc:
                case BuildingId.BancOmbrelle:
                    for (int i = 0; i < 2; i++)
                    {
                        float x = foot.x + (i == 0 ? -0.6f : 0.6f);
                        yield return new Seat { building = b, index = i, at = new Vector2(x, foot.y + 0.3f), front = new Vector2(x, foot.y - 0.4f), look = Vector2.down };
                    }
                    break;
                case BuildingId.Balancoire:
                    yield return new Seat { building = b, at = foot + new Vector2(0f, 0.32f), front = foot + new Vector2(0f, -0.45f), look = Vector2.down, swing = b.GetComponent<SwingRide>() };
                    break;
                case BuildingId.FeuDeCamp:
                    var spots = new[] { new Vector2(-1.05f, 0.1f), new Vector2(1.05f, 0.1f), new Vector2(-0.6f, -0.7f), new Vector2(0.6f, -0.7f) };
                    for (int i = 0; i < spots.Length; i++)
                        yield return new Seat { building = b, index = i, at = foot + spots[i], front = foot + spots[i], look = new Vector2(-spots[i].x, i < 2 ? 0f : 0.9f) };
                    break;
            }
        }

        /// <summary>Une place libre pas trop loin (null = aucune).</summary>
        public static Seat Find(Villager who, Vector2 from, float range)
        {
            if (BuildMode.Instance == null) return null;
            var free = new List<Seat>();
            foreach (var b in BuildMode.Instance.Buildings)
            {
                if (b == null || Vector2.Distance(b.transform.position, from) > range) continue;
                foreach (var s in SeatsOf(b))
                {
                    if (Taken(s, who) || (s.swing != null && s.swing.Busy)) continue;
                    var under = BuildMode.Instance.At(VillageGame.Cell(s.front));
                    if (under != null && under != b && !BuildingDatabase.Get(under.id).walkable) continue;
                    free.Add(s);
                }
            }
            // Chacun choisit selon son caractère
            float total = 0f;
            foreach (var s in free) total += Personality.Likes(who, s.building.id, HasCompany(s, who));
            float roll = Random.value * total;
            foreach (var s in free)
            {
                roll -= Personality.Likes(who, s.building.id, HasCompany(s, who));
                if (roll <= 0f) return s;
            }
            return null;
        }

        static bool Taken(Seat s, Villager who) => taken.TryGetValue((s.building, s.index), out var v) && v != null && v != who;

        public static void Take(Seat s, Villager v) => taken[(s.building, s.index)] = v;

        public static void Free(Seat s, Villager v)
        {
            if (taken.TryGetValue((s.building, s.index), out var now) && now == v) taken.Remove((s.building, s.index));
        }

        /// <summary>Quelqu'un est-il installé à côté ? (ils bavardent)</summary>
        public static bool HasCompany(Seat s, Villager me)
        {
            foreach (var t in taken)
                if (t.Key.Item1 == s.building && t.Value != null && t.Value != me && t.Value.Seated) return true;
            return false;
        }
    }

    // ====================================================================== Les souhaits

    /// <summary>
    /// Parfois, un villageois rêve d'une construction près de chez lui.
    /// On la pose à 7 cases de sa porte au plus : il est ravi, paie bien, et va l'essayer.
    /// </summary>
    public static class Wishes
    {
        public const float Radius = 7f;
        const int MaxAtOnce = 2; // dans tout le village

        static readonly (BuildingId id, VillagerJob? job, string text)[] Pool =
        {
            (BuildingId.Banc, null, "J'aimerais tant un banc près de chez moi, pour regarder passer les gens."),
            (BuildingId.BancOmbrelle, null, "Une pause thé à l'ombre, juste devant la maison… Tu imagines, un banc et une ombrelle ?"),
            (BuildingId.Balancoire, null, "Ne te moque pas… mais j'ai toujours rêvé d'une balançoire."),
            (BuildingId.FeuDeCamp, null, "Le soir, on pourrait se raconter des histoires autour d'un feu de camp."),
            (BuildingId.Lanterne, null, "La nuit, il fait si noir devant ma porte. Une lanterne me rassurerait."),
            (BuildingId.LanternePierre, null, "Une belle lanterne de pierre, comme celles d'autrefois… Ce serait magnifique."),
            (BuildingId.Jizo, null, "Un petit Jizo veillerait sur ma maison. Tu pourrais en poser un ?"),
            (BuildingId.Koinobori, null, "Quand j'étais enfant, des carpes de papier dansaient au-dessus du toit. Elles me manquent."),
            (BuildingId.GrandArbre, null, "Un grand arbre près de chez moi, pour voir passer les saisons. C'est mon rêve."),
            (BuildingId.Linge, null, "Mon linge sèche par terre… Un fil à linge, ce serait le luxe !"),
            (BuildingId.Hortensia, VillagerJob.Jardinier, "Il manque des hortensias dans le coin. N'importe quelle couleur, je les aime toutes !"),
            (BuildingId.Parterre, VillagerJob.Jardinier, "Un parterre fleuri devant chez moi, et je chanterai toute la journée."),
            (BuildingId.Niwaki, VillagerJob.Jardinier, "Je rêve de tailler un pin, un vrai, branche par branche."),
            (BuildingId.BoisEmpile, VillagerJob.Bucheron, "L'hiver vient vite. Un bon tas de bois près de chez moi, et je dors tranquille."),
            (BuildingId.RocherMousse, VillagerJob.TailleurDePierre, "Un beau rocher moussu, juste pour le regarder. Les pierres aussi ont droit au repos."),
            (BuildingId.Caisses, VillagerJob.Marchande, "Je ne sais plus où mettre mes légumes ! Il me faudrait des caisses, près de la maison."),
            (BuildingId.CharretteFleurs, VillagerJob.Marchande, "Une charrette fleurie devant chez moi, ça attirerait les clients !"),
        };

        static (BuildingId id, VillagerJob? job, string text) Of(BuildingId id)
        {
            foreach (var w in Pool) if (w.id == id) return w;
            return (id, null, "J'aimerais bien avoir ça près de chez moi.");
        }

        public static string Text(BuildingId id) => "« " + Of(id).text + " »";
        public static string Name(BuildingId id) => BuildingDatabase.Get(id).name;
        public static int Reward(BuildingId id) => 30 + 10 * BuildingDatabase.Get(id).beauty;

        /// <summary>Cette construction existe-t-elle déjà près de cette porte ?</summary>
        public static PlacedBuilding Near(BuildingId id, Vector2 door)
        {
            if (BuildMode.Instance == null) return null;
            foreach (var b in BuildMode.Instance.Buildings)
                if (b != null && b.id == id && Vector2.Distance(b.transform.position, door) <= Radius) return b;
            return null;
        }

        /// <summary>Un nouveau souhait pour ce villageois (faux = rien pour l'instant).</summary>
        public static bool Pick(Villager v, out BuildingId id)
        {
            id = default;
            if (VillageManager.Instance == null) return false;
            int open = 0;
            var used = new HashSet<BuildingId>();
            foreach (var o in VillageManager.Instance.Residents)
                if (o != null && o.HasWish) { open++; used.Add(o.Wish); }
            if (open >= MaxAtOnce) return false;

            var choice = new List<BuildingId>();
            foreach (var w in Pool)
            {
                if ((w.job.HasValue && w.job.Value != v.job) || used.Contains(w.id)) continue;
                if (!BuildMode.Unlocked(BuildingDatabase.Get(w.id)) || Near(w.id, v.door) != null) continue;
                choice.Add(w.id);
                if (w.job.HasValue) choice.Add(w.id); // un peu plus souvent ce qui va avec son métier
            }
            if (choice.Count == 0) return false;
            id = choice[Random.Range(0, choice.Count)];
            return true;
        }

        /// <summary>Le souhait en cours dans le village pour cette construction (null = personne).</summary>
        public static Villager WhoWants(BuildingId id)
        {
            if (VillageManager.Instance != null)
                foreach (var v in VillageManager.Instance.Residents)
                    if (v != null && v.HasWish && v.Wish == id) return v;
            return null;
        }

        /// <summary>Pour le journal (null = aucun souhait).</summary>
        public static string Summary
        {
            get
            {
                var sb = new System.Text.StringBuilder();
                if (VillageManager.Instance != null)
                    foreach (var v in VillageManager.Instance.Residents)
                        if (v != null && v.HasWish)
                            sb.Append("• ").Append(v.villagerName).Append(" : ").Append(Name(v.Wish).ToLower()).Append(", à 7 cases de sa porte au plus  (")
                              .Append(Reward(v.Wish)).Append(" pièces, amitié)\n");
                return sb.Length > 0 ? sb.ToString().TrimEnd() : null;
            }
        }
    }
}
