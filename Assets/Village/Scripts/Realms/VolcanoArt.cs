using System.Collections.Generic;
using UnityEngine;

namespace Village.Realms
{
    /// <summary>
    /// Kazan, le volcan : le sol et ses rivières de lave, les décors, les trois créatures, et Wanyūdō, la roue de feu.
    /// (Le monde lui-même est construit dans Volcano.cs.)
    /// </summary>
    public static class VolcanoArt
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

        public const int W = 54, Height = 44;
        /// <summary>Le chemin de cendre, de l'arrivée (en bas) au cratère (en haut), en cases.</summary>
        public static readonly Vector2[] Trail = { new Vector2(27f, 1f), new Vector2(27f, 9f), new Vector2(17f, 14f), new Vector2(20f, 23f), new Vector2(31f, 26f), new Vector2(29f, 33f) };
        public static readonly Vector2 Crater = new Vector2(28f, 35.5f), Forge = new Vector2(40f, 15f), Camp = new Vector2(12f, 15f);

        static float Road(float cx, float cy)
        {
            float road = 99f;
            for (int i = 0; i < Trail.Length - 1; i++) road = Mathf.Min(road, RealmArt.ToSegment(cx, cy, Trail[i], Trail[i + 1]));
            return Mathf.Min(road, Mathf.Min(RealmArt.ToSegment(cx, cy, Trail[1], Forge - new Vector2(0f, 1.5f)), RealmArt.ToSegment(cx, cy, Trail[2], Camp)));
        }

        static float Around(float cx, float cy, Vector2 at, float rx, float ry) { float dx = (cx - at.x) / rx, dy = (cy - at.y) / ry; return dx * dx + dy * dy; }

        /// <summary>À quel point c'est de la lave : plus de 0 = on brûle (en pixels du sol).</summary>
        static float Heat(float x, float y)
        {
            float cx = x / 16f, cy = y / 16f;
            if (cx < 1f || cy < 1.4f || cx > W - 1f || cy > Height - 1f) return -1f;
            float safe = Mathf.Min(Road(cx, cy) - 1.9f, 4f); // ni sur le chemin, ni au camp, ni à la forge, ni dans le cratère
            safe = Mathf.Min(safe, (Mathf.Sqrt(Around(cx, cy, Forge, 5f, 3.6f)) - 1f) * 4f);
            safe = Mathf.Min(safe, (Mathf.Sqrt(Around(cx, cy, Camp, 4.6f, 3.4f)) - 1f) * 4f);
            safe = Mathf.Min(safe, Mathf.Min(Mathf.Min(cx, W - cx), Mathf.Min(cy, Height - cy)) - 1.6f + RealmArt.Noise(x, y, 20f) * 1.2f); // le bord du monde
            float ring = Around(cx, cy, Crater, 13f, 7.4f);
            if (ring < 1f) return -1f;
            if (ring < 1.34f && Road(cx, cy) > 2.6f) return 1f; // le cratère est entouré de lave
            float n = RealmArt.Noise(x, y, 62f) * 0.75f + RealmArt.Noise(x + 500f, y, 25f) * 0.25f;
            return Mathf.Min((n - 0.62f) * 8f, safe);
        }
        public static bool Lava(Vector2 cell) => Heat(cell.x * 16f, cell.y * 16f) > 0.12f;

