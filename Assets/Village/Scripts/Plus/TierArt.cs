using UnityEngine;

namespace Village.Plus
{
    /// <summary>Les dessins de l'équipement par matière (bois, pierre, fer, or, diamant, lave) : pioches et armures. Les armes passent par ArsenalArt.</summary>
    public static class TierArt
    {
        static Color32 H(string hex) => PixelCanvas.Hex(hex);
        static readonly Color32 None = new Color32(0, 0, 0, 0);

        /// <summary>Lame, reflet, ombre, manche, ornement.</summary>
        public static readonly string[][] Metal =
        {
            new[] { "c08a52", "e8bf86", "8a5a30", "6a4424", "8fb04a" },
            new[] { "9aa0ac", "ccd2da", "666c7a", "7a5232", "7a9a6a" },
            new[] { "cfd8e4", "ffffff", "8794a8", "5a3a2a", "b04a4a" },
            new[] { "f6c23c", "fff0a0", "b87a1c", "7a2a30", "e84a5a" },
            new[] { "56dce2", "e8ffff", "2a96b8", "3a3a68", "b8a0ff" },
            new[] { "5a3038", "ffc24a", "2c1820", "3a1c1c", "ff7a2a" }, // lave : une roche noire, fendue de feu
            new[] { "f6c8f0", "ffffff", "8ab0f4", "4a3a78", "ffd87a" }, // la lame de l'aurore
        };

