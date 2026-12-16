using System.Collections.Generic;
using UnityEngine;

namespace Village.Realms
{
    /// <summary>
    /// La mine : le sol, les blocs de roche et de minerai, les décors, les trois créatures, et Ōmukade, le mille-pattes géant.
    /// (Le monde lui-même est construit dans Mine.cs.)
    /// </summary>
    public static class MineArt
    {
        const float Pi = Mathf.PI;
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static Sprite Cached(string key, System.Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }
        static Color32 H(string hex) => PixelCanvas.Hex(hex);
        static string[] C(string a, string b, string c) => new[] { a, b, c };
        static float Sin(float v) => Mathf.Sin(v);
        static float Cos(float v) => Mathf.Cos(v);
        static readonly Vector2 Foot = new Vector2(0.5f, 0.04f);

        // ------------------------------------------------------------------ La roche, étage par étage

        public const int W = 38, Height = 28;
        /// <summary>Le bord de l'étage : de la roche trop dure, qu'aucune pioche ne casse (en cases).</summary>
        public const int Side = 2, Top = 25;

        // façade, sombre, normale, claire, sol, sol sombre
        static readonly string[][] Rock =
        {
            new[] { "473a38", "6b5a52", "85736a", "a89486", "5a4a42", "4e4039" },
            new[] { "462c2c", "6e483e", "8e6252", "b4866e", "5c403a", "503632" },
            new[] { "3c3628", "605840", "807656", "a89c74", "544c38", "484130" },
            new[] { "26304e", "3e4e74", "546890", "7c92bc", "39456a", "313c5e" },
            new[] { "221a34", "3a3050", "50446c", "74648e", "32294a", "2a2240" },
        };

        public static Sprite Ground(int floor)
        {
            var k = Rock[floor];
            Color32 front = H(k[0]), dark = H(k[1]), mid = H(k[2]), light = H(k[3]), soil = H(k[4]), soil2 = H(k[5]), ink = H("17121c");
            return RealmArt.Paint("mine" + floor, W, Height, (x, y) =>
            {
                bool Hard(int px, int py) => px < Side * 16 || px >= (W - Side) * 16 || py < Side * 16 || py >= Top * 16;
                if (Hard(x, y))
                {
                    if (y >= Top * 16 && y < Top * 16 + 9 && x >= Side * 16 && x < (W - Side) * 16) return y == Top * 16 ? ink : RealmArt.Rnd(x / 3, y / 2) > 0.7f ? dark : front;
                    if (!Hard(x + 2, y) || !Hard(x - 2, y) || !Hard(x, y + 2) || (y == Top * 16 + 9 && x >= Side * 16 && x < (W - Side) * 16)) return light;
                    float n = RealmArt.Noise(x, y, 9f);
                    return n > 0.62f ? dark : n < 0.2f ? ink : front; // la roche dure est plus sombre que celle qui se casse
                }
                float r = RealmArt.Rnd(x, y), g = RealmArt.Noise(x, y, 14f);
                if (RealmArt.Rnd(x / 3 + 70, y / 2) > 0.985f) return mid; // un petit caillou
                if (r > 0.992f) return light;
                return g > 0.58f ? soil2 : soil;
            });
        }

        static readonly string[][] Ores =
        {
            null,
            new[] { "14121c", "34303f", "757090" },  // charbon
            new[] { "8c4526", "e08a52", "ffd6aa" },  // fer
            new[] { "a8680f", "f8c43a", "fff8c8" },  // or
            new[] { "1f84a8", "58e2e8", "f0ffff" },  // diamant
            new[] { "6040b8", "a98af8", "f0e6ff" },  // cristal d'esprit
        };

