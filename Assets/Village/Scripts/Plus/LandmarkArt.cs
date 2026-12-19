using System;
using System.Collections.Generic;
using UnityEngine;

namespace Village.Plus
{
    /// <summary>
    /// Les dessins des lieux des biomes (voir Landmarks, Bottles, ZonesFalls, ZonesPuzzle) :
    /// la cascade (trois images, roche selon le biome, plus sombre derrière l'eau quand elle cache un passage),
    /// le rideau d'eau vu de la grotte, la bouteille, l'entrée des temples, leurs murs et leurs blocs.
    /// </summary>
    public static class LandmarkArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        static readonly Color32 Ink = PixelCanvas.Hex("1b1626");
        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }

        static Color32 Mix(Color32 a, Color32 b, float t) => new Color32((byte)(a.r + (b.r - a.r) * t), (byte)(a.g + (b.g - a.g) * t), (byte)(a.b + (b.b - a.b) * t), 255);

        // ------------------------------------------------------------------ La cascade

        /// <summary>La roche de chaque biome : sombre, moyenne, claire, et ce qui pousse en haut.</summary>
        static (string dark, string mid, string light, string top) Rock(int biome)
        {
            switch (biome)
            {
                case 1: return ("5a4038", "7a5a4a", "9a7a62", "d8642a");  // érables : roche brune, feuilles rousses
                case 2: return ("4e5a6e", "6e7c90", "96a4b8", "f2f6ff");  // neiges : roche bleutée, neige
                case 3: return ("4a3e5a", "64587a", "8a7ea0", "b080d8");  // champignons : roche mauve, chapeaux
                default: return ("3e4a38", "56664c", "76866a", "3f8a36"); // jungle : roche moussue, feuillage
            }
        }

        /// <summary>Une cascade de 4,5 × 5,25 cases (la mare en bas, la falaise derrière). frame = 0, 1 ou 2.</summary>
        public static Sprite Fall(int biome, bool secret, int frame) => Cached($"cascade_{biome}_{secret}_{frame}", () =>
        {
            const int W = 72, Ht = 84;
            var c = new PixelCanvas(W, Ht);
            var (dark, mid, light, top) = Rock(biome);
            Color32 rd = H(dark), rm = H(mid), rl = H(light);

            // La falaise, un peu irrégulière sur les côtés
            for (int y = 16; y < Ht - 4; y++)
            {
                int wob = (int)(Mathf.Sin(y * 0.37f) * 2f + Mathf.Sin(y * 0.11f) * 2f);
                c.Rect(4 + Mathf.Max(0, wob), y, W - 8 - Mathf.Max(0, wob) - Mathf.Max(0, -wob), 1, rm);
            }
            c.Speckle(31 + biome, rm, rd, 18);
            c.Speckle(37 + biome, rm, rl, 12);
            // Des fissures et des marches de roche
            for (int k = 0; k < 6; k++)
            {
                int y0 = 24 + k * 9, x0 = k % 2 == 0 ? 8 : W - 22;
                for (int i = 0; i < 12; i++) c.Set(x0 + i, y0 + (i / 4) % 2, rd);
            }
            // Le haut : neige, feuilles, mousse ou champignons
            c.Ellipse(W / 2f, Ht - 6f, W / 2f - 2f, 5f, H(top));
            c.Ellipse(14f, Ht - 8f, 9f, 4f, H(top));
            c.Ellipse(W - 14f, Ht - 8f, 9f, 4f, H(top));
            if (biome == 3) { c.Rect(12, Ht - 14, 3, 5, H("e8dcc4")); c.Ellipse(13.5f, Ht - 8f, 5f, 3f, H("8a5ab0")); }

            // L'eau qui tombe : une colonne de bandes qui descendent
            Color32 w0 = H("4f9ad8"), w1 = H("7cc0ee"), w2 = H("c8ecff");
            Color32 cave = H("1e2a3a");
            for (int y = 18; y < Ht - 4; y++)
                for (int x = 27; x < 45; x++)
                {
                    int band = (y + frame * 3 + (x * 7 % 5)) % 9;
                    var col = band < 2 ? w2 : band < 5 ? w1 : w0;
                    // Derrière l'eau, un creux sombre : le passage secret se devine
                    if (secret && y > 24 && y < 54 && x > 29 && x < 43) col = Mix(col, cave, 0.42f);
                    c.Set(x, y, col);
                }
            // Les bords de la colonne, plus foncés
            for (int y = 18; y < Ht - 4; y++) { c.Set(26, y, H("3a78b0")); c.Set(45, y, H("3a78b0")); }

            // La mare
            c.Ellipse(W / 2f, 11f, 33f, 10.5f, H("3a78b0"));
            c.Ellipse(W / 2f, 11.5f, 30f, 8.5f, w0);
            c.Ellipse(W / 2f - 6f, 9f, 10f, 2.5f, w1);
            // L'écume en bas de la chute
            c.Ellipse(W / 2f, 18f, 13f, 4.5f, w2);
            var rnd = new System.Random(frame * 17 + 3);
            for (int i = 0; i < 18; i++) c.Set(22 + rnd.Next(28), 13 + rnd.Next(10), H("ffffff"));
            // Quelques galets au bord
            c.Ellipse(6f, 8f, 4f, 3f, rl).Ellipse(W - 7f, 10f, 4f, 3f, rm).Ellipse(14f, 2.5f, 3f, 2f, rm).Ellipse(W - 15f, 3f, 3.5f, 2f, rl);
            c.Outline(Ink);
            return c.ToSprite("Cascade", Bottom);
        });

        /// <summary>Le rideau d'eau, vu de l'intérieur de la grotte (la sortie).</summary>
        public static Sprite Curtain() => Cached("rideau_eau", () =>
        {
            var c = new PixelCanvas(48, 22);
            for (int y = 0; y < 22; y++)
                for (int x = 0; x < 48; x++)
                {
                    int band = (x * 5 + y * 2) % 11;
                    c.Set(x, y, band < 2 ? H("c8ecff") : band < 6 ? H("7cc0ee") : H("4f9ad8"));
                }
            c.Rect(0, 20, 48, 2, H("2e5a80"));
            return c.ToSprite("Rideau d'eau", Bottom);
        });

        // ------------------------------------------------------------------ La bouteille

        public static Sprite Bottle() => Cached("bouteille", () =>
        {
            var c = new PixelCanvas(14, 8);
            c.Ellipse(6f, 3.5f, 5.5f, 3f, H("5aa88a"));
            c.Ellipse(5f, 4.5f, 3f, 1.2f, H("9ad8c0"));
            c.Rect(11, 2, 2, 3, H("5aa88a"));
            c.Rect(13, 2, 1, 3, H("a27850"));
            c.Rect(3, 2, 5, 2, H("f2e6c8")); // le message roulé, dedans
            c.Outline(Ink);
            return c.ToSprite("Bouteille", Bottom);
        });

        // ------------------------------------------------------------------ Les temples à énigmes

        /// <summary>La pierre des temples : neige, jungle, désert, cendres (numéro de biome).</summary>
        static (string dark, string mid, string light, string mark) Stone(int biome)
        {
            switch (biome)
            {
                case 2: return ("5e6a80", "8a96ac", "b8c4d8", "8fd0ff");
                case 5: return ("4a5a3e", "6a7a58", "8e9e78", "7ae07a");
                case 6: return ("9a7040", "c99a5a", "e8c383", "ffd870");
                default: return ("3a2e30", "5a4a4a", "7a6660", "ff8a4a");
            }
        }

        /// <summary>L'entrée d'un temple : un petit sanctuaire de pierre, avec une porte sombre et un symbole.</summary>
        public static Sprite TempleGate(int biome) => Cached("temple_" + biome, () =>
        {
            var (dark, mid, light, mark) = Stone(biome);
            var c = new PixelCanvas(64, 56);
            // Les marches
            c.Rect(8, 0, 48, 3, H(dark)).Rect(11, 3, 42, 3, H(mid));
            // Le corps du temple
            c.Rect(10, 6, 44, 30, H(mid));
            c.Speckle(50 + biome, H(mid), H(light), 14);
            c.Rect(6, 6, 6, 32, H(light)).Rect(52, 6, 6, 32, H(light));
            // Le toit en escalier
            c.Rect(4, 36, 56, 5, H(dark)).Rect(8, 41, 48, 5, H(mid)).Rect(14, 46, 36, 4, H(dark)).Rect(22, 50, 20, 4, H(mid));
            // La porte, et le symbole au-dessus
            c.Rect(24, 6, 16, 20, H("1a1420")).Rect(26, 6, 12, 18, H("0e0a14"));
            c.Ellipse(32f, 31f, 3.5f, 3.5f, H(mark)).Ellipse(32f, 31f, 1.5f, 1.5f, H("ffffff"));
            // Ce qui pousse dessus
            if (biome == 2) c.Rect(4, 40, 56, 2, H("f2f6ff")).Rect(22, 53, 20, 1, H("f2f6ff"));
            if (biome == 5) for (int x = 6; x < 58; x += 5) c.Rect(x, 30 - (x * 3) % 9, 1, 8 + (x * 3) % 9, H("3f8a36"));
            if (biome == 6) c.Rect(0, 0, 10, 4, H("e8c383")).Rect(54, 0, 10, 3, H("e8c383"));
            c.Outline(Ink);
            return c.ToSprite("Entrée du temple", Bottom);
        });

        /// <summary>Un mur du temple, une case (un peu plus haut que large).</summary>
        public static Sprite TempleBrick(int biome) => Cached("brique_" + biome, () =>
        {
            var (dark, mid, light, _) = Stone(biome);
            var c = new PixelCanvas(16, 20);
            c.Rect(0, 0, 16, 14, H(mid)).Rect(0, 14, 16, 6, H(light));
            c.Rect(0, 7, 16, 1, H(dark)).Rect(7, 0, 1, 7, H(dark)).Rect(3, 8, 1, 6, H(dark)).Rect(11, 8, 1, 6, H(dark));
            c.Speckle(70 + biome, H(mid), H(dark), 8);
            return c.ToSprite("Mur du temple", Bottom);
        });

        /// <summary>Un bloc à pousser, avec le symbole du temple.</summary>
        public static Sprite TempleBlock(int biome) => Cached("bloc_temple_" + biome, () =>
        {
            var (dark, mid, light, mark) = Stone(biome);
            var c = new PixelCanvas(16, 20);
            c.Rect(0, 0, 16, 14, H(dark)).Rect(0, 14, 16, 6, H(light)).Rect(2, 2, 12, 10, H(mid));
            c.Ellipse(8f, 7f, 3f, 3f, H(mark)).Ellipse(8f, 7f, 1.2f, 1.2f, H("ffffff"));
            return c.Outline(Ink).ToSprite("Bloc du temple", Bottom);
        });
    }
}
