using System;
using System.Collections.Generic;
using UnityEngine;
using Village.Decor;

namespace Village.Building
{
    /// <summary>
    /// Les dessins des constructions récentes (faits par le jeu) :
    /// - Tile : ce qui se raccorde tout seul à ses voisins (chemins, dalles, clôtures, murets, haies, ruisseaux) ;
    /// - Building : tout le reste, parfois en plusieurs couleurs.
    /// </summary>
    public static class BuildArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Vector2 Bottom = new Vector2(0.5f, 0f), Center = new Vector2(0.5f, 0.5f);
        static readonly Color32 Ink = H("241a26"), Clear = new Color32(0, 0, 0, 0);
        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }

        // ====================================================================== Ce qui se raccorde

        /// <summary>La famille de raccord : deux voisins de la même famille se rejoignent (0 = ne se raccorde pas).</summary>
        public static int Group(BuildingId id)
        {
            switch (id)
            {
                case BuildingId.Chemin: return 1;
                case BuildingId.Dalles: return 2;
                case BuildingId.Cloture: case BuildingId.Portail: return 3;
                case BuildingId.Muret: return 4;
                case BuildingId.Muraille: return 7;
                case BuildingId.Haie: return 5;
                case BuildingId.Ruisseau: case BuildingId.Passerelle: return 6;
                default: return 0;
            }
        }

        public const int N = 1, E = 2, S = 4, W = 8, NE = 16, SE = 32, SW = 64, NW = 128;

        /// <summary>Le pixel est-il dans la forme ? (bords arrondis là où il n'y a pas de voisin)</summary>
        static bool Foot(int x, int y, int mask, float margin, float radius)
        {
            bool n = (mask & N) != 0, e = (mask & E) != 0, s = (mask & S) != 0, w = (mask & W) != 0;
            float px = x + 0.5f, py = y + 0.5f;
            float l = w ? px + 99f : px - margin, r = e ? 115f - px : 16f - margin - px, b = s ? py + 99f : py - margin, t = n ? 115f - py : 16f - margin - py;
            if (l < 0f || r < 0f || b < 0f || t < 0f) return false;
            float cx = Mathf.Min(l, r), cy = Mathf.Min(b, t);
            if (cx < radius && cy < radius)
            {
                float dx = radius - cx, dy = radius - cy;
                if (dx * dx + dy * dy > radius * radius) return false;
            }
            // Coin rentrant : les deux côtés sont reliés mais pas la diagonale
            float m = margin;
            if (n && e && (mask & NE) == 0 && 16f - px < m && 16f - py < m) return false;
            if (s && e && (mask & SE) == 0 && 16f - px < m && py < m) return false;
            if (s && w && (mask & SW) == 0 && px < m && py < m) return false;
            if (n && w && (mask & NW) == 0 && px < m && 16f - py < m) return false;
            return true;
        }

        /// <summary>L'image d'une case qui se raccorde à ses voisins.</summary>
        public static Sprite Tile(BuildingId id, int mask, int colour)
        {
            // La diagonale ne compte que si les deux côtés sont là : moins d'images différentes
            if ((mask & N) == 0 || (mask & E) == 0) mask &= ~NE;
            if ((mask & S) == 0 || (mask & E) == 0) mask &= ~SE;
            if ((mask & S) == 0 || (mask & W) == 0) mask &= ~SW;
            if ((mask & N) == 0 || (mask & W) == 0) mask &= ~NW;
            return Cached($"t_{id}_{mask}_{colour}", () =>
            {
                switch (id)
                {
                    case BuildingId.Chemin: return Ground(GameArt.DirtPixels(), mask, H("8a6238"), "Chemin");
                    case BuildingId.Dalles: return Ground(GameArt.CobblePixels(3), mask, H("4c4752"), "Dalles");
                    case BuildingId.Cloture: return Fence(mask);
                    case BuildingId.Muret: return Solid(mask, 4f, 2f, 6, colour == 1 ? new[] { "a8825a", "c9a474", "e6c998" } : new[] { "6b6676", "8f8a9a", "b9b4c2" }, true, "Muret");
                    case BuildingId.Muraille: return Solid(mask, 1f, 1f, 13, new[] { "4a4656", "77728a", "a8a2b6" }, true, "Muraille");
                    case BuildingId.Haie: return Solid(mask, 3f, 3f, 8, new[] { "2f5c34", "437a3e", "66a04e" }, false, "Haie", colour == 1 ? "f4a0c0" : colour == 2 ? "fff4dc" : null);
                    case BuildingId.Ruisseau: return Stream(mask, false);
                    case BuildingId.Passerelle: return Stream(mask, true);
                    default: return Gate(colour);
                }
            });
        }

        static Sprite Ground(Color[] px, int mask, Color32 edge, string name)
        {
            var c = new PixelCanvas(16, 16);
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    if (!Foot(x, y, mask, 1f, 5f)) continue;
                    bool border = !Foot(x - 1, y, mask, 1f, 5f) || !Foot(x + 1, y, mask, 1f, 5f) || !Foot(x, y - 1, mask, 1f, 5f) || !Foot(x, y + 1, mask, 1f, 5f);
                    c.Set(x, y, border ? (Color32)Color.Lerp(px[y * 16 + x], edge, 0.75f) : (Color32)px[y * 16 + x]);
                }
            return c.ToSprite(name, Bottom);
        }

        static Sprite Fence(int mask)
        {
            var c = new PixelCanvas(16, 26);
            Color32 d = H("7a4c2c"), m = H("a9713f"), l = H("d09a5e");
            if ((mask & N) != 0) c.Rect(6, 5, 4, 17, Ink).Rect(7, 5, 2, 17, m).Rect(7, 5, 1, 17, l).Rect(7, 13, 2, 1, d).Rect(7, 18, 2, 1, d);
            foreach (int y in new[] { 4, 9 })
            {
                if ((mask & W) != 0) c.Rect(0, y - 1, 8, 4, Ink).Rect(0, y, 8, 2, m).Rect(0, y + 1, 8, 1, l);
                if ((mask & E) != 0) c.Rect(8, y - 1, 8, 4, Ink).Rect(8, y, 8, 2, m).Rect(8, y + 1, 8, 1, l);
            }
            c.Rect(5, 0, 6, 15, Ink).Rect(6, 1, 4, 13, m).Rect(6, 1, 1, 13, l).Rect(9, 1, 1, 13, d).Rect(6, 13, 4, 1, l);
            return c.ToSprite("Clôture", Bottom);
        }

        /// <summary>Un bloc avec un dessus clair et une face sombre (muret, haie).</summary>
        static Sprite Solid(int mask, float margin, float radius, int high, string[] col, bool stone, string name, string flower = null)
        {
            var c = new PixelCanvas(16, 16 + high);
            Color32 d = H(col[0]), m = H(col[1]), l = H(col[2]);
            var rnd = new System.Random(mask * 7 + high);
            bool In(int x, int y) => Foot(x, y, mask, margin, radius);
            for (int y = 15; y >= 0; y--)
                for (int x = 0; x < 16; x++)
                {
                    if (!In(x, y) || In(x, y - 1)) continue;
                    for (int k = 0; k < high; k++) // la face de devant
                        c.Set(x, y + k, k == 0 ? Ink : !In(x - 1, y) || !In(x + 1, y) ? Ink : stone ? ((x + (k / 3) * 4) % 8 == 0 || k % 3 == 0 ? d : m) : rnd.Next(3) == 0 ? m : d);
                }
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    if (!In(x, y)) continue;
                    bool edge = !In(x - 1, y) || !In(x + 1, y) || !In(x, y + 1);
                    c.Set(x, y + high, edge ? Ink : !In(x, y - 1) ? l : stone ? ((x + y * 3) % 11 == 0 ? m : l) : rnd.Next(5) < 2 ? l : m);
                }
            if (flower != null)
                for (int i = 0; i < 5; i++) { int x = 4 + rnd.Next(8), y = high - 4 + rnd.Next(14); if (c.Get(x, y).a > 0 && !PixelCanvas.Same(c.Get(x, y), Ink)) c.Rect(x, y, 2, 2, H(flower)); }
            return c.ToSprite(name, Bottom);
        }

        static Sprite Stream(int mask, bool bridge)
        {
            var c = new PixelCanvas(16, bridge ? 20 : 16);
            var rnd = new System.Random(mask + 5);
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    if (!Foot(x, y, mask, 1f, 5f)) continue;
                    bool bank = !Foot(x, y, mask, 2f, 5f) , wet = !Foot(x, y, mask, 3f, 5f);
                    c.Set(x, y, bank ? H("8a7a5a") : wet ? H("2f6f9a") : H("4a9ac6"));
                }
            for (int i = 0; i < 4; i++) { int x = 3 + rnd.Next(8), y = 3 + rnd.Next(10); if (PixelCanvas.Same(c.Get(x, y), H("4a9ac6")) && PixelCanvas.Same(c.Get(x + 2, y), H("4a9ac6"))) c.Rect(x, y, 3, 1, H("a8dcf0")); }
            if (bridge)
            {
                // Le pont traverse l'eau : si l'eau va d'est en ouest, on passe du nord au sud
                bool vertical = (mask & (E | W)) != 0;
                Color32 m = H("b07a48"), l = H("d6a268"), r = H("c8403a"), rl = H("ee6f5c");
                if (vertical)
                {
                    for (int y = 0; y < 16; y += 4) c.Rect(2, y, 12, 3, m).Rect(2, y + 2, 12, 1, l).Rect(2, y + 3, 12, 1, H("6a4630"));
                    foreach (int x in new[] { 0, 13 }) c.Rect(x, 0, 3, 20, Ink).Rect(x + 1, 0, 1, 19, rl);
                }
                else
                {
                    for (int x = 0; x < 16; x += 4) c.Rect(x, 2, 3, 12, m).Rect(x, 2, 1, 12, l).Rect(x + 3, 2, 1, 12, H("6a4630"));
                    foreach (int y in new[] { 0, 14 }) c.Rect(0, y, 16, 5, Ink).Rect(0, y + 1, 16, 3, r).Rect(0, y + 3, 16, 1, rl);
                }
            }
            return c.ToSprite(bridge ? "Passerelle" : "Ruisseau", Bottom);
        }

        static Sprite Gate(int colour)
        {
            string[] a = { "b03a34", "35608c", "4c7a44" }, b = { "dd6252", "5c8fc0", "78ab60" };
            var c = new PixelCanvas(18, 24);
            foreach (int x in new[] { 1, 14 }) c.Rect(x, 0, 3, 19, H("7a4c2c")).Rect(x, 0, 1, 19, H("c48a52"));
            c.Rect(0, 18, 18, 3, H(a[colour])).Rect(0, 20, 18, 1, H(b[colour])).Rect(2, 15, 14, 1, H(a[colour]));
            c.Rect(4, 2, 2, 10, H("a9713f")).Rect(12, 2, 2, 10, H("a9713f"));
            return c.Outline(Ink).ToSprite("Portail", Bottom);
        }

        // ====================================================================== Les constructions

        static readonly Dictionary<BuildingId, string[]> colours = new Dictionary<BuildingId, string[]>
        {
            { BuildingId.Hortensia, new[] { "bleu", "rose", "blanc", "violet", "jaune" } },
            { BuildingId.Koinobori, new[] { "bleu et rouge", "noir et rose", "vert et orange" } },
            { BuildingId.ArcheLampions, new[] { "rouge", "doré", "rose", "bleu" } },
            { BuildingId.Pagode, new[] { "tuiles bleues", "tuiles rouges", "tuiles vertes" } },
            { BuildingId.Parterre, new[] { "mélange 1", "mélange 2", "mélange 3" } },
            { BuildingId.Bambous, new[] { "serrés", "légers" } },
            { BuildingId.Muret, new[] { "pierre grise", "pierre dorée" } },
            { BuildingId.Haie, new[] { "verte", "à fleurs roses", "à fleurs blanches" } },
            { BuildingId.Portail, new[] { "rouge", "bleu", "vert" } },
        };

        /// <summary>Les noms des couleurs d'une construction (null = une seule).</summary>
        public static string[] Colours(BuildingId id)
        {
            if (id != BuildingId.StatueKurama) return colours.TryGetValue(id, out var c) ? c : null;
            var names = new string[Spirits.KuramaArt.Looks.Length];
            for (int i = 0; i < names.Length; i++) names[i] = Spirits.KuramaArt.Looks[i].name;
            return names;
        }

        public static Sprite Building(BuildingId id, int colour = 0)
        {
            var list = Colours(id);
            colour = list == null ? 0 : Mathf.Clamp(colour, 0, list.Length - 1);
            if (Group(id) > 0) return Tile(id, id == BuildingId.Passerelle ? N | S : id == BuildingId.Cloture || id == BuildingId.Muret || id == BuildingId.Muraille || id == BuildingId.Haie || id == BuildingId.Ruisseau ? E | W : 0, colour);
            switch (id)
            {
                case BuildingId.GrandArbre: return PackArt.Load("Decor/GrandArbre" + (int)Life.LifeManager.CurrentSeason) ?? Pine();
                case BuildingId.Bambous: return VillageArt.Bamboo(colour);
                case BuildingId.Parterre: return VillageArt.FlowerBed(colour);
                case BuildingId.Jizo: return VillageArt.Jizo();
                case BuildingId.Forge: return ForgeArt.Frame(0);
                case BuildingId.LanternePierre: return VillageArt.StoneLantern();
                case BuildingId.BancOmbrelle: return VillageArt.TeaBench();
                case BuildingId.Caisses: return VillageArt.Crates();
                case BuildingId.BoisEmpile: return VillageArt.WoodPile();
                case BuildingId.PorteVillage: return VillageArt.Gate();
                case BuildingId.Niwaki: return Pine();
                case BuildingId.Hortensia: return Hydrangea(colour);
                case BuildingId.RocherMousse: return Boulder();
                case BuildingId.PetitTorii: return Torii();
                case BuildingId.ArcheLampions: return Arch(colour);
                case BuildingId.Pagode: return Pagoda(colour);
                case BuildingId.Moulin: return Mill();
                case BuildingId.BorneRenard: return FoxStone();
                case BuildingId.StatueKurama: return FoxStatue(colour);
                case BuildingId.Koinobori: return Carps(colour, 0);
                case BuildingId.Balancoire: return Swing();
                case BuildingId.Taiko: return Drum();
                case BuildingId.FeuDeCamp: return Campfire(0);
                case BuildingId.Fontaine: return Fountain(0);
                case BuildingId.ArbreVoeux: return WishTree();
                case BuildingId.Confettis: return Cannon();
                case BuildingId.MaisonConseil: return TownArt.CouncilHall();
                case BuildingId.GrandMarche: return TownArt.GrandMarket();
                case BuildingId.TourGuet: return TownArt.Watchtower();
                case BuildingId.Chateau: return TownArt.Castle();
                case BuildingId.CabaneBande: return Plus.BandArt.Hut();
                default: return null;
            }
        }

        static Sprite Pine() => Cached("niwaki", () =>
        {
            var c = new PixelCanvas(32, 38);
            c.Rect(5, 0, 22, 5, H("5d7f8f")).Rect(5, 4, 22, 1, H("86a9b6")).Rect(7, 5, 18, 1, H("5a3e2a"));
            c.Rect(15, 5, 3, 6, H("7a4c30")).Rect(13, 10, 4, 5, H("7a4c30")).Rect(14, 14, 4, 6, H("7a4c30")).Rect(17, 18, 3, 8, H("7a4c30")).Rect(15, 5, 1, 15, H("a36c44"));
            foreach (var (x, y, rx, ry) in new[] { (7f, 15f, 6.5f, 3.8f), (25f, 20f, 6f, 3.6f), (9f, 25f, 6f, 3.6f), (18f, 31f, 8.5f, 4.6f) })
                c.Ellipse(x, y, rx, ry, H("2f5f3c")).Ellipse(x - 0.4f, y + 1f, rx - 1f, ry - 1.2f, H("4b8a4c")).Ellipse(x - 1.4f, y + 1.8f, rx * 0.5f, ry * 0.35f, H("7cb862"));
            return c.Outline(Ink).ToSprite("Pin taillé", Bottom);
        });

        static Sprite Hydrangea(int k) => Cached("hortensia_" + k, () =>
        {
            string[][] cols = { new[] { "4a6fd0", "7fa4f0", "c4d8ff" }, new[] { "d0568a", "f08ab4", "ffd0e2" }, new[] { "c3c6d4", "f0f0f6", "ffffff" }, new[] { "7a4fb8", "a97fe0", "dcc4fa" }, new[] { "d89a2c", "f5c94e", "fff0a8" } };
            var c = new PixelCanvas(18, 18);
            c.Ellipse(9f, 6f, 8f, 5.5f, H("2f6038")).Ellipse(8.4f, 7f, 6.6f, 4.2f, H("4b8a46")).Rect(0, 0, 18, 1, Clear);
            foreach (var (x, y, r) in new[] { (4.5f, 7.5f, 3.2f), (13.5f, 7f, 3.2f), (9f, 12f, 3.8f), (9f, 5f, 2.6f) })
                c.Ellipse(x, y, r, r * 0.9f, H(cols[k][0])).Ellipse(x - 0.4f, y + 0.5f, r - 0.8f, r - 1f, H(cols[k][1])).Rect(Mathf.FloorToInt(x - 1f), Mathf.FloorToInt(y + 1f), 2, 1, H(cols[k][2])).Rect(Mathf.FloorToInt(x + 1f), Mathf.FloorToInt(y - 1f), 1, 1, H(cols[k][2]));
            return c.Outline(Ink).ToSprite("Hortensia", Bottom);
        });

        static Sprite Boulder() => Cached("rocher_mousse", () =>
        {
            var c = new PixelCanvas(32, 22);
            c.Ellipse(13f, 8f, 12f, 8.5f, H("6b6676")).Ellipse(12f, 10f, 10f, 6f, H("938e9e")).Ellipse(9f, 12f, 4.5f, 2.2f, H("bdb8c6"));
            c.Ellipse(25f, 5f, 6f, 5f, H("6b6676")).Ellipse(24.5f, 6f, 4.6f, 3.4f, H("938e9e"));
            c.Ellipse(15f, 14.5f, 7.5f, 2.6f, H("5d8f42")).Ellipse(14f, 15.2f, 5.5f, 1.4f, H("8fc060")).Rect(19, 10, 2, 3, H("5d8f42")).Rect(10, 11, 1, 2, H("5d8f42")).Ellipse(26f, 8.6f, 3f, 1.4f, H("5d8f42"));
            return c.Outline(Ink).ToSprite("Rocher moussu", Bottom);
        });

        static Sprite Torii() => Cached("petit_torii", () =>
        {
            var c = new PixelCanvas(48, 46);
            Color32 r = H("cf4038"), l = H("f0705a"), d = H("94282c");
            foreach (int x in new[] { 8, 35 }) c.Rect(x, 0, 5, 38, r).Rect(x, 0, 1, 38, l).Rect(x + 4, 0, 1, 38, d).Rect(x - 1, 0, 7, 4, H("3a3140"));
            c.Rect(5, 27, 38, 4, r).Rect(5, 30, 38, 1, l).Rect(22, 31, 4, 6, r).Rect(21, 31, 6, 5, H("f0d890")).Rect(23, 32, 2, 3, d);
            c.Rect(3, 36, 42, 4, r).Rect(3, 39, 42, 1, l).Rect(1, 40, 46, 4, H("3a3140")).Rect(0, 42, 48, 2, H("5a5066"));
            for (int i = 0; i < 3; i++) c.Rect(16 + i * 7, 21, 2, 5, H("fffaf0")).Rect(17 + i * 7, 19, 2, 3, H("fffaf0"));
            c.Rect(13, 26, 22, 1, H("e0c070"));
            return c.Outline(Ink).ToSprite("Petit torii", Bottom);
        });

        static Sprite Arch(int k) => Cached("arche_" + k, () =>
        {
            string[][] cols = { new[] { "b8322e", "ee6248", "ffc27a" }, new[] { "c88420", "ffc64a", "fff2b0" }, new[] { "cc5486", "ff96bc", "ffe0ea" }, new[] { "3766a8", "6fa6ea", "d4ecff" } };
            var c = new PixelCanvas(48, 48);
            foreach (int x in new[] { 3, 42 }) c.Rect(x, 0, 3, 40, H("6a4630")).Rect(x, 0, 1, 40, H("a87848")).Rect(x - 1, 0, 5, 3, H("6b6676"));
            for (int x = 3; x < 45; x++) { float u = (x - 24f) / 21f; int y = Mathf.RoundToInt(45f - u * u * 6f); c.Rect(x, y - 2, 1, 3, H("6a4630")).Rect(x, y, 1, 1, H("a87848")); }
            for (int i = 0; i < 5; i++)
            {
                int x = 8 + i * 8; float u = (x - 24f) / 21f; int top = Mathf.RoundToInt(43f - u * u * 6f), len = i % 2 == 0 ? 3 : 6;
                c.Rect(x, top - len, 1, len, H("3a2c30")).Rect(x - 2, top - len - 9, 5, 1, H("3a2c30"));
                c.Ellipse(x + 0.5f, top - len - 4.5f, 3.5f, 4.2f, H(cols[k][0])).Ellipse(x + 0.2f, top - len - 4f, 2.5f, 3.2f, H(cols[k][1])).Rect(x - 1, top - len - 5, 2, 3, H(cols[k][2]));
            }
            return c.Outline(Ink).ToSprite("Arche de lampions", Bottom);
        });

        static Sprite Pagoda(int k) => Cached("pagode_" + k, () =>
        {
            string[][] cols = { new[] { "2c4866", "45709a", "7aa6ca" }, new[] { "7e2a2c", "b8443c", "e27a5c" }, new[] { "2c5a4a", "478468", "7cb892" } };
            var c = new PixelCanvas(60, 98);
            Color32 d = H(cols[k][0]), m = H(cols[k][1]), l = H(cols[k][2]), wood = H("a8443a"), woodL = H("d46a52");
            c.Rect(5, 0, 50, 6, H("6b6676")).Rect(5, 5, 50, 1, H("b9b4c2")).Rect(24, 0, 12, 4, H("9a94a6")).Rect(24, 2, 12, 1, H("6b6676"));
            int y = 6;
            foreach (int half in new[] { 20, 16, 12 })
            {
                int hh = half == 20 ? 17 : 12;
                c.Rect(30 - half, y, half * 2, hh, H("f4ead2")).Rect(30 - half, y, half * 2, 1, H("c9b893"));
                for (int i = 0; i <= 4; i++) { int x = 30 - half + i * (half * 2 - 3) / 4; c.Rect(x, y, 3, hh, wood).Rect(x, y, 1, hh, woodL); }
                c.Rect(30 - half, y + hh - 2, half * 2, 2, wood);
                if (half == 20) c.Rect(25, y, 10, 12, H("3a2430")).Rect(29, y, 1, 12, H("6a4630")).Rect(25, y + 12, 10, 1, woodL);
                else { c.Rect(26, y + 3, 8, 5, H("ffcf6a")).Rect(29, y + 3, 1, 5, wood); c.Rect(30 - half - 2, y, half * 2 + 4, 2, wood).Rect(30 - half - 2, y + 1, half * 2 + 4, 1, woodL); }
                y += hh;
                int w = half + 9;
                for (int r = 0; r < 9; r++)
                {
                    int cut = r * (r + 7) / 12, up = r == 0 ? 0 : 0;
                    c.Rect(30 - w + cut, y + r + up, (w - cut) * 2, 1, r == 0 ? d : r % 3 == 0 ? l : m);
                }
                foreach (int side in new[] { -1, 1 }) { int x = side < 0 ? 30 - w - 1 : 30 + w - 2; c.Rect(x, y, 3, 3, d).Rect(side < 0 ? x - 1 : x + 2, y + 2, 2, 3, d); }
                for (int x = 30 - w + 4; x < 30 + w - 3; x += 5) c.Rect(x, y + 1, 1, 4, d);
                y += 8;
            }
            c.Rect(28, y, 4, 3, H("c8902e")).Rect(29, y, 2, 13, H("ffcf5a")).Rect(27, y + 4, 6, 1, H("c8902e")).Rect(27, y + 7, 6, 1, H("c8902e")).Rect(28, y + 10, 4, 1, H("c8902e"));
            return c.Outline(Ink).ToSprite("Pagode", Bottom);
        });

        static Sprite Mill() => Cached("moulin", () =>
        {
            var c = new PixelCanvas(36, 54);
            for (int y = 0; y < 34; y++) { int half = 14 - y / 7; c.Rect(18 - half, y, half * 2, 1, y < 10 ? H("8f8a9a") : H("f2e6cc")); c.Rect(18 + half - 4, y, 4, 1, y < 10 ? H("6b6676") : H("d6c4a0")); }
            for (int y = 1; y < 10; y += 3) for (int x = 6 + y % 2 * 3; x < 30; x += 7) c.Rect(x, y, 4, 2, H("b9b4c2"));
            c.Rect(7, 10, 22, 2, H("7a4c2c")).Rect(8, 22, 20, 2, H("7a4c2c")).Rect(14, 0, 8, 12, H("5a3826")).Rect(15, 0, 6, 11, H("8a5a36")).Rect(19, 5, 1, 1, H("ffcf5a"));
            c.Rect(15, 26, 6, 5, H("5a3826")).Rect(16, 27, 4, 3, H("ffcf6a"));
            for (int r = 0; r < 15; r++) { int half = 15 - r; c.Rect(18 - half, 34 + r, half * 2, 1, r == 0 ? H("7e2a2c") : r % 3 == 0 ? H("e27a5c") : H("b8443c")); }
            return c.Outline(Ink).ToSprite("Moulin", Bottom);
        });

        /// <summary>Les ailes du moulin (une image à part, qui tourne).</summary>
        public static Sprite MillBlades() => Cached("ailes", () =>
        {
            var c = new PixelCanvas(44, 44);
            c.Rect(21, 1, 2, 42, H("6a4630")).Rect(1, 21, 42, 2, H("6a4630"));
            c.Rect(23, 26, 6, 16, H("f6efdc")).Rect(15, 2, 6, 16, H("f6efdc")).Rect(26, 15, 16, 6, H("f6efdc")).Rect(2, 23, 16, 6, H("f6efdc"));
            for (int i = 0; i < 4; i++) c.Rect(23, 29 + i * 4, 6, 1, H("b08a60")).Rect(15, 4 + i * 4, 6, 1, H("b08a60")).Rect(29 + i * 4, 15, 1, 6, H("b08a60")).Rect(4 + i * 4, 23, 1, 6, H("b08a60"));
            c.Ellipse(22f, 22f, 3.4f, 3.4f, H("8a5a36")).Ellipse(21.6f, 22.4f, 1.6f, 1.6f, H("d09a5e"));
            return c.Outline(Ink).ToSprite("Ailes du moulin", Center);
        });

        static Sprite FoxStone() => Cached("borne", () =>
        {
            var c = new PixelCanvas(18, 30);
            c.Rect(2, 0, 14, 4, H("6b6676")).Rect(2, 3, 14, 1, H("b9b4c2")).Rect(4, 4, 10, 15, H("8f8a9a")).Rect(4, 4, 2, 15, H("b9b4c2")).Rect(12, 4, 2, 15, H("6b6676"));
            c.Rect(4, 19, 10, 1, H("b9b4c2")).Rect(4, 20, 3, 4, H("8f8a9a")).Rect(11, 20, 3, 4, H("8f8a9a")).Rect(4, 24, 2, 2, H("b9b4c2")).Rect(12, 24, 2, 2, H("b9b4c2"));
            c.Rect(6, 15, 2, 1, H("7ff0ff")).Rect(10, 15, 2, 1, H("7ff0ff")).Rect(8, 12, 2, 2, H("4b4656"));
            c.Rect(8, 6, 2, 4, H("7ff0ff")).Rect(7, 7, 4, 2, H("7ff0ff")).Rect(3, 10, 12, 2, H("cf4038")).Rect(3, 11, 12, 1, H("f0705a"));
            return c.Outline(Ink).ToSprite("Borne du renard", Bottom);
        });

        /// <summary>Une statue de Kurama, taillée d'après ses vraies images.</summary>
        static Sprite FoxStatue(int look) => Cached("statue_" + look, () =>
        {
            var src = Spirits.KuramaArt.Frame(look, 5, Spirits.KuramaArt.Sit).texture;
            var px = src.GetPixels32();
            int w = src.width, h = src.height;
            var c = new PixelCanvas(w, h + 11);
            c.Rect(12, 0, 46, 9, H("6b6676")).Rect(12, 7, 46, 2, H("b9b4c2")).Rect(9, 0, 52, 3, H("8f8a9a")).Rect(9, 2, 52, 1, H("b9b4c2"));
            c.Rect(28, 3, 14, 4, H("c8902e")).Rect(28, 6, 14, 1, H("ffcf5a")).Outline(Ink);
            Color32[] tones = { H("3d3846"), H("6e6878"), H("938e9e"), H("bcb7c6"), H("e2dee8") };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var p = px[y * w + x];
                    if (p.a == 0) continue;
                    float v = (p.r * 0.35f + p.g * 0.5f + p.b * 0.15f) / 255f;
                    var tone = tones[v < 0.16f ? 0 : v < 0.36f ? 1 : v < 0.56f ? 2 : v < 0.8f ? 3 : 4];
                    if (x * 7 % 23 == y * 5 % 23 && v > 0.16f) tone = H("7f9a6a"); // un peu de mousse
                    c.Set(x + 14, y + 8, tone); // au milieu du socle
                }
            return c.ToSprite("Statue de Kurama", new Vector2(35f / w, 0f));
        });

        /// <summary>Les carpes de papier : trois images pour le vent.</summary>
        public static Sprite Carps(int k, int frame) => Cached($"koinobori_{k}_{frame}", () =>
        {
            string[][] cols = { new[] { "3d6fc0", "7fb0f0", "d8433c", "ff8a70" }, new[] { "3a3548", "726a88", "e0648c", "ffa8c0" }, new[] { "3c8a58", "78c88a", "e88a2c", "ffc070" } };
            var c = new PixelCanvas(40, 58);
            c.Rect(5, 0, 2, 52, H("8a5a36")).Rect(5, 0, 1, 52, H("c48a52")).Rect(3, 0, 6, 3, H("6b6676")).Ellipse(6f, 54f, 2.5f, 2.5f, H("ffcf5a"));
            for (int f = 0; f < 2; f++)
            {
                int y0 = f == 0 ? 41 : 27, len = f == 0 ? 28 : 23;
                for (int x = 0; x < len; x++)
                {
                    float t = x / (float)len;
                    int y = y0 + Mathf.RoundToInt(Mathf.Sin(t * 5f - frame * 2.1f + f) * 2.2f * t);
                    int h = t < 0.1f ? 3 : t < 0.75f ? 4 : t < 0.86f ? 2 : 3 + (x % 2);
                    c.Rect(8 + x, y - h, 1, h * 2, H(cols[k][f * 2]));
                    if (t < 0.8f && x % 4 != 3) c.Rect(8 + x, y - h + 2, 1, h, H(cols[k][f * 2 + 1]));
                    if (t < 0.1f) c.Rect(8 + x, y - h, 1, h * 2, H("fff4dc"));
                }
                c.Rect(12, y0, 3, 3, H("ffffff")).Rect(13, y0 + 1, 1, 1, Ink);
            }
            return c.Outline(Ink).ToSprite("Koinobori", new Vector2(6f / 40f, 0f));
        });

        static Sprite Swing() => Cached("balancoire", () =>
        {
            var c = new PixelCanvas(34, 42);
            Color32 m = H("a9713f"), l = H("d09a5e"), d = H("7a4c2c");
            foreach (int x in new[] { 2, 28 }) c.Rect(x, 0, 4, 38, m).Rect(x, 0, 1, 38, l).Rect(x + 3, 0, 1, 38, d);
            c.Rect(0, 36, 34, 4, m).Rect(0, 39, 34, 1, l).Rect(0, 36, 34, 1, d);
            foreach (int x in new[] { 2, 28 }) c.Rect(x - 1, 34, 6, 2, H("cf4038"));
            c.Ellipse(8f, 40f, 4f, 1.6f, H("5d9a4a")).Ellipse(27f, 40f, 3f, 1.4f, H("5d9a4a")).Rect(9, 40, 2, 1, H("ff9aba")).Rect(26, 40, 2, 1, H("ff9aba"));
            return c.Outline(Ink).ToSprite("Balançoire", Bottom);
        });

        /// <summary>Le siège et ses cordes (il bouge tout seul).</summary>
        public static Sprite SwingSeat() => Cached("siege", () =>
        {
            var c = new PixelCanvas(16, 32);
            c.Rect(2, 4, 1, 28, H("e0c890")).Rect(13, 4, 1, 28, H("e0c890")).Rect(0, 1, 16, 3, H("8a5a36")).Rect(0, 3, 16, 1, H("d09a5e"));
            return c.ToSprite("Siège", Bottom);
        });

        static Sprite Drum() => Cached("taiko", () =>
        {
            var c = new PixelCanvas(30, 32);
            c.Rect(4, 0, 4, 12, H("7a4c2c")).Rect(22, 0, 4, 12, H("7a4c2c")).Rect(2, 0, 26, 3, H("a9713f")).Rect(2, 2, 26, 1, H("d09a5e"));
            c.Ellipse(15f, 17f, 13f, 13f, H("8c2a26")).Ellipse(14f, 18f, 11.5f, 11.5f, H("c4463a"));
            for (int i = 0; i < 14; i++) { float a = i / 14f * 6.283f; c.Rect(Mathf.RoundToInt(14.3f + Mathf.Cos(a) * 11f), Mathf.RoundToInt(16.3f + Mathf.Sin(a) * 11f), 2, 2, H("ffcf5a")); }
            c.Ellipse(15f, 17f, 9.5f, 9.5f, H("d6c4a0")).Ellipse(14.6f, 17.6f, 8.6f, 8.4f, H("fbf2dc"));
            c.Ellipse(13f, 18.5f, 3f, 3f, H("3a3140")).Ellipse(17.5f, 15.5f, 3f, 3f, H("cf4038")).Ellipse(13.6f, 17.6f, 1.2f, 1.2f, H("fbf2dc")).Ellipse(17f, 16.4f, 1.2f, 1.2f, H("fbf2dc"));
            return c.Outline(Ink).ToSprite("Tambour taiko", Bottom);
        });

        public static Sprite Campfire(int f) => Cached("feu_" + f, () =>
        {
            var c = new PixelCanvas(22, 24);
            c.Ellipse(11f, 4f, 10f, 4f, H("6b6676")).Ellipse(11f, 4.4f, 7f, 2.6f, H("3a2c30"));
            for (int i = 0; i < 8; i++) { float a = i / 8f * 6.283f; c.Ellipse(11f + Mathf.Cos(a) * 8.6f, 4f + Mathf.Sin(a) * 3f, 2f, 1.5f, i % 2 == 0 ? H("b9b4c2") : H("8f8a9a")); }
            c.Rect(5, 4, 12, 2, H("7a4c2c")).Rect(7, 6, 8, 2, H("a9713f"));
            int[][] tops = { new[] { 8, 12, 15, 11, 7 }, new[] { 10, 14, 12, 13, 6 }, new[] { 7, 11, 14, 15, 9 } };
            for (int i = 0; i < 5; i++) { int h = tops[f % 3][i]; c.Rect(5 + i * 2 + (i > 2 ? 1 : 0), 6, 3, h, H("e8582c")); }
            for (int i = 1; i < 4; i++) { int h = tops[f % 3][i] - 4; c.Rect(5 + i * 2 + (i > 2 ? 1 : 0), 6, 2, h, H("ffa63c")); }
            c.Rect(10, 6, 2, tops[f % 3][2] - 8, H("fff0a0"));
            return c.Outline(Ink).ToSprite("Feu de camp", Bottom);
        });

        public static Sprite Fountain(int f) => Cached("fontaine_" + f, () =>
        {
            var c = new PixelCanvas(34, 38);
            c.Ellipse(17f, 8f, 16f, 8f, H("6b6676")).Ellipse(17f, 9.4f, 15f, 6.8f, H("b9b4c2")).Ellipse(17f, 9.4f, 12.6f, 5.2f, H("2f6f9a")).Ellipse(17f, 9.8f, 11f, 4f, H("5cb8dc"));
            c.Rect(14, 9, 6, 13, H("8f8a9a")).Rect(14, 9, 2, 13, H("b9b4c2")).Ellipse(17f, 22f, 8f, 3.4f, H("6b6676")).Ellipse(17f, 23f, 7f, 2.6f, H("b9b4c2")).Ellipse(17f, 23.2f, 5f, 1.6f, H("5cb8dc"));
            c.Rect(16, 24, 2, 6 + f % 2, H("a8dcf0")).Rect(16, 30 + f % 2, 2, 2, H("ffffff"));
            foreach (int side in new[] { -1, 1 })
                for (int i = 0; i < 9; i++)
                {
                    int x = 16 + side * (2 + i) + (side > 0 ? 1 : 0), y = 31 - i * i / 4 + (i < 3 ? 0 : -1);
                    if ((i + f) % 3 != 0) c.Rect(x, y, 1, 2, H("a8dcf0"));
                    if (i == 8) c.Rect(x, 9, 1, 13, (f % 2 == 0) ? H("a8dcf0") : H("d8f4fc")).Rect(x - 1, 8, 3, 1, H("ffffff"));
                }
            return c.Outline(Ink).ToSprite("Fontaine", Bottom);
        });

        static Sprite WishTree() => Cached("arbre_voeux", () =>
        {
            var c = new PixelCanvas(44, 52);
            c.Rect(19, 0, 7, 24, H("7a4c30")).Rect(19, 0, 2, 24, H("a36c44")).Rect(15, 0, 4, 3, H("7a4c30")).Rect(26, 0, 4, 2, H("7a4c30")).Rect(11, 18, 9, 3, H("7a4c30")).Rect(25, 20, 8, 3, H("7a4c30"));
            foreach (var (x, y, r) in new[] { (11f, 28f, 10f), (33f, 29f, 10f), (22f, 38f, 13f), (22f, 27f, 10f) }) c.Ellipse(x, y, r, r * 0.8f, H("3c6f48"));
            foreach (var (x, y, r) in new[] { (10f, 30f, 8f), (32f, 31f, 8f), (21f, 40f, 11f) }) c.Ellipse(x, y, r, r * 0.7f, H("5c9a54"));
            foreach (var (x, y, r) in new[] { (8f, 32f, 3.6f), (30f, 33f, 3.6f), (18f, 43f, 5f) }) c.Ellipse(x, y, r, r * 0.6f, H("93c66c"));
            c.Rect(17, 12, 11, 2, H("f6efdc")).Rect(18, 8, 2, 4, H("f6efdc")).Rect(24, 8, 2, 4, H("f6efdc"));
            string[] paper = { "e74c3c", "f5c94e", "5c9ae0", "ffffff", "f08ab4", "78c88a" };
            int k = 0;
            foreach (var (x, y) in new[] { (5, 16), (11, 14), (30, 15), (36, 18), (15, 24), (27, 23), (21, 29), (9, 25), (34, 25) }) c.Rect(x + 1, y + 6, 1, 2, H("3a2c30")).Rect(x, y, 3, 6, H(paper[k++ % paper.Length])).Rect(x + 1, y + 1, 1, 4, H("6a5a66"));
            return c.Outline(Ink).ToSprite("Arbre à vœux", Bottom);
        });

        static Sprite Cannon() => Cached("confettis", () =>
        {
            var c = new PixelCanvas(20, 26);
            c.Rect(2, 0, 16, 4, H("7a4c2c")).Rect(2, 3, 16, 1, H("d09a5e")).Rect(6, 4, 8, 4, H("7a4c2c"));
            for (int y = 0; y < 14; y++) { int half = 4 + y / 4; var col = (y / 3) % 2 == 0 ? H("e0648c") : H("ffd36a"); c.Rect(10 - half, 7 + y, half * 2, 1, col); c.Rect(10 - half, 7 + y, 1, 1, H("fff4dc")); }
            c.Ellipse(10f, 21f, 7.5f, 2.6f, H("5c9ae0")).Ellipse(10f, 21.4f, 5.4f, 1.5f, H("2a2036")).Rect(7, 22, 1, 2, H("f5c94e")).Rect(11, 23, 1, 2, H("78c88a")).Rect(13, 22, 1, 1, H("ff8a70"));
            return c.Outline(Ink).ToSprite("Canon à confettis", Bottom);
        });

        // ====================================================================== Aides à la construction

        /// <summary>Une case de la grille affichée pendant la construction.</summary>
        public static Sprite GridCell() => Cached("grille", () =>
        {
            var c = new PixelCanvas(16, 16);
            var line = new Color32(255, 255, 255, 46);
            c.Rect(0, 0, 16, 1, line).Rect(0, 0, 1, 16, line);
            return c.ToSprite("Grille", Vector2.zero);
        });

        /// <summary>Une case de l'emplacement (à teinter en vert ou en rouge).</summary>
        public static Sprite SpotCell() => Cached("emplacement", () =>
        {
            var c = new PixelCanvas(16, 16);
            c.Rect(0, 0, 16, 16, new Color32(255, 255, 255, 190)).Rect(1, 1, 14, 14, new Color32(255, 255, 255, 80));
            return c.ToSprite("Emplacement", Vector2.zero);
        });
    }
}
