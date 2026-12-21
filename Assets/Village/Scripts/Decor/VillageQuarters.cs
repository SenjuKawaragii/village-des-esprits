using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Combat;
using Village.Farming;
using Village.Life;
using Village.Plus;
using Village.Realms;
using Village.UI;

namespace Village.Decor
{
    /// <summary>
    /// Les quartiers du village de départ : ce qui tient encore debout autour des ruines, et les familles restées malgré la tempête.
    /// - À l'ouest, la rue des artisans : six maisons, un puits, un potager, du linge, un moulin, des carpes de tissu.
    /// - Au sud, passé la grande porte, le marché : quatre étals, une échoppe, des lampions, des bannières.
    /// - Au nord-est, les rizières : deux champs, une ferme, un épouvantail, des poules.
    /// Des habitants s'y promènent le jour, on frappe aux portes, les fenêtres s'allument le soir et les cheminées fument.
    /// Tout cela s'efface tout seul là où le joueur construit (comme le décor de VillageDecor). Rien n'est sauvegardé.
    /// </summary>
    public class VillageQuarters : MonoBehaviour
    {
        class Piece { public GameObject go; public RectInt cells; }

        /// <summary>Les ruelles des quartiers (en cases), dans le prolongement des chemins du village.</summary>
        public static readonly RectInt[] Lanes =
        {
            new RectInt(-37, -3, 26, 2),  // la rue des artisans, à l'ouest
            new RectInt(-1, -28, 2, 14),  // la rue du marché, au sud de la porte
            new RectInt(13, 11, 21, 2),   // le chemin des rizières, au nord-est
        };

        static readonly Color Warm = new Color(1f, 0.78f, 0.45f), Paper = new Color(1f, 0.62f, 0.36f);

        readonly List<Piece> pieces = new List<Piece>();
        readonly List<(Vector2 at, float radius)> clear = new List<(Vector2, float)>();
        readonly List<RealmNpc> walkers = new List<RealmNpc>();
        Transform root;
        float next;

        // ------------------------------------------------------------------ Les habitants

        static readonly (string name, string job)[] People =
        {
            ("Sora", "la potière"), ("Kenji", "le charpentier"), ("Obaa Fumi", "la doyenne"), ("Riku", "le petit"),
            ("Natsu", "la teinturière"), ("Goro", "le tonnelier"), ("Emi", "la marchande de fruits"), ("Taro", "le vendeur de graines"),
            ("Hiro", "le cuisinier"), ("Yae", "la marchande de tissus"), ("Ume", "la fermière"), ("Jirō", "le fermier"),
        };

        static readonly string[] Chatter =
        {
            "« La tempête a tout cassé au centre. Nous, on a eu de la chance… enfin, sauf le toit de Goro. »",
            "« Si tu répares le village, je te fais un bol. Un vrai, pas un bol qui fuit. »",
            "« Le marché revit un peu chaque jour. Les gens reviennent, tu sais. Grâce à toi. »",
            "« Le soir, on allume les lanternes. Comme ça, les esprits savent qu'on est encore là. »",
            "« Les rizières, c'est du travail. Mais le riz nouveau, c'est la meilleure chose au monde. »",
            "« Tu as vu le renard près du sanctuaire ? Ma grand-mère dit qu'il porte bonheur. Mon chat n'est pas d'accord. »",
            "« Construis où tu veux ! Le village, c'est à nous tous. Évite juste mes navets. »",
            "« Le moulin tourne depuis cent ans. Il grince depuis quatre-vingt-dix-neuf. »",
            "« Une boutique de plus, et on aura une vraie rue commerçante. Je le sens ! »",
            "« Mon fils veut partir à la capitale. Je lui dis : construis-la ici, la capitale. »",
        };

        static readonly string[] Knocks =
        {
            "{0} ouvre la porte : « Oh, bonjour ! Entre pas, c'est le bazar. Mais merci de passer ! »",
            "{0} : « Une minute ! » … puis te tend un gâteau de riz encore chaud. Gentil.",
            "Personne ne répond. Par la fenêtre, un chat te regarde avec beaucoup de jugement.",
            "{0} : « Si tu vas au marché, dis à Emi que ses pêches sont trop chères. Non, ne lui dis pas. »",
            "{0} : « Tu répares les maisons du centre ? Quand tu auras fini, la mienne a un volet qui pleure. »",
        };

        // ------------------------------------------------------------------ Construire les quartiers

