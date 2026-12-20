using System.Collections.Generic;
using UnityEngine;

namespace Village.Building
{
    /// <summary>
    /// La forge de Genzo, dessinée en code et animée (quatre images) :
    /// un socle de pierre, un toit de tuiles bleu ardoise aux coins relevés, une cheminée de briques qui rougeoie,
    /// à droite le four ouvert avec son feu, à gauche la porte avec un rideau noren (un marteau blanc dessus),
    /// devant l'enclume et son marteau, le bac d'eau pour tremper les lames, un râtelier d'épées et des lingots.
    /// Des étincelles sautent du four.
    /// </summary>
    public static class ForgeArt
    {
        public const int Frames = 4;
        const int W = 52, H = 68;
        const int Lift = 8; // le bâtiment est surélevé : la place devant reste pour l'enclume et le bac
        static int oy;
        static readonly Dictionary<int, Sprite> cache = new Dictionary<int, Sprite>();
        static Color32 X(string hex) => PixelCanvas.Hex(hex);

        static readonly Color32 Ink = X("221820");
        // Pierre, bois, plâtre, tuiles, briques, fer, eau, tissu
        static readonly Color32 Stone0 = X("5a5666"), Stone1 = X("7c7888"), Stone2 = X("a6a2b2"), Stone3 = X("c8c4d2");
        static readonly Color32 Wood0 = X("3e2618"), Wood1 = X("5e3c26"), Wood2 = X("845636"), Wood3 = X("a8744a");
        static readonly Color32 Plaster0 = X("c8bca8"), Plaster1 = X("e6dcc8"), Plaster2 = X("f6f0e2");
        static readonly Color32 Tile0 = X("262e44"), Tile1 = X("36425e"), Tile2 = X("4c5c80"), Tile3 = X("7084aa");
        static readonly Color32 Brick0 = X("5e2a22"), Brick1 = X("8a3e30"), Brick2 = X("b05a42");
        static readonly Color32 Iron0 = X("23232c"), Iron1 = X("3c3c48"), Iron2 = X("62626e"), Iron3 = X("9a9aa8");
        static readonly Color32 Water0 = X("2a5e88"), Water1 = X("4a90c0"), Water2 = X("8ccbe8");
        static readonly Color32 Cloth0 = X("1e2a5a"), Cloth1 = X("2e3e7a"), Cloth2 = X("4a5a9a");
        static readonly Color32 Fire0 = X("b0281a"), Fire1 = X("e85a24"), Fire2 = X("ffa43a"), Fire3 = X("ffe27a"), Fire4 = X("fffbe0");
        static readonly Color32 Gold = X("ffd060"), GoldDark = X("c89430");

        public static Sprite Frame(int f)
        {
            f = ((f % Frames) + Frames) % Frames;
            if (cache.TryGetValue(f, out var s) && s != null) return s;
            return cache[f] = Draw(f).ToSprite("Forge", new Vector2(0.5f, 0.02f));
        }

        static void Px(PixelCanvas c, int x, int y, Color32 col) => c.Set(x, y + oy, col);

