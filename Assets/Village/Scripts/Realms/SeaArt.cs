using System.Collections.Generic;
using UnityEngine;

namespace Village.Realms
{
    /// <summary>
    /// Shinkai, la mer d'en bas : le sol, les décors, les cinq créatures, et Umibōzu, le géant de la mer.
    /// (Le monde lui-même est construit dans RealmManager.GoToSea.)
    /// </summary>
    public static class SeaArt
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

        // ------------------------------------------------------------------ Le sol

        public const int W = 56, Height = 44;
        /// <summary>Le chemin de coquillages, de l'arrivée (en bas) à la fosse (en haut), en cases.</summary>
        public static readonly Vector2[] Trail = { new Vector2(28f, 1f), new Vector2(28f, 9f), new Vector2(20f, 14f), new Vector2(24f, 22f), new Vector2(28f, 26f), new Vector2(28f, 33f) };
        public static readonly Vector2 Trench = new Vector2(28f, 36f), Home = new Vector2(13f, 15f), Wreck = new Vector2(44f, 19f);

        public static Sprite Ground()
        {
            Color32 sand = H("d9cda4"), sand2 = H("cdbf94"), ripple = H("bfb086"), weed = H("6fa886"), weed2 = H("5c9478"), shell = H("f6eee0"), shell2 = H("e8cfc8"), path = H("e4dabc"), deep = H("1e3554"), deep2 = H("274468"), rim = H("4f7f96"), rim2 = H("86aeb0"), glow = H("5ad8e0");
            return RealmArt.Paint("mer", W, Height, (x, y) =>
            {
                float cx = x / 16f, cy = y / 16f, n = RealmArt.Noise(x, y, 24f);
                // la fosse, au nord
                float dx = (cx - Trench.x) / 12f, dy = (cy - Trench.y) / 7f, hole = dx * dx + dy * dy + n * 0.2f;
                if (hole < 1f) return RealmArt.Rnd(x, y) > 0.997f ? glow : hole > 0.93f ? rim : RealmArt.Noise(x, y, 13f) > 0.58f ? deep2 : deep;
                if (hole < 1.1f) return rim2;
                float road = 99f;
                for (int i = 0; i < Trail.Length - 1; i++) road = Mathf.Min(road, RealmArt.ToSegment(cx, cy, Trail[i], Trail[i + 1]));
                road = Mathf.Min(road, Mathf.Min(RealmArt.ToSegment(cx, cy, Trail[2], Home), RealmArt.ToSegment(cx, cy, Trail[3], new Vector2(Wreck.x - 4f, Wreck.y - 1.5f)))) + (n - 0.5f) * 0.5f;
                if (road < 0.9f) { float r = RealmArt.Rnd(x / 3, y / 2); return r > 0.86f ? shell : r > 0.76f ? shell2 : path; }
                float green = RealmArt.Noise(x + 900, y, 46f);
                if (green > 0.66f) return RealmArt.Rnd(x, y / 3) > 0.45f ? weed : weed2;
                if (green > 0.63f && RealmArt.Rnd(x, y) > 0.5f) return weed;
                if (Mathf.Repeat(y + Sin(x * 0.11f) * 3f + n * 10f, 13f) < 1f && RealmArt.Noise(x, y, 17f) > 0.45f) return ripple; // les rides du sable
                return RealmArt.Noise(x, y, 11f) > 0.62f ? sand2 : sand;
            });
        }

        // ------------------------------------------------------------------ Les décors

