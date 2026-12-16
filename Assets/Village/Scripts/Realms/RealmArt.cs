using System.Collections.Generic;
using UnityEngine;

namespace Village.Realms
{
    /// <summary>Les sols peints et les décors de la montagne, de la ville, des donjons et du carrefour.</summary>
    public static class RealmArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static Sprite Cached(string key, System.Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }
        static Color32 H(string hex) => PixelCanvas.Hex(hex);
        static string[] C(string a, string b, string c) => new[] { a, b, c };
        static readonly Vector2 Foot = new Vector2(0.5f, 0.04f);

        // ------------------------------------------------------------------ Les sols

        internal static float Rnd(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        /// <summary>Un bruit doux, de 0 à 1 (des taches de la taille donnée, en pixels).</summary>
        internal static float Noise(float x, float y, float size)
        {
            x /= size; y /= size;
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(Mathf.Lerp(Rnd(ix, iy), Rnd(ix + 1, iy), fx), Mathf.Lerp(Rnd(ix, iy + 1), Rnd(ix + 1, iy + 1), fx), fy);
        }

        internal static float ToSegment(float px, float py, Vector2 a, Vector2 b)
        {
            float vx = b.x - a.x, vy = b.y - a.y;
            float t = Mathf.Clamp01(((px - a.x) * vx + (py - a.y) * vy) / (vx * vx + vy * vy + 0.001f));
            float dx = px - a.x - vx * t, dy = py - a.y - vy * t;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>Peint un sol pixel par pixel (gardé en mémoire : on ne le repeint pas à chaque visite).</summary>
        internal static Sprite Paint(string name, int w, int h, System.Func<int, int, Color32> pixel) => Cached("sol_" + name, () =>
        {
            int tw = w * 16, th = h * 16;
            var px = new Color32[tw * th];
            for (int y = 0; y < th; y++)
                for (int x = 0; x < tw; x++) px[y * tw + x] = pixel(x, y);
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false) { name = "Sol " + name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, tw, th), Vector2.zero, 16f, 0, SpriteMeshType.FullRect);
        });

        public const int HubW = 26, HubH = 18;

        /// <summary>Le carrefour : une île de pierre claire dans un ciel d'étoiles.</summary>
        public static Sprite HubGround()
        {
            Color32 sky = H("17122e"), sky2 = H("241a46"), star = H("cfc4ff"), dim = H("6a5aa8"), stone = H("6c6890"), stone2 = H("7a769e"), joint = H("565178"), edge = H("a49cd0"), cliff = H("3a3460"), cliff2 = H("2a2448"), rune = H("7af0e0");
            return Paint("carrefour", HubW, HubH, (x, y) =>
            {
                float Out(float py) { float dx = Mathf.Abs(x - HubW * 8f) - (HubW * 8f - 34f), dy = Mathf.Abs(py - HubH * 8f) - (HubH * 8f - 34f); dx = Mathf.Max(dx + 40f, 0f); dy = Mathf.Max(dy + 40f, 0f); return Mathf.Sqrt(dx * dx + dy * dy) - 40f + Noise(x, py, 14f) * 5f; }
                float v = Out(y);
                if (v > 0f)
                {
                    if (Out(y + 12) <= 0f) return Noise(x, y, 5f) > 0.5f ? cliff : cliff2; // l'épaisseur de l'île
                    float r = Rnd(x, y);
                    return r > 0.9975f ? star : r > 0.993f ? dim : Noise(x, y, 40f) > 0.55f ? sky2 : sky;
                }
                if (v > -2f) return edge;
                float cx = x - HubW * 8f, cy = y - HubH * 8f, d = Mathf.Sqrt(cx * cx + cy * cy);
                if (Mathf.Abs(d - 46f) < 1.2f || Mathf.Abs(d - 40f) < 0.7f || (d < 40f && d > 12f && Mathf.Abs(Mathf.Repeat(Mathf.Atan2(cy, cx) / Mathf.PI * 4f + 0.5f, 1f) - 0.5f) < 0.6f / d)) return rune;
                int row = y / 10, off = row % 2 * 9;
                if (y % 10 == 0 || (x + off) % 18 == 0) return joint;
                return Rnd((x + off) / 18, row) > 0.5f ? stone : stone2;
            });
        }

        public const int RiftW = 36, RiftH = 28;

        /// <summary>La faille : des morceaux arrachés à chaque monde, recollés de travers par une lumière violette.</summary>
        public static Sprite RiftGround()
        {
            Color32 sky = H("120818"), sky2 = H("24103a"), star = H("ff9af0"), crack = H("ff5ae0"), crack2 = H("ffc8f8"), cliff = H("2a1838"), cliff2 = H("1c1028");
            Color32[] a = { H("5c8a4a"), H("e0eaf6"), H("3c4062"), H("6c6890") }, b = { H("527e44"), H("ccdaee"), H("343858"), H("5f5b82") };
            return Paint("faille", RiftW, RiftH, (x, y) =>
            {
                float Out(float py) { float dx = (x - RiftW * 8f) / (RiftW * 8f - 26f), dy = (py - RiftH * 8f) / (RiftH * 8f - 26f); return dx * dx + dy * dy - 1f + (Noise(x, py, 20f) - 0.5f) * 0.12f; }
                if (Out(y) > 0f)
                {
                    if (Out(y + 16) <= 0f) return Noise(x, y, 5f) > 0.5f ? cliff : cliff2;
                    return Rnd(x, y) > 0.997f ? star : Noise(x, y, 34f) > 0.52f ? sky2 : sky;
                }
                float cx = x - RiftW * 8f, cy = y - RiftH * 8f, turn = Mathf.Atan2(cy, cx) / Mathf.PI * 2f + 2f + (Noise(x, y, 26f) - 0.5f) * 0.5f;
                float d = Mathf.Sqrt(cx * cx + cy * cy), part = Mathf.Repeat(turn, 1f), near = Mathf.Min(part, 1f - part) * d * 1.57f;
                if (near < 1.2f || Mathf.Abs(d - 34f - Noise(x, y, 12f) * 8f) < 1f) return crack2;
                if (near < 3f || Mathf.Abs(d - 34f - Noise(x, y, 12f) * 8f) < 2.4f) return crack;
                int zone = d < 38f ? 3 : Mathf.Clamp(Mathf.FloorToInt(Mathf.Repeat(turn, 4f)), 0, 3);
                if (zone >= 2 && (x % 16 == 0 || y % 16 == 0)) return b[zone];
                return Noise(x, y, 9f) > 0.6f ? b[zone] : a[zone];
            });
        }

