using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Village.Audio;
using Village.Player;
using Village.UI;

namespace Village.Story
{
    /// <summary>Un endroit en ruine à réparer : il devient une vraie construction une fois réparé.</summary>
    public class RuinSite
    {
        public string name;
        public BuildingId result;
        public Vector2Int origin;     // case en bas à gauche du bâtiment réparé
        public Cost[] cost;
        public int requires;          // réparable à partir de cette quête
        public string sceneRuin;      // ruine déjà posée dans la scène (cachée une fois réparée), ou null
        public Vector2 scenePos;

        public Vector2 Center
        {
            get
            {
                var s = BuildingDatabase.Get(result).size;
                return new Vector2(origin.x + s.x / 2f, origin.y + 0.5f);
            }
        }
    }

    /// <summary>
    /// Le plan du village : ruines à réparer, chemins, place pavée, décombres, torii brisé,
    /// et les dessins faits par le jeu pour l'histoire (grotte, braseros, sceau…).
    /// Tout est fabriqué au lancement ; la sauvegarde retient ce qui a été réparé ou déblayé.
    /// </summary>
    public static class StoryWorld
    {
        // ------------------------------------------------------------------ Le plan du village

        public const int SiteOldHouse = 0, SiteRoadHouse = 1, SiteWell = 2, SiteStall = 3, SiteHouseNW = 4, SiteHouseNE = 5, SiteForge = 6, SiteTransporter = 7;

        static Cost[] C(int bois, int pierre) => new[] { new Cost(ItemId.Bois, bois), new Cost(ItemId.Pierre, pierre) };

        public static readonly RuinSite[] Sites =
        {
            new RuinSite { name = "la vieille maison", result = BuildingId.Maison, origin = new Vector2Int(-4, 0), cost = C(6, 2), requires = 0 },
            new RuinSite { name = "la maison près du chemin", result = BuildingId.Maison, origin = new Vector2Int(1, -6), cost = C(12, 6), requires = 6 },
            new RuinSite { name = "le puits de la place", result = BuildingId.Puits, origin = new Vector2Int(3, -1), cost = C(4, 6), requires = 7 },
            new RuinSite { name = "l'étal du marché", result = BuildingId.Etal, origin = new Vector2Int(5, -6), cost = C(8, 2), requires = 9 },
            new RuinSite { name = "la maison effondrée", result = BuildingId.MaisonBois, origin = new Vector2Int(-12, 7), cost = C(16, 8), requires = 10,
                sceneRuin = "Ruine (maison effondrée)", scenePos = new Vector2(-10f, 7f) },
            new RuinSite { name = "la maison au toit percé", result = BuildingId.MaisonOrange, origin = new Vector2Int(9, 8), cost = C(14, 10), requires = 10,
                sceneRuin = "Ruine (maison au toit percé)", scenePos = new Vector2(10f, 8f) },
            new RuinSite { name = "la forge", result = BuildingId.Forge, origin = new Vector2Int(-13, -6), cost = C(15, 15), requires = 12,
                sceneRuin = "Ruine (four et puits)", scenePos = new Vector2(-12f, -6f) },
            new RuinSite { name = "le Transporteur", result = BuildingId.Transporteur, origin = new Vector2Int(-2, 9),
                cost = BuildingDatabase.Get(BuildingId.Transporteur).cost, requires = 18 },
        };

        /// <summary>Les chemins de terre (en cases : x, y, largeur, hauteur).</summary>
        public static readonly RectInt[] Roads =
        {
            new RectInt(-1, -14, 2, 23),  // grand chemin du sud au vieux temple
            new RectInt(-11, -3, 22, 2),  // chemin est-ouest
            new RectInt(-11, -1, 2, 8),   // vers la maison du nord-ouest
            new RectInt(9, -1, 2, 9),     // vers la maison du nord-est
            new RectInt(-13, -8, 22, 2),  // rue du sud (forge, maisons, marché)
        };