        /// <summary>Un corail : 0 = rouge en branches, 1 = violet en éventail, 2 = jaune en tubes.</summary>
        public static Sprite Coral(int kind) => Cached("corail_" + kind, () =>
        {
            var s = new SoftCanvas(36, 36, "2a1c38");
            if (kind == 0)
            {
                var c = C("b82a48", "f05a64", "ffb0a0");
                void Branch(float x, float y, float a, float len, float r)
                {
                    float ex = x + Cos(a) * len, ey = y + Sin(a) * len;
                    s.Shape(SoftCanvas.Limb(x, y, ex, ey, r, r * 0.75f), c);
                    if (len < 5f) return;
                    Branch(ex, ey, a + 0.5f, len * 0.68f, r * 0.75f);
                    Branch(ex, ey, a - 0.55f, len * 0.68f, r * 0.75f);
                }
                Branch(18f, 2f, Pi / 2f, 10f, 2.6f);
                Branch(16f, 3f, 2.4f, 6.6f, 2f);
                Branch(20f, 3f, 0.75f, 6.6f, 2f);
            }
            else if (kind == 1)
            {
                s.Shape(SoftCanvas.Ball(18f, 20f, 15f, 13f), C("6a3aa8", "a06ae0", "e0b8ff"), true, (x, y) =>
                {
                    float a = Mathf.Atan2(y - 3f, x - 18f), d = Mathf.Sqrt((x - 18f) * (x - 18f) + (y - 3f) * (y - 3f));
                    return Mathf.Abs(Sin(a * 13f)) < 0.3f || Mathf.Repeat(d, 7f) < 1f ? C("4a2480", "6a3aa8", "a06ae0") : null;
                });
                s.Shape(SoftCanvas.Limb(18f, 1f, 18f, 11f, 2.4f, 1.4f), C("4a2480", "6a3aa8", "a06ae0"));
            }
            else
            {
                var c = C("c8761a", "ffb84a", "ffe8a0");
                foreach (var (x, h, r) in new[] { (11f, 20f, 4f), (25f, 23f, 4f), (18f, 29f, 4.6f), (6f, 10f, 3f), (30f, 12f, 3f) })
                    s.Shape(SoftCanvas.Limb(x, 4f, x, h, r, r), c).Shape(SoftCanvas.Ball(x, h + r * 0.5f, r * 0.66f, r * 0.36f), C("5a2c10", "7a4018", "9a5a24"), false);
            }
            return s.c.ToSprite("Corail", Foot);
        });

        /// <summary>De grandes algues, qui montent vers la surface.</summary>
        public static Sprite Kelp(int kind) => Cached("algue_" + kind, () =>
        {
            int h = kind == 0 ? 54 : 38;
            var s = new SoftCanvas(26, h, "12302c");
            string[][] cols = { C("2c7a54", "4aa86a", "9ae08a"), C("3a8a4a", "6ac058", "c0f080") };
            for (int k = 0; k < 3; k++)
            {
                float x = 6f + k * 7f, top = h - 6f - (k == 1 ? 0f : 10f + k * 2f), px = x, py = 1f;
                for (float y = 5f; y <= top; y += 4f)
                {
                    float nx = x + Sin(y * 0.22f + k * 1.7f) * 2.6f;
                    s.Shape(SoftCanvas.Limb(px, py, nx, y, 2f - y / h, 1.8f - y / h), cols[(k + kind) % 2]);
                    if (Mathf.RoundToInt(y) % 8 == 1) s.Shape(SoftCanvas.Ball(nx + (k % 2 == 0 ? 2.6f : -2.6f), y, 2.6f, 1.3f), cols[(k + kind) % 2]);
                    px = nx; py = y;
                }
            }
            return s.c.ToSprite("Algue", Foot);
        });

        public static Sprite Rock(int kind) => Cached("roche_" + kind, () =>
        {
            var s = new SoftCanvas(36, 28, "1c2a40");
            var stone = C("42607c", "5f8298", "93b4bc");
            var moss = C("3f7a64", "5ca07c", "96d09c");
            s.Shape(SoftCanvas.Box(14f, 8f, 13f, 8f, 6f), stone, true, (x, y) => y > 12f + Sin(x * 0.8f) * 1.4f ? moss : null);
            s.Shape(SoftCanvas.Box(25f, 12f, 9f, 12f, 6f), stone, true, (x, y) => y > 19f + Sin(x) * 1.2f ? moss : null);
            if (kind == 0) // une étoile de mer, bien installée
            {
                for (int i = 0; i < 5; i++) { float a = Pi / 2f + i * Pi * 0.4f; s.Shape(SoftCanvas.Limb(12f, 8f, 12f + Cos(a) * 5f, 8f + Sin(a) * 5f, 2f, 0.9f), C("c8502a", "ff8a4a", "ffd08a")); }
                s.Dot(11f, 8f, 1, 1, "2a1c20").Dot(13f, 8f, 1, 1, "2a1c20");
            }
            else s.Shape(SoftCanvas.Ball(10f, 6f, 4f, 3.4f), C("c8a0b8", "f0d0dc", "ffffff")).Dot(8f, 6f, 1, 3, "c8a0b8").Dot(10f, 6f, 1, 3, "c8a0b8").Dot(12f, 6f, 1, 3, "c8a0b8");
            return s.c.ToSprite("Rocher", Foot);
        });

