using System;
using System.Collections.Generic;
using UnityEngine;

namespace Village.Plus
{
    /// <summary>Les dessins des armes, des défenses, du musée, des fêtes et des donjons (faits par le jeu).</summary>
    public static class PlusArt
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

        // ------------------------------------------------------------------ Objets

        public static Sprite ItemIcon(ItemId id)
        {
            var gear = Arsenal.Of(id);
            if (gear != null) return ArsenalArt.WeaponIcon(gear.index);
            var blade = Combat.Blades.Of(id);
            if (blade != null) return Combat.NightArt.BladeIcon(blade.index);
            if (id < ItemId.Arc || id > ItemId.FeuArtifice) return null;
            return Cached("item_" + id, () =>
            {
                var c = new PixelCanvas(16, 16);
                switch (id)
                {
                    case ItemId.Arc:
                        c.Ellipse(6f, 8f, 7f, 7f, H("8a5a30")).Ellipse(4.5f, 8f, 6.5f, 6f, new Color32(0, 0, 0, 0));
                        c.Rect(5, 2, 1, 12, H("f6efdc")).Rect(3, 8, 12, 1, H("c08a52")).Rect(13, 7, 2, 3, H("b8c4d0"));
                        break;
                    case ItemId.Baton:
                        for (int i = 1; i < 15; i++) { c.Set(i, i, H("c08a52")); c.Set(i, i - 1, H("8a5a30")); }
                        c.Rect(11, 11, 4, 4, H("c0392b")).Rect(1, 0, 3, 3, H("c0392b"));
                        break;
                    case ItemId.Eventail:
                        c.Ellipse(8f, 6f, 7f, 8f, H("3a8fa8")).Rect(0, 0, 16, 5, new Color32(0, 0, 0, 0));
                        c.Ellipse(8f, 5f, 4f, 4f, H("f6efdc")).Rect(7, 1, 2, 6, H("8a5a30")).Rect(3, 9, 1, 3, H("f6efdc")).Rect(12, 9, 1, 3, H("f6efdc"));
                        break;
                    case ItemId.OfudaFeu:
                        c.Rect(4, 1, 8, 14, H("f6efdc")).Rect(6, 11, 4, 2, H("c0392b")).Rect(7, 4, 2, 7, H("c0392b")).Rect(5, 6, 6, 1, H("c0392b"));
                        break;
                    case ItemId.FeuArtifice:
                        c.Rect(6, 1, 4, 9, H("c0392b")).Rect(6, 4, 4, 2, H("f1c40f")).Rect(5, 10, 6, 2, H("f1c40f")).Rect(7, 12, 2, 2, H("f1c40f"));
                        c.Rect(7, 0, 1, 2, H("8a5a30"));
                        break;
                }
                return c.Outline(Ink).ToSprite("Icone_" + id, Center);
            });
        }

        // ------------------------------------------------------------------ Constructions

        public static Sprite Building(BuildingId id)
        {
            switch (id)
            {
                case BuildingId.TourGarde: return Tower();
                case BuildingId.PiegeOfuda: return Trap(true);
                case BuildingId.Clochette: return Bell();
                case BuildingId.Brasero: return Story.StoryWorld.Brazier(true);
                case BuildingId.Musee: return Museum();
                case BuildingId.BoiteLettres: return Mailbox();
                case BuildingId.Bonhomme: return Snowman();
                default: return null;
            }
        }

        static Sprite Tower() => Cached("tour", () =>
        {
            var c = new PixelCanvas(32, 52);
            c.Rect(5, 0, 3, 28, H("6a4630")).Rect(24, 0, 3, 28, H("6a4630")).Rect(8, 8, 16, 2, H("8a6040")).Rect(8, 18, 16, 2, H("8a6040"));
            c.Rect(2, 26, 28, 9, H("a9764a")).Rect(2, 33, 28, 2, H("c79a6a")).Rect(2, 26, 28, 2, H("6a4630"));
            c.Rect(5, 35, 2, 8, H("6a4630")).Rect(25, 35, 2, 8, H("6a4630")).Rect(12, 35, 8, 6, H("2a1f30")).Rect(14, 37, 4, 3, H("ffcf6a"));
            c.Rect(0, 42, 32, 3, H("8a2f2a")).Rect(4, 45, 24, 3, H("b03c34")).Rect(9, 48, 14, 3, H("8a2f2a"));
            return c.Outline(Ink).ToSprite("Tour de garde", Bottom);
        });