        void Start()
        {
            root = new GameObject("Quartiers du village").transform;
            root.SetParent(transform, false);
            foreach (var lane in Lanes) Lane(lane);
            Artisans();
            Market();
            Paddies();
            ClearAll();
        }

        /// <summary>Retire d'un coup les arbres, rochers et buissons qui poussaient là où sont les quartiers.</summary>
        void ClearAll()
        {
            bool Hit(Vector2 p) { foreach (var (at, radius) in clear) if ((p - at).sqrMagnitude < radius * radius) return true; return false; }
            foreach (var h in Harvestable.All.ToArray())
                if (h != null && Hit(h.transform.position)) Destroy(h.gameObject);
            foreach (var sr in FindObjectsByType<SpriteRenderer>())
                if (sr != null && (sr.name == "Buisson" || sr.name == "Grand arbre") && Hit(sr.transform.position)) sr.gameObject.SetActive(false);
        }

        /// <summary>La rue des artisans : à l'ouest, dans le prolongement du chemin est-ouest.</summary>
        void Artisans()
        {
            House(BuildingId.MaisonBois, -19f, 0f, 0);
            House(BuildingId.MaisonRouge, -25.5f, 0f, 1);
            House(BuildingId.GrandeMaison, -32.5f, 0f, 2);
            House(BuildingId.Maison, -20f, -8.6f, 3);
            House(BuildingId.MaisonPierre, -26.5f, -8.6f, 4);
            House(BuildingId.MaisonOrange, -33f, -8.6f, 5);

            Thing("Puits du quartier", GameArt.Building(BuildingId.Puits), -22.3f, 0.3f, 1, 1, 0.8f);
            Thing("Linge", GameArt.Building(BuildingId.Linge), -28.8f, 0.4f, 2, 1, 1.4f);
            Thing("Carpes de tissu", GameArt.Building(BuildingId.Koinobori), -22.5f, 4.4f, 1, 1, 0.4f);
            Thing("Moulin", GameArt.Building(BuildingId.Moulin), -38.8f, 0.8f, 2, 2, 1.6f);
            Thing("Arbre taillé", GameArt.Building(BuildingId.Niwaki), -37.2f, -6.2f, 2, 1, 1f);
            Thing("Tonneau", GameArt.Building(BuildingId.Tonneau), -17.2f, -5.6f, 1, 1, 0.6f);
            Thing("Caisses", VillageArt.Crates(), -23.3f, -8.4f, 2, 1, 1.4f);
            Thing("Bois empilé", VillageArt.WoodPile(), -29.8f, -8.4f, 2, 1, 1.4f);
            Thing("Charrette", GameArt.Building(BuildingId.Charrette), -36.2f, -9.4f, 2, 1, 1.4f);
            for (int i = 0; i < 4; i++) Thing("Massif de fleurs", VillageArt.FlowerBed(i % 3), -18.6f - i * 6.5f, -4.4f, 2, 1, 0f);
            foreach (float x in new[] { -15.6f, -22.4f, -29.2f, -35.8f }) Lamp(x, -0.4f);

            // le potager derrière les maisons, avec son épouvantail
            for (int x = 0; x < 5; x++) for (int y = 0; y < 2; y++) Thing("Potager", GameArt.Building(BuildingId.Parcelle), -27.5f + x, 5f + y, 1, 1, 0f, -80);
            Thing("Épouvantail", GameArt.Building(BuildingId.Epouvantail), -21.4f, 5.4f, 1, 1, 0.4f);
            for (int i = 0; i < 4; i++) Thing("Hortensias", GameArt.Building(BuildingId.Hortensia), -29.6f + i * 1.1f, 4.6f, 1, 1, 0f);

            Animal("ChatRoux", new Vector2(-24f, -4.2f), "Caresser le chat", "Mrrr…");
        }