        /// <summary>Un torii englouti, couvert de corail. On passe dessous.</summary>
        public static Sprite Torii() => Cached("torii", () =>
        {
            var s = new SoftCanvas(78, 72, "2a1420");
            var red = C("8a2c34", "c04a44", "ec8a6c");
            var moss = C("2f6e5c", "4a9678", "8ccc98");
            foreach (float x in new[] { 14f, 64f }) s.Shape(SoftCanvas.Limb(x, 3f, x + (x < 39f ? 2f : -2f), 58f, 4.4f, 3.6f), red, true, (px, y) => y < 13f + Sin(px * 1.3f) * 3f ? moss : null);
            s.Shape(SoftCanvas.Box(39f, 44f, 31f, 3f, 1f), red, true, (x, y) => Sin(x * 0.5f) > 0.86f ? moss : null).Shape(SoftCanvas.Box(39f, 51f, 3.4f, 5f, 1f), C("3a3048", "564a68", "8478a0"));
            s.Shape(SoftCanvas.Box(39f, 60f, 37f, 4f, 1.6f), C("3a3048", "564a68", "8478a0")).Shape(SoftCanvas.Tri(2f, 60f, 1f, 70f, 14f, 63f), C("3a3048", "564a68", "8478a0")).Shape(SoftCanvas.Tri(76f, 60f, 77f, 70f, 64f, 63f), C("3a3048", "564a68", "8478a0"));
            for (int i = 0; i < 5; i++) s.Shape(SoftCanvas.Limb(20f + i * 9f, 43f, 20f + i * 9f + Sin(i * 2f) * 1.5f, 34f - i % 2 * 5f, 1.2f, 0.6f), moss);
            s.Shape(SoftCanvas.Ball(60f, 66f, 3.4f, 3f), C("b82a48", "f05a64", "ffb0a0")).Shape(SoftCanvas.Ball(65f, 67f, 2.6f, 2.6f), C("c8761a", "ffb84a", "ffe8a0"));
            return s.c.ToSprite("Torii englouti", new Vector2(0.5f, 0.03f));
        });

        /// <summary>La maison de Nami : un coquillage géant, avec une porte et deux hublots.</summary>
        public static Sprite ShellHouse() => Cached("maison", () =>
        {
            var s = new SoftCanvas(92, 76, "4a2418");
            var shell = C("cc7a5a", "f2b88c", "fff0d8");
            var line = C("a8543c", "cc7a5a", "e89a74");
            // une grande coquille d'escargot de mer, enroulée sur elle-même
            s.Shape(SoftCanvas.Tri(56f, 8f, 90f, 4f, 66f, 40f), shell, true, (x, y) => Mathf.Repeat(x + y * 0.5f, 8f) < 1.3f ? line : null);
            s.Shape(SoftCanvas.Ball(45f, 38f, 35f, 35f), shell, true, (x, y) =>
            {
                float d = Mathf.Sqrt((x - 50f) * (x - 50f) + (y - 44f) * (y - 44f)), t = Mathf.Atan2(y - 44f, x - 50f) / (2f * Pi);
                return Mathf.Repeat(Mathf.Sqrt(d) * 0.72f - t, 1f) < 0.12f ? line : null;
            });
            foreach (var (x, r) in new[] { (12f, 5f), (78f, 5f), (3f, 3f), (87f, 3.4f) }) s.Shape(SoftCanvas.Ball(x, r, r, r), C("42607c", "5f8298", "93b4bc"));
            s.Shape(SoftCanvas.Box(38f, 12f, 10f, 12f, 8f), C("6a3424", "8c4a34", "b0684c")).Shape(SoftCanvas.Box(38f, 11f, 7.4f, 10f, 6f), C("2a7a8c", "4ab8c0", "a8f4ec")).Dot(42f, 11f, 2, 2, "ffcf5a");
            s.Shape(SoftCanvas.Ball(64f, 22f, 6f, 6f), C("8c4a34", "b0684c", "d89a74")).Shape(SoftCanvas.Ball(64f, 22f, 4.2f, 4.2f), C("e8a040", "ffd878", "fff6c8")).Dot(64f, 19f, 1, 7, "8c4a34").Dot(61f, 22f, 7, 1, "8c4a34");
            s.Shape(SoftCanvas.Ball(38f, 27f, 3f, 3f), C("c8d4e8", "f0f6ff", "ffffff"));
            return s.c.ToSprite("Maison-coquillage", new Vector2(0.5f, 0.02f));
        });

