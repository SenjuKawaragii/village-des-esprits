using System.Collections.Generic;
using UnityEngine;

namespace Village.Character
{
    /// <summary>
    /// Les douze personnages originaux de la grande histoire et des autres mondes.
    /// Chacun est un assemblage : une tête, un corps, puis ses détails à lui (masque, casque, corne, barbe…).
    /// Planche 64x80, même format que le pack : 4 directions (bas, haut, gauche, droite) x 5 lignes (4 de marche, 1 d'action).
    /// </summary>
    public static class PersoArt
    {
        public static readonly string[] Names = { "Akari", "Hoshin", "Mumei", "Kuro", "Shiori", "Yukime", "Botan", "Mikan", "Renji", "Aiko", "Tetsu", "Umi", "Sora" };
        static readonly Texture2D[] sheets = new Texture2D[Names.Length];

        // Moitié gauche des vues de face et de dos (l'autre moitié est le reflet), et profil gauche entier. 10 lignes de tête.
        static readonly string[] HeadFront = { "........", ".....kkk", "...kkhhH", "..khhHHh", "..khhhhh", "..khhshh", "..khssss", "..khsess", "..kssess", "...kssss" };
        static readonly string[] HeadBack = { "........", ".....kkk", "...kkhhH", "..khhHHh", "..khhhhh", "..khhhhh", "..khhhhh", "..khhhhh", "..kkhhhh", "...kkhhh" };
        static readonly string[] HeadSide = { "................", ".....kkkkkk.....", "...kkhhHHhhkk...", "..khhHHhhhhhhk..", "..khhhhhhhhhhk..", "..khshhhhhhhhk..", "..ksssshhhhhhk..", "..ksessshhhhhk..", "..ksesssshhhk...", "...ksssshhkk...." };

        // 6 lignes de corps : 0 = kimono long, 1 = veste et pantalon, 2 = large d'épaules
        static readonly string[][] BodyFront =
        {
            new[] { "..kkcccy", ".kccCccy", ".ksgggGg", "..kccCcc", "..kCccCc", "...kkbbk" },
            new[] { "..kccccw", ".kccCccw", ".ksccCcw", "..kggggg", "...kpppk", "...kbbbk" },
            new[] { ".kkccccw", "kcccCccw", "ksscCccw", ".kkggggg", "..kppppk", "..kbbbbk" },
        };
        static readonly string[][] BodyBack =
        {
            new[] { "..kkcccc", ".kccCccc", ".ksgggGg", "..kccCcc", "..kCccCc", "...kkbbk" },
            new[] { "..kccccc", ".kccCccc", ".ksccCcc", "..kggggg", "...kpppk", "...kbbbk" },
            new[] { ".kkccccc", "kcccCccc", "ksscCccc", ".kkggggg", "..kppppk", "..kbbbbk" },
        };
        static readonly string[][] BodySide =
        {
            new[] { "....kyccckk.....", "....kcyccCk.....", "....kggsgGk.....", "....kccccCk.....", "...kccccCCk.....", ".....kbbbk......" },
            new[] { "....kwccckk.....", "....kwcccCk.....", "....kwcsCck.....", "....kgggggk.....", "....kpppppk.....", "....kbbbbbk....." },
            new[] { "...kwcccckk.....", "...kwccccCCk....", "...kwccssCCk....", "...kgggggggk....", "...kpppppppk....", "...kbbbbbbbk...." },
        };

        static readonly int[] Body = { 0, 0, 0, 1, 0, 0, 2, 1, 1, 1, 2, 1, 0 };

