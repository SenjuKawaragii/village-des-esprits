using System;
using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Farming;
using Village.Life;
using Village.Player;
using Village.UI;

namespace Village.Plus
{
    /// <summary>Une demande d'habitant : « ici, j'aimerais telle construction » (voir Town).</summary>
    [Serializable]
    public class TownOrder
    {
        public int id;      // BuildingId
        public int x, y;    // l'origine (coin en bas à gauche) de l'emplacement
        public int day;     // le jour où elle a été plantée
        public string who;  // le villageois qui la demande
    }

    /// <summary>
    /// Le village qui grandit : Hameau → Village → Bourg → Ville → Capitale.
    /// - On ne construit que dans les limites du village (des bornes les marquent). Chaque rang les recule.
    /// - On monte de rang à la Maison du conseil : il faut des habitants, de la beauté, des demandes faites, et payer les travaux.
    /// - Chaque rang débloque de nouvelles constructions (grand marché, muraille, tour de guet, château) et rapporte des impôts chaque matin.
    /// - Les habitants plantent des piquets : « ici, j'aimerais une auberge ». La bonne construction au bon endroit rapporte gros.
    /// Ce qui était déjà construit hors des limites reste en place.
    /// </summary>
    public class Town : MonoBehaviour
    {
        public static Town Instance { get; private set; }
        static PlusState S => P.S;

        public static readonly string[] Names = { "Hameau", "Village", "Bourg", "Ville", "Capitale" };
        /// <summary>La moitié du carré des limites, en cases, autour du centre du village.</summary>
        static readonly int[] Half = { 36, 48, 62, 78, 96 };

        public const int MaxRank = 4;
        public static int Rank => P.S == null ? 0 : Mathf.Clamp(P.S.townRank, 0, MaxRank);
        public static string RankName => Names[Rank];
        public static int Limit => Half[Rank];
        /// <summary>« du bourg », « de la ville ».</summary>
        static string OfRank => (Rank >= 3 ? "de la " : "du ") + RankName.ToLower();

        // ------------------------------------------------------------------ Ce qu'il faut pour monter

        class Step
        {
            public int population, beauty, orders;
            public BuildingId? needs;
            public Cost[] cost;
            public int coins;
            public string gift; // ce que ça débloque
        }

        static readonly Step[] Steps =
        {
            null,
            new Step { population = 3, beauty = 40, orders = 1, cost = new[] { new Cost(ItemId.Bois, 40), new Cost(ItemId.Pierre, 30) }, coins = 300,
                gift = "Les limites reculent, les habitants font plus de demandes, et le village paie des impôts chaque matin." },
            new Step { population = 6, beauty = 120, orders = 4, cost = new[] { new Cost(ItemId.Planche, 20), new Cost(ItemId.Brique, 20) }, coins = 800,
                gift = "Le grand marché (des pièces chaque matin selon les habitants)." },
            new Step { population = 10, beauty = 260, orders = 10, needs = BuildingId.GrandMarche, cost = new[] { new Cost(ItemId.Lingot, 12), new Cost(ItemId.Cristal, 6) }, coins = 2000,
                gift = "La muraille et la tour de guet (elle protège le quartier et tire sur les yokai)." },
            new Step { population = 15, beauty = 450, orders = 20, needs = BuildingId.TourGuet, cost = new[] { new Cost(ItemId.LingotOr, 10), new Cost(ItemId.Cristal, 12) }, coins = 5000,
                gift = "Le château : le cœur de la capitale. Impôts doublés, et tout le village l'admire." },
        };

        public static int Population => (Villagers.VillageManager.Instance != null ? Villagers.VillageManager.Instance.Residents.Count : 0) + (LifeManager.State.rimuruArrived ? 1 : 0);
        public static int Beauty => BuildMode.Instance != null ? BuildingDatabase.Beauty(BuildMode.Instance.Buildings) : 0;

        public static int Count(BuildingId id)
        {
            int n = 0;
            if (BuildMode.Instance != null) foreach (var b in BuildMode.Instance.Buildings) if (b != null && b.id == id) n++;
            return n;
        }

        // ------------------------------------------------------------------ Les limites

