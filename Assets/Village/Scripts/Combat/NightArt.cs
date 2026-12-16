using System;
using System.Collections.Generic;
using UnityEngine;

namespace Village.Combat
{
    /// <summary>
    /// Les dessins des créatures de la nuit, des cinq épées et des visiteurs du jour (faits par le jeu).
    /// Les créatures regardent vers la gauche ; 4 images chacune.
    /// </summary>
    public static class NightArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Vector2 Foot = new Vector2(0.5f, 0.03f), Center = new Vector2(0.5f, 0.5f);
        static readonly Color32 Ink = H("1b1626"), White = H("ffffff"), None = new Color32(0, 0, 0, 0);
        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        static Sprite Cached(string key, Vector2 pivot, Func<PixelCanvas> draw)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = draw().ToSprite(key, pivot);
        }

        static Sprite[] Four(string key, Func<int, PixelCanvas> draw)
        {
            var list = new Sprite[4];
            for (int i = 0; i < 4; i++) { int f = i; list[i] = Cached(key + " " + f, Foot, () => draw(f)); }
            return list;
        }

        public static Sprite[] Frames(YokaiKind k)
        {
            switch (k)
            {
                case YokaiKind.Parapluie: return Four("Kasabo", Umbrella);
                case YokaiKind.Kappa: return Four("Kappa", Kappa);
                case YokaiKind.Tengu: return Four("Tengu", Tengu);
                case YokaiKind.Lanterne: return Four("Chochin", Lantern);
                default: return Four("Oni de pierre", Oni);
            }
        }

        // ------------------------------------------------------------------ Créatures

        /// <summary>Kasabō : un vieux parapluie à un œil, qui saute sur sa seule jambe.</summary>
        public static PixelCanvas Umbrella(int f)
        {
            var c = new PixelCanvas(28, 36);
            int up = f == 1 ? 2 : f == 2 ? 3 : 0, wide = f == 0 ? 1 : 0;
            Color32 red = H("a8324a"), dark = H("76203a"), light = H("d4566a"), paper = H("f2e2c0"), shade = H("cdb48c");
            c.Rect(13, 2 + up, 3, 7, H("e8b48a")).Rect(15, 2 + up, 1, 7, H("c0845e"));
            c.Rect(9, 1 + up, 10, 2, H("8a5a30")).Rect(10, up, 2, 1, H("5e3b1c")).Rect(16, up, 2, 1, H("5e3b1c")).Rect(12, 3 + up, 5, 1, H("c0392b"));
            for (int y = 0; y < 22; y++)
            {
                float k = y / 21f, half = Mathf.Lerp(11f + wide, 1.2f, Mathf.Pow(k, 0.85f));
                for (int x = 0; x < 28; x++)
                {
                    float d = (x + 0.5f - 14f) / half;
                    if (Mathf.Abs(d) > 1f) continue;
                    if (y == 0 && Mathf.Abs(Mathf.Sin(d * 9.4f)) < 0.45f) continue; // le bord en festons
                    bool band = y >= 3 && y <= 5;
                    int rib = Mathf.FloorToInt((d + 1f) * 3f);
                    Color32 col = band ? (d > 0.45f ? shade : paper) : d > 0.5f ? dark : d < -0.45f ? light : red;
                    if (!band && Mathf.Abs((d + 1f) * 3f - rib) < 0.1f) col = dark;
                    c.Set(x, 8 + up + y, col);
                }
            }
            c.Rect(13, 29 + up, 2, 3, H("5e3b1c")).Rect(13, 28 + up, 2, 1, H("ffd24a"));
            c.Ellipse(12f, 18f + up, 4.6f, 4.4f, dark).Ellipse(12f, 18f + up, 3.8f, 3.6f, White).Ellipse(11f, 18f + up, 2f, 2.4f, H("2b1d2a")).Rect(10, 19 + up, 1, 1, White).Rect(12, 16 + up, 1, 1, H("ffd24a"));
            c.Rect(8, 11 + up, 8, 2, H("2b1020")).Rect(8, 12 + up, 1, 1, White).Rect(15, 12 + up, 1, 1, White);
            int swing = f == 3 ? -1 : f == 1 ? 1 : 0;
            c.Rect(10, 8 + up, 3, 4, H("f0788a")).Rect(10 + swing, 5 + up, 3, 3, H("f0788a")).Rect(11 + swing, 6 + up, 1, 5, H("c84a64"));
            return c.Outline(Ink);
        }

        /// <summary>Le kappa : une tortue-grenouille avec de l'eau dans le creux du crâne.</summary>
        public static PixelCanvas Kappa(int f)
        {
            var c = new PixelCanvas(30, 30);
            int a = f == 1 ? 1 : f == 3 ? -1 : 0, bob = f % 2;
            Color32 skin = H("4f9e58"), dark = H("2f6e44"), light = H("86cf74"), shell = H("7a5a34"), shellD = H("523a24"), belly = H("f0e0a0");
            c.Ellipse(19f, 10f + bob, 8f, 8f, shellD).Ellipse(19f, 10.5f + bob, 7f, 7f, shell).Rect(20, 5 + bob, 1, 11, shellD).Rect(17, 9 + bob, 9, 1, shellD).Rect(23, 12 + bob, 2, 2, H("a07c4c"));
            c.Rect(9 + a, 1, 4, 4, dark).Rect(16 - a, 1, 4, 4, dark).Rect(7 + a, 0 + 1, 3, 2, H("e8b43a")).Rect(14 - a, 1, 3, 2, H("e8b43a"));
            c.Ellipse(14f, 9f + bob, 6.5f, 6f, skin).Ellipse(12.5f, 8.5f + bob, 4f, 4.8f, belly).Rect(9, 8 + bob, 7, 1, H("d0b870"));
            c.Rect(6 - a, 7 + bob, 3, 5, skin).Rect(5 - a, 6 + bob, 3, 2, dark).Rect(18, 7 + bob, 3, 4, dark);
            c.Ellipse(13f, 18.5f + bob, 8.5f, 6.8f, dark).Ellipse(12.4f, 19f + bob, 7.8f, 6f, skin).Ellipse(10f, 21f + bob, 3.5f, 2.6f, light);
            c.Rect(5, 23 + bob, 16, 2, H("3a2a30")).Rect(3, 21 + bob, 2, 3, H("3a2a30")).Rect(21, 20 + bob, 2, 4, H("3a2a30"));
            c.Ellipse(13f, 25f + bob, 6.5f, 2.3f, H("f2ecd8")).Ellipse(13f, 25.2f + bob, 5f, 1.5f, H("58b8e8")).Rect(10, 25 + bob, 3, 1, White);
            foreach (int x in new[] { 7, 13 }) c.Ellipse(x + 1.5f, 19f + bob, 2.4f, 2.6f, White).Rect(x, 18 + bob, 2, 3, H("2b1d2a")).Rect(x, 20 + bob, 1, 1, White);
            c.Rect(7, 14 + bob, 9, 3, H("f0b83c")).Rect(6, 15 + bob, 1, 1, H("f0b83c")).Rect(7, 14 + bob, 9, 1, H("b87a20")).Rect(10, 16 + bob, 1, 1, H("8a5a18"));
            return c.Outline(Ink);
        }

        /// <summary>Le tengu : un corbeau masqué de rouge, au très long nez.</summary>
        public static PixelCanvas Tengu(int f)
        {
            var c = new PixelCanvas(42, 34);
            int lift = f == 0 ? 8 : f == 2 ? -6 : 1;
            Color32 night = H("2c3560"), dark = H("1d2342"), light = H("4c5c98"), red = H("d03a3a"), redD = H("94222e");
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 14; i++)
                {
                    int x = 21 + side * (5 + i);
                    float k = i / 13f;
                    int top = Mathf.RoundToInt(18 + lift * k), len = Mathf.RoundToInt(Mathf.Lerp(8f, 4f, k)) + (i % 4 == 3 ? 3 : i % 4 == 2 ? 2 : 0);
                    c.Rect(x, top - len, 1, len, i % 4 == 0 ? dark : night).Rect(x, top - 2, 1, 2, light);
                }
            c.Ellipse(21f, 13f, 6f, 7.5f, dark).Ellipse(20.3f, 13.5f, 5f, 6.5f, night);
            c.Ellipse(19f, 11f, 3f, 4.5f, H("e8e0d0")).Rect(17, 12, 5, 1, H("b8ac98")).Rect(17, 9, 5, 1, H("b8ac98"));
            c.Rect(17, 2, 2, 5, H("e8a83a")).Rect(23, 2, 2, 5, H("e8a83a")).Rect(15, 2, 4, 1, H("e8a83a")).Rect(21, 2, 4, 1, H("e8a83a"));
            c.Ellipse(21f, 22f, 6.4f, 6f, dark).Ellipse(19.6f, 21.6f, 5.4f, 5.2f, red).Ellipse(21f, 19.2f, 3.5f, 2.4f, redD);
            c.Rect(5, 21, 12, 3, red).Rect(5, 21, 12, 1, redD).Rect(4, 22, 1, 2, red).Rect(7, 23, 8, 1, H("f07a6a"));
            c.Rect(16, 24, 3, 2, H("ffe070")).Rect(16, 24, 1, 2, Ink).Rect(21, 24, 3, 2, H("ffe070")).Rect(21, 24, 1, 2, Ink);
            c.Rect(15, 26, 4, 1, White).Rect(21, 26, 4, 1, White).Rect(16, 18, 7, 1, White);
            c.Rect(18, 28, 6, 3, H("2a2030")).Rect(19, 31, 4, 1, H("2a2030")).Rect(18, 28, 6, 1, H("ffd24a"));
            return c.Outline(Ink);
        }

        /// <summary>Le chōchin : une lanterne de papier déchirée, la langue pendante.</summary>
        public static PixelCanvas Lantern(int f)
        {
            var c = new PixelCanvas(26, 36);
            int bob = f == 1 ? 1 : f == 2 ? 2 : f == 3 ? 1 : 0, sway = f == 1 ? 1 : f == 3 ? -1 : 0;
            Color32 paper = H("f39a3c"), light = H("ffd070"), dark = H("c0602a"), wood = H("4a2f2a");
            c.Ellipse(13f + sway, 33f, 2f, 2.6f, H("8f63f0")).Ellipse(13f + sway * 0.5f, 31f, 3f, 2.2f, H("8f63f0")).Ellipse(13f, 31f, 1.5f, 1.8f, H("e0d0ff"));
            c.Ellipse(13f, 17f + bob * 0.5f, 10.5f, 11f, dark).Ellipse(12f, 17.5f + bob * 0.5f, 9.4f, 10.2f, paper).Ellipse(10.5f, 19f + bob * 0.5f, 6f, 7f, light);
            for (int y = 8; y <= 26; y += 4)
                for (int x = 1; x < 25; x++) if (!c.IsEmpty(x, y)) c.Set(x, y, dark);
            c.Rect(8, 27, 10, 3, wood).Rect(8, 29, 10, 1, H("7a5244")).Rect(8, 4, 10, 3, wood).Rect(8, 6, 10, 1, H("7a5244"));
            c.Ellipse(10.5f, 21f, 4.2f, 4f, White).Ellipse(9.5f, 21f, 2.2f, 2.6f, H("8a2030")).Ellipse(9.2f, 21f, 1.1f, 1.8f, Ink).Rect(10, 22, 1, 1, White);
            c.Rect(5, 25, 4, 1, wood).Rect(9, 26, 4, 1, wood);
            c.Rect(4, 11, 15, 5, H("3a1020"));
            for (int i = 0; i < 5; i++) c.Rect(5 + i * 3, 14, 2, 2, White).Rect(6 + i * 3, 13, 1, 1, White);
            c.Rect(8, 7, 5, 7, H("e8506a")).Rect(8 + sway, 3, 5, 4, H("e8506a")).Rect(9 + sway * 2, 1, 4, 2, H("e8506a")).Rect(10 + sway, 3, 1, 9, H("a82c4a"));
            c.Set(20, 20, H("3a1020")); c.Set(21, 19, H("3a1020")); c.Set(20, 18, H("3a1020"));
            return c.Outline(Ink);
        }

        /// <summary>L'oni de pierre : un rocher moussu réveillé de mauvaise humeur.</summary>
        public static PixelCanvas Oni(int f)
        {
            var c = new PixelCanvas(44, 42);
            int a = f == 1 ? 2 : f == 3 ? -2 : 0, bob = f % 2;
            Color32 stone = H("6c7488"), dark = H("474c62"), light = H("98a2b4"), glow = H("ff8a3a"), hot = H("ffd870"), moss = H("5f9a4a");
            c.Rect(12, 1 + (a > 0 ? 1 : 0), 8, 8, dark).Rect(25, 1 + (a < 0 ? 1 : 0), 8, 8, dark).Rect(11, 1 + (a > 0 ? 1 : 0), 8, 3, stone).Rect(24, 1 + (a < 0 ? 1 : 0), 8, 3, stone);
            c.Ellipse(22f, 17f + bob, 14f, 11f, dark).Ellipse(21f, 18f + bob, 12.8f, 10f, stone).Ellipse(17f, 21f + bob, 7f, 5f, light);
            c.Ellipse(6.5f, 12f + a + bob, 5.5f, 6f, dark).Ellipse(6f, 12.6f + a + bob, 4.6f, 5f, stone).Ellipse(5f, 14f + a + bob, 2.4f, 2f, light).Rect(6, 17 + a + bob, 6, 6, stone);
            c.Ellipse(37.5f, 12f - a + bob, 5.5f, 6f, dark).Ellipse(37f, 12.6f - a + bob, 4.4f, 5f, stone).Rect(32, 17 - a + bob, 6, 6, dark);
            c.Rect(18, 9 + bob, 2, 5, glow).Rect(20, 12 + bob, 3, 2, glow).Rect(22, 13 + bob, 2, 5, glow).Rect(24, 10 + bob, 4, 1, glow).Rect(20, 13 + bob, 2, 1, hot);
            c.Ellipse(21f, 29f + bob, 10f, 7.5f, dark).Ellipse(20f, 29.6f + bob, 9f, 6.6f, stone).Ellipse(17f, 32f + bob, 4.5f, 2.6f, light);
            for (int side = 0; side < 2; side++)
            {
                int x = side == 0 ? 12 : 27;
                c.Rect(x, 34 + bob, 4, 2, H("e8d8b0")).Rect(side == 0 ? x : x + 1, 36 + bob, 3, 2, H("e8d8b0")).Rect(side == 0 ? x : x + 2, 38 + bob, 2, 2, H("fff4d8"));
            }
            c.Rect(12, 28 + bob, 6, 4, H("2a2438")).Rect(22, 28 + bob, 6, 4, H("2a2438")).Rect(13, 29 + bob, 3, 2, hot).Rect(23, 29 + bob, 3, 2, hot).Rect(13, 29 + bob, 1, 2, glow).Rect(23, 29 + bob, 1, 2, glow);
            c.Rect(11, 32 + bob, 4, 1, dark).Rect(14, 31 + bob, 4, 1, dark).Rect(25, 32 + bob, 4, 1, dark).Rect(22, 31 + bob, 4, 1, dark);
            c.Rect(14, 24 + bob, 12, 2, H("2a2438")).Rect(14, 25 + bob, 2, 3, White).Rect(24, 25 + bob, 2, 3, White);
            c.Rect(28, 24 + bob, 5, 3, moss).Rect(30, 27 + bob, 2, 1, moss).Rect(9, 24 + bob, 3, 2, moss).Rect(33, 21 - a + bob, 4, 2, moss).Rect(29, 25 + bob, 2, 1, H("8cc868"));
            return c.Outline(Ink);
        }

        // ------------------------------------------------------------------ Les épées

        /// <summary>Le profil de la lame : k = 0 à la garde, 1 à la pointe. Renvoie le décalage et la demi-largeur.</summary>
        static void Profile(int blade, float k, out float bend, out float half)
        {
            bend = 0f; half = 1.5f;
            switch (blade)
            {
                case 0: half = 1.7f + 0.6f * Mathf.Sin(k * 15f); bend = 0.5f * Mathf.Sin(k * 15f + 1f); break;      // braise : lame ondulée
                case 1: half = 2.1f - 0.4f * k; bend = 2.6f * k * k; break;                                         // marées : courbe
                case 2: half = 1.4f; bend = 2f * (4f * Mathf.Abs(Mathf.Repeat(k * 2f + 0.25f, 1f) - 0.5f) - 1f); break; // foudre : zigzag
                case 3: half = 0.8f + 1.9f * Mathf.Sin(k * Mathf.PI); bend = 3.2f * Mathf.Sin(k * Mathf.PI * 0.95f) - 1.2f; break; // lune : croissant
                case 4: half = 3f + 0.5f * (Mathf.Repeat(k * 4f, 1f) < 0.4f ? 1f : 0f); break;                     // oni : large et dentée
            }
            if (k > 0.86f) half *= Mathf.Max(0.25f, (1f - k) / 0.14f);
        }

        static readonly string[][] BladeColors =
        {
            new[] { "ff7a2e", "ffd870", "a8301e", "c0392b" }, new[] { "3a9ad0", "b8f0ff", "1f5a94", "2a7a8a" }, new[] { "ffd83a", "fffbd0", "c08a1a", "5a4a9a" },
            new[] { "b8a8f0", "ffffff", "7a62c0", "3a3468" }, new[] { "7a8090", "c8d0dc", "4a3444", "7a2430" },
        };
        static readonly float[] BladeLength = { 15f, 15f, 15f, 15f, 18f };

        static PixelCanvas DrawBlade(int blade, int size, Vector2 hilt, Vector2 dir)
        {
            var c = new PixelCanvas(size, size);
            var col = BladeColors[blade];
            Color32 main = H(col[0]), edge = H(col[1]), dark = H(col[2]), grip = H(col[3]);
            Vector2 n = new Vector2(-dir.y, dir.x);
            float len = BladeLength[blade];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - hilt;
                    float along = Vector2.Dot(p, dir), across = Vector2.Dot(p, n);
                    if (along >= 0f && along <= len)
                    {
                        Profile(blade, along / len, out float bend, out float half);
                        float d = across - bend;
                        if (Mathf.Abs(d) <= half) c.Set(x, y, d > half * 0.35f ? edge : d < -half * 0.45f ? dark : main);
                    }
                    else if (along < 0f && along >= -1.6f && Mathf.Abs(across) <= (blade == 4 ? 4f : 3.2f)) c.Set(x, y, H("ffd24a"));
                    else if (along < -1.6f && along >= -6f && Mathf.Abs(across) <= 1.1f) c.Set(x, y, Mathf.Repeat(along, 2f) < 1f ? grip : H("f2e2c0"));
                }
            return c.Outline(Ink);
        }

        public const int BladeCount = 5;

        /// <summary>L'épée dans la main : la lame vers le bas (comme l'image du sabre).</summary>
        public static Sprite BladeHeld(int blade) => Cached("Épée en main " + blade, new Vector2(0.5f, 0.85f), () => DrawBlade(blade, 28, new Vector2(14f, 20f), Vector2.down));

        public static Sprite BladeIcon(int blade) => Cached("Épée " + blade, Center, () => DrawBlade(blade, 24, new Vector2(blade == 4 ? 6.5f : 7.5f, blade == 4 ? 6.5f : 7.5f), new Vector2(0.7071f, 0.7071f)));

        // ------------------------------------------------------------------ Les visiteurs du jour

        /// <summary>Le tanuki farceur (2 images), une feuille sur la tête.</summary>
        public static Sprite Tanuki(int f) => Cached("Tanuki " + (f & 1), Foot, () => DrawTanuki(f & 1));

        public static PixelCanvas DrawTanuki(int f)
        {
            var c = new PixelCanvas(28, 26);
            Color32 fur = H("a5764a"), dark = H("5a3c2c"), light = H("d8b07a");
            c.Ellipse(22f, 7f + f, 5f, 4.2f, fur).Rect(22, 3 + f, 2, 8, dark).Rect(25, 4 + f, 2, 6, dark);
            c.Rect(9 + f, 1, 4, 3, dark).Rect(16 - f, 1, 4, 3, dark);
            c.Ellipse(14.5f, 7.5f, 6.5f, 5.5f, fur).Ellipse(13f, 7f, 4f, 4.2f, light).Rect(7, 6 + f, 3, 3, dark);
            c.Ellipse(7.5f, 20f, 2.4f, 2.6f, dark).Ellipse(17.5f, 20f, 2.4f, 2.6f, dark);
            c.Ellipse(12.5f, 15.5f, 7.5f, 5.8f, fur).Ellipse(12f, 13.5f, 4f, 2.8f, light);
            c.Ellipse(8.5f, 16f, 2.6f, 2.2f, dark).Ellipse(16f, 16f, 2.6f, 2.2f, dark).Rect(8, 16, 2, 2, White).Rect(8, 16, 1, 1, Ink).Rect(15, 16, 2, 2, White).Rect(15, 16, 1, 1, Ink);
            c.Rect(11, 14, 2, 1, Ink).Rect(10, 12, 4, 1, dark);
            c.Ellipse(12f, 22.5f, 4f, 1.6f, H("6abf4a")).Rect(9, 22, 6, 1, H("3f8a34")).Rect(12, 23, 1, 1, H("3f8a34"));
            return c.Outline(Ink);
        }

        /// <summary>Le bébé lapin de lune, blessé (un bandage) ou guéri.</summary>
        public static Sprite Rabbit(bool healed) => Cached("Lapin " + healed, Foot, () => DrawRabbit(healed));

        public static PixelCanvas DrawRabbit(bool healed)
        {
            var c = new PixelCanvas(22, 22);
            Color32 fur = H("eee8f6"), shade = H("bdb2d4"), pink = H("f4a8bc");
            int drop = healed ? 0 : 3;
            c.Ellipse(13f, 5.5f, 6.5f, 4.8f, shade).Ellipse(12.4f, 6.2f, 5.8f, 4.2f, fur).Ellipse(19f, 6f, 2.2f, 2.2f, White);
            c.Rect(7, 1, 4, 2, shade).Rect(14, 1, 4, 2, shade);
            c.Rect(5, 13 - drop, 2, 8, fur).Rect(9, 13 - drop / 2, 2, 8, fur).Rect(6, 14 - drop, 1, 5, pink).Rect(10, 14 - drop / 2, 1, 5, pink);
            c.Ellipse(7.5f, 10.5f, 5f, 4.4f, fur).Ellipse(9f, 8f, 3.5f, 1.6f, shade);
            c.Rect(2, 9, 1, 1, pink).Rect(5, 8, 2, 1, pink);
            if (healed) c.Rect(4, 10, 2, 3, Ink).Rect(4, 12, 1, 1, White); else c.Rect(4, 11, 3, 1, Ink);
            c.Ellipse(7.5f, 13.6f, 1.6f, 1f, H("ffe07a"));
            if (!healed) c.Rect(12, 3, 4, 6, H("fff8e0")).Rect(13, 5, 2, 2, H("d84a4a"));
            return c.Outline(Ink);
        }

        /// <summary>La charrette du marchand de passage.</summary>
        public static Sprite Cart() => Cached("Charrette du marchand", new Vector2(0.5f, 0f), DrawCart);

        public static PixelCanvas DrawCart()
        {
            var c = new PixelCanvas(48, 40);
            c.Rect(5, 7, 38, 9, H("a9764a")).Rect(5, 14, 38, 2, H("c79a6a")).Rect(5, 7, 38, 2, H("6a4630")).Rect(17, 9, 1, 5, H("6a4630")).Rect(30, 9, 1, 5, H("6a4630"));
            c.Rect(6, 16, 2, 15, H("6a4630")).Rect(40, 16, 2, 15, H("6a4630")).Rect(8, 16, 32, 13, H("3a2838"));
            for (int i = 0; i < 6; i++) c.Rect(2 + i * 8, 28, 4, 7, H("4a4a9a")); for (int i = 0; i < 5; i++) c.Rect(6 + i * 8, 28, 4, 7, H("f2e2c0"));
            c.Rect(4, 35, 40, 2, H("35357a")).Rect(2, 27, 44, 1, H("2a2a60"));
            c.Ellipse(13f, 18.5f, 3f, 3.5f, H("58b8a8")).Rect(12, 21, 2, 2, H("f2e2c0")).Ellipse(21f, 18f, 3f, 2.6f, H("d84a5a")).Rect(26, 16, 3, 6, H("8f63f0")).Rect(27, 22, 1, 2, H("e0d0ff")).Ellipse(35f, 18f, 3.2f, 2.6f, H("ffd24a"));
            c.Ellipse(24f, 24f, 2.5f, 2.5f, H("ff9a4a")).Rect(24, 26, 1, 2, H("ffd870"));
            foreach (float x in new[] { 12f, 36f }) c.Ellipse(x, 6f, 5.4f, 5.4f, H("4a2f22")).Ellipse(x, 6f, 3.8f, 3.8f, H("8a5a38")).Rect((int)x - 4, 5, 8, 1, H("4a2f22")).Rect((int)x, 2, 1, 8, H("4a2f22"));
            return c.Outline(Ink);
        }
    }
}