        /// <summary>
        /// Un bloc : 16 pixels de dessus, 6 de façade. open = côtés ouverts (1 gauche, 2 droite, 4 haut, 8 bas).
        /// Le bloc de devant cache tout seul la façade de celui de derrière.
        /// </summary>
        public static Sprite Block(int kind, int floor, int open, int variant) => Cached($"bloc_{kind}_{floor}_{open}_{variant}", () =>
        {
            var k = Rock[floor];
            Color32 front = H(k[0]), dark = H(k[1]), mid = H(k[2]), light = H(k[3]), ink = H("17121c");
            var c = new PixelCanvas(16, 22);
            int seed = variant * 37 + 11;
            for (int y = 0; y < 22; y++)
                for (int x = 0; x < 16; x++)
                {
                    if (y < 6) { c.Set(x, y, y == 0 ? ink : RealmArt.Rnd(x / 4 + seed, y / 3) > 0.62f ? dark : front); continue; }
                    c.Set(x, y, mid);
                }
            // des éclats dans la pierre, jamais au même endroit d'un bloc à l'autre
            for (int i = 0; i < 5; i++)
            {
                int px = 1 + (int)(RealmArt.Rnd(seed, i) * 12f), py = 7 + (int)(RealmArt.Rnd(i, seed) * 12f), pw = 2 + (int)(RealmArt.Rnd(seed + 9, i) * 3f);
                c.Rect(px, py, pw, 1, dark);
                if (i < 2 + variant % 2) c.Rect(px, py + 1, pw - 1, 1, light);
            }
            if (variant % 3 == 1) for (int i = 0; i < 6; i++) c.Set(4 + variant + i / 2, 9 + i + variant % 2, dark); // une fissure

            variant %= 3;
            bool L = (open & 1) != 0, R = (open & 2) != 0, U = (open & 4) != 0, D = (open & 8) != 0;
            if (D) c.Rect(0, 6, 16, 1, light).Rect(0, 5, 16, 1, ink);
            if (U) c.Rect(0, 21, 16, 1, ink).Rect(0, 20, 16, 1, light);
            if (L) c.Rect(0, 0, 1, 22, ink).Rect(1, 7, 1, 14, light);
            if (R) c.Rect(15, 0, 1, 22, ink).Rect(14, 7, 1, 13, dark);
            var none = new Color32(0, 0, 0, 0);
            if (L && U) c.Rect(0, 20, 1, 2, none).Rect(1, 21, 1, 1, none).Rect(1, 20, 1, 1, ink);
            if (R && U) c.Rect(15, 20, 1, 2, none).Rect(14, 21, 1, 1, none).Rect(14, 20, 1, 1, ink);

            if (kind > 0)
            {
                var o = Ores[kind];
                Color32 a = H(o[0]), b = H(o[1]), e = H(o[2]);
                var spots = variant == 0 ? new[] { (3, 15, 5), (9, 10, 5), (4, 8, 3), (11, 17, 3) } : variant == 1 ? new[] { (8, 15, 5), (2, 9, 5), (10, 8, 4), (3, 17, 3) } : new[] { (2, 12, 5), (9, 16, 4), (8, 8, 5), (4, 18, 3) };
                foreach (var (x, y, w) in spots)
                {
                    int h = w - 1;
                    c.Rect(x, y, w, h, ink);
                    if (kind >= 4) // une gemme : une pointe qui dépasse
                    {
                        c.Rect(x + 1, y + 1, w - 2, h, b).Rect(x + w - 2, y + 1, 1, h - 1, a).Rect(x + 1, y + h - 1, 1, 2, e).Rect(x + w / 2, y + h + 1, 1, 1, b);
                        if (w >= 5) c.Rect(x + 2, y + 2, 1, 1, e);
                    }
                    else c.Rect(x + 1, y + 1, w - 2, h - 2, b).Rect(x + 1, y + 1, w - 2, 1, a).Rect(x + 1, y + h - 2, 1, 1, e);
                }
                if (D) c.Rect(5 + variant * 2, 1, 4, 3, b).Rect(5 + variant * 2, 1, 4, 1, a).Rect(6 + variant * 2, 3, 1, 1, e);
            }
            return c.ToSprite("Bloc", new Vector2(0.5f, 0f));
        });

        // ------------------------------------------------------------------ Les décors

        static readonly string[] Wood = { "5a3a24", "8a5c38", "bc8850" }, Iron = { "3c4254", "646c84", "a0aac4" };