        /// <summary>Le marché, juste au sud de la grande porte.</summary>
        void Market()
        {
            Stall(-3.6f, -18.8f, "Étal des fruits", 6, Fruits);
            Stall(3.6f, -18.8f, "Étal des graines", 7, Seeds);
            Stall(-3.6f, -23f, "Étal des tissus", 9, null);
            Stall(3.6f, -23f, "Étal du poisson", 8, Fish);
            House(BuildingId.Echoppe, -8f, -26.6f, 8);

            foreach (float x in new[] { -1.8f, 1.8f }) Thing("Bannière", GameArt.Building(BuildingId.Banniere), x, -27.6f, 1, 1, 0.3f);
            foreach (var (x, y) in new[] { (-1.9f, -16.6f), (1.9f, -16.6f), (-1.9f, -21f), (1.9f, -21f), (-1.9f, -25.2f), (1.9f, -25.2f) })
            {
                var p = Thing("Lampion", GameArt.Building(BuildingId.LanternePapier), x, y, 1, 1, 0.3f);
                if (p != null) NightLight.Create(p.transform, new Vector3(0f, 1f, 0f), Paper, 2.6f, 0.95f);
            }
            Thing("Banc et ombrelle", VillageArt.TeaBench(), 8.2f, -21.6f, 3, 1, 2.2f);
            Thing("Tonneau", GameArt.Building(BuildingId.Tonneau), -6.6f, -19.4f, 1, 1, 0.6f);
            Thing("Caisses", VillageArt.Crates(), 6.8f, -17.6f, 2, 1, 1.4f);
            Thing("Charrette fleurie", PackArt.Load("Decor/CharretteFleurs"), 7.6f, -25.4f, 2, 1, 1.2f);
            Thing("Arbre taillé", GameArt.Building(BuildingId.Niwaki), -8.4f, -17.4f, 2, 1, 1f);
        }

        /// <summary>Les rizières du nord-est, au bout du chemin.</summary>
        void Paddies()
        {
            for (int x = 0; x < 8; x++) for (int y = 0; y < 4; y++) Thing("Rizière", GameArt.Building(BuildingId.Parcelle), 14.5f + x, 14.5f + y, 1, 1, 0f, -80);
            for (int x = 0; x < 6; x++) for (int y = 0; y < 4; y++) Thing("Rizière", GameArt.Building(BuildingId.Parcelle), 25.5f + x, 14.5f + y, 1, 1, 0f, -80);
            House(BuildingId.MaisonBois, 19f, 19.6f, 10);
            House(BuildingId.MaisonPierre, 29f, 19.6f, 11);
            Thing("Épouvantail", GameArt.Building(BuildingId.Epouvantail), 23.4f, 16.6f, 1, 1, 0.4f);
            Thing("Moulin", GameArt.Building(BuildingId.Moulin), 34.6f, 15.2f, 2, 2, 1.6f);
            Thing("Bois empilé", VillageArt.WoodPile(), 23.8f, 20.2f, 2, 1, 1.4f);
            foreach (float x in new[] { 15.2f, 24f, 32.6f }) Lamp(x, 10.2f);
            Animal("PouleBlanche", new Vector2(22f, 12.2f), "Caresser la poule", "Cot cot !");
            Animal("PouleBrune", new Vector2(27f, 12.4f), "Caresser la poule", "Cot cot !");
        }

        // ------------------------------------------------------------------ Les morceaux

        /// <summary>Une chose posée : elle s'efface si le joueur construit dessus.</summary>
        GameObject Thing(string name, Sprite sprite, float x, float y, int w, int h, float solid, int order = 0)
        {
            if (sprite == null) return null;
            var at = new Vector2(x, y);
            clear.Add((at + new Vector2(0f, h * 0.4f), Mathf.Max(1.2f, w * 0.8f)));
            var go = P.Game.CreateSprite(name, sprite, at, root, order).gameObject;
            if (solid > 0f) P.Solid(go, solid, 0.4f);
            pieces.Add(new Piece { go = go, cells = new RectInt(Mathf.FloorToInt(x - w / 2f + 0.01f), Mathf.FloorToInt(y), w, h) });
            return go;
        }

        void Lamp(float x, float y)
        {
            var p = Thing("Lanterne de pierre", VillageArt.StoneLantern(), x, y, 1, 1, 0.6f);
            if (p != null) NightLight.Create(p.transform, new Vector3(0f, 1.15f, 0f), Warm, 3.2f, 0.95f);
        }

        void House(BuildingId id, float x, float y, int who)
        {
            var info = BuildingDatabase.Get(id);
            if (info == null) return;
            var (name, job) = People[who];
            clear.Add((new Vector2(x, y + 1f), 3.2f));
            var go = Thing($"Maison de {name}", BuildingFactory.SpriteFor(info, 0), x, y, info.size.x, info.size.y, 0f);
            if (go == null) return;
            var sr = go.GetComponent<SpriteRenderer>();
            P.Solid(go, info.size.x - 0.25f, Mathf.Max(0.5f, info.size.y - 0.4f));
            VillageDecor.AddShadow(go.transform, info.size.x, 0.2f);
            NightLight.Create(go.transform, new Vector3(-0.8f, 0.9f, 0f), Warm, 1.8f, 0.8f);
            NightLight.Create(go.transform, new Vector3(0.8f, 0.9f, 0f), Warm, 1.8f, 0.8f);
            go.AddComponent<ChimneySmoke>().from = new Vector2(info.size.x * 0.22f, sr.sprite != null ? sr.sprite.bounds.max.y - 0.7f : 2.5f);
            P.Prop(go, p => $"Frapper chez {name} ({job})", p =>
            {
                string line = Knocks[Mathf.Abs(P.Hash(name + LifeManager.Day)) % Knocks.Length];
                P.Say($"Maison de {name}", string.Format(line, name), 5f);
                return true;
            });
        }