        /// <summary>Cet emplacement (origine, taille) est-il dans les limites du village ?</summary>
        public static bool Inside(Vector2Int o, Vector2Int size)
        {
            int h = Limit;
            return o.x >= -h && o.y >= -h && o.x + size.x <= h && o.y + size.y <= h;
        }

        public static string OutsideText => Rank >= MaxRank
            ? "C'est hors des limites de la capitale."
            : $"C'est hors des limites {OfRank}. Monte de rang à la Maison du conseil pour agrandir le village.";

        /// <summary>Le rang qu'il faut pour cette construction (0 = dès le début).</summary>
        public static int RankFor(BuildingId id)
        {
            switch (id)
            {
                case BuildingId.GrandMarche: return 2;
                case BuildingId.Muraille: case BuildingId.TourGuet: return 3;
                case BuildingId.Chateau: return 4;
                default: return 0;
            }
        }

        /// <summary>Il ne peut y en avoir qu'un dans tout le village.</summary>
        public static bool Unique(BuildingId id) => id == BuildingId.MaisonConseil || id == BuildingId.Chateau || id == BuildingId.CabaneBande;

        // ------------------------------------------------------------------ Le cycle

        readonly List<GameObject> posts = new List<GameObject>();
        readonly Dictionary<TownOrder, GameObject> stakes = new Dictionary<TownOrder, GameObject>();
        int postsFor = -1;
        bool hooked;
        float next;

        void Awake() => Instance = this;