        /// <summary>L'épave : un vieux bateau couché sur le flanc.</summary>
        public static Sprite Ship() => Cached("epave", () =>
        {
            var s = new SoftCanvas(116, 74, "1c1420");
            var wood = C("4c3830", "6e5244", "987660");
            var dark = C("2c2028", "3c2c30", "4c3830");
            s.Shape(SoftCanvas.Limb(48f, 24f, 34f, 70f, 2.6f, 1.6f), wood); // le mât penché
            s.Shape(SoftCanvas.Limb(26f, 52f, 54f, 60f, 1.4f, 1.2f), wood).Shape(SoftCanvas.Tri(28f, 51f, 50f, 57f, 44f, 34f), C("8a9a98", "b8c8c0", "e0ece0"), true, (x, y) => Mathf.Repeat(x + y, 11f) < 1.4f ? C("6a7a7a", "8a9a98", "b8c8c0") : null);
            s.Shape(SoftCanvas.Box(58f, 15f, 46f, 13f, 9f), wood, true, (x, y) => Mathf.Repeat(y, 6f) < 1f ? dark : null);
            s.Shape(SoftCanvas.Tri(94f, 5f, 114f, 34f, 92f, 29f), wood, true, (x, y) => Mathf.Repeat(y, 6f) < 1f ? dark : null);
            s.Shape(SoftCanvas.Box(24f, 33f, 14f, 8f, 1f), wood, true, (x, y) => Mathf.Repeat(x, 6f) < 1f ? dark : null);
            s.Shape(SoftCanvas.Ball(66f, 14f, 10f, 8f), C("0c0c16", "141422", "1c1c30")).Shape(SoftCanvas.Limb(60f, 8f, 61f, 21f, 1.2f, 1f), dark).Shape(SoftCanvas.Limb(70f, 7f, 71f, 20f, 1.2f, 1f), dark); // la brèche
            foreach (float x in new[] { 18f, 28f }) s.Shape(SoftCanvas.Ball(x, 33f, 3f, 3f), C("1a6a7a", "4ab8c0", "b8fff0"));
            s.Dot(64f, 8f, 5, 2, "ffcf5a").Dot(67f, 10f, 3, 2, "fff0a0").Dot(62f, 9f, 2, 1, "ffe08a"); // quelque chose brille au fond
            var moss = C("2f6e5c", "4a9678", "8ccc98");
            for (int i = 0; i < 8; i++) s.Shape(SoftCanvas.Limb(18f + i * 11f, 28f, 18f + i * 11f + Sin(i) * 2f, 20f - i % 3 * 3f, 1.6f, 0.6f), moss);
            s.Shape(SoftCanvas.Ball(98f, 6f, 5f, 5f), C("b82a48", "f05a64", "ffb0a0")).Shape(SoftCanvas.Ball(89f, 4f, 4f, 3.4f), C("c8761a", "ffb84a", "ffe8a0"));
            return s.c.ToSprite("Épave", new Vector2(0.5f, 0.02f));
        });

        /// <summary>L'autel de la fosse : un coquillage géant et sa perle noire.</summary>
        public static Sprite Altar() => Cached("autel", () =>
        {
            var s = new SoftCanvas(46, 40, "141a34");
            var shell = C("4a5a88", "7890b8", "b8d0e4");
            bool Line(float x) => Mathf.Abs(Sin((x - 23f) * 0.42f)) < 0.22f;
            s.Shape(SoftCanvas.Ball(23f, 22f, 20f, 15f), shell, true, (x, y) => Line(x) ? C("34406c", "4a5a88", "6a80a8") : null);
            s.Shape(SoftCanvas.Ball(23f, 13f, 17f, 7f), C("a06080", "d898ac", "f8d8dc"));
            s.Shape(SoftCanvas.Ball(23f, 18f, 7f, 7f), C("141028", "34285c", "8a78c8")).Dot(20f, 20f, 2, 2, "ffffff").Dot(25f, 15f, 1, 1, "8af0ff");
            s.Shape(SoftCanvas.Ball(23f, 6f, 20f, 6f), shell, true, (x, y) => Line(x) ? C("34406c", "4a5a88", "6a80a8") : null);
            return s.c.ToSprite("Autel de la fosse", Foot);
        });