        /// <summary>La matière se voit : veines du bois, grain de la pierre, facettes du diamant.</summary>
        public static Color32 Grain(int tier, float a, float b, Color32 col)
        {
            var k = Metal[tier];
            if (!Same(col, H(k[0]))) return col;
            if (tier == 0 && Mathf.Repeat(a * 0.9f + Mathf.Sin(b * 1.4f), 4f) < 0.9f) return H(k[2]);
            if (tier == 1 && Mathf.Repeat(Mathf.Floor(a) * 7f + Mathf.Floor(b) * 3f, 11f) < 2f) return H(k[2]);
            if (tier == 4 && Mathf.Repeat(a - b * 1.3f, 5f) < 1.2f) return H(k[1]);
            if (tier == 5 && Mathf.Repeat(a + Mathf.Sin(b * 2.1f + a * 0.6f) * 1.4f, 4f) < 1.3f) return H(k[4]);
            if (tier == 6) return Color.HSVToRGB(Mathf.Repeat(0.88f - a * 0.035f, 1f), 0.32f, 1f);
            return col;
        }
        static bool Same(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

        /// <summary>Un point de la pioche. a = le long du manche, b = en travers.</summary>
        public static Color32 Pick(int tier, float a, float b)
        {
            var k = Metal[tier];
            float ab = Mathf.Abs(b), mid = 11f - b * b * 0.052f, half = 2f * (1f - ab / 11.5f) + 0.45f;
            if (ab < 10.4f && Mathf.Abs(a - mid) < half) return a - mid > half * 0.2f ? H(k[1]) : a - mid < -half * 0.5f ? H(k[2]) : Grain(tier, a, b, H(k[0]));
            if (ab < 2f && a > 8f && a < 13.6f) return H(k[4]);
            if (a >= -8f && a < 12f && ab <= 1.15f) return b > 0.1f ? Color32.Lerp(H(k[3]), new Color32(255, 255, 255, 255), 0.22f) : H(k[3]);
            return default;
        }

        // ------------------------------------------------------------------ Les armures

        // sombre, normal, clair, ornement, doublure
        public static readonly string[][] Sets =
        {
            new[] { "6a4424", "a8723e", "d8a468", "8fb84a", "e8d8a8" },
            new[] { "4c525e", "7e8694", "b8c0cc", "7aa06a", "d8d0c0" },
            new[] { "5a6678", "a4b0c2", "eef2fa", "b83a3a", "3a3f52" },
            new[] { "a86a14", "f0b82e", "fff0a0", "c8283c", "ffffff" },
            new[] { "1c7a9a", "4ed0dc", "dcffff", "8a6ae8", "ffffff" },
            new[] { "26161e", "4e3038", "8a5c60", "ff7a2a", "ffd25a" },
            new[] { "6a3a24", "b0703e", "f0dcc0", "d03a2a", "fff4e0" }, // fourrure (armure du climat, contre le froid)
            new[] { "3a6a9a", "7ab8e8", "e8f6ff", "40c8c0", "ffffff" }, // soie fraîche (contre la chaleur)
            new[] { "7a1e14", "c8402a", "ff8a4a", "ffd04a", "3a1410" }, // braise (armures des éléments, voir Plus/Elements)
            new[] { "1a4a7a", "2e7ac8", "8ad0ff", "e8f4ff", "163050" }, // marée
            new[] { "5a4a14", "c8a42a", "fff07a", "6a5cff", "2a2418" }, // orage
            new[] { "4a7a9a", "9ad4ec", "f0fcff", "5ab0e8", "ffffff" }, // givre
        };

        static void Line(PixelCanvas c, float x0, float y0, float x1, float y1, int w, Color32 col)
        {
            int n = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0))) * 2 + 1;
            for (int i = 0; i <= n; i++) c.Rect(Mathf.RoundToInt(x0 + (x1 - x0) * i / n), Mathf.RoundToInt(y0 + (y1 - y0) * i / n), w, w, col);
        }

        /// <summary>Le grain de la matière, sur toute l'icône.</summary>
        static void Texture(PixelCanvas c, int t, Color32 from, Color32 to)
        {
            if (t == 2 || t == 3) return;
            for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                {
                    if (!Same(c.Get(x, y), from)) continue;
                    if (t == 0 ? y % 4 == 0 && (x + y) % 7 != 0 : t == 1 ? (x * 7 + y * 13) % 17 < 2 : (x + y) % 7 == 0) c.Rect(x, y, 1, 1, to);
                }
        }

        public static void Icon(PixelCanvas c, int t, int slot)
        {
            var k = Sets[t];
            Color32 d = H(k[0]), m = H(k[1]), l = H(k[2]), o = H(k[3]), u = H(k[4]);
            switch (slot)
            {
                case 0: // un casque rond, avec un cimier propre à chaque matière
                    c.Ellipse(12f, 9f, 9f, 9f, d).Ellipse(11.5f, 10f, 8f, 8f, m).Ellipse(8.5f, 13f, 3.2f, 2.6f, l).Rect(2, 0, 20, 4, None);
                    c.Rect(2, 4, 5, 6, m).Rect(17, 4, 5, 6, d).Rect(7, 4, 10, 5, H("1b1626")).Rect(11, 5, 2, 5, d).Rect(3, 9, 18, 1, l);
                    if (t == 0) { Line(c, 12, 17, 12, 20, 1, d); c.Ellipse(9.5f, 20.5f, 3f, 1.6f, o).Ellipse(14.5f, 21f, 3f, 1.6f, H("a8d060")); }
                    else if (t == 1) c.Rect(5, 15, 3, 3, d).Rect(16, 15, 3, 3, d).Rect(5, 17, 2, 1, l).Rect(16, 17, 2, 1, l).Rect(10, 17, 5, 2, o);
                    else if (t == 2) { c.Rect(11, 16, 2, 4, d).Ellipse(15f, 20f, 5f, 2.6f, o).Ellipse(16f, 20.6f, 3f, 1.2f, H("e86a5a")); }
                    else if (t == 3) { c.Ellipse(12f, 18.5f, 3.6f, 3.6f, l).Ellipse(12f, 18.5f, 2f, 2f, o); foreach (int x in new[] { 5, 17 }) c.Rect(x, 16, 2, 4, l); c.Rect(6, 4, 1, 5, u); }
                    else foreach (var (x, h) in new[] { (6, 4), (11, 6), (16, 4) }) for (int i = 0; i < h; i++) c.Rect(x + (i > h - 3 ? 1 : 0), 16 + i, i > h - 3 ? 1 : 3, 1, t == 5 ? i > h - 3 ? u : o : i % 2 == 0 ? l : m);
                    break;
                case 1: // un plastron et ses épaulières
                    c.Rect(6, 2, 12, 17, d).Rect(7, 3, 10, 16, m).Ellipse(4.5f, 16.5f, 4f, 4f, d).Ellipse(19.5f, 16.5f, 4f, 4f, d).Ellipse(4.2f, 17f, 3f, 3f, m).Ellipse(19.8f, 17f, 3f, 3f, m);
                    c.Rect(3, 18, 3, 1, l).Rect(18, 18, 3, 1, l).Rect(8, 14, 3, 3, l).Rect(10, 17, 4, 2, None).Rect(7, 8, 10, 1, d).Rect(6, 5, 12, 2, t == 0 ? u : o).Rect(11, 4, 2, 4, t == 2 ? l : u);
                    if (t == 0) Line(c, 8, 16, 15, 9, 1, o);
                    else if (t == 1) c.Rect(13, 12, 3, 2, o).Rect(8, 10, 2, 1, o);
                    else if (t == 2) foreach (int y in new[] { 10, 13 }) c.Rect(8, y, 1, 1, u).Rect(15, y, 1, 1, u).Rect(11, 9, 2, 7, d);
                    else c.Ellipse(12f, 12.5f, 2.8f, 2.8f, t == 3 ? o : u).Ellipse(12f, 12.5f, 1.4f, 1.4f, t == 3 ? l : o);
                    break;
                case 2:
                    foreach (int x in new[] { 1, 13 })
                    {
                        c.Rect(x + 1, 3, 8, 12, d).Rect(x + 1, 4, 7, 11, m).Rect(x + 2, 12, 5, 2, l).Rect(x + (x == 1 ? 8 : -1), 8, 3, 5, d).Rect(x, 2, 10, 3, t == 0 ? u : o).Rect(x, 4, 10, 1, l);
                        c.Rect(x + 3, 13, 1, 3, d).Rect(x + 5, 13, 1, 3, d).Rect(x + 1, 15, 2, 2, m).Rect(x + 4, 15, 1, 2, m).Rect(x + 6, 15, 2, 2, m);
                        if (t >= 3) c.Rect(x + 3, 7, 3, 3, u).Rect(x + 4, 8, 1, 1, o);
                    }
                    break;
                case 3:
                    foreach (int x in new[] { 1, 13 })
                    {
                        c.Rect(x + 1, 5, 6, 14, d).Rect(x + 1, 6, 5, 13, m).Rect(x + 1, 2, 9, 5, d).Rect(x + 1, 3, 8, 4, m).Rect(x + 7, 5, 2, 1, l).Rect(x + 1, 1, 9, 2, H(t == 0 ? "4a2e18" : "3a2c34")).Rect(x, 17, 8, 3, t == 0 ? u : o).Rect(x + 2, 11, 2, 5, l).Rect(x + 1, 8, 6, 1, d);
                        if (t >= 3) c.Rect(x + 3, 18, 2, 1, u);
                    }
                    break;
                default:
                    for (int y = 2; y < 21; y++) { int half = 4 + (20 - y) * 6 / 18; c.Rect(12 - half, y, half * 2, 1, m).Rect(12 + half - 3, y, 3, 1, d).Rect(12 - half, y, 2, 1, l); }
                    c.Rect(11, 4, 1, 12, d).Rect(6, 3, 1, 8, d).Rect(16, 3, 1, 9, d).Rect(7, 19, 10, 2, o).Ellipse(12f, 19.5f, 1.8f, 1.8f, u);
                    if (t == 0) foreach (var (x, y) in new[] { (5, 5), (9, 9), (14, 6), (13, 13), (8, 14), (17, 3) }) c.Ellipse(x + 0.5f, y, 2.2f, 1.3f, o).Set(x, y, H("c0e080"));
                    else if (t == 2) for (int y = 3; y < 18; y += 2) for (int x = 5 + y % 4 / 2; x < 19; x += 3) { if (c.Get(x, y).a != 0) c.Rect(x, y, 1, 1, u); }
                    else if (t == 3) { Line(c, 5, 4, 10, 8, 1, o); Line(c, 13, 8, 18, 4, 1, o); c.Rect(3, 2, 18, 1, o); }
                    else if (t >= 4) foreach (var (x, y) in new[] { (6, 6), (10, 11), (14, 7), (16, 4), (9, 4), (13, 14) }) c.Rect(x, y, 1, 1, u).Rect(x + 1, y, 1, 1, l).Rect(x, y + 1, 1, 1, l);
                    break;
            }
            if (slot < 4) Texture(c, t, m, t == 4 ? l : t == 5 ? o : d);
        }

        /// <summary>Ce qu'on voit sur le personnage. R(x, y depuis le haut, largeur, hauteur, couleur).</summary>
        public static void Worn(System.Action<int, int, int, int, Color32> R, int t, int part, int dir)
        {
            var k = Sets[t];
            Color32 d = H(k[0]), m = H(k[1]), l = H(k[2]), o = H(k[3]), u = H(k[4]);
            bool side = dir >= 2;
            if (part == 0)
            {
                R(4, 0, 8, 1, m); R(2, 1, 12, 3, m); R(1, 3, 14, 2, m); R(3, 1, 4, 1, l); R(1, 5, 14, 1, d);
                R(1, 6, 2, 3, d); if (!side) R(13, 6, 2, 3, d);
                if (dir == 1) { R(2, 6, 12, 2, m); R(2, 8, 12, 1, d); }
                else if (side) { R(10, 6, 5, 3, m); R(10, 8, 5, 1, d); }
                int x = side ? 6 : 7;
                if (t == 0) { R(x, 1, 2, 1, d); R(x - 2, 0, 3, 1, o); R(x + 1, 0, 3, 1, H("a8d060")); }
                else if (t == 1) { R(3, 0, 2, 2, d); R(11, 0, 2, 2, d); R(x, 1, 2, 2, o); }
                else if (t == 2) { R(x, 0, 2, 4, o); if (side) R(8, 0, 4, 2, o); else R(x, 0, 3, 1, H("e86a5a")); }
                else if (t == 3) { R(x - 1, 0, 4, 3, l); R(x, 1, 2, 1, o); R(2, 0, 1, 3, l); R(13, 0, 1, 3, l); }
                else { var s = t == 5 ? o : l; R(x, 0, 2, 3, s); R(3, 0, 2, 2, s); R(11, 0, 2, 2, s); R(x, 3, 2, 1, t == 5 ? u : o); }
            }
            else if (part == 1)
            {
                int x = side ? 4 : 3, w = side ? 8 : 10;
                R(x, 11, w, 4, m); R(x, 14, w, 1, d); R(x + 1, 11, 2, 2, l); R(x, 13, w, 1, t == 0 ? u : o);
                R(x - 1, 11, 2, 2, m); if (!side) R(x + w - 1, 11, 2, 2, d);
                if (dir == 0) { R(7, 11, 2, 2, t >= 3 ? u : d); }
            }
            else
            {
                if (dir == 1) { R(2, 10, 12, 5, m); R(1, 12, 14, 3, m); R(1, 15, 14, 1, o); R(4, 11, 1, 4, d); R(8, 11, 1, 4, d); R(11, 11, 1, 4, d); R(3, 10, 10, 1, l); if (t >= 4) { R(6, 12, 1, 1, u); R(10, 13, 1, 1, u); R(3, 13, 1, 1, u); } else if (t == 0) { R(5, 12, 2, 1, o); R(9, 13, 2, 1, o); } }
                else if (dir == 0) { R(0, 11, 2, 4, m); R(14, 11, 2, 4, d); R(0, 15, 2, 1, o); R(14, 15, 2, 1, o); R(3, 10, 10, 1, o); }
                else { R(11, 10, 4, 5, m); R(13, 12, 4, 3, m); R(12, 15, 5, 1, o); R(12, 11, 1, 4, d); R(10, 10, 3, 1, o); }
            }
        }
    }
}
