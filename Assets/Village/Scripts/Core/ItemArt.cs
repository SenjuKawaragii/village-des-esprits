using System.Collections.Generic;
using UnityEngine;

namespace Village
{
    /// <summary>
    /// Les icônes des objets, en 24x24 avec ombres et reflets (avant : 16x16).
    /// Elles gardent la même taille qu'avant dans le monde (24 pixels par case).
    /// </summary>
    public static class ItemArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Color32 Ink = PixelCanvas.Hex("1b1626");
        static readonly Color32 None = new Color32(0, 0, 0, 0);
        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        static Sprite Make(string key, System.Action<PixelCanvas> draw)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            var c = new PixelCanvas(24, 24);
            draw(c);
            var tex = c.Outline(Ink).ToSprite(key, new Vector2(0.5f, 0.5f)).texture;
            s = Sprite.Create(tex, new Rect(0, 0, 24, 24), new Vector2(0.5f, 0.5f), 24f, 0, SpriteMeshType.FullRect);
            s.name = key;
            return cache[key] = s;
        }

        /// <summary>Un trait épais entre deux points.</summary>
        static void Line(PixelCanvas c, float x0, float y0, float x1, float y1, int w, Color32 col)
        {
            int n = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0))) * 2 + 1;
            for (int i = 0; i <= n; i++)
                c.Rect(Mathf.RoundToInt(x0 + (x1 - x0) * i / n), Mathf.RoundToInt(y0 + (y1 - y0) * i / n), w, w, col);
        }

        /// <summary>Une boule qui luit : les perles et les fioles.</summary>
        static void Orb(PixelCanvas c, float x, float y, float r, string dark, string mid, string light)
        {
            c.Ellipse(x, y, r, r, H(dark)).Ellipse(x - 0.5f, y + 0.7f, r - 1.2f, r - 1.2f, H(mid)).Ellipse(x - 1.6f, y + 2f, r * 0.42f, r * 0.42f, H(light));
            c.Rect(Mathf.RoundToInt(x - 3f), Mathf.RoundToInt(y + 2f), 2, 2, H("ffffff"));
        }

        static void Bowl(PixelCanvas c, string soup, string soupLight)
        {
            c.Ellipse(12f, 9f, 10f, 8f, H("8e2a26")).Rect(0, 11, 24, 13, None);
            c.Rect(8, 1, 8, 2, H("6b1d1d")).Rect(3, 8, 18, 1, H("e0b860")).Rect(5, 5, 2, 3, H("c9534a"));
            c.Ellipse(12f, 11f, 10f, 3f, H("b03c34")).Ellipse(12f, 11.2f, 8.5f, 2.2f, H(soup)).Ellipse(10f, 11.6f, 4f, 1f, H(soupLight));
            foreach (int x in new[] { 7, 12, 17 }) { c.Set(x, 16, H("ffffff")); c.Set(x + 1, 17, H("ffffff")); c.Set(x + 1, 18, H("dfe8f0")); c.Set(x, 19, H("dfe8f0")); }
        }

        static void Fish(PixelCanvas c, string dark, string mid, string light)
        {
            for (int i = 0; i < 6; i++) c.Rect(17 + i, 12 - i, 1, 1 + i * 2, H(dark));
            Line(c, 9, 16, 13, 17, 2, H(dark));
            c.Ellipse(10.5f, 12f, 8.5f, 5.2f, H(dark)).Ellipse(10.5f, 11.5f, 7.6f, 4.2f, H(mid)).Ellipse(9.5f, 9.6f, 6f, 2f, H(light));
            c.Rect(4, 12, 2, 2, H("ffffff")).Rect(4, 12, 1, 2, Ink);
            foreach (int x in new[] { 9, 12, 15 }) { c.Set(x, 14, H(dark)); c.Set(x + 1, 13, H(dark)); c.Set(x, 12, H(dark)); }
        }

        static void Pouch(PixelCanvas c, string dark, string mid, string light, string mark)
        {
            c.Ellipse(12f, 8.5f, 8.5f, 7.5f, H(dark)).Ellipse(11.5f, 9f, 7.2f, 6.2f, H(mid)).Ellipse(9f, 11f, 2.6f, 2.8f, H(light));
            c.Rect(8, 15, 8, 2, H("e0b860")).Rect(7, 17, 10, 4, H(mid)).Rect(7, 19, 2, 2, H(light)).Rect(11, 18, 1, 3, H(dark)).Rect(14, 18, 1, 3, H(dark));
            c.Ellipse(12f, 8f, 3f, 3f, H(mark));
        }

        static void Scroll(PixelCanvas c, string seal, string sealLight)
        {
            c.Rect(6, 1, 12, 22, H("f6efdc")).Rect(16, 1, 2, 22, H("d9ceb0")).Rect(6, 1, 12, 1, H("cbbd98")).Rect(6, 1, 1, 22, H("fffaf0"));
            c.Rect(8, 18, 8, 3, H(seal)).Rect(9, 19, 6, 1, H(sealLight)).Rect(11, 4, 2, 13, H(seal)).Rect(8, 12, 8, 2, H(seal)).Rect(9, 8, 6, 1, H(seal)).Rect(8, 5, 2, 2, H(seal)).Rect(14, 5, 2, 2, H(seal));
        }

        static void Shard(PixelCanvas c, int x, int y, int half, int h, string dark, string mid, string light)
        {
            for (int j = 0; j < h; j++)
            {
                int w = j > h - half * 2 ? Mathf.Max(0, (h - j) / 2) : half;
                c.Rect(x - w, y + j, w, 1, H(mid)).Rect(x, y + j, w, 1, H(dark));
                if (w > 1) c.Set(x - w + 1, y + j, H(light));
            }
        }

        /// <summary>L'icône d'un objet (null = pas de dessin ici, on garde l'ancien).</summary>
        public static Sprite Icon(ItemId id)
        {
            switch (id)
            {
                case ItemId.Bois: return Make("objet_bois", c =>
                {
                    foreach (var (x, y) in new[] { (4, 11), (2, 3) })
                    {
                        c.Rect(x, y, 14, 7, H("7a4f2c")).Rect(x, y + 4, 14, 2, H("a87142")).Rect(x, y, 14, 1, H("5a3820")).Rect(x + 3, y + 2, 5, 1, H("5f3d22"));
                        c.Ellipse(x + 15f, y + 3.5f, 3f, 3.6f, H("e0b07a")).Ellipse(x + 15f, y + 3.5f, 1.8f, 2.2f, H("b98350")).Ellipse(x + 15f, y + 3.5f, 0.8f, 1f, H("7a4f2c"));
                    }
                });
                case ItemId.Pierre: return Make("objet_pierre", c =>
                {
                    c.Ellipse(13f, 9f, 9f, 7f, H("6b6878")).Ellipse(12f, 10f, 7.8f, 5.8f, H("8e8a9c")).Ellipse(9.5f, 12f, 4.2f, 2.8f, H("b8b4c6")).Ellipse(6f, 5f, 4.5f, 3.5f, H("6b6878")).Ellipse(5.5f, 5.8f, 3.2f, 2.2f, H("a5a1b4"));
                    Line(c, 13, 7, 17, 9, 1, H("565363")); c.Rect(8, 13, 2, 1, H("e2dfea"));
                });
                case ItemId.Planche: return Make("objet_planche", c =>
                {
                    for (int i = 2; i >= 0; i--)
                    {
                        int x = 1 + i, y = 3 + i * 6;
                        c.Rect(x, y, 20, 5, H("b87c46")).Rect(x, y + 4, 20, 1, H("e8bd86")).Rect(x, y, 20, 1, H("8a5a30")).Rect(x + 18, y, 2, 5, H("d9a56c"));
                        c.Rect(x + 3, y + 2, 5, 1, H("98642f")).Rect(x + 10, y + 1, 4, 1, H("98642f")).Rect(x + 1, y + 3, 1, 1, H("4a3020")).Rect(x + 16, y + 3, 1, 1, H("4a3020"));
                    }
                });
                case ItemId.Brique: return Make("objet_brique", c =>
                {
                    foreach (var (x, y) in new[] { (1, 3), (12, 3), (6, 11) })
                        c.Rect(x, y, 10, 7, H("a84a34")).Rect(x, y + 5, 10, 2, H("d4745a")).Rect(x, y, 10, 1, H("73301f")).Rect(x + 1, y + 5, 3, 1, H("f0a08a")).Rect(x + 6, y + 2, 2, 1, H("8a3a28")).Rect(x + 2, y + 3, 1, 1, H("8a3a28"));
                });
                case ItemId.Papier: return Make("objet_papier", c =>
                {
                    c.Rect(6, 4, 15, 17, H("d9ceb0")).Rect(3, 2, 15, 18, H("f6efdc")).Rect(3, 2, 15, 1, H("cbbd98")).Rect(3, 3, 1, 17, H("fffaf0"));
                    for (int i = 0; i < 4; i++) { c.Rect(14 + i, 19 - i, 4 - i, 1, H("e3d8bc")); c.Set(14 + i, 19 - i, H("b8a880")); }
                    c.Ellipse(8f, 7f, 2.5f, 2f, H("f7c6d4")).Ellipse(13f, 11f, 1.6f, 1.4f, H("f7c6d4")).Rect(6, 14, 6, 1, H("cfc3a4")).Rect(6, 12, 4, 1, H("cfc3a4"));
                });
                case ItemId.GlaceEternelle: return Make("objet_glace_eternelle", c =>
                {
                    Shard(c, 12, 2, 4, 20, "4a9ad0", "8fd8f8", "f4feff"); Shard(c, 5, 2, 3, 12, "3a7ab8", "6fc0ea", "d8f6ff"); Shard(c, 19, 2, 3, 14, "3a7ab8", "6fc0ea", "d8f6ff");
                    c.Rect(2, 1, 20, 2, H("dff4ff")).Rect(4, 1, 16, 1, H("a9d8f0"));
                });
                case ItemId.FerCeleste: return Make("objet_fer_celeste", c =>
                {
                    c.Ellipse(12f, 10f, 10f, 8f, H("3a4668")).Ellipse(11f, 11f, 8.6f, 6.6f, H("5a6c98")).Ellipse(8f, 14f, 4f, 2.6f, H("90a8d8"));
                    c.Rect(6, 7, 3, 3, H("ffe08a")).Rect(7, 8, 1, 1, H("ffffff")).Rect(14, 12, 4, 3, H("ffe08a")).Rect(15, 13, 2, 1, H("ffffff")).Rect(13, 5, 2, 2, H("ffcf5a")).Rect(17, 8, 2, 1, H("ffcf5a"));
                });
                case ItemId.Fourrure: return Make("objet_fourrure", c =>
                {
                    c.Ellipse(12f, 12f, 8f, 9f, H("cfc6bc")).Ellipse(11f, 13f, 7f, 7.6f, H("f2ece4")).Ellipse(9f, 16f, 3.6f, 3f, H("ffffff"));
                    foreach (var (x, y) in new[] { (3, 3), (17, 3), (2, 17), (18, 17) }) c.Rect(x, y, 4, 4, H("e0d6ca"));
                    for (int i = 0; i < 5; i++) { c.Rect(6 + i * 3, 4 + i % 2, 1, 3, H("b8aca0")); c.Rect(7 + i * 3, 11 - i % 2 * 2, 1, 3, H("d8cec2")); }
                });
                case ItemId.Circuit: return Make("objet_circuit", c =>
                {
                    for (int i = 0; i < 5; i++) c.Rect(4 + i * 4, 1, 1, 22, H("e0b860")).Rect(1, 4 + i * 4, 22, 1, H("e0b860"));
                    c.Rect(3, 3, 18, 18, H("14504a")).Rect(4, 4, 16, 16, H("1f7a6c")).Rect(4, 18, 16, 2, H("34a890")).Rect(8, 8, 8, 8, H("1b1e30")).Rect(9, 9, 6, 6, H("343a5c")).Rect(9, 13, 3, 1, H("8a9ac8"));
                    c.Rect(5, 12, 3, 1, H("7af0d0")).Rect(16, 10, 3, 1, H("7af0d0")).Rect(11, 5, 1, 3, H("7af0d0")).Rect(13, 16, 1, 3, H("7af0d0")).Rect(5, 5, 2, 2, H("ff5ac8")).Rect(17, 17, 2, 2, H("ffcf5a"));
                });
                case ItemId.CelluleEnergie: return Make("objet_cellule", c =>
                {
                    c.Rect(8, 20, 8, 3, H("8a94b0")).Rect(6, 2, 12, 18, H("2a3048")).Rect(7, 4, 10, 14, H("0f6a80")).Rect(8, 4, 8, 12, H("2ad0e8")).Rect(9, 5, 3, 10, H("a8f8ff")).Rect(6, 16, 12, 2, H("56607e")).Rect(6, 2, 12, 2, H("56607e"));
                    c.Rect(12, 11, 2, 3, H("ffffff")).Rect(10, 9, 4, 2, H("ffffff")).Rect(10, 6, 2, 3, H("ffffff"));
                });
                case ItemId.EclatPortail: return Make("objet_eclat", c =>
                {
                    Shard(c, 13, 1, 5, 21, "5a2a9a", "9a5af0", "e8c8ff"); Shard(c, 6, 3, 3, 12, "3a3aa0", "6a7af0", "cfe0ff");
                    c.Ellipse(13f, 11f, 2.4f, 3.4f, H("ffd8ff")).Rect(12, 11, 2, 2, H("ffffff")).Rect(20, 17, 1, 3, H("ffffff")).Rect(19, 18, 3, 1, H("ffffff")).Rect(2, 18, 1, 3, H("d8b8ff")).Rect(1, 19, 3, 1, H("d8b8ff"));
                });
                case ItemId.Perle: return Make("objet_perle", c =>
                {
                    c.Ellipse(12f, 5f, 10f, 4f, H("8488b4")).Ellipse(12f, 6f, 8f, 2.6f, H("ecb8cc"));
                    c.Ellipse(12f, 12f, 7.4f, 7.4f, H("b8c4e0")).Ellipse(11.5f, 12.6f, 6.4f, 6.2f, H("e4ecfa")).Ellipse(10f, 14.4f, 3.6f, 3.2f, H("ffffff"));
                    c.Rect(14, 8, 3, 1, H("ffd0e4")).Rect(16, 10, 1, 3, H("c8f4ff")).Rect(19, 19, 1, 3, H("ffffff")).Rect(18, 20, 3, 1, H("ffffff"));
                });
                case ItemId.Corail: return Make("objet_corail", c =>
                {
                    Color32 d = H("b01a3a"), m = H("f04458"), l = H("ffa8a0");
                    foreach (var (x0, y0, x1, y1, t) in new[] { (11, 1, 11, 20, 3), (11, 7, 4, 14, 2), (4, 14, 4, 19, 2), (12, 9, 19, 15, 2), (19, 15, 19, 20, 2), (11, 15, 15, 21, 2), (6, 12, 2, 11, 2) }) Line(c, x0, y0, x1, y1, t, m);
                    c.Rect(11, 2, 1, 17, l).Rect(13, 1, 1, 12, d).Rect(4, 15, 1, 4, l).Rect(19, 16, 1, 4, l).Rect(7, 1, 10, 2, d).Rect(8, 2, 6, 1, m);
                });
                case ItemId.Charbon: return Make("objet_charbon", c =>
                {
                    c.Ellipse(12f, 9f, 10f, 7.5f, H("17151f")).Ellipse(11.5f, 10f, 8.6f, 6.2f, H("2e2b3c")).Ellipse(15f, 13f, 5f, 4f, H("2e2b3c")).Ellipse(8f, 13f, 3.6f, 2.2f, H("5a5672"));
                    c.Rect(13, 14, 4, 1, H("7a769a")).Rect(6, 14, 2, 1, H("a8a4c8")).Rect(15, 8, 3, 2, H("17151f")).Rect(9, 6, 4, 1, H("17151f")).Rect(16, 6, 2, 1, H("5a5672"));
                });
                case ItemId.MineraiOr: return Make("objet_minerai_or", c =>
                {
                    c.Ellipse(12f, 9f, 10f, 7.5f, H("565363")).Ellipse(11.5f, 10f, 8.6f, 6.2f, H("7a7688")).Ellipse(8.5f, 13f, 4f, 2.4f, H("a5a1b4"));
                    foreach (var (x, y) in new[] { (5, 7), (14, 10), (11, 4), (9, 12), (17, 6) }) c.Rect(x, y, 4, 3, H("b87a1c")).Rect(x, y + 1, 3, 2, H("f6c23c")).Rect(x, y + 2, 1, 1, H("fff6c0"));
                });
                case ItemId.LingotOr: return Make("objet_lingot_or", c =>
                {
                    foreach (var (x, y) in new[] { (1, 3), (12, 3), (6, 11) })
                    {
                        for (int j = 0; j < 5; j++) c.Rect(x + j / 2, y + j, 10 - j / 2 * 2, 1, H(j == 0 ? "7a4a10" : "d8961e"));
                        c.Rect(x + 2, y + 5, 6, 2, H("ffd75a")).Rect(x + 2, y + 6, 4, 1, H("fffbd0")).Rect(x + 1, y + 2, 1, 2, H("ffd75a"));
                    }
                });
                case ItemId.Diamant: return Make("objet_diamant", c =>
                {
                    for (int y = 0; y < 12; y++) c.Rect(12 - y * 10 / 12 - 1, 2 + y, y * 20 / 12 + 2, 1, H("2a96b8"));
                    for (int y = 0; y < 12; y++) c.Rect(12 - y * 10 / 12 - 1, 2 + y, y * 12 / 12 + 1, 1, H("56dce2"));
                    for (int y = 0; y < 5; y++) c.Rect(2 + y, 14 + y, 20 - y * 2, 1, H("8af0f2"));
                    c.Rect(3, 14, 18, 1, H("1c7a9a")).Rect(8, 15, 8, 4, H("e8ffff")).Rect(6, 17, 3, 2, H("ffffff")).Rect(10, 8, 2, 6, H("b8fbff")).Rect(11, 5, 1, 4, H("b8fbff")).Rect(19, 19, 1, 4, H("ffffff")).Rect(18, 20, 3, 1, H("ffffff"));
                });
                case ItemId.PierreFeu: return Make("objet_pierre_feu", c =>
                {
                    c.Ellipse(12f, 9f, 10f, 7.5f, H("2a1a22")).Ellipse(11.5f, 10f, 8.6f, 6.2f, H("4c3038")).Ellipse(8f, 13.5f, 3.6f, 2f, H("7a5258"));
                    Line(c, 6, 5, 10, 10, 2, H("ff6a1e")); Line(c, 10, 10, 8, 14, 1, H("ffb43c")); Line(c, 10, 10, 16, 8, 2, H("ff8a2a")); Line(c, 16, 8, 18, 12, 1, H("ffd25a")); Line(c, 13, 9, 14, 4, 1, H("ff6a1e"));
                    c.Rect(9, 10, 3, 2, H("fff0a0")).Rect(5, 18, 1, 2, H("ffb43c")).Rect(14, 18, 1, 3, H("ff8a2a")).Rect(18, 16, 1, 2, H("ffd25a"));
                });
                case ItemId.AcierLave: return Make("objet_acier_lave", c =>
                {
                    foreach (var (x, y) in new[] { (1, 3), (12, 3), (6, 11) })
                    {
                        for (int j = 0; j < 5; j++) c.Rect(x + j / 2, y + j, 10 - j / 2 * 2, 1, H(j == 0 ? "1e1218" : "4a2e38"));
                        c.Rect(x + 2, y + 5, 6, 2, H("7a4e58")).Rect(x + 2, y + 6, 4, 1, H("b88890")).Rect(x + 2, y + 2, 3, 1, H("ff7a2a")).Rect(x + 4, y + 3, 4, 1, H("ffc24a")).Rect(x + 7, y + 1, 1, 2, H("ff7a2a"));
                    }
                });
                case ItemId.RuneFeu: case ItemId.RuneGlace: case ItemId.RuneFoudre: case ItemId.RuneVie: case ItemId.RuneVent: case ItemId.RuneForce: case ItemId.RuneGarde: case ItemId.RuneChance:
                    return RuneIcon(id - ItemId.RuneFeu);
                case ItemId.Canne: return Make("objet_canne", c =>
                {
                    Line(c, 2, 2, 19, 20, 2, H("8a5a30")); Line(c, 3, 4, 19, 21, 1, H("d9a56c"));
                    Line(c, 2, 2, 6, 6, 2, H("a33f52"));
                    c.Ellipse(9f, 7f, 2.6f, 2.6f, H("8a96b4")).Ellipse(9f, 7f, 1.2f, 1.2f, H("dfe8f0"));
                    c.Rect(20, 6, 1, 14, H("dfe8f0")).Ellipse(20.5f, 5f, 2.2f, 2.2f, H("d94a3d")).Rect(19, 5, 3, 2, H("ffffff"));
                });
                case ItemId.Arc: return Make("objet_arc", c =>
                {
                    c.Ellipse(7f, 12f, 12f, 11f, H("7a4a28")).Ellipse(6.4f, 12f, 10.8f, 10f, H("c08a52")).Ellipse(5f, 12f, 10.2f, 9.6f, None).Rect(0, 0, 5, 24, None);
                    c.Rect(5, 2, 1, 20, H("f6efdc")).Rect(14, 9, 4, 6, H("a33f52")).Rect(14, 13, 4, 1, H("e0b860"));
                    c.Rect(4, 12, 17, 1, H("e0b07a")).Rect(20, 10, 1, 5, H("b8c4d0")).Rect(21, 11, 1, 3, H("dfe8f0")).Rect(22, 12, 1, 1, H("ffffff")).Rect(2, 11, 3, 1, H("d94a3d")).Rect(2, 13, 3, 1, H("d94a3d"));
                });
                case ItemId.Baton: return Make("objet_baton", c =>
                {
                    Line(c, 2, 2, 19, 19, 3, H("7a4a28")); Line(c, 2, 4, 19, 21, 1, H("d9a56c"));
                    Line(c, 2, 2, 5, 5, 3, H("a33f52")); Line(c, 16, 16, 19, 19, 3, H("a33f52"));
                    c.Rect(6, 6, 3, 3, H("e0b860")).Rect(15, 15, 3, 3, H("e0b860"));
                    Line(c, 10, 10, 12, 12, 3, H("efe6d2"));
                });
                case ItemId.Eventail: return Make("objet_eventail", c =>
                {
                    c.Ellipse(12f, 5f, 11f, 16f, H("1f6a7e")).Ellipse(12f, 5f, 9.6f, 14.4f, H("3a9fb8")).Ellipse(12f, 5f, 6.4f, 9.6f, H("f6efdc")).Rect(0, 0, 24, 5, None);
                    foreach (int x in new[] { 3, 7, 12, 17, 21 }) Line(c, 12, 4, x, x == 12 ? 20 : x == 7 || x == 17 ? 18 : 11, 1, H("8a5a30"));
                    c.Ellipse(8f, 14f, 1.8f, 1.8f, H("bfeef8")).Ellipse(16f, 15f, 1.8f, 1.8f, H("bfeef8")).Rect(11, 1, 3, 5, H("7a4a28")).Rect(11, 4, 3, 1, H("e0b860")).Rect(14, 0, 2, 3, H("d94a3d"));
                });
                case ItemId.OfudaFeu: return Make("objet_ofuda", c =>
                {
                    Scroll(c, "d9482f", "ffb04a");
                    c.Ellipse(18f, 4f, 3.4f, 3.6f, H("f07a30")).Ellipse(18f, 3.4f, 2f, 2.2f, H("ffd36b")).Rect(17, 7, 2, 3, H("f07a30"));
                });
                case ItemId.Talisman: return Make("objet_talisman", c => Scroll(c, "a33f52", "f6efdc"));
                case ItemId.FeuArtifice: return Make("objet_feu", c =>
                {
                    c.Rect(6, 0, 2, 14, H("b98350"));
                    c.Rect(7, 4, 8, 11, H("b8342c")).Rect(7, 4, 2, 11, H("e06a5a")).Rect(13, 4, 2, 11, H("7e201e")).Rect(7, 7, 8, 2, H("ffcf5a")).Rect(7, 11, 8, 2, H("ffcf5a"));
                    for (int i = 0; i < 5; i++) c.Rect(6 + i, 15 + i, 10 - i * 2, 1, H(i % 2 == 0 ? "3a7fc0" : "6aaee0"));
                    foreach (var (x, y) in new[] { (19, 18), (20, 12), (3, 19) }) { c.Set(x, y, H("fff1b0")); c.Set(x - 1, y, H("ffcf5a")); c.Set(x + 1, y, H("ffcf5a")); c.Set(x, y + 1, H("ffcf5a")); c.Set(x, y - 1, H("ffcf5a")); }
                });
                case ItemId.Minerai: return Make("objet_minerai", c =>
                {
                    c.Ellipse(12f, 9f, 10f, 7.5f, H("565363")).Ellipse(11.5f, 10f, 8.6f, 6.2f, H("7a7688")).Ellipse(8.5f, 13f, 4f, 2.4f, H("a5a1b4"));
                    foreach (var (x, y) in new[] { (6, 7), (14, 10), (11, 4), (10, 12) }) c.Rect(x, y, 4, 3, H("b4602f")).Rect(x, y + 1, 3, 2, H("e8935a")).Rect(x, y + 2, 1, 1, H("ffd0a0"));
                });
                case ItemId.Lingot: return Make("objet_lingot", c =>
                {
                    foreach (var (x, y) in new[] { (1, 3), (12, 3), (6, 11) })
                    {
                        for (int j = 0; j < 5; j++) c.Rect(x + j / 2, y + j, 10 - j / 2 * 2, 1, H(j == 0 ? "3f475c" : "6b7694"));
                        c.Rect(x + 2, y + 5, 6, 2, H("a9b4d0")).Rect(x + 2, y + 6, 4, 1, H("e6ecfa")).Rect(x + 1, y + 2, 1, 2, H("8a96b4"));
                    }
                });
                case ItemId.Cristal: return Make("objet_cristal", c =>
                {
                    Shard(c, 5, 1, 3, 13, "7350c8", "a98af8", "eadfff"); Shard(c, 19, 1, 3, 15, "3f86c8", "86c4ff", "e3f6ff"); Shard(c, 12, 1, 4, 21, "4a54b8", "7c8cf8", "dfe6ff");
                });
                case ItemId.Radis: return Make("objet_radis", c =>
                {
                    Line(c, 12, 17, 7, 21, 2, H("2f7d46")); Line(c, 12, 17, 12, 21, 2, H("4fae62")); Line(c, 13, 17, 18, 20, 2, H("3a9455"));
                    c.Ellipse(12f, 11f, 6f, 7f, H("d9d4c8")).Ellipse(11.5f, 11.5f, 5f, 6f, H("fbf8f0")).Ellipse(12f, 16f, 5f, 2.4f, H("f0a8bf")).Rect(11, 2, 2, 4, H("e3ded2")).Rect(11, 1, 1, 2, H("d9d4c8"));
                    c.Rect(14, 9, 2, 1, H("d9d4c8")).Rect(9, 7, 2, 1, H("d9d4c8"));
                });
                case ItemId.GraineRadis: return Make("objet_graineradis", c => Pouch(c, "9a7440", "c9a46b", "e8cd9a", "f06c9b"));
                case ItemId.GraineLune: return Make("objet_grainelune", c => { Pouch(c, "2b376a", "45559c", "7488cc", "ffe066"); c.Ellipse(13.3f, 8.6f, 2.4f, 2.4f, H("45559c")); });
                case ItemId.FleurDeLune: return Make("objet_fleurlune", c =>
                {
                    Line(c, 11, 1, 11, 11, 2, H("2f7d46")); c.Ellipse(7f, 5f, 3.6f, 1.8f, H("4fae62")).Ellipse(17f, 6.5f, 3.6f, 1.8f, H("3a9455"));
                    foreach (var (x, y) in new[] { (6.5f, 14f), (17.5f, 14f), (12f, 19f), (8.5f, 18f), (15.5f, 18f), (9f, 11f), (15f, 11f) }) c.Ellipse(x, y, 3.2f, 3.2f, H("8fa6f0")).Ellipse(x - 0.3f, y + 0.5f, 2.2f, 2.2f, H("d3deff"));
                    c.Ellipse(12f, 14.5f, 3.2f, 3.2f, H("ffd85a")).Ellipse(11.5f, 15.2f, 1.6f, 1.6f, H("fff6c0"));
                });
                case ItemId.AmeYokai: return Make("objet_ame", c =>
                {
                    c.Ellipse(12f, 8f, 7.5f, 7f, H("6d2f96")).Ellipse(13f, 14f, 4.5f, 6f, H("6d2f96")).Rect(13, 18, 3, 4, H("6d2f96"));
                    c.Ellipse(11.5f, 8f, 5.8f, 5.6f, H("a864d8")).Ellipse(12.5f, 13f, 3f, 4.4f, H("a864d8")).Ellipse(11f, 7.5f, 3.8f, 3.6f, H("e3c8fa"));
                    c.Rect(8, 7, 2, 3, Ink).Rect(13, 7, 2, 3, Ink).Rect(8, 9, 1, 1, H("ffffff")).Rect(13, 9, 1, 1, H("ffffff"));
                });
                case ItemId.Poisson: return Make("objet_poisson", c => Fish(c, "46688c", "7fa3c4", "dbe9f4"));
                case ItemId.Koi: return Make("objet_koi", c => { Fish(c, "c8741c", "f7b23c", "fff0c0"); c.Ellipse(11f, 14f, 3f, 2f, H("e2503a")).Ellipse(7.5f, 10f, 1.6f, 1.2f, H("e2503a")); });
                case ItemId.Sushi: return Make("objet_sushi", c =>
                {
                    c.Rect(1, 1, 22, 3, H("7a4a28")).Rect(1, 3, 22, 1, H("b98350"));
                    c.Ellipse(12f, 8.5f, 10f, 4.5f, H("d9d4c8")).Ellipse(11.5f, 9f, 9f, 4f, H("fbf8f0"));
                    c.Ellipse(12f, 13.5f, 11f, 4.6f, H("d95a34")).Ellipse(11.5f, 14.3f, 9.8f, 3.6f, H("f88a5c"));
                    foreach (int x in new[] { 4, 7, 15, 18 }) Line(c, x, 12, x + 2, 16, 1, H("ffc6a8"));
                    c.Rect(10, 5, 4, 13, H("24382c")).Rect(11, 5, 1, 13, H("3d5a48"));
                });
                case ItemId.Soupe: return Make("objet_soupe", c => { Bowl(c, "e9d3a0", "fff0c8"); c.Ellipse(15f, 11.5f, 2f, 1f, H("f7a8c0")).Rect(6, 11, 2, 1, H("4fae62")); });
                case ItemId.Ragout: return Make("objet_ragout", c => { Bowl(c, "c9702c", "ffb85a"); c.Ellipse(14f, 11.5f, 2f, 1.2f, H("bfe8ff")).Rect(7, 11, 2, 1, H("e2503a")); });

                // Les nouveaux objets
                case ItemId.Onigiri: return Make("objet_onigiri", c =>
                {
                    for (int y = 0; y < 18; y++) { int half = Mathf.RoundToInt(Mathf.Lerp(10.5f, 2.5f, Mathf.Pow(y / 17f, 1.3f))); c.Rect(12 - half, 2 + y, half * 2, 1, H(y < 2 ? "d9d4c8" : "fbf8f0")); }
                    c.Rect(8, 2, 8, 8, H("24382c")).Rect(9, 3, 1, 6, H("3d5a48")).Rect(7, 13, 2, 1, H("e3ded2")).Rect(15, 11, 2, 1, H("e3ded2")).Ellipse(12f, 14f, 1.8f, 1.8f, H("d9485a"));
                });
                case ItemId.Dango: return Make("objet_dango", c =>
                {
                    Line(c, 1, 1, 21, 21, 1, H("b98350"));
                    int i = 0;
                    foreach (var (d, m, l) in new[] { ("5f9a48", "8fcf6a", "c8f0a8"), ("d9ceb0", "fbf5e4", "ffffff"), ("d8799a", "f7a8c0", "ffe0ea") })
                    { float x = 6.5f + i * 5.2f; c.Ellipse(x, x, 4.2f, 4.2f, H(d)).Ellipse(x - 0.4f, x + 0.5f, 3.3f, 3.3f, H(m)).Ellipse(x - 1.4f, x + 1.4f, 1.1f, 1.1f, H(l)); i++; }
                });
                case ItemId.ElixirLune: return Make("objet_elixir", c =>
                {
                    Orb(c, 12f, 8f, 7f, "33407e", "6a82e0", "c8d6ff");
                    c.Rect(10, 14, 4, 5, H("b8d0f0")).Rect(9, 16, 6, 1, H("e0b860")).Rect(10, 19, 4, 3, H("a87142")).Ellipse(13f, 7f, 3f, 3f, H("ffe98a")).Ellipse(14.4f, 7.8f, 2.5f, 2.5f, H("6a82e0"));
                });
                case ItemId.Encens: return Make("objet_encens", c =>
                {
                    c.Ellipse(12f, 7f, 9f, 5.5f, H("3f7a6a")).Ellipse(11f, 7.5f, 7.6f, 4.2f, H("62ab94")).Rect(0, 9, 24, 15, None).Rect(2, 8, 20, 2, H("e0b860")).Rect(6, 1, 2, 2, H("3f7a6a")).Rect(16, 1, 2, 2, H("3f7a6a"));
                    foreach (int x in new[] { 8, 12, 16 }) { c.Rect(x, 10, 1, 7, H("8a4a3a")); c.Rect(x, 16, 1, 2, H("ff9a4a")); }
                    foreach (var (x, y) in new[] { (12, 19), (13, 20), (13, 21), (12, 22), (8, 19), (7, 20), (16, 19), (17, 20) }) c.Set(x, y, H("e6eef7"));
                });
                case ItemId.Fumigene: return Make("objet_fumigene", c =>
                {
                    Orb(c, 11f, 9f, 8f, "2c2a3a", "4c4a60", "8a88a4"); c.Rect(4, 7, 14, 2, H("a33f52")).Rect(9, 16, 4, 3, H("b98350")); Line(c, 12, 18, 16, 20, 1, H("e8dcc0"));
                    c.Rect(17, 20, 2, 2, H("ffcf5a"));
                });
                case ItemId.PerleBraise: return Make("objet_perle0", c => { Orb(c, 12f, 11f, 9f, "a8321c", "f0702c", "ffd36b"); c.Ellipse(14f, 8f, 2.6f, 3.4f, H("ffb04a")); });
                case ItemId.PerleMaree: return Make("objet_perle1", c => { Orb(c, 12f, 11f, 9f, "1f5a8c", "3fa0dc", "c8f0ff"); c.Rect(6, 7, 4, 1, H("c8f0ff")).Rect(9, 8, 5, 1, H("c8f0ff")).Rect(13, 7, 4, 1, H("c8f0ff")); });
                case ItemId.PerleFoudre: return Make("objet_perle2", c => { Orb(c, 12f, 11f, 9f, "8a6a14", "e8bc34", "fff6c0"); Line(c, 15, 16, 12, 12, 1, H("5a3c8c")); Line(c, 12, 11, 16, 11, 1, H("5a3c8c")); Line(c, 16, 10, 12, 5, 1, H("5a3c8c")); });
                default: return null;
            }
        }

        // ombre, couleur, éclat de chaque rune
        static readonly string[][] RuneColors =
        {
            new[] { "8a2418", "ff7a36", "ffe08a" }, new[] { "2a6aa0", "7ad4f8", "f0fdff" }, new[] { "9a7414", "ffdc4a", "fffbd0" }, new[] { "2a7a3a", "6ee07a", "e0ffd8" },
            new[] { "2a8a7a", "84f0d4", "f0fffa" }, new[] { "8a1a30", "f84a5c", "ffc8c0" }, new[] { "3a4a8a", "8ea4f0", "eef2ff" }, new[] { "9a3a88", "ff9ae0", "fff0fc" },
        };

        /// <summary>Une rune : un galet sombre, gravé d'un signe qui luit.</summary>
        static Sprite RuneIcon(int kind) => Make("objet_rune" + kind, c =>
        {
            var k = RuneColors[kind];
            Color32 a = H(k[0]), b = H(k[1]), l = H(k[2]);
            c.Ellipse(12f, 11.5f, 8.6f, 10.4f, H("2c2838")).Ellipse(11.6f, 12.2f, 7.6f, 9.4f, H("4a4560")).Ellipse(9f, 17f, 3.4f, 2.6f, H("716a90"));
            void Sign(int x0, int y0, int x1, int y1) { Line(c, x0, y0, x1, y1, 3, a); }
            void Core(int x0, int y0, int x1, int y1) { Line(c, x0 + 1, y0 + 1, x1 + 1, y1 + 1, 1, b); }
            var lines = kind == 0 ? new[] { (7, 5, 10, 16), (10, 16, 15, 5), (10, 4, 11, 10) } : kind == 1 ? new[] { (10, 4, 10, 17), (5, 7, 15, 14), (15, 7, 5, 14) }
                : kind == 2 ? new[] { (13, 17, 8, 11), (8, 11, 13, 10), (13, 10, 8, 4) } : kind == 3 ? new[] { (10, 4, 10, 17), (10, 11, 5, 15), (10, 9, 15, 13) }
                : kind == 4 ? new[] { (5, 14, 14, 15), (5, 10, 15, 11), (6, 6, 12, 7) } : kind == 5 ? new[] { (10, 4, 10, 17), (10, 17, 6, 12), (10, 17, 14, 12) }
                : kind == 6 ? new[] { (5, 15, 15, 15), (5, 15, 10, 4), (15, 15, 10, 4) } : new[] { (10, 17, 5, 11), (5, 11, 10, 5), (10, 5, 15, 11), (15, 11, 10, 17) };
            foreach (var (x0, y0, x1, y1) in lines) Sign(x0, y0, x1, y1);
            foreach (var (x0, y0, x1, y1) in lines) Core(x0, y0, x1, y1);
            c.Rect(11, 11, 1, 1, l).Rect(lines[0].Item3 + 1, lines[0].Item4 + 1, 1, 1, l);
        });

        static readonly string[][] FishColors =
        {
            new[] { "7c8ea4", "b8c8d8", "f4f9ff" }, new[] { "5f4430", "94704c", "d9bf94" }, new[] { "3f7a5c", "74b48c", "f2d9c0" }, new[] { "a8502a", "e08a44", "ffe0a0" },
            new[] { "2c2a4a", "565490", "a8a4e0" }, new[] { "4a90b8", "a0dcf4", "ffffff" }, new[] { "2f5f9c", "5a98dc", "c0e4ff" }, new[] { "c8741c", "f7b23c", "fff0c0" },
        };

        /// <summary>Le dessin d'une pièce de la collection (8 poissons, puis 12 objets anciens).</summary>
        public static Sprite Relic(int i) => Make("relique_" + i, c =>
        {
            if (i < FishColors.Length) { Fish(c, FishColors[i][0], FishColors[i][1], FishColors[i][2]); return; }
            switch (i - FishColors.Length)
            {
                case 0: c.Ellipse(12f, 12f, 9.5f, 9.5f, H("8a6424")).Ellipse(12f, 12.4f, 8f, 8f, H("c99a3c")).Rect(9, 9, 6, 6, H("8a6424")).Rect(10, 10, 4, 4, None).Rect(6, 16, 3, 1, H("ffe39a")); break;
                case 1: c.Ellipse(12f, 14f, 10f, 7f, H("d9c8e0")).Ellipse(11f, 16f, 7f, 4f, H("fbf2ff")).Rect(0, 0, 24, 12, None); for (int x = 3; x < 21; x += 3) c.Rect(x, 4, 2, 9, H("e8dcee")); c.Ellipse(12f, 16f, 2f, 2f, H("f08cb0")); break;
                case 2: c.Ellipse(12f, 12f, 7f, 8f, H("a87a20")).Ellipse(11f, 13f, 5f, 6f, H("e0b04a")).Rect(3, 4, 18, 3, H("c8922c")).Rect(11, 20, 3, 3, H("a33f52")).Rect(11, 2, 3, 2, H("6a4630")); Line(c, 14, 8, 12, 12, 1, Ink); Line(c, 12, 12, 15, 16, 1, Ink); break;
                case 3: c.Ellipse(12f, 12f, 10f, 9f, H("4a6a8c")).Ellipse(11f, 12f, 8f, 7f, H("7098bc")).Rect(0, 13, 24, 11, None).Rect(2, 12, 20, 2, H("a8c8e0")).Rect(8, 2, 8, 2, H("36506c")); Line(c, 8, 12, 11, 7, 1, H("ffd85a")); Line(c, 11, 7, 10, 4, 1, H("ffd85a")); Line(c, 11, 7, 17, 9, 1, H("ffd85a")); break;
                case 4: c.Rect(4, 4, 16, 16, H("d9ceb0")).Rect(4, 6, 14, 14, H("f6efdc")); foreach (int x in new[] { 7, 13 }) foreach (int y in new[] { 7, 11, 15 }) c.Rect(x, y, 2, 2, H("4a3a3a")); break;
                case 5: c.Ellipse(19f, 8f, 3f, 5f, H("8e8a9c")).Ellipse(12f, 6f, 7f, 5f, H("8e8a9c")).Ellipse(11f, 13f, 5f, 5f, H("a5a1b4")).Rect(6, 16, 3, 5, H("a5a1b4")).Rect(13, 16, 3, 5, H("8e8a9c")).Rect(8, 13, 1, 1, Ink).Rect(13, 13, 1, 1, Ink).Rect(10, 11, 2, 1, Ink).Rect(8, 8, 7, 2, H("a33f52")); break;
                case 6: Line(c, 8, 8, 19, 19, 2, H("8a5a30")); Line(c, 9, 11, 18, 20, 1, H("d9a56c")); c.Ellipse(6f, 6f, 3.6f, 3.6f, H("e8dcc0")).Ellipse(4.5f, 4.5f, 2.6f, 2.6f, H("2c2a3a")).Rect(8, 8, 3, 3, H("e0b860")); break;
                case 7: c.Ellipse(12f, 12f, 9f, 10f, H("d9ceb0")).Ellipse(11.5f, 12.5f, 8f, 9f, H("fbf5e4")).Rect(6, 13, 4, 2, Ink).Rect(14, 13, 4, 2, Ink).Rect(9, 6, 6, 2, H("c0392b")).Rect(6, 17, 3, 1, H("c0392b")).Rect(15, 17, 3, 1, H("c0392b")); Line(c, 13, 21, 11, 16, 1, Ink); Line(c, 11, 16, 13, 11, 1, Ink); break;
                case 8: c.Rect(6, 2, 12, 3, H("6a4630")).Rect(7, 5, 10, 11, H("ffcf5a")).Rect(9, 6, 6, 8, H("fff1b0")).Rect(7, 5, 1, 11, H("6a4630")).Rect(16, 5, 1, 11, H("6a4630")).Rect(5, 16, 14, 2, H("6a4630")).Rect(8, 18, 8, 2, H("8a6040")).Rect(10, 20, 4, 2, H("b8c4d0")); break;
                case 9: Orb(c, 12f, 12f, 8.5f, "3f86a0", "8ad4e0", "f0ffff"); c.Rect(6, 2, 12, 2, H("e0b860")); break;
                case 10: c.Ellipse(8f, 14f, 5.5f, 5.5f, H("7a3fb0")).Ellipse(16f, 14f, 5.5f, 5.5f, H("5a2c88")); for (int y = 0; y < 11; y++) c.Rect(12 - y, 2 + y, y * 2, 1, H(y % 3 == 0 ? "5a2c88" : "7a3fb0")); c.Ellipse(7.5f, 15f, 2.4f, 2.4f, H("d8a8ff")); Line(c, 13, 18, 11, 8, 1, H("ff9ae0")); break;
                default: c.Rect(3, 3, 18, 9, H("8a5a30")).Rect(3, 12, 18, 6, H("b07a44")).Rect(3, 11, 18, 2, H("e0b860")).Rect(3, 3, 2, 15, H("e0b860")).Rect(19, 3, 2, 15, H("e0b860")).Rect(10, 9, 4, 5, H("ffe39a")).Rect(11, 10, 2, 2, Ink).Rect(6, 18, 12, 2, H("ffd85a")).Rect(8, 20, 3, 1, H("fff1b0")); break;
            }
        });
    }
}