        public const int MountW = 58, MountH = 48;
        /// <summary>Le sentier de la montagne, de l'arrivée (en bas) à l'arène (en haut), en cases.</summary>
        public static readonly Vector2[] Trail = { new Vector2(29f, 1f), new Vector2(29f, 9f), new Vector2(20f, 14f), new Vector2(22f, 22f), new Vector2(34f, 26f), new Vector2(35f, 33f), new Vector2(29f, 38f) };
        public static readonly Vector2 Lake = new Vector2(45f, 17f), Peak = new Vector2(29f, 40f), Camp = new Vector2(15f, 14f);

        public static Sprite MountainGround()
        {
            Color32 snow = H("e8f0fa"), snow2 = H("d6e2f2"), snow3 = H("f8fcff"), blue = H("bccfe8"), path = H("b8a89c"), path2 = H("a49488"), rock = H("7c84a0"), rock2 = H("6a7290"), rock3 = H("949cb8"), ice = H("8fd0ee"), ice2 = H("b4e6fa"), crack = H("e4f8ff"), rim = H("6aa8d0");
            return Paint("montagne", MountW, MountH, (x, y) =>
            {
                float cx = x / 16f, cy = y / 16f, n = Noise(x, y, 22f);
                // l'arène de pierre, au sommet
                float dx = (cx - Peak.x) / 11.5f, dy = (cy - Peak.y) / 7f, peak = dx * dx + dy * dy + n * 0.18f;
                if (peak < 1f) return peak > 0.93f ? blue : Rnd(x / 2, y / 2) > 0.93f ? rock3 : Noise(x, y, 9f) > 0.55f ? rock : rock2;
                // le lac gelé
                dx = (cx - Lake.x) / 8.5f; dy = (cy - Lake.y) / 5.6f;
                float lake = dx * dx + dy * dy + n * 0.15f;
                if (lake < 1f) return lake > 0.9f ? rim : Mathf.Abs(Noise(x, y, 18f) - 0.5f) < 0.015f ? crack : Noise(x + y, y, 12f) > 0.6f ? ice2 : ice;
                float road = 99f;
                for (int i = 0; i < Trail.Length - 1; i++) road = Mathf.Min(road, ToSegment(cx, cy, Trail[i], Trail[i + 1]));
                road = Mathf.Min(road, ToSegment(cx, cy, Trail[2], Camp)) + (n - 0.5f) * 0.6f;
                if (road < 0.95f) return Rnd(x / 2, y / 2) > 0.88f ? path2 : path;
                if (road < 1.15f) return blue;
                if (Rnd(x, y) > 0.994f) return snow3;
                return n > 0.66f ? snow2 : Noise(x, y, 7f) > 0.8f ? snow3 : snow;
            });
        }

        public const int CityW = 64, CityH = 44;
        /// <summary>Les rues : deux grandes rues (hauteurs) et trois avenues (abscisses), en cases. Largeur 3.</summary>
        public static readonly float[] Streets = { 10f, 27f }, Avenues = { 12f, 32f, 52f };

        public static bool OnRoad(float cx, float cy, float margin = 0f)
        {
            foreach (float s in Streets) if (Mathf.Abs(cy - s) < 1.6f + margin) return true;
            foreach (float a in Avenues) if (Mathf.Abs(cx - a) < 1.6f + margin) return true;
            return false;
        }