        /// <summary>Un petit poisson qui passe (tourné vers la droite).</summary>
        public static Sprite Fish(int kind) => Cached("poisson_" + kind, () =>
        {
            string[][] cols = { C("d86a1a", "ffa84a", "ffe8b0"), C("2a68c8", "5aa8ff", "c8ecff"), C("c8a01a", "ffe05a", "fffac0"), C("b83a78", "ff7ab0", "ffd0e4") };
            var s = new SoftCanvas(18, 12, "1c2440");
            s.Shape(SoftCanvas.Tri(1f, 2f, 1f, 10f, 7f, 6f), cols[kind % 4]).Shape(SoftCanvas.Ball(10.5f, 6f, 5.6f, 3.8f), cols[kind % 4], true, (x, y) => kind % 2 == 0 && Mathf.Abs(x - 10f) < 1.1f ? C("d8e0f0", "ffffff", "ffffff") : null);
            return s.Dot(13f, 7f, 1, 2, "1c1830").c.ToSprite("Poisson", new Vector2(0.5f, 0.5f));
        });

        public static Sprite Bubble(int size) => Cached("bulle_" + size, () =>
        {
            var c = new PixelCanvas(size, size);
            float r = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r));
                    if (d <= r) c.Set(x, y, d > r - 1.2f ? new Color32(210, 250, 255, 190) : new Color32(170, 230, 255, 50));
                }
            c.Set(size / 3, size - 1 - size / 3, new Color32(255, 255, 255, 240));
            return c.ToSprite("Bulle", new Vector2(0.5f, 0.5f));
        });

        // ------------------------------------------------------------------ Les créatures (de profil, tournées vers la droite)

        public static SoftCanvas Draw(string id, float a)
        {
            switch (id)
            {
                case "Bullotin": return Puffer(a);
                case "Corallin": return Hermit(a);
                case "Perlune": return Seahorse(a);
                case "Voilombre": return Ray(a);
                case "Lanterneau": return Angler(a);
                case "Umibozu": return Giant(a);
                default: return null;
            }
        }

        static SoftCanvas Puffer(float a)
        {
            var s = new SoftCanvas(32, 30, "4a2c1c");
            float puff = Sin(a) * 1f, y = 15f + Sin(a + 1f) * 0.8f, r = 9.6f + puff;
            var skin = C("d89a2a", "ffcf54", "fff0a8");
            for (int i = 0; i < 12; i++) // les piquants
            {
                float t = i / 12f * Pi * 2f + 0.2f, n = 0.2f;
                s.Shape(SoftCanvas.Tri(15f + Cos(t - n) * r, y + Sin(t - n) * r * 0.94f, 15f + Cos(t) * (r + 3.4f), y + Sin(t) * (r + 3.2f), 15f + Cos(t + n) * r, y + Sin(t + n) * r * 0.94f), C("b87a20", "e0a83a", "ffd878"));
            }
            s.Shape(SoftCanvas.Tri(1f, y + 4f + Sin(a * 2f), 1f, y - 4f + Sin(a * 2f), 7f, y), C("c8641e", "f08a3a", "ffc07a"));
            s.Shape(SoftCanvas.Ball(15f, y, r, r * 0.94f), skin, true, (x, py) => py < y - 3f + Sin(x * 0.6f) * 0.8f ? C("e8d8b8", "fff6e4", "ffffff") : null);
            s.Shape(SoftCanvas.Ball(12f, y - 1f, 2.6f, 2f + Sin(a * 2f) * 0.8f), C("c8641e", "f08a3a", "ffc07a"));
            s.Dot(10f, y + 5f, 2, 1, "d89a2a").Dot(14f, y + 7f, 2, 1, "d89a2a");
            return s.Eye(17f, y + 1f, 3, 3, "2a1a18").Eye(22f, y + 1f, 2, 3, "2a1a18").Dot(20f, y - 3f, 2, 2, "8a3a2a").Dot(16f, y - 2f, 2, 1, "ffa07a");
        }

        static SoftCanvas Hermit(float a)
        {
            var s = new SoftCanvas(36, 32, "3a1c28");
            float step = Sin(a) * 1.4f, y = Mathf.Abs(Sin(a)) * 0.8f;
            var crab = C("c84a34", "f27a54", "ffb890");
            for (int i = 0; i < 4; i++) { float k = Sin(a + i * Pi) * 1.6f; s.Shape(SoftCanvas.Limb(15f + i * 3.4f, 7f + y, 13f + i * 4.4f + k, 1.6f, 1.3f, 0.8f), crab); }
            // la coquille, et le corail qui a poussé dessus
            var coral = C("b82a68", "f05a94", "ffb8d0");
            s.Shape(SoftCanvas.Limb(9f, 19f + y, 5f, 28f + y, 1.7f, 1.3f), coral).Shape(SoftCanvas.Limb(7f, 24f + y, 11f, 29f + y, 1.4f, 1.1f), coral).Shape(SoftCanvas.Limb(14f, 20f + y, 17f, 27f + y, 1.6f, 1.2f), coral);
            s.Shape(SoftCanvas.Ball(12f, 13f + y, 10.4f, 9f), C("8a6ab0", "bca0dc", "eedcff"), true, (x, py) => Mathf.Abs(Sin(Mathf.Sqrt((x - 12f) * (x - 12f) + (py - 13f - y) * (py - 13f - y)) * 0.85f - Mathf.Atan2(py - 13f - y, x - 12f))) < 0.26f ? C("6a4c90", "8a6ab0", "a888cc") : null);
            s.Shape(SoftCanvas.Ball(23.5f, 9f + y, 5.6f, 4.8f), crab);
            s.Shape(SoftCanvas.Limb(24f, 12f + y, 24f, 17f + y, 0.9f, 0.8f), crab).Shape(SoftCanvas.Limb(27f, 12f + y, 28f, 16.4f + y, 0.9f, 0.8f), crab);
            s.Shape(SoftCanvas.Limb(26f, 7f + y, 31f, 6f + y + step * 0.6f, 1.6f, 1.6f), crab).Shape(SoftCanvas.Ball(32f, 8f + y + step * 0.6f, 3f, 3.4f), crab).Dot(33f, 9f + y + step * 0.6f, 2, 1, "3a1c28");
            return s.Dot(23f, 17f + y, 3, 3, "ffffff").Dot(24f, 17f + y, 2, 2, "2a1a28").Dot(27f, 16f + y, 3, 3, "ffffff").Dot(28f, 16f + y, 2, 2, "2a1a28").Dot(24f, 7f + y, 3, 1, "8a2a24");
        }

        static SoftCanvas Seahorse(float a)
        {
            var s = new SoftCanvas(36, 48, "3c3068");
            float y = Sin(a) * 1.2f, w = Sin(a * 2f);
            var pearl = C("a898d8", "dcd4fa", "ffffff");
            var pink = C("d87ab0", "ffb4d8", "ffe8f4");
            var band = C("8a7ac0", "bcaef0", "e0d8ff");
            // la queue en spirale, le corps en S
            var path = new[] { new Vector2(17f, 24f), new Vector2(13f, 17f), new Vector2(13f, 11f), new Vector2(17f, 6f), new Vector2(22f, 6f), new Vector2(23f, 10f), new Vector2(19.6f, 11f) };
            for (int i = 0; i < path.Length - 1; i++) s.Shape(SoftCanvas.Limb(path[i].x, path[i].y + y, path[i + 1].x, path[i + 1].y + y, 4.4f - i * 0.6f, 3.8f - i * 0.6f), pearl, true, (x, py) => Mathf.Repeat(py - y, 4f) < 1f ? band : null);
            s.Shape(SoftCanvas.Tri(12f, 29f + y, 3f, 33f + y + w * 1.6f, 4f, 22f + y - w * 1.6f), pink, true, (x, py) => Mathf.Repeat(py + x * 0.4f, 4f) < 1f ? C("b85890", "d87ab0", "f0a0c8") : null);
            s.Shape(SoftCanvas.Ball(17f, 26f + y, 7f, 8f), pearl, true, (x, py) => Mathf.Repeat(py - y + (x - 17f) * 0.2f, 4f) < 1f ? band : null);
            s.Shape(SoftCanvas.Limb(17f, 31f + y, 19f, 37f + y, 4.6f, 4.4f), pearl);
            for (int i = 0; i < 4; i++) s.Shape(SoftCanvas.Tri(15f - i * 1.4f, 42f + y - i * 4f, 9f - i * 1.4f, 45f + y - i * 4.6f, 13f - i * 1.2f, 37f + y - i * 3.6f), pink);
            s.Shape(SoftCanvas.Ball(19f, 38f + y, 6f, 5.4f), pearl).Shape(SoftCanvas.Limb(23f, 36.6f + y, 31f, 34.6f + y, 2.4f, 1.8f), pearl);
            s.Shape(SoftCanvas.Ball(18f, 27f + y, 2.6f, 2.6f), C("c8a040", "ffe49a", "ffffff")); // la perle qu'il porte
            return s.Eye(19f, 37f + y, 3, 4, "3a2a68").Dot(18f, 35f + y, 2, 1, "ffa8d0");
        }

        static SoftCanvas Ray(float a)
        {
            var s = new SoftCanvas(60, 42, "101838");
            float y = 19f + Sin(a) * 1.2f, f = Sin(a) * 7f;
            var skin = C("243a78", "3c5cac", "7c9ce0");
            var belly = C("b8c8e8", "e8f0ff", "ffffff");
            s.Shape(SoftCanvas.Limb(18f, y, 3f, y + 3f + Sin(a + 1f) * 3f, 1.8f, 0.6f), skin);
            s.Shape(SoftCanvas.Tri(22f, y + 2f, 24f, y + 13f + f, 44f, y + 3f), C("1c2c60", "2c468c", "5674c0")); // l'aile du fond
            s.Shape(SoftCanvas.Ball(32f, y, 16f, 6.4f), skin, true, (x, py) => py < y - 2f ? belly : null);
            s.Shape(SoftCanvas.Tri(18f, y + 1f, 25f, y - 13f - f, 46f, y + 1f), skin, true, (x, py) => py < y - 10f - f * 0.8f ? C("6a8ad0", "a0c0f4", "e0f0ff") : null); // l'aile de devant
            foreach (var (x, dy) in new[] { (24f, 1f), (30f, 2f), (36f, 1f), (28f, -4f), (33f, -3f) }) s.Dot(x, y + dy, 2, 2, "8af0ff").Dot(x, y + dy + 1f, 1, 1, "ffffff");
            s.Shape(SoftCanvas.Limb(45f, y + 3f, 52f, y + 5f, 2f, 1f), skin).Shape(SoftCanvas.Limb(45f, y - 2f, 52f, y - 3f, 2f, 1f), skin);
            return s.Eye(42f, y + 1f, 3, 3, "ffe86a").Dot(43f, y - 3f, 3, 1, "101838");
        }

        static SoftCanvas Angler(float a)
        {
            var s = new SoftCanvas(64, 58, "0c0c20");
            float y = 22f + Sin(a) * 1.4f, jaw = 2f + Mathf.Max(0f, Sin(a)) * 2f;
            var skin = C("2c2450", "483c7c", "7c6cb8");
            var fin = C("5a2a78", "8a4ab0", "c88ae8");
            var tooth = C("b8c4d8", "f0f6ff", "ffffff");
            s.Shape(SoftCanvas.Tri(1f, y + 12f + Sin(a * 2f) * 2f, 2f, y - 11f + Sin(a * 2f) * 2f, 15f, y), fin, true, (x, py) => Mathf.Repeat(py, 5f) < 1.2f ? skin : null);
            s.Shape(SoftCanvas.Tri(17f, y + 13f, 14f, y + 26f, 33f, y + 17f), fin);
            // la lanterne
            float lx = 55f + Sin(a) * 1.6f, ly = y + 22f + Cos(a) * 1.4f;
            s.Shape(SoftCanvas.Limb(34f, y + 15f, 42f, y + 29f, 1.8f, 1.2f), skin).Shape(SoftCanvas.Limb(42f, y + 29f, lx, ly + 3f, 1.2f, 0.8f), skin);
            s.Shape(SoftCanvas.Ball(lx, ly, 5f, 5.4f), C("e89a2a", "ffe06a", "fffbd0")).Dot(lx - 1f, ly, 3, 3, "ffffff");
            s.Shape(SoftCanvas.Ball(30f, y, 19f, 17f), skin, true, (x, py) => Mathf.Abs(Sin(x * 0.5f) * Cos(py * 0.5f)) > 0.93f ? C("6a9ad0", "8ad0ff", "e0faff") : null);
            // la gueule
            s.Shape(SoftCanvas.Ball(41f, y - 5f - jaw * 0.4f, 12f, 5f + jaw), C("5a1030", "8a1c44", "b03a5c"));
            s.Shape(SoftCanvas.Ball(40f, y - 12f - jaw, 13f, 4.6f), skin);
            for (int i = 0; i < 5; i++)
            {
                float x = 32f + i * 4.6f;
                s.Shape(SoftCanvas.Tri(x - 1.8f, y + 1f, x, y - 5f, x + 1.8f, y + 1f), tooth).Shape(SoftCanvas.Tri(x + 0.4f, y - 10f - jaw, x + 2.2f, y - 4.6f - jaw, x + 4f, y - 10f - jaw), tooth);
            }
            s.Shape(SoftCanvas.Ball(22f, y - 3f, 5f, 3.6f + Sin(a * 2f)), fin);
            return s.Shape(SoftCanvas.Ball(40f, y + 7f, 4.4f, 4.4f), C("4ac0d0", "a8fff0", "ffffff")).Dot(41f, y + 6f, 2, 4, "0c0c20");
        }

        /// <summary>Umibozu : une vague qui s'est levée. Pas de bouche, une barbe d'algues, une crête d'écume et deux yeux comme des phares.</summary>
        static SoftCanvas Giant(float a)
        {
            var s = new SoftCanvas(120, 108, "04202c");
            float y = Sin(a) * 1.8f, w = Sin(a + 1f);
            var body = C("125064", "1f8090", "6cc8c4");
            var deep = C("0c3a4c", "125064", "1f8090");
            var foam = C("8ad0dc", "d0f6f8", "ffffff");
            var weed = C("1c5a3c", "35905a", "8ad888");
            string[] Flow(float x, float py) => Mathf.Repeat(py + Sin(x * 0.16f + a) * 3f, 12f) < 1.5f ? deep : null;
            // les bras : deux grandes vagues qui retombent en griffes d'écume
            void Arm(float x, float hy, int side)
            {
                s.Shape(SoftCanvas.Limb(x - side * 16f, 16f, x, hy, 11f, 7f), body, true, Flow);
                for (int i = 0; i < 3; i++) s.Shape(SoftCanvas.Limb(x - side * (2f - i * 3f), hy + 6f - i * 2f, x + side * (6f + i * 2.4f), hy + 9f - i * 8f + Sin(a + i) * 1.5f, 3.4f, 1f), foam);
            }
            Arm(19f, 48f + w * 3f, -1);
            // le corps monte d'un seul élan jusqu'à la tête
            s.Shape(SoftCanvas.Limb(58f, 12f, 60f, 66f + y, 35f, 25f), body, true, Flow);
            s.Shape(SoftCanvas.Ball(61f, 68f + y, 26f, 25f), body);
            // la crête d'écume
            for (int i = 0; i < 7; i++)
            {
                float t = Pi * (0.2f + i * 0.1f), bx = 61f + Cos(t) * 24f, by = 68f + y + Sin(t) * 23f;
                s.Shape(SoftCanvas.Tri(bx - 5f, by, bx - 7f + Sin(a + i) * 1.6f, by + 12f - Mathf.Abs(i - 3) * 1.8f, bx + 5f, by), foam);
            }
            // les yeux : une lumière, sans pupille
            foreach (var (x, r) in new[] { (58f, 6.4f), (76f, 5.4f) })
                s.Shape(SoftCanvas.Ball(x, 70f + y, r + 2.4f, r * 0.8f + 2.2f), deep, false).Shape(SoftCanvas.Ball(x, 70f + y, r, r * 0.8f), C("ffc84a", "fff2a0", "ffffff"), false);
            s.Shape(SoftCanvas.Limb(49f, 80f + y, 63f, 75f + y, 2f, 1.6f), deep, false).Shape(SoftCanvas.Limb(71f, 75f + y, 83f, 79f + y, 1.6f, 2f), deep, false);
            // la barbe d'algues
            for (int i = 0; i < 9; i++)
            {
                float x = 45f + i * 4.6f, len = 18f + (4 - Mathf.Abs(i - 4)) * 4f;
                s.Shape(SoftCanvas.Limb(x, 58f + y - Mathf.Abs(i - 4) * -0.6f, x + Sin(a + i * 0.8f) * 3f, 58f + y - len, 2.8f, 0.9f), weed);
            }
            // des coquillages accrochés, et un tourbillon sur le ventre
            for (int i = 0; i < 46; i++) { float t = i / 46f, b = t * 13f + a; s.Dot(60f + Cos(b) * 15f * t, 27f + Sin(b) * 8f * t, 2, 1, i % 4 == 0 ? "ffffff" : "a8f0f0"); }
            foreach (var (x, py) in new[] { (38f, 50f), (84f, 48f), (88f, 60f) }) s.Shape(SoftCanvas.Ball(x, py + y, 3.4f, 3f), C("c87a94", "f2b4bc", "ffe8e0"));
            Arm(102f, 44f - w * 3f, 1);
            for (int i = 0; i < 12; i++) s.Shape(SoftCanvas.Ball(7f + i * 9.6f, 5f + Sin(a + i * 1.3f) * 1.6f, 7f, 4.6f), i % 2 == 0 ? foam : body);
            return s;
        }
    }
}
