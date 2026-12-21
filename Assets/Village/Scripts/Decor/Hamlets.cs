using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Life;
using Village.Plus;
using Village.Realms;
using Village.UI;

namespace Village.Decor
{
    /// <summary>
    /// Les villages du grand monde, sur la grande route qui fait le tour (voir BiomeMap.Roads) :
    /// une place avec un puits, des maisons des deux côtés de la route, un champ, des poules et des habitants qui se promènent.
    /// Dans chaque village : le chef (une demande par jour), l'échoppe (produits du pays), l'auberge (repos), l'étal (à manger),
    /// et le panneau (les villages déjà découverts, avec une flèche pour y aller).
    /// Le style dépend du paysage : chalets dans la neige, tentes et pierre dans le sable, bambous dans la jungle, bois ailleurs.
    /// Les villages découverts sont gardés dans PlusState.hamletsFound (un bit chacun) : toujours ajouter les nouveaux à la fin.
    /// </summary>
    public class Hamlets : MonoBehaviour
    {
        static PlusState S => P.S;

        public static readonly string[] Names = { "Yukimura", "Kinokawa", "Numazato", "Hinoki", "Sunagawa", "Hibana", "Aozora" };
        public static readonly Vector2[] Centers =
        {
            new Vector2(0f, 232f), new Vector2(-164f, 164f), new Vector2(-218f, -79f), new Vector2(-164f, -164f),
            new Vector2(0f, -232f), new Vector2(150f, -180f), new Vector2(100f, 210f),
        };
        static readonly string[] Welcome =
        {
            "Des toits blancs, de la fumée qui monte droit, et des gens emmitouflés qui te font signe.",
            "Un village tranquille au bord de la forêt. On y sent le bois coupé et la soupe aux champignons.",
            "Des maisons sur la terre humide, des grenouilles partout, et des pêcheurs qui chantent faux.",
            "Les feuilles géantes font de l'ombre aux toits. Ici, tout pousse, même les rumeurs.",
            "Un village du sable : des tentes, des murs de pierre, et un puits que tout le monde garde.",
            "La cendre crisse sous les pieds. Les forgerons d'ici disent que le volcan est un voisin bruyant mais honnête.",
            "Le ciel paraît plus grand ici. Les gens parlent doucement, comme pour ne pas déranger les nuages.",
        };
        static readonly string[][] People =
        {
            new[] { "Fubuki", "Shiro", "Tōya", "Mizore" }, new[] { "Kinoko", "Daisuke", "Mori", "Hana" }, new[] { "Kaeru", "Ryōta", "Nami", "Shō" },
            new[] { "Midori", "Kōta", "Ran", "Sora" }, new[] { "Saku", "Jun", "Aya", "Gen" }, new[] { "Hōmura", "Tetsu", "Kaen", "Rin" }, new[] { "Kumo", "Hikari", "Fū", "Yui" },
        };
        static readonly string[] Chatter =
        {
            "« Un voyageur ! On n'en voit pas tous les jours. Enfin si, mais on fait semblant d'être surpris. »",
            "« Le chef a toujours besoin de quelque chose. Il dit que c'est pour le village. Moi je dis qu'il collectionne. »",
            "« L'auberge est la meilleure du pays. C'est aussi la seule. »",
            "« Il paraît qu'il y a d'autres villages sur la grande route. Je n'y suis jamais allé : j'ai peur des chèvres. »",
            "« Ma grand-mère disait : un village, c'est des gens qui ont décidé de s'aider. Et de se disputer pour les poules. »",
            "« Tu viens d'un village qui grandit ? Ça se voit, tu as l'air de quelqu'un qui porte des planches. »",
            "« Le soir, on allume les lanternes. Comme ça, les esprits savent qu'on est encore là. »",
            "« Si tu vois un animal que tu ne connais pas, note-le dans ton carnet. Moi j'ai noté ma voisine. »",
        };

        /// <summary>Près d'un village (rien ne pousse là, la terre y est sèche : voir BiomeMap.Cleared).</summary>
        public static bool Near(Vector2 p, float r)
        {
            foreach (var c in Centers) if (Vector2.Distance(p, c) < r) return true;
            return false;
        }

