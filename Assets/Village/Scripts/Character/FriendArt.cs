using System.Collections.Generic;
using UnityEngine;

namespace Village.Character
{
    /// <summary>
    /// Les dessins de deux personnages originaux du village :
    /// 0 = Hayate, messager du vent (lunettes de vol, écharpe crème, cerf-volant dans le dos) ;
    /// 1 = Sora, qui observe les étoiles (grand chapeau de nuit, longue natte, cape violette).
    /// Planche 64x80, même format que le pack : 4 directions (bas, haut, gauche, droite) x 5 lignes (4 de marche, 1 d'action).
    /// </summary>
    public static class FriendArt
    {
        static readonly Texture2D[] sheets = new Texture2D[2];
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        // Moitié gauche des vues de face et de dos (l'autre moitié est le reflet), et profil gauche entier
        static readonly string[][] Front =
        {
            new[] { "........", ".....kkk", "...kkhhH", "..khhHHh", "..khoooo", "..khoOOo", "..khhsss", "..khsess", "..kksess", "...kssss", "..kccccc", ".kgcCccc", ".ksgggGg", "..kgoooo", "...kpppk", "...kbbbk" },
            new[] { "......kk", "....kkHH", "...kHhhh", "...khhhy", ".kkhhhhh", "khhhhhhh", ".kkmmmmm", "..kmssss", "..kmsess", "..kmsess", "..kmkccy", ".kmkcccC", "..ksccCc", "..kccyCc", "..kCCCCC", "...kkbbk" },
        };
        static readonly string[][] Back =
        {
            new[] { "........", ".....kkk", "...kkhhH", "..khhHHh", "..kooooo", "..khhHHh", "..khhhhh", "..khhhhh", "..kkhhhh", "...kkhhh", "..kccccc", ".kggggkR", ".ksggkRR", "..kgkRRW", "...kpkRR", "...kbbkk" },
            new[] { "......kk", "....kkHH", "...kHhhh", "...khhhh", ".kkhhhhh", "khhhhhhh", ".kkmmmmm", "..kmmmmm", "..kmmmMm", "..kmmmmM", "..kkmmmm", ".kckkmmM", "..kcckmm", "..kcckmM", "..kCCCkk", "...kkbbk" },
        };
        static readonly string[][] Side =
        {
            new[] { "................", ".....kkkkkk.....", "...kkhhHHhhkk...", "..khhHHhhhhhhk..", "..koooooooohhk..", "..kOOoohhhhhhk..", "..kssshhhhhhhk..", "..ksesshhhhhk...", "..ksessshhhhk...", "...ksssshhkk....", "....kccccckkkk..", "....kgcccgkcck..", "....kggsggkkkk..", "....koooook.....", "....kpppppk.....", "....kbbbbbk....." },
            new[] { "......kkkk......", "....kkHHhhkk....", "...kHhhhhhhhk...", "...kyhhhhhhhk...", ".kkhhhhhhhhhhkk.", "khhhhhhhhhhhhhhk", ".kkmmmmmmmmmkk..", "..ksssmmmmmmk...", "..ksessmmmmMk...", "..ksessmmmMmk...", "...kkccckmmmk...", "....kcccckmMk...", "....kcsccckmk...", "....kcccyckk....", "....kCCCCCk.....", ".....kbbbk......" },
        };

        static Color32 Pick(int who, char ch)
        {
            switch (ch)
            {
                case 'k': return H("1f1826");
                case 's': return H(who == 0 ? "f2c79a" : "a8704a");
                case 'e': return H("241a2c");
                case 'b': return H(who == 0 ? "5a3a28" : "3a2c50");
                case 'h': return H(who == 0 ? "7e342e" : "2f3c78");
                case 'H': return H(who == 0 ? "b05548" : "5468b8");
                case 'o': return H("d9a94a");
                case 'O': return H("9fe4ff");
                case 'c': return H(who == 0 ? "f6e8c8" : "8a6cc4");
                case 'C': return H(who == 0 ? "d3bd90" : "5f4694");
                case 'g': return H("2f9488");
                case 'G': return H("1f6a66");
                case 'p': return H("e4dccb");
                case 'y': return H("f7d36a");
                case 'm': return H("a4d0c4");
                case 'M': return H("74a89c");
                case 'R': return H("5a8fd8");
                case 'W': return H("ffffff");
                default: return default;
            }
        }

        static string Flip(string row) { var r = row.ToCharArray(); System.Array.Reverse(r); return new string(r); }
        static string Full(string half) => half + Flip(half);