        void Stall(float x, float y, string label, int who, System.Action open)
        {
            var go = Thing(label, GameArt.Building(BuildingId.Etal), x, y, 3, 1, 0f);
            if (go == null) return;
            P.Solid(go, 2.6f, 0.6f);
            var (name, job) = People[who];
            P.Prop(go, p => open != null ? $"{label} : acheter" : $"{label} : regarder", p =>
            {
                if (open != null) open();
                else P.Say($"{name}, {job}", "« Rien à vendre aujourd'hui : tout part en coussins pour l'auberge. Reviens quand le village sera plus grand ! »", 5f);
                return true;
            });
        }

        void Animal(string sheet, Vector2 home, string hint, string sound)
        {
            var image = PackArt.Load("Animaux/" + sheet);
            if (image == null) return;
            var go = new GameObject("Animal du quartier");
            go.transform.SetParent(root, false);
            go.transform.position = home;
            var c = go.AddComponent<Critter>();
            c.Setup(image.texture, home, 2.4f, sheet.StartsWith("Poule") ? 0.9f : 1.4f);
            P.Prop(go, p => hint, p => { c.Pet(sound); return true; }, 0.4f);
        }

        // ------------------------------------------------------------------ Les étals (petits achats)

        static ShopUI.Entry Buy(ItemId item, int n, int price) => new ShopUI.Entry
        {
            icon = ItemDatabase.Icon(item),
            label = () => $"<b>{ItemDatabase.Name(item)}</b> x{n}   <size=19><color={(P.Inv != null && P.Inv.Coins >= price ? "#a8e89a" : "#ffb09a")}>{price} pièces</color></size>",
            onClick = () =>
            {
                if (P.Inv == null || !P.Inv.SpendCoins(price)) { P.Toast($"Il faut {price} pièces."); return; }
                P.Give(item, n);
                AudioManager.Play(Sfx.Coin);
            },
        };

        static void Fruits() => ShopUI.Instance?.Open("Étal des fruits d'Emi", new List<ShopUI.Entry> { Buy(ItemId.Radis, 2, 8), Buy(ItemId.Onigiri, 1, 12) });
        static void Seeds() => ShopUI.Instance?.Open("Étal des graines de Taro", new List<ShopUI.Entry> { Buy(ItemId.GraineRadis, 4, 10), Buy(ItemId.GraineLune, 1, 15) });
        static void Fish() => ShopUI.Instance?.Open("Étal du poisson", new List<ShopUI.Entry> { Buy(ItemId.Poisson, 1, 14), Buy(ItemId.Sushi, 1, 30) });

        // ------------------------------------------------------------------ Les ruelles

        void Lane(RectInt r)
        {
            var sprite = LaneArt(r);
            var sr = P.Game.CreateSprite("Ruelle du quartier", sprite, new Vector3(r.x - 1f, r.y - 1f, 0f), root, -91);
            sr.spriteSortPoint = SpriteSortPoint.Center;
            pieces.Add(new Piece { go = sr.gameObject, cells = new RectInt(0, 999, 0, 0) }); // au sol : ne gêne rien
        }

        static readonly Dictionary<RectInt, Sprite> lanes = new Dictionary<RectInt, Sprite>();

