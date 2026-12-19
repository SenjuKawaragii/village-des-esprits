using System;
using System.Collections.Generic;
using UnityEngine;

namespace Village.Life
{
    /// <summary>Les dessins de la vie du village : nouveaux objets, onsen, étang, aquarium, décorations des fêtes, météo.</summary>
    public static class LifeArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            s = make();
            cache[key] = s;
            return s;
        }

        static Color32 H(string hex) => PixelCanvas.Hex(hex);
        static readonly Color32 Ink = PixelCanvas.Hex("1b1626");
        static readonly Vector2 Center = new Vector2(0.5f, 0.5f), Bottom = new Vector2(0.5f, 0f);

        // ------------------------------------------------------------------ Objets (16x16)

        /// <summary>Icône d'un des nouveaux objets, ou null (l'objet est dessiné ailleurs).</summary>
        public static Sprite ItemIcon(ItemId id)
        {
            switch (id)
            {
                case ItemId.Planche: case ItemId.Brique: case ItemId.Papier: case ItemId.Canne:
                case ItemId.Poisson: case ItemId.Koi: case ItemId.Sushi:
                    return Cached("item_" + id, () => DrawItem(id).Outline(Ink).ToSprite("Icone_" + id, Center));
                default: return null;
            }
        }

        static PixelCanvas DrawItem(ItemId id)
        {
            var c = new PixelCanvas(16, 16);
            switch (id)
            {
                case ItemId.Planche:
                    c.Rect(1, 5, 14, 5, H("c08a52")).Rect(1, 9, 14, 1, H("e0b07a")).Rect(1, 5, 14, 1, H("8a5a30"));
                    c.Rect(3, 7, 4, 1, H("9a6a3a")).Rect(9, 6, 4, 1, H("9a6a3a"));
                    break;
                case ItemId.Brique:
                    c.Rect(1, 4, 14, 8, H("b4553a")).Rect(1, 11, 14, 1, H("d87a5a")).Rect(1, 4, 14, 1, H("7a3020"));
                    c.Rect(1, 8, 14, 1, H("d9c4a8")).Rect(7, 4, 1, 4, H("d9c4a8")).Rect(4, 8, 1, 4, H("d9c4a8")).Rect(11, 8, 1, 4, H("d9c4a8"));
                    break;
                case ItemId.Papier:
                    c.Rect(3, 1, 10, 14, H("f6efdc")).Rect(3, 1, 1, 14, H("d9ceb0")).Rect(10, 11, 3, 4, H("e3d8bc"));
                    c.Rect(5, 9, 5, 1, H("cfc3a4")).Rect(5, 6, 6, 1, H("cfc3a4")).Rect(5, 3, 4, 1, H("cfc3a4"));
                    break;
                case ItemId.Canne:
                    for (int i = 0; i < 12; i++) c.Set(2 + i, 2 + i, H("8a5a30"));
                    for (int i = 0; i < 9; i++) c.Set(3 + i, 2 + i, H("c08a52"));
                    c.Rect(13, 3, 1, 10, H("dfe8f0")).Ellipse(13.5f, 3f, 1.5f, 1.5f, H("e74c3c")).Set(13, 4, H("ffffff"));
                    break;
                case ItemId.Poisson:
                    c.Ellipse(7f, 8f, 5.5f, 3.2f, H("6f8fb0")).Ellipse(7f, 7f, 4f, 1.5f, H("b8cfe0"));
                    c.Rect(12, 6, 3, 5, H("4f6f90")).Rect(6, 10, 3, 1, H("4f6f90")); c.Set(4, 9, H("1b1626"));
                    break;
                case ItemId.Koi:
                    c.Ellipse(7f, 8f, 5.5f, 3.2f, H("f0a030")).Ellipse(6f, 7.5f, 2f, 1.5f, H("ffffff")).Ellipse(9.5f, 9f, 1.5f, 1f, H("e74c3c"));
                    c.Rect(12, 6, 3, 5, H("e08a20")); c.Set(4, 9, H("1b1626")); c.Set(3, 7, H("ffe9a0"));
                    break;
                case ItemId.Sushi:
                    c.Rect(2, 3, 12, 5, H("f4f1e8")).Rect(2, 3, 12, 1, H("d9d4c8"));
                    c.Rect(1, 7, 14, 4, H("f07a50")).Rect(2, 9, 12, 1, H("ffb090")).Rect(4, 8, 1, 2, H("ffd0b8")).Rect(9, 8, 1, 2, H("ffd0b8"));
                    c.Rect(7, 3, 3, 8, H("2a3a2a"));
                    break;
            }
            return c;
        }

        // ------------------------------------------------------------------ Constructions

        /// <summary>Le dessin d'une construction de la vie du village (null = image du pack).</summary>
        public static Sprite Building(BuildingId id)
        {
            switch (id)
            {
                case BuildingId.Onsen: return Onsen();
                case BuildingId.Etabli: return WorkbenchArt.Bench();
                case BuildingId.Etang: return Pond(3, 2, 7);
                case BuildingId.Aquarium: return Aquarium();
                default: return null;
            }
        }

        public static Sprite Onsen() => Cached("onsen", () =>
        {
            var c = new PixelCanvas(64, 48);
            Color32 stone = H("8e8a98"), stoneL = H("b6b2c0"), stoneD = H("5f5b6a");
            // Palissade de bambou au fond
            for (int x = 2; x < 62; x += 4) c.Rect(x, 26, 3, 20, H("7aa04a")).Rect(x, 26, 1, 20, H("a8c870")).Rect(x, 34, 3, 1, H("4f7a30"));
            c.Rect(1, 42, 62, 2, H("8a5a30"));
            // Bassin de pierres
            c.Ellipse(32f, 15f, 30f, 14f, stoneD).Ellipse(32f, 16f, 28.5f, 12.5f, stone);
            c.Ellipse(32f, 15f, 24f, 9.5f, H("3a8fa8")).Ellipse(32f, 16f, 22f, 8f, H("5cc0d0")).Ellipse(26f, 18f, 9f, 3f, H("9ae6ec"));
            var rnd = new System.Random(3);
            for (int i = 0; i < 22; i++)
            {
                double a = i / 22.0 * Math.PI * 2;
                float x = 32f + (float)Math.Cos(a) * 27f, y = 15f + (float)Math.Sin(a) * 11.5f;
                c.Ellipse(x, y, 3f + (float)rnd.NextDouble(), 2.2f, stone).Ellipse(x - 0.8f, y + 0.6f, 1.2f, 0.9f, stoneL);
            }
            // Petit seau de bois et serviette
            c.Rect(52, 22, 6, 5, H("c08a52")).Rect(52, 26, 6, 1, H("8a5a30")).Rect(8, 22, 7, 3, H("f6efdc")).Rect(8, 22, 7, 1, H("d9ceb0"));
            return c.Outline(Ink).ToSprite("Onsen", Bottom);
        });

        public static Sprite Pond(int w, int h, int seed) => Cached($"etang_{w}_{h}_{seed}", () =>
        {
            int pw = w * 16, ph = h * 16 + 4;
            var c = new PixelCanvas(pw, ph);
            float cx = pw / 2f, cy = ph / 2f - 1f;
            c.Ellipse(cx, cy, pw / 2f - 0.5f, ph / 2f - 1f, H("6b8a3a"));                  // berge herbeuse
            c.Ellipse(cx, cy, pw / 2f - 2f, ph / 2f - 3f, H("8a7a5a"));                     // bord de terre
            c.Ellipse(cx, cy + 0.5f, pw / 2f - 3.5f, ph / 2f - 4.5f, H("2f6f9a"));          // eau profonde
            c.Ellipse(cx - 2f, cy + 1.5f, pw / 2f - 7f, ph / 2f - 7f, H("4a92c0"));
            var rnd = new System.Random(seed);
            for (int i = 0; i < 3 + w; i++)
            {
                float x = cx + (float)(rnd.NextDouble() - 0.5) * (pw - 14), y = cy + (float)(rnd.NextDouble() - 0.5) * (ph - 12);
                if (rnd.Next(3) == 0) c.Rect((int)x, (int)y, 4, 1, H("a8dcf0"));
                else { c.Ellipse(x, y, 2.2f, 1.5f, H("4f9a3a")); c.Set((int)x, (int)y, H("2f6b2a")); }
            }
            c.Ellipse(cx + pw / 4f, cy + 2f, 1.5f, 1.5f, H("f4a0c0"));                      // une fleur de lotus
            return c.Outline(Ink).ToSprite("Étang", new Vector2(0.5f, 0.06f));
        });

        public static Sprite Aquarium() => Cached("aquarium", () =>
        {
            var c = new PixelCanvas(32, 26);
            c.Rect(1, 0, 30, 6, H("8a5a30")).Rect(1, 5, 30, 1, H("c08a52"));
            c.Rect(2, 6, 28, 18, H("9ad8ec")).Rect(3, 7, 26, 15, H("4aa8d0")).Rect(3, 7, 26, 3, H("c8b080"));
            c.Rect(6, 10, 1, 6, H("4f9a3a")).Rect(7, 12, 1, 5, H("7cc35a")).Rect(24, 10, 1, 8, H("4f9a3a"));
            c.Ellipse(14f, 16f, 3f, 1.6f, H("f0a030")); c.Set(17, 16, H("e08a20")); c.Set(13, 16, H("ffffff"));
            c.Ellipse(20f, 12f, 2.2f, 1.2f, H("e74c3c")).Set(22, 12, H("c0392b"));
            c.Rect(2, 23, 28, 1, H("d8f4fc")).Rect(4, 18, 1, 3, H("e8fbff"));
            return c.Outline(Ink).ToSprite("Aquarium", Bottom);
        });

        // ------------------------------------------------------------------ Fêtes

        /// <summary>Le grand objet de la fête, au milieu de la place.</summary>
        public static Sprite FestivalCenter(Season s) => Cached("fete_" + s, () =>
        {
            switch (s)
            {
                case Season.Printemps:
                {
                    // Un cerisier en fleurs et une nappe de pique-nique
                    var c = new PixelCanvas(48, 48);
                    c.Rect(21, 6, 6, 18, H("6a4630")).Rect(22, 6, 2, 18, H("8a6040"));
                    c.Ellipse(24f, 32f, 20f, 13f, H("e88ab0")).Ellipse(18f, 35f, 9f, 7f, H("f6b8d0")).Ellipse(31f, 30f, 8f, 6f, H("f6b8d0"));
                    var rnd = new System.Random(5);
                    for (int i = 0; i < 30; i++) c.Set(6 + rnd.Next(36), 22 + rnd.Next(22), H("ffe0ec"));
                    c.Rect(6, 0, 36, 6, H("c0392b"));
                    for (int x = 6; x < 42; x += 4) c.Rect(x, 0, 2, 6, H("f4f1e8"));
                    return c.Outline(Ink).ToSprite("Cerisier", Bottom);
                }
                case Season.Ete:
                {
                    // Un grand bambou avec des vœux de papier (tanzaku)
                    var c = new PixelCanvas(32, 56);
                    c.Rect(14, 0, 4, 56, H("6aa040")).Rect(14, 0, 1, 56, H("a8d070"));
                    for (int y = 8; y < 56; y += 10) c.Rect(13, y, 6, 1, H("3f6a28"));
                    for (int k = 0; k < 7; k++)
                    {
                        int x = k % 2 == 0 ? 4 + k : 20 + k % 5, y = 18 + k * 5;
                        c.Rect(x, y, 6, 1, H("4f8a30"));
                        Color32[] cols = { H("e74c3c"), H("f1c40f"), H("3498db"), H("9b59b6"), H("2ecc71") };
                        c.Rect(x + 2, y - 6, 3, 6, cols[k % cols.Length]);
                    }
                    return c.Outline(Ink).ToSprite("Bambou des vœux", Bottom);
                }
                case Season.Automne:
                {
                    // Une pyramide de dango sur un petit autel, pour la lune
                    var c = new PixelCanvas(32, 32);
                    c.Rect(4, 0, 24, 10, H("8a5a30")).Rect(4, 9, 24, 1, H("c08a52"));
                    c.Ellipse(16f, 13f, 10f, 3f, H("d9d4c8"));
                    float[] xs = { 10, 16, 22, 13, 19, 16 }, ys = { 15, 15, 15, 20, 20, 25 };
                    for (int i = 0; i < xs.Length; i++) c.Ellipse(xs[i], ys[i], 3f, 2.6f, H("f6f2e6")).Set((int)xs[i] - 1, (int)ys[i] + 1, H("ffffff"));
                    c.Rect(26, 10, 1, 18, H("c8b060")).Rect(25, 22, 3, 6, H("e8d890"));
                    return c.Outline(Ink).ToSprite("Dango pour la lune", Bottom);
                }
                default:
                {
                    // La cloche du nouvel an sous un petit toit
                    var c = new PixelCanvas(40, 48);
                    c.Rect(3, 0, 4, 40, H("6a4630")).Rect(33, 0, 4, 40, H("6a4630"));
                    c.Rect(0, 38, 40, 4, H("3a2618")).Rect(2, 42, 36, 4, H("5a3a26")).Rect(0, 41, 40, 1, H("8a6040"));
                    c.Ellipse(20f, 20f, 9f, 11f, H("8a7a3a")).Rect(11, 10, 18, 12, H("8a7a3a")).Rect(11, 10, 18, 2, H("5a4a20"));
                    c.Ellipse(17f, 22f, 2f, 6f, H("c8b060")).Rect(19, 32, 2, 6, H("3a2618"));
                    c.Rect(6, 14, 8, 2, H("c08a52"));
                    return c.Outline(Ink).ToSprite("Cloche du nouvel an", Bottom);
                }
            }
        });

        /// <summary>Une petite lanterne flottante (fête des étoiles) ou une étincelle de feu d'artifice.</summary>
        public static Sprite FloatingLantern() => Cached("lanterne_flottante", () =>
        {
            var c = new PixelCanvas(6, 8);
            c.Rect(0, 1, 6, 6, H("ff9a40")).Rect(1, 2, 4, 4, H("ffd080")).Rect(2, 0, 2, 1, H("8a5a30")).Rect(2, 7, 2, 1, H("8a5a30"));
            return c.ToSprite("Lanterne flottante", Center);
        });

        // ------------------------------------------------------------------ Météo et saisons

        public static Sprite Particle(WeatherFX.Kind k) => Cached("particule_" + k, () =>
        {
            switch (k)
            {
                case WeatherFX.Kind.Neige:
                {
                    var c = new PixelCanvas(2, 2);
                    c.Rect(0, 0, 2, 2, new Color32(250, 252, 255, 230));
                    return c.ToSprite("Flocon", Center);
                }
                case WeatherFX.Kind.Petales:
                {
                    var c = new PixelCanvas(3, 2);
                    c.Rect(0, 0, 3, 2, H("f6b8d0")).Set(2, 1, H("ffe0ec"));
                    return c.ToSprite("Pétale", Center);
                }
                case WeatherFX.Kind.Feuilles:
                {
                    var c = new PixelCanvas(3, 2);
                    c.Rect(0, 0, 3, 2, H("e07a30")).Set(0, 1, H("c0392b"));
                    return c.ToSprite("Feuille", Center);
                }
                case WeatherFX.Kind.Blizzard:
                {
                    var c = new PixelCanvas(3, 2);
                    c.Rect(0, 0, 3, 2, new Color32(250, 252, 255, 220));
                    return c.ToSprite("Flocon du blizzard", Center);
                }
                case WeatherFX.Kind.Sable:
                {
                    var c = new PixelCanvas(4, 1);
                    c.Rect(0, 0, 4, 1, new Color32(232, 190, 120, 200));
                    return c.ToSprite("Grain de sable", Center);
                }
                case WeatherFX.Kind.Cendre:
                {
                    var c = new PixelCanvas(2, 2);
                    c.Rect(0, 0, 2, 2, new Color32(90, 80, 86, 210));
                    c.Set(1, 1, new Color32(255, 140, 60, 230));
                    return c.ToSprite("Cendre", Center);
                }
                default:
                {
                    var c = new PixelCanvas(1, 4);
                    c.Rect(0, 0, 1, 4, new Color32(190, 215, 255, 150));
                    return c.ToSprite("Goutte", Center);
                }
            }
        });

        /// <summary>Un petit nuage de vapeur (onsen).</summary>
        public static Sprite Steam() => Cached("vapeur", () =>
        {
            var c = new PixelCanvas(8, 6);
            c.Ellipse(4f, 3f, 3.8f, 2.6f, new Color32(255, 255, 255, 120)).Ellipse(3f, 3.5f, 2f, 1.5f, new Color32(255, 255, 255, 170));
            return c.ToSprite("Vapeur", Center);
        });

        /// <summary>Le bouchon de la canne à pêche (et sa version qui plonge).</summary>
        public static Sprite Bobber(bool bite) => Cached("bouchon_" + bite, () =>
        {
            var c = new PixelCanvas(6, 7);
            if (bite) c.Rect(0, 0, 6, 2, H("a8dcf0")).Ellipse(3f, 3f, 2f, 1.5f, H("e74c3c"));
            else c.Ellipse(3f, 2f, 2.5f, 2f, H("e74c3c")).Rect(1, 3, 4, 2, H("ffffff")).Rect(2, 5, 2, 2, H("e74c3c"));
            return c.Outline(Ink).ToSprite("Bouchon", Center);
        });

        /// <summary>La bulle "!" au-dessus d'un villageois qui a une demande.</summary>
        public static Sprite Bubble(bool heart) => Cached("bulle_" + heart, () =>
        {
            var c = new PixelCanvas(9, 10);
            c.Ellipse(4.5f, 5.5f, 4.3f, 4.3f, H("ffffff")); c.Set(4, 0, H("ffffff")); c.Set(4, 1, H("ffffff"));
            if (heart) c.Ellipse(3f, 6.5f, 1.6f, 1.6f, H("e74c3c")).Ellipse(6f, 6.5f, 1.6f, 1.6f, H("e74c3c")).Rect(3, 4, 4, 2, H("e74c3c")).Set(4, 3, H("e74c3c"));
            else c.Rect(4, 5, 1, 4, H("e67e22")).Set(4, 3, H("e67e22"));
            return c.Outline(Ink).ToSprite("Bulle", new Vector2(0.5f, 0f));
        });

        /// <summary>Une flamme de renard (kitsunebi) lancée par Kurama.</summary>
        public static Sprite FoxFire() => Cached("kitsunebi", () =>
        {
            var c = new PixelCanvas(7, 9);
            c.Ellipse(3.5f, 3f, 3f, 3f, H("5ab8ff")).Ellipse(3.5f, 5f, 2f, 3.5f, H("5ab8ff")).Ellipse(3.5f, 3f, 1.6f, 1.8f, H("d8f0ff"));
            return c.ToSprite("Kitsunebi", Center);
        });

        /// <summary>Une queue de renard (pour montrer combien Kurama en a).</summary>
        public static Sprite Tail() => Cached("queue", () =>
        {
            var c = new PixelCanvas(6, 10);
            c.Ellipse(3f, 5f, 2.6f, 4.6f, H("f0a050")).Ellipse(3f, 8f, 2f, 2f, H("fff4e0"));
            return c.Outline(Ink).ToSprite("Queue", new Vector2(0.5f, 0.1f));
        });
    }
}