        static string[] Rows(int who, int dir, int frame)
        {
            var rows = new string[16];
            for (int y = 0; y < 16; y++) rows[y] = dir == 0 ? Full(Front[who][y]) : dir == 1 ? Full(Back[who][y]) : Side[who][y];
            bool step = frame == 1 || frame == 3;
            if (step && dir < 2)
            {
                // Un pied levé, l'autre posé
                if (who == 0)
                {
                    string up = frame == 1 ? "...kbbbk" : "...kpppk", down = frame == 1 ? "...kpppk" : "...kbbbk";
                    rows[14] = up + Flip(down);
                    rows[15] = (frame == 1 ? "....kkk." : "...kbbbk") + Flip(frame == 1 ? "...kbbbk" : "....kkk.");
                }
                else rows[15] = (frame == 1 ? "........" : "...kkbbk") + Flip(frame == 1 ? "...kkbbk" : "........");
            }
            else if (step && who == 0) { rows[14] = "...kppkkppk....."; rows[15] = frame == 1 ? "..kbbk..kbbk...." : "...kbbkkbbk....."; }
            else if (step) rows[15] = frame == 1 ? "....kbbkbbk....." : "......kbbk......";
            if (dir == 3) for (int y = 0; y < 16; y++) rows[y] = Flip(rows[y]);
            return rows;
        }

        public static Texture2D Sheet(int who)
        {
            if (sheets[who] != null) return sheets[who];
            var c = new PixelCanvas(64, 80);
            for (int r = 0; r < 5; r++)
                for (int d = 0; d < 4; d++)
                {
                    var rows = Rows(who, d, r == 4 ? 1 : r);
                    for (int y = 0; y < 16; y++)
                        for (int x = 0; x < 16; x++)
                            if (rows[y][x] != '.') c.Set(d * 16 + x, 80 - r * 16 - 1 - y, Pick(who, rows[y][x]));
                }
            return sheets[who] = c.ToSprite(who == 0 ? "Hayate" : "Sora", Vector2.zero).texture;
        }

        /// <summary>Le décor posé à côté de chacun : le grand cerf-volant de Hayate, la longue-vue de Sora.</summary>
        public static Sprite Spot(int who)
        {
            string key = "coin_" + who;
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            var c = new PixelCanvas(34, 42);
            if (who == 0)
            {
                c.Rect(15, 1, 3, 16, H("8a5a30")).Rect(15, 1, 1, 16, H("b98350"));
                for (int y = 0; y < 24; y++)
                {
                    int half = y < 14 ? y : Mathf.Max(0, (24 - y) * 14 / 10);
                    c.Rect(16 - half, 15 + y, half, 1, H(y < 14 ? "5a8fd8" : "f6e8c8")).Rect(16, 15 + y, half, 1, H(y < 14 ? "e4dccb" : "3f6cb0"));
                }
                c.Rect(16, 15, 1, 24, H("8a5a30")).Rect(4, 29, 25, 1, H("8a5a30")).Ellipse(16.5f, 29.5f, 4f, 4f, H("f7d36a")).Ellipse(16.5f, 29.5f, 2f, 2f, H("d9a94a"));
                foreach (int y in new[] { 4, 9 }) c.Rect(19, y, 4, 2, H(y == 4 ? "f7d36a" : "2f9488")).Rect(18, y + 2, 1, 4, H("e4dccb"));
            }
            else
            {
                for (int i = 0; i < 22; i++) { c.Rect(16 - i * 2 / 5, 23 - i, 2, 1, H("8a5a30")); c.Rect(17 + i * 2 / 5, 23 - i, 2, 1, H("6a4630")); }
                c.Rect(16, 2, 2, 21, H("b98350"));
                for (int i = 0; i < 22; i++) { int w = i > 14 ? 8 : 6; c.Rect(5 + i, 15 + i * 2 / 3, 2, w, H(i == 14 || i == 4 || i == 21 ? "f2c95a" : "5f4694")); c.Rect(5 + i, 15 + i * 2 / 3 + w - 2, 2, 1, H("a98ae0")); }
                c.Rect(28, 31, 2, 5, H("9fe4ff"));
            }
            s = c.Outline(H("1b1626")).ToSprite(key, new Vector2(0.5f, 0.02f));
            return cache[key] = s;
        }

        /// <summary>Le fanion de la course du vent.</summary>
        public static Sprite Flag()
        {
            if (cache.TryGetValue("fanion", out var s) && s != null) return s;
            var c = new PixelCanvas(18, 30);
            c.Rect(3, 1, 2, 27, H("b98350"));
            for (int i = 0; i < 12; i++) c.Rect(5 + i, 16 + i / 3, 1, 11 - i * 2 / 3, H(i % 4 < 2 ? "2f9488" : "f6e8c8"));
            return cache["fanion"] = c.Outline(H("1b1626")).ToSprite("Fanion", new Vector2(0.22f, 0.02f));
        }
    }
}