        /// <summary>Le puits qui descend à l'étage du dessous : un cadre de bois, une échelle, une lanterne.</summary>
        public static Sprite Shaft() => Cached("puits", () =>
        {
            var s = new SoftCanvas(48, 46, "17101a");
            s.Shape(SoftCanvas.Box(24f, 9f, 20f, 8f, 2f), Wood).Shape(SoftCanvas.Box(24f, 10f, 16f, 5.6f, 1f), C("08060c", "0c0912", "120e1a"));
            foreach (float x in new[] { 20f, 28f }) s.Shape(SoftCanvas.Limb(x, 5f, x, 19f, 1f, 1f), Wood);
            foreach (float y in new[] { 8f, 12f, 16f }) s.Shape(SoftCanvas.Limb(20f, y, 28f, y, 0.8f, 0.8f), Wood);
            foreach (float x in new[] { 5f, 43f }) s.Shape(SoftCanvas.Box(x, 20f, 2.6f, 19f, 1f), Wood);
            s.Shape(SoftCanvas.Box(24f, 40f, 22f, 3f, 1f), Wood).Shape(SoftCanvas.Ball(24f, 40f, 3.4f, 3.4f), Iron).Dot(23f, 39f, 2, 2, "17101a");
            s.Dot(24f, 22f, 1, 15, "c8b088");
            s.Shape(SoftCanvas.Box(35f, 32f, 2.6f, 3.4f, 1f), C("d87a1a", "ffca4a", "fff6c0")).Dot(34f, 36f, 3, 1, "3c4254").Dot(34f, 28f, 3, 1, "3c4254");
            return s.c.ToSprite("Puits", Foot);
        });

        /// <summary>Un poteau et sa lanterne.</summary>
        public static Sprite Lantern() => Cached("lanterne", () =>
        {
            var s = new SoftCanvas(20, 34, "17101a");
            s.Shape(SoftCanvas.Box(6f, 15f, 2.2f, 14f, 1f), Wood).Shape(SoftCanvas.Limb(6f, 28f, 14f, 28f, 1.4f, 1.2f), Wood).Shape(SoftCanvas.Ball(6f, 2.6f, 4.6f, 2.4f), C("4a3c38", "6a5850", "8c786c"));
            s.Dot(14f, 24f, 1, 3, "3c4254").Shape(SoftCanvas.Box(14f, 20f, 3f, 3.6f, 1f), C("d87a1a", "ffca4a", "fff6c0")).Dot(12f, 24f, 5, 1, "3c4254").Dot(12f, 16f, 5, 1, "3c4254");
            return s.c.ToSprite("Lanterne", new Vector2(0.3f, 0.04f));
        });

        /// <summary>Un wagonnet : 0 = charbon, 1 = or.</summary>
        public static Sprite Cart(int kind) => Cached("wagon_" + kind, () =>
        {
            var s = new SoftCanvas(36, 30, "17101a");
            var load = kind == 0 ? C("14121c", "34303f", "757090") : C("a8680f", "f8c43a", "fff8c8");
            foreach (var (x, y, r) in new[] { (10f, 20f, 5f), (25f, 20f, 5f), (17f, 23f, 6f) }) s.Shape(SoftCanvas.Ball(x, y, r, r * 0.8f), load);
            s.Shape(SoftCanvas.Box(18f, 13f, 14f, 7f, 2f), Wood, true, (x, y) => Mathf.Repeat(y, 5f) < 1f ? C("3c2618", "5a3a24", "8a5c38") : null);
            foreach (float x in new[] { 6f, 18f, 30f }) s.Shape(SoftCanvas.Box(x, 13f, 1.4f, 7.4f, 0.4f), Iron);
            foreach (float x in new[] { 10f, 26f }) s.Shape(SoftCanvas.Ball(x, 4.6f, 4f, 4f), Iron).Dot(x - 1f, 4f, 2, 2, "17101a");
            return s.c.ToSprite("Wagonnet", Foot);
        });

        /// <summary>Le four de Dosan.</summary>
        public static Sprite Furnace() => Cached("four", () =>
        {
            var s = new SoftCanvas(40, 48, "17101a");
            var stone = C("4c4448", "72686a", "a0948e");
            string[] Brick(float x, float y) => Mathf.Repeat(y, 6f) < 1f || Mathf.Repeat(x + (Mathf.FloorToInt(y / 6f) % 2) * 5f, 10f) < 1f ? C("3a3338", "4c4448", "645a5c") : null;
            s.Shape(SoftCanvas.Box(28f, 38f, 5f, 8f, 1f), stone, true, Brick).Shape(SoftCanvas.Box(20f, 16f, 17f, 15f, 5f), stone, true, Brick);
            s.Shape(SoftCanvas.Box(20f, 11f, 8.6f, 8f, 5f), C("1c1014", "2a161a", "3c2024")).Shape(SoftCanvas.Ball(20f, 7f, 7f, 4.6f), C("d8401a", "ff8a2a", "ffd85a"));
            s.Shape(SoftCanvas.Tri(15f, 8f, 18f, 17f, 21f, 8f), C("ff8a2a", "ffc44a", "fff6b0"), false).Shape(SoftCanvas.Tri(20f, 7f, 23f, 14f, 26f, 7f), C("ff8a2a", "ffc44a", "fff6b0"), false);
            s.Shape(SoftCanvas.Box(20f, 22f, 11f, 1.6f, 0.6f), Iron).Dot(26f, 45f, 5, 1, "17101a");
            return s.c.ToSprite("Four", Foot);
        });