        /// <summary>La place pavée, au carrefour.</summary>
        public static readonly RectInt Plaza = new RectInt(-3, -4, 6, 4);

        /// <summary>Les tas de décombres à déblayer.</summary>
        public static readonly Vector2[] DebrisSpots =
        {
            new Vector2(1.5f, 1.2f), new Vector2(-2.5f, -2.8f), new Vector2(6.5f, -0.8f), new Vector2(-1.5f, 3.4f),
        };

        public static readonly Cost[] ToriiCost = { new Cost(ItemId.Bois, 10), new Cost(ItemId.Pierre, 5) };

        public static readonly Vector2 BoardSpot = new Vector2(-3.5f, -1f);         // tableau du village
        public static readonly Vector2 TombPos = new Vector2(11f, -9f);             // tombe du gardien (dans la scène)
        public const string TombName = "Ruine (tombe du gardien)";
        public static readonly Vector2 ForestTemple = new Vector2(-33f, -24f);      // temple de la forêt (dans la scène)
        public static readonly Vector2 ForestStairs = new Vector2(-33f, -25.4f);    // l'escalier qui descend dans la grotte
        public static readonly Vector2 ForestStairsExit = new Vector2(-33f, -26.6f);
        public static readonly Vector2 GenzoSpot = new Vector2(-10.6f, -6.6f);
        public static readonly Cost[] StairsCost = { new Cost(ItemId.Bois, 8) };

        public static string CostText(Cost[] cost)
        {
            var parts = new List<string>();
            foreach (var c in cost) parts.Add($"{c.amount} {ItemDatabase.Name(c.item).ToLowerInvariant()}");
            return string.Join(", ", parts);
        }

        public static bool IsRoad(int x, int y)
        {
            foreach (var r in Roads) if (r.Contains(new Vector2Int(x, y))) return true;
            return Plaza.Contains(new Vector2Int(x, y));
        }

        /// <summary>Retire les arbres, rochers et buissons qui gêneraient les chemins et les ruines du village.</summary>
        public static void ClearVillageGround()
        {
            var zones = new List<Rect>();
            foreach (var r in Roads) zones.Add(new Rect(r.x - 0.6f, r.y - 0.6f, r.width + 1.2f, r.height + 1.2f));
            zones.Add(new Rect(Plaza.x - 0.6f, Plaza.y - 0.6f, Plaza.width + 1.2f, Plaza.height + 1.2f));
            foreach (var s in Sites)
            {
                var size = BuildingDatabase.Get(s.result).size;
                zones.Add(new Rect(s.origin.x - 1.5f, s.origin.y - 1.5f, size.x + 3f, size.y + 3f));
            }
            foreach (var p in new[] { BoardSpot, GenzoSpot, ForestStairs, ForestStairsExit, TombPos + new Vector2(0f, -1.5f) })
                zones.Add(new Rect(p.x - 2f, p.y - 2f, 4f, 4f));

            bool Blocked(Vector2 p) { foreach (var z in zones) if (z.Contains(p)) return true; return false; }

            foreach (var h in new List<Harvestable>(Harvestable.All))
                if (h != null && Blocked(h.transform.position)) UnityEngine.Object.Destroy(h.gameObject);
            foreach (var sr in UnityEngine.Object.FindObjectsByType<SpriteRenderer>())
            {
                if (sr == null) continue;
                string n = sr.gameObject.name;
                if ((n.StartsWith("Buisson") || n.StartsWith("Grand arbre")) && Blocked(sr.transform.position))
                    UnityEngine.Object.Destroy(sr.gameObject);
            }
        }

