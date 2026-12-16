using System;
using System.Collections.Generic;
using UnityEngine;

namespace Village
{
    /// <summary>
    /// Les maisons japonaises du village, dessinées par le jeu : toits de tuiles recourbés, murs d'enduit ou de bois,
    /// fenêtres de papier, rideaux noren. Les réglages de chaque maison sont dans Specs.
    /// </summary>
    public static class HouseArt
    {
        enum Wall { Enduit, Bois, Pierre }
        enum Roof { Tuiles, Bardeaux, Chaume }

        class Spec
        {
            public int cells = 3;
            public bool tall;                      // un étage
            public Wall wall;
            public Roof roof;
            public string[] tiles;                 // toit : contour, sombre, normal, clair
            public string noren, emblem = "f3ead2";
            public bool lamps, shop, inn, museum;
        }

        static readonly Dictionary<BuildingId, Spec> Specs = new Dictionary<BuildingId, Spec>
        {
            { BuildingId.Maison, new Spec { tiles = new[] { "26324a", "3a4d6c", "516a90", "7d9abd" }, noren = "34507c" } },
            { BuildingId.MaisonOrange, new Spec { tiles = new[] { "7a3018", "b04e26", "db7236", "f7a65c" }, noren = "3f7a5a" } },
            { BuildingId.MaisonRouge, new Spec { tiles = new[] { "5c1a24", "8f2a34", "bd4046", "e57a6c" }, noren = "8a3044" } },
            { BuildingId.MaisonBois, new Spec { wall = Wall.Bois, roof = Roof.Chaume, tiles = new[] { "5e4420", "94713a", "bf9850", "e2c47e" }, noren = "b5653a" } },
            { BuildingId.MaisonPierre, new Spec { wall = Wall.Pierre, roof = Roof.Bardeaux, tiles = new[] { "2a3c34", "40594a", "5b7c62", "8fae86" }, noren = "5a4a7a" } },
            { BuildingId.GrandeMaison, new Spec { cells = 4, tall = true, tiles = new[] { "33264c", "4b3a70", "6b5598", "9d88c6" }, noren = "a33f52", lamps = true } },
            { BuildingId.Echoppe, new Spec { wall = Wall.Bois, tiles = new[] { "5c1a24", "8f2a34", "c24a3e", "ee8a66" }, noren = "c0392b", lamps = true, shop = true } },
            { BuildingId.Auberge, new Spec { tall = true, wall = Wall.Bois, tiles = new[] { "1f3f3c", "2f5f58", "478478", "7fb8a4" }, noren = "2f5f7a", lamps = true, inn = true } },
            { BuildingId.Musee, new Spec { cells = 4, tiles = new[] { "1f2c44", "2f4466", "45628c", "7494bc" }, noren = "7a2f3a", museum = true } },
        };

        static readonly Dictionary<BuildingId, Sprite> cache = new Dictionary<BuildingId, Sprite>();
        static readonly Color32 Ink = PixelCanvas.Hex("1b1626");
        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        /// <summary>L'image d'une maison, ou null si ce bâtiment n'est pas dessiné ici.</summary>
        public static Sprite Building(BuildingId id)
        {
            if (!Specs.TryGetValue(id, out var spec)) return null;
            if (cache.TryGetValue(id, out var s) && s != null) return s;
            return cache[id] = Draw(spec).ToSprite(BuildingDatabase.Get(id).name, new Vector2(0.5f, 0.02f));
        }

        static int Hash(int x, int y) { unchecked { int h = x * 374761393 + y * 668265263; h = (h ^ (h >> 13)) * 1274126177; return (h ^ (h >> 16)) & 0x7fffffff; } }