        /// <summary>L'autel d'Ōmukade : un gong fendu, entre deux crocs de pierre.</summary>
        public static Sprite Altar() => Cached("autel", () =>
        {
            var s = new SoftCanvas(50, 46, "140c18");
            var stone = C("3a3050", "50446c", "8474a0");
            s.Shape(SoftCanvas.Ball(25f, 5f, 22f, 5f), stone);
            s.Shape(SoftCanvas.Limb(8f, 5f, 5f, 26f, 5f, 3f), stone).Shape(SoftCanvas.Limb(5f, 26f, 13f, 43f, 3f, 0.8f), stone).Shape(SoftCanvas.Limb(42f, 5f, 45f, 26f, 5f, 3f), stone).Shape(SoftCanvas.Limb(45f, 26f, 37f, 43f, 3f, 0.8f), stone);
            s.Shape(SoftCanvas.Ball(25f, 22f, 12f, 12f), C("8a4a14", "d88a2a", "ffd878")).Shape(SoftCanvas.Ball(25f, 22f, 8f, 8f), C("a85c1a", "e8a23c", "ffe49a")).Shape(SoftCanvas.Ball(25f, 22f, 3f, 3f), C("8a4a14", "d88a2a", "ffd878"));
            foreach (var (x, y) in new[] { (24f, 32f), (25f, 30f), (24f, 28f), (26f, 26f), (25f, 24f) }) s.Dot(x, y, 1, 2, "140c18");
            s.Dot(13f, 33f, 1, 5, "c8b088").Dot(36f, 33f, 1, 5, "c8b088");
            return s.c.ToSprite("Gong fendu", Foot);
        });

        // ------------------------------------------------------------------ Les créatures (de profil, tournées vers la droite)

        public static SoftCanvas Draw(string id, float a)
        {
            switch (id)
            {
                case "Taupignon": return Mole(a);
                case "Lampyrion": return Beetle(a);
                case "Gemmadon": return Tortoise(a);
                case "Omukade": return Centipede(a);
                default: return null;
            }
        }

        /// <summary>Taupignon : une taupe avec un casque trop grand.</summary>
        static SoftCanvas Mole(float a)
        {
            var s = new SoftCanvas(36, 32, "20141c");
            float y = Mathf.Abs(Sin(a)) * 1f, step = Sin(a) * 1.8f;
            var fur = C("4a3844", "6e5662", "9c8088");
            var skin = C("d87a80", "ffaaa8", "ffd8d0");
            s.Shape(SoftCanvas.Limb(6f, 9f + y, 2f, 12f + y + step * 0.5f, 1.4f, 0.8f), skin);
            s.Shape(SoftCanvas.Ball(12f - step, 3.4f, 3.4f, 2.2f), skin).Shape(SoftCanvas.Ball(21f + step, 3.4f, 3.4f, 2.2f), skin);
            s.Shape(SoftCanvas.Ball(15f, 11.5f + y, 10.5f, 9f), fur, true, (x, py) => py < 8f + y && x > 12f ? C("9c8088", "c8b0ac", "e8d8d0") : null);
            s.Shape(SoftCanvas.Ball(22f, 14f + y, 7f, 6.4f), fur);
            s.Shape(SoftCanvas.Limb(26f, 12.4f + y, 31f, 12f + y, 2.8f, 1.8f), C("9c8088", "c8b0ac", "e8d8d0")).Shape(SoftCanvas.Ball(32.4f, 12.6f + y, 2f, 2f), skin);
            // les grosses pattes qui creusent
            s.Shape(SoftCanvas.Limb(19f, 8f + y, 25f, 5f + y - step * 0.5f, 2f, 2.4f), fur).Shape(SoftCanvas.Ball(27f, 5f + y - step * 0.5f, 3f, 2.8f), skin).Dot(29f, 3f + y - step * 0.5f, 2, 1, "fff4e0").Dot(30f, 5f + y - step * 0.5f, 2, 1, "fff4e0");
            // le casque et sa lampe
            s.Shape(SoftCanvas.Ball(20.5f, 20f + y, 7.6f, 5.4f), C("c8841a", "ffc23a", "fff0a0"), true, (x, py) => py < 18.4f + y ? C("a8640f", "d8961e", "ffc23a") : null);
            s.Shape(SoftCanvas.Ball(27f, 21f + y, 2.6f, 2.6f), C("a8c8d8", "f0fbff", "ffffff"));
            return s.Dot(24f, 14f + y, 2, 3, "20141c").Dot(25f, 16f + y, 1, 1, "ffffff").Dot(21f, 11f + y, 2, 1, "e88a8a");
        }