        void OnDestroy() { if (hooked && DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay -= OnNewDay; }

        void Update()
        {
            if (!hooked && DayNightCycle.Instance != null) { DayNightCycle.Instance.NewDay += OnNewDay; hooked = true; }
            if (Time.time < next) return;
            next = Time.time + 1f;
            if (!P.Started || S == null) { Clear(); return; }
            if (postsFor != Rank) BuildPosts();
            SyncStakes();
            // La toute première demande, sans attendre le lendemain
            if (!Network.NetSession.IsClientOnly && S.orders.Count == 0 && S.ordersDay != LifeManager.Day && Population > 0) NewOrders();
        }

        /// <summary>Après un chargement ou une nouvelle partie.</summary>
        public static void Refresh() { if (Instance != null) Instance.Clear(); }

        void Clear()
        {
            foreach (var p in posts) if (p != null) Destroy(p);
            posts.Clear();
            postsFor = -1;
            foreach (var s in stakes.Values) if (s != null) Destroy(s);
            stakes.Clear();
        }

        void OnNewDay(int day)
        {
            if (!P.Started || S == null || Network.NetSession.IsClientOnly) return;
            // Les impôts
            int tax = Rank * Population * 3 * (Count(BuildingId.Chateau) > 0 ? 2 : 1);
            if (tax > 0) { P.Inv?.AddCoins(tax); P.Toast($"Impôts {OfRank} : +{tax} pièces.", 4f); }
            // Les demandes trop vieilles s'en vont
            for (int i = S.orders.Count - 1; i >= 0; i--)
                if (day - S.orders[i].day > 6) { P.Toast($"{S.orders[i].who} a retiré son piquet : tant pis pour {Name(S.orders[i]).ToLower()}.", 4f); S.orders.RemoveAt(i); }
            NewOrders();
        }

        // ------------------------------------------------------------------ Les bornes

        void BuildPosts()
        {
            foreach (var p in posts) if (p != null) Destroy(p);
            posts.Clear();
            postsFor = Rank;
            int h = Limit;
            var sprite = TownArt.BorderPost();
            for (int k = -h; k <= h; k += 6)
                foreach (var at in new[] { new Vector2(k, -h), new Vector2(k, h), new Vector2(-h, k), new Vector2(h, k) })
                {
                    if (BigMap.Lake.Contains(Vector2Int.FloorToInt(at))) continue;
                    if (Physics2D.OverlapCircle(at + new Vector2(0f, 0.3f), 0.35f) != null) continue; // un arbre, une maison : on saute
                    var sr = P.Game.CreateSprite("Borne du village", sprite, at, transform);
                    posts.Add(sr.gameObject);
                }
        }

        // ------------------------------------------------------------------ Les demandes des habitants

        public static int MaxOrders => Mathf.Min(1 + Rank, 4);

        public static string Name(TownOrder o) => BuildingDatabase.Get((BuildingId)o.id).name;
        public static int Reward(TownOrder o)
        {
            var info = BuildingDatabase.Get((BuildingId)o.id);
            int value = 0;
            foreach (var c in info.cost) value += c.amount;
            return 40 + 12 * info.beauty + value * 2 + 25 * Rank;
        }

        static readonly string[] Asks =
        {
            "Ici, ce serait parfait pour {0}. Je l'imagine déjà.",
            "J'ai planté un piquet : {0}, juste là. Tu crois que c'est possible ?",
            "Le village a besoin de {0}. Et je sais exactement où.",
            "Chaque fois que je passe ici, je me dis : il manque {0}.",
            "Si tu construis {0} à cet endroit, je te le revaudrai !",
        };

        /// <summary>Ce que les habitants peuvent demander : des constructions débloquées, pas des meubles ni des chemins.</summary>
        static List<BuildingInfo> Wanted()
        {
            var list = new List<BuildingInfo>();
            foreach (var info in BuildingDatabase.All)
            {
                if (info.Furniture || info.walkable || info.hidden || !BuildMode.Unlocked(info) || BuildArt.Group(info.id) > 0) continue;
                if (info.category == BuildCategory.Ferme || info.id == BuildingId.Bonhomme || info.id == BuildingId.Transporteur || info.id == BuildingId.Muraille) continue;
                if (Unique(info.id) && Count(info.id) > 0) continue;
                list.Add(info);
                if (info.house || info.beauty >= 4) list.Add(info); // un peu plus souvent les belles choses et les maisons
            }
            return list;
        }

        void NewOrders()
        {
            S.ordersDay = LifeManager.Day;
            if (Villagers.VillageManager.Instance == null || BuildMode.Instance == null) return;
            var people = new List<Villagers.Villager>();
            foreach (var v in Villagers.VillageManager.Instance.Residents) if (v != null && !S.orders.Exists(o => o.who == v.villagerName)) people.Add(v);
            var wanted = Wanted();
            int tries = 0;
            while (S.orders.Count < MaxOrders && people.Count > 0 && wanted.Count > 0 && tries++ < 6)
            {
                var info = wanted[UnityEngine.Random.Range(0, wanted.Count)];
                if (S.orders.Exists(o => o.id == (int)info.id)) continue;
                if (!FindSpot(info, out var spot)) continue;
                var who = people[UnityEngine.Random.Range(0, people.Count)];
                people.Remove(who);
                var order = new TownOrder { id = (int)info.id, x = spot.x, y = spot.y, day = LifeManager.Day, who = who.villagerName };
                S.orders.Add(order);
                P.Toast($"{who.villagerName} a planté un piquet : « {info.name} ici ! » (voir la carte)", 5f);
            }
        }

        /// <summary>Un bon emplacement : dans les limites, libre, pas trop loin des autres constructions.</summary>
        static bool FindSpot(BuildingInfo info, out Vector2Int spot)
        {
            spot = default;
            var all = new List<PlacedBuilding>();
            foreach (var b in BuildMode.Instance.Buildings) if (b != null && !BuildingDatabase.Get(b.id).Furniture && Inside(b.origin, Vector2Int.one)) all.Add(b);
            int h = Limit;
            for (int i = 0; i < 60; i++)
            {
                Vector2 around = all.Count > 0 && i < 45 ? (Vector2)all[UnityEngine.Random.Range(0, all.Count)].transform.position : LifeManager.StoryPlaza;
                float a = UnityEngine.Random.value * Mathf.PI * 2f, d = UnityEngine.Random.Range(4f, 10f + Rank * 3f);
                var o = Vector2Int.FloorToInt(around + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d) - new Vector2Int(info.size.x / 2, 0);
                if (!Inside(o - Vector2Int.one, info.size + Vector2Int.one * 2)) continue;
                if (VillageZone.Core.Contains(o) && i < 30) continue; // le vieux centre est déjà plein : plutôt autour
                if (!BuildMode.Instance.CanBuildAt(info, o, 1)) continue;
                if (S.orders.Exists(x => Overlaps(x, o, info.size))) continue;
                spot = o;
                return true;
            }
            return false;
        }

        static bool Overlaps(TownOrder x, Vector2Int o, Vector2Int size)
        {
            var s = BuildingDatabase.Get((BuildingId)x.id).size;
            return o.x < x.x + s.x + 1 && x.x < o.x + size.x + 1 && o.y < x.y + s.y + 1 && x.y < o.y + size.y + 1;
        }

        /// <summary>Appelé par BuildMode quand on pose une construction : est-ce une demande ?</summary>
        public static void Built(BuildingInfo info, Vector2Int o)
        {
            if (S == null || Network.NetSession.IsClientOnly) return;
            foreach (var order in S.orders)
            {
                if (order.id != (int)info.id) continue;
                // Le milieu de l'emplacement demandé doit être sous la construction
                var size = info.size;
                Vector2 mid = new Vector2(order.x + size.x / 2f, order.y + size.y / 2f);
                if (mid.x < o.x || mid.x > o.x + size.x || mid.y < o.y || mid.y > o.y + size.y) continue;
                Done(order, new Vector2(o.x + size.x / 2f, o.y + size.y));
                return;
            }
        }

        static void Done(TownOrder order, Vector2 top)
        {
            int coins = Reward(order);
            S.orders.Remove(order);
            S.ordersDone++;
            P.Inv?.AddCoins(coins);
            Skills.AddXp(20);
            AudioManager.Play(Sfx.Spirit);
            Sparkles.Burst(top, Sparkles.Party, 40, 7f, 1.3f, 5f);
            Villagers.Villager who = null;
            if (Villagers.VillageManager.Instance != null)
                foreach (var v in Villagers.VillageManager.Instance.Residents) if (v != null && v.villagerName == order.who) who = v;
            who?.AddFriendship(20);
            P.Say(order.who, $"« {Name(order)}, exactement là où je l'imaginais ! Tu es le meilleur bâtisseur du pays ! » (+{coins} pièces{(who != null ? ", amitié" : "")}, demandes faites : {S.ordersDone})", 7f);
        }

        void SyncStakes()
        {
            foreach (var kv in new List<KeyValuePair<TownOrder, GameObject>>(stakes))
                if (!S.orders.Contains(kv.Key)) { if (kv.Value != null) Destroy(kv.Value); stakes.Remove(kv.Key); }
            foreach (var order in S.orders)
                if (!stakes.TryGetValue(order, out var go) || go == null) stakes[order] = MakeStake(order);
        }

        GameObject MakeStake(TownOrder order)
        {
            var info = BuildingDatabase.Get((BuildingId)order.id);
            var root = new GameObject("Demande : " + info.name);
            root.transform.SetParent(transform, false);
            root.transform.position = new Vector3(order.x, order.y, 0f);
            // Le contour de l'emplacement, au sol
            var plot = P.Game.CreateSprite("Emplacement", TownArt.Plot(info.size.x, info.size.y), new Vector2(order.x, order.y), root.transform);
            plot.sortingOrder = -50;
            // Le piquet, au milieu du bas, et l'image de ce qu'on demande au-dessus
            Vector2 foot = new Vector2(order.x + info.size.x / 2f, order.y + 0.1f);
            var stake = P.Game.CreateSprite("Piquet", TownArt.OrderStake(), foot, root.transform);
            var icon = P.Game.CreateSprite("Ce qui est demandé", BuildArt.Building(info.id), foot + new Vector2(0f, 1.8f), stake.transform);
            float scale = 0.9f / Mathf.Max(1f, Mathf.Max(info.size.x, icon.sprite != null ? icon.sprite.bounds.size.y : 1f));
            icon.transform.localScale = Vector3.one * scale;
            icon.color = new Color(1f, 1f, 1f, 0.85f);
            icon.gameObject.AddComponent<Bob>();
            P.Prop(stake.gameObject, p => $"Lire le piquet de {order.who} : {info.name}", p =>
            {
                P.Say(order.who, $"« {string.Format(Asks[Mathf.Abs(order.day + order.id) % Asks.Length], info.name.ToLower())} »\nConstruire → {info.name}, sur le contour doré. Récompense : {Reward(order)} pièces et de l'amitié. ({BuildingDatabase.CostText(info)})", 9f);
                return true;
            });
            return root;
        }

        /// <summary>Pour la carte : les demandes en cours.</summary>
        public static IEnumerable<(Vector2 at, string text)> Pins()
        {
            if (S == null) yield break;
            foreach (var o in S.orders)
            {
                var size = BuildingDatabase.Get((BuildingId)o.id).size;
                yield return (new Vector2(o.x + size.x / 2f, o.y + size.y / 2f), $"{o.who} : {Name(o)}");
            }
        }

        // ------------------------------------------------------------------ La Maison du conseil

        public static void OpenCouncil()
        {
            var e = new List<ShopUI.Entry>();
            e.Add(new ShopUI.Entry { icon = MapArt.Icon("zone"), label = () => $"<b>{RankName}</b>  (rang {Rank + 1}/{MaxRank + 1})\n<size=19>Limites : {Limit * 2} × {Limit * 2} cases  ·  habitants {Population}  ·  beauté {Beauty}  ·  demandes faites {S.ordersDone}</size>" });
            if (Rank < MaxRank)
            {
                var st = Steps[Rank + 1];
                string Line(bool ok, string text) => (ok ? "<color=#8fe08a>✔</color> " : "<color=#ff9a8a>✘</color> ") + text;
                e.Add(new ShopUI.Entry
                {
                    icon = MapArt.Icon("quete"),
                    label = () =>
                    {
                        var sb = new System.Text.StringBuilder($"<b>Devenir : {Names[Rank + 1]}</b>\n<size=19>");
                        sb.Append(Line(Population >= st.population, $"{st.population} habitants ({Population})")).Append("   ");
                        sb.Append(Line(Beauty >= st.beauty, $"beauté {st.beauty} ({Beauty})")).Append("   ");
                        sb.Append(Line(S.ordersDone >= st.orders, $"{st.orders} demandes faites ({S.ordersDone})")).Append('\n');
                        if (st.needs.HasValue) sb.Append(Line(Count(st.needs.Value) > 0, BuildingDatabase.Get(st.needs.Value).name)).Append("   ");
                        sb.Append(Line(P.Inv != null && P.Inv.CanAfford(st.cost) && P.Inv.Coins >= st.coins, $"travaux : {CostText(st.cost)} + {st.coins} pièces"));
                        sb.Append("</size>");
                        return sb.ToString();
                    },
                });
                e.Add(new ShopUI.Entry { icon = MapArt.Icon("lieu"), label = () => $"<b>Ce que ça apporte</b>\n<size=19>Limites : {Half[Rank + 1] * 2} × {Half[Rank + 1] * 2} cases. {st.gift}</size>" });
                e.Add(new ShopUI.Entry { label = () => $"<b>▶ Lancer les travaux : {Names[Rank + 1]}</b>", onClick = () => TryRankUp(st) });
            }
            else e.Add(new ShopUI.Entry { icon = MapArt.Icon("quete"), label = () => "<b>La capitale du pays !</b>\n<size=19>Le village ne peut pas grandir davantage. Les voyageurs viennent de loin pour voir le château.</size>" });
            e.Add(new ShopUI.Entry
            {
                icon = MapArt.Icon("habitant"),
                label = () => S.orders.Count == 0 ? "<b>Demandes des habitants</b>\n<size=19>Aucune pour l'instant. Accueille des villageois : ils planteront des piquets.</size>"
                    : "<b>Demandes des habitants</b>\n<size=19>" + string.Join("\n", S.orders.ConvertAll(o => $"• {o.who} : {Name(o)} ({Reward(o)} pièces)")) + "</size>",
            });
            ShopUI.Instance?.Open("Maison du conseil", e);
        }

        static string CostText(Cost[] cost) => string.Join(" + ", Array.ConvertAll(cost, c => $"{c.amount} {ItemDatabase.Name(c.item)}"));

        static void TryRankUp(Step st)
        {
            string no = Population < st.population ? $"Il faut {st.population} habitants."
                : Beauty < st.beauty ? $"Il faut une beauté de {st.beauty}."
                : S.ordersDone < st.orders ? $"Il faut avoir fait {st.orders} demandes d'habitants."
                : st.needs.HasValue && Count(st.needs.Value) == 0 ? $"Il faut d'abord construire : {BuildingDatabase.Get(st.needs.Value).name}."
                : P.Inv == null || !P.Inv.CanAfford(st.cost) ? "Il manque : " + P.Inv?.MissingText(st.cost)
                : P.Inv.Coins < st.coins ? $"Il manque des pièces ({st.coins})."
                : null;
            if (no != null) { P.Toast(no, 4f); return; }
            P.Inv.Pay(st.cost);
            P.Inv.SpendCoins(st.coins);
            S.townRank = Mathf.Min(MaxRank, S.townRank + 1);
            ShopUI.Instance?.Close();
            AudioManager.Play(Sfx.Spirit);
            Skills.AddXp(100 * S.townRank);
            if (P.Player != null) Sparkles.Burst((Vector2)P.Player.transform.position + new Vector2(0f, 1f), Sparkles.Party, 80, 9f, 1.6f, 5f);
            Villagers.VillageManager.Instance?.BefriendAll(10);
            P.Say("Le conseil", $"« Le village est maintenant {(S.townRank == 3 || S.townRank == 4 ? "une" : "un")} <b>{RankName}</b> ! Les bornes ont reculé : il y a de la place pour {Limit * 2} × {Limit * 2} cases. » {st.gift}", 9f);
        }
    }

