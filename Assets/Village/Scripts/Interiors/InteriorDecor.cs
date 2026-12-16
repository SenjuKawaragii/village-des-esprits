using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Village.Plus;
using Village.Story;

namespace Village.Interiors
{
    /// <summary>Le petit décor des intérieurs. Rien de solide pour les maisons habitées : les meubles des joueurs vont par-dessus.</summary>
    public static class InteriorDecor
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Color32 Ink = PixelCanvas.Hex("1b1626");
        static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }

        /// <summary>Pose une image dans la pièce : nom, image, x et y depuis le coin du sol, ordre, éclairée ou non.</summary>
        public static Func<string, Sprite, float, float, int, bool, SpriteRenderer> Putter(InteriorRoom room) =>
            (name, sprite, x, y, order, lit) => VillageGame.Instance.CreateSprite(name, sprite, new Vector3(room.floor.x + x, room.floor.y + y, 0f), room.root, order, lit);

        public static void Glow(Transform parent, Vector3 at, Color color, float radius, float intensity)
        {
            var go = new GameObject("Lueur");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = color;
            l.pointLightOuterRadius = radius;
            l.pointLightInnerRadius = 0.2f;
            l.intensity = intensity;
            go.AddComponent<Pulse>();
        }

        /// <summary>Habille une pièce habitée : rouleaux peints, tapis, lampions, lumière des fenêtres.</summary>
        public static void Dress(InteriorRoom room, BuildingId id)
        {
            int w = room.floor.width, h = room.floor.height;
            var put = Putter(room);

            // Une travée sur deux a une fenêtre (voir InteriorArt.BackWall), les autres un rouleau peint
            for (int bay = 0; bay * 3 + 3 <= w; bay++)
                if (bay % 2 == 1) put("Lumière de la fenêtre", WindowLight(), bay * 3f + 1.6f, h - 2.5f, -89, false).gameObject.AddComponent<RayFade>();
                else if (id != BuildingId.Echoppe && id != BuildingId.Musee) put("Rouleau peint", Scroll((Mathf.Abs(room.floor.x / 16) + bay) % 3), bay * 3f + 1.65f, h + 0.6f, -92, true);

            bool big = w >= 11;
            if (id != BuildingId.Echoppe && id != BuildingId.Musee) put("Tapis", Rug(big ? 5 : 3, 2, big || Mathf.Abs(room.floor.x / 16) % 2 == 0), w / 2f, 1.3f, -90, true);

            foreach (float x in big ? new[] { 2.2f, w - 2.2f } : new[] { w / 2f })
            {
                var lamp = put("Lampion", HangingLantern(), x, h + 0.15f, 300, true);
                Glow(lamp.transform, new Vector3(0f, 0.4f, 0f), new Color(1f, 0.72f, 0.42f), 3.6f, 0.45f);
            }
        }

        // ------------------------------------------------------------------ Dessins

        public static Sprite Cobweb(bool right) => Cached("toile_" + right, () =>
        {
            var c = new PixelCanvas(20, 20);
            Color32 web = new Color32(235, 235, 245, 140);
            void Dot(int x, int y) => c.Set(right ? 19 - x : x, 19 - y, web);
            for (int i = 0; i < 19; i++) { Dot(i, 0); Dot(0, i); if (i < 14) Dot(i, i); if (i < 17) { Dot(i, i / 2); Dot(i / 2, i); } }
            foreach (int r in new[] { 6, 11, 16 })
                for (int a = 0; a <= 40; a++)
                {
                    double t = a / 40.0 * Math.PI / 2, rr = r - 1.6 * Math.Abs(Math.Sin(t * 4));
                    Dot((int)(Math.Cos(t) * rr), (int)(Math.Sin(t) * rr));
                }
            return c.ToSprite("Toile d'araignée", new Vector2(right ? 1f : 0f, 1f));
        });

        public static Sprite Ray(int height) => Cached("rayon_" + height, () =>
        {
            int slant = height / 4;
            var c = new PixelCanvas(24 + slant, height);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < 24; x++)
                {
                    float a = (8f + 40f * y / height) * (x < 3 || x > 20 ? 0.5f : 1f);
                    c.Set(x + y * slant / height, y, new Color32(255, 255, 255, (byte)a));
                }
            return c.ToSprite("Rayon", new Vector2(0.3f, 0f));
        });

        public static Sprite Spot() => Cached("tache", () =>
        {
            var c = new PixelCanvas(34, 14);
            c.Ellipse(17f, 7f, 17f, 7f, new Color32(255, 255, 255, 40)).Ellipse(17f, 7f, 12f, 5f, new Color32(255, 255, 255, 70));
            return c.ToSprite("Tache de lumière", new Vector2(0.5f, 0.5f));
        });

        /// <summary>Le quadrillage du shoji, projeté sur le sol.</summary>
        static Sprite WindowLight() => Cached("fenetre", () =>
        {
            var c = new PixelCanvas(42, 40);
            for (int y = 0; y < 40; y++)
                for (int x = 0; x < 33; x++)
                    if (x % 8 != 0 && y % 10 != 0) c.Set(x + (40 - y) / 5, y, new Color32(255, 255, 255, (byte)(14 + y * 3 / 2)));
            return c.ToSprite("Lumière de fenêtre", new Vector2(0.4f, 0f));
        });

        public static Sprite Sprout(int v) => Cached("pousse_" + v, () =>
        {
            var c = new PixelCanvas(10, 9);
            Color32 a = H("5f8f3a"), b = H("8fbf52");
            c.Rect(4, 0, 1, 6, a).Rect(2, 2, 1, 3, a).Rect(6, 1, 1, 4 + v, b).Rect(8, 2, 1, 2, a).Rect(1, 4, 1, 1, b).Rect(3, 5, 1, 1, b);
            if (v == 1) c.Rect(4, 6, 2, 2, H("f3d0e0"));
            if (v == 2) c.Rect(5, 6, 2, 2, H("f5e27a"));
            return c.ToSprite("Pousse", Bottom);
        });

        public static Sprite Note() => Cached("note", () =>
        {
            var c = new PixelCanvas(14, 16);
            c.Rect(1, 1, 12, 14, H("e8dcb8")).Rect(1, 1, 12, 1, H("b8a67c")).Rect(11, 1, 2, 3, H("cdbd92"));
            for (int y = 4; y < 13; y += 2) c.Rect(3, y, 5 + y % 4, 1, H("6a5a48"));
            c.Rect(6, 13, 2, 2, H("b5342c"));
            return c.Outline(Ink).ToSprite("Note", new Vector2(0.5f, 0.5f));
        });

        static Sprite Scroll(int v) => Cached("rouleau_" + v, () =>
        {
            var c = new PixelCanvas(16, 26);
            c.Rect(2, 2, 12, 22, H(v == 0 ? "7a2f3a" : v == 1 ? "2f4a6a" : "3f5a3a")).Rect(4, 4, 8, 18, H("f3ead2")).Rect(1, 23, 14, 2, H("5a3a26")).Rect(1, 1, 14, 2, H("5a3a26"));
            if (v == 0) c.Ellipse(8f, 16f, 3f, 3f, H("c0392b")).Rect(4, 6, 8, 2, H("6a7a8a")).Rect(6, 8, 4, 2, H("8a9aaa"));
            else if (v == 1) c.Rect(7, 5, 1, 13, H("4a3a30")).Ellipse(7f, 18f, 2.5f, 2f, H("e88ab0")).Ellipse(9.5f, 14f, 2f, 1.6f, H("f6b8d0"));
            else c.Rect(6, 7, 4, 1, Ink).Rect(7, 9, 1, 9, Ink).Rect(5, 14, 6, 1, Ink).Rect(9, 9, 1, 4, Ink).Rect(9, 5, 2, 2, H("c0392b"));
            return c.Outline(Ink).ToSprite("Rouleau peint", Bottom);
        });

        public static Sprite Rug(int w, int h, bool red) => Cached($"tapis_{w}_{h}_{red}", () =>
        {
            int W = w * 16, T = h * 16;
            var c = new PixelCanvas(W, T);
            Color32 a = H(red ? "8e2f36" : "3d5a73"), b = H(red ? "b5484a" : "547a94"), gold = H("e0b860");
            c.Rect(0, 1, W, T - 2, a).Rect(2, 3, W - 4, T - 6, gold).Rect(3, 4, W - 6, T - 8, b);
            for (int y = 9; y < T - 7; y += 8)
                for (int x = 9 + (y / 8 % 2) * 4; x < W - 7; x += 8)
                    c.Rect(x, y, 1, 1, gold).Rect(x - 1, y - 1, 1, 1, a).Rect(x + 1, y - 1, 1, 1, a).Rect(x - 1, y + 1, 1, 1, a).Rect(x + 1, y + 1, 1, 1, a);
            for (int x = 0; x < W; x += 2) { c.Set(x, 0, gold); c.Set(x, T - 1, gold); }
            return c.ToSprite("Tapis", Bottom);
        });

        static Sprite HangingLantern() => Cached("lampion", () =>
        {
            var c = new PixelCanvas(14, 32);
            c.Rect(6, 16, 1, 16, H("2a1b12"));
            c.Ellipse(7f, 8f, 6f, 7f, H("e0563c")).Ellipse(6f, 9f, 3.5f, 5f, H("f59a5a")).Ellipse(5.5f, 10f, 1.6f, 2.4f, H("ffe0a0"));
            c.Rect(4, 15, 6, 2, H("3a2618")).Rect(4, 0, 6, 1, H("3a2618"));
            return c.Outline(Ink).ToSprite("Lampion", Bottom);
        });

        public static Sprite Candles() => Cached("bougies", () =>
        {
            var c = new PixelCanvas(16, 20);
            c.Rect(2, 1, 12, 4, H("6a4630")).Rect(2, 4, 12, 1, H("a9764a"));
            foreach (var (x, t) in new[] { (3, 6), (7, 9), (11, 5) })
                c.Rect(x, 5, 2, t, H("f3ead2")).Rect(x + 1, 5, 1, t, H("d4c6a0")).Rect(x, 5 + t, 2, 2, H("ffb030")).Rect(x, 7 + t, 1, 1, H("fff0a0"));
            return c.Outline(Ink).ToSprite("Bougies", Bottom);
        });

        public static Sprite Pillar() => Cached("pilier", () =>
        {
            var c = new PixelCanvas(16, 48);
            c.Rect(3, 3, 10, 42, H("8a3a30")).Rect(4, 3, 2, 42, H("b5584a")).Rect(11, 3, 2, 42, H("5f241f")).Rect(1, 1, 14, 4, H("7d7887")).Rect(1, 4, 14, 1, H("a8a3b3")).Rect(1, 42, 14, 5, H("5a3a26")).Rect(3, 35, 10, 2, H("d9a93a"));
            c.Rect(7, 13, 1, 9, H("5f241f")).Rect(8, 19, 1, 6, H("5f241f"));
            return c.Outline(Ink).ToSprite("Pilier", Bottom);
        });
    }

    /// <summary>Les vitrines du musée et ce qu'on y expose.</summary>
    public static class MuseumArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Color32 Ink = PixelCanvas.Hex("1b1626");
        static Color32 H(string hex) => PixelCanvas.Hex(hex);

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            return cache[key] = make();
        }

        public static Sprite Case() => Cached("vitrine", () =>
        {
            var c = new PixelCanvas(18, 30);
            c.Rect(1, 1, 16, 10, H("6a4630")).Rect(2, 3, 14, 6, H("8a6040")).Rect(1, 10, 16, 2, H("c08a52")).Rect(6, 5, 6, 2, H("e0b860"));
            c.Rect(2, 12, 14, 15, H("a9cfdc")).Rect(3, 13, 12, 13, H("d4e9ee")).Rect(4, 19, 1, 6, H("ffffff")).Rect(6, 22, 1, 3, H("ffffff")).Rect(1, 27, 16, 2, H("c08a52"));
            return c.Outline(Ink).ToSprite("Vitrine", new Vector2(0.5f, 0f));
        });

        /// <summary>Le dessin d'une pièce de la collection, posé à hauteur de la vitrine.</summary>
        public static Sprite Icon(int i) => Cached("piece_" + i, () =>
        {
            var c = new PixelCanvas(14, 27);
            const int y = 14;
            Color32 dark = H("3a2a1a"), bone = H("f3ead2");
            if (i < Collection.FishCount)
            {
                string[] bodies = { "b8c8d8", "8a6a3a", "7fae6a", "d08a3a", "4a3f6a", "a8e4ff", "5a8ad0", "f0a030" };
                Color32 b = H(bodies[i]);
                c.Ellipse(6f, y + 5f, 4.6f, i == 4 ? 1.6f : 3f, b).Ellipse(5.5f, y + 4f, 3f, 1.2f, Color.Lerp(b, Color.white, 0.55f));
                c.Rect(10, y + 3, 2, 5, Color.Lerp(b, Color.black, 0.25f)).Rect(3, y + 5, 1, 1, Ink);
                if (i == 7) c.Rect(5, y + 6, 2, 2, H("ffffff"));
            }
            else switch (i - Collection.FishCount)
            {
                case 0: c.Ellipse(7f, y + 5f, 4f, 4f, H("c8963a")).Rect(6, y + 4, 2, 2, dark); break;
                case 1:
                    c.Ellipse(7f, y + 7f, 5f, 2.6f, H("f0d8e4"));
                    for (int k = 3; k < 12; k += 2) c.Rect(k, y + 1, 1, 6, H("d8b8c8"));
                    break;
                case 2: c.Ellipse(7f, y + 5f, 4f, 4.5f, H("d9a93a")).Rect(3, y + 1, 8, 2, H("a87a20")).Rect(8, y + 3, 1, 4, dark); break;
                case 3: c.Ellipse(7f, y + 4f, 5f, 3.6f, H("3f6a7a")).Rect(2, y + 6, 10, 1, H("7fb0c0")).Rect(5, y + 2, 1, 4, H("ffd860")).Rect(6, y + 4, 3, 1, H("ffd860")); break;
                case 4:
                    c.Rect(3, y + 1, 8, 8, bone);
                    foreach (int k in new[] { 2, 4, 6 }) c.Rect(4, y + k + 1, 1, 1, dark).Rect(8, y + k + 1, 1, 1, dark);
                    break;
                case 5: c.Rect(5, y + 1, 5, 6, H("d8d0c0")).Rect(5, y + 7, 1, 3, H("d8d0c0")).Rect(9, y + 7, 1, 3, H("d8d0c0")).Rect(4, y + 1, 7, 1, H("8a8290")).Rect(6, y + 5, 1, 1, dark).Rect(8, y + 5, 1, 1, dark); break;
                case 6:
                    for (int k = 0; k < 7; k++) c.Rect(4 + k, y + 3 + k, 2, 1, H("a9764a"));
                    c.Rect(3, y + 1, 2, 3, Ink);
                    break;
                case 7: c.Ellipse(7f, y + 5f, 4f, 5f, H("f6efe6")).Rect(4, y + 5, 2, 1, Ink).Rect(8, y + 5, 2, 1, Ink).Rect(6, y + 2, 3, 1, H("c0392b")).Rect(7, y + 6, 1, 4, H("8a8290")); break;
                case 8: c.Rect(4, y + 1, 6, 2, H("8a7a3a")).Rect(5, y + 3, 4, 4, H("ffd870")).Rect(4, y + 7, 6, 2, H("8a7a3a")).Rect(6, y + 9, 2, 1, H("8a7a3a")); break;
                case 9: c.Ellipse(7f, y + 5f, 4f, 4f, H("7fb8e8")).Ellipse(6f, y + 6f, 1.6f, 1.6f, H("ffffff")); break;
                case 10: c.Ellipse(5f, y + 6f, 2.6f, 2.6f, H("8e44ad")).Ellipse(9f, y + 6f, 2.6f, 2.6f, H("8e44ad")).Rect(4, y + 3, 6, 3, H("8e44ad")).Rect(6, y + 1, 2, 2, H("8e44ad")).Rect(4, y + 7, 1, 1, H("e0b8ff")); break;
                default: c.Rect(2, y + 1, 10, 5, H("c08a52")).Rect(2, y + 6, 10, 3, H("8a5a30")).Rect(6, y + 4, 2, 3, H("ffd860")).Rect(3, y + 9, 8, 1, H("ffd860")); break;
            }
            return c.Outline(Ink).ToSprite("Pièce " + i, new Vector2(0.5f, 0f));
        });
    }
}