        public static Sprite CityGround()
        {
            Color32 tar = H("23243c"), tar2 = H("282a44"), line = H("4af0f8"), dash = H("ff5ac8"), walk = H("565c80"), walk2 = H("616890"), joint = H("474c6c"), curb = H("8a92ba"), slab = H("3c4062"), slab2 = H("434868"), slabJoint = H("30344f"), glow = H("2f6f8c"), rust = H("5a4440"), rust2 = H("664e46"), warn = H("ffcf5a"), dark = H("1b1c2e");
            return Paint("ville", CityW, CityH, (x, y) =>
            {
                float cx = x / 16f, cy = y / 16f;
                float dh = 99f, dv = 99f; // distance au milieu de la rue et de l'avenue les plus proches
                foreach (float s in Streets) dh = Mathf.Min(dh, Mathf.Abs(cy - s));
                foreach (float a in Avenues) dv = Mathf.Min(dv, Mathf.Abs(cx - a));
                float d = Mathf.Min(dh, dv);
                if (d < 1.5f)
                {
                    bool cross = dh < 1.5f && dv < 1.5f;
                    if (cross) return (x + y) % 22 < 2 ? tar : tar2;
                    if (d < 0.07f && (dh < dv ? x : y) % 20 < 11) return dash;
                    if (d > 1.36f && d < 1.43f) return line;
                    float along = dh < dv ? dv : dh; // passages piétons, juste avant un croisement
                    if (along > 1.7f && along < 2.5f && (dh < dv ? y : x) % 6 < 3) return walk2;
                    return Rnd(x / 3, y / 3) > 0.9f ? tar2 : tar;
                }
                if (d < 1.62f) return curb;
                if (d < 2.9f) return x % 12 == 0 || y % 12 == 0 ? joint : Rnd(x / 12, y / 12) > 0.6f ? walk2 : walk;
                bool yard = cx > 34.9f && cx < 49.1f && cy > 29.9f; // le chantier du Titan-9, au nord
                if (cx > 54.9f || yard) // la zone industrielle, à l'est
                {
                    if (yard ? cx < 35.4f || cx > 48.6f || cy < 30.4f : cx < 55.4f) return (x + y) % 16 < 8 ? warn : dark;
                    return x % 24 == 0 || y % 24 == 0 ? dark : Noise(x, y, 11f) > 0.6f ? rust2 : rust;
                }
                if (x % 32 == 0 || y % 32 == 0) return slabJoint;
                if (Mathf.Abs(x % 32 - 16) < 1 && Rnd(x / 32, y / 32) > 0.75f) return glow;
                return Rnd(x / 32, y / 32) > 0.5f ? slab : slab2;
            });
        }

        public const int DungeonW = 24, DungeonH = 68;
        /// <summary>Le bas des trois murs qui séparent les quatre salles, en cases (chaque mur fait 2 cases de haut, avec un passage au milieu).</summary>
        public static readonly int[] DungeonWalls = { 15, 31, 47 };

        public static Sprite DungeonGround(int kind)
        {
            string[][] pal =
            {
                new[] { "4a4a36", "55563e", "36372a", "2c2a22", "6f7a44", "8fa85a" }, // racines
                new[] { "4a6488", "55709a", "385070", "26365a", "86b8e0", "d8f4ff" }, // glace
                new[] { "3a2e50", "44365e", "2a203e", "1c1530", "8a4ac0", "ff5a8a" }, // ombre
            };
            var c = pal[kind];
            Color32 floor = H(c[0]), floor2 = H(c[1]), joint = H(c[2]), wall = H(c[3]), moss = H(c[4]), gem = H(c[5]);
            return Paint("donjon" + kind, DungeonW, DungeonH, (x, y) =>
            {
                int cy = y / 16;
                bool side = x < 20 || x >= DungeonW * 16 - 20 || y < 12 || y >= DungeonH * 16 - 28;
                bool gate = Mathf.Abs(x - DungeonW * 8) < 24;
                foreach (int w in DungeonWalls)
                    if (cy >= w && cy < w + 2)
                    {
                        if (gate) break;
                        side = true;
                        int into = y - w * 16;
                        if (into < 18) return into < 2 ? joint : (y % 8 == 0 || (x + y / 8 % 2 * 8) % 16 == 0) ? wall : into > 15 ? floor2 : joint; // la face du mur
                        break;
                    }
                if (side) return Rnd(x / 4, y / 4) > 0.94f ? joint : wall;
                // des runes entourent le centre de la dernière salle
                float bx = x - DungeonW * 8f, by = y - 58f * 16f, r = Mathf.Sqrt(bx * bx + by * by);
                if (Mathf.Abs(r - 92f) < 1.4f || Mathf.Abs(r - 84f) < 0.8f) return gem;
                if (Noise(x, y, 20f) > 0.74f && Rnd(x, y) > 0.35f) return moss;
                if (x % 20 == 0 || y % 20 == 0) return joint;
                return Rnd(x / 20, y / 20) > 0.5f ? floor : floor2;
            });
        }

        // ------------------------------------------------------------------ La montagne

        public static Sprite SnowPine(int kind) => Cached("sapin_" + kind, () =>
        {
            int h = kind == 0 ? 52 : 40;
            var s = new SoftCanvas(34, h, "1c3440");
            s.Shape(SoftCanvas.Box(17f, 4f, 2.4f, 4f, 0.8f), C("5a3c30", "7a5440", "9a7058"));
            int n = kind == 0 ? 4 : 3;
            for (int i = 0; i < n; i++)
            {
                float y = 6f + i * 10f, r = 15f - i * 3.2f;
                s.Shape(SoftCanvas.Tri(17f - r, y, 17f, y + 17f, 17f + r, y), C("2c5c5a", "3f7a70", "62a08c"), true, (x, py) => py > y + 6.5f - Mathf.Abs(x - 17f) * 0.25f + Mathf.Sin(x * 1.7f + i) * 1.2f ? C("bcd2ea", "e8f2fc", "ffffff") : null);
            }
            return s.c.ToSprite("Sapin enneigé", Foot);
        });

