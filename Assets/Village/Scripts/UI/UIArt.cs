using System;
using System.Collections.Generic;
using UnityEngine;

namespace Village.UI
{
    /// <summary>
    /// Les dessins de l'interface (cadres de bois, boutons laqués, cases, icônes), faits par le jeu.
    /// Un pixel de dessin = 4 pixels d'écran (en 1920x1080). Les cadres s'étirent sans se déformer (découpe en 9).
    /// </summary>
    public static class UIArt
    {
        const float Texel = 25f; // 100 / 25 = 4 unités d'interface par pixel
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Color32 Ink = PixelCanvas.Hex("17111c");
        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }

        static Sprite Sliced(PixelCanvas c, string name, int border)
        {
            var tex = c.ToSprite(name, new Vector2(0.5f, 0.5f)).texture;
            var s = Sprite.Create(tex, new Rect(0, 0, c.W, c.H), new Vector2(0.5f, 0.5f), Texel, 0, SpriteMeshType.FullRect, Vector4.one * border);
            s.name = name;
            return s;
        }

        /// <summary>Efface les coins pour les arrondir (r pixels).</summary>
        static void Corners(PixelCanvas c, int r)
        {
            var clear = new Color32(0, 0, 0, 0);
            for (int y = 0; y < r; y++)
                for (int x = 0; x < r - y; x++)
                { c.Set(x, y, clear); c.Set(c.W - 1 - x, y, clear); c.Set(x, c.H - 1 - y, clear); c.Set(c.W - 1 - x, c.H - 1 - y, clear); }
        }

        // ------------------------------------------------------------------ Cadres

        /// <summary>Grande fenêtre : cadre de bois, filet doré, fond de nuit.</summary>
        public static Sprite Window() => Cached("fenetre", () =>
        {
            const int n = 28;
            var c = new PixelCanvas(n, n);
            c.Rect(0, 0, n, n, Ink);
            c.Rect(1, 1, n - 2, n - 2, H("8a5a36"));
            c.Rect(1, n - 2, n - 2, 1, H("c58f5a")).Rect(1, 1, n - 2, 1, H("5a3820")).Rect(1, 2, 1, n - 4, H("a8733f")).Rect(n - 2, 2, 1, n - 4, H("6a4328"));
            c.Rect(4, 4, n - 8, n - 8, Ink);
            c.Rect(5, 5, n - 10, n - 10, H("b98f4a"));
            c.Rect(6, 6, n - 12, n - 12, H("241c31"));
            c.Rect(6, n - 8, n - 12, 2, H("1a1425"));
            // Ferrures dorées aux quatre coins
            foreach (int x in new[] { 1, n - 6 })
                foreach (int y in new[] { 1, n - 6 })
                    c.Rect(x, y, 5, 5, H("7a5a22")).Rect(x, y + 1, 5, 4, H("d9a94a")).Rect(x + 1, y + 3, 3, 1, H("ffe39a")).Rect(x + 2, y + 2, 1, 1, H("6a4a18"));
            Corners(c, 2);
            foreach (int x in new[] { 1, n - 2 }) foreach (int y in new[] { 1, n - 2 }) c.Set(x, y, Ink);
            return Sliced(c, "Fenêtre", 9);
        });

        /// <summary>Petite plaque (horloge, pièces, bulles d'aide).</summary>
        public static Sprite Plate() => Cached("plaque", () =>
        {
            const int n = 14;
            var c = new PixelCanvas(n, n);
            c.Rect(0, 0, n, n, Ink).Rect(1, 1, n - 2, n - 2, H("9a6a40")).Rect(1, n - 2, n - 2, 1, H("c99660")).Rect(1, 1, n - 2, 1, H("6a4328"));
            c.Rect(2, 2, n - 4, n - 4, Ink).Rect(3, 3, n - 6, n - 6, H("241c31"));
            Corners(c, 2);
            foreach (int x in new[] { 1, n - 2 }) foreach (int y in new[] { 1, n - 2 }) c.Set(x, y, Ink);
            return Sliced(c, "Plaque", 5);
        });

        /// <summary>Ruban clair derrière un nom (dialogues).</summary>
        public static Sprite Ribbon() => Cached("ruban", () =>
        {
            const int n = 14;
            var c = new PixelCanvas(n, n);
            c.Rect(0, 0, n, n, Ink).Rect(1, 1, n - 2, n - 2, H("a33f52")).Rect(1, n - 3, n - 2, 2, H("cf6a7c")).Rect(1, 1, n - 2, 2, H("74283a")).Rect(2, 3, n - 4, 1, H("e0b860"));
            Corners(c, 2);
            foreach (int x in new[] { 1, n - 2 }) foreach (int y in new[] { 1, n - 2 }) c.Set(x, y, Ink);
            return Sliced(c, "Ruban", 5);
        });

