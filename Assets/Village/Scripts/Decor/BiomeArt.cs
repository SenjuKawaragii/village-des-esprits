using System;
using System.Collections.Generic;
using UnityEngine;

namespace Village.Decor
{
    /// <summary>Les dessins des biomes : les tuiles du sol (avec leurs bords découpés) et ce qui pousse dessus.</summary>
    public static class BiomeArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static Color32 H(string hex) => PixelCanvas.Hex(hex);
        static string[] C(string a, string b, string c) => new[] { a, b, c };
        static readonly Vector2 Foot = new Vector2(0.5f, 0.05f);

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }

        // ------------------------------------------------------------------ Le sol

        /// <summary>Par sol : 4 tuiles pleines, puis 14 tuiles de bord (une par combinaison de coins, 1 à 14).</summary>
        public const int PerGround = 18, Kinds = 24, Size = 18; // 16 pixels + 1 de marge tout autour
        public const int AtlasW = PerGround * Size, AtlasH = Kinds * Size;

        // normale, foncée, claire, bord
        static readonly string[][] Palette =
        {
            null,
            new[] { "4aa3cf", "3f93c2", "8fd6ec", "d8f4fa" }, // mer
            new[] { "4f6a4a", "445c42", "7d9a5e", "39492f" }, // vase
            new[] { "f0692a", "d8461e", "ffc24a", "5a1a14" }, // lave
            new[] { "a9d6ee", "98c8e6", "e2f6ff", "7fb0d4" }, // glace
            new[] { "ecd7a0", "e0c88c", "f8e9c0", "cdb077" }, // plage
            new[] { "e3b568", "d6a455", "f2cc86", "bd8944" }, // sable
            new[] { "5a4c52", "4d4047", "776870", "382c33" }, // cendre
            new[] { "6f7f4a", "627142", "8d9c5c", "4c5834" }, // marais
            new[] { "4f9a44", "43893c", "72b952", "33692f" }, // jungle
            new[] { "cf8f45", "bf7a3a", "e6b058", "96582c" }, // automne
            new[] { "6a6aa0", "5d5c90", "8f8cc4", "47466f" }, // mousse
            new[] { "e4edf6", "d3e0ee", "ffffff", "a9bfd6" }, // neige
            new[] { "c9a06a", "b98e5a", "dcb984", "94683f" }, // chemin
            new[] { "c79a52", "a87a3a", "e0b46a", "8a6030" }, // sables mouvants
            new[] { "6fb04e", "5f9c42", "9ccf6c", "4a7f34" }, // prairie
            new[] { "c9b25a", "b39c48", "e2cf7e", "8f7a36" }, // savane
            new[] { "3f5a46", "34503c", "dce8ea", "2a4030" }, // aiguilles de pin (et un peu de neige)
            new[] { "7cb85a", "6aa44c", "f4b4c8", "4f8a3a" }, // pétales de cerisier
            new[] { "c0603a", "a8502f", "dc8456", "84391f" }, // ocre du canyon
            new[] { "8a8580", "77726e", "aaa59e", "5c5854" }, // éboulis
            new[] { "6a625c", "4e4844", "8c847c", "3a3430" }, // roche (sommets)
            new[] { "5fa8b8", "4f96a8", "9ad4dc", "3f7f8c" }, // haut-fond (eau peu profonde)
            new[] { "a27850", "7c5438", "c49a6a", "5a3a28" }, // pont de planches
        };

        static int Hash(int x, int y) { unchecked { int h = x * 374761393 + y * 668265263; h = (h ^ (h >> 13)) * 1274126177; return (h ^ (h >> 16)) & 0x7fffffff; } }

        static Color32[][] tones;
        static Color32[][] Tones => tones ??= System.Array.ConvertAll(Palette, p => p == null ? null : System.Array.ConvertAll(p, H));

        static Color32 Texel(int kind, int x, int y, int variant)
        {
            var p = Tones[kind];
            var g = (Ground)kind;
            int seed = kind * 1000 + variant * 37, h = Hash(x + seed, y * 3 + seed) % 100;
            if (g == Ground.Pont) // des planches en travers, avec leurs clous
            {
                if (y % 4 == 0) return p[1];
                if ((x == 2 || x == 13) && y % 4 == 2) return p[3];
                return h < 6 ? p[2] : p[0];
            }
            if (g == Ground.Roche) // de gros blocs fendus
            {
                int bx = (x + (y / 6 % 2) * 4) % 8, by = y % 6;
                if (by == 0 || bx == 0) return p[1];
                if (by == 1 || bx == 1) return p[2];
                return h < 10 ? p[1] : p[0];
            }
            if (g == Ground.Mer || g == Ground.Vase || g == Ground.Lave || g == Ground.Hautfond)
            {
                // Des petites vagues couchées
                for (int i = 0; i < 2; i++)
                {
                    int wx = 2 + Hash(seed, i) % 8, wy = 2 + Hash(i, seed) % 5 + i * 7;
                    if (y == wy && x >= wx && x < wx + 5 || y == wy - 1 && (x == wx - 1 || x == wx + 5)) return p[2];
                }
                return h < 5 ? p[1] : p[0];
            }
            if (g == Ground.Mouvant) // des anneaux qui tournent vers le centre
            {
                float dx = x - 7.5f, dy = y - 7.5f, r = Mathf.Sqrt(dx * dx + dy * dy) + Mathf.Atan2(dy, dx) * 1.1f + variant;
                return Mathf.Repeat(r, 4f) < 1f ? p[1] : h > 93 ? p[2] : p[0];
            }
            if (g == Ground.Glace) return (x + y * 2 + variant * 5) % 23 == 0 && h < 70 ? p[2] : h < 8 ? p[1] : p[0];
            if (g == Ground.Sable || g == Ground.Plage || g == Ground.Ocre)
            {
                int wave = (y + Mathf.RoundToInt(Mathf.Sin((x + variant * 4) * 0.39f) * 1.5f) + variant * 3) % 8;
                return wave == 0 && h < 62 && g != Ground.Plage ? p[1] : h < 4 ? p[1] : h > 95 ? p[2] : p[0];
            }
            // Herbes, feuilles, cailloux : de petites touffes de deux ou trois pixels
            for (int i = 0; i < 5; i++)
            {
                int tx = 1 + Hash(seed + i, 11) % 13, ty = 1 + Hash(17, seed + i) % 13, tone = i < 3 ? 1 : 2;
                if (y == ty && (x == tx || x == tx + 1) || y == ty + 1 && (x == tx + (i & 1) || g == Ground.Automne && x == tx)) return p[tone];
            }
            return h < 4 ? p[1] : p[0];
        }

        /// <summary>La grande image de toutes les tuiles. Coins : 1 = bas gauche, 2 = bas droite, 4 = haut gauche, 8 = haut droite.</summary>
        public static Color32[] Atlas()
        {
            var px = new Color32[AtlasW * AtlasH];
            for (int kind = 1; kind < Kinds; kind++)
                for (int t = 0; t < PerGround; t++)
                {
                    int mask = t < 4 ? 15 : t - 3, variant = t < 4 ? t : t % 4;
                    for (int oy = 0; oy < Size; oy++)
                        for (int ox = 0; ox < Size; ox++)
                        {
                            int x = Mathf.Clamp(ox - 1, 0, 15), y = Mathf.Clamp(oy - 1, 0, 15);
                            Color32 col = Texel(kind, x, y, variant);
                            if (mask != 15)
                            {
                                float v = Cover(mask, x, y, kind);
                                if (v < 0.5f) col = default;
                                else if (v < 0.62f) col = Tones[kind][3];
                            }
                            px[(kind * Size + oy) * AtlasW + t * Size + ox] = col;
                        }
                }
            return px;
        }

        static float Cover(int mask, int x, int y, int kind)
        {
            float u = (x + 0.5f) / 16f, v = (y + 0.5f) / 16f;
            float a = mask & 1, b = (mask >> 1) & 1, c = (mask >> 2) & 1, d = (mask >> 3) & 1;
            float f = (a * (1f - u) + b * u) * (1f - v) + (c * (1f - u) + d * u) * v;
            float calm = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v)) * 2f; // les bords des tuiles se raccordent
            return f + (Mathf.Sin(x * 1.1f + kind) * 0.08f + Mathf.Sin(y * 1.3f + kind * 2f) * 0.08f) * calm * 1.6f;
        }

        // ------------------------------------------------------------------ Ce qui pousse

        static readonly string[] Bark = { "5a3a28", "7c5438", "a27850" };

        /// <summary>Un palmier penché, avec ses noix de coco.</summary>
        public static Sprite Palm(int v) => Cached("palmier_" + v, () =>
        {
            var s = new SoftCanvas(46, 56, "2a2018");
            float top = v == 0 ? 27f : 19f, foot = v == 0 ? 18f : 27f;
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f, b = (i + 1) / 6f;
                s.Shape(SoftCanvas.Limb(Mathf.Lerp(foot, top, a * a), 2f + a * 34f, Mathf.Lerp(foot, top, b * b), 2f + b * 34f, 3.2f - a * 1.2f, 2.6f - b * 0.9f), C("7a5534", "a87c4c", "d0a86c"));
            }
            foreach (var (dx, dy) in new[] { (-18f, -8f), (18f, -7f), (-19f, 3f), (19f, 4f), (-10f, 12f), (11f, 13f) })
            {
                float mx = top + dx * 0.55f, my = 40f + dy * 0.4f + 5f;
                s.Shape(SoftCanvas.Limb(top, 38f, mx, my, 2.4f, 3.4f), C("2f7a3c", "4a9e48", "8acb5c")).Shape(SoftCanvas.Limb(mx, my, top + dx, 38f + dy, 3.4f, 0.8f), C("2f7a3c", "4a9e48", "8acb5c"));
            }
            s.Shape(SoftCanvas.Ball(top - 3f, 36f, 2.6f, 2.6f), C("5a3420", "7c4a2c", "a87048")).Shape(SoftCanvas.Ball(top + 3f, 35f, 2.6f, 2.6f), C("5a3420", "7c4a2c", "a87048"));
            return s.c.ToSprite("Palmier", Foot);
        });

        public static Sprite Cactus(int v) => Cached("cactus_" + v, () =>
        {
            var s = new SoftCanvas(30, 38, "1c2c20");
            var g = C("2f7048", "479460", "7cc07c");
            if (v == 2) // un cactus boule, en fleur
            {
                s.Shape(SoftCanvas.Ball(15f, 9f, 10f, 8.6f), g, true, (x, y) => Mathf.Abs(Mathf.Sin(x * 0.9f)) < 0.2f ? C("27603c", "2f7048", "479460") : null);
                s.Shape(SoftCanvas.Ball(15f, 18f, 3.6f, 2.8f), C("c83a6a", "f0608a", "ffc0d0"));
                return s.c.ToSprite("Cactus boule", Foot);
            }
            s.Shape(SoftCanvas.Limb(7f, 15f, 14f, 13f, 2.4f, 2.4f), g).Shape(SoftCanvas.Limb(7f, 15f, 6.5f, 23f, 2.6f, 2.4f), g);
            if (v == 0) s.Shape(SoftCanvas.Limb(23f, 19f, 16f, 17f, 2.4f, 2.4f), g).Shape(SoftCanvas.Limb(23f, 19f, 23.5f, 28f, 2.6f, 2.2f), g);
            s.Shape(SoftCanvas.Limb(15f, 3f, 15f, 31f, 4.4f, 4f), g, true, (x, y) => Mathf.Abs(x - 15f) > 1.4f && Mathf.Abs(x - 15f) < 2.1f ? C("27603c", "2f7048", "479460") : null);
            s.Dot(14f, 35f, 3, 2, "f0608a").Dot(15f, 36f, 1, 1, "ffe08a");
            return s.c.ToSprite("Cactus", Foot);
        });

        /// <summary>Un champignon haut comme une maison (0 rouge, 1 bleu, 2 violet).</summary>
        public static Sprite Mushroom(int v) => Cached("champignon_" + v, () =>
        {
            var s = new SoftCanvas(46, 50, "241a38");
            var hat = v == 0 ? C("a82c40", "dc4c54", "ff8f80") : v == 1 ? C("2a6ca0", "48a4cc", "9ce4ee") : C("6a3c9c", "9a62cc", "d4a4f4");
            s.Shape(SoftCanvas.Limb(23f, 3f, 22f, 26f, 6f, 4.4f), C("b0a08c", "dccfb8", "fbf3e2"));
            s.Shape((x, y) => Mathf.Max(SoftCanvas.Ball(22.5f, 26f, 20f, 18f)(x, y), 24f - y), hat);
            s.Shape((x, y) => Mathf.Max(SoftCanvas.Ball(22.5f, 25f, 19f, 4f)(x, y), y - 25f), C("a0907c", "c8b8a0", "e8dcc8"));
            foreach (var (x, y, r) in new[] { (12f, 31f, 2.6f), (23f, 38f, 3.2f), (33f, 31f, 2.8f), (19f, 29f, 1.6f), (30f, 38f, 1.5f) }) s.Shape(SoftCanvas.Ball(x, y, r, r), C("e0d4c0", "fff6e4", "ffffff"), false);
            return s.c.ToSprite("Champignon géant", Foot);
        });

        /// <summary>De petits champignons, au ras du sol.</summary>
        public static Sprite SmallMushrooms(int v) => Cached("petits_champignons_" + v, () =>
        {
            var s = new SoftCanvas(20, 14, "241a38");
            var hat = v % 3 == 0 ? C("a82c40", "dc4c54", "ff8f80") : v % 3 == 1 ? C("2a8c90", "54d0c8", "c4fff0") : C("9a6a2c", "d89c4c", "ffd890");
            foreach (var (x, h, r) in new[] { (5f, 5f, 3f), (14f, 4f, 2.6f), (10f, 8f, 3.6f) })
                s.Shape(SoftCanvas.Limb(x, 1f, x, h, 1.1f, 1.1f), C("b0a08c", "dccfb8", "fbf3e2")).Shape((px, py) => Mathf.Max(SoftCanvas.Ball(x, h, r, r)(px, py), h - 0.4f - py), hat);
            return s.c.ToSprite("Petits champignons", Foot);
        });

        /// <summary>Un saule des marais, aux longues branches qui pendent.</summary>
        public static Sprite Willow(int v) => Cached("saule_" + v, () =>
        {
            var s = new SoftCanvas(52, 52, "1e2418");
            s.Shape(SoftCanvas.Limb(26f, 2f, v == 0 ? 24f : 28f, 28f, 4.6f, 3.2f), C("4a4030", "685a40", "8c7c58"));
            var leaf = C("4c6a3a", "6c8c48", "9cb464");
            s.Shape(SoftCanvas.Ball(26f, 37f, 21f, 12f), leaf);
            for (int i = 0; i < 9; i++)
            {
                float x = 6f + i * 5f, len = 12f + (i * 7 + v * 5) % 9 - Mathf.Abs(i - 4) * 0.6f;
                if (Mathf.Abs(x - 26f) < 5f) len *= 0.45f;
                s.Shape(SoftCanvas.Limb(x, 35f, x + Mathf.Sin(i * 2f) * 1.4f, 35f - len, 3.2f, 1.6f), i % 2 == 0 ? leaf : C("425e34", "5c7a40", "86a256"), true);
            }
            s.Shape(SoftCanvas.Ball(25f, 41f, 15f, 7f), leaf, false);
            return s.c.ToSprite("Saule des marais", Foot);
        });

        /// <summary>Un géant de la jungle : racines, lianes et trois étages de feuilles.</summary>
        public static Sprite JungleTree(int v) => Cached("jungle_" + v, () =>
        {
            var s = new SoftCanvas(58, 68, "14261c");
            float x0 = 29f;
            foreach (float r in new[] { -11f, 10f, -5f, 5f }) s.Shape(SoftCanvas.Limb(x0 + r, 2f, x0 + r * 0.2f, 15f, 1.8f, 3.4f), Bark);
            s.Shape(SoftCanvas.Limb(x0, 4f, x0, 42f, 5f, 4f), Bark);
            var a = C("1f6a3a", "2f8a44", "5cb450"); var b = C("26784a", "3ca056", "7ccc5e");
            foreach (var (x, y, rx, ry, k) in new[] { (15f, 37f, 13f, 9f, 0), (43f, 38f, 13f, 9f, 0), (29f, 43f, 17f, 11f, 1), (19f, 51f, 12f, 8f, 1), (40f, 52f, 12f, 8f, 1), (29f, 58f, 13f, 8f, 1) })
                s.Shape(SoftCanvas.Ball(x, y, rx, ry), k == 0 ? a : b);
            foreach (float x in v == 0 ? new[] { 11f, 46f } : new[] { 16f, 42f, 49f }) s.Shape(SoftCanvas.Limb(x, 33f, x + 1f, 20f, 0.9f, 0.9f), C("2f7a3c", "4a9e48", "8acb5c"));
            if (v == 1) s.Dot(20f, 45f, 3, 3, "ff8a5a").Dot(38f, 41f, 3, 3, "ffcf5a").Dot(33f, 56f, 2, 2, "ff8a5a");
            return s.c.ToSprite("Arbre géant", Foot);
        });

        public static Sprite Maple(int v) => Cached("erable_" + v, () =>
        {
            var s = new SoftCanvas(48, 52, "3a1a18");
            s.Shape(SoftCanvas.Limb(24f, 2f, 23f, 26f, 4f, 3f), Bark).Shape(SoftCanvas.Limb(23f, 18f, 12f, 28f, 2f, 1.4f), Bark).Shape(SoftCanvas.Limb(23f, 18f, 35f, 28f, 2f, 1.4f), Bark);
            var a = v == 0 ? C("a03028", "d04c34", "f48a50") : v == 1 ? C("b8602c", "e48c38", "ffc45c") : C("b88a2c", "e4b840", "ffe88a");
            foreach (var (x, y, rx, ry) in new[] { (12f, 29f, 11f, 8f), (36f, 29f, 11f, 8f), (24f, 32f, 14f, 10f), (17f, 40f, 11f, 8f), (32f, 40f, 11f, 8f), (24f, 45f, 9f, 6f) }) s.Shape(SoftCanvas.Ball(x, y, rx, ry), a);
            for (int i = 0; i < 9; i++) s.Dot(6f + i * 37 % 37, 26f + i * 11 % 20, 2, 1, a[2]);
            return s.c.ToSprite("Érable", Foot);
        });

        /// <summary>Un rocher à la couleur du pays : 0 grès, 1 gris, 2 charbon, 3 pépites d'or, 4 minerai de fer, 5 cristal.</summary>
        public static Sprite Rock(int v) => Cached("rocher_" + v, () =>
        {
            var s = new SoftCanvas(28, 24, v == 2 ? "140c12" : "2c2430");
            var c = v == 0 || v == 3 ? C("a86a3c", "cf9458", "f0c084") : v == 2 ? C("2a2228", "443840", "6c5c64") : C("6a6674", "908c9a", "bcb8c4");
            s.Shape(SoftCanvas.Box(11f, 8f, 10f, 8f, 5f), c).Shape(SoftCanvas.Box(19f, 6f, 8f, 6f, 4f), c);
            string dot = v == 2 ? "140c12" : v == 3 ? "ffd45a" : v == 4 ? "e0905c" : null;
            if (dot != null) foreach (var (x, y) in new[] { (7f, 10f), (13f, 12f), (10f, 5f), (19f, 7f), (22f, 4f) }) s.Dot(x, y, 2, 2, dot).Dot(x, y + 1f, 1, 1, v == 2 ? "8c7c88" : "fff3c0");
            if (v == 5) foreach (var (x, h, r) in new[] { (8f, 17f, 2.6f), (15f, 22f, 3.4f), (21f, 15f, 2.4f) }) s.Shape(SoftCanvas.Tri(x - r, 8f, x, h, x + r, 8f), C("5a5ac8", "9a9af8", "e8e4ff"));
            return s.c.ToSprite("Rocher", Foot);
        });

        public static Sprite Fern(int v) => Cached("fougere_" + v, () =>
        {
            var s = new SoftCanvas(26, 16, "14261c");
            var g = v == 0 ? C("2f7a3c", "4a9e48", "8acb5c") : v == 1 ? C("8a6a34", "b89048", "e0c070") : C("4c6a3a", "6c8c48", "9cb464");
            foreach (var (x, y) in new[] { (3f, 6f), (23f, 7f), (7f, 12f), (19f, 13f), (13f, 14f) }) s.Shape(SoftCanvas.Limb(13f, 2f, x, y, 1.9f, 0.5f), g);
            return s.c.ToSprite("Fougère", Foot);
        });

        /// <summary>Coquillage, étoile de mer ou galets.</summary>
        public static Sprite Shell(int v) => Cached("coquillage_" + v, () =>
        {
            var s = new SoftCanvas(14, 12, "5a3a30");
            if (v == 0) s.Shape(SoftCanvas.Ball(7f, 5f, 5.4f, 4.6f), C("d89080", "f8c0a8", "fff0e0"), true, (x, y) => Mathf.Abs(Mathf.Sin(x * 1.4f)) < 0.25f ? C("c07868", "d89080", "e8a890") : null);
            else if (v == 1) for (int i = 0; i < 5; i++) { float a = i * 1.2566f + 1.57f; s.Shape(SoftCanvas.Limb(7f, 6f, 7f + Mathf.Cos(a) * 4.6f, 6f + Mathf.Sin(a) * 4.6f, 1.7f, 0.8f), C("d86038", "f88c50", "ffc890"), i < 5); }
            else s.Shape(SoftCanvas.Ball(4f, 3f, 3f, 2.4f), C("8a8498", "b0aabc", "d8d4e0")).Shape(SoftCanvas.Ball(10f, 4f, 3.4f, 2.8f), C("9a8a80", "c4b4a4", "e8dccc"));
            return s.c.ToSprite("Coquillage", Foot);
        });

        /// <summary>De vieux os blanchis par le soleil.</summary>
        public static Sprite Bones() => Cached("os", () =>
        {
            var s = new SoftCanvas(34, 18, "5a4634");
            var b = C("c4b498", "ece0c8", "fffaf0");
            for (int i = 0; i < 4; i++) s.Shape(SoftCanvas.Limb(14f + i * 4.6f, 2f, 15f + i * 4.6f, 13f - i, 1.2f, 0.9f), b);
            s.Shape(SoftCanvas.Limb(11f, 12f, 31f, 10f, 1.3f, 1f), b).Shape(SoftCanvas.Ball(7f, 8f, 6f, 5f), b).Dot(4f, 8f, 2, 2, "5a4634").Dot(8f, 8f, 2, 2, "5a4634");
            return s.c.ToSprite("Vieux os", Foot);
        });

        /// <summary>Un fanion de course, rouge (à atteindre) ou vert (passé).</summary>
        public static Sprite RaceFlag(bool done) => Cached("fanion_" + done, () =>
        {
            var c = new PixelCanvas(16, 26);
            c.Rect(3, 0, 2, 24, H("8a5a36")).Rect(5, 13, 10, 10, H(done ? "5ab85a" : "e0483e")).Rect(5, 20, 10, 2, H(done ? "a8f08a" : "ff9a7a")).Rect(12, 16, 3, 3, default);
            return c.Outline(H("24161e")).ToSprite("Fanion", new Vector2(0.28f, 0f));
        });
    }
}
