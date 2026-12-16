using System.Collections.Generic;
using UnityEngine;

namespace Village.Plus
{
    /// <summary>
    /// Les dessins des 15 armes et des 15 pièces d'armure (voir Arsenal).
    /// Une arme est dessinée une seule fois, dans son propre repère (le long du manche, en travers) :
    /// on s'en sert pour l'icône (en diagonale) et pour l'arme en main (pointe vers le bas, comme le sabre).
    /// </summary>
    public static class ArsenalArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static Color32 H(string hex) => PixelCanvas.Hex(hex);
        static readonly Color32 Ink = PixelCanvas.Hex("1b1626");

        // lame, reflet, ombre, manche, ornement
        static readonly string[][] Colors =
        {
            new[] { "a9def5", "f4feff", "5b9ac8", "3a4a78", "e8eef8" }, // katana des cimes
            new[] { "48e8f0", "ffffff", "e040c0", "2a2c40", "ff6ad8" }, // sabre néon
            new[] { "4a2f7a", "c98aff", "23163f", "3a2030", "b04ae0" }, // lame du vide
            new[] { "cfd6e0", "ffffff", "8a96b4", "9ab05a", "6a8038" }, // lance de bambou
            new[] { "7ed0b8", "e6fff4", "3a8a7a", "7a4a28", "f2d27a" }, // naginata du vent
            new[] { "ff8a3a", "ffe08a", "c03a24", "8a2230", "ffcf5a" }, // lance du dragon
            new[] { "a9b2c4", "eef2fa", "6b7488", "8a5a30", "a33f52" }, // hache de guerre
            new[] { "8fd4f2", "f4feff", "4a8cc0", "4a5a80", "dfe8f0" }, // hache de glace
            new[] { "6b7488", "ffe84a", "3f475c", "3a3048", "ffd24a" }, // hache-tonnerre
            new[] { "c8d0dc", "ffffff", "7a8498", "9a6a38", "7ab04a" }, // faux des moissons
            new[] { "5a4a86", "d6a0ff", "2c2048", "2a2030", "ff5a7a" }, // faux d'ombre
            new[] { "7fc4e8", "f0fcff", "4a7ab0", "f6f6ff", "bfeaff" }, // arc du givre
            new[] { "e8a030", "fff0a0", "b05a20", "fff6d8", "ff7a3a" }, // arc solaire
            new[] { "8a94b0", "e6ecfa", "4a5270", "2a2c40", "4ae8f0" }, // pistolet à impulsion
            new[] { "5c6484", "b8c4e0", "343a54", "2a2030", "ff5ac8" }, // canon à plasma
        };

        static bool Crescent(float a, float b, float ca, float cb, float outer, float ia, float ib, float inner) =>
            (a - ca) * (a - ca) + (b - cb) * (b - cb) < outer * outer && (a - ia) * (a - ia) + (b - ib) * (b - ib) > inner * inner;

        /// <summary>Les pioches : numéros 60 à 65.</summary>
        const int PickFirst = 60, PickShape = 15;
        static int ShapeOf(int w) { if (w >= PickFirst) return PickShape; if (w < Tiers.FirstGear) return w; int k = (w - Tiers.FirstGear) % 4; return k == 0 ? 0 : k == 1 ? 3 : k == 2 ? 6 : 11; }

