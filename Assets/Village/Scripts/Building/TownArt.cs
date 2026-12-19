using System;
using System.Collections.Generic;
using UnityEngine;

namespace Village.Building
{
    /// <summary>
    /// Les dessins de la ville qui grandit (voir Plus/Town) : maison du conseil, grand marché, muraille, tour de guet, château,
    /// le piquet d'une demande d'habitant, et les bornes qui marquent les limites du village.
    /// </summary>
    public static class TownArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        static readonly Color32 Ink = H("241a26");
        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }

        // Les couleurs communes
        static readonly Color32 Plaster = H("f4ead2"), PlasterD = H("c9b893"), Wood = H("7a4c2c"), WoodL = H("a9713f"), WoodD = H("4c2c1e");
        static readonly Color32 StoneD = H("5a5566"), Stone = H("8f8a9a"), StoneL = H("b9b4c2"), Gold = H("ffcf5a"), GoldD = H("c8902e"), Window = H("ffcf6a");

        /// <summary>Un toit japonais aux bords relevés, de « half » de large de chaque côté de cx, à partir de y.</summary>
        static void Roof(PixelCanvas c, int cx, int y, int half, int rows, Color32 d, Color32 m, Color32 l)
        {
            for (int r = 0; r < rows; r++)
            {
                int cut = r * (r + 5) / (rows + 2);
                c.Rect(cx - half + cut, y + r, (half - cut) * 2, 1, r == 0 ? d : r % 3 == 0 ? l : m);
            }
            foreach (int side in new[] { -1, 1 })
            {
                int x = side < 0 ? cx - half - 1 : cx + half - 2;
                c.Rect(x, y, 3, 3, d).Rect(side < 0 ? x - 1 : x + 2, y + 2, 2, 3, d);
            }
            for (int x = cx - half + 4; x < cx + half - 3; x += 5) c.Rect(x, y + 1, 1, Mathf.Min(4, rows - 1), d);
        }

        /// <summary>Un mur blanc à colombages, avec des poteaux tous les « step » pixels.</summary>
        static void Wall(PixelCanvas c, int x, int y, int w, int h, int step)
        {
            c.Rect(x, y, w, h, Plaster).Rect(x, y, w, 1, PlasterD);
            for (int i = x; i <= x + w - 3; i += step) c.Rect(i, y, 3, h, Wood).Rect(i, y, 1, h, WoodL);
            c.Rect(x + w - 3, y, 3, h, Wood);
            c.Rect(x, y + h - 2, w, 2, Wood).Rect(x, y + h - 1, w, 1, WoodL);
        }

        /// <summary>La maison du conseil : grande, avec un perron, une cloche et la bannière du village.</summary>
        public static Sprite CouncilHall() => Cached("conseil", () =>
        {
            var c = new PixelCanvas(64, 66);
            c.Rect(2, 0, 60, 5, StoneD).Rect(2, 4, 60, 1, StoneL).Rect(24, 0, 16, 3, Stone).Rect(24, 2, 16, 1, StoneL); // le socle et les marches
            Wall(c, 6, 5, 52, 20, 10);
            c.Rect(26, 5, 12, 15, H("3a2430")).Rect(31, 5, 2, 15, H("6a4630")).Rect(26, 20, 12, 1, WoodL); // la grande porte
            foreach (int x in new[] { 10, 44 }) c.Rect(x, 11, 10, 7, Window).Rect(x + 4, 11, 2, 7, Wood).Rect(x, 14, 10, 1, Wood);
            Roof(c, 32, 25, 32, 10, H("2c3a5a"), H("45608a"), H("7a9aca"));
            // Le second étage, plus petit
            Wall(c, 18, 35, 28, 10, 9);
            c.Rect(26, 37, 12, 5, Window).Rect(31, 37, 2, 5, Wood);
            Roof(c, 32, 45, 22, 9, H("2c3a5a"), H("45608a"), H("7a9aca"));
            // La cloche et la pointe dorée
            c.Rect(30, 54, 4, 6, GoldD).Rect(31, 55, 2, 4, Gold).Rect(29, 54, 6, 1, GoldD).Rect(31, 60, 2, 5, GoldD);
            // Les bannières de part et d'autre de la porte
            foreach (int x in new[] { 20, 41 }) c.Rect(x, 6, 3, 13, H("b8443c")).Rect(x, 16, 3, 1, H("f4ead2")).Rect(x + 1, 12, 1, 2, H("f4ead2"));
            return c.Outline(Ink).ToSprite("Maison du conseil", Bottom);
        });

        /// <summary>Le grand marché couvert : un toit sur des poteaux, des étals et des lanternes.</summary>
        public static Sprite GrandMarket() => Cached("grand_marche", () =>
        {
            var c = new PixelCanvas(64, 52);
            c.Rect(1, 0, 62, 4, H("b3abb5")).Rect(1, 3, 62, 1, H("d8d0d8"));
            for (int x = 4; x <= 58; x += 18) c.Rect(x, 4, 3, 22, Wood).Rect(x, 4, 1, 22, WoodL);
            // Les étals, avec leurs fruits et légumes
            string[] goods = { "e05a4a", "f0c040", "6ab84a", "e88a3a", "b85ad0", "f4ead2" };
            for (int k = 0; k < 3; k++)
            {
                int x = 8 + k * 18;
                c.Rect(x, 4, 14, 7, WoodL).Rect(x, 10, 14, 1, H("d09a5e")).Rect(x, 4, 14, 1, WoodD);
                for (int i = 0; i < 5; i++) c.Rect(x + 1 + i * 3, 11, 2, 2, H(goods[(k * 2 + i) % goods.Length]));
                c.Rect(x + 1, 18, 12, 3, k % 2 == 0 ? H("e8d8b0") : H("c8402e")); // l'auvent de chaque étal
                for (int i = 0; i < 12; i += 4) c.Rect(x + 1 + i, 18, 2, 3, k % 2 == 0 ? H("c8402e") : H("e8d8b0"));
            }
            c.Rect(0, 26, 64, 3, Wood).Rect(0, 28, 64, 1, WoodL);
            Roof(c, 32, 29, 33, 13, H("7e2a2c"), H("b8443c"), H("e27a5c"));
            c.Rect(20, 34, 24, 7, H("f4ead2")).Rect(20, 34, 24, 1, WoodD).Rect(20, 40, 24, 1, WoodD); // l'enseigne
            for (int i = 0; i < 4; i++) c.Rect(23 + i * 5, 36, 3, 3, Ink);
            foreach (int x in new[] { 6, 57 }) c.Rect(x, 21, 3, 4, H("ff8a5a")).Rect(x + 1, 22, 1, 2, Window);
            return c.Outline(Ink).ToSprite("Grand marché", Bottom);
        });

        /// <summary>La tour de guet : pierre en bas, bois en haut, une lanterne et un drapeau.</summary>
        public static Sprite Watchtower() => Cached("tour_guet", () =>
        {
            var c = new PixelCanvas(34, 80);
            for (int y = 0; y < 34; y++)
            {
                int half = 15 - y / 6;
                c.Rect(17 - half, y, half * 2, 1, y % 6 == 0 ? StoneD : Stone);
                c.Rect(17 + half - 4, y, 4, 1, StoneD);
                if (y % 6 == 0) for (int x = 17 - half + (y / 6 % 2) * 4; x < 17 + half; x += 8) c.Set(x, y + 1, StoneD);
            }
            c.Rect(13, 0, 8, 10, H("3a2430")).Rect(13, 10, 8, 1, StoneL);
            c.Rect(5, 34, 24, 3, WoodD).Rect(4, 37, 26, 18, Wood);
            for (int x = 5; x < 29; x += 4) c.Rect(x, 37, 2, 18, WoodL);
            c.Rect(9, 42, 16, 8, H("2a1a20")).Rect(15, 43, 4, 6, Window); // l'ouverture du guetteur
            c.Rect(2, 55, 30, 2, WoodD);
            Roof(c, 17, 57, 16, 9, H("2c4866"), H("45709a"), H("7aa6ca"));
            c.Rect(16, 66, 2, 13, WoodD).Rect(18, 72, 9, 6, H("c8402e")).Rect(18, 72, 9, 1, H("8a2a2a")); // le drapeau
            return c.Outline(Ink).ToSprite("Tour de guet", Bottom);
        });

        /// <summary>Le château de la capitale : un soubassement de pierre, trois toits, des ornements dorés.</summary>
        public static Sprite Castle() => Cached("chateau", () =>
        {
            var c = new PixelCanvas(98, 128);
            // Le grand soubassement de pierre, en pente
            for (int y = 0; y < 30; y++)
            {
                int inset = y / 4;
                c.Rect(2 + inset, y, 94 - inset * 2, 1, y % 5 == 0 ? StoneD : Stone);
                if (y % 5 == 0) for (int x = 4 + inset + (y / 5 % 2) * 5; x < 92 - inset; x += 10) c.Rect(x, y + 1, 1, 4, StoneD);
            }
            c.Rect(40, 0, 18, 18, H("3a2430")).Rect(48, 0, 2, 18, H("6a4630")).Rect(38, 18, 22, 2, StoneL); // la porte
            for (int x = 42; x < 56; x += 4) c.Rect(x, 8, 1, 1, Gold);
            Color32 rd = H("e8e4ec"), rm = H("4a5468"), rl = H("8a96b0"); // des toits gris-bleu, des murs blancs
            // Premier étage
            Wall(c, 14, 30, 70, 18, 10);
            for (int x = 20; x < 80; x += 12) c.Rect(x, 36, 6, 6, Window).Rect(x + 2, 36, 2, 6, Wood);
            Roof(c, 49, 48, 44, 11, H("2a3040"), rm, rl);
            // Deuxième étage
            Wall(c, 24, 59, 50, 15, 10);
            for (int x = 30; x < 70; x += 10) c.Rect(x, 63, 5, 6, Window).Rect(x + 2, 63, 1, 6, Wood);
            Roof(c, 49, 74, 33, 10, H("2a3040"), rm, rl);
            c.Rect(41, 84, 16, 6, H("2a3040")).Rect(43, 86, 12, 3, rl); // petit pignon
            // Le donjon
            Wall(c, 34, 90, 30, 13, 9);
            c.Rect(44, 93, 10, 6, Window).Rect(48, 93, 2, 6, Wood);
            Roof(c, 49, 103, 23, 10, H("2a3040"), rm, rl);
            c.Rect(42, 113, 14, 4, H("2a3040")).Rect(44, 114, 10, 2, rl);
            // Les poissons dorés au bout du toit, et la pointe
            foreach (int x in new[] { 25, 71 }) c.Rect(x, 104, 3, 5, GoldD).Rect(x, 107, 4, 3, Gold).Rect(x + 1, 104, 1, 3, Gold);
            c.Rect(47, 117, 4, 4, GoldD).Rect(48, 118, 2, 9, Gold);
            c.Rect(14, 48, 70, 1, rd);
            return c.Outline(Ink).ToSprite("Château", Bottom);
        });

        /// <summary>Le piquet planté par un habitant : « ici, j'aimerais… ».</summary>
        public static Sprite OrderStake() => Cached("piquet", () =>
        {
            var c = new PixelCanvas(16, 26);
            c.Rect(7, 0, 2, 16, WoodD).Rect(7, 0, 1, 16, WoodL);
            c.Rect(1, 13, 14, 10, Wood).Rect(2, 14, 12, 8, H("f4ead2")).Rect(2, 21, 12, 1, PlasterD);
            c.Rect(4, 16, 8, 1, Ink).Rect(4, 18, 6, 1, Ink).Rect(10, 18, 2, 1, H("c8402e"));
            c.Rect(13, 22, 3, 3, H("c8402e")).Rect(14, 23, 1, 1, H("ffd0a0")); // le petit ruban rouge
            return c.Outline(Ink).ToSprite("Piquet", Bottom);
        });

        /// <summary>Une borne de pierre aux limites du village, avec un ruban.</summary>
        public static Sprite BorderPost() => Cached("borne", () =>
        {
            var c = new PixelCanvas(8, 15);
            c.Rect(1, 0, 6, 10, Stone).Rect(1, 0, 1, 10, StoneL).Rect(5, 0, 2, 10, StoneD).Rect(2, 10, 4, 2, Stone);
            c.Rect(1, 6, 6, 2, H("c8402e")).Rect(3, 12, 2, 2, StoneL);
            return c.Outline(Ink).ToSprite("Borne", Bottom);
        });

        /// <summary>Le contour pointillé d'un emplacement demandé (w × h cases).</summary>
        public static Sprite Plot(int w, int h) => Cached($"emplacement_{w}_{h}", () =>
        {
            int pw = w * 16, ph = h * 16;
            var c = new PixelCanvas(pw, ph);
            var gold = new Color32(255, 214, 110, 210);
            var fill = new Color32(255, 230, 160, 40);
            c.Rect(0, 0, pw, ph, fill);
            for (int i = 0; i < pw; i++) if ((i / 3) % 2 == 0) { c.Set(i, 0, gold); c.Set(i, 1, gold); c.Set(i, ph - 1, gold); c.Set(i, ph - 2, gold); }
            for (int j = 0; j < ph; j++) if ((j / 3) % 2 == 0) { c.Set(0, j, gold); c.Set(1, j, gold); c.Set(pw - 1, j, gold); c.Set(pw - 2, j, gold); }
            return c.ToSprite("Emplacement", Vector2.zero);
        });
    }
}
