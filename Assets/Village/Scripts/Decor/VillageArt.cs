using System;
using System.Collections.Generic;
using UnityEngine;
using Village.Story;

namespace Village.Decor
{
    /// <summary>Les dessins du décor du village : ombres, chemins, place, herbe, fleurs, bambous, guirlandes, porte du village…</summary>
    public static class VillageArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Color32 Ink = PixelCanvas.Hex("1b1626");
        static readonly Vector2 Bottom = new Vector2(0.5f, 0f), Center = new Vector2(0.5f, 0.5f);
        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }

        static int Hash(int x, int y) { unchecked { int h = x * 374761393 + y * 668265263; h = (h ^ (h >> 13)) * 1274126177; return (h ^ (h >> 16)) & 0x7fffffff; } }
        static float Rnd(int x, int y) => (Hash(x, y) & 0xffff) / 65535f;

        /// <summary>Bruit doux entre 0 et 1.</summary>
        public static float Noise(float x, float y)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            float a = Rnd(ix, iy), b = Rnd(ix + 1, iy), c = Rnd(ix, iy + 1), d = Rnd(ix + 1, iy + 1);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }

        static Sprite Big(Color32[] px, int w, int h, string name)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), Vector2.zero, 16f, 0, SpriteMeshType.FullRect);
            s.name = name;
            return s;
        }

        // ------------------------------------------------------------------ Ombres au sol

        /// <summary>L'ombre douce d'un objet de la largeur donnée (en cases).</summary>
        public static Sprite Shadow(int cells) => Cached("ombre_" + cells, () =>
        {
            int w = cells * 16 + 10, h = cells >= 3 ? 18 : cells == 2 ? 14 : 10;
            var c = new PixelCanvas(w, h);
            c.Ellipse(w / 2f, h / 2f, w / 2f, h / 2f, new Color32(16, 12, 34, 42)).Ellipse(w / 2f, h / 2f, w / 2f - 2.5f, h / 2f - 1.5f, new Color32(16, 12, 34, 84));
            return c.ToSprite("Ombre", Center);
        });

        /// <summary>L'ombre d'un nuage qui passe.</summary>
        public static Sprite CloudShadow(int v) => Cached("nuage_" + v, () =>
        {
            var c = new PixelCanvas(150, 84);
            var rnd = new System.Random(v * 11 + 2);
            var col = new Color32(20, 24, 60, 255);
            for (int i = 0; i < 8; i++) c.Ellipse(34f + i * 12f, 40f + rnd.Next(-8, 9), 18f + rnd.Next(14), 12f + rnd.Next(12), col);
            return c.ToSprite("Ombre de nuage", Center);
        });

        // ------------------------------------------------------------------ Chemins et place

        public static float BoxDistance(float x, float y, RectInt r, float round)
        {
            float cx = (r.x + r.width / 2f) * 16f, cy = (r.y + r.height / 2f) * 16f;
            float dx = Mathf.Abs(x - cx) - r.width * 8f + round, dy = Mathf.Abs(y - cy) - r.height * 8f + round;
            return Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f)) + Mathf.Min(Mathf.Max(dx, dy), 0f) - round;
        }

        static float SmoothMin(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }

        /// <summary>Les chemins de terre aux bords arrondis, la rue de dalles et la place ronde. Renvoie l'image et le coin en bas à gauche.</summary>
        public static Sprite Roads(out Vector2 corner)
        {
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            foreach (var r in StoryWorld.Roads) { minX = Mathf.Min(minX, r.xMin); minY = Mathf.Min(minY, r.yMin); maxX = Mathf.Max(maxX, r.xMax); maxY = Mathf.Max(maxY, r.yMax); }
            minX--; minY--; maxX++; maxY++;
            corner = new Vector2(minX, minY);
            int gx0 = minX * 16, gy0 = minY * 16;
            return Cached("chemins", () =>
            {
                int w = (maxX - minX) * 16, h = (maxY - minY) * 16;
                var px = new Color32[w * h];
                Color32 sand = H("cfa876"), sandL = H("e0bd8c"), sandD = H("b98f60"), rim = H("8d6a44"), rimL = H("a88054"), pebble = H("a9a3a6"), pebbleL = H("d3cdcc"), pebbleD = H("7d7478");
                Color32 slab = H("b3acb2"), slabL = H("cdc7ca"), slabD = H("8d8690");
                var plaza = StoryWorld.Plaza;
                var main = StoryWorld.Roads[0];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float wx = gx0 + x, wy = gy0 + y;
                        float n = Noise(wx * 0.11f, wy * 0.11f), fine = Noise(wx * 0.35f + 9f, wy * 0.35f);

                        // ---- La place
                        float pd = BoxDistance(wx + 0.5f, wy + 0.5f, plaza, 22f) - 5f;
                        if (pd < 0f) { px[y * w + x] = PlazaPixel(wx, wy, pd); continue; }

                        // ---- Les chemins
                        float d = 99f;
                        foreach (var r in StoryWorld.Roads) d = SmoothMin(d, BoxDistance(wx + 0.5f, wy + 0.5f, r, 9f), 9f);
                        d += (n - 0.5f) * 8f + (fine - 0.5f) * 3f + 1.5f;
                        if (d > 0f) continue;
                        Color32 c = Noise(wx * 0.07f + 40f, wy * 0.07f) > 0.6f ? sandL : Noise(wx * 0.09f, wy * 0.09f + 70f) > 0.66f ? sandD : sand;
                        if (d > -1.6f) c = rim;
                        else if (d > -3.4f) c = rimL;
                        else if (Hash((int)wx, (int)wy) % 23 == 0) c = sandD;
                        else if (Hash((int)wx + 5, (int)wy) % 31 == 0) c = sandL;

                        // Cailloux
                        int cx = Mathf.FloorToInt(wx / 13f), cy = Mathf.FloorToInt(wy / 13f);
                        if (d < -4f && Hash(cx, cy) % 4 == 0)
                        {
                            float ox = wx - (cx * 13 + 3 + Hash(cy, cx) % 7), oy = wy - (cy * 13 + 3 + Hash(cx + 3, cy) % 7);
                            float q = ox * ox / 4f + oy * oy / 2.4f;
                            if (q <= 1f) c = oy > 0f ? pebbleL : pebble; else if (q <= 2.1f && oy < 0f) c = pebbleD;
                        }

                        // Pas japonais sur le grand chemin, de la porte du village au temple
                        if (d < -3f && wx >= main.x * 16 && wx < main.xMax * 16)
                        {
                            int row = Mathf.FloorToInt(wy / 13f);
                            float sx = wx - ((main.x + main.width / 2f) * 16f + (row % 2 == 0 ? -5f : 5f) + (Hash(row, 8) % 5 - 2)), sy = wy - (row * 13 + 6.5f);
                            float rx = 7.5f + Hash(row, 1) % 3, ry = 5f;
                            float q = sx * sx / (rx * rx) + sy * sy / (ry * ry);
                            if (q <= 1f) c = q > 0.72f ? (sy > 0f ? slabL : slabD) : Hash((int)wx / 2, (int)wy) % 13 == 0 ? slabD : slab;
                            else if (q <= 1.45f && sy < 0f) c = sandD;
                        }
                        px[y * w + x] = c;
                    }
                return Big(px, w, h, "Chemins du village");
            });
        }

        /// <summary>Un pixel de la place : bordure de pierres, dalles irrégulières, et une grande fleur de cerisier au centre.</summary>
        static Color32 PlazaPixel(float wx, float wy, float edge)
        {
            if (edge > -1.4f) return H("4f4857");
            if (edge > -6f)
            {
                float along = Mathf.Atan2(wy + 32f, (wx) * 0.66f) * 14f;
                return Mathf.Repeat(along, 2f) < 0.22f || edge < -5f ? H("5f5866") : edge > -2.6f ? H("c3bcc2") : H("9d96a2");
            }
            // Centre de la place : (0, -2) en cases
            float dx = wx + 0.5f, dy = wy + 0.5f + 32f, r = Mathf.Sqrt(dx * dx + dy * dy);
            if (r < 25f)
            {
                float a = Mathf.Atan2(dy, dx) + Mathf.PI / 2f;
                if (r > 23.5f) return H("5f5866");
                if (r > 20f) return Mathf.Repeat(a * 6f, 1.2f) < 0.14f ? H("6f6876") : H("d9cfc4");
                if (r > 19f) return H("5f5866");
                float petal = 10.5f + 6.5f * Mathf.Abs(Mathf.Cos(a * 2.5f)) - (Mathf.Abs(Mathf.Cos(a * 2.5f)) > 0.985f ? 2.2f : 0f);
                if (r < 3.2f) return H("e9c46a");
                if (r < petal) return r > petal - 1.3f ? H("b8697f") : Mathf.Abs(Mathf.Cos(a * 2.5f)) > 0.97f && r < 11f ? H("cf8a9c") : H("eab0bd");
                return Hash((int)wx, (int)wy) % 11 == 0 ? H("aaa3ac") : H("bcb5bb");
            }
            // Dalles irrégulières (chaque dalle entoure un point d'une grille un peu bousculée)
            const float S = 11f;
            int gx = Mathf.FloorToInt(wx / S), gy = Mathf.FloorToInt(wy / S);
            float d1 = 999f, d2 = 999f; int id = 0;
            for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    float px = (gx + i + 0.2f + 0.6f * Rnd(gx + i, gy + j)) * S, py = (gy + j + 0.2f + 0.6f * Rnd(gy + j + 31, gx + i)) * S;
                    float d = Mathf.Abs(wx - px) * 0.8f + Mathf.Abs(wy - py) + 0.35f * Mathf.Max(Mathf.Abs(wx - px), Mathf.Abs(wy - py));
                    if (d < d1) { d2 = d1; d1 = d; id = Hash(gx + i, gy + j); } else if (d < d2) d2 = d;
                }
            if (d2 - d1 < 1.5f) return H("6b6370");
            Color32 tone = (id % 5) switch { 0 => H("a79fa8"), 1 => H("b9b1b6"), 2 => H("c6bfc0"), 3 => H("b0a79f"), _ => H("bdb3b4") };
            return d2 - d1 < 2.9f ? (Color32)Color.Lerp(tone, Color.white, 0.22f) : Hash((int)wx, (int)wy) % 17 == 0 ? (Color32)Color.Lerp(tone, Color.black, 0.1f) : tone;
        }

        // ------------------------------------------------------------------ Herbe

        public static readonly Rect MeadowArea = new Rect(-26f, -20f, 52f, 40f);

        /// <summary>Nuances d'herbe, touffes et trèfles posés sur la pelouse unie.</summary>
        public static Sprite Meadow() => Cached("prairie", () =>
        {
            int w = (int)MeadowArea.width * 16, h = (int)MeadowArea.height * 16, ox = (int)MeadowArea.x * 16, oy = (int)MeadowArea.y * 16;
            var px = new Color32[w * h];
            Color32 dark = new Color32(70, 128, 44, 105), light = new Color32(168, 204, 82, 100);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // Bords fondus, par tramage
                    float border = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y)) / 48f;
                    if (border < 1f && Rnd(x, y) > border) continue;
                    float n = Noise((x + ox) * 0.028f + 5f, (y + oy) * 0.028f) * 0.7f + Noise((x + ox) * 0.09f, (y + oy) * 0.09f + 3f) * 0.3f;
                    float grain = (Hash(x / 2, y / 2) % 100) / 900f;
                    if (n + grain > 0.64f) px[y * w + x] = light;
                    else if (n - grain < 0.36f) px[y * w + x] = dark;
                }
            var rnd = new System.Random(44);
            void Dot(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < w && y < h) px[y * w + x] = c; }
            Color32 blade = H("4f8a34"), tip = H("b6d65c"), shade = H("3f7030");
            for (int i = 0; i < 900; i++)
            {
                int x = 6 + rnd.Next(w - 12), y = 4 + rnd.Next(h - 12), kind = rnd.Next(5);
                if (kind < 3)
                {
                    int t = 3 + rnd.Next(3);
                    for (int k = 0; k < t; k++) { Dot(x, y + k, k == t - 1 ? tip : blade); if (k < t - 1) { Dot(x - 2, y + k, blade); Dot(x + 2, y + k, shade); } }
                    Dot(x - 3, y + t - 1, tip); Dot(x + 3, y + t - 2, tip);
                }
                else foreach (var (dx, dy) in new[] { (0, 0), (2, 0), (1, 1), (4, 2), (6, 2), (5, 3) }) { Dot(x + dx, y + dy, tip); Dot(x + dx, y + dy - 1, shade); }
            }
            return Big(px, w, h, "Prairie");
        });

        // ------------------------------------------------------------------ Plantes

        /// <summary>Un petit bouquet de fleurs des champs (6 sortes).</summary>
        public static Sprite Wildflowers(int v) => Cached("fleurs_" + v, () =>
        {
            string[] petals = { "ffffff", "f7a8c4", "ffd35a", "b79cf2", "ff8a6a", "9fd4ff" };
            var c = new PixelCanvas(18, 12);
            var rnd = new System.Random(v * 7 + 1);
            Color32 p = H(petals[v % petals.Length]);
            for (int i = 0; i < 4; i++)
            {
                int x = 2 + i * 4 + rnd.Next(2), y = 3 + rnd.Next(4);
                c.Rect(x, 0, 1, y + 1, H("4f8a34")).Rect(x - 1, 1, 1, 2, H("6fae46"));
                c.Rect(x - 1, y + 1, 3, 1, p).Rect(x, y, 1, 3, p).Rect(x, y + 1, 1, 1, H(v % 6 == 2 ? "d9782a" : "ffd35a"));
            }
            return c.ToSprite("Fleurs des champs", Bottom);
        });

        /// <summary>Un parterre de fleurs bordé de pierres (3 cases de long).</summary>
        public static Sprite FlowerBed(int v) => Cached("parterre_" + v, () =>
        {
            var c = new PixelCanvas(48, 16);
            c.Rect(2, 2, 44, 7, H("6a4630")).Rect(2, 8, 44, 2, H("855c3e"));
            string[][] sets = { new[] { "f7a8c4", "ffffff", "e0607e" }, new[] { "ffd35a", "ff9a4a", "fff0b0" }, new[] { "b79cf2", "8fb4ff", "ffffff" } };
            var rnd = new System.Random(v + 3);
            for (int i = 0; i < 14; i++)
            {
                int x = 4 + i * 3, y = 6 + rnd.Next(4);
                c.Rect(x, 4, 1, y - 3, H("4f8a34")).Rect(x - 1, 5, 1, 2, H("7cc35a")).Rect(x + 1, 4, 1, 2, H("4f8a34"));
                Color32 p = H(sets[v % 3][rnd.Next(3)]);
                c.Rect(x - 1, y, 3, 3, p).Rect(x, y + 1, 1, 1, H("ffd35a"));
            }
            for (int x = 1; x < 46; x += 5) c.Rect(x, 0, 5, 4, H("8e8894")).Rect(x, 2, 4, 2, H("bdb7c0")).Rect(x + 4, 0, 1, 4, H("5d5866"));
            return c.Outline(Ink).ToSprite("Parterre", Bottom);
        });

        public static Sprite Bamboo(int v) => Cached("bambou_" + v, () =>
        {
            var c = new PixelCanvas(36, 62);
            var rnd = new System.Random(v * 5 + 2);
            int[] xs = v % 2 == 0 ? new[] { 7, 14, 21, 28 } : new[] { 9, 17, 25 };
            foreach (int x in xs)
            {
                int top = 40 + rnd.Next(16);
                c.Rect(x, 1, 4, top, H("6f9f3c")).Rect(x, 1, 1, top, H("a9cf62")).Rect(x + 3, 1, 1, top, H("47722c"));
                for (int y = 6 + rnd.Next(5); y < top; y += 9) c.Rect(x - 1, y, 6, 1, H("3f6628")).Rect(x, y + 1, 4, 1, H("c6e07e"));
                for (int i = 0; i < 7; i++)
                {
                    int lx = x + rnd.Next(-6, 5), ly = 18 + rnd.Next(top - 14), dir = rnd.Next(2) == 0 ? 1 : -1;
                    for (int k = 0; k < 7; k++) c.Rect(lx + k * dir + 2, ly - k / 2, 1, k == 0 || k == 6 ? 1 : 2, H(k < 2 ? "5f9a3c" : k < 5 ? "8cc450" : "b6d65c"));
                }
            }
            return c.Outline(Ink).ToSprite("Bambou", Bottom);
        });

        public static Sprite Reeds(int v) => Cached("roseaux_" + v, () =>
        {
            var c = new PixelCanvas(22, 24);
            for (int i = 0; i < 7; i++)
            {
                int x = 2 + i * 3, t = 9 + Hash(i, v) % 10;
                c.Rect(x, 1, 1, t, H("5f9440")).Rect(x + 1, 1, 1, t - 3, H("86b84e"));
                if (Hash(v, i) % 2 == 0) c.Rect(x, t - 1, 2, 5, H("8a5a34")).Rect(x, t + 4, 1, 1, H("c9a36a"));
            }
            return c.Outline(Ink).ToSprite("Roseaux", Bottom);
        });

        // ------------------------------------------------------------------ Le mobilier du village

        /// <summary>Lanterne de pierre moussue (tōrō).</summary>
        public static Sprite StoneLantern() => Cached("toro", () =>
        {
            var c = new PixelCanvas(18, 32);
            Color32 a = H("9a94a2"), l = H("c4bec8"), d = H("67606f"), moss = H("7a9a4a");
            c.Rect(3, 1, 12, 3, d).Rect(4, 3, 10, 2, a).Rect(6, 5, 6, 8, a).Rect(6, 5, 1, 8, l).Rect(11, 5, 1, 8, d).Rect(3, 13, 12, 2, a).Rect(3, 14, 12, 1, l);
            c.Rect(4, 15, 10, 7, a).Rect(6, 16, 6, 5, H("ffcf6a")).Rect(8, 16, 2, 5, H("fff2c0")).Rect(4, 15, 1, 7, l);
            c.Rect(1, 22, 16, 2, d).Rect(2, 23, 14, 2, a).Rect(4, 25, 10, 2, a).Rect(4, 26, 8, 1, l).Rect(7, 27, 4, 3, a).Rect(8, 29, 2, 1, l);
            c.Rect(2, 24, 4, 1, moss).Rect(4, 25, 2, 1, moss).Rect(3, 4, 3, 1, moss).Rect(12, 13, 3, 1, moss);
            return c.Outline(Ink).ToSprite("Lanterne de pierre", Bottom);
        });

        /// <summary>La grande porte de bois à l'entrée sud du village. On passe dessous.</summary>
        public static Sprite Gate() => Cached("porte", () =>
        {
            var c = new PixelCanvas(84, 66);
            Color32 w = H("7a4a30"), wl = H("a56c46"), wd = H("4c2c1e");
            foreach (int x in new[] { 12, 64 })
                c.Rect(x, 1, 8, 50, w).Rect(x, 1, 2, 50, wl).Rect(x + 6, 1, 2, 50, wd).Rect(x - 2, 1, 12, 5, H("8e8894")).Rect(x - 2, 5, 12, 1, H("c4bec8"));
            c.Rect(6, 40, 72, 6, w).Rect(6, 45, 72, 1, wl).Rect(6, 40, 72, 1, wd);
            for (int k = 0; k < 12; k++)
            {
                int inset = k < 2 ? 0 : (k - 1) * 2;
                for (int x = inset; x < 84 - inset; x++)
                {
                    int up = k < 5 ? Mathf.Max(0, (Mathf.Abs(x - 42) - 30) / 4) : 0;
                    c.Set(x, 49 + k + up, H(k == 0 ? "26324a" : k == 1 ? (x % 4 == 0 ? "3a4d6c" : "7d9abd") : k % 4 == 1 ? "26324a" : x % 4 == 0 ? "3a4d6c" : x % 4 == 1 ? "7d9abd" : "516a90"));
                }
            }
            c.Rect(24, 60, 36, 4, H("3a4d6c")).Rect(24, 63, 36, 1, H("7d9abd"));
            // Le panneau du village, et deux lampions
            c.Rect(30, 33, 24, 11, H("4c2c1e")).Rect(31, 34, 22, 9, H("f3ead2"));
            c.Rect(35, 36, 1, 5, Ink).Rect(34, 39, 4, 1, Ink).Rect(37, 36, 1, 2, Ink).Rect(41, 36, 5, 1, Ink).Rect(43, 36, 1, 6, Ink).Rect(41, 39, 5, 1, Ink).Rect(48, 36, 1, 5, Ink).Rect(48, 41, 3, 1, Ink).Rect(50, 36, 1, 5, Ink);
            foreach (int x in new[] { 23, 55 }) c.Rect(x + 2, 38, 1, 3, Ink).Ellipse(x + 2.5f, 33f, 3.4f, 4.6f, H("e0503a")).Ellipse(x + 2f, 33.5f, 1.8f, 3f, H("ffb45a"));
            return c.Outline(Ink).ToSprite("Porte du village", Bottom);
        });

        /// <summary>Banc rouge et grande ombrelle, comme devant une maison de thé.</summary>
        public static Sprite TeaBench() => Cached("banc_the", () =>
        {
            var c = new PixelCanvas(48, 46);
            c.Rect(33, 2, 2, 38, H("6a4630"));
            for (int k = 0; k < 11; k++)
            {
                int half = 14 - k * k / 9;
                for (int x = -half; x <= half; x++) c.Set(34 + x, 30 + k, H(k == 0 ? "7a1f26" : (x + 40) % 6 == 0 ? "8f2a34" : k > 7 ? "e57a6c" : "c8423c"));
            }
            c.Rect(33, 41, 2, 3, H("e0b860"));
            c.Rect(4, 2, 2, 6, H("5a3826")).Rect(38, 2, 2, 6, H("5a3826")).Rect(2, 8, 41, 5, H("b5343c")).Rect(2, 12, 41, 1, H("dc6a62")).Rect(2, 8, 41, 1, H("7a1f26"));
            c.Rect(10, 13, 8, 1, H("6a4630")).Rect(11, 14, 2, 3, H("7aa86a")).Rect(14, 14, 3, 2, H("f3ead2")).Rect(14, 16, 1, 1, H("f7a8c4")).Rect(16, 16, 1, 1, H("b8d88a"));
            return c.Outline(Ink).ToSprite("Banc et ombrelle", Bottom);
        });

        /// <summary>Petit jizo de pierre avec un bavoir rouge.</summary>
        public static Sprite Jizo() => Cached("jizo", () =>
        {
            var c = new PixelCanvas(14, 20);
            c.Rect(2, 1, 10, 3, H("6b6472")).Rect(3, 4, 8, 7, H("9a94a2")).Rect(3, 4, 1, 7, H("bdb7c0")).Ellipse(7f, 13.5f, 3.8f, 4f, H("aaa4b0")).Ellipse(6f, 15f, 2f, 2f, H("c9c3cc"));
            c.Rect(5, 13, 1, 1, Ink).Rect(8, 13, 1, 1, Ink).Rect(6, 11, 2, 1, H("6b6472")).Rect(4, 7, 6, 3, H("c8343c")).Rect(5, 6, 4, 1, H("c8343c")).Rect(4, 9, 6, 1, H("ea6a62"));
            return c.Outline(Ink).ToSprite("Jizo", Bottom);
        });

        public static Sprite Crates() => Cached("caisses", () =>
        {
            var c = new PixelCanvas(34, 28);
            void Box(int x, int y, int w, int h, bool full)
            {
                c.Rect(x, y, w, h, H("a9764a")).Rect(x, y, w, 1, H("5e3b1c")).Rect(x, y + h - 1, w, 1, H("cf9c66")).Rect(x, y, 1, h, H("5e3b1c")).Rect(x + w - 1, y, 1, h, H("5e3b1c")).Rect(x, y + h / 2, w, 1, H("7a5232"));
                if (full) for (int k = x + 1; k < x + w - 2; k += 3) c.Rect(k, y + h, 3, 2, H(k % 2 == 0 ? "e0503a" : "f29a3a")).Rect(k + 1, y + h + 2, 1, 1, H("6fae46"));
            }
            Box(1, 1, 15, 10, true); Box(18, 1, 15, 10, false); Box(19, 13, 13, 9, true);
            return c.Outline(Ink).ToSprite("Caisses", Bottom);
        });

        public static Sprite WoodPile() => Cached("bois_empile", () =>
        {
            var c = new PixelCanvas(34, 22);
            for (int row = 0; row < 4; row++)
                for (int i = 0; i < 6 - row % 2; i++)
                {
                    float x = 4f + i * 5.2f + row % 2 * 2.6f, y = 3.5f + row * 4.4f;
                    c.Ellipse(x, y, 2.8f, 2.6f, H("7a5232")).Ellipse(x, y, 2f, 1.9f, H("d9a870")).Ellipse(x, y, 0.8f, 0.8f, H("a9764a"));
                }
            return c.Outline(Ink).ToSprite("Bois empilé", Bottom);
        });

        // ------------------------------------------------------------------ Guirlandes de lampions

        static int Sag(int x, int w) { float t = x / (float)(w - 1) * 2f - 1f; return Mathf.RoundToInt(11f * t * t); }

        /// <summary>Une corde de lampions de la longueur donnée (en pixels).</summary>
        public static Sprite Garland(int w) => Cached("guirlande_" + w, () =>
        {
            var c = new PixelCanvas(w, 26);
            for (int x = 0; x < w; x++) c.Set(x, 13 + Sag(x, w), H("3a2a30"));
            string[] cols = { "e0503a", "f2c14e", "e0503a", "f3ead2" };
            int n = w / 17;
            for (int i = 0; i < n; i++)
            {
                int x = (int)((i + 0.5f) * w / n), y = 13 + Sag(x, w);
                Color32 body = H(cols[i % 4]);
                c.Rect(x - 1, y - 2, 3, 2, H("3a2a30")).Ellipse(x + 0.5f, y - 6f, 3.6f, 4.4f, body).Ellipse(x, y - 5.5f, 1.8f, 2.8f, Color.Lerp(body, Color.white, 0.45f)).Rect(x - 1, y - 11, 3, 1, H("3a2a30"));
            }
            return c.ToSprite("Guirlande", new Vector2(0.5f, 0f));
        });

        public static Sprite Pole() => Cached("mat", () =>
        {
            var c = new PixelCanvas(8, 50);
            c.Rect(2, 1, 4, 46, H("7a4a30")).Rect(2, 1, 1, 46, H("a56c46")).Rect(1, 1, 6, 3, H("8e8894")).Rect(1, 46, 6, 2, H("c8343c"));
            return c.Outline(Ink).ToSprite("Mât", Bottom);
        });

        // ------------------------------------------------------------------ Petite vie

        /// <summary>Un papillon (2 positions d'ailes, 3 couleurs).</summary>
        public static Sprite Butterfly(int color, bool open) => Cached($"papillon_{color}_{open}", () =>
        {
            string[] cols = { "fff0f6", "ffd35a", "9fd0ff" };
            var c = new PixelCanvas(7, 6);
            Color32 p = H(cols[color % 3]), q = Color.Lerp(p, Color.black, 0.2f);
            if (open) c.Rect(0, 2, 3, 3, p).Rect(4, 2, 3, 3, p).Rect(1, 0, 2, 2, q).Rect(4, 0, 2, 2, q); else c.Rect(2, 2, 1, 4, p).Rect(4, 2, 1, 4, p);
            c.Rect(3, 0, 1, 5, Ink);
            return c.ToSprite("Papillon", Center);
        });

        public static Sprite Smoke() => Cached("fumee", () =>
        {
            var c = new PixelCanvas(12, 10);
            c.Ellipse(6f, 4.5f, 5.5f, 4.2f, new Color32(236, 232, 240, 150)).Ellipse(5f, 5.5f, 3.4f, 2.6f, new Color32(255, 255, 255, 190));
            return c.ToSprite("Fumée", Center);
        });

        public static Sprite Heart() => Cached("coeur", () =>
        {
            var c = new PixelCanvas(9, 8);
            c.Rect(1, 4, 3, 3, H("f0506a")).Rect(5, 4, 3, 3, H("f0506a")).Rect(1, 3, 7, 2, H("f0506a")).Rect(2, 2, 5, 1, H("f0506a")).Rect(3, 1, 3, 1, H("f0506a")).Rect(2, 5, 1, 1, H("ffc9d4"));
            return c.Outline(Ink).ToSprite("Cœur", Center);
        });
    }
}