        public static Sprite Trap(bool armed) => Cached("piege_" + armed, () =>
        {
            var c = new PixelCanvas(16, 16);
            Color32 ring = armed ? H("c0392b") : H("6b6470"), paper = armed ? H("f6efdc") : H("a9a39a");
            c.Ellipse(8f, 8f, 7f, 5.5f, ring).Ellipse(8f, 8f, 5.8f, 4.4f, new Color32(0, 0, 0, 0));
            c.Rect(6, 4, 4, 8, paper).Rect(7, 6, 2, 4, ring);
            return c.ToSprite("Piège ofuda", new Vector2(0.5f, 0f));
        });

        static Sprite Bell() => Cached("clochette", () =>
        {
            var c = new PixelCanvas(16, 24);
            c.Rect(2, 0, 2, 22, H("6a4630")).Rect(12, 0, 2, 22, H("6a4630")).Rect(0, 20, 16, 2, H("8a6040"));
            c.Ellipse(8f, 13f, 3.5f, 4f, H("d9a93a")).Rect(4, 9, 8, 2, H("a87a20")).Rect(7, 17, 2, 3, H("c0392b")).Rect(7, 4, 2, 5, H("f6efdc"));
            return c.Outline(Ink).ToSprite("Clochette", Bottom);
        });

        static Sprite Museum() => Cached("musee", () =>
        {
            var c = new PixelCanvas(64, 48);
            c.Rect(4, 0, 56, 26, H("efe6d2")).Rect(4, 0, 56, 4, H("8e8a98")).Rect(4, 22, 56, 3, H("6a4630"));
            foreach (int x in new[] { 4, 18, 42, 57 }) c.Rect(x, 0, 3, 26, H("6a4630"));
            c.Rect(25, 4, 14, 16, H("4a2f22")).Rect(31, 4, 2, 16, H("6a4630")).Rect(26, 18, 12, 2, H("c0392b"));
            foreach (int x in new[] { 9, 49 }) c.Rect(x, 10, 7, 8, H("ffd890")).Rect(x + 3, 10, 1, 8, H("6a4630"));
            c.Rect(0, 26, 64, 6, H("35506a")).Rect(3, 32, 58, 5, H("46688a")).Rect(10, 37, 44, 5, H("35506a")).Rect(18, 42, 28, 4, H("46688a"));
            c.Rect(24, 28, 16, 7, H("f6efdc")).Rect(27, 31, 10, 1, H("1b1626"));
            return c.Outline(Ink).ToSprite("Musée", Bottom);
        });

        static Sprite Mailbox() => Cached("lettres", () =>
        {
            var c = new PixelCanvas(14, 22);
            c.Rect(6, 0, 3, 9, H("6a4630")).Rect(1, 9, 12, 9, H("c0392b")).Rect(0, 18, 14, 2, H("8a2f2a")).Rect(3, 14, 8, 1, H("1b1626")).Rect(4, 10, 6, 3, H("f6efdc"));
            return c.Outline(Ink).ToSprite("Boîte aux lettres", Bottom);
        });

        static Sprite Snowman() => Cached("bonhomme", () =>
        {
            var c = new PixelCanvas(18, 26);
            c.Ellipse(9f, 6f, 7.5f, 6f, H("eaf2fa")).Ellipse(7.5f, 7f, 5f, 4f, H("ffffff")).Ellipse(9f, 15f, 5.5f, 5f, H("f4f9ff"));
            c.Rect(6, 16, 1, 2, H("1b1626")).Rect(11, 16, 1, 2, H("1b1626")).Rect(8, 14, 4, 1, H("f08a3a"));
            c.Rect(4, 10, 11, 2, H("c0392b")).Rect(4, 20, 10, 2, H("6a4630")).Rect(6, 22, 6, 2, H("8a6040"));
            return c.Outline(Ink).ToSprite("Bonhomme de neige", Bottom);
        });

        // ------------------------------------------------------------------ Projectiles et effets

        public static Sprite Arrow() => Cached("fleche", () =>
        {
            var c = new PixelCanvas(12, 5);
            c.Rect(1, 2, 9, 1, H("c08a52")).Rect(9, 1, 3, 3, H("dfe8f0")).Rect(0, 1, 2, 3, H("c0392b"));
            return c.ToSprite("Flèche", Center);
        });

