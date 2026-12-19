using System;
using System.Collections.Generic;
using UnityEngine;
using Village.Decor;
using Village.Realms;

namespace Village.Plus
{
    /// <summary>
    /// Les dessins des mini-donjons des biomes (voir ZonesBiome) : le sol, les murs, les objets des énigmes
    /// (tonneau, bloc de grès, lanterne rouge, champignon lumineux, lianes, leviers) et les icônes des trophées.
    /// </summary>
    public static class BiomeDungeonArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Vector2 Center = new Vector2(0.5f, 0.5f), Bottom = new Vector2(0.5f, 0f);
        static readonly Color32 Ink = PixelCanvas.Hex("1b1626");
        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }

        // ------------------------------------------------------------------ Le sol et les murs

        /// <summary>Le sol de chaque donjon : celui du biome, en plus sombre (on est sous terre).</summary>
        static readonly Ground[] Floors = { Ground.Chemin, Ground.Automne, Ground.Glace, Ground.Mousse, Ground.Marais, Ground.Jungle, Ground.Sable, Ground.Cendre };

        static Color32[] atlas;

        public static Sprite Floor(int biome, int w, int h) => Cached($"sol_{biome}_{w}_{h}", () =>
        {
            atlas ??= BiomeArt.Atlas();
            int kind = (int)Floors[biome];
            int tw = w * 16, th = h * 16;
            var px = new Color32[tw * th];
            var rnd = new System.Random(4000 + biome);
            for (int cy = 0; cy < h; cy++)
                for (int cx = 0; cx < w; cx++)
                {
                    int t = rnd.Next(4); // une des quatre tuiles pleines
                    bool edge = cx == 0 || cy == 0 || cx == w - 1 || cy == h - 1;
                    float shade = (edge ? 0.55f : 0.74f) + (float)rnd.NextDouble() * 0.06f;
                    for (int y = 0; y < 16; y++)
                        for (int x = 0; x < 16; x++)
                        {
                            Color32 c = atlas[(kind * BiomeArt.Size + 1 + y) * BiomeArt.AtlasW + t * BiomeArt.Size + 1 + x];
                            px[(cy * 16 + y) * tw + cx * 16 + x] = new Color32((byte)(c.r * shade), (byte)(c.g * shade), (byte)(c.b * shade), 255);
                        }
                }
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Sol du donjon " + biome };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, tw, th), Vector2.zero, 16f, 0, SpriteMeshType.FullRect);
        });

        public static Sprite WallRock(int biome)
        {
            switch (biome)
            {
                case 2: return RealmArt.SnowRock(0);
                case 3: return BiomeArt.Rock(5);
                case 4: return BiomeArt.Rock(4);
                case 6: return BiomeArt.Rock(0);
                case 7: return VolcanoArt.Rock(0);
                default: return BiomeArt.Rock(1);
            }
        }

        /// <summary>Les petites choses posées par terre (k = 0 ou 1).</summary>
        public static Sprite Small(int biome, int k)
        {
            switch (biome)
            {
                case 0: return BiomeArt.Shell(k == 0 ? 0 : 2);
                case 1: return k == 0 ? BiomeArt.Fern(1) : BiomeArt.SmallMushrooms(2);
                case 3: return BiomeArt.SmallMushrooms(k);
                case 4: return k == 0 ? VillageArt.Reeds(0) : BiomeArt.Fern(2);
                case 5: return k == 0 ? BiomeArt.Fern(0) : VillageArt.Wildflowers(2);
                case 2: return k == 0 ? BiomeArt.Fern(1) : BiomeArt.Bones();
                default: return k == 0 ? BiomeArt.Bones() : BiomeArt.Fern(2);
            }
        }

        // ------------------------------------------------------------------ Les objets des énigmes

        public static Sprite Barrel() => Cached("tonneau", () =>
        {
            var c = new PixelCanvas(16, 18);
            c.Rect(2, 1, 12, 14, H("7c5438")).Rect(1, 3, 14, 10, H("7c5438")).Rect(4, 2, 3, 12, H("a27850"));
            c.Rect(1, 4, 14, 1, H("4a4a52")).Rect(1, 11, 14, 1, H("4a4a52"));
            c.Ellipse(8f, 14.5f, 5.5f, 1.6f, H("5a3a28")).Ellipse(8f, 14.5f, 3.5f, 0.9f, H("3e281c"));
            return c.Outline(Ink).ToSprite("Tonneau", Bottom);
        });

        public static Sprite Sandstone() => Cached("bloc_gres", () =>
        {
            var c = new PixelCanvas(16, 20);
            c.Rect(0, 0, 16, 14, H("c99a5a")).Rect(0, 14, 16, 6, H("e8c383")).Rect(2, 2, 12, 10, H("b5854a"));
            c.Ellipse(8f, 7f, 2.6f, 2.6f, H("ffd870")).Rect(7, 2, 2, 2, H("ffd870")).Rect(7, 10, 2, 2, H("ffd870")).Rect(3, 6, 2, 2, H("ffd870")).Rect(11, 6, 2, 2, H("ffd870"));
            return c.Outline(Ink).ToSprite("Bloc de grès", Bottom);
        });

        public static Sprite RedLantern(bool on) => Cached("lanterne_rouge_" + on, () =>
        {
            var c = new PixelCanvas(16, 24);
            c.Rect(7, 0, 2, 9, H("5a3a28")).Rect(4, 0, 8, 2, H("3e281c"));
            c.Ellipse(8f, 14f, 5.5f, 6f, on ? H("ff5a3a") : H("7a2a24"));
            if (on) c.Ellipse(7f, 15f, 2.2f, 3f, H("ffd0a0"));
            c.Rect(3, 12, 10, 1, on ? H("c83a2a") : H("4a1a18")).Rect(3, 16, 10, 1, on ? H("c83a2a") : H("4a1a18"));
            c.Rect(5, 19, 6, 2, H("2b1d2a")).Rect(5, 8, 6, 1, H("2b1d2a"));
            return c.Outline(Ink).ToSprite("Lanterne rouge", Bottom);
        });

        public static Sprite GlowShroom(bool on) => Cached("champignon_lumineux_" + on, () =>
        {
            var c = new PixelCanvas(14, 16);
            c.Rect(5, 1, 4, 6, H("e8dcc8")).Rect(5, 1, 1, 6, H("b8a890"));
            c.Ellipse(7f, 9f, 5.5f, 4f, on ? H("b07aff") : H("4a3a6a"));
            c.Ellipse(6f, 10f, 3f, 2f, on ? H("e0c8ff") : H("5e4c82"));
            c.Rect(3, 8, 2, 1, on ? H("ffffff") : H("6a5a8a")).Rect(9, 10, 2, 1, on ? H("ffffff") : H("6a5a8a")).Rect(7, 12, 1, 1, on ? H("ffffff") : H("6a5a8a"));
            return c.Outline(Ink).ToSprite("Champignon lumineux", Bottom);
        });

        public static Sprite Vines() => Cached("lianes", () =>
        {
            var c = new PixelCanvas(22, 26);
            for (int i = 0; i < 6; i++)
            {
                int x = 2 + i * 3, len = 14 + i * 5 % 7;
                c.Rect(x, 22 - len, 2, len, i % 2 == 0 ? H("3f7a3a") : H("5a9a3a"));
                c.Rect(x - 1, 22 - len + 3 + i % 3, 2, 2, H("72b952")).Rect(x + 1, 22 - len / 2, 2, 2, H("72b952"));
            }
            c.Rect(1, 22, 20, 3, H("5a3a28")).Rect(1, 24, 20, 1, H("7c5438"));
            c.Rect(1, 0, 20, 2, H("33692f"));
            return c.Outline(Ink).ToSprite("Lianes", Bottom);
        });

        public static Sprite Lever(bool pulled, int symbol) => Cached($"levier_{pulled}_{symbol}", () =>
        {
            var c = new PixelCanvas(14, 18);
            for (int i = 0; i < 8; i++) c.Rect(pulled ? 6 + i / 2 : 6 - i / 2, 5 + i, 2, 1, H("7c5438"));
            c.Ellipse(pulled ? 10.5f : 3.5f, 13.5f, 1.8f, 1.8f, H("c83a3a"));
            c.Rect(2, 0, 10, 5, H("6f6a7d")).Rect(3, 1, 8, 3, H("8e8a98"));
            c.Ellipse(7f, 2.5f, 1.6f, 1.2f, symbol == 0 ? H("ff9a3a") : symbol == 1 ? H("bcd8ff") : H("ffe45a"));
            return c.Outline(Ink).ToSprite("Levier", Bottom);
        });

        // ------------------------------------------------------------------ Les trophées des boss

        /// <summary>L'icône d'un trophée, ou null si ce n'en est pas un.</summary>
        public static Sprite Trophy(ItemId id)
        {
            if (id < ItemId.TropheePince || id > ItemId.TropheeQueue) return null;
            return Cached("trophee_" + id, () =>
            {
                var c = new PixelCanvas(16, 16);
                switch (id)
                {
                    case ItemId.TropheePince: // une grosse pince rouge
                        c.Rect(3, 2, 4, 5, H("8a2a24")).Ellipse(8f, 8f, 5f, 4f, H("d0503a")).Ellipse(12f, 12f, 2.5f, 2.5f, H("d0503a")).Ellipse(12.5f, 7f, 2.2f, 1.8f, H("d0503a"));
                        c.Rect(11, 9, 3, 1, H("2a0e12")).Ellipse(7f, 9f, 2f, 1.5f, H("ff9a70"));
                        break;
                    case ItemId.TropheeBois: // un bois de cerf aux feuilles rouges
                        c.Rect(7, 1, 2, 9, H("b8864c")).Rect(4, 6, 4, 2, H("b8864c")).Rect(9, 9, 4, 2, H("b8864c")).Rect(3, 8, 2, 4, H("b8864c")).Rect(12, 11, 2, 3, H("b8864c"));
                        c.Ellipse(4f, 12.5f, 2f, 2f, H("ff4a2a")).Ellipse(12.5f, 14f, 1.8f, 1.5f, H("ff7a2a")).Ellipse(8f, 11.5f, 1.8f, 1.8f, H("ffb070"));
                        break;
                    case ItemId.TropheeCroc: // un croc de glace
                        c.Rect(5, 11, 6, 3, H("8fd6ec")).Rect(6, 8, 4, 3, H("e2f6ff")).Rect(7, 4, 3, 4, H("ffffff")).Rect(8, 2, 1, 2, H("ffffff")).Rect(6, 8, 1, 5, H("a9d6ee"));
                        break;
                    case ItemId.TropheeChapeau: // un chapeau-champignon violet
                        c.Ellipse(8f, 8f, 7f, 4.5f, H("8a5ac8")).Ellipse(7f, 9.5f, 4f, 2f, H("c0a0ff")).Rect(2, 5, 12, 2, H("e8dcc8"));
                        c.Rect(4, 9, 2, 2, H("ffffff")).Rect(10, 10, 2, 1, H("ffffff")).Rect(8, 12, 1, 1, H("ffffff"));
                        break;
                    case ItemId.TropheeCrapaud: // une perle verte et dorée
                        c.Ellipse(8f, 8f, 5.5f, 5.5f, H("6aa83a")).Ellipse(7f, 9.5f, 3f, 3f, H("b8e870")).Rect(6, 10, 2, 2, H("ffffff")).Rect(3, 2, 10, 1, H("c8962a"));
                        break;
                    case ItemId.TropheeMasque: // un masque de singe
                        c.Ellipse(8f, 8f, 6f, 6.5f, H("f0e6da")).Rect(4, 8, 3, 2, H("2b1d2a")).Rect(9, 8, 3, 2, H("2b1d2a"));
                        c.Rect(3, 11, 3, 1, H("c83a32")).Rect(10, 11, 3, 1, H("c83a32")).Rect(6, 4, 4, 1, H("c83a32")).Rect(7, 6, 2, 1, H("c83a32"));
                        break;
                    case ItemId.TropheeScarabee: // une carapace dorée
                        c.Ellipse(8f, 7.5f, 5.5f, 6f, H("e0a830")).Ellipse(6.5f, 9f, 2.5f, 3f, H("fff0a0")).Rect(8, 2, 1, 11, H("8a5a14")).Rect(6, 13, 4, 2, H("8a5a14"));
                        break;
                    default: // une queue enflammée
                        c.Rect(3, 2, 2, 5, H("c8301a")).Rect(4, 6, 2, 3, H("ff7a24")).Rect(6, 8, 2, 2, H("ff7a24"));
                        c.Ellipse(10f, 11f, 3.5f, 4f, H("ff7a24")).Ellipse(10f, 10.5f, 2f, 2.5f, H("ffe45a")).Rect(10, 14, 1, 1, H("ff7a24"));
                        break;
                }
                return c.Outline(Ink).ToSprite("Trophée", Center);
            });
        }
    }
}