        /// <summary>Lampyrion : un scarabée qui porte sa lumière sur le dos.</summary>
        static SoftCanvas Beetle(float a)
        {
            var s = new SoftCanvas(38, 34, "14182a");
            float y = 13f + Sin(a) * 1f, flap = Sin(a * 2f) * 4f;
            var shell = C("1f4a58", "347a86", "78c4c0");
            var lamp = C("e8901a", "ffdc52", "ffffd8");
            s.Shape(SoftCanvas.Ball(12f, y + 9f + flap * 0.3f, 8f, 3f + Mathf.Abs(flap) * 0.5f), C("9ad0e0", "d0f2fa", "ffffff")); // l'aile
            s.Shape(SoftCanvas.Ball(9f, y - 1f, 8f, 7f + Sin(a) * 0.6f), lamp, true, (x, py) => Mathf.Repeat(x, 5f) < 1.2f ? C("b8640f", "e8901a", "ffc23a") : null);
            s.Shape(SoftCanvas.Ball(19f, y + 1.6f, 8.6f, 7f), shell, true, (x, py) => Mathf.Abs(x - 18f - (py - y) * 0.2f) < 0.8f ? C("14303c", "1f4a58", "347a86") : null);
            for (int i = 0; i < 3; i++) s.Shape(SoftCanvas.Limb(15f + i * 4f, y - 4f, 14f + i * 4.6f + Sin(a + i) * 1.2f, y - 10f, 1f, 0.6f), shell);
            s.Shape(SoftCanvas.Ball(27.6f, y + 1f, 5f, 5f), C("2a2c48", "444868", "7880a8"));
            s.Shape(SoftCanvas.Limb(29f, y + 5f, 33f, y + 11f, 0.8f, 0.6f), shell).Shape(SoftCanvas.Ball(33.6f, y + 12f, 2f, 2f), lamp);
            s.Shape(SoftCanvas.Limb(26f, y + 6f, 27f, y + 12f, 0.8f, 0.6f), shell).Shape(SoftCanvas.Ball(27f, y + 13f, 1.8f, 1.8f), lamp);
            return s.Eye(28f, y + 0f, 3, 3, "14182a").Dot(27f, y - 3f, 3, 1, "ff9a8a").Dot(6f, y + 1f, 3, 2, "ffffff");
        }