        public static bool Found(int i) => S != null && (S.hamletsFound & (1 << i)) != 0;

        // ------------------------------------------------------------------ Le plan d'un village

        /// <summary>Le long de la route (u) et en travers (v) : la grande route est un cercle, elle traverse chaque village.</summary>
        static Vector2 At(int i, float u, float v)
        {
            var c = Centers[i];
            var n = c.normalized;
            var t = new Vector2(-n.y, n.x);
            return c + t * u + n * v;
        }

        enum Style { Bois, Neige, Sable, Jungle }

        static Style StyleOf(Vector2 c)
        {
            switch (BiomeMap.PaysageAt(c))
            {
                case Paysage.Neiges: case Paysage.Glacier: case Paysage.Taiga: return Style.Neige;
                case Paysage.Desert: case Paysage.Canyon: case Paysage.Savane: case Paysage.Cendres: return Style.Sable;
                case Paysage.Jungle: case Paysage.Mangrove: case Paysage.Bambous: case Paysage.Marais: return Style.Jungle;
                default: return Style.Bois;
            }
        }

        readonly List<RealmNpc>[] walkers = new List<RealmNpc>[7];
        float next;

        void Start()
        {
            for (int i = 0; i < Centers.Length; i++) Build(i);
        }

        void Build(int i)
        {
            var root = new GameObject("Village : " + Names[i]).transform;
            root.SetParent(transform, false);
            var style = StyleOf(Centers[i]);
            var warm = new Color(1f, 0.78f, 0.45f);

            // Les maisons, des deux côtés de la route
            BuildingId[] homes = style == Style.Sable
                ? new[] { BuildingId.MaisonPierre, BuildingId.MaisonOrange, BuildingId.MaisonPierre, BuildingId.MaisonOrange }
                : style == Style.Neige ? new[] { BuildingId.MaisonBois, BuildingId.MaisonPierre, BuildingId.MaisonBois, BuildingId.MaisonPierre }
                : new[] { BuildingId.MaisonBois, BuildingId.MaisonRouge, BuildingId.MaisonOrange, BuildingId.MaisonBois };
            House(i, root, BuildingId.GrandeMaison, -11f, 8f, "Maison du chef", Chief);
            House(i, root, homes[0], -4f, 8f, "Maison", null, style);
            House(i, root, BuildingId.Auberge, 4.5f, 8f, "Auberge", Inn);
            House(i, root, homes[1], 11.5f, 8f, "Maison", null, style);
            House(i, root, homes[2], -10f, -6.5f, "Maison", null, style);
            House(i, root, BuildingId.Echoppe, -3f, -6.5f, "Échoppe", Shop);
            House(i, root, homes[3], 4.5f, -6.5f, "Maison", null, style);
            House(i, root, BuildingId.Etal, 10.5f, -6.5f, "Étal", Stall);

            // La place : le puits, des lanternes, des fleurs, le panneau
            var well = Thing("Puits du village", GameArt.Building(BuildingId.Puits), At(i, 0f, 2.6f), root, 1.6f);
            if (well != null) P.Prop(well, p => "Boire au puits", p => { p.GetComponent<PlayerHealth>()?.Heal(4); AudioManager.Play(Sfx.Water); P.Toast("L'eau est fraîche (+1 cœur).", 2.5f); return true; });
            foreach (var (u, v) in new[] { (-3f, 1.2f), (3f, 1.2f), (-3f, -2.2f), (3f, -2.2f) })
            {
                var lamp = Thing("Lanterne de pierre", VillageArt.StoneLantern(), At(i, u, v), root, 0.6f);
                if (lamp != null) Farming.NightLight.Create(lamp.transform, new Vector3(0f, 0.9f, 0f), warm, 3f, 0.9f);
            }
            for (int k = 0; k < 6; k++) Thing("Massif de fleurs", VillageArt.FlowerBed(k % 3), At(i, -7.5f + k * 3f, k % 2 == 0 ? 4.6f : -3.4f), root);
            var board = Thing("Panneau du village", PackArt.Load("Decor/Tableau"), At(i, -6.5f, 2.6f), root, 0.7f);
            if (board != null) P.Prop(board, p => "Lire le panneau du village", p => { Board(i); return true; });

            // Aux entrées : des bannières ; à côté : un champ, un épouvantail, du linge, des caisses
            foreach (float u in new[] { -15.5f, 15.5f }) foreach (float v in new[] { -2.2f, 2.2f }) Thing("Bannière", PackArt.Load("Decor/Banniere"), At(i, u, v), root);
            if (style != Style.Sable && style != Style.Neige)
                for (int a = 0; a < 3; a++) for (int b = 0; b < 2; b++) Thing("Champ", PackArt.Load("Decor/Parcelle"), At(i, -21f + a * 2f, 4f + b * 2f), root);
            Thing("Épouvantail", PackArt.Load("Decor/Epouvantail"), At(i, -17.5f, 5f), root, 0.5f);
            Thing("Linge", PackArt.Load("Decor/Linge"), At(i, 8f, 12.2f), root, 1.4f);
            Thing("Caisses", VillageArt.Crates(), At(i, 13.5f, -3.2f), root, 1.4f);
            Thing("Tonneau", PackArt.Load("Decor/Tonneau"), At(i, -13.5f, -3.2f), root, 0.7f);
            Thing("Bois empilé", VillageArt.WoodPile(), At(i, -14f, 11f), root, 1.4f);
            if (style == Style.Jungle) foreach (var (u, v) in new[] { (-16f, 9f), (16f, 9f), (-16f, -9f), (16f, -9f), (0f, 13f) }) Thing("Bambou", VillageArt.Bamboo((int)Mathf.Abs(u + v) % 4), At(i, u, v), root, 0.8f);

            // Les poules du village
            foreach (var (sheet, u, v) in new[] { ("PouleBlanche", 1.5f, -3.6f), ("PouleBrune", 7.5f, 3.6f), ("ChatRoux", -8f, 3.8f) })
            {
                var image = PackArt.Load("Animaux/" + sheet);
                if (image == null) continue;
                var go = new GameObject("Animal du village");
                go.transform.SetParent(root, false);
                var home = At(i, u, v);
                go.transform.position = home;
                var c = go.AddComponent<Critter>();
                c.Setup(image.texture, home, 2.2f, sheet.StartsWith("Poule") ? 0.9f : 1.4f);
                P.Prop(go, p => sheet.StartsWith("Poule") ? "Caresser la poule" : "Caresser le chat", p => { c.Pet(sheet.StartsWith("Poule") ? "Cot cot !" : "Mrrr…"); return true; }, 0.4f);
            }
        }