        static PixelCanvas Draw(Spec s)
        {
            int W = s.cells * 16 + 8, mid = W / 2;
            const int floor = 1, wallTop = 23;
            int H2 = s.tall ? 74 : 56;
            var c = new PixelCanvas(W, H2);
            int x0 = 6, x1 = W - 6;

            // ---- Soubassement de pierre et marche devant la porte
            for (int x = x0 - 1; x < x1 + 1; x++)
                for (int y = floor; y < floor + 4; y++)
                    c.Set(x, y, H((x + (y / 2) * 3) % 6 == 0 || y == floor ? "5d5866" : y % 2 == 0 ? "a39eab" : "827d8c"));

            Walls(c, s, x0, x1, floor + 4, wallTop);
            // Ombre du toit sur le mur
            for (int x = x0; x < x1; x++)
                for (int y = wallTop - 3; y < wallTop; y++) c.Set(x, y, Color.Lerp(c.Get(x, y), Ink, 0.38f));

            // ---- Fenêtres de papier (en face des lumières de nuit, à 12 pixels du centre)
            foreach (int side in new[] { -1, 1 })
            {
                int wx = mid + side * (s.cells == 4 ? 19 : 15) - 4;
                if (s.shop) ShopWindow(c, wx, side); else Window(c, wx, 9, 8, 9);
                if (s.cells == 4 && !s.museum) c.Rect(wx - 1, 6, 10, 2, H("6a4630")).Rect(wx, 8, 2, 2, H("e58aae")).Rect(wx + 3, 8, 2, 2, H("6fa34a")).Rect(wx + 6, 8, 2, 2, H("f3d06a"));
            }

            // ---- Porte et noren
            int dw = s.museum ? 16 : 13, dx = mid - dw / 2;
            c.Rect(dx - 2, floor + 2, dw + 4, 18, H("4a2f20")).Rect(dx - 2, floor + 19, dw + 4, 1, H("8a6040"));
            c.Rect(dx, floor + 2, dw, 16, H("1d141c"));
            c.Rect(dx, floor + 2, 3, 15, H("e9dcb8")).Rect(dx + dw - 3, floor + 2, 3, 15, H("cfc09a"));
            for (int y = floor + 5; y < floor + 17; y += 4) c.Rect(dx, y, 3, 1, H("7a5236")).Rect(dx + dw - 3, y, 3, 1, H("7a5236"));
            c.Rect(dx - 1, floor, dw + 2, 2, H("c0b9c6")).Rect(dx - 1, floor, dw + 2, 1, H("77717f"));
            Color32 cloth = H(s.noren), clothL = Color.Lerp(cloth, Color.white, 0.22f), clothD = Color.Lerp(cloth, Color.black, 0.3f);
            for (int x = 0; x < dw; x++)
            {
                bool slit = x == dw / 3 || x == dw * 2 / 3;
                int drop = 8 - (x % 4 == 0 ? 1 : 0);
                for (int y = 0; y < drop; y++) if (!slit || y < 2) c.Set(dx + x, floor + 17 - y, y == 0 ? clothD : x % 4 == 1 ? clothL : cloth);
            }
            c.Ellipse(mid + (dw % 2 == 0 ? 0f : -0.5f) + 0.5f, floor + 13.5f, 2f, 2f, H(s.emblem));

            // ---- Toit, étage
            if (s.tall)
            {
                RoofShape(c, s, 0, W, wallTop - 3, 15, 5);
                int ux0 = x0 + 6, ux1 = x1 - 6, uy = wallTop + 10;
                Walls(c, s, ux0, ux1, uy, uy + 13);
                for (int x = ux0; x < ux1; x++) c.Set(x, uy + 12, Color.Lerp(c.Get(x, uy + 12), Ink, 0.4f));
                for (int wx = ux0 + 4; wx + 7 <= ux1 - 3; wx += 11) Window(c, wx, uy + 2, 8, 8);
                c.Rect(ux0 - 2, uy, ux1 - ux0 + 4, 2, H("8a3a30")).Rect(ux0 - 2, uy + 1, ux1 - ux0 + 4, 1, H("b5584a"));
                for (int x = ux0 - 2; x < ux1 + 2; x += 4) c.Rect(x, uy - 1, 1, 4, H("8a3a30"));
                RoofShape(c, s, 4, W - 4, uy + 11, 24, 10);
            }
            else RoofShape(c, s, 0, W, wallTop - 3, 30, 12);

            // ---- Petits détails
            if (s.lamps) foreach (int side in new[] { -1, 1 }) Lamp(c, mid + side * (dw / 2 + 4) - 2, floor + 9);
            if (s.shop) Sign(c, mid, wallTop + 9, "c0392b", true);
            if (s.inn) Sign(c, mid, wallTop + 1, "2f5f7a", false);
            if (s.museum) Sign(c, mid, wallTop + 10, "7a5a22", false);
            if (!s.shop && !s.museum)
            {
                // Pot de fleurs près de la porte
                int px = mid + dw / 2 + (s.lamps ? 9 : 3);
                c.Rect(px, floor, 5, 4, H("b5613a")).Rect(px, floor + 3, 5, 1, H("dc8a5a")).Rect(px, floor + 4, 5, 3, H("4f8a3a")).Rect(px + 1, floor + 6, 1, 2, H("f3a0bc")).Rect(px + 3, floor + 5, 1, 2, H("ffd35a")).Rect(px + 2, floor + 7, 1, 1, H("7cc35a"));
            }
            return c.Outline(Ink);
        }