        /// <summary>La couleur d'un point de l'arme. a = le long (0 = la main, positif = vers la pointe), b = en travers.</summary>
        static Color32 Pixel(int w, float a, float b)
        {
            if (w >= PickFirst) return TierArt.Pick(w - PickFirst, a, b);
            int tier = w >= Tiers.FirstGear ? (w - Tiers.FirstGear) / 4 : -1;
            var k = tier >= 0 ? TierArt.Metal[tier] : Colors[w];
            w = ShapeOf(w);
            Color32 main = H(k[0]), edge = H(k[1]), dark = H(k[2]), grip = H(k[3]), gem = H(k[4]);
            float ab = Mathf.Abs(b);
            Color32 Blade(float d, float half) => d > half * 0.35f ? edge : d < -half * 0.45f ? dark : main;
            switch (w)
            {
                case 0: case 1: case 2: // épées
                {
                    float len = w == 2 ? 17f : 16f, t = a / len, half = tier >= 0 ? 1.8f + 0.16f * tier : w == 0 ? 1.7f : w == 1 ? 1.5f : 2.7f + 0.7f * (Mathf.Repeat(t * 5f, 1f) < 0.5f ? 1f : 0f), bend = w == 0 && tier < 0 ? 2.4f * t * t : 0f;
                    if (a >= 0f && a <= len)
                    {
                        if (t > 0.84f) half *= Mathf.Max(0.25f, (1f - t) / 0.16f);
                        float d = b - bend;
                        if (Mathf.Abs(d) > half) return default;
                        if (w == 1) return Mathf.Abs(d) < half * 0.45f ? edge : d > 0f ? main : dark;
                        if (w == 2 && Mathf.Abs(d) < 0.7f && a > 2f) return gem;
                        return Blade(d, half);
                    }
                    if (a < 0f && a >= -1.8f && ab <= (w == 2 ? 4.2f : 3.3f)) return gem;
                    if (a < -1.8f && a >= -6.5f && ab <= 1.2f) return Mathf.Repeat(a, 2f) < 1f ? grip : dark;
                    return default;
                }
                case 3: case 4: case 5: // lances
                {
                    const float neck = 11f;
                    if (a >= -9f && a < neck && ab <= 1.05f) return w == 3 && Mathf.Repeat(a + 9f, 5f) < 1f ? gem : b > 0.1f ? Color32.Lerp(grip, new Color32(255, 255, 255, 255), 0.25f) : grip;
                    if (a >= neck - 1.5f && a < neck + 0.5f && ab <= 2.4f) return gem;
                    if (w == 4 && a >= neck && a <= neck + 10f) { float t = (a - neck) / 10f, bend = 3f * t * t, half = 2.3f * (t > 0.75f ? (1f - t) / 0.25f : 1f) + 0.3f; return Mathf.Abs(b - bend) <= half ? Blade(b - bend, half) : default; }
                    if (w == 3 && a >= neck && a <= neck + 8f) { float t = (a - neck) / 8f, half = t < 0.3f ? 1f + t * 5f : 2.5f * (1f - t) / 0.7f + 0.2f; return ab <= half ? Blade(b, half) : default; }
                    if (w == 5)
                    {
                        if (a >= neck && a <= neck + 10f) { float t = (a - neck) / 10f, half = 2.4f * (1f - t) + 0.5f + 0.5f * Mathf.Sin(a * 2.2f); if (ab <= half) return ab < half * 0.45f ? edge : main; }
                        foreach (float side in new[] { -1f, 1f })
                        {
                            float q = b * side, t = (a - neck) / 7f, mid = 2f + 3.4f * Mathf.Sin(Mathf.Clamp01(t) * 2.4f);
                            if (t >= 0f && t <= 1f && Mathf.Abs(q - mid) <= 1.1f * (1f - t) + 0.45f) return t > 0.55f ? edge : dark;
                        }
                    }
                    return default;
                }
                case 6: case 7: case 8: // haches
                {
                    if (w != 8 || ab < 2f || a < 5f)
                        if (a >= -7f && a < 14f && ab <= 1.15f) return a > 12f || a < -5f ? gem : b > 0.1f ? Color32.Lerp(grip, new Color32(255, 255, 255, 255), 0.22f) : grip;
                    float q8 = w == 8 ? ab : b;
                    float reach = w == 7 ? 8.5f : 7.6f, open = 1.9f + q8 * 0.62f;
                    if (q8 > 0.9f && q8 < reach && Mathf.Abs(a - 8.6f) < open && (a - 8.6f) * (a - 8.6f) + (q8 - 1f) * (q8 - 1f) < reach * reach)
                    {
                        float rim = reach - Mathf.Sqrt((a - 8.6f) * (a - 8.6f) + (q8 - 1f) * (q8 - 1f));
                        if (w == 7 && Mathf.Repeat(a * 1.3f, 3f) < 0.9f && rim < 2.2f) return default; // dents de glace
                        if (w == 8 && Mathf.Abs(a - 8.6f + (q8 - 4f) * 0.8f) < 0.7f) return gem;
                        return rim < 1.7f ? edge : q8 < 3f ? dark : main;
                    }
                    if (w != 8 && b < -0.9f && b > -3.6f && Mathf.Abs(a - 8.6f) < 1.6f) return dark; // le talon
                    return default;
                }
                case 9: case 10: // faux
                {
                    if (a >= -9f && a < 13.5f && ab <= 1.1f) return a > -3f && a < -1f ? gem : b > 0.1f ? Color32.Lerp(grip, new Color32(255, 255, 255, 255), 0.22f) : grip;
                    if (b > -1.5f && b < 13f && a > 2.5f && Crescent(a, b, 2.5f, 1.5f, 11.4f, -1.2f, 0.4f, 12f))
                        return Crescent(a, b, 2.5f, 1.5f, 11.4f, -0.2f, 0.7f, 12f) ? edge : w == 10 && Mathf.Repeat(b, 4f) < 1f ? gem : main;
                    return default;
                }
                case 11: case 12: // arcs
                {
                    float r = Mathf.Sqrt((a + 7f) * (a + 7f) + b * b);
                    if (ab < 11f && a > -3.5f && r > 10.2f && r < 12.8f) return ab < 2.2f ? H(k[2]) : w == 12 && Mathf.Repeat(ab, 3.4f) < 1f ? gem : r > 11.8f ? edge : main;
                    if (ab >= 8.6f && ab < 11.4f && a > -5f && a <= -2.6f) return gem; // les pointes
                    if (Mathf.Abs(a + 3.4f) < 0.55f && ab < 10.4f) return grip;
                    if (ab < 0.6f && a > -6f && a < 9f) return H("e0b07a");
                    if (a >= 9f && a < 12f && ab < (12f - a) * 0.8f) return edge;
                    return default;
                }
                case 13: // pistolet à impulsion
                {
                    if (a >= -2f && a <= 9f && b > -0.4f && b <= 3.2f) return b > 2.2f ? edge : a > 3f && a < 7f && b < 1.8f && b > 0.6f ? gem : b < 0.3f ? dark : main;
                    if (a > 9f && a <= 11.5f && b > 0.2f && b <= 2.6f) return a > 10.6f ? gem : dark;
                    if (a >= -2.4f && a <= 1.2f && b <= -0.4f && b > -6f) return b < -5f ? dark : a > 0.4f ? dark : grip;
                    if (a > 1.2f && a <= 3.6f && b <= -0.4f && b > -2.6f && (a > 2.8f || b < -1.8f)) return dark;
                    return default;
                }
                default: // canon à plasma
                {
                    if (a >= -5f && a <= 10f && b > -1f && b <= 4.6f) return b > 3.6f ? edge : a > 0f && a < 8f && b > 0.6f && b < 2.8f ? (Mathf.Repeat(a, 2.6f) < 1.3f ? gem : H("ffb0ea")) : b < 0f ? dark : main;
                    if (a > 10f && a <= 13f && b > -1.8f && b <= 5.2f) return a > 12f ? gem : a < 11f ? edge : dark;
                    if (a >= -8f && a < -5f && b > 0f && b <= 3.4f) return grip;
                    if (a >= -2.6f && a <= 0.8f && b <= -1f && b > -6.4f) return a > 0f ? dark : grip;
                    if (a > 5f && a <= 7.6f && b <= -1f && b > -4.4f) return grip;
                    return default;
                }
            }
        }