        public static Sprite SnowRock(int kind) => Cached("roche_" + kind, () =>
        {
            var s = new SoftCanvas(kind == 0 ? 34 : 24, kind == 0 ? 26 : 18, "2c3048");
            float k = kind == 0 ? 1f : 0.7f;
            string[] snow = C("bcd2ea", "e8f2fc", "ffffff");
            s.Shape(SoftCanvas.Box(13f * k, 8f * k, 12f * k, 8f * k, 5f * k), C("5a6280", "7c84a0", "a4acc6"), true, (x, y) => y > 11f * k + Mathf.Sin(x) ? snow : null);
            s.Shape(SoftCanvas.Box(23f * k, 11f * k, 9f * k, 11f * k, 5f * k), C("5a6280", "7c84a0", "a4acc6"), true, (x, y) => y > 16f * k + Mathf.Sin(x * 1.3f) ? snow : null);
            return s.c.ToSprite("Rocher enneigé", Foot);
        });

        public static Sprite Node(int kind, bool full) => kind == 6 ? VolcanoArt.Node(full) : Cached($"filon_{kind}_{full}", () =>
        {
            var s = new SoftCanvas(28, 30, "1c2440");
            switch (kind)
            {
                case 0: // glace éternelle
                    s.Shape(SoftCanvas.Ball(14f, 4f, 12f, 4f), C("9cb8d8", "d0e2f4", "ffffff"));
                    if (!full) break;
                    foreach (var (x, h, r) in new[] { (8f, 16f, 3.2f), (20f, 18f, 3.4f), (14f, 26f, 4.4f) }) s.Shape(SoftCanvas.Tri(x - r, 3f, x + (x - 14f) * 0.2f, h + 2f, x + r, 3f), C("4a9ad0", "8fd8f8", "f4feff"));
                    s.Dot(13f, 14f, 1, 6, "ffffff").Dot(8f, 8f, 1, 4, "ffffff");
                    break;
                case 1: // une météorite de fer céleste
                    s.Shape(SoftCanvas.Ball(14f, 4f, 13f, 4f), C("5a5468", "746e86", "9690a8"));
                    s.Shape(SoftCanvas.Ball(14f, 10f, 10f, full ? 9f : 5f), C("2a3050", "445080", "7a8cc0"));
                    if (full) s.Dot(9f, 12f, 3, 3, "ffe08a").Dot(16f, 8f, 4, 2, "ffcf5a").Dot(15f, 15f, 3, 2, "fff3b0").Dot(11f, 6f, 2, 2, "ffcf5a");
                    break;
                case 2: // une borne électrique
                    s.Shape(SoftCanvas.Box(14f, 11f, 8f, 11f, 2f), C("343a5c", "565e8a", "8a94c0")).Shape(SoftCanvas.Box(14f, 14f, 5.4f, 5f, 1f), full ? C("1a90a8", "4af0f8", "c8ffff") : C("14182a", "1c2238", "262e4a"));
                    s.Shape(SoftCanvas.Limb(14f, 22f, 14f, 27f, 0.8f, 0.8f), C("343a5c", "565e8a", "8a94c0")).Dot(13f, 27f, 3, 2, full ? "ff5ac8" : "4a3450").Dot(9f, 4f, 10, 1, full ? "ffcf5a" : "343a5c");
                    break;
                case 4: // une huître et sa perle
                    s.Shape(SoftCanvas.Ball(14f, full ? 17f : 12f, 12f, full ? 10f : 6f), C("5a5a88", "8488b4", "c4c8e4"), true, (x, y) => Mathf.Abs(Mathf.Sin(x * 0.8f)) < 0.24f ? C("444470", "5a5a88", "7478a4") : null);
                    if (full) s.Shape(SoftCanvas.Ball(14f, 11f, 10f, 5f), C("b880a0", "ecb8cc", "ffe8ee")).Shape(SoftCanvas.Ball(14f, 13f, 4f, 4f), C("b8c4e0", "f4f8ff", "ffffff")).Dot(15f, 14f, 2, 2, "ffffff");
                    s.Shape(SoftCanvas.Ball(14f, 5f, 12f, 5f), C("5a5a88", "8488b4", "c4c8e4"), true, (x, y) => Mathf.Abs(Mathf.Sin(x * 0.8f)) < 0.24f ? C("444470", "5a5a88", "7478a4") : null);
                    break;
                case 5: // du corail rouge à cueillir
                    s.Shape(SoftCanvas.Ball(14f, 4f, 12f, 4f), C("42607c", "5f8298", "93b4bc"));
                    foreach (var (x, h, r) in new[] { (7f, 14f, 2f), (14f, 25f, 2.6f), (21f, 17f, 2.2f) })
                    {
                        float top = full ? h : 7f;
                        s.Shape(SoftCanvas.Limb(14f + (x - 14f) * 0.4f, 4f, x, top, r, r * 0.8f), C("b01a3a", "f04458", "ffa8a0"));
                        if (full) s.Shape(SoftCanvas.Limb(x, top - 5f, x + (x < 14f ? -3.4f : 3.4f), top, r * 0.8f, r * 0.6f), C("b01a3a", "f04458", "ffa8a0"));
                    }
                    break;
                default: // une pile d'énergie
                    s.Shape(SoftCanvas.Box(14f, 10f, 9f, 9f, 3f), C("343a5c", "565e8a", "8a94c0")).Shape(SoftCanvas.Ball(14f, 15f, 6f, 8f), full ? C("c02a90", "ff5ac8", "ffd0f0") : C("1c2238", "262e4a", "343a5c"));
                    if (full) s.Dot(13f, 12f, 2, 8, "ffffff").Dot(11f, 15f, 6, 2, "ffffff");
                    break;
            }
            return s.c.ToSprite("Filon", Foot);
        });