        static GameObject Thing(string name, Sprite s, Vector2 p, Transform root, float solid = 0f)
        {
            if (s == null) return null;
            var go = P.Game.CreateSprite(name, s, p, root).gameObject;
            if (solid > 0f) P.Solid(go, solid, 0.4f);
            return go;
        }

        void House(int i, Transform root, BuildingId id, float u, float v, string label, System.Action<int> use, Style style = Style.Bois)
        {
            var info = BuildingDatabase.Get(id);
            if (info == null) return;
            var at = At(i, u, v);
            Sprite look = style == Style.Neige && id == BuildingId.MaisonBois ? RealmArt.Cabin(false)
                : style == Style.Sable && id == BuildingId.MaisonOrange ? VolcanoArt.Tent() : null;
            var sr = P.Game.CreateSprite($"{label} de {Names[i]}", look ?? BuildingFactory.SpriteFor(info, 0), at, root);
            var go = sr.gameObject;
            P.Solid(go, info.size.x - 0.25f, Mathf.Max(0.5f, info.size.y - 0.4f));
            VillageDecor.AddShadow(go.transform, info.size.x, info.size.y >= 2 ? 0.2f : 0.1f);
            if (info.size.y >= 2)
            {
                var warm = new Color(1f, 0.78f, 0.45f);
                Farming.NightLight.Create(go.transform, new Vector3(-0.8f, 0.9f, 0f), warm, 1.8f, 0.8f);
                Farming.NightLight.Create(go.transform, new Vector3(0.8f, 0.9f, 0f), warm, 1.8f, 0.8f);
                if (look == null) go.AddComponent<ChimneySmoke>().from = new Vector2(info.size.x * 0.22f, sr.sprite != null ? sr.sprite.bounds.max.y - 0.7f : 2.5f);
            }
            if (use != null) P.Prop(go, p => Hint(label), p => { use(i); return true; });
            else P.Prop(go, p => "Frapper à la porte", p => { Knock(i, u); return true; });
        }