        static void Walls(PixelCanvas c, Spec s, int x0, int x1, int y0, int y1)
        {
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    Color32 col;
                    switch (s.wall)
                    {
                        case Wall.Bois: col = H((x - x0) % 5 == 4 ? "6a4328" : Hash(x / 5, y) % 7 == 0 ? "a06a40" : (x - x0) % 5 == 0 ? "c48a58" : "ae7848"); break;
                        case Wall.Pierre:
                            int row = (y - y0) / 4, off = row % 2 * 4;
                            bool joint = (y - y0) % 4 == 0 || (x + off) % 8 == 0;
                            col = H(joint ? "6a6470" : Hash((x + off) / 8, row) % 3 == 0 ? "b0a9b2" : (y - y0) % 4 == 3 ? "c9c3c8" : "9c95a0");
                            break;
                        default: col = H(Hash(x, y) % 19 == 0 ? "e6d6b2" : x > x1 - 5 ? "e0cfa8" : "f4e8ca"); break;
                    }
                    c.Set(x, y, col);
                }
            if (s.wall == Wall.Enduit) c.Rect(x0, y0, x1 - x0, 4, H("8a5f3e")).Rect(x0, y0 + 3, x1 - x0, 1, H("a97a50")); // lambris
            // Poteaux et poutre
            foreach (int x in new[] { x0, x1 - 3 }) c.Rect(x, y0, 3, y1 - y0, H("6a4630")).Rect(x, y0, 1, y1 - y0, H("8f6444"));
            c.Rect(x0, y1 - 4, x1 - x0, 2, H("6a4630")).Rect(x0, y1 - 3, x1 - x0, 1, H("8f6444"));
        }

        static void Window(PixelCanvas c, int x, int y, int w, int h)
        {
            c.Rect(x - 1, y - 1, w + 2, h + 2, H("4a2f20")).Rect(x, y, w, h, H("ffe9b8")).Rect(x, y + h - 3, w, 3, H("fff8e0"));
            c.Rect(x + w / 2, y, 1, h, H("9a6a44")).Rect(x, y + h / 2, w, 1, H("9a6a44")).Rect(x - 2, y - 2, w + 4, 1, H("8f6444"));
        }

        static void ShopWindow(PixelCanvas c, int x, int side)
        {
            // Grande ouverture avec un comptoir et des bols
            c.Rect(x - 2, 7, 11, 11, H("4a2f20")).Rect(x - 1, 9, 9, 8, H("ffcf80")).Rect(x - 1, 14, 9, 3, H("fff0bc"));
            c.Rect(x - 3, 6, 13, 2, H("c48a58")).Rect(x - 3, 5, 13, 1, H("7a5236"));
            c.Rect(x + (side < 0 ? 0 : 3), 8, 4, 2, H("c0392b")).Rect(x + (side < 0 ? 0 : 3), 10, 4, 1, H("fff6e0"));
        }

        static void Lamp(PixelCanvas c, int x, int y) =>
            c.Rect(x + 1, y + 7, 2, 1, H("3a2618")).Rect(x, y + 1, 4, 6, H("e0503a")).Rect(x + 1, y + 2, 2, 4, H("ffb45a")).Rect(x + 1, y, 2, 1, H("3a2618"));