    /// <summary>Monte et descend doucement (l'image au-dessus d'un piquet).</summary>
    public class Bob : MonoBehaviour
    {
        Vector3 start;
        void Start() => start = transform.localPosition;
        void Update() => transform.localPosition = start + new Vector3(0f, Mathf.Sin(Time.time * 2.2f) * 0.08f, 0f);
    }

    /// <summary>La Maison du conseil : on y fait monter le village de rang.</summary>
    public class CouncilHall : MonoBehaviour, IInteractable
    {
        public string Hint(PlayerInteractor p) => $"Maison du conseil : {Town.RankName}";
        public bool Interact(PlayerInteractor p) { Town.OpenCouncil(); return true; }
    }

    /// <summary>Le grand marché : des pièces chaque matin, selon le nombre d'habitants.</summary>
    public class GrandMarket : MonoBehaviour, IInteractable
    {
        void Start() { if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay += OnNewDay; }
        void OnDestroy() { if (DayNightCycle.Instance != null) DayNightCycle.Instance.NewDay -= OnNewDay; }
        void OnNewDay(int day)
        {
            if (!P.Started || Network.NetSession.IsClientOnly) return;
            int coins = 4 * Mathf.Max(1, Town.Population);
            P.Inv?.AddCoins(coins);
            P.Toast($"Le grand marché a rapporté {coins} pièces.", 3f);
        }
        public string Hint(PlayerInteractor p) => $"Grand marché : +{4 * Mathf.Max(1, Town.Population)} pièces chaque matin";
        public bool Interact(PlayerInteractor p) { P.Say("Grand marché", "Ça crie, ça marchande, ça goûte. Chaque matin, le marché rapporte 4 pièces par habitant.", 5f); return true; }
    }

