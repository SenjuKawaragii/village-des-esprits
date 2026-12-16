using UnityEngine;

namespace Village.Life
{
    /// <summary>L'établi : un plateau de bois clair, deux tiroirs, des bûches en dessous, et un râtelier d'outils derrière.</summary>
    public static class WorkbenchArt
    {
        static Color32 H(string hex) => PixelCanvas.Hex(hex);
        static Sprite sprite;

        public static Sprite Bench()
        {
            if (sprite != null) return sprite;
            var c = new PixelCanvas(40, 44);
            Color32 ink = H("2a1a22"), dark = H("4a2c2a"), brown = H("7a4a34"), wood = H("a86c42"), light = H("cf935a"), pale = H("e8b878"), cream = H("f8d8a0");
            Color32 steel = H("9fb0c4"), shine = H("e4eef6"), iron = H("5c6880"), brass = H("f0b83c");

            // Le râtelier, derrière
            c.Rect(5, 22, 30, 17, brown);
            for (int x = 5; x < 35; x += 6) { c.Rect(x, 22, 1, 17, dark); c.Rect(x + 1, 22, 1, 17, H("8c583c")); }
            c.Rect(3, 37, 34, 4, wood).Rect(3, 40, 34, 1, pale).Rect(3, 37, 34, 1, dark); // la poutre
            c.Rect(4, 22, 2, 16, wood).Rect(34, 22, 2, 16, wood).Rect(4, 22, 1, 16, light).Rect(34, 22, 1, 16, light);
            foreach (int x in new[] { 10, 18, 23, 29 }) c.Rect(x, 36, 1, 1, brass); // les clous

            // La scie
            c.Rect(8, 33, 5, 3, light).Rect(9, 34, 3, 1, dark).Rect(8, 35, 5, 1, pale);
            for (int i = 0; i < 8; i++) { int w = 4 - i / 3; c.Rect(8, 32 - i, w, 1, steel); c.Set(8, 32 - i, shine); if (i % 2 == 0) c.Set(8 + w, 32 - i, steel); }
            // Le marteau
            c.Rect(18, 25, 2, 10, light).Rect(18, 25, 1, 10, pale).Rect(16, 32, 6, 3, iron).Rect(16, 34, 6, 1, steel).Rect(16, 32, 1, 3, shine);
            // Deux ciseaux
            c.Rect(24, 32, 2, 4, H("c8503c")).Rect(24, 32, 1, 4, H("ec7c58")).Rect(24, 27, 2, 5, steel).Rect(24, 27, 1, 5, shine);
            c.Rect(28, 32, 2, 4, H("3f78a8")).Rect(28, 32, 1, 4, H("68a8d4")).Rect(28, 29, 2, 3, steel).Rect(28, 29, 1, 3, shine);

            // Sous le plateau : l'ombre, l'étagère, les bûches
            c.Rect(4, 2, 32, 11, H("34202a"));
            c.Rect(4, 3, 18, 2, wood).Rect(4, 4, 18, 1, light);
            foreach (var (x, y) in new[] { (9.5f, 7f), (15.5f, 7f), (12.5f, 10.4f) })
            {
                c.Ellipse(x, y, 2.9f, 2.5f, dark).Ellipse(x, y, 2.3f, 1.9f, pale).Ellipse(x, y, 1.2f, 1f, wood);
                c.Set(Mathf.RoundToInt(x), Mathf.RoundToInt(y), cream);
            }
            // Les tiroirs
            c.Rect(21, 2, 13, 11, brown).Rect(21, 2, 1, 11, dark);
            foreach (int y in new[] { 3, 8 })
            {
                c.Rect(23, y, 10, 4, wood).Rect(23, y + 3, 10, 1, light).Rect(23, y, 10, 1, brown);
                c.Rect(27, y + 1, 2, 2, brass).Rect(27, y + 2, 1, 1, H("fff0b0"));
            }
            // Les pieds
            foreach (int x in new[] { 3, 34 }) c.Rect(x, 0, 3, 13, wood).Rect(x, 0, 1, 13, light).Rect(x + 2, 0, 1, 13, brown);

            // Le plateau : épais, clair, avec ses veines
            c.Rect(1, 13, 38, 3, brown).Rect(1, 15, 38, 1, wood).Rect(1, 13, 38, 1, dark);
            c.Rect(1, 16, 38, 8, light).Rect(1, 23, 38, 1, pale).Rect(1, 16, 38, 1, pale).Rect(1, 19, 38, 1, wood);
            foreach (var (x, y, w) in new[] { (3, 21, 4), (18, 22, 5), (33, 20, 4), (4, 17, 2), (16, 18, 4), (30, 17, 5) }) c.Rect(x, y, w, 1, wood);
            foreach (var (x, y) in new[] { (12, 19), (27, 19), (2, 14), (37, 14) }) c.Set(x, y, dark);

            // Le plan, déroulé : une petite maison dessinée dessus
            c.Rect(4, 17, 11, 6, H("3c68b0")).Rect(4, 22, 11, 1, H("5c8cd4")).Rect(3, 17, 1, 6, H("a8c8f0")).Rect(15, 17, 1, 6, H("2c4c88"));
            c.Rect(7, 18, 5, 1, H("e0f0ff")).Rect(7, 18, 1, 3, H("e0f0ff")).Rect(11, 18, 1, 3, H("e0f0ff")).Rect(8, 21, 3, 1, H("e0f0ff"));
            // Le rabot, sa planche et ses copeaux
            c.Rect(18, 17, 11, 2, cream).Rect(18, 17, 11, 1, pale);
            c.Rect(20, 19, 7, 3, H("8c4030")).Rect(20, 21, 7, 1, H("c46a48")).Rect(21, 22, 2, 2, H("8c4030")).Rect(24, 22, 1, 2, shine);
            foreach (var (x, y) in new[] { (17, 20), (18, 21), (28, 20), (17, 16) }) c.Set(x, y, cream);
            // La lanterne
            c.Rect(32, 18, 5, 1, ink).Rect(32, 19, 5, 6, H("ffb84a")).Rect(33, 20, 3, 4, H("ffe48a")).Rect(34, 21, 1, 2, Color32White).Rect(32, 25, 5, 1, ink).Rect(33, 26, 3, 1, iron);
            c.Rect(32, 19, 1, 6, H("c86c30")).Rect(36, 19, 1, 6, H("c86c30"));

            c.Outline(ink);
            return sprite = c.ToSprite("Établi", new Vector2(0.5f, 0.5f / 44f));
        }

        static readonly Color32 Color32White = new Color32(255, 255, 255, 255);
    }
}
