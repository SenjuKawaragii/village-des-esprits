using System;
using System.Collections.Generic;
using UnityEngine;

namespace Village.Decor
{
    /// <summary>
    /// Les dessins des nouveaux paysages du grand monde (voir BiomeMap et Biomes) :
    /// pin vert (taïga), acacia (savane), palétuvier sur ses racines (mangrove), cerisier en fleurs,
    /// arbre de prairie, et les petites choses au sol (herbes sèches, cailloux, pétales).
    /// </summary>
    public static class WildArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Vector2 Foot = new Vector2(0.5f, 0.05f), Bottom = new Vector2(0.5f, 0f);
        static readonly string[] Bark = { "5a3a28", "7c5438", "a27850" };
        static string[] C(string a, string b, string c) => new[] { a, b, c };
        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }

        /// <summary>Un pin de la taïga, vert sombre, parfois avec un peu de neige.</summary>
        public static Sprite Pine(int v) => Cached("pin_" + v, () =>
        {
            int h = v == 0 ? 56 : 44;
            var s = new SoftCanvas(34, h, "14281c");
            s.Shape(SoftCanvas.Box(17f, 4f, 2.4f, 4f, 0.8f), C("4a3226", "6a4834", "8a6448"));
            int n = v == 0 ? 5 : 4;
            for (int i = 0; i < n; i++)
            {
                float y = 6f + i * 9f, r = 14f - i * 2.6f;
                s.Shape(SoftCanvas.Tri(17f - r, y, 17f, y + 15f, 17f + r, y), C("1f4430", "2f5e40", "4a8058"), true,
                    v == 2 ? (Func<float, float, string[]>)((x, py) => py > y + 9f - Mathf.Abs(x - 17f) * 0.3f ? C("bcd2ea", "e8f2fc", "ffffff") : null) : null);
            }
            return s.c.ToSprite("Pin", Foot);
        });

        /// <summary>Un acacia de la savane : tronc tordu et feuillage plat.</summary>
        public static Sprite Acacia(int v) => Cached("acacia_" + v, () =>
        {
            var s = new SoftCanvas(56, 46, "2a2014");
            float lean = v == 0 ? 4f : -4f;
            s.Shape(SoftCanvas.Limb(28f, 2f, 28f + lean, 24f, 3.4f, 2.4f), Bark);
            s.Shape(SoftCanvas.Limb(28f + lean, 22f, 14f, 32f, 1.8f, 1.2f), Bark).Shape(SoftCanvas.Limb(28f + lean, 22f, 42f, 33f, 1.8f, 1.2f), Bark);
            var leaf = C("4a6a2a", "6a8c38", "98b450");
            s.Shape(SoftCanvas.Ball(28f + lean * 0.5f, 36f, 25f, 6.5f), leaf);
            s.Shape(SoftCanvas.Ball(18f, 39f, 10f, 4f), leaf, false).Shape(SoftCanvas.Ball(38f, 39f, 11f, 4f), leaf, false);
            return s.c.ToSprite("Acacia", Foot);
        });

        /// <summary>Un palétuvier de la mangrove : debout sur ses racines, au-dessus de l'eau.</summary>
        public static Sprite Mangrove(int v) => Cached("paletuvier_" + v, () =>
        {
            var s = new SoftCanvas(48, 50, "14261c");
            var root = C("4a3a2a", "6a5a40", "8c7a58");
            foreach (float r in new[] { -14f, -8f, -2f, 5f, 11f, 15f })
                s.Shape(SoftCanvas.Limb(24f + r, 1f, 24f + r * 0.25f, 14f, 1.2f, 1.6f), root);
            s.Shape(SoftCanvas.Limb(24f, 12f, 24f, 28f, 3f, 2.4f), root);
            var leaf = v == 0 ? C("2a5a30", "3c7a40", "64a456") : C("30623a", "467e48", "70ac5e");
            foreach (var (x, y, rx, ry) in new[] { (14f, 31f, 11f, 8f), (34f, 31f, 11f, 8f), (24f, 37f, 15f, 10f), (24f, 44f, 10f, 5f) }) s.Shape(SoftCanvas.Ball(x, y, rx, ry), leaf);
            return s.c.ToSprite("Palétuvier", Foot);
        });

        /// <summary>Un cerisier en fleurs (rose ou blanc).</summary>
        public static Sprite Cherry(int v) => Cached("cerisier_" + v, () =>
        {
            var s = new SoftCanvas(50, 52, "3a1a28");
            s.Shape(SoftCanvas.Limb(25f, 2f, 24f, 24f, 3.6f, 2.6f), C("3a2428", "5a3a3a", "7a5450"));
            s.Shape(SoftCanvas.Limb(24f, 18f, 12f, 30f, 1.8f, 1.2f), C("3a2428", "5a3a3a", "7a5450")).Shape(SoftCanvas.Limb(24f, 18f, 37f, 29f, 1.8f, 1.2f), C("3a2428", "5a3a3a", "7a5450"));
            var a = v % 2 == 0 ? C("d0708e", "f0a0b8", "ffd4e0") : C("d8b0c0", "f4dce4", "ffffff");
            foreach (var (x, y, rx, ry) in new[] { (12f, 30f, 11f, 8f), (37f, 30f, 11f, 8f), (25f, 33f, 14f, 10f), (17f, 41f, 11f, 8f), (33f, 41f, 11f, 8f), (25f, 46f, 9f, 5f) }) s.Shape(SoftCanvas.Ball(x, y, rx, ry), a);
            for (int i = 0; i < 10; i++) s.Dot(6f + i * 41 % 38, 26f + i * 13 % 22, 1, 1, "ffffff");
            return s.c.ToSprite("Cerisier", Foot);
        });

        /// <summary>Un arbre isolé de la prairie, bien rond.</summary>
        public static Sprite MeadowTree(int v) => Cached("arbre_prairie_" + v, () =>
        {
            var s = new SoftCanvas(46, 50, "1a2a14");
            s.Shape(SoftCanvas.Limb(23f, 2f, 23f, 24f, 3.6f, 2.8f), Bark);
            var a = v == 0 ? C("3a7a30", "54a040", "8ccc5c") : C("4a8030", "68a440", "a4d060");
            foreach (var (x, y, rx, ry) in new[] { (13f, 29f, 10f, 8f), (33f, 29f, 10f, 8f), (23f, 34f, 14f, 11f), (23f, 43f, 10f, 7f) }) s.Shape(SoftCanvas.Ball(x, y, rx, ry), a);
            return s.c.ToSprite("Arbre de la prairie", Foot);
        });

        /// <summary>Une touffe d'herbes sèches (savane, canyon).</summary>
        public static Sprite DryGrass(int v) => Cached("herbe_seche_" + v, () =>
        {
            var c = new PixelCanvas(14, 10);
            string a = v % 2 == 0 ? "b89a48" : "c8ae5a", b = "8a7034";
            for (int i = 0; i < 6; i++)
            {
                int x = 2 + i * 2, h = 4 + (i * 5 + v) % 5;
                for (int y = 0; y < h; y++) c.Set(x + (y > h / 2 ? (i % 2 == 0 ? 1 : -1) : 0), y, H(y == h - 1 ? a : b));
            }
            return c.ToSprite("Herbes sèches", Bottom);
        });

        /// <summary>Quelques cailloux (éboulis, montagne).</summary>
        public static Sprite Pebbles(int v) => Cached("cailloux_" + v, () =>
        {
            var c = new PixelCanvas(14, 8);
            c.Ellipse(4f, 3f, 3f, 2.2f, H("8a8580")).Ellipse(10f, 2.5f, 2.5f, 2f, H("aaa59e"));
            if (v % 2 == 0) c.Ellipse(7f, 5.5f, 2f, 1.6f, H("77726e"));
            c.Set(3, 4, H("c8c2ba"));
            c.Set(9, 3, H("d4cec6"));
            return c.Outline(H("3a3430")).ToSprite("Cailloux", Bottom);
        });
    }
}