        /// <summary>Un objet du décor de la scène, retrouvé par son nom et sa place (null s'il n'existe pas).</summary>
        public static GameObject FindSceneObject(string name, Vector2 near)
        {
            foreach (var sr in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
                if (sr != null && sr.gameObject.name == name && Vector2.Distance(sr.transform.position, near) < 1.5f) return sr.gameObject;
            return null;
        }

        /// <summary>Les chemins et la place, dessinés en une seule grande image posée au sol (voir Decor/VillageArt).</summary>
        public static SpriteRenderer BuildRoads(Transform parent)
        {
            var sprite = Decor.VillageArt.Roads(out var corner);
            var sr = VillageGame.Instance.CreateSprite("Chemins du village", sprite, corner, parent, -90);
            sr.spriteSortPoint = SpriteSortPoint.Center;
            return sr;
        }

        static int Hash(int x, int y)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return (h ^ (h >> 16)) & 0x7fffffff;
            }
        }

        // ------------------------------------------------------------------ Images

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s; // détruite (fin du mode Play) → on la refait
            s = make();
            cache[key] = s;
            return s;
        }

        static Color32 H(string hex) => PixelCanvas.Hex(hex);
        static readonly Color32 Ink = PixelCanvas.Hex("1b1626");

        /// <summary>
        /// Version "en ruine" d'une image : un morceau effondré, quelques trous, couleurs ternies.
        /// Renvoie null si l'image n'est pas lisible (le jeu assombrit alors simplement l'image normale).
        /// </summary>
        public static Sprite Ruined(Sprite src, string key, int seed)
        {
            if (src == null) return null;
            if (cache.TryGetValue(key, out var cached) && cached != null) return cached;
            Sprite result = null;
            try
            {
                var r = src.textureRect;
                int w = (int)r.width, h = (int)r.height;
                var px = src.texture.GetPixels((int)r.x, (int)r.y, w, h);
                var orig = (Color[])px.Clone();
                var rnd = new System.Random(seed);

                // 1. Le côté droit du toit s'est effondré (bord déchiqueté)
                for (int x = 0; x < w; x++)
                {
                    if (x < w * 0.42f) continue;
                    float edge = h * 0.52f + Mathf.Sin(x * 1.3f + seed) * 2.5f + (float)rnd.NextDouble() * 3f - (x - w * 0.42f) * 0.25f;
                    for (int y = Mathf.Max(0, (int)edge); y < h; y++) px[y * w + x] = Color.clear;
                }
                // 2. Quelques trous
                for (int k = 0; k < 4; k++)
                {
                    float cx = (float)rnd.NextDouble() * w, cy = h * 0.25f + (float)rnd.NextDouble() * h * 0.45f, rad = 1.2f + (float)rnd.NextDouble() * 1.6f;
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                            if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= rad * rad) px[y * w + x] = Color.clear;
                }
                // 3. Couleurs ternies (bois noirci, pluie, poussière)
                for (int i = 0; i < px.Length; i++)
                {
                    var c = px[i];
                    if (c.a <= 0f) continue;
                    float g = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                    c = Color.Lerp(c, new Color(g, g * 0.95f, g * 0.88f, c.a), 0.5f);
                    px[i] = new Color(c.r * 0.68f, c.g * 0.66f, c.b * 0.64f, c.a);
                }
                // 3 bis. La mousse et le lierre ont tout envahi
                for (int k = 0; k < 9; k++)
                {
                    float mx = (float)rnd.NextDouble() * w, my = (float)rnd.NextDouble() * h * 0.8f, mr = 2f + (float)rnd.NextDouble() * 4f;
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                            if (px[y * w + x].a > 0f && (x - mx) * (x - mx) + (y - my) * (y - my) * 2f <= mr * mr && Hash(x + seed, y) % 4 != 0)
                                px[y * w + x] = Hash(x, y + seed) % 3 == 0 ? new Color(0.56f, 0.68f, 0.28f, 1f) : new Color(0.35f, 0.5f, 0.2f, 1f);
                }
                // 4. Contour sombre là où ça s'est cassé
                var ink = new Color(0.1f, 0.08f, 0.12f, 1f);
                var copy = (Color[])px.Clone();
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x;
                        if (copy[i].a > 0f || orig[i].a <= 0f) continue;
                        bool near = (x > 0 && copy[i - 1].a > 0f) || (x < w - 1 && copy[i + 1].a > 0f) || (y > 0 && copy[i - w].a > 0f) || (y < h - 1 && copy[i + w].a > 0f);
                        if (near) px[i] = ink;
                    }
                // 5. Deux planches tombées en travers
                var plank = new Color(0.36f, 0.24f, 0.16f, 1f);
                for (int k = 0; k < 2; k++)
                {
                    int x0 = (int)(w * (0.15f + 0.4f * k)), y0 = 1 + k * 2, len = Mathf.Max(6, w / 3);
                    for (int t = 0; t < len; t++)
                    {
                        int x = x0 + t, y = y0 + t / 3;
                        if (x < w && y < h) { px[y * w + x] = plank; if (y + 1 < h) px[(y + 1) * w + x] = ink; }
                    }
                }

                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = key };
                tex.SetPixels(px);
                tex.Apply();
                var pivot = new Vector2(src.pivot.x / w, src.pivot.y / h);
                result = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, src.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                result.name = key;
            }
            catch (Exception) { result = null; } // image non lisible
            cache[key] = result;
            return result;
        }

        /// <summary>Un tas de décombres : planches cassées et pierres.</summary>
        public static Sprite DebrisSprite(int variant, int width = 20) => Cached($"decombres_{variant}_{width}", () =>
        {
            var c = new PixelCanvas(width, 14);
            Color32 stone = H("8a8794"), stoneLight = H("b3b0bc"), wood = H("7a5232"), woodDark = H("54361f");
            var rnd = new System.Random(variant * 31 + 7);
            c.Ellipse(width / 2f, 3.5f, width / 2f - 1f, 3.2f, H("5b5048")); // terre
            for (int i = 0; i < 4 + width / 10; i++)
            {
                float x = 3f + (float)rnd.NextDouble() * (width - 6f), y = 3f + (float)rnd.NextDouble() * 4f;
                c.Ellipse(x, y, 2.4f, 1.9f, stone).Ellipse(x - 0.6f, y + 0.6f, 1f, 0.8f, stoneLight);
            }
            for (int i = 0; i < 3; i++)
            {
                int x0 = 1 + rnd.Next(width / 2 - 2), y0 = 4 + rnd.Next(6), len = 8 + rnd.Next(5);
                bool up = rnd.Next(2) == 0;
                for (int t = 0; t < len; t++)
                {
                    int x = x0 + t, y = y0 + (up ? t / 3 : -t / 3);
                    c.Set(x, y, wood); c.Set(x, y - 1, woodDark);
                }
            }
            return c.Outline(Ink).ToSprite("Décombres", new Vector2(0.5f, 0.1f));
        });

        public static Sprite RainDrop() => Cached("pluie", () =>
        {
            var c = new PixelCanvas(1, 4);
            c.Rect(0, 0, 1, 4, new Color32(190, 215, 255, 150));
            c.Set(0, 3, new Color32(225, 240, 255, 200));
            return c.ToSprite("Goutte", new Vector2(0.5f, 0.5f));
        });

        /// <summary>La flèche qui montre où aller pour la quête.</summary>
        public static Sprite Arrow() => Cached("fleche", () =>
        {
            var c = new PixelCanvas(11, 9);
            Color32 fill = H("ffd36b"), light = H("fff1b8");
            for (int x = 0; x < 9; x++) { int half = Mathf.Min(4, (9 - x) / 2); c.Rect(x, 4 - half, 1, half * 2 + 1, fill); }
            c.Rect(0, 4, 6, 1, light);
            return c.Outline(H("5a3a10")).ToSprite("Flèche", new Vector2(0.5f, 0.5f));
        });

        /// <summary>Un escalier qui s'enfonce dans le noir (entrée de la grotte, ou sortie vers la surface).</summary>
        public static Sprite Stairs(bool up) => Cached("escalier_" + up, () =>
        {
            var c = new PixelCanvas(32, 20);
            Color32 dark = H("120e18"), step = H("7d7887"), stepLight = H("a8a3b3"), stone = H("5d5868");
            c.Rect(0, 0, 32, 20, stone).Rect(3, 2, 26, 16, dark);
            for (int i = 0; i < 4; i++)
            {
                int y = up ? 3 + i * 4 : 14 - i * 4, inset = up ? 3 + i * 2 : 3 + (3 - i) * 2;
                c.Rect(inset, y, 32 - inset * 2, 3, step).Rect(inset, y + 2, 32 - inset * 2, 1, stepLight);
            }
            c.Rect(0, 18, 32, 2, H("8e8999"));
            return c.Outline(Ink).ToSprite("Escalier", new Vector2(0.5f, 0f));
        });

        /// <summary>Le sceau de pierre qui ferme le fond de la grotte (une rune rouge brille dessus).</summary>
        public static Sprite Seal() => Cached("sceau", () =>
        {
            var c = new PixelCanvas(22, 64);
            Color32 stone = H("6a6476"), light = H("8f899c"), dark = H("47414f"), rune = H("ff5a4a"), runeLight = H("ffb0a0");
            c.Rect(1, 0, 20, 64, stone).Rect(1, 0, 3, 64, light).Rect(18, 0, 3, 64, dark);
            for (int y = 10; y < 64; y += 13) c.Rect(1, y, 20, 1, dark);
            c.Ellipse(11f, 34f, 6f, 6f, dark).Ellipse(11f, 34f, 4.5f, 4.5f, rune).Ellipse(11f, 34f, 2.5f, 2.5f, dark);
            c.Rect(10, 24, 2, 20, rune).Rect(5, 33, 12, 2, rune);
            c.Set(10, 35, runeLight); c.Set(11, 30, runeLight);
            return c.Outline(Ink).ToSprite("Sceau", new Vector2(0.5f, 0f));
        });

        /// <summary>Un brasero de pierre, éteint ou allumé.</summary>
        public static Sprite Brazier(bool lit) => Cached("brasero_" + lit, () =>
        {
            var c = new PixelCanvas(16, 24);
            Color32 stone = H("7d7887"), light = H("a8a3b3"), dark = H("4f4a58");
            c.Rect(5, 0, 6, 2, dark).Rect(6, 2, 4, 6, stone).Rect(9, 2, 1, 6, dark);
            c.Ellipse(8f, 10f, 6.5f, 3f, stone).Rect(2, 10, 12, 2, light).Ellipse(8f, 11f, 4.5f, 1.2f, H("2a2430"));
            if (lit)
            {
                c.Ellipse(8f, 15f, 4f, 4f, H("ff7a2a")).Ellipse(8f, 17f, 2.8f, 4f, H("ffb030")).Ellipse(8f, 16f, 1.4f, 2.2f, H("fff0a0"));
                c.Set(5, 21, H("ff7a2a")); c.Set(10, 22, H("ffb030")); c.Set(8, 22, H("ff7a2a"));
            }
            return c.Outline(Ink).ToSprite(lit ? "Brasero allumé" : "Brasero", new Vector2(0.5f, 0f));
        });

        /// <summary>Une stèle gravée.</summary>
        public static Sprite Stele() => Cached("stele", () =>
        {
            var c = new PixelCanvas(16, 24);
            Color32 stone = H("8a8597"), light = H("b2adbf"), dark = H("5a5566");
            c.Rect(1, 0, 14, 3, dark).Rect(3, 3, 10, 18, stone).Ellipse(8f, 20f, 5f, 3f, stone).Rect(3, 3, 2, 18, light);
            for (int y = 7; y < 19; y += 3) c.Rect(6, y, 5, 1, dark);
            return c.Outline(Ink).ToSprite("Stèle", new Vector2(0.5f, 0f));
        });

        /// <summary>La grande fresque du Transporteur, au fond de la grotte.</summary>
        public static Sprite Mural() => Cached("fresque", () =>
        {
            var c = new PixelCanvas(48, 32);
            Color32 stone = H("6f6a7d"), light = H("958fa5"), dark = H("47414f"), glow = H("7fd6ff");
            c.Rect(0, 0, 48, 32, stone).Rect(0, 29, 48, 3, light).Rect(0, 0, 48, 2, dark);
            c.Ellipse(24f, 13f, 11f, 11f, dark).Ellipse(24f, 13f, 8.5f, 8.5f, stone).Rect(13, 2, 22, 11, stone);
            c.Rect(13, 2, 4, 12, dark).Rect(31, 2, 4, 12, dark); // les piliers de l'arche
            c.Ellipse(24f, 11f, 5f, 6f, glow).Ellipse(24f, 11f, 2.5f, 3f, H("e8f8ff"));
            c.Rect(4, 6, 3, 8, dark).Rect(3, 13, 5, 3, dark); // un villageois gravé
            c.Rect(41, 6, 3, 6, dark).Ellipse(42.5f, 13f, 2.5f, 2f, dark).Rect(40, 15, 2, 2, dark).Rect(44, 15, 2, 2, dark); // un renard gravé
            return c.Outline(Ink).ToSprite("Fresque", new Vector2(0.5f, 0f));
        });

        /// <summary>Un filon de fer : un rocher sombre avec des éclats rouille.</summary>
        public static Sprite OreRock() => Cached("filon", () =>
        {
            var c = new PixelCanvas(20, 16);
            c.Ellipse(10f, 6.5f, 9f, 6f, H("4f4a58")).Ellipse(9f, 8f, 7.5f, 5f, H("6d6878")).Ellipse(7f, 10f, 3f, 2f, H("948fa0"));
            var rnd = new System.Random(4);
            for (int i = 0; i < 7; i++)
            {
                int x = 3 + rnd.Next(14), y = 3 + rnd.Next(9);
                c.Rect(x, y, 2, 1, H("c46a3a")).Set(x, y + 1, H("e08a50"));
            }
            return c.Outline(Ink).ToSprite("Filon de fer", new Vector2(0.5f, 0.05f));
        });

        /// <summary>Un amas de cristaux d'esprit.</summary>
        public static Sprite Crystal() => Cached("cristal", () =>
        {
            var c = new PixelCanvas(16, 22);
            Color32 a = H("6d7cf0"), b = H("8fb0ff"), d = H("4a54b8"), w = H("e3ecff");
            c.Ellipse(8f, 2f, 6f, 2f, H("3a3448"));
            c.Rect(6, 2, 4, 16, a).Rect(7, 18, 2, 3, a).Rect(7, 4, 1, 13, w);
            c.Rect(2, 2, 3, 9, b).Rect(3, 11, 1, 3, b).Rect(3, 4, 1, 6, w);
            c.Rect(11, 2, 3, 11, d).Rect(12, 13, 1, 3, d).Rect(11, 5, 1, 6, b);
            return c.Outline(H("221c3a")).ToSprite("Cristal d'esprit", new Vector2(0.5f, 0f));
        });

        /// <summary>Le tourbillon de lumière sous l'arche du Transporteur réveillé.</summary>
        public static Sprite Vortex() => Cached("vortex", () =>
        {
            var c = new PixelCanvas(20, 26);
            c.Ellipse(10f, 13f, 9f, 12f, new Color32(80, 140, 255, 150));
            c.Ellipse(10f, 13f, 7f, 10f, new Color32(120, 200, 255, 190));
            c.Ellipse(9f, 14f, 4.5f, 7f, new Color32(190, 235, 255, 220));
            c.Ellipse(10f, 13f, 2f, 3f, new Color32(255, 255, 255, 255));
            return c.ToSprite("Tourbillon", new Vector2(0.5f, 0f));
        });

        /// <summary>Allume (ou éteint) le tourbillon et la lumière du Transporteur.</summary>
        public static void SetTransporterGlow(Transform gate, bool awake)
        {
            var old = gate.Find("Tourbillon");
            if (old != null) UnityEngine.Object.Destroy(old.gameObject);
            if (!awake) return;
            var sr = VillageGame.Instance.CreateSprite("Tourbillon", Vortex(), gate.position + new Vector3(0f, 0.1f, 0f), gate, 0, lit: false);
            sr.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            var l = sr.gameObject.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = new Color(0.5f, 0.8f, 1f);
            l.pointLightOuterRadius = 4.5f;
            l.intensity = 1.1f;
            sr.gameObject.AddComponent<Pulse>();
        }
    }

    // ====================================================================== Objets de l'histoire

    /// <summary>Quelque chose à réparer en apportant des matériaux (maison en ruine, torii brisé, forge…).</summary>
    public class Repairable : MonoBehaviour, IInteractable
    {
        public string label;
        public Cost[] cost;
        public Action<PlayerInteractor> onRepaired;
        public bool repaired;
        /// <summary>Raison qui empêche la réparation pour l'instant (null = on peut réparer).</summary>
        public Func<string> blocked;
        /// <summary>Pour les maisons : on peut aussi entrer visiter la ruine.</summary>
        public Action<PlayerInteractor> enter;

        public string Hint(PlayerInteractor p)
        {
            if (repaired) return null;
            if (enter != null)
                return blocked != null && blocked() != null ? $"Entrer : {label} (en ruine)" : $"Entrer ou réparer : {label}";
            if (blocked != null && blocked() != null) return $"{Capitalize(label)} (en ruine)";
            return p.Inventory.CanAfford(cost)
                ? $"Réparer {label} ({StoryWorld.CostText(cost)})"
                : $"{Capitalize(label)} est en ruine : il faut {StoryWorld.CostText(cost)}";
        }

        public bool Interact(PlayerInteractor p)
        {
            if (repaired) return false;
            var why = blocked?.Invoke();
            if (enter != null)
            {
                if (why != null || ShopUI.Instance == null) { enter(p); return true; }
                ShopUI.Instance.Open(Capitalize(label), new List<ShopUI.Entry>
                {
                    new ShopUI.Entry { label = () => $"Réparer ({StoryWorld.CostText(cost)})" + (p.Inventory.CanAfford(cost) ? "" : "\n<size=22>il manque : " + p.Inventory.MissingText(cost) + "</size>"),
                        onClick = () => { if (Repair(p)) ShopUI.Instance.Close(); } },
                    new ShopUI.Entry { label = () => "Entrer visiter", onClick = () => { ShopUI.Instance.Close(); enter(p); } },
                });
                return true;
            }
            if (why != null) { HUD.Instance?.Toast(why, 4f); return false; }
            if (!p.Inventory.Pay(cost))
            {
                HUD.Instance?.Toast("Il manque : " + p.Inventory.MissingText(cost), 3f);
                return false;
            }
            return Done(p);
        }

        bool Repair(PlayerInteractor p)
        {
            if (repaired) return false;
            var why = blocked?.Invoke();
            if (why != null) { HUD.Instance?.Toast(why, 4f); return false; }
            if (!p.Inventory.Pay(cost)) { HUD.Instance?.Toast("Il manque : " + p.Inventory.MissingText(cost), 3f); return false; }
            return Done(p);
        }

        bool Done(PlayerInteractor p)
        {
            repaired = true;
            AudioManager.Play(Sfx.Build);
            onRepaired?.Invoke(p);
            return true;
        }

        public static string Capitalize(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);
    }

    /// <summary>Un objet de l'histoire avec lequel on peut interagir (tableau, tombe, stèle, coffre, escalier…).</summary>
    public class StoryProp : MonoBehaviour, IInteractable
    {
        public Func<PlayerInteractor, string> hint;
        public Func<PlayerInteractor, bool> use;

        public string Hint(PlayerInteractor p) => hint?.Invoke(p);
        public bool Interact(PlayerInteractor p) => use != null && use(p);
    }

    /// <summary>Un tas de décombres : deux coups pour le déblayer, il donne du bois et de la pierre.</summary>
    public class Debris : MonoBehaviour, IInteractable
    {
        public int index;
        public Action<Debris> onCleared;
        int hits;
        bool cleared;

        public string Hint(PlayerInteractor p) => cleared ? null : "Déblayer les décombres";

        public bool Interact(PlayerInteractor p)
        {
            if (cleared) return false;
            hits++;
            AudioManager.Play(hits % 2 == 0 ? Sfx.Stone : Sfx.Chop);
            StartCoroutine(Shake());
            if (hits < 2) return true;

            cleared = true;
            p.Inventory.Add(ItemId.Bois, 2);
            p.Inventory.Add(ItemId.Pierre, 1);
            AudioManager.Play(Sfx.Pickup);
            HUD.Instance?.Toast("Décombres déblayés : +2 Bois  +1 Pierre");
            onCleared?.Invoke(this);
            StartCoroutine(FadeAway());
            return true;
        }

        IEnumerator Shake()
        {
            var start = transform.position;
            for (float t = 0f; t < 0.15f; t += Time.deltaTime)
            {
                transform.position = start + new Vector3(Mathf.Sin(t * 90f) * 0.05f, 0f, 0f);
                yield return null;
            }
            transform.position = start;
        }

        IEnumerator FadeAway()
        {
            foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
            var sr = GetComponent<SpriteRenderer>();
            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                if (sr != null) sr.color = new Color(1f, 1f, 1f, 1f - t / 0.4f);
                yield return null;
            }
            Destroy(gameObject);
        }
    }

    /// <summary>Fait doucement "respirer" une lumière (tourbillon, cristaux…).</summary>
    public class Pulse : MonoBehaviour
    {
        Light2D l;
        float baseIntensity;
        void Start() { l = GetComponent<Light2D>(); if (l != null) baseIntensity = l.intensity; }
        void Update() { if (l != null) l.intensity = baseIntensity * (0.8f + 0.2f * Mathf.Sin(Time.time * 3f)); }
    }

    // ====================================================================== Pluie

    /// <summary>La pluie de la tempête : des gouttes qui tombent en biais devant la caméra.</summary>
    public class RainFX : MonoBehaviour
    {
        const int Max = 220;
        readonly List<SpriteRenderer> drops = new List<SpriteRenderer>();
        Camera cam;

        /// <summary>0 = pas de pluie, 1 = tempête.</summary>
        public float intensity;
        float shown;

        void Start()
        {
            cam = Camera.main;
            var sprite = StoryWorld.RainDrop();
            for (int i = 0; i < Max; i++)
            {
                var sr = VillageGame.Instance.CreateSprite("Goutte", sprite, Vector3.zero, transform, 500, lit: false);
                sr.enabled = false;
                drops.Add(sr);
            }
        }

        void Update()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            shown = Mathf.MoveTowards(shown, intensity, Time.deltaTime * 0.4f);
            int active = Plus.P.Outside ? Mathf.RoundToInt(Max * shown) : 0; // pas de pluie sous un toit ni sous terre
            float halfH = cam.orthographicSize + 1f, halfW = halfH * cam.aspect + 2f;
            Vector2 c = cam.transform.position;
            Vector2 vel = new Vector2(-3f, -15f);

            for (int i = 0; i < drops.Count; i++)
            {
                var d = drops[i];
                bool on = i < active;
                if (!on) { d.enabled = false; continue; }
                if (!d.enabled) { d.enabled = true; d.transform.position = c + new Vector2(UnityEngine.Random.Range(-halfW, halfW), UnityEngine.Random.Range(-halfH, halfH)); }
                Vector2 p = (Vector2)d.transform.position + vel * Time.deltaTime * (0.8f + (i % 5) * 0.08f);
                if (p.y < c.y - halfH || p.x < c.x - halfW || p.x > c.x + halfW || p.y > c.y + halfH + 1f)
                    p = c + new Vector2(UnityEngine.Random.Range(-halfW, halfW + 3f), halfH);
                d.transform.position = p;
                d.transform.rotation = Quaternion.Euler(0f, 0f, -11f);
            }
        }
    }
}