        // k contour, e œil, s peau, S ombre, h/H cheveux, c/C tissu, g/G ceinture, p pantalon, b chaussures, w col, y liseré, 1-4 détails
        static readonly Dictionary<char, string>[] Colors =
        {
            Pal("f4cba4", "d89a78", "5a2a30", "8a4448", "fff6ec", "e0c8c0", "d8383e", "a02434", "d8383e", "4a2a30", "ffffff", "d8383e", "ffffff", "d8383e", "ffcf5a", "1f1826"),   // Akari : apprentie gardienne
            Pal("cfeaff", "9cc8ee", "eaf8ff", "ffffff", "86b8f0", "5c8cd0", "e8f6ff", "b8dcf8", "86b8f0", "5c8cd0", "ffffff", "ffffff", "ffffff", "bfe4ff", "fff2a0", "3a64a8"),   // Hoshin : le dernier gardien (esprit)
            Pal("f6f0ea", "d8ccc8", "16121e", "2e2840", "241c34", "14101e", "8a1a34", "5c1026", "241c34", "0e0a16", "8a1a34", "8a1a34", "8a1a34", "c83a54", "d8ccc8", "0c0812"),   // Mumei : le sans-visage
            Pal("e8c0a0", "c09078", "2a2238", "443a58", "3a3250", "282240", "7a6a98", "5a4c78", "282236", "16121e", "7a6a98", "7a6a98", "201a2c", "e8404e", "ffcf5a", "120e1a"),   // Kuro : le masque de renard noir
            Pal("8a5a40", "6a4030", "5a3a8c", "8058b8", "5a3a8c", "43296c", "e0b040", "b08428", "5a3a8c", "3a2450", "e0b040", "e0b040", "f4e8d0", "c8506a", "ffe08a", "1a1226"),   // Shiori : la lectrice des stèles
            Pal("f2f6ff", "c4d4f0", "b4dcf8", "eaf8ff", "e4f4ff", "a8ccee", "6aa8e0", "4a84c0", "e4f4ff", "6a94c8", "6aa8e0", "6aa8e0", "ffffff", "8ad4ff", "4a84c0", "34507c"),   // Yukime : l'enfant des neiges
            Pal("c89468", "a07048", "4a7a38", "78ac50", "8a6a42", "6a4e30", "4a7a38", "365c2a", "5a4632", "3a2c20", "c8b080", "c8b080", "a8d870", "f28ab0", "ffe08a", "241c14"),   // Botan : le jardinier géant
            Pal("f09a50", "cc7436", "3a7a5a", "5cae7c", "f0c850", "c89830", "5a3a24", "3e2818", "f0c850", "f09a50", "f0c850", "f0c850", "fff4d8", "5a3a24", "ffffff", "2e1a1a"),   // Mikan : le petit oni
            Pal("e8b48c", "c08a68", "1e2030", "383c58", "f0b820", "c08c14", "22263a", "161a2a", "343a56", "e8e8f0", "22263a", "ffffff", "4af0f8", "e8483e", "ffe070", "12141e"),   // Renji : le coursier de la ville
            Pal("eaf0fa", "b8c4dc", "ffffff", "ffffff", "f0f4fc", "b4c0da", "3a4468", "28304c", "c8d2e8", "3a4468", "4af0f8", "4af0f8", "4af0f8", "ff5ac8", "1c2238", "28304c"),   // Aiko : l'archiviste
            Pal("d8a078", "b07c58", "8a4a28", "b46a3c", "f07a28", "c05818", "3a4058", "282c40", "4a5478", "6a4a30", "e8f060", "e8f060", "ffc828", "d89a10", "e8ecf4", "221a1e"),   // Tetsu : le chef de chantier
            Pal("f0c8a8", "cc9c80", "2a8a94", "4cbcc0", "3c5c9c", "2c4478", "f2a0b8", "cc7490", "f4ecdc", "8a5a38", "f4ecdc", "f4ecdc", "f27a9a", "c8803a", "fff0a0", "161e34"),   // Umi : la musicienne
            Pal("f0c4a4", "cc967a", "2a2430", "4c4458", "4a4460", "353048", "d8c8a0", "b09c70", "3a3448", "2a2230", "d8303c", "d8303c", "d8303c", "a01c2c", "ffffff", "181420"),   // Sora : celui qui a retrouvé son visage
        };

        static Dictionary<char, string> Pal(params string[] c)
        {
            const string keys = "sShHcCgGpbwy123k";
            var d = new Dictionary<char, string>();
            for (int i = 0; i < keys.Length; i++) d[keys[i]] = c[i];
            d['e'] = "241a2c"; d['W'] = "ffffff"; d['r'] = "e0485a"; d['a'] = "f2a08c";
            return d;
        }

        static string Flip(string row) { var r = row.ToCharArray(); System.Array.Reverse(r); return new string(r); }
        static string Full(string half) => half + Flip(half);

        static char[][] Cells(int who, int dir, int frame)
        {
            int b = Body[who], d = Mathf.Min(dir, 2);
            var r = new char[16][];
            for (int y = 0; y < 16; y++)
            {
                string row = y < 10 ? (d == 0 ? Full(HeadFront[y]) : d == 1 ? Full(HeadBack[y]) : HeadSide[y]) : d == 0 ? Full(BodyFront[b][y - 10]) : d == 1 ? Full(BodyBack[b][y - 10]) : BodySide[b][y - 10];
                r[y] = row.ToCharArray();
            }
            if (frame == 1 || frame == 3) Step(r, b, d, frame == 1);
            Detail(who, d, r);
            if (dir == 3) for (int y = 0; y < 16; y++) System.Array.Reverse(r[y]);
            return r;
        }

