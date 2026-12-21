using System;
using System.Collections.Generic;
using UnityEngine;

namespace Village.Decor
{
    /// <summary>
    /// Les dessins des grandes cités (voir Cities) : remparts, tours d'angle, portes, pavés, le monument de chaque cité,
    /// et ce qu'amène la guerre (tentes, canons, barricades, étendards).
    /// Quatre styles : 0 fer (Tetsugane), 1 sable (Hoshizuna), 2 jungle (Midoriya), 3 neige (Shirotaki).
    /// </summary>
    public static class CityArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        static Color32 H(string hex) => PixelCanvas.Hex(hex);
        static readonly Color32 Ink = H("1e1620");

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }

        /// <summary>Les couleurs d'une cité : pierre (3), mur (3), toit (3), bois, accent.</summary>
        class Pal
        {
            public Color32 sD, s, sL, wD, w, wL, rD, r, rL, wood, accent;
            public bool snow, moss;
        }

        static Pal Of(int kind)
        {
            switch (kind)
            {
                case 0: return new Pal { sD = H("2c2a30"), s = H("45424a"), sL = H("66626c"), wD = H("2a2228"), w = H("3c3238"), wL = H("54464e"), rD = H("5a1e18"), r = H("8a2e22"), rL = H("b84a32"), wood = H("3a2a22"), accent = H("ff7a2a") };
                case 1: return new Pal { sD = H("9a7448"), s = H("c49a62"), sL = H("e0c08a"), wD = H("d8c29a"), w = H("efdcb4"), wL = H("fbf0d4"), rD = H("8a3a22"), r = H("b85a32"), rL = H("e0864a"), wood = H("7a4c2c"), accent = H("3a8ad0") };
                case 2: return new Pal { sD = H("3e4a3a"), s = H("5e6a52"), sL = H("85917a"), wD = H("6a4a2c"), w = H("8a6438"), wL = H("aa844c"), rD = H("2a4a22"), r = H("3e6e2e"), rL = H("62984a"), wood = H("5a3a22"), accent = H("ffcf5a"), moss = true };
                default: return new Pal { sD = H("5a6070"), s = H("848a9a"), sL = H("aeb4c2"), wD = H("cfd4dc"), w = H("eef2f6"), wL = H("ffffff"), rD = H("22324e"), r = H("34507a"), rL = H("5a7eaa"), wood = H("5a3c2a"), accent = H("c8402e"), snow = true };
            }
        }

        /// <summary>Un soubassement de pierres taillées (ishigaki), de x à x+w, de y à y+h, légèrement en pente.</summary>
        static void Stones(PixelCanvas c, int x, int y, int w, int h, Pal p, int seed)
        {
            for (int j = 0; j < h; j++)
            {
                int inset = (h - 1 - j) / 6;
                c.Rect(x + inset, y + j, w - inset * 2, 1, j % 5 == 0 ? p.sD : p.s);
                if (j % 5 == 4) c.Rect(x + inset, y + j, w - inset * 2, 1, p.sL);
                if (j % 5 == 0) for (int i = x + inset + ((j / 5 + seed) % 2) * 4; i < x + w - inset; i += 8) c.Rect(i, y + j, 1, 5, p.sD);
            }
            if (p.moss) for (int i = 0; i < w; i += 3) c.Rect(x + i, y + h - 1 - (i * 7 + seed) % 4, 2, 1 + (i * 3) % 3, H("5e8a3a"));
        }

        /// <summary>Un toit de tuiles vu de face, de largeur w, avec la neige ou la mousse.</summary>
        static void Tiles(PixelCanvas c, int x, int y, int w, int rows, Pal p)
        {
            for (int r = 0; r < rows; r++)
            {
                int cut = r / 2;
                c.Rect(x - 2 + cut, y + r, w + 4 - cut * 2, 1, r == 0 ? p.rD : r % 2 == 0 ? p.r : p.rL);
            }
            for (int i = x; i < x + w; i += 4) c.Rect(i, y, 1, Mathf.Max(1, rows - 2), p.rD);
            if (p.snow) c.Rect(x - 1, y + rows - 2, w + 2, 2, H("ffffff")).Rect(x + 2, y + rows - 3, w - 4, 1, H("e4eef8"));
        }

        // ------------------------------------------------------------------ Les remparts

        /// <summary>Un morceau de rempart de face (2 cases de large) : pierres en bas, mur percé d'une meurtrière, tuiles.</summary>
        public static Sprite Rampart(int kind) => Cached("rempart_" + kind, () =>
        {
            var p = Of(kind);
            var c = new PixelCanvas(32, 46);
            Stones(c, 0, 0, 32, 22, p, kind);
            c.Rect(1, 22, 30, 15, p.w).Rect(1, 22, 30, 1, p.wD).Rect(1, 35, 30, 2, p.wL);
            c.Rect(0, 22, 2, 15, p.wood).Rect(30, 22, 2, 15, p.wood);
            c.Rect(14, 27, 4, 5, H("15101a")).Rect(15, 28, 2, 3, H("2a2030")); // la meurtrière
            if (kind == 0) c.Rect(4, 25, 24, 1, H("6a2a20")).Rect(4, 33, 24, 1, H("6a2a20")); // des bandes de fer rouillé
            Tiles(c, 1, 37, 30, 8, p);
            return c.Outline(Ink).ToSprite("Rempart", Bottom);
        });

        /// <summary>Un morceau de rempart vu de côté (1 case de large, 2 de haut) : le chemin de ronde et son toit.</summary>
        public static Sprite RampartSide(int kind) => Cached("rempart_cote_" + kind, () =>
        {
            var p = Of(kind);
            var c = new PixelCanvas(16, 40);
            c.Rect(1, 0, 14, 12, p.s).Rect(1, 0, 2, 12, p.sL).Rect(12, 0, 3, 12, p.sD);
            for (int j = 2; j < 12; j += 4) c.Rect(1, j, 14, 1, p.sD);
            c.Rect(2, 12, 12, 28, p.r).Rect(2, 12, 2, 28, p.rL).Rect(12, 12, 2, 28, p.rD);
            for (int j = 14; j < 40; j += 3) c.Rect(4, j, 8, 1, p.rD);
            c.Rect(7, 12, 2, 28, p.rL);
            if (p.snow) c.Rect(4, 14, 8, 26, H("f4f8fc")).Rect(4, 14, 1, 26, H("d4e0ec"));
            if (p.moss) for (int j = 13; j < 40; j += 5) c.Rect(3 + j % 7, j, 3, 2, H("5e8a3a"));
            return c.Outline(Ink).ToSprite("Rempart (côté)", Bottom);
        });

        /// <summary>Une tour d'angle (yagura) : deux étages et un toit relevé.</summary>
        public static Sprite Tower(int kind) => Cached("tour_cite_" + kind, () =>
        {
            var p = Of(kind);
            var c = new PixelCanvas(48, 84);
            Stones(c, 0, 0, 48, 28, p, kind + 1);
            c.Rect(5, 28, 38, 20, p.w).Rect(5, 28, 38, 1, p.wD).Rect(5, 28, 3, 20, p.wood).Rect(40, 28, 3, 20, p.wood);
            foreach (int x in new[] { 11, 22, 33 }) c.Rect(x, 33, 5, 8, H("15101a")).Rect(x + 1, 34, 3, 6, kind == 0 ? H("ff8a3a") : H("ffd77a"));
            Tiles(c, 3, 48, 42, 9, p);
            c.Rect(10, 57, 28, 12, p.w).Rect(10, 57, 28, 1, p.wD).Rect(21, 60, 6, 6, H("15101a")).Rect(22, 61, 4, 4, H("ffd77a"));
            Tiles(c, 8, 69, 32, 9, p);
            foreach (int x in new[] { 5, 42 }) c.Rect(x, 54, 2, 4, p.rD);
            c.Rect(22, 78, 4, 5, p.accent).Rect(23, 79, 2, 3, H("ffffff"));
            return c.Outline(Ink).ToSprite("Tour d'angle", Bottom);
        });

        /// <summary>La grande porte : deux tours carrées, un toit au-dessus, et le passage (ouvert ou fermé).</summary>
        public static Sprite Gate(int kind, bool open) => Cached($"porte_cite_{kind}_{open}", () =>
        {
            var p = Of(kind);
            var c = new PixelCanvas(96, 88);
            Stones(c, 0, 0, 34, 40, p, kind);
            Stones(c, 62, 0, 34, 40, p, kind + 1);
            c.Rect(30, 0, 36, 40, p.sD).Rect(32, 0, 32, 34, open ? H("1a1418") : p.wood);
            if (!open)
            {
                for (int x = 34; x < 64; x += 6) c.Rect(x, 0, 1, 34, H("2a1a14"));
                c.Rect(32, 10, 32, 2, H("1a1418")).Rect(32, 24, 32, 2, H("1a1418"));
                foreach (int x in new[] { 36, 42, 54, 60 }) foreach (int y in new[] { 11, 25 }) c.Rect(x, y, 1, 1, H("ffcf5a"));
            }
            else c.Rect(32, 0, 3, 34, p.wood).Rect(61, 0, 3, 34, p.wood);
            c.Rect(28, 34, 40, 4, p.wood).Rect(28, 34, 40, 1, H("2a1a14"));
            c.Rect(4, 40, 88, 22, p.w).Rect(4, 40, 88, 1, p.wD);
            for (int x = 4; x < 92; x += 11) c.Rect(x, 40, 3, 22, p.wood);
            foreach (int x in new[] { 18, 44, 70 }) c.Rect(x, 46, 8, 8, H("15101a")).Rect(x + 2, 47, 4, 6, H("ffd77a"));
            Tiles(c, 2, 62, 92, 10, p);
            c.Rect(20, 72, 56, 6, p.rD).Rect(22, 74, 52, 3, p.r);
            Tiles(c, 26, 76, 44, 8, p);
            c.Rect(40, 52, 16, 9, H("1a1418")).Rect(41, 53, 14, 7, p.accent).Rect(45, 55, 6, 3, H("ffffff")); // le blason
            foreach (int x in new[] { 1, 93 }) c.Rect(x, 64, 2, 6, p.rD);
            return c.Outline(Ink).ToSprite("Grande porte", Bottom);
        });

        // ------------------------------------------------------------------ Le sol

        /// <summary>Des pavés sur w × h cases, aux bords un peu usés. Pivot en bas à gauche.</summary>
        public static Sprite Paving(int kind, int w, int h) => Cached($"paves_{kind}_{w}_{h}", () =>
        {
            int W = w * 16, Hh = h * 16;
            var c = new PixelCanvas(W, Hh);
            Color32[] stone =
            {
                kind == 0 ? H("4e4a50") : kind == 1 ? H("d4b484") : kind == 2 ? H("7a7a62") : H("a4a8b2"),
                kind == 0 ? H("5e5a60") : kind == 1 ? H("e2c494") : kind == 2 ? H("8a8a70") : H("b6bac4"),
                kind == 0 ? H("3a363c") : kind == 1 ? H("b89868") : kind == 2 ? H("5e604c") : H("8a8e9a"),
            };
            Color32 joint = kind == 0 ? H("2a262c") : kind == 1 ? H("a08050") : kind == 2 ? H("4a4c3a") : H("74788a");
            for (int y = 0; y < Hh; y++)
                for (int x = 0; x < W; x++)
                {
                    int edge = Mathf.Min(Mathf.Min(x, W - 1 - x), Mathf.Min(y, Hh - 1 - y));
                    if (edge < 3 && Hash(x, y) % 5 < 3 - edge) continue;
                    int row = y / 6, off = (row % 2) * 5;
                    bool line = y % 6 == 0 || (x + off) % 10 == 0;
                    c.Set(x, y, line ? joint : stone[Hash((x + off) / 10, row) % 3]);
                }
            if (kind == 3) for (int i = 0; i < W * Hh / 90; i++) { int x = Hash(i, 7) % W, y = Hash(3, i) % Hh; if (c.Get(x, y).a > 0) c.Set(x, y, H("ffffff")); }
            if (kind == 2) for (int i = 0; i < W * Hh / 140; i++) { int x = Hash(i, 9) % W, y = Hash(5, i) % Hh; if (c.Get(x, y).a > 0) c.Rect(x, y, 2, 1, H("5e8a3a")); }
            return c.ToSprite("Pavés", Vector2.zero);
        });

        // ------------------------------------------------------------------ Les monuments

        /// <summary>Le monument au cœur de chaque cité.</summary>
        public static Sprite Landmark(int kind) => Cached("monument_" + kind, () =>
        {
            switch (kind)
            {
                case 0: return IronKeep();
                case 1: return Observatory();
                case 2: return GreatTree();
                default: return SnowCastle();
            }
        });

        /// <summary>Tetsugane : le donjon de fer, noir et rouille, avec des cheminées de forge qui crachent.</summary>
        static Sprite IronKeep()
        {
            var p = Of(0);
            var c = new PixelCanvas(112, 150);
            Stones(c, 0, 0, 112, 34, p, 3);
            c.Rect(46, 0, 20, 22, H("140e12")).Rect(46, 22, 20, 3, H("6a2a20")); // la porte
            for (int x = 48; x < 66; x += 4) c.Rect(x, 0, 1, 22, H("3a2a22"));
            int[] floors = { 34, 64, 90, 114 };
            int[] half = { 46, 38, 29, 20 };
            for (int f = 0; f < 4; f++)
            {
                int y = floors[f], hw = half[f], top = f < 3 ? floors[f + 1] - 8 : y + 14;
                c.Rect(56 - hw, y, hw * 2, top - y, p.w).Rect(56 - hw, y, hw * 2, 1, p.wD).Rect(56 - hw, top - 2, hw * 2, 2, p.wL);
                for (int x = 56 - hw; x < 56 + hw; x += 9) c.Rect(x, y, 2, top - y, H("6a2a20"));
                for (int x = 56 - hw + 6; x < 56 + hw - 6; x += 12) c.Rect(x, y + 4, 5, Mathf.Min(7, top - y - 6), H("ff7a2a")).Rect(x + 2, y + 4, 1, Mathf.Min(7, top - y - 6), H("ffd06a"));
                Tiles(c, 56 - hw - 4, top, hw * 2 + 8, 8, p);
            }
            c.Rect(52, 136, 8, 4, p.rD).Rect(54, 140, 4, 9, H("b8b0a8")).Rect(55, 146, 2, 3, p.accent); // la pointe
            foreach (int x in new[] { 6, 98 }) // deux cheminées de forge
            {
                c.Rect(x, 34, 8, 40, H("4a2a22")).Rect(x, 34, 2, 40, H("6a3a2a")).Rect(x - 1, 72, 10, 3, H("2a1a14"));
                c.Rect(x + 2, 75, 4, 3, H("ff7a2a")).Rect(x + 3, 76, 2, 2, H("ffd06a"));
            }
            foreach (int x in new[] { 18, 88 }) c.Rect(x, 42, 6, 10, H("140e12")).Ellipse(x + 3f, 47f, 2f, 2f, H("ff5a2a")); // les canons dans le mur
            return c.Outline(Ink).ToSprite("Donjon de fer", Bottom);
        }

        /// <summary>Hoshizuna : le palais des astronomes, ses arches, son dôme bleu et sa grande lunette.</summary>
        static Sprite Observatory()
        {
            var p = Of(1);
            var c = new PixelCanvas(120, 130);
            Stones(c, 0, 0, 120, 14, p, 2);
            c.Rect(6, 14, 108, 40, p.w).Rect(6, 14, 108, 2, p.wD).Rect(6, 50, 108, 4, p.wL);
            for (int i = 0; i < 6; i++) // les arches
            {
                int x = 12 + i * 17;
                c.Rect(x, 14, 11, 22, H("5a3a2a")).Ellipse(x + 5.5f, 36f, 5.5f, 5f, H("5a3a2a")).Rect(x + 2, 14, 7, 20, H("2a1a2a"));
                c.Ellipse(x + 5.5f, 35f, 3.5f, 3f, H("2a1a2a"));
            }
            c.Rect(6, 54, 108, 4, p.rD).Rect(4, 57, 112, 2, p.r);
            for (int x = 6; x < 114; x += 6) c.Rect(x, 59, 3, 4, p.w);
            c.Rect(26, 58, 68, 26, p.w).Rect(26, 58, 68, 2, p.wD);
            for (int x = 32; x < 90; x += 12) c.Rect(x, 64, 6, 12, H("2a1a2a")).Rect(x + 1, 65, 4, 10, H("3a8ad0"));
            c.Ellipse(60f, 96f, 30f, 22f, H("1e4a8a")).Ellipse(56f, 100f, 24f, 16f, H("2e6ab0")).Ellipse(50f, 104f, 10f, 8f, H("5a9ad8"));
            c.Rect(28, 84, 64, 4, H("c49a62"));
            for (int i = 0; i < 9; i++) c.Rect(36 + i * 6, 100 + (i * 5) % 11, 1, 1, H("ffe9a0")); // des étoiles peintes sur le dôme
            // La grande lunette, qui sort du dôme vers le ciel
            for (int i = 0; i < 26; i++) c.Rect(66 + i, 104 + i, 6 - i / 9, 4, i % 8 == 0 ? H("ffcf5a") : H("8a6a3a"));
            c.Rect(91, 129, 6, 1, H("ffcf5a"));
            foreach (int x in new[] { 2, 110 }) { c.Rect(x, 14, 8, 66, p.w).Rect(x, 14, 2, 66, p.wD).Ellipse(x + 4f, 82f, 5f, 5f, H("b85a32")).Rect(x + 3, 86, 2, 5, H("ffcf5a")); }
            return c.Outline(Ink).ToSprite("Palais des astronomes", Bottom);
        }

        /// <summary>Midoriya : l'arbre-sanctuaire géant, avec des maisons sur ses branches et des passerelles.</summary>
        static Sprite GreatTree()
        {
            var c = new PixelCanvas(128, 160);
            Color32 bark = H("5a3a22"), barkL = H("7a5232"), barkD = H("3a2414"), leaf = H("2e6a2a"), leafL = H("4a8e3a"), leafD = H("1e4a1e"), leafH = H("7ab84a");
            // Les racines et le tronc
            for (int y = 0; y < 90; y++)
            {
                int hw = 14 + Mathf.Max(0, 18 - y) * 2 + (int)(Mathf.Sin(y * 0.3f) * 1.5f);
                c.Rect(64 - hw, y, hw * 2, 1, bark).Rect(64 - hw, y, 4, 1, barkL).Rect(64 + hw - 5, y, 5, 1, barkD);
                if (y % 7 == 0) c.Rect(64 - hw + 8 + y % 5, y, 2, 4, barkD);
            }
            c.Ellipse(64f, 10f, 9f, 10f, H("140e0a")).Rect(55, 0, 18, 10, H("140e0a")).Ellipse(64f, 12f, 6f, 7f, H("ffcf5a")).Rect(58, 0, 12, 12, H("ffcf5a")); // l'entrée lumineuse
            c.Rect(60, 0, 1, 18, bark).Rect(67, 0, 1, 18, bark);
            // Le feuillage, en grosses boules
            (float x, float y, float r)[] blobs = { (64, 128, 36), (30, 112, 26), (98, 112, 26), (40, 140, 22), (90, 140, 22), (64, 148, 18), (18, 96, 16), (110, 96, 16) };
            foreach (var b in blobs) c.Ellipse(b.x, b.y, b.r, b.r * 0.8f, leafD);
            foreach (var b in blobs) c.Ellipse(b.x - 2f, b.y + 2f, b.r - 3f, b.r * 0.8f - 3f, leaf);
            foreach (var b in blobs) c.Ellipse(b.x - b.r * 0.3f, b.y + b.r * 0.3f, b.r * 0.45f, b.r * 0.35f, leafL);
            for (int i = 0; i < 60; i++) { int x = 8 + Hash(i, 1) % 112, y = 84 + Hash(2, i) % 74; if (c.Get(x, y).a > 0) c.Rect(x, y, 2, 1, leafH); }
            // Des maisons dans les branches, et des lanternes
            foreach (var (x, y) in new[] { (22, 86), (88, 86), (54, 104) })
            {
                c.Rect(x - 2, y - 2, 22, 3, barkD);
                c.Rect(x, y, 18, 10, H("8a6438")).Rect(x, y, 18, 1, barkD).Rect(x + 7, y, 4, 7, H("2a1a14")).Rect(x + 2, y + 4, 3, 3, H("ffd77a")).Rect(x + 13, y + 4, 3, 3, H("ffd77a"));
                for (int r = 0; r < 6; r++) c.Rect(x - 3 + r, y + 10 + r, 24 - r * 2, 1, r % 2 == 0 ? H("3e6e2e") : H("62984a"));
            }
            c.Rect(40, 98, 48, 2, barkD); // une passerelle
            for (int x = 40; x < 88; x += 4) c.Rect(x, 96, 1, 2, barkL);
            foreach (var (x, y) in new[] { (16, 80), (110, 80), (64, 94), (36, 124), (92, 124) }) c.Rect(x, y, 1, 4, barkD).Rect(x - 1, y - 3, 3, 3, H("ff9a3a"));
            return c.Outline(Ink).ToSprite("Arbre-sanctuaire", Bottom);
        }

        /// <summary>Shirotaki : le château blanc des neiges, cinq toits bleus, et une cascade gelée à côté.</summary>
        static Sprite SnowCastle()
        {
            var p = Of(3);
            var c = new PixelCanvas(112, 150);
            Stones(c, 0, 0, 112, 30, p, 1);
            c.Rect(46, 0, 20, 20, H("22324e")).Rect(55, 0, 2, 20, H("3a4a6a")).Rect(44, 20, 24, 2, p.sL);
            int[] floors = { 30, 58, 82, 104 };
            int[] half = { 46, 38, 30, 22 };
            for (int f = 0; f < 4; f++)
            {
                int y = floors[f], hw = half[f], top = f < 3 ? floors[f + 1] - 8 : y + 14;
                c.Rect(56 - hw, y, hw * 2, top - y, p.w).Rect(56 - hw, y, hw * 2, 1, p.wD);
                for (int x = 56 - hw; x < 56 + hw; x += 10) c.Rect(x, y, 2, top - y, H("5a3c2a"));
                for (int x = 56 - hw + 5; x < 56 + hw - 6; x += 10) c.Rect(x, y + 4, 5, Mathf.Min(6, top - y - 6), H("ffd77a")).Rect(x + 2, y + 4, 1, Mathf.Min(6, top - y - 6), H("5a3c2a"));
                Tiles(c, 56 - hw - 5, top, hw * 2 + 10, 8, p);
            }
            c.Rect(46, 126, 20, 6, p.rD).Rect(48, 128, 16, 3, H("ffffff"));
            foreach (int x in new[] { 30, 80 }) c.Rect(x, 118, 3, 6, H("c8902e")).Rect(x, 121, 4, 3, H("ffcf5a"));
            c.Rect(54, 132, 4, 12, H("c8902e")).Rect(55, 136, 2, 10, H("ffcf5a"));
            // Des glaçons sous les toits
            foreach (int y in new[] { 50, 74, 96 }) for (int x = 14; x < 98; x += 7) if (c.Get(x, y).a > 0) c.Rect(x, y - 3, 1, 3, H("cfe8ff"));
            return c.Outline(Ink).ToSprite("Château des neiges", Bottom);
        }

        // ------------------------------------------------------------------ La guerre

        /// <summary>Une tente de soldats, aux couleurs de Tetsugane (kind 0) ou des alliés (1).</summary>
        public static Sprite WarTent(int kind) => Cached("tente_guerre_" + kind, () =>
        {
            var c = new PixelCanvas(40, 36);
            Color32 d = kind == 0 ? H("2a2228") : H("6a5a3a"), m = kind == 0 ? H("3e3238") : H("a8946a"), l = kind == 0 ? H("5a4650") : H("d4c294");
            for (int y = 0; y < 26; y++)
            {
                int hw = 19 - y * 17 / 26;
                c.Rect(20 - hw, y, hw * 2, 1, y % 6 == 0 ? d : m).Rect(20 - hw, y, 3, 1, l);
            }
            c.Rect(16, 0, 8, 12, H("140e12")).Rect(19, 0, 2, 14, d);
            c.Rect(19, 26, 2, 9, H("3a2a22")).Rect(21, 29, 8, 5, kind == 0 ? H("8a2e22") : H("2e6ab0")).Rect(23, 30, 3, 3, H("ffffff"));
            return c.Outline(Ink).ToSprite("Tente de soldats", Bottom);
        });

        /// <summary>Un canon de bronze sur ses roues.</summary>
        public static Sprite Cannon() => Cached("canon", () =>
        {
            var c = new PixelCanvas(36, 22);
            c.Rect(4, 6, 24, 8, H("8a5a2a")).Rect(4, 12, 24, 2, H("c48a3a")).Rect(26, 5, 8, 10, H("6a4220")).Rect(32, 7, 3, 6, H("140e12"));
            c.Rect(2, 7, 4, 6, H("c48a3a")).Rect(10, 6, 2, 8, H("ffcf5a")).Rect(20, 6, 2, 8, H("ffcf5a"));
            foreach (int x in new[] { 6, 20 }) c.Ellipse(x + 3f, 4f, 4.5f, 4.5f, H("3a2a22")).Ellipse(x + 3f, 4f, 2f, 2f, H("7a5232"));
            c.Rect(0, 1, 6, 2, H("3a2a22"));
            return c.Outline(Ink).ToSprite("Canon", Bottom);
        });

        /// <summary>Une barricade de pieux croisés.</summary>
        public static Sprite Barricade() => Cached("barricade", () =>
        {
            var c = new PixelCanvas(40, 24);
            c.Rect(0, 4, 40, 3, H("5a3a22")).Rect(0, 6, 40, 1, H("7a5232"));
            for (int x = 2; x < 38; x += 9)
                for (int i = 0; i < 18; i++) { c.Rect(x + i / 2, i + 1, 2, 1, H("7a5232")); c.Rect(x + 8 - i / 2, i + 1, 2, 1, H("6a4428")); }
            for (int x = 2; x < 38; x += 9) { c.Rect(x + 8, 19, 2, 3, H("d8c8a8")); c.Rect(x, 19, 2, 3, H("d8c8a8")); }
            return c.Outline(Ink).ToSprite("Barricade", Bottom);
        });

        /// <summary>Un étendard de guerre (nobori) : 0 Tetsugane (rouge et noir, un marteau), 1 alliés (bleu, une lanterne).</summary>
        public static Sprite Banner(int side) => Cached("etendard_" + side, () =>
        {
            var c = new PixelCanvas(14, 44);
            c.Rect(2, 0, 2, 44, H("3a2a22")).Rect(2, 40, 11, 2, H("3a2a22"));
            Color32 cloth = side == 0 ? H("8a2e22") : H("2e5a9a"), dark = side == 0 ? H("1e1418") : H("1e2a4a"), sign = side == 0 ? H("1e1418") : H("ffcf5a");
            c.Rect(4, 12, 9, 28, cloth).Rect(4, 12, 9, 2, dark).Rect(12, 12, 1, 28, dark);
            if (side == 0) c.Rect(6, 26, 5, 3, sign).Rect(8, 18, 1, 9, sign); // un marteau
            else c.Rect(6, 22, 5, 7, sign).Rect(7, 29, 3, 1, sign).Rect(7, 21, 3, 1, sign).Rect(7, 24, 3, 3, H("ff8a3a")); // une lanterne
            return c.Outline(Ink).ToSprite("Étendard", Bottom);
        });

        /// <summary>Une maison brûlée par la guerre (des poutres noires, de la cendre).</summary>
        public static Sprite Burnt() => Cached("maison_brulee", () =>
        {
            var c = new PixelCanvas(48, 34);
            c.Ellipse(24f, 4f, 23f, 5f, H("3a3236")).Ellipse(24f, 4f, 18f, 3f, H("5a5256"));
            foreach (var (x, h) in new[] { (6, 22), (16, 30), (30, 18), (40, 26) }) c.Rect(x, 2, 3, h, H("1e1618")).Rect(x, 2, 1, h, H("3a2e2a"));
            c.Rect(6, 20, 34, 2, H("1e1618"));
            for (int i = 0; i < 14; i++) c.Rect(4 + Hash(i, 3) % 40, 1 + Hash(4, i) % 6, 2, 1, Hash(i, i) % 3 == 0 ? H("ff6a2a") : H("6a6266"));
            return c.Outline(Ink).ToSprite("Maison brûlée", Bottom);
        });

        static int Hash(int x, int y)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return (h ^ (h >> 16)) & 0x7fffffff;
            }
        }
    }
}