        static PixelCanvas Draw(int w, int size, Vector2 hand, Vector2 dir)
        {
            var c = new PixelCanvas(size, size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f - hand.x, py = y + 0.5f - hand.y;
                    var col = Pixel(w, px * dir.x + py * dir.y, px * -dir.y + py * dir.x);
                    if (w >= Tiers.FirstGear && w < PickFirst) col = TierArt.Grain((w - Tiers.FirstGear) / 4, px * dir.x + py * dir.y, px * -dir.y + py * dir.x, col);
                    if (col.a != 0) c.Set(x, y, col);
                }
            return c.Outline(Ink);
        }

        static Sprite Cached(string key, System.Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }

        static Sprite Icon24(string key, PixelCanvas c)
        {
            var tex = c.ToSprite(key, new Vector2(0.5f, 0.5f)).texture;
            var s = Sprite.Create(tex, new Rect(0, 0, c.W, c.H), new Vector2(0.5f, 0.5f), c.W, 0, SpriteMeshType.FullRect);
            s.name = key;
            return s;
        }

        /// <summary>L'icône d'une arme (0 à 14).</summary>
        public static Sprite WeaponIcon(int index) => Cached("arme_" + index, () =>
        {
            int w = ShapeOf(index);
            // Les longues armes ont une plus grande image : elles rentrent en entier dans la même case
            int size = w == PickShape ? 26 : w < 3 ? 24 : w < 6 ? 30 : w < 11 ? 28 : w < 13 ? 26 : 24;
            float at = w == PickShape ? 8f : w < 3 ? 7f : w < 6 ? 8.5f : w < 9 ? 8f : w < 11 ? 8.5f : w < 13 ? 11.5f : 8f;
            bool gun = w == 13 || w == 14;
            return Icon24("arme_" + index, Draw(index, size, new Vector2(at, gun ? 9.5f : at), gun ? new Vector2(0.9397f, 0.342f) : new Vector2(0.7071f, 0.7071f)));
        });

