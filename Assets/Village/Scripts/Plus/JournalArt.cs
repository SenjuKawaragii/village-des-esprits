using System;
using System.Collections.Generic;
using UnityEngine;

namespace Village.Plus
{
    /// <summary>Les dessins du journal : l'arbre de compétences et ses icônes. Et le coffre laqué des épées.</summary>
    public static class JournalArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Color32 Ink = PixelCanvas.Hex("1b1626");
        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }

        // ------------------------------------------------------------------ L'arbre (172 x 162 pixels, affiché 5 fois plus grand)

        public const int TreeW = 172, TreeH = 162;
        static readonly int[] NodeY = { 56, 97, 138 };
        static readonly int[,] NodeX = { { 30, 24, 22 }, { 67, 65, 65 }, { 105, 107, 107 }, { 142, 148, 150 } };
        /// <summary>La place d'une compétence dans l'arbre, en pixels du dessin (branche 0 à 3, étage 0 à 2).</summary>
        public static Vector2Int Node(int branch, int tier) => new Vector2Int(NodeX[branch, tier], NodeY[tier]);

        static void Branch(PixelCanvas c, float x0, float y0, float x1, float y1, float w0, float w1)
        {
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i <= 60; i++)
                {
                    float k = i / 60f, w = Mathf.Lerp(w0, w1, k);
                    float x = Mathf.Lerp(x0, x1, k) + Mathf.Sin(k * Mathf.PI) * (x1 > x0 ? 2.5f : -2.5f), y = Mathf.Lerp(y0, y1, k);
                    if (pass == 0) c.Ellipse(x, y, w, w, H("6a4630"));
                    else c.Ellipse(x - w * 0.35f, y, w * 0.45f, w * 0.6f, H("94653f"));
                }
        }

        /// <summary>L'arbre. « bloom » : chaque bit est une compétence apprise, ses fleurs s'ouvrent (bit = branche * 3 + étage).</summary>
        public static Sprite Tree(int bloom) => Cached("arbre_" + bloom, () =>
        {
            var c = new PixelCanvas(TreeW, TreeH);
            for (int y = 0; y < TreeH; y++) c.Rect(0, y, TreeW, 1, Color32.Lerp(H("3a2c54"), H("141026"), y / (float)TreeH));
            var rnd = new System.Random(5);
            for (int i = 0; i < 46; i++) c.Set(rnd.Next(TreeW), 40 + rnd.Next(TreeH - 40), H(i % 3 == 0 ? "fff1b0" : "6a5c94"));
            c.Ellipse(30f, 0f, 70f, 14f, H("233a3a")).Ellipse(140f, 0f, 64f, 17f, H("1e3234")).Ellipse(86f, 0f, 60f, 12f, H("2f5246"));

            Branch(c, 86f, 4f, 86f, 34f, 8f, 5.5f);
            foreach (int r in new[] { -14, 14 }) Branch(c, 86f, 6f, 86f + r, 2f, 4f, 1.5f);
            for (int b = 0; b < 4; b++)
            {
                Vector2Int a = Node(b, 0), d = Node(b, 1), e = Node(b, 2);
                Branch(c, 86f, 30f, a.x, a.y, 4.6f, 3f);
                Branch(c, a.x, a.y, d.x, d.y, 3f, 2.2f);
                Branch(c, d.x, d.y, e.x, e.y, 2.2f, 1.5f);
            }
            string[][] petals = { new[] { "a8324a", "e2607a", "ffb0c0" }, new[] { "c05a86", "f08cb0", "ffd6e6" }, new[] { "3f7ab0", "7cc0f0", "d6f0ff" }, new[] { "4a8a3c", "8ccc5c", "e0f8b0" } };
            for (int b = 0; b < 4; b++)
                for (int t = 0; t < 3; t++)
                {
                    var n = Node(b, t);
                    bool open = (bloom & (1 << (b * 3 + t))) != 0;
                    for (int i = 0; i < (open ? 26 : 8); i++)
                    {
                        double ang = rnd.NextDouble() * Math.PI * 2;
                        float dist = 8f + (float)rnd.NextDouble() * (open ? 7f : 4f);
                        float x = n.x + (float)Math.Cos(ang) * dist, y = n.y + (float)Math.Sin(ang) * dist * 0.85f;
                        if (!open) { c.Ellipse(x, y, 1.5f, 1.5f, H("5c5280")); continue; }
                        c.Ellipse(x, y, 3f, 2.8f, H(petals[b][0])).Ellipse(x - 0.4f, y + 0.6f, 2.2f, 2f, H(petals[b][1])).Ellipse(x - 0.8f, y + 1.1f, 0.9f, 0.9f, H(petals[b][2]));
                    }
                }
            if (bloom != 0) for (int i = 0; i < 18; i++) c.Rect(rnd.Next(TreeW), 3 + rnd.Next(40), 2, 1, H(petals[i % 4][2]));
            return c.ToSprite("Arbre de compétences", new Vector2(0.5f, 0.5f));
        });

        // ------------------------------------------------------------------ Icônes des compétences

        static void Heart(PixelCanvas c, string dark, string light)
        {
            c.Ellipse(5.5f, 10f, 4f, 3.8f, H(dark)).Ellipse(10.5f, 10f, 4f, 3.8f, H(dark));
            for (int y = 0; y < 8; y++) c.Rect(8 - y, 2 + y, y * 2, 1, H(dark));
            c.Ellipse(5f, 10.8f, 1.8f, 1.6f, H(light));
        }

        public static Sprite SkillIcon(Skill s)
        {
            if (Techniques.Is(s)) return Techniques.Icon(s);
            switch (s)
            {
                case Skill.Force: return Combat.NightArt.BladeIcon(0);
                case Skill.LameVive: return Combat.NightArt.BladeIcon(2);
                case Skill.Peche: return ItemArt.Icon(ItemId.Poisson);
                case Skill.Ames: return ItemArt.Icon(ItemId.AmeYokai);
            }
            return Cached("competence_" + s, () =>
            {
                var c = new PixelCanvas(16, 16);
                switch (s)
                {
                    case Skill.Coeur: Heart(c, "e04a5c", "ffc0c8"); break;
                    case Skill.SecondSouffle: Heart(c, "4fae62", "c8f8c0"); c.Rect(7, 5, 2, 7, H("ffffff")).Rect(5, 8, 6, 2, H("ffffff")); break;
                    case Skill.Garde:
                        c.Rect(3, 7, 10, 7, H("6b7694")).Rect(4, 8, 4, 5, H("c9d2e8"));
                        for (int y = 0; y < 5; y++) c.Rect(7 - y, 2 + y, 2 + y * 2, 1, H("6b7694"));
                        c.Rect(7, 4, 2, 9, H("e0b860")).Rect(5, 9, 6, 2, H("e0b860"));
                        break;
                    case Skill.Dash:
                        foreach (int x in new[] { 1, 5, 9 })
                            for (int y = 0; y < 6; y++)
                            {
                                var col = H(x == 9 ? "ffffff" : x == 5 ? "9fd8ff" : "4f86c0");
                                c.Rect(x + y, 2 + y, 2, 1, col).Rect(x + y, 13 - y, 2, 1, col);
                            }
                        break;
                    case Skill.DoubleCoup: for (int i = 0; i < 11; i++) c.Rect(2 + i, 2 + i, 2, 2, H("ffe39a")).Rect(12 - i, 2 + i, 2, 2, H("ff8a6a")); break;
                    case Skill.Pas: c.Rect(5, 5, 5, 9, H("8a5a30")).Rect(5, 2, 9, 4, H("8a5a30")).Rect(5, 11, 5, 2, H("e0b860")).Rect(5, 2, 9, 1, H("4a2f1c")).Rect(6, 6, 1, 4, H("c08a52")).Rect(1, 9, 3, 1, H("dff6ff")).Rect(1, 6, 3, 1, H("dff6ff")); break;
                    case Skill.Recolte: c.Rect(7, 1, 2, 8, H("2f7d46")).Ellipse(4.5f, 9f, 4f, 3f, H("4fae62")).Ellipse(11.5f, 11f, 4f, 3.4f, H("7cd070")).Ellipse(4f, 9.6f, 1.6f, 1f, H("b8f0a0")).Ellipse(11f, 12f, 1.6f, 1f, H("d8ffc0")); break;
                    default: c.Rect(7, 1, 2, 14, H("ffe39a")).Rect(1, 7, 14, 2, H("ffe39a")).Rect(5, 5, 6, 6, H("ffcf5a")).Rect(6, 6, 4, 4, H("ffffff")).Rect(3, 3, 1, 1, H("9fd8ff")).Rect(12, 12, 1, 1, H("9fd8ff")).Rect(3, 12, 1, 1, H("9fd8ff")).Rect(12, 3, 1, 1, H("9fd8ff")); break;
                }
                return c.Outline(Ink).ToSprite("Compétence", new Vector2(0.5f, 0.5f));
            });
        }

        // ------------------------------------------------------------------ Le coffre d'une épée

        static readonly string[,] Lacquer = { { "7e2418", "b8402c", "f08a5c" }, { "1f4a7c", "3578b4", "8accf4" }, { "6a5214", "a8862a", "f0d470" }, { "4a3a86", "7862c0", "c4b4f8" }, { "3c3a46", "62606e", "a09eae" } };

        /// <summary>Un coffre laqué à la couleur de son épée.</summary>
        public static Sprite SwordChest(int i, bool open) => Cached($"coffre_epee_{i}_{open}", () =>
        {
            Color32 dark = H(Lacquer[i, 0]), mid = H(Lacquer[i, 1]), light = H(Lacquer[i, 2]), gold = H("d9a94a"), goldL = H("ffe39a");
            var c = new PixelCanvas(30, 28);
            c.Rect(2, 1, 26, 11, dark).Rect(2, 3, 26, 8, mid).Rect(2, 10, 26, 1, light);
            foreach (int x in new[] { 2, 25 }) c.Rect(x, 1, 3, 11, gold).Rect(x, 1, 1, 11, goldL);
            if (open)
            {
                c.Rect(2, 12, 26, 6, H("2a1f30")).Rect(4, 12, 22, 3, goldL).Rect(7, 14, 16, 2, H("fff6d0")).Rect(2, 18, 26, 8, dark).Rect(4, 20, 22, 4, H("2a1f30")).Rect(2, 25, 26, 1, light);
                foreach (int x in new[] { 2, 25 }) c.Rect(x, 18, 3, 8, gold);
            }
            else
            {
                c.Rect(2, 12, 26, 5, mid).Rect(3, 17, 24, 2, mid).Rect(5, 19, 20, 1, light).Rect(2, 12, 26, 1, Ink).Rect(3, 17, 24, 1, light);
                foreach (int x in new[] { 2, 25 }) c.Rect(x, 13, 3, 5, gold).Rect(x, 13, 1, 5, goldL);
            }
            c.Rect(12, 7, 6, 8, gold).Rect(12, 13, 6, 1, goldL).Rect(14, 9, 2, 3, Ink);
            return c.Outline(Ink).ToSprite("Coffre d'épée", new Vector2(0.5f, 0.03f));
        });
    }
}