        static void Sign(PixelCanvas c, int mid, int y, string color, bool bowl)
        {
            c.Rect(mid - 10, y, 20, 9, H("4a2f20")).Rect(mid - 9, y + 1, 18, 7, H("f6ecd0"));
            if (bowl)
                c.Rect(mid - 5, y + 2, 10, 2, H(color)).Rect(mid - 4, y + 1, 8, 1, H(color)).Rect(mid - 5, y + 4, 10, 1, H("ffd88a")).Rect(mid - 2, y + 5, 1, 2, H("c9b8a8")).Rect(mid + 1, y + 5, 1, 2, H("c9b8a8")).Rect(mid + 3, y + 4, 1, 4, H("7a5236"));
            else
                c.Rect(mid - 6, y + 4, 4, 1, H(color)).Rect(mid - 5, y + 2, 1, 5, H(color)).Rect(mid - 1, y + 2, 1, 5, H(color)).Rect(mid - 1, y + 6, 3, 1, H(color)).Rect(mid + 1, y + 2, 1, 5, H(color)).Rect(mid + 4, y + 2, 3, 1, H(color)).Rect(mid + 5, y + 2, 1, 5, H(color)).Rect(mid + 4, y + 5, 3, 1, H(color));
        }

        /// <summary>Un pan de toit vu de face : large en bas, étroit en haut, avec les coins qui remontent.</summary>
        static void RoofShape(PixelCanvas c, Spec s, int left, int right, int y0, int height, int inset)
        {
            Color32 edge = H(s.tiles[0]), dark = H(s.tiles[1]), mid = H(s.tiles[2]), light = H(s.tiles[3]);
            float center = (left + right - 1) / 2f, half = (right - left) / 2f;
            for (int k = 0; k < height; k++)
            {
                float t = k / (float)(height - 1);
                float w = half - inset * Mathf.Pow(t, 0.75f);       // bords un peu creusés
                for (int x = left; x < right; x++)
                {
                    float d = Mathf.Abs(x - center);
                    if (d > w) continue;
                    // Les coins du bas remontent
                    int lift = Mathf.RoundToInt(Mathf.Max(0f, (d / half - 0.62f) / 0.38f) * Mathf.Max(0f, (d / half - 0.62f) / 0.38f) * 5f * (1f - t));
                    int y = y0 + k + lift;
                    Color32 col;
                    if (k < 3) col = k == 0 ? edge : k == 1 ? (x % 4 == 0 ? dark : light) : mid;           // avant-toit : bouts de tuiles
                    else if (k >= height - 4) col = k == height - 1 ? light : k == height - 4 ? edge : mid; // faîtage
                    else if (s.roof == Roof.Chaume)
                    {
                        int n = Hash(x, k / 3) % 5;
                        col = (k + Hash(x, 3) % 2) % 8 == 0 ? edge : n == 0 ? light : n == 1 ? dark : mid;
                    }
                    else if (s.roof == Roof.Bardeaux)
                    {
                        int row = k / 4;
                        col = k % 4 == 0 ? edge : (x + row * 3) % 6 == 0 ? dark : Hash((x + row * 3) / 6, row) % 4 == 0 ? light : k % 4 == 3 ? light : mid;
                    }
                    else
                    {
                        // Tuiles rondes : colonnes claires et sombres, rangs décalés
                        int row = k / 5, col4 = (x + (row % 2) * 2) % 4;
                        col = k % 5 == 0 ? edge : col4 == 0 ? dark : col4 == 1 ? light : mid;
                        if (k % 5 == 1 && col4 != 0) col = dark;
                    }
                    if (x > center + half * 0.45f && k >= 3 && k < height - 4) col = Color.Lerp(col, edge, 0.28f); // côté à l'ombre
                    c.Set(x, y, col);
                    if (k == 0 && lift > 0) for (int q = 1; q <= 1; q++) c.Set(x, y - q, edge);
                }
            }
            // Tuiles faîtières aux deux bouts
            int top = y0 + height - 4, rw = Mathf.RoundToInt(half - inset);
            foreach (int side in new[] { -1, 1 })
            {
                int x = Mathf.RoundToInt(center + side * rw) - 1;
                c.Rect(x - 1, top - 1, 4, 6, edge).Rect(x, top, 2, 4, light).Rect(x, top + 5, 2, 1, H("e0b860"));
            }
        }
    }
}