        static PixelCanvas Draw(int f)
        {
            var c = new PixelCanvas(W, H);
            oy = Lift;

            // ---- Le sol de terre battue devant la forge
            for (int y = -Lift; y < 0; y++)
                for (int x = 1; x < 51; x++)
                    if ((x + y * 3) % 11 != 0 || y > -2) Px(c, x, y, y == -1 ? X("6a5038") : (x * 7 + y * 5) % 9 == 0 ? X("9a7a58") : X("86684a"));

            // ---- Le socle de pierre (des blocs en quinconce)
            for (int y = 0; y < 6; y++)
                for (int x = 5; x < 47; x++)
                {
                    int row = y / 3, bx = (x + row * 4) % 8;
                    bool joint = y % 3 == 2 || bx == 0;
                    Px(c, x, y, joint ? Stone0 : y % 3 == 1 && bx < 3 ? Stone3 : bx > 5 ? Stone1 : Stone2);
                }

            // ---- Les murs : à gauche le plâtre et les poutres, à droite le four ouvert
            for (int y = 6; y < 30; y++)
                for (int x = 8; x < 44; x++)
                    Px(c, x, y, x < 24 ? (y > 26 ? Plaster0 : x == 9 || y % 8 == 0 ? Plaster0 : Plaster1) : Wood0);
            // poutres et poteaux
            foreach (int x in new[] { 8, 23, 24, 43 }) for (int y = 6; y < 30; y++) Px(c, x, y, x == 23 || x == 43 ? Wood0 : Wood1);
            for (int x = 8; x < 44; x++) { Px(c, x, 29, Wood0); Px(c, x, 28, Wood2); Px(c, x, 27, Wood1); }
            for (int x = 8; x < 24; x++) Px(c, x, 17, Wood1);
            // fenêtre à barreaux, en haut à gauche
            for (int y = 20; y < 25; y++) for (int x = 11; x < 16; x++) Px(c, x, y, (x % 2 == 0) ? Wood1 : X("ffcf7a"));
            for (int x = 10; x < 17; x++) { Px(c, x, 19, Wood1); Px(c, x, 25, Wood1); }

            // ---- La porte et le noren (rideau indigo, un marteau blanc)
            for (int y = 6; y < 16; y++) for (int x = 15; x < 22; x++) Px(c, x, y, X("1a1218"));
            for (int y = 9; y < 17; y++)
                for (int x = 14; x < 23; x++)
                {
                    if (y < 12 && (x == 17 || x == 20)) continue; // les fentes du rideau
                    Px(c, x, y, y == 16 ? Cloth0 : x == 14 ? Cloth0 : (x + y) % 5 == 0 ? Cloth2 : Cloth1);
                }
            // le marteau blanc sur le rideau
            for (int x = 16; x < 21; x++) Px(c, x, 14, Plaster2);
            for (int y = 12; y < 15; y++) Px(c, 18, y, Plaster2);
            
            // ---- Le four (briques) et sa bouche de feu, sous l'auvent ouvert
            for (int y = 6; y < 24; y++)
                for (int x = 26; x < 41; x++)
                {
                    bool joint = y % 3 == 0 || (x + (y / 3 % 2) * 2) % 4 == 0;
                    Px(c, x, y, joint ? Brick0 : x < 28 ? Brick1 : (x + y) % 7 == 0 ? Brick1 : Brick2);
                }
            // la bouche voûtée, le feu qui danse
            for (int y = 7; y < 17; y++)
                for (int x = 29; x < 38; x++)
                {
                    float dx = (x - 33f) / 4.6f, dy = (y - 10f) / 7f;
                    if (y > 12 && dx * dx + (y - 12f) * (y - 12f) / 20f > 1f) continue;
                    float heat = 1f - (y - 7f) / 10f + Mathf.Sin(x * 1.7f + f * 1.9f) * 0.18f + ((x + f) % 3 == 0 ? 0.08f : 0f);
                    Px(c, x, y, heat > 0.95f ? Fire4 : heat > 0.75f ? Fire3 : heat > 0.5f ? Fire2 : heat > 0.28f ? Fire1 : Fire0);
                }
            for (int x = 29; x < 38; x++) Px(c, x, 7, Wood0); // les braises
            for (int i = 0; i < 4; i++) Px(c, 30 + i * 2 + f % 2, 7, (i + f) % 2 == 0 ? Fire2 : Fire1);
            // la lueur sur les poteaux
            for (int y = 8; y < 22; y += 2) { Px(c, 25, y, (y + f) % 4 == 0 ? Fire1 : Brick0); Px(c, 41, y, (y + f) % 4 == 2 ? Fire1 : Wood0); }
            // le soufflet de cuir à côté du four
            for (int y = 18; y < 23; y++) for (int x = 36; x < 41; x++) Px(c, x, y, (x + y) % 3 == 0 ? Wood1 : Wood2);
            for (int x = 35; x < 42; x++) Px(c, x, 23, Wood0);

            // ---- Le toit de tuiles : une avancée qui s'élargit, les coins relevés
            for (int y = 30; y < 47; y++)
            {
                int k = y - 30;
                int half = 26 - k * 11 / 16;
                int lift = k < 2 ? 2 - k : 0; // les coins relevés
                for (int x = 26 - half - lift; x < 26 + half + lift; x++)
                {
                    if (x < 0 || x >= W) continue;
                    bool ridge = (x - (26 - half)) % 4 == 0; // les rangs de tuiles rondes
                    bool row = (y - 30) % 4 == 3;
                    Color32 col = row ? Tile0 : ridge ? Tile1 : (x < 26 ? Tile2 : Tile3);
                    if (x == 26 - half - lift || x == 26 + half + lift - 1) col = Tile0;
                    Px(c, x, y, col);
                }
            }
            // le bord du toit (une ligne claire), les tuiles du bout
            for (int x = 0; x < W; x++) { Px(c, x, 30, Tile0); if (x > 0 && x < W - 1) Px(c, x, 31, Tile3); }
            for (int x = 0; x < W; x += 4) Px(c, x, 30, Stone3);
            // la crête et ses deux ornements (onigawara)
            for (int x = 13; x < 39; x++) { Px(c, x, 47, Tile0); Px(c, x, 48, Tile2); Px(c, x, 49, Tile0); }
            foreach (int x0 in new[] { 11, 37 })
                for (int y = 47; y < 53; y++) for (int x = x0; x < x0 + 4; x++)
                    Px(c, x, y, y == 52 || x == x0 || x == x0 + 3 ? Tile0 : y > 50 ? Tile3 : Tile2);

            // ---- La cheminée de briques : elle rougeoie en haut
            for (int y = 38; y < 58; y++)
                for (int x = 31; x < 37; x++)
                {
                    bool joint = y % 3 == 0 || (x + (y / 3 % 2) * 2) % 4 == 0;
                    Px(c, x, y, x == 31 || x == 36 ? Brick0 : joint ? Brick0 : Brick2);
                }
            for (int x = 30; x < 38; x++) { Px(c, x, 57, Stone1); Px(c, x, 58, Stone2); }
            for (int x = 32; x < 36; x++) Px(c, x, 59, (x + f) % 2 == 0 ? Fire2 : Fire1);

            // ---- Une lanterne de papier au coin du toit
            for (int y = 23; y < 29; y++) for (int x = 3; x < 8; x++)
                Px(c, x, y, y == 23 || y == 28 ? Wood0 : (x == 3 || x == 7) ? X("c84a30") : X("f06a40"));
            Px(c, 5, 29, Wood0); Px(c, 5, 30, Wood0);
            for (int y = 24; y < 28; y++) Px(c, 5, y, X("ffb070"));

            // ---- Les étincelles qui sautent du four (elles changent à chaque image)
            int[][] sparks = { new[] { 33, 19, 38, 22, 30, 24 }, new[] { 35, 21, 31, 25, 39, 19 }, new[] { 32, 23, 37, 26, 34, 18 }, new[] { 36, 24, 29, 21, 33, 27 } };
            var sp = sparks[f];
            for (int i = 0; i < sp.Length; i += 2) { Px(c, sp[i], sp[i + 1], i == 0 ? Fire4 : Fire3); if (i == 0) Px(c, sp[i], sp[i + 1] - 1, Fire2); }

            // le râtelier d'épées contre le mur, près de la porte
            for (int x = 9; x < 14; x++) { Px(c, x, 6, Wood0); Px(c, x, 13, Wood1); }
            foreach (int x in new[] { 10, 12 }) for (int y = 7; y < 16; y++) Px(c, x, y, y > 13 ? Wood1 : y == 13 ? GoldDark : Iron3);

            oy = 0;
            // ---- Devant, sur la terre battue : l'enclume (à gauche), le bac d'eau (à droite), les lingots
            // la souche
            for (int y = 0; y < 3; y++) for (int x = 3; x < 10; x++) Px(c, x, y, x == 3 ? Wood0 : x == 9 ? Wood1 : y == 2 ? Wood3 : (x + y) % 3 == 0 ? Wood1 : Wood2);
            // l'enclume : pied, taille, table et bigorne (la pointe)
            for (int x = 4; x < 9; x++) Px(c, x, 3, Iron0);
            for (int x = 5; x < 8; x++) Px(c, x, 4, Iron1);
            for (int x = 1; x < 11; x++) { Px(c, x, 5, x == 1 ? Iron0 : Iron1); Px(c, x, 6, x < 3 ? Iron2 : Iron3); }
            for (int x = 11; x < 14; x++) Px(c, x, 6, x == 13 ? Iron1 : Iron2);
            Px(c, 11, 5, Iron0);
            // la lame encore rouge posée sur la table
            for (int x = 3; x < 10; x++) Px(c, x, 7, x < 5 ? Iron2 : (x + f) % 2 == 0 ? Fire3 : Fire2);
            // le marteau appuyé contre la souche
            for (int y = 0; y < 3; y++) Px(c, 15, y, Wood2);
            for (int x = 14; x < 17; x++) { Px(c, x, 3, Iron1); Px(c, x, 4, Iron3); }
            // le bac d'eau, avec ses cercles de fer
            for (int y = 0; y < 8; y++) for (int x = 41; x < 51; x++)
                Px(c, x, y, y == 1 || y == 5 ? Iron1 : x == 41 ? Wood0 : x == 50 ? Wood1 : (x % 2 == 0 ? Wood2 : Wood3));
            for (int x = 41; x < 51; x++) Px(c, x, 8, Wood1);
            for (int x = 42; x < 50; x++) Px(c, x, 8, (x + f) % 4 == 0 ? Water2 : Water1);
            // la vapeur qui monte du bac
            int st = f % 2;
            Px(c, 45 + st, 10, Plaster1); Px(c, 46 - st, 12, Plaster2); Px(c, 45 + st, 14, Plaster1);
            // les lingots empilés près du four
            foreach (var (x0, y0, gold) in new[] { (24, 0, false), (29, 0, true), (34, 0, false), (26, 2, true), (31, 2, false) })
                for (int x = x0; x < x0 + 4; x++) { Px(c, x, y0, gold ? GoldDark : Iron1); Px(c, x, y0 + 1, gold ? Gold : Iron3); }

            return c.Outline(Ink);
        }
    }
}