        public static Sprite Ball(string hex, int size = 8) => Cached($"balle_{hex}_{size}", () =>
        {
            var c = new PixelCanvas(size, size);
            Color32 col = H(hex);
            c.Ellipse(size / 2f, size / 2f, size / 2f, size / 2f, col);
            c.Ellipse(size / 2f - 0.6f, size / 2f + 0.6f, size / 4f, size / 4f, Color.Lerp(col, Color.white, 0.6f));
            return c.ToSprite("Balle", Center);
        });

        public static Sprite Ice() => Cached("glace", () =>
        {
            var c = new PixelCanvas(12, 6);
            c.Ellipse(6f, 3f, 5.5f, 2.2f, H("7fd0ff")).Rect(3, 3, 7, 1, H("ffffff"));
            return c.ToSprite("Éclat de glace", Center);
        });

        public static Sprite Wind() => Cached("vent", () =>
        {
            var c = new PixelCanvas(14, 14);
            c.Ellipse(7f, 7f, 6.5f, 6.5f, new Color32(200, 240, 250, 190)).Ellipse(8.5f, 7f, 5f, 5f, new Color32(0, 0, 0, 0));
            return c.ToSprite("Vent", Center);
        });

        /// <summary>Un cercle au sol (zone d'une attaque).</summary>
        public static Sprite Ring() => Cached("cercle", () =>
        {
            var c = new PixelCanvas(48, 48);
            c.Ellipse(24f, 24f, 23f, 23f, new Color32(255, 255, 255, 255)).Ellipse(24f, 24f, 20.5f, 20.5f, new Color32(255, 255, 255, 70));
            return c.ToSprite("Cercle", Center);
        });

        public static Sprite Swing(ItemId weapon) => weapon == ItemId.Baton || weapon == ItemId.Eventail || weapon == ItemId.Arc ? ItemIcon(weapon) : null;

        // ------------------------------------------------------------------ Donjons et trésors

        public static Sprite Plate(bool on) => Cached("dalle_" + on, () =>
        {
            var c = new PixelCanvas(16, 16);
            c.Rect(0, 0, 16, 16, H("45404f")).Rect(2, 2, 12, 12, on ? H("ffcf6a") : H("7a7486")).Rect(4, 4, 8, 8, on ? H("fff0b0") : H("5f5969"));
            return c.ToSprite("Dalle", Bottom);
        });

        public static Sprite Block() => Cached("bloc", () =>
        {
            var c = new PixelCanvas(16, 20);
            c.Rect(0, 0, 16, 14, H("6f6a7d")).Rect(0, 14, 16, 6, H("a39db3")).Rect(2, 2, 12, 10, H("5a5566")).Rect(5, 5, 6, 4, H("8ab4d0"));
            return c.Outline(Ink).ToSprite("Bloc de pierre", Bottom);
        });

        public static Sprite Lantern(bool on) => Cached("lanterne_pierre_" + on, () =>
        {
            var c = new PixelCanvas(16, 22);
            c.Rect(5, 0, 6, 8, H("6f6a7d")).Rect(2, 8, 12, 8, H("8e8a98")).Rect(4, 9, 8, 6, on ? H("ffd870") : H("2a2432")).Rect(0, 16, 16, 3, H("5f5b6a")).Rect(5, 19, 6, 3, H("8e8a98"));
            return c.Outline(Ink).ToSprite("Lanterne de pierre", Bottom);
        });

        public static Sprite Door(string hex) => Cached("entree_" + hex, () =>
        {
            var c = new PixelCanvas(40, 36);
            c.Ellipse(20f, 14f, 19f, 20f, H(hex)).Ellipse(18f, 17f, 14f, 15f, Color.Lerp(H(hex), Color.white, 0.2f));
            c.Ellipse(20f, 8f, 9f, 13f, H("15101c")).Rect(0, 0, 40, 2, Color.Lerp(H(hex), Color.black, 0.4f));
            return c.Outline(Ink).ToSprite("Entrée", Bottom);
        });

        public static Sprite Boulder() => Cached("gros_rocher", () =>
        {
            var c = new PixelCanvas(48, 40);
            c.Ellipse(24f, 17f, 23f, 17f, H("6f6a7d")).Ellipse(20f, 22f, 16f, 11f, H("8e8a98")).Ellipse(17f, 26f, 8f, 5f, H("b6b2c0"));
            c.Rect(26, 8, 1, 14, H("45404f")).Rect(27, 14, 7, 1, H("45404f")).Rect(14, 10, 8, 1, H("45404f"));
            return c.Outline(Ink).ToSprite("Énorme rocher", Bottom);
        });