        /// <summary>L'arme dans la main, pointe vers le bas.</summary>
        public static Sprite WeaponHeld(int w) => Cached("arme_main_" + w, () => Draw(w, 38, new Vector2(19f, 27f), new Vector2(0f, -1f)).ToSprite("arme_main_" + w, new Vector2(0.5f, 27f / 38f + 0.02f)));

        /// <summary>Une pioche (0 = bois … 5 = lave).</summary>
        public static Sprite PickIcon(int tier) => WeaponIcon(PickFirst + tier);
        public static Sprite PickHeld(int tier) => WeaponHeld(PickFirst + tier);

        // ------------------------------------------------------------------ Les armures

        // sombre, normal, clair, ornement, doublure
        static readonly string[][] Sets =
        {
            new[] { "1f6a66", "35a596", "8ae0cc", "f6e8c8", "c9a860" }, // vent
            new[] { "3a4668", "66789c", "b4c6e0", "e8b84a", "f4f6fa" }, // cimes
            new[] { "171826", "34385a", "6a74a4", "4ae8f0", "ff5ac8" }, // néon
        };

        static void Line(PixelCanvas c, float x0, float y0, float x1, float y1, int w, Color32 col)
        {
            int n = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0))) * 2 + 1;
            for (int i = 0; i <= n; i++) c.Rect(Mathf.RoundToInt(x0 + (x1 - x0) * i / n), Mathf.RoundToInt(y0 + (y1 - y0) * i / n), w, w, col);
        }

        /// <summary>L'icône d'une pièce : set 0 à 2 (vent, cimes, néon) puis 3 à 7 (bois à diamant), slot 0 à 4 (tête, corps, mains, pieds, cape).</summary>
        public static Sprite ArmorIcon(int set, int slot) => Cached($"armure_{set}_{slot}", () =>
        {
            if (set >= Tiers.FirstSet) { var t = new PixelCanvas(24, 24); TierArt.Icon(t, set - Tiers.FirstSet, slot); return Icon24($"armure_{set}_{slot}", t.Outline(Ink)); }
            var k = Sets[set];
            Color32 d = H(k[0]), m = H(k[1]), l = H(k[2]), o = H(k[3]), u = H(k[4]);
            var c = new PixelCanvas(24, 24);
            switch (slot)
            {
                case 0:
                    if (set == 0)
                    {
                        c.Ellipse(11f, 12f, 8.5f, 5f, d).Ellipse(11f, 12.6f, 8.5f, 4.2f, m).Ellipse(11f, 14f, 6f, 2.6f, new Color32(0, 0, 0, 0)).Rect(3, 10, 16, 3, l).Rect(8, 9, 6, 5, o).Rect(10, 10, 2, 3, u);
                        Line(c, 18, 11, 21, 5, 2, m); Line(c, 18, 11, 22, 9, 2, d);
                    }
                    else if (set == 1)
                    {
                        c.Ellipse(12f, 11f, 9f, 9f, d).Ellipse(11.5f, 12f, 8f, 8f, m).Ellipse(9f, 15f, 4f, 3f, l).Rect(2, 2, 20, 5, new Color32(0, 0, 0, 0));
                        c.Rect(2, 6, 20, 3, d).Rect(2, 8, 20, 1, o).Rect(1, 4, 4, 4, m).Rect(19, 4, 4, 4, m).Rect(11, 9, 2, 10, o);
                        Line(c, 10, 14, 4, 21, 2, o); Line(c, 12, 14, 18, 21, 2, o); c.Ellipse(12f, 14f, 2.4f, 2.4f, u);
                    }
                    else
                    {
                        c.Ellipse(12f, 12f, 10f, 7f, d).Ellipse(12f, 13f, 9f, 5.6f, m).Rect(3, 9, 18, 5, H("0e2a34")).Rect(4, 10, 16, 3, o).Rect(5, 12, 6, 1, H("ffffff")).Rect(1, 9, 3, 6, u).Rect(20, 9, 3, 6, u);
                        c.Rect(19, 15, 1, 6, l).Rect(18, 20, 3, 2, u);
                    }
                    break;
                case 1:
                    c.Rect(6, 2, 12, 17, d).Rect(7, 3, 10, 16, m).Rect(1, 12, 6, 7, d).Rect(2, 13, 5, 6, m).Rect(17, 12, 6, 7, d).Rect(17, 13, 5, 6, m).Rect(2, 18, 5, 1, l).Rect(17, 18, 5, 1, l).Rect(7, 15, 3, 3, l);
                    c.Rect(10, 16, 4, 3, new Color32(0, 0, 0, 0)).Rect(11, 15, 2, 1, new Color32(0, 0, 0, 0));
                    if (set == 0) { Line(c, 8, 17, 14, 8, 2, o); Line(c, 15, 17, 12, 13, 2, o); c.Rect(6, 6, 12, 3, u).Rect(11, 5, 2, 4, o); }
                    else if (set == 1) { foreach (int y in new[] { 4, 7, 10, 13 }) c.Rect(6, y, 12, 1, d).Rect(7, y + 1, 10, 1, l); c.Rect(11, 3, 2, 12, o).Rect(1, 16, 6, 3, u).Rect(17, 16, 6, 3, u); }
                    else { c.Rect(11, 3, 2, 12, o).Ellipse(12f, 11f, 2.8f, 2.8f, o).Ellipse(12f, 11f, 1.4f, 1.4f, H("ffffff")).Rect(7, 5, 3, 1, u).Rect(14, 5, 3, 1, u).Rect(2, 13, 4, 1, u).Rect(18, 13, 4, 1, u); }
                    break;
                case 2:
                    foreach (int x in new[] { 1, 13 })
                    {
                        c.Rect(x + 1, 3, 8, 12, d).Rect(x + 1, 4, 7, 11, m).Rect(x + 2, 12, 5, 2, l).Rect(x + (x == 1 ? 8 : -1), 8, 3, 5, d).Rect(x + 1, 3, 8, 3, set == 1 ? u : o);
                        c.Rect(x + 3, 13, 1, 3, d).Rect(x + 5, 13, 1, 3, d).Rect(x + 1, 15, 2, 2, m).Rect(x + 4, 15, 1, 2, m).Rect(x + 6, 15, 2, 2, m);
                        if (set == 1) c.Rect(x + 2, 7, 5, 4, o).Rect(x + 3, 8, 3, 2, l);
                        if (set == 2) c.Rect(x + 2, 8, 5, 1, o).Rect(x + 4, 7, 1, 4, o).Rect(x + 1, 5, 8, 1, u);
                    }
                    break;
                case 3:
                    foreach (int x in new[] { 1, 13 })
                    {
                        if (set == 0)
                        {
                            c.Ellipse(x + 4.5f, 10f, 4.4f, 8f, u).Ellipse(x + 4.5f, 10.6f, 3.6f, 7f, H("e6cf9a"));
                            Line(c, x + 4, 13, x + 1, 9, 2, m); Line(c, x + 4, 13, x + 7, 9, 2, m); c.Rect(x + 4, 13, 2, 2, l);
                        }
                        else
                        {
                            c.Rect(x + 1, 5, 6, 14, d).Rect(x + 1, 6, 5, 13, m).Rect(x + 1, 2, 9, 5, d).Rect(x + 1, 3, 8, 4, m).Rect(x + 1, 1, 9, 2, set == 1 ? H("5a3a28") : o).Rect(x + 1, 17, 6, 3, set == 1 ? u : u).Rect(x + 2, 12, 2, 4, l);
                            c.Rect(x + 1, 8, 6, 1, o);
                        }
                    }
                    break;
                default:
                    for (int y = 2; y < 21; y++) { int half = 4 + (20 - y) * 6 / 18; c.Rect(12 - half, y, half * 2, 1, m).Rect(12 + half - 3, y, 3, 1, d).Rect(12 - half, y, 2, 1, l); }
                    c.Rect(11, 4, 1, 12, d).Rect(6, 3, 1, 8, d).Rect(16, 3, 1, 9, d);
                    if (set == 1) c.Ellipse(12f, 20f, 7f, 3f, u).Ellipse(12f, 20.5f, 4f, 1.4f, H("d4dae6")).Rect(11, 17, 2, 2, o);
                    else if (set == 0) { c.Rect(7, 19, 10, 2, o).Ellipse(12f, 19f, 1.8f, 1.8f, u); Line(c, 5, 5, 9, 8, 1, o); Line(c, 13, 6, 18, 5, 1, o); }
                    else { c.Rect(7, 19, 10, 2, d).Rect(3, 2, 18, 1, o).Rect(5, 7, 14, 1, u).Rect(6, 12, 12, 1, o).Ellipse(12f, 19f, 1.5f, 1.5f, u); }
                    break;
            }
            return Icon24($"armure_{set}_{slot}", c.Outline(Ink));
        });

        /// <summary>Ce qu'on voit sur le personnage : part 0 tête, 1 corps, 2 cape. dir : 0 bas, 1 haut, 2 gauche, 3 droite.</summary>
        public static Sprite Worn(int set, int part, int dir) => Cached($"porte_{set}_{part}_{dir}", () =>
        {
            var k = Sets[Mathf.Min(set, 2)];
            Color32 d = H(k[0]), m = H(k[1]), l = H(k[2]), o = H(k[3]), u = H(k[4]);
            var c = new PixelCanvas(20, 20); // 2 pixels de marge autour du personnage (16x16)
            const int g = 2;
            bool side = dir >= 2;
            // y compté depuis le haut du personnage, comme sur sa planche
            void R(int x, int top, int w, int h, Color32 col) => c.Rect(g + x, g + 16 - top - h, w, h, col);
            if (set >= Tiers.FirstSet) TierArt.Worn(R, set - Tiers.FirstSet, part, dir);
            else if (part == 0)
            {
                if (set == 0)
                {
                    R(1, 4, 14, 2, m); R(2, 4, 12, 1, l);
                    if (dir == 0) { R(6, 3, 4, 3, o); R(7, 4, 2, 1, u); }
                    else if (dir == 1) { R(6, 4, 3, 3, d); R(5, 7, 2, 4, m); R(9, 7, 2, 5, d); }
                    else { R(3, 3, 2, 3, o); R(13, 5, 3, 2, d); R(15, 6, 2, 3, m); }
                }
                else if (set == 1)
                {
                    R(4, 0, 8, 1, m); R(2, 1, 12, 3, m); R(1, 3, 14, 2, d); R(4, 0, 4, 2, l); R(1, 5, 14, 1, o); R(0, 5, 2, 4, m); R(14, 5, 2, 4, m);
                    if (dir == 0) { R(7, 2, 2, 3, u); R(4, 0, 2, 2, o); R(10, 0, 2, 2, o); R(1, 0, 2, 3, o); R(13, 0, 2, 3, o); }
                    else if (dir == 1) { R(2, 5, 12, 4, m); R(2, 7, 12, 1, d); R(7, 0, 2, 5, o); }
                    else { R(2, 2, 2, 3, u); R(1, 0, 2, 3, o); R(9, 5, 5, 4, m); R(9, 7, 5, 1, d); }
                }
                else
                {
                    R(1, 5, 14, 3, d);
                    if (dir == 0) { R(2, 5, 12, 3, H("0e2a34")); R(3, 6, 10, 2, o); R(4, 6, 4, 1, H("ffffff")); }
                    else if (dir == 1) { R(2, 6, 12, 1, u); }
                    else { R(1, 5, 7, 3, H("0e2a34")); R(1, 6, 6, 2, o); R(2, 6, 2, 1, H("ffffff")); }
                    R(side ? 10 : 14, 3, 2, 5, u); if (!side) R(0, 3, 2, 5, u);
                    R(side ? 11 : 15, 0, 1, 3, l);
                }
            }
            else if (part == 1)
            {
                int x = side ? 4 : 3, w = side ? 8 : 10;
                R(x, 11, w, 4, m); R(x, 14, w, 1, d); R(x + 1, 11, 2, 2, l);
                if (set == 0) { R(x, 13, w, 1, u); if (dir == 0) { R(6, 11, 1, 1, o); R(9, 11, 1, 1, o); R(7, 12, 2, 1, o); } }
                else if (set == 1) { R(x, 12, w, 1, d); R(7, 11, 2, 3, o); R(x - 1, 11, 2, 2, u); if (!side) R(x + w - 1, 11, 2, 2, u); }
                else { R(7, 11, 2, 3, o); R(x, 13, w, 1, u); R(7, 12, 2, 1, H("ffffff")); }
            }
            else
            {
                Color32 hem = set == 1 ? u : o;
                if (dir == 1) { R(2, 10, 12, 5, m); R(1, 12, 14, 3, m); R(1, 15, 14, 1, hem); R(4, 11, 1, 4, d); R(8, 11, 1, 4, d); R(11, 11, 1, 4, d); R(3, 10, 10, 1, set == 1 ? u : l); }
                else if (dir == 0) { R(0, 11, 2, 4, m); R(14, 11, 2, 4, d); R(0, 15, 2, 1, hem); R(14, 15, 2, 1, hem); R(3, 10, 10, 1, set == 1 ? u : o); }
                else { R(11, 10, 4, 5, m); R(13, 12, 4, 3, m); R(12, 15, 5, 1, hem); R(12, 11, 1, 4, d); R(10, 10, 3, 1, set == 1 ? u : o); }
            }
            c.Outline(Ink);
            if (dir == 3)
            {
                var f = new PixelCanvas(20, 20);
                for (int y = 0; y < 20; y++) for (int x = 0; x < 20; x++) { var p = c.Get(19 - x, y); if (p.a != 0) f.Set(x, y, p); }
                c = f;
            }
            return c.ToSprite($"porte_{set}_{part}_{dir}", new Vector2(0.5f, 2f / 20f));
        });

        /// <summary>Habille une image de 16x16 posée en (cx, cy) dans une planche. armor = famille portée (tête, corps, cape), -1 = rien.</summary>
        public static void Paint(Color32[] px, int width, int cx, int cy, int dir, int shift, int[] armor)
        {
            var cell = new Color32[256];
            void Layer(int part)
            {
                int set = armor[part];
                if (set < 0) return;
                var src = Worn(set, part, dir).texture.GetPixels32();
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        int sy = y + 2 - shift;
                        if (sy < 0 || sy >= 20) continue;
                        var p = src[sy * 20 + x + 2];
                        if (p.a != 0) cell[y * 16 + x] = p;
                    }
            }
            if (dir != 1) Layer(2); // la cape passe derrière, sauf de dos
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    var p = px[(cy + y) * width + cx + x];
                    if (p.a != 0) cell[y * 16 + x] = p;
                }
            Layer(1);
            if (dir == 1) Layer(2);
            Layer(0);
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++) px[(cy + y) * width + cx + x] = cell[y * 16 + x];
        }

        static readonly Dictionary<string, Texture2D> dressed = new Dictionary<string, Texture2D>();

        /// <summary>Une copie de la planche d'un personnage (4 directions, 5 lignes), en armure.</summary>
        public static Texture2D Dress(Texture2D tex, int[] armor)
        {
            if (tex == null || armor == null || !tex.isReadable || tex.width != 64 || tex.height < 80) return tex;
            string key = $"{tex.name}_{armor[0]}_{armor[1]}_{armor[2]}";
            if (dressed.TryGetValue(key, out var t) && t != null) return t;
            var px = tex.GetPixels32();
            for (int r = 0; r < 5; r++)
                for (int d = 0; d < 4; d++)
                {
                    // Le personnage monte ou descend d'un pixel en marchant : l'armure le suit
                    int shift = r == 1 || r == 3 ? (d == 1 ? 1 : -1) : r == 4 ? (d == 0 ? -2 : d == 1 ? 0 : -1) : 0;
                    Paint(px, 64, d * 16, tex.height - (r + 1) * 16, d, shift, armor);
                }
            t = new Texture2D(64, tex.height, TextureFormat.RGBA32, false) { name = key, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px);
            t.Apply();
            return dressed[key] = t;
        }
    }
}