        /// <summary>Gemmadon : une vieille tortue dont la carapace est devenue une géode.</summary>
        static SoftCanvas Tortoise(float a)
        {
            var s = new SoftCanvas(54, 46, "161228");
            float y = Mathf.Abs(Sin(a)) * 0.8f, step = Sin(a) * 2f;
            var skin = C("3c5a5c", "5e8680", "9cc0a8");
            var stone = C("3e3a58", "5c5680", "8c86b0");
            var gem = C("2a96b8", "5ae0e6", "eaffff");
            var gem2 = C("7a3ac0", "b07af4", "f0dcff");
            s.Shape(SoftCanvas.Limb(6f, 11f + y, 2f, 9f + y, 2.2f, 0.8f), skin);
            foreach (var (x, k) in new[] { (14f, 1f), (34f, -1f) }) s.Shape(SoftCanvas.Limb(x, 11f + y, x + step * k, 4f, 4.2f, 3.8f), skin).Dot(x + step * k + 2f, 1f, 2, 1, "f0e8d0");
            // les cristaux
            foreach (var (x, h, w, lean, blue) in new[] { (11f, 12f, 4f, -4f, false), (35f, 11f, 4f, 4f, false), (17f, 17f, 5f, -2f, true), (30f, 15f, 4.6f, 2.4f, true), (24f, 20f, 5.4f, 0f, true) })
            {
                var g = blue ? gem : gem2;
                s.Shape(SoftCanvas.Limb(x, 20f + y, x + lean, 17f + h + y, w, w * 0.7f), g, true, (px, py) => px < x + lean * 0.5f - 0.6f ? C(g[1], g[2], "ffffff") : null);
                s.Shape(SoftCanvas.Tri(x + lean - w * 0.75f, 18f + h + y, x + lean * 1.3f, 23f + h + y, x + lean + w * 0.75f, 18f + h + y), g);
            }
            s.Shape(SoftCanvas.Ball(23f, 15f + y, 18f, 10f), stone, true, (x, py) => Mathf.Abs(Sin(x * 0.42f)) < 0.2f && py < 22f + y ? C("2a2640", "3e3a58", "5c5680") : null);
            s.Shape(SoftCanvas.Ball(23f, 8f + y, 17f, 3.4f), C("8c7a58", "c0aa7c", "e8d8a8"));
            // la tête
            s.Shape(SoftCanvas.Limb(39f, 12f + y, 44f, 15f + y, 3.6f, 3.8f), skin).Shape(SoftCanvas.Ball(46f, 17f + y, 6f, 5f), skin);
            s.Dot(44f, 22f + y, 5, 1, "5e8680").Dot(43f, 21f + y, 2, 1, "c8e0c0");
            return s.Eye(46f, 16f + y, 3, 4, "161228").Dot(48f, 13f + y, 4, 1, "2a4244").Dot(44f, 14f + y, 2, 1, "ffb0a0");
        }