        /// <summary>Une ruelle de terre aux bords irréguliers, quelques cailloux (même teinte que les chemins du village).</summary>
        static Sprite LaneArt(RectInt r)
        {
            if (lanes.TryGetValue(r, out var s) && s != null) return s;
            int w = (r.width + 2) * 16, h = (r.height + 2) * 16;
            var c = new PixelCanvas(w, h);
            Color32 sand = PixelCanvas.Hex("cfa876"), sandL = PixelCanvas.Hex("e0bd8c"), sandD = PixelCanvas.Hex("b98f60"), rim = PixelCanvas.Hex("8d6a44");
            Color32 pebble = PixelCanvas.Hex("a9a3a6"), pebbleL = PixelCanvas.Hex("d3cdcc");
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(16f - x, x - (w - 17f), 0f), dy = Mathf.Max(16f - y, y - (h - 17f), 0f);
                    float d = Mathf.Max(dx, dy) - 4f + Wobble(x + r.x * 16, y + r.y * 16) * 6f;
                    if (d > 2f) continue;
                    int k = Hash(x / 3 + r.x * 7, y / 3 + r.y * 7) % 100;
                    c.Set(x, y, d > 0f ? rim : k < 8 ? sandL : k < 16 ? sandD : sand);
                }
            for (int i = 0; i < w * h / 300; i++)
            {
                int x = 18 + Hash(i, r.x) % Mathf.Max(1, w - 36), y = 18 + Hash(r.y, i) % Mathf.Max(1, h - 36);
                c.Set(x, y, pebble); c.Set(x + 1, y, pebble); c.Set(x, y + 1, pebbleL);
            }
            return lanes[r] = c.ToSprite("Ruelle", Vector2.zero);
        }

        static float Wobble(int x, int y) => (Mathf.Sin(x * 0.21f) * Mathf.Cos(y * 0.17f) + Mathf.Sin((x + y) * 0.09f)) * 0.5f;

        static int Hash(int x, int y)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return (h ^ (h >> 16)) & 0x7fffffff;
            }
        }

        // ------------------------------------------------------------------ Chaque seconde

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 1f;

            // ce qui gêne une construction du joueur s'efface (et revient s'il démolit)
            var bm = BuildMode.Instance;
            if (bm != null)
                foreach (var p in pieces)
                {
                    if (p.go == null || p.cells.y >= 999) continue;
                    bool on = Free(bm, p.cells);
                    if (p.go.activeSelf != on) p.go.SetActive(on);
                }

            // les habitants sortent le jour, quand on est au village
            bool live = P.Started && P.Player != null && P.Outside && PackArt.Has && LifeManager.Hour >= 6f && LifeManager.Hour < 21f
                && ((Vector2)P.Player.transform.position).magnitude < 70f;
            if (live && walkers.Count == 0) for (int k = 0; k < Walks.Length; k++) walkers.Add(Walker(k));
            else if (!live && walkers.Count > 0)
            {
                foreach (var n in walkers) if (n != null) Destroy(n.gameObject);
                walkers.Clear();
            }
        }

        static bool Free(BuildMode bm, RectInt r)
        {
            for (int x = r.xMin; x < r.xMax; x++)
                for (int y = r.yMin; y < r.yMax; y++)
                    if (!bm.IsFree(BuildingId.Cloture, new Vector2Int(x, y))) return false;
            return true;
        }

        // qui marche, et entre quels points
        static readonly (int who, Vector2 from, Vector2 to)[] Walks =
        {
            (0, new Vector2(-34f, -2f), new Vector2(-16f, -2f)),
            (1, new Vector2(-18f, -1.6f), new Vector2(-30f, -2.4f)),
            (2, new Vector2(-23f, -1.8f), new Vector2(-27f, -2.2f)),
            (3, new Vector2(-14f, -2.2f), new Vector2(-36f, -1.8f)),
            (4, new Vector2(-30f, -1.7f), new Vector2(-20f, -2.3f)),
            (5, new Vector2(-26f, -2f), new Vector2(-33f, -2f)),
            (6, new Vector2(-2.2f, -19.6f), new Vector2(-2.2f, -19.6f)),
            (7, new Vector2(2.2f, -19.6f), new Vector2(2.2f, -19.6f)),
            (8, new Vector2(0f, -16f), new Vector2(0f, -26.6f)),
            (9, new Vector2(-2.2f, -23.8f), new Vector2(-2.2f, -23.8f)),
            (10, new Vector2(15f, 12f), new Vector2(32f, 12f)),
            (11, new Vector2(30f, 12f), new Vector2(18f, 12f)),
        };

        RealmNpc Walker(int k)
        {
            var (who, from, to) = Walks[k];
            var (name, job) = People[who];
            var n = RealmNpc.Create(name, SideQuests.Sheet(name), Color.white, from, root, 0f);
            n.from = from;
            n.to = to;
            n.hint = () => $"Parler à {name} ({job})";
            n.talk = () => P.Say($"{name}, {job}", Chatter[Mathf.Abs(P.Hash(name + LifeManager.Day + k)) % Chatter.Length], 5f);
            return n;
        }
    }
}