        static string Hint(string label)
        {
            switch (label)
            {
                case "Maison du chef": return "Parler au chef du village";
                case "Auberge": return "Entrer à l'auberge";
                case "Échoppe": return "Entrer dans l'échoppe";
                default: return "Regarder l'étal";
            }
        }

        static void Knock(int i, float u)
        {
            string who = People[i][Mathf.Abs((int)u) % People[i].Length];
            string[] answers =
            {
                $"{who} entrouvre la porte : « Oh, bonjour ! Le chef est dans la grande maison, si tu cherches du travail. »",
                $"Une voix : « Une minute ! » … puis {who} sort, te tend un gâteau de riz, et referme. Gentil.",
                $"{who} : « Tu as vu l'auberge ? On y dort comme un caillou. »",
                "Personne ne répond. Par la fenêtre, un chat te regarde avec beaucoup de jugement.",
            };
            P.Say("Maison de " + Names[i], answers[Mathf.Abs(P.Hash(who + LifeManager.Day)) % answers.Length], 5f);
        }

        // ------------------------------------------------------------------ Arriver, les habitants

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 0.8f;
            if (!P.Started || P.Player == null) return;
            bool outside = P.Outside;
            Vector2 me = P.Player.transform.position;
            for (int i = 0; i < Centers.Length; i++)
            {
                float d = Vector2.Distance(me, Centers[i]);
                if (outside && d < 16f && !Found(i) && !VillageGame.UIBlocking) Arrive(i);
                bool live = outside && d < 40f && PackArt.Has && LifeManager.Hour >= 6f && LifeManager.Hour < 21f; // la nuit, chacun rentre
                var list = walkers[i] ??= new List<RealmNpc>();
                if (live && list.Count == 0)
                    for (int k = 0; k < People[i].Length; k++) list.Add(Walker(i, k));
                else if (!live && list.Count > 0)
                {
                    foreach (var n in list) if (n != null) Destroy(n.gameObject);
                    list.Clear();
                }
            }
        }

        RealmNpc Walker(int i, int k)
        {
            string name = People[i][k];
            var start = At(i, -8f + k * 5f, k % 2 == 0 ? 1.5f : -1.5f);
            var n = RealmNpc.Create(name, SideQuests.Sheet(name), Color.white, start, transform, 0f);
            n.from = At(i, -12f + k * 3f, k % 2 == 0 ? 1f : -1f);
            n.to = At(i, 2f + k * 3f, k % 2 == 0 ? 0.5f : -0.5f);
            n.hint = () => $"Parler à {name}";
            n.talk = () =>
            {
                int h = Mathf.Abs(P.Hash(name + LifeManager.Day + k));
                P.Say($"{name}, de {Names[i]}", War.Stage >= 1 && h % 3 == 0 ? War.Rumor(h) : Chatter[h % Chatter.Length], 5f); // les rumeurs de la guerre arrivent jusqu'ici
            };
            return n;
        }

        static void Arrive(int i)
        {
            S.hamletsFound |= 1 << i;
            int n = 0;
            for (int k = 0; k < Centers.Length; k++) if (Found(k)) n++;
            Skills.AddXp(25);
            P.Inv.AddCoins(40);
            P.Say($"Bienvenue à {Names[i]} !", $"{Welcome[i]}\n<size=20>Village découvert ({n}/{Centers.Length}) : +40 pièces, +25 expérience. Il apparaît sur la carte.</size>", 6f);
            AudioManager.Play(Sfx.Pickup);
            if (n == Centers.Length) { P.Inv.AddCoins(500); P.Toast("Tu as trouvé tous les villages du monde ! +500 pièces", 5f); }
        }

