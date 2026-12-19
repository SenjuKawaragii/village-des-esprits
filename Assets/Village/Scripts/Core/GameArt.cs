using System;
using System.Collections.Generic;
using UnityEngine;

namespace Village
{
    /// <summary>
    /// Les sprites du jeu gardés en mémoire.
    /// Quand le pack complet Ninja Adventure est là (Resources/NinjaPack), on prend ses images ;
    /// sinon (ou pour ce qui n'existe pas dans le pack), on garde les dessins faits en code.
    /// </summary>
    public static class GameArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (!cache.TryGetValue(key, out var s) || s == null)
                cache[key] = s = make();
            return s;
        }

        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        static readonly Color32 Ink = H("2b1d2a");
        static readonly Color32 Wood = H("8b5a2b"), WoodLight = H("c08a4f"), WoodDark = H("5e3b1c");
        static readonly Color32 Stone = H("8e8e9c"), StoneLight = H("b8b8c6"), StoneDark = H("5f5f6c");
        static readonly Color32 Leaf = H("4f9a3a"), LeafLight = H("7cc35a"), LeafDark = H("2f6b2a");

        // ------------------------------------------------------------------ Objets (icônes 16x16)

        public static Sprite ItemIcon(ItemId id) => Cached("item_" + id, () => Plus.BiomeDungeonArt.Trophy(id) ?? Decor.BiomeLifeArt.ItemIcon(id) ?? ItemArt.Icon(id) ?? PackItem(id) ?? Life.LifeArt.ItemIcon(id) ?? Plus.PlusArt.ItemIcon(id) ?? DrawItem(id).ToSprite("Icone_" + id, Center));

        /// <summary>Icône du pack complet (Resources/NinjaPack/Objets), ou null si elle n'existe pas.</summary>
        static Sprite PackItem(ItemId id)
        {
            switch (id)
            {
                case ItemId.Bois: return PackArt.Load("Objets/Bois");
                case ItemId.Pierre: return PackArt.Load("Objets/Pierre");
                case ItemId.GraineRadis: return PackArt.Load("Objets/GraineRadis");
                case ItemId.GraineLune: return PackArt.Load("Objets/GraineLune");
                case ItemId.Radis: return PackArt.Load("Objets/Radis");
                default: return null; // fleur de lune, âme de yokai : pas dans le pack, dessinées par le jeu
            }
        }

        static PixelCanvas DrawItem(ItemId id)
        {
            var c = new PixelCanvas(16, 16);
            switch (id)
            {
                case ItemId.Bois:
                    c.Rect(2, 5, 11, 6, Wood).Rect(2, 9, 11, 1, WoodLight).Rect(2, 5, 11, 1, WoodDark);
                    c.Ellipse(13f, 8f, 2f, 3f, WoodLight).Ellipse(13f, 8f, 1f, 1.5f, WoodDark);
                    break;
                case ItemId.Pierre:
                    c.Ellipse(8f, 7f, 6f, 4.5f, Stone).Ellipse(6.5f, 8.5f, 3f, 2f, StoneLight).Rect(9, 4, 4, 2, StoneDark);
                    break;
                case ItemId.GraineRadis:
                    Pouch(c, H("c9a46b"), H("e0c38f"), H("f06c9b"));
                    break;
                case ItemId.GraineLune:
                    Pouch(c, H("3b4a8a"), H("5a6bb0"), H("ffe066"));
                    break;
                case ItemId.Radis:
                    c.Ellipse(8f, 6f, 3.5f, 5f, H("f4f1e8")).Ellipse(7f, 7f, 1.5f, 3f, H("ffffff")).Rect(7, 1, 2, 1, H("e8a0b4"));
                    c.Rect(6, 11, 1, 4, LeafLight).Rect(8, 11, 1, 5, Leaf).Rect(10, 11, 1, 3, LeafLight);
                    break;
                case ItemId.FleurDeLune:
                    c.Rect(7, 1, 2, 7, Leaf).Rect(9, 4, 2, 1, LeafLight);
                    MoonFlower(c, 8f, 10f);
                    break;
                case ItemId.AmeYokai:
                    // Flamme d'âme violette (hitodama)
                    c.Ellipse(8f, 5.5f, 4.5f, 4.5f, H("8e44ad")).Ellipse(8f, 9f, 3f, 4.5f, H("8e44ad"));
                    c.Rect(7, 12, 2, 3, H("b57edc")).Rect(9, 11, 1, 2, H("b57edc"));
                    c.Ellipse(7f, 5f, 2.5f, 2.5f, H("d7b8f0")).Ellipse(6.5f, 5.5f, 1f, 1f, H("ffffff"));
                    break;
                case ItemId.Minerai:
                    // Pierre grise avec des éclats de fer rouillé
                    c.Ellipse(8f, 6.5f, 6f, 4.5f, StoneDark).Ellipse(7.5f, 7.5f, 5f, 3.5f, Stone).Ellipse(6f, 8.5f, 2f, 1.5f, StoneLight);
                    c.Rect(5, 5, 2, 2, H("c46a3a")).Rect(9, 8, 2, 1, H("e08a50")).Rect(10, 5, 2, 2, H("a8552c")).Set(7, 9, H("e08a50"));
                    break;
                case ItemId.Lingot:
                    // Lingot de fer : un trapèze gris-bleu brillant
                    c.Rect(2, 4, 12, 4, H("5c6680")).Rect(3, 8, 10, 3, H("8a96b4")).Rect(4, 9, 6, 1, H("c9d2e8")).Rect(2, 4, 12, 1, H("3f475c"));
                    break;
                case ItemId.Cristal:
                    // Cristal d'esprit bleu-violet
                    c.Rect(6, 2, 4, 11, H("6d7cf0")).Rect(7, 13, 2, 2, H("6d7cf0")).Rect(6, 1, 4, 1, H("4a54b8"));
                    c.Rect(3, 3, 3, 6, H("9b7cf0")).Rect(4, 9, 1, 2, H("9b7cf0")).Rect(10, 2, 3, 7, H("8fb0ff")).Rect(11, 9, 1, 2, H("8fb0ff"));
                    c.Rect(7, 4, 1, 7, H("e3ecff")).Rect(11, 4, 1, 3, H("ffffff"));
                    break;
                case ItemId.Soupe:
                case ItemId.Ragout:
                    // Un bol fumant (soupe claire ou ragoût doré)
                    bool ragout = id == ItemId.Ragout;
                    c.Ellipse(8f, 7f, 6.5f, 2.5f, ragout ? H("d98a3a") : H("e9d3a0")).Ellipse(6f, 7.5f, 1.5f, 0.8f, ragout ? H("ffd36b") : H("f06c9b"));
                    c.Rect(2, 3, 12, 4, H("a8332a")).Rect(4, 1, 8, 2, H("7a2420")).Rect(3, 5, 4, 1, H("d9574a"));
                    c.Set(6, 11, H("ffffff")); c.Set(7, 12, H("e6eef7")); c.Set(10, 11, H("ffffff")); c.Set(9, 13, H("e6eef7"));
                    if (ragout) { c.Set(9, 8, H("a8e6ff")); c.Set(10, 7, H("e3f8ff")); }
                    break;
                case ItemId.Talisman:
                    // Ofuda : bande de papier blanc avec un sceau rouge
                    c.Rect(5, 1, 6, 14, H("f6efdc")).Rect(10, 1, 1, 14, H("d9ceb0"));
                    c.Rect(6, 11, 4, 3, H("c0392b")).Rect(7, 12, 2, 1, H("f6efdc"));
                    c.Rect(7, 4, 2, 1, H("2b1d2a")).Rect(7, 6, 2, 1, H("2b1d2a")).Rect(8, 3, 1, 5, H("2b1d2a"));
                    break;
            }
            return c.Outline(Ink);
        }

        static void Pouch(PixelCanvas c, Color32 body, Color32 light, Color32 dot)
        {
            c.Ellipse(8f, 6f, 5f, 5f, body).Ellipse(6.5f, 7.5f, 2f, 2f, light);
            c.Rect(6, 10, 4, 3, body).Rect(5, 12, 6, 1, WoodDark);
            c.Set(9, 5, dot); c.Set(10, 6, dot); c.Set(8, 4, dot);
        }

        static void MoonFlower(PixelCanvas c, float cx, float cy)
        {
            Color32 petal = H("a8e6ff"), petalLight = H("e3f8ff");
            c.Ellipse(cx - 2.5f, cy, 2f, 2f, petal).Ellipse(cx + 2.5f, cy, 2f, 2f, petal);
            c.Ellipse(cx, cy + 2.5f, 2f, 2f, petal).Ellipse(cx, cy - 2.5f, 2f, 2f, petal);
            c.Ellipse(cx - 2.5f, cy + 0.5f, 1f, 1f, petalLight);
            c.Ellipse(cx, cy, 1.3f, 1.3f, H("ffe066"));
        }

        // ------------------------------------------------------------------ Décor

        public static Sprite Stump() => PackArt.Has && PackArt.Instance.souche != null ? PackArt.Instance.souche : Cached("stump", () =>
        {
            var c = new PixelCanvas(16, 16);
            c.Rect(5, 1, 6, 5, Wood).Rect(10, 1, 1, 5, WoodDark);
            c.Ellipse(8f, 6f, 3f, 1.5f, WoodLight).Ellipse(8f, 6f, 1f, 0.6f, WoodDark);
            return c.Outline(Ink).ToSprite("Souche", new Vector2(0.5f, 0.03f));
        });

        public static Sprite Cursor() => Cached("cursor", () =>
        {
            var c = new PixelCanvas(16, 16);
            Color32 w = new Color32(255, 255, 255, 200);
            foreach (var (x, y) in new[] { (0, 0), (15, 0), (0, 15), (15, 15) })
            {
                int dx = x == 0 ? 1 : -1, dy = y == 0 ? 1 : -1;
                for (int i = 0; i < 4; i++) { c.Set(x + dx * i, y, w); c.Set(x, y + dy * i, w); }
            }
            return c.ToSprite("Curseur", Center);
        });

        public static Sprite White() => Cached("white", () =>
        {
            var c = new PixelCanvas(4, 4).Rect(0, 0, 4, 4, new Color32(255, 255, 255, 255));
            return c.ToSprite("Blanc", Center);
        });

        // ------------------------------------------------------------------ Bâtiments

        public static Sprite Building(BuildingId id) =>
            HouseArt.Building(id) ?? Cached("building_" + id, () =>
        {
            switch (id)
            {
                case BuildingId.Parcelle: return Soil(false);
                case BuildingId.Cloture: return PackArt.Load("Decor/Cloture") ?? Fence();
                case BuildingId.Lanterne: return PackArt.Load("Decor/Lanterne") ?? Lantern();
                case BuildingId.Chemin: return PathTile();
                case BuildingId.Dalles: return CobbleTile(3);
            }
            var drawn = Life.LifeArt.Building(id) ?? Plus.PlusArt.Building(id) ?? global::Village.Building.BuildArt.Building(id);
            if (drawn != null) return drawn;
            var info = BuildingDatabase.Get(id);
            var s = info.sprite != null ? PackArt.Load(info.sprite) : null;
            if (s != null) return s;
            // Image du pack absente : un dessin simple de la bonne taille
            return info.house ? House() : Crate(info.size.x);
        });

        /// <summary>Le chemin de terre : une tuile du pack (sans les brins d'herbe), ou de la terre dessinée.</summary>
        public static Sprite PathTile() => Cached("path_tile", () =>
        {
            var px = DirtPixels();
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Chemin" };
            tex.SetPixels(px);
            tex.Apply();
            var s = Sprite.Create(tex, new Rect(0, 0, 16, 16), Bottom, 16f, 0, SpriteMeshType.FullRect);
            s.name = "Chemin";
            return s;
        });

        /// <summary>16x16 pixels de terre de chemin (le jeu s'en sert aussi pour les grandes routes du village).</summary>
        public static Color[] DirtPixels()
        {
            var src = PackArt.Load("Decor/SolTerre");
            Color[] px = null;
            if (src != null && src.texture.isReadable)
            {
                var r = src.textureRect;
                px = src.texture.GetPixels((int)r.x, (int)r.y, 16, 16);
            }
            if (px == null)
            {
                px = new Color[256];
                var rnd = new System.Random(3);
                for (int i = 0; i < 256; i++) px[i] = rnd.Next(7) == 0 ? new Color(0.48f, 0.33f, 0.21f) : new Color(0.6f, 0.43f, 0.28f);
            }
            // On remplace les brins d'herbe (pixels verts) par de la terre
            var dirt = new Color(0.62f, 0.44f, 0.3f);
            for (int i = 0; i < px.Length; i++)
                if (px[i].g > px[i].r || px[i].a < 0.9f) px[i] = dirt;
            return px;
        }

        /// <summary>Dalles de pierre (pavés), pour les places du village.</summary>
        public static Sprite CobbleTile(int seed) => Cached("cobble_" + seed, () =>
        {
            var px = CobblePixels(seed);
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Dalles" };
            tex.SetPixels(px);
            tex.Apply();
            var s = Sprite.Create(tex, new Rect(0, 0, 16, 16), Bottom, 16f, 0, SpriteMeshType.FullRect);
            s.name = "Dalles";
            return s;
        });

        public static Color[] CobblePixels(int seed)
        {
            var px = new Color[256];
            Color joint = new Color(0.36f, 0.34f, 0.38f), stone = new Color(0.66f, 0.64f, 0.66f), light = new Color(0.78f, 0.76f, 0.76f), dark = new Color(0.54f, 0.52f, 0.56f);
            var rnd = new System.Random(seed * 17 + 5);
            // 4 rangées de pierres de largeur variable, joints décalés
            for (int row = 0; row < 4; row++)
            {
                int y0 = row * 4, x = -(row % 2) * 3;
                while (x < 16)
                {
                    int w = 4 + rnd.Next(3);
                    Color tone = rnd.Next(3) == 0 ? dark : stone;
                    for (int yy = 0; yy < 4; yy++)
                        for (int xx = 0; xx < w; xx++)
                        {
                            int px0 = x + xx, py = y0 + yy;
                            if (px0 < 0 || px0 >= 16) continue;
                            bool j = yy == 0 || xx == 0;
                            px[py * 16 + px0] = j ? joint : (yy == 3 && xx < w - 1 ? light : tone);
                        }
                    x += w;
                }
            }
            return px;
        }

        /// <summary>Dessin de secours : une caisse en bois de la bonne largeur.</summary>
        static Sprite Crate(int cells)
        {
            int w = Mathf.Max(1, cells) * 16;
            var c = new PixelCanvas(w, 14);
            c.Rect(1, 0, w - 2, 13, Wood).Rect(1, 10, w - 2, 3, WoodLight).Rect(1, 0, w - 2, 2, WoodDark);
            for (int x = 8; x < w - 2; x += 8) c.Rect(x, 0, 1, 13, WoodDark);
            return c.Outline(Ink).ToSprite("Caisse", Bottom);
        }

        public static Sprite SoilSprite(bool watered) => Cached("soil_" + watered, () => Soil(watered));

        static Sprite Soil(bool watered) => PackSoil(watered) ?? DrawnSoil(watered);

        /// <summary>
        /// Terre du champ du pack complet, avec des sillons ; plus foncée quand elle est arrosée.
        /// </summary>
        static Sprite PackSoil(bool watered)
        {
            var src = PackArt.Load("Decor/Parcelle");
            if (src == null || !src.texture.isReadable) return null;
            var r = src.textureRect;
            var px = src.texture.GetPixels((int)r.x, (int)r.y, 16, 16);
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    var c = px[y * 16 + x];
                    bool edge = x == 0 || x == 15 || y == 0 || y == 15;
                    bool furrow = y % 4 == 2 && x > 1 && x < 14;
                    float k = (watered ? 0.62f : 1f) * (furrow ? 0.78f : 1f) * (edge ? 0.85f : 1f);
                    px[y * 16 + x] = new Color(c.r * k, c.g * k, c.b * k, c.a);
                }
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels(px);
            tex.Apply();
            var s = Sprite.Create(tex, new Rect(0, 0, 16, 16), Bottom, 16f, 0, SpriteMeshType.FullRect);
            s.name = watered ? "Parcelle_arrosee" : "Parcelle";
            return s;
        }

        static Sprite DrawnSoil(bool watered)
        {
            Color32 dirt = watered ? H("4e3420") : H("7a5230");
            Color32 furrow = watered ? H("3a2617") : H("5e3e24");
            var c = new PixelCanvas(16, 16).Rect(1, 1, 14, 14, dirt);
            for (int y = 3; y < 15; y += 4) c.Rect(2, y, 12, 1, furrow);
            c.Speckle(watered ? 5 : 4, dirt, furrow, 8);
            return c.ToSprite(watered ? "Parcelle_arrosee" : "Parcelle", Bottom);
        }

        static Sprite Fence()
        {
            var c = new PixelCanvas(16, 16);
            c.Rect(2, 0, 3, 12, Wood).Rect(11, 0, 3, 12, Wood);
            c.Rect(0, 4, 16, 2, WoodLight).Rect(0, 8, 16, 2, WoodLight);
            c.Rect(4, 0, 1, 12, WoodDark).Rect(13, 0, 1, 12, WoodDark);
            return c.Outline(Ink).ToSprite("Cloture", Bottom);
        }

        static Sprite Lantern()
        {
            // Lanterne de pierre japonaise (tōrō), 16x32
            var c = new PixelCanvas(16, 32);
            c.Rect(3, 0, 10, 3, StoneDark).Rect(4, 1, 8, 2, Stone);          // socle
            c.Rect(6, 3, 4, 10, Stone).Rect(9, 3, 1, 10, StoneDark);          // pilier
            c.Rect(3, 13, 10, 2, Stone);                                      // plateau
            c.Rect(4, 15, 8, 6, Stone).Rect(6, 16, 4, 4, H("ffd36b"));        // boîte à lumière
            c.Rect(1, 21, 14, 2, StoneDark).Rect(3, 23, 10, 2, Stone).Rect(6, 25, 4, 2, StoneLight); // toit
            c.Rect(7, 27, 2, 2, Stone);
            return c.Outline(Ink).ToSprite("Lanterne", Bottom);
        }

        static Sprite House()
        {
            // Maison japonaise 48x48 (3 cases de large)
            var c = new PixelCanvas(48, 48);
            Color32 wall = H("e8d9b5"), wallShade = H("cdbb93"), frame = H("6b4226");
            Color32 roof = H("3d4a63"), roofLight = H("56698a"), roofDark = H("2a3346");
            Color32 window = H("ffe7a3"), door = H("4a2c19");

            c.Rect(3, 0, 42, 2, StoneDark);                 // fondation
            c.Rect(4, 2, 40, 22, wall);                     // murs
            c.Rect(4, 2, 40, 3, wallShade);
            for (int x = 4; x <= 43; x += 13) c.Rect(x, 2, 2, 22, frame); // poutres
            c.Rect(4, 22, 40, 2, frame);
            c.Rect(20, 2, 8, 14, door).Rect(23, 2, 1, 14, frame);           // porte coulissante
            c.Rect(8, 10, 8, 7, window).Rect(11, 10, 1, 7, frame).Rect(8, 13, 8, 1, frame);
            c.Rect(32, 10, 8, 7, window).Rect(35, 10, 1, 7, frame).Rect(32, 13, 8, 1, frame);

            // toit en pente, plus large que la maison
            for (int i = 0; i < 18; i++)
            {
                int y = 24 + i;
                int inset = i * 13 / 18;
                c.Rect(inset, y, 48 - inset * 2, 1, i % 3 == 0 ? roofDark : roof);
            }
            c.Rect(0, 24, 48, 2, roofDark).Rect(8, 36, 32, 1, roofLight).Rect(14, 41, 20, 2, roofDark);
            return c.Outline(Ink).ToSprite("Maison", new Vector2(0.5f, 0f));
        }

        // ------------------------------------------------------------------ Cultures

        /// <param name="stage">0 = semis, 1 = pousse, 2 = presque mûr, 3 = mûr</param>
        public static Sprite Crop(CropId crop, int stage) => Cached($"crop_{crop}_{stage}", () =>
        {
            var c = new PixelCanvas(16, 16);
            switch (stage)
            {
                case 0:
                    c.Rect(7, 3, 1, 2, LeafLight).Rect(8, 4, 1, 2, Leaf);
                    break;
                case 1:
                    c.Rect(7, 3, 2, 4, Leaf).Rect(5, 6, 2, 2, LeafLight).Rect(9, 6, 2, 2, LeafLight);
                    break;
                case 2:
                    c.Rect(7, 3, 2, 6, Leaf).Rect(4, 6, 3, 3, LeafLight).Rect(9, 6, 3, 3, LeafLight).Rect(6, 9, 4, 2, Leaf);
                    if (crop == CropId.FleurDeLune) c.Ellipse(8f, 12f, 2f, 2f, H("5a6bb0"));
                    break;
                default:
                    if (crop == CropId.Radis)
                    {
                        c.Ellipse(8f, 4.5f, 3f, 2.5f, H("f4f1e8")).Rect(7, 4, 1, 1, H("ffffff"));
                        c.Rect(5, 7, 2, 5, LeafLight).Rect(7, 7, 2, 7, Leaf).Rect(9, 7, 2, 4, LeafLight);
                    }
                    else
                    {
                        c.Rect(7, 2, 2, 7, Leaf).Rect(4, 4, 3, 2, LeafLight).Rect(9, 5, 3, 2, LeafLight);
                        MoonFlower(c, 8f, 11.5f);
                    }
                    break;
            }
            return c.Outline(LeafDark).ToSprite($"{crop}_{stage}", new Vector2(0.5f, 0f));
        });
    }
}