        /// <summary>Un refuge de montagne, au toit couvert de neige (forge = avec une cheminée rouge).</summary>
        public static Sprite Cabin(bool forge) => Cached("refuge_" + forge, () =>
        {
            var s = new SoftCanvas(74, 62, "2a1c20");
            var wood = C("6a4434", "8c5e46", "b08060");
            s.Shape(SoftCanvas.Box(37f, 16f, 29f, 16f, 1f), wood, true, (x, y) => Mathf.Repeat(y, 6f) < 1f ? C("4c3028", "5e3e32", "6a4434") : null);
            s.Shape(SoftCanvas.Box(37f, 11f, 6.5f, 11f, 1f), C("4c3028", "5e3e32", "7a5442")).Dot(41f, 10f, 2, 2, "ffcf5a");
            foreach (float x in new[] { 18f, 56f }) s.Shape(SoftCanvas.Box(x, 17f, 6f, 5.4f, 0.6f), C("e09a3a", "ffcf6a", "fff3b8")).Dot(x - 0.5f, 12f, 1, 11, "4c3028").Dot(x - 6f, 17f, 12, 1, "4c3028");
            s.Shape(SoftCanvas.Box(56f, 50f, 4.6f, 9f, 0.6f), forge ? C("8a3a34", "b85044", "e07a60") : C("5a6280", "7c84a0", "a4acc6"));
            s.Shape(SoftCanvas.Tri(1f, 27f, 37f, 60f, 73f, 27f), C("8aa6c8", "dce8f6", "ffffff"), true, (x, y) => y < 30f ? C("6a4434", "8c5e46", "b08060") : y < 33.5f + Mathf.Sin(x * 0.9f) * 1.4f ? C("8aa6c8", "a9c2e0", "c4d8ee") : null);
            if (forge) s.Shape(SoftCanvas.Box(37f, 36f, 7f, 5f, 1f), C("3a2a28", "5a443c", "7a6254")).Dot(33f, 36f, 8, 3, "c0cae8").Dot(36f, 33f, 2, 4, "8c5e46");
            return s.c.ToSprite(forge ? "Forge des cimes" : "Refuge", new Vector2(0.5f, 0.02f));
        });

        public static Sprite HotSpring() => Cached("source", () =>
        {
            var s = new SoftCanvas(64, 40, "2c3048");
            s.Shape(SoftCanvas.Ball(32f, 19f, 30f, 17f), C("6a7290", "949cb8", "c0c8de")).Shape(SoftCanvas.Ball(32f, 20f, 24f, 12f), C("3a9ab0", "62c8d4", "a8f0f0"));
            for (int i = 0; i < 12; i++) { float a = i / 12f * Mathf.PI * 2f; s.Shape(SoftCanvas.Ball(32f + Mathf.Cos(a) * 27f, 19f + Mathf.Sin(a) * 14.5f, 4.4f, 3.4f), i % 3 == 0 ? C("bcd2ea", "e8f2fc", "ffffff") : C("5a6280", "7c84a0", "a4acc6")); }
            return s.Dot(20f, 22f, 8, 1, "e0ffff").Dot(34f, 17f, 10, 1, "e0ffff").Dot(28f, 26f, 6, 1, "e0ffff").c.ToSprite("Source chaude", new Vector2(0.5f, 0.5f));
        });

        /// <summary>L'autel qui appelle un grand ennemi (0 = montagne, 1 = ville).</summary>
        public static Sprite Altar(int kind) => Cached("autel_" + kind, () =>
        {
            var s = new SoftCanvas(38, 42, "1c1a30");
            var stone = kind == 0 ? C("5a5468", "7c768e", "a8a2bc") : C("343a5c", "565e8a", "8a94c0");
            s.Shape(SoftCanvas.Box(19f, 4f, 17f, 4f, 1.4f), stone).Shape(SoftCanvas.Box(19f, 12f, 11f, 7f, 1.4f), stone);
            if (kind == 0) { s.Shape(SoftCanvas.Ball(19f, 27f, 8f, 8f), C("b8401e", "ff8a3a", "ffe08a")).Shape(SoftCanvas.Tri(12f, 30f, 17f, 41f, 22f, 33f), C("b8401e", "ff8a3a", "ffe08a")).Dot(17f, 25f, 2, 5, "fff6c0"); }
            else { s.Shape(SoftCanvas.Box(19f, 27f, 12f, 9f, 2f), C("22263c", "343a5c", "565e8a")).Shape(SoftCanvas.Box(19f, 27f, 9f, 6f, 1f), C("a02020", "ff4a3a", "ffb0a0")).Dot(18f, 26f, 2, 5, "ffffff").Dot(18f, 23f, 2, 2, "ffffff"); }
            return s.Dot(10f, 11f, 18, 1, kind == 0 ? "ffcf5a" : "4af0f8").c.ToSprite("Autel", Foot);
        });

        // ------------------------------------------------------------------ La ville

        static readonly string[] Neon = { "4af0f8", "ff5ac8", "ffe04a", "7af08a", "b07aff", "ff8a4a" };

