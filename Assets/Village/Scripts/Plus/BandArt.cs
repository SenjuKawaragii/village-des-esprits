using System;
using System.Collections.Generic;
using UnityEngine;

namespace Village.Plus
{
    /// <summary>
    /// Les dessins de la bande (voir Band) : la cabane de bande, ses fanions, les icônes des quatre talents,
    /// le shuriken du ninja et la petite barre de vie.
    /// </summary>
    public static class BandArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Vector2 Bottom = new Vector2(0.5f, 0f), Middle = new Vector2(0.5f, 0.5f);
        static Color32 H(string hex) => PixelCanvas.Hex(hex);
        static readonly Color32 Ink = H("241a26");

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }

        static readonly Color32 Wood = H("7a4c2c"), WoodL = H("a9713f"), WoodD = H("4c2c1e"), Straw = H("d9b45a"), StrawL = H("f0d48a"), StrawD = H("a8823a");
        static readonly Color32 Red = H("c0392b"), RedL = H("e8604c"), Gold = H("ffcf5a"), Stone = H("8f8a9a"), StoneD = H("5a5566");

        /// <summary>La cabane de bande : un toit de chaume, un râtelier d'armes, une cible et un feu de camp devant.</summary>
        public static Sprite Hut() => Cached("cabane", () =>
        {
            var c = new PixelCanvas(48, 46);
            c.Rect(1, 0, 46, 3, StoneD).Rect(1, 2, 46, 1, Stone); // le socle
            // les murs de rondins
            c.Rect(6, 3, 36, 17, Wood);
            for (int y = 4; y < 20; y += 3) c.Rect(6, y, 36, 1, WoodL);
            for (int y = 5; y < 20; y += 3) c.Rect(6, y, 36, 1, WoodD);
            c.Rect(20, 3, 9, 12, H("2a1a22")).Rect(20, 15, 9, 1, WoodL).Rect(24, 3, 1, 12, H("4a3028")); // la porte
            c.Rect(22, 9, 5, 4, Red).Rect(23, 10, 3, 2, RedL); // le noren rouge
            c.Rect(9, 9, 7, 5, H("ffcf6a")).Rect(12, 9, 1, 5, WoodD).Rect(9, 11, 7, 1, WoodD); // la fenêtre
            c.Rect(33, 9, 7, 5, H("ffcf6a")).Rect(36, 9, 1, 5, WoodD).Rect(33, 11, 7, 1, WoodD);
            // le toit de chaume
            for (int r = 0; r < 14; r++)
            {
                int cut = r * 3 / 2;
                c.Rect(2 + cut, 19 + r, 44 - cut * 2, 1, r == 0 ? StrawD : r % 3 == 1 ? StrawL : Straw);
            }
            for (int x = 6; x < 42; x += 4) c.Rect(x, 20, 1, 3, StrawD);
            c.Rect(20, 33, 8, 2, WoodD).Rect(22, 35, 4, 1, WoodD); // le faîte
            // le grand fanion de la bande, sur le toit
            c.Rect(23, 35, 1, 11, WoodD);
            c.Rect(24, 39, 9, 6, Red).Rect(24, 44, 9, 1, RedL).Rect(26, 40, 5, 3, Gold).Rect(27, 41, 3, 1, Red);
            // le râtelier d'armes à gauche
            c.Rect(0, 3, 5, 1, WoodD).Rect(0, 10, 5, 1, WoodD);
            c.Rect(1, 3, 1, 13, H("c9c4d4")).Rect(3, 3, 1, 11, WoodL).Rect(3, 14, 1, 2, H("c9c4d4"));
            // la cible à droite
            c.Ellipse(44.5f, 9f, 3.5f, 3.5f, H("f4ead2")).Ellipse(44.5f, 9f, 2.3f, 2.3f, Red).Ellipse(44.5f, 9f, 1f, 1f, H("f4ead2"));
            c.Rect(44, 3, 1, 3, WoodD);
            c.Outline(Ink);
            return c.ToSprite("Cabane de bande", Bottom);
        });

        /// <summary>Un petit fanion planté devant la cabane (un par amélioration).</summary>
        public static Sprite Pennant(int i) => Cached("fanion" + i, () =>
        {
            var c = new PixelCanvas(8, 16);
            var col = i == 0 ? H("2e5aa8") : i == 1 ? H("2f8f5b") : H("8e44ad");
            c.Rect(1, 0, 1, 16, WoodD);
            c.Rect(2, 9, 5, 6, col).Rect(2, 14, 5, 1, Gold).Rect(4, 11, 1, 2, Gold);
            c.Outline(Ink);
            return c.ToSprite("Fanion", Bottom);
        });

        /// <summary>L'icône d'un talent : 0 archer (arc), 1 garde (bouclier), 2 soigneur (feuille), 3 ninja (shuriken).</summary>
        public static Sprite Talent(int t) => Cached("talent" + t, () =>
        {
            var c = new PixelCanvas(16, 16);
            switch (t)
            {
                case 0: // un arc et sa flèche
                    for (int y = 2; y < 14; y++) { int x = 3 + (int)(Mathf.Sin((y - 2) / 11f * Mathf.PI) * 5f); c.Rect(x, y, 2, 1, WoodL); }
                    c.Rect(4, 2, 1, 12, H("f4ead2"));
                    c.Rect(4, 7, 10, 1, H("c9c4d4")).Rect(12, 6, 2, 3, H("e8e1d8")).Rect(3, 6, 2, 3, Red);
                    break;
                case 1: // un bouclier
                    c.Rect(3, 6, 10, 8, H("2e5aa8")).Ellipse(8f, 6f, 5f, 4.5f, H("2e5aa8"));
                    c.Ellipse(8f, 8f, 3.2f, 3.2f, Gold).Ellipse(8f, 8f, 1.8f, 1.8f, H("2e5aa8")).Rect(7, 7, 2, 2, Gold);
                    break;
                case 2: // une feuille qui soigne
                    c.Ellipse(8f, 8f, 4f, 6f, H("3fa66b")).Ellipse(7f, 9f, 2f, 4f, H("7fd88f"));
                    c.Rect(8, 2, 1, 11, H("2a6a44")).Rect(11, 12, 3, 1, RedL).Rect(12, 11, 1, 3, RedL);
                    break;
                default: // un shuriken
                    return Shuriken();
            }
            c.Outline(Ink);
            return c.ToSprite("Talent", Middle);
        });

        /// <summary>L'étoile de lancer du ninja.</summary>
        public static Sprite Shuriken() => Cached("shuriken", () =>
        {
            var c = new PixelCanvas(12, 12);
            var m = H("b9b4c2");
            c.Rect(5, 1, 2, 10, m).Rect(1, 5, 10, 2, m).Rect(3, 3, 6, 6, H("8f8a9a")).Rect(5, 5, 2, 2, Ink);
            c.Outline(Ink);
            return c.ToSprite("Shuriken", Middle);
        });

        /// <summary>Un pixel blanc, pour les barres (on l'étire).</summary>
        public static Sprite Pixel() => Cached("pixel", () =>
        {
            var c = new PixelCanvas(1, 1);
            c.Set(0, 0, new Color32(255, 255, 255, 255));
            return c.ToSprite("Barre", new Vector2(0f, 0.5f));
        });
    }
}
