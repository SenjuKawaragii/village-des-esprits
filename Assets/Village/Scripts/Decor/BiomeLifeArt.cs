using System;
using System.Collections.Generic;
using UnityEngine;

namespace Village.Decor
{
    /// <summary>
    /// Les dessins de la vie des biomes (voir BiomeLife, Boat, Camp) : poteau à liane, champignon rebondissant,
    /// barque, ponton, tente, feu de camp, panier, signe de froid ou de chaleur, et l'icône du campement.
    /// </summary>
    public static class BiomeLifeArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Vector2 Center = new Vector2(0.5f, 0.5f), Bottom = new Vector2(0.5f, 0f);
        static readonly Color32 Ink = PixelCanvas.Hex("1b1626");
        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }

        /// <summary>Un grand arbre de la jungle avec sa liane qui pend, au bord de la rivière.</summary>
        public static Sprite VinePole() => Cached("liane", () =>
        {
            var c = new PixelCanvas(20, 34);
            c.Rect(8, 0, 4, 26, H("6a4a2e"));
            c.Rect(9, 0, 1, 26, H("8a6440"));
            c.Ellipse(10f, 27f, 9f, 6f, H("2f6a2a"));
            c.Ellipse(8f, 29f, 6f, 4f, H("3f8a36"));
            c.Ellipse(13f, 26f, 4f, 3f, H("4fa040"));
            // La liane : elle pend en se balançant un peu
            for (int y = 6; y < 25; y++)
            {
                int x = 14 + (int)Mathf.Round(Mathf.Sin(y * 0.45f) * 1.2f);
                c.Set(x, y, H("4a8a2a"));
                if (y % 4 == 0) c.Set(x + 1, y, H("7ac04a"));
            }
            c.Ellipse(14f, 5f, 1.5f, 1.5f, H("7ac04a"));
            c.Outline(Ink);
            return c.ToSprite("Poteau à liane", Bottom);
        });

        /// <summary>Un champignon rebondissant : chapeau large et tacheté, un peu écrasé quand on vient de sauter.</summary>
        public static Sprite Bouncer(bool squashed) => Cached("rebond" + squashed, () =>
        {
            var c = new PixelCanvas(22, 18);
            int top = squashed ? 9 : 12;
            c.Rect(8, 0, 6, top - 2, H("efe2c8"));
            c.Rect(9, 0, 1, top - 2, H("fff6e4"));
            c.Ellipse(11f, top, 10f, squashed ? 3.5f : 5f, H("4fc4d8"));
            c.Ellipse(11f, top + 1, 8f, squashed ? 2.5f : 3.5f, H("7ae0ee"));
            c.Set(5, top + 1, H("ffffff"));
            c.Set(10, top + 2, H("ffffff"));
            c.Set(15, top, H("ffffff"));
            c.Set(12, top - 1, H("ffffff"));
            c.Outline(Ink);
            return c.ToSprite("Champignon rebondissant", Bottom);
        });

        /// <summary>Un champignon géant (la clôture des cercles de champignons).</summary>
        public static Sprite GiantShroom(int v) => Cached("geant" + v, () =>
        {
            var c = new PixelCanvas(20, 26);
            string cap = v % 3 == 0 ? "a8402e" : v % 3 == 1 ? "8a5ab0" : "c97a3a";
            string light = v % 3 == 0 ? "d06a4a" : v % 3 == 1 ? "b080d8" : "e8a060";
            c.Rect(7, 0, 6, 15, H("e8dcc4"));
            c.Rect(8, 0, 1, 15, H("fff4dc"));
            c.Ellipse(10f, 17f, 9f, 6f, H(cap));
            c.Ellipse(9f, 19f, 6f, 3.5f, H(light));
            c.Set(5, 18, H("fff4dc"));
            c.Set(13, 20, H("fff4dc"));
            c.Set(9, 15, H("fff4dc"));
            c.Outline(Ink);
            return c.ToSprite("Champignon géant", Bottom);
        });

        /// <summary>La barque, vue de dessus (pointe vers la droite).</summary>
        public static Sprite Boat() => Cached("barque", () =>
        {
            var c = new PixelCanvas(34, 16);
            c.Ellipse(17f, 8f, 16f, 6.5f, H("6a4a2e"));
            c.Ellipse(17f, 8f, 14f, 5f, H("8a6440"));
            c.Rect(5, 7, 24, 2, H("a07a4e"));
            c.Rect(11, 3, 2, 10, H("5a3c24"));
            c.Rect(21, 3, 2, 10, H("5a3c24"));
            // La rame
            for (int x = 0; x < 12; x++) c.Set(14 + x, 13 - x / 4, H("c9a06a"));
            c.Rect(24, 9, 4, 2, H("c9a06a"));
            c.Outline(Ink);
            return c.ToSprite("Barque", Center);
        });

        /// <summary>Le ponton de bois qui avance dans la baie.</summary>
        public static Sprite Pier() => Cached("ponton", () =>
        {
            var c = new PixelCanvas(48, 20);
            c.Rect(0, 4, 48, 12, H("8a6440"));
            for (int x = 0; x < 48; x += 6)
            {
                c.Rect(x, 4, 1, 12, H("5a3c24"));
                c.Rect(x + 2, 6, 2, 1, H("a07a4e"));
            }
            foreach (int x in new[] { 2, 22, 44 })
            {
                c.Rect(x, 0, 3, 5, H("4a3020"));
                c.Rect(x, 15, 3, 5, H("4a3020"));
            }
            c.Outline(Ink);
            return c.ToSprite("Ponton", new Vector2(0f, 0.5f));
        });

        /// <summary>La tente du campement.</summary>
        public static Sprite Tent() => Cached("tente", () =>
        {
            var c = new PixelCanvas(30, 24);
            for (int y = 0; y < 20; y++)
            {
                int half = 14 - y * 14 / 20;
                c.Rect(15 - half, y, half * 2, 1, H(y % 5 == 0 ? "b85a3a" : "d07048"));
            }
            for (int y = 0; y < 18; y++) c.Set(15, y, H("8a3a24"));
            // L'entrée, sombre
            for (int y = 0; y < 9; y++)
            {
                int half = 4 - y * 4 / 9;
                c.Rect(15 - half, y, half * 2, 1, H("3a2420"));
            }
            c.Rect(14, 19, 2, 4, H("6a4a2e"));
            c.Rect(16, 21, 4, 2, H("f0d060"));
            c.Outline(Ink);
            return c.ToSprite("Tente", Bottom);
        });

        /// <summary>Le petit feu de camp devant la tente.</summary>
        public static Sprite Campfire() => Cached("feu", () =>
        {
            var c = new PixelCanvas(14, 14);
            c.Rect(1, 1, 12, 2, H("6a4a2e"));
            c.Rect(3, 0, 8, 2, H("8a6440"));
            c.Ellipse(7f, 6f, 4f, 4f, H("e06a2a"));
            c.Ellipse(7f, 6f, 2.5f, 3f, H("f0a040"));
            c.Ellipse(7f, 5f, 1.2f, 1.6f, H("fff0a0"));
            c.Set(7, 11, H("f0a040"));
            c.Set(5, 10, H("e06a2a"));
            c.Outline(Ink);
            return c.ToSprite("Feu de camp", Bottom);
        });

        /// <summary>Un panier de cueilleur (le trésor des cercles de champignons).</summary>
        public static Sprite Basket() => Cached("panier", () =>
        {
            var c = new PixelCanvas(14, 12);
            c.Rect(1, 0, 12, 7, H("b08a4e"));
            for (int x = 1; x < 13; x += 2) c.Rect(x, 0, 1, 7, H("8a6a3a"));
            c.Rect(1, 3, 12, 1, H("d0aa6a"));
            for (int x = 3; x < 11; x++) c.Set(x, 7 + (x < 7 ? x - 3 : 10 - x) / 2 + 1, H("8a6a3a"));
            c.Ellipse(5f, 7f, 2f, 1.5f, H("d06a4a"));
            c.Ellipse(9f, 7f, 2f, 1.5f, H("8a5ab0"));
            c.Outline(Ink);
            return c.ToSprite("Panier", Bottom);
        });

        /// <summary>Le petit signe au-dessus de la tête : un flocon (froid) ou un soleil (chaleur).</summary>
        public static Sprite Temp(bool cold) => Cached("temp" + cold, () =>
        {
            var c = new PixelCanvas(9, 9);
            if (cold)
            {
                var b = H("bfeaff");
                for (int i = 0; i < 9; i++) { c.Set(4, i, b); c.Set(i, 4, b); }
                for (int i = 1; i < 8; i++) { c.Set(i, i, b); c.Set(i, 8 - i, b); }
                c.Set(4, 4, H("ffffff"));
            }
            else
            {
                c.Ellipse(4f, 4f, 2.5f, 2.5f, H("ffb030"));
                c.Ellipse(4f, 4f, 1.4f, 1.4f, H("fff0a0"));
                foreach (var (x, y) in new[] { (4, 0), (4, 8), (0, 4), (8, 4), (1, 1), (7, 7), (1, 7), (7, 1) }) c.Set(x, y, H("ff8a20"));
            }
            c.Outline(Ink);
            return c.ToSprite(cold ? "Froid" : "Chaleur", Center);
        });

        /// <summary>L'icône de l'objet Campement (la tente roulée). Null pour les autres objets.</summary>
        public static Sprite ItemIcon(ItemId id)
        {
            if (id != ItemId.Tente) return null;
            return Cached("icone_tente", () =>
            {
                var c = new PixelCanvas(16, 16);
                c.Ellipse(8f, 7f, 6.5f, 4f, H("d07048"));
                c.Ellipse(8f, 8f, 5f, 2.5f, H("e08a5a"));
                c.Ellipse(3f, 7f, 1.6f, 3.6f, H("b85a3a"));
                c.Rect(2, 5, 12, 1, H("6a4a2e"));
                c.Rect(2, 9, 12, 1, H("6a4a2e"));
                c.Outline(Ink);
                return c.ToSprite("Campement", Center);
            });
        }
    }
}