        /// <summary>Un immeuble de Néo-Kaze : des étages, des fenêtres allumées, des tubes de néon. kind change les couleurs et la forme.</summary>
        public static Sprite Tower(int kind, int cellsWide, int floors) => Cached($"tour_{kind}_{cellsWide}_{floors}", () =>
        {
            int w = cellsWide * 16, h = 30 + floors * 13 + 18;
            var c = new PixelCanvas(w, h);
            string[][] walls = { new[] { "2a2f52", "363c66", "454c7e" }, new[] { "3c2a52", "4c3666", "60467e" }, new[] { "24424e", "2e5462", "3c6a7a" }, new[] { "4a3644", "5e4656", "78596c" } };
            var pal = walls[kind % 4];
            Color32 dark = H(pal[0]), mid = H(pal[1]), light = H(pal[2]), neon = H(Neon[kind % 6]), neon2 = H(Neon[(kind + 2) % 6]), lit = H("ffe8a0"), off = H("1a1d34"), ink = H("10121f");
            int top = h - 18;
            c.Rect(1, 0, w - 2, top, mid).Rect(1, 0, 4, top, light).Rect(w - 6, 0, 5, top, dark);
            for (int f = 0; f < floors; f++)
            {
                int y = 30 + f * 13;
                c.Rect(1, y - 3, w - 2, 1, dark);
                for (int x = 8; x + 7 < w - 6; x += 11)
                {
                    float r = Rnd(x + kind * 31, f * 7 + cellsWide);
                    Color32 glass = r > 0.62f ? lit : r > 0.5f ? Color32.Lerp(neon, off, 0.45f) : off;
                    c.Rect(x, y, 7, 8, glass);
                    if (r > 0.62f) c.Rect(x, y + 6, 7, 2, H("fff8d8")).Rect(x + 3, y, 1, 8, H("c8a860"));
                    else c.Rect(x + 1, y + 5, 2, 2, H("3a4068"));
                }
            }
            // le rez-de-chaussée : une vitrine et une porte
            c.Rect(3, 0, w - 6, 24, dark).Rect(3, 24, w - 6, 2, neon).Rect(3, 26, w - 6, 1, Color32.Lerp(neon, ink, 0.5f));
            int door = w / 2 - 7;
            c.Rect(door, 0, 14, 20, H("0f2038")).Rect(door + 1, 0, 12, 19, H("2a6a88")).Rect(door + 6, 0, 2, 19, H("0f2038")).Rect(door + 2, 10, 3, 7, H("7ad8e8"));
            for (int x = 7; x + 12 < w - 5; x += 15) if (x + 12 < door - 1 || x > door + 15) c.Rect(x, 5, 12, 13, H("ffd890")).Rect(x, 5, 12, 5, H("e8a858")).Rect(x + 2, 8, 3, 5, H("8a5a6a")).Rect(x + 7, 8, 3, 7, H("5a6a8a"));
            // des tubes de néon et le toit
            if (floors > 2) c.Rect(2, 28, 1, top - 30, neon2).Rect(w - 3, 28, 1, top - 30, neon2);
            c.Rect(0, top, w, 4, light).Rect(0, top, w, 1, dark).Rect(0, top + 3, w, 1, neon);
            c.Rect(8, top + 4, 12, 6, dark).Rect(9, top + 9, 10, 1, light).Rect(w - 14, top + 4, 2, 11, light).Rect(w - 15, top + 15, 4, 2, H("ff4a5a"));
            return c.Outline(ink).ToSprite("Immeuble", new Vector2(0.5f, 0f));
        });

        /// <summary>Une enseigne lumineuse : 0 = épées, 1 = bol, 2 = échange, 3 = cœur, 4 = renard.</summary>
        public static Sprite Sign(int kind) => Cached("enseigne_" + kind, () =>
        {
            var c = new PixelCanvas(26, 22);
            Color32 n = H(Neon[kind % 6]), w = H("ffffff"), d = H("14162a");
            c.Rect(1, 1, 24, 20, n).Rect(2, 2, 22, 18, d);
            switch (kind)
            {
                case 0: for (int i = 0; i < 13; i++) { c.Rect(6 + i, 4 + i, 2, 1, n); c.Rect(18 - i, 4 + i, 2, 1, w); } c.Rect(5, 8, 5, 1, w).Rect(16, 8, 5, 1, n); break;
                case 1: c.Ellipse(13f, 9f, 8f, 6f, n).Rect(4, 10, 18, 6, d).Rect(5, 9, 16, 2, w).Rect(9, 12, 1, 5, n).Rect(13, 13, 1, 5, n).Rect(17, 12, 1, 5, n); break;
                case 2: c.Rect(6, 13, 12, 2, n).Rect(16, 11, 2, 6, n).Rect(18, 13, 2, 2, n).Rect(8, 7, 12, 2, w).Rect(8, 5, 2, 6, w).Rect(6, 7, 2, 2, w); break;
                case 3: c.Ellipse(10f, 13f, 4f, 4f, n).Ellipse(16f, 13f, 4f, 4f, n); for (int i = 0; i < 8; i++) c.Rect(6 + i, 11 - i, 14 - i * 2, 1, n); c.Rect(8, 13, 2, 2, w); break;
                default: c.Rect(6, 6, 14, 8, n).Rect(6, 14, 3, 4, n).Rect(17, 14, 3, 4, n).Rect(9, 9, 2, 3, d).Rect(15, 9, 2, 3, d).Rect(12, 6, 2, 2, w); break;
            }
            return c.ToSprite("Enseigne", new Vector2(0.5f, 0.5f));
        });

        public static Sprite StreetLamp() => Cached("lampadaire", () =>
        {
            var c = new PixelCanvas(20, 46);
            c.Rect(7, 0, 6, 3, H("454c7e")).Rect(9, 2, 2, 38, H("565e8a")).Rect(9, 2, 1, 38, H("8a94c0")).Rect(4, 38, 12, 3, H("565e8a")).Rect(3, 34, 5, 4, H("4af0f8")).Rect(12, 34, 5, 4, H("ff5ac8")).Rect(4, 35, 3, 2, H("e0ffff")).Rect(13, 35, 3, 2, H("ffe0f4"));
            return c.Outline(H("10121f")).ToSprite("Lampadaire", Foot);
        });