        public static Sprite Water(int w, int h) => Cached($"riviere_{w}_{h}", () =>
        {
            var c = new PixelCanvas(w * 16, h * 16);
            c.Rect(0, 0, w * 16, h * 16, H("2f6f9a")).Rect(0, 0, 3, h * 16, H("8a7a5a")).Rect(w * 16 - 3, 0, 3, h * 16, H("8a7a5a"));
            var r = new System.Random(7);
            for (int i = 0; i < w * h * 2; i++) c.Rect(5 + r.Next(w * 16 - 14), r.Next(h * 16), 4 + r.Next(4), 1, i % 3 == 0 ? H("a8dcf0") : H("4a92c0"));
            return c.ToSprite("Rivière", Vector2.zero);
        });

        public static Sprite Bridge(int w) => Cached("pont_" + w, () =>
        {
            var c = new PixelCanvas(w * 16, 34);
            for (int x = 0; x < w * 16; x += 5) c.Rect(x, 3, 4, 27, H("a9764a")).Rect(x, 3, 1, 27, H("c79a6a"));
            c.Rect(0, 0, w * 16, 4, H("b03c34")).Rect(0, 30, w * 16, 4, H("b03c34"));
            return c.ToSprite("Pont", Vector2.zero);
        });

        public static Sprite Mist() => Cached("brume", () =>
        {
            var c = new PixelCanvas(40, 40);
            var r = new System.Random(4);
            for (int i = 0; i < 14; i++) c.Ellipse(8 + r.Next(24), 8 + r.Next(24), 5 + r.Next(5), 4 + r.Next(4), new Color32(215, 225, 240, 170));
            return c.ToSprite("Brume", Center);
        });

        public static Sprite Dirt() => Cached("terre_retournee", () =>
        {
            var c = new PixelCanvas(16, 10);
            c.Ellipse(8f, 4.5f, 7.5f, 4f, H("7a5636")).Ellipse(7f, 5.5f, 5f, 2.5f, H("9a7048"));
            c.Rect(5, 3, 1, 4, H("4a3220")).Rect(9, 3, 1, 4, H("4a3220"));
            return c.ToSprite("Terre retournée", Bottom);
        });

        public static Sprite Satchel() => Cached("sacoche", () =>
        {
            var c = new PixelCanvas(14, 12);
            c.Ellipse(7f, 5f, 6f, 4.5f, H("3a4a7a")).Rect(2, 6, 10, 3, H("55689a")).Rect(6, 4, 2, 3, H("ffd870")).Rect(4, 9, 6, 1, H("2a3458"));
            return c.Outline(Ink).ToSprite("Sacoche", Bottom);
        });

        // ------------------------------------------------------------------ Fêtes

        public static Sprite Stall(int kind) => Cached("stand_" + kind, () =>
        {
            string[] roof = { "3498db", "2e9e5b", "9b59b6", "e67e22" };
            var c = new PixelCanvas(32, 34);
            c.Rect(3, 0, 2, 24, H("6a4630")).Rect(27, 0, 2, 24, H("6a4630")).Rect(2, 0, 28, 10, H("a9764a")).Rect(2, 9, 28, 2, H("c79a6a"));
            for (int x = 0; x < 32; x += 8) c.Rect(x, 22, 4, 9, H(roof[kind])).Rect(x + 4, 22, 4, 9, H("f6efdc"));
            switch (kind)
            {
                case 0: c.Rect(6, 11, 20, 4, H("5cc0d0")).Rect(10, 12, 4, 2, H("e74c3c")).Rect(18, 12, 4, 2, H("f0a030")); break;
                case 1: c.Ellipse(16f, 15f, 5f, 5f, H("f6efdc")).Ellipse(16f, 15f, 3f, 3f, H("c0392b")); break;
                case 2: c.Rect(8, 11, 2, 7, H("f1c40f")).Rect(15, 11, 2, 9, H("f1c40f")).Rect(22, 11, 2, 7, H("f1c40f")); break;
                default: c.Rect(8, 12, 8, 2, H("f6efdc")).Rect(11, 14, 2, 4, H("f6efdc")).Rect(18, 12, 8, 2, H("f7c0d0")).Rect(21, 14, 2, 4, H("f7c0d0")); break;
            }
            return c.Outline(Ink).ToSprite("Stand de fête", Bottom);
        });
    }
}