        /// <summary>Ōmukade : un mille-pattes plus long qu'une rue, dressé au-dessus de toi.</summary>
        static SoftCanvas Centipede(float a)
        {
            var s = new SoftCanvas(140, 112, "180810");
            var plate = C("3a1420", "6a2230", "b04a48");
            var plate2 = C("2c1018", "541a28", "8c3640");
            var leg = C("c8641a", "ffa036", "ffe08a");
            var far = C("7a3414", "b05a1e", "e0903a");
            var belly = C("a8742c", "e8b858", "fff0b0");
            float w = Sin(a);

            // Le chemin du corps : enroulé au sol, puis dressé, la tête penchée vers l'avant
            const int N = 22;
            var p = new Vector2[N];
            for (int i = 0; i < N; i++)
            {
                float t = i / (N - 1f);
                Vector2 A = new Vector2(8f, 24f), B = new Vector2(66f, -8f), D = new Vector2(16f, 84f), E = new Vector2(64f, 100f), F = new Vector2(104f, 78f);
                Vector2 q;
                if (t < 0.45f)
                {
                    float u = t / 0.45f;
                    q = new Vector2(Mathf.Lerp(8f, 74f, u), 17f + Sin(u * Pi * 1.5f + 1.2f) * 6f);
                }
                else
                {
                    float u = (t - 0.45f) / 0.55f, v = 1f - u;
                    // une courbe : du sol vers l'arrière, puis en haut, puis en avant
                    Vector2 g = new Vector2(74f, 12f);
                    q = new Vector2(v * v * v * g.x + 3f * v * v * u * 106f + 3f * v * u * u * 16f + u * u * u * 96f, v * v * v * g.y + 3f * v * v * u * 26f + 3f * v * u * u * 112f + u * u * u * 78f);
                }
                q.x += Sin(a + i * 0.7f) * 1.2f * t;
                q.y += Sin(a + i * 0.9f) * 1.1f;
                p[i] = q;
            }
            Vector2 Side(int i)
            {
                Vector2 d = p[Mathf.Min(N - 1, i + 1)] - p[Mathf.Max(0, i - 1)];
                float m = Mathf.Max(0.01f, Mathf.Sqrt(d.x * d.x + d.y * d.y));
                return new Vector2(d.y / m, -d.x / m);
            }
            void Leg(int i, float sign, string[] c)
            {
                Vector2 n = Side(i);
                float swing = Sin(a + i * 1.25f + (sign > 0f ? 0f : Pi)) * 3f, len = 13f + 5f * Sin(i / (N - 1f) * Pi);
                float kx = p[i].x + n.x * sign * len * 0.62f + swing * 0.4f, ky = p[i].y + n.y * sign * len * 0.62f + 3f;
                float fx = p[i].x + n.x * sign * len + swing, fy = Mathf.Max(1.4f, p[i].y + n.y * sign * len - 4f);
                s.Shape(SoftCanvas.Limb(p[i].x, p[i].y, kx, ky, 2f, 1.6f), c).Shape(SoftCanvas.Limb(kx, ky, fx, fy, 1.6f, 0.6f), c);
            }
            // la queue en pince
            s.Shape(SoftCanvas.Limb(p[0].x, p[0].y, 3f, p[0].y + 12f + w * 2f, 2f, 0.6f), leg).Shape(SoftCanvas.Limb(p[0].x, p[0].y, 2f, p[0].y + 2f - w * 2f, 2f, 0.6f), leg);
            for (int i = 1; i < N - 2; i++) Leg(i, -1f, far);
            for (int i = 0; i < N - 1; i++)
            {
                float r = 6f + 4.6f * Sin(Mathf.Min(1f, i / (N - 1f) * 1.5f) * Pi * 0.5f);
                Vector2 n = Side(i), at = p[i];
                bool up = i > 11;
                s.Shape(SoftCanvas.Ball(at.x, at.y, r, r * 0.96f), i % 2 == 0 ? plate : plate2, true, (x, y) => up && (x - at.x) * n.x + (y - at.y) * n.y > r * 0.42f ? belly : null);
                if (i % 3 == 1) s.Dot(at.x - n.x * r * 0.4f, at.y - n.y * r * 0.4f, 2, 2, "ff8a5a");
            }
            for (int i = 1; i < N - 2; i++) Leg(i, 1f, leg);

            // la tête : un casque rouge, des crocs, des antennes
            float hx = p[N - 1].x + 4f, hy = p[N - 1].y, jaw = 2f + Mathf.Max(0f, w) * 3f;
            s.Shape(SoftCanvas.Limb(hx + 4f, hy + 9f, hx + 14f, hy + 25f + w * 2f, 1.6f, 1.2f), leg).Shape(SoftCanvas.Limb(hx + 14f, hy + 25f + w * 2f, hx + 29f, hy + 29f + w * 3f, 1.2f, 0.6f), leg);
            s.Shape(SoftCanvas.Limb(hx - 4f, hy + 10f, hx - 4f, hy + 25f - w * 2f, 1.6f, 1.2f), far).Shape(SoftCanvas.Limb(hx - 4f, hy + 25f - w * 2f, hx + 8f, hy + 32f - w * 2f, 1.2f, 0.6f), far);
            s.Shape(SoftCanvas.Limb(hx + 8f, hy - 6f, hx + 21f, hy - 11f - jaw, 4f, 2.6f), leg).Shape(SoftCanvas.Limb(hx + 21f, hy - 11f - jaw, hx + 14f, hy - 22f - jaw, 2.6f, 0.6f), leg);
            s.Shape(SoftCanvas.Ball(hx + 2f, hy, 15f, 12f), C("8a1c24", "d03a34", "ff8a6a"), true, (x, y) => y < hy - 5f ? belly : Mathf.Abs(x - hx + 4f) < 0.8f && y > hy + 3f ? C("5a1018", "8a1c24", "b02a2c") : null);
            s.Shape(SoftCanvas.Limb(hx + 4f, hy - 8f, hx + 15f, hy - 16f - jaw, 3.6f, 2.4f), far).Shape(SoftCanvas.Limb(hx + 15f, hy - 16f - jaw, hx + 7f, hy - 25f - jaw, 2.4f, 0.6f), far);
            s.Dot(hx + 6f, hy - 9f, 7, 2, "180810").Dot(hx + 7f, hy - 8f, 1, 1, "fff0d0").Dot(hx + 10f, hy - 8f, 1, 1, "fff0d0");
            s.Shape(SoftCanvas.Ball(hx + 7f, hy + 3f, 4.4f, 3.4f), C("e8b01a", "fff05a", "ffffd0")).Dot(hx + 8f, hy + 1f, 2, 5, "180810");
            s.Shape(SoftCanvas.Ball(hx - 4f, hy + 3f, 2.6f, 2.4f), C("e8b01a", "fff05a", "ffffd0")).Dot(hx - 4f, hy + 2f, 1, 3, "180810");
            s.Shape(SoftCanvas.Limb(hx + 1f, hy + 9f, hx + 13f, hy + 5f, 1.2f, 1f), C("5a1018", "8a1c24", "b02a2c"), false);
            return s;
        }
    }
}