        public static Sprite Ground()
        {
            Color32 rock = H("3c2c34"), rock2 = H("46343c"), dark = H("2e2028"), light = H("5c4650"), ash = H("6e5c60"), ash2 = H("7e6a6c"), ashL = H("94807e"), crust = H("1e1218"), lava = H("ff7a24"), lava2 = H("ffa83a"), hot = H("ffe48a"), red = H("d8401c"), rune = H("ff9a4a");
            return RealmArt.Paint("volcan", W, Height, (x, y) =>
            {
                float h = Heat(x, y);
                if (h > 0f)
                {
                    if (h < 0.1f) return crust;
                    if (h < 0.22f) return red;
                    float f = RealmArt.Noise(x + y * 0.4f, y * 1.6f, 13f);
                    if (f > 0.8f) return hot;
                    if (f < 0.2f && RealmArt.Noise(x, y, 6f) > 0.5f) return red; // une croûte qui flotte
                    return f > 0.56f ? lava2 : lava;
                }
                if (h > -0.12f) return light;
                float cx = x / 16f, cy = y / 16f, n = RealmArt.Noise(x, y, 18f);
                float ring = Around(cx, cy, Crater, 13f, 7.4f);
                if (ring < 1f) // le cratère : une grande roue gravée dans la pierre
                {
                    float dx = cx - Crater.x, dy = (cy - Crater.y) * 1.5f, d = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx);
                    if (Mathf.Abs(d - 6f) < 0.12f || Mathf.Abs(d - 5.4f) < 0.06f || (d < 5.4f && d > 1.5f && Mathf.Abs(Sin(a * 4f)) < 0.13f / (d * 0.3f + 0.2f)) || Mathf.Abs(d - 1.5f) < 0.1f) return rune;
                    return n > 0.6f ? dark : RealmArt.Rnd(x, y) > 0.99f ? light : rock;
                }
                float road = Road(cx, cy) + (n - 0.5f) * 0.6f;
                if (road < 1f) { float r = RealmArt.Rnd(x / 2, y / 2); return r > 0.92f ? ashL : r > 0.6f ? ash2 : ash; }
                float crack = RealmArt.Noise(x, y, 26f);
                if (Mathf.Abs(crack - 0.5f) < 0.012f) return RealmArt.Noise(x, y, 40f) > 0.6f ? red : crust; // des fissures, parfois rouges
                if (RealmArt.Rnd(x / 3 + 40, y / 2) > 0.988f) return light;
                return n > 0.62f ? rock2 : n < 0.25f ? dark : rock;
            });
        }

        // ------------------------------------------------------------------ Les décors

        static readonly string[] Basalt = { "241a24", "443440", "725a66" }, Magma = { "d8401c", "ff8a2a", "ffe48a" }, Iron = { "3a3440", "605868", "9a90a4" };

        /// <summary>Des colonnes de basalte : 0 = trois hautes, 1 = cinq petites.</summary>
        public static Sprite Rock(int kind) => Cached("basalte" + kind, () =>
        {
            var s = new SoftCanvas(34, kind == 0 ? 44 : 28, "140c12");
            var cols = kind == 0 ? new[] { (9f, 24f, 5f), (25f, 20f, 5f), (17f, 36f, 6f) } : new[] { (6f, 10f, 4f), (28f, 12f, 4f), (13f, 18f, 4.6f), (22f, 16f, 4.6f), (17f, 9f, 5f) };
            foreach (var (x, h, r) in cols)
                s.Shape(SoftCanvas.Box(x, h / 2f, r, h / 2f, 1f), Basalt, true, (px, py) => Mathf.Abs(px - x + r * 0.3f) < 0.7f ? C("140c12", "2c2029", "443440") : null).Shape(SoftCanvas.Ball(x, h, r, r * 0.5f), C("443440", "725a66", "9c828c"));
            s.Dot(12f, 5f, 1, 5, "ff8a2a").Dot(13f, 9f, 1, 3, "ffc24a");
            return s.c.ToSprite("Basalte", Foot);
        });

        /// <summary>Un arbre brûlé, avec encore une braise ou deux.</summary>
        public static Sprite DeadTree() => Cached("arbre_brule", () =>
        {
            var s = new SoftCanvas(40, 46, "140c12");
            var c = C("1e1418", "3a2a2e", "5e484a");
            s.Shape(SoftCanvas.Limb(20f, 1f, 19f, 22f, 4f, 2.8f), c);
            foreach (var (x0, y0, x1, y1, r) in new[] { (19f, 14f, 8f, 26f, 2.2f), (8f, 26f, 5f, 36f, 1.4f), (19f, 20f, 30f, 32f, 2.2f), (30f, 32f, 36f, 34f, 1.2f), (30f, 32f, 29f, 42f, 1.2f), (19f, 22f, 17f, 38f, 1.8f), (8f, 26f, 3f, 27f, 1f) }) s.Shape(SoftCanvas.Limb(x0, y0, x1, y1, r, r * 0.5f), c);
            foreach (var (x, y) in new[] { (5f, 36f), (29f, 41f), (17f, 37f), (36f, 34f), (20f, 9f) }) s.Dot(x, y, 2, 2, "ff8a2a").Dot(x, y + 1f, 1, 1, "ffe48a");
            return s.c.ToSprite("Arbre brûlé", Foot);
        });

        /// <summary>La pierre de feu, à récolter.</summary>
        public static Sprite Node(bool full) => Cached("pierre_feu" + full, () =>
        {
            var s = new SoftCanvas(30, 28, "140c12");
            s.Shape(SoftCanvas.Ball(15f, 4f, 13f, 4f), Basalt).Shape(SoftCanvas.Ball(15f, 10f, 11f, full ? 9f : 5f), Basalt, true, (x, y) => full && Mathf.Abs(Sin(x * 0.55f + y * 0.4f)) < 0.17f ? Magma : null);
            if (full) foreach (var (x, h, r) in new[] { (9f, 19f, 2.8f), (20f, 20f, 3f), (15f, 25f, 3.6f) }) s.Shape(SoftCanvas.Tri(x - r, 11f, x, h, x + r, 11f), Magma);
            return s.c.ToSprite("Pierre de feu", Foot);
        });

        /// <summary>La forge ancienne : un masque de pierre, la gueule pleine de lave.</summary>
        public static Sprite AncientForge() => Cached("forge_ancienne", () =>
        {
            var s = new SoftCanvas(84, 74, "140c12");
            var stone = C("3a2e38", "64505c", "9a828a");
            string[] Brick(float x, float y) => Mathf.Repeat(y, 8f) < 1f || Mathf.Repeat(x + Mathf.FloorToInt(y / 8f) % 2 * 7f, 14f) < 1f ? C("241a24", "3a2e38", "54424c") : null;
            s.Shape(SoftCanvas.Box(42f, 24f, 36f, 23f, 6f), stone, true, Brick);
            s.Shape(SoftCanvas.Limb(10f, 42f, 3f, 64f, 5f, 1f), Basalt).Shape(SoftCanvas.Limb(74f, 42f, 81f, 64f, 5f, 1f), Basalt);
            s.Shape(SoftCanvas.Ball(42f, 46f, 26f, 18f), stone);
            s.Shape(SoftCanvas.Box(42f, 15f, 21f, 14f, 8f), C("1c0c10", "2c1418", "3c1c20")).Shape(SoftCanvas.Ball(42f, 9f, 18f, 7f), Magma).Shape(SoftCanvas.Ball(42f, 10f, 10f, 4f), C("ff8a2a", "ffd25a", "fff8d0"), false);
            for (int i = 0; i < 5; i++) s.Shape(SoftCanvas.Tri(26f + i * 8f - 3.4f, 29f, 26f + i * 8f, 20f, 26f + i * 8f + 3.4f, 29f), C("c8b8a0", "f0e4cc", "ffffff"));
            foreach (float x in new[] { 30f, 54f }) s.Shape(SoftCanvas.Ball(x, 46f, 6f, 5f), C("1c0c10", "2c1418", "3c1c20")).Shape(SoftCanvas.Ball(x, 45.4f, 3f, 3f), Magma);
            s.Shape(SoftCanvas.Limb(21f, 55f, 37f, 51f, 2.6f, 2f), Basalt).Shape(SoftCanvas.Limb(63f, 55f, 47f, 51f, 2.6f, 2f), Basalt).Shape(SoftCanvas.Ball(42f, 60f, 4f, 4f), Magma);
            s.Shape(SoftCanvas.Box(42f, 31f, 24f, 1.8f, 0.6f), Iron);
            return s.c.ToSprite("Forge ancienne", Foot);
        });

        /// <summary>L'autel de Wanyūdō : une vieille roue de char, plantée dans la pierre.</summary>
        public static Sprite Altar() => Cached("autel_feu", () =>
        {
            var s = new SoftCanvas(52, 56, "140c12");
            s.Shape(SoftCanvas.Ball(26f, 5f, 23f, 5f), Basalt);
            Wheel(s, 26f, 30f, 21f, 0.3f, C("3a2018", "6a3a24", "a06438"));
            foreach (var (x, y) in new[] { (10f, 44f), (42f, 40f), (26f, 52f) }) s.Shape(SoftCanvas.Tri(x - 3f, y, x + 0.6f, y + 8f, x + 3f, y), Magma, false);
            return s.c.ToSprite("Roue de char", Foot);
        });

        /// <summary>La tente de Homura : des peaux tendues, un feu devant.</summary>
        public static Sprite Tent() => Cached("tente", () =>
        {
            var s = new SoftCanvas(70, 52, "1c1014");
            var cloth = C("8a3424", "c85a38", "f09a64");
            s.Shape(SoftCanvas.Tri(4f, 2f, 34f, 46f, 66f, 2f), cloth, true, (x, y) => Mathf.Repeat(y, 13f) < 3f ? C("a87038", "e8b868", "ffe4a8") : null);
            s.Shape(SoftCanvas.Tri(24f, 2f, 34f, 27f, 46f, 2f), C("1c1014", "2c1a1c", "3c2426"));
            s.Shape(SoftCanvas.Limb(34f, 44f, 28f, 51f, 1.2f, 0.8f), Iron).Shape(SoftCanvas.Limb(34f, 44f, 41f, 51f, 1.2f, 0.8f), Iron);
            return s.c.ToSprite("Tente", Foot);
        });

        static void Wheel(SoftCanvas s, float cx, float cy, float r, float turn, string[] wood)
        {
            var hole = C("1c0e12", "28141a", "341c22");
            s.Shape(SoftCanvas.Ball(cx, cy, r, r), wood).Shape(SoftCanvas.Ball(cx, cy, r * 0.78f, r * 0.78f), hole);
            for (int i = 0; i < 8; i++)
            {
                float a = turn + i * Pi / 4f;
                s.Shape(SoftCanvas.Limb(cx, cy, cx + Cos(a) * r * 0.82f, cy + Sin(a) * r * 0.82f, r * 0.075f, r * 0.06f), wood);
                s.Shape(SoftCanvas.Ball(cx + Cos(a + 0.39f) * r * 0.9f, cy + Sin(a + 0.39f) * r * 0.9f, r * 0.045f + 0.5f, r * 0.045f + 0.5f), Iron);
            }
            s.Shape(SoftCanvas.Ball(cx, cy, r * 0.26f, r * 0.26f), wood);
        }

        // ------------------------------------------------------------------ Les créatures (de profil, tournées vers la droite)

        public static SoftCanvas Draw(string id, float a)
        {
            switch (id)
            {
                case "Braselin": return Lizard(a);
                case "Cendreluve": return AshMoth(a);
                case "Scorilave": return Scorpion(a);
                case "Wanyudo": return FireWheel(a);
                default: return null;
            }
        }

        static void Flame(SoftCanvas s, float x, float y, float w, float h, float a, bool outline = true)
        {
            float lean = Sin(a + x) * w * 0.3f;
            s.Shape(SoftCanvas.Tri(x - w, y, x + lean, y + h + Sin(a * 2f + x) * h * 0.14f, x + w, y), C("d8401c", "ff7a24", "ffb43c"), outline);
            s.Shape(SoftCanvas.Tri(x - w * 0.5f, y, x + lean * 0.6f, y + h * 0.6f, x + w * 0.5f, y), C("ffa83a", "ffd25a", "fff8d0"), false);
        }

        /// <summary>Braselin : un petit lézard qui a toujours trop chaud, sauf au bout de la queue, où il a TRÈS chaud.</summary>
        static SoftCanvas Lizard(float a)
        {
            var s = new SoftCanvas(38, 30, "2a1014");
            float y = Mathf.Abs(Sin(a)) * 1f, step = Sin(a) * 1.8f;
            var skin = C("a8301c", "e85a2c", "ffa45a");
            var belly = C("e8a050", "ffdc90", "fff6d0");
            s.Shape(SoftCanvas.Limb(12f, 8f + y, 5f, 9f + y, 2.6f, 1.6f), skin).Shape(SoftCanvas.Limb(5f, 9f + y, 4f, 15f + y, 1.6f, 1f), skin);
            Flame(s, 4.4f, 15f + y, 3.4f, 10f, a);
            foreach (var (x, k) in new[] { (12f, 1f), (21f, -1f) }) s.Shape(SoftCanvas.Limb(x, 7f + y, x + step * k + 1f, 2.4f, 2f, 1.5f), skin);
            s.Shape(SoftCanvas.Limb(11f, 9f + y, 22f, 10f + y, 4.6f, 4.8f), skin, true, (x, py) => py < 7.6f + y ? belly : null);
            for (int i = 0; i < 4; i++) s.Shape(SoftCanvas.Tri(9f + i * 4f, 13f + y, 10.4f + i * 4f, 17.4f + y, 13f + i * 4f, 13.6f + y), C("ffa83a", "ffd25a", "fff8d0"));
            s.Shape(SoftCanvas.Ball(26f, 14f + y, 6.6f, 5.4f), skin).Shape(SoftCanvas.Ball(30.6f, 12.6f + y, 4f, 3.2f), skin, true, (x, py) => py < 11.8f + y ? belly : null);
            return s.Eye(27f, 14f + y, 3, 4, "2a1014").Dot(33f, 13f + y, 1, 1, "5a1810").Dot(25f, 12f + y, 2, 1, "ffd0a0").Dot(30f, 11f + y, 4, 1, "5a1810");
        }

        /// <summary>Cendreluve : une phalène née d'une braise. Ses ailes sont en cendre, et le bord brûle encore.</summary>
        static SoftCanvas AshMoth(float a)
        {
            var s = new SoftCanvas(46, 40, "1e141c");
            float y = 16f + Sin(a) * 1.4f, f = Cos(a);
            var ash = C("564a54", "84767e", "b8a8a8");
            var ember = C("d8401c", "ff8a2a", "ffe48a");
            void Wing(float x1, float y1, float r, string[] c)
            {
                s.Shape(SoftCanvas.Limb(22f, y + 3f, x1, y1, 3f, r), c, true, (x, py) => { float dx = x - x1, dy = py - y1; float d = Mathf.Sqrt(dx * dx + dy * dy); return d > r - 1.9f && d < r + 0.5f && x < x1 + r * 0.6f ? ember : d < r * 0.36f ? C("2e2028", "443440", "5e4a56") : null; });
            }
            Wing(11f, y + 10f + f * 5f, 8.4f, C("463a44", "6c606a", "988a90"));
            Wing(12f, y - 3f - f * 2f, 5.6f, ash);
            Wing(17f, y + 12f + f * 6f, 8f, ash);
            s.Shape(SoftCanvas.Limb(16f, y - 3f, 27f, y + 3f, 3f, 3.8f), C("6c4a44", "a8746a", "e0b09a"), true, (x, py) => Mathf.Repeat(x, 4f) < 1.2f ? ember : null);
            s.Shape(SoftCanvas.Ball(30f, y + 5f, 5f, 4.8f), C("b8a8a8", "e8dcd4", "ffffff"));
            s.Shape(SoftCanvas.Limb(31f, y + 9f, 36f, y + 15f, 0.9f, 0.6f), ash).Shape(SoftCanvas.Limb(33f, y + 8f, 40f, y + 11f, 0.9f, 0.6f), ash).Dot(36f, y + 15f, 2, 2, "ff8a2a").Dot(40f, y + 11f, 2, 2, "ff8a2a");
            return s.Eye(31f, y + 4f, 3, 4, "1e141c").Dot(29f, y + 2f, 2, 1, "ffb090").Dot(8f, y - 8f, 1, 1, "ffd25a").Dot(14f, y - 11f, 1, 1, "ff8a2a");
        }

        /// <summary>Scorilave : un scorpion dont la carapace n'a jamais fini de refroidir.</summary>
        static SoftCanvas Scorpion(float a)
        {
            var s = new SoftCanvas(66, 54, "140a10");
            float y = Mathf.Abs(Sin(a)) * 0.8f, w = Sin(a);
            var shell = C("2a1c26", "4c3642", "846672");
            string[] Crack(float x, float py) => Mathf.Abs(Sin(x * 0.5f + Sin(py * 0.45f))) < 0.14f ? Magma : null;
            // la queue, qui se recourbe au-dessus du dos
            Vector2[] t = { new Vector2(13f, 14f), new Vector2(5f, 22f), new Vector2(5f, 32f), new Vector2(12f, 40f), new Vector2(22f, 43f) };
            for (int i = 0; i < t.Length; i++) { t[i].x += w * i * 0.5f; t[i].y += y + Cos(a) * i * 0.3f; }
            for (int i = 0; i < t.Length - 1; i++) s.Shape(SoftCanvas.Limb(t[i].x, t[i].y, t[i + 1].x, t[i + 1].y, 4.6f - i * 0.5f, 4f - i * 0.5f), shell, true, Crack);
            var tip = t[4];
            s.Shape(SoftCanvas.Ball(tip.x + 2f, tip.y, 4.4f, 4.2f), Magma).Shape(SoftCanvas.Limb(tip.x + 4f, tip.y - 1f, tip.x + 10f, tip.y - 7f, 2f, 0.5f), C("ffa83a", "ffe48a", "ffffff"));
            for (int i = 0; i < 4; i++)
            {
                float x = 17f + i * 6f, k = Sin(a + i * Pi * 0.9f) * 2f;
                s.Shape(SoftCanvas.Limb(x, 12f + y, x - 4f + i * 1.6f + k * 0.4f, 18f + y, 1.6f, 1.4f), shell).Shape(SoftCanvas.Limb(x - 4f + i * 1.6f + k * 0.4f, 18f + y, x - 7f + i * 3f + k, 2f + Mathf.Max(0f, k), 1.4f, 0.7f), shell);
            }
            s.Shape(SoftCanvas.Ball(24f, 13f + y, 14f, 7.4f), shell, true, Crack).Shape(SoftCanvas.Ball(39f, 13f + y, 8f, 6.4f), shell);
            // les pinces
            foreach (var (oy, c) in new[] { (7f, C("1e141c", "382831", "604a56")), (0f, shell) })
            {
                float px = 52f + w * 1.4f, py = 13f + oy + y;
                s.Shape(SoftCanvas.Limb(43f, 11f + y + oy * 0.4f, px, py, 2.2f, 2.6f), c).Shape(SoftCanvas.Ball(px + 3f, py, 5.4f, 4.4f), c, true, oy == 0f ? Crack : (System.Func<float, float, string[]>)null);
                s.Shape(SoftCanvas.Limb(px + 5f, py + 2.4f, px + 11f, py + 2f + Cos(a) * 1f, 2f, 0.7f), c).Shape(SoftCanvas.Limb(px + 5f, py - 2.6f, px + 11f, py - 1f - Cos(a) * 1f, 1.8f, 0.7f), c);
            }
            return s.Dot(41f, 15f + y, 3, 3, "ffd25a").Dot(42f, 15f + y, 1, 3, "140a10").Dot(38f, 16f + y, 2, 2, "ffd25a").Dot(43f, 10f + y, 3, 1, "ff8a2a");
        }

        /// <summary>Wanyūdō : une roue de char en feu, avec un visage de moine furieux au milieu. Elle tourne pour de vrai.</summary>
        static SoftCanvas FireWheel(float a)
        {
            var s = new SoftCanvas(116, 116, "180a0e");
            const float cx = 58f, cy = 52f, r = 37f;
            float turn = -a / 8f; // huit rayons : un huitième de tour suffit pour que les 4 images s'enchaînent
            for (int i = 0; i < 18; i++) // la couronne de flammes
            {
                float t = i / 18f * Pi * 2f + turn, up = Mathf.Max(0f, Sin(t)), len = 10f + 13f * up + Sin(a + i * 2.1f) * 4f, w = 7f;
                float bx = cx + Cos(t) * r * 0.95f, by = cy + Sin(t) * r * 0.95f, tx = cx + Cos(t) * (r + len) - 5f * (1f - up), ty = cy + Sin(t) * (r + len) + len * 0.35f;
                float nx = -Sin(t) * w, ny = Cos(t) * w;
                s.Shape(SoftCanvas.Tri(bx - nx, by - ny, tx, ty, bx + nx, by + ny), C("c02a18", "ff6a20", "ffa83a"));
                s.Shape(SoftCanvas.Tri(bx - nx * 0.5f, by - ny * 0.5f, Mathf.Lerp(bx, tx, 0.62f), Mathf.Lerp(by, ty, 0.62f), bx + nx * 0.5f, by + ny * 0.5f), C("ffa83a", "ffd25a", "fff8d0"), false);
            }
            Wheel(s, cx, cy, r, turn, C("3c1c18", "743424", "b86038"));
            // le visage
            float f = Sin(a) * 1f;
            var skin = C("a83828", "e0604a", "ffa080");
            s.Shape(SoftCanvas.Ball(cx + 2f, cy + f, 21f, 21f), skin);
            s.Shape(SoftCanvas.Ball(cx - 18f, cy - 1f + f, 4f, 6f), skin);
            s.Shape(SoftCanvas.Ball(cx + 10f, cy - 3f + f, 5.4f, 4.4f), C("c04838", "f07a5c", "ffb898")); // le nez
            foreach (var (ex, big) in new[] { (-3f, 5.4f), (15f, 4.6f) })
            {
                s.Shape(SoftCanvas.Ball(cx + ex, cy + 5f + f, big, big), C("d8c8a0", "fffbe8", "ffffff")).Dot(cx + ex + 0.6f, cy + 4f + f, 3, 4, "180a0e").Dot(cx + ex + 1.6f, cy + 6f + f, 1, 1, "ff4a2a");
            }
            s.Shape(SoftCanvas.Limb(cx - 12f, cy + 15f + f, cx + 5f, cy + 9.6f + f, 3f, 2.2f), C("1c0e12", "341c22", "543038")).Shape(SoftCanvas.Limb(cx + 22f, cy + 13.6f + f, cx + 11f, cy + 9.6f + f, 2.6f, 2.2f), C("1c0e12", "341c22", "543038"));
            // la bouche grande ouverte, les dents, et la barbe de feu
            float open = 5f + Mathf.Abs(Sin(a)) * 1.6f;
            s.Shape(SoftCanvas.Ball(cx + 5f, cy - 12f + f, 11f, open), C("2a0a10", "48141a", "6a2024"));
            for (int i = 0; i < 4; i++) s.Shape(SoftCanvas.Tri(cx - 3f + i * 5f, cy - 12f + open * 0.8f + f, cx - 0.8f + i * 5f, cy - 13f + f, cx + 1.6f + i * 5f, cy - 12f + open * 0.8f + f), C("d8c8a0", "fffbe8", "ffffff"), false);
            s.Shape(SoftCanvas.Tri(cx - 2f, cy - 12f - open * 0.7f + f, cx, cy - 8f + f, cx + 2.6f, cy - 12f - open * 0.7f + f), C("d8c8a0", "fffbe8", "ffffff"), false);
            for (int i = 0; i < 5; i++) { float bx = cx - 8f + i * 6.4f; s.Shape(SoftCanvas.Tri(bx - 3.6f, cy - 17f + f, bx - 2f + Sin(a + i) * 2f, cy - 30f - (i == 2 ? 4f : 0f) + f, bx + 3.6f, cy - 17f + f), C("e8701c", "ffb43c", "fff0a0")); }
            return s;
        }
    }
}