        /// <summary>Bouton : gris clair, il prend la couleur qu'on lui donne.</summary>
        public static Sprite Button() => Cached("bouton", () =>
        {
            const int n = 16;
            Color32 G(byte v) => new Color32(v, v, v, 255);
            var c = new PixelCanvas(n, n);
            c.Rect(0, 0, n, n, G(34)).Rect(1, 1, n - 2, n - 2, G(228)).Rect(1, n - 2, n - 2, 1, G(255)).Rect(1, 1, n - 2, 2, G(140)).Rect(1, 3, 1, n - 5, G(244)).Rect(n - 2, 3, 1, n - 5, G(190));
            c.Rect(3, n - 4, 2, 1, G(255));
            Corners(c, 2);
            foreach (int x in new[] { 1, n - 2 }) foreach (int y in new[] { 1, n - 2 }) c.Set(x, y, G(34));
            return Sliced(c, "Bouton", 5);
        });

        /// <summary>Fond arrondi tout simple (fiches, lignes), à teinter.</summary>
        public static Sprite Soft() => Cached("doux", () =>
        {
            var c = new PixelCanvas(12, 12);
            c.Rect(0, 0, 12, 12, new Color32(255, 255, 255, 255)).Rect(0, 0, 12, 1, new Color32(190, 190, 190, 255));
            Corners(c, 2);
            return Sliced(c, "Fond doux", 4);
        });

        /// <summary>Bouton rond pour le jeu au doigt, à teinter.</summary>
        public static Sprite Round() => Cached("rond", () =>
        {
            var c = new PixelCanvas(40, 40);
            c.Ellipse(20f, 20f, 20f, 20f, new Color32(40, 40, 40, 255)).Ellipse(20f, 19.5f, 18f, 17.5f, new Color32(170, 170, 170, 255)).Ellipse(20f, 21f, 18f, 17f, new Color32(235, 235, 235, 255)).Ellipse(16f, 29f, 7f, 3.5f, new Color32(255, 255, 255, 255));
            return c.ToSprite("Bouton rond", new Vector2(0.5f, 0.5f));
        });

        /// <summary>Case d'objet : un creux sombre dans le bois.</summary>
        public static Sprite Slot() => Cached("case", () =>
        {
            const int n = 16;
            var c = new PixelCanvas(n, n);
            c.Rect(0, 0, n, n, Ink).Rect(1, 1, n - 2, n - 2, H("6e4a2e")).Rect(1, 1, n - 2, 1, H("a3713f")).Rect(1, n - 2, n - 2, 1, H("4a2f1c"));
            c.Rect(2, 2, n - 4, n - 4, H("2e2438")).Rect(2, n - 4, n - 4, 2, H("201829"));
            Corners(c, 1);
            return Sliced(c, "Case", 5);
        });

        /// <summary>Le cadre doré de la case choisie (vide au milieu).</summary>
        public static Sprite SlotSelected() => Cached("case_choisie", () =>
        {
            const int n = 18;
            var c = new PixelCanvas(n, n);
            c.Rect(0, 0, n, n, Ink).Rect(1, 1, n - 2, n - 2, H("ffcf5a")).Rect(1, n - 2, n - 2, 1, H("fff1b0")).Rect(1, 1, n - 2, 1, H("c8902e")).Rect(3, 3, n - 6, n - 6, Ink).Rect(4, 4, n - 8, n - 8, new Color32(0, 0, 0, 0));
            Corners(c, 2);
            foreach (int x in new[] { 1, n - 2 }) foreach (int y in new[] { 1, n - 2 }) c.Set(x, y, Ink);
            return Sliced(c, "Case choisie", 6);
        });

        // ------------------------------------------------------------------ Icônes (16x16)