        public static Sprite NeonTree() => Cached("arbre_neon", () =>
        {
            var s = new SoftCanvas(34, 44, "1a1638");
            s.Shape(SoftCanvas.Box(17f, 3f, 9f, 3f, 1f), C("343a5c", "565e8a", "8a94c0")).Shape(SoftCanvas.Limb(17f, 5f, 17f, 22f, 2f, 1.4f), C("5a3c6a", "7a5490", "a078b8"));
            s.Shape(SoftCanvas.Ball(11f, 25f, 8f, 7f), C("c83a98", "ff7ac8", "ffd0ee")).Shape(SoftCanvas.Ball(23f, 26f, 8.4f, 7.4f), C("c83a98", "ff7ac8", "ffd0ee")).Shape(SoftCanvas.Ball(17f, 33f, 9.4f, 8f), C("c83a98", "ff7ac8", "ffd0ee"));
            return s.Dot(11f, 27f, 1, 1, "ffffff").Dot(22f, 30f, 1, 1, "ffffff").Dot(16f, 37f, 1, 1, "ffffff").Dot(26f, 24f, 1, 1, "ffffff").Dot(9f, 4f, 16, 1, "4af0f8").c.ToSprite("Cerisier de lumière", Foot);
        });

        /// <summary>Un distributeur (boissons) ou une caisse.</summary>
        public static Sprite Machine(int kind) => Cached("machine_" + kind, () =>
        {
            if (kind == 1)
            {
                var b = new PixelCanvas(20, 18);
                b.Rect(1, 1, 18, 15, H("565e8a")).Rect(1, 13, 18, 3, H("8a94c0")).Rect(3, 3, 14, 8, H("454c7e")).Rect(9, 1, 2, 15, H("ffcf5a")).Rect(4, 8, 3, 1, H("4af0f8"));
                return b.Outline(H("10121f")).ToSprite("Caisse", Foot);
            }
            var c = new PixelCanvas(20, 34);
            c.Rect(1, 0, 18, 32, H("c83a5a")).Rect(1, 0, 3, 32, H("f0708a")).Rect(4, 11, 12, 17, H("e8f8ff"));
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) c.Rect(5 + i * 4, 12 + j * 5, 2, 4, H(Neon[(i + j * 2) % 6]));
            c.Rect(4, 3, 12, 5, H("5a1a2a")).Rect(4, 29, 12, 2, H("ffffff"));
            return c.Outline(H("10121f")).ToSprite("Distributeur", Foot);
        });

        /// <summary>Une voiture qui flotte, tournée vers la droite (la coque change de couleur).</summary>
        public static Sprite Car(int kind) => Cached("voiture_" + kind, () =>
        {
            var s = new SoftCanvas(46, 24, "10121f");
            string[][] cols = { C("b8284a", "f0506a", "ffb0b8"), C("2a68c0", "4a9af0", "b8e0ff"), C("c88a1a", "ffc84a", "fff0b0"), C("4a3a8a", "7a64c8", "c0b0f8") };
            s.Shape(SoftCanvas.Ball(23f, 4f, 18f, 2.6f), C("2a90b0", "4af0f8", "c8ffff"), false);
            s.Shape(SoftCanvas.Box(23f, 10f, 21f, 5f, 4f), cols[kind % 4]).Shape(SoftCanvas.Ball(21f, 14f, 11f, 7f), C("1a4a68", "3a90b8", "b0f0ff"));
            s.Shape(SoftCanvas.Box(23f, 9f, 21f, 3.4f, 3f), cols[kind % 4], false);
            return s.Dot(41f, 10f, 3, 2, "fff8c0").Dot(2f, 10f, 2, 3, "ff3a4a").Dot(10f, 8f, 24, 1, "ffffff").Dot(20f, 11f, 1, 8, "10121f").c.ToSprite("Voiture volante", new Vector2(0.5f, 0.1f));
        });

        public static Sprite Drone(int frame) => Cached("drone_" + frame, () =>
        {
            var s = new SoftCanvas(22, 16, "10121f");
            s.Shape(SoftCanvas.Ball(11f, 7f, 5f, 4.4f), C("565e8a", "8a94c0", "d0d8f0")).Shape(SoftCanvas.Limb(5f, 10f, 17f, 10f, 0.8f, 0.8f), C("343a5c", "565e8a", "8a94c0"));
            int r = frame % 2 == 0 ? 8 : 4;
            return s.Dot(5f - r / 2f, 12f, r, 1, "c8ffff").Dot(17f - r / 2f, 12f, r, 1, "c8ffff").Dot(12f, 6f, 3, 3, "ff5ac8").Dot(13f, 7f, 1, 1, "ffffff").c.ToSprite("Drone", new Vector2(0.5f, 0.5f));
        });

        // ------------------------------------------------------------------ Les donjons

        /// <summary>La grille qui ferme un passage (3 cases de large).</summary>
        public static Sprite Gate(int kind) => Cached("grille_" + kind, () =>
        {
            string[][] cols = { new[] { "5a4030", "8a6444", "c09a60" }, new[] { "3a78a8", "7ac0e8", "e0f8ff" }, new[] { "5a2a8a", "9a5af0", "ffc0ff" } };
            var k = cols[kind];
            var c = new PixelCanvas(48, 34);
            for (int i = 0; i < 6; i++) c.Rect(2 + i * 8, 0, 4, 30, H(k[0])).Rect(2 + i * 8, 0, 2, 30, H(k[1])).Rect(2 + i * 8, 28, 4, 4, H(k[2]));
            c.Rect(0, 8, 48, 3, H(k[1])).Rect(0, 21, 48, 3, H(k[1])).Rect(0, 10, 48, 1, H(k[2])).Rect(0, 23, 48, 1, H(k[2]));
            return c.Outline(H("140f20")).ToSprite("Grille", new Vector2(0.5f, 0f));
        });

        /// <summary>Une pierre de l'énigme : sa couleur s'allume.</summary>
        public static Sprite Stone(int color, bool on) => Cached($"stele_{color}_{on}", () =>
        {
            string[][] lit = { C("c02a3a", "ff5a5a", "ffc0b0"), C("1a78c8", "4ab8ff", "d0f4ff"), C("2a9a4a", "5ae07a", "d0ffd8"), C("c89a1a", "ffd84a", "fff6c0") };
            string[][] dim = { C("4a2a34", "5e3840", "7a4c52"), C("2a3a54", "384c6a", "4c6484"), C("2c4434", "3a5844", "4e705a"), C("4c4228", "625636", "7e7048") };
            var s = new SoftCanvas(24, 34, "16121f");
            s.Shape(SoftCanvas.Box(12f, 3f, 10f, 3f, 1f), C("4a4658", "625e74", "8a869c")).Shape(SoftCanvas.Box(12f, 16f, 7f, 13f, 4f), C("4a4658", "625e74", "8a869c"));
            s.Shape(SoftCanvas.Ball(12f, 18f, 4.4f, 5.4f), on ? lit[color] : dim[color]);
            if (on) s.Dot(11f, 19f, 2, 3, "ffffff");
            return s.c.ToSprite("Stèle", Foot);
        });

        /// <summary>Un pilier de donjon (racines, glace, ombre).</summary>
        public static Sprite Pillar(int kind) => Cached("pilier_" + kind, () =>
        {
            var s = new SoftCanvas(24, 44, "16121f");
            string[][] body = { C("4a4a3a", "6a6a50", "92927a"), C("4a78a8", "86b8e0", "e0f6ff"), C("32264a", "4c3a6c", "7a62a0") };
            string[][] extra = { C("4f7a34", "78a84a", "b0d878"), C("bcd2ea", "e8f2fc", "ffffff"), C("a82a58", "ff5a8a", "ffd0dc") };
            s.Shape(SoftCanvas.Box(12f, 3f, 10f, 3f, 1f), body[kind]).Shape(SoftCanvas.Box(12f, 20f, 6.4f, 17f, 1f), body[kind], true, (x, y) => Mathf.Repeat(y, 9f) < 1f ? C(body[kind][0], body[kind][0], body[kind][1]) : null).Shape(SoftCanvas.Box(12f, 38f, 9f, 3.4f, 1f), body[kind]);
            if (kind == 2) s.Shape(SoftCanvas.Ball(12f, 24f, 2.6f, 4f), extra[2]);
            else { s.Shape(SoftCanvas.Limb(7f, 40f, 6f, 26f, 2f, 1f), extra[kind]).Shape(SoftCanvas.Limb(16f, 40f, 17f, 32f, 1.8f, 1f), extra[kind]); }
            return s.c.ToSprite("Pilier", Foot);
        });

        /// <summary>Un grand portail du carrefour, avec son arche (c = couleur).</summary>
        public static Sprite Arch(string dark, string mid, string light) => Cached("arche_" + mid, () =>
        {
            var s = new SoftCanvas(48, 58, "16122c");
            var stone = C("55507a", "7a759e", "b0aad0");
            s.Shape(SoftCanvas.Ball(24f, 27f, 14f, 22f), C(dark, mid, light), false);
            for (int i = 0; i < 70; i++)
            {
                float t = i / 70f, a = t * 14f, r = 1f - t;
                s.Dot(24f + Mathf.Cos(a) * 12f * r, 27f + Mathf.Sin(a) * 19f * r, 2, 1, i % 3 == 0 ? "ffffff" : light);
            }
            foreach (float x in new[] { 6f, 42f }) s.Shape(SoftCanvas.Box(x, 3f, 6f, 3.4f, 1f), stone).Shape(SoftCanvas.Box(x, 20f, 4.2f, 16f, 1f), stone).Dot(x - 1f, 20f, 2, 5, mid);
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.PI * (i + 0.5f) / 7f;
                s.Shape(SoftCanvas.Ball(24f + Mathf.Cos(a) * 18.5f, 34f + Mathf.Sin(a) * 18f, 5f, 5f), stone);
            }
            s.Shape(SoftCanvas.Ball(24f, 53f, 4f, 4f), C(dark, mid, light)).Dot(23f, 54f, 2, 2, "ffffff");
            return s.c.ToSprite("Grand portail", new Vector2(0.5f, 0.03f));
        });

        // ------------------------------------------------------------------ Aller ailleurs

        public static Sprite Flake(bool city) => Cached("flocon_" + city, () =>
        {
            var c = new PixelCanvas(city ? 1 : 2, city ? 5 : 2);
            c.Rect(0, 0, 2, 5, city ? new Color32(120, 220, 255, 150) : new Color32(255, 255, 255, 230));
            return c.ToSprite("Flocon", new Vector2(0.5f, 0.5f));
        });
    }
}