        // ------------------------------------------------------------------ Le chef : une demande par jour

        static readonly (ItemId item, int n, int coins)[] Requests =
        {
            (ItemId.Bois, 20, 70), (ItemId.Pierre, 20, 70), (ItemId.Planche, 10, 90), (ItemId.Brique, 8, 110), (ItemId.Poisson, 5, 80),
            (ItemId.Radis, 6, 60), (ItemId.Minerai, 6, 110), (ItemId.Papier, 6, 90), (ItemId.Onigiri, 4, 90), (ItemId.Charbon, 6, 90),
        };

        static void NewDay()
        {
            if (S.hamletDay == LifeManager.Day) return;
            S.hamletDay = LifeManager.Day;
            S.hamletDone = 0;
        }

        static (ItemId item, int n, int coins) Request(int i) => Requests[Mathf.Abs(P.Hash($"chef_{i}_{LifeManager.Day}")) % Requests.Length];

        static void Chief(int i)
        {
            NewDay();
            var e = new List<ShopUI.Entry>();
            bool done = (S.hamletDone & (1 << i)) != 0;
            var (item, n, coins) = Request(i);
            e.Add(new ShopUI.Entry
            {
                icon = ItemDatabase.Icon(item),
                label = () => (S.hamletDone & (1 << i)) != 0
                    ? "<b>Merci pour aujourd'hui !</b>\n<size=19>Le chef aura une autre demande demain.</size>"
                    : $"<b>Apporter {n} {ItemDatabase.Name(item)}</b>  (tu en as {P.Inv.Count(item)})\n<size=19>Récompense : {coins} pièces et la reconnaissance du pays</size>",
                onClick = () =>
                {
                    NewDay();
                    if ((S.hamletDone & (1 << i)) != 0) return;
                    if (P.Inv.Count(item) < n) { P.Toast($"Il te manque {n - P.Inv.Count(item)} {ItemDatabase.Name(item)}.", 3f); return; }
                    P.Inv.Remove(item, n);
                    P.Inv.AddCoins(coins);
                    S.hamletDone |= 1 << i;
                    var b = BiomeMap.At(Centers[i]);
                    if (b != Biome.Village) Fame.Gain((int)b, 5);
                    AudioManager.Play(Sfx.Coin);
                    P.Toast($"Le chef de {Names[i]} te remercie : +{coins} pièces", 3.5f);
                },
            });
            e.Add(new ShopUI.Entry { icon = MapArt.Icon("lieu"), label = () => "<b>Les villages du monde</b>\n<size=19>Ceux que tu as trouvés, et une flèche pour y aller</size>", onClick = () => Board(i) });
            ShopUI.Instance?.Open($"Le chef de {Names[i]}" + (done ? "" : " a besoin d'aide"), e);
        }

        // ------------------------------------------------------------------ L'échoppe, l'étal, l'auberge

        static (ItemId item, int n, int price)[] Goods(int i)
        {
            var list = new List<(ItemId, int, int)> { (ItemId.Talisman, 1, 25), (ItemId.Planche, 5, 30), (ItemId.Papier, 3, 30) };
            switch (BiomeMap.At(Centers[i]))
            {
                case Biome.Cote: list.Add((ItemId.Perle, 1, 90)); list.Add((ItemId.Corail, 2, 60)); break;
                case Biome.Erables: list.Add((ItemId.GraineLune, 3, 45)); list.Add((ItemId.Cristal, 1, 120)); break;
                case Biome.Neiges: list.Add((ItemId.Fourrure, 2, 70)); list.Add((ItemId.GlaceEternelle, 1, 90)); break;
                case Biome.Champignons: list.Add((ItemId.GraineLune, 3, 45)); list.Add((ItemId.FleurDeLune, 1, 80)); break;
                case Biome.Marais: list.Add((ItemId.Minerai, 3, 60)); list.Add((ItemId.Poisson, 3, 30)); break;
                case Biome.Jungle: list.Add((ItemId.FleurDeLune, 1, 80)); list.Add((ItemId.Bois, 15, 40)); break;
                case Biome.Desert: list.Add((ItemId.MineraiOr, 2, 110)); list.Add((ItemId.Charbon, 4, 45)); break;
                case Biome.Cendres: list.Add((ItemId.Charbon, 4, 45)); list.Add((ItemId.PierreFeu, 1, 120)); break;
                default: list.Add((ItemId.Minerai, 3, 60)); break;
            }
            return list.ToArray();
        }