        public static Sprite Icon(string id) => Cached("icone_" + id, () =>
        {
            var c = new PixelCanvas(18, 18);
            switch (id)
            {
                case "perso":
                    c.Ellipse(9f, 5f, 6f, 5f, H("4a7ab0")).Rect(2, 0, 14, 2, default).Rect(8, 2, 2, 7, H("f3ead2")).Ellipse(9f, 12f, 4.2f, 4.2f, H("f2c9a0")).Ellipse(9f, 14f, 4.6f, 3f, H("3a2a30")).Rect(5, 11, 2, 2, H("3a2a30"));
                    c.Rect(7, 11, 1, 1, Ink).Rect(11, 11, 1, 1, Ink);
                    break;
                case "construire":
                    for (int i = 0; i < 9; i++) c.Rect(2 + i, 2 + i, 2, 2, H("b07a48"));
                    c.Rect(8, 11, 8, 4, H("9aa6b8")).Rect(8, 14, 8, 1, H("d8e2ee")).Rect(7, 9, 4, 4, H("7a8698")).Rect(13, 10, 3, 2, H("9aa6b8"));
                    break;
                case "journal":
                    c.Rect(3, 2, 12, 14, H("b5443c")).Rect(3, 2, 2, 14, H("7e2a28")).Rect(5, 2, 10, 2, H("f3ead2")).Rect(7, 8, 6, 5, H("f3d98a")).Rect(8, 10, 4, 1, H("7e2a28")).Rect(12, 13, 2, 4, H("ffd35a"));
                    break;
                case "carte":
                    c.Rect(1, 3, 5, 12, H("e8d7a8")).Rect(6, 2, 6, 12, H("d4bf88")).Rect(12, 3, 5, 12, H("e8d7a8"));
                    c.Rect(2, 10, 3, 3, H("7fae5a")).Rect(13, 5, 3, 4, H("6aa6c8")).Rect(5, 6, 1, 1, H("b5342c")).Rect(7, 7, 2, 1, H("b5342c")).Rect(10, 8, 1, 1, H("b5342c")).Rect(12, 11, 3, 1, H("b5342c")).Rect(13, 10, 1, 3, H("b5342c"));
                    break;
                case "sac":
                    c.Ellipse(9f, 7f, 6.5f, 6f, H("b07a48")).Ellipse(7f, 8f, 2.6f, 2.6f, H("cf9c66")).Rect(6, 12, 6, 2, H("8a5a30")).Rect(4, 13, 10, 3, H("b07a48")).Rect(6, 12, 6, 1, H("ffcf5a")).Rect(8, 5, 3, 3, H("ffcf5a"));
                    break;
                case "fabriquer": // un marteau sur une enclume
                    c.Rect(3, 2, 12, 2, H("5a6076")).Rect(6, 4, 6, 3, H("6b7288")).Rect(2, 7, 13, 3, H("9aa6b8")).Rect(2, 9, 13, 1, H("d8e2ee")).Rect(14, 8, 3, 1, H("9aa6b8"));
                    for (int i = 0; i < 6; i++) c.Rect(9 + i, 11 + i, 2, 2, H("b07a48"));
                    c.Rect(4, 12, 6, 4, H("e8b43a")).Rect(4, 15, 6, 1, H("fff1b0"));
                    break;
                case "menu":
                    c.Ellipse(9f, 9f, 6f, 6f, H("b8bccb")).Rect(8, 1, 3, 16, H("b8bccb")).Rect(1, 8, 16, 3, H("b8bccb")).Rect(3, 3, 3, 3, H("b8bccb")).Rect(12, 3, 3, 3, H("b8bccb")).Rect(3, 12, 3, 3, H("b8bccb")).Rect(12, 12, 3, 3, H("b8bccb"));
                    c.Ellipse(9.5f, 9.5f, 2.6f, 2.6f, H("4a4458"));
                    break;
                case "piece":
                    c.Ellipse(9f, 9f, 6.5f, 6.5f, H("c8902e")).Ellipse(8.6f, 9.5f, 5.4f, 5.4f, H("ffcf5a")).Rect(7, 7, 4, 4, H("8a5c18")).Rect(8, 8, 2, 2, H("3a2410")).Rect(5, 12, 2, 1, H("fff1b0"));
                    break;
                case "soleil":
                    c.Ellipse(9f, 9f, 4.5f, 4.5f, H("ffc93c")).Ellipse(8f, 10f, 2.4f, 2.4f, H("fff0a8"));
                    c.Rect(8, 15, 2, 2, H("ffa52e")).Rect(8, 1, 2, 2, H("ffa52e")).Rect(1, 8, 2, 2, H("ffa52e")).Rect(15, 8, 2, 2, H("ffa52e")).Rect(3, 13, 2, 2, H("ffa52e")).Rect(13, 13, 2, 2, H("ffa52e")).Rect(3, 3, 2, 2, H("ffa52e")).Rect(13, 3, 2, 2, H("ffa52e"));
                    return c.ToSprite("Soleil", new Vector2(0.5f, 0.5f));
                case "lune":
                    c.Ellipse(9f, 9f, 6.5f, 6.5f, H("f3ecc4")).Ellipse(12f, 11f, 5.4f, 5.4f, default).Rect(14, 13, 1, 1, H("ffffff")).Rect(15, 7, 1, 1, H("ffffff"));
                    return c.ToSprite("Lune", new Vector2(0.5f, 0.5f));
            }
            return c.Outline(Ink).ToSprite("Icône " + id, new Vector2(0.5f, 0.5f));
        });