    /// <summary>La tour de guet : elle voit loin et tire deux flèches.</summary>
    public class Watchtower : MonoBehaviour, IInteractable
    {
        const float Range = 11f;
        float next;

        void Update()
        {
            if (Time.time < next || Network.NetSession.IsClientOnly) return;
            next = Time.time + 1.2f;
            Vector2 top = (Vector2)transform.position + new Vector2(0f, 3.6f);
            var y = Defense.NearestYokai(transform.position, Range);
            if (y == null) return;
            Vector2 aim = (Vector2)y.transform.position + new Vector2(0f, 0.4f) - top;
            Projectile.Shoot(PlusArt.Arrow(), top, aim, 13f, Range + 3f, 2);
            AudioManager.Play(Sfx.Swing);
        }

        public string Hint(PlayerInteractor p) => "Tour de guet : elle protège le quartier et tire sur les yokai";
        public bool Interact(PlayerInteractor p) { P.Say("Tour de guet", "Un guetteur veille jour et nuit. Les yokai n'entrent pas autour de la tour, et ceux qui approchent prennent des flèches, à 11 cases.", 5f); return true; }
    }

    /// <summary>Le château : rien à faire, sinon l'admirer. Il double les impôts.</summary>
    public class Castle : MonoBehaviour, IInteractable
    {
        public string Hint(PlayerInteractor p) => "Château de la capitale";
        public bool Interact(PlayerInteractor p) { P.Say("Château", $"Le cœur de la capitale. Du haut du donjon, on voit tout le pays. Grâce à lui, les impôts du matin sont doublés.", 5f); return true; }
    }
}