        /// <summary>Un pied levé, l'autre posé.</summary>
        static void Step(char[][] r, int b, int d, bool first)
        {
            string foot = b == 0 ? "...kkbbk" : b == 1 ? "...kbbbk" : "..kbbbbk", up = b == 0 ? "........" : b == 1 ? "....kkk." : "...kkkk.";
            if (d < 2)
            {
                r[15] = ((first ? up : foot) + Flip(first ? foot : up)).ToCharArray();
                if (b > 0) for (int x = first ? 4 : 9; x < (first ? 7 : 12); x++) r[14][x] = 'b';
                return;
            }
            if (b == 0) r[15] = (first ? "....kbbkbbk....." : "......kbbk......").ToCharArray();
            else { r[14] = (b == 1 ? "...kppkkppk....." : "..kpppkkpppk....").ToCharArray(); r[15] = (first ? (b == 1 ? "..kbbk..kbbk...." : ".kbbbk..kbbbk...") : (b == 1 ? "...kbbkkbbk....." : "..kbbbkkbbbk....")).ToCharArray(); }
        }

        /// <summary>Ce qui rend chacun unique. x de gauche à droite, y de haut en bas.</summary>
        static void Detail(int who, int d, char[][] r)
        {
            void R(int x, int y, int w, int h, char ch) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) if (i >= 0 && i < 16 && j >= 0 && j < 16) r[j][i] = ch; }
            void Two(int x, int y, int w, int h, char ch) { R(x, y, w, h, ch); R(16 - x - w, y, w, h, ch); } // des deux côtés
            void Row(int y, string s) { for (int i = 0; i < s.Length && i < 16; i++) if (s[i] != ' ') r[y][i] = s[i]; }
            // Les cheveux longs tombent sur les épaules
            void Long(int to)
            {
                if (d == 0) { Two(2, 8, 1, to - 8, 'h'); Two(1, 7, 1, to - 7, 'k'); Two(2, to, 1, 1, 'k'); }
                else if (d == 1) { for (int y = 8; y < to; y++) Row(y, y % 2 == 0 ? "  khhhhHHhhhhk  " : "  khhHhhhhHhhk  "); Row(to, "   kkkhhhhkkk   "); }
                else { R(9, 8, 4, to - 8, 'h'); R(11, 8, 1, to - 8, 'H'); R(13, 7, 1, to - 7, 'k'); R(8, 10, 1, to - 10, 'k'); R(9, to, 4, 1, 'k'); }
            }
            switch (who)
            {
                case 0: // Akari : deux chignons, un masque de renard sur le côté
                    if (d < 2) { Two(1, 1, 3, 3, 'h'); Two(1, 0, 3, 1, 'k'); Two(0, 1, 1, 3, 'k'); Two(2, 1, 1, 1, 'H'); Two(3, 3, 1, 1, 'r'); }
                    else { R(9, 0, 4, 1, 'k'); R(9, 1, 4, 2, 'h'); R(13, 1, 1, 2, 'k'); R(10, 1, 1, 1, 'H'); R(9, 3, 2, 1, 'r'); }
                    if (d == 0) { R(11, 3, 4, 4, 'W'); R(11, 2, 1, 1, 'W'); R(14, 2, 1, 1, 'W'); R(12, 4, 1, 1, 'k'); R(14, 4, 1, 1, 'k'); R(12, 6, 2, 1, 'r'); R(15, 3, 1, 4, 'k'); R(11, 7, 4, 1, 'k'); Two(3, 14, 5, 1, 'g'); Two(3, 13, 5, 1, 'g'); }
                    else { R(d == 1 ? 3 : 4, 13, d == 1 ? 10 : 6, 2, 'g'); if (d == 1) { R(1, 4, 2, 3, 'W'); R(0, 4, 1, 3, 'k'); } }
                    if (d == 0) Two(4, 8, 1, 1, 'a');
                    break;
                case 1: // Hoshin : barbe et longs cheveux de lumière, une lanterne sur le front
                    Long(12);
                    if (d == 0) { Row(9, "    hhhhhhhh    "); Row(10, "    kChhhhCk    "); Row(11, "     kChhCk     "); Two(4, 9, 1, 1, 'C'); R(7, 12, 2, 1, 'H'); R(7, 4, 2, 2, '3'); }
                    else if (d == 2) { R(3, 9, 5, 1, 'h'); R(4, 10, 3, 1, 'h'); R(4, 11, 2, 1, 'h'); R(2, 4, 1, 2, '3'); }
                    break;
                case 2: // Mumei : pas de visage, seulement une larme rouge
                    Long(13);
                    if (d == 0) { R(4, 6, 8, 4, 's'); Two(4, 5, 1, 4, 'h'); R(5, 5, 6, 1, 's'); Row(6, "    hsssssshh   "); Row(9, "    hsssssshh   "); R(11, 6, 1, 1, 'h'); R(10, 7, 1, 2, '2'); R(7, 2, 2, 1, 'y'); }
                    else if (d == 2) { R(3, 6, 5, 3, 's'); R(4, 7, 1, 2, '2'); }
                    if (d == 1) { R(7, 6, 2, 3, 'y'); R(6, 7, 4, 1, 'y'); }
                    break;
                case 3: // Kuro : capuche et masque de renard noir
                    if (d < 2) { Two(2, 0, 2, 1, 'k'); Two(2, 1, 3, 2, 'k'); Two(3, 1, 1, 2, d == 0 ? '2' : 'h'); }
                    else { R(5, 0, 2, 1, 'k'); R(5, 1, 3, 2, 'k'); R(6, 1, 1, 2, '2'); }
                    if (d == 0) { R(4, 5, 8, 5, '1'); Two(5, 7, 2, 1, '3'); Two(4, 6, 1, 1, '2'); R(7, 5, 2, 1, '2'); R(7, 9, 2, 1, '2'); Two(4, 9, 1, 1, 'k'); Row(10, "  kkyyyyyyyykk  "); Row(11, "   kyyyyyyyyk   "); R(10, 12, 2, 2, 'y'); }
                    else if (d == 2) { R(2, 5, 5, 4, '1'); R(1, 7, 1, 2, 'k'); R(3, 7, 2, 1, '3'); R(2, 5, 1, 1, '2'); R(5, 8, 1, 1, '2'); R(4, 9, 8, 1, 'y'); R(4, 10, 7, 1, 'y'); R(11, 10, 3, 1, 'y'); R(12, 11, 2, 2, 'y'); }
                    else { R(4, 9, 8, 2, 'y'); R(9, 11, 2, 3, 'y'); }
                    break;
                case 4: // Shiori : voile bordé d'or, lunettes, un livre contre elle
                    Long(13);
                    if (d == 0) { Row(4, "  khyyyyyyyyhk  "); Row(5, "  kykkkkkkkkyk  "); Row(6, "  kyksssssskyk  "); R(3, 7, 1, 2, 'y'); R(12, 7, 1, 2, 'y'); Row(7, "    yeWyyWey    "); Row(8, "    syyssyys    "); R(9, 11, 4, 4, 'k'); R(10, 11, 3, 3, '2'); R(10, 14, 3, 1, '1'); R(11, 12, 1, 1, 'y'); }
                    else if (d == 2) { R(4, 4, 5, 1, 'y'); R(8, 5, 1, 4, 'y'); R(3, 7, 1, 1, 'W'); R(5, 7, 2, 1, 'y'); R(2, 11, 4, 3, 'k'); R(2, 11, 3, 2, '2'); R(2, 13, 3, 1, '1'); }
                    else { Row(13, "   kyyyyyyyyk   "); R(7, 6, 2, 2, 'y'); }
                    break;
                case 5: // Yukime : très longs cheveux blancs, une fleur de givre
                    Long(14);
                    if (d == 0) { R(11, 3, 3, 3, '2'); R(12, 2, 1, 5, 'W'); R(10, 4, 5, 1, 'W'); R(12, 4, 1, 1, '3'); Two(4, 8, 1, 1, '2'); Two(6, 7, 1, 2, '3'); Two(3, 14, 2, 1, 'g'); R(7, 14, 2, 1, 'g'); }
                    else if (d == 2) { R(8, 3, 3, 3, '2'); R(9, 2, 1, 5, 'W'); R(7, 4, 5, 1, 'W'); R(9, 4, 1, 1, '3'); }
                    else { R(2, 4, 3, 1, 'W'); R(3, 3, 1, 3, 'W'); }
                    break;
                case 6: // Botan : une pousse sur la tête, une barbe de mousse
                    R(7, 0, 1, 2, 'G'); R(5, 0, 2, 1, '1'); R(8, 0, 3, 1, '1'); R(9, 1, 1, 1, 'g');
                    if (d == 0) { Row(8, "  khhsssssshhk  "); Row(9, "  khhhhhhhhhhk  "); Row(10, " kkhHhhhhhhHhkk "); Row(11, "kcckhhHhhHhhkcck"); Row(12, "kssckhhhhhhkcssk"); R(7, 9, 2, 1, 'S'); R(10, 11, 2, 2, '2'); R(11, 12, 1, 1, '3'); }
                    else if (d == 2) { R(3, 8, 6, 1, 'h'); R(2, 9, 8, 2, 'h'); R(3, 11, 5, 1, 'h'); R(4, 12, 3, 1, 'h'); R(2, 11, 1, 1, 'k'); R(4, 10, 2, 1, 'H'); R(5, 11, 1, 1, '2'); }
                    break;
                case 7: // Mikan : une corne, des cheveux en bataille, une peau de tigre
                    if (d < 2) { Two(2, 1, 2, 2, 'h'); Two(1, 2, 1, 2, 'k'); Two(2, 0, 1, 1, 'k'); Two(3, 1, 1, 1, 'k'); Two(5, 0, 1, 2, 'h'); Two(1, 5, 2, 2, 's'); Two(0, 5, 1, 2, 'k'); Two(1, 7, 1, 1, 'k'); }
                    else { R(11, 1, 3, 2, 'h'); R(13, 2, 1, 2, 'k'); R(9, 0, 2, 2, 'h'); R(8, 6, 2, 2, 's'); R(9, 7, 1, 1, 'S'); }
                    int cx = d == 2 ? 4 : 7;
                    R(cx - 1, 1, 1, 4, 'k'); R(cx + 2, 1, 1, 4, 'k'); R(cx, 0, 2, 1, 'k'); R(cx, 1, 2, 4, '1'); R(cx + 1, 2, 1, 3, 'y');
                    if (d == 0) { R(6, 9, 4, 1, 'k'); R(6, 9, 1, 1, 'W'); R(9, 9, 1, 1, 'W'); Two(4, 8, 1, 1, 'a'); R(5, 11, 1, 1, '2'); R(10, 12, 1, 1, '2'); R(8, 11, 1, 1, '2'); Two(2, 10, 3, 1, 's'); Two(2, 10, 1, 1, 'k'); }
                    else { R(6, 11, 1, 1, '2'); R(8, 12, 1, 1, '2'); R(8, 10, 1, 1, '2'); }
                    break;
                case 8: // Renji : mèche jaune, casque audio, veste de coursier
                    if (d < 2) { Two(1, 5, 2, 4, '2'); Two(0, 5, 1, 4, 'k'); Two(1, 4, 2, 1, 'k'); Two(1, 9, 2, 1, 'k'); Two(1, 6, 1, 2, '1'); Row(0, "    kkkkkkkk    "); Row(1, "   k22222222k   "); }
                    else { R(4, 0, 8, 1, 'k'); R(5, 1, 6, 1, '2'); R(8, 4, 4, 1, 'k'); R(8, 5, 3, 4, '2'); R(9, 6, 1, 2, '1'); R(8, 9, 3, 1, 'k'); }
                    if (d == 0) { R(5, 3, 3, 2, '3'); R(4, 4, 2, 2, '3'); Two(3, 12, 1, 1, '1'); R(3, 14, 1, 1, 'k'); }
                    else if (d == 2) { R(3, 4, 3, 2, '3'); R(2, 5, 1, 1, '3'); }
                    else { Row(11, " kcckkkkkkkkcck "); Row(12, " ksckrrWWrrkcsk "); Row(13, "  kgkrrrrrrkgk  "); } // son sac
                    break;
                case 9: // Aiko : visière de lumière, lignes bleues, antenne
                    if (d < 2) { Two(2, 4, 1, 5, 'k'); Two(1, 5, 1, 3, '1'); Two(0, 5, 1, 3, 'k'); Two(3, 9, 1, 1, 'h'); R(12, 0, 1, 5, 'k'); R(12, 0, 1, 1, '2'); }
                    else { R(9, 0, 1, 5, 'k'); R(9, 0, 1, 1, '2'); R(8, 5, 2, 3, '1'); R(8, 4, 2, 1, 'k'); R(10, 5, 1, 3, 'k'); }
                    if (d == 0) { Row(6, "  kh33333333hk  "); Row(7, "  kh31133113hk  "); Row(8, "  kh33333333hk  "); Two(5, 12, 1, 1, '1'); R(7, 11, 2, 2, '2'); Two(4, 14, 1, 1, '1'); }
                    else if (d == 2) { R(2, 6, 5, 3, '3'); R(2, 7, 3, 1, '1'); R(7, 11, 1, 2, '1'); }
                    else { R(7, 10, 2, 3, '1'); R(5, 12, 6, 1, '1'); }
                    break;
                case 10: // Tetsu : casque de chantier, grosse barbe rousse
                    if (d < 2) { Row(0, "     kkkkkk     "); Row(1, "   kk111111kk   "); Row(2, "  k1111331111k  "); Row(3, "  k1111331111k  "); Row(4, " k222222222222k "); if (d == 0) { Row(8, "  khhssSSsshhk  "); Row(9, "  khhhhhhhhhhk  "); Row(10, " kkhHhhhhhhHhkk "); Row(11, "kccwkhhHHhhkwcck"); R(7, 9, 2, 1, 'S'); } else { Row(11, "kcwwwwwwwwwwwwck"); } }
                    else { Row(0, "     kkkkkk     "); Row(1, "   kk111111kk   "); Row(2, "  k1113311111k  "); Row(3, "  k1113311111k  "); Row(4, "k2222222222222k "); R(3, 8, 5, 1, 'h'); R(2, 9, 7, 2, 'h'); R(3, 11, 4, 1, 'h'); R(1, 9, 1, 2, 'k'); R(2, 8, 1, 1, 's'); }
                    break;
                case 11: // Umi : une fleur dans les cheveux, un shamisen dans le dos
                    Long(12);
                    if (d == 0) { R(2, 3, 3, 3, '1'); R(3, 4, 1, 1, '3'); Two(4, 8, 1, 1, 'a'); R(14, 2, 1, 9, '2'); R(13, 2, 1, 1, '2'); R(13, 4, 1, 1, '2'); R(15, 2, 1, 9, 'k'); }
                    else if (d == 2) { R(7, 3, 3, 3, '1'); R(8, 4, 1, 1, '3'); R(12, 3, 1, 8, '2'); R(13, 3, 1, 8, 'k'); R(11, 11, 4, 3, '2'); R(12, 12, 2, 1, 'W'); R(15, 11, 1, 3, 'k'); R(11, 14, 4, 1, 'k'); }
                    else { for (int i = 0; i < 9; i++) R(12 - i, 2 + i, 1, 1, '2'); R(3, 10, 5, 4, 'k'); R(4, 10, 3, 3, 'W'); R(3, 11, 1, 1, '2'); R(5, 11, 1, 1, '2'); }
                    break;
                case 12: // Sora : l'écharpe rouge de Kurama, des mèches en désordre
                    if (d < 2) { Two(3, 1, 1, 1, 'h'); Two(3, 0, 2, 1, 'k'); R(7, 0, 3, 1, 'k'); }
                    if (d == 0) { R(6, 5, 1, 2, 'h'); R(9, 5, 1, 1, 'h'); Two(4, 8, 1, 1, 'a'); Row(10, "  kkyyyyyyyykk  "); Row(11, "   k2yyyyyy2k   "); R(10, 12, 2, 3, 'y'); R(10, 14, 2, 1, '2'); }
                    else if (d == 2) { R(4, 9, 8, 1, 'y'); R(4, 10, 7, 1, 'y'); R(11, 10, 3, 1, 'y'); R(12, 11, 2, 3, '2'); }
                    else { R(4, 9, 8, 2, 'y'); R(6, 11, 2, 4, 'y'); R(6, 14, 2, 1, '2'); }
                    break;
            }
        }

        public static int IndexOf(string name) => System.Array.IndexOf(Names, name);

        public static Texture2D Sheet(int who)
        {
            if (sheets[who] != null) return sheets[who];
            var c = new PixelCanvas(64, 80);
            var pal = Colors[who];
            for (int r = 0; r < 5; r++)
                for (int d = 0; d < 4; d++)
                {
                    var cells = Cells(who, d, r == 4 ? 1 : r);
                    for (int y = 0; y < 16; y++)
                        for (int x = 0; x < 16; x++)
                            if (pal.TryGetValue(cells[y][x], out var hex)) c.Set(d * 16 + x, 80 - r * 16 - 1 - y, PixelCanvas.Hex(hex));
                }
            return sheets[who] = c.ToSprite(Names[who], Vector2.zero).texture;
        }
    }
}