        // ------------------------------------------------------------------ L'illustration de l'écran titre

        public const int TitleW = 480, TitleH = 270;

        static void Disc(PixelCanvas c, float cx, float cy, float rx, float ry, Color32 col)
        {
            for (int y = Mathf.Max(0, (int)(cy - ry)); y <= Mathf.Min(c.H - 1, (int)(cy + ry)); y++)
                for (int x = Mathf.Max(0, (int)(cx - rx)); x <= Mathf.Min(c.W - 1, (int)(cx + rx)); x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) c.Set(x, y, col);
                }
        }

        /// <summary>Le village au crépuscule : grande lune, montagnes, torii, maisons allumées qui se reflètent dans l'eau.</summary>
        public static Sprite TitleScene() => Cached("titre", () =>
        {
            var c = new PixelCanvas(TitleW, TitleH);
            var rnd = new System.Random(12);
            const int water = 62;

            // Ciel en bandes, avec un tramage entre deux couleurs
            string[] sky = { "f2a07a", "e07a78", "b65a7e", "7c4680", "4c3674", "2f2860", "1e1d4a", "151638" };
            for (int y = water; y < TitleH; y++)
            {
                float t = (y - water) / (float)(TitleH - water) * (sky.Length - 1);
                int k = Mathf.Min(sky.Length - 2, (int)t);
                float f = t - k;
                for (int x = 0; x < TitleW; x++)
                {
                    int dither = ((x & 1) * 2 + (y & 1) * 3) % 4;
                    c.Set(x, y, H(f > 0.3f + dither * 0.13f ? sky[k + 1] : sky[k]));
                }
            }
            for (int i = 0; i < 90; i++) c.Set(rnd.Next(TitleW), 170 + rnd.Next(100), H(rnd.Next(3) == 0 ? "fff6d8" : "a8a4dc"));

            // Lune
            Disc(c, 342, 190, 41, 41, H("57407e")); Disc(c, 342, 190, 35, 35, H("fbe9c0")); Disc(c, 336, 196, 28, 28, H("fff6dc"));
            Disc(c, 352, 182, 7, 5, H("f0d6a6")); Disc(c, 330, 178, 4, 3, H("f0d6a6")); Disc(c, 358, 204, 4, 4, H("f0d6a6"));

            // Nuages fins
            foreach (var (x, y, w) in new[] { (60, 214, 46), (120, 206, 30), (262, 176, 40), (400, 170, 44), (430, 226, 34), (210, 236, 26) })
                for (int k = 0; k < 3; k++) c.Rect(x + k * 7, y + k * 3, w - k * 10, 2, H(k == 0 ? "d98a8e" : k == 1 ? "a8648c" : "8a5490"));

            // Trois rangs de montagnes
            void Range(int bottom, float amp, float freq, float phase, string col, string snow)
            {
                for (int x = 0; x < TitleW; x++)
                {
                    float v = Mathf.Abs(Mathf.Sin(x * freq + phase)) * 0.65f + Mathf.Abs(Mathf.Sin(x * freq * 2.3f + phase * 2f)) * 0.35f;
                    int top = bottom + (int)(amp * v) + (x * 7 % 3 == 0 ? 1 : 0);
                    for (int y = water; y < top; y++) c.Set(x, y, H(snow != null && y > bottom + amp * 0.74f + (x * 5 % 7) ? snow : col));
                }
            }
            Range(100, 72f, 0.0125f, 0.6f, "6a4a80", "e9c6cc");
            Range(88, 46f, 0.021f, 2.1f, "4a3a6c", null);
            Range(74, 26f, 0.034f, 0.9f, "33305a", null);

            // La rive et sa forêt de pins
            for (int x = 0; x < TitleW; x++) { int h = water + 8 + (int)(4f * Mathf.Sin(x * 0.03f)); c.Rect(x, water, 1, h - water, H("1f2444")); }
            for (int i = 0; i < 70; i++)
            {
                int x = rnd.Next(TitleW), h = 12 + rnd.Next(16), y0 = water + 6;
                if (x > 150 && x < 330) h = 8 + rnd.Next(6);
                for (int k = 0; k < h; k++) { int half = Mathf.Max(0, (h - k) / 3 - (k % 4 == 0 ? 1 : 0)); c.Rect(x - half, y0 + k, half * 2 + 1, 1, H("1a2040")); }
            }

            // Les maisons allumées
            foreach (var (x, w, h) in new[] { (166, 34, 15), (208, 28, 13), (262, 40, 18), (310, 26, 12), (126, 26, 12), (348, 32, 14), (236, 20, 11) })
            {
                int y = water + 6;
                c.Rect(x, y, w, h, H("2a2038"));
                for (int k = 0; k < 9; k++) c.Rect(x - 4 + k * k / 12, y + h + k, w + 8 - 2 * (k * k / 12), 1, H(k == 0 ? "5a4a72" : k % 3 == 0 ? "2e2a4c" : "3a3458"));
                c.Rect(x - 6, y + h, 3, 2, H("5a4a72")).Rect(x + w + 3, y + h, 3, 2, H("5a4a72"));
                for (int k = x + 4; k < x + w - 5; k += 9) c.Rect(k, y + 4, 5, 6, H("ffc86a")).Rect(k + 1, y + 5, 3, 4, H("fff0b8")).Rect(k + 2, y + 4, 1, 6, H("b5743a"));
            }

            // L'eau : reflet du ciel et de la rive, strié
            for (int y = 0; y < water; y++)
                for (int x = 0; x < TitleW; x++)
                {
                    int wave = (int)(2f * Mathf.Sin(y * 0.9f + x * 0.02f));
                    Color a = c.Get(Mathf.Clamp(x + wave, 0, TitleW - 1), Mathf.Min(TitleH - 1, water + (water - y)));
                    var col = Color.Lerp(a, (Color)H("2a2a5c"), 0.45f);
                    if ((y * 13 + (x + y * 5) / 22) % 9 == 0) col = Color.Lerp(col, Color.white, 0.12f);
                    c.Set(x, y, col);
                }

            // Le grand torii dans l'eau
            {
                Color32 r = H("c8423c"), rl = H("ea6a56"), rd = H("84242c");
                const int tx = 92, ty = 30;
                foreach (int px in new[] { tx, tx + 58 })
                    c.Rect(px, ty, 8, 78, r).Rect(px, ty, 2, 78, rl).Rect(px + 6, ty, 2, 78, rd).Rect(px - 1, ty, 10, 7, H("2a1a28"));
                c.Rect(tx - 8, ty + 58, 82, 6, r).Rect(tx - 8, ty + 63, 82, 1, rl).Rect(tx - 8, ty + 58, 82, 1, rd);
                for (int x = -20; x < 86; x++) { int up = (x - 33) * (x - 33) / 420; c.Rect(tx + x, ty + 78 + up, 1, 5, r).Rect(tx + x, ty + 83 + up, 1, 4, H("2a1a28")).Rect(tx + x, ty + 86 + up, 1, 1, H("5a3a50")).Rect(tx + x, ty + 78 + up, 1, 1, rd); }
                c.Rect(tx + 28, ty + 64, 10, 14, H("2a1a28")).Rect(tx + 30, ty + 66, 6, 10, H("e0b860"));
                for (int y = 0; y < 26; y++) foreach (int px in new[] { tx, tx + 58 }) if (y % 3 != 1) c.Rect(px + (y % 4 == 0 ? 1 : 0), ty - 1 - y, 8, 1, H("6a2a44"));
            }

            // Branches de cerisier au premier plan
            void Branch(float x, float y, float dx, float dy, int len, int seed)
            {
                var r = new System.Random(seed);
                for (int i = 0; i < len; i++)
                {
                    int t = Mathf.Max(1, 5 - i * 5 / len);
                    c.Rect((int)x, (int)y, t, t, H("2c1a28"));
                    if (i > len / 5 && r.Next(3) == 0)
                    {
                        float bx = x + r.Next(-12, 13), by = y + r.Next(-9, 8), s = 3f + r.Next(5);
                        Disc(c, bx, by, s + 1f, s, H("a8557e")); Disc(c, bx - 1, by + 1.5f, s, s - 1f, H("e58aae")); Disc(c, bx - 2, by + 3f, s * 0.5f, s * 0.4f, H("ffc9dc"));
                    }
                    x += dx; y += dy + (float)(r.NextDouble() - 0.5) * 1.3f;
                }
            }
            Branch(482, 262, -1.5f, -0.28f, 96, 3); Branch(482, 236, -1.2f, -0.55f, 66, 9); Branch(-4, 268, 1.4f, -0.34f, 84, 5); Branch(-4, 250, 1.1f, -0.7f, 46, 17);
            return c.ToSprite("Écran titre", new Vector2(0.5f, 0.5f));
        });
    }
}