        static ShopUI.Entry Buy(ItemId item, int n, int price) => new ShopUI.Entry
        {
            icon = ItemDatabase.Icon(item),
            label = () => $"<b>{n} {ItemDatabase.Name(item)}</b> : {price} pièces\n<size=19>Tu en as {P.Inv.Count(item)}</size>",
            onClick = () =>
            {
                if (!P.Inv.SpendCoins(price)) { P.Toast($"Il faut {price} pièces.", 2.5f); return; }
                P.Give(item, n);
                AudioManager.Play(Sfx.Coin);
                P.Toast($"+{n} {ItemDatabase.Name(item)}", 2f);
            },
        };

        static void Shop(int i)
        {
            var e = new List<ShopUI.Entry>();
            foreach (var (item, n, price) in Goods(i)) e.Add(Buy(item, n, price));
            ShopUI.Instance?.Open($"Échoppe de {Names[i]}", e);
        }

        static void Stall(int i)
        {
            var e = new List<ShopUI.Entry> { Buy(ItemId.Onigiri, 2, 20), Buy(ItemId.Dango, 2, 24), Buy(ItemId.Soupe, 1, 18) };
            ShopUI.Instance?.Open($"Étal de {Names[i]} : à manger", e);
        }

        static void Inn(int i)
        {
            var e = new List<ShopUI.Entry>
            {
                new ShopUI.Entry
                {
                    icon = UIArt.Icon("lune"),
                    label = () => "<b>Se reposer : 20 pièces</b>\n<size=19>Tous tes cœurs, et deux minutes de protection</size>",
                    onClick = () =>
                    {
                        if (!P.Inv.SpendCoins(20)) { P.Toast("Il faut 20 pièces.", 2.5f); return; }
                        var hp = P.Player != null ? P.Player.GetComponent<PlayerHealth>() : null;
                        if (hp != null) { hp.Heal(hp.MaxQuarters); hp.Protect(120f); }
                        ShopUI.Instance?.Close();
                        P.Say($"Auberge de {Names[i]}", "Un futon moelleux, une tisane chaude, et un petit somme. Tu repars en pleine forme !", 5f);
                    },
                },
            };
            ShopUI.Instance?.Open($"Auberge de {Names[i]}", e);
        }

        // ------------------------------------------------------------------ Le panneau : les villages connus

        static void Board(int here)
        {
            var e = new List<ShopUI.Entry>();
            Vector2 me = P.Player != null ? (Vector2)P.Player.transform.position : Centers[here];
            for (int k = 0; k < Centers.Length; k++)
            {
                int i = k;
                bool known = Found(i);
                e.Add(new ShopUI.Entry
                {
                    icon = MapArt.Icon("lieu"),
                    label = () => known
                        ? $"<b>{Names[i]}</b>{(i == here ? "  <color=#ffd870>(tu es ici)</color>" : "")}\n<size=18>À {Mathf.RoundToInt(Vector2.Distance(me, Centers[i]))} pas, sur la grande route</size>"
                        : "<b>? ? ?</b>\n<size=18>Un village pas encore découvert, quelque part sur la grande route</size>",
                    onClick = () =>
                    {
                        if (!known || i == here) return;
                        ShopUI.Instance?.Close();
                        MapUI.Flag = Centers[i];
                        P.Toast($"Suis la flèche : {Names[i]}.", 3.5f);
                    },
                });
            }
            ShopUI.Instance?.Open("Les villages du monde", e);
        }
    }
}